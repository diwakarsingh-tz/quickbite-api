# Plan 02: Reason for cancellation (Sprint 2)

**Spec:** [`docs/specs/002-CustomersAndOrders/spec.md`](../../specs/002-CustomersAndOrders/spec.md), v2
**Story:** US-16
**Starts from:** tag `sprint-1`. Sprint 1 is treated as live, so the database is **upgraded, never recreated**.

## Decisions

- [x] **New migration `AddOrderCancellationDetails`** with two **nullable** columns:
      `cancellation_reason varchar(250)` and `cancelled_at timestamptz`. They are nullable because orders
      cancelled in Sprint 1 have neither, and US-16 AC4 says those orders stay valid. Back-filling a fake
      reason or time would invent financial-record data.
- [x] **`Order.Cancel(reason, now)`** now requires the reason. `Order` gains `CancellationReason`
      (≤ 250, constant `CancellationReasonMaxLength`) and `CancelledAt`. Both stay `null` for any order
      not cancelled through the new method.
- [x] **Cancel request body** `{ "reason": "…" }`, validated before the handler: required, at most 250
      characters after trimming, otherwise 400. A missing body is a 400 from `[ApiController]`.
- [x] **This is a deliberate, story-mandated contract change** to US-14: a Sprint 1 client that cancels
      without a body now gets 400. It is recorded in the spec changelog (v2) and the README.
- [x] **Order details** add `cancellationReason` and `cancelledAt` at the end of the response, so existing
      fields are unchanged.

## Tasks

- [x] `feat(US-16): required cancellation reason with in-place AddOrderCancellationDetails migration`
- [x] Unit tests (reason stored with time; the status rules still apply) and integration tests (missing,
      blank or 251-character reason → 400; details show reason and time; non-cancelled orders show nulls)
- [x] Upgrade test: an order cancelled at `sprint-1` survives the upgrade as `Cancelled` with a null
      reason and time
- [x] `.http` requests and README updated
