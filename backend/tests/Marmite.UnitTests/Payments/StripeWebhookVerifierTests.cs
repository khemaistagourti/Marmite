using System.Security.Cryptography;
using System.Text;
using Marmite.Infrastructure.Common.Payments;

namespace Marmite.UnitTests.Payments;

/// <summary>
/// BR-620, BR-622 : sans signature valide, un webhook ne peut rien valider. C'est ce qui empêche
/// quiconque de marquer une commande « payée » en appelant directement l'API.
/// </summary>
public sealed class StripeWebhookVerifierTests
{
    private const string Secret = "whsec_unit_test_secret";
    private const string Payload = "{\"type\":\"checkout.session.completed\"}";

    private static readonly DateTimeOffset Now = new(2026, 12, 18, 12, 0, 0, TimeSpan.Zero);

    private readonly StripeWebhookVerifier _verifier =
        new(new StripeOptions { WebhookSecret = Secret });

    private static string Sign(string payload, DateTimeOffset at, string secret = Secret)
    {
        var unix = at.ToUnixTimeSeconds();
        var mac = HMACSHA256.HashData(
            Encoding.UTF8.GetBytes(secret),
            Encoding.UTF8.GetBytes($"{unix}.{payload}"));

        return $"t={unix},v1={Convert.ToHexString(mac).ToLowerInvariant()}";
    }

    [Fact]
    public void Accepts_a_correctly_signed_recent_payload()
    {
        Assert.True(_verifier.IsValid(Payload, Sign(Payload, Now), Now));
    }

    [Fact]
    public void Accepts_when_one_of_several_signatures_matches()
    {
        var header = Sign(Payload, Now) + ",v1=00ff";

        Assert.True(_verifier.IsValid(Payload, header, Now));
    }

    [Fact]
    public void Rejects_a_tampered_payload()
    {
        var header = Sign(Payload, Now);

        Assert.False(_verifier.IsValid(Payload + " ", header, Now));
    }

    [Fact]
    public void Rejects_a_signature_made_with_another_secret()
    {
        Assert.False(_verifier.IsValid(Payload, Sign(Payload, Now, "whsec_other"), Now));
    }

    [Fact]
    public void Rejects_a_stale_timestamp()
    {
        var old = Now - StripeWebhookVerifier.Tolerance - TimeSpan.FromSeconds(1);

        Assert.False(_verifier.IsValid(Payload, Sign(Payload, old), Now));
    }

    [Fact]
    public void Rejects_a_timestamp_too_far_in_the_future()
    {
        var future = Now + StripeWebhookVerifier.Tolerance + TimeSpan.FromSeconds(1);

        Assert.False(_verifier.IsValid(Payload, Sign(Payload, future), Now));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("garbage")]
    [InlineData("t=abc,v1=00")]
    [InlineData("v1=00")]
    [InlineData("t=1")]
    public void Rejects_missing_or_malformed_headers(string? header)
    {
        Assert.False(_verifier.IsValid(Payload, header, Now));
    }

    [Fact]
    public void Rejects_a_signature_that_is_not_hexadecimal()
    {
        var unix = Now.ToUnixTimeSeconds();

        Assert.False(_verifier.IsValid(Payload, $"t={unix},v1=zzzz", Now));
    }
}
