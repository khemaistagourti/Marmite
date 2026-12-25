namespace Marmite.Domain.Orders;

/// <summary>
/// Identifiant technique d'une commande. Il n'est pas le code de remise (BR-411).
/// </summary>
public readonly record struct OrderId(Guid Value)
{
    public static OrderId New() => new(Guid.NewGuid());

    public static OrderId Empty => new(Guid.Empty);

    public bool IsEmpty => Value == Guid.Empty;

    public override string ToString() => Value.ToString();
}
