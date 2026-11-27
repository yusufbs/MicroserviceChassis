using System.Net;

namespace Microservice.Platform.Hosting.Exceptions;

public class MicroserviceException : Exception
{
    public HttpStatusCode StatusCode { get; }
    public string ErrorCode { get; }

    public MicroserviceException(string message, HttpStatusCode statusCode = HttpStatusCode.InternalServerError, string errorCode = "INTERNAL_SERVER_ERROR")
        : base(message)
    {
        StatusCode = statusCode;
        ErrorCode = errorCode;
    }

    public MicroserviceException(string message, Exception innerException, HttpStatusCode statusCode = HttpStatusCode.InternalServerError, string errorCode = "INTERNAL_SERVER_ERROR")
        : base(message, innerException)
    {
        StatusCode = statusCode;
        ErrorCode = errorCode;
    }
}

public sealed class NotFoundException : MicroserviceException
{
    public NotFoundException(string message) 
        : base(message, HttpStatusCode.NotFound, "RESOURCE_NOT_FOUND") { }
}

public sealed class ValidationException : MicroserviceException
{
    public IDictionary<string, string[]> Errors { get; }

    public ValidationException(string message, IDictionary<string, string[]>? errors = null) 
        : base(message, HttpStatusCode.BadRequest, "VALIDATION_FAILED")
    {
        Errors = errors ?? new Dictionary<string, string[]>();
    }
}

public sealed class ConflictException : MicroserviceException
{
    public ConflictException(string message) 
        : base(message, HttpStatusCode.Conflict, "RESOURCE_CONFLICT") { }
}
