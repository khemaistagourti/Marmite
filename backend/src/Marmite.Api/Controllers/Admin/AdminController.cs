using Marmite.Application.Admin;
using Marmite.Application.Cooks.ActivateCook;
using Marmite.Application.Cooks.DeactivateCook;
using Marmite.Application.Cooks.RejectCook;
using Marmite.Application.Cooks.SuspendCook;
using Marmite.Application.Meals;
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

    /// <summary>
    /// Chiffres clés pour l'administrateur : inscrits, vendeurs, offres publiées, commandes.
    /// Calculé à partir des requêtes existantes, sans rien modifier en base.
    /// </summary>
    [HttpGet("stats")]
    public Task<IActionResult> Stats(
        [FromServices] AdminQueries queries,
        [FromServices] OrderQueries orders,
        [FromServices] IMealOfferQueries offers,
        CancellationToken cancellationToken)
    {
        return WithActor(async actor =>
        {
            var users = await queries.ListUsersAsync(actor, null, cancellationToken);

            if (users.IsFailure)
            {
                return Fail(users.Error);
            }

            var cooks = await queries.ListCooksAsync(actor, null, cancellationToken);

            if (cooks.IsFailure)
            {
                return Fail(cooks.Error);
            }

            var allOrders = await orders.ListAllAsync(actor, null, null, cancellationToken);

            if (allOrders.IsFailure)
            {
                return Fail(allOrders.Error);
            }

            var now = DateTimeOffset.UtcNow;
            var sinceWeek = now.AddDays(-7);

            var offersTotal = 0;
            var offersActive = 0;
            var offersWithdrawn = 0;
            var offersLast7Days = 0;
            DateTimeOffset? latestOfferAt = null;

            foreach (var cook in cooks.Value)
            {
                var cookOffers = await offers.ListByCookAsync(new CookId(cook.Id), cancellationToken);

                foreach (var offer in cookOffers)
                {
                    offersTotal++;

                    if (offer.IsWithdrawn)
                    {
                        offersWithdrawn++;
                    }
                    else if (offer.AvailableQuantity > 0 && (offer.PickupUntil is null || offer.PickupUntil > now))
                    {
                        offersActive++;
                    }

                    if (offer.CreatedAt >= sinceWeek)
                    {
                        offersLast7Days++;
                    }

                    if (latestOfferAt is null || offer.CreatedAt > latestOfferAt)
                    {
                        latestOfferAt = offer.CreatedAt;
                    }
                }
            }

            return Ok(new
            {
                generatedAt = now,
                users = new
                {
                    total = users.Value.Count,
                    last7Days = users.Value.Count(u => u.CreatedAt >= sinceWeek),
                    latestAt = users.Value.Max(u => (DateTimeOffset?)u.CreatedAt),
                    byRole = users.Value.GroupBy(u => u.Role).ToDictionary(g => g.Key, g => g.Count()),
                    byStatus = users.Value.GroupBy(u => u.Status).ToDictionary(g => g.Key, g => g.Count()),
                },
                cooks = new
                {
                    total = cooks.Value.Count,
                    byStatus = cooks.Value.GroupBy(c => c.Status).ToDictionary(g => g.Key, g => g.Count()),
                },
                offers = new
                {
                    total = offersTotal,
                    active = offersActive,
                    withdrawn = offersWithdrawn,
                    last7Days = offersLast7Days,
                    latestAt = latestOfferAt,
                },
                orders = new
                {
                    total = allOrders.Value.Count,
                    last7Days = allOrders.Value.Count(o => o.CreatedAt >= sinceWeek),
                    byStatus = allOrders.Value.GroupBy(o => o.Status).ToDictionary(g => g.Key, g => g.Count()),
                    byPaymentStatus = allOrders.Value.GroupBy(o => o.PaymentStatus).ToDictionary(g => g.Key, g => g.Count()),
                },
            });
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
