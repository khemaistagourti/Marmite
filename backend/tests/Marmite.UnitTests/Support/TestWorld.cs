using Marmite.Application.Abstractions;
using Marmite.Domain.Cooks;
using Marmite.Domain.Geo;
using Marmite.Domain.Meals;
using Marmite.Domain.Users;
using Marmite.Infrastructure.Common.InMemory;
using Marmite.Infrastructure.Common.Payments;
using Marmite.Infrastructure.Common.Security;

namespace Marmite.UnitTests.Support;

/// <summary>Horloge pilotable pour tester les délais sans attendre.</summary>
public sealed class ManualTimeProvider : TimeProvider
{
    private DateTimeOffset _now;

    public ManualTimeProvider(DateTimeOffset now) => _now = now;

    public override DateTimeOffset GetUtcNow() => _now;

    public void Advance(TimeSpan duration) => _now += duration;
}

/// <summary>
/// Monde de test complet : adaptateurs en mémoire réels, horloge manuelle et
/// utilisateurs prêts à l'emploi (client, vendeur validé, administrateur).
/// </summary>
public sealed class TestWorld
{
    public static readonly DateTimeOffset Start = new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);

    public ManualTimeProvider Time { get; } = new(Start);
    public InMemoryStore Store { get; } = new();
    public InMemoryUserRepository Users { get; }
    public InMemoryCookRepository Cooks { get; }
    public InMemoryMealOfferRepository Offers { get; }
    public InMemoryOrderRepository Orders { get; }
    public FakePaymentGateway Payments { get; } = new();
    public Pbkdf2PasswordHasher Hasher { get; } = new();

    public Actor Customer { get; private set; } = default!;
    public Actor OtherCustomer { get; private set; } = default!;
    public Actor Cook { get; private set; } = default!;
    public Actor OtherCook { get; private set; } = default!;
    public Actor Admin { get; private set; } = default!;
    public Cook CookEntity { get; private set; } = default!;

    public TestWorld()
    {
        Users = new InMemoryUserRepository(Store);
        Cooks = new InMemoryCookRepository(Store);
        Offers = new InMemoryMealOfferRepository(Store);
        Orders = new InMemoryOrderRepository(Store);

        Customer = AddUser("client@test.local", Role.Customer);
        OtherCustomer = AddUser("autre@test.local", Role.Customer);
        Admin = AddUser("admin@test.local", Role.Admin);
        (Cook, CookEntity) = AddCook("vendeur@test.local", active: true);
        (OtherCook, _) = AddCook("autre.vendeur@test.local", active: true);
    }

    public Actor AddUser(string email, Role role)
    {
        var user = User.Register(UserId.New(), email, email, "hash", role, Time.GetUtcNow());
        Store.Users[user.Id] = user;

        return new Actor(user.Id, role, email, null, false);
    }

    public (Actor Actor, Cook Cook) AddCook(
        string email,
        bool active,
        double latitude = 48.8566,
        double longitude = 2.3522)
    {
        var user = User.Register(UserId.New(), email, email, "hash", Role.Cook, Time.GetUtcNow());
        Store.Users[user.Id] = user;

        var cook = Marmite.Domain.Cooks.Cook.Register(
            CookId.New(), user.Id, "Cuisine " + email, ActivityType.HomeCook,
            "1 rue Test, Paris", latitude, longitude, null, Time.GetUtcNow());

        if (active)
        {
            cook.Activate();
        }

        Store.Cooks[cook.Id] = cook;

        return (new Actor(user.Id, Role.Cook, email, cook.Id, cook.CanSell), cook);
    }

    /// <summary>Offre valable 7 jours à partir de maintenant, au centre de Paris.</summary>
    public MealOffer AddOffer(
        Cook? cook = null,
        int quantity = 10,
        decimal price = 5m,
        TimeSpan? windowLength = null)
    {
        cook ??= CookEntity;

        var offer = MealOffer.Create(MealId.New(), cook.Id, MealType.MainDish, quantity, price);
        offer.Describe("Plat test", "Description", "Au frais");
        offer.SetPickup(
            new PickupPoint("Point test", cook.Address, cook.Latitude, cook.Longitude),
            Time.GetUtcNow().AddMinutes(-5),
            Time.GetUtcNow().Add(windowLength ?? TimeSpan.FromDays(7)));
        offer.AddContainer(ServingContainerType.FoodBox);
        offer.AddUtensil(UtensilType.Fork);

        Store.Offers[offer.Id] = offer;

        return offer;
    }

    public GeoPoint Paris => new(48.8566, 2.3522);
}
