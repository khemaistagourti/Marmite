using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Marmite.IntegrationTests;

/// <summary>
/// Démarre l'API complète en mémoire (stockage InMemory, données de démonstration) : aucun
/// service externe n'est nécessaire. Les valeurs lues au démarrage passent par
/// <c>UseSetting</c>, pris en compte avant l'exécution de Program.
/// </summary>
public sealed class MarmiteApiFactory : WebApplicationFactory<Program>
{
    public const string AdminEmail = "admin@marmite.test";
    public const string AdminPassword = "admin1234";
    public const string DemoPassword = "demo1234";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("Persistence:Provider", "InMemory");
        builder.UseSetting("Seed:Demo", "true");
        builder.UseSetting("RateLimiting:AuthPermitPerMinute", "10000");
        builder.UseSetting("Orders:ExpirationIntervalSeconds", "3600");
    }
}
