# FakeStore Gateway API

C# Web API that acts as an intermediate gateway between internal state and the Fake Store vendor API.

## Tech stack

- .NET 9 Web API
- EF Core + PostgreSQL
- Background worker for async processing
- xUnit tests (unit + integration)
- Swagger UI

## Project structure

- `FakeStoreGateway.Api/Controllers`
  - `ProductsController.cs`
  - `AccountsController.cs`
  - `OrdersController.cs`
  - `OperationsController.cs`
- `FakeStoreGateway.Api/Services`
  - Product services
  - `Accounts/*`
  - `Orders/*`
- `FakeStoreGateway.Api/Infrastructure`
  - `Persistence/*` (`ApplicationDbContext`, migrations)
  - `Repositories/*`
  - `Vendor/*` (Fake Store HTTP clients)
- `FakeStoreGateway.Api/AsyncProcessing`
  - background queue, store, worker
- `FakeStoreGateway.Tests`
  - unit and integration tests

## Implemented requirements

### Task 1 - Products

- Fetches products from vendor and stores in local DB
- `rating` is excluded from schema and persistence
- Endpoints to read local products
- Vendor failure handling (timeouts, non-success status, invalid payload)

### Task 2 - Accounts

- Local account maps to vendor user
- Create/update/delete sync with vendor
- `GET /api/accounts/{id}` reads from local DB
- Email update blocked by business rule
- Ignores vendor fields: geolocation, username, password

### Task 3 - Orders

- One account has many orders
- One order has many products
- Endpoints: create/get/update/delete/execute
- Business rules:
  - no double submit
  - no new vendor order for same account+product when pending exists
  - update/delete only before submit
  - discount: if women's clothing quantity >= 5, apply 10% discount to jewelry items

### Task 4 - Async API

- Mutating actions are submitted as background operations
- API returns `202 Accepted` with `operationId`
- Worker executes operations with retries
- Operation status tracked via API

## Database

- PostgreSQL schema managed by EF Core migrations:
  - `FakeStoreGateway.Api/Infrastructure/Persistence/Migrations`
- ERD / schema notes:
  - `docs/schema.md`
- Docker services in `docker-compose.yml`:
  - `db` (PostgreSQL 16 at `localhost:5432`)
  - `adminer` (DB UI at `http://localhost:8080`)

## Run locally

1. Start database:

```bash
docker compose up -d
```

2. Run API:

```bash
ConnectionStrings__DefaultConnection="Host=localhost;Port=5432;Database=fakestore;Username=fakestore;Password=fakestore" \
dotnet run --no-launch-profile --project FakeStoreGateway.Api
```

3. Open Swagger:

```text
http://localhost:5000/swagger/index.html
```

## Async usage flow

Example for products sync:

1. `POST /api/products/sync`
2. Read `operationId` from response
3. Poll `GET /api/operations/{operationId}` until `status = Succeeded`
4. Call `GET /api/products`

The same async pattern applies to account/order mutations.

## Main endpoints

- Products:
  - `GET /api/products`
  - `GET /api/products/{id}`
  - `POST /api/products/sync`
- Accounts:
  - `POST /api/accounts`
  - `GET /api/accounts/{id}`
  - `PUT /api/accounts/{id}`
  - `DELETE /api/accounts/{id}`
- Orders:
  - `POST /api/orders`
  - `GET /api/orders/{id}`
  - `PUT /api/orders/{id}`
  - `DELETE /api/orders/{id}?accountId={accountId}&idempotencyKey={key}`
  - `POST /api/orders/{id}/execute`
- Operations:
  - `GET /api/operations/{id}`

## Tests

Run all tests:

```bash
dotnet test FakeStoreGateway.sln
```

## Notes

- Runtime uses PostgreSQL connection string (`Host=...`).
- Integration tests use SQLite (`Data Source=...`) through `TestApplicationFactory`.
