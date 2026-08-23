using Marmite.Application.Cooks;
using Marmite.Application.Cooks.ActivateCook;
using Marmite.Domain.Cooks;
using Marmite.SharedKernel.Primitives;

namespace Marmite.UnitTests.Cooks.ActivateCook;

public sealed class ActivateCookHandlerTests
{
    [Fact]
    public async Task Handle_ShouldActivateCook_WhenCookExists()
    {
        var cook = Cook.Create(CookId.New());
        var repository = new FakeCookRepository(cook);
        var handler = new ActivateCookHandler(repository);

        var result = await handler.Handle(
            new ActivateCookCommand(cook.Id),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(CookStatus.Active, cook.Status);
    }

    [Fact]
    public async Task Handle_ShouldReturnNotFound_WhenCookDoesNotExist()
    {
        var repository = new FakeCookRepository();
        var handler = new ActivateCookHandler(repository);
        var cookId = CookId.New();

        var result = await handler.Handle(
            new ActivateCookCommand(cookId),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("Cook.NotFound", result.Error.Code);
    }

    [Fact]
    public async Task Handle_ShouldReturnFailure_WhenCookCannotBeActivated()
    {
        var cook = Cook.Create(CookId.New());
        cook.Reject();

        var repository = new FakeCookRepository(cook);
        var handler = new ActivateCookHandler(repository);

        var result = await handler.Handle(
            new ActivateCookCommand(cook.Id),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(
            "Cook.InvalidStatusTransition",
            result.Error.Code);

        Assert.Equal(CookStatus.Rejected, cook.Status);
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
