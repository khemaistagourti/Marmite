using Marmite.Application.Orders;
using Marmite.Application.Orders.ConfirmOrder;
using Marmite.Domain.Meals;
using Marmite.Domain.Orders;

namespace Marmite.UnitTests.Orders.ConfirmOrder;

public sealed class ConfirmOrderHandlerTests
{
    [Fact]
    public async Task Handle_should_return_not_found_when_order_does_not_exist()
    {
        var repository = new FakeOrderRepository();
        var handler = new ConfirmOrderHandler(repository);

        var command = new ConfirmOrderCommand("123456");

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
    public async Task Handle_should_confirm_fully_allocated_order_and_save_changes()
    {
        var orderLine = OrderLine.Create(
            MealId.New(),
            5);

        var order = Order.Create(orderLine);

        orderLine.Allocate(5);

        var repository = new FakeOrderRepository(order);
        var handler = new ConfirmOrderHandler(repository);

        var command = new ConfirmOrderCommand(
            order.PickupCode);

        var result = await handler.Handle(
            command,
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(
            OrderStatus.Confirmed,
            order.Status);

        Assert.True(repository.SaveChangesCalled);
    }

    [Fact]
    public async Task Handle_should_return_not_fully_allocated_and_not_save_changes()
    {
        var orderLine = OrderLine.Create(
            MealId.New(),
            5);

        var order = Order.Create(orderLine);

        orderLine.Allocate(2);

        var repository = new FakeOrderRepository(order);
        var handler = new ConfirmOrderHandler(repository);

        var command = new ConfirmOrderCommand(
            order.PickupCode);

        var result = await handler.Handle(
            command,
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(
            "Order.LineNotFullyAllocated",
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
