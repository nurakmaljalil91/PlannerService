#nullable enable
using Application.Reminders.Commands.UpdateReminder;
using Application.Reminders.Dtos;
using Domain.Common;
using Domain.Entities;
using Microsoft.AspNetCore.Mvc;
using WebAPI.Controllers;
using WebAPI.UnitTests.TestInfrastructure;

namespace WebAPI.UnitTests.Controllers;

/// <summary>
/// Unit tests for <see cref="RemindersController"/>.
/// </summary>
public sealed class RemindersControllerTests
{
    /// <summary>
    /// Verifies that the id-routed update copies the route id into the command.
    /// </summary>
    [Fact]
    public async Task UpdateReminderById_WithRouteId_SendsCommandWithId()
    {
        var response = CreateResponse(7);
        var mediator = new TestMediator(_ => Task.FromResult<object>(response));
        var controller = new RemindersController(mediator);
        var command = new UpdateReminderCommand { Title = "Updated reminder" };

        var result = await controller.UpdateReminderById(7, command);

        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Same(response, okResult.Value);
        var sentCommand = Assert.IsType<UpdateReminderCommand>(mediator.LastRequest);
        Assert.Equal(7, sentCommand.Id);
        Assert.Equal("Updated reminder", sentCommand.Title);
    }

    /// <summary>
    /// Verifies that the route id takes precedence over an id supplied in the body.
    /// </summary>
    [Fact]
    public async Task UpdateReminderById_WithDifferentBodyId_UsesRouteId()
    {
        var mediator = new TestMediator(_ => Task.FromResult<object>(CreateResponse(7)));
        var controller = new RemindersController(mediator);
        var command = new UpdateReminderCommand { Id = 9, Title = "Updated reminder" };

        await controller.UpdateReminderById(7, command);

        var sentCommand = Assert.IsType<UpdateReminderCommand>(mediator.LastRequest);
        Assert.Equal(7, sentCommand.Id);
    }

    /// <summary>
    /// Verifies that the body-addressed update still forwards the body id unchanged.
    /// </summary>
    [Fact]
    public async Task UpdateReminder_WithBodyId_SendsCommandWithBodyId()
    {
        var response = CreateResponse(9);
        var mediator = new TestMediator(_ => Task.FromResult<object>(response));
        var controller = new RemindersController(mediator);
        var command = new UpdateReminderCommand { Id = 9, Title = "Updated reminder" };

        var result = await controller.UpdateReminder(command);

        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Same(response, okResult.Value);
        var sentCommand = Assert.IsType<UpdateReminderCommand>(mediator.LastRequest);
        Assert.Equal(9, sentCommand.Id);
    }

    private static BaseResponse<ReminderDto> CreateResponse(long id)
        => BaseResponse<ReminderDto>.Ok(new ReminderDto(new Reminder
        {
            Id = id,
            Title = "Updated reminder",
            EventId = 1
        }));
}
