using Marmite.Application.Orders.AllocateOrderLine;
using Marmite.Application.Orders.CreateOrder;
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

    public OrdersController(
        CreateOrderHandler createHandler,
        AllocateOrderLineHandler allocateHandler)
    {
        _createHandler = createHandler;
        _allocateHandler = allocateHandler;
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
