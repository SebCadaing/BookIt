# Tasks

## 1. Lifecycle (Core)

- [ ] 1.1 Write a failing table-driven test of the full 5×5 transition matrix plus time rules for `completed`/`no_show`; implement `AppointmentLifecycle`

## 2. Status changes

- [ ] 2.1 Write failing tests for `POST …/{id}/status` (each allowed transition, invalid transitions 409, complete-before-start 409, stale version 409, history with user, practitioner-role 403); implement the handler with domain events and the `xmin` concurrency mapping
- [ ] 2.2 Write failing tests for the emails (staff confirm → one `booking_confirmed`; clinic cancel → one `booking_cancelled` with reason; no email for completed/no-show); implement the event handlers and templates
- [ ] 2.3 Write a failing test that `no_show` and `cancelled` free the slot in availability; verify

## 3. Reschedule and staff booking

- [ ] 3.1 Write failing tests for reschedule (free slot 200 + email, overlap 409 with original kept, final-state 409, change of practitioner must offer the service, cross-clinic practitioner 404, outside hours 422); implement it with `SlotValidationMode.Staff`
- [ ] 3.2 Write failing tests for `POST /api/app/appointments` (walk-in within the lead time succeeds, overlap 409, source `staff`, email only if provided, cross-clinic ids 404); implement it, reusing the booking insert path

## 4. Reading appointments

- [ ] 4.1 Write failing tests for the day calendar (Manila local-day UTC bounds, practitioner filter, ordering, practitioner role forced to own); implement it
- [ ] 4.2 Write failing tests for the paginated list (date range, status, practitioner, search by name/email/phone digits) and the detail (history, notification statuses, colleague's appointment 404 for practitioners); implement them
- [ ] 4.3 Add all appointment endpoints to the isolation matrix and the role matrix; verify the meta-test passes

## 5. Schedules and practitioners integration

- [ ] 5.1 Write failing tests for `conflictingAppointments` on working-hours replace and exception create; implement the conflict query
- [ ] 5.2 Extend the practitioner deactivation test to a real `futureAppointmentCount`; implement the count

## 6. Frontend

- [ ] 6.1 Write component tests for the day calendar (placement by local time and duration, practitioner columns, date navigation, practitioner role sees one column); implement it under `features/appointments`
- [ ] 6.2 Write tests for the appointment drawer (only valid actions enabled, reason prompt on cancel, conflict message on 409 with refetch); implement it
- [ ] 6.3 Write tests for the list view filters and pagination, and for the staff booking form (slot picker in staff mode); implement them
- [ ] 6.4 Write tests that schedule editors show returned conflicting appointments; implement the warning panel
