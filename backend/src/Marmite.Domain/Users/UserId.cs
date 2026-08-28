namespace Marmite.Domain.Users;

public readonly record struct UserId(Guid Value)
{
    public bool IsEmpty => Value == Guid.Empty;

    public static UserId New() => new(Guid.NewGuid());

    public static UserId Empty => new(Guid.Empty);
}
