using Archery.Domain.Contract;
using Archery.Domain.Model.Score;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

namespace Archery.Web.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ScoresController(IScoreService service) : ControllerBase
{
    #region Public Methods

    [HttpPost]
    public async Task<ActionResult<ScoreChangeable>> CreateScore(ScoreAddable score, CancellationToken cancellationToken)
    {
        try
        {
            var created = await service.CreateScoreAsync(score, cancellationToken);
            return CreatedAtAction(nameof(GetScore), new { id = created.Id }, created);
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

    [HttpPost("event/{eventId:int}")]
    public async Task<IActionResult> CreateScoresForEvent(
        [Range(1, int.MaxValue)] int eventId, EventScoresAddable eventScores, CancellationToken cancellationToken)
    {
        try
        {
            await service.CreateScoresForEventAsync(eventId, eventScores, cancellationToken);
            return NoContent();
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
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
    public async Task<IActionResult> DeleteScore([Range(1, int.MaxValue)] int id, CancellationToken cancellationToken)
    {
        try
        {
            await service.DeleteScoreAsync(id, cancellationToken);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ex.Message);
        }

        return NoContent();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ScoreChangeable>> GetScore([Range(1, int.MaxValue)] int id, CancellationToken cancellationToken)
    {
        var score = await service.GetScoreByIdAsync(id, cancellationToken);
        return score is null
            ? NotFound($"Score with id {id} was not found.")
            : Ok(score);
    }

    [HttpGet("event/{eventId:int}")]
    public async Task<ActionResult<IReadOnlyList<ScoreChangeable>>> GetScoresByEvent([Range(1, int.MaxValue)] int eventId, CancellationToken cancellationToken)
        => Ok(await service.GetScoresByEventIdAsync(eventId, cancellationToken));

    [HttpGet("event/{eventId:int}/player/{playerId:int}")]
    public async Task<ActionResult<IReadOnlyList<ScoreChangeable>>> GetScoresByEventAndPlayer(
        [Range(1, int.MaxValue)] int eventId, [Range(1, int.MaxValue)] int playerId, CancellationToken cancellationToken)
        => Ok(await service.GetScoresByEventIdAndPlayerIdAsync(eventId, playerId, cancellationToken));

    [HttpGet("player/{playerId:int}")]
    public async Task<ActionResult<IReadOnlyList<ScoreChangeable>>> GetScoresByPlayer([Range(1, int.MaxValue)] int playerId, CancellationToken cancellationToken)
        => Ok(await service.GetScoresByPlayerIdAsync(playerId, cancellationToken));

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ScoreChangeable>> UpdateScore([Range(1, int.MaxValue)] int id, ScoreChangeable score, CancellationToken cancellationToken)
    {
        if (id != score.Id)
        {
            ModelState.AddModelError(nameof(score.Id), "The route ID must match the score ID.");
            return ValidationProblem(ModelState);
        }

        try
        {
            var result = await service.UpdateScoreAsync(score, cancellationToken);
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
