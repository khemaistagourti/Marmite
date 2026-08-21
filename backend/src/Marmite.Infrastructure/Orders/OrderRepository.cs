using Marmite.Application.Orders;
using Marmite.Domain.Orders;
using Marmite.Persistence.Database;
using Microsoft.EntityFrameworkCore;

namespace Marmite.Infrastructure.Orders;

public sealed class OrderRepository : IOrderRepository
{
    private readonly MarmiteDbContext _dbContext;

    public OrderRepository(MarmiteDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Order?> GetByPickupCodeAsync(
        string pickupCode,
        CancellationToken cancellationToken)
    {
        return _dbContext.Orders
            .SingleOrDefaultAsync(
                order => order.PickupCode == pickupCode,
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
        return _dbContext.SaveChangesAsync(cancellationToken);
    }
}
