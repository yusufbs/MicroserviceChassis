using Microservice.Platform.Hosting.Configuration;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace Microservice.Platform.Hosting.Security;

public static class SecurityExtensions
{
    public static IServiceCollection AddMicroserviceSecurity(
        this IServiceCollection services,
        MicroserviceOptions options)
    {
        if (!options.Security.Enabled)
        {
            return services;
        }

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(jwt =>
            {
                jwt.Authority = options.Security.Authority;
                jwt.Audience = options.Security.Audience;
                jwt.RequireHttpsMetadata = options.Security.RequireHttpsMetadata;

                jwt.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateAudience = options.Security.ValidateAudience,
                    ValidAudience = options.Security.Audience,
                    ValidateIssuer = options.Security.ValidateIssuer,
                    ValidIssuer = options.Security.Issuer ?? options.Security.Authority,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(30)
                };
            });

        services.AddAuthorization();

        return services;
    }
}
