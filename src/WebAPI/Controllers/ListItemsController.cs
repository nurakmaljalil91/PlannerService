#nullable enable
using Application.PlannerListItems.Commands.DeletePlannerListItem;
using Application.PlannerListItems.Commands.ScheduleListItem;
using Application.PlannerListItems.Commands.SetPlannerListItemChecked;
using Application.PlannerListItems.Commands.UpdatePlannerListItem;
using Application.PlannerListItems.Dtos;
using Application.PlannerListItems.Queries.GetPlannerListItemById;
using Domain.Common;
using Mediator;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace WebAPI.Controllers;

/// <summary>
/// API controller for editing, checking, unchecking and deleting list items.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ListItemsController : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>
    /// Initializes a new instance of the <see cref="ListItemsController"/> class.
    /// </summary>
    /// <param name="mediator">The mediator for handling requests.</param>
    public ListItemsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Retrieves one item from one of the caller's lists.
    /// </summary>
    /// <param name="id">The item identifier.</param>
    /// <returns>The item.</returns>
    [HttpGet("{id:long}")]
    public async Task<ActionResult<BaseResponse<PlannerListItemDto>>> GetItem(long id)
        => Ok(await _mediator.Send(new GetPlannerListItemByIdQuery { Id = id }));

    /// <summary>
    /// Replaces an item's text, note, quantity and unit, and optionally moves it. Does not change its checked state.
    /// </summary>
    /// <param name="id">The item identifier.</param>
    /// <param name="command">The new values.</param>
    /// <returns>The updated item.</returns>
    [HttpPut("{id:long}")]
    public async Task<ActionResult<BaseResponse<PlannerListItemDto>>> UpdateItem(long id, [FromBody] UpdatePlannerListItemCommand command)
    {
        command.Id = id;
        return Ok(await _mediator.Send(command));
    }

    /// <summary>
    /// Checks an item. Checking an already checked item keeps its original checked time and note.
    /// Bucket list items accept an optional done note in the body.
    /// </summary>
    /// <param name="id">The item identifier.</param>
    /// <param name="body">The optional body with a done note.</param>
    /// <returns>The updated item.</returns>
    [HttpPost("{id:long}/check")]
    public async Task<ActionResult<BaseResponse<PlannerListItemDto>>> CheckItem(
        long id,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] CheckPlannerListItemBody? body)
        => Ok(await _mediator.Send(new SetPlannerListItemCheckedCommand { Id = id, IsChecked = true, DoneNote = body?.DoneNote }));

    /// <summary>
    /// Unchecks an item so it can be reused, clearing its checked time and done note.
    /// </summary>
    /// <param name="id">The item identifier.</param>
    /// <returns>The updated item.</returns>
    [HttpPost("{id:long}/uncheck")]
    public async Task<ActionResult<BaseResponse<PlannerListItemDto>>> UncheckItem(long id)
        => Ok(await _mediator.Send(new SetPlannerListItemCheckedCommand { Id = id, IsChecked = false }));

    /// <summary>
    /// Schedules an open bucket list item as a new event in a calendar the user owns, and links the item to it.
    /// Scheduling again creates another event and leaves the previous one unchanged.
    /// </summary>
    /// <param name="id">The item identifier.</param>
    /// <param name="command">The calendar and times of the event.</param>
    /// <returns>The item with its scheduled event.</returns>
    [HttpPost("{id:long}/schedule")]
    public async Task<ActionResult<BaseResponse<PlannerListItemDto>>> ScheduleItem(long id, [FromBody] ScheduleListItemCommand command)
    {
        command.Id = id;
        return Ok(await _mediator.Send(command));
    }

    /// <summary>
    /// Deletes an item.
    /// </summary>
    /// <param name="id">The item identifier.</param>
    /// <returns>A confirmation message.</returns>
    [HttpDelete("{id:long}")]
    public async Task<ActionResult<BaseResponse<string>>> DeleteItem(long id)
        => Ok(await _mediator.Send(new DeletePlannerListItemCommand { Id = id }));
}
