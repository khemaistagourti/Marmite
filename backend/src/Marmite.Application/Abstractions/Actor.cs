using Marmite.Domain.Cooks;
using Marmite.Domain.Users;

namespace Marmite.Application.Abstractions;

/// <summary>
/// Identité de l'appelant, résolue côté serveur à chaque requête (BR-012, BR-033).
/// </summary>
public sealed record Actor(
    UserId UserId,
    Role Role,
    string DisplayName,
    CookId? CookId = null,
    bool CookCanSell = false)
{
    public bool IsAdmin => Role == Role.Admin;

    public bool IsCustomer => Role == Role.Customer;

    public bool IsCook => Role == Role.Cook && CookId is not null;
}
