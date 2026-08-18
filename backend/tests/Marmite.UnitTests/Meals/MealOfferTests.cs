using Marmite.Domain.Meals;

namespace Marmite.UnitTests.Meals;

public sealed class MealOfferTests
{
    [Fact]
    public void Soup_without_container_has_missing_safety_requirement()
    {
        var offer = MealOffer.Create(
            MealId.New(),
            MealType.Soup);

        var missing = offer.MissingSafetyRequirements();

        var requirement = Assert.Single(missing);

        Assert.Equal(MealRequirementType.Container, requirement.Type);
        Assert.Equal(
            (int)ServingContainerType.SoupContainer,
            requirement.ItemType);
    }

    [Fact]
    public void Soup_without_spoon_has_no_missing_safety_requirement()
    {
        var offer = MealOffer.Create(
            MealId.New(),
            MealType.Soup);

        var missing = offer.MissingSafetyRequirements();

        Assert.DoesNotContain(
            missing,
            requirement =>
                requirement.Type == MealRequirementType.Utensil &&
                requirement.ItemType == (int)UtensilType.Spoon);
    }

    [Fact]
    public void Soup_without_spoon_has_missing_optional_requirement()
    {
        var offer = MealOffer.Create(
            MealId.New(),
            MealType.Soup);

        var missing = offer.MissingOptionalRequirements();

        var requirement = Assert.Single(missing);

        Assert.Equal(MealRequirementType.Utensil, requirement.Type);
        Assert.Equal(
            (int)UtensilType.Spoon,
            requirement.ItemType);
    }

    [Fact]
    public void Soup_with_container_has_no_missing_safety_requirement()
    {
        var offer = MealOffer.Create(
            MealId.New(),
            MealType.Soup);

        offer.AddContainer(ServingContainerType.SoupContainer);

        var missing = offer.MissingSafetyRequirements();

        Assert.Empty(missing);
    }

    [Fact]
    public void Soup_with_spoon_has_no_missing_optional_requirement()
    {
        var offer = MealOffer.Create(
            MealId.New(),
            MealType.Soup);

        offer.AddUtensil(UtensilType.Spoon);

        var missing = offer.MissingOptionalRequirements();

        Assert.Empty(missing);
    }
}
