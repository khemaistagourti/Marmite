namespace Marmite.Application.Orders.MarkReadyForPickup;

public sealed record MarkReadyForPickupCommand(
    string PickupCode);
