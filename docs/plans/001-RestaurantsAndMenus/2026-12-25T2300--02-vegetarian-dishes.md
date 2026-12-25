# Plan 02: Vegetarian dishes (Sprint 2)

**Spec:** [`docs/specs/001-RestaurantsAndMenus/spec.md`](../../specs/001-RestaurantsAndMenus/spec.md), v2
**Story:** US-15
**Starts from:** tag `sprint-1`. Sprint 1 is treated as live, so the database is **upgraded, never recreated**.

## Decisions

- [x] **New migration `AddDishIsVegetarian`**: `is_vegetarian boolean NOT NULL DEFAULT false`. PostgreSQL
      fills existing rows with the default as part of `ALTER TABLE`, which is exactly US-15 AC2 ("treated as
      not vegetarian, with no data lost"). Sprint 1 migrations are not touched (constitution IX).
- [x] **`isVegetarian` is optional in the request**: omitted on add means `false`, omitted on edit keeps the
      current value (spec FR-29). The API is already released, so a field added afterwards must not break
      existing clients or silently reset data they never sent.
- [x] **The domain owns the flag**: `Dish.Create(..., isVegetarian)` and `Dish.Edit(..., isVegetarian)`.
      The handler decides "keep current on omission", because that is a request-shape concern, not a
      business rule.
- [x] **Menu filter `vegetarianOnly`**: a boolean query parameter (model binding gives 400 for
      non-booleans), mapped into `MenuCriteria` and applied as `WHERE is_vegetarian` in the read service.

## Tasks

- [x] `feat(US-15): vegetarian dishes with in-place AddDishIsVegetarian migration`: domain, request,
      responses, menu filter, migration, seed data marks vegetarian dishes
- [x] Unit tests (create default, edit keeps or changes) and integration tests (add, edit-omitted keeps,
      menu shows the flag and filters)
- [x] Upgrade test: migrate an empty database to `sprint-1`, insert dishes, upgrade to latest, and
      assert they are not vegetarian with their data intact
- [x] `.http` requests and README updated
