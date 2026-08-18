namespace Marmite.Domain.Meals;

public enum MealPortionStatus
{
    Available = 1,
    Reserved = 2,
    ReadyForPickup = 3,
    PickedUp = 4,
    Expired = 5,
    Cancelled = 6
}
