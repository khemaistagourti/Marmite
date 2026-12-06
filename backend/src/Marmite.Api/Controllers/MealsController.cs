using Marmite.Application.Meals;
using Marmite.Application.Meals.CreateMealOffer;
using Marmite.Application.Meals.CreateMealPortion;
using Marmite.Application.Meals.MarkMealPortionReadyForPickup;
using Marmite.Application.Meals.PickupMealPortion;
using Marmite.Application.Meals.ReserveMealPortion;
using Marmite.Application.Meals.ReserveMealQuantity;
using Marmite.Contracts.Meals;
using Marmite.Contracts.Meals.MealPortions;
using Marmite.Domain.Cooks;
using Marmite.Domain.Meals;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Marmite.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/meals")]
public sealed class MealsController : ControllerBase
{
    private readonly ReserveMealQuantityHandler _reserveHandler;
    private readonly CreateMealOfferHandler _createHandler;
    private readonly CreateMealPortionHandler _createPortionHandler;
    private readonly ReserveMealPortionHandler _reservePortionHandler;
    private readonly MarkMealPortionReadyForPickupHandler _readyPortionHandler;
    private readonly PickupMealPortionHandler _pickupPortionHandler;
    private readonly IMealOfferRepository _mealOfferRepository;
    private readonly IMealPortionRepository _mealPortionRepository;
    public MealsController(
        ReserveMealQuantityHandler reserveHandler,
        CreateMealOfferHandler createHandler,
        CreateMealPortionHandler createPortionHandler,
        ReserveMealPortionHandler reservePortionHandler,
        MarkMealPortionReadyForPickupHandler readyPortionHandler,
        PickupMealPortionHandler pickupPortionHandler,
        IMealOfferRepository mealOfferRepository,
        IMealPortionRepository mealPortionRepository)
    {
        _reserveHandler = reserveHandler;
        _createHandler = createHandler;
        _createPortionHandler = createPortionHandler;
        _reservePortionHandler = reservePortionHandler;
        _readyPortionHandler = readyPortionHandler;
        _pickupPortionHandler = pickupPortionHandler;
        _mealOfferRepository = mealOfferRepository;
        _mealPortionRepository = mealPortionRepository;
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
            request.AvailableQuantity,
                request.Price,

            request.Containers);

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


    [HttpPost("portions")]
    public async Task<IActionResult> CreateMealPortion(
     CreateMealPortionRequest request,
     CancellationToken cancellationToken)
    {
        var mealOffer = await _mealOfferRepository.GetByIdAsync(
            new MealId(request.MealOfferId),
            cancellationToken);

        if (mealOffer is null)
        {
            return NotFound(new
            {
                Code = "MealOffer.NotFound",
                Message = "Meal offer was not found."
            });
        }

        var mealPortionId = MealPortionId.New();

        var result = _createPortionHandler.Handle(
            new CreateMealPortionCommand(
                mealPortionId,
                mealOffer));

        if (result.IsFailure)
        {
            return BadRequest(new
            {
                Code = result.Error.Code,
                Message = result.Error.Description
            });
        }

        await _mealPortionRepository.AddAsync(
            result.Value,
            cancellationToken);

        await _mealPortionRepository.SaveChangesAsync(
            cancellationToken);

        return Created(
            $"/api/meals/portions/{mealPortionId.Value}",
            new
            {
                Success = true,
                MealPortionId = mealPortionId.Value
            });
    }

    [HttpPost("portions/{mealPortionId:guid}/reserve")]
    public async Task<IActionResult> ReserveMealPortion(
    Guid mealPortionId,
    CancellationToken cancellationToken)
    {
        var portion = await _mealPortionRepository.GetByIdAsync(
            new MealPortionId(mealPortionId),
            cancellationToken);

        if (portion is null)
        {
            return NotFound(new
            {
                Code = "MealPortion.NotFound",
                Message = "Meal portion was not found."
            });
        }

        var result = await _reservePortionHandler.Handle(
            new ReserveMealPortionCommand(portion),
            cancellationToken);

        if (result.IsFailure)
        {
            return BadRequest(new
            {
                Code = result.Error.Code,
                Message = result.Error.Description
            });
        }

        await _mealPortionRepository.SaveChangesAsync(
            cancellationToken);

        return Ok(new MealPortionActionResponse(true));
    }

    [HttpPost("portions/{mealPortionId:guid}/ready")]
    public async Task<IActionResult> MarkMealPortionReadyForPickup(
    Guid mealPortionId,
    CancellationToken cancellationToken)
    {
        var portion = await _mealPortionRepository.GetByIdAsync(
            new MealPortionId(mealPortionId),
            cancellationToken);

        if (portion is null)
        {
            return NotFound(new
            {
                Code = "MealPortion.NotFound",
                Message = "Meal portion was not found."
            });
        }

        var result = _readyPortionHandler.Handle(
            new MarkMealPortionReadyForPickupCommand(portion));

        if (result.IsFailure)
        {
            return BadRequest(new
            {
                Code = result.Error.Code,
                Message = result.Error.Description
            });
        }

        await _mealPortionRepository.SaveChangesAsync(
            cancellationToken);

        return Ok(new MealPortionActionResponse(true));
    }

    [HttpPost("portions/{mealPortionId:guid}/pickup")]
    public async Task<IActionResult> PickupMealPortion(
    Guid mealPortionId,
    CancellationToken cancellationToken)
    {
        var portion = await _mealPortionRepository.GetByIdAsync(
            new MealPortionId(mealPortionId),
            cancellationToken);

        if (portion is null)
        {
            return NotFound(new
            {
                Code = "MealPortion.NotFound",
                Message = "Meal portion was not found."
            });
        }

        var result = _pickupPortionHandler.Handle(
            new PickupMealPortionCommand(portion));

        if (result.IsFailure)
        {
            return BadRequest(new
            {
                Code = result.Error.Code,
                Message = result.Error.Description
            });
        }

        await _mealPortionRepository.SaveChangesAsync(
            cancellationToken);

        return Ok(new MealPortionActionResponse(true));
    }
}
