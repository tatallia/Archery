using Archery.Domain.Contract;
using Archery.Domain.Model.Player;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

namespace Archery.Web.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PlayersController(IPlayerService service) : ControllerBase
{
    #region Public Methods

    [HttpPost]
    public async Task<ActionResult<PlayerChangeable>> CreatePlayer(PlayerAddable player, CancellationToken cancellationToken)
    {
        try
        {
            var created = await service.CreatePlayerAsync(player, cancellationToken);
            return CreatedAtAction(nameof(GetPlayer), new { id = created.Id }, created);
        }
        catch (InvalidOperationException ex)
        {
            return Problem($"{ex.Message}", statusCode: StatusCodes.Status409Conflict);
        }
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeletePlayer([Range(1, int.MaxValue)] int id, CancellationToken cancellationToken)
    {
        try
        {
            await service.DeletePlayerAsync(id, cancellationToken);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound($"{ex.Message}");
        }

        return NoContent();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<PlayerChangeable>> GetPlayer([Range(1, int.MaxValue)] int id, CancellationToken cancellationToken)
    {
        var player = await service.GetPlayerByIdAsync(id, cancellationToken);
        return player is null
            ? NotFound($"Player with id {id} was not found.")
            : Ok(player);
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<PlayerChangeable>>> GetPlayers(CancellationToken cancellationToken)
        => Ok(await service.GetAllPlayersAsync(cancellationToken));

    [HttpPut("{id:int}")]
    public async Task<ActionResult<PlayerChangeable>> UpdatePlayer([Range(1, int.MaxValue)] int id, PlayerChangeable player, CancellationToken cancellationToken)
    {
        if (id != player.Id)
        {
            ModelState.AddModelError(nameof(player.Id), "The route ID must match the player ID.");
            return ValidationProblem(ModelState);
        }

        try
        {
            var result = await service.UpdatePlayerAsync(player, cancellationToken);
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound($"{ex.Message}");
        }
        catch (InvalidOperationException ex)
        {
            return Problem($"{ex.Message}", statusCode: StatusCodes.Status409Conflict);
        }
    }

    #endregion
}