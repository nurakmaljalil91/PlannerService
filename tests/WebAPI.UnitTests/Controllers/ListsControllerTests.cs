#nullable enable
using Application.PlannerListItems.Commands.AddPlannerListItem;
using Application.PlannerListItems.Commands.DeletePlannerListItem;
using Application.PlannerListItems.Commands.ScheduleListItem;
using Application.PlannerListItems.Commands.SetPlannerListItemChecked;
using Application.PlannerListItems.Commands.UpdatePlannerListItem;
using Application.PlannerListItems.Dtos;
using Application.PlannerListItems.Queries.GetPlannerListItems;
using Application.PlannerLists.Commands.DeletePlannerList;
using Application.PlannerLists.Commands.UpdatePlannerList;
using Application.PlannerLists.Dtos;
using Application.PlannerLists.Queries.GetPlannerListById;
using Domain.Common;
using Domain.Entities;
using Microsoft.AspNetCore.Mvc;
using WebAPI.Controllers;
using WebAPI.UnitTests.TestInfrastructure;

namespace WebAPI.UnitTests.Controllers;

/// <summary>
/// Unit tests for <see cref="ListsController"/> and <see cref="ListItemsController"/>: route values reach the dispatched requests.
/// </summary>
public sealed class ListsControllerTests
{
    private static readonly BaseResponse<PlannerListDto> ListResponse =
        BaseResponse<PlannerListDto>.Ok(new PlannerListDto(new PlannerList { Id = 7, Name = "Groceries" }, 0, 0));

    private static readonly BaseResponse<PlannerListItemDto> ItemResponse =
        BaseResponse<PlannerListItemDto>.Ok(new PlannerListItemDto(new PlannerListItem { Id = 9, ListId = 7, Text = "Eggs" }));

    /// <summary>
    /// Verifies list routes copy the route id into the request.
    /// </summary>
    [Fact]
    public async Task ListRoutes_SendRouteId()
    {
        var mediator = new TestMediator(_ => Task.FromResult<object>(ListResponse));
        var controller = new ListsController(mediator);

        Assert.IsType<OkObjectResult>((await controller.GetList(7)).Result);
        Assert.Equal(7, Assert.IsType<GetPlannerListByIdQuery>(mediator.LastRequest).Id);

        Assert.IsType<OkObjectResult>((await controller.UpdateList(7, new UpdatePlannerListCommand { Name = "Food" })).Result);
        var update = Assert.IsType<UpdatePlannerListCommand>(mediator.LastRequest);
        Assert.Equal(7, update.Id);
        Assert.Equal("Food", update.Name);

        var deleteMediator = new TestMediator(_ => Task.FromResult<object>(BaseResponse<string>.Ok("deleted")));
        await new ListsController(deleteMediator).DeleteList(7);
        Assert.Equal(7, Assert.IsType<DeletePlannerListCommand>(deleteMediator.LastRequest).Id);
    }

    /// <summary>
    /// Verifies item routes nested under a list copy the list id.
    /// </summary>
    [Fact]
    public async Task NestedItemRoutes_SendListId()
    {
        var mediator = new TestMediator(_ => Task.FromResult<object>(ItemResponse));
        var controller = new ListsController(mediator);

        var created = await controller.AddItem(7, new AddPlannerListItemCommand { Text = "Eggs" });

        Assert.IsType<CreatedAtActionResult>(created.Result);
        Assert.Equal(7, Assert.IsType<AddPlannerListItemCommand>(mediator.LastRequest).ListId);

        var listMediator = new TestMediator(_ => Task.FromResult<object>(
            BaseResponse<IReadOnlyList<PlannerListItemDto>>.Ok(new List<PlannerListItemDto>())));
        await new ListsController(listMediator).GetItems(7);
        Assert.Equal(7, Assert.IsType<GetPlannerListItemsQuery>(listMediator.LastRequest).ListId);
    }

    /// <summary>
    /// Verifies the item controller maps check (with its optional done note), uncheck and schedule, and copies ids.
    /// </summary>
    [Fact]
    public async Task ItemRoutes_MapCheckUncheckAndIds()
    {
        var mediator = new TestMediator(_ => Task.FromResult<object>(ItemResponse));
        var controller = new ListItemsController(mediator);

        await controller.CheckItem(9, null);
        var check = Assert.IsType<SetPlannerListItemCheckedCommand>(mediator.LastRequest);
        Assert.Equal(9, check.Id);
        Assert.True(check.IsChecked);
        Assert.Null(check.DoneNote);

        await controller.CheckItem(9, new CheckPlannerListItemBody { DoneNote = "Loved it" });
        Assert.Equal("Loved it", Assert.IsType<SetPlannerListItemCheckedCommand>(mediator.LastRequest).DoneNote);

        await controller.UncheckItem(9);
        Assert.False(Assert.IsType<SetPlannerListItemCheckedCommand>(mediator.LastRequest).IsChecked);

        await controller.ScheduleItem(9, new ScheduleListItemCommand { CalendarId = 3 });
        var schedule = Assert.IsType<ScheduleListItemCommand>(mediator.LastRequest);
        Assert.Equal(9, schedule.Id);
        Assert.Equal(3, schedule.CalendarId);

        await controller.UpdateItem(9, new UpdatePlannerListItemCommand { Text = "Eggs" });
        Assert.Equal(9, Assert.IsType<UpdatePlannerListItemCommand>(mediator.LastRequest).Id);

        var deleteMediator = new TestMediator(_ => Task.FromResult<object>(BaseResponse<string>.Ok("deleted")));
        await new ListItemsController(deleteMediator).DeleteItem(9);
        Assert.Equal(9, Assert.IsType<DeletePlannerListItemCommand>(deleteMediator.LastRequest).Id);
    }
}
