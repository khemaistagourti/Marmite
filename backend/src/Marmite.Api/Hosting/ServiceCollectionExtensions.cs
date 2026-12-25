using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Marmite.Api.Security;
using Marmite.Application.Abstractions;
using Marmite.Application.Admin;
using Marmite.Application.Auth;
using Marmite.Application.Cooks.ActivateCook;
using Marmite.Application.Cooks.CreateCook;
using Marmite.Application.Cooks.DeactivateCook;
using Marmite.Application.Cooks.RejectCook;
using Marmite.Application.Cooks.SuspendCook;
using Marmite.Application.Meals.CreateMealOffer;
using Marmite.Application.Meals.CreateMealPortion;
using Marmite.Application.Meals.MarkMealPortionReadyForPickup;
using Marmite.Application.Meals.PickupMealPortion;
using Marmite.Application.Meals.ReserveMealPortion;
using Marmite.Application.Meals.ReserveMealQuantity;
using Marmite.Application.Offers;
using Marmite.Application.Orders;
using Marmite.Application.Orders.AllocateOrderLine;
using Marmite.Application.Orders.CompleteOrder;
using Marmite.Application.Orders.ConfirmOrder;
using Marmite.Application.Orders.CreateOrder;
using Marmite.Application.Orders.MarkReadyForPickup;
using Marmite.Application.Seeding;
using Marmite.Application.Users.ActivateUser;
using Marmite.Application.Users.CreateUser;
using Marmite.Application.Users.DeactivateUser;
using Marmite.Application.Users.SuspendUser;
using Marmite.Infrastructure.Common.Payments;
using Marmite.Infrastructure.Common.Security;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;

