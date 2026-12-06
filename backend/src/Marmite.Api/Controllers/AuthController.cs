using Marmite.Application.Auth;
using Marmite.Contracts.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Marmite.Api.Controllers;

[Route("api/auth")]
public sealed class AuthController : MarmiteControllerBase
{
    [HttpPost("register")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> Register(
        RegisterRequest request,
        [FromServices] RegisterHandler handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.Handle(
            new RegisterCommand(
                request.Email,
                request.Password,
                request.DisplayName,
                request.Role,
                request.Cook is { } cook
                    ? new CookProfileInput(
                        cook.BusinessName,
                        cook.ActivityType,
                        cook.Address,
                        cook.Latitude,
                        cook.Longitude,
                        cook.RegistrationNumber)
                    : null),
            cancellationToken);

        return result.IsFailure
            ? Fail(result.Error)
            : StatusCode(StatusCodes.Status201Created, result.Value);
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> Login(
        LoginRequest request,
        [FromServices] LoginHandler handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.Handle(
            new LoginCommand(request.Email, request.Password),
            cancellationToken);

        return result.IsFailure ? Fail(result.Error) : Ok(result.Value);
    }

    /// <summary>Renvoie le compte courant, y compris s'il est suspendu (pour l'afficher).</summary>
    [HttpGet("me")]
    public async Task<IActionResult> Me(
        [FromServices] GetCurrentUserHandler handler,
        CancellationToken cancellationToken)
    {
        var identity = Identity;

        if (identity is null)
        {
            return Fail(new(
                "Auth.Unauthorized",
                "Authentication is required."));
        }

        var result = await handler.Handle(identity.User.Id, cancellationToken);

        return result.IsFailure ? Fail(result.Error) : Ok(result.Value);
    }
}
