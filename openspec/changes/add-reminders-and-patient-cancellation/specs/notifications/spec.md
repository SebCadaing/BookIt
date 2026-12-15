# Spec Delta

## ADDED Requirements

### Requirement: Reminder 24 hours before confirmed appointments
When an appointment becomes `confirmed`, the system SHALL schedule one email reminder due 24 hours before its start. If the start is less than 24 hours away, no reminder SHALL be scheduled. Pending appointments SHALL NOT get reminders until confirmed.

#### Scenario: Reminder scheduled at booking
- **WHEN** a patient books an auto-confirmed appointment starting in 3 days
- **THEN** a reminder is scheduled for exactly 24 hours before the start

#### Scenario: Booked less than 24 hours ahead
- **WHEN** an appointment is confirmed 10 hours before it starts
- **THEN** no reminder is scheduled

#### Scenario: Pending then confirmed
- **WHEN** a pending appointment starting in 2 days is confirmed by staff
- **THEN** a reminder is scheduled at that moment for 24 hours before the start

#### Scenario: Reminder content
- **WHEN** a reminder is delivered
- **THEN** it shows the clinic, service, practitioner, local date and time with time zone, clinic address and the cancellation link

### Requirement: Reminders stay consistent with appointment changes
Cancellation and final statuses SHALL cancel pending reminders. Rescheduling a confirmed appointment SHALL cancel the old reminder and schedule one for the new start under the same 24-hour rule. Before sending, the system SHALL verify the appointment is still confirmed with the same start; otherwise the reminder SHALL be cancelled instead of sent.

#### Scenario: Cancelled before the reminder
- **WHEN** a confirmed appointment is cancelled before its reminder is due
- **THEN** the reminder is never sent

#### Scenario: Rescheduled appointment
- **WHEN** a confirmed appointment is moved from Monday 10:00 to Wednesday 15:00
- **THEN** the patient receives exactly one reminder, due Tuesday 15:00, and none for Monday

#### Scenario: Stale reminder guard
- **WHEN** a reminder becomes due but its appointment's start time no longer matches
- **THEN** the reminder is marked `cancelled` and not sent

### Requirement: At most one reminder per appointment start
The system SHALL send at most one reminder for a given appointment and start time, regardless of retries, restarts, repeated confirmations or parallel dispatchers.

#### Scenario: Restart around due time
- **WHEN** the application restarts just before and after a reminder's due time
- **THEN** the patient receives exactly one reminder

#### Scenario: Reschedule there and back
- **WHEN** an appointment is moved to a new time and then back to its original time before either reminder is sent
- **THEN** exactly one reminder is pending, for the original time
