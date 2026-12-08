#nullable enable
using Domain.Enums;

namespace Application.PlannerLists;

/// <summary>
/// Converts <see cref="ListKind"/> values to and from their lowercase API names
/// (<c>general</c>, <c>grocery</c>, <c>wishlist</c>, <c>bucket</c>).
/// </summary>
public static class ListKindNames
{
    /// <summary>
    /// The accepted kind names, in display order.
    /// </summary>
    public static readonly IReadOnlyList<string> All = Enum.GetValues<ListKind>().Select(ToName).ToList();

    /// <summary>
    /// Returns the lowercase API name of a kind.
    /// </summary>
    /// <param name="kind">The kind.</param>
    /// <returns>The kind's API name.</returns>
    public static string ToName(ListKind kind) => kind.ToString().ToLowerInvariant();

    /// <summary>
    /// Parses an API kind name, ignoring case.
    /// </summary>
    /// <param name="name">The name to parse.</param>
    /// <param name="kind">The parsed kind when successful.</param>
    /// <returns><c>true</c> when <paramref name="name"/> is a known kind name.</returns>
    public static bool TryParse(string? name, out ListKind kind)
    {
        kind = ListKind.General;
        if (string.IsNullOrWhiteSpace(name))
        {
            return false;
        }

        var match = All.FirstOrDefault(n => string.Equals(n, name.Trim(), StringComparison.OrdinalIgnoreCase));
        return match is not null && Enum.TryParse(match, ignoreCase: true, out kind);
    }

    /// <summary>
    /// Returns <c>true</c> when <paramref name="name"/> is <c>null</c> or a known kind name.
    /// </summary>
    /// <param name="name">The optional name to check.</param>
    /// <returns>Whether the value is acceptable for an optional kind field.</returns>
    public static bool IsValidOrNull(string? name) => name is null || TryParse(name, out _);
}
