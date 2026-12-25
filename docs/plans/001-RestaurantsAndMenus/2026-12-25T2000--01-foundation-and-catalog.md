# Plan 01: Solution foundation and the restaurant / menu catalogue

**Spec:** [`docs/specs/001-RestaurantsAndMenus/spec.md`](../../specs/001-RestaurantsAndMenus/spec.md), v1
**Stories:** US-01 to US-08 (Sprint 1, Part A)
**Constitution:** v1.0.0

This plan also lays the foundation every later story uses: the solution, Docker, the error pipeline,
paging and the database. Those pieces are built first and reused unchanged afterwards.

## Decisions

- [x] **.NET 10 (LTS)** with ASP.NET Core **controllers** rather than minimal APIs. Controllers give
      one obvious home per resource, and the reviewer's session material uses them. SDK pinned in
      `global.json` (`rollForward: latestFeature`).
- [x] **Solution file `QuickBite.slnx`**, the .NET 10 default XML format. Shared settings live in
      `Directory.Build.props` (nullable on, implicit usings, warnings as errors) and package versions
      in `Directory.Packages.props` (central package management).
- [x] **No MediatR, no AutoMapper** (constitution I). Handlers are injected directly into
      controllers, and mapping is a hand-written `ToResponse()` per DTO.
- [x] **Aggregate split:** `Restaurant` and `Dish` are **separate aggregate roots**; `Dish` holds a
      `RestaurantId`. No invariant needs a restaurant and all its dishes in memory together.
      Keeping them apart means editing one dish never loads a menu of hundreds, and two managers
      editing different dishes never conflict.
- [x] **Commands vs queries** (constitution VIII). Commands use `IRestaurantRepository` /
      `IDishRepository` + `IUnitOfWork`. Queries use `IRestaurantReadService` / `IDishReadService`,
      implemented in Infrastructure as `Select` projections. The paging extension lives there too,
      so Application never references EF Core.
- [x] **400 pipeline.** A `ValidationFilter` (MVC action filter) resolves `IValidator<T>` for each
      bound argument and returns `ValidationProblemDetails` before the action runs. FluentValidation's
      own ASP.NET auto-validation package is deprecated, so we don't use it. Malformed JSON and
      unknown body enum values are rejected by `[ApiController]` model binding (400) with
      `JsonStringEnumConverter(allowIntegerValues: false)`.
- [x] **Query-string enums and sort fields are bound as strings** and checked by the validator
      against the allowed names, case-insensitively. Binding them straight to the enum type would
      silently accept numbers (`?category=1`) and give poor error messages.
- [x] **404 / 409 / 422 pipeline.** The domain throws `NotFoundException`, `ConflictException` and
      `BusinessRuleException`. A single `GlobalExceptionHandler : IExceptionHandler` maps them to
      `ProblemDetails`, logs anything else as an *unexpected error* and returns 500. Controllers
      contain no `try/catch`.
- [x] **`UnitOfWork.SaveChangesAsync` translates database conflicts:** PostgreSQL `23505` (unique
      violation) and `DbUpdateConcurrencyException` become `ConflictException`, so a race never
      surfaces as 500.
- [x] **Snake_case table and column names** via `EFCore.NamingConventions` (MIT licence), so the
      SQL reads like ordinary PostgreSQL.
- [x] **IDs are `Guid.CreateVersion7()`** (spec DR-3); **time comes from `TimeProvider`**
      (constitution VI), and tests substitute `FakeTimeProvider`.
- [x] **Migrations and seed data run on startup**, controlled by `Database:ApplyMigrationsOnStartup`
      and `Database:SeedSampleData` (both `true` in `appsettings.Development.json`). This is what
      satisfies the brief's fresh-clone rule. A production deployment would run a migration bundle
      instead; the README says so.
- [x] **Seed data goes through the domain factories**, so it obeys every invariant. It runs only
      while its table is empty, so restarting the API never duplicates data. The `.http` file does not
      depend on seed IDs: it creates its own data and chains IDs from earlier responses
      (`{{name.response.body.$.id}}`), so it can be re-run on any database. *(Revised during
      implementation: fixed GUIDs would have needed an id parameter on the domain factories just for
      seeding.)*
- [x] **Migrations per slice.** This plan adds `AddRestaurantsAndDishes`, and plan 002 adds
      `AddCustomersAndOrders`. Each is committed once and never edited again (constitution IX).
- [x] **Docker Compose** runs `postgres:17-alpine` with a health check and a named volume. The
      README's primary path is `docker compose up -d` followed by `dotnet run`. A second compose
      profile, `full`, also builds and runs the API container, so a reviewer without the .NET SDK
      can still try it.
- [x] **OpenAPI.** The built-in `Microsoft.AspNetCore.OpenApi` document is served in Development
      for quick inspection. The `.http` file remains the submitted test script.

## Solution layout

```
QuickBite/
├─ global.json · Directory.Build.props · Directory.Packages.props · .editorconfig
├─ docker-compose.yml · QuickBite.slnx · QuickBite.http · README.md
├─ docs/  (constitution, specs, plans)
├─ src/
│  ├─ QuickBite.Domain/
│  │  ├─ Common/           Entity base, domain exceptions
│  │  ├─ Restaurants/      Restaurant
│  │  └─ Dishes/           Dish, DishCategory
│  ├─ QuickBite.Application/
│  │  ├─ Common/           PagedResult<T>, PageRequest, SortDirection, IUnitOfWork, validation helpers
│  │  ├─ Restaurants/      Create/Get/List/SetStatus handlers, DTOs, validators, ports
│  │  └─ Dishes/           Add/Edit/SetAvailability/Get/ListMenu handlers, DTOs, validators, ports
│  ├─ QuickBite.Infrastructure/
│  │  ├─ Persistence/      QuickBiteDbContext, configurations, UnitOfWork, QueryableExtensions, Migrations/
│  │  ├─ Restaurants/ · Dishes/   repositories + read services
│  │  └─ Seeding/          SampleDataSeeder
│  └─ QuickBite.Api/
│     ├─ Controllers/      RestaurantsController, DishesController
│     ├─ Infrastructure/   GlobalExceptionHandler, ValidationFilter
│     └─ Program.cs
└─ tests/
   ├─ QuickBite.UnitTests/
   └─ QuickBite.IntegrationTests/   (WebApplicationFactory + Testcontainers PostgreSQL)
```

