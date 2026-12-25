using Marmite.Domain.Cooks;
using Marmite.Domain.Meals;

namespace Marmite.UnitTests.Meals;

public sealed class MealOfferTests
{
    [Fact]
    public void Soup_without_container_has_missing_safety_requirement()
    {
        var offer = MealOffer.Create(
            MealId.New(),
            CookId.New(),
            MealType.Soup,
            2,
            10m);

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
            CookId.New(),
            MealType.Soup,
            2,
            10m);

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
            CookId.New(),
            MealType.Soup,
            2,
            10m);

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
            CookId.New(),
            MealType.Soup,
            2,
            10m);

        offer.AddContainer(ServingContainerType.SoupContainer);

        var missing = offer.MissingSafetyRequirements();

        Assert.Empty(missing);
    }

    [Fact]
    public void Soup_with_spoon_has_no_missing_optional_requirement()
    {
        var offer = MealOffer.Create(
            MealId.New(),
            CookId.New(),
            MealType.Soup,
            2,
            10m);

        offer.AddUtensil(UtensilType.Spoon);

        var missing = offer.MissingOptionalRequirements();

        Assert.Empty(missing);
    }

    [Fact]
    public void Create_should_assign_cook()
    {
        var cookId = CookId.New();

        var offer = MealOffer.Create(
            MealId.New(),
            cookId,
            MealType.MainDish,
            2,
            10m);

        Assert.Equal(cookId, offer.CookId);
    }

    [Fact]
    public void Create_should_reject_empty_cook_id()
    {
        Assert.Throws<ArgumentException>(() =>
            MealOffer.Create(
                MealId.New(),
                CookId.Empty,
                MealType.MainDish,
                2,
                10m));
    }

    [Fact]
    public void Create_should_assign_available_quantity()
    {
        var offer = MealOffer.Create(
            MealId.New(),
            CookId.New(),
            MealType.MainDish,
            2,
            10m);

        Assert.Equal(2, offer.AvailableQuantity);
    }

    [Fact]
    public void Create_should_reject_zero_available_quantity()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            MealOffer.Create(
                MealId.New(),
                CookId.New(),
                MealType.MainDish,
                0,
                10m));
    }

    [Fact]
    public void Create_should_reject_negative_available_quantity()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            MealOffer.Create(
                MealId.New(),
                CookId.New(),
                MealType.MainDish,
                -1,
                10m));
    }

    [Fact]
    public void Safety_critical_requirement_cannot_be_taken_over_by_customer()
    {
        var offer = MealOffer.Create(
            MealId.New(),
            CookId.New(),
            MealType.Soup,
            2,
            10m);

        var missing = offer.MissingSafetyRequirements();

        var requirement = Assert.Single(missing);

        Assert.True(requirement.IsSafetyCritical);
    }

    [Fact]
    public void Create_should_set_available_quantity()
    {
        var offer = MealOffer.Create(
            MealId.New(),
            CookId.New(),
            MealType.MainDish,
            2,
            10m);

        Assert.Equal(2, offer.AvailableQuantity);
    }

    [Fact]
    public void ReserveQuantity_should_reduce_available_quantity()
    {
        var offer = MealOffer.Create(
            MealId.New(),
            CookId.New(),
            MealType.MainDish,
            5,
            10m);

        var result = offer.ReserveQuantity(2);

        Assert.True(result.IsSuccess);
        Assert.Equal(3, offer.AvailableQuantity);
    }

    [Fact]
    public void ReserveQuantity_should_fail_when_quantity_exceeds_available_quantity()
    {
        var offer = MealOffer.Create(
            MealId.New(),
            CookId.New(),
            MealType.MainDish,
            2,
            10m);

        var result = offer.ReserveQuantity(3);

        Assert.True(result.IsFailure);
        Assert.Equal(
            "MealOffer.InsufficientQuantity",
            result.Error.Code);

        Assert.Equal(2, offer.AvailableQuantity);
    }

    [Fact]
    public void ReserveQuantity_should_reject_non_positive_quantity()
    {
        var offer = MealOffer.Create(
            MealId.New(),
            CookId.New(),
            MealType.MainDish,
            2,
            10m);

        var result = offer.ReserveQuantity(0);

        Assert.True(result.IsFailure);
        Assert.Equal(
            "MealOffer.InvalidQuantity",
            result.Error.Code);

        Assert.Equal(2, offer.AvailableQuantity);
    }

    [Fact]
    public void Create_should_assign_price()
    {
        var offer = MealOffer.Create(
            MealId.New(),
            CookId.New(),
            MealType.MainDish,
            2,
            12.50m);

        Assert.Equal(12.50m, offer.Price);
    }

    [Fact]
    public void Create_should_reject_non_positive_price()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            MealOffer.Create(
                MealId.New(),
                CookId.New(),
                MealType.MainDish,
                2,
                0m));
    }

    [Fact]
    public void Create_should_accept_minimum_positive_price()
    {
        // BR-221: Marmite must not impose an artificially low price minimum.
        // A seller must be able to set any positive price, including the minimum valid 0.01m.
        var offer = MealOffer.Create(
            MealId.New(),
            CookId.New(),
            MealType.MainDish,
            2,
            0.01m);

        Assert.Equal(0.01m, offer.Price);
    }
}
