using FluentAssertions;
using Microservice.Platform.Hosting.Configuration;
using Xunit;

namespace Microservice.Platform.Hosting.Tests;

public class MicroserviceOptionsValidatorTests
{
    private readonly MicroserviceOptionsValidator _validator = new();

    [Fact]
    public void Validate_WithValidOptions_ShouldSucceed()
    {
        var options = new MicroserviceOptions
        {
            ServiceInfo = new ServiceInfoOptions
            {
                ServiceName = "Catalog.Api",
                ServiceVersion = "1.0.0"
            }
        };

        var result = _validator.Validate("Microservice", options);

        result.Succeeded.Should().BeTrue();
    }

    [Fact]
    public void Validate_WithEmptyServiceName_ShouldFail()
    {
        var options = new MicroserviceOptions
        {
            ServiceInfo = new ServiceInfoOptions
            {
                ServiceName = ""
            }
        };

        var result = _validator.Validate("Microservice", options);

        result.Succeeded.Should().BeFalse();
        result.Failures.Should().Contain(f => f.Contains("ServiceName"));
    }

    [Fact]
    public void Validate_WithSecurityEnabledButNoAuthorityOrIssuer_ShouldFail()
    {
        var options = new MicroserviceOptions
        {
            ServiceInfo = new ServiceInfoOptions { ServiceName = "Orders.Api" },
            Security = new SecurityOptions
            {
                Enabled = true,
                Authority = null,
                Issuer = null
            }
        };

        var result = _validator.Validate("Microservice", options);

        result.Succeeded.Should().BeFalse();
        result.Failures.Should().Contain(f => f.Contains("Authority or Issuer"));
    }

    [Fact]
    public void Validate_WithRabbitMQEnabledWithoutHost_ShouldFail()
    {
        var options = new MicroserviceOptions
        {
            ServiceInfo = new ServiceInfoOptions { ServiceName = "Orders.Api" },
            Messaging = new MessagingOptions
            {
                Enabled = true,
                Transport = "RabbitMQ",
                Host = ""
            }
        };

        var result = _validator.Validate("Microservice", options);

        result.Succeeded.Should().BeFalse();
        result.Failures.Should().Contain(f => f.Contains("Messaging:Host"));
    }
}
