using Marmite.Application.Orders;

namespace Marmite.Api.Hosting;

/// <summary>
/// BR-431, BR-441 : traitement périodique qui fait passer les commandes à Expired.
/// </summary>
public sealed class OrderExpirationService : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly WriteSerializer _serializer;
    private readonly ILogger<OrderExpirationService> _logger;
    private readonly TimeSpan _interval;

    public OrderExpirationService(
        IServiceScopeFactory scopes,
        WriteSerializer serializer,
        IConfiguration configuration,
        ILogger<OrderExpirationService> logger)
    {
        _scopes = scopes;
        _serializer = serializer;
        _logger = logger;

        var seconds = configuration.GetValue("Orders:ExpirationIntervalSeconds", 30);
        _interval = TimeSpan.FromSeconds(Math.Clamp(seconds, 1, 3600));
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(_interval);

        do
        {
            try
            {
                using var _ = await _serializer.EnterAsync(stoppingToken);
                using var scope = _scopes.CreateScope();

                var expired = await scope.ServiceProvider
                    .GetRequiredService<ExpireOrdersHandler>()
                    .Handle(stoppingToken);

                if (expired > 0)
                {
                    _logger.LogInformation("{Count} order(s) moved to Expired.", expired);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Order expiration run failed.");
            }
        }
        while (await WaitAsync(timer, stoppingToken));
    }

    private static async Task<bool> WaitAsync(PeriodicTimer timer, CancellationToken token)
    {
        try
        {
            return await timer.WaitForNextTickAsync(token);
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }
}
