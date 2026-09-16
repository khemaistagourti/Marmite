using Marmite.Domain.Cooks;
using Marmite.Domain.Meals;

namespace Marmite.UnitTests.Meals;

public sealed class MealPortionTests
{
    [Fact]
    public void Create_should_start_as_available()
    {
        var offer = MealOffer.Create(
            MealId.New(),
            CookId.New(),
            MealType.MainDish,
            1,
            10m);

        var portion = MealPortion.Create(
            MealPortionId.New(),
            offer);

        Assert.Equal(
            MealPortionStatus.Available,
            portion.Status);
    }

    [Fact]
    public void Reserve_should_move_available_portion_to_reserved()
    {
        var offer = MealOffer.Create(
            MealId.New(),
            CookId.New(),
            MealType.MainDish,
            1,
            10m);
        offer.AddContainer(ServingContainerType.FoodBox);

        var portion = MealPortion.Create(
            MealPortionId.New(),
            offer);

        var result = portion.Reserve();

        Assert.True(result.IsSuccess);
        Assert.Equal(
            MealPortionStatus.Reserved,
            portion.Status);
    }
    [Fact]
    public void Reserve_should_decrease_available_quantity()
    {
        var offer = MealOffer.Create(
            MealId.New(),
            CookId.New(),
            MealType.MainDish,
            1,
            10m);

        offer.AddContainer(ServingContainerType.FoodBox);

        var portion = MealPortion.Create(
            MealPortionId.New(),
            offer);

        var result = portion.Reserve();

        Assert.True(result.IsSuccess);
        Assert.Equal(0, offer.AvailableQuantity);
    }
    [Fact]
    public void PickedUp_should_not_be_allowed_before_ready()
    {
        var offer = MealOffer.Create(
            MealId.New(),
            CookId.New(),
            MealType.MainDish,
            1,
            10m);

        var portion = MealPortion.Create(
            MealPortionId.New(),
            offer);

        var result = portion.MarkPickedUp();

        Assert.True(result.IsFailure);
        Assert.Equal(
            MealPortionStatus.Available,
            portion.Status);
    }

    [Fact]
    public void Cancel_should_be_allowed_when_reserved()
    {
        var offer = MealOffer.Create(
            MealId.New(),
            CookId.New(),
            MealType.MainDish,
            1,
            10m);
        offer.AddContainer(ServingContainerType.FoodBox);
        var portion = MealPortion.Create(
            MealPortionId.New(),
            offer);

        portion.Reserve();

        var result = portion.Cancel();

        Assert.True(result.IsSuccess);
        Assert.Equal(
            MealPortionStatus.Cancelled,
            portion.Status);
    }

    [Fact]
    public void ReadyForPickup_should_move_reserved_portion_to_ready()
    {
        var offer = MealOffer.Create(
            MealId.New(),
            CookId.New(),
            MealType.MainDish,
            1,
            10m);
        offer.AddContainer(ServingContainerType.FoodBox);
        var portion = MealPortion.Create(
            MealPortionId.New(),
            offer);

        portion.Reserve();

        var result = portion.MarkReadyForPickup();

        Assert.True(result.IsSuccess);
        Assert.Equal(
            MealPortionStatus.ReadyForPickup,
            portion.Status);
    }

    [Fact]
    public void PickedUp_should_move_ready_portion_to_picked_up()
    {
        var offer = MealOffer.Create(
            MealId.New(),
            CookId.New(),
            MealType.MainDish,
            1,
            10m);
        offer.AddContainer(ServingContainerType.FoodBox);
        var portion = MealPortion.Create(
            MealPortionId.New(),
            offer);

        portion.Reserve();
        portion.MarkReadyForPickup();

        var result = portion.MarkPickedUp();

        Assert.True(result.IsSuccess);
        Assert.Equal(
            MealPortionStatus.PickedUp,
            portion.Status);
    }

    [Fact]
    public void Expire_should_be_allowed_when_available()
    {
        var offer = MealOffer.Create(
            MealId.New(),
            CookId.New(),
            MealType.MainDish,
            1,
            10m);
        offer.AddContainer(ServingContainerType.FoodBox);
        var portion = MealPortion.Create(
            MealPortionId.New(),
            offer);

        var result = portion.Expire();

        Assert.True(result.IsSuccess);
        Assert.Equal(
            MealPortionStatus.Expired,
            portion.Status);
    }

    [Fact]
    public void Expire_should_be_allowed_when_reserved()
    {
        var offer = MealOffer.Create(
            MealId.New(),
            CookId.New(),
            MealType.MainDish,
            1,
            10m);
        offer.AddContainer(ServingContainerType.FoodBox);

        var portion = MealPortion.Create(
            MealPortionId.New(),
            offer);

        portion.Reserve();

        var result = portion.Expire();

        Assert.True(result.IsSuccess);
        Assert.Equal(
            MealPortionStatus.Expired,
            portion.Status);
    }

