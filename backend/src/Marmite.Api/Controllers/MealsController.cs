using Marmite.Application.Meals.ReserveMealQuantity;
using Marmite.Contracts.Meals;
using Marmite.Domain.Meals;
using Microsoft.AspNetCore.Mvc;

namespace Marmite.Api.Controllers;

[ApiController]
[Route("api/meals")]
public sealed class MealsController : ControllerBase
{
    private readonly ReserveMealQuantityHandler _handler;

    public MealsController(ReserveMealQuantityHandler handler)
    {
        _handler = handler;
    }

    [HttpPost("{mealOfferId:guid}/reserve")]
    public async Task<IActionResult> ReserveQuantity(
        Guid mealOfferId,
        ReserveMealQuantityRequest request,
        CancellationToken cancellationToken)
    {
        var command = new ReserveMealQuantityCommand(
            new MealId(mealOfferId),
            request.Quantity);

        var result = await _handler.Handle(
            command,
            cancellationToken);
        if (result.IsFailure)
        {
            return result.Error.Code switch
            {
                "MealOffer.NotFound" =>
                    NotFound(new
                    {
                        Code = result.Error.Code,
                        Message = result.Error.Description
                    }),

                "MealOffer.InvalidQuantity" or
                "MealOffer.InsufficientQuantity" =>
                    BadRequest(new
                    {
                        Code = result.Error.Code,
                        Message = result.Error.Description
                    }),

                _ =>
                    StatusCode(StatusCodes.Status500InternalServerError,
                        new
                        {
                            Code = result.Error.Code,
                            Message = result.Error.Description
                        })
            };
        }

        return Ok(new ReserveMealQuantityResponse(true));
    }
}
