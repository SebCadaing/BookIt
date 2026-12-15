# Design

## Context

Uses the outbox (add-email-notification-outbox), the domain events from add-appointment-management, and the cancel token from add-public-booking. Reminder rules: architecture-design §2.2 (A11) and §9.1.

## Goals / Non-Goals

**Goals:**
- All reminder bookkeeping as outbox row updates inside the same transaction as the appointment change.

**Non-Goals:**
- SMS reminders (deferred), configurable reminder offsets, multiple reminders.

## Decisions

- **`ReminderScheduler`** handles `AppointmentConfirmed` (from booking or a status change), `AppointmentRescheduled`, and transitions to `cancelled`/`completed`/`no_show`:
  - schedule: if `startsAt − 24h > now`, enqueue `kind=reminder`, `dedupe_key = appt:{id}:reminder:{startsAtUnix}`, `due_at = startsAt − 24h`
  - unschedule: `CancelPending("appt:{id}:reminder:")`
  - reschedule: unschedule, then schedule for the new start. Moving back to an original time conflicts with the existing (cancelled) row's dedupe key, so the scheduler **revives** a cancelled row with the same key (`status = pending`, attempts reset) through `INSERT … ON CONFLICT (dedupe_key) DO UPDATE SET status='pending' … WHERE notifications.status='cancelled'`. A key whose row was already **sent** is never revived, which guarantees at most one reminder per start time.
- **Send-time guard** (`ReminderRelevanceGuard`) runs in the dispatcher: the appointment is still `confirmed` and `starts_at` equals the key's timestamp. Otherwise the row becomes `cancelled`.
- **Cancellation endpoint:** hash the token, then look up `appointments` by `cancel_token_hash` with `IgnoreQueryFilters` (allow-listed). Set the tenant context from the row, then reload through the filtered context and apply `AppointmentLifecycle` with actor `patient` plus the cutoff rule from clinic settings. Set `cancel_token_used_at`. Run the event handlers (reminder unschedule, cancellation email `appt:{id}:cancelled`).
- **Token lifetime:** the token is valid until it is used or the appointment reaches a final state. The time cutoff is enforced per request.

## Risks / Trade-offs

- [The reminder's time snapshot is in the dedupe key, so two appointments can't collide] → Keys include the appointment id.
- [The patient cancels at the same moment staff confirm] → `xmin` concurrency makes one of them fail with 409, and the patient UI asks them to retry.
