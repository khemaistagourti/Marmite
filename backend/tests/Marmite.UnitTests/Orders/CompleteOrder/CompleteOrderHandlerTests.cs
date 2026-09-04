using Marmite.Application.Orders;
using Marmite.Application.Orders.CompleteOrder;
using Marmite.Domain.Meals;
using Marmite.Domain.Orders;

namespace Marmite.UnitTests.Orders.CompleteOrder;

public sealed class CompleteOrderHandlerTests
{
    [Fact]
    public async Task Handle_should_return_not_found_when_order_does_not_exist()
    {
        var repository = new FakeOrderRepository();
        var handler = new CompleteOrderHandler(repository);

        var command = new CompleteOrderCommand("123456");

        var result = await handler.Handle(
            command,
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(
            "Order.NotFound",
            result.Error.Code);

        Assert.False(repository.SaveChangesCalled);
    }

    [Fact]
    public async Task Handle_should_complete_ready_order_and_save_changes()
    {
        var orderLine = OrderLine.Create(
            MealId.New(),
            2);

        var order = Order.Create(orderLine);

        Assert.True(order.Line.Allocate(2).IsSuccess);
        Assert.True(order.Confirm().IsSuccess);
        Assert.True(order.MarkReadyForPickup(
    new DateTimeOffset(2026, 9, 2, 10, 0, 0, TimeSpan.Zero)).IsSuccess);
        order.ValidatePayment();
        var repository = new FakeOrderRepository(order);
        var handler = new CompleteOrderHandler(repository);

        var command = new CompleteOrderCommand(
            order.PickupCode);

        var result = await handler.Handle(
            command,
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(
            OrderStatus.Completed,
            order.Status);

        Assert.True(repository.SaveChangesCalled);
    }

    [Fact]
    public async Task Handle_should_return_invalid_status_when_order_is_not_ready_for_pickup()
    {
        var orderLine = OrderLine.Create(
            MealId.New(),
            2);

        var order = Order.Create(orderLine);

        var repository = new FakeOrderRepository(order);
        var handler = new CompleteOrderHandler(repository);

        var command = new CompleteOrderCommand(
            order.PickupCode);

        var result = await handler.Handle(
            command,
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(
            "Order.InvalidStatus",
            result.Error.Code);

        Assert.Equal(
            OrderStatus.Pending,
            order.Status);

        Assert.False(repository.SaveChangesCalled);
    }

    private sealed class FakeOrderRepository : IOrderRepository
    {
        private readonly Order? _order;

        public FakeOrderRepository(Order? order = null)
        {
            _order = order;
        }

        public bool SaveChangesCalled { get; private set; }

        public Task<Order?> GetByPickupCodeAsync(
            string pickupCode,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(
                _order?.PickupCode == pickupCode
                    ? _order
                    : null);
        }

        public Task SaveChangesAsync(
            CancellationToken cancellationToken)
        {
            SaveChangesCalled = true;

            return Task.CompletedTask;
        }

        public Task AddAsync(
            Order order,
            CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }
    }
}
