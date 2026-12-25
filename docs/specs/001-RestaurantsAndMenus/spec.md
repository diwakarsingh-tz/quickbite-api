# Restaurants and Menus

## Overview

QuickBite lists restaurants across several cities. A platform admin onboards each restaurant, its
manager opens and closes it and maintains its menu, and customers browse restaurants and their menus
before ordering. This spec covers stories **US-01 to US-08** (Sprint 1, Part A). Ordering itself is
specified in [002-CustomersAndOrders](../002-CustomersAndOrders/spec.md), which depends on the
restaurant's open/closed state and on each dish's availability, name and price defined here.

## Changelog

| Version | Date | Status | Summary | Plan |
|---------|------|--------|---------|------|
| v2 | 2026-12-25 | planned | **US-15 Vegetarian dishes** (Sprint 2, change after release). Managers can mark a dish vegetarian when adding or editing it. The menu shows `isVegetarian` and can be filtered with `vegetarianOnly=true`. Existing dishes are upgraded in place to *not vegetarian*, with no data lost. FR-28 to FR-32, DR-5. | [2026-12-25T2300--02-vegetarian-dishes](../../plans/001-RestaurantsAndMenus/2026-12-25T2300--02-vegetarian-dishes.md) |
| v1 | 2026-12-25 | shipped | Initial spec: onboard, browse, view, open/close restaurants; add, edit, take off sale and browse dishes (US-01 to US-08) | [2026-12-25T2000--01-foundation-and-catalog](../../plans/001-RestaurantsAndMenus/2026-12-25T2000--01-foundation-and-catalog.md) |

## Business Scope

**Who uses it**

| Actor | Does |
|-------|------|
| Platform admin | Onboards restaurants (US-01) |
| Restaurant manager | Opens and closes the restaurant (US-04); adds, edits and takes dishes off sale (US-05 to US-07) |
| Customer | Browses restaurants (US-02), views one (US-03) and browses its menu (US-08) |

**What success looks like.** A newly onboarded restaurant appears in browsing but stays closed until
its manager opens it. Customers can narrow restaurants and menus with filters, sort them and page
through them. A dish the restaurant has run out of can be hidden from ordering without being deleted,
so orders that already contain it stay intact.

## Out of Scope

- Login, authentication and authorisation. Any caller may call any endpoint; the "manager" and
  "admin" roles describe intent, not enforcement.
- Editing a restaurant's name or city. The epic mentions keeping details up to date, but no story
  defines it.
- Deleting restaurants or dishes. Constitution V forbids it.
- Images, opening hours, cuisine types, ratings and reviews.

## Glossary

| Term | Meaning |
|------|---------|
| **Restaurant** | A business listed on QuickBite, with a name and the city it operates in |
| **Open / Closed** | Whether the restaurant accepts new orders right now. A new restaurant is Closed. |
| **Joined at** | When the restaurant was onboarded (UTC) |
| **Dish** | One item on one restaurant's menu. A dish belongs to exactly one restaurant for its whole life. |
| **Category** | `Starter`, `MainCourse`, `Dessert` or `Beverage` |
| **Available / Off sale** | Whether a dish can be added to a new order. Off sale is reversible and is not deletion. |
| **Menu** | All dishes of one restaurant, available or not |

## Functional Requirements

### US-01 · Onboard a restaurant

| ID | Requirement | Brief |
|----|-------------|-------|
| FR-1 | `POST /api/restaurants` with `name` and `city` creates a restaurant. Both are required and are trimmed; a value that is empty after trimming is missing. `name` is at most 100 characters. Violations → **400**. | US-01 AC1 |
| FR-2 | A new restaurant is **Closed**, and its `joinedAt` is set to the current UTC time by the server. The client cannot supply either. | US-01 AC2 |
| FR-3 | The response is **201 Created** with the restaurant (`id`, `name`, `city`, `isOpen`, `joinedAt`) in the body and a `Location` header pointing to `GET /api/restaurants/{id}`. | US-01 AC3 |

> `city` has no length limit because the brief sets none (its quick reference says only
> "Required"). Adding one would reject input the brief accepts (constitution XIII).

### US-02 · Browse restaurants

