using Archery.Data.Contract;
using Archery.Domain.Contract;
using Archery.Domain.Model.Statistics;

namespace Archery.Domain.Logic;

public class StatisticsService(IStatisticsRepository repository) : IStatisticsService
{
    public Task<EventStatistics?> GetEventStatisticsAsync(int eventId, CancellationToken cancellationToken)
        => repository.GetEventStatisticsAsync(eventId, cancellationToken);

    public Task<PlayerStatistics?> GetPlayerStatisticsAsync(int playerId, CancellationToken cancellationToken)
        => repository.GetPlayerStatisticsAsync(playerId, cancellationToken);
}
