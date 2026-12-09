using Archery.Data.Contract;
using Microsoft.Extensions.DependencyInjection;

namespace Archery.Data.Repository.Extensions;

public static class ServiceCollectionExtensions
{
    #region Public Methods

    public static IServiceCollection AddRepositories(this IServiceCollection services)
    {
        services.AddScoped<IArcheryTrailRepository, ArcheryTrailRepository>();
        services.AddScoped<IEventRepository, EventRepository>();
        services.AddScoped<IPlayerEventRepository, PlayerEventRepository>();
        services.AddScoped<IPlayerRepository, PlayerRepository>();
        services.AddScoped<IScoreRepository, ScoreRepository>();
        services.AddScoped<IStatisticsRepository, StatisticsRepository>();

        return services;
    }

    #endregion
}