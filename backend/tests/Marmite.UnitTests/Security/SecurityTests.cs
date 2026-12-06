using System.Security.Cryptography;
using System.Text;
using Marmite.Domain.Users;
using Marmite.Infrastructure.Common.Security;
using Marmite.UnitTests.Support;

namespace Marmite.UnitTests.Security;

/// <summary>BR-032 : mots de passe hachés et jetons non falsifiables.</summary>
public sealed class SecurityTests
{
    private const string Key = "unit-test-key-0123456789-0123456789-abcdef";

    private static readonly DateTimeOffset Now = TestWorld.Start;

    private static JwtOptions Options(string key = Key, int minutes = 60) => new()
    {
        Key = key,
        ExpiresMinutes = minutes
    };

    private static User NewUser() =>
        User.Register(UserId.New(), "a@b.test", "A", "hash", Role.Customer, Now);

    private static string B64(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    // ---------- Mots de passe ----------

    [Fact]
    public void Password_hash_verifies_and_is_salted()
    {
        var hasher = new Pbkdf2PasswordHasher();

        var first = hasher.Hash("motdepasse1");
        var second = hasher.Hash("motdepasse1");

        Assert.NotEqual(first, second);
        Assert.True(hasher.Verify(first, "motdepasse1"));
        Assert.True(hasher.Verify(second, "motdepasse1"));
        Assert.False(hasher.Verify(first, "motdepasse2"));
        Assert.False(first.Contains("motdepasse1"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("n'importe quoi")]
    [InlineData("v1.1.AAAA.BBBB")]
    [InlineData("v1.999999999.AAAA.BBBB")]
    [InlineData("v2.210000.AAAA.BBBB")]
    [InlineData("v1.210000.!!!.???")]
    public void Password_verify_rejects_malformed_hashes_without_throwing(string hash)
    {
        Assert.False(new Pbkdf2PasswordHasher().Verify(hash, "x"));
    }

    // ---------- Jetons ----------

    [Fact]
    public void Token_round_trips_and_carries_the_user_id()
    {
        var user = NewUser();
        var service = new HmacJwtTokenService(Options(), new ManualTimeProvider(Now));

        var token = service.Issue(user, Now);
        var claims = service.Validate(token.Value);

        Assert.NotNull(claims);
        Assert.Equal(user.Id.Value, claims!.UserId);
        Assert.Equal(Now.AddMinutes(60).ToUnixTimeSeconds(), token.ExpiresAt.ToUnixTimeSeconds());
    }

    [Fact]
    public void Token_does_not_carry_the_role()
    {
        // Le rôle vient de la base à chaque requête (BR-033) : le jeton ne doit pas le figer.
        var service = new HmacJwtTokenService(Options(), new ManualTimeProvider(Now));
        var token = service.Issue(NewUser(), Now).Value;

        var payload = Encoding.UTF8.GetString(
            Convert.FromBase64String(
                token.Split('.')[1].Replace('-', '+').Replace('_', '/')
                    .PadRight(((token.Split('.')[1].Length + 3) / 4) * 4, '=')));

        Assert.False(payload.Contains("role", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Token_is_rejected_once_expired()
    {
        var clock = new ManualTimeProvider(Now);
        var service = new HmacJwtTokenService(Options(minutes: 10), clock);
        var token = service.Issue(NewUser(), Now).Value;

        clock.Advance(TimeSpan.FromMinutes(9));
        Assert.NotNull(service.Validate(token));

        clock.Advance(TimeSpan.FromMinutes(2));
        Assert.Null(service.Validate(token));
    }

    [Fact]
    public void Token_signed_with_another_key_is_rejected()
    {
        var token = new HmacJwtTokenService(Options("another-key-0123456789-0123456789-abcdef"), new ManualTimeProvider(Now))
            .Issue(NewUser(), Now).Value;

        Assert.Null(new HmacJwtTokenService(Options(), new ManualTimeProvider(Now)).Validate(token));
    }

    [Fact]
    public void Tampered_payload_is_rejected()
    {
        var service = new HmacJwtTokenService(Options(), new ManualTimeProvider(Now));
        var parts = service.Issue(NewUser(), Now).Value.Split('.');

        var forgedPayload = B64(Encoding.UTF8.GetBytes(
            $"{{\"sub\":\"{Guid.NewGuid()}\",\"iss\":\"marmite\",\"aud\":\"marmite-web\",\"exp\":{Now.AddDays(30).ToUnixTimeSeconds()}}}"));

        Assert.Null(service.Validate($"{parts[0]}.{forgedPayload}.{parts[2]}"));
    }

    [Fact]
    public void Token_with_alg_none_is_rejected()
    {
        var service = new HmacJwtTokenService(Options(), new ManualTimeProvider(Now));

        var header = B64(Encoding.UTF8.GetBytes("{\"alg\":\"none\",\"typ\":\"JWT\"}"));
        var payload = B64(Encoding.UTF8.GetBytes(
            $"{{\"sub\":\"{Guid.NewGuid()}\",\"iss\":\"marmite\",\"aud\":\"marmite-web\",\"exp\":{Now.AddDays(1).ToUnixTimeSeconds()}}}"));

        Assert.Null(service.Validate($"{header}.{payload}."));
        Assert.Null(service.Validate($"{header}.{payload}.{B64(HMACSHA256.HashData(Encoding.UTF8.GetBytes(Key), Encoding.UTF8.GetBytes(header + "." + payload)))}"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("a.b")]
    [InlineData("a.b.c.d")]
    [InlineData("pas un jeton")]
    public void Garbage_tokens_are_rejected(string? token)
    {
        Assert.Null(new HmacJwtTokenService(Options(), new ManualTimeProvider(Now)).Validate(token));
    }

    [Fact]
    public void Oversized_token_is_rejected()
    {
        Assert.Null(new HmacJwtTokenService(Options(), new ManualTimeProvider(Now)).Validate(new string('a', 5000)));
    }

    [Fact]
    public void Short_signing_key_is_refused_at_startup()
    {
        Assert.Throws<InvalidOperationException>(() => Options("trop-court").Validate());
        Assert.Throws<InvalidOperationException>(() => Options("").Validate());
    }
}
