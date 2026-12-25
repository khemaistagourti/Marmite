using Marmite.Domain.Orders;

namespace Marmite.Application.Orders;

/// <summary>
/// BR-431, BR-441 : fait passer à Expired les commandes dont la fenêtre normale de
/// 30 minutes est écoulée. Le serveur est l'autorité pour les délais (BR-439).
/// </summary>
public sealed class ExpireOrdersHandler
{
    private readonly IOrderRepository _orders;
    private readonly IOrderQueries _queries;
    private readonly TimeProvider _time;

    public ExpireOrdersHandler(
        IOrderRepository orders,
        IOrderQueries queries,
        TimeProvider? time = null)
    {
        _orders = orders;
        _queries = queries;
        _time = time ?? TimeProvider.System;
    }

    public async Task<int> Handle(CancellationToken cancellationToken)
    {
        var now = _time.GetUtcNow();
        var expired = 0;

        var candidates = await _queries.ListAsync(
            OrderStatus.ReadyForPickup,
            null,
            cancellationToken);

        foreach (var order in candidates)
        {
            if (order.Expire(now).IsSuccess)
            {
                expired++;
            }
        }

        if (expired > 0)
        {
            await _orders.SaveChangesAsync(cancellationToken);
        }

        return expired;
    }
}
