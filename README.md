# QuickBite API

Backend API for **QuickBite**, a food-ordering platform: platform admins onboard restaurants, restaurant
managers run their menus and move orders through their lifecycle, and customers browse, order, track and
cancel. Built with **.NET 10, ASP.NET Core, EF Core 10 and PostgreSQL**, following **Clean Architecture**
and **Domain-Driven Design**.

| | |
|---|---|
| Specs (what and why, traced to every story) | [`docs/specs/`](docs/specs/) |
| Plans (how, decisions and tasks) | [`docs/plans/`](docs/plans/) |
| Project rules | [`docs/constitution.md`](docs/constitution.md) |
| Every story, success and failure | [`QuickBite.http`](QuickBite.http) |

## Run it from a fresh clone

**Prerequisites:** [Docker Desktop](https://www.docker.com/products/docker-desktop/) and the
[.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```bash
git clone https://github.com/diwakarsingh-tz/quickbite-api.git
cd quickbite-api
docker compose up -d                      # PostgreSQL 17 on localhost:5433
dotnet run --project src/QuickBite.Api    # http://localhost:5080
```

On startup the API **applies its EF Core migrations** and **seeds sample data**: 6 restaurants in 4 cities
(one of them closed), 20 dishes (one off sale, 13 vegetarian) and 3 customers. Nothing else to set up.

- Try every story: open [`QuickBite.http`](QuickBite.http) in Visual Studio, VS Code (REST Client) or Rider
  and run the requests top to bottom. Each request is labelled with its story and expected status. The
  file creates its own data, so it can be re-run at any time.
- OpenAPI document (Development): <http://localhost:5080/openapi/v1.json>
- No .NET SDK? `docker compose --profile full up -d --build` runs the API in a container as well.

> The database container listens on host port **5433** so it never clashes with a local PostgreSQL on 5432.
> To start again from an empty database: `docker compose down -v`.

## Run the tests

```bash
dotnet test
```

| Project | What it covers | Needs |
|---|---|---|
| `QuickBite.UnitTests` | Domain rules (pricing examples, snapshot immutability, every allowed and refused status change), every validation boundary, the place-order handler with in-memory fakes | nothing |
| `QuickBite.IntegrationTests` | The real API (`WebApplicationFactory`) against a real PostgreSQL started by **Testcontainers**: every story's success path and each 400 / 404 / 409 / 422 case, plus a **migration upgrade test** (a Sprint 1 database with live data upgraded to Sprint 2 in place) | Docker running |

## Sprint 2: changes after release

Sprint 1 is tagged [`sprint-1`](../../tree/sprint-1). Sprint 2 treats it as live in production, so the
database is **upgraded by new migrations, never recreated**. Sprint 1 migrations were not edited.

| Story | API change | Migration (in place) |
|---|---|---|
| **US-15** Vegetarian dishes | Optional `isVegetarian` on add/edit dish (omitted on add means `false`; omitted on edit **keeps** the current value, so Sprint 1 clients never clear it). `isVegetarian` on every dish response. Menu filter `vegetarianOnly=true`. | `AddDishIsVegetarian`: `is_vegetarian boolean NOT NULL DEFAULT false`. Existing dishes become not vegetarian, with no data lost. |
| **US-16** Reason for cancellation | `POST /api/orders/{id}/cancel` now **requires** `{ "reason": "..." }` (at most 250 characters). A missing body, missing reason or over-long reason is 400. Order details add `cancellationReason` and `cancelledAt`. This is a deliberate contract change that the story requires. | `AddOrderCancellationDetails`: nullable `cancellation_reason varchar(250)` and `cancelled_at timestamptz`. Orders cancelled before the change stay valid with neither. |

How this was verified:
- `MigrationUpgradeTests` migrates an empty database to the last Sprint 1 migration, inserts Sprint 1 rows
  (including a cancelled order), applies the Sprint 2 migrations and asserts every value survived.
- A local database running the `sprint-1` build was upgraded by simply starting the Sprint 2 API.

## Design

### Layers (Clean Architecture)

```
QuickBite.Api            controllers, global exception handler, validation filter, composition root
   │
QuickBite.Infrastructure EF Core DbContext, mappings, migrations, repositories, read services, seeding
   │
QuickBite.Application    one handler per use case, request/response DTOs, validators, ports (interfaces)
   │
QuickBite.Domain         aggregates, value objects, business rules, domain exceptions (no dependencies)
```

Dependencies point inward only. The Domain has no NuGet dependencies, and the Application layer does not
reference EF Core. Controllers are thin: they bind the request, call one handler and shape the HTTP result.
There is no try/catch in any controller. Handlers are plain classes injected straight into the actions,
with no mediator library: calling the handler directly hides nothing, and MediatR and AutoMapper moved to
commercial licences in 2025.

**Why split it this way:** business rules (pricing, the order lifecycle, what makes an order valid) live
in the Domain and can be unit-tested without a database or web server. Persistence and HTTP are details
that plug in from the outside, and each layer has one reason to change.

### Domain model (DDD)

| Aggregate | Owns | Key rules |
|---|---|---|
| `Restaurant` | | starts closed; open/close |
| `Dish` | | belongs to exactly one restaurant; price > 0, ≤ 10,000, 2 decimals; never deleted, only taken off sale |
| `Customer` | `Email` value object | email lower-cased and unique in any letter case; phone exactly 10 digits |
| `Order` | `OrderLine` (owned) | priced at placement; lines copy dish name and price; status moves one step at a time |

- **Dish is its own aggregate**, referencing its restaurant by id. No rule needs a restaurant and its whole
  menu in memory, so editing one dish never loads a menu of hundreds, and two managers editing different
  dishes never conflict.
- **An order is a financial record.** `Order.Place` copies each dish's name and unit price into its lines
  and computes line totals, subtotal, delivery fee and total once. Lines have no setters and are created
  only by `Order`, so a later dish edit cannot reach them (proven by unit and integration tests).
- **History is permanent:** there are no delete endpoints, and foreign keys from orders and dishes use
  `ON DELETE RESTRICT`.
- **The order lifecycle is a table inside `Order`** (`Placed → Preparing → OutForDelivery → Delivered`;
  `Placed → Cancelled` by the customer only). The manager names the *target* status, which is what makes
  "skipping a step" detectable.

### Commands and queries (CQRS-lite)

- **Writes** load an aggregate through a repository, call a domain method and commit through `IUnitOfWork`.
- **Reads** skip the aggregates. Read services project straight to response DTOs (`Select`,
  `AsNoTracking`). Order details are **one SQL query** (a test counts the commands), and lists are paged
  by a generic `IQueryable<T>.ToPagedResultAsync` that returns `PagedResult<T>` (items, page, pageSize,
  totalCount, totalPages). Every sort breaks ties by id so pages are stable.

### Errors: one place, one status per outcome

A single `IExceptionHandler` maps domain exceptions to RFC 9457 `ProblemDetails`. Everything unexpected is
logged and returned as 500, without internal details.

| Status | When | Raised by |
|---|---|---|
| **400** | The request itself is wrong: missing or malformed fields, values outside their limits, an unsupported sort field, no dishes or more than 20, a quantity outside 1–10, the same dish twice | FluentValidation, run by an action filter **before** the handler, plus model binding |
| **404** | The restaurant, customer, order or dish named does not exist | `NotFoundException` |
| **409** | Duplicate email; a status change that skips a step, goes backwards or starts from a final status; cancelling an order that is no longer Placed; a concurrent update | `ConflictException` |
| **422** | Well formed, but a business rule blocks it: the restaurant is closed, or a dish is unavailable or not on this restaurant's menu (the response lists every problem dish) | `BusinessRuleException` |

**400 vs 422 convention.** 400 means the request is wrong in a way the request alone shows, so it is
rejected before any database access. 422 means the request is well formed but a business rule blocks it,
which can only be known after loading the restaurant or dishes. This split is applied consistently.

### Other decisions

- **Configurable delivery fee.** `appsettings.json` → `DeliveryFee:Amount` (40.00) and
  `DeliveryFee:FreeDeliveryThreshold` (500.00). The fee applies when the subtotal is *below* the threshold.
  Values are validated at startup, so a bad configuration fails fast.
- **Money** is `decimal`, stored as `numeric(p,2)`. A price with more than 2 decimal places is rejected,
  never rounded, because the brief says amounts are accurate to 2 decimal places.
- **Duplicate emails under concurrency.** A pre-check gives a friendly 409. The unique index guarantees the
  rule when two sign-ups race, and its violation is also translated to 409, never 500.
- **Simultaneous status changes.** The order row uses PostgreSQL's `xmin` as a concurrency token, so one
  wins and the other gets 409.
- **Structured logging** uses source-generated `[LoggerMessage]` templates: *order placed*, *order status
  changed*, *unexpected error*.
- **IDs** are UUID v7: generated by the domain, time-ordered and index-friendly.

### Choices where the brief is silent

These are recorded next to the requirements in the specs.

- No length limit on restaurant city or customer full name, because the brief sets none.
- A valid email is decided by .NET's RFC 5322 parser (`MailAddress`) plus the RFC 5321 maximum of 254
  characters.
- An order dish id that is unknown, or belongs to another restaurant, is reported as `NotOnMenu` in the
  422 list.
- Order history returns both `dishCount` (different dishes) and `itemCount` (total portions).
- The menu shows all dishes by default. `availableOnly=true` hides dishes that are off sale.
- `pageSize` is 1–100 (default 20) as a technical safeguard.
- Production would run migrations from a migration bundle in the deployment pipeline. Applying them on
  startup (`Database:ApplyMigrationsOnStartup`) is enabled for Development to satisfy the fresh-clone rule.

## Project structure

```
src/QuickBite.Domain/          Restaurants/ Dishes/ Customers/ Orders/ Common/
src/QuickBite.Application/     one folder per aggregate; one file per use case (request + validator + handler)
src/QuickBite.Infrastructure/  Persistence/ (DbContext, Configurations, Migrations), repositories, read services, Seeding/
src/QuickBite.Api/             Controllers/, ErrorHandling/, Program.cs
tests/                         QuickBite.UnitTests, QuickBite.IntegrationTests
docs/                          constitution, specs, plans
```
