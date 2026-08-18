using Marmite.Domain.Cooks;

namespace Marmite.UnitTests.SharedKernel;

public sealed class CookStatusTransitionsTests
{
    [Theory]
    [InlineData(CookStatus.PendingValidation, CookStatus.Active)]
    [InlineData(CookStatus.PendingValidation, CookStatus.Rejected)]
    [InlineData(CookStatus.Active, CookStatus.Suspended)]
    [InlineData(CookStatus.Active, CookStatus.Deactivated)]
    [InlineData(CookStatus.Suspended, CookStatus.Active)]
    [InlineData(CookStatus.Suspended, CookStatus.Deactivated)]
    public void Allowed_transition_should_succeed(
        CookStatus current,
        CookStatus next)
    {
        var result = CookStatusTransitions.CanTransition(current, next);

        Assert.True(result.IsSuccess);
        Assert.Equal(Marmite.SharedKernel.Primitives.Error.None, result.Error);
    }

    [Theory]
    [InlineData(CookStatus.Rejected, CookStatus.Active)]
    [InlineData(CookStatus.Rejected, CookStatus.Suspended)]
    [InlineData(CookStatus.Deactivated, CookStatus.Active)]
    [InlineData(CookStatus.Deactivated, CookStatus.Suspended)]
    [InlineData(CookStatus.PendingValidation, CookStatus.Suspended)]
    [InlineData(CookStatus.Active, CookStatus.PendingValidation)]
    public void Forbidden_transition_should_fail(
        CookStatus current,
        CookStatus next)
    {
        var result = CookStatusTransitions.CanTransition(current, next);

        Assert.True(result.IsFailure);
        Assert.Equal("Cook.InvalidStatusTransition", result.Error.Code);
    }

    [Theory]
    [InlineData(CookStatus.PendingValidation)]
    [InlineData(CookStatus.Active)]
    [InlineData(CookStatus.Suspended)]
    [InlineData(CookStatus.Rejected)]
    [InlineData(CookStatus.Deactivated)]
    public void Same_status_should_succeed(CookStatus status)
    {
        var result = CookStatusTransitions.CanTransition(status, status);

        Assert.True(result.IsSuccess);
    }
}
