using Marmite.Application.Meals.PickupMealPortion;
using Marmite.Domain.Cooks;
using Marmite.Domain.Meals;
using Xunit;

namespace Marmite.UnitTests.Meals.PickupMealPortion;

public sealed class PickupMealPortionHandlerTests
{
    private readonly PickupMealPortionHandler _handler = new();

    [Fact]
    public void Handle_ShouldMarkPickedUp_WhenPortionIsReadyForPickup()
    {
        var offer = MealOffer.Create(
            MealId.New(),
            CookId.New(),
            MealType.MainDish,
            5,
            10m);

        offer.AddContainer(ServingContainerType.FoodBox);

        var portion = MealPortion.Create(
            MealPortionId.New(),
            offer);

        Assert.True(portion.Reserve().IsSuccess);
        Assert.True(portion.MarkReadyForPickup().IsSuccess);

        var result = _handler.Handle(
            new PickupMealPortionCommand(portion));

        Assert.True(result.IsSuccess);
        Assert.Equal(
            MealPortionStatus.PickedUp,
            portion.Status);
    }

    [Fact]
    public void Handle_ShouldFail_WhenPortionIsNotReadyForPickup()
    {
        var offer = MealOffer.Create(
            MealId.New(),
            CookId.New(),
            MealType.MainDish,
            5,
            10m);

        var portion = MealPortion.Create(
            MealPortionId.New(),
            offer);

        var result = _handler.Handle(
            new PickupMealPortionCommand(portion));

        Assert.True(result.IsFailure);
        Assert.Equal(
            "MealPortion.InvalidTransition",
            result.Error.Code);

        Assert.Equal(
            MealPortionStatus.Available,
            portion.Status);
    }
}
