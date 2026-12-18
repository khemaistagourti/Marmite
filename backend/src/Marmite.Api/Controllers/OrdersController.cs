using Marmite.Application.Orders;
using Marmite.Application.Orders.AllocateOrderLine;
using Marmite.Application.Orders.CompleteOrder;
using Marmite.Application.Orders.ConfirmOrder;
using Marmite.Application.Orders.CreateOrder;
using Marmite.Application.Orders.MarkReadyForPickup;
using Marmite.Contracts.Orders;
using Marmite.Domain.Meals;
using Marmite.Domain.Orders;
using Marmite.SharedKernel.Primitives;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Marmite.Api.Controllers;

/// <summary>
/// Commandes. Les commandes sont identifiées par un identifiant technique ; le code de
/// remise ne sert jamais d'identifiant (BR-411). Chaque action vérifie le rôle et la
/// propriété côté serveur (BR-034, BR-622).
/// </summary>
[Route("api/orders")]
public sealed class OrdersController : MarmiteControllerBase
{
    private readonly OrderQueries _queries;

    public OrdersController(OrderQueries queries)
    {
        _queries = queries;
    }

    [HttpPost]
    public Task<IActionResult> Create(
        CreateOrderRequest request,
        [FromServices] CreateOrderHandler handler,
        CancellationToken cancellationToken)
    {
        return WithActor(async actor =>
        {
            var result = await handler.Handle(
                new CreateOrderCommand(actor, new MealId(request.OfferId), request.Quantity),
                cancellationToken);

            if (result.IsFailure)
            {
                return Fail(result.Error);
            }

            var view = await _queries.GetAsync(actor, result.Value, cancellationToken);

            return view.IsFailure
                ? Fail(view.Error)
                : Created($"/api/orders/{result.Value}", view.Value);
        });
    }

    [HttpGet("mine")]
    public Task<IActionResult> Mine(CancellationToken cancellationToken)
    {
        return WithActor(async actor =>
        {
            var result = await _queries.ListMineAsync(actor, cancellationToken);

            return result.IsFailure ? Fail(result.Error) : Ok(result.Value);
        });
    }

    [HttpGet("{orderId:guid}")]
    public Task<IActionResult> Get(Guid orderId, CancellationToken cancellationToken)
    {
        return WithActor(async actor =>
        {
            var result = await _queries.GetAsync(actor, new OrderId(orderId), cancellationToken);

            return result.IsFailure ? Fail(result.Error) : Ok(result.Value);
        });
    }

    [HttpGet("{orderId:guid}/events")]
    public Task<IActionResult> Events(Guid orderId, CancellationToken cancellationToken)
    {
        return WithActor(async actor =>
        {
            var result = await _queries.EventsAsync(actor, new OrderId(orderId), cancellationToken);

            return result.IsFailure ? Fail(result.Error) : Ok(result.Value);
        });
    }

    [HttpPost("{orderId:guid}/pay")]
    public Task<IActionResult> Pay(
        Guid orderId,
        PayOrderRequest request,
        [FromServices] PayOrderHandler handler,
        CancellationToken cancellationToken)
    {
        return Act(
            orderId,
            actor => handler.Handle(
                new PayOrderCommand(actor, new OrderId(orderId), request.Method),
                cancellationToken),
            cancellationToken);
    }

    /// <summary>
    /// Ouvre la page de paiement sécurisée (paiement en ligne). Le paiement n'est validé
    /// que par la confirmation du prestataire (webhook), jamais par cet appel (BR-522).
    /// </summary>
    [HttpPost("{orderId:guid}/checkout")]
    public Task<IActionResult> Checkout(
        Guid orderId,
        PayOrderRequest request,
        [FromServices] StartCheckoutHandler handler,
        CancellationToken cancellationToken)
    {
        return WithActor(async actor =>
        {
            var result = await handler.Handle(
                new StartCheckoutCommand(actor, new OrderId(orderId), request.Method),
                cancellationToken);

            return result.IsFailure
                ? Fail(result.Error)
                : Ok(new CheckoutSessionDto(result.Value.Url));
        });
    }

    [HttpPost("{orderId:guid}/cancel")]
    public Task<IActionResult> Cancel(
        Guid orderId,
        [FromServices] CancelOrderHandler handler,
        CancellationToken cancellationToken)
    {
        return Act(
            orderId,
            actor => handler.Handle(
                new CancelOrderCommand(actor, new OrderId(orderId)),
                cancellationToken),
            cancellationToken);
    }

    [HttpPost("{orderId:guid}/allocate")]
    public Task<IActionResult> Allocate(
        Guid orderId,
        AllocateOrderLineRequest request,
        [FromServices] AllocateOrderLineHandler handler,
        CancellationToken cancellationToken)
    {
        return Act(
            orderId,
            actor => handler.Handle(
                new AllocateOrderLineCommand(actor, new OrderId(orderId), request.Quantity),
                cancellationToken),
            cancellationToken);
    }

    [HttpPost("{orderId:guid}/confirm")]
    public Task<IActionResult> Confirm(
        Guid orderId,
        [FromServices] ConfirmOrderHandler handler,
        CancellationToken cancellationToken)
    {
        return Act(
            orderId,
            actor => handler.Handle(
                new ConfirmOrderCommand(actor, new OrderId(orderId)),
                cancellationToken),
            cancellationToken);
    }

    [HttpPost("{orderId:guid}/ready")]
    public Task<IActionResult> Ready(
        Guid orderId,
        [FromServices] MarkReadyForPickupHandler handler,
        CancellationToken cancellationToken)
    {
        return Act(
            orderId,
            actor => handler.Handle(
                new MarkReadyForPickupCommand(actor, new OrderId(orderId)),
                cancellationToken),
            cancellationToken);
    }

    [HttpPost("{orderId:guid}/complete")]
    public Task<IActionResult> Complete(
        Guid orderId,
        CompleteOrderRequest request,
        [FromServices] CompleteOrderHandler handler,
        CancellationToken cancellationToken)
    {
        return Act(
            orderId,
            actor => handler.Handle(
                new CompleteOrderCommand(actor, new OrderId(orderId), request.PickupCode ?? string.Empty),
                cancellationToken),
            cancellationToken);
    }

    /// <summary>
    /// Exécute une action puis renvoie la commande à jour. Même en cas de refus, la
    /// réponse est celle du contrat d'erreur.
    /// </summary>
    private Task<IActionResult> Act(
        Guid orderId,
        Func<Marmite.Application.Abstractions.Actor, Task<Result>> action,
        CancellationToken cancellationToken)
    {
        return WithActor(async actor =>
        {
            var result = await action(actor);

            if (result.IsFailure)
            {
                return Fail(result.Error);
            }

            var view = await _queries.GetAsync(actor, new OrderId(orderId), cancellationToken);

            return view.IsFailure ? Fail(view.Error) : Ok(view.Value);
        });
    }
}

/// <summary>Commandes du vendeur connecté.</summary>
[Route("api/cook/orders")]
[Authorize(Roles = "Cook")]
public sealed class CookOrdersController : MarmiteControllerBase
{
    [HttpGet]
    public Task<IActionResult> List(
        [FromQuery] string? status,
        [FromServices] OrderQueries queries,
        CancellationToken cancellationToken)
    {
        if (!TryParseEnum<OrderStatus>(status, out var orderStatus))
        {
            return Task.FromResult(InvalidFilter("status"));
        }

        return WithActor(async actor =>
        {
            var result = await queries.ListForCookAsync(actor, orderStatus, cancellationToken);

            return result.IsFailure ? Fail(result.Error) : Ok(result.Value);
        });
    }
}
