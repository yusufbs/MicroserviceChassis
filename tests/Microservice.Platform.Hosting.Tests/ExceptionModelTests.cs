using FluentAssertions;
using Microservice.Platform.Hosting.Exceptions;
using Xunit;

namespace Microservice.Platform.Hosting.Tests;

public class ExceptionModelTests
{
    [Fact]
    public void NotFoundException_ShouldSetCorrectStatusCodeAndCode()
    {
        var ex = new NotFoundException("Order 123 not found");

        ex.StatusCode.Should().Be(System.Net.HttpStatusCode.NotFound);
        ex.ErrorCode.Should().Be("RESOURCE_NOT_FOUND");
        ex.Message.Should().Be("Order 123 not found");
    }

    [Fact]
    public void ValidationException_ShouldIncludeValidationErrorsDictionary()
    {
        var errors = new Dictionary<string, string[]>
        {
            ["Email"] = ["Email is invalid."]
        };

        var ex = new ValidationException("Validation error", errors);

        ex.StatusCode.Should().Be(System.Net.HttpStatusCode.BadRequest);
        ex.ErrorCode.Should().Be("VALIDATION_FAILED");
        ex.Errors.Should().ContainKey("Email");
    }
}
