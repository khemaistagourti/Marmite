using Marmite.Domain.Cooks;
using Marmite.Domain.Meals;
using Marmite.Domain.Orders;
using Marmite.Domain.Users;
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
    public DbSet<MealPortion> MealPortions => Set<MealPortion>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<Cook> Cooks => Set<Cook>();
    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(MarmiteDbContext).Assembly);
    }
}
