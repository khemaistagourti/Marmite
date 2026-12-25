using Marmite.Application.Admin;
using Marmite.Application.Cooks.ActivateCook;
using Marmite.Application.Cooks.DeactivateCook;
using Marmite.Application.Cooks.RejectCook;
using Marmite.Application.Cooks.SuspendCook;
using Marmite.Application.Orders;
using Marmite.Application.Users.ActivateUser;
using Marmite.Application.Users.DeactivateUser;
using Marmite.Application.Users.SuspendUser;
using Marmite.Domain.Cooks;
using Marmite.Domain.Orders;
using Marmite.Domain.Users;
using Marmite.SharedKernel.Primitives;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Marmite.Api.Controllers.Admin;

/// <summary>
/// Administration : validation, suspension et supervision (BR-024, BR-104, BR-600).
/// Une suspension ne supprime aucun historique (BR-106).
/// </summary>
[Route("api/admin")]
[Authorize(Roles = "Admin")]
public sealed class AdminController : MarmiteControllerBase
{
    [HttpGet("cooks")]
    public Task<IActionResult> Cooks(
        [FromQuery] string? status,
        [FromServices] AdminQueries queries,
        CancellationToken cancellationToken)
    {
        if (!TryParseEnum<CookStatus>(status, out var cookStatus))
        {
            return Task.FromResult(InvalidFilter("status"));
        }

        return WithActor(async actor =>
        {
            var result = await queries.ListCooksAsync(actor, cookStatus, cancellationToken);

            return result.IsFailure ? Fail(result.Error) : Ok(result.Value);
        });
    }

    [HttpPost("cooks/{cookId:guid}/activate")]
    public Task<IActionResult> ActivateCook(
        Guid cookId,
        [FromServices] ActivateCookHandler handler,
        CancellationToken cancellationToken)
        => CookAction(() => handler.Handle(new ActivateCookCommand(new CookId(cookId)), cancellationToken));

    [HttpPost("cooks/{cookId:guid}/reject")]
    public Task<IActionResult> RejectCook(
        Guid cookId,
        [FromServices] RejectCookHandler handler,
        CancellationToken cancellationToken)
        => CookAction(() => handler.Handle(new RejectCookCommand(new CookId(cookId)), cancellationToken));

    [HttpPost("cooks/{cookId:guid}/suspend")]
    public Task<IActionResult> SuspendCook(
        Guid cookId,
        [FromServices] SuspendCookHandler handler,
        CancellationToken cancellationToken)
        => CookAction(() => handler.Handle(new SuspendCookCommand(new CookId(cookId)), cancellationToken));

    [HttpPost("cooks/{cookId:guid}/deactivate")]
    public Task<IActionResult> DeactivateCook(
        Guid cookId,
        [FromServices] DeactivateCookHandler handler,
        CancellationToken cancellationToken)
        => CookAction(() => handler.Handle(new DeactivateCookCommand(new CookId(cookId)), cancellationToken));

    [HttpGet("users")]
    public Task<IActionResult> Users(
        [FromQuery] string? status,
        [FromServices] AdminQueries queries,
        CancellationToken cancellationToken)
    {
        if (!TryParseEnum<UserStatus>(status, out var userStatus))
        {
            return Task.FromResult(InvalidFilter("status"));
        }

        return WithActor(async actor =>
        {
            var result = await queries.ListUsersAsync(actor, userStatus, cancellationToken);

            return result.IsFailure ? Fail(result.Error) : Ok(result.Value);
        });
    }

    [HttpPost("users/{userId:guid}/activate")]
    public Task<IActionResult> ActivateUser(
        Guid userId,
        [FromServices] ActivateUserHandler handler,
        CancellationToken cancellationToken)
        => UserAction(userId, () => handler.Handle(new ActivateUserCommand(new UserId(userId)), cancellationToken));

    [HttpPost("users/{userId:guid}/suspend")]
    public Task<IActionResult> SuspendUser(
        Guid userId,
        [FromServices] SuspendUserHandler handler,
        CancellationToken cancellationToken)
        => UserAction(userId, () => handler.Handle(new SuspendUserCommand(new UserId(userId)), cancellationToken));

    [HttpPost("users/{userId:guid}/deactivate")]
    public Task<IActionResult> DeactivateUser(
        Guid userId,
        [FromServices] DeactivateUserHandler handler,
        CancellationToken cancellationToken)
        => UserAction(userId, () => handler.Handle(new DeactivateUserCommand(new UserId(userId)), cancellationToken));

    [HttpGet("orders")]
    public Task<IActionResult> Orders(
        [FromQuery] string? status,
        [FromQuery] string? paymentStatus,
        [FromServices] OrderQueries queries,
        CancellationToken cancellationToken)
    {
        if (!TryParseEnum<OrderStatus>(status, out var orderStatus))
        {
            return Task.FromResult(InvalidFilter("status"));
        }

        if (!TryParseEnum<PaymentStatus>(paymentStatus, out var payment))
        {
            return Task.FromResult(InvalidFilter("paymentStatus"));
        }

        return WithActor(async actor =>
        {
            var result = await queries.ListAllAsync(actor, orderStatus, payment, cancellationToken);

            return result.IsFailure ? Fail(result.Error) : Ok(result.Value);
        });
    }

    private Task<IActionResult> CookAction(Func<Task<Result>> action)
    {
        return WithActor(async _ =>
        {
            var result = await action();

            return result.IsFailure ? Fail(result.Error) : Ok(new { success = true });
        });
    }

    private Task<IActionResult> UserAction(Guid targetUserId, Func<Task<Result>> action)
    {
        return WithActor(async actor =>
        {
            // Évite qu'un administrateur se verrouille lui-même.
            if (actor.UserId.Value == targetUserId)
            {
                return Fail(new Error(
                    "Admin.CannotChangeOwnStatus",
                    "An administrator cannot change the status of their own account."));
            }

            var result = await action();

            return result.IsFailure ? Fail(result.Error) : Ok(new { success = true });
        });
    }
}
