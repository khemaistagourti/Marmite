using Marmite.Infrastructure.Common.Postgres;

namespace Marmite.UnitTests.Security;

public sealed class PostgresConnectionStringTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Empty_value_gives_null(string? value)
    {
        Assert.Null(PostgresConnectionString.Resolve(value));
    }

    [Fact]
    public void Npgsql_connection_string_is_kept_as_is()
    {
        var value = "Host=localhost;Port=5432;Database=marmite;Username=postgres;Password=postgres";

        Assert.Equal(value, PostgresConnectionString.Resolve(value));
    }

    [Fact]
    public void Url_is_converted_with_tls_required()
    {
        var result = PostgresConnectionString.Resolve("postgres://marmite:s3cret@db.example.com:6543/marmite_db")!;

        Assert.Contains("Host=\"db.example.com\"", result);
        Assert.Contains("Port=6543", result);
        Assert.Contains("Username=\"marmite\"", result);
        Assert.Contains("Password=\"s3cret\"", result);
        Assert.Contains("Database=\"marmite_db\"", result);
        Assert.Contains("SSL Mode=Require", result);
        Assert.Contains("Trust Server Certificate=true", result);
    }

    [Fact]
    public void Url_without_port_uses_5432()
    {
        Assert.Contains("Port=5432", PostgresConnectionString.Resolve("postgresql://u:p@host/db")!);
    }

    [Fact]
    public void Url_credentials_with_special_characters_are_decoded_and_quoted()
    {
        var result = PostgresConnectionString.Resolve("postgres://user:p%40ss%3Bw%22rd@host:5432/db")!;

        Assert.Contains("Password=\"p@ss;w\"\"rd\"", result);
    }

    [Fact]
    public void Url_can_disable_tls_for_local_docker()
    {
        var result = PostgresConnectionString.Resolve("postgres://u:p@postgres:5432/db?sslmode=disable")!;

        Assert.Contains("SSL Mode=Disable", result);
        Assert.DoesNotContain("Trust Server Certificate", result);
    }

    [Fact]
    public void Invalid_url_is_reported()
    {
        Assert.Throws<FormatException>(() => PostgresConnectionString.Resolve("postgres://"));
    }
}
