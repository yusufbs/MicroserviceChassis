# Configurable .NET 10 Microservice Chassis Generator Prompt

Use the prompt below with any AI coding assistant to generate this production-ready solution from scratch, run it with Docker, or scaffold new microservices onto the chassis:

---

```markdown
Create a complete, enterprise-grade, configurable assembly (microservice chassis) and sample ecosystem in C# targeting .NET 10.
The chassis should encapsulate everything required for an instance of a microservice to run reliably in cloud and containerized environments.

### 1. Solution & Project Structure

Create a solution named `Microservice.Platform.Hosting.sln` with the following clean architecture:

1. `src/Microservice.Platform.Hosting` (Class Library - .NET 10, `<FrameworkReference Include="Microsoft.AspNetCore.App" />`):
   - **Configuration**: Strongly-typed `MicroserviceOptions` bindable from `appsettings.json` under `"Microservice"`, enforced with `ValidateDataAnnotations()`, `ValidateOnStart()`, and an `IValidateOptions<MicroserviceOptions>` startup validator.
   - **Correlation**: `ICorrelationContextAccessor` backed by `AsyncLocal<string>`, `CorrelationIdMiddleware` (extracts or generates `X-Correlation-ID`, enriches Serilog LogContext & OpenTelemetry Activity, writes to response headers), and `CorrelationIdDelegatingHandler` (propagates `X-Correlation-ID` to downstream HTTP requests).
   - **Exceptions**: Global RFC 7807 `ProblemDetails` exception handling via `IExceptionHandler` (`GlobalExceptionHandler`), mapping domain exceptions (`NotFoundException`, `ValidationException`, `ConflictException`, `MicroserviceException`) to standard HTTP status codes and structured problem details JSON.
   - **Observability & Logging**: OpenTelemetry metrics & tracing (OTLP exporter support, AspNetCore, HttpClient, and Runtime instrumentation) and Serilog structured JSON logging with custom enrichers (ServiceName, ServiceVersion, Environment, InstanceId, CorrelationId).
   - **Resilience**: `AddResilientHttpClient<TClient, TImplementation>` using `Microsoft.Extensions.Http.Resilience` (Polly v8 standard resilience pipeline: exponential backoff retries with jitter, circuit breaker, and request timeouts).
   - **Security**: Configurable `Microsoft.AspNetCore.Authentication.JwtBearer` with audience/issuer/authority validation, plus authorization policies, with opt-out capability.
   - **API Standards & Docs**: Native .NET 10 OpenAPI (`Microsoft.AspNetCore.OpenApi`), modern interactive Scalar UI (`Scalar.AspNetCore`), and API versioning (`Asp.Versioning.Http`).
   - **Messaging**: MassTransit v8 (Apache 2.0 open source) integration supporting both `InMemory` (testing/dev) and `RabbitMQ` (distributed microservices) with kebab-case endpoint naming.
   - **Diagnostics**: ASP.NET Core Health Checks mapping `/health/live` (liveness) and `/health/ready` (readiness) with custom JSON output.
   - **Extensions**: Fluent bootstrap entry points:
     - `WebApplicationBuilder.AddMicroserviceChassis(...)` and `WebApplication.UseMicroserviceChassis()` for HTTP APIs.
     - `IHostApplicationBuilder.AddMicroserviceWorkerChassis(...)` for headless background consumers.

2. `src/Sample.Orders.Contracts` (Class Library - .NET 10):
   - Extracted shared contracts project containing message types and DTOs:
     - `OrderSubmittedEvent(Guid OrderId, string CustomerId, decimal Amount, DateTime CreatedAtUtc)`
     - `OrderProcessedEvent(Guid OrderId, string TrackingNumber, decimal TotalCharged, DateTime ProcessedAtUtc)`
     - `CreateOrderRequest(string CustomerId, decimal Amount, List<string> Items)`
     - `OrderResponse(Guid OrderId, string CustomerId, decimal Amount, string Status)`

3. `samples/Sample.Orders.Api` (Web API - .NET 10):
   - Minimal API bootstrapping `builder.AddMicroserviceChassis()` and `app.UseMicroserviceChassis()`.
   - Registers MassTransit messaging and a resilient HTTP client (`IPaymentGatewayClient`).
   - Exposes `POST /api/v1/orders` (publishes `OrderSubmittedEvent`) and `GET /api/v1/orders/{id}` with versioning and validation.

4. `samples/Sample.OrderProcessor.Worker` (Console/Worker - .NET 10):
   - Headless background service bootstrapping `builder.AddMicroserviceWorkerChassis()`.
   - Registers MassTransit consumer `OrderProcessingConsumer` consuming `OrderSubmittedEvent`.
   - Simulates multi-step processing: payment verification, warehouse inventory reservation with tracking number, and publishes downstream `OrderProcessedEvent`.

5. `samples/Sample.Notifications.Worker` (Console/Worker - .NET 10):
   - Headless background service consuming `OrderSubmittedEvent` and logging notifications.

6. `tests/Microservice.Platform.Hosting.Tests` (xUnit - .NET 10):
   - Comprehensive test suite covering options validation, async correlation context isolation, and exception mapping.

7. `docker-compose.yml`:
   - Runs RabbitMQ (`rabbitmq:3-management-alpine`) on ports 5672 (AMQP) and 15672 (Management UI).

---

### 2. Instructions to Run the Application with Docker

#### Step 1: Start RabbitMQ Broker
From the solution root directory, start the RabbitMQ container:
```powershell
docker compose up -d
```
- AMQP Broker: `localhost:5672`
- Web Dashboard: `http://localhost:15672` (Username: `guest` | Password: `guest`)

