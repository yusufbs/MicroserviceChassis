# Microservices Architecture & Data Flow Diagram

This document illustrates the architecture of each microservice, the shared contracts, the RabbitMQ messaging topology, and the end-to-end data flow across synchronous and asynchronous boundaries.

---

## 1. High-Level System Architecture & Event Topology

```mermaid
flowchart TD
    subgraph Clients["Clients & Upstream Callers"]
        BrowserClient["Web Browser / Client App"]
        PostmanClient["API Consumer / CLI"]
    end

    subgraph EdgeAPIs["Synchronous HTTP Services"]
        OrdersApi["Sample.Orders.Api<br/>(Port: 5000)<br/>• Generates X-Correlation-ID<br/>• POST /api/v1/orders<br/>• GET /api/v1/orders/{id}"]
        CatalogApi["Catalog.Api<br/>(Port: 5001)<br/>• Product Catalog Service<br/>• GET /api/v1/catalog/items"]
    end

    subgraph External["External Downstream Services"]
        PaymentGateway["Payment Gateway<br/>(HTTPS Downstream)<br/>• AuthorizePaymentAsync()<br/>• Guarded by Polly v8 Resilience"]
    end

    subgraph Broker["RabbitMQ Message Broker (amqp://localhost:5672)"]
        subgraph Exchanges["Topic Exchanges (URN Based)"]
            ExSubmitted["Exchange:<br/>Sample.Orders.Contracts:OrderSubmittedEvent"]
            ExProcessed["Exchange:<br/>Sample.Orders.Contracts:OrderProcessedEvent"]
        end

        subgraph Queues["Durable Service Queues"]
            QNotifications["Queue:<br/>order-submitted<br/>(Notifications Worker)"]
            QProcessor["Queue:<br/>order-processor-order-submitted<br/>(Order Processor Worker)"]
            QBilling["Queue:<br/>order-processed-billing<br/>(Billing Worker)"]
        end
    end

    subgraph BackgroundWorkers["Event-Driven Worker Microservices"]
        NotificationsWorker["Sample.Notifications.Worker<br/>• OrderSubmittedConsumer<br/>• Dispatches Customer Email/SMS Alert"]
        OrderProcessorWorker["Sample.OrderProcessor.Worker<br/>• OrderProcessingConsumer<br/>• Fraud Check & Inventory Reservation<br/>• Assigns Tracking Number<br/>• Publishes OrderProcessedEvent"]
        BillingWorker["Billing.Worker<br/>• OrderProcessedBillingConsumer<br/>• Invoicing & Ledger Settlement"]
    end

    subgraph Foundation["Shared Foundation Libraries"]
        Chassis["Microservice.Platform.Hosting<br/>• OpenTelemetry & Serilog<br/>• Polly v8 Resilience Pipeline<br/>• RFC 7807 ProblemDetails<br/>• ASP.NET Core Health Checks<br/>• OpenAPI & Scalar UI"]
        Contracts["Sample.Orders.Contracts<br/>• OrderSubmittedEvent<br/>• OrderProcessedEvent<br/>• PaymentCompletedEvent"]
    end

    %% Client Interactions
    BrowserClient -->|"HTTP GET /api/v1/catalog"| CatalogApi
    PostmanClient -->|"HTTP POST /api/v1/orders<br/>[X-Correlation-ID: test-corr-101]"| OrdersApi

    %% Orders API Flow
    OrdersApi -->|"Resilient HTTP Call<br/>[Polly Retry + Timeout]"| PaymentGateway
    OrdersApi -->|"MassTransit Publish<br/>[OrderSubmittedEvent]"| ExSubmitted
    OrdersApi -.->|"HTTP 201 Created<br/>{ orderId, status: Accepted }"| PostmanClient

    %% RabbitMQ Bindings & Routing
    ExSubmitted -->|"Binding: Fanout/Direct"| QNotifications
    ExSubmitted -->|"Binding: Fanout/Direct"| QProcessor
    ExProcessed -->|"Binding: Direct"| QBilling

    %% Worker Consumptions
    QNotifications -->|"AMQP Deliver"| NotificationsWorker
    QProcessor -->|"AMQP Deliver"| OrderProcessorWorker
    OrderProcessorWorker -->|"MassTransit Publish<br/>[OrderProcessedEvent]"| ExProcessed
    QBilling -->|"AMQP Deliver"| BillingWorker

    %% Library References
    OrdersApi -.->|"references"| Chassis
    OrdersApi -.->|"references"| Contracts
    CatalogApi -.->|"references"| Chassis
    NotificationsWorker -.->|"references"| Chassis
    NotificationsWorker -.->|"references"| Contracts
    OrderProcessorWorker -.->|"references"| Chassis
    OrderProcessorWorker -.->|"references"| Contracts
    BillingWorker -.->|"references"| Chassis
    BillingWorker -.->|"references"| Contracts
```

