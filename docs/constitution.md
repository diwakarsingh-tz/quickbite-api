# QuickBite Constitution

The rules every change in this repository follows. Specs and plans reference these principles by
number. When a spec and this document disagree, fix one of them before writing code.

**Version:** 1.0.0 · **Ratified:** 2026-12-25

## Core Principles

### I. Clean Architecture

The solution is split into four layers. Dependencies point **inward only**.

| Layer | Project | Holds | May reference |
|-------|---------|-------|---------------|
| Domain | `QuickBite.Domain` | Aggregates, entities, value objects, enums, domain exceptions, business rules | nothing |
| Application | `QuickBite.Application` | One handler per use case, request/response DTOs, validators, ports (repositories and `IUnitOfWork` for commands, read services for queries), `PagedResult<T>` | Domain |
| Infrastructure | `QuickBite.Infrastructure` | EF Core `DbContext`, entity configurations, migrations, repositories, read services, the `IQueryable<T>` paging extension, seeder | Application, Domain |
| API | `QuickBite.Api` | Controllers, global exception handler, DI composition, `Program.cs` | Application, Infrastructure (composition root only) |

- The Domain project has **no NuGet dependencies** and knows nothing about EF Core, HTTP or JSON.
- Controllers stay thin. They bind the request, call one handler and shape the HTTP response.
  They contain **no business logic and no `try/catch`**.
- Use cases are plain handler classes with one public `HandleAsync` method, injected straight into
  controllers. We use **no MediatR, no AutoMapper and no dispatcher**: both libraries moved to
  commercial licences in 2025, and calling a handler directly hides nothing. The OMNIA HR Suite
  constitution (v1.0.6) made the same decision.

### II. Domain-Driven Design

- **Aggregates are consistency boundaries.** `Restaurant`, `Dish`, `Customer` and `Order` are separate
  aggregate roots. `OrderLine` is an entity owned by `Order` and is never accessed on its own.
- **Aggregates reference each other by identity** (`RestaurantId`), never by navigation property.
- **Behaviour lives on the aggregate.** State changes go through intention-revealing methods
  (`restaurant.Open()`, `dish.MarkUnavailable()`, `order.AdvanceTo(status)`, `order.Cancel()`).
  Public setters are not allowed. EF Core populates private fields and private setters.
- **Invariants are guarded in the domain.** Every aggregate refuses to enter an invalid state, even if
  a caller skips validation.