    [Fact]
    public void Soup_with_container_but_without_spoon_has_only_optional_requirement_missing()
    {
        var offer = MealOffer.Create(
            MealId.New(),
            CookId.New(),
            MealType.Soup,
            1,
            10m);

        offer.AddContainer(ServingContainerType.SoupContainer);

        var missing = offer.MissingRequirements();

        var requirement = Assert.Single(missing);

        Assert.Equal(MealRequirementType.Utensil, requirement.Type);
        Assert.Equal(
            (int)UtensilType.Spoon,
            requirement.ItemType);
        Assert.False(requirement.IsSafetyCritical);
    }
    [Fact]
    public void Portion_with_missing_safety_requirement_cannot_be_reserved()
    {
        var offer = MealOffer.Create(
            MealId.New(),
            CookId.New(),
            MealType.Soup,
            1,
            10m);

        var portion = MealPortion.Create(
            MealPortionId.New(),
            offer);

        var result = portion.Reserve();

        Assert.True(result.IsFailure);
        Assert.Equal(
            "MealPortion.MissingSafetyRequirements",
            result.Error.Code);

        Assert.Equal(
            MealPortionStatus.Available,
            portion.Status);
    }

    [Fact]
    public void Soup_with_spoon_has_no_missing_optional_requirement()
    {
        var offer = MealOffer.Create(
            MealId.New(),
            CookId.New(),
            MealType.Soup,
            1,
            10m);

        offer.AddUtensil(UtensilType.Spoon);

        var missing = offer.MissingOptionalRequirements();

        Assert.Empty(missing);
    }

    [Fact]
    public void Soup_with_container_and_spoon_has_no_missing_requirements()
    {
        var offer = MealOffer.Create(
            MealId.New(),
            CookId.New(),
            MealType.Soup,
            1,
            10m);

        offer.AddContainer(ServingContainerType.SoupContainer);
        offer.AddUtensil(UtensilType.Spoon);

        var missing = offer.MissingRequirements();

        Assert.Empty(missing);
    }
    [Fact]
    public void Reserve_should_fail_when_no_quantity_is_available()
    {
        var offer = MealOffer.Create(
            MealId.New(),
            CookId.New(),
            MealType.MainDish,
            1,
            10m);

        offer.AddContainer(ServingContainerType.FoodBox);

        var firstPortion = MealPortion.Create(
            MealPortionId.New(),
            offer);

        var secondPortion = MealPortion.Create(
            MealPortionId.New(),
            offer);

        var firstResult = firstPortion.Reserve();
        var secondResult = secondPortion.Reserve();

        Assert.True(firstResult.IsSuccess);
        Assert.True(secondResult.IsFailure);

        Assert.Equal(
            "MealOffer.NoAvailableQuantity",
            secondResult.Error.Code);

        Assert.Equal(
            MealPortionStatus.Available,
            secondPortion.Status);

        Assert.Equal(0, offer.AvailableQuantity);
    }
    [Fact]
    public void Cancel_should_not_be_allowed_when_picked_up()
    {
        var offer = MealOffer.Create(
            MealId.New(),
            CookId.New(),
            MealType.MainDish,
            1,
            10m);

        offer.AddContainer(ServingContainerType.FoodBox);

        var portion = MealPortion.Create(
            MealPortionId.New(),
            offer);

        portion.Reserve();
        portion.MarkReadyForPickup();
        portion.MarkPickedUp();

        var result = portion.Cancel();

        Assert.True(result.IsFailure);
        Assert.Equal(
            MealPortionStatus.PickedUp,
            portion.Status);
    }
    [Fact]
    public void Reserve_should_not_be_allowed_when_cancelled()
    {
        var offer = MealOffer.Create(
            MealId.New(),
            CookId.New(),
            MealType.MainDish,
            1,
            10m);

        var portion = MealPortion.Create(
            MealPortionId.New(),
            offer);

        portion.Cancel();

        var result = portion.Reserve();

        Assert.True(result.IsFailure);
        Assert.Equal(
            MealPortionStatus.Cancelled,
            portion.Status);
    }

    [Fact]
    public void Cancel_should_release_reserved_quantity()
    {
        var offer = MealOffer.Create(
            MealId.New(),
            CookId.New(),
            MealType.MainDish,
            3,
            10m);

        offer.AddContainer(ServingContainerType.FoodBox);

        var portion = MealPortion.Create(
            MealPortionId.New(),
            offer);

        Assert.True(portion.Reserve().IsSuccess);
        Assert.Equal(2, offer.AvailableQuantity);

        var result = portion.Cancel();

        Assert.True(result.IsSuccess);
        Assert.Equal(
            MealPortionStatus.Cancelled,
            portion.Status);
        Assert.Equal(3, offer.AvailableQuantity);
    }

    [Fact]
    public void Cancel_should_not_release_quantity_when_portion_was_available()
    {
        var offer = MealOffer.Create(
            MealId.New(),
            CookId.New(),
            MealType.MainDish,
            3,
            10m);

        var portion = MealPortion.Create(
            MealPortionId.New(),
            offer);

        var result = portion.Cancel();

        Assert.True(result.IsSuccess);
        Assert.Equal(
            MealPortionStatus.Cancelled,
            portion.Status);
        Assert.Equal(3, offer.AvailableQuantity);
    }
}
