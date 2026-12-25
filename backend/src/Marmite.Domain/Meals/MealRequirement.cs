namespace Marmite.Domain.Meals;

public sealed record MealRequirement(
    MealRequirementType Type,
    int ItemType,
    bool IsSafetyCritical);
