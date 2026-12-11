#nullable enable
using Domain.Entities;
using Domain.Enums;
using FluentValidation;
using FluentValidation.Results;
using ValidationException = Application.Common.Exceptions.ValidationException;

namespace Application.PlannerListItems;

/// <summary>
/// The optional item fields that only some list kinds accept: price, currency, url and priority
/// for wishlists, category and target date for bucket lists, and aisle and staple for grocery lists.
/// </summary>
public interface IListItemKindFields
{
    /// <summary>
    /// Gets the price of a wishlist item.
    /// </summary>
    decimal? Price { get; }

    /// <summary>
    /// Gets the ISO 4217 currency of <see cref="Price"/>.
    /// </summary>
    string? Currency { get; }

    /// <summary>
    /// Gets a link to a wishlist item.
    /// </summary>
    string? Url { get; }

    /// <summary>
    /// Gets the priority name of a wishlist item: <c>low</c>, <c>medium</c> or <c>high</c>.
    /// </summary>
    string? Priority { get; }

    /// <summary>
    /// Gets the category name of a bucket list item.
    /// </summary>
    string? Category { get; }

    /// <summary>
    /// Gets the target date of a bucket list item.
    /// </summary>
    DateOnly? TargetDate { get; }

    /// <summary>
    /// Gets the aisle name of a grocery item, such as <c>dairy_eggs</c>.
    /// </summary>
    string? Aisle { get; }

    /// <summary>
    /// Gets whether a grocery item is a staple; <c>null</c> means not a staple.
    /// </summary>
    bool? IsStaple { get; }

    /// <summary>
    /// Gets the FileService identifier of an image for a wishlist or bucket item; <c>null</c> means no image.
    /// </summary>
    long? ImageFileId { get; }
}

/// <summary>
/// Validates the shape of the kind-specific item fields. Whether they suit the list's kind is
/// checked by <see cref="ListItemKindFields.EnsureFitsKind"/>, since that needs the list.
/// </summary>
/// <typeparam name="T">The command type.</typeparam>
public class ListItemKindFieldsValidator<T> : AbstractValidator<T>
    where T : IListItemKindFields
{
    /// <summary>
    /// The longest accepted url.
    /// </summary>
    public const int UrlMaxLength = 2048;

    /// <summary>
    /// Initializes a new instance of the <see cref="ListItemKindFieldsValidator{T}"/> class.
    /// </summary>
    public ListItemKindFieldsValidator()
    {
        RuleFor(x => x.Price)
            .GreaterThanOrEqualTo(0m).WithMessage("Price must be 0 or more.")
            .PrecisionScale(18, 2, true).WithMessage("Price must have at most 2 decimal places.");

        RuleFor(x => x.Currency)
            .NotEmpty().When(x => x.Price is not null).WithMessage("Currency is required when a price is given.");

        RuleFor(x => x.Currency)
            .Matches("^[A-Za-z]{3}$").When(x => !string.IsNullOrWhiteSpace(x.Currency))
            .WithMessage("Currency must be a three-letter ISO 4217 code.");

        RuleFor(x => x.Url)
            .MaximumLength(UrlMaxLength).WithMessage($"Url must not exceed {UrlMaxLength} characters.")
            .Must(ListItemKindFields.IsHttpUrl).When(x => !string.IsNullOrWhiteSpace(x.Url))
            .WithMessage("Url must be an absolute http or https link.");

        RuleFor(x => x.Priority)
            .Must(ListItemNames.IsValidOrBlank<ListItemPriority>)
            .WithMessage($"Priority must be one of: {string.Join(", ", ListItemNames.Priorities)}.");

        RuleFor(x => x.Category)
            .Must(ListItemNames.IsValidOrBlank<BucketCategory>)
            .WithMessage($"Category must be one of: {string.Join(", ", ListItemNames.Categories)}.");

        RuleFor(x => x.Aisle)
            .Must(ListItemNames.IsValidOrBlank<GroceryAisle>)
            .WithMessage($"Aisle must be one of: {string.Join(", ", ListItemNames.Aisles)}.");

        RuleFor(x => x.ImageFileId)
            .GreaterThan(0).When(x => x.ImageFileId is not null)
            .WithMessage("Image file id must be a positive number.");
    }
}

