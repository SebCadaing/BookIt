# Spec Delta

## ADDED Requirements

### Requirement: Schedule changes report conflicting appointments
Replacing working hours or adding an exception SHALL NOT cancel or move existing appointments. The response SHALL list future `pending` or `confirmed` appointments of that practitioner that now fall outside working hours or inside an `unavailable` exception.

#### Scenario: Day off over an existing appointment
- **WHEN** staff add an `unavailable` exception on a date where the practitioner has a confirmed appointment
- **THEN** the response is 201, the appointment is unchanged, and it appears in `conflictingAppointments`

#### Scenario: Hours reduced
- **WHEN** staff shorten Monday hours to end at 12:00 while a confirmed appointment exists at 15:00 next Monday
- **THEN** the response lists that appointment in `conflictingAppointments`
