using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Archery.Data.EF.Extensions;

public static class ServiceCollectionExtensions
{
    #region Public Methods

    public static IServiceCollection AddArcheryContext(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(nameof(ArcheryContext))
            ?? throw new InvalidOperationException($"Connection string '{nameof(ArcheryContext)}' not found.");

        return services.AddDbContext<ArcheryContext>(options =>
            options.UseMySql(
                connectionString,
                ServerVersion.AutoDetect(connectionString))
                    .UseSnakeCaseNamingConvention());
    }

    #endregion
}