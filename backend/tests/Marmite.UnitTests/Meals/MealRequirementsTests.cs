using Marmite.Domain.Meals;

namespace Marmite.UnitTests.Meals;

public sealed class MealRequirementsTests
{
    [Fact]
    public void Soup_requires_a_soup_container()
    {
        var requirements = MealRequirements.For(MealType.Soup);

        Assert.Contains(
            requirements,
            requirement =>
                requirement.Type == MealRequirementType.Container &&
                requirement.ItemType == (int)ServingContainerType.SoupContainer &&
                requirement.IsSafetyCritical);
    }

    [Fact]
    public void Soup_requires_a_spoon_but_customer_can_decline_it()
    {
        var requirements = MealRequirements.For(MealType.Soup);

        Assert.Contains(
            requirements,
            requirement =>
                requirement.Type == MealRequirementType.Utensil &&
                requirement.ItemType == (int)UtensilType.Spoon &&
                !requirement.IsSafetyCritical);
    }

    [Fact]
    public void Salad_requires_a_fork()
    {
        var requirements = MealRequirements.For(MealType.Salad);

        Assert.Contains(
            requirements,
            requirement =>
                requirement.Type == MealRequirementType.Utensil &&
                requirement.ItemType == (int)UtensilType.Fork);
    }

    [Fact]
    public void Safety_critical_requirements_cannot_be_waived()
    {
        var requirements = MealRequirements.For(MealType.Soup);

        var containerRequirement = Assert.Single(
            requirements.Where(
                requirement =>
                    requirement.Type == MealRequirementType.Container));

        Assert.True(containerRequirement.IsSafetyCritical);
    }
}
