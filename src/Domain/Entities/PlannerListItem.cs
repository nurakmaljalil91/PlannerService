#nullable enable

namespace Domain.Entities;

/// <summary>
/// Represents an item in a <see cref="PlannerList"/> that can be checked off and unchecked again.
/// </summary>
public class PlannerListItem : BaseAuditableEntity
{
    /// <summary>
    /// Gets or sets the identifier of the list the item belongs to.
    /// </summary>
    public long ListId { get; set; }

    /// <summary>
    /// Gets or sets the list the item belongs to.
    /// </summary>
    public PlannerList List { get; set; } = null!;

    /// <summary>
    /// Gets or sets the item text.
    /// </summary>
    public string Text { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets an optional note for the item.
    /// </summary>
    public string? Note { get; set; }

    /// <summary>
    /// Gets or sets an optional quantity.
    /// </summary>
    public decimal? Quantity { get; set; }

    /// <summary>
    /// Gets or sets an optional unit for the quantity, such as "pcs" or "kg".
    /// </summary>
    public string? Unit { get; set; }

    /// <summary>
    /// Gets a value indicating whether the item is checked.
    /// </summary>
    public bool IsChecked { get; private set; }

    /// <summary>
    /// Gets the UTC time the item was last checked, or <c>null</c> when unchecked.
    /// </summary>
    public DateTime? CheckedAt { get; private set; }

    /// <summary>
    /// Gets or sets the position of the item within its list.
    /// </summary>
    public int SortOrder { get; set; }

    /// <summary>
    /// Checks the item. Checking an already checked item keeps its original checked time.
    /// </summary>
    /// <param name="utcNow">The current UTC time.</param>
    public void Check(DateTime utcNow)
    {
        if (IsChecked)
        {
            return;
        }

        IsChecked = true;
        CheckedAt = DateTime.SpecifyKind(utcNow, DateTimeKind.Utc);
    }

    /// <summary>
    /// Unchecks the item and clears its checked time, so the same item can be reused.
    /// </summary>
    public void Uncheck()
    {
        IsChecked = false;
        CheckedAt = null;
    }
}
