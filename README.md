# OrderIntakeService

A small ASP.NET Core Web API for order intake. Built as a portfolio assignment for my S4.1 course. The focus is on clean backend architecture, raw SQL (no ORM), business rule enforcement and proper transaction handling.

## What it does

The API lets you create orders for customers, add and remove order lines, view order details with totals, and confirm or cancel orders. Orders follow a strict lifecycle: Draft → Confirmed or Draft → Cancelled. Only Draft orders can be modified.

### Endpoints

| Method | Route | What it does |
|--------|-------|-------------|
| `POST` | `/api/orders` | Create a new Draft order for a customer |
| `POST` | `/api/orders/{id}/lines` | Add a product line to a Draft order |
| `DELETE` | `/api/orders/{orderId}/lines/{lineId}` | Remove a line from a Draft order |
| `GET` | `/api/orders/{id}` | Get order with lines, status and total |
| `PUT` | `/api/orders/{id}/confirm` | Confirm a Draft order (must have lines) |
| `PUT` | `/api/orders/{id}/cancel` | Cancel a Draft order |
| `GET` | `/api/customers` | List all customers |
| `GET` | `/api/customers/{id}` | Get a single customer |
| `GET` | `/api/products` | List all products |
| `GET` | `/api/products/{id}` | Get a single product |
| `PUT` | `/api/products/{id}/price` | Update a product's price (ekstraopgave) |

**Example, create order:**

```json
POST /api/orders
{ "customerId": 1 }
```

**Example, add order line:**

```json
POST /api/orders/1/lines
{ "productId": 1, "quantity": 2 }
```

**Example, update product price:**

```json
PUT /api/products/1/price
{ "price": 349.00 }
```

## Project structure

```
OrderIntakeService/
├── Controllers/       → Thin HTTP layer, just maps requests to services
├── Services/          → Business rules and use case logic (UC-01 through UC-06)
├── Data/              → Repositories with parameterized SQL (ADO.NET)
├── Interfaces/        → Contracts for DI
├── Models/            → Domain objects and DTOs
└── Database/          → SQL schema + seed data

OrderIntakeService.Tests/
├── OrderModelTests.cs      → Domain model business rule tests
└── OrderServiceTests.cs    → Service layer use case tests
```

The project follows a layered setup. Controllers don't touch any business logic, services handle the rules, and repositories deal with the database. Everything is wired up through dependency injection with interfaces so it's easy to swap things out for testing.

## Order status rules

Orders follow a simple state machine:

- **Draft** → can be modified (add/remove lines), confirmed or cancelled
- **Confirmed** → locked, no further changes allowed
- **Cancelled** → locked, cannot be reopened

A Draft order can only be confirmed if it has at least one order line.

## Historical price snapshot

When an order line is added, the product's current price is copied onto the order line as `UnitPrice`. If the product price changes later, existing order lines keep their original price. This ensures old orders always reflect the price at the time of ordering.

You can test this yourself: add an order line, then update the product price via `PUT /api/products/{id}/price`, and check that the order line still shows the old price.

## Transaction handling

Adding an order line is the most critical operation. It reads the order status, looks up the product price, and inserts the line. All of this runs inside a single database transaction with `IsolationLevel.RepeatableRead` and `UPDLOCK, HOLDLOCK` on the order row, so either everything goes through or nothing does. This prevents race conditions like two requests modifying the same order at the same time.

## Getting started

**You'll need:**
- .NET 8 SDK
- SQL Server (LocalDB works fine)

### Database

Run the schema and seed script in SSMS or via sqlcmd:

```bash
sqlcmd -S "(LocalDB)\MSSQLLocalDB" -i OrderIntakeService/Database/order-intake-service-schema-seed.sql
```

Or just open `Database/order-intake-service-schema-seed.sql` in SSMS and run it there. It creates the tables and inserts some test data.

### Configuration

Copy the example settings and update the connection string:

```bash
cp OrderIntakeService/appsettings.Example.json OrderIntakeService/appsettings.json
```

In `appsettings.json`, set your connection string:

