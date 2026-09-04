namespace Marmite.Domain.Orders;

public enum PaymentStatus
{
    Initiated = 0,
    Validated = 1,
    Failed = 2,
    Refunded = 3,
    RequiresIntervention = 4
}
