using Archery.Domain.Contract;
using Archery.Domain.Model.Statistics;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

namespace Archery.Web.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class StatisticsController(IStatisticsService service) : ControllerBase
{
    [HttpGet("event/{eventId:int}")]
    public async Task<ActionResult<EventStatistics>> GetEventStatistics([Range(1, int.MaxValue)] int eventId, CancellationToken cancellationToken)
    {
        var statistics = await service.GetEventStatisticsAsync(eventId, cancellationToken);
        return statistics is null ? NotFound($"Event with id {eventId} was not found.") : Ok(statistics);
    }

    [HttpGet("player/{playerId:int}")]
    public async Task<ActionResult<PlayerStatistics>> GetPlayerStatistics([Range(1, int.MaxValue)] int playerId, CancellationToken cancellationToken)
    {
        var statistics = await service.GetPlayerStatisticsAsync(playerId, cancellationToken);
        return statistics is null ? NotFound($"Player with id {playerId} was not found.") : Ok(statistics);
    }
}
