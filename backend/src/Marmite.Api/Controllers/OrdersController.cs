using Marmite.Application.Orders.AllocateOrderLine;
using Marmite.Application.Orders.ConfirmOrder;
using Marmite.Application.Orders.CreateOrder;
using Marmite.Application.Orders.MarkReadyForPickup;
using Marmite.Contracts.Orders;
using Marmite.Domain.Meals;
using Microsoft.AspNetCore.Mvc;

namespace Marmite.Api.Controllers;

[ApiController]
[Route("api/orders")]
public sealed class OrdersController : ControllerBase
{
    private readonly CreateOrderHandler _createHandler;
    private readonly AllocateOrderLineHandler _allocateHandler;
    private readonly ConfirmOrderHandler _confirmHandler;
    private readonly MarkReadyForPickupHandler _markReadyHandler;
    public OrdersController(
        CreateOrderHandler createHandler,
        AllocateOrderLineHandler allocateHandler,
        ConfirmOrderHandler confirmHandler,
        MarkReadyForPickupHandler markReadyHandler)
    {
        _createHandler = createHandler;
        _allocateHandler = allocateHandler;
        _confirmHandler = confirmHandler;
        _markReadyHandler = markReadyHandler;

    }

    [HttpPost]
    public async Task<IActionResult> CreateOrder(
        CreateOrderRequest request,
        CancellationToken cancellationToken)
    {
        var command = new CreateOrderCommand(
            new MealId(request.MealId),
            request.Quantity);

        var result = await _createHandler.Handle(
            command,
            cancellationToken);

        if (result.IsFailure)
        {
            return BadRequest(new
            {
                Code = result.Error.Code,
                Message = result.Error.Description
            });
        }

        return StatusCode(
            StatusCodes.Status201Created,
            new CreateOrderResponse(result.Value));
    }
    [HttpPost("{pickupCode}/confirm")]
    public async Task<IActionResult> ConfirmOrder(
    string pickupCode,
    CancellationToken cancellationToken)
    {
        var command = new ConfirmOrderCommand(pickupCode);

        var result = await _confirmHandler.Handle(
            command,
            cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.Code switch
            {
                "Order.NotFound" =>
                    NotFound(new
                    {
                        Code = result.Error.Code,
                        Message = result.Error.Description
                    }),

                "Order.LineNotFullyAllocated" or
                "Order.InvalidStatus" =>
                    BadRequest(new
                    {
                        Code = result.Error.Code,
                        Message = result.Error.Description
                    }),

                _ =>
                    StatusCode(
                        StatusCodes.Status500InternalServerError,
                        new
                        {
                            Code = result.Error.Code,
                            Message = result.Error.Description
                        })
            };
        }

        return Ok(new { Success = true });
    }

    [HttpPost("{pickupCode}/ready")]
    public async Task<IActionResult> MarkReadyForPickup(
    string pickupCode,
    CancellationToken cancellationToken)
    {
        var command = new MarkReadyForPickupCommand(pickupCode);

        var result = await _markReadyHandler.Handle(
            command,
            cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.Code switch
            {
                "Order.NotFound" =>
                    NotFound(new
                    {
                        Code = result.Error.Code,
                        Message = result.Error.Description
                    }),

                "Order.InvalidStatus" =>
                    BadRequest(new
                    {
                        Code = result.Error.Code,
                        Message = result.Error.Description
                    }),

                _ =>
                    StatusCode(
                        StatusCodes.Status500InternalServerError,
                        new
                        {
                            Code = result.Error.Code,
                            Message = result.Error.Description
                        })
            };
        }

        return Ok(new { Success = true });
    }

    [HttpPost("{pickupCode}/allocate")]
    public async Task<IActionResult> AllocateOrderLine(
        string pickupCode,
        AllocateOrderLineRequest request,
        CancellationToken cancellationToken)
    {
        var command = new AllocateOrderLineCommand(
            pickupCode,
            request.Quantity);

        var result = await _allocateHandler.Handle(
            command,
            cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.Code switch
            {
                "Order.NotFound" =>
                    NotFound(new
                    {
                        Code = result.Error.Code,
                        Message = result.Error.Description
                    }),

                "OrderLine.InvalidAllocationQuantity" or
                "OrderLine.AllocationExceedsQuantity" =>
                    BadRequest(new
                    {
                        Code = result.Error.Code,
                        Message = result.Error.Description
                    }),

                _ =>
                    StatusCode(
                        StatusCodes.Status500InternalServerError,
                        new
                        {
                            Code = result.Error.Code,
                            Message = result.Error.Description
                        })
            };
        }

        return Ok(new { Success = true });
    }
}
