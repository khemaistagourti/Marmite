using Marmite.Application.Cooks;
using Marmite.Domain.Cooks;
using Marmite.Persistence.Database;
using Microsoft.EntityFrameworkCore;

namespace Marmite.Infrastructure.Cooks;

public sealed class CookRepository : ICookRepository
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
                x => x.Id == id,
                cancellationToken);
    }

    public async Task AddAsync(
        Cook cook,
        CancellationToken cancellationToken)
    {
        await _dbContext.Cooks.AddAsync(
            cook,
            cancellationToken);
    }

    public Task SaveChangesAsync(
        CancellationToken cancellationToken)
    {
        return _dbContext.SaveChangesAsync(
            cancellationToken);
    }
}