| ID | Requirement | Brief |
|----|-------------|-------|
| FR-4 | `GET /api/restaurants` lists restaurants. Optional filters: `city` (case-insensitive exact match, trimmed) and `isOpen` (`true`/`false`). Filters combine with AND. Closed restaurants are included unless `isOpen=true`. | US-02 AC1, US-04 AC2 |
| FR-5 | `sortBy` is `name` or `joinedAt` (case-insensitive); `sortDirection` is `asc` or `desc`. Defaults: `name`, `asc`. Any other value → **400** naming the allowed values. Ties are broken by `id` so pages are stable. | US-02 AC2 |
| FR-6 | Results are a `PagedResult<RestaurantSummary>` carrying `totalCount` and `totalPages` (constitution VII). A page past the end returns an empty `items` list with the real totals, not an error. | US-02 AC3 |

`RestaurantSummary` = `id`, `name`, `city`, `isOpen`, `joinedAt`.

### US-03 · View a restaurant

| ID | Requirement | Brief |
|----|-------------|-------|
| FR-7 | `GET /api/restaurants/{id}` returns `id`, `name`, `city`, `isOpen`, `joinedAt` and `availableDishCount`, the number of the restaurant's dishes that are currently available. All of it comes from one query. | US-03 AC1 |
| FR-8 | An unknown `id` → **404**. | US-03 AC2 |

### US-04 · Open or close a restaurant

| ID | Requirement | Brief |
|----|-------------|-------|
| FR-9 | `PATCH /api/restaurants/{id}/status` with `{ "isOpen": true \| false }` opens or closes the restaurant. Setting the state it already has succeeds without change (idempotent). Response **204**. Unknown restaurant → **404**. `isOpen` missing → **400**. | US-04 AC1 |
| FR-10 | Closing does not touch existing orders. Ordering from a closed restaurant is refused by [002 FR-10](../002-CustomersAndOrders/spec.md). | US-04 AC2, AC3 |

### US-05 · Add a dish to the menu

| ID | Requirement | Brief |
|----|-------------|-------|
| FR-11 | `POST /api/restaurants/{restaurantId}/dishes` with `name` (required, trimmed, ≤ 100), `description` (optional, ≤ 500; blank is stored as `null`), `price` and `category` creates a dish on that restaurant. Violations → **400**. | US-05 AC1 |
| FR-12 | `price` must be greater than ₹0 and at most ₹10,000. Because the brief states that all amounts are INR "accurate to 2 decimal places", a price with more decimals (e.g. `99.999`) is not a valid amount: it is a value outside its limits → **400**. It is never rounded, because rounding would store a price the manager did not enter. Without this check PostgreSQL would round silently on insert, and the 201 response would show a different price from the stored one (constitution VI). | US-05 AC2, brief §1 "Money" |
| FR-13 | `category` is one of `Starter`, `MainCourse`, `Dessert`, `Beverage` (case-insensitive). Any other value, including a number → **400**. | US-05 AC1 |
| FR-14 | A new dish is **available**. | US-05 AC3 |
| FR-15 | Unknown `restaurantId` → **404**. A request that is also invalid gets **400**, because request validation runs first (constitution IV). | US-05 AC4 |
| FR-16 | **201 Created** with the dish (`id`, `restaurantId`, `name`, `description`, `price`, `category`, `isAvailable`) and a `Location` header for `GET /api/restaurants/{restaurantId}/dishes/{dishId}`. | US-01 AC3 pattern |
| FR-17 | `GET /api/restaurants/{restaurantId}/dishes/{dishId}` returns one dish. Unknown restaurant, unknown dish, or a dish that belongs to a different restaurant → **404**. | supports FR-16 |

> A dish can be added to a closed restaurant. Managers usually build the menu before opening.

### US-06 · Edit a dish

| ID | Requirement | Brief |
|----|-------------|-------|
| FR-18 | `PUT /api/restaurants/{restaurantId}/dishes/{dishId}` replaces `name`, `description`, `price` and `category`, with the same rules as FR-11 to FR-13. Response **200** with the updated dish. Availability is not changed here (US-07 owns it). | US-06 AC1 |
| FR-19 | Unknown restaurant, unknown dish, or a dish of another restaurant → **404**. | consistency with FR-17 |
| FR-20 | Editing never changes an existing order. Orders store their own copy of name and price ([002 FR-14](../002-CustomersAndOrders/spec.md)), so this holds by design and an integration test proves it. | US-06 AC2 |

### US-07 · Take a dish off sale

| ID | Requirement | Brief |
|----|-------------|-------|
| FR-21 | `PATCH /api/restaurants/{restaurantId}/dishes/{dishId}/availability` with `{ "isAvailable": true \| false }` switches availability. Idempotent; response **204**; 404 rules as FR-19; `isAvailable` missing → **400**. | US-07 AC1 |
| FR-22 | Dishes are never deleted; there is no delete endpoint (constitution V). | US-07 AC2 |
| FR-23 | An unavailable dish cannot be ordered ([002 FR-11](../002-CustomersAndOrders/spec.md)). | US-07 AC3 |