```json
"ConnectionStrings": {
  "OrderDb": "Data Source=(LocalDB)\\MSSQLLocalDB;AttachDbFilename=C:\\path\\to\\OrderIntakeService.mdf;Integrated Security=True;Connect Timeout=30;Encrypt=True"
}
```

### Run it

```bash
dotnet run --project OrderIntakeService
```

The API docs (Scalar) will be at `http://localhost:5131/scalar/v1` (or `https://localhost:7024` if using the https profile).

## Seed data

### Customers

| ID | Name | Email | Phone |
|----|------|-------|-------|
| 1 | Anna Jensen | anna.jensen@example.com | 40 11 22 33 |
| 2 | Bo Nielsen | bo.nielsen@example.com | 40 22 33 44 |
| 3 | Clara Hansen | clara.hansen@example.com | 40 33 44 55 |

### Products

| ID | Name | Price |
|----|------|-------|
| 1 | Laptop Stand | 299.00 |
| 2 | USB-C Dock | 899.00 |
| 3 | Mechanical Keyboard | 749.00 |
| 4 | Wireless Mouse | 349.00 |
| 5 | 27" Monitor | 1899.00 |

### Seeded orders

| Order | Customer | Status | Lines | Good for testing |
|-------|----------|--------|-------|-----------------|
| 1 | Anna Jensen | Draft | 2x Laptop Stand, 1x USB-C Dock | Modifying and confirming |
| 2 | Bo Nielsen | Confirmed | 1x Mechanical Keyboard @ 749.00 | Rejected modifications, historic price |
| 3 | Clara Hansen | Draft | (empty) | Rejected confirm on empty order |

## Tests

```bash
dotnet test OrderIntakeService.Tests
```

Unit tests use NSubstitute to mock repositories so no database is needed. They cover domain model rules (status transitions, totals, subtotals) and service layer logic (all six use cases including transaction failure handling).

> **Note:** Full transaction rollback verification would require integration tests against a real database. The current unit tests verify that no partial side-effects occur at the service level when the atomic transaction fails.

### Manual test scenarios

| ID | Scenario | Input | Expected | DB effect |
|----|----------|-------|----------|-----------|
| TC-01 | Create order | Valid customer | 201, new Draft order | Order row inserted |
| TC-02 | Create order | Unknown customer | 404 | Nothing changes |
| TC-03 | Add order line | Draft order, valid product, qty 2 | 201, line created | OrderLine inserted with snapshotted price |
| TC-04 | Add order line | Quantity = 0 | 400 | Nothing changes |
| TC-05 | Add order line | Unknown product | 404 | Nothing changes |
| TC-06 | Remove order line | Existing line on Draft order | 204, line removed | OrderLine deleted |
| TC-07 | Confirm order | Draft with lines | 204, status → Confirmed | Status updated to 1 |
| TC-08 | Confirm order | Empty Draft order | 400 | Nothing changes |
| TC-09 | Modify order | Confirmed order | 400 | Nothing changes |
| TC-10 | Historic price | Line created at 749.00, product price changed | Line keeps 749.00 | OrderLine.UnitPrice unchanged |
| TC-11 | View order | Existing order ID | 200, order with lines and total | Nothing changes |
| TC-12 | Cancel order | Draft order | 204, status → Cancelled | Status updated to 2 |
| TC-13 | Cancel order | Confirmed order | 400 | Nothing changes |
| TC-14 | Add order line | Negative quantity (-1) | 400 | Nothing changes |
| TC-15 | Transaction rollback | Simulated DB error during add line | 500 | Full rollback, no changes |

---

## Known limitations

Since this is a school project there are some things I didn't implement but would consider for a real system:

- There's no authentication, so all endpoints are open. You'd obviously want JWT or something similar in production.
- No rate limiting on any of the endpoints.
- The API gives pretty specific error messages like "order not found" which is nice for debugging but in production you'd probably want to be more vague.
- There's a very narrow race condition where confirming an order and removing its last line at the exact same time could result in a confirmed order with no lines. Fixing it would require locking the order row and re-counting lines inside a transaction, overkill for this assignment.
- No pagination on list endpoints. Fine for small datasets but would need cursor/offset paging in production.

---

## AI disclosure

I used AI tools (Claude) to help with parts of the code and documentation.
