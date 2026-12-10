#nullable enable
using Domain.Entities;
using Domain.Enums;
using FluentValidation.Results;
using ValidationException = Application.Common.Exceptions.ValidationException;

namespace Application.PlannerLists;

/// <summary>
/// Shared checks for the actions that only grocery lists offer.
/// </summary>
public static class GroceryListActions
{
    /// <summary>
    /// Throws a validation error unless <paramref name="list"/> is a grocery list.
    /// </summary>
    /// <param name="list">The list the action targets.</param>
    /// <param name="action">The action's name, used in the error message.</param>
    /// <exception cref="ValidationException">When the list is not a grocery list.</exception>
    public static void EnsureGrocery(PlannerList list, string action)
    {
        if (list.Kind != ListKind.Grocery)
        {
            throw new ValidationException(new[]
            {
                new ValidationFailure("Kind", $"{action} is only available on grocery lists.")
            });
        }
    }
}
