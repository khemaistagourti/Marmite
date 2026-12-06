using Marmite.Application.Cooks;
using Marmite.Application.Meals;
using Marmite.Domain.Orders;
using Marmite.SharedKernel.Primitives;

namespace Marmite.Application.Orders.CreateOrder;

/// <summary>
/// BR-301, BR-401, BR-410, BR-414 : crée une commande et réserve la quantité dans
/// la même opération.
/// </summary>
public sealed class CreateOrderHandler
{
    private readonly IOrderRepository _orders;
    private readonly IMealOfferRepository _offers;
    private readonly ICookRepository _cooks;
    private readonly TimeProvider _time;

    public CreateOrderHandler(
        IOrderRepository orders,
        IMealOfferRepository offers,
        ICookRepository cooks,
        TimeProvider? time = null)
    {
        _orders = orders;
        _offers = offers;
        _cooks = cooks;
        _time = time ?? TimeProvider.System;
    }

    public async Task<Result<OrderId>> Handle(
        CreateOrderCommand command,
        CancellationToken cancellationToken)
    {
        var actor = command.Actor;

        if (!actor.IsCustomer)
        {
            return Fail("Auth.Forbidden", "Only customers can place orders.");
        }

        var now = _time.GetUtcNow();

        var offer = await _offers.GetByIdAsync(
            command.OfferId,
            cancellationToken);

        if (offer is null || offer.IsWithdrawn)
        {
            return Fail("Offer.NotFound", "Offer was not found.");
        }

        var cook = await _cooks.GetByIdAsync(
            offer.CookId,
            cancellationToken);

        // BR-103, BR-207 : pas de nouvelle commande chez un vendeur non autorisé.
        if (cook is null || !cook.CanSell)
        {
            return Fail("Cook.NotAuthorized", "The cook is not authorized to sell.");
        }

        // BR-677 : le créneau de retrait est terminé.
        if (offer.PickupUntil is { } until && until <= now)
        {
            return Fail("Offer.PickupWindowEnded", "The pickup window of this offer has ended.");
        }

        // BR-203..206, BR-710 : une réservation refusée ne modifie rien (BR-712).
        var reservation = offer.ReserveQuantity(command.Quantity);

        if (reservation.IsFailure)
        {
            return Result<OrderId>.Failure(reservation.Error);
        }

        var line = OrderLine.Create(offer.Id, command.Quantity);

        var order = Order.Create(
            line,
            actor.UserId,
            offer.CookId,
            offer.Price,
            now);

        order.AddEvent(OrderEventTypes.Created, now, actor.DisplayName);

        await _orders.AddAsync(order, cancellationToken);

        // Une seule sauvegarde : commande et stock sont enregistrés ensemble (BR-711).
        await _orders.SaveChangesAsync(cancellationToken);

        return Result<OrderId>.Success(order.Id);
    }

    private static Result<OrderId> Fail(string code, string message)
        => Result<OrderId>.Failure(new Error(code, message));
}
