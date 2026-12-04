using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Archery.Data.EF;

public sealed class ArcheryContextFactory : IDesignTimeDbContextFactory<ArcheryContext>
{
    #region Public Methods

    public ArcheryContext CreateDbContext(string[] args)
    {
        const string connectionString = "Server=localhost;Port=3306;Database=Archery;Uid=root;Pwd=;";
        var serverVersion = ServerVersion.AutoDetect(connectionString);

        var options = new DbContextOptionsBuilder<ArcheryContext>()
            .UseMySql(connectionString, serverVersion)
            .UseSnakeCaseNamingConvention()
            .Options;

        return new ArcheryContext(options);
    }

    #endregion
}