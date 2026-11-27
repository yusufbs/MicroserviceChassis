using Microsoft.Extensions.Options;

namespace Microservice.Platform.Hosting.Configuration;

public sealed class MicroserviceOptionsValidator : IValidateOptions<MicroserviceOptions>
{
    public ValidateOptionsResult Validate(string? name, MicroserviceOptions options)
    {
        var failures = new List<string>();

        if (string.IsNullOrWhiteSpace(options.ServiceInfo.ServiceName))
        {
            failures.Add("ServiceInfo:ServiceName must not be empty.");
        }

        if (options.Security.Enabled)
        {
            if (string.IsNullOrWhiteSpace(options.Security.Authority) && string.IsNullOrWhiteSpace(options.Security.Issuer))
            {
                failures.Add("When Security is enabled, either Authority or Issuer must be configured.");
            }
        }

        if (options.Messaging.Enabled && options.Messaging.Transport.Equals("RabbitMQ", StringComparison.OrdinalIgnoreCase))
        {
            if (string.IsNullOrWhiteSpace(options.Messaging.Host))
            {
                failures.Add("When Messaging with RabbitMQ is enabled, Messaging:Host must not be empty.");
            }
        }

        if (failures.Count > 0)
        {
            return ValidateOptionsResult.Fail(failures);
        }

        return ValidateOptionsResult.Success;
    }
}
