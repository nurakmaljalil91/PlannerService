using Application.PlannerListItems.Commands.DeletePlannerListItem;
using Application.PlannerListItems.Commands.SetPlannerListItemChecked;
using Application.PlannerListItems.Commands.UpdatePlannerListItem;
using Application.PlannerListItems.Dtos;
using Application.PlannerListItems.Queries.GetPlannerListItemById;
using Domain.Common;
using Mediator;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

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
    /// Checks an item. Checking an already checked item keeps its original checked time.
    /// </summary>
    /// <param name="id">The item identifier.</param>
    /// <returns>The updated item.</returns>
    [HttpPost("{id:long}/check")]
    public async Task<ActionResult<BaseResponse<PlannerListItemDto>>> CheckItem(long id)
        => Ok(await _mediator.Send(new SetPlannerListItemCheckedCommand { Id = id, IsChecked = true }));

    /// <summary>
    /// Unchecks an item so it can be reused, clearing its checked time.
    /// </summary>
    /// <param name="id">The item identifier.</param>
    /// <returns>The updated item.</returns>
    [HttpPost("{id:long}/uncheck")]
    public async Task<ActionResult<BaseResponse<PlannerListItemDto>>> UncheckItem(long id)
        => Ok(await _mediator.Send(new SetPlannerListItemCheckedCommand { Id = id, IsChecked = false }));

    /// <summary>
    /// Deletes an item.
    /// </summary>
    /// <param name="id">The item identifier.</param>
    /// <returns>A confirmation message.</returns>
    [HttpDelete("{id:long}")]
    public async Task<ActionResult<BaseResponse<string>>> DeleteItem(long id)
        => Ok(await _mediator.Send(new DeletePlannerListItemCommand { Id = id }));
}
