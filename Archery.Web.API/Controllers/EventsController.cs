using Archery.Domain.Contract;
using Archery.Domain.Model.Event;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

namespace Archery.Web.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class EventsController(IEventService service) : ControllerBase
{
    #region Public Methods

    [HttpPost]
    public async Task<ActionResult<EventChangeable>> CreateEvent(EventAddable eventToAdd, CancellationToken cancellationToken)
    {
        try
        {
            var created = await service.CreateEventAsync(eventToAdd, cancellationToken);
            return CreatedAtAction(nameof(GetEvent), new { id = created.Id }, created);
        }
        catch (NullReferenceException ex)
        {
            return Problem(ex.Message, statusCode: StatusCodes.Status412PreconditionFailed);
        }
        catch (InvalidOperationException ex)
        {
            return Problem(ex.Message, statusCode: StatusCodes.Status409Conflict);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound($"{ex.Message}");
        }
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteEvent([Range(1, int.MaxValue)] int id, CancellationToken cancellationToken)
    {
        try
        {
            await service.DeleteEventAsync(id, cancellationToken);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound($"{ex.Message}");
        }

        return NoContent();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<EventFull>> GetEvent([Range(1, int.MaxValue)] int id, CancellationToken cancellationToken)
    {
        var eventEntity = await service.GetEventByIdAsync(id, cancellationToken);
        return eventEntity is null
            ? NotFound($"Event with id {id} was not found.")
            : Ok(eventEntity);
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<EventChangeable>>> GetEvents(CancellationToken cancellationToken)
        => Ok(await service.GetAllEventsAsync(cancellationToken));

    [HttpPut("{id:int}")]
    public async Task<ActionResult<EventChangeable>> UpdateEvent([Range(1, int.MaxValue)] int id, EventChangeable eventToUpdate, CancellationToken cancellationToken)
    {
        if (id != eventToUpdate.Id)
        {
            ModelState.AddModelError(nameof(eventToUpdate.Id), "The route ID must match the event ID.");
            return ValidationProblem(ModelState);
        }

        try
        {
            var result = await service.UpdateEventAsync(eventToUpdate, cancellationToken);
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound($"{ex.Message}");
        }
    }

    #endregion
}