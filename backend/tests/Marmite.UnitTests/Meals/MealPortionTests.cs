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
            MealType.MainDish);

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
            MealType.MainDish);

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
    public void PickedUp_should_not_be_allowed_before_ready()
    {
        var offer = MealOffer.Create(
            MealId.New(),
            CookId.New(),
            MealType.MainDish);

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
            MealType.MainDish);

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
            MealType.MainDish);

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
            MealType.MainDish);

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
            MealType.MainDish);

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
            MealType.MainDish);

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
            MealType.Soup);

        offer.AddContainer(ServingContainerType.SoupContainer);

        var missing = offer.MissingRequirements();

        var requirement = Assert.Single(missing);

        Assert.Equal(MealRequirementType.Utensil, requirement.Type);
        Assert.Equal(
            (int)UtensilType.Spoon,
            requirement.ItemType);
        Assert.False(requirement.IsSafetyCritical);
    }
}
