using Marmite.Application.Cooks;
using Marmite.Application.Meals.ReserveMealPortion;
using Marmite.Domain.Cooks;
using Marmite.Domain.Meals;
using Marmite.SharedKernel.Primitives;
using Xunit;

namespace Marmite.UnitTests.Meals.ReserveMealPortion;

public sealed class ReserveMealPortionHandlerTests
{
    [Fact]
    public async Task Handle_ShouldReservePortion_WhenSafetyRequirementsAreProvided()
    {
        var offer = MealOffer.Create(
            MealId.New(),
            CookId.New(),
            MealType.MainDish,
            5,
            10m);

        offer.AddContainer(ServingContainerType.FoodBox);

        var portion = MealPortion.Create(
            MealPortionId.New(),
            offer);

        var cookRepository = new FakeCookRepository(
            Cook.Create(offer.CookId));

        var handler = new ReserveMealPortionHandler(cookRepository);

        var result = await handler.Handle(
            new ReserveMealPortionCommand(portion),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(MealPortionStatus.Reserved, portion.Status);
        Assert.Equal(4, offer.AvailableQuantity);
    }

    [Fact]
    public async Task Handle_ShouldFail_WhenSafetyRequirementsAreMissing()
    {
        var offer = MealOffer.Create(
            MealId.New(),
            CookId.New(),
            MealType.MainDish,
            5,
            10m);

        var portion = MealPortion.Create(
            MealPortionId.New(),
            offer);

        var cookRepository = new FakeCookRepository(
            Cook.Create(offer.CookId));

        var handler = new ReserveMealPortionHandler(cookRepository);

        var result = await handler.Handle(
            new ReserveMealPortionCommand(portion),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(
            "MealPortion.MissingSafetyRequirements",
            result.Error.Code);

        Assert.Equal(MealPortionStatus.Available, portion.Status);
        Assert.Equal(5, offer.AvailableQuantity);
    }

    [Fact]
    public async Task Handle_ShouldFail_WhenQuantityIsUnavailable()
    {
        var offer = MealOffer.Create(
            MealId.New(),
            CookId.New(),
            MealType.MainDish,
            1,
            10m);

        offer.AddContainer(ServingContainerType.FoodBox);

        var portion = MealPortion.Create(
            MealPortionId.New(),
            offer);

        var cookRepository = new FakeCookRepository(
            Cook.Create(offer.CookId));

        var handler = new ReserveMealPortionHandler(cookRepository);

        Assert.True(portion.Reserve().IsSuccess);

        var secondPortion = MealPortion.Create(
            MealPortionId.New(),
            offer);

        var result = await handler.Handle(
            new ReserveMealPortionCommand(secondPortion),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(
            "MealOffer.NoAvailableQuantity",
            result.Error.Code);

        Assert.Equal(
            MealPortionStatus.Available,
            secondPortion.Status);
    }

    [Fact]
    public async Task Handle_ShouldFail_WhenCookIsSuspended()
    {
        var offer = MealOffer.Create(
            MealId.New(),
            CookId.New(),
            MealType.MainDish,
            5,
            10m);

        offer.AddContainer(ServingContainerType.FoodBox);

        var cook = Cook.Create(offer.CookId);
        Assert.True(cook.Activate().IsSuccess);
        Assert.True(cook.Suspend().IsSuccess);

        var portion = MealPortion.Create(
            MealPortionId.New(),
            offer);

        var cookRepository = new FakeCookRepository(cook);
        var handler = new ReserveMealPortionHandler(cookRepository);

        var result = await handler.Handle(
            new ReserveMealPortionCommand(portion),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(
            "MealOffer.SuspendedCook",
            result.Error.Code);

        Assert.Equal(MealPortionStatus.Available, portion.Status);
        Assert.Equal(5, offer.AvailableQuantity);
    }

    private sealed class FakeCookRepository : ICookRepository
    {
        private readonly Cook _cook;

        public FakeCookRepository(Cook cook)
        {
            _cook = cook;
        }

        public Task<Cook?> GetByIdAsync(
            CookId id,
            CancellationToken cancellationToken)
        {
            return Task.FromResult<Cook?>(
                _cook.Id == id ? _cook : null);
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
