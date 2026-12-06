namespace Marmite.Infrastructure.Common.Security;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    /// <summary>Clé de signature HMAC (au moins 32 caractères). Jamais dans le code (BR-032).</summary>
    public string Key { get; set; } = string.Empty;

    public string Issuer { get; set; } = "marmite";

    public string Audience { get; set; } = "marmite-web";

    public int ExpiresMinutes { get; set; } = 480;

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Key) || Key.Length < 32)
        {
            throw new InvalidOperationException(
                "Jwt:Key must be configured with at least 32 characters.");
        }

        if (ExpiresMinutes is <= 0 or > 60 * 24 * 30)
        {
            throw new InvalidOperationException(
                "Jwt:ExpiresMinutes must be between 1 minute and 30 days.");
        }
    }
}
