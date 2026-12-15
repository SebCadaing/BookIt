# Proposal

## Why

Availability depends on when each practitioner works. Clinics need weekly hours that can differ by day and include breaks, and they need exceptions: days off, partial unavailability, and one-off custom hours. Without schedules, no slot can be offered.

## What Changes

- Weekly working hours per practitioner: any number of non-overlapping local-time intervals per weekday, replaced as a whole.
- Schedule exceptions: `unavailable` (one or more whole days, or a time window on each day in a range) and `customHours` (replaces regular hours on one date). Exceptions can be added, listed by date range and deleted.
- All times are clinic-local wall-clock times, interpreted in the clinic's time zone.
- Practitioner-role users can read their own schedule; owners and staff manage all schedules.
- SPA: weekly hours editor and exceptions list on the practitioner page.

## Capabilities

### New Capabilities
- `schedules`: Practitioners' recurring weekly working hours and date-specific exceptions in clinic-local time.

### Modified Capabilities
<!-- none -->

## Impact

- New tables `working_hours`, `schedule_exceptions`.
- New endpoints under `/api/app/practitioners/{id}/working-hours` and `/exceptions`.
- Conflict reporting for existing appointments is added later by add-appointment-management, once appointments exist.
