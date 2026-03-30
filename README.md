# CommerceHub Microservice

A focused Commerce Hub microservice built with .NET 8, MongoDB, and RabbitMQ. It manages an order checkout flow with atomic inventory management, event-driven messaging, and containerized deployment.

## Tech Stack

| Layer | Technology |
|-------|-----------|
| Runtime | .NET 8 / ASP.NET Core Web API |
| Database | MongoDB 7.0 |
| Messaging | RabbitMQ 3.12 |
| Testing | NUnit 4 + Moq + FluentAssertions |
| Containerization | Docker + Docker Compose |

## Architecture

```
CommerceHub.API/
├── Controllers/        # HTTP endpoints
├── Services/           # Business logic
├── Repositories/       # MongoDB data access
├── Models/             # Domain entities (BSON-mapped)
├── DTOs/               # Request/response contracts
├── Events/             # RabbitMQ event contracts
├── Messaging/          # RabbitMQ publisher infrastructure
└── Configuration/      # Strongly-typed settings classes

CommerceHub.Tests/
└── Services/           # Unit tests for OrderService and ProductService
```

## Quick Start (Docker)

The entire environment runs with a single command. No manual installation of .NET, MongoDB, or RabbitMQ is required.

**Prerequisites:**

- Docker Desktop installed and running
- .NET 8 SDK (optional — only needed for `dotnet test` or `dotnet run` locally)

```bash
git clone <repo-url>
cd CommerceHub
docker-compose up --build
```

Open `CommerceHub.slnx` in Visual Studio or run `dotnet test` from repo root.

This will:
1. Build the .NET API image
2. Start MongoDB with a healthcheck
3. Start RabbitMQ with a healthcheck
4. Seed MongoDB with 3 sample products
5. Start the API once all dependencies are healthy

### Endpoints After Startup

| Service | URL |
|---------|-----|
| API (Swagger UI) | http://localhost:5000/swagger |
| RabbitMQ Management | http://localhost:15672 (guest / guest) |
| MongoDB | localhost:27017 |

### Stop Everything

```bash
docker-compose down -v
```

## API Endpoints

### POST /api/Orders/checkout

Creates a new order. Verifies stock levels, atomically decrements inventory, creates the order, and publishes an `OrderCreated` event to RabbitMQ.

```bash
curl -X POST http://localhost:5000/api/Orders/checkout \
  -H "Content-Type: application/json" \
  -d '{
    "items": [
      { "productId": "<id-from-seed>", "quantity": 2 }
    ]
  }'
```

**Response:** `201 Created` with order details, total price, and status `Confirmed`.

### GET /api/Orders/{id}

Retrieves a specific order by ID.

```bash
curl http://localhost:5000/api/Orders/{id}
```

**Response:** `200 OK` with order details, or `404 Not Found`.

### PUT /api/Orders/{id}

Replaces an existing order's details. Blocked if the order status is `Shipped`.

```bash
curl -X PUT http://localhost:5000/api/Orders/{id} \
  -H "Content-Type: application/json" \
  -d '{
    "status": "Shipped",
    "items": [
      { "productId": "<id>", "quantity": 1 }
    ]
  }'
```

**Response:** `200 OK` with updated order, or `400 Bad Request` if the order is already shipped.

### PATCH /api/Products/{id}/stock

Adjusts product inventory. Atomic operation that prevents negative stock levels.

```bash
curl -X PATCH http://localhost:5000/api/Products/{id}/stock \
  -H "Content-Type: application/json" \
  -d '{ "adjustment": 25 }'
```

**Response:** `200 OK` on success, or `400 Bad Request` if the adjustment would result in negative stock.

## Running Tests

### With Docker (no local .NET required)

```bash
docker run --rm -v "$(pwd):/src" -w /src mcr.microsoft.com/dotnet/sdk:8.0 \
  dotnet test --verbosity normal
```

### With Local .NET SDK

```bash
dotnet test --verbosity normal
```

### Test Coverage

18 unit tests covering:

| Area | Tests |
|------|-------|
| DTO validation | `CheckoutItemDto` rejects quantity `0` and negative values; `CheckoutRequest` rejects empty `items` (same rules `[ApiController]` enforces → `400 Bad Request`) |
| Checkout success | Valid order creation, stock decrement, price calculation |
| Checkout failures | Product not found, insufficient stock, decrement race condition |
| Event emission | `OrderCreated` event published exactly once on success |
| Order retrieval | Valid ID returns order, invalid format rejected, missing order returns 404 |
| Order update | Shipped orders blocked, missing orders return 404 |
| Stock adjustment | Valid adjustment succeeds, negative stock prevented, invalid ID rejected |

## Local Development (without Docker)

**Prerequisites:** .NET 8 SDK, MongoDB, RabbitMQ running locally.

```bash
cd CommerceHub.API
dotnet run
```

The API reads connection settings from `appsettings.json` (defaults to `localhost` for both MongoDB and RabbitMQ).

## Design Decisions

- **Atomic stock operations:** `FindOneAndUpdateAsync` with compound filters (`Id` match + `StockQuantity >= requested`) ensures no race conditions during concurrent checkouts.
- **Event-driven architecture:** `OrderCreated` events are published to RabbitMQ after successful order creation, enabling downstream consumers without coupling.
- **Duplicate consolidation:** Checkout requests with the same `productId` listed multiple times are consolidated before processing.
- **Separation of concerns:** Controllers handle HTTP semantics, services handle business rules, repositories handle data access. No layer skips another.
- **Healthcheck-based orchestration:** Docker Compose uses healthchecks on MongoDB and RabbitMQ to ensure the API only starts when dependencies are ready.

## Environment Variables

When running via Docker, all settings are overridden through environment variables using the `__` (double underscore) notation:

| Variable | Default |
|----------|---------|
| `MongoDbSettings__ConnectionString` | `mongodb://mongodb:27017` |
| `MongoDbSettings__DatabaseName` | `commercehub` |
| `RabbitMqSettings__HostName` | `rabbitmq` |
| `RabbitMqSettings__UserName` | `guest` |
| `RabbitMqSettings__Password` | `guest` |
| `RabbitMqSettings__ExchangeName` | `commerce.hub.exchange` |
| `RabbitMqSettings__QueueName` | `order.created.queue` |
| `RabbitMqSettings__RoutingKey` | `order.created` |
