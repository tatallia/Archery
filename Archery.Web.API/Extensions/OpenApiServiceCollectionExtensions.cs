using Archery.Web.API.Controllers;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;

namespace Archery.Web.API.Extensions;

public static class OpenApiServiceCollectionExtensions
{
    public static IServiceCollection AddArcheryOpenApi(this IServiceCollection services)
    {
        services.AddOpenApi(options => options.AddOperationTransformer<AntiforgeryOperationTransformer>());
        return services;
    }
}

public sealed class AntiforgeryOperationTransformer(IOptions<AntiforgeryOptions> options) : IOpenApiOperationTransformer
{
    public Task TransformAsync(OpenApiOperation operation, OpenApiOperationTransformerContext context,
        CancellationToken cancellationToken)
    {
        if (context.Description.ActionDescriptor is ControllerActionDescriptor action
            && action.ControllerTypeInfo.AsType() == typeof(AuthController)
            && action.ActionName is nameof(AuthController.Register) or nameof(AuthController.Login) or nameof(AuthController.Logout))
        {
            operation.Parameters ??= [];
            operation.Parameters.Add(new OpenApiParameter
            {
                Name = options.Value.HeaderName,
                In = ParameterLocation.Header,
                Required = true,
                Description = "Request token from GET /api/auth/csrf. Use HTTPS and the same browser session; obtain a fresh token after login.",
                Schema = new OpenApiSchema { Type = JsonSchemaType.String }
            });
        }

        return Task.CompletedTask;
    }
}
