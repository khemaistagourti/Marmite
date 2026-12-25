using Marmite.Application.Offers;
using Marmite.Contracts.Offers;
using Marmite.Domain.Meals;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Marmite.Api.Controllers;

/// <summary>Consultation publique des offres (BR-231, BR-235).</summary>
[Route("api/offers")]
public sealed class OffersController : MarmiteControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Search(
        [FromQuery] double? latitude,
        [FromQuery] double? longitude,
        [FromQuery] double? radiusKm,
        [FromQuery] string? type,
        [FromQuery] string? q,
        [FromServices] SearchOffersHandler handler,
        CancellationToken cancellationToken)
    {
        if (!TryParseEnum<MealType>(type, out var mealType))
        {
            return InvalidFilter("type");
        }

        var result = await handler.Handle(
            new SearchOffersQuery(latitude, longitude, radiusKm, mealType, q),
            cancellationToken);

        return result.IsFailure ? Fail(result.Error) : Ok(result.Value);
    }

    [HttpGet("{offerId:guid}")]
    [AllowAnonymous]
    public async Task<IActionResult> Get(
        Guid offerId,
        [FromServices] GetOfferHandler handler,
        CancellationToken cancellationToken)
    {
        var actor = RequireActor();

        var result = await handler.Handle(
            new MealId(offerId),
            actor.IsSuccess ? actor.Value : null,
            cancellationToken);

        return result.IsFailure ? Fail(result.Error) : Ok(result.Value);
    }
}

/// <summary>Offres du vendeur connecté (BR-671, BR-676).</summary>
[Route("api/cook/offers")]
[Authorize(Roles = "Cook")]
public sealed class CookOffersController : MarmiteControllerBase
{
    [HttpGet]
    public Task<IActionResult> List(
        [FromServices] ListCookOffersHandler handler,
        CancellationToken cancellationToken)
    {
        return WithActor(async actor =>
        {
            var result = await handler.Handle(actor, cancellationToken);

            return result.IsFailure ? Fail(result.Error) : Ok(result.Value);
        });
    }

    [HttpPost]
    public Task<IActionResult> Create(
        CreateOfferRequest request,
        [FromServices] PublishOfferHandler handler,
        CancellationToken cancellationToken)
    {
        return WithActor(async actor =>
        {
            var result = await handler.Handle(
                new PublishOfferCommand(
                    actor,
                    request.Title,
                    request.Description ?? string.Empty,
                    request.Type,
                    request.AvailableQuantity,
                    request.Price,
                    request.Allergens ?? [],
                    request.StorageInfo,
                    request.PickupPoint is { } point
                        ? new PickupPointInput(point.Label, point.Address, point.Latitude, point.Longitude)
                        : null,
                    request.PickupWindow.From,
                    request.PickupWindow.To,
                    request.Containers ?? [],
                    request.Utensils ?? []),
                cancellationToken);

            return result.IsFailure
                ? Fail(result.Error)
                : StatusCode(StatusCodes.Status201Created, result.Value);
        });
    }

    [HttpPost("{offerId:guid}/withdraw")]
    public Task<IActionResult> Withdraw(
        Guid offerId,
        [FromServices] WithdrawOfferHandler handler,
        CancellationToken cancellationToken)
    {
        return WithActor(async actor =>
        {
            var result = await handler.Handle(actor, new MealId(offerId), cancellationToken);

            return result.IsFailure ? Fail(result.Error) : Ok(new { success = true });
        });
    }
}