## Technical approach

### T1: Solution skeleton
`global.json`, the props files, `.editorconfig`, the four `src` projects and two `tests` projects with
references that follow constitution I, and `docker-compose.yml`. The API starts and answers
`GET /health`.

### T2: Cross-cutting building blocks
- Domain: `Entity` base (Guid `Id`, equality by id); `NotFoundException(entityName, id)`,
  `ConflictException(message)`, `BusinessRuleException(message)`.
- Application: `PagedResult<T>(Items, Page, PageSize, TotalCount)` with computed `TotalPages`;
  `PageRequest` (`Page` = 1, `PageSize` = 20, max 100) and its validator; sort-option parsing.
- Infrastructure: `QueryableExtensions.ToPagedResultAsync(page, pageSize, ct)`, which runs
  `CountAsync` then `Skip`/`Take`, after the caller has applied a deterministic `OrderBy`.
- API: `GlobalExceptionHandler`, `ValidationFilter`, JSON options, `AddProblemDetails`, OpenAPI,
  `TimeProvider.System`.

### T3: Persistence base
`QuickBiteDbContext` (applies every `IEntityTypeConfiguration` in the assembly), `UnitOfWork` with
the conflict translation above, connection string `ConnectionStrings:QuickBite`, and
migrate-and-seed on startup.

### T4: Restaurant aggregate and US-01 to US-04
- `Restaurant.Create(name, city, now)` sets Closed and `JoinedAt`. `Open()` and `Close()` are
  idempotent. Constant `NameMaxLength = 100`; `City` is required but has no length limit (spec FR-1).
- Endpoints `POST /api/restaurants`, `GET /api/restaurants`, `GET /api/restaurants/{id}` and
  `PATCH /api/restaurants/{id}/status`.
- The list query: filter (`lower(city) = lower(@city)`, `is_open`), then sort, then tie-break by `id`,
  then page.
- `availableDishCount` is a correlated sub-select inside the same projection (spec FR-7).

### T5: Dish aggregate and US-05 to US-08
- `Dish.Create(restaurantId, name, description, price, category)` starts available. `Edit(...)`,
  `MarkAvailable()` and `MarkUnavailable()`. Constants: `NameMaxLength = 100`,
  `DescriptionMaxLength = 500`, `MinPriceExclusive = 0`, `MaxPrice = 10_000`, `PriceDecimals = 2`.
  The decimals rule uses FluentValidation's built-in `PrecisionScale` validator, with trailing zeros
  ignored so `100.50` and `100.500` are both accepted (spec FR-12).
- Domain guards repeat the validator rules. A guard firing means a validator is missing, so it
  surfaces as 500 (constitution IV).
- Every dish route checks that the restaurant exists (404) and that the dish belongs to it (404).
- Menu query: filters `category`, `price <= maxPrice` and `is_available`; sort by `price` or `name`;
  tie-break by `id`; page.

### T6: Migration `AddRestaurantsAndDishes`
Generated from the configurations and reviewed by hand before it is committed: column types match
spec DR-1/DR-2, `ON DELETE RESTRICT`, indexes.

### T7: Sample data
- Restaurants: Bengaluru, Mumbai, Delhi and Pune, six in total. One is left **closed**, so the
  closed-restaurant 422 can be demonstrated.
- Dishes: about four per restaurant, covering all four categories. One is **unavailable**, for the
  unavailable-dish 422.
- Created through `Restaurant.Onboard` / `Dish.Create`, like any other data.

### T8: Tests
- **Unit:** `Restaurant` (starts closed, open/close idempotent); `Dish` (starts available, guards);
  each validator at every boundary (name 100 vs 101, price 0 / 0.01 / 10000 / 10000.01 / 1.005,
  unknown category, bad sort field, page 0, pageSize 101); `PagedResult.TotalPages`.
- **Integration:** one test class per story covering the success path plus every 400/404 in the
  spec, including `Location` headers and closed restaurants still appearing in browse results.
  Tests create their own data; seeding is off in the test host.

### T9: `.http` requests for US-01 to US-08
One request per success path and per failure case, each labelled with its story ID and expected
status. Requests chain IDs from earlier responses.

## Tasks (one commit each)

- [x] `chore: solution skeleton, central package management, docker compose`
- [x] `feat: error pipeline, validation filter and paging building blocks`
- [x] `feat: persistence base, unit of work and migrate-on-startup`
- [x] `feat(US-01..04): restaurant aggregate, onboard, browse, view, open/close`
- [x] `feat(US-05..08): dish aggregate, add, edit, availability, browse menu`
- [x] `feat: AddRestaurantsAndDishes migration and sample data`
- [x] `test(US-01..08): unit and integration tests for restaurants and menus`
- [x] `docs(US-01..08): .http requests for restaurants and menus`

## Done when

- `docker compose up -d` and `dotnet run --project src/QuickBite.Api` on a fresh clone serve the
  seeded catalogue.
- `dotnet test` passes, with Docker running.
- Every FR in spec 001 has at least one test, and every story has its `.http` requests.
