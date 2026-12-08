namespace Domain.Enums;

/// <summary>
/// Specifies what a <see cref="Entities.PlannerList"/> is used for.
/// </summary>
public enum ListKind
{
    /// <summary>
    /// A general-purpose list.
    /// </summary>
    General = 0,

    /// <summary>
    /// A grocery list.
    /// </summary>
    Grocery = 1,

    /// <summary>
    /// A list of things to buy.
    /// </summary>
    Wishlist = 2,

    /// <summary>
    /// A list of things to do someday.
    /// </summary>
    Bucket = 3
}
