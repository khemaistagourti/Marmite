using Marmite.Domain.Meals;

namespace Marmite.Application.Meals;

public interface IMealOfferRepository
{
    Task<MealOffer?> GetByIdAsync(
        MealId id,
        CancellationToken cancellationToken);

    Task SaveChangesAsync(
        CancellationToken cancellationToken);

    Task AddAsync(
    MealOffer mealOffer,
    CancellationToken cancellationToken);
}
