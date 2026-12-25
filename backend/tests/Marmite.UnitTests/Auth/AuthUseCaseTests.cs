using Marmite.Application.Auth;
using Marmite.Application.Seeding;
using Marmite.Domain.Cooks;
using Marmite.Domain.Users;
using Marmite.Infrastructure.Common.Security;
using Marmite.UnitTests.Support;

namespace Marmite.UnitTests.Auth;

/// <summary>BR-030..034 : inscription, connexion, comptes inactifs.</summary>
public sealed class AuthUseCaseTests
{
    private readonly TestWorld _w = new();
    private readonly HmacJwtTokenService _tokens;

    private static readonly CancellationToken Ct = CancellationToken.None;

    public AuthUseCaseTests()
    {
        _tokens = new HmacJwtTokenService(
            new JwtOptions { Key = "unit-test-key-0123456789-0123456789-abcdef" },
            _w.Time);
    }

    private RegisterHandler Register => new(_w.Users, _w.Users, _w.Cooks, _w.Hasher, _tokens, _w.Time);
    private LoginHandler Login => new(_w.Users, _w.Cooks, _w.Hasher, _tokens, _w.Time);

    private static CookProfileInput Profile => new(
        "Chez Test", ActivityType.HomeCook, "1 rue X, Paris", 48.85, 2.35, "123");

    [Fact]
    public async Task Customer_registers_active_and_gets_a_session()
    {
        var result = await Register.Handle(
            new RegisterCommand("Nouveau@Test.fr ", "motdepasse1", "Nouveau", Role.Customer, null), Ct);

        Assert.True(result.IsSuccess, result.IsFailure ? result.Error.Code : "");
        Assert.Equal("Customer", result.Value.User.Role);
        Assert.Equal("Active", result.Value.User.Status);
        Assert.Equal("nouveau@test.fr", result.Value.User.Email);
        Assert.NotNull(_tokens.Validate(result.Value.AccessToken));
    }

    [Fact]
    public async Task Cook_registers_pending_validation_and_cannot_sell_yet()
    {
        var result = await Register.Handle(
            new RegisterCommand("cook@test.fr", "motdepasse1", "Cook", Role.Cook, Profile), Ct);

        Assert.True(result.IsSuccess, result.IsFailure ? result.Error.Code : "");
        Assert.Equal("PendingValidation", result.Value.User.CookStatus);
        Assert.NotNull(result.Value.User.CookId);

        var cook = _w.Store.Cooks.Values.Single(c => c.UserId.Value == result.Value.User.Id);
        Assert.False(cook.CanSell);
    }

    [Fact]
    public async Task Cook_registration_requires_business_details()
    {
        var result = await Register.Handle(
            new RegisterCommand("cook@test.fr", "motdepasse1", "Cook", Role.Cook, null), Ct);

        Assert.Equal("Auth.CookDetailsRequired", result.Error.Code);
    }

    [Fact]
    public async Task Admin_cannot_be_created_by_self_registration()
    {
        var result = await Register.Handle(
            new RegisterCommand("pirate@test.fr", "motdepasse1", "Pirate", Role.Admin, null), Ct);

        Assert.Equal("Auth.InvalidInput", result.Error.Code);
        Assert.Null(_w.Store.Users.Values.FirstOrDefault(u => u.Email == "pirate@test.fr"));
    }

    [Fact]
    public async Task Weak_password_and_duplicate_email_are_refused()
    {
        Assert.Equal("Auth.WeakPassword",
            (await Register.Handle(new RegisterCommand("a@test.fr", "court", "A", Role.Customer, null), Ct)).Error.Code);

        Assert.Equal("Auth.EmailAlreadyUsed",
            (await Register.Handle(new RegisterCommand("CLIENT@test.local", "motdepasse1", "A", Role.Customer, null), Ct)).Error.Code);
    }

    [Fact]
    public async Task Password_is_stored_hashed()
    {
        await Register.Handle(new RegisterCommand("h@test.fr", "motdepasse1", "H", Role.Customer, null), Ct);

        var user = _w.Store.Users.Values.Single(u => u.Email == "h@test.fr");

        Assert.False(user.PasswordHash.Contains("motdepasse1"));
        Assert.True(_w.Hasher.Verify(user.PasswordHash, "motdepasse1"));
    }

    [Fact]
    public async Task Login_succeeds_with_right_credentials_and_fails_identically_otherwise()
    {
        await Register.Handle(new RegisterCommand("l@test.fr", "motdepasse1", "L", Role.Customer, null), Ct);

        var good = await Login.Handle(new LoginCommand("L@TEST.fr", "motdepasse1"), Ct);
        var badPassword = await Login.Handle(new LoginCommand("l@test.fr", "faux-mot-de-passe"), Ct);
        var unknown = await Login.Handle(new LoginCommand("inconnu@test.fr", "motdepasse1"), Ct);

        Assert.True(good.IsSuccess);
        Assert.Equal("Auth.InvalidCredentials", badPassword.Error.Code);
        Assert.Equal("Auth.InvalidCredentials", unknown.Error.Code);
        Assert.Equal(badPassword.Error.Description, unknown.Error.Description);
    }

    [Fact]
    public async Task Deactivated_account_cannot_log_in_but_suspended_account_still_can()
    {
        await Register.Handle(new RegisterCommand("s@test.fr", "motdepasse1", "S", Role.Customer, null), Ct);
        var user = _w.Store.Users.Values.Single(u => u.Email == "s@test.fr");

        user.Suspend();
        Assert.True((await Login.Handle(new LoginCommand("s@test.fr", "motdepasse1"), Ct)).IsSuccess);

        user.Deactivate();
        Assert.Equal("Auth.AccountDeactivated",
            (await Login.Handle(new LoginCommand("s@test.fr", "motdepasse1"), Ct)).Error.Code);
    }

    [Fact]
    public async Task Admin_is_created_from_configuration_once()
    {
        var handler = new EnsureAdminHandler(_w.Users, _w.Users, _w.Hasher, _w.Time);

        Assert.True(await handler.Handle("root@test.fr", "admin1234", "Root", Ct));
        Assert.False(await handler.Handle("root@test.fr", "admin1234", "Root", Ct));

        var admin = _w.Store.Users.Values.Single(u => u.Email == "root@test.fr");
        Assert.Equal(Role.Admin, admin.Role);
        Assert.True(_w.Hasher.Verify(admin.PasswordHash, "admin1234"));
    }
}
