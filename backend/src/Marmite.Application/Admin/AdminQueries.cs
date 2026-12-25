using Marmite.Application.Abstractions;
using Marmite.Application.Cooks;
using Marmite.Application.Users;
using Marmite.Domain.Cooks;
using Marmite.Domain.Users;
using Marmite.SharedKernel.Primitives;

namespace Marmite.Application.Admin;

public sealed record AdminCookView(
    Guid Id,
    Guid UserId,
    string BusinessName,
    string ActivityType,
    string Address,
    string? RegistrationNumber,
    string Status,
    DateTimeOffset CreatedAt);

public sealed record AdminUserView(
    Guid Id,
    string Email,
    string DisplayName,
    string Role,
    string Status,
    DateTimeOffset CreatedAt);

/// <summary>BR-024, BR-104 : consultation par l'administrateur.</summary>
public sealed class AdminQueries
{
    private readonly ICookQueries _cooks;
    private readonly IUserQueries _users;

    public AdminQueries(ICookQueries cooks, IUserQueries users)
    {
        _cooks = cooks;
        _users = users;
    }

    public async Task<Result<IReadOnlyList<AdminCookView>>> ListCooksAsync(
        Actor actor,
        CookStatus? status,
        CancellationToken cancellationToken)
    {
        if (!actor.IsAdmin)
        {
            return Result<IReadOnlyList<AdminCookView>>.Failure(Forbidden);
        }

        var cooks = await _cooks.ListAsync(status, cancellationToken);

        return Result<IReadOnlyList<AdminCookView>>.Success(
            cooks
                .OrderBy(c => c.Status)
                .ThenByDescending(c => c.CreatedAt)
                .Select(c => new AdminCookView(
                    c.Id.Value,
                    c.UserId.Value,
                    c.BusinessName,
                    c.ActivityType.ToString(),
                    c.Address,
                    c.RegistrationNumber,
                    c.Status.ToString(),
                    c.CreatedAt))
                .ToList());
    }

    public async Task<Result<IReadOnlyList<AdminUserView>>> ListUsersAsync(
        Actor actor,
        UserStatus? status,
        CancellationToken cancellationToken)
    {
        if (!actor.IsAdmin)
        {
            return Result<IReadOnlyList<AdminUserView>>.Failure(Forbidden);
        }

        var users = await _users.ListAsync(status, cancellationToken);

        return Result<IReadOnlyList<AdminUserView>>.Success(
            users
                .OrderByDescending(u => u.CreatedAt)
                .Select(u => new AdminUserView(
                    u.Id.Value,
                    u.Email,
                    u.DisplayName,
                    u.Role.ToString(),
                    u.Status.ToString(),
                    u.CreatedAt))
                .ToList());
    }

    private static readonly Error Forbidden =
        new("Auth.Forbidden", "This action is reserved to administrators.");
}
