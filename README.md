# LegacyOrderService Refactoring

A systematic refactoring of a legacy .NET 8 console application.

---

## Overview

This project transforms a brittle legacy codebase into a production-ready, testable, and maintainable application. The refactoring is organized into **7 focused PRs**, each addressing a specific concern while maintaining a working application at every step.

### Before & After

| Aspect               | Before                              | After                                     |
| -------------------- | ----------------------------------- | ----------------------------------------- |
| **Compilation**      | ❌ Doesn't compile                  | ✅ Builds successfully                    |
| **Security**         | ❌ SQL injection vulnerable         | ✅ Parameterized queries                  |
| **Money Handling**   | ❌ `double` (floating-point errors) | ✅ `decimal` in C#, `INTEGER` cents in DB |
| **Input Validation** | ❌ Crashes on bad input             | ✅ Validates with retry loops             |
| **Architecture**     | ❌ Concrete dependencies            | ✅ Interfaces + Dependency Injection      |
| **Configuration**    | ❌ Hardcoded values                 | ✅ Options pattern + `appsettings.json`   |
| **Database**         | ❌ Static file, `REAL` for money    | ✅ Auto-init, WAL mode, indexes           |
| **Async**            | ❌ Blocking `Thread.Sleep`          | ✅ `async/await` throughout               |
| **Logging**          | ❌ `Console.WriteLine` only         | ✅ Structured logging with `ILogger<T>`   |
| **Tests**            | ❌ None                             | ✅ Comprehensive tests                    |

---

## Quick Start

### Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- Git

### Run the Application

```bash
# Clone the repository
git clone https://github.com/YOUR_USERNAME/LegacyOrderService.git
cd LegacyOrderService

# Build
dotnet build

# Run
dotnet run
```

### Run Tests

```bash
dotnet test
```

---

## Project Structure

```
LegacyOrderService/
├── LegacyOrderService.sln
├── README.md
├── LegacyOrderService/
│   ├── LegacyOrderService.csproj
│   ├── Program.cs
│   ├── appsettings.json
│   ├── Configuration/
│   │   ├── DatabaseSettings.cs
│   │   └── ProductCatalogSettings.cs
│   ├── Data/
│   │   ├── IOrderRepository.cs
│   │   ├── IProductRepository.cs
│   │   ├── OrderRepository.cs
│   │   └── ProductRepository.cs
│   ├── Helpers/
│   │   └── InputValidator.cs
│   └── Models/
│       └── Order.cs
└── LegacyOrderService.Tests/
    ├── LegacyOrderService.Tests.csproj
    ├── Repositories/
    │   ├── OrderRepositoryTests.cs
    │   └── ProductRepositoryTests.cs
    └── Helpers/
        └── InputValidationTests.cs
```

---

## Branching Strategy

- **main**: Production-ready code only
- **develop**: Integration branch for features
- **feature branches**: Individual PRs branched from `develop`

---

## Pull Request Strategy

The refactoring follows a deliberate sequence where each PR builds on the previous one

| PR     | Title                          | Focus                                                        |
| ------ | ------------------------------ | ------------------------------------------------------------ |
| **#1** | Critical Bugs and Security     | Compilation, SQL injection, price bug, input validation      |
| **#2** | Reliability and Error Handling | Case-sensitivity, disposal, dead code, exceptions, UX        |
| **#3** | Domain Model and Database      | Model modernization, `decimal`, DI, INTEGER cents, auto-init |
| **#4** | Configuration                  | Options pattern, `appsettings.json`, WAL mode                |
| **#5** | Async/Await                    | Non-blocking I/O throughout                                  |
| **#6** | Structured Logging             | `ILogger<T>` with message templates                          |
| **#7** | Unit Tests                     | xUnit, FluentAssertions                                      |

---

## Architectural Decision Records (ADRs)

### ADR-1: Money Storage as INTEGER Cents

**Context:** SQLite `REAL` uses IEEE 754 floating-point, causing precision loss (`$19.99` → `$19.989999999999998`).

**Decision:** Store money as INTEGER cents in the database.

**Consequences:**

- ✅ Exact precision for all monetary values
- ✅ Matches industry best practices (Stripe, financial systems)
- ⚠️ Requires conversion logic in repository layer

### ADR-2: Database Auto-Initialization

**Context:** Shipping a static `orders.db` file is fragile and environment-dependent.

**Decision:** Auto-create schema on startup with `InitializeDatabase()` method.

**Consequences:**

- ✅ Works in any environment (dev, CI, production)
- ✅ Schema is version-controlled in code
- ✅ No binary files in repository
- ⚠️ For production, would need proper migrations (EF Core, DbUp)

### ADR-3: WAL Mode for Concurrency

**Context:** Default SQLite journal mode locks entire database during writes.

**Decision:** Enable WAL mode via connection string.

**Consequences:**

- ✅ Concurrent reads during writes
- ✅ Better write performance
- ✅ Prevents "database is locked" errors

### ADR-4: Test Real Repository with Cache=Shared

**Context:** In-memory SQLite databases are isolated per connection. Testing a "testable" copy of the repository is an anti-pattern.

**Decision:** Use `Cache=Shared` to share in-memory database across connections.

**Consequences:**

- ✅ Tests run against REAL repository code
- ✅ Changes to repository are automatically tested
- ✅ No duplicate logic to maintain
- ⚠️ Requires keep-alive connection pattern

### ADR-5: NullLogger Instead of Mocking ILogger

**Context:** `ILogger<T>` extension methods are difficult to mock with Moq.

**Decision:** Use `NullLogger<T>.Instance` from `Microsoft.Extensions.Logging.Abstractions`.

**Consequences:**

- ✅ Clean test code without complex mock setups
- ✅ No verification of log calls (intentional - logs are implementation details)
- ⚠️ Can't assert that specific logs were written

---

## Testing

### Test Coverage

| Component           | Coverage Focus                                       |
| ------------------- | ---------------------------------------------------- |
| `ProductRepository` | Price lookup, case-insensitivity, not-found handling |
| `OrderRepository`   | Save success, cents conversion, timestamps           |
| `InputValidator`    | String validation, integer parsing                   |

### Running Tests

```bash
# All tests
dotnet test

# Verbose output
dotnet test --logger "console;verbosity=detailed"

# Specific test class
dotnet test --filter "FullyQualifiedName~ProductRepositoryTests"

```

---

## Future Enhancements

These improvements are out of scope but would be logical next steps:

1. **Bulk Insert** — Add `SaveManyAsync(IEnumerable<Order>)` with explicit transaction
2. **Result Pattern** — Return `Result<T>` instead of throwing exceptions
3. **Validation Attributes** — Add `[Required]`, `[Range]` to Order model
4. **API Layer** — Expose as REST API with ASP.NET Core
5. **Docker Support** — Containerization for deployment
6. **OpenTelemetry** — Distributed tracing
7. **Health Checks** — Database connectivity verification
8. **EF Core Migration** — Replace manual SQL with proper ORM
