# Design

## Context

Uses `AvailabilityCalculator.IsSlotBookable` (add-availability-calculation), the outbox (add-email-notification-outbox) and the tenancy layers. Constraint and table details: database-design §3.10, §3.11 and §4. Flow: architecture-design §7.

## Goals / Non-Goals

**Goals:**
- The database is the final arbiter for overlaps; the application check exists only to give precise errors.

**Non-Goals:**
- Staff-created bookings, status changes and rescheduling (add-appointment-management).
- Patient cancellation and reminders (add-reminders-and-patient-cancellation).

## Decisions

- **Exclusion constraint** created in the migration with `migrationBuilder.Sql` (extension + constraint), including the `Down` SQL. The EF model maps `status` as a string with a CHECK.
- **Handler sequence** (single transaction, Read Committed):
  1. Resolve clinic by slug.
  2. Idempotency lookup by `(tenant_id, idempotency_key)`. A hit with a matching `request_hash` returns the stored result; a mismatch returns 422.
  3. Load the service and practitioner through filtered queries (404 if missing or inactive or unassigned).
  4. Count upcoming active appointments by `patient_email_normalized` (cap 3).
  5. Load busy intervals and evaluate `IsSlotBookable`.
  6. Insert the appointment, the history row and the outbox notification(s), then `SaveChanges`.
  7. Catch `23P01` → 409. Catch a `23505` on the idempotency index → reload the winner and treat it as step 2.
- **Turnstile** verification runs before any database work, to keep bots cheap to reject.
- **Request hash:** SHA-256 over a canonical JSON of the service, practitioner, start, patient fields and notes.
- **Cancel token:** generated at creation (32 bytes; SHA-256 stored in `cancel_token_hash`). The raw token goes only into the confirmation notification payload (erased after send). Link format: `{PublicBaseUrl}/book/cancel#token=…`.
- **Notification dedupe keys:** `appt:{id}:received` and `appt:{id}:confirmed`.
- **Email normalization:** trim + `ToUpperInvariant` for `patient_email_normalized`.
- **Phone validation:** permissive (7–20 characters; digits, spaces, `+`, `-`, parentheses). E.164 is suggested in the UI, but strict validation could block legitimate local formats.

## Risks / Trade-offs

- [A bot with many emails fills slots] → Turnstile, IP rate limits, Pending mode per clinic, staff can cancel. Monitor in production.
- [The emailed cancel link is the only cancellation path for patients] → Acceptable; patients can also call the clinic.
