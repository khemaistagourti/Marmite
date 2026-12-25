using Marmite.Application.Users;
using Marmite.Domain.Users;
using Marmite.Persistence.Database;
using Microsoft.EntityFrameworkCore;

namespace Marmite.Infrastructure.Users;

public sealed class UserRepository : IUserRepository, IUserQueries
{
    private readonly MarmiteDbContext _dbContext;

    public UserRepository(MarmiteDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<User?> GetByIdAsync(
        UserId id,
        CancellationToken cancellationToken)
    {
        return _dbContext.Users
            .SingleOrDefaultAsync(
                user => user.Id == id,
                cancellationToken);
    }

    public Task AddAsync(
        User user,
        CancellationToken cancellationToken)
    {
        return _dbContext.Users
            .AddAsync(user, cancellationToken)
            .AsTask();
    }

    public Task SaveChangesAsync(
        CancellationToken cancellationToken)
    {
        return _dbContext.SaveWithConflictMappingAsync(cancellationToken);
    }

    public Task<User?> GetByEmailAsync(
        string normalizedEmail,
        CancellationToken cancellationToken)
    {
        return _dbContext.Users
            .SingleOrDefaultAsync(
                user => user.Email == normalizedEmail,
                cancellationToken);
    }

    public async Task<IReadOnlyList<User>> ListAsync(
        UserStatus? status,
        CancellationToken cancellationToken)
    {
        var query = _dbContext.Users.AsQueryable();

        if (status is { } value)
        {
            query = query.Where(user => user.Status == value);
        }

        return await query
            .OrderBy(user => user.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<User>> GetManyAsync(
        IReadOnlyCollection<UserId> ids,
        CancellationToken cancellationToken)
    {
        var list = ids.ToList();

        return await _dbContext.Users
            .Where(user => list.Contains(user.Id))
            .ToListAsync(cancellationToken);
    }
}
