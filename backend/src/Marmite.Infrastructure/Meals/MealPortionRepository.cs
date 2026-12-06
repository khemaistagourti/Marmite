using Marmite.Application.Meals;
using Marmite.Domain.Meals;
using Marmite.Persistence.Database;
using Microsoft.EntityFrameworkCore;

namespace Marmite.Infrastructure.Meals;

public sealed class MealPortionRepository : IMealPortionRepository
{
    private readonly MarmiteDbContext _dbContext;

    public MealPortionRepository(MarmiteDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<MealPortion?> GetByIdAsync(
        MealPortionId id,
        CancellationToken cancellationToken)
    {
        return _dbContext.MealPortions
            .Include(portion => portion.Offer)
            .SingleOrDefaultAsync(
                portion => portion.Id == id,
                cancellationToken);
    }

    public Task AddAsync(
        MealPortion portion,
        CancellationToken cancellationToken)
    {
        return _dbContext.MealPortions
            .AddAsync(portion, cancellationToken)
            .AsTask();
    }

    public Task SaveChangesAsync(
        CancellationToken cancellationToken)
    {
        return _dbContext.SaveWithConflictMappingAsync(cancellationToken);
    }
}
