using Marmite.Domain.Cooks;
using Marmite.SharedKernel.Primitives;

namespace Marmite.Domain.Meals;

public sealed class MealOffer
{
    private readonly HashSet<int> _providedContainers = [];
    private readonly HashSet<int> _providedUtensils = [];

    private MealOffer(
        MealId id,
        CookId cookId,
        MealType type)
    {
        Id = id;
        CookId = cookId;
        Type = type;
    }

    public MealId Id { get; }

    public CookId CookId { get; }

    public MealType Type { get; }

    public IReadOnlyCollection<int> ProvidedContainers
        => _providedContainers;

    public IReadOnlyCollection<int> ProvidedUtensils
        => _providedUtensils;

    public static MealOffer Create(
        MealId id,
        CookId cookId,
        MealType type)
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

        return new MealOffer(
            id,
            cookId,
            type);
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
