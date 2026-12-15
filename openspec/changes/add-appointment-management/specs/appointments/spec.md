# Spec Delta

## Purpose

Lets clinic users see, create and manage appointments through a defined lifecycle, with each clinic seeing only its own appointments and practitioners seeing only theirs.

## ADDED Requirements

### Requirement: Appointment lifecycle
Status changes SHALL follow only these transitions: `pending` → `confirmed` or `cancelled`; `confirmed` → `completed`, `cancelled` or `no_show`. `completed` and `no_show` SHALL be allowed only once the start time has passed. `completed`, `cancelled` and `no_show` SHALL be final. Any other change SHALL return 409 `invalid-status-transition`.

#### Scenario: Confirm a pending appointment
- **WHEN** staff change a pending appointment to `confirmed`
- **THEN** the response is 200 with status `confirmed`

#### Scenario: Complete before start
- **WHEN** staff mark a confirmed appointment `completed` before its start time
- **THEN** the response is 409 with code `invalid-status-transition`

#### Scenario: Final state cannot change
- **WHEN** staff change a cancelled appointment to `confirmed`
- **THEN** the response is 409 with code `invalid-status-transition`

#### Scenario: No-show after start
- **WHEN** staff mark a confirmed appointment `no_show` after its start time
- **THEN** the response is 200 with status `no_show` and the time is free in availability

### Requirement: Status changes are recorded and concurrency-safe
Every status change and reschedule SHALL require the appointment's current version and SHALL record a history entry with the old status, new status, acting user and time. A stale version SHALL return 409 `concurrency-conflict` without changes.

#### Scenario: Two staff act at once
- **WHEN** two staff members submit different status changes using the same version
- **THEN** one succeeds and the other receives 409 with code `concurrency-conflict`

#### Scenario: History recorded
- **WHEN** staff confirm and later complete an appointment
- **THEN** the detail shows history entries for each change with the acting user

### Requirement: Patient is told about clinic actions
Confirming a pending appointment SHALL queue a confirmation email. Cancellation by the clinic SHALL queue a cancellation email that includes the reason if given. Rescheduling SHALL queue an email with the new local date and time. Each email SHALL be queued once per change.

#### Scenario: Clinic cancels
- **WHEN** staff cancel a confirmed appointment with reason "Doctor unavailable"
- **THEN** one cancellation email containing the reason is delivered to the patient

#### Scenario: Pending confirmed by staff
- **WHEN** staff confirm a pending appointment
- **THEN** one confirmation email is delivered to the patient

### Requirement: Staff reschedule appointments
Owners and staff SHALL be able to move a `pending` or `confirmed` appointment to a new start time, optionally with another practitioner who offers the service, keeping its duration. Working-hour rules SHALL apply; the patient lead time SHALL NOT. Overlaps SHALL return 409 `slot-unavailable` and leave the appointment unchanged.

#### Scenario: Reschedule to a free slot
- **WHEN** staff move a confirmed 10:00 appointment to 14:00 the same day, where the practitioner is free
- **THEN** the response is 200 with the new times and a reschedule email is queued

#### Scenario: Reschedule into a taken slot
- **WHEN** staff move an appointment to a time overlapping another active appointment of that practitioner
- **THEN** the response is 409 with code `slot-unavailable` and the original times are kept

#### Scenario: Reschedule a final appointment
- **WHEN** staff try to reschedule a completed appointment
- **THEN** the response is 409 with code `invalid-status-transition`

### Requirement: Staff create appointments
Owners and staff SHALL be able to book an appointment for a patient by phone or walk-in, as `confirmed` or `pending`. Working hours and the overlap guarantee SHALL apply. Human verification, lead time and the per-email cap SHALL NOT apply. The appointment SHALL be marked as staff-created and the patient SHALL receive the matching email if an email is given.

#### Scenario: Walk-in booking
- **WHEN** staff create a confirmed appointment in a free slot starting in 30 minutes
- **THEN** the response is 201 with source `staff`

#### Scenario: Staff booking overlaps
- **WHEN** staff create an appointment overlapping an active one of the same practitioner
- **THEN** the response is 409 with code `slot-unavailable`

### Requirement: Daily calendar and appointment list
Clinic members SHALL see the appointments of a clinic-local date ordered by start, optionally filtered by practitioner. Each appointment SHALL show patient name and contact, practitioner, service, status, and start and end. Members SHALL also have a paginated list filtered by date range, status, practitioner and a patient search term, and a detail view with status history and notification delivery statuses.

#### Scenario: Day view uses clinic local date
- **WHEN** a Manila clinic requests the calendar for 2027-01-11
- **THEN** it contains appointments starting from 2027-01-10T16:00Z up to but not including 2027-01-11T16:00Z

#### Scenario: Search by patient
- **WHEN** staff search the list for "dela cruz"
- **THEN** only appointments whose patient name, email or phone matches are returned

#### Scenario: Notification status visible
- **WHEN** a confirmation email for an appointment failed permanently
- **THEN** the appointment detail shows that notification as `failed`

### Requirement: Practitioners see only their own appointments
Practitioner-role users SHALL see only appointments assigned to them in the calendar, list and detail, and SHALL NOT create, change or reschedule appointments. Others' appointments SHALL appear non-existent to them.

#### Scenario: Practitioner calendar
- **WHEN** a practitioner-role user requests the day calendar without a filter
- **THEN** only their own appointments are returned

#### Scenario: Colleague's appointment
- **WHEN** a practitioner-role user opens a colleague's appointment by id
- **THEN** the response is 404 with code `not-found`

#### Scenario: Practitioner cannot change status
- **WHEN** a practitioner-role user tries to change an appointment's status
- **THEN** the response is 403 with code `forbidden`

### Requirement: Appointments are isolated per clinic
Appointment reads, changes, reschedules and staff bookings SHALL be limited to the caller's clinic. Identifiers from another clinic SHALL return 404 and change nothing.

#### Scenario: Change another clinic's appointment
- **WHEN** staff of clinic A change the status of an appointment id of clinic B
- **THEN** the response is 404 and the clinic B appointment is unchanged

#### Scenario: Staff booking with another clinic's practitioner
- **WHEN** staff of clinic A create an appointment using a practitioner id of clinic B
- **THEN** the response is 404 and no appointment is created

### Requirement: Deactivation reports future appointments
Deactivating a practitioner SHALL report the number of their future `pending` or `confirmed` appointments, and SHALL leave those appointments unchanged.

#### Scenario: Count reported
- **WHEN** a practitioner with 2 future confirmed appointments is deactivated
- **THEN** the response reports `futureAppointmentCount` 2
