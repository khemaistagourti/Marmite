using Marmite.Application.Meals.CreateMealOffer;
using Marmite.Application.Meals.ReserveMealQuantity;
using Marmite.Contracts.Meals;
using Marmite.Domain.Cooks;
using Marmite.Domain.Meals;
using Microsoft.AspNetCore.Mvc;
 
namespace Marmite.Api.Controllers;

[ApiController]
[Route("api/meals")]
public sealed class MealsController : ControllerBase
{
    private readonly ReserveMealQuantityHandler _reserveHandler;
    private readonly CreateMealOfferHandler _createHandler;

    public MealsController(
        ReserveMealQuantityHandler reserveHandler,
        CreateMealOfferHandler createHandler)
    {
        _reserveHandler = reserveHandler;
        _createHandler = createHandler;
    }
    [HttpPost]
    public async Task<IActionResult> CreateMealOffer(
    CreateMealOfferRequest request,
    CancellationToken cancellationToken)
    {
        var command = new CreateMealOfferCommand(
            new MealId(Guid.NewGuid()),
            new CookId(request.CookId),
            (MealType)request.Type,
            request.AvailableQuantity);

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

        return Ok(new { Success = true, MealOfferId = command.MealOfferId.Value });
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

        var result = await _reserveHandler.Handle(command,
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
