using Marmite.SharedKernel.Primitives;

namespace Marmite.Domain.Orders;

public sealed class Order
{
    private static readonly TimeSpan NormalPickupWindow =
        TimeSpan.FromMinutes(30);

    private static readonly TimeSpan LatePickupWindow =
        TimeSpan.FromHours(4);

    private Order()
    {
        Line = null!;
        PickupCode = null!;
    }

    private Order(OrderLine line)
    {
        Line = line;
        Status = OrderStatus.Pending;
        PickupCode = GeneratePickupCode();
        PaymentStatus = PaymentStatus.Initiated;
    }

    public OrderLine Line { get; private set; }

    public string PickupCode { get; }

    public OrderStatus Status { get; private set; }
    public PaymentStatus PaymentStatus { get; private set; }


    public DateTimeOffset? ReadyForPickupAt { get; private set; }

    public DateTimeOffset? ExpiredAt { get; private set; }
    public DateTimeOffset? RefundedAt { get; private set; }
    public static Order Create(OrderLine line)
    {
        ArgumentNullException.ThrowIfNull(line);

        return new Order(line);
    }

    private static string GeneratePickupCode()
    {
        return Random.Shared
            .Next(100000, 1000000)
            .ToString();
    }

    public Result Confirm()
    {
        if (Status != OrderStatus.Pending)
        {
            return Result.Failure(
                new Error(
                    "Order.InvalidStatus",
                    "Order cannot be confirmed in its current status."));
        }

        if (Line.AllocatedQuantity < Line.Quantity)
        {
            return Result.Failure(
                new Error(
                    "Order.LineNotFullyAllocated",
                    "Order cannot be confirmed because the order line is not fully allocated."));
        }

        Status = OrderStatus.Confirmed;

        return Result.Success();
    }

    public Result MarkReadyForPickup(DateTimeOffset readyAt)
    {
        if (Status != OrderStatus.Confirmed)
        {
            return Result.Failure(
                new Error(
                    "Order.InvalidStatus",
                    "Order can only be marked ready for pickup when it is confirmed."));
        }

        Status = OrderStatus.ReadyForPickup;
        ReadyForPickupAt = readyAt;

        return Result.Success();
    }

    public Result Expire(DateTimeOffset now)
    {
        if (Status != OrderStatus.ReadyForPickup)
        {
            return Result.Failure(
                new Error(
                    "Order.InvalidStatus",
                    "Order can only expire when it is ready for pickup."));
        }

        if (ReadyForPickupAt is null)
        {
            return Result.Failure(
                new Error(
                    "Order.InvalidReadyForPickupTime",
                    "Order cannot expire because the ready-for-pickup time is missing."));
        }

        var expirationTime =
            ReadyForPickupAt.Value + NormalPickupWindow;

        if (now < expirationTime)
        {
            return Result.Failure(
                new Error(
                    "Order.PickupWindowNotExpired",
                    "The normal pickup window has not expired yet."));
        }

        Status = OrderStatus.Expired;
        ExpiredAt = now;

        return Result.Success();
    }

    public Result RefundPayment()
    {
        if (PaymentStatus != PaymentStatus.Validated)
        {
            return Result.Failure(
                new Error(
                    "Order.InvalidPaymentStatus",
                    "Only a validated payment can be refunded."));
        }

        PaymentStatus = PaymentStatus.Refunded;
        RefundedAt = DateTimeOffset.UtcNow;
        return Result.Success();
    }
    public Result FailPayment()
    {
        if (PaymentStatus != PaymentStatus.Initiated)
        {
            return Result.Failure(
                new Error(
                    "Order.InvalidPaymentStatus",
                    "Payment cannot be marked as failed in its current status."));
        }

        PaymentStatus = PaymentStatus.Failed;

        return Result.Success();
    }
    public Result ValidatePayment()
    {
        if (PaymentStatus != PaymentStatus.Initiated)
        {
            return Result.Failure(
                new Error(
                    "Order.InvalidPaymentStatus",
                    "Payment cannot be validated in its current status."));
        }

        PaymentStatus = PaymentStatus.Validated;

        return Result.Success();
    }

    public Result RequirePaymentIntervention()
    {
        if (PaymentStatus != PaymentStatus.Initiated)
        {
            return Result.Failure(
                new Error(
                    "Order.InvalidPaymentStatus",
                    "Payment cannot require intervention in its current status."));
        }

        PaymentStatus = PaymentStatus.RequiresIntervention;

        return Result.Success();
    }
    public Result Complete(
        string pickupCode,
        DateTimeOffset now)
    {
        if (Status == OrderStatus.ReadyForPickup)
        {
            if (ReadyForPickupAt is null)
            {
                return Result.Failure(
                    new Error(
                        "Order.InvalidReadyForPickupTime",
                        "Order cannot be completed because the ready-for-pickup time is missing."));
            }

            if (now >= ReadyForPickupAt.Value + NormalPickupWindow)
            {
                Status = OrderStatus.Expired;
                ExpiredAt = now;
            }
        }

        if (Status != OrderStatus.ReadyForPickup &&
            Status != OrderStatus.Expired)
        {
            return Result.Failure(
                new Error(
                    "Order.InvalidStatus",
                    "Order cannot be completed in its current status."));
        }

        if (PaymentStatus != PaymentStatus.Validated)
        {
            return Result.Failure(
                new Error(
                    "Order.PaymentNotValidated",
                    "Order cannot be completed because the payment has not been validated."));
        }

        if (pickupCode != PickupCode)
        {
            return Result.Failure(
                new Error(
                    "Order.InvalidPickupCode",
                    "The pickup code is invalid."));
        }

        if (Status == OrderStatus.Expired)
        {
            if (ExpiredAt is null)
            {
                return Result.Failure(
                    new Error(
                        "Order.InvalidExpirationTime",
                        "Expired order cannot be completed because the expiration time is missing."));
            }

            if (now > ExpiredAt.Value + LatePickupWindow)
            {
                return Result.Failure(
                    new Error(
                        "Order.PickupWindowExpired",
                        "The late pickup window has expired."));
            }
        }

        Status = OrderStatus.Completed;

        return Result.Success();
    }
}
