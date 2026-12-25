namespace Marmite.Domain.Meals;

public static class MealRequirements
{
    public static IReadOnlyList<MealRequirement> For(MealType mealType)
    {
        return mealType switch
        {
            MealType.MainDish =>
            [
                new(
                    MealRequirementType.Container,
                    (int)ServingContainerType.FoodBox,
                    true)
            ],

            MealType.Soup =>
            [
                new(
                    MealRequirementType.Container,
                    (int)ServingContainerType.SoupContainer,
                    true),

                new(
                    MealRequirementType.Utensil,
                    (int)UtensilType.Spoon,
                    false)
            ],

            MealType.Salad =>
            [
                new(
                    MealRequirementType.Container,
                    (int)ServingContainerType.FoodBox,
                    true),

                new(
                    MealRequirementType.Utensil,
                    (int)UtensilType.Fork,
                    false)
            ],

            MealType.Dessert =>
            [
                new(
                    MealRequirementType.Container,
                    (int)ServingContainerType.FoodBox,
                    true)
            ],

            MealType.Bakery =>
            [
                new(
                    MealRequirementType.Container,
                    (int)ServingContainerType.Bag,
                    true),

                new(
                    MealRequirementType.Utensil,
                    (int)UtensilType.Napkin,
                    false)
            ],

            MealType.Beverage =>
            [
                new(
                    MealRequirementType.Container,
                    (int)ServingContainerType.Cup,
                    true)
            ],

            _ => throw new ArgumentOutOfRangeException(nameof(mealType))
        };
    }
}
