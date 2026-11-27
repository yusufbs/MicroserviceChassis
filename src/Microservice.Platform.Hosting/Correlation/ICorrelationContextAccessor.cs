namespace Microservice.Platform.Hosting.Correlation;

public interface ICorrelationContextAccessor
{
    string CorrelationId { get; set; }
}

public sealed class CorrelationContextAccessor : ICorrelationContextAccessor
{
    private static readonly AsyncLocal<string?> _currentCorrelationId = new();

    public string CorrelationId
    {
        get => _currentCorrelationId.Value ?? string.Empty;
        set => _currentCorrelationId.Value = value;
    }
}
