using Marmite.Application.Abstractions;
using Marmite.Application.Cooks;
using Marmite.Application.Meals;
using Marmite.Application.Offers;
using Marmite.Application.Users;
using Marmite.Domain.Cooks;
using Marmite.Domain.Meals;
using Marmite.Domain.Orders;
using Marmite.Domain.Users;
using Marmite.SharedKernel.Primitives;

namespace Marmite.Application.Orders;

public sealed record OrderOfferRef(Guid Id, string Title, string Type);

public sealed record OrderCookRef(Guid Id, string BusinessName);

public sealed record OrderCustomerRef(string DisplayName);

public sealed record OrderView(
    Guid Id,
    string Status,
    string PaymentStatus,
    int Quantity,
    int AllocatedQuantity,
    decimal UnitPrice,
    decimal TotalPrice,
    OrderOfferRef Offer,
    OrderCookRef Cook,
    PickupPointView PickupPoint,
    OrderCustomerRef? Customer,
    string? PickupCode,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ReadyForPickupAt,
    DateTimeOffset? NormalWindowEndsAt,
    DateTimeOffset? ExpiredAt,
    DateTimeOffset? LateWindowEndsAt,
    DateTimeOffset? RefundedAt,
    DateTimeOffset ServerTime);

public sealed record OrderEventView(
    string Type,
    DateTimeOffset At,
    string Actor);

/// <summary>
/// Lectures des commandes avec cloisonnement (BR-034). Le code de remise n'est
/// renvoyé qu'au client propriétaire (BR-403, BR-412).
/// </summary>
public sealed class OrderQueries
{
    private readonly IOrderRepository _orders;
    private readonly IOrderQueries _queries;
    private readonly IMealOfferQueries _offers;
    private readonly ICookQueries _cooks;
    private readonly IUserQueries _users;
    private readonly TimeProvider _time;

    public OrderQueries(
        IOrderRepository orders,
        IOrderQueries queries,
        IMealOfferQueries offers,
        ICookQueries cooks,
        IUserQueries users,
        TimeProvider? time = null)
    {
        _orders = orders;
        _queries = queries;
        _offers = offers;
        _cooks = cooks;
        _users = users;
        _time = time ?? TimeProvider.System;
    }

    public async Task<Result<OrderView>> GetAsync(
        Actor actor,
        OrderId id,
        CancellationToken cancellationToken)
    {
        var order = await _orders.GetByIdAsync(id, cancellationToken);

        if (order is null || !OrderAccess.CanView(order, actor))
        {
            return Result<OrderView>.Failure(OrderAccess.NotFound);
        }

        var views = await BuildAsync([order], actor, cancellationToken);

        return Result<OrderView>.Success(views[0]);
    }

    public async Task<Result<IReadOnlyList<OrderEventView>>> EventsAsync(
        Actor actor,
        OrderId id,
        CancellationToken cancellationToken)
    {
        var order = await _orders.GetByIdAsync(id, cancellationToken);

        if (order is null || !OrderAccess.CanView(order, actor))
        {
            return Result<IReadOnlyList<OrderEventView>>.Failure(OrderAccess.NotFound);
        }

        return Result<IReadOnlyList<OrderEventView>>.Success(
            order.Events
                .OrderBy(e => e.At)
                .Select(e => new OrderEventView(e.Type, e.At, e.Actor))
                .ToList());
    }

    public async Task<Result<IReadOnlyList<OrderView>>> ListMineAsync(
        Actor actor,
        CancellationToken cancellationToken)
    {
        if (!actor.IsCustomer)
        {
            return Forbidden("This action is reserved to customers.");
        }

        var orders = await _queries.ListByCustomerAsync(actor.UserId, cancellationToken);

        return Result<IReadOnlyList<OrderView>>.Success(
            await BuildAsync(orders, actor, cancellationToken));
    }

    public async Task<Result<IReadOnlyList<OrderView>>> ListForCookAsync(
        Actor actor,
        OrderStatus? status,
        CancellationToken cancellationToken)
    {
        if (!actor.IsCook)
        {
            return Forbidden("This action is reserved to cooks.");
        }

        var orders = await _queries.ListByCookAsync(actor.CookId!.Value, cancellationToken);

        return Result<IReadOnlyList<OrderView>>.Success(
            await BuildAsync(
                orders.Where(o => status is null || o.Status == status).ToList(),
                actor,
                cancellationToken));
    }

    public async Task<Result<IReadOnlyList<OrderView>>> ListAllAsync(
        Actor actor,
        OrderStatus? status,
        PaymentStatus? paymentStatus,
        CancellationToken cancellationToken)
    {
        if (!actor.IsAdmin)
        {
            return Forbidden("This action is reserved to administrators.");
        }

        var orders = await _queries.ListAsync(status, paymentStatus, cancellationToken);

        return Result<IReadOnlyList<OrderView>>.Success(
            await BuildAsync(orders, actor, cancellationToken));
    }

    private static Result<IReadOnlyList<OrderView>> Forbidden(string message)
        => Result<IReadOnlyList<OrderView>>.Failure(new Error("Auth.Forbidden", message));

    private async Task<IReadOnlyList<OrderView>> BuildAsync(
        IReadOnlyList<Order> orders,
        Actor actor,
        CancellationToken cancellationToken)
    {
        if (orders.Count == 0)
        {
            return [];
        }

        var offers = (await _offers.GetManyAsync(
                orders.Select(o => o.Line.MealId).Distinct().ToList(),
                cancellationToken))
            .ToDictionary(o => o.Id);

        var cooks = (await _cooks.GetManyAsync(
                orders.Select(o => o.CookId).Distinct().ToList(),
                cancellationToken))
            .ToDictionary(c => c.Id);

        var customers = actor.IsCustomer
            ? new Dictionary<UserId, User>()
            : (await _users.GetManyAsync(
                    orders.Select(o => o.CustomerId).Distinct().ToList(),
                    cancellationToken))
                .ToDictionary(u => u.Id);

        var serverTime = _time.GetUtcNow();

        return orders
            .OrderByDescending(o => o.CreatedAt)
            .Select(order =>
            {
                offers.TryGetValue(order.Line.MealId, out var offer);
                cooks.TryGetValue(order.CookId, out var cook);
                customers.TryGetValue(order.CustomerId, out var customer);

                var point = offer is not null && cook is not null
                    ? OfferViewFactory.PickupPointOf(offer, cook)
                    : new PickupPoint("-", "-", 0, 0);

                var isOwner = actor.IsCustomer && order.CustomerId == actor.UserId;

                return new OrderView(
                    order.Id.Value,
                    order.Status.ToString(),
                    order.PaymentStatus.ToString(),
                    order.Line.Quantity,
                    order.Line.AllocatedQuantity,
                    order.UnitPrice,
                    order.TotalPrice,
                    new OrderOfferRef(
                        order.Line.MealId.Value,
                        offer?.Title ?? string.Empty,
                        (offer?.Type ?? MealType.MainDish).ToString()),
                    new OrderCookRef(
                        order.CookId.Value,
                        cook?.BusinessName ?? string.Empty),
                    new PickupPointView(
                        point.Label,
                        point.Address,
                        point.Latitude,
                        point.Longitude),
                    isOwner || customer is null
                        ? null
                        : new OrderCustomerRef(customer.DisplayName),
                    isOwner ? order.PickupCode : null,
                    order.CreatedAt,
                    order.ReadyForPickupAt,
                    order.NormalWindowEndsAt,
                    order.ExpiredAt,
                    order.LateWindowEndsAt,
                    order.RefundedAt,
                    serverTime);
            })
            .ToList();
    }
}
