using Marmite.Application.Abstractions;
using Marmite.Application.Cooks;
using Marmite.Application.Meals;
using Marmite.Application.Users;
using Marmite.Domain.Cooks;
using Marmite.Domain.Meals;
using Marmite.Domain.Users;

namespace Marmite.Application.Seeding;

/// <summary>
/// Données de démonstration (comptes, vendeurs et offres à Paris). À n'activer que
/// pour une démo : les mots de passe sont publics (<c>Seed:Demo</c>).
/// </summary>
public sealed class DemoDataSeeder
{
    public const string DemoPassword = "demo1234";
    public const string CustomerEmail = "client@marmite.test";

    private readonly IUserRepository _users;
    private readonly IUserQueries _userQueries;
    private readonly ICookRepository _cooks;
    private readonly IMealOfferRepository _offers;
    private readonly IPasswordHasher _hasher;
    private readonly TimeProvider _time;

    public DemoDataSeeder(
        IUserRepository users,
        IUserQueries userQueries,
        ICookRepository cooks,
        IMealOfferRepository offers,
        IPasswordHasher hasher,
        TimeProvider? time = null)
    {
        _users = users;
        _userQueries = userQueries;
        _cooks = cooks;
        _offers = offers;
        _hasher = hasher;
        _time = time ?? TimeProvider.System;
    }

    /// <returns>true si des données ont été créées.</returns>
    public async Task<bool> Handle(CancellationToken cancellationToken)
    {
        if (await _userQueries.GetByEmailAsync(CustomerEmail, cancellationToken) is not null)
        {
            return false;
        }

        var now = _time.GetUtcNow();
        var created = now.AddDays(-7);
        var window = (From: now, To: now.AddDays(30));
        var hash = _hasher.Hash(DemoPassword);

        await _users.AddAsync(
            User.Register(UserId.New(), CustomerEmail, "Camille Client", hash, Role.Customer, created),
            cancellationToken);

        async Task<Cook> AddCook(
            string email,
            string person,
            string business,
            ActivityType activity,
            string address,
            double latitude,
            double longitude,
            bool active)
        {
            var user = User.Register(UserId.New(), email, person, hash, Role.Cook, created);
            await _users.AddAsync(user, cancellationToken);

            var cook = Cook.Register(
                CookId.New(), user.Id, business, activity, address, latitude, longitude, null, created);

            if (active)
            {
                cook.Activate();
            }

            await _cooks.AddAsync(cook, cancellationToken);

            return cook;
        }

        var mireille = await AddCook("vendeur@marmite.test", "Mireille Durand", "Chez Mireille",
            ActivityType.Restaurant, "12 rue de la Roquette, 75011 Paris", 48.8545, 2.3711, true);
        var fournier = await AddCook("boulangerie@marmite.test", "Paul Fournier", "Boulangerie Les Petits Fours",
            ActivityType.Bakery, "5 rue de Belleville, 75019 Paris", 48.8712, 2.3771, true);
        var nadia = await AddCook("nadia@marmite.test", "Nadia Benali", "Nadia Home Cuisine",
            ActivityType.HomeCook, "8 rue des Rosiers, 75004 Paris", 48.8581, 2.3598, true);
        await AddCook("nouveau@marmite.test", "Hugo Lambert", "Traiteur du Canal",
            ActivityType.Caterer, "40 quai de Valmy, 75010 Paris", 48.8711, 2.3655, false);
        var ferme = await AddCook("ferme@marmite.test", "Ferme du Plateau", "Ferme du Plateau",
            ActivityType.Producer, "3 route de Saclay, 91120 Palaiseau", 48.7132, 2.2467, true);

        async Task AddOffer(
            Cook cook,
            string title,
            string description,
            MealType type,
            decimal price,
            int quantity,
            Allergen[] allergens,
            ServingContainerType[] containers,
            UtensilType[] utensils,
            string? storage = null)
        {
            var offer = MealOffer.Create(MealId.New(), cook.Id, type, quantity, price);
            offer.Describe(title, description, storage);
            offer.SetPickup(
                new PickupPoint(cook.BusinessName, cook.Address, cook.Latitude, cook.Longitude),
                window.From,
                window.To);

            foreach (var allergen in allergens) offer.AddAllergen(allergen);
            foreach (var container in containers) offer.AddContainer(container);
            foreach (var utensil in utensils) offer.AddUtensil(utensil);

            await _offers.AddAsync(offer, cancellationToken);
        }

        await AddOffer(mireille, "Bœuf bourguignon et purée", "Mijoté pendant 4 h, purée maison au beurre.",
            MealType.MainDish, 9.5m, 8, [Allergen.Milk, Allergen.Celery, Allergen.Sulphites],
            [ServingContainerType.FoodBox], [UtensilType.Fork],
            "À consommer dans les 2 heures, ou au réfrigérateur sous 24 h.");
        await AddOffer(mireille, "Velouté de potimarron", "Soupe du jour, crème et noisettes torréfiées.",
            MealType.Soup, 4.5m, 12, [Allergen.Milk, Allergen.Nuts],
            [ServingContainerType.SoupContainer], [UtensilType.Spoon],
            "À réchauffer. Se conserve 48 h au réfrigérateur.");
        await AddOffer(fournier, "Sachet de viennoiseries (3 pièces)", "Les invendus du soir à prix doux.",
            MealType.Bakery, 2m, 15, [Allergen.Gluten, Allergen.Eggs, Allergen.Milk],
            [ServingContainerType.Bag], [UtensilType.Napkin]);
        await AddOffer(fournier, "Tarte aux pommes (part)", "Pâte sablée, pommes fondantes.",
            MealType.Dessert, 2.5m, 10, [Allergen.Gluten, Allergen.Eggs, Allergen.Milk],
            [ServingContainerType.FoodBox], []);
        await AddOffer(nadia, "Couscous végétarien", "Semoule, légumes de saison et pois chiches.",
            MealType.MainDish, 8m, 6, [Allergen.Gluten, Allergen.Celery],
            [ServingContainerType.FoodBox], [UtensilType.Fork]);
        await AddOffer(nadia, "Salade de lentilles", "Lentilles vertes, échalotes, vinaigrette moutarde.",
            MealType.Salad, 5.5m, 5, [Allergen.Mustard],
            [ServingContainerType.FoodBox], [UtensilType.Fork]);
        await AddOffer(ferme, "Salade de saison de la ferme", "Hors périmètre local : ne s'affiche pas à moins de 5 km.",
            MealType.Salad, 6m, 10, [],
            [ServingContainerType.FoodBox], [UtensilType.Fork]);

        await _users.SaveChangesAsync(cancellationToken);

        return true;
    }
}
