# Microservice.Platform.Hosting (.NET 10 Microservice Chassis)

`Microservice.Platform.Hosting` is a production-grade, configurable foundational assembly (chassis) designed for enterprise .NET 10 microservices. It standardizes and encapsulates everything required for a microservice instance to run reliably across distributed cloud and container environments.

---

## 🏛 Architectural Capabilities

| Pillar | Technology & Pattern | Description |
| :--- | :--- | :--- |
| **Observability** | **OpenTelemetry & Serilog** | Vendor-neutral OTLP tracing & metrics, structured JSON logging with enriched metadata (service, version, environment, instance ID). |
| **Distributed Tracing** | **Correlation IDs & W3C TraceContext** | Automatic extraction, generation, and propagation of `X-Correlation-ID` across inbound HTTP, outbound HTTP clients, logs, and MassTransit headers. |
| **Resilience** | **Microsoft.Extensions.Http.Resilience (Polly v8)** | Standard resilience pipelines for downstream HTTP calls: exponential backoff retries with jitter, circuit breaker, rate limiting, and timeouts. |
| **API Standards** | **Native OpenAPI, Scalar & RFC 7807** | .NET 10 native OpenAPI with interactive Scalar documentation UI and standardized `ProblemDetails` via `IExceptionHandler`. |
| **API Versioning** | **Asp.Versioning.Http** | URL and header-based API versioning support with API Explorer metadata generation. |
| **Security** | **JWT Bearer & Claims Validation** | Configurable token validation parameters, authority/audience/issuer binding, with opt-out for internal headless services. |
| **Messaging** | **MassTransit (InMemory / RabbitMQ)** | Decoupled event-driven pub/sub architecture supporting seamless transition from local `InMemory` to distributed `RabbitMQ`. |
| **Diagnostics** | **ASP.NET Core Health Checks** | Container-ready `/health/live` (liveness) and `/health/ready` (readiness) endpoints with JSON output. |
| **Configuration** | **Options Pattern with Eager Validation** | `ValidateDataAnnotations()` and `ValidateOnStart()` with custom `IValidateOptions<MicroserviceOptions>` to fail fast on invalid configurations. |

---

## 📂 Solution Structure

```
MicroserviceChassis/
├── src/
│   ├── Microservice.Platform.Hosting/       # Core chassis library (.NET 10)
│   │   ├── Api/                             # OpenAPI, Scalar UI, Versioning
│   │   ├── Configuration/                   # MicroserviceOptions & startup validators
│   │   ├── Correlation/                     # Context accessor, middleware & delegating handler
│   │   ├── Exceptions/                      # ProblemDetails exception handler & domain exceptions
│   │   ├── Extensions/                      # WebApplicationBuilder & HostApplicationBuilder extensions
│   │   ├── Health/                          # Liveness & readiness probes
│   │   ├── Logging/                         # Serilog configuration & enrichers
│   │   ├── Messaging/                       # MassTransit bus registration & endpoints
│   │   ├── Observability/                   # OpenTelemetry tracing & metrics
│   │   ├── Resilience/                      # Polly v8 resilient HttpClient builder
│   │   └── Security/                        # JWT Bearer authentication
│   └── Sample.Orders.Contracts/             # Shared message contracts & domain events (.NET 10)
│       ├── Events.cs                        # OrderSubmittedEvent, OrderProcessedEvent
│       └── Dtos.cs                          # CreateOrderRequest, OrderResponse
├── samples/
│   ├── Sample.Orders.Api/                   # Minimal API microservice consuming the chassis
│   ├── Catalog.Api/                         # Sample product catalog Minimal API microservice
│   ├── Sample.Notifications.Worker/         # Headless MassTransit notification worker
│   ├── Sample.OrderProcessor.Worker/        # Headless MassTransit order processor worker
│   └── Billing.Worker/                      # Headless MassTransit billing & invoicing worker
├── tests/
│   └── Microservice.Platform.Hosting.Tests/ # Unit test suite
├── docker-compose.yml                       # Local RabbitMQ broker container
├── ARCHITECTURE.md                          # Architecture diagrams & data flow specs
├── Microservice.Platform.Hosting.sln        # Visual Studio / .NET solution file
├── Directory.Build.props                    # Shared build properties
├── global.json                              # .NET SDK pinning
├── nuget.config                             # Package source configuration
└── .gitignore                               # Git ignore configuration
```

---

## 🚀 Quickstart: Web API Microservice

### 1. `Program.cs`
```csharp
using MassTransit;
using Microservice.Platform.Hosting.Extensions;

var builder = WebApplication.CreateBuilder(args);

// Bootstrap complete chassis
builder.AddMicroserviceChassis(chassis =>
{
    // Enable MassTransit messaging
    chassis.AddMessaging();

    // Register resilient downstream HTTP client
    chassis.AddResilientClient<IPaymentClient, PaymentClient>(client =>
    {
        client.BaseAddress = new Uri("https://api.payments.internal");
    });
});

var app = builder.Build();

// Activate chassis middleware (Correlation, ProblemDetails, Auth, Health, Scalar)
app.UseMicroserviceChassis();

app.MapGet("/api/v1/ping", () => Results.Ok(new { message = "pong" }));

app.Run();
```

### 2. `appsettings.json`
```json
{
  "Microservice": {
    "ServiceInfo": {
      "ServiceName": "Orders.Api",
      "ServiceVersion": "1.0.0",
      "Environment": "Development"
    },
    "Observability": {
      "EnableOpenTelemetry": true,
      "EnableSerilog": true,
      "EnableConsoleSink": true,
      "MinimumLogLevel": "Information"
    },
    "Resilience": {
      "EnableStandardResilience": true,
      "MaxRetryAttempts": 3,
      "BaseDelayMs": 200,
      "TimeoutSeconds": 15
    },
    "Messaging": {
      "Enabled": true,
      "Transport": "InMemory"
    },
    "Api": {
      "EnableOpenApi": true,
      "EnableScalar": true,
      "EnableProblemDetails": true,
      "EnableVersioning": true
    }
  }
}
```

---

## ⚡ Quickstart: Headless Worker Microservice

```csharp
using MassTransit;
using Microservice.Platform.Hosting.Extensions;

var builder = Host.CreateApplicationBuilder(args);

// Bootstrap worker chassis (Serilog, OpenTelemetry, Health, MassTransit)
builder.AddMicroserviceWorkerChassis(chassis =>
{
    chassis.AddMessaging(bus =>
    {
        bus.AddConsumer<OrderSubmittedConsumer>();
    });
});

var host = builder.Build();
host.Run();
```

---

## 🧪 Running the Tests

```bash
dotnet test tests/Microservice.Platform.Hosting.Tests/Microservice.Platform.Hosting.Tests.csproj
```
