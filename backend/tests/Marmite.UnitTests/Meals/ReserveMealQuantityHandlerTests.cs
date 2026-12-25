using Marmite.Application.Meals;
using Marmite.Application.Meals.ReserveMealQuantity;
using Marmite.Domain.Cooks;
using Marmite.Domain.Meals;

namespace Marmite.UnitTests.Meals;

public sealed class ReserveMealQuantityHandlerTests
{
    [Fact]
    public async Task Handle_should_return_not_found_when_meal_offer_does_not_exist()
    {
        var repository = new FakeMealOfferRepository();
        var handler = new ReserveMealQuantityHandler(repository);

        var command = new ReserveMealQuantityCommand(
            MealId.New(),
            2);

        var result = await handler.Handle(
            command,
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(
            "MealOffer.NotFound",
            result.Error.Code);

        Assert.False(repository.SaveChangesCalled);
    }

    [Fact]
    public async Task Handle_should_reserve_quantity_and_save_changes()
    {
        var mealOffer = MealOffer.Create(
            MealId.New(),
            CookId.New(),
            MealType.MainDish,
            5,
            10m);

        var repository = new FakeMealOfferRepository(mealOffer);
        var handler = new ReserveMealQuantityHandler(repository);

        var command = new ReserveMealQuantityCommand(
            mealOffer.Id,
            2);

        var result = await handler.Handle(
            command,
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(3, mealOffer.AvailableQuantity);
        Assert.True(repository.SaveChangesCalled);
    }



    [Fact]
    public async Task Handle_should_return_insufficient_quantity_and_not_save_changes()
    {
        var mealOffer = MealOffer.Create(
            MealId.New(),
            CookId.New(),
            MealType.MainDish,
            2,
            10m);

        var repository = new FakeMealOfferRepository(mealOffer);
        var handler = new ReserveMealQuantityHandler(repository);

        var command = new ReserveMealQuantityCommand(
            mealOffer.Id,
            5);

        var result = await handler.Handle(
            command,
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(
            "MealOffer.InsufficientQuantity",
            result.Error.Code);

        Assert.Equal(2, mealOffer.AvailableQuantity);
        Assert.False(repository.SaveChangesCalled);
    }

    private sealed class FakeMealOfferRepository : IMealOfferRepository
    {
        private readonly MealOffer? _mealOffer;

        public FakeMealOfferRepository(MealOffer? mealOffer = null)
        {
            _mealOffer = mealOffer;
        }

        public bool SaveChangesCalled { get; private set; }

        public Task<MealOffer?> GetByIdAsync(
            MealId id,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(
                _mealOffer?.Id == id
                    ? _mealOffer
                    : null);
        }

        public Task SaveChangesAsync(
            CancellationToken cancellationToken)
        {
            SaveChangesCalled = true;

            return Task.CompletedTask;
        }

        public Task AddAsync(
            MealOffer mealOffer,
            CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }
    }
}
