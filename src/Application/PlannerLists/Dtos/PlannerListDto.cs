#nullable enable
using Domain.Entities;
using Domain.Enums;

namespace Application.PlannerLists.Dtos;

/// <summary>
/// Data Transfer Object representing a list with its item counts.
/// </summary>
public class PlannerListDto
{
    /// <summary>
    /// Initializes a new instance of the <see cref="PlannerListDto"/> class from a <see cref="PlannerList"/> entity.
    /// </summary>
    /// <param name="source">The source list.</param>
    /// <param name="openCount">The number of unchecked items in the list.</param>
    /// <param name="totalCount">The total number of items in the list.</param>
    /// <param name="unboughtTotals">For a wishlist, the unbought totals per currency.</param>
    public PlannerListDto(PlannerList source, int openCount, int totalCount, IReadOnlyList<CurrencyAmountDto>? unboughtTotals = null)
    {
        Id = source.Id;
        Name = source.Name;
        Kind = ListKindNames.ToName(source.Kind);
        SortOrder = source.SortOrder;
        IsArchived = source.IsArchived;
        OpenCount = openCount;
        TotalCount = totalCount;
        UnboughtTotals = source.Kind == ListKind.Wishlist ? unboughtTotals ?? Array.Empty<CurrencyAmountDto>() : null;
    }

    /// <summary>
    /// Gets the unique identifier of the list.
    /// </summary>
    public long Id { get; init; }

    /// <summary>
    /// Gets the name of the list.
    /// </summary>
    public string Name { get; init; }

    /// <summary>
    /// Gets the kind of the list: <c>general</c>, <c>grocery</c>, <c>wishlist</c> or <c>bucket</c>.
    /// </summary>
    public string Kind { get; init; }

    /// <summary>
    /// Gets the position of the list among the owner's lists.
    /// </summary>
    public int SortOrder { get; init; }

    /// <summary>
    /// Gets a value indicating whether the list is archived.
    /// </summary>
    public bool IsArchived { get; init; }

    /// <summary>
    /// Gets the number of unchecked items in the list.
    /// </summary>
    public int OpenCount { get; init; }

    /// <summary>
    /// Gets the total number of items in the list.
    /// </summary>
    public int TotalCount { get; init; }

    /// <summary>
    /// Gets, for a wishlist, the sum of prices of its unchecked items per currency, ordered by currency.
    /// <c>null</c> for other kinds.
    /// </summary>
    public IReadOnlyList<CurrencyAmountDto>? UnboughtTotals { get; init; }
}

/// <summary>
/// An amount in one currency.
/// </summary>
/// <param name="Currency">The ISO 4217 currency code.</param>
/// <param name="Amount">The amount.</param>
public record CurrencyAmountDto(string Currency, decimal Amount);
