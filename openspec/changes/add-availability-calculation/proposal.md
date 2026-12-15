# Proposal

## Why

Patients have to see which times they can actually book. The correct slots follow from the practitioner's weekly hours, exceptions, the service duration, the clinic's booking rules and its time zone. The public booking page also needs a safe, read-only view of the clinic, its services and its practitioners.

## What Changes

- A pure availability calculator: local working intervals, then exceptions applied, then a clinic-local slot grid, then service duration fit, lead time and horizon, with conversion to UTC and DST-safe rules.
- Public read endpoints under `/api/public/clinics/{slug}`: clinic profile, bookable services, practitioners for a service, and free slots for a date range (up to 14 days).
- Strict public projection: only public fields, only active clinics, services and practitioners, nothing from other clinics.
- `public-read` rate limiting.
- SPA: the first steps of the `/book/:slug` wizard (clinic header, service list, practitioner choice, date/slot picker shown in clinic time).

## Capabilities

### New Capabilities
- `availability`: What a patient can see before booking: a clinic's public profile, its bookable services and practitioners, and the free appointment slots computed from schedules and booking rules.

### Modified Capabilities
<!-- none -->

## Impact

- New Core module `Scheduling` (`AvailabilityCalculator`, `ClinicClock`). Busy intervals are supplied by the caller: none until add-public-booking provides appointments.
- New public endpoints; no new tables.
