namespace Marmite.Domain.Meals;

public static class MealPortionTransition
{
    public static bool IsAllowed(
        MealPortionStatus current,
        MealPortionStatus next)
    {
        return (current, next) switch
        {
            (MealPortionStatus.Available, MealPortionStatus.Reserved) => true,
            (MealPortionStatus.Available, MealPortionStatus.Expired) => true,
            (MealPortionStatus.Available, MealPortionStatus.Cancelled) => true,

            (MealPortionStatus.Reserved, MealPortionStatus.ReadyForPickup) => true,
            (MealPortionStatus.Reserved, MealPortionStatus.Expired) => true,
            (MealPortionStatus.Reserved, MealPortionStatus.Cancelled) => true,

            (MealPortionStatus.ReadyForPickup, MealPortionStatus.PickedUp) => true,
            (MealPortionStatus.ReadyForPickup, MealPortionStatus.Expired) => true,

            _ => false
        };
    }
}
