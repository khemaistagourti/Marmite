using Marmite.Domain.Meals;
using Marmite.Domain.Orders;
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
    public DbSet<Order> Orders => Set<Order>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(MarmiteDbContext).Assembly);
    }
}
