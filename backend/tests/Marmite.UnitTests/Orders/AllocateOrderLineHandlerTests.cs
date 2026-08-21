using Marmite.Application.Orders;
using Marmite.Application.Orders.AllocateOrderLine;
using Marmite.Domain.Meals;
using Marmite.Domain.Orders;

namespace Marmite.UnitTests.Orders;

public sealed class AllocateOrderLineHandlerTests
{
    [Fact]
    public async Task Handle_should_return_not_found_when_order_does_not_exist()
    {
        var repository = new FakeOrderRepository();
        var handler = new AllocateOrderLineHandler(repository);

        var command = new AllocateOrderLineCommand(
            "123456",
            2);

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
    public async Task Handle_should_allocate_quantity_and_save_changes()
    {
        var orderLine = OrderLine.Create(
            MealId.New(),
            5);

        var order = Order.Create(orderLine);

        var repository = new FakeOrderRepository(order);
        var handler = new AllocateOrderLineHandler(repository);

        var command = new AllocateOrderLineCommand(
            order.PickupCode,
            2);

        var result = await handler.Handle(
            command,
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(2, order.Line.AllocatedQuantity);
        Assert.True(repository.SaveChangesCalled);
    }

    [Fact]
    public async Task Handle_should_return_allocation_error_and_not_save_changes()
    {
        var orderLine = OrderLine.Create(
            MealId.New(),
            2);

        var order = Order.Create(orderLine);

        var repository = new FakeOrderRepository(order);
        var handler = new AllocateOrderLineHandler(repository);

        var command = new AllocateOrderLineCommand(
            order.PickupCode,
            5);

        var result = await handler.Handle(
            command,
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(
            "OrderLine.AllocationExceedsQuantity",
            result.Error.Code);

        Assert.Equal(0, order.Line.AllocatedQuantity);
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
