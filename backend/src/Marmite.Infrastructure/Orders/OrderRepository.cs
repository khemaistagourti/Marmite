using Marmite.Application.Orders;
using Marmite.Domain.Cooks;
using Marmite.Domain.Orders;
using Marmite.Domain.Users;
using Marmite.Persistence.Database;
using Microsoft.EntityFrameworkCore;

namespace Marmite.Infrastructure.Orders;

public sealed class OrderRepository : IOrderRepository, IOrderQueries
{
    private readonly MarmiteDbContext _dbContext;

    public OrderRepository(MarmiteDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    private IQueryable<Order> Orders => _dbContext.Orders.Include(order => order.Events);

    /// <summary>BR-411 : recherche par identifiant technique uniquement.</summary>
    public Task<Order?> GetByIdAsync(
        OrderId id,
        CancellationToken cancellationToken)
    {
        return Orders.SingleOrDefaultAsync(
            order => order.Id == id,
            cancellationToken);
    }

    public Task AddAsync(
        Order order,
        CancellationToken cancellationToken)
    {
        return _dbContext.Orders
            .AddAsync(order, cancellationToken)
            .AsTask();
    }

    public Task SaveChangesAsync(
        CancellationToken cancellationToken)
    {
        return _dbContext.SaveWithConflictMappingAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Order>> ListByCustomerAsync(
        UserId customerId,
        CancellationToken cancellationToken)
    {
        return await Orders
            .Where(order => order.CustomerId == customerId)
            .OrderByDescending(order => order.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Order>> ListByCookAsync(
        CookId cookId,
        CancellationToken cancellationToken)
    {
        return await Orders
            .Where(order => order.CookId == cookId)
            .OrderByDescending(order => order.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Order>> ListAsync(
        OrderStatus? status,
        PaymentStatus? paymentStatus,
        CancellationToken cancellationToken)
    {
        var query = Orders;

        if (status is { } orderStatus)
        {
            query = query.Where(order => order.Status == orderStatus);
        }

        if (paymentStatus is { } payment)
        {
            query = query.Where(order => order.PaymentStatus == payment);
        }

        return await query
            .OrderByDescending(order => order.CreatedAt)
            .ToListAsync(cancellationToken);
    }
}
