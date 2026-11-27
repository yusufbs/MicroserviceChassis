using FluentAssertions;
using Microservice.Platform.Hosting.Correlation;
using Xunit;

namespace Microservice.Platform.Hosting.Tests;

public class CorrelationContextTests
{
    [Fact]
    public async Task CorrelationContextAccessor_ShouldMaintainIsolationAcrossAsyncTasks()
    {
        var accessor = new CorrelationContextAccessor();
        var id1 = Guid.NewGuid().ToString();
        var id2 = Guid.NewGuid().ToString();

        var task1 = Task.Run(async () =>
        {
            accessor.CorrelationId = id1;
            await Task.Delay(50);
            accessor.CorrelationId.Should().Be(id1);
        });

        var task2 = Task.Run(async () =>
        {
            accessor.CorrelationId = id2;
            await Task.Delay(50);
            accessor.CorrelationId.Should().Be(id2);
        });

        await Task.WhenAll(task1, task2);
    }
}
