#nullable enable
using System;
using Domain.Entities;
using Domain.Enums;

namespace Domain.UnitTests.Entities;

/// <summary>
/// Contains unit tests for the <see cref="PlannerList"/> and <see cref="PlannerListItem"/> entities.
/// </summary>
public class PlannerListItemTests
{
    private static readonly DateTime Monday = new(2026, 12, 7, 9, 0, 0, DateTimeKind.Utc);

    /// <summary>
    /// Verifies that new lists and items start with the expected defaults.
    /// </summary>
    [Fact]
    public void New_ListAndItem_HaveDefaults()
    {
        var list = new PlannerList();
        var item = new PlannerListItem();

        Assert.Equal(ListKind.General, list.Kind);
        Assert.False(list.IsArchived);
        Assert.Empty(list.Items);
        Assert.False(item.IsChecked);
        Assert.Null(item.CheckedAt);
    }

    /// <summary>
    /// Verifies that checking an item sets its checked state and time.
    /// </summary>
    [Fact]
    public void Check_UncheckedItem_SetsCheckedAt()
    {
        var item = new PlannerListItem();

        item.Check(Monday);

        Assert.True(item.IsChecked);
        Assert.Equal(Monday, item.CheckedAt);
        Assert.Equal(DateTimeKind.Utc, item.CheckedAt!.Value.Kind);
    }

    /// <summary>
    /// Verifies that checking an already checked item keeps the original checked time.
    /// </summary>
    [Fact]
    public void Check_AlreadyChecked_KeepsOriginalTime()
    {
        var item = new PlannerListItem();
        item.Check(Monday);

        item.Check(Monday.AddDays(1));

        Assert.Equal(Monday, item.CheckedAt);
    }

    /// <summary>
    /// Verifies that unchecking clears the checked time and allows checking again with a new time.
    /// </summary>
    [Fact]
    public void Uncheck_ClearsCheckedAt_AndItemCanBeReused()
    {
        var item = new PlannerListItem { Text = "Eggs" };
        item.Check(Monday);

        item.Uncheck();

        Assert.False(item.IsChecked);
        Assert.Null(item.CheckedAt);

        item.Check(Monday.AddDays(7));
        Assert.Equal(Monday.AddDays(7), item.CheckedAt);
    }

    /// <summary>
    /// Verifies that a done note is recorded on check and cleared on uncheck.
    /// </summary>
    [Fact]
    public void Check_WithDoneNote_RecordsIt_AndUncheckClearsIt()
    {
        var item = new PlannerListItem { Text = "Learn to swim" };

        item.Check(Monday, "  Finished the 10-week course ");

        Assert.Equal("Finished the 10-week course", item.DoneNote);

        item.Uncheck();

        Assert.Null(item.DoneNote);
        Assert.Null(item.CheckedAt);
    }

    /// <summary>
    /// Verifies that a blank done note is stored as null.
    /// </summary>
    [Fact]
    public void Check_WithBlankDoneNote_StoresNull()
    {
        var item = new PlannerListItem();

        item.Check(Monday, "   ");

        Assert.Null(item.DoneNote);
    }
}
