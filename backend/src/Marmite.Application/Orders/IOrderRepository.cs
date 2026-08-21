using Marmite.Domain.Orders;

namespace Marmite.Application.Orders;

public interface IOrderRepository
{
    Task<Order?> GetByPickupCodeAsync(
        string pickupCode,
        CancellationToken cancellationToken);

    Task SaveChangesAsync(
        CancellationToken cancellationToken);

    Task AddAsync(
        Order order,
        CancellationToken cancellationToken);
}
