using Marmite.Application.Meals;
using Marmite.Domain.Meals;
using Marmite.Persistence.Database;
using Microsoft.EntityFrameworkCore;

namespace Marmite.Infrastructure.Meals;

public sealed class MealOfferRepository : IMealOfferRepository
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
        return _dbContext.SaveChangesAsync(cancellationToken);
    }
}
