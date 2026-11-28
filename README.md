# StockFlow API

[![CI](https://github.com/Paulzzrx/stockflow-api/actions/workflows/ci.yml/badge.svg)](https://github.com/Paulzzrx/stockflow-api/actions/workflows/ci.yml)
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4)
![License: MIT](https://img.shields.io/badge/license-MIT-green)

StockFlow is an inventory and order management REST API built with ASP.NET Core 10 and Clean Architecture.
It tracks products across warehouses with an append-only stock ledger, runs sales orders through an explicit
state machine (reserve on confirm, issue on ship, release on cancel) and imports product catalogs from CSV
with a row-by-row validation report.

The domain comes from my work on data treatment and validation for inventory systems with C#/.NET and SQL Server:
the rules that matter there (stock never goes negative, every movement is traceable, bad rows are reported
instead of silently dropped) are the core of this project.

## Features

- **Authentication**: register, login, JWT access tokens, refresh tokens with rotation and reuse detection (stored hashed), logout.
- **Role-based authorization**: `Admin`, `Manager` and `Viewer` roles mapped to policies.
- **Rate limiting** on the authentication endpoints (fixed window per client IP).
- **Catalog**: categories and suppliers CRUD; products with unique SKU, money rules, reorder level and active flag.
- **Product search**: paging, text search, category and low-stock filters, sorting.
- **Optimistic concurrency** on products (version token) and stock levels.
- **Warehouses and stock levels** per product per warehouse (on hand, reserved, available).
- **Stock ledger**: receipts, issues, adjustments and transfers; append-only, with user, timestamp and reason on every entry.
- **Sales orders**: draft with lines, confirm (reserve), ship (issue), cancel (release); totals computed in the domain.
- **CSV import**: multipart upload; valid rows are imported, invalid rows are reported with line, field and message.
- **Reports**: low stock, inventory valuation per warehouse, top-selling products in a date range.
- **Auditing**: `CreatedAt`/`CreatedBy`/`UpdatedAt`/`UpdatedBy` set by an EF Core interceptor using an injectable clock.
- **Consistent errors**: RFC 7807 `ProblemDetails` for 400, 401, 403, 404, 409, 429 and 500.
- **Operations**: health check, OpenAPI document with a Scalar UI, Docker image, docker compose with SQL Server, CI.

## Tech stack

| Area | Choice |
| --- | --- |
| Runtime | .NET 10, ASP.NET Core minimal APIs |
| Persistence | EF Core 10, SQLite (default) or SQL Server, migrations per provider |
| Validation | FluentValidation |
| Security | JWT bearer (HMAC-SHA256), ASP.NET Core Identity `PasswordHasher` (PBKDF2), built-in rate limiter |
| API docs | `Microsoft.AspNetCore.OpenApi` + Scalar |
| Tests | xUnit, Shouldly, NSubstitute, `Microsoft.AspNetCore.Mvc.Testing`, coverlet |
| Delivery | GitHub Actions, Docker multi-stage build, docker compose |

Only free, permissively licensed packages are used. Mapping and use-case handling are written by hand (no MediatR or AutoMapper).

## Architecture

```mermaid
flowchart LR
    Client([HTTP client]) --> Api

    subgraph Api[StockFlow.Api]
        Endpoints[Minimal API endpoints] --> Filters[Validation filter]
        Endpoints --> Errors[ProblemDetails + exception handler]
    end

    subgraph Application[StockFlow.Application]
        Services[Use-case services] --> Ports[Repository, clock, token and user interfaces]
        Validators[FluentValidation validators]
    end

    subgraph Domain[StockFlow.Domain]
        Entities[Entities and value objects] --> Rules[Business rules and state machine]
    end

    subgraph Infrastructure[StockFlow.Infrastructure]
        Db[EF Core DbContext + interceptors] --> Repos[Repositories and report queries]
        Security[JWT + password hashing]
    end

    Api --> Application
    Application --> Domain
    Infrastructure --> Application
    Repos --> Database[(SQLite / SQL Server)]
```

- **Domain** has no dependencies. Entities protect their invariants (for example `StockLevel` throws `InsufficientStockException` before a quantity could become negative).
- **Application** contains one service per feature. Expected failures (not found, conflicts, validation) are returned as `Result<T>`, while broken invariants surface as domain exceptions.
- **Infrastructure** implements the interfaces with EF Core and ASP.NET Core security primitives.
- **Api** wires everything together and turns results and exceptions into HTTP responses.

### Sales order state machine

```mermaid
stateDiagram-v2
    [*] --> Draft: create
    Draft --> Confirmed: confirm / reserve stock
    Draft --> Cancelled: cancel
    Confirmed --> Shipped: ship / issue reserved stock
    Confirmed --> Cancelled: cancel / release reservation
    Shipped --> [*]
    Cancelled --> [*]
```

Any other transition returns `409 Conflict` with the code `order.invalid_transition`. Lines can only change while the order is a draft, and the unit price is captured on the line when it is added.

### Stock rules

- `available = on hand - reserved`; reservations and issues can only use available stock.
- Every change to a stock level is paired with a ledger movement in the same `SaveChanges` call.
- Movements are never updated or deleted: the auditing interceptor rejects such changes, and corrections are new adjustment movements.
- A database check constraint keeps quantities non-negative even if the application layer is bypassed.

## Getting started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Optional: Docker, to run the API with SQL Server

### Run locally (SQLite)

```bash
git clone https://github.com/Paulzzrx/stockflow-api.git
cd stockflow-api
dotnet run --project src/StockFlow.Api
```

In Development the API creates `stockflow.db`, applies the migrations and seeds demo data on startup.

- API: `http://localhost:5080`
- API reference (Scalar): `http://localhost:5080/scalar/v1`
- OpenAPI document: `http://localhost:5080/openapi/v1.json`
- Health check: `http://localhost:5080/health`

### Demo users (development seed only)

The development seed (`DemoSeed` section in `appsettings.Development.json`) creates three accounts that share a **public demo password** `Demo@12345`. These are not real credentials and the seed is disabled outside Development.

| Email | Role | Can do |
| --- | --- | --- |
| `admin@stockflow.local` | Admin | Everything, including warehouses and user roles |
| `manager@stockflow.local` | Manager | Manage catalog, stock, orders and imports |
| `viewer@stockflow.local` | Viewer | Read-only access |

Self-registered accounts always start as `Viewer`; an Admin can promote them.

### JWT signing key

The signing key is never stored in `appsettings*.json`. In Development, if no key is configured, an ephemeral random key is generated at startup and a warning is logged (tokens stop working after a restart). To keep a stable key, use user-secrets:

```bash
dotnet user-secrets --project src/StockFlow.Api set "Jwt:SigningKey" "$(openssl rand -base64 48)"
```

In any other environment the application refuses to start without a key of at least 32 characters, provided for example with the `Jwt__SigningKey` environment variable.

### Run with Docker and SQL Server

```bash
cp .env.example .env   # then replace the placeholders with your own values
docker compose up --build
```

The API listens on `http://localhost:8080` and applies the SQL Server migrations on startup. To use SQL Server without Docker, set `Database:Provider` to `SqlServer` and provide `ConnectionStrings:SqlServer`.

## API endpoints

All endpoints are under `/api/v1` and, except for authentication, require a bearer token.

| Method | Route | Policy | Description |
| --- | --- | --- | --- |
| POST | `/auth/register` | Anonymous, rate limited | Create a Viewer account |
| POST | `/auth/login` | Anonymous, rate limited | Get access and refresh tokens |
| POST | `/auth/refresh` | Anonymous, rate limited | Rotate the refresh token |
| POST | `/auth/logout` | Anonymous | Revoke a refresh token |
| GET | `/auth/me` | Authenticated | Current user |
| GET | `/users` | Admin | List users |
| GET | `/users/{id}` | Admin | Get a user |
| PUT | `/users/{id}/role` | Admin | Change a user's role |
| GET, POST | `/categories` | Read / Manager | List or create categories |
| GET, PUT, DELETE | `/categories/{id}` | Read / Manager | Get, update or delete a category |
| GET, POST | `/suppliers` | Read / Manager | List or create suppliers |
| GET, PUT, DELETE | `/suppliers/{id}` | Read / Manager | Get, update or delete a supplier |
| GET, POST | `/warehouses` | Read / Admin | List or create warehouses |
| GET, PUT | `/warehouses/{id}` | Read / Admin | Get or update a warehouse |
| GET | `/products` | Read | Search (`search`, `categoryId`, `lowStock`, `isActive`, `sortBy`, `descending`, `page`, `pageSize`) |
| POST | `/products` | Manager | Create a product |
| GET, PUT | `/products/{id}` | Read / Manager | Get or update a product (update requires `version`) |
| GET | `/products/{id}/stock` | Read | Stock per warehouse |
| POST | `/products/import` | Manager | CSV import with row-level report |
| GET | `/stock/movements` | Read | Ledger (`productId`, `warehouseId`, `type`, paging) |
| POST | `/stock/receipts` | Manager | Receive stock |
| POST | `/stock/issues` | Manager | Issue stock |
| POST | `/stock/adjustments` | Manager | Adjust stock (signed quantity change) |
| POST | `/stock/transfers` | Manager | Transfer between warehouses |
| GET, POST | `/orders` | Read / Manager | List (`status`, paging) or create a draft order |
| GET | `/orders/{id}` | Read | Get an order |
| POST | `/orders/{id}/confirm` | Manager | Confirm and reserve stock |
| POST | `/orders/{id}/ship` | Manager | Ship and issue stock |
| POST | `/orders/{id}/cancel` | Manager | Cancel and release stock |
| GET | `/reports/low-stock` | Read | Products at or below reorder level |
| GET | `/reports/inventory-valuation` | Read | Stock value per warehouse |
| GET | `/reports/top-selling` | Read | Best sellers (`from`, `to`, `top`) |

"Read" means any authenticated role; "Manager" means Manager or Admin.

## Example requests

```bash
# Log in and keep the access token
TOKEN=$(curl -s -X POST http://localhost:5080/api/v1/auth/login \
  -H "Content-Type: application/json" \
  -d '{"email":"manager@stockflow.local","password":"Demo@12345"}' | jq -r .accessToken)

# Search products, most expensive first
curl -s "http://localhost:5080/api/v1/products?sortBy=UnitPrice&descending=true&pageSize=5" \
  -H "Authorization: Bearer $TOKEN"

# Receive stock
curl -s -X POST http://localhost:5080/api/v1/stock/receipts \
  -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
  -d '{"productId":"<product-id>","warehouseId":"<warehouse-id>","quantity":10,"reason":"Purchase order delivery","reference":"PO-1001"}'

# Create, confirm and ship an order
ORDER_ID=$(curl -s -X POST http://localhost:5080/api/v1/orders \
  -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
  -d '{"customerName":"ACME Ltda","warehouseId":"<warehouse-id>","lines":[{"productId":"<product-id>","quantity":2}]}' | jq -r .id)
curl -s -X POST http://localhost:5080/api/v1/orders/$ORDER_ID/confirm -H "Authorization: Bearer $TOKEN"
curl -s -X POST http://localhost:5080/api/v1/orders/$ORDER_ID/ship -H "Authorization: Bearer $TOKEN"

# Import products from the sample CSV
curl -s -X POST http://localhost:5080/api/v1/products/import \
  -H "Authorization: Bearer $TOKEN" -F "file=@samples/products-import.csv"
```

A failed request returns a problem document, for example when stock is insufficient:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Business rule violation",
  "status": 409,
  "detail": "Insufficient stock for product '...' in warehouse '...': requested 3, available 2.",
  "code": "stock.insufficient",
  "traceId": "00-..."
}
```

`src/StockFlow.Api/StockFlow.Api.http` contains a ready-made request collection for VS Code REST Client, Visual Studio and Rider.

### CSV import format

```csv
sku,name,description,category,supplier,unit_price,reorder_level
ELEC-HS-010,USB-C Headset,"Noise cancelling, foldable",Electronics,TechSource Distribution,259.90,8
```

Category and supplier are matched by name (case-insensitive) and must exist. Prices use a dot as the decimal separator. [`samples/products-import.csv`](samples/products-import.csv) mixes valid and invalid rows to show the report:

```json
{
  "totalRows": 7,
  "importedCount": 4,
  "failedCount": 3,
  "errors": [
    { "line": 6, "field": "sku", "message": "SKU must be 3 to 32 characters long and contain only letters, digits or hyphens." },
    { "line": 7, "field": "supplier", "message": "Supplier 'Unknown Supplier' does not exist." },
    { "line": 8, "field": "unit_price", "message": "Unit price must be zero or positive with at most two decimal places." }
  ]
}
```

## Running the tests

```bash
dotnet test
```

- **Unit tests** (`tests/StockFlow.UnitTests`): domain rules (money, SKU, stock levels, ledger, order state machine and totals), validators, CSV parsing, and application services with NSubstitute fakes.
- **Integration tests** (`tests/StockFlow.IntegrationTests`): the real API hosted with `WebApplicationFactory` over a private in-memory SQLite database, exercised through HTTP including authentication, role checks, the full order lifecycle, concurrency conflicts, CSV import and rate limiting.

Coverage is collected in CI with `dotnet test --collect:"XPlat Code Coverage"`.

## Design decisions and trade-offs

- **Minimal APIs over controllers**: each feature maps its routes in one small file; validation is an endpoint filter, so handlers stay one line.
- **Result type for expected failures, exceptions for invariants**: "not found" or "duplicate SKU" are normal outcomes and are returned as values; a broken domain rule (negative stock, invalid transition) is an exception mapped to `409`.
- **Repositories behind interfaces**: application services stay free of EF Core and are unit tested with fakes. Report aggregation runs in the application layer on simple projections, which keeps the money arithmetic exact and provider independent; at a much larger scale these would become SQL aggregates or views.
- **Money stored as integer cents**: exact on every provider and sortable in SQLite, which has no decimal type. The `Money` value object rejects negative amounts and more than two decimal places. A single implicit currency keeps the scope focused.
- **Optimistic concurrency with a GUID version token**: works the same on SQLite and SQL Server (unlike `rowversion`). Clients send the version they read; stale updates get `409`.
- **Append-only ledger + current balances**: balances make reads cheap; the ledger keeps the history. Both are written in one unit of work.
- **Refresh token rotation with reuse detection**: tokens are random 512-bit values stored as SHA-256 hashes; presenting an already rotated token revokes all sessions of that user.
- **Separate migrations per provider**: thin `SqliteStockFlowDbContext` and `SqlServerStockFlowDbContext` subclasses own their migration histories, so both databases get correct native DDL.
- **Products are deactivated, not deleted**: the ledger and orders reference them.

## Project structure

```text
stockflow-api/
├── .github/workflows/ci.yml        # Build, test with coverage, Docker image
├── samples/products-import.csv     # CSV import example with valid and invalid rows
├── src/
│   ├── StockFlow.Domain/           # Entities, value objects, rules, state machine
│   ├── StockFlow.Application/      # Services, DTOs, validators, interfaces, Result types
│   ├── StockFlow.Infrastructure/   # EF Core, migrations, repositories, JWT, hashing, seeding
│   └── StockFlow.Api/              # Endpoints, auth policies, ProblemDetails, rate limiting, OpenAPI
├── tests/
│   ├── StockFlow.UnitTests/
│   └── StockFlow.IntegrationTests/
├── Directory.Build.props           # Shared compiler settings (warnings as errors)
├── Directory.Packages.props        # Central package versions
├── Dockerfile
├── docker-compose.yml
└── StockFlow.sln
```

## Roadmap

- Purchase orders that create receipts when goods arrive.
- `ETag` / `If-Match` headers as an alternative to the version field.
- Outbox-based domain events (for example a low-stock notification).
- OpenTelemetry tracing and metrics.

## License

[MIT](LICENSE) © 2026 Paulo Santos
