using System.Security.Claims;
using System.Text.Encodings.Web;
using Marmite.Api.Hosting;
using Marmite.Application.Abstractions;
using Marmite.Application.Cooks;
using Marmite.Application.Users;
using Marmite.Domain.Cooks;
using Marmite.Domain.Users;
using Marmite.Infrastructure.Common.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace Marmite.Api.Security;

/// <summary>Compte et profil vendeur rechargés à chaque requête (BR-033).</summary>
public sealed record ResolvedIdentity(User User, Cook? Cook)
{
    public Actor ToActor() => new(
        User.Id,
        User.Role,
        User.DisplayName,
        Cook?.Id,
        Cook?.CanSell ?? false);
}

/// <summary>
/// Authentifie par jeton Bearer. Le rôle et le statut proviennent de la base, pas du
/// jeton : une suspension prend effet immédiatement (BR-023, BR-033).
/// </summary>
public sealed class MarmiteAuthenticationHandler
    : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public new const string Scheme = "Marmite";
    public const string IdentityItemKey = "marmite.identity";

    private readonly HmacJwtTokenService _tokens;
    private readonly IUserRepository _users;
    private readonly ICookQueries _cooks;

    public MarmiteAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        HmacJwtTokenService tokens,
        IUserRepository users,
        ICookQueries cooks)
        : base(options, logger, encoder)
    {
        _tokens = tokens;
        _users = users;
        _cooks = cooks;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("Authorization", out var header))
        {
            return AuthenticateResult.NoResult();
        }

        var value = header.ToString();

        if (!value.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return AuthenticateResult.NoResult();
        }

        var claims = _tokens.Validate(value["Bearer ".Length..].Trim());

        if (claims is null)
        {
            return AuthenticateResult.Fail("Invalid token.");
        }

        var user = await _users.GetByIdAsync(
            new UserId(claims.UserId),
            Context.RequestAborted);

        if (user is null)
        {
            return AuthenticateResult.Fail("Unknown user.");
        }

        var cook = user.Role == Role.Cook
            ? await _cooks.GetByUserIdAsync(user.Id, Context.RequestAborted)
            : null;

        Context.Items[IdentityItemKey] = new ResolvedIdentity(user, cook);

        var identity = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, user.Id.Value.ToString()),
                new Claim(ClaimTypes.Role, user.Role.ToString())
            ],
            Scheme);

        return AuthenticateResult.Success(
            new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        Response.Headers.WWWAuthenticate = "Bearer";

        return Response.WriteAsJsonAsync(
            new ApiError("Auth.Unauthorized", "Authentication is required."));
    }

    protected override Task HandleForbiddenAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;

        return Response.WriteAsJsonAsync(
            new ApiError("Auth.Forbidden", "You are not allowed to perform this action."));
    }
}
