using Marmite.Application.Abstractions;
using Marmite.Domain.Orders;
using Marmite.SharedKernel.Primitives;

namespace Marmite.Application.Orders;

public sealed record PayOrderCommand(
    Actor Actor,
    OrderId OrderId,
    PaymentMethod Method);

/// <summary>BR-500, BR-505 : paiement par le client propriétaire.</summary>
public sealed class PayOrderHandler
{
    private readonly IOrderRepository _orders;
    private readonly IPaymentGateway _gateway;
    private readonly TimeProvider _time;

    public PayOrderHandler(
        IOrderRepository orders,
        IPaymentGateway gateway,
        TimeProvider? time = null)
    {
        _orders = orders;
        _gateway = gateway;
        _time = time ?? TimeProvider.System;
    }

    public async Task<Result> Handle(
        PayOrderCommand command,
        CancellationToken cancellationToken)
    {
        var order = await _orders.GetByIdAsync(
            command.OrderId,
            cancellationToken);

        var access = OrderAccess.CheckCustomer(order, command.Actor);

        if (access.IsFailure)
        {
            return access;
        }

        // BR-522 : avec un vrai prestataire, seule la page de paiement sécurisée peut valider.
        if (_gateway.UsesHostedCheckout)
        {
            return Result.Failure(
                new Error(
                    "Payment.UseCheckout",
                    "Online payment goes through the secure checkout page."));
        }

        if (!Enum.IsDefined(command.Method))
        {
            return Result.Failure(
                new Error(
                    "Order.InvalidPaymentMethod",
                    "Unknown payment method."));
        }

        // Vérifie les préconditions avant tout débit.
        if (order!.Status is OrderStatus.Cancelled or OrderStatus.Completed)
        {
            return Result.Failure(
                new Error(
                    "Order.InvalidStatus",
                    "Order can no longer be paid."));
        }

        if (order.PaymentStatus != PaymentStatus.Initiated)
        {
            return Result.Failure(
                new Error(
                    "Order.InvalidPaymentStatus",
                    "Payment has already been processed."));
        }

        var outcome = await _gateway.ChargeAsync(
            order,
            command.Method,
            cancellationToken);

        var now = _time.GetUtcNow();

        if (!outcome.Succeeded)
        {
            order.FailPayment();
            await _orders.SaveChangesAsync(cancellationToken);

            return Result.Failure(
                new Error(
                    "Order.PaymentFailed",
                    outcome.FailureReason ?? "The payment was refused."));
        }

        order.AttachPaymentReference(outcome.Reference);

        var result = order.ValidatePayment(command.Method, now);

        if (result.IsFailure)
        {
            return result;
        }

        order.AddEvent(
            OrderEventTypes.PaymentValidated,
            now,
            command.Actor.DisplayName);

        await _orders.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
