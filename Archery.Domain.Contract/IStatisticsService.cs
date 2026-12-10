using Archery.Domain.Model.Statistics;

namespace Archery.Domain.Contract;

public interface IStatisticsService
{
    Task<EventStatistics?> GetEventStatisticsAsync(int eventId, CancellationToken cancellationToken);

    Task<PlayerStatistics?> GetPlayerStatisticsAsync(int playerId, CancellationToken cancellationToken);
}
