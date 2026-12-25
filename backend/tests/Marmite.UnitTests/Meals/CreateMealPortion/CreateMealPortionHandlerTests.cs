using Marmite.Application.Meals.CreateMealPortion;
using Marmite.Domain.Cooks;
using Marmite.Domain.Meals;
using Xunit;

namespace Marmite.UnitTests.Meals.CreateMealPortion;

public sealed class CreateMealPortionHandlerTests
{
    private readonly CreateMealPortionHandler _handler = new();

    [Fact]
    public void Handle_ShouldCreatePortion_WhenCommandIsValid()
    {
        var offer = MealOffer.Create(
            MealId.New(),
            CookId.New(),
            MealType.MainDish,
            5,
            10m);

        var portionId = MealPortionId.New();

        var result = _handler.Handle(
            new CreateMealPortionCommand(
                portionId,
                offer));

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Equal(portionId, result.Value.Id);
        Assert.Same(offer, result.Value.Offer);
        Assert.Equal(
            MealPortionStatus.Available,
            result.Value.Status);
    }

    [Fact]
    public void Handle_ShouldReturnFailure_WhenPortionIdIsEmpty()
    {
        var offer = MealOffer.Create(
            MealId.New(),
            CookId.New(),
            MealType.MainDish,
            5,
            10m);

        var result = _handler.Handle(
            new CreateMealPortionCommand(
                new MealPortionId(Guid.Empty),
                offer));

        Assert.True(result.IsFailure);
        Assert.Equal(
            "MealPortion.Invalid",
            result.Error.Code);
    }
}
