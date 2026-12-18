using Archery.Domain.Model.Statistics;

namespace Archery.Data.Contract;

public interface IStatisticsRepository
{
    Task<EventStatistics?> GetEventStatisticsAsync(int eventId, CancellationToken cancellationToken);

    Task<PlayerStatistics?> GetPlayerStatisticsAsync(int playerId, CancellationToken cancellationToken);
}
