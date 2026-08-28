using Marmite.Domain.Users;

namespace Marmite.UnitTests.Users;

public sealed class UserTests
{
    [Fact]
    public void Create_should_start_in_pending_verification()
    {
        var user = User.Create(UserId.New());

        Assert.Equal(
            UserStatus.PendingVerification,
            user.Status);
    }

    [Fact]
    public void Create_should_reject_empty_id()
    {
        Assert.Throws<ArgumentException>(() =>
            User.Create(UserId.Empty));
    }

    [Fact]
    public void Pending_verification_user_can_be_activated()
    {
        var user = User.Create(UserId.New());

        var result = user.Activate();

        Assert.True(result.IsSuccess);
        Assert.Equal(UserStatus.Active, user.Status);
    }

    [Fact]
    public void Active_user_can_be_suspended()
    {
        var user = User.Create(UserId.New());

        user.Activate();

        var result = user.Suspend();

        Assert.True(result.IsSuccess);
        Assert.Equal(UserStatus.Suspended, user.Status);
    }

    [Fact]
    public void Suspended_user_can_be_reactivated()
    {
        var user = User.Create(UserId.New());

        user.Activate();
        user.Suspend();

        var result = user.Activate();

        Assert.True(result.IsSuccess);
        Assert.Equal(UserStatus.Active, user.Status);
    }

    [Fact]
    public void Deactivated_user_cannot_be_activated()
    {
        var user = User.Create(UserId.New());

        user.Deactivate();

        var result = user.Activate();

        Assert.True(result.IsFailure);
        Assert.Equal(
            "User.InvalidStatusTransition",
            result.Error.Code);
    }

    [Fact]
    public void Deactivated_user_cannot_be_reactivated_from_suspended()
    {
        var user = User.Create(UserId.New());

        user.Activate();
        user.Suspend();
        user.Deactivate();

        var result = user.Activate();

        Assert.True(result.IsFailure);
        Assert.Equal(
            "User.InvalidStatusTransition",
            result.Error.Code);
    }
    [Fact]
    public void Pending_verification_user_can_be_deactivated()
    {
        var user = User.Create(UserId.New());

        var result = user.Deactivate();

        Assert.True(result.IsSuccess);
        Assert.Equal(
            UserStatus.Deactivated,
            user.Status);
    }

    [Fact]
    public void Active_user_can_be_deactivated()
    {
        var user = User.Create(UserId.New());

        user.Activate();

        var result = user.Deactivate();

        Assert.True(result.IsSuccess);
        Assert.Equal(
            UserStatus.Deactivated,
            user.Status);
    }

    [Fact]
    public void Suspended_user_can_be_deactivated()
    {
        var user = User.Create(UserId.New());

        user.Activate();
        user.Suspend();

        var result = user.Deactivate();

        Assert.True(result.IsSuccess);
        Assert.Equal(
            UserStatus.Deactivated,
            user.Status);
    }

    [Fact]
    public void Pending_verification_user_cannot_be_suspended()
    {
        var user = User.Create(UserId.New());

        var result = user.Suspend();

        Assert.True(result.IsFailure);
        Assert.Equal(
            "User.InvalidStatusTransition",
            result.Error.Code);

        Assert.Equal(
            UserStatus.PendingVerification,
            user.Status);
    }

    [Fact]
    public void Deactivated_user_cannot_be_suspended()
    {
        var user = User.Create(UserId.New());

        user.Deactivate();

        var result = user.Suspend();

        Assert.True(result.IsFailure);
        Assert.Equal(
            "User.InvalidStatusTransition",
            result.Error.Code);

        Assert.Equal(
            UserStatus.Deactivated,
            user.Status);
    }

    [Fact]
    public void Active_user_cannot_be_activated_again()
    {
        var user = User.Create(UserId.New());

        user.Activate();

        var result = user.Activate();

        Assert.True(result.IsFailure);
        Assert.Equal(
            "User.InvalidStatusTransition",
            result.Error.Code);

        Assert.Equal(
            UserStatus.Active,
            user.Status);
    }
}
