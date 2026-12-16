using Archery.Domain.Contract;
using Microsoft.Extensions.DependencyInjection;

namespace Archery.Domain.Logic.Extensions;

public static class ServiceCollectionExtensions
{
    #region Public Methods

    public static IServiceCollection AddServices(this IServiceCollection services)
    {
        services.AddScoped<IArcheryTrailService, ArcheryTrailService>();

        return services;
    }

    #endregion
}