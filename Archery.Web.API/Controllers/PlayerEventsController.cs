using Archery.Domain.Contract;
using Archery.Domain.Model.PlayerEvent;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

namespace Archery.Web.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PlayerEventsController(IPlayerEventService service) : ControllerBase
{
    #region Public Methods

    [HttpPost]
    public async Task<ActionResult<PlayerEventChangeable>> CreatePlayerEvent(PlayerEventAddable playerEvent, CancellationToken cancellationToken)
    {
        try
        {
            var created = await service.CreatePlayerEventAsync(playerEvent, cancellationToken);
            return CreatedAtAction(nameof(GetPlayerEvent), new { id = created.Id }, created);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            return Problem(ex.Message, statusCode: StatusCodes.Status409Conflict);
        }
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeletePlayerEvent([Range(1, int.MaxValue)] int id, CancellationToken cancellationToken)
    {
        try
        {
            await service.DeletePlayerEventAsync(id, cancellationToken);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ex.Message);
        }

        return NoContent();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<PlayerEventChangeable>> GetPlayerEvent([Range(1, int.MaxValue)] int id, CancellationToken cancellationToken)
    {
        var playerEvent = await service.GetPlayerEventByIdAsync(id, cancellationToken);
        return playerEvent is null
            ? NotFound($"Player event with id {id} was not found.")
            : Ok(playerEvent);
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<PlayerEventChangeable>>> GetPlayerEvents(CancellationToken cancellationToken)
        => Ok(await service.GetAllPlayerEventsAsync(cancellationToken));

    [HttpPut("{id:int}")]
    public async Task<ActionResult<PlayerEventChangeable>> UpdatePlayerEvent([Range(1, int.MaxValue)] int id, PlayerEventChangeable playerEvent, CancellationToken cancellationToken)
    {
        if (id != playerEvent.Id)
        {
            ModelState.AddModelError(nameof(playerEvent.Id), "The route ID must match the player event ID.");
            return ValidationProblem(ModelState);
        }

        try
        {
            var result = await service.UpdatePlayerEventAsync(playerEvent, cancellationToken);
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            return Problem(ex.Message, statusCode: StatusCodes.Status409Conflict);
        }
    }

    #endregion
}
