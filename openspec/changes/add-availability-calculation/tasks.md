# Tasks

## 1. Clock and calculator (Core)

- [ ] 1.1 Write failing unit tests for `ClinicClock` (Manila conversions; New York spring-forward gap returns null; fall-back ambiguity picks the earlier offset; local "today"), then implement it
- [ ] 1.2 Write failing table-driven tests for `AvailabilityCalculator` covering grid alignment, duration fit, lunch break, whole-day and partial `unavailable`, `customHours`, lead time, horizon, busy intervals and back-to-back adjacency; implement `Compute`
- [ ] 1.3 Write failing tests for `IsSlotBookable` (on-grid valid, off-grid, outside hours, too soon, too far, overlapping busy), then implement it on top of the same rules

## 2. Public read API

- [ ] 2.1 Write failing tests for `GET /api/public/clinics/{slug}` (active 200 with exact public field set, unknown or inactive 404 `clinic-not-found`); implement `PublicClinicResolver` and the endpoint
- [ ] 2.2 Write failing tests for public services and practitioners (inactive hidden, services without active practitioners hidden, private fields absent, foreign service id 404); implement the endpoints and public DTOs
- [ ] 2.3 Write failing tests for `GET …/availability` (Manila UTC output, 14-day limit 400, unassigned pair 404, foreign practitioner 404, inactive practitioner 404); implement the endpoint calling the calculator
- [ ] 2.4 Add the `public-read` rate-limit policy with a test for 429; add all public endpoints to the isolation matrix (clinic A slug + clinic B ids → 404)

## 3. Frontend

- [ ] 3.1 Write component tests (MSW) for the booking wizard's first steps: clinic header, service list, practitioner list, date navigation and slot grid rendered in the clinic zone under `TZ=UTC` and `TZ=America/New_York`; implement them under `features/booking`
- [ ] 3.2 Write tests for the empty states (no services, no slots in range, clinic not found); implement them