---

## 2. End-to-End Sequence & Data Flow

```mermaid
sequenceDiagram
    autonumber
    actor Client as Client / API Consumer
    participant Orders as Sample.Orders.Api
    participant Polly as Polly v8 Resilience
    participant Gateway as Payment Gateway
    participant RabbitMQ as RabbitMQ Broker
    participant Notifications as Notifications.Worker
    participant Processor as OrderProcessor.Worker
    participant Billing as Billing.Worker

    Note over Client, Orders: 1. Inbound Request & Correlation Identification
    Client->>Orders: POST /api/v1/orders (Body: CustomerId, Amount, Items)<br/>Header: [X-Correlation-ID: test-corr-101]
    activate Orders
    Note over Orders: CorrelationIdMiddleware assigns or retains 'test-corr-101'<br/>Serilog LogContext & OpenTelemetry Activity enriched

    Note over Orders, Gateway: 2. Outbound Resilient Downstream Call
    Orders->>Polly: AuthorizePaymentAsync(orderId, amount)
    activate Polly
    Polly->>Gateway: HTTPS POST /authorize [X-Correlation-ID propagated]
    Gateway-->>Polly: 200 OK (Authorized: true)
    Polly-->>Orders: Payment Authorized
    deactivate Polly

    Note over Orders, RabbitMQ: 3. Event Publication (Decoupled Fan-Out)
    Orders->>RabbitMQ: Publish(OrderSubmittedEvent)<br/>Headers: [CorrelationId: test-corr-101, MessageType: OrderSubmittedEvent]
    Orders-->>Client: 201 Created (OrderId: 8f2b..., Status: "Accepted")<br/>Header: [X-Correlation-ID: test-corr-101]
    deactivate Orders

    Note over RabbitMQ, Notifications: 4. Concurrent Consumer Delivery
    par Parallel Delivery via RabbitMQ
        RabbitMQ->>Notifications: Deliver OrderSubmittedEvent
        activate Notifications
        Note over Notifications: NotificationWorker logs alert for customer
        Notifications->>Notifications: Send confirmation email/SMS
        Notifications-->>RabbitMQ: BasicAck
        deactivate Notifications
    and
        RabbitMQ->>Processor: Deliver OrderSubmittedEvent
        activate Processor
        Note over Processor: OrderProcessor starts Step 1: Fraud score check
        Processor->>Processor: Step 2: Reserve warehouse stock & assign TrackingNumber: TRK-...
        
        Note over Processor, RabbitMQ: 5. Chained Downstream Event
        Processor->>RabbitMQ: Publish(OrderProcessedEvent)<br/>Payload: [OrderId, TrackingNumber, TotalCharged]
        Processor-->>RabbitMQ: BasicAck
        deactivate Processor
    end

    Note over RabbitMQ, Billing: 6. Downstream Billing & Invoicing
    RabbitMQ->>Billing: Deliver OrderProcessedEvent
    activate Billing
    Note over Billing: BillingWorker generates Invoice #INV-...
    Billing->>Billing: Finalize ledger transaction
    Billing-->>RabbitMQ: BasicAck
    deactivate Billing
```

---

## 3. Microservice Responsibilities & Communication Matrix

| Service | Type | Communication Protocol | Inbound Data / Triggers | Outbound Data / Destinations | Key Resiliency & Observability |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **`Sample.Orders.Api`** | REST API | HTTP (Inbound), HTTPS & AMQP (Outbound) | `POST /api/v1/orders`<br/>`GET /api/v1/orders/{id}` | • `OrderSubmittedEvent` → RabbitMQ<br/>• HTTPS calls → `PaymentGateway` | RFC 7807 ProblemDetails, Polly v8 retries/circuit breaker, W3C TraceContext |
| **`Catalog.Api`** | REST API | HTTP | `GET /api/v1/catalog/items`<br/>`GET /api/v1/catalog/items/{id}` | HTTP JSON Catalog Models | OpenAPI 3.1 & Interactive Scalar UI (`/scalar/v1`), Liveness & Readiness health checks |
| **`Sample.Notifications.Worker`** | Background Worker | AMQP (RabbitMQ) | `OrderSubmittedEvent` from `order-submitted` queue | Notification logs (Simulated Email/SMS) | MassTransit retry policy, Serilog correlation enricher |
| **`Sample.OrderProcessor.Worker`** | Background Worker | AMQP (RabbitMQ) | `OrderSubmittedEvent` from `order-processor-order-submitted` queue | `OrderProcessedEvent` → RabbitMQ | Automatic dead-lettering, Outbox pattern support, Distributed trace continuation |
| **`Billing.Worker`** | Background Worker | AMQP (RabbitMQ) | `OrderProcessedEvent` from `order-processed-billing` queue | Ledger invoice record creation | Idempotent consumer handling, Structured JSON console logging |
