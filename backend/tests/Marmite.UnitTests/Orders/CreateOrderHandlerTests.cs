using Marmite.Application.Orders;
using Marmite.Application.Orders.CreateOrder;
using Marmite.Domain.Meals;

namespace Marmite.UnitTests.Orders;

public sealed class CreateOrderHandlerTests
{
    [Fact]
    public async Task Handle_should_create_order_and_return_pickup_code()
    {
        var repository = new FakeOrderRepository();
        var handler = new CreateOrderHandler(repository);

        var mealId = MealId.New();

        var command = new CreateOrderCommand(
            mealId,
            2);

        var result = await handler.Handle(
            command,
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.False(string.IsNullOrWhiteSpace(result.Value));

        Assert.NotNull(repository.AddedOrder);
        Assert.Equal(
            result.Value,
            repository.AddedOrder.PickupCode);

        Assert.Equal(
            mealId,
            repository.AddedOrder.Line.MealId);

        Assert.Equal(
            2,
            repository.AddedOrder.Line.Quantity);

        Assert.True(repository.SaveChangesCalled);
    }

    [Fact]
    public async Task Handle_should_return_failure_for_invalid_quantity()
    {
        var repository = new FakeOrderRepository();
        var handler = new CreateOrderHandler(repository);

        var command = new CreateOrderCommand(
            MealId.New(),
            0);

        var result = await handler.Handle(
            command,
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(
            "Order.InvalidLine",
            result.Error.Code);

        Assert.Null(repository.AddedOrder);
        Assert.False(repository.SaveChangesCalled);
    }

    private sealed class FakeOrderRepository : IOrderRepository
    {
        public Marmite.Domain.Orders.Order? AddedOrder { get; private set; }

        public bool SaveChangesCalled { get; private set; }

        public Task<Marmite.Domain.Orders.Order?> GetByPickupCodeAsync(
            string pickupCode,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(
                AddedOrder?.PickupCode == pickupCode
                    ? AddedOrder
                    : null);
        }

        public Task AddAsync(
            Marmite.Domain.Orders.Order order,
            CancellationToken cancellationToken)
        {
            AddedOrder = order;

            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(
            CancellationToken cancellationToken)
        {
            SaveChangesCalled = true;

            return Task.CompletedTask;
        }
    }
}
