using Marmite.Domain.Orders;

namespace Marmite.Contracts.Orders;

public sealed record PayOrderRequest(
    PaymentMethod Method);

public sealed record CompleteOrderRequest(
    string PickupCode);

/// <summary>Adresse de la page de paiement sécurisée du prestataire.</summary>
public sealed record CheckoutSessionDto(
    string Url);

/// <summary>Mode de paiement actif : <c>Fake</c> (simulé) ou <c>Stripe</c>.</summary>
public sealed record PaymentConfigDto(
    string Provider);
