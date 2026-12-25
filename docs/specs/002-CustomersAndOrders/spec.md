# Customers and Orders

## Overview

Customers sign up, place orders with one restaurant at a time, view and track those orders, and can
cancel an order until the restaurant starts preparing it. The restaurant manager moves each order
through its lifecycle. This spec covers stories **US-09 to US-14** (Sprint 1, Part B). It depends on
the restaurant and dish rules in [001-RestaurantsAndMenus](../001-RestaurantsAndMenus/spec.md).

## Changelog

| Version | Date | Status | Summary | Plan |
|---------|------|--------|---------|------|
| v2 | 2026-12-25 | shipped | **US-16 Reason for cancellation** (Sprint 2, change after release). Cancelling now **requires** a reason (≤ 250 characters). The reason and cancellation time are stored and shown in order details. Orders cancelled before the change stay valid with neither. FR-40 to FR-44, DR-5. This intentionally changes the US-14 request (v1 had no body), because the story requires it. | [2026-12-25T2300--02-cancellation-reason](../../plans/002-CustomersAndOrders/2026-12-25T2300--02-cancellation-reason.md) |
| v1 | 2026-12-25 | shipped | Initial spec: customer sign-up, place / view / list orders, move an order forward, cancel an order (US-09 to US-14) | [2026-12-25T2000--01-customers-and-orders](../../plans/002-CustomersAndOrders/2026-12-25T2000--01-customers-and-orders.md) |

## Business Scope

**Who uses it**

| Actor | Does |
|-------|------|
| Customer | Signs up (US-09), places orders (US-10), views one (US-11), sees their history (US-12), cancels (US-14) |
| Restaurant manager | Moves an order forward through its lifecycle (US-13) |

**Why the order is special.** An order is a **financial record**. What the customer was charged must
never change after placement, even if the restaurant later renames a dish or changes its price.
Order history is permanent: nothing that happens to a restaurant or customer may erase past orders.

**What success looks like.** A valid order is priced exactly as the brief's examples show and is saved
with status Placed. An invalid one is refused with the right status code and is **never saved**. The
customer always sees exactly what they paid, and the order can only ever move along the lifecycle in
Figure 3 of the brief.

## Out of Scope

- Login and authentication. The customer is identified by `customerId` in the request or route, and
  the API does not check that the caller *is* that customer.
- Online payment, delivery-partner tracking, notifications, ratings and reviews.
- Editing a customer's profile, or editing an order after placement.
- Ordering from more than one restaurant in a single order.

## Glossary

| Term | Meaning |
|------|---------|
| **Customer** | A person registered with full name, email and phone number |
| **Order** | One customer's purchase from one restaurant |
| **Order line** | One dish in an order, with its quantity and the name and unit price **copied at placement** |
| **Line total** | unit price × quantity |
| **Subtotal** | Sum of the line totals |
| **Delivery fee** | ₹40 when the subtotal is below ₹500, ₹0 from ₹500 upwards (both values configurable) |
| **Total** | subtotal + delivery fee |
| **Status** | `Placed` → `Preparing` → `OutForDelivery` → `Delivered`, or `Placed` → `Cancelled` |
| **Final status** | `Delivered` or `Cancelled`. No further change is possible. |

## Functional Requirements

### US-09 · Sign up as a customer

