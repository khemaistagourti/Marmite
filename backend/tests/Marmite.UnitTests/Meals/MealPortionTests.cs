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
}
