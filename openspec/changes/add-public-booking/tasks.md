# Tasks

## 1. Schema

- [ ] 1.1 Add the `Appointment` and `AppointmentStatusHistory` entities and migration (database-design §3.10–3.11): `btree_gist`, exclusion constraint, composite FKs, indexes, Up/Down SQL. Write a test asserting the constraint exists and that Up → Down → Up succeeds
- [ ] 1.2 Write database-level tests: overlapping active inserts fail with `23P01`; adjacent inserts succeed; a cancelled row doesn't block; a cross-clinic practitioner reference fails with an FK violation

## 2. Booking endpoint

- [ ] 2.1 Write failing tests for the happy paths (auto-confirm → `confirmed`, review mode → `pending`, response fields, no cancel link in the body, duration snapshot, initial history entry); implement the handler and endpoint
- [ ] 2.2 Write failing tests for validation (missing consent, bad email, human verification failure before DB access); implement them
- [ ] 2.3 Write failing tests for `slot-not-bookable` (day off added after load, off-grid, too soon, beyond horizon); wire `IsSlotBookable` with busy intervals
- [ ] 2.4 Write failing tests for `slot-unavailable` (partial overlap, back-to-back allowed, different practitioners allowed) and map `23P01` to 409
- [ ] 2.5 Write the 20-way concurrency test (repeated 10×) and the concurrent idempotency test; implement idempotency (hash, `23505` recovery) and `idempotency-key-reused`
- [ ] 2.6 Write failing tests for the per-email cap (`booking-limit-reached`) and the `public-booking` rate limit (429); implement them
- [ ] 2.7 Add the booking endpoint to the isolation matrix (clinic B practitioner or service under clinic A's slug → 404, nothing written in either clinic)

## 3. Availability integration

- [ ] 3.1 Write failing tests that booked slots disappear from availability and that a slot reappears when its appointment row is set to `cancelled`; supply busy intervals from appointments in range
- [ ] 3.2 Write a failing test that a service duration edit doesn't change existing appointments; verify it passes with the snapshot

## 4. Notifications

- [ ] 4.1 Write failing tests that a confirmed booking queues exactly one `booking_confirmed` email and a pending booking one `booking_received` email, in the same transaction (a forced failure after enqueue leaves no row); implement the kinds and templates (local time with zone, clinic address, cancel link from the payload)
- [ ] 4.2 Write a test that the dispatcher delivers the confirmation with the correct Manila local time; verify the payload is cleared after sending

## 5. Frontend

- [ ] 5.1 Write component tests for the patient details step (field validation, consent required, Turnstile token passed, idempotency key generated once per attempt and reused on retry); implement it
- [ ] 5.2 Write tests for the confirmation page and for 409 handling (message, return to the refreshed slot picker); implement them
