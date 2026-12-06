using Marmite.Application.Abstractions;
using Marmite.Application.Cooks;
using Marmite.Application.Meals;
using Marmite.Application.Orders;
using Marmite.Application.Users;
using Marmite.Infrastructure.Common.InMemory;

namespace Marmite.Api.Hosting;

public static class StorageSetup
{
    /// <summary>
    /// Choisit le stockage : <c>Persistence:Provider</c> = <c>Postgres</c> (défaut) ou
    /// <c>InMemory</c> (développement, démonstration, tests).
    /// </summary>
    public static IServiceCollection AddMarmiteStorage(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var provider = configuration["Persistence:Provider"] ?? "Postgres";

        if (provider.Equals("InMemory", StringComparison.OrdinalIgnoreCase))
        {
            services.AddSingleton<InMemoryStore>();
            services.AddSingleton(new WriteSerializer(enabled: true));

            services.AddScoped<InMemoryUserRepository>();
            services.AddScoped<IUserRepository>(sp => sp.GetRequiredService<InMemoryUserRepository>());
            services.AddScoped<IUserQueries>(sp => sp.GetRequiredService<InMemoryUserRepository>());

            services.AddScoped<InMemoryCookRepository>();
            services.AddScoped<ICookRepository>(sp => sp.GetRequiredService<InMemoryCookRepository>());
            services.AddScoped<ICookQueries>(sp => sp.GetRequiredService<InMemoryCookRepository>());

            services.AddScoped<InMemoryMealOfferRepository>();
            services.AddScoped<IMealOfferRepository>(sp => sp.GetRequiredService<InMemoryMealOfferRepository>());
            services.AddScoped<IMealOfferQueries>(sp => sp.GetRequiredService<InMemoryMealOfferRepository>());

            services.AddScoped<IMealPortionRepository, InMemoryMealPortionRepository>();

            services.AddScoped<InMemoryOrderRepository>();
            services.AddScoped<IOrderRepository>(sp => sp.GetRequiredService<InMemoryOrderRepository>());
            services.AddScoped<IOrderQueries>(sp => sp.GetRequiredService<InMemoryOrderRepository>());

            return services;
        }

        services.AddSingleton(new WriteSerializer(enabled: false));

        // [postgres] EF Core / Npgsql (projet Marmite.Infrastructure).
        Marmite.Infrastructure.PostgresSetup.AddPostgresPersistence(services, configuration);

        return services;
    }
}
