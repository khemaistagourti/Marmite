using Marmite.Domain.Meals;
using Microsoft.EntityFrameworkCore;

namespace Marmite.Persistence.Database;

public sealed class MarmiteDbContext : DbContext
{
    public MarmiteDbContext(
        DbContextOptions<MarmiteDbContext> options)
        : base(options)
    {
    }

    public DbSet<MealOffer> MealOffers => Set<MealOffer>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(MarmiteDbContext).Assembly);
    }
}
