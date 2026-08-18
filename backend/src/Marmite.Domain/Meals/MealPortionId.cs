namespace Marmite.Domain.Meals;

public readonly record struct MealPortionId(Guid Value)
{
    public static MealPortionId New()
        => new(Guid.NewGuid());

    public static MealPortionId Empty
        => new(Guid.Empty);

    public bool IsEmpty
        => Value == Guid.Empty;

    public override string ToString()
        => Value.ToString();
}
