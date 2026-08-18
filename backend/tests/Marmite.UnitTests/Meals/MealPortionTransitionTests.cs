using Marmite.Domain.Meals;

namespace Marmite.UnitTests.Meals;

public sealed class MealPortionTransitionTests
{
    [Theory]
    [InlineData(MealPortionStatus.Available, MealPortionStatus.Reserved)]
    [InlineData(MealPortionStatus.Available, MealPortionStatus.Expired)]
    [InlineData(MealPortionStatus.Available, MealPortionStatus.Cancelled)]
    [InlineData(MealPortionStatus.Reserved, MealPortionStatus.ReadyForPickup)]
    [InlineData(MealPortionStatus.Reserved, MealPortionStatus.Expired)]
    [InlineData(MealPortionStatus.Reserved, MealPortionStatus.Cancelled)]
    [InlineData(MealPortionStatus.ReadyForPickup, MealPortionStatus.PickedUp)]
    [InlineData(MealPortionStatus.ReadyForPickup, MealPortionStatus.Expired)]
    public void IsAllowed_Should_ReturnTrue_ForAllowedTransitions(
        MealPortionStatus current,
        MealPortionStatus next)
    {
        var result = MealPortionTransition.IsAllowed(current, next);

        Assert.True(result);
    }

    [Theory]
    [InlineData(MealPortionStatus.Available, MealPortionStatus.ReadyForPickup)]
    [InlineData(MealPortionStatus.Available, MealPortionStatus.PickedUp)]
    [InlineData(MealPortionStatus.Reserved, MealPortionStatus.PickedUp)]
    [InlineData(MealPortionStatus.ReadyForPickup, MealPortionStatus.Reserved)]
    [InlineData(MealPortionStatus.PickedUp, MealPortionStatus.Available)]
    [InlineData(MealPortionStatus.PickedUp, MealPortionStatus.Reserved)]
    [InlineData(MealPortionStatus.PickedUp, MealPortionStatus.ReadyForPickup)]
    [InlineData(MealPortionStatus.PickedUp, MealPortionStatus.Expired)]
    [InlineData(MealPortionStatus.Expired, MealPortionStatus.Available)]
    [InlineData(MealPortionStatus.Expired, MealPortionStatus.Reserved)]
    [InlineData(MealPortionStatus.Cancelled, MealPortionStatus.Available)]
    [InlineData(MealPortionStatus.Cancelled, MealPortionStatus.Reserved)]
    public void IsAllowed_Should_ReturnFalse_ForForbiddenTransitions(
        MealPortionStatus current,
        MealPortionStatus next)
    {
        var result = MealPortionTransition.IsAllowed(current, next);

        Assert.False(result);
    }
}
