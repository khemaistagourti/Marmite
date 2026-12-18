using System.Security.Cryptography;
using System.Text;

namespace Marmite.Infrastructure.Common.Payments;

/// <summary>
/// Vérifie la signature d'un webhook Stripe (en-tête <c>Stripe-Signature</c>) : sans cela,
/// n'importe qui pourrait marquer une commande « payée ».
/// </summary>
public sealed class StripeWebhookVerifier
{
    /// <summary>Écart d'horloge toléré (recommandation Stripe : 5 minutes).</summary>
    public static readonly TimeSpan Tolerance = TimeSpan.FromMinutes(5);

    private readonly byte[] _secret;

    public StripeWebhookVerifier(StripeOptions options)
    {
        _secret = Encoding.UTF8.GetBytes(options.WebhookSecret);
    }

    public bool IsValid(string payload, string? signatureHeader, DateTimeOffset now)
    {
        if (string.IsNullOrEmpty(signatureHeader))
        {
            return false;
        }

        long? timestamp = null;
        var signatures = new List<string>();

        foreach (var part in signatureHeader.Split(','))
        {
            var pair = part.Split('=', 2);

            if (pair.Length != 2)
            {
                continue;
            }

            var key = pair[0].Trim();
            var value = pair[1].Trim();

            if (key == "t" && long.TryParse(value, out var parsed))
            {
                timestamp = parsed;
            }
            else if (key == "v1")
            {
                signatures.Add(value);
            }
        }

        if (timestamp is null || signatures.Count == 0)
        {
            return false;
        }

        var sentAt = DateTimeOffset.FromUnixTimeSeconds(timestamp.Value);

        if ((now - sentAt).Duration() > Tolerance)
        {
            return false;
        }

        var signedPayload = Encoding.UTF8.GetBytes($"{timestamp.Value}.{payload}");
        var expected = HMACSHA256.HashData(_secret, signedPayload);

        foreach (var candidate in signatures)
        {
            byte[] provided;

            try
            {
                provided = Convert.FromHexString(candidate);
            }
            catch (FormatException)
            {
                continue;
            }

            if (CryptographicOperations.FixedTimeEquals(expected, provided))
            {
                return true;
            }
        }

        return false;
    }
}
