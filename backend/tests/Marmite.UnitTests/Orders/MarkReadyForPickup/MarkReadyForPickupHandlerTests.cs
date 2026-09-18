using Marmite.Application.Meals;
using Marmite.Application.Orders;
using Marmite.Application.Orders.MarkReadyForPickup;
using Marmite.Domain.Cooks;
using Marmite.Domain.Meals;
using Marmite.Domain.Orders;

namespace Marmite.UnitTests.Orders.MarkReadyForPickup;

public sealed class MarkReadyForPickupHandlerTests
{
    [Fact]
    public async Task Handle_should_return_not_found_when_order_does_not_exist()
    {
        var orderRepository = new FakeOrderRepository();
        var mealOfferRepository = new FakeMealOfferRepository();
        var handler = new MarkReadyForPickupHandler(orderRepository, mealOfferRepository);

        var command = new MarkReadyForPickupCommand("123456");

        var result = await handler.Handle(
            command,
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(
            "Order.NotFound",
            result.Error.Code);

        Assert.False(orderRepository.SaveChangesCalled);
    }

    [Fact]
    public async Task Handle_should_mark_order_ready_for_pickup_and_save_changes_when_all_safety_requirements_are_satisfied()
    {
        // Arrange: Create a MainDish offer with FoodBox (required)
        var mealOffer = MealOffer.Create(
            MealId.New(),
            CookId.New(),
            MealType.MainDish,
            5,
            12.50m);
        mealOffer.AddContainer(ServingContainerType.FoodBox);

        var orderLine = OrderLine.Create(
            mealOffer.Id,
            2);

        var order = Order.Create(orderLine);

        var allocationResult = order.Line.Allocate(2);
        Assert.True(allocationResult.IsSuccess);

        var confirmResult = order.Confirm();
        Assert.True(confirmResult.IsSuccess);

        var orderRepository = new FakeOrderRepository(order);
        var mealOfferRepository = new FakeMealOfferRepository(mealOffer);
        var handler = new MarkReadyForPickupHandler(orderRepository, mealOfferRepository);

        var command = new MarkReadyForPickupCommand(order.PickupCode);

        // Act
        var result = await handler.Handle(
            command,
            CancellationToken.None);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(OrderStatus.ReadyForPickup, order.Status);
        Assert.True(orderRepository.SaveChangesCalled);
    }

    [Fact]
    public async Task Handle_should_fail_when_safety_critical_requirement_is_missing()
    {
        // Arrange: Create a Soup offer WITHOUT SoupContainer (safety-critical requirement)
        var mealOffer = MealOffer.Create(
            MealId.New(),
            CookId.New(),
            MealType.Soup,
            5,
            8.50m);
        // Intentionally NOT adding SoupContainer to simulate missing safety requirement

        var orderLine = OrderLine.Create(
            mealOffer.Id,
            2);

        var order = Order.Create(orderLine);

        var allocationResult = order.Line.Allocate(2);
        Assert.True(allocationResult.IsSuccess);

        var confirmResult = order.Confirm();
        Assert.True(confirmResult.IsSuccess);

        var orderRepository = new FakeOrderRepository(order);
        var mealOfferRepository = new FakeMealOfferRepository(mealOffer);
        var handler = new MarkReadyForPickupHandler(orderRepository, mealOfferRepository);

        var command = new MarkReadyForPickupCommand(order.PickupCode);

        // Act
        var result = await handler.Handle(
            command,
            CancellationToken.None);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(
            "MealOffer.MissingSafetyRequirements",
            result.Error.Code);

        // Verify order status was NOT changed (BR-254: conditions not met)
        Assert.Equal(OrderStatus.Confirmed, order.Status);

        // Verify save was NOT called (only save on success)
        Assert.False(orderRepository.SaveChangesCalled);
    }

    [Fact]
    public async Task Handle_should_succeed_when_optional_requirements_are_missing()
    {
        // Arrange: Create a Soup offer WITH SoupContainer but WITHOUT Spoon (optional requirement)
        var mealOffer = MealOffer.Create(
            MealId.New(),
            CookId.New(),
            MealType.Soup,
            5,
            8.50m);
        mealOffer.AddContainer(ServingContainerType.SoupContainer);
        // Intentionally NOT adding Spoon to simulate missing optional requirement

        var orderLine = OrderLine.Create(
            mealOffer.Id,
            2);

        var order = Order.Create(orderLine);

        var allocationResult = order.Line.Allocate(2);
        Assert.True(allocationResult.IsSuccess);

        var confirmResult = order.Confirm();
        Assert.True(confirmResult.IsSuccess);

        var orderRepository = new FakeOrderRepository(order);
        var mealOfferRepository = new FakeMealOfferRepository(mealOffer);
        var handler = new MarkReadyForPickupHandler(orderRepository, mealOfferRepository);

        var command = new MarkReadyForPickupCommand(order.PickupCode);

        // Act
        var result = await handler.Handle(
            command,
            CancellationToken.None);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(OrderStatus.ReadyForPickup, order.Status);
        Assert.True(orderRepository.SaveChangesCalled);
    }

    [Fact]
    public async Task Handle_should_return_invalid_status_when_order_is_not_confirmed()
    {
        var mealOffer = MealOffer.Create(
            MealId.New(),
            CookId.New(),
            MealType.MainDish,
            5,
            12.50m);
        mealOffer.AddContainer(ServingContainerType.FoodBox);

        var orderLine = OrderLine.Create(
            mealOffer.Id,
            2);

        var order = Order.Create(orderLine);
        // Order remains Pending (not confirmed)

        var orderRepository = new FakeOrderRepository(order);
        var mealOfferRepository = new FakeMealOfferRepository(mealOffer);
        var handler = new MarkReadyForPickupHandler(orderRepository, mealOfferRepository);

        var command = new MarkReadyForPickupCommand(order.PickupCode);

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

        Assert.False(orderRepository.SaveChangesCalled);
    }

    [Fact]
    public async Task Handle_should_return_not_found_when_meal_offer_does_not_exist()
    {
        // Arrange: Order references a MealOffer that doesn't exist
        var orderLine = OrderLine.Create(
            MealId.New(),
            2);

        var order = Order.Create(orderLine);

        var allocationResult = order.Line.Allocate(2);
        Assert.True(allocationResult.IsSuccess);

        var confirmResult = order.Confirm();
        Assert.True(confirmResult.IsSuccess);

        var orderRepository = new FakeOrderRepository(order);
        var mealOfferRepository = new FakeMealOfferRepository(); // Empty repository
        var handler = new MarkReadyForPickupHandler(orderRepository, mealOfferRepository);

        var command = new MarkReadyForPickupCommand(order.PickupCode);

        // Act
        var result = await handler.Handle(
            command,
            CancellationToken.None);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(
            "MealOffer.NotFound",
            result.Error.Code);

        // Verify order was not changed
        Assert.Equal(OrderStatus.Confirmed, order.Status);
        Assert.False(orderRepository.SaveChangesCalled);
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

    private sealed class FakeMealOfferRepository : IMealOfferRepository
    {
        private readonly MealOffer? _mealOffer;

        public FakeMealOfferRepository(MealOffer? mealOffer = null)
        {
            _mealOffer = mealOffer;
        }

        public Task<MealOffer?> GetByIdAsync(
            MealId id,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(
                _mealOffer?.Id == id
                    ? _mealOffer
                    : null);
        }

        public Task SaveChangesAsync(
            CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }

        public Task AddAsync(
            MealOffer mealOffer,
            CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }
    }
}
