using Marmite.Domain.Orders;
using Marmite.Domain.Users;
using Marmite.SharedKernel.Primitives;

namespace Marmite.Application.Abstractions;

/// <summary>Hachage de mot de passe (BR-032).</summary>
public interface IPasswordHasher
{
    string Hash(string password);

    bool Verify(string hash, string password);
}

public sealed record AccessToken(string Value, DateTimeOffset ExpiresAt);

/// <summary>Émission des jetons de session (BR-032).</summary>
public interface ITokenService
{
    AccessToken Issue(User user, DateTimeOffset now);
}

public sealed record PaymentOutcome(bool Succeeded, string? Reference, string? FailureReason)
{
    public static PaymentOutcome Success(string reference) => new(true, reference, null);

    public static PaymentOutcome Failure(string reason) => new(false, null, reason);
}

/// <summary>
/// Passerelle de paiement. En v1, une implémentation simulée est utilisée (BR-505) ;
/// un prestataire réel se branche ici sans modifier les règles métier (BR-010).
/// </summary>
public interface IPaymentGateway
{
    /// <summary>
    /// Vrai quand le paiement se fait sur la page sécurisée du prestataire (redirection puis
    /// confirmation par webhook). Dans ce cas, le paiement simulé direct est interdit (BR-522).
    /// </summary>
    bool UsesHostedCheckout => false;

    Task<PaymentOutcome> ChargeAsync(
        Order order,
        PaymentMethod method,
        CancellationToken cancellationToken);

    Task<PaymentOutcome> RefundAsync(
        Order order,
        CancellationToken cancellationToken);
}

public sealed record CheckoutSession(string Id, string Url);

/// <summary>Réglages du retour depuis la page de paiement du prestataire.</summary>
public sealed record CheckoutOptions(string FrontendBaseUrl);

/// <summary>
/// Paiement sur une page hébergée par le prestataire (ex. Stripe Checkout). Aucune donnée de
/// carte ne transite par Marmite.
/// </summary>
public interface IHostedCheckoutGateway
{
    Task<Result<CheckoutSession>> CreateCheckoutAsync(
        Order order,
        string successUrl,
        string cancelUrl,
        CancellationToken cancellationToken);

    /// <summary>Rembourse un paiement connu seulement par sa référence (commande introuvable ou inutilisable).</summary>
    Task<PaymentOutcome> RefundReferenceAsync(
        string paymentReference,
        string idempotencyKey,
        CancellationToken cancellationToken);
}

/// <summary>
/// Levée par la persistance lorsqu'une modification concurrente est détectée (BR-711).
/// </summary>
public sealed class ConcurrencyConflictException : Exception
{
    public ConcurrencyConflictException()
        : base("The data was modified by another request. Please retry.")
    {
    }

    public ConcurrencyConflictException(Exception inner)
        : base("The data was modified by another request. Please retry.", inner)
    {
    }
}
