using Microsoft.EntityFrameworkCore;

namespace Marmite.Persistence.Database;

public sealed class MarmiteDbContext : DbContext
{
    public MarmiteDbContext(
        DbContextOptions<MarmiteDbContext> options)
        : base(options)
    {
    }
}