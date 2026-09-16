using Marmite.Application.Users;
using Marmite.Application.Users.ActivateUser;
using Marmite.Domain.Users;
using Xunit;

namespace Marmite.UnitTests.Users.ActivateUser;

public sealed class ActivateUserHandlerTests
{
    [Fact]
    public async Task Handle_ShouldActivatePendingUser()
    {
        var user = User.Create(UserId.New());
        var repository = new FakeUserRepository(user);
        var handler = new ActivateUserHandler(repository);

        var result = await handler.Handle(
            new ActivateUserCommand(user.Id),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(
            UserStatus.Active,
            user.Status);
    }

    [Fact]
    public async Task Handle_ShouldReturnNotFound_WhenUserDoesNotExist()
    {
        var repository = new FakeUserRepository();
        var handler = new ActivateUserHandler(repository);

        var result = await handler.Handle(
            new ActivateUserCommand(UserId.New()),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(
            "User.NotFound",
            result.Error.Code);
    }

    [Fact]
    public async Task Handle_ShouldReturnInvalidStatusTransition_WhenUserIsDeactivated()
    {
        var user = User.Create(UserId.New());
        user.Deactivate();

        var repository = new FakeUserRepository(user);
        var handler = new ActivateUserHandler(repository);

        var result = await handler.Handle(
            new ActivateUserCommand(user.Id),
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
