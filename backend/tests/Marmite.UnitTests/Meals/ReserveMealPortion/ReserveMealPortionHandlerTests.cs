using Marmite.Application.Meals.ReserveMealPortion;
using Marmite.Domain.Cooks;
using Marmite.Domain.Meals;
using Xunit;

namespace Marmite.UnitTests.Meals.ReserveMealPortion;

public sealed class ReserveMealPortionHandlerTests
{
    private readonly ReserveMealPortionHandler _handler = new();

    [Fact]
    public void Handle_ShouldReservePortion_WhenSafetyRequirementsAreProvided()
    {
        var offer = MealOffer.Create(
            MealId.New(),
            CookId.New(),
            MealType.MainDish,
            5);

        offer.AddContainer(ServingContainerType.FoodBox);

        var portion = MealPortion.Create(
            MealPortionId.New(),
            offer);

        var result = _handler.Handle(
            new ReserveMealPortionCommand(portion));

        Assert.True(result.IsSuccess);
        Assert.Equal(
            MealPortionStatus.Reserved,
            portion.Status);
        Assert.Equal(4, offer.AvailableQuantity);
    }

    [Fact]
    public void Handle_ShouldFail_WhenSafetyRequirementsAreMissing()
    {
        var offer = MealOffer.Create(
            MealId.New(),
            CookId.New(),
            MealType.MainDish,
            5);

        var portion = MealPortion.Create(
            MealPortionId.New(),
            offer);

        var result = _handler.Handle(
            new ReserveMealPortionCommand(portion));

        Assert.True(result.IsFailure);
        Assert.Equal(
            "MealPortion.MissingSafetyRequirements",
            result.Error.Code);

        Assert.Equal(
            MealPortionStatus.Available,
            portion.Status);

        Assert.Equal(5, offer.AvailableQuantity);
    }

    [Fact]
    public void Handle_ShouldFail_WhenQuantityIsUnavailable()
    {
        var offer = MealOffer.Create(
            MealId.New(),
            CookId.New(),
            MealType.MainDish,
            1);

        offer.AddContainer(ServingContainerType.FoodBox);

        var portion = MealPortion.Create(
            MealPortionId.New(),
            offer);

        Assert.True(portion.Reserve().IsSuccess);

        var secondPortion = MealPortion.Create(
            MealPortionId.New(),
            offer);

        var result = _handler.Handle(
            new ReserveMealPortionCommand(secondPortion));

        Assert.True(result.IsFailure);
        Assert.Equal(
            "MealOffer.NoAvailableQuantity",
            result.Error.Code);

        Assert.Equal(
            MealPortionStatus.Available,
            secondPortion.Status);
    }
}