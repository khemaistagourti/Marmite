using Marmite.Application.Cooks;
using Marmite.Domain.Cooks;
using Marmite.Domain.Users;
using Marmite.Persistence.Database;
using Microsoft.EntityFrameworkCore;

namespace Marmite.Infrastructure.Cooks;

public sealed class CookRepository : ICookRepository, ICookQueries
{
    private readonly MarmiteDbContext _dbContext;

    public CookRepository(MarmiteDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Cook?> GetByIdAsync(
        CookId id,
        CancellationToken cancellationToken)
    {
        return _dbContext.Cooks
            .SingleOrDefaultAsync(
                cook => cook.Id == id,
                cancellationToken);
    }

    public Task AddAsync(
        Cook cook,
        CancellationToken cancellationToken)
    {
        return _dbContext.Cooks
            .AddAsync(cook, cancellationToken)
            .AsTask();
    }

    public Task SaveChangesAsync(
        CancellationToken cancellationToken)
    {
        return _dbContext.SaveWithConflictMappingAsync(cancellationToken);
    }

    public Task<Cook?> GetByUserIdAsync(
        UserId userId,
        CancellationToken cancellationToken)
    {
        return _dbContext.Cooks
            .SingleOrDefaultAsync(
                cook => cook.UserId == userId,
                cancellationToken);
    }

    public async Task<IReadOnlyList<Cook>> ListAsync(
        CookStatus? status,
        CancellationToken cancellationToken)
    {
        var query = _dbContext.Cooks.AsQueryable();

        if (status is { } value)
        {
            query = query.Where(cook => cook.Status == value);
        }

        return await query
            .OrderBy(cook => cook.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Cook>> GetManyAsync(
        IReadOnlyCollection<CookId> ids,
        CancellationToken cancellationToken)
    {
        var list = ids.ToList();

        return await _dbContext.Cooks
            .Where(cook => list.Contains(cook.Id))
            .ToListAsync(cancellationToken);
    }
}
