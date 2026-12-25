namespace Marmite.Domain.Orders;

/// <summary>Types d'événements de commande tracés (BR-602).</summary>
public static class OrderEventTypes
{
    public const string Created = "OrderCreated";
    public const string PaymentValidated = "PaymentValidated";
    public const string PaymentRefunded = "PaymentRefunded";
    public const string PaymentRequiresIntervention = "PaymentRequiresIntervention";
    public const string Cancelled = "OrderCancelled";
    public const string LineAllocated = "LineAllocated";
    public const string Confirmed = "OrderConfirmed";
    public const string ReadyForPickup = "OrderReadyForPickup";
    public const string Expired = "OrderExpired";
    public const string Completed = "OrderCompleted";
    public const string PickupCodeRejected = "PickupCodeRejected";
}

/// <summary>Événement horodaté d'une commande (BR-600, BR-601).</summary>
public sealed class OrderEvent
{
    private OrderEvent()
    {
        Type = string.Empty;
        Actor = string.Empty;
    }

    internal OrderEvent(string type, DateTimeOffset at, string actor)
    {
        Id = Guid.NewGuid();
        Type = type;
        At = at;
        Actor = actor;
    }

    public Guid Id { get; private set; }

    public string Type { get; private set; }

    public DateTimeOffset At { get; private set; }

    public string Actor { get; private set; }
}