| ID | Requirement | Brief |
|----|-------------|-------|
| FR-1 | `POST /api/customers` with `fullName`, `email`, `phoneNumber`. All three are required and trimmed; a value that is empty after trimming is missing. Violations → **400**. `fullName` has no length limit because the brief sets none (constitution XIII). | US-09 AC1 |
| FR-2 | `email` must be a valid address. Validity is decided by .NET's standard RFC 5322 address parser (`System.Net.Mail.MailAddress`), not a hand-written regex. The input must parse as a bare address equal to itself, which rejects display names (`Asha <asha@x.com>`), embedded spaces and missing parts. It must also be at most 254 characters, the longest address that can be delivered (RFC 5321), so a longer one is not a valid address. Invalid → **400**. | US-09 AC1 |
| FR-3 | `phoneNumber` is exactly 10 digits, `0`–`9` only, with no spaces, `+` or country code. Invalid → **400**. | US-09 AC1 |
| FR-4 | The email is stored **lower-cased**, and a unique index on that column enforces "one email, one customer". Registering an email that already exists in any letter case → **409**. Two simultaneous sign-ups with the same email also get 409, because the unique-index violation is translated to a conflict rather than surfacing as 500. | US-09 AC2 |
| FR-5 | `joinedAt` is set by the server (UTC). | US-09 AC3 |
| FR-6 | **201 Created** with the customer (`id`, `fullName`, `email`, `phoneNumber`, `joinedAt`) and a `Location` header for `GET /api/customers/{id}`, which returns the same body (**404** if unknown). | US-01 AC3 pattern |

### US-10 · Place an order

Request: `POST /api/orders`

```json
{ "customerId": "…", "restaurantId": "…", "items": [ { "dishId": "…", "quantity": 2 } ] }
```

Checks run in the order of Figures 1 and 2 of the brief. The first failing check decides the
response, and **a rejected order is never saved**.

| ID | Requirement | Brief |
|----|-------------|-------|
| FR-7 | **Request checks → 400** (from the request alone, before any database access): `customerId`, `restaurantId` and every `dishId` present and non-empty; `items` has 1–20 entries; every `quantity` is 1–10; no `dishId` appears twice (the message tells the customer to increase the quantity instead). | US-10 AC1–AC3 |
| FR-8 | **Customer not found → 404**, naming the customer. | US-10 AC4 |
| FR-9 | **Restaurant not found → 404**, naming the restaurant. | US-10 AC4 |
| FR-10 | **Restaurant closed → 422**, with a message that the restaurant is closed for orders. | US-10 AC5 |
| FR-11 | **Problem dishes → 422.** Every requested dish that is not on this restaurant's menu (it belongs to another restaurant, or does not exist) or is unavailable is listed in the response as `{ dishId, reason }`, with `reason` `NotOnMenu` or `Unavailable`. All problem dishes are reported together, not just the first. | US-10 AC6 |
| FR-12 | The closed check (FR-10) runs before the dish check (FR-11). A closed restaurant is reported as closed even if its dishes are also unavailable. | Figure 1 |
| FR-13 | Customer, restaurant and all requested dishes are loaded with **three queries in total**, the dishes in one query (`WHERE id = ANY(@ids)` on PostgreSQL). | Figure 2 step 3 |
| FR-14 | Each order line stores `dishId`, **`dishName` and `unitPrice` copied from the dish at this moment**, `quantity`, and `lineTotal = unitPrice × quantity`. | US-10 AC7 |
| FR-15 | Nothing later changes these values. Editing a dish (001 US-06) or taking it off sale (001 US-07) leaves existing lines untouched. | US-06 AC2, epic constraint |
| FR-16 | `subtotal` = sum of line totals. `deliveryFee` = `DeliveryFee:Amount` when `subtotal` < `DeliveryFee:FreeDeliveryThreshold`, otherwise 0. `total` = `subtotal` + `deliveryFee`. | US-10 AC8, AC9 |
| FR-17 | Defaults are `Amount` = 40.00 and `FreeDeliveryThreshold` = 500.00 in `appsettings.json`. Both must be ≥ 0, or startup fails. Changing them needs no code change. | US-10 AC8 |
| FR-18 | The new order has status `Placed`. `placedAt` and `statusChangedAt` are both set to now (UTC). | US-10 AC10 |
| FR-19 | **201 Created** with the full order (the FR-21 shape) and a `Location` header for `GET /api/orders/{id}`. | Figure 2 step 9 |
| FR-20 | An *order placed* log event is written with `OrderId`, `CustomerId`, `RestaurantId`, line count and `Total` as structured properties. | NFR logging |

