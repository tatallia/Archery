using Archery.Domain.Contract;
using Microsoft.Extensions.DependencyInjection;

namespace Archery.Domain.Logic.Extensions;

public static class ServiceCollectionExtensions
{
    #region Public Methods

    public static IServiceCollection AddServices(this IServiceCollection services)
    {
        services.AddScoped<IArcheryTrailService, ArcheryTrailService>();
        services.AddScoped<IEventService, EventService>();
        services.AddScoped<IPlayerEventService, PlayerEventService>();
        services.AddScoped<IPlayerService, PlayerService>();
        services.AddScoped<IScoreService, ScoreService>();
        services.AddScoped<IStatisticsService, StatisticsService>();

        return services;
    }

    #endregion
}