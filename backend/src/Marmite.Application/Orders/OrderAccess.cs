using Marmite.Application.Abstractions;
using Marmite.Domain.Orders;
using Marmite.SharedKernel.Primitives;

namespace Marmite.Application.Orders;

/// <summary>
/// Règles d'accès aux commandes (BR-034, BR-622). Une commande qui ne concerne pas
/// l'appelant est signalée comme introuvable, sans révéler son existence.
/// </summary>
internal static class OrderAccess
{
    public static readonly Error NotFound =
        new("Order.NotFound", "Order was not found.");

    public static bool CanView(Order order, Actor actor)
    {
        return actor.IsAdmin
            || (actor.IsCustomer && order.CustomerId == actor.UserId)
            || (actor.IsCook && order.CookId == actor.CookId);
    }

    /// <summary>Contrôle d'accès pour les actions réservées au vendeur concerné.</summary>
    public static Result CheckCook(Order? order, Actor actor, bool requireSelling)
    {
        if (order is null || !CanView(order, actor))
        {
            return Result.Failure(NotFound);
        }

        if (!actor.IsCook)
        {
            return Result.Failure(
                new Error(
                    "Auth.Forbidden",
                    "This action is reserved to the cook of the order."));
        }

        // BR-103 : un vendeur non autorisé ne traite pas de commande.
        if (requireSelling && !actor.CookCanSell)
        {
            return Result.Failure(
                new Error(
                    "Cook.NotAuthorized",
                    "The cook is not authorized to sell."));
        }

        return Result.Success();
    }

    /// <summary>Contrôle d'accès pour les actions réservées au client propriétaire.</summary>
    public static Result CheckCustomer(Order? order, Actor actor)
    {
        if (order is null || !CanView(order, actor))
        {
            return Result.Failure(NotFound);
        }

        if (!actor.IsCustomer)
        {
            return Result.Failure(
                new Error(
                    "Auth.Forbidden",
                    "Only the customer can perform this action."));
        }

        return Result.Success();
    }
}
