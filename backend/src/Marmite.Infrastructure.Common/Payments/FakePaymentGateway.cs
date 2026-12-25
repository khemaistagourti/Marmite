using Marmite.Application.Abstractions;
using Marmite.Domain.Orders;

namespace Marmite.Infrastructure.Common.Payments;

/// <summary>
/// BR-505 : paiement simulé de la v1. Aucun débit réel n'est effectué ; la passerelle
/// accepte tout. Un prestataire réel remplacera cette classe (BR-010).
/// </summary>
public sealed class FakePaymentGateway : IPaymentGateway
{
    public Task<PaymentOutcome> ChargeAsync(
        Order order,
        PaymentMethod method,
        CancellationToken cancellationToken)
    {
        return Task.FromResult(PaymentOutcome.Success($"sim-pay-{order.Id}"));
    }

    public Task<PaymentOutcome> RefundAsync(
        Order order,
        CancellationToken cancellationToken)
    {
        return Task.FromResult(PaymentOutcome.Success($"sim-refund-{order.Id}"));
    }
}
