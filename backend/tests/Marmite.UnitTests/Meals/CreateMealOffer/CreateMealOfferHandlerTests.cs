using Marmite.Application.Meals;
using Marmite.Application.Meals.CreateMealOffer;
using Marmite.Domain.Cooks;
using Marmite.Domain.Meals;

namespace Marmite.UnitTests.Meals;

public sealed class CreateMealOfferHandlerTests
{
    [Fact]
    public async Task Handle_should_create_meal_offer_and_save_changes()
    {
        var repository = new FakeMealOfferRepository();
        var handler = new CreateMealOfferHandler(repository);

        var mealOfferId = MealId.New();
        var cookId = CookId.New();

        var command = new CreateMealOfferCommand(
            mealOfferId,
            cookId,
            MealType.MainDish,
            5,
            10m,
            null);

        var result = await handler.Handle(
            command,
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.NotNull(repository.AddedMealOffer);
        Assert.Equal(
            mealOfferId,
            repository.AddedMealOffer.Id);
        Assert.Equal(
            cookId,
            repository.AddedMealOffer.CookId);
        Assert.Equal(
            MealType.MainDish,
            repository.AddedMealOffer.Type);
        Assert.Equal(
            5,
            repository.AddedMealOffer.AvailableQuantity);
        Assert.True(repository.SaveChangesCalled);
    }

    private sealed class FakeMealOfferRepository : IMealOfferRepository
    {
        public MealOffer? AddedMealOffer { get; private set; }

        public bool SaveChangesCalled { get; private set; }

        public Task<MealOffer?> GetByIdAsync(
            MealId id,
            CancellationToken cancellationToken)
        {
            return Task.FromResult<MealOffer?>(null);
        }

        public Task AddAsync(
            MealOffer mealOffer,
            CancellationToken cancellationToken)
        {
            AddedMealOffer = mealOffer;

            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(
            CancellationToken cancellationToken)
        {
            SaveChangesCalled = true;

            return Task.CompletedTask;
        }
    }
}
