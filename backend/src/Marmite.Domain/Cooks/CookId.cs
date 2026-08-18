namespace Marmite.Domain.Cooks;

public readonly record struct CookId(Guid Value)
{
    public static CookId New()
        => new(Guid.NewGuid());

    public static CookId Empty
        => new(Guid.Empty);

    public bool IsEmpty
        => Value == Guid.Empty;

    public override string ToString()
        => Value.ToString();
}
