namespace Marmite.Infrastructure.Common.Payments;

/// <summary>
/// Réglages Stripe (section <c>Stripe</c>). Les clés sont des secrets : elles viennent des
/// variables d'environnement de l'hébergeur, jamais du dépôt.
/// </summary>
public sealed class StripeOptions
{
    public const string SectionName = "Stripe";

    /// <summary>Clé secrète (<c>sk_test_…</c> en test, <c>sk_live_…</c> en production).</summary>
    public string SecretKey { get; set; } = string.Empty;

    /// <summary>Secret de signature du webhook (<c>whsec_…</c>).</summary>
    public string WebhookSecret { get; set; } = string.Empty;

    /// <summary>Adresse publique du site (retour après paiement).</summary>
    public string FrontendBaseUrl { get; set; } = string.Empty;

    public string Currency { get; set; } = "eur";

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(SecretKey) || !SecretKey.StartsWith("sk_", StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "Stripe:SecretKey is required (sk_test_… or sk_live_…) when Payments:Provider is Stripe.");
        }

        if (string.IsNullOrWhiteSpace(WebhookSecret) || !WebhookSecret.StartsWith("whsec_", StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "Stripe:WebhookSecret is required (whsec_…) when Payments:Provider is Stripe.");
        }

        if (!Uri.TryCreate(FrontendBaseUrl, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
        {
            throw new InvalidOperationException(
                "Stripe:FrontendBaseUrl must be an absolute http(s) URL when Payments:Provider is Stripe.");
        }
    }
}
