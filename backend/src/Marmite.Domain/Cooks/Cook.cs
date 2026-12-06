using Marmite.Domain.Geo;
using Marmite.Domain.Users;
using Marmite.SharedKernel.Primitives;

namespace Marmite.Domain.Cooks;

public sealed class Cook
{
    private Cook(
        CookId id,
        CookStatus status)
    {
        Id = id;
        Status = status;
        BusinessName = string.Empty;
        Address = string.Empty;
        ActivityType = ActivityType.Other;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public CookId Id { get; }

    /// <summary>Compte utilisateur propriétaire du profil vendeur (BR-020, BR-100).</summary>
    public UserId UserId { get; private set; }

    public string BusinessName { get; private set; }

    public ActivityType ActivityType { get; private set; }

    public string Address { get; private set; }

    public double Latitude { get; private set; }

    public double Longitude { get; private set; }

    /// <summary>Numéro d'immatriculation (SIRET...) pour la vérification (BR-102).</summary>
    public string? RegistrationNumber { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public GeoPoint Location => new(Latitude, Longitude);

    public CookStatus Status { get; private set; }

    public static Cook Create(CookId id)
    {
        if (id.IsEmpty)
        {
            throw new ArgumentException(
                "Cook id cannot be empty.",
                nameof(id));
        }

        return new Cook(
            id,
            CookStatus.PendingValidation);
    }

    /// <summary>
    /// Inscrit un vendeur avec son profil. Il reste en validation tant qu'un
    /// administrateur ne l'a pas activé (BR-101, BR-102).
    /// </summary>
    public static Cook Register(
        CookId id,
        UserId userId,
        string businessName,
        ActivityType activityType,
        string address,
        double latitude,
        double longitude,
        string? registrationNumber,
        DateTimeOffset createdAt)
    {
        if (userId.IsEmpty)
        {
            throw new ArgumentException(
                "User id cannot be empty.",
                nameof(userId));
        }

        if (string.IsNullOrWhiteSpace(businessName))
        {
            throw new ArgumentException(
                "Business name is required.",
                nameof(businessName));
        }

        if (string.IsNullOrWhiteSpace(address))
        {
            throw new ArgumentException(
                "Address is required.",
                nameof(address));
        }

        if (!Enum.IsDefined(activityType))
        {
            throw new ArgumentException(
                "Unknown activity type.",
                nameof(activityType));
        }

        // Valide les coordonnées.
        _ = new GeoPoint(latitude, longitude);

        var cook = Create(id);
        cook.UserId = userId;
        cook.BusinessName = businessName.Trim();
        cook.ActivityType = activityType;
        cook.Address = address.Trim();
        cook.Latitude = latitude;
        cook.Longitude = longitude;
        cook.RegistrationNumber = string.IsNullOrWhiteSpace(registrationNumber)
            ? null
            : registrationNumber.Trim();
        cook.CreatedAt = createdAt;

        return cook;
    }

    /// <summary>Un vendeur ne peut vendre que s'il est actif (BR-103).</summary>
    public bool CanSell => Status == CookStatus.Active;

    public Result Activate()
    {
        return ChangeStatus(CookStatus.Active);
    }

    public Result Suspend()
    {
        return ChangeStatus(CookStatus.Suspended);
    }

    public Result Reject()
    {
        return ChangeStatus(CookStatus.Rejected);
    }

    public Result Deactivate()
    {
        return ChangeStatus(CookStatus.Deactivated);
    }

    private Result ChangeStatus(CookStatus nextStatus)
    {
        var result = CookStatusTransitions.CanTransition(
            Status,
            nextStatus);

        if (result.IsFailure)
        {
            return result;
        }

        Status = nextStatus;

        return Result.Success();
    }
}
