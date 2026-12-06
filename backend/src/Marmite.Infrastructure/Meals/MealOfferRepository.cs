using Marmite.Application.Meals;
using Marmite.Domain.Cooks;
using Marmite.Domain.Meals;
using Marmite.Persistence.Database;
using Microsoft.EntityFrameworkCore;

namespace Marmite.Infrastructure.Meals;

public sealed class MealOfferRepository : IMealOfferRepository, IMealOfferQueries
{
    private readonly MarmiteDbContext _dbContext;

    public MealOfferRepository(MarmiteDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<MealOffer?> GetByIdAsync(
        MealId id,
        CancellationToken cancellationToken)
    {
        return _dbContext.MealOffers
            .SingleOrDefaultAsync(
                mealOffer => mealOffer.Id == id,
                cancellationToken);
    }

    public Task AddAsync(
        MealOffer mealOffer,
        CancellationToken cancellationToken)
    {
        return _dbContext.MealOffers.AddAsync(
            mealOffer,
            cancellationToken).AsTask();
    }

    public Task SaveChangesAsync(
        CancellationToken cancellationToken)
    {
        return _dbContext.SaveWithConflictMappingAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<MealOffer>> ListOrderableAsync(
        CancellationToken cancellationToken)
    {
        return await _dbContext.MealOffers
            .Where(offer => !offer.IsWithdrawn && offer.AvailableQuantity > 0)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<MealOffer>> ListByCookAsync(
        CookId cookId,
        CancellationToken cancellationToken)
    {
        return await _dbContext.MealOffers
            .Where(offer => offer.CookId == cookId)
            .OrderByDescending(offer => offer.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<MealOffer>> GetManyAsync(
        IReadOnlyCollection<MealId> ids,
        CancellationToken cancellationToken)
    {
        var list = ids.ToList();

        return await _dbContext.MealOffers
            .Where(offer => list.Contains(offer.Id))
            .ToListAsync(cancellationToken);
    }
}
