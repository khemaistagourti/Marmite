using Marmite.Application.Users;
using Marmite.Application.Users.DeactivateUser;
using Marmite.Domain.Users;
using Xunit;

namespace Marmite.UnitTests.Users.DeactivateUser;

public sealed class DeactivateUserHandlerTests
{
    [Fact]
    public async Task Handle_ShouldDeactivatePendingVerificationUser()
    {
        var user = User.Create(UserId.New());

        var repository = new FakeUserRepository(user);
        var handler = new DeactivateUserHandler(repository);

        var result = await handler.Handle(
            new DeactivateUserCommand(user.Id),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(
            UserStatus.Deactivated,
            user.Status);
    }

    [Fact]
    public async Task Handle_ShouldDeactivateActiveUser()
    {
        var user = User.Create(UserId.New());
        user.Activate();

        var repository = new FakeUserRepository(user);
        var handler = new DeactivateUserHandler(repository);

        var result = await handler.Handle(
            new DeactivateUserCommand(user.Id),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(
            UserStatus.Deactivated,
            user.Status);
    }

    [Fact]
    public async Task Handle_ShouldDeactivateSuspendedUser()
    {
        var user = User.Create(UserId.New());
        user.Activate();
        user.Suspend();

        var repository = new FakeUserRepository(user);
        var handler = new DeactivateUserHandler(repository);

        var result = await handler.Handle(
            new DeactivateUserCommand(user.Id),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(
            UserStatus.Deactivated,
            user.Status);
    }

    [Fact]
    public async Task Handle_ShouldReturnNotFound_WhenUserDoesNotExist()
    {
        var repository = new FakeUserRepository();
        var handler = new DeactivateUserHandler(repository);

        var result = await handler.Handle(
            new DeactivateUserCommand(UserId.New()),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(
            "User.NotFound",
            result.Error.Code);
    }

    [Fact]
    public async Task Handle_ShouldReturnInvalidStatusTransition_WhenUserIsAlreadyDeactivated()
    {
        var user = User.Create(UserId.New());
        user.Deactivate();

        var repository = new FakeUserRepository(user);
        var handler = new DeactivateUserHandler(repository);

        var result = await handler.Handle(
            new DeactivateUserCommand(user.Id),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(
            "User.InvalidStatusTransition",
            result.Error.Code);

        Assert.Equal(
            UserStatus.Deactivated,
            user.Status);
    }

    private sealed class FakeUserRepository : IUserRepository
    {
        private readonly User? _user;

        public FakeUserRepository(User? user = null)
        {
            _user = user;
        }

        public Task<User?> GetByIdAsync(
            UserId id,
            CancellationToken cancellationToken)
        {
            if (_user?.Id == id)
            {
                return Task.FromResult<User?>(_user);
            }

            return Task.FromResult<User?>(null);
        }

        public Task AddAsync(
            User user,
            CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(
            CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }
    }
}
