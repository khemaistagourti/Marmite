using Marmite.Domain.Orders;

namespace Marmite.Application.Orders;

public interface IOrderRepository
{
    /// <summary>
    /// Recherche par identifiant technique. Le code de remise ne permet jamais de
    /// retrouver une commande (BR-411).
    /// </summary>
    Task<Order?> GetByIdAsync(
        OrderId id,
        CancellationToken cancellationToken);

    Task SaveChangesAsync(
        CancellationToken cancellationToken);

    Task AddAsync(
        Order order,
        CancellationToken cancellationToken);
}
