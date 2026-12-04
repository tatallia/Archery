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

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete([Range(1, int.MaxValue)] int id, CancellationToken cancellationToken)
    {
        try
        {
            await service.Delete(id, cancellationToken);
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
    public async Task<ActionResult<ArcheryTrailChangeable>> GetArcheryTrailById([Range(1, int.MaxValue)] int id, CancellationToken cancellationToken)
    {
        var trail = await service.LoadByPrimaryKey(id, cancellationToken);
        return trail is null
            ? NotFound($"Archery Trail with id {id} was not found.")
            : Ok(trail);
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ArcheryTrailChangeable>>> GetArcheryTrails(CancellationToken cancellationToken)
        => Ok(await service.LoadAll(cancellationToken));

    [HttpPost]
    public async Task<ActionResult<ArcheryTrailChangeable>> PostArcheryTrail(ArcheryTrailAddable trail, CancellationToken cancellationToken)
    {
        var created = await service.Create(trail, cancellationToken);

        return CreatedAtAction(
            nameof(GetArcheryTrailById),
            new { id = created.Id },
            created);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ArcheryTrailChangeable>> PutArcheryTrails([Range(1, int.MaxValue)] int id, ArcheryTrailChangeable trail, CancellationToken cancellationToken)
    {
        if (id != trail.Id)
        {
            ModelState.AddModelError(nameof(trail.Id), "The route ID must match the trail ID.");
            return ValidationProblem(ModelState);
        }

        try
        {
            var result = await service.Update(trail, cancellationToken);
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound($"{ex.Message}");
        }
    }

    #endregion
}