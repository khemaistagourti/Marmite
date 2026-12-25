using Marmite.Domain.Cooks;
using Marmite.Domain.Meals;

namespace Marmite.Application.Meals;

/// <summary>Requêtes de lecture sur les offres.</summary>
public interface IMealOfferQueries
{
    /// <summary>Offres non retirées avec une quantité disponible (BR-202, BR-675).</summary>
    Task<IReadOnlyList<MealOffer>> ListOrderableAsync(
        CancellationToken cancellationToken);

    Task<IReadOnlyList<MealOffer>> ListByCookAsync(
        CookId cookId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<MealOffer>> GetManyAsync(
        IReadOnlyCollection<MealId> ids,
        CancellationToken cancellationToken);
}
