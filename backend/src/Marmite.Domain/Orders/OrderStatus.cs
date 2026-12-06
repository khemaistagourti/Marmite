namespace Marmite.Domain.Orders;

public enum OrderStatus
{
    Pending = 0,
    Confirmed = 1,
    ReadyForPickup = 2,
    Completed = 3,
    Expired = 4,
    Cancelled = 5
}