- **Ubiquitous language.** Code, specs and API use the same terms (see each spec's Glossary).

### III. One source of truth for every rule

Each limit (name length, price range, quantity range, …) is a `const` on the domain type that owns it,
for example `Dish.NameMaxLength`. Validators, domain guards and EF Core column configuration all read
that constant. No rule's number is typed twice.

### IV. Error semantics

Every failure maps to exactly one HTTP status. The brief's convention applies throughout:

| Status | Meaning | Raised by |
|--------|---------|-----------|
| **400** | The request itself is wrong: you can tell from the request alone | Request validators (FluentValidation), plus ASP.NET Core model binding for malformed JSON or unknown enum values. These run **before** the handler, so a 400 never touches the database. |
| **404** | The restaurant, customer, order or dish named by the request does not exist | `NotFoundException` (domain) |
| **409** | Conflicts with current state: duplicate email, an invalid status transition, a concurrent update | `ConflictException` (domain) |
| **422** | Well formed, but a business rule blocks it after the data is loaded: restaurant closed, dish unavailable or not on this menu | `BusinessRuleException` (domain) |
| **500** | Anything else | Logged as an unexpected error |

- **One global `IExceptionHandler`** turns domain exceptions into RFC 9457 `ProblemDetails`.
- If a domain guard throws for invalid input that validation should already have rejected, that is a
  programming error. It surfaces as 500 so a missing validator cannot go unnoticed.

### V. Records that must never change

- **An order is a financial record.** At placement it copies each dish's name and unit price, plus
  the line totals, subtotal, delivery fee and total. Nothing outside the order can change these
  values afterwards.
- **History is permanent.** We never hard-delete restaurants, dishes, customers or orders, and the
  API exposes no delete endpoints. Foreign keys from orders use `ON DELETE RESTRICT`, so the database
  enforces the rule as well.

### VI. Money and time

- Money is `decimal` in INR, stored as PostgreSQL `numeric` with 2 decimal places. A price with more
  than 2 decimal places is **rejected (400), never silently rounded**.
- Timestamps are `DateTimeOffset` in UTC, stored as `timestamptz`, and read from `TimeProvider` so
  tests can control the clock.

### VII. Lists are always paged

Every list endpoint returns `PagedResult<T>` (`items`, `page`, `pageSize`, `totalCount`,
`totalPages`), produced by one generic `IQueryable<T>` paging extension. `page` ≥ 1; `pageSize` is
1–100 and defaults to 20. Sorting accepts only the fields each story names; any other field is a 400.

### VIII. Reads are projections

The design splits commands from queries (CQRS):

- **Commands** (writes) load an aggregate through its repository, call a domain method, and save
  through `IUnitOfWork`.
- **Queries** (reads) bypass the aggregates entirely. Their handlers call a read-service port
  declared in Application. Infrastructure implements the port by projecting straight to response
  DTOs with `Select`, `AsNoTracking`.

The paging extension lives in Infrastructure beside the read services because it needs EF Core's
async operators (`CountAsync`, `ToListAsync`). That keeps EF Core out of the Application project.
Loading an order's details or a page of history takes **one query**: there is never one query per
row.

### IX. Schema changes are migrations, forever

- The database schema is created and changed **only** by EF Core migrations, applied on startup.
- Once a migration has been committed it is **never edited**. A later change is a new migration that
  upgrades existing data in place. A non-null column added to an existing table must carry a
  default.

### X. Configuration over code

Business values that can change (delivery fee, free-delivery threshold) come from `appsettings` via
`IOptions<T>`. A value that is missing or invalid fails at startup (`ValidateOnStart`), not when the
first order is placed.

### XI. Observability

Logging uses `ILogger<T>` with **message templates** (source-generated `[LoggerMessage]` methods),
never string interpolation. These events are mandatory: *order placed*, *order status changed* and
*unexpected error*.

### XII. Tests

- **Unit tests** cover the domain and application layers without a database: every state transition,
  every validation boundary and every pricing example in the brief.
- **Integration tests** run the real API (`WebApplicationFactory`) against a real PostgreSQL
  (Testcontainers). They cover each story's success path and every 400/404/409/422 case.
- The whole suite passes locally before a commit is pushed.

### XIII. The brief is the contract

- Every business rule comes from the assignment brief, and specs cite the story and AC it comes from.
- **We never add a business rule the brief does not state.** Where the brief sets no limit (for
  example the length of a city or a customer's full name), we set none, because an invented limit
  would reject input the brief accepts.
- Where the brief is silent on a detail it still needs, the spec records the choice and the reason
  next to the requirement. The choice is the most permissive one that keeps data correct. Examples:
  - what "valid email" means is decided by the framework's standard RFC parser;
  - a maximum page size is a technical safeguard, not a business rule.
- Where the brief states a principle that implies a rule, the spec quotes the principle. For example,
  "accurate to 2 decimal places" implies that a 3-decimal price is invalid.

## Technology Stack

.NET 10 (LTS) · ASP.NET Core controllers · EF Core 10 + Npgsql · PostgreSQL 17 (Docker) ·
FluentValidation · xUnit · Testcontainers · built-in OpenAPI document

## Workflow

1. A spec under `docs/specs/NNN-Name/spec.md` states **what** and **why**, traced to the story IDs.
2. A plan under `docs/plans/NNN-Name/<timestamp>--NN-name.md` states **how**, as a checklist of
   decisions and tasks.
3. Code follows the plan. Commits are small and named after the story they deliver.
4. A change to a released behaviour adds a new spec version (changelog row) and a new plan. The
   original text stays as history.
