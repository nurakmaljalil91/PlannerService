#nullable enable
using Domain.Enums;

namespace Domain.Entities;

/// <summary>
/// Represents a named list of items owned by a user, such as groceries or a bucket list.
/// </summary>
public class PlannerList : BaseAuditableEntity
{
    /// <summary>
    /// Gets or sets the identifier of the user who owns the list.
    /// </summary>
    public Guid UserId { get; set; }

    /// <summary>
    /// Gets or sets the name of the list.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the kind of the list.
    /// </summary>
    public ListKind Kind { get; set; }

    /// <summary>
    /// Gets or sets the position of the list among the owner's lists.
    /// </summary>
    public int SortOrder { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the list is archived.
    /// </summary>
    public bool IsArchived { get; set; }

    /// <summary>
    /// Gets the items in the list.
    /// </summary>
    public IList<PlannerListItem> Items { get; private set; } = new List<PlannerListItem>();
}
