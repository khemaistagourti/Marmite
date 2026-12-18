using Marmite.Application.Abstractions;
using Marmite.Domain.Orders;
using Marmite.SharedKernel.Primitives;

namespace Marmite.Application.Orders;

public sealed record StartCheckoutCommand(
    Actor Actor,
    OrderId OrderId,
    PaymentMethod Method);

/// <summary>
/// BR-500, BR-522 : ouvre la page de paiement sécurisée du prestataire pour une commande.
/// Le paiement n'est validé que par la confirmation du prestataire
/// (<see cref="ConfirmHostedPaymentHandler"/>), jamais par le navigateur du client.
/// </summary>
public sealed class StartCheckoutHandler
{
    private readonly IOrderRepository _orders;
    private readonly IPaymentGateway _gateway;
    private readonly CheckoutOptions _options;

    public StartCheckoutHandler(
        IOrderRepository orders,
        IPaymentGateway gateway,
        CheckoutOptions options)
    {
        _orders = orders;
        _gateway = gateway;
        _options = options;
    }

    public async Task<Result<CheckoutSession>> Handle(
        StartCheckoutCommand command,
        CancellationToken cancellationToken)
    {
        var order = await _orders.GetByIdAsync(
            command.OrderId,
            cancellationToken);

        var access = OrderAccess.CheckCustomer(order, command.Actor);

        if (access.IsFailure)
        {
            return Result<CheckoutSession>.Failure(access.Error);
        }

        if (!_gateway.UsesHostedCheckout || _gateway is not IHostedCheckoutGateway checkout)
        {
            return Result<CheckoutSession>.Failure(
                new Error(
                    "Payment.CheckoutUnavailable",
                    "Online checkout is not enabled."));
        }

        // BR-520 : seule la carte bancaire est proposée en ligne pour l'instant.
        if (command.Method != PaymentMethod.Card)
        {
            return Result<CheckoutSession>.Failure(
                new Error(
                    "Payment.MethodNotSupported",
                    "Only card payment is available online."));
        }

        if (order!.Status is OrderStatus.Cancelled or OrderStatus.Completed)
        {
            return Result<CheckoutSession>.Failure(
                new Error(
                    "Order.InvalidStatus",
                    "Order can no longer be paid."));
        }

        if (order.PaymentStatus != PaymentStatus.Initiated)
        {
            return Result<CheckoutSession>.Failure(
                new Error(
                    "Order.InvalidPaymentStatus",
                    "Payment has already been processed."));
        }

        var baseUrl = _options.FrontendBaseUrl.TrimEnd('/');
        var orderUrl = $"{baseUrl}/orders/{order.Id.Value}";

        return await checkout.CreateCheckoutAsync(
            order,
            $"{orderUrl}?payment=success",
            $"{orderUrl}?payment=cancelled",
            cancellationToken);
    }
}
