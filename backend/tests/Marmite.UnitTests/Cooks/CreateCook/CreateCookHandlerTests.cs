using Marmite.Application.Cooks;
using Marmite.Application.Cooks.CreateCook;
using Marmite.Domain.Cooks;
using Xunit;

namespace Marmite.UnitTests.Cooks.CreateCook;

public sealed class CreateCookHandlerTests
{
    [Fact]
    public async Task Handle_ShouldCreateCook_WhenCookDoesNotExist()
    {
        var repository = new FakeCookRepository();
        var handler = new CreateCookHandler(repository);
        var cookId = CookId.New();

        var result = await handler.Handle(
            new CreateCookCommand(cookId),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Equal(cookId, result.Value.Id);
        Assert.Equal(
            CookStatus.PendingValidation,
            result.Value.Status);
        Assert.Same(result.Value, repository.AddedCook);
    }

    [Fact]
    public async Task Handle_ShouldReturnAlreadyExists_WhenCookExists()
    {
        var cook = Cook.Create(CookId.New());
        var repository = new FakeCookRepository(cook);
        var handler = new CreateCookHandler(repository);

        var result = await handler.Handle(
            new CreateCookCommand(cook.Id),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(
            "Cook.AlreadyExists",
            result.Error.Code);
    }

    [Fact]
    public async Task Handle_ShouldReturnInvalidId_WhenCookIdIsEmpty()
    {
        var repository = new FakeCookRepository();
        var handler = new CreateCookHandler(repository);

        var result = await handler.Handle(
            new CreateCookCommand(CookId.Empty),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(
            "Cook.InvalidId",
            result.Error.Code);

        Assert.Null(repository.AddedCook);
    }

    private sealed class FakeCookRepository : ICookRepository
    {
        private readonly Cook? _cook;

        public Cook? AddedCook { get; private set; }

        public FakeCookRepository(Cook? cook = null)
        {
            _cook = cook;
        }

        public Task<Cook?> GetByIdAsync(
            CookId id,
            CancellationToken cancellationToken)
        {
            if (_cook?.Id == id)
            {
                return Task.FromResult<Cook?>(_cook);
            }

            return Task.FromResult<Cook?>(null);
        }

        public Task AddAsync(
            Cook cook,
            CancellationToken cancellationToken)
        {
            AddedCook = cook;
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(
            CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }
    }
}
