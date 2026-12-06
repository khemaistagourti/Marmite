using Marmite.Application.Abstractions;
using Marmite.Application.Meals;
using Marmite.Domain.Orders;
using Marmite.SharedKernel.Primitives;

namespace Marmite.Application.Orders;

public sealed record CancelOrderCommand(
    Actor Actor,
    OrderId OrderId);

/// <summary>BR-541..544 : annulation, restitution de quantité et remboursement.</summary>
public sealed class CancelOrderHandler
{
    private readonly IOrderRepository _orders;
    private readonly IMealOfferRepository _offers;
    private readonly IPaymentGateway _gateway;
    private readonly TimeProvider _time;

    public CancelOrderHandler(
        IOrderRepository orders,
        IMealOfferRepository offers,
        IPaymentGateway gateway,
        TimeProvider? time = null)
    {
        _orders = orders;
        _offers = offers;
        _gateway = gateway;
        _time = time ?? TimeProvider.System;
    }

    public async Task<Result> Handle(
        CancelOrderCommand command,
        CancellationToken cancellationToken)
    {
        var actor = command.Actor;

        var order = await _orders.GetByIdAsync(
            command.OrderId,
            cancellationToken);

        if (order is null || !OrderAccess.CanView(order, actor))
        {
            return Result.Failure(OrderAccess.NotFound);
        }

        // BR-543 : le client propriétaire ou le vendeur concerné (pas l'administrateur).
        var isOwner = actor.IsCustomer && order.CustomerId == actor.UserId;
        var isCook = actor.IsCook && order.CookId == actor.CookId;

        if (!isOwner && !isCook)
        {
            return Result.Failure(
                new Error(
                    "Auth.Forbidden",
                    "Only the customer or the cook of the order can cancel it."));
        }

        if (order.Status is not (OrderStatus.Pending or OrderStatus.Confirmed))
        {
            return Result.Failure(
                new Error(
                    "Order.CannotCancel",
                    "Order can only be cancelled while pending or confirmed."));
        }

        var now = _time.GetUtcNow();
        var mustRefund = order.PaymentStatus == PaymentStatus.Validated;

        // Le remboursement externe passe avant toute modification d'état.
        if (mustRefund)
        {
            var refund = await _gateway.RefundAsync(
                order,
                cancellationToken);

            if (!refund.Succeeded)
            {
                return Result.Failure(
                    new Error(
                        "Order.RefundFailed",
                        refund.FailureReason ?? "The refund was refused."));
            }
        }

        var cancel = order.Cancel(now);

        if (cancel.IsFailure)
        {
            return cancel;
        }

        order.AddEvent(
            OrderEventTypes.Cancelled,
            now,
            actor.DisplayName);

        // BR-542, BR-544 : la quantité réservée est restituée à l'offre.
        var offer = await _offers.GetByIdAsync(
            order.Line.MealId,
            cancellationToken);

        offer?.ReleaseQuantity(order.Line.Quantity);

        if (mustRefund)
        {
            order.RefundPayment(now);
            order.AddEvent(OrderEventTypes.PaymentRefunded, now, "system");
        }

        await _orders.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
