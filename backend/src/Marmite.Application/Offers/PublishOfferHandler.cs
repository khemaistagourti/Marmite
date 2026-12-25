using Marmite.Application.Abstractions;
using Marmite.Application.Cooks;
using Marmite.Application.Meals;
using Marmite.Domain.Meals;
using Marmite.SharedKernel.Primitives;

namespace Marmite.Application.Offers;

public sealed record PickupPointInput(
    string Label,
    string Address,
    double Latitude,
    double Longitude);

public sealed record PublishOfferCommand(
    Actor Actor,
    string Title,
    string Description,
    MealType Type,
    int AvailableQuantity,
    decimal Price,
    IReadOnlyCollection<Allergen> Allergens,
    string? StorageInfo,
    PickupPointInput? PickupPoint,
    DateTimeOffset PickupFrom,
    DateTimeOffset PickupUntil,
    IReadOnlyCollection<ServingContainerType> Containers,
    IReadOnlyCollection<UtensilType> Utensils);

/// <summary>BR-676 : publication d'une offre par un vendeur actif.</summary>
public sealed class PublishOfferHandler
{
    private const int MaxTitleLength = 120;
    private const int MaxDescriptionLength = 2000;
    private const int MaxStorageLength = 500;
    private const int MaxQuantity = 10_000;
    private const decimal MaxPrice = 10_000m;

    private readonly IMealOfferRepository _offers;
    private readonly ICookRepository _cooks;
    private readonly TimeProvider _time;

    public PublishOfferHandler(
        IMealOfferRepository offers,
        ICookRepository cooks,
        TimeProvider? time = null)
    {
        _offers = offers;
        _cooks = cooks;
        _time = time ?? TimeProvider.System;
    }

    public async Task<Result<OfferDetailView>> Handle(
        PublishOfferCommand command,
        CancellationToken cancellationToken)
    {
        var actor = command.Actor;

        if (!actor.IsCook)
        {
            return Fail("Auth.Forbidden", "This action is reserved to cooks.");
        }

        var cook = await _cooks.GetByIdAsync(actor.CookId!.Value, cancellationToken);

        if (cook is null)
        {
            return Fail("Cook.NotAuthorized", "Cook profile was not found.");
        }

        // BR-103 : un vendeur non autorisé ne publie pas.
        if (!cook.CanSell)
        {
            return Fail("Cook.NotAuthorized", "The cook is not authorized to publish offers.");
        }

        var now = _time.GetUtcNow();

        if (string.IsNullOrWhiteSpace(command.Title) ||
            command.Title.Trim().Length > MaxTitleLength ||
            (command.Description?.Length ?? 0) > MaxDescriptionLength ||
            (command.StorageInfo?.Length ?? 0) > MaxStorageLength ||
            command.AvailableQuantity is <= 0 or > MaxQuantity ||
            command.Price <= 0 || command.Price > MaxPrice ||
            command.PickupUntil <= command.PickupFrom ||
            command.PickupUntil <= now)
        {
            return Fail("Offer.InvalidInput", "The offer is not valid.");
        }

        MealOffer offer;

        try
        {
            offer = MealOffer.Create(
                MealId.New(),
                cook.Id,
                command.Type,
                command.AvailableQuantity,
                decimal.Round(command.Price, 2));

            var point = command.PickupPoint is { } input
                ? new PickupPoint(input.Label, input.Address, input.Latitude, input.Longitude)
                : OfferViewFactory.PickupPointOf(offer, cook);

            Check(offer.Describe(command.Title, command.Description ?? string.Empty, command.StorageInfo));
            Check(offer.SetPickup(point, command.PickupFrom, command.PickupUntil));

            foreach (var allergen in command.Allergens ?? [])
            {
                Check(offer.AddAllergen(allergen));
            }

            foreach (var container in command.Containers ?? [])
            {
                if (!Enum.IsDefined(container))
                {
                    return Fail("Offer.InvalidInput", "Unknown container.");
                }

                offer.AddContainer(container);
            }

            foreach (var utensil in command.Utensils ?? [])
            {
                if (!Enum.IsDefined(utensil))
                {
                    return Fail("Offer.InvalidInput", "Unknown utensil.");
                }

                offer.AddUtensil(utensil);
            }
        }
        catch (ArgumentException)
        {
            return Fail("Offer.InvalidInput", "The offer is not valid.");
        }
        catch (InvalidOperationException exception)
        {
            return Fail("Offer.InvalidInput", exception.Message);
        }

        if (!Enum.IsDefined(command.Type))
        {
            return Fail("Offer.InvalidInput", "Unknown meal type.");
        }

        // BR-112, BR-251 : un contenant obligatoire doit être fourni.
        if (offer.MissingSafetyRequirements().Count > 0)
        {
            return Fail(
                "Offer.MissingSafetyRequirements",
                "A mandatory container is missing for this type of meal.");
        }

        await _offers.AddAsync(offer, cancellationToken);
        await _offers.SaveChangesAsync(cancellationToken);

        return Result<OfferDetailView>.Success(OfferViewFactory.Detail(offer, cook));
    }

    private static void Check(Result result)
    {
        if (result.IsFailure)
        {
            throw new InvalidOperationException(result.Error.Description);
        }
    }

    private static Result<OfferDetailView> Fail(string code, string message)
        => Result<OfferDetailView>.Failure(new Error(code, message));
}

/// <summary>BR-671, BR-675 : le vendeur retire une de ses offres.</summary>
public sealed class WithdrawOfferHandler
{
    private readonly IMealOfferRepository _offers;

    public WithdrawOfferHandler(IMealOfferRepository offers)
    {
        _offers = offers;
    }

    public async Task<Result> Handle(
        Actor actor,
        MealId offerId,
        CancellationToken cancellationToken)
    {
        if (!actor.IsCook)
        {
            return Result.Failure(
                new Error("Auth.Forbidden", "This action is reserved to cooks."));
        }

        var offer = await _offers.GetByIdAsync(offerId, cancellationToken);

        if (offer is null || offer.CookId != actor.CookId)
        {
            return Result.Failure(
                new Error("Offer.NotFound", "Offer was not found."));
        }

        // Les commandes engagées ne sont pas modifiées (BR-675).
        offer.Withdraw();

        await _offers.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
