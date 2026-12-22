using Archery.Data.EF;
using Archery.Data.EF.Entities;
using Archery.Data.EF.Extensions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Archery.Data.Repository.Test;

public sealed class IdentityModelTests
{
    #region Public Methods

    [Theory]
    [InlineData(typeof(ApplicationUser), "asp_net_users", new[] { "Id" })]
    [InlineData(typeof(IdentityRole<int>), "asp_net_roles", new[] { "Id" })]
    [InlineData(typeof(IdentityUserClaim<int>), "asp_net_user_claims", new[] { "Id" })]
    [InlineData(typeof(IdentityRoleClaim<int>), "asp_net_role_claims", new[] { "Id" })]
    [InlineData(typeof(IdentityUserLogin<int>), "asp_net_user_logins", new[] { "LoginProvider", "ProviderKey" })]
    [InlineData(typeof(IdentityUserToken<int>), "asp_net_user_tokens", new[] { "UserId", "LoginProvider", "Name" })]
    [InlineData(typeof(IdentityUserRole<int>), "asp_net_user_roles", new[] { "UserId", "RoleId" })]
    public void Model_MapsIdentityTablesAndKeys(Type entityType, string tableName, string[] keyProperties)
    {
        using var context = new ArcheryContext(CreateOptions());

        var entity = context.Model.FindEntityType(entityType);

        Assert.NotNull(entity);
        Assert.Equal(tableName, entity.GetTableName());
        Assert.Equal(keyProperties, entity.FindPrimaryKey()!.Properties.Select(property => property.Name));
    }

    [Fact]
    public void Model_ConfiguresUserRelationshipsAndPreservesDomainEntities()
    {
        using var context = new ArcheryContext(CreateOptions());

        var user = context.Model.FindEntityType(typeof(ApplicationUser))!;
        Assert.Equal(typeof(int), user.FindProperty(nameof(ApplicationUser.Id))!.ClrType);
        foreach (var name in new[] { nameof(ApplicationUser.FirstName), nameof(ApplicationUser.LastName) })
        {
            var property = user.FindProperty(name)!;
            Assert.True(property.IsNullable);
            Assert.Equal(45, property.GetMaxLength());
        }
        Assert.Contains(user.GetIndexes(), index => index.IsUnique
            && index.Properties.Select(property => property.Name).SequenceEqual([nameof(ApplicationUser.NormalizedUserName)]));

        Type[] dependentTypes = [typeof(IdentityUserClaim<int>), typeof(IdentityUserLogin<int>),
            typeof(IdentityUserToken<int>), typeof(IdentityUserRole<int>)];
        foreach (var dependentType in dependentTypes)
        {
            var entity = context.Model.FindEntityType(dependentType)!;
            var relationship = Assert.Single(entity.GetForeignKeys(), foreignKey => foreignKey.PrincipalEntityType == user);
            Assert.Equal("UserId", Assert.Single(relationship.Properties).Name);
            Assert.Equal(DeleteBehavior.Cascade, relationship.DeleteBehavior);
        }

        var userRole = context.Model.FindEntityType(typeof(IdentityUserRole<int>))!;
        Assert.Contains(userRole.GetForeignKeys(), foreignKey => foreignKey.PrincipalEntityType.ClrType == typeof(IdentityRole<int>)
            && foreignKey.Properties.Single().Name == "RoleId");
        Assert.Equal("event", context.Model.FindEntityType(typeof(Event))!.GetTableName());
        Assert.Equal("player", context.Model.FindEntityType(typeof(Player))!.GetTableName());

        var eventOwner = Assert.Single(context.Model.FindEntityType(typeof(Event))!.GetForeignKeys(),
            foreignKey => foreignKey.PrincipalEntityType == user);
        var ownerId = Assert.Single(eventOwner.Properties);
        Assert.Equal(nameof(Event.CreatedByUserId), ownerId.Name);
        Assert.True(ownerId.IsNullable);
        Assert.False(eventOwner.IsRequired);
        Assert.False(eventOwner.IsUnique);
        Assert.Equal(DeleteBehavior.Restrict, eventOwner.DeleteBehavior);
        Assert.Equal(nameof(Event.CreatedByUser), eventOwner.DependentToPrincipal?.Name);
        Assert.Equal(nameof(ApplicationUser.CreatedEvents), eventOwner.PrincipalToDependent?.Name);
    }

    [Fact]
    public void Services_ResolveIdentityManagersAndEfStores()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<ArcheryContext>(options => ConfigureOptions(options));
        services.AddArcheryIdentity();
        using var provider = services.BuildServiceProvider(validateScopes: true);
        using var scope = provider.CreateScope();

        var manager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<int>>>();

        Assert.True(manager.Options.User.RequireUniqueEmail);
        Assert.True(manager.SupportsUserPassword);
        Assert.True(manager.SupportsUserEmail);
        Assert.True(manager.SupportsUserRole);
        Assert.True(roleManager.SupportsQueryableRoles);
        Assert.IsAssignableFrom<IQueryableUserStore<ApplicationUser>>(
            scope.ServiceProvider.GetRequiredService<IUserStore<ApplicationUser>>());
    }

    #endregion

    #region Private Methods

    private static DbContextOptions<ArcheryContext> CreateOptions()
    {
        var builder = new DbContextOptionsBuilder<ArcheryContext>();
        ConfigureOptions(builder);
        return builder.Options;
    }

    private static void ConfigureOptions(DbContextOptionsBuilder builder)
        => builder.UseMySql("Server=localhost;Database=Archery;", new MySqlServerVersion(new Version(8, 0, 36)))
            .UseSnakeCaseNamingConvention();

    #endregion
}
