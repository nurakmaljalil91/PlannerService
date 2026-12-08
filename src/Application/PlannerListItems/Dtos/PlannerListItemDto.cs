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
    public PlannerListItemDto(PlannerListItem source)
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
}
