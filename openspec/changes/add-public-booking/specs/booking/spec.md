# Spec Delta

## Purpose

Lets a patient book an appointment from a clinic's public page, guarantees each practitioner time slot goes to at most one patient, and confirms the outcome to the patient.

## ADDED Requirements

### Requirement: Patients book an offered slot
A visitor SHALL be able to book a service with a practitioner at a start time by giving name, email, phone, optional notes, explicit consent and a passing human-verification token. The end time SHALL be the start plus the service's current duration. Status SHALL be `confirmed` if the clinic auto-confirms bookings, otherwise `pending`.

#### Scenario: Booking at an auto-confirm clinic
- **WHEN** a visitor books an offered slot at a clinic with auto-confirm enabled
- **THEN** the response is 201 with status `confirmed`, start and end times, time zone, and the clinic, service and practitioner names

#### Scenario: Booking at a clinic that reviews bookings
- **WHEN** a visitor books an offered slot at a clinic with auto-confirm disabled
- **THEN** the response is 201 with status `pending`

#### Scenario: Consent missing
- **WHEN** a visitor submits a booking without consent
- **THEN** the response is 400 with code `validation-failed` and no appointment is created

#### Scenario: Human verification fails
- **WHEN** the human-verification token is rejected
- **THEN** the response is 400 with code `human-verification-failed` and no appointment is created

### Requirement: Booking re-validates the slot
The system SHALL reject a booking whose start time isn't bookable under the current schedule and rules (outside working hours, inside an exception, off the slot grid, earlier than the lead time or beyond the horizon) with 422 `slot-not-bookable`, even if the slot was offered earlier.

#### Scenario: Schedule changed after the slot was shown
- **WHEN** staff add a day off after a patient loaded the slots and the patient then books a slot on that day
- **THEN** the response is 422 with code `slot-not-bookable`

#### Scenario: Off-grid start time
- **WHEN** a booking requests 09:07 at a clinic with a 15-minute grid
- **THEN** the response is 422 with code `slot-not-bookable`

### Requirement: The database guarantees no overlapping appointments
The database SHALL prevent two `pending` or `confirmed` appointments of the same practitioner from overlapping in time, including partial overlaps. Adjacent appointments SHALL be allowed. A rejected booking SHALL return 409 `slot-unavailable`.

#### Scenario: Simultaneous bookings for the same slot
- **WHEN** 20 visitors submit bookings for the same practitioner and start time at the same moment
- **THEN** exactly one receives 201, the others receive 409 with code `slot-unavailable`, and one active appointment exists

#### Scenario: Partial overlap
- **WHEN** a 09:00–09:30 appointment exists and a booking for 09:15–09:45 with the same practitioner is submitted
- **THEN** the response is 409 with code `slot-unavailable`

#### Scenario: Back-to-back appointments
- **WHEN** a 09:00–09:30 appointment exists and a booking for 09:30–10:00 with the same practitioner is submitted
- **THEN** the booking succeeds

#### Scenario: Same time with different practitioners
- **WHEN** two bookings for the same time are made with different practitioners
- **THEN** both succeed

### Requirement: Booked time disappears from availability
Times covered by `pending` or `confirmed` appointments SHALL NOT be offered as slots. Times freed by cancellation SHALL be offered again if otherwise bookable.

#### Scenario: Slot taken
- **WHEN** a slot is booked and availability for that date is requested again
- **THEN** no offered slot overlaps the booked appointment

### Requirement: Appointment length is fixed at booking time
An appointment's duration SHALL be fixed when it is created. Later changes to the service's duration SHALL NOT move or resize it.

#### Scenario: Service duration edited after booking
- **WHEN** a service's duration changes from 30 to 60 minutes after an appointment for it was booked
- **THEN** the appointment keeps its original start and end times

### Requirement: Duplicate submissions are idempotent
Bookings SHALL carry an idempotency key. Repeating a request with the same key and the same content SHALL return the original result without creating another appointment. The same key with different content SHALL return 422 `idempotency-key-reused`.

#### Scenario: Double-click resubmission
- **WHEN** the same booking request with the same idempotency key is sent twice, even concurrently
- **THEN** both responses are 201 with the same appointment id and only one appointment exists

#### Scenario: Key reused with different content
- **WHEN** a request reuses an idempotency key with a different start time
- **THEN** the response is 422 with code `idempotency-key-reused`

### Requirement: Booking abuse limits
A patient email SHALL hold at most 3 upcoming `pending` or `confirmed` appointments per clinic. Further bookings SHALL return 422 `booking-limit-reached`. Booking requests SHALL be rate-limited per client IP.

#### Scenario: Fourth upcoming booking
- **WHEN** an email with 3 upcoming active appointments at a clinic books another one there
- **THEN** the response is 422 with code `booking-limit-reached`

#### Scenario: Rate limit
- **WHEN** one IP submits more booking requests than the per-minute limit
- **THEN** excess requests return 429 with code `rate-limited`

### Requirement: Patient is notified of the booking outcome
A successful booking SHALL queue one email to the patient, as part of the same transaction: a confirmation for `confirmed` bookings, or a "request received" message for `pending` bookings. The email SHALL show the clinic, service, practitioner, local date and time with time zone, the clinic address, and a private cancellation link. The API response SHALL NOT contain the cancellation link.

#### Scenario: Confirmation email
- **WHEN** a booking is confirmed automatically
- **THEN** one confirmation email is delivered to the patient with the local appointment time and a cancellation link

#### Scenario: Pending email
- **WHEN** a booking is created as pending
- **THEN** one "request received" email is delivered and no confirmation email is sent

#### Scenario: Response has no cancel link
- **WHEN** a booking succeeds
- **THEN** the response body contains no cancellation token or link

### Requirement: Public booking cannot reach another clinic
Bookings SHALL reference only the clinic's own active services and practitioners. Identifiers from another clinic SHALL return 404 without creating anything.

#### Scenario: Another clinic's practitioner
- **WHEN** a visitor books at clinic A's slug with a practitioner id from clinic B
- **THEN** the response is 404 with code `not-found` and no appointment exists in either clinic

### Requirement: Status history is recorded
Creating an appointment SHALL record an initial status-history entry with the new status, the actor `patient` and the time.

#### Scenario: Initial history entry
- **WHEN** a patient books an appointment that is auto-confirmed
- **THEN** its history has one entry to `confirmed` by `patient`
