using Marmite.SharedKernel.Primitives;

namespace Marmite.Api.Hosting;

/// <summary>Format d'erreur du contrat d'API : <c>{ "code": "...", "message": "..." }</c>.</summary>
public sealed record ApiError(string Code, string Message)
{
    public static ApiError From(Error error) => new(error.Code, error.Description);
}

public static class ErrorStatus
{
    /// <summary>Correspondance entre un code d'erreur métier et un statut HTTP.</summary>
    public static int For(string code)
    {
        return code switch
        {
            "Auth.Unauthorized" or "Auth.InvalidCredentials" => StatusCodes.Status401Unauthorized,

            "Auth.Forbidden" or
            "Auth.AccountDeactivated" or
            "Cook.NotAuthorized" or
            "User.NotActive" => StatusCodes.Status403Forbidden,

            "Auth.EmailAlreadyUsed" or
            "Concurrency.Conflict" => StatusCodes.Status409Conflict,

            _ when code.EndsWith(".NotFound", StringComparison.Ordinal)
                => StatusCodes.Status404NotFound,

            _ => StatusCodes.Status400BadRequest
        };
    }
}