#### Step 2: Configure `appsettings.json` for RabbitMQ
Ensure your services have `"Transport": "RabbitMQ"` in their `appsettings.json`:
```json
{
  "Microservice": {
    "Messaging": {
      "Enabled": true,
      "Transport": "RabbitMQ",
      "Host": "localhost",
      "Port": 5672,
      "Username": "guest",
      "Password": "guest"
    }
  }
}
```

#### Step 3: Run the Services
Open separate terminal windows:

- **Terminal 1 (Order Processor Worker)**:
  ```powershell
  cd samples/Sample.OrderProcessor.Worker
  dotnet run
  ```
  *Output confirms:* `Bus started: rabbitmq://localhost/`

- **Terminal 2 (Notifications Worker - Optional)**:
  ```powershell
  cd samples/Sample.Notifications.Worker
  dotnet run
  ```

- **Terminal 3 (Orders Web API)**:
  ```powershell
  cd samples/Sample.Orders.Api
  dotnet run
  ```
  *Output confirms:* `Now listening on: http://localhost:5000`

#### Step 4: Submit a Test Order
From a new terminal or HTTP client:
```powershell
Invoke-RestMethod -Uri "http://localhost:5000/api/v1/orders" `
  -Method POST `
  -Headers @{ "Content-Type" = "application/json"; "X-Correlation-ID" = "test-corr-101" } `
  -Body '{"customerId": "cust-555", "amount": 149.50, "items": ["Monitor", "Keyboard"]}'
