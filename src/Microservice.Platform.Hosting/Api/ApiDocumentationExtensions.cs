using Asp.Versioning;
using Microservice.Platform.Hosting.Configuration;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Scalar.AspNetCore;

namespace Microservice.Platform.Hosting.Api;

public static class ApiDocumentationExtensions
{
    public static IServiceCollection AddMicroserviceApiStandards(
        this IServiceCollection services,
        MicroserviceOptions options)
    {
        if (options.Api.EnableVersioning)
        {
            services.AddApiVersioning(v =>
            {
                v.DefaultApiVersion = new ApiVersion(1, 0);
                v.AssumeDefaultVersionWhenUnspecified = true;
                v.ReportApiVersions = true;
            })
            .AddApiExplorer(explorer =>
            {
                explorer.GroupNameFormat = "'v'VVV";
                explorer.SubstituteApiVersionInUrl = true;
            });
        }

        if (options.Api.EnableOpenApi)
        {
            services.AddOpenApi();
        }

        return services;
    }

    public static WebApplication UseMicroserviceApiDocs(
        this WebApplication app,
        MicroserviceOptions options)
    {
        if (options.Api.EnableOpenApi)
        {
            app.MapOpenApi();

            if (options.Api.EnableScalar)
            {
                app.MapScalarApiReference(scalar =>
                {
                    scalar.WithTitle($"{options.ServiceInfo.ServiceName} API Docs")
                          .WithTheme(ScalarTheme.Moon);
                });
            }
        }

        return app;
    }
}