**Pricing examples (must pass as unit tests and as one integration test each):**

| Subtotal | Fee | Total |
|----------|-----|-------|
| ₹320.00 | ₹40.00 | ₹360.00 |
| ₹499.99 | ₹40.00 | ₹539.99 |
| ₹500.00 | ₹0.00 | ₹500.00 |

### US-11 · View an order

| ID | Requirement | Brief |
|----|-------------|-------|
| FR-21 | `GET /api/orders/{id}` returns: `id`, `status`, `restaurant { id, name }`, `customer { id, fullName }`, `placedAt`, `statusChangedAt`, `lines[] { dishId, dishName, unitPrice, quantity, lineTotal }`, `subtotal`, `deliveryFee`, `total`. | US-11 AC1 |
| FR-22 | Unknown order → **404**. | US-11 AC2 |
| FR-23 | The whole response comes from **one SQL query**: a projection joining orders, restaurants, customers and order lines. There is never one query per line. An integration test counts the commands EF Core sends. | US-11 AC3 |

> Restaurant and customer names are read live by join. That is safe because neither can be deleted
> (constitution V) and no story allows renaming them. The amounts and dish details, which the brief
> requires to be frozen, are copied onto the order (FR-14).

### US-12 · See my order history

| ID | Requirement | Brief |
|----|-------------|-------|
| FR-24 | `GET /api/customers/{customerId}/orders` returns that customer's orders **newest first** (`placedAt` desc, then `id` desc), as a `PagedResult<OrderSummary>`. | US-12 AC1 |
| FR-25 | Optional `status` filter (one of the five statuses). Any other value → **400**. | US-12 AC2 |
| FR-26 | `OrderSummary` = `id`, `restaurantName`, `dishCount` (number of different dishes, i.e. lines), `itemCount` (sum of quantities), `total`, `status`, `placedAt`. It has **no** line list. | US-12 AC3 |
| FR-27 | Unknown customer → **404**. A known customer with no orders (or none matching the filter) → **200** with an empty page. | US-12 AC4 |

> "Number of dishes" could mean distinct dishes or total portions, so the summary returns both, under
> names that cannot be confused.

### US-13 · Move an order forward

Request: `PATCH /api/orders/{id}/status` with `{ "status": "Preparing" }`. The manager names the
**target** status, as in Figure 4 ("Move order to Preparing"). That is what lets the API detect and
reject a skipped step.

| ID | Requirement | Brief |
|----|-------------|-------|
| FR-28 | Allowed transitions: `Placed → Preparing`, `Preparing → OutForDelivery`, `OutForDelivery → Delivered`. | US-13 AC1, Figure 3 |
| FR-29 | Any other target from a non-final status (skipping a step, staying the same, or going backwards) → **409**. The message states the current status and the only allowed next status. | US-13 AC2 |
| FR-30 | Any change to a `Delivered` or `Cancelled` order → **409**: "the order is *X* and can no longer change". | US-13 AC3 |
| FR-31 | The request is only checked for shape: `status` must be present and one of the five status names, otherwise **400**. **Whether the change is allowed is always decided by the order's current status, so every refusal is a 409**, matching the brief's error table ("a status change that skips a step, goes backwards or starts from a final status"). This includes `"Cancelled"`. Cancelling is the customer's action (US-14, Figure 3), not a step on the manager's path, so for a `Placed` order the 409 says the next status is `Preparing` and that customers cancel through the cancel endpoint. For a final order it is the FR-30 message. | US-13 AC2–AC3, Figure 3 |
| FR-32 | A successful change sets `statusChangedAt` to now (UTC) and returns **200** with `{ id, status, statusChangedAt }`. | US-13 AC4 |
| FR-33 | Unknown order → **404**. | NFR error table |
| FR-34 | An *order status changed* log event records `OrderId`, `FromStatus`, `ToStatus`. | NFR logging |
| FR-35 | Two simultaneous changes to the same order cannot both succeed. The order row carries a concurrency token (PostgreSQL `xmin`), and the loser gets **409**. | data integrity |

