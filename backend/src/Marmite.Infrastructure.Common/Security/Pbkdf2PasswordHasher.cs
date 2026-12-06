using System.Security.Cryptography;
using Marmite.Application.Abstractions;

namespace Marmite.Infrastructure.Common.Security;

/// <summary>
/// BR-032 : condensé salé PBKDF2-HMAC-SHA512. Le format stocké est
/// <c>v1.&lt;itérations&gt;.&lt;sel base64&gt;.&lt;condensé base64&gt;</c>, ce qui permet
/// d'augmenter les itérations plus tard sans invalider les comptes existants.
/// </summary>
public sealed class Pbkdf2PasswordHasher : IPasswordHasher
{
    private const int DefaultIterations = 210_000;
    private const int SaltSize = 16;
    private const int HashSize = 32;

    private readonly int _iterations;

    public Pbkdf2PasswordHasher(int iterations = DefaultIterations)
    {
        if (iterations < 1_000)
        {
            throw new ArgumentOutOfRangeException(
                nameof(iterations),
                "At least 1000 iterations are required.");
        }

        _iterations = iterations;
    }

    public string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = Derive(password, salt, _iterations);

        return $"v1.{_iterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
    }

    public bool Verify(string hash, string password)
    {
        var parts = (hash ?? string.Empty).Split('.');

        if (parts.Length != 4 ||
            parts[0] != "v1" ||
            !int.TryParse(parts[1], out var iterations) ||
            iterations < 1_000 ||
            iterations > 5_000_000)
        {
            return false;
        }

        try
        {
            var salt = Convert.FromBase64String(parts[2]);
            var expected = Convert.FromBase64String(parts[3]);
            var actual = Derive(password ?? string.Empty, salt, iterations, expected.Length);

            return CryptographicOperations.FixedTimeEquals(expected, actual);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static byte[] Derive(
        string password,
        byte[] salt,
        int iterations,
        int length = HashSize)
    {
        return Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            iterations,
            HashAlgorithmName.SHA512,
            length);
    }
}
