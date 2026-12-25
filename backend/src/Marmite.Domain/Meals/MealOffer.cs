using Marmite.Domain.Cooks;
using Marmite.SharedKernel.Primitives;

namespace Marmite.Domain.Meals;

public sealed class MealOffer
{
    private readonly HashSet<int> _providedContainers = [];
    private readonly HashSet<int> _providedUtensils = [];
    private readonly HashSet<int> _allergens = [];

    public decimal Price { get; private set; }
    private MealOffer(
        MealId id,
        CookId cookId,
        MealType type,
    int availableQuantity,
    decimal price)
    {
        Id = id;
        CookId = cookId;
        Type = type;
        AvailableQuantity = availableQuantity;
        Price = price;
        Title = string.Empty;
        Description = string.Empty;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    /// <summary>Titre affiché au client (BR-650).</summary>
    public string Title { get; private set; }

    /// <summary>Description de l'offre (BR-650, BR-651).</summary>
    public string Description { get; private set; }

    /// <summary>Conditions de conservation (BR-651).</summary>
    public string? StorageInfo { get; private set; }

    /// <summary>Point de retrait (BR-691). Null tant qu'il n'est pas défini.</summary>
    public PickupPoint? PickupPoint { get; private set; }

    /// <summary>Début du créneau de retrait choisi par le vendeur (BR-673).</summary>
    public DateTimeOffset? PickupFrom { get; private set; }

    /// <summary>Fin du créneau de retrait choisi par le vendeur (BR-673).</summary>
    public DateTimeOffset? PickupUntil { get; private set; }

    /// <summary>Une offre retirée n'accepte plus de commandes (BR-671, BR-675).</summary>
    public bool IsWithdrawn { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public IReadOnlyCollection<int> Allergens => _allergens;

    public MealId Id { get; }

    public CookId CookId { get; }

    public MealType Type { get; }

    public int AvailableQuantity { get; private set; }
    public IReadOnlyCollection<int> ProvidedContainers
        => _providedContainers;

    public IReadOnlyCollection<int> ProvidedUtensils
        => _providedUtensils;

    public static MealOffer Create(
        MealId id,
        CookId cookId,
        MealType type,
        int availableQuantity,
        decimal price)
    {
        if (id.IsEmpty)
        {
            throw new ArgumentException(
                "Meal offer id cannot be empty.",
                nameof(id));
        }

        if (cookId.IsEmpty)
        {
            throw new ArgumentException(
                "Cook id cannot be empty.",
                nameof(cookId));
        }
        if (price <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(price),
                "Price must be greater than zero.");
        }
        if (availableQuantity <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(availableQuantity),
                "Available quantity must be greater than zero.");
        }

        return new MealOffer(
         id,
         cookId,
         type,
         availableQuantity,
         price);
    }

    public Result ReserveQuantity()
    {
        if (AvailableQuantity <= 0)
        {
            return Result.Failure(
                new Error(
                    "MealOffer.NoAvailableQuantity",
                    "No meal portion is available."));
        }

        AvailableQuantity--;

        return Result.Success();
    }
    public Result ReserveQuantity(int quantity)
    {
        if (quantity <= 0)
        {
            return Result.Failure(
                new Error(
                    "MealOffer.InvalidQuantity",
                    "Quantity must be greater than zero."));
        }

        if (quantity > AvailableQuantity)
        {
            return Result.Failure(
                new Error(
                    "MealOffer.InsufficientQuantity",
                    "Requested quantity exceeds available quantity."));
        }

        AvailableQuantity -= quantity;

        return Result.Success();
    }

    public Result ReleaseQuantity(int quantity)
    {
        if (quantity <= 0)
        {
            return Result.Failure(
                new Error(
                    "MealOffer.InvalidQuantity",
                    "Released quantity must be greater than zero."));
        }

        AvailableQuantity += quantity;

        return Result.Success();
    }
    public Result Describe(
        string title,
        string description,
        string? storageInfo)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return Result.Failure(
                new Error(
                    "Offer.InvalidInput",
                    "Title is required."));
        }

        Title = title.Trim();
        Description = (description ?? string.Empty).Trim();
        StorageInfo = string.IsNullOrWhiteSpace(storageInfo)
            ? null
            : storageInfo.Trim();

        return Result.Success();
    }

    public Result SetPickup(
        PickupPoint point,
        DateTimeOffset from,
        DateTimeOffset until)
    {
        ArgumentNullException.ThrowIfNull(point);

        if (until <= from)
        {
            return Result.Failure(
                new Error(
                    "Offer.InvalidInput",
                    "The pickup window must end after it starts."));
        }

        PickupPoint = point;

        // Toujours en UTC : PostgreSQL (timestamptz) refuse les décalages non nuls.
        PickupFrom = from.ToUniversalTime();
        PickupUntil = until.ToUniversalTime();

        return Result.Success();
    }

    public Result AddAllergen(Allergen allergen)
    {
        if (!Enum.IsDefined(allergen))
        {
            return Result.Failure(
                new Error(
                    "Offer.InvalidInput",
                    "Unknown allergen."));
        }

        _allergens.Add((int)allergen);

        return Result.Success();
    }

    public void Withdraw()
    {
        IsWithdrawn = true;
    }

    /// <summary>Une offre est commandable si elle n'est pas retirée et reste disponible (BR-202, BR-675).</summary>
    public bool IsOrderable => !IsWithdrawn && AvailableQuantity > 0;

    public Result AddContainer(ServingContainerType container)
    {
        _providedContainers.Add((int)container);

        return Result.Success();
    }

    public Result AddUtensil(UtensilType utensil)
    {
        _providedUtensils.Add((int)utensil);

        return Result.Success();
    }

    public bool Provides(MealRequirement requirement)
    {
        return requirement.Type switch
        {
            MealRequirementType.Container =>
                _providedContainers.Contains(requirement.ItemType),

            MealRequirementType.Utensil =>
                _providedUtensils.Contains(requirement.ItemType),

            _ => false
        };
    }

    public IReadOnlyList<MealRequirement> MissingRequirements()
    {
        return MealRequirements
            .For(Type)
            .Where(requirement => !Provides(requirement))
            .ToList();
    }

    public IReadOnlyList<MealRequirement> MissingSafetyRequirements()
    {
        return MissingRequirements()
            .Where(requirement => requirement.IsSafetyCritical)
            .ToList();
    }

    public IReadOnlyList<MealRequirement> MissingOptionalRequirements()
    {
        return MissingRequirements()
            .Where(requirement => !requirement.IsSafetyCritical)
            .ToList();
    }
}
