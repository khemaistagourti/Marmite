using System.Globalization;

namespace Marmite.Infrastructure.Common.Postgres;

/// <summary>
/// Accepte une chaîne de connexion Npgsql telle quelle, ou une URL
/// <c>postgres://utilisateur:motdepasse@hôte:port/base?sslmode=require</c>, format fourni
/// par la plupart des hébergeurs (Render, Neon, Supabase, Heroku).
/// </summary>
public static class PostgresConnectionString
{
    public static string? Resolve(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        value = value.Trim();

        if (!value.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) &&
            !value.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
        {
            return value;
        }

        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri) || string.IsNullOrEmpty(uri.Host))
        {
            throw new FormatException("The PostgreSQL connection URL is not valid.");
        }

        var credentials = uri.UserInfo.Split(':', 2);
        var user = Uri.UnescapeDataString(credentials[0]);
        var password = credentials.Length > 1 ? Uri.UnescapeDataString(credentials[1]) : string.Empty;
        var database = Uri.UnescapeDataString(uri.AbsolutePath.Trim('/'));
        var port = uri.Port > 0 ? uri.Port : 5432;

        // Les bases hébergées exigent TLS ; ?sslmode=disable le désactive (Docker local).
        var sslMode = "Require";

        foreach (var pair in uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = pair.Split('=', 2);

            if (parts.Length == 2 && parts[0].Equals("sslmode", StringComparison.OrdinalIgnoreCase))
            {
                sslMode = parts[1].ToLowerInvariant() switch
                {
                    "disable" => "Disable",
                    "allow" => "Allow",
                    "prefer" => "Prefer",
                    "verify-ca" => "VerifyCA",
                    "verify-full" => "VerifyFull",
                    _ => "Require"
                };
            }
        }

        var parts2 = new List<string>
        {
            $"Host={Quote(uri.Host)}",
            $"Port={port.ToString(CultureInfo.InvariantCulture)}",
            $"Username={Quote(user)}",
            $"Password={Quote(password)}",
            $"Database={Quote(database)}",
            $"SSL Mode={sslMode}"
        };

        if (sslMode == "Require")
        {
            // Chiffrement sans vérification de la chaîne de certificats : les hébergeurs
            // gratuits utilisent souvent des certificats propres à leur plateforme.
            parts2.Add("Trust Server Certificate=true");
        }

        return string.Join(';', parts2);
    }

    private static string Quote(string value)
        => "\"" + value.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
}
