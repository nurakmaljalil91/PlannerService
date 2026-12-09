#nullable enable
using Domain.Enums;

namespace Application.PlannerListItems;

/// <summary>
/// Converts wishlist priorities and bucket categories to and from their lowercase API names.
/// </summary>
public static class ListItemNames
{
    /// <summary>
    /// The accepted priority names: <c>low</c>, <c>medium</c>, <c>high</c>.
    /// </summary>
    public static readonly IReadOnlyList<string> Priorities = Enum.GetValues<ListItemPriority>().Select(ToName).ToList();

    /// <summary>
    /// The accepted category names: <c>travel</c>, <c>experience</c>, <c>learn</c>, <c>adventure</c>, <c>food</c>, <c>other</c>.
    /// </summary>
    public static readonly IReadOnlyList<string> Categories = Enum.GetValues<BucketCategory>().Select(ToName).ToList();

    /// <summary>
    /// Returns the lowercase API name of a value.
    /// </summary>
    /// <typeparam name="TEnum">The enum type.</typeparam>
    /// <param name="value">The value.</param>
    /// <returns>The API name.</returns>
    public static string ToName<TEnum>(TEnum value)
        where TEnum : struct, Enum
        => value.ToString().ToLowerInvariant();

    /// <summary>
    /// Returns the lowercase API name of an optional value.
    /// </summary>
    /// <typeparam name="TEnum">The enum type.</typeparam>
    /// <param name="value">The optional value.</param>
    /// <returns>The API name, or <c>null</c>.</returns>
    public static string? ToName<TEnum>(TEnum? value)
        where TEnum : struct, Enum
        => value is { } v ? ToName(v) : null;

    /// <summary>
    /// Parses an optional API name, ignoring case. Blank input gives <c>null</c>.
    /// </summary>
    /// <typeparam name="TEnum">The enum type.</typeparam>
    /// <param name="name">The name.</param>
    /// <returns>The value, or <c>null</c> when blank or unknown.</returns>
    public static TEnum? Parse<TEnum>(string? name)
        where TEnum : struct, Enum
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        var trimmed = name.Trim();
        return Enum.GetValues<TEnum>()
            .Where(v => string.Equals(ToName(v), trimmed, StringComparison.OrdinalIgnoreCase))
            .Select(v => (TEnum?)v)
            .FirstOrDefault();
    }

    /// <summary>
    /// Returns <c>true</c> when <paramref name="name"/> is blank or a known name of <typeparamref name="TEnum"/>.
    /// </summary>
    /// <typeparam name="TEnum">The enum type.</typeparam>
    /// <param name="name">The name.</param>
    /// <returns>Whether the value is acceptable for an optional field.</returns>
    public static bool IsValidOrBlank<TEnum>(string? name)
        where TEnum : struct, Enum
        => string.IsNullOrWhiteSpace(name) || Parse<TEnum>(name) is not null;
}
