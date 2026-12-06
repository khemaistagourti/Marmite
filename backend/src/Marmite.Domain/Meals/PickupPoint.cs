using Marmite.Domain.Geo;

namespace Marmite.Domain.Meals;

/// <summary>Point de retrait identifiable d'une offre (BR-691, BR-692).</summary>
public sealed record PickupPoint
{
    private PickupPoint()
    {
        Label = string.Empty;
        Address = string.Empty;
    }

    public PickupPoint(string label, string address, double latitude, double longitude)
    {
        if (string.IsNullOrWhiteSpace(address))
        {
            throw new ArgumentException(
                "Pickup address is required.",
                nameof(address));
        }

        // Valide les coordonnées.
        _ = new GeoPoint(latitude, longitude);

        Label = string.IsNullOrWhiteSpace(label) ? address.Trim() : label.Trim();
        Address = address.Trim();
        Latitude = latitude;
        Longitude = longitude;
    }

    public string Label { get; private init; }

    public string Address { get; private init; }

    public double Latitude { get; private init; }

    public double Longitude { get; private init; }

    public GeoPoint Location => new(Latitude, Longitude);
}
