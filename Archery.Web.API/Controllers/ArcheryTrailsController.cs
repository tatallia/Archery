using Archery.Domain.Contract;
using Archery.Domain.Model.ArcheryTrail;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

namespace Archery.Web.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ArcheryTrailsController(IArcheryTrailService service) : ControllerBase
{
    #region Public Methods

    [HttpPost]
    public async Task<ActionResult<ArcheryTrailChangeable>> CreateArcheryTrail(ArcheryTrailAddable trail, CancellationToken cancellationToken)
    {
        var created = await service.CreateArcheryTrailAsync(trail, cancellationToken);

        return CreatedAtAction(
            nameof(GetArcheryTrail),
            new { id = created.Id },
            created);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteArcheryTrail([Range(1, int.MaxValue)] int id, CancellationToken cancellationToken)
    {
        try
        {
            await service.DeleteArcheryTrailAsync(id, cancellationToken);
        }
        catch (InvalidOperationException ex)
        {
            return Problem($"{ex.Message}", statusCode: StatusCodes.Status409Conflict);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound($"{ex.Message}");
        }

        return NoContent();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ArcheryTrailChangeable>> GetArcheryTrail([Range(1, int.MaxValue)] int id, CancellationToken cancellationToken)
    {
        var trail = await service.GetArcheryTrailByIdAsync(id, cancellationToken);
        return trail is null
            ? NotFound($"Archery Trail with id {id} was not found.")
            : Ok(trail);
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ArcheryTrailChangeable>>> GetArcheryTrails(CancellationToken cancellationToken)
        => Ok(await service.GetAllArcheryTrailsAsync(cancellationToken));

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ArcheryTrailChangeable>> UpdateArcheryTrail([Range(1, int.MaxValue)] int id, ArcheryTrailChangeable trail, CancellationToken cancellationToken)
    {
        if (id != trail.Id)
        {
            ModelState.AddModelError(nameof(trail.Id), "The route ID must match the trail ID.");
            return ValidationProblem(ModelState);
        }

        try
        {
            var result = await service.UpdateArcheryTrailAsync(trail, cancellationToken);
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound($"{ex.Message}");
        }
    }

    #endregion
}