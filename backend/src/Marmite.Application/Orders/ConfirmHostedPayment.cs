using Marmite.Application.Abstractions;
using Marmite.Domain.Orders;
using Marmite.SharedKernel.Primitives;

namespace Marmite.Application.Orders;

public sealed record ConfirmHostedPaymentCommand(
    OrderId OrderId,
    string PaymentReference);

public enum HostedPaymentOutcome
{
    /// <summary>Le paiement est maintenant validé.</summary>
    Validated,

    /// <summary>Confirmation déjà traitée : rien à faire (le prestataire peut renvoyer un événement).</summary>
    AlreadyHandled,

    /// <summary>La commande ne pouvait plus recevoir ce paiement : il a été remboursé.</summary>
    Refunded
}

/// <summary>
/// BR-500, BR-502, BR-541 : applique la confirmation de paiement envoyée par le prestataire.
/// Idempotent, car un webhook peut être livré plusieurs fois.
/// </summary>
public sealed class ConfirmHostedPaymentHandler
{
    public const string SystemActor = "payment-provider";

    private readonly IOrderRepository _orders;
    private readonly IPaymentGateway _gateway;
    private readonly TimeProvider _time;

    public ConfirmHostedPaymentHandler(
        IOrderRepository orders,
        IPaymentGateway gateway,
        TimeProvider? time = null)
    {
        _orders = orders;
        _gateway = gateway;
        _time = time ?? TimeProvider.System;
    }

    public async Task<Result<HostedPaymentOutcome>> Handle(
        ConfirmHostedPaymentCommand command,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.PaymentReference))
        {
            return Result<HostedPaymentOutcome>.Failure(
                new Error(
                    "Payment.InvalidReference",
                    "The payment reference is missing."));
        }

        var order = await _orders.GetByIdAsync(
            command.OrderId,
            cancellationToken);

        // Commande inconnue (ex. données perdues) : le client a payé, on rembourse.
        if (order is null)
        {
            return await RefundOrphan(command, cancellationToken);
        }

        if (order.PaymentStatus == PaymentStatus.Validated ||
            order.PaymentReference == command.PaymentReference)
        {
            return Result<HostedPaymentOutcome>.Success(HostedPaymentOutcome.AlreadyHandled);
        }

        var now = _time.GetUtcNow();

        var canReceivePayment =
            order.PaymentStatus == PaymentStatus.Initiated &&
            order.Status is not (OrderStatus.Cancelled or OrderStatus.Completed);

        if (!canReceivePayment)
        {
            // Annulée, terminée ou déjà traitée autrement : un humain doit pouvoir le voir (BR-600).
            if (order.PaymentStatus == PaymentStatus.Initiated)
            {
                order.RequirePaymentIntervention();
            }

            order.AttachPaymentReference(command.PaymentReference);
            order.AddEvent(OrderEventTypes.PaymentRequiresIntervention, now, SystemActor);

            var refund = await RefundOrphan(command, cancellationToken);

            if (refund.IsSuccess)
            {
                order.AddEvent(OrderEventTypes.PaymentRefunded, now, SystemActor);
            }

            await _orders.SaveChangesAsync(cancellationToken);

            return refund;
        }

        order.AttachPaymentReference(command.PaymentReference);

        var validated = order.ValidatePayment(PaymentMethod.Card, now);

        if (validated.IsFailure)
        {
            return Result<HostedPaymentOutcome>.Failure(validated.Error);
        }

        order.AddEvent(OrderEventTypes.PaymentValidated, now, SystemActor);

        await _orders.SaveChangesAsync(cancellationToken);

        return Result<HostedPaymentOutcome>.Success(HostedPaymentOutcome.Validated);
    }

    private async Task<Result<HostedPaymentOutcome>> RefundOrphan(
        ConfirmHostedPaymentCommand command,
        CancellationToken cancellationToken)
    {
        if (_gateway is not IHostedCheckoutGateway checkout)
        {
            return Result<HostedPaymentOutcome>.Failure(
                new Error(
                    "Payment.CheckoutUnavailable",
                    "Online checkout is not enabled."));
        }

        var refund = await checkout.RefundReferenceAsync(
            command.PaymentReference,
            $"refund-{command.PaymentReference}",
            cancellationToken);

        return refund.Succeeded
            ? Result<HostedPaymentOutcome>.Success(HostedPaymentOutcome.Refunded)
            : Result<HostedPaymentOutcome>.Failure(
                new Error(
                    "Payment.RefundFailed",
                    refund.FailureReason ?? "The refund was refused."));
    }
}
