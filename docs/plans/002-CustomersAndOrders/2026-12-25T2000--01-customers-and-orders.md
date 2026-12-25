# Plan 01: Customers and orders

**Spec:** [`docs/specs/002-CustomersAndOrders/spec.md`](../../specs/002-CustomersAndOrders/spec.md), v1
**Stories:** US-09 to US-14 (Sprint 1, Part B)
**Depends on:** [plan 001-01](../001-RestaurantsAndMenus/2026-12-25T2000--01-foundation-and-catalog.md),
which supplies the error pipeline, paging, persistence base, `Restaurant` and `Dish`.

## Decisions

- [x] **`Email` is a value object.** It is trimmed, lower-cased and checked for format on creation,
      and equal by value. EF Core stores it through a value converter, so `WHERE email = @email`
      still uses the unique index. Normalising in exactly one place is what makes the uniqueness
      rule hold in every letter case (spec FR-4).
- [x] **Duplicate email has two layers:** a pre-check (`IsEmailTakenAsync`) for a friendly 409, plus
      the unique index, whose `23505` violation `UnitOfWork` turns into the same 409. The pre-check
      gives the message; the index guarantees the rule under concurrency.
- [x] **`Order` is the aggregate root, and `OrderLine` is an owned child entity** in its own table.
      Lines are created only through `Order.Place(...)` and are never modified afterwards: no setters
      and no methods that change them. This is how "an order is a financial record" is enforced in
      code, not just promised.
- [x] **Cross-aggregate checks happen in the handler; arithmetic and invariants happen in `Order`.**
      `PlaceOrderHandler` loads the customer, restaurant and requested dishes, which three
      aggregates own. It runs the not-found, closed and problem-dish checks in Figure 1's order,
      then calls `Order.Place(customerId, restaurantId, lines, deliveryFeePolicy, now)`. `Order`
      computes the line totals, subtotal, fee and total, and guards its own invariants: 1–20 lines,
      quantity 1–10, no repeated dish.
- [x] **`DeliveryFeePolicy` is a small domain object** (`Amount`, `FreeDeliveryThreshold`,
      `FeeFor(subtotal)`). Its values come from `DeliveryFeeOptions`, bound from the `DeliveryFee`
      configuration section with `ValidateDataAnnotations` and `ValidateOnStart`. The domain stays
      free of `IOptions`, and the rule can be unit-tested with any values.
- [x] **The status machine lives in `Order`.** `AdvanceTo(target, now)` allows only the next status
      in `Placed → Preparing → OutForDelivery → Delivered`. A final status throws
      `ConflictException("…can no longer change")`; any other wrong target throws
      `ConflictException("cannot move from X to Y; next allowed is Z")`. A `Cancelled` target is
      not on the manager's path, so it falls into the same 409. `Cancel(now)` is allowed only from
      `Placed`. The allowed transitions sit in one table inside `Order`, so Figure 3 can
      be read straight off the code.
- [x] **The manager names the target status** (spec US-13 intro). A "next step" endpoint without a
      body would make skipping a step impossible to even request, so AC2 could never be
      demonstrated.
- [x] **Concurrency token:** `Order` maps PostgreSQL's system column `xmin` as a row version.
      Two managers advancing the same order at once produce one success and one 409 (spec FR-35).
- [x] **One-query order details** (spec FR-23): a single `Select` projection that pulls the order
      lines as a nested collection, so EF Core emits one `JOIN` query. An integration test attaches
      a `DbCommandInterceptor` and asserts exactly one command.
- [x] **Order history counts:** `dishCount = lines.Count()` and `itemCount = lines.Sum(quantity)`,
      both computed in SQL inside the projection (spec FR-26).
- [x] **Structured logging** with source-generated `[LoggerMessage]` methods: `OrderPlaced`
      (Information), `OrderStatusChanged` (Information), `UnexpectedError` (Error, in
      `GlobalExceptionHandler`). Templates use named placeholders (`{OrderId}`, `{FromStatus}`, …),
      never interpolation.
- [x] **Migration `AddCustomersAndOrders`** is a new migration. `AddRestaurantsAndDishes` is not
      touched (constitution IX).

## Technical approach