### US-08 · Browse a restaurant's menu

| ID | Requirement | Brief |
|----|-------------|-------|
| FR-24 | `GET /api/restaurants/{restaurantId}/dishes` lists the menu. Optional filters, combined with AND: `category`, `maxPrice` (inclusive; must be > 0, else **400**), and `availableOnly` (`true` shows only available dishes; default `false` shows all). | US-08 AC1 |
| FR-25 | `sortBy` is `price` or `name`; `sortDirection` is `asc` or `desc`. Defaults: `name`, `asc`. Any other value → **400**. Ties are broken by `id`. | US-08 AC2 |
| FR-26 | Results are a `PagedResult<DishSummary>` with totals. | US-08 AC3 |
| FR-27 | Unknown restaurant → **404**. A restaurant with no matching dishes → **200** with an empty page. | US-08 AC4 |

`DishSummary` = `id`, `name`, `description`, `price`, `category`, `isAvailable`.

> `availableOnly` defaults to `false` because the manager also uses this list to find dishes to put
> back on sale. Customers' apps pass `availableOnly=true`.

### US-15 · Vegetarian dishes (v2)

| ID | Requirement | Brief |
|----|-------------|-------|
| FR-28 | `POST` and `PUT` dish bodies accept an optional `isVegetarian` (`true`/`false`). | US-15 AC1 |
| FR-29 | On **add**, an omitted `isVegetarian` means `false`. On **edit**, an omitted `isVegetarian` **keeps the current value**. Sprint 1 clients that do not know the field keep working, and an edit from them never silently clears a flag a manager set. | US-15 AC1, released API stays compatible |
| FR-30 | Every dish response (`DishResponse`, `DishSummary`) includes `isVegetarian`. | US-15 AC3 |
| FR-31 | The menu (US-08) accepts `vegetarianOnly=true` to show only vegetarian dishes. It combines with the other filters (AND). A non-boolean value → **400**. | US-15 AC3 |
| FR-32 | Every dish that existed before this change is **not vegetarian**, and no dish data is lost. | US-15 AC2 |

## Validation Summary

| Field | Rule | Status |
|-------|------|--------|
| Restaurant `name` | required, trimmed, ≤ 100 | 400 |
| Restaurant `city` | required, trimmed (no length limit in the brief) | 400 |
| Dish `name` | required, trimmed, ≤ 100 | 400 |
| Dish `description` | optional, ≤ 500 | 400 |
| Dish `price` | > 0, ≤ 10,000, at most 2 decimal places (brief: amounts "accurate to 2 decimal places") | 400 |
| Dish `category` | one of the four values | 400 |
| `sortBy` / `sortDirection` | only the listed values | 400 |
| `page` / `pageSize` | `page` ≥ 1; `pageSize` 1–100 (default 20) | 400 |
| `maxPrice` | > 0 | 400 |

## Data Requirements

| ID | Requirement |
|----|-------------|
| DR-1 | `restaurants`: `id` (uuid, PK), `name` varchar(100), `city` text, `is_open` bool, `joined_at` timestamptz. Index on `lower(city)` for the city filter. |
| DR-2 | `dishes`: `id` (uuid, PK), `restaurant_id` (FK → restaurants, `ON DELETE RESTRICT`), `name` varchar(100), `description` varchar(500) null, `price` numeric(7,2) (≤ 10,000.00), `category` varchar(20) stored as the enum name, `is_available` bool. Index on `restaurant_id`. |
| DR-3 | Identifiers are UUID v7, generated by the domain when the aggregate is created. They sort by creation time, which keeps index inserts sequential, and the aggregate has its identity before it is saved. |
| DR-5 | (v2) Migration `AddDishIsVegetarian` adds `dishes.is_vegetarian boolean NOT NULL DEFAULT false`. Existing rows take the default **in place**: the table is altered, never recreated (constitution IX). |
| DR-4 | Enums are stored as their names, not numbers, so the data stays readable and reordering an enum cannot corrupt it. |

## Acceptance Traceability

Every acceptance criterion in US-01 to US-08 maps to at least one FR above. The integration-test
names and the `.http` request names carry the story ID (for example `US05_AddDish_PriceZero_Returns400`).