namespace Marmite.Api.Hosting;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Enregistre tout ce qui ne dépend pas du stockage : sécurité, cas d'usage,
    /// sérialisation, CORS, limitation de débit et traitement d'expiration.
    /// </summary>
    public static IServiceCollection AddMarmiteApi(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddSingleton(TimeProvider.System);

        var jwt = new JwtOptions();
        configuration.GetSection(JwtOptions.SectionName).Bind(jwt);
        jwt.Validate();

        services.AddSingleton(jwt);
        services.AddSingleton<HmacJwtTokenService>();
        services.AddSingleton<ITokenService>(sp => sp.GetRequiredService<HmacJwtTokenService>());
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        AddPayments(services, configuration);

        var search = new OfferSearchOptions();
        configuration.GetSection("Offers").Bind(search);
        services.AddSingleton(search);

        // Cas d'usage
        services.AddScoped<RegisterHandler>();
        services.AddScoped<LoginHandler>();
        services.AddScoped<GetCurrentUserHandler>();
        services.AddScoped<SearchOffersHandler>();
        services.AddScoped<GetOfferHandler>();
        services.AddScoped<ListCookOffersHandler>();
        services.AddScoped<PublishOfferHandler>();
        services.AddScoped<WithdrawOfferHandler>();
        services.AddScoped<CreateOrderHandler>();
        services.AddScoped<PayOrderHandler>();
        services.AddScoped<StartCheckoutHandler>();
        services.AddScoped<ConfirmHostedPaymentHandler>();
        services.AddScoped<CancelOrderHandler>();
        services.AddScoped<AllocateOrderLineHandler>();
        services.AddScoped<ConfirmOrderHandler>();
        services.AddScoped<MarkReadyForPickupHandler>();
        services.AddScoped<CompleteOrderHandler>();
        services.AddScoped<ExpireOrdersHandler>();
        services.AddScoped<OrderQueries>();
        services.AddScoped<AdminQueries>();
        services.AddScoped<EnsureAdminHandler>();
        services.AddScoped<DemoDataSeeder>();

        // Cas d'usage historiques (administration)
        services.AddScoped<CreateCookHandler>();
        services.AddScoped<ActivateCookHandler>();
        services.AddScoped<SuspendCookHandler>();
        services.AddScoped<RejectCookHandler>();
        services.AddScoped<DeactivateCookHandler>();
        services.AddScoped<CreateUserHandler>();
        services.AddScoped<ActivateUserHandler>();
        services.AddScoped<SuspendUserHandler>();
        services.AddScoped<DeactivateUserHandler>();
        services.AddScoped<CreateMealOfferHandler>();
        services.AddScoped<ReserveMealQuantityHandler>();
        services.AddScoped<CreateMealPortionHandler>();
        services.AddScoped<ReserveMealPortionHandler>();
        services.AddScoped<MarkMealPortionReadyForPickupHandler>();
        services.AddScoped<PickupMealPortionHandler>();

        services
            .AddControllers()
            .AddJsonOptions(options =>
            {
                options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
                options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
                options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
            })
            .ConfigureApiBehaviorOptions(options =>
            {
                // Les erreurs de format de requête suivent aussi le contrat { code, message }.
                options.InvalidModelStateResponseFactory = _ =>
                    new BadRequestObjectResult(
                        new ApiError("Request.Invalid", "The request is not valid."));
            });

        services
            .AddAuthentication(MarmiteAuthenticationHandler.Scheme)
            .AddScheme<Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions, MarmiteAuthenticationHandler>(
                MarmiteAuthenticationHandler.Scheme,
                _ => { });

        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(
                new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder()
                    .RequireAuthenticatedUser()
                    .Build());

        var origins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];

        services.AddCors(options =>
            options.AddDefaultPolicy(policy =>
            {
                if (origins.Length > 0)
                {
                    policy.WithOrigins(origins)
                        .AllowAnyHeader()
                        .AllowAnyMethod();
                }
            }));

        // Limite les tentatives de connexion et d'inscription (BR-032).
        var authPermits = configuration.GetValue("RateLimiting:AuthPermitPerMinute", 20);

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = (context, cancellationToken) =>
            {
                context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;

                return new ValueTask(
                    context.HttpContext.Response.WriteAsJsonAsync(
                        new ApiError("RateLimit.Exceeded", "Too many attempts. Please try again later."),
                        cancellationToken));
            };

            options.AddPolicy("auth", httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = Math.Max(1, authPermits),
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0
                    }));
        });

        services.AddHostedService<OrderExpirationService>();

        return services;
    }

    /// <summary>
    /// Paiement : <c>Payments:Provider</c> = <c>Fake</c> (défaut, simulé — BR-505) ou
    /// <c>Stripe</c> (page de paiement Stripe + webhook signé — BR-522). Les clés Stripe
    /// manquantes font échouer le démarrage plutôt que d'accepter des paiements invalides.
    /// </summary>
    private static void AddPayments(IServiceCollection services, IConfiguration configuration)
    {
        var provider = configuration["Payments:Provider"] ?? "Fake";

        if (!provider.Equals("Stripe", StringComparison.OrdinalIgnoreCase))
        {
            services.AddSingleton<IPaymentGateway, FakePaymentGateway>();
            services.AddSingleton(new CheckoutOptions(string.Empty));
            return;
        }

        var stripe = new StripeOptions();
        configuration.GetSection(StripeOptions.SectionName).Bind(stripe);
        stripe.Validate();

        services.AddSingleton(stripe);
        services.AddSingleton(new CheckoutOptions(stripe.FrontendBaseUrl));
        services.AddSingleton<StripeWebhookVerifier>();
        services.AddHttpClient<StripePaymentGateway>();
        services.AddTransient<IPaymentGateway>(sp => sp.GetRequiredService<StripePaymentGateway>());
    }

    /// <summary>Pipeline HTTP commun.</summary>
    public static WebApplication UseMarmiteApi(this WebApplication app)
    {
        // Derrière le proxy de l'hébergeur (Render, Fly, Azure...), récupère l'IP réelle du
        // client pour la limitation de débit. À n'activer que derrière un proxy de confiance.
        if (app.Configuration.GetValue("ForwardedHeaders:Enabled", false))
        {
            var forwarded = new ForwardedHeadersOptions
            {
                ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
            };

            forwarded.KnownIPNetworks.Clear();
            forwarded.KnownProxies.Clear();
            app.UseForwardedHeaders(forwarded);
        }

        // CORS avant la gestion des exceptions : une réponse d'erreur (500) doit porter les
        // en-têtes CORS, sinon le navigateur la masque derrière « Failed to fetch ».
        app.UseCors();
        app.UseMiddleware<ExceptionHandlingMiddleware>();

        if (app.Configuration.GetValue("Https:Redirect", false))
        {
            app.UseHttpsRedirection();
        }

        app.UseAuthentication();
        app.UseAuthorization();
        app.UseRateLimiter();
        app.UseMiddleware<SerializeWritesMiddleware>();
        app.MapControllers();

        return app;
    }

    /// <summary>
    /// Initialise le stockage, crée l'administrateur de configuration (BR-031) et,
    /// si demandé, les données de démonstration.
    /// </summary>
    public static async Task InitializeMarmiteAsync(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var services = scope.ServiceProvider;
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("Marmite.Startup");

        if (services.GetService<IStorageInitializer>() is { } initializer)
        {
            await initializer.InitializeAsync(CancellationToken.None);
        }

        var email = app.Configuration["Admin:Email"];
        var password = app.Configuration["Admin:Password"];

        if (!string.IsNullOrWhiteSpace(email) && !string.IsNullOrEmpty(password))
        {
            var created = await services
                .GetRequiredService<EnsureAdminHandler>()
                .Handle(
                    email,
                    password,
                    app.Configuration["Admin:DisplayName"] ?? "Administrateur",
                    CancellationToken.None);

            if (created)
            {
                logger.LogInformation("Administrator account created for {Email}.", email);
            }
        }
        else
        {
            logger.LogWarning("No administrator configured (Admin:Email / Admin:Password).");
        }

        if (app.Configuration.GetValue("Seed:Demo", false))
        {
            if (await services.GetRequiredService<DemoDataSeeder>().Handle(CancellationToken.None))
            {
                logger.LogInformation("Demo data created.");
            }
        }
    }
}
