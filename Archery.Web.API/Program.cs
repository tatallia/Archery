using Archery.Data.EF.Extensions;
using Archery.Data.Repository.Extensions;
using Archery.Domain.Logic.Extensions;
using Archery.Web.API.Extensions;
using Microsoft.AspNetCore.Identity;

namespace Archery.Web.API;

public static class Program
{
    #region Public Methods

    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        // Add services to the container.
        builder.Services.AddAuthorization();
        builder.Services.AddControllersWithViews();
        builder.Services.AddArcheryContext(builder.Configuration);
        builder.Services.AddArcheryIdentity().AddSignInManager();
        builder.Services.AddArcheryAuthentication();
        builder.Services.AddRepositories();
        builder.Services.AddServices();
        builder.Services.AddArcheryOpenApi();

        var app = builder.Build();

        // Configure the HTTP request pipeline.
        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
            app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "Archery API"));
        }

        app.UseHttpsRedirection();
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseRateLimiter();
        app.MapControllers();

        app.Run();
    }

    #endregion
}