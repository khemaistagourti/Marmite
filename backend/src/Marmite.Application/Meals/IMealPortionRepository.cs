using Marmite.Domain.Meals;

namespace Marmite.Application.Meals;

public interface IMealPortionRepository
{
    Task<MealPortion?> GetByIdAsync(
        MealPortionId id,
        CancellationToken cancellationToken);

    Task AddAsync(
        MealPortion portion,
        CancellationToken cancellationToken);

    Task SaveChangesAsync(
        CancellationToken cancellationToken);
}
