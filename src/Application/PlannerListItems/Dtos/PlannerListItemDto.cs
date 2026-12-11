#nullable enable
using Domain.Entities;

namespace Application.PlannerListItems.Dtos;

/// <summary>
/// Data Transfer Object representing a list item.
/// </summary>
public class PlannerListItemDto
{
    /// <summary>
    /// Initializes a new instance of the <see cref="PlannerListItemDto"/> class from a <see cref="PlannerListItem"/> entity.
    /// </summary>
    /// <param name="source">The source item.</param>
    /// <param name="scheduledEvent">The event the item is scheduled as, if it still exists.</param>
    public PlannerListItemDto(PlannerListItem source, ScheduledEventDto? scheduledEvent = null)
    {
        Id = source.Id;
        ListId = source.ListId;
        Text = source.Text;
        Note = source.Note;
        Quantity = source.Quantity;
        Unit = source.Unit;
        IsChecked = source.IsChecked;
        CheckedAt = source.CheckedAt;
        SortOrder = source.SortOrder;
        Price = source.Price;
        Currency = source.Currency;
        Url = source.Url;
        ImageFileId = source.ImageFileId;
        ImageUrl = source.ImageUrl;
        Priority = ListItemNames.ToName(source.Priority);
        Category = ListItemNames.ToName(source.Category);
        TargetDate = source.TargetDate;
        DoneNote = source.DoneNote;
        Aisle = ListItemNames.ToName(source.Aisle);
        IsStaple = source.IsStaple;
        ScheduledEvent = scheduledEvent;
    }

    /// <summary>
    /// Gets the unique identifier of the item.
    /// </summary>
    public long Id { get; init; }

    /// <summary>
    /// Gets the identifier of the list the item belongs to.
    /// </summary>
    public long ListId { get; init; }

    /// <summary>
    /// Gets the item text.
    /// </summary>
    public string Text { get; init; }

    /// <summary>
    /// Gets the optional note.
    /// </summary>
    public string? Note { get; init; }

    /// <summary>
    /// Gets the optional quantity.
    /// </summary>
    public decimal? Quantity { get; init; }

    /// <summary>
    /// Gets the optional unit of the quantity.
    /// </summary>
    public string? Unit { get; init; }

    /// <summary>
    /// Gets a value indicating whether the item is checked.
    /// </summary>
    public bool IsChecked { get; init; }

    /// <summary>
    /// Gets the UTC time the item was checked, or <c>null</c> when unchecked.
    /// </summary>
    public DateTime? CheckedAt { get; init; }

    /// <summary>
    /// Gets the position of the item within its list.
    /// </summary>
    public int SortOrder { get; init; }

    /// <summary>
    /// Gets the price of a wishlist item.
    /// </summary>
    public decimal? Price { get; init; }

    /// <summary>
    /// Gets the ISO 4217 currency of <see cref="Price"/>.
    /// </summary>
    public string? Currency { get; init; }

    /// <summary>
    /// Gets a link to a wishlist item.
    /// </summary>
    public string? Url { get; init; }

    /// <summary>
    /// Gets the FileService identifier of the item's image.
    /// </summary>
    public long? ImageFileId { get; init; }

    /// <summary>
    /// Gets the public URL of the item's image.
    /// </summary>
    public string? ImageUrl { get; init; }

    /// <summary>
    /// Gets the priority of a wishlist item: <c>low</c>, <c>medium</c> or <c>high</c>; <c>null</c> for other kinds.
    /// </summary>
    public string? Priority { get; init; }

    /// <summary>
    /// Gets the category of a bucket list item.
    /// </summary>
    public string? Category { get; init; }

    /// <summary>
    /// Gets the date a bucket list item is aimed at.
    /// </summary>
    public DateOnly? TargetDate { get; init; }

    /// <summary>
    /// Gets the note recorded when a bucket list item was done.
    /// </summary>
    public string? DoneNote { get; init; }

    /// <summary>
    /// Gets the Planner event a bucket list item is scheduled as; <c>null</c> when not scheduled or the event was deleted.
    /// </summary>
    public ScheduledEventDto? ScheduledEvent { get; init; }

    /// <summary>
    /// Gets the aisle of a grocery item, such as <c>dairy_eggs</c>; <c>null</c> when not set.
    /// </summary>
    public string? Aisle { get; init; }

    /// <summary>
    /// Gets a value indicating whether a grocery item is a staple.
    /// </summary>
    public bool IsStaple { get; init; }

    /// <summary>
    /// Gets a value indicating whether adding the item reused a checked item of the same text in a
    /// grocery list instead of creating a new one. Only set by the add response.
    /// </summary>
    public bool Reused { get; init; }
}
