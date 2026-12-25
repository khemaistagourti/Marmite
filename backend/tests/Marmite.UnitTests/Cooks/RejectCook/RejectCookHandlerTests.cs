using Marmite.Application.Cooks;
using Marmite.Application.Cooks.RejectCook;
using Marmite.Domain.Cooks;

namespace Marmite.UnitTests.Cooks.RejectCook;

public sealed class RejectCookHandlerTests
{
    [Fact]
    public async Task Handle_ShouldRejectCook_WhenCookExistsAndIsPendingValidation()
    {
        var cook = Cook.Create(CookId.New());

        var repository = new FakeCookRepository(cook);
        var handler = new RejectCookHandler(repository);

        var result = await handler.Handle(
            new RejectCookCommand(cook.Id),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(CookStatus.Rejected, cook.Status);
    }

    [Fact]
    public async Task Handle_ShouldReturnNotFound_WhenCookDoesNotExist()
    {
        var repository = new FakeCookRepository();
        var handler = new RejectCookHandler(repository);

        var result = await handler.Handle(
            new RejectCookCommand(CookId.New()),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("Cook.NotFound", result.Error.Code);
    }

    [Fact]
    public async Task Handle_ShouldReturnFailure_WhenCookCannotBeRejected()
    {
        var cook = Cook.Create(CookId.New());
        cook.Activate();

        var repository = new FakeCookRepository(cook);
        var handler = new RejectCookHandler(repository);

        var result = await handler.Handle(
            new RejectCookCommand(cook.Id),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(
            "Cook.InvalidStatusTransition",
            result.Error.Code);

        Assert.Equal(CookStatus.Active, cook.Status);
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