### T1: Customer aggregate and US-09
`Email` value object, validated with `MailAddress.TryCreate` plus the "parsed address equals the
input" check; `Customer.Register(fullName, email, phoneNumber, now)`; constants
`EmailMaxLength = 254` and `PhoneNumberLength = 10`. `FullName` is required with no length limit.
The validator applies spec FR-1 to FR-3. Endpoints: `POST /api/customers` and `GET /api/customers/{id}`.

### T2: Order aggregate and pricing (unit-tested before any endpoint exists)
`OrderStatus`, `OrderLine`, `Order.Place`, `AdvanceTo`, `Cancel`, `DeliveryFeePolicy`. The unit
tests cover:
- all three pricing examples, plus 0.01 below and exactly at the threshold;
- configured values other than 40 / 500;
- every allowed and refused transition.

### T3: US-10 Place order
- **Validator (400):** ids present, 1–20 items, quantity 1–10, distinct `dishId`.
- **Handler:**
  1. Load the customer, then the restaurant (404 for either).
  2. Closed → 422.
  3. Load the dishes with one `WHERE id IN`, and collect `NotOnMenu` and `Unavailable` together →
     422 carrying `problemDishes`.
  4. Call `Order.Place`, save, log `OrderPlaced`.
  5. Return **201** with `Location`.
- `BusinessRuleException` gets an optional `Extensions` dictionary, so the exception handler can put
  `problemDishes` in the `ProblemDetails` without knowing about orders.

### T4: US-11 View order and US-12 Order history
`IOrderReadService.GetDetailsAsync(id)` and `ListForCustomerAsync(customerId, status, page)`. History
first checks that the customer exists (404, spec FR-27), then orders by
`placed_at desc, id desc` and pages.

### T5: US-13 Move forward and US-14 Cancel
Handlers load the order, call the domain method, save (the concurrency token applies) and log
`OrderStatusChanged`. The status validator only checks that `status` is one of the five names (400).
Every refusal comes from the domain as 409 (spec FR-29 to FR-31).

### T6: Migration and sample customers
Generate and review `AddCustomersAndOrders`: FKs `RESTRICT`, unique email, unique
(`order_id`, `dish_id`), index (`customer_id`, `placed_at desc`), numeric precisions from spec DR-1
to DR-3. Seed three customers with fixed IDs.

### T7: Tests
- **Unit:** `Email`, `Customer`, `Order` (pricing, snapshot, transitions, line invariants),
  `DeliveryFeePolicy`, validators.
- **Integration:** every FR's success and failure path, including:
  - the email conflict in mixed case;
  - each of the three pricing examples end to end;
  - editing a dish's price and name after ordering leaves the order unchanged (spec 001 FR-20);
  - a rejected order leaves no row behind;
  - the order-details query count is 1;
  - the full lifecycle of Figure 4, including the refused late cancellation.

### T8: Submission pieces
- **`.http` requests** for US-09 to US-14, each failure case included.
- **README:**
  - prerequisites;
  - fresh-clone run with Docker;
  - how to run the tests (Docker must be running for the integration tests);
  - the design note (layers, aggregates, CQRS split, why);
  - the **400 vs 422 convention**;
  - the configurable delivery fee;
  - any assumptions the specs record.
- **Tag `sprint-1`** on the commit where every Sprint 1 story is done.

## Tasks (one commit each)

- [ ] `feat(US-09): customer aggregate, email value object, sign-up`
- [ ] `feat(US-10): order aggregate, delivery fee policy, status machine (domain + unit tests)`
- [ ] `feat(US-10): place order endpoint with snapshot pricing`
- [ ] `feat(US-11,US-12): order details and order history read services`
- [ ] `feat(US-13,US-14): move order forward and cancel order`
- [ ] `feat: AddCustomersAndOrders migration and sample customers`
- [ ] `test(US-09..14): integration tests for customers and orders`
- [ ] `docs: .http requests for US-09..14 and README`
- [ ] tag `sprint-1`

## Done when

- Every FR in spec 002 has a test, and every story has `.http` requests including its failures.
- `dotnet test` passes, with Docker running.
- A fresh clone migrates and seeds, and the README alone is enough to run it.
- Sprint 2 (US-15, US-16) starts from the `sprint-1` tag as **spec v2 entries with new plans and new
  migrations**. It is not part of this plan.
