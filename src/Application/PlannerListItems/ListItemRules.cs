#nullable enable
using FluentValidation;

namespace Application.PlannerListItems;

/// <summary>
/// Shared validation rules for list item fields.
/// </summary>
public static class ListItemRules
{
    /// <summary>
    /// Maximum length of an item's text.
    /// </summary>
    public const int TextMaxLength = 500;

    /// <summary>
    /// Maximum length of an item's note.
    /// </summary>
    public const int NoteMaxLength = 2000;

    /// <summary>
    /// Maximum length of an item's unit.
    /// </summary>
    public const int UnitMaxLength = 20;

    /// <summary>
    /// Applies the text, note, quantity and unit rules.
    /// </summary>
    /// <typeparam name="T">The command type.</typeparam>
    /// <param name="validator">The validator.</param>
    /// <param name="text">Selects the text.</param>
    /// <param name="note">Selects the note.</param>
    /// <param name="quantity">Selects the quantity.</param>
    /// <param name="unit">Selects the unit.</param>
    public static void ApplyItemFieldRules<T>(
        this AbstractValidator<T> validator,
        System.Linq.Expressions.Expression<Func<T, string?>> text,
        System.Linq.Expressions.Expression<Func<T, string?>> note,
        System.Linq.Expressions.Expression<Func<T, decimal?>> quantity,
        System.Linq.Expressions.Expression<Func<T, string?>> unit)
    {
        validator.RuleFor(text)
            .NotEmpty().WithMessage("Text is required.")
            .MaximumLength(TextMaxLength).WithMessage($"Text must not exceed {TextMaxLength} characters.");

        validator.RuleFor(note)
            .MaximumLength(NoteMaxLength).WithMessage($"Note must not exceed {NoteMaxLength} characters.");

        validator.RuleFor(quantity)
            .GreaterThan(0m).WithMessage("Quantity must be greater than 0.")
            .LessThan(1_000_000_000m).WithMessage("Quantity is too large.");

        validator.RuleFor(unit)
            .MaximumLength(UnitMaxLength).WithMessage($"Unit must not exceed {UnitMaxLength} characters.");
    }

    /// <summary>
    /// Trims a value and returns <c>null</c> when it is empty.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>The trimmed value or <c>null</c>.</returns>
    public static string? TrimToNull(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