/// <summary>
/// Checks the kind-specific item fields against a list's kind and copies them onto an item.
/// </summary>
public static class ListItemKindFields
{
    /// <summary>
    /// Returns <c>true</c> when <paramref name="value"/> is an absolute http or https url.
    /// </summary>
    /// <param name="value">The candidate url.</param>
    /// <returns>Whether the url is accepted.</returns>
    public static bool IsHttpUrl(string? value)
        => Uri.TryCreate(value?.Trim(), UriKind.Absolute, out var uri)
           && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
           && !string.IsNullOrEmpty(uri.Host);

    /// <summary>
    /// Rejects wishlist fields on items outside wishlists, bucket fields on items outside bucket lists,
    /// an image on items outside wishlists and bucket lists, and an aisle or a staple flag of <c>true</c> on items outside grocery lists.
    /// </summary>
    /// <param name="kind">The kind of the item's list.</param>
    /// <param name="fields">The submitted fields.</param>
    /// <exception cref="ValidationException">When a field does not suit the list's kind.</exception>
    public static void EnsureFitsKind(ListKind kind, IListItemKindFields fields)
    {
        var failures = new List<ValidationFailure>();

        if (kind != ListKind.Wishlist)
        {
            AddIfSet(failures, nameof(fields.Price), fields.Price is not null, "wishlist");
            AddIfSet(failures, nameof(fields.Currency), !string.IsNullOrWhiteSpace(fields.Currency), "wishlist");
            AddIfSet(failures, nameof(fields.Url), !string.IsNullOrWhiteSpace(fields.Url), "wishlist");
            AddIfSet(failures, nameof(fields.Priority), !string.IsNullOrWhiteSpace(fields.Priority), "wishlist");
        }

        if (kind != ListKind.Bucket)
        {
            AddIfSet(failures, nameof(fields.Category), !string.IsNullOrWhiteSpace(fields.Category), "bucket");
            AddIfSet(failures, nameof(fields.TargetDate), fields.TargetDate is not null, "bucket");
        }

        if (kind is not (ListKind.Wishlist or ListKind.Bucket))
        {
            AddIfSet(failures, nameof(fields.ImageFileId), fields.ImageFileId is not null, "wishlist and bucket");
        }

        if (kind != ListKind.Grocery)
        {
            AddIfSet(failures, nameof(fields.Aisle), !string.IsNullOrWhiteSpace(fields.Aisle), "grocery");
            AddIfSet(failures, nameof(fields.IsStaple), fields.IsStaple == true, "grocery");
        }

        if (failures.Count > 0)
        {
            throw new ValidationException(failures);
        }
    }

    /// <summary>
    /// Copies the kind-specific fields onto an item, replacing what it had. Wishlist items without a
    /// priority get <see cref="ListItemPriority.Medium"/>, and items without a staple flag are not staples.
    /// </summary>
    /// <param name="item">The item to change.</param>
    /// <param name="kind">The kind of the item's list.</param>
    /// <param name="fields">The validated fields.</param>
    public static void ApplyTo(PlannerListItem item, ListKind kind, IListItemKindFields fields)
    {
        item.Price = fields.Price;
        item.Currency = ListItemRules.TrimToNull(fields.Currency)?.ToUpperInvariant();
        item.Url = ListItemRules.TrimToNull(fields.Url);
        item.Priority = kind == ListKind.Wishlist
            ? ListItemNames.Parse<ListItemPriority>(fields.Priority) ?? ListItemPriority.Medium
            : null;
        item.Category = ListItemNames.Parse<BucketCategory>(fields.Category);
        item.TargetDate = fields.TargetDate;
        item.Aisle = ListItemNames.Parse<GroceryAisle>(fields.Aisle);
        item.IsStaple = fields.IsStaple ?? false;
    }

    private static void AddIfSet(List<ValidationFailure> failures, string field, bool isSet, string kind)
    {
        if (isSet)
        {
            failures.Add(new ValidationFailure(field, $"{field} is only accepted on {kind} items."));
        }
    }
}
