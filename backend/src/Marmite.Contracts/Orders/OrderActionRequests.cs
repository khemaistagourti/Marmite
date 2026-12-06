using Marmite.Domain.Orders;

namespace Marmite.Contracts.Orders;

public sealed record PayOrderRequest(
    PaymentMethod Method);

public sealed record CompleteOrderRequest(
    string PickupCode);
