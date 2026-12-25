using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Marmite.Application.Abstractions;
using Marmite.Domain.Users;

namespace Marmite.Infrastructure.Common.Security;

/// <summary>Contenu vérifié d'un jeton.</summary>
public sealed record TokenClaims(Guid UserId, DateTimeOffset ExpiresAt);

/// <summary>
/// Jetons JWT signés en HMAC-SHA256 (BR-032). Seul l'algorithme HS256 est accepté ;
/// la signature est comparée en temps constant ; l'émetteur, l'audience et
/// l'expiration sont vérifiés. Le rôle et le statut ne sont <b>pas</b> lus dans le
/// jeton : ils sont rechargés à chaque requête (BR-033).
/// </summary>
public sealed class HmacJwtTokenService : ITokenService
{
    private static readonly JsonSerializerOptions Json = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private static readonly byte[] Header =
        Encoding.UTF8.GetBytes("""{"alg":"HS256","typ":"JWT"}""");

    private readonly JwtOptions _options;
    private readonly byte[] _key;
    private readonly TimeProvider _time;

    public HmacJwtTokenService(JwtOptions options, TimeProvider? time = null)
    {
        options.Validate();

        _options = options;
        _key = Encoding.UTF8.GetBytes(options.Key);
        _time = time ?? TimeProvider.System;
    }

    public AccessToken Issue(User user, DateTimeOffset now)
    {
        var expires = now.AddMinutes(_options.ExpiresMinutes);

        var payload = JsonSerializer.SerializeToUtf8Bytes(
            new Dictionary<string, object>
            {
                ["sub"] = user.Id.Value.ToString(),
                ["iss"] = _options.Issuer,
                ["aud"] = _options.Audience,
                ["iat"] = now.ToUnixTimeSeconds(),
                ["exp"] = expires.ToUnixTimeSeconds(),
                ["jti"] = Guid.NewGuid().ToString("N")
            },
            Json);

        var signingInput = $"{Base64Url(Header)}.{Base64Url(payload)}";
        var signature = Sign(signingInput);

        return new AccessToken($"{signingInput}.{Base64Url(signature)}", expires);
    }

    /// <returns>Les claims si le jeton est valide, sinon <c>null</c>.</returns>
    public TokenClaims? Validate(string? token)
    {
        if (string.IsNullOrWhiteSpace(token) || token.Length > 2048)
        {
            return null;
        }

        var parts = token.Split('.');

        if (parts.Length != 3)
        {
            return null;
        }

        try
        {
            // L'en-tête doit être exactement celui que nous émettons (pas de "alg":"none").
            if (!CryptographicOperations.FixedTimeEquals(
                    FromBase64Url(parts[0]),
                    Header))
            {
                return null;
            }

            var expected = Sign($"{parts[0]}.{parts[1]}");
            var actual = FromBase64Url(parts[2]);

            if (!CryptographicOperations.FixedTimeEquals(expected, actual))
            {
                return null;
            }

            using var document = JsonDocument.Parse(FromBase64Url(parts[1]));
            var root = document.RootElement;

            if (root.GetProperty("iss").GetString() != _options.Issuer ||
                root.GetProperty("aud").GetString() != _options.Audience)
            {
                return null;
            }

            var expires = DateTimeOffset.FromUnixTimeSeconds(root.GetProperty("exp").GetInt64());

            if (expires <= _time.GetUtcNow())
            {
                return null;
            }

            return Guid.TryParse(root.GetProperty("sub").GetString(), out var userId)
                ? new TokenClaims(userId, expires)
                : null;
        }
        catch (Exception exception) when (
            exception is FormatException
                or JsonException
                or KeyNotFoundException
                or InvalidOperationException
                or ArgumentOutOfRangeException)
        {
            return null;
        }
    }

    private byte[] Sign(string signingInput)
        => HMACSHA256.HashData(_key, Encoding.ASCII.GetBytes(signingInput));

    private static string Base64Url(byte[] data)
        => Convert.ToBase64String(data)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');

    private static byte[] FromBase64Url(string value)
    {
        var padded = value.Replace('-', '+').Replace('_', '/');

        padded = (padded.Length % 4) switch
        {
            2 => padded + "==",
            3 => padded + "=",
            0 => padded,
            _ => throw new FormatException("Invalid base64url length.")
        };

        return Convert.FromBase64String(padded);
    }
}
