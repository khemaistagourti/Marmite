using Marmite.Application.Cooks;
using Marmite.Application.Cooks.SuspendCook;
using Marmite.Domain.Cooks;

namespace Marmite.UnitTests.Cooks.SuspendCook;

public sealed class SuspendCookHandlerTests
{
    [Fact]
    public async Task Handle_ShouldSuspendCook_WhenCookExistsAndIsActive()
    {
        var cook = Cook.Create(CookId.New());
        cook.Activate();

        var repository = new FakeCookRepository(cook);
        var handler = new SuspendCookHandler(repository);

        var result = await handler.Handle(
            new SuspendCookCommand(cook.Id),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(CookStatus.Suspended, cook.Status);
    }

    [Fact]
    public async Task Handle_ShouldReturnNotFound_WhenCookDoesNotExist()
    {
        var repository = new FakeCookRepository();
        var handler = new SuspendCookHandler(repository);

        var result = await handler.Handle(
            new SuspendCookCommand(CookId.New()),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("Cook.NotFound", result.Error.Code);
    }

    [Fact]
    public async Task Handle_ShouldReturnFailure_WhenCookCannotBeSuspended()
    {
        var cook = Cook.Create(CookId.New());

        var repository = new FakeCookRepository(cook);
        var handler = new SuspendCookHandler(repository);

        var result = await handler.Handle(
            new SuspendCookCommand(cook.Id),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(
            "Cook.InvalidStatusTransition",
            result.Error.Code);

        Assert.Equal(CookStatus.PendingValidation, cook.Status);
    }

    private sealed class FakeCookRepository : ICookRepository
    {
        private readonly Cook? _cook;

        public FakeCookRepository(Cook? cook = null)
        {
            _cook = cook;
        }

        public Task<Cook?> GetByIdAsync(
            CookId id,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(
                _cook?.Id == id ? _cook : null);
        }

        public Task AddAsync(
            Cook cook,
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
