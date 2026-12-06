using Marmite.Application.Cooks;
using Marmite.Application.Meals;
using Marmite.Application.Orders;
using Marmite.Application.Users;
using Marmite.Domain.Cooks;
using Marmite.Domain.Meals;
using Marmite.Domain.Orders;
using Marmite.Domain.Users;

namespace Marmite.Infrastructure.Common.InMemory;

public sealed class InMemoryUserRepository : IUserRepository, IUserQueries
{
    private readonly InMemoryStore _store;

    public InMemoryUserRepository(InMemoryStore store) => _store = store;

    public Task<User?> GetByIdAsync(UserId id, CancellationToken cancellationToken)
        => Task.FromResult(_store.Users.GetValueOrDefault(id));

    public Task AddAsync(User user, CancellationToken cancellationToken)
    {
        _store.Users[user.Id] = user;
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken cancellationToken)
        => Task.FromResult(_store.Users.Values.FirstOrDefault(u => u.Email == normalizedEmail));

    public Task<IReadOnlyList<User>> ListAsync(UserStatus? status, CancellationToken cancellationToken)
        => Task.FromResult<IReadOnlyList<User>>(
            _store.Users.Values.Where(u => status is null || u.Status == status).ToList());

    public Task<IReadOnlyList<User>> GetManyAsync(IReadOnlyCollection<UserId> ids, CancellationToken cancellationToken)
        => Task.FromResult<IReadOnlyList<User>>(
            ids.Select(id => _store.Users.GetValueOrDefault(id)).OfType<User>().ToList());
}

public sealed class InMemoryCookRepository : ICookRepository, ICookQueries
{
    private readonly InMemoryStore _store;

    public InMemoryCookRepository(InMemoryStore store) => _store = store;

    public Task<Cook?> GetByIdAsync(CookId id, CancellationToken cancellationToken)
        => Task.FromResult(_store.Cooks.GetValueOrDefault(id));

    public Task AddAsync(Cook cook, CancellationToken cancellationToken)
    {
        _store.Cooks[cook.Id] = cook;
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task<Cook?> GetByUserIdAsync(UserId userId, CancellationToken cancellationToken)
        => Task.FromResult(_store.Cooks.Values.FirstOrDefault(c => c.UserId == userId));

    public Task<IReadOnlyList<Cook>> ListAsync(CookStatus? status, CancellationToken cancellationToken)
        => Task.FromResult<IReadOnlyList<Cook>>(
            _store.Cooks.Values.Where(c => status is null || c.Status == status).ToList());

    public Task<IReadOnlyList<Cook>> GetManyAsync(IReadOnlyCollection<CookId> ids, CancellationToken cancellationToken)
        => Task.FromResult<IReadOnlyList<Cook>>(
            ids.Select(id => _store.Cooks.GetValueOrDefault(id)).OfType<Cook>().ToList());
}

public sealed class InMemoryMealOfferRepository : IMealOfferRepository, IMealOfferQueries
{
    private readonly InMemoryStore _store;

    public InMemoryMealOfferRepository(InMemoryStore store) => _store = store;

    public Task<MealOffer?> GetByIdAsync(MealId id, CancellationToken cancellationToken)
        => Task.FromResult(_store.Offers.GetValueOrDefault(id));

    public Task AddAsync(MealOffer mealOffer, CancellationToken cancellationToken)
    {
        _store.Offers[mealOffer.Id] = mealOffer;
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task<IReadOnlyList<MealOffer>> ListOrderableAsync(CancellationToken cancellationToken)
        => Task.FromResult<IReadOnlyList<MealOffer>>(
            _store.Offers.Values.Where(o => o.IsOrderable).ToList());

    public Task<IReadOnlyList<MealOffer>> ListByCookAsync(CookId cookId, CancellationToken cancellationToken)
        => Task.FromResult<IReadOnlyList<MealOffer>>(
            _store.Offers.Values.Where(o => o.CookId == cookId).ToList());

    public Task<IReadOnlyList<MealOffer>> GetManyAsync(IReadOnlyCollection<MealId> ids, CancellationToken cancellationToken)
        => Task.FromResult<IReadOnlyList<MealOffer>>(
            ids.Select(id => _store.Offers.GetValueOrDefault(id)).OfType<MealOffer>().ToList());
}

public sealed class InMemoryMealPortionRepository : IMealPortionRepository
{
    private readonly InMemoryStore _store;

    public InMemoryMealPortionRepository(InMemoryStore store) => _store = store;

    public Task<MealPortion?> GetByIdAsync(MealPortionId id, CancellationToken cancellationToken)
        => Task.FromResult(_store.Portions.GetValueOrDefault(id));

    public Task AddAsync(MealPortion portion, CancellationToken cancellationToken)
    {
        _store.Portions[portion.Id] = portion;
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}

public sealed class InMemoryOrderRepository : IOrderRepository, IOrderQueries
{
    private readonly InMemoryStore _store;

    public InMemoryOrderRepository(InMemoryStore store) => _store = store;

    public Task<Order?> GetByIdAsync(OrderId id, CancellationToken cancellationToken)
        => Task.FromResult(_store.Orders.GetValueOrDefault(id));

    public Task AddAsync(Order order, CancellationToken cancellationToken)
    {
        _store.Orders[order.Id] = order;
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task<IReadOnlyList<Order>> ListByCustomerAsync(UserId customerId, CancellationToken cancellationToken)
        => Task.FromResult<IReadOnlyList<Order>>(
            _store.Orders.Values.Where(o => o.CustomerId == customerId).ToList());

    public Task<IReadOnlyList<Order>> ListByCookAsync(CookId cookId, CancellationToken cancellationToken)
        => Task.FromResult<IReadOnlyList<Order>>(
            _store.Orders.Values.Where(o => o.CookId == cookId).ToList());

    public Task<IReadOnlyList<Order>> ListAsync(
        OrderStatus? status,
        PaymentStatus? paymentStatus,
        CancellationToken cancellationToken)
        => Task.FromResult<IReadOnlyList<Order>>(
            _store.Orders.Values
                .Where(o => status is null || o.Status == status)
                .Where(o => paymentStatus is null || o.PaymentStatus == paymentStatus)
                .ToList());
}
