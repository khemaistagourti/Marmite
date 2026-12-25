using Marmite.Domain.Cooks;
using Marmite.Domain.Meals;
using Marmite.Domain.Orders;

namespace Marmite.UnitTests.Orders;

public sealed class OrderTests
{
    private static readonly DateTimeOffset ReadyAt =
        new(2026, 9, 2, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_should_start_as_pending()
    {
        var mealId = MealId.New();

        var line = OrderLine.Create(
            mealId,
            3);

        var order = Order.Create(line);

        Assert.Equal(
            OrderStatus.Pending,
            order.Status);
    }

    [Fact]
    public void Order_should_not_be_ready_when_allocated_quantity_is_less_than_requested_quantity()
    {
        var mealId = MealId.New();

        var line = OrderLine.Create(
            mealId,
            3);

        var order = Order.Create(line);

        Assert.Equal(3, order.Line.Quantity);
        Assert.Equal(0, order.Line.AllocatedQuantity);
    }

    [Fact]
    public void OrderLine_should_be_ready_when_allocated_quantity_reaches_requested_quantity()
    {
        var mealId = MealId.New();

        var line = OrderLine.Create(
            mealId,
            3);

        line.Allocate(3);

        Assert.Equal(3, line.AllocatedQuantity);
    }

    [Fact]
    public void OrderLine_should_not_allow_allocating_more_than_requested_quantity()
    {
        var line = OrderLine.Create(
            MealId.New(),
            3);

        var result = line.Allocate(4);

        Assert.True(result.IsFailure);

        Assert.Equal(
            "OrderLine.AllocationExceedsQuantity",
            result.Error.Code);

        Assert.Equal(
            0,
            line.AllocatedQuantity);
    }

    [Fact]
    public void OrderLine_should_allow_partial_allocation()
    {
        var line = OrderLine.Create(
            MealId.New(),
            3);

        var firstResult = line.Allocate(1);
        var secondResult = line.Allocate(2);

        Assert.True(firstResult.IsSuccess);
        Assert.True(secondResult.IsSuccess);

        Assert.Equal(
            3,
            line.AllocatedQuantity);
    }

    [Fact]
    public void OrderLine_should_be_fully_allocated_when_allocated_quantity_reaches_requested_quantity()
    {
        var line = OrderLine.Create(
            MealId.New(),
            3);

        line.Allocate(1);
        line.Allocate(2);

        Assert.True(line.IsFullyAllocated);
    }

    [Fact]
    public void OrderLine_should_not_be_fully_allocated_when_allocated_quantity_is_insufficient()
    {
        var line = OrderLine.Create(
            MealId.New(),
            3);

        line.Allocate(1);

        Assert.False(line.IsFullyAllocated);
    }

    [Fact]
    public void Order_should_not_be_confirmed_when_line_is_not_fully_allocated()
    {
        var line = OrderLine.Create(
            MealId.New(),
            3);

        var order = Order.Create(line);

        var result = order.Confirm();

        Assert.True(result.IsFailure);

        Assert.Equal(
            OrderStatus.Pending,
            order.Status);
    }

    [Fact]
    public void Confirm_should_move_fully_allocated_pending_order_to_confirmed()
    {
        var line = OrderLine.Create(
            MealId.New(),
            3);

        line.Allocate(3);

        var order = Order.Create(line);

        var result = order.Confirm();

        Assert.True(result.IsSuccess);

        Assert.Equal(
            OrderStatus.Confirmed,
            order.Status);
    }

    [Fact]
    public void Confirm_should_fail_when_order_is_already_confirmed()
    {
        var line = OrderLine.Create(
            MealId.New(),
            3);

        line.Allocate(3);

        var order = Order.Create(line);

        var firstResult = order.Confirm();
        var secondResult = order.Confirm();

        Assert.True(firstResult.IsSuccess);
        Assert.True(secondResult.IsFailure);

        Assert.Equal(
            "Order.InvalidStatus",
            secondResult.Error.Code);

        Assert.Equal(
            OrderStatus.Confirmed,
            order.Status);
    }

    [Fact]
    public void MarkReadyForPickup_should_move_confirmed_order_to_ready_for_pickup()
    {
        var line = OrderLine.Create(
            MealId.New(),
            3);

        line.Allocate(3);

        var order = Order.Create(line);

        order.Confirm();

        var result = order.MarkReadyForPickup(ReadyAt);

        Assert.True(result.IsSuccess);

        Assert.Equal(
            OrderStatus.ReadyForPickup,
            order.Status);

        Assert.Equal(
            ReadyAt,
            order.ReadyForPickupAt);
    }

    [Fact]
    public void MarkReadyForPickup_should_fail_when_order_is_not_confirmed()
    {
        var line = OrderLine.Create(
            MealId.New(),
            3);

        var order = Order.Create(line);

        var result = order.MarkReadyForPickup(ReadyAt);

        Assert.True(result.IsFailure);

        Assert.Equal(
            "Order.InvalidStatus",
            result.Error.Code);

        Assert.Equal(
            OrderStatus.Pending,
            order.Status);
    }

    [Fact]
    public void Create_should_generate_a_pickup_code()
    {
        var line = OrderLine.Create(
            MealId.New(),
            3);

        var order = Order.Create(line);

        Assert.False(string.IsNullOrWhiteSpace(order.PickupCode));
        Assert.Equal(6, order.PickupCode.Length);
    }

    [Fact]
    public void Complete_should_move_ready_order_to_completed_when_pickup_code_is_valid()
    {
        var line = OrderLine.Create(
            MealId.New(),
            3);

        line.Allocate(3);

        var order = Order.Create(line);

        order.Confirm();
        order.MarkReadyForPickup(ReadyAt);
        order.ValidatePayment();

        var result = order.Complete(
            order.PickupCode,
            ReadyAt.AddMinutes(10));

        Assert.True(result.IsSuccess);

        Assert.Equal(
            OrderStatus.Completed,
            order.Status);
    }

    [Fact]
    public void Complete_should_fail_when_pickup_code_is_invalid()
    {
        var line = OrderLine.Create(
            MealId.New(),
            3);

        line.Allocate(3);

        var order = Order.Create(line);

        order.Confirm();
        order.MarkReadyForPickup(ReadyAt);
        order.ValidatePayment();

        var result = order.Complete(
            "000000",
            ReadyAt.AddMinutes(10));

        Assert.True(result.IsFailure);

        Assert.Equal(
            "Order.InvalidPickupCode",
            result.Error.Code);

        Assert.Equal(
            OrderStatus.ReadyForPickup,
            order.Status);
    }

    [Fact]
    public void Complete_should_fail_when_order_is_not_ready_for_pickup()
    {
        var line = OrderLine.Create(
            MealId.New(),
            3);

        line.Allocate(3);

        var order = Order.Create(line);

        order.Confirm();
        order.ValidatePayment();
        var result = order.Complete(
            order.PickupCode,
            ReadyAt.AddMinutes(10));

        Assert.True(result.IsFailure);

        Assert.Equal(
            "Order.InvalidStatus",
            result.Error.Code);

        Assert.Equal(
            OrderStatus.Confirmed,
            order.Status);
    }

    [Fact]
    public void Complete_should_move_ready_order_to_completed()
    {
        var line = OrderLine.Create(
            MealId.New(),
            3);

        line.Allocate(3);

        var order = Order.Create(line);

        order.Confirm();
        order.MarkReadyForPickup(ReadyAt);
        order.ValidatePayment();
        var result = order.Complete(
            order.PickupCode,
            ReadyAt.AddMinutes(10));

        Assert.True(result.IsSuccess);

        Assert.Equal(
            OrderStatus.Completed,
            order.Status);
    }

    [Fact]
    public void Complete_should_fail_when_pickup_code_is_used_a_second_time()
    {
        var line = OrderLine.Create(
            MealId.New(),
            3);

        line.Allocate(3);

        var order = Order.Create(line);

        order.Confirm();
        order.MarkReadyForPickup(ReadyAt);
        order.ValidatePayment();

        var firstResult = order.Complete(
            order.PickupCode,
            ReadyAt.AddMinutes(10));

        order.ValidatePayment();

        var secondResult = order.Complete(
            order.PickupCode,
            ReadyAt.AddMinutes(10));

        Assert.True(firstResult.IsSuccess);
        Assert.True(secondResult.IsFailure);

        Assert.Equal(
            "Order.InvalidStatus",
            secondResult.Error.Code);

        Assert.Equal(
            OrderStatus.Completed,
            order.Status);
    }

    [Fact]
    public void Expire_should_fail_before_30_minutes()
    {
        var line = OrderLine.Create(
            MealId.New(),
            3);

        line.Allocate(3);

        var order = Order.Create(line);

        order.Confirm();
        order.MarkReadyForPickup(ReadyAt);

        var result = order.Expire(
            ReadyAt.AddMinutes(29));

        Assert.True(result.IsFailure);

        Assert.Equal(
            "Order.PickupWindowNotExpired",
            result.Error.Code);

        Assert.Equal(
            OrderStatus.ReadyForPickup,
            order.Status);
    }

    [Fact]
    public void Expire_should_move_order_to_expired_after_30_minutes()
    {
        var line = OrderLine.Create(
            MealId.New(),
            3);

        line.Allocate(3);

        var order = Order.Create(line);

        order.Confirm();
        order.MarkReadyForPickup(ReadyAt);

        var expiredAt = ReadyAt.AddMinutes(30);

        var result = order.Expire(expiredAt);

        Assert.True(result.IsSuccess);

        Assert.Equal(
            OrderStatus.Expired,
            order.Status);

        Assert.Equal(
            expiredAt,
            order.ExpiredAt);
    }

    [Fact]
    public void Complete_should_allow_late_pickup_within_4_hours_after_expiration()
    {
        var line = OrderLine.Create(
            MealId.New(),
            3);

        line.Allocate(3);

        var order = Order.Create(line);

        order.Confirm();
        order.MarkReadyForPickup(ReadyAt);

        var expiredAt = ReadyAt.AddMinutes(30);

        order.Expire(expiredAt);

        var pickupAt = expiredAt.AddHours(4);
        order.ValidatePayment();
        var result = order.Complete(
            order.PickupCode,
            pickupAt);

        Assert.True(result.IsSuccess);

        Assert.Equal(
            OrderStatus.Completed,
            order.Status);
    }

    [Fact]
    public void Complete_should_fail_after_late_pickup_window_expires()
    {
        var line = OrderLine.Create(
            MealId.New(),
            3);

        line.Allocate(3);

        var order = Order.Create(line);

        order.Confirm();
        order.MarkReadyForPickup(ReadyAt);

        var expiredAt = ReadyAt.AddMinutes(30);

        order.Expire(expiredAt);

        var pickupAt = expiredAt.AddHours(4).AddSeconds(1);
        order.ValidatePayment();
        var result = order.Complete(
            order.PickupCode,
            pickupAt);

        Assert.True(result.IsFailure);

        Assert.Equal(
            "Order.PickupWindowExpired",
            result.Error.Code);

        Assert.Equal(
            OrderStatus.Expired,
            order.Status);
    }

    [Fact]
    public void Expired_order_should_keep_validated_payment_status()
    {
        var line = OrderLine.Create(
            MealId.New(),
            3);

        line.Allocate(3);

        var order = Order.Create(line);

        order.Confirm();
        order.MarkReadyForPickup(ReadyAt);

        var expiredAt = ReadyAt.AddMinutes(30);

        order.Expire(expiredAt);
        order.ValidatePayment();

        var pickupAt = expiredAt.AddHours(4).AddSeconds(1);

        var result = order.Complete(
            order.PickupCode,
            pickupAt);

        Assert.True(result.IsFailure);

        Assert.Equal(
            OrderStatus.Expired,
            order.Status);

        Assert.Equal(
            PaymentStatus.Validated,
            order.PaymentStatus);
    }
    [Fact]
    public void Create_should_start_payment_as_initiated()
    {
        var line = OrderLine.Create(
            MealId.New(),
            3);

        var order = Order.Create(line);

        Assert.Equal(
            PaymentStatus.Initiated,
            order.PaymentStatus);
    }

    [Fact]
    public void ValidatePayment_should_move_initiated_payment_to_validated()
    {
        var line = OrderLine.Create(
            MealId.New(),
            3);

        var order = Order.Create(line);

        var result = order.ValidatePayment();

        Assert.True(result.IsSuccess);

        Assert.Equal(
            PaymentStatus.Validated,
            order.PaymentStatus);
    }

    [Fact]
    public void FailPayment_should_move_initiated_payment_to_failed()
    {
        var line = OrderLine.Create(
            MealId.New(),
            3);

        var order = Order.Create(line);

        var result = order.FailPayment();

        Assert.True(result.IsSuccess);

        Assert.Equal(
            PaymentStatus.Failed,
            order.PaymentStatus);
    }

    [Fact]
    public void RefundPayment_should_move_validated_payment_to_refunded()
    {
        var line = OrderLine.Create(
            MealId.New(),
            3);

        var order = Order.Create(line);

        order.ValidatePayment();

        var result = order.RefundPayment();

        Assert.True(result.IsSuccess);

        Assert.Equal(
            PaymentStatus.Refunded,
            order.PaymentStatus);
    }
    [Fact]
    public void RefundPayment_should_record_refund_timestamp()
    {
        var line = OrderLine.Create(
            MealId.New(),
            3);

        var order = Order.Create(line);

        order.ValidatePayment();

        var before = DateTimeOffset.UtcNow;

        var result = order.RefundPayment();

        var after = DateTimeOffset.UtcNow;

        Assert.True(result.IsSuccess);
        Assert.NotNull(order.RefundedAt);
        Assert.InRange(order.RefundedAt!.Value, before, after);
    }
    [Fact]
    public void ValidatePayment_should_fail_when_payment_is_not_initiated()
    {
        var line = OrderLine.Create(
            MealId.New(),
            3);

        var order = Order.Create(line);

        order.ValidatePayment();

        var result = order.ValidatePayment();

        Assert.True(result.IsFailure);

        Assert.Equal(
            "Order.InvalidPaymentStatus",
            result.Error.Code);

        Assert.Equal(
            PaymentStatus.Validated,
            order.PaymentStatus);
    }

    [Fact]
    public void FailPayment_should_fail_when_payment_is_not_initiated()
    {
        var line = OrderLine.Create(
            MealId.New(),
            3);

        var order = Order.Create(line);

        order.ValidatePayment();

        var result = order.FailPayment();

        Assert.True(result.IsFailure);

        Assert.Equal(
            "Order.InvalidPaymentStatus",
            result.Error.Code);

        Assert.Equal(
            PaymentStatus.Validated,
            order.PaymentStatus);
    }

    [Fact]
    public void RefundPayment_should_fail_when_payment_is_not_validated()
    {
        var line = OrderLine.Create(
            MealId.New(),
            3);

        var order = Order.Create(line);

        var result = order.RefundPayment();

        Assert.True(result.IsFailure);

        Assert.Equal(
            "Order.InvalidPaymentStatus",
            result.Error.Code);

        Assert.Equal(
            PaymentStatus.Initiated,
            order.PaymentStatus);
    }


    [Fact]
    public void Complete_should_fail_when_payment_is_not_validated()
    {
        var line = OrderLine.Create(
            MealId.New(),
            3);

        line.Allocate(3);

        var order = Order.Create(line);

        order.Confirm();
        order.MarkReadyForPickup(ReadyAt);
        var result = order.Complete(
            order.PickupCode,
            ReadyAt.AddMinutes(10));

        Assert.True(result.IsFailure);

        Assert.Equal(
            "Order.PaymentNotValidated",
            result.Error.Code);

        Assert.Equal(
            OrderStatus.ReadyForPickup,
            order.Status);
    }
    [Fact]
    public void RequirePaymentIntervention_should_move_initiated_payment_to_requires_intervention()
    {
        var line = OrderLine.Create(
            MealId.New(),
            3);

        var order = Order.Create(line);

        var result = order.RequirePaymentIntervention();

        Assert.True(result.IsSuccess);

        Assert.Equal(
            PaymentStatus.RequiresIntervention,
            order.PaymentStatus);
    }

    [Fact]
    public void RequirePaymentIntervention_should_fail_when_payment_is_not_initiated()
    {
        var line = OrderLine.Create(
            MealId.New(),
            3);

        var order = Order.Create(line);

        order.ValidatePayment();

        var result = order.RequirePaymentIntervention();

        Assert.True(result.IsFailure);

        Assert.Equal(
            "Order.InvalidPaymentStatus",
            result.Error.Code);

        Assert.Equal(
            PaymentStatus.Validated,
            order.PaymentStatus);
    }

    [Fact]
    public void Allocate_should_not_change_allocated_quantity_when_allocation_is_rejected()
    {
        var line = OrderLine.Create(MealId.New(), 3);

        Assert.True(line.Allocate(2).IsSuccess);

        var result = line.Allocate(2);

        Assert.True(result.IsFailure);
        Assert.Equal(2, line.AllocatedQuantity);
    }

    // BR-250, BR-251, BR-252, BR-253, BR-254: Tests for meal offer requirements validation
    // These tests document that Order itself doesn't validate requirements (that's the handler's job),
    // but we verify that MarkReadyForPickup continues to work correctly.
    // The handler (MarkReadyForPickupHandler) is responsible for checking MealOffer.MissingSafetyRequirements()

    [Fact]
    public void MarkReadyForPickup_should_succeed_for_confirmed_order_at_domain_level()
    {
        // This test verifies that Order.MarkReadyForPickup() itself doesn't check requirements.
        // Requirements validation happens at the handler level (MarkReadyForPickupHandler).
        // BR-254: "Un repas préparé n'est pas automatiquement considéré comme disponible pour remise"
        // is enforced at the application layer by checking MealOffer.MissingSafetyRequirements()

        var line = OrderLine.Create(MealId.New(), 3);
        line.Allocate(3);

        var order = Order.Create(line);
        order.Confirm();

        var result = order.MarkReadyForPickup(ReadyAt);

        // At domain level, Order.MarkReadyForPickup only checks Order status, not MealOffer requirements
        Assert.True(result.IsSuccess);
        Assert.Equal(OrderStatus.ReadyForPickup, order.Status);
    }

    [Fact]
    public void Confirmed_order_transitions_correctly_to_ready_for_pickup()
    {
        // BR-254 domain compliance: verify state machine integrity
        var line = OrderLine.Create(MealId.New(), 3);
        line.Allocate(3);

        var order = Order.Create(line);
        Assert.Equal(OrderStatus.Pending, order.Status);

        order.Confirm();
        Assert.Equal(OrderStatus.Confirmed, order.Status);

        var result = order.MarkReadyForPickup(ReadyAt);
        Assert.True(result.IsSuccess);
        Assert.Equal(OrderStatus.ReadyForPickup, order.Status);
    }
}
