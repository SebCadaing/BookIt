# Design

## Context

Builds on add-public-booking (table, constraint, notifications). Endpoint shapes: api-design §4.7. Lifecycle defaults: architecture-design §2.2 (A6, A10, A14).

## Goals / Non-Goals

**Goals:**
- Lifecycle rules as a pure, exhaustively tested function in Core.
- Shared slot-validation path for public booking, staff booking and reschedule.

**Non-Goals:**
- Reminders and patient cancellation (add-reminders-and-patient-cancellation), which hook into the transition events defined here.

## Decisions

- **`AppointmentLifecycle.CanTransition(from, to, startsAt, now)`** in Core returns `Allowed` or a reason. The handler applies it, writes history, and raises an in-process domain event (`AppointmentStatusChanged`, `AppointmentRescheduled`) that is handled **synchronously in the same transaction** by notification enqueuers. Later changes add handlers (reminders) without touching these handlers. A simple `IDomainEventHandler<T>` list is resolved from DI (no mediator library).
- **Slot validation modes:** `SlotValidationMode.Public` (all rules) vs `Staff` (working hours, exceptions and grid; no lead time; the horizon still applies). The overlap guarantee always comes from the exclusion constraint.
- **Reschedule** updates `starts_at`, `ends_at` and optionally `practitioner_id` in place (same id, same cancel token). A change of practitioner must satisfy the practitioner-service assignment. Dedupe key: `appt:{id}:rescheduled:{newStartUnix}`.
- **Concurrency:** `xmin` mapped with `IsRowVersion()`; `DbUpdateConcurrencyException` → 409.
- **Day calendar query:** the local date is converted to a UTC `[start, end)` through `ClinicClock` (correct on 23/25-hour DST days), using `ix_appointments_tenant_starts`.
- **Search:** `ILIKE` on name and email plus digits-only matching on phone, combined with the date-range filter. A trigram index isn't needed at MVP volumes.
- **Practitioner scoping:** a handler-level filter `practitioner_id = claim` when the role is practitioner, applied in one shared query builder so it can't be forgotten per endpoint.
- **Calendar UI:** custom CSS-grid day view (rows = slot interval, columns = practitioners), placing appointments by local start and duration. No external calendar library.

## Risks / Trade-offs

- [In-transaction event handlers can slow writes] → They only insert outbox rows, which is cheap.
- [Staff can't book beyond the clinic's booking horizon] → The horizon applies to staff too. Owners widen it in clinic settings if needed. Documented in the UI hint.