```

#### Step 5: Verify Distributed Processing
In Terminal 1 (`Sample.OrderProcessor.Worker`), observe the distributed processing flow with correlation tracing:
```text
[INF] [OrderProcessor.Worker] [test-corr-101] Order Processor: [START] Processing OrderId: 8f2b... Amount: $149.50
[INF] [OrderProcessor.Worker] [test-corr-101] Order Processor: [STEP 1/3] Verifying payment authorization and fraud scoring...
[INF] [OrderProcessor.Worker] [test-corr-101] Order Processor: [STEP 2/3] Reserving inventory... Assigned TrackingNumber: TRK-20261129-923841
[INF] [OrderProcessor.Worker] [test-corr-101] Order Processor: [COMPLETE] OrderId: 8f2b... successfully processed!
```

---

### 3. Instructions to Create New Projects for Other Microservices

Follow these recipes to quickly scaffold new microservices onto the chassis:

#### 🔷 Scenario A: Creating a New Web API Microservice (e.g. `Catalog.Api`)

1. **Scaffold the project**:
   ```powershell
   dotnet new webapi -n Catalog.Api -o samples/Catalog.Api -f net10.0
   dotnet sln add samples/Catalog.Api/Catalog.Api.csproj
   dotnet add samples/Catalog.Api/Catalog.Api.csproj reference src/Microservice.Platform.Hosting/Microservice.Platform.Hosting.csproj
   dotnet add samples/Catalog.Api/Catalog.Api.csproj reference src/Sample.Orders.Contracts/Sample.Orders.Contracts.csproj
   ```

2. **Configure `appsettings.json`**:
   ```json
   {
     "Microservice": {
       "ServiceInfo": {
         "ServiceName": "Catalog.Api",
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
         "MaxRetryAttempts": 3
       },
       "Messaging": {
         "Enabled": true,
         "Transport": "RabbitMQ",
         "Host": "localhost",
         "Port": 5672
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

3. **Implement `Program.cs`**:
   ```csharp
   using Microservice.Platform.Hosting.Extensions;

   var builder = WebApplication.CreateBuilder(args);

   // Bootstrap chassis
   builder.AddMicroserviceChassis(chassis =>
   {
       chassis.AddMessaging();
   });

   var app = builder.Build();

   // Enable middleware pipeline (Correlation, ExceptionHandler, OpenAPI/Scalar, Health)
   app.UseMicroserviceChassis();

   var catalog = app.MapGroup("/api/v1/catalog").WithTags("Catalog");

   catalog.MapGet("/items", () => Results.Ok(new[]
   {
       new { Id = Guid.NewGuid(), Name = "Pro Laptop", Price = 1299.99m },
       new { Id = Guid.NewGuid(), Name = "Wireless Mouse", Price = 49.99m }
   }));

   app.Run();
   ```

---

#### 🔷 Scenario B: Creating a New Event-Driven Worker Microservice (e.g. `Billing.Worker`)

1. **Scaffold the project**:
   ```powershell
   dotnet new console -n Billing.Worker -o samples/Billing.Worker -f net10.0
   dotnet sln add samples/Billing.Worker/Billing.Worker.csproj
   dotnet add samples/Billing.Worker/Billing.Worker.csproj reference src/Microservice.Platform.Hosting/Microservice.Platform.Hosting.csproj
   dotnet add samples/Billing.Worker/Billing.Worker.csproj reference src/Sample.Orders.Contracts/Sample.Orders.Contracts.csproj
   ```

2. **Update `Billing.Worker.csproj`**:
   Ensure `<FrameworkReference Include="Microsoft.AspNetCore.App" />` is included:
   ```xml
   <Project Sdk="Microsoft.NET.Sdk">
     <PropertyGroup>
       <TargetFramework>net10.0</TargetFramework>
       <OutputType>Exe</OutputType>
       <Nullable>enable</Nullable>
       <ImplicitUsings>enable</ImplicitUsings>
     </PropertyGroup>

     <ItemGroup>
       <FrameworkReference Include="Microsoft.AspNetCore.App" />
     </ItemGroup>

     <ItemGroup>
       <ProjectReference Include="..\..\src\Microservice.Platform.Hosting\Microservice.Platform.Hosting.csproj" />
       <ProjectReference Include="..\..\src\Sample.Orders.Contracts\Sample.Orders.Contracts.csproj" />
     </ItemGroup>
   </Project>
   ```

3. **Configure `appsettings.json`**:
   ```json
   {
     "Microservice": {
       "ServiceInfo": {
         "ServiceName": "Billing.Worker",
         "ServiceVersion": "1.0.0",
         "Environment": "Development"
       },
       "Observability": {
         "EnableOpenTelemetry": true,
         "EnableSerilog": true,
         "EnableConsoleSink": true,
         "MinimumLogLevel": "Information"
       },
       "Messaging": {
         "Enabled": true,
         "Transport": "RabbitMQ",
         "Host": "localhost",
         "Port": 5672
       }
     }
   }
   ```

4. **Implement `Program.cs`**:
   ```csharp
   using MassTransit;
   using Microservice.Platform.Hosting.Extensions;
   using Microsoft.Extensions.Hosting;
   using Microsoft.Extensions.Logging;
   using Sample.Orders.Contracts;

   var builder = Host.CreateApplicationBuilder(args);

   // Bootstrap headless chassis and register consumer
   builder.AddMicroserviceWorkerChassis(chassis =>
   {
       chassis.AddMessaging(bus =>
       {
           bus.AddConsumer<OrderProcessedBillingConsumer>();
       });
   });

   var host = builder.Build();
   host.Run();

   // Consumer implementation
   public class OrderProcessedBillingConsumer : IConsumer<OrderProcessedEvent>
   {
       private readonly ILogger<OrderProcessedBillingConsumer> _logger;

       public OrderProcessedBillingConsumer(ILogger<OrderProcessedBillingConsumer> logger)
       {
           _logger = logger;
       }

       public Task Consume(ConsumeContext<OrderProcessedEvent> context)
       {
           _logger.LogInformation(
               "Billing Worker: Invoicing order {OrderId} for {Amount:C} (Tracking: {Tracking})",
               context.Message.OrderId,
               context.Message.TotalCharged,
               context.Message.TrackingNumber);

           return Task.CompletedTask;
       }
   }
   ```

---

#### 🔷 Scenario C: Adding New Shared Contracts
When defining events or commands shared between microservices:

1. **Declare the Contract**:
   Open [src/Sample.Orders.Contracts/Events.cs](file:///C:/Projects/MicroserviceChassis/src/Sample.Orders.Contracts/Events.cs) (or add a new `.cs` file in that project) and define the strongly-typed message contract under `namespace Sample.Orders.Contracts;`:
   ```csharp
   namespace Sample.Orders.Contracts;

   /// <summary>
   /// Emitted when a payment transaction finishes successfully.
   /// </summary>
   public record PaymentCompletedEvent(
       Guid PaymentId,
       Guid OrderId,
       decimal Amount,
       string PaymentMethod,
       DateTime CompletedAtUtc);
   ```

2. **Publish the Contract from any Producer Service**:
   Inject `IPublishEndpoint` into your endpoint handler or service:
   ```csharp
   app.MapPost("/api/v1/payments", async (
       PaymentRequest request,
       IPublishEndpoint publishEndpoint) =>
   {
       var paymentId = Guid.NewGuid();

       // Publish to RabbitMQ / MassTransit bus
       await publishEndpoint.Publish(new PaymentCompletedEvent(
           paymentId,
           request.OrderId,
           request.Amount,
           "CreditCard",
           DateTime.UtcNow));

       return Results.Accepted($"/api/v1/payments/{paymentId}");
   });
   ```

3. **Consume the Contract in any Consumer Service**:
   Create a class implementing `IConsumer<PaymentCompletedEvent>`:
   ```csharp
   public class PaymentCompletedConsumer : IConsumer<PaymentCompletedEvent>
   {
       private readonly ILogger<PaymentCompletedConsumer> _logger;

       public PaymentCompletedConsumer(ILogger<PaymentCompletedConsumer> logger)
       {
           _logger = logger;
       }

       public Task Consume(ConsumeContext<PaymentCompletedEvent> context)
       {
           var message = context.Message;
           _logger.LogInformation(
               "Payment Consumer: Received PaymentCompletedEvent. PaymentId: {PaymentId}, OrderId: {OrderId}, Amount: {Amount:C}",
               message.PaymentId,
               message.OrderId,
               message.Amount);

           return Task.CompletedTask;
       }
   }
   ```

4. **Register the Consumer in the Consumer's Startup**:
   In `Program.cs` of the consuming microservice:
   ```csharp
   builder.AddMicroserviceWorkerChassis(chassis =>
   {
       chassis.AddMessaging(bus =>
       {
           bus.AddConsumer<PaymentCompletedConsumer>();
       });
   });
   ```

5. **Automated Topology Generation**:
   Because of `Microservice.Platform.Hosting`'s MassTransit configuration:
   - An exchange named `Sample.Orders.Contracts:PaymentCompletedEvent` is created in RabbitMQ automatically.
   - A dedicated queue named `payment-completed` (kebab-cased) is created and bound to the exchange automatically.
   - Outbox, retry policies, and correlation IDs (`X-Correlation-ID`) are attached and propagated across the message headers automatically without requiring manual broker configuration.

---

### 4. Microservice Onboarding Checklist

When creating a new microservice in this solution, verify:
- [ ] **Target Framework**: Project targets `net10.0` and references `src/Microservice.Platform.Hosting`.
- [ ] **Shared Contracts**: Project references `src/Sample.Orders.Contracts` for shared events and commands.
- [ ] **Configuration**: `appsettings.json` has a `"Microservice"` section with a unique, descriptive `ServiceName`.
- [ ] **Messaging Transport**: `Messaging:Transport` is set to `"RabbitMQ"` for cross-process communication (or `"InMemory"` for local test suites).
- [ ] **Diagnostics**: Health check endpoints respond at `/health/live` (liveness) and `/health/ready` (readiness).
- [ ] **API Documentation**: Interactive Scalar API documentation is accessible at `/scalar/v1` (for Web APIs).
- [ ] **Resilient Outbound Calls**: All outbound HTTP calls use `chassis.AddResilientClient<TClient, TImpl>()` to ensure automatic retry, circuit breaker, timeout, and correlation ID propagation.
- [ ] **Error Handling**: Custom domain exceptions inherit from `MicroserviceException` so they are automatically serialized as RFC 7807 `ProblemDetails`.

---

### 5. Technical Requirements & Generation Constraints

- **Zero Placeholders**: Write complete, working C# code for all classes, records, middlewares, and configuration files without placeholders, ellipses (`// ...`), or omitted methods.
- **Null Safety**: Enable `<Nullable>enable</Nullable>` across all projects and eliminate null reference compiler warnings.
- **Dependencies**: Use official stable NuGet packages (Serilog 10.x, OpenTelemetry 1.11.x, MassTransit 8.3.6 open-source, Microsoft.Extensions.Http.Resilience 10.x, Scalar.AspNetCore 2.x).
- **Container Readiness**: Include `docker-compose.yml` preconfigured for RabbitMQ so multi-service distributed workflows work out-of-the-box.
- **Verification**: Include an xUnit test project validating options binding, exception-to-problem-details mapping, and asynchronous correlation tracking.
```

---

## 💡 How to Use This Prompt

1. **New Solution Generation**: Copy everything inside the markdown block above and paste it into any AI coding assistant to generate the entire chassis, sample microservices, tests, and Docker setup from scratch.
2. **Team Standard**: Use this document as the enterprise architectural standard for all new .NET microservices in your organization.
3. **Continuous Extension**: When new capabilities are needed (e.g. Distributed Caching with Redis, Event Sourcing, or Mongo/Postgres repositories), add an extension method to `MicroserviceChassisBuilder` following the pattern demonstrated in `src/Microservice.Platform.Hosting/Extensions/`.