### US-14 · Cancel an order

Request: `POST /api/orders/{id}/cancel` (no body in v1).

| ID | Requirement | Brief |
|----|-------------|-------|
| FR-36 | Only a `Placed` order can be cancelled. Its status becomes `Cancelled` and `statusChangedAt` is set. Response **200** with `{ id, status, statusChangedAt }`. | US-14 AC1 |
| FR-37 | Cancelling an order in any other status → **409**, saying why, for example: "Order is Preparing; it can only be cancelled while Placed." | US-14 AC2, Figure 4 step 6 |
| FR-38 | Unknown order → **404**. | US-14 AC3 |
| FR-39 | Cancelling writes the same *order status changed* log event as FR-34. | NFR logging |

### US-16 · Reason for cancellation (v2)

Request: `POST /api/orders/{id}/cancel` with `{ "reason": "Ordered by mistake" }`.

| ID | Requirement | Brief |
|----|-------------|-------|
| FR-40 | `reason` is **required** (trimmed; blank counts as missing) and at most **250** characters. A missing body, missing reason or over-long reason → **400**. Request validation runs first, so this 400 comes before any 404 or 409. | US-16 AC1 |
| FR-41 | A successful cancellation stores the reason and the cancellation time (`cancelledAt`, UTC, the same instant as `statusChangedAt`). | US-16 AC2 |
| FR-42 | Order details (US-11) include `cancellationReason` and `cancelledAt`. Both are `null` unless the order was cancelled after this change. | US-16 AC3 |
| FR-43 | Orders cancelled **before** this change remain valid `Cancelled` orders with `null` reason and time. Nothing is back-filled or invented for them. | US-16 AC4 |
| FR-44 | All US-14 rules are unchanged: only a `Placed` order can be cancelled (409 otherwise), and an unknown order → 404. | US-14 |

## Error Response Shape

Every error is an RFC 9457 `ProblemDetails` with `status`, `title` and `detail`. A 400 also carries
`errors` (field → messages). The US-10 problem-dish 422 carries `problemDishes: [{ dishId, reason }]`.

## Data Requirements

| ID | Requirement |
|----|-------------|
| DR-1 | `customers`: `id` uuid PK, `full_name` text, `email` varchar(254) **unique**, stored lower-case, `phone_number` varchar(10), `joined_at` timestamptz. |
| DR-2 | `orders`: `id` uuid PK, `customer_id` FK → customers **ON DELETE RESTRICT**, `restaurant_id` FK → restaurants **ON DELETE RESTRICT**, `status` varchar(20) (enum name), `placed_at` and `status_changed_at` timestamptz, `subtotal` numeric(12,2), `delivery_fee` numeric(10,2), `total` numeric(12,2), and the `xmin` concurrency token. Index on (`customer_id`, `placed_at` desc). |
| DR-3 | `order_lines`: `id` uuid PK, `order_id` FK → orders, `dish_id` FK → dishes **ON DELETE RESTRICT**, `dish_name` varchar(100), `unit_price` numeric(7,2), `quantity` int, `line_total` numeric(10,2). **Unique (`order_id`, `dish_id`)** backs FR-7 in the database. |
| DR-5 | (v2) Migration `AddOrderCancellationDetails` adds `orders.cancellation_reason varchar(250) NULL` and `orders.cancelled_at timestamptz NULL`. Nullable, because orders cancelled before the change have neither (FR-43). |
| DR-4 | Order amounts are stored as calculated at placement and never recalculated on read. |

## Acceptance Traceability

Every acceptance criterion in US-09 to US-14 maps to at least one FR above. Test names and `.http`
request names carry the story ID (for example `US13_MoveOrder_SkipStep_Returns409`).
