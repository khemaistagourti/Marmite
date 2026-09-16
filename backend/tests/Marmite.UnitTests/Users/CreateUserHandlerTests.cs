using Marmite.Application.Users;
using Marmite.Application.Users.CreateUser;
using Marmite.Domain.Users;
using Xunit;

namespace Marmite.UnitTests.Users.CreateUser;

public sealed class CreateUserHandlerTests
{
    [Fact]
    public async Task Handle_ShouldCreateUser_WhenUserDoesNotExist()
    {
        var repository = new FakeUserRepository();
        var handler = new CreateUserHandler(repository);
        var userId = UserId.New();

        var result = await handler.Handle(
            new CreateUserCommand(userId),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Equal(userId, result.Value.Id);
        Assert.Equal(
            UserStatus.PendingVerification,
            result.Value.Status);
        Assert.Same(result.Value, repository.AddedUser);
    }

    [Fact]
    public async Task Handle_ShouldReturnAlreadyExists_WhenUserExists()
    {
        var user = User.Create(UserId.New());
        var repository = new FakeUserRepository(user);
        var handler = new CreateUserHandler(repository);

        var result = await handler.Handle(
            new CreateUserCommand(user.Id),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(
            "User.AlreadyExists",
            result.Error.Code);
    }

    [Fact]
    public async Task Handle_ShouldReturnInvalidId_WhenUserIdIsEmpty()
    {
        var repository = new FakeUserRepository();
        var handler = new CreateUserHandler(repository);

        var result = await handler.Handle(
            new CreateUserCommand(UserId.Empty),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(
            "User.InvalidId",
            result.Error.Code);

        Assert.Null(repository.AddedUser);
    }

    private sealed class FakeUserRepository : IUserRepository
    {
        private readonly User? _user;

        public User? AddedUser { get; private set; }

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
            AddedUser = user;
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(
            CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }
    }
}
