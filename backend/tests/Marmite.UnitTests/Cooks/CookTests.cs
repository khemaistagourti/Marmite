using Marmite.Domain.Cooks;

namespace Marmite.UnitTests.Cooks;

public sealed class CookTests
{
    [Fact]
    public void Create_should_start_in_pending_validation()
    {
        var cook = Cook.Create(CookId.New());

        Assert.Equal(CookStatus.PendingValidation, cook.Status);
    }

    [Fact]
    public void Pending_validation_cook_can_be_activated()
    {
        var cook = Cook.Create(CookId.New());

        var result = cook.Activate();

        Assert.True(result.IsSuccess);
        Assert.Equal(CookStatus.Active, cook.Status);
    }

    [Fact]
    public void Pending_validation_cook_can_be_rejected()
    {
        var cook = Cook.Create(CookId.New());

        var result = cook.Reject();

        Assert.True(result.IsSuccess);
        Assert.Equal(CookStatus.Rejected, cook.Status);
    }

    [Fact]
    public void Active_cook_can_be_suspended()
    {
        var cook = Cook.Create(CookId.New());

        cook.Activate();

        var result = cook.Suspend();

        Assert.True(result.IsSuccess);
        Assert.Equal(CookStatus.Suspended, cook.Status);
    }

    [Fact]
    public void Suspended_cook_can_be_reactivated()
    {
        var cook = Cook.Create(CookId.New());

        cook.Activate();
        cook.Suspend();

        var result = cook.Activate();

        Assert.True(result.IsSuccess);
        Assert.Equal(CookStatus.Active, cook.Status);
    }

    [Fact]
    public void Rejected_cook_cannot_be_activated()
    {
        var cook = Cook.Create(CookId.New());

        cook.Reject();

        var result = cook.Activate();

        Assert.True(result.IsFailure);
        Assert.Equal(
            "Cook.InvalidStatusTransition",
            result.Error.Code);

        Assert.Equal(CookStatus.Rejected, cook.Status);
    }

    [Fact]
    public void Deactivated_cook_cannot_be_activated()
    {
        var cook = Cook.Create(CookId.New());

        cook.Activate();
        cook.Deactivate();

        var result = cook.Activate();

        Assert.True(result.IsFailure);
        Assert.Equal(
            "Cook.InvalidStatusTransition",
            result.Error.Code);

        Assert.Equal(CookStatus.Deactivated, cook.Status);
    }
    [Fact]
    public void Rejected_cook_cannot_be_deactivated()
    {
        var cook = Cook.Create(CookId.New());

        cook.Reject();

        var result = cook.Deactivate();

        Assert.True(result.IsFailure);
        Assert.Equal(
            "Cook.InvalidStatusTransition",
            result.Error.Code);

        Assert.Equal(
            CookStatus.Rejected,
            cook.Status);
    }
    [Fact]
    public void Suspended_cook_can_be_deactivated()
    {
        var cook = Cook.Create(CookId.New());

        cook.Activate();
        cook.Suspend();

        var result = cook.Deactivate();

        Assert.True(result.IsSuccess);
        Assert.Equal(
            CookStatus.Deactivated,
            cook.Status);
    }
    [Fact]
    public void Create_should_reject_empty_id()
    {
        Assert.Throws<ArgumentException>(() =>
            Cook.Create(CookId.Empty));
    }
}
