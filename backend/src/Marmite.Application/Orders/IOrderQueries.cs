using Marmite.Domain.Cooks;
using Marmite.Domain.Orders;
using Marmite.Domain.Users;

namespace Marmite.Application.Orders;

/// <summary>Requêtes de lecture sur les commandes (BR-034).</summary>
public interface IOrderQueries
{
    Task<IReadOnlyList<Order>> ListByCustomerAsync(
        UserId customerId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<Order>> ListByCookAsync(
        CookId cookId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<Order>> ListAsync(
        OrderStatus? status,
        PaymentStatus? paymentStatus,
        CancellationToken cancellationToken);
}
