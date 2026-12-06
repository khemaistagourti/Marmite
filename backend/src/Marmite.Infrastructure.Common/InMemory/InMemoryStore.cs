using System.Collections.Concurrent;
using Marmite.Domain.Cooks;
using Marmite.Domain.Meals;
using Marmite.Domain.Orders;
using Marmite.Domain.Users;

namespace Marmite.Infrastructure.Common.InMemory;

/// <summary>
/// Stockage en mémoire pour le développement, la démonstration et les tests
/// (<c>Persistence:Provider=InMemory</c>). Les données disparaissent à l'arrêt.
/// Les opérations d'écriture sont sérialisées par le middleware de l'API.
/// </summary>
public sealed class InMemoryStore
{
    public ConcurrentDictionary<UserId, User> Users { get; } = new();

    public ConcurrentDictionary<CookId, Cook> Cooks { get; } = new();

    public ConcurrentDictionary<MealId, MealOffer> Offers { get; } = new();

    public ConcurrentDictionary<MealPortionId, MealPortion> Portions { get; } = new();

    public ConcurrentDictionary<OrderId, Order> Orders { get; } = new();

    /// <summary>Verrou global utilisé pour sérialiser les écritures (BR-711).</summary>
    public SemaphoreSlim WriteGate { get; } = new(1, 1);
}
