using Application.PlannerListItems.Commands.AddPlannerListItem;
using Application.PlannerListItems.Dtos;
using Application.PlannerListItems.Queries.GetPlannerListItems;
using Application.PlannerLists.Commands.ClearDoneItems;
using Application.PlannerLists.Commands.CreatePlannerList;
using Application.PlannerLists.Commands.DeletePlannerList;
using Application.PlannerLists.Commands.StartNewTrip;
using Application.PlannerLists.Commands.UpdatePlannerList;
using Application.PlannerLists.Dtos;
using Application.PlannerLists.Queries.GetPlannerListById;
using Application.PlannerLists.Queries.GetPlannerLists;
using Domain.Common;
using Mediator;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebAPI.Controllers;

/// <summary>
/// API controller for the caller's lists and for adding and listing their items.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ListsController : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>
    /// Initializes a new instance of the <see cref="ListsController"/> class.
    /// </summary>
    /// <param name="mediator">The mediator for handling requests.</param>
    public ListsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Retrieves the caller's lists in sort order with open and total item counts.
    /// </summary>
    /// <param name="query">Whether archived lists are included.</param>
    /// <returns>The caller's lists.</returns>
    [HttpGet]
    public async Task<ActionResult<BaseResponse<IReadOnlyList<PlannerListDto>>>> GetLists([FromQuery] GetPlannerListsQuery query)
        => Ok(await _mediator.Send(query));

    /// <summary>
    /// Retrieves one of the caller's lists.
    /// </summary>
    /// <param name="id">The list identifier.</param>
    /// <returns>The list.</returns>
    [HttpGet("{id:long}")]
    public async Task<ActionResult<BaseResponse<PlannerListDto>>> GetList(long id)
        => Ok(await _mediator.Send(new GetPlannerListByIdQuery { Id = id }));

    /// <summary>
    /// Creates a list owned by the caller.
    /// </summary>
    /// <param name="command">The list details.</param>
    /// <returns>The created list.</returns>
    [HttpPost]
    public async Task<ActionResult<BaseResponse<PlannerListDto>>> CreateList([FromBody] CreatePlannerListCommand command)
    {
        var result = await _mediator.Send(command);
        return CreatedAtAction(nameof(GetList), new { id = result.Data?.Id }, result);
    }

    /// <summary>
    /// Renames, re-kinds, moves, archives or unarchives a list. Omitted fields are unchanged.
    /// </summary>
    /// <param name="id">The list identifier.</param>
    /// <param name="command">The changes.</param>
    /// <returns>The updated list.</returns>
    [HttpPatch("{id:long}")]
    public async Task<ActionResult<BaseResponse<PlannerListDto>>> UpdateList(long id, [FromBody] UpdatePlannerListCommand command)
    {
        command.Id = id;
        return Ok(await _mediator.Send(command));
    }

    /// <summary>
    /// Deletes a list and all its items.
    /// </summary>
    /// <param name="id">The list identifier.</param>
    /// <returns>A confirmation message.</returns>
    [HttpDelete("{id:long}")]
    public async Task<ActionResult<BaseResponse<string>>> DeleteList(long id)
        => Ok(await _mediator.Send(new DeletePlannerListCommand { Id = id }));

    /// <summary>
    /// Retrieves a list's items: unchecked in sort order, then checked with the most recently checked first.
    /// </summary>
    /// <param name="id">The list identifier.</param>
    /// <returns>The items.</returns>
    [HttpGet("{id:long}/Items")]
    public async Task<ActionResult<BaseResponse<IReadOnlyList<PlannerListItemDto>>>> GetItems(long id)
        => Ok(await _mediator.Send(new GetPlannerListItemsQuery { ListId = id }));

    /// <summary>
    /// Adds an unchecked item at the end of a list. On a grocery list, text matching a checked item
    /// reuses that item instead: the response is 200 OK with <c>reused</c> set, rather than 201 Created.
    /// </summary>
    /// <param name="id">The list identifier.</param>
    /// <param name="command">The item details.</param>
    /// <returns>The created or reused item.</returns>
    [HttpPost("{id:long}/Items")]
    public async Task<ActionResult<BaseResponse<PlannerListItemDto>>> AddItem(long id, [FromBody] AddPlannerListItemCommand command)
    {
        command.ListId = id;
        var result = await _mediator.Send(command);
        if (result.Data is { Reused: true })
        {
            return Ok(result);
        }

        return CreatedAtAction(nameof(GetItems), new { id }, result);
    }

    /// <summary>
    /// Starts a new trip on a grocery list: every checked staple is unchecked.
    /// </summary>
    /// <param name="id">The grocery list identifier.</param>
    /// <returns>How many items were unchecked.</returns>
    [HttpPost("{id:long}/NewTrip")]
    public async Task<ActionResult<BaseResponse<int>>> StartNewTrip(long id)
        => Ok(await _mediator.Send(new StartNewTripCommand { Id = id }));

    /// <summary>
    /// Clears done items on a grocery list: every checked item that is not a staple is deleted.
    /// </summary>
    /// <param name="id">The grocery list identifier.</param>
    /// <returns>How many items were deleted.</returns>
    [HttpPost("{id:long}/ClearDone")]
    public async Task<ActionResult<BaseResponse<int>>> ClearDone(long id)
        => Ok(await _mediator.Send(new ClearDoneItemsCommand { Id = id }));
}
