namespace Domain.Enums;

/// <summary>
/// The part of a shop a grocery item is found in. Values are declared in store-walk order,
/// which is the order clients group grocery items in.
/// </summary>
public enum GroceryAisle
{
    /// <summary>
    /// Fruit and vegetables.
    /// </summary>
    Produce = 1,

    /// <summary>
    /// Bread and baked goods.
    /// </summary>
    Bakery = 2,

    /// <summary>
    /// Meat, poultry and seafood.
    /// </summary>
    MeatFish = 3,

    /// <summary>
    /// Milk, cheese, yogurt and eggs.
    /// </summary>
    DairyEggs = 4,

    /// <summary>
    /// Frozen food.
    /// </summary>
    Frozen = 5,

    /// <summary>
    /// Dry and canned goods, spices and condiments.
    /// </summary>
    Pantry = 6,

    /// <summary>
    /// Drinks.
    /// </summary>
    Drinks = 7,

    /// <summary>
    /// Cleaning and household supplies.
    /// </summary>
    Household = 8,

    /// <summary>
    /// Toiletries and personal care.
    /// </summary>
    PersonalCare = 9,

    /// <summary>
    /// Anything else.
    /// </summary>
    Other = 10
}
