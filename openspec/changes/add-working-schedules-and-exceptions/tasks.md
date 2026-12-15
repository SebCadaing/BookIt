# Tasks

## 1. Domain rules (Core)

- [ ] 1.1 Write failing unit tests for `WeeklySchedule` validation (start < end, no overlaps per day, sorted output, empty days), then implement it
- [ ] 1.2 Write failing unit tests for `ScheduleException` validation (`unavailable` full-day vs window, `customHours` single date with required times, start ≤ end date), then implement it

## 2. Schema

- [ ] 2.1 Add the `WorkingHours` and `ScheduleException` entities and migration (CHECK constraints, composite practitioner FKs, indexes per database-design §3.8–3.9); verify via `pg_constraint`

## 3. API

- [ ] 3.1 Write failing tests for `GET/PUT …/working-hours` (lunch-break round trip, overlap 400 with the old schedule kept, end-before-start 400, staff can manage, practitioner can read own but not others' (404), practitioner can't write (403)); implement them with a transactional replace
- [ ] 3.2 Write failing tests for exceptions (create each kind, invalid `customHours` range, list by `from`/`to`, delete 204, role rules); implement the endpoints
- [ ] 3.3 Add schedule endpoints to the isolation matrix (foreign practitioner or exception id → 404, clinic B unchanged); verify the meta-test passes

## 4. Frontend

- [ ] 4.1 Write component tests for the weekly hours editor (add/remove intervals, client-side overlap message, server error display); implement it under `features/schedules`
- [ ] 4.2 Write component tests for the exceptions list and form (kind switch shows the right fields, delete confirmation); implement them
