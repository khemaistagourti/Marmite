namespace Marmite.Domain.Meals;

public readonly record struct MealId(Guid Value)
{
    public static MealId New()
        => new(Guid.NewGuid());

    public static MealId Empty
        => new(Guid.Empty);

    public bool IsEmpty
        => Value == Guid.Empty;

    public override string ToString()
        => Value.ToString();
}
