using Archery.Data.EF.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Archery.Data.EF.Extensions;

public static class ModelBuilderExtension
{
    #region Public Methods

    public static void ConfigureIdentityTableNames(this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ApplicationUser>().ToTable("asp_net_users");
        modelBuilder.Entity<IdentityRole<int>>().ToTable("asp_net_roles");
        modelBuilder.Entity<IdentityUserClaim<int>>().ToTable("asp_net_user_claims");
        modelBuilder.Entity<IdentityRoleClaim<int>>().ToTable("asp_net_role_claims");
        modelBuilder.Entity<IdentityUserLogin<int>>().ToTable("asp_net_user_logins");
        modelBuilder.Entity<IdentityUserToken<int>>().ToTable("asp_net_user_tokens");
        modelBuilder.Entity<IdentityUserRole<int>>().ToTable("asp_net_user_roles");
    }

    #endregion
}