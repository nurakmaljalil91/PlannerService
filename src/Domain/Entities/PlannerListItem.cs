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
    /// Gets or sets the price of a wishlist item.
    /// </summary>
    public decimal? Price { get; set; }

    /// <summary>
    /// Gets or sets the ISO 4217 currency of <see cref="Price"/>.
    /// </summary>
    public string? Currency { get; set; }

    /// <summary>
    /// Gets or sets a link to a wishlist item, such as a product page.
    /// </summary>
    public string? Url { get; set; }

    /// <summary>
    /// Gets or sets the FileService identifier of the item's image, for wishlist and bucket items.
    /// </summary>
    public long? ImageFileId { get; set; }

    /// <summary>
    /// Gets or sets the public URL of the item's image, as FileService reported it when the image was attached.
    /// </summary>
    public string? ImageUrl { get; set; }

    /// <summary>
    /// Gets or sets how much a wishlist item is wanted.
    /// </summary>
    public ListItemPriority? Priority { get; set; }

    /// <summary>
    /// Gets or sets the category of a bucket list item.
    /// </summary>
    public BucketCategory? Category { get; set; }

    /// <summary>
    /// Gets or sets the date a bucket list item is aimed at.
    /// </summary>
    public DateOnly? TargetDate { get; set; }

    /// <summary>
    /// Gets the note recorded when a bucket list item was done.
    /// </summary>
    public string? DoneNote { get; private set; }

    /// <summary>
    /// Gets or sets the aisle a grocery item is found in.
    /// </summary>
    public GroceryAisle? Aisle { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether a grocery item is a staple, which comes back unchecked
    /// when a new trip is started.
    /// </summary>
    public bool IsStaple { get; set; }

    /// <summary>
    /// Gets or sets the identifier of the Planner event a bucket list item is scheduled as.
    /// </summary>
    public long? EventId { get; set; }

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
    /// <param name="doneNote">An optional note recorded with the check, used by bucket list items.</param>
    public void Check(DateTime utcNow, string? doneNote = null)
    {
        if (IsChecked)
        {
            return;
        }

        IsChecked = true;
        CheckedAt = DateTime.SpecifyKind(utcNow, DateTimeKind.Utc);
        DoneNote = string.IsNullOrWhiteSpace(doneNote) ? null : doneNote.Trim();
    }

    /// <summary>
    /// Unchecks the item and clears its checked time and done note, so the same item can be reused.
    /// </summary>
    public void Uncheck()
    {
        IsChecked = false;
        CheckedAt = null;
        DoneNote = null;
    }
}
