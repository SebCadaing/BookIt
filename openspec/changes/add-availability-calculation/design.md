# Design

## Context

Uses schedules (add-working-schedules-and-exceptions), services and assignments (add-service-catalog), and clinic settings and time zone (add-clinic-registration-and-auth). The time-zone rules are in architecture-design §8.

## Goals / Non-Goals

**Goals:**
- Keep all slot logic in `ClinicBooking.Core` as a pure function, exhaustively unit-tested.
- Reuse the same function to validate a requested slot at booking time (add-public-booking).

**Non-Goals:**
- Subtracting existing appointments (the caller supplies busy intervals; wired up in add-public-booking).
- "Any practitioner" search.

## Decisions

- **Signature:** `AvailabilityCalculator.Compute(AvailabilityInput) → IReadOnlyList<DaySlots>`. The input holds the clinic zone, slot interval, lead time, horizon, `now` (UTC), the local date range, weekly intervals, exceptions, service duration, and busy UTC intervals. `IsSlotBookable(input, startUtc)` reuses the same rules for a single candidate.
- **Algorithm per local date:**
  1. Base intervals = `customHours` for the date if present, otherwise the weekday intervals.
  2. Subtract `unavailable` windows (whole day = everything).
  3. For each interval, walk a local grid aligned to the clinic interval (minute-of-day % interval == 0), convert each candidate local start to UTC with `ClinicClock`, and skip invalid local times.
  4. Keep candidates where `[start, start + duration)` stays inside the interval (checked in UTC, to stay correct across DST), `start ≥ now + leadTime`, the local date ≤ today + horizon, and nothing overlaps busy intervals.
- **`ClinicClock`** wraps `TimeZoneInfo`: `ToUtc(LocalDate, LocalTime)` returns null for invalid times and the earlier offset for ambiguous ones; `Today(nowUtc)` gives the local date.
- **Public endpoints** use a `PublicClinicResolver` (slug → active clinic id; an allow-listed tenant resolution path) that sets `ITenantContext`, so all later queries use normal tenant filters. Responses are dedicated public DTOs, never shared with app DTOs, and a JSON-shape test protects them.
- **Performance:** a 14-day window per practitioner reads its hours, its exceptions in range, and (later) appointments in range via `ix_appointments_practitioner_starts`. That's three small queries; no caching in the MVP.

## Risks / Trade-offs

- [Grid alignment vs. interval start: 09:10 start hours with a 15-minute grid yield a first slot of 09:15] → This is documented, intended behaviour and visible to staff in the UI hint.
- [Clinic on a DST zone] → Covered by unit tests. The default zone has no DST.
