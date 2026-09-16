using Marmite.Application.Meals.MarkMealPortionReadyForPickup;
using Marmite.Domain.Cooks;
using Marmite.Domain.Meals;
using Xunit;

namespace Marmite.UnitTests.Meals.MarkMealPortionReadyForPickup;

public sealed class MarkMealPortionReadyForPickupHandlerTests
{
    private readonly MarkMealPortionReadyForPickupHandler _handler = new();

    [Fact]
    public void Handle_ShouldMarkReadyForPickup_WhenPortionIsReserved()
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

        var result = _handler.Handle(
            new MarkMealPortionReadyForPickupCommand(portion));

        Assert.True(result.IsSuccess);
        Assert.Equal(
            MealPortionStatus.ReadyForPickup,
            portion.Status);
    }

    [Fact]
    public void Handle_ShouldFail_WhenPortionIsAvailable()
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
            new MarkMealPortionReadyForPickupCommand(portion));

        Assert.True(result.IsFailure);
        Assert.Equal(
            "MealPortion.InvalidTransition",
            result.Error.Code);

        Assert.Equal(
            MealPortionStatus.Available,
            portion.Status);
    }
}
