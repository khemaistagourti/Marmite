using Marmite.Domain.Cooks;
using Marmite.SharedKernel.Primitives;

namespace Marmite.Domain.Meals;

public sealed class MealOffer
{
    private readonly HashSet<int> _providedContainers = [];
    private readonly HashSet<int> _providedUtensils = [];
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

    }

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
