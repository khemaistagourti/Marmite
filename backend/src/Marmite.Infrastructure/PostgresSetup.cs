using Marmite.Application.Abstractions;
using Marmite.Application.Cooks;
using Marmite.Application.Meals;
using Marmite.Application.Orders;
using Marmite.Application.Users;
using Marmite.Infrastructure.Common.Postgres;
using Marmite.Infrastructure.Cooks;
using Marmite.Infrastructure.Meals;
using Marmite.Infrastructure.Orders;
using Marmite.Infrastructure.Users;
using Marmite.Persistence.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Marmite.Infrastructure;

public static class PostgresSetup
{
    public const string ConnectionStringName = "MarmiteDatabase";

    /// <summary>Enregistre EF Core / Npgsql et les adaptateurs de persistance.</summary>
    public static IServiceCollection AddPostgresPersistence(
        IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = PostgresConnectionString.Resolve(
            configuration.GetConnectionString(ConnectionStringName));

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                $"The connection string '{ConnectionStringName}' is missing. " +
                "Set ConnectionStrings__MarmiteDatabase, or use Persistence__Provider=InMemory.");
        }

        services.AddDbContext<MarmiteDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.AddScoped<UserRepository>();
        services.AddScoped<IUserRepository>(sp => sp.GetRequiredService<UserRepository>());
        services.AddScoped<IUserQueries>(sp => sp.GetRequiredService<UserRepository>());

        services.AddScoped<CookRepository>();
        services.AddScoped<ICookRepository>(sp => sp.GetRequiredService<CookRepository>());
        services.AddScoped<ICookQueries>(sp => sp.GetRequiredService<CookRepository>());

        services.AddScoped<MealOfferRepository>();
        services.AddScoped<IMealOfferRepository>(sp => sp.GetRequiredService<MealOfferRepository>());
        services.AddScoped<IMealOfferQueries>(sp => sp.GetRequiredService<MealOfferRepository>());

        services.AddScoped<IMealPortionRepository, MealPortionRepository>();

        services.AddScoped<OrderRepository>();
        services.AddScoped<IOrderRepository>(sp => sp.GetRequiredService<OrderRepository>());
        services.AddScoped<IOrderQueries>(sp => sp.GetRequiredService<OrderRepository>());

        services.AddScoped<IStorageInitializer, EfStorageInitializer>();

        return services;
    }
}

/// <summary>
/// Prépare la base au démarrage. <c>Database:Initialization</c> : <c>EnsureCreated</c>
/// (défaut, crée le schéma d'une base vide), <c>Migrate</c> (applique les migrations EF)
/// ou <c>None</c>.
/// </summary>
public sealed class EfStorageInitializer : IStorageInitializer
{
    private readonly MarmiteDbContext _dbContext;
    private readonly IConfiguration _configuration;
    private readonly ILogger<EfStorageInitializer> _logger;

    public EfStorageInitializer(
        MarmiteDbContext dbContext,
        IConfiguration configuration,
        ILogger<EfStorageInitializer> logger)
    {
        _dbContext = dbContext;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        var mode = _configuration["Database:Initialization"] ?? "EnsureCreated";

        switch (mode.ToLowerInvariant())
        {
            case "migrate":
                _logger.LogInformation("Applying database migrations.");
                await _dbContext.Database.MigrateAsync(cancellationToken);
                break;

            case "none":
                break;

            default:
                _logger.LogInformation("Ensuring the database schema exists.");
                await _dbContext.Database.EnsureCreatedAsync(cancellationToken);
                break;
        }
    }
}
