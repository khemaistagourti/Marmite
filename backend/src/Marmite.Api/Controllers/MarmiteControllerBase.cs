using Marmite.Api.Hosting;
using Marmite.Api.Security;
using Marmite.Application.Abstractions;
using Marmite.SharedKernel.Primitives;
using Microsoft.AspNetCore.Mvc;

namespace Marmite.Api.Controllers;

[ApiController]
public abstract class MarmiteControllerBase : ControllerBase
{
    protected ResolvedIdentity? Identity =>
        HttpContext.Items[MarmiteAuthenticationHandler.IdentityItemKey] as ResolvedIdentity;

    /// <summary>
    /// Résout l'appelant. BR-023, BR-033 : un compte non actif ne peut accomplir
    /// aucune opération protégée.
    /// </summary>
    protected Result<Actor> RequireActor()
    {
        var identity = Identity;

        if (identity is null)
        {
            return Result<Actor>.Failure(
                new Error("Auth.Unauthorized", "Authentication is required."));
        }

        if (!identity.User.IsActive)
        {
            return Result<Actor>.Failure(
                new Error("User.NotActive", "The account is not active."));
        }

        return Result<Actor>.Success(identity.ToActor());
    }

    protected IActionResult Fail(Error error)
        => StatusCode(ErrorStatus.For(error.Code), ApiError.From(error));

    protected async Task<IActionResult> WithActor(
        Func<Actor, Task<IActionResult>> action)
    {
        var actor = RequireActor();

        return actor.IsFailure
            ? Fail(actor.Error)
            : await action(actor.Value);
    }

    protected static bool TryParseEnum<T>(string? value, out T? parsed)
        where T : struct, Enum
    {
        parsed = null;

        if (string.IsNullOrWhiteSpace(value))
        {
            return true;
        }

        if (Enum.TryParse<T>(value, ignoreCase: true, out var result) &&
            Enum.IsDefined(result))
        {
            parsed = result;
            return true;
        }

        return false;
    }

    protected IActionResult InvalidFilter(string name)
        => BadRequest(new ApiError("Query.InvalidFilter", $"The '{name}' filter is not valid."));
}
