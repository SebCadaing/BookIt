# Spec Delta

## Purpose

Records when each practitioner is available to see patients: recurring weekly hours plus date-specific days off and custom hours, all in the clinic's local time.

## ADDED Requirements

### Requirement: Weekly working hours per practitioner
Owners and staff SHALL be able to replace a practitioner's weekly schedule with zero or more local-time intervals per weekday. Within one day, intervals SHALL have a start before the end and SHALL NOT overlap. Overnight intervals SHALL NOT be allowed.

#### Scenario: Day with a lunch break
- **WHEN** staff set Monday to 09:00–12:00 and 13:00–17:00
- **THEN** reading the schedule returns exactly those two Monday intervals

#### Scenario: Overlapping intervals rejected
- **WHEN** staff set Tuesday to 09:00–12:00 and 11:00–14:00
- **THEN** the response is 400 with code `validation-failed` and the previous schedule is unchanged

#### Scenario: End before start rejected
- **WHEN** staff submit an interval from 17:00 to 09:00
- **THEN** the response is 400 with code `validation-failed`

#### Scenario: Day without intervals
- **WHEN** a weekday has no intervals
- **THEN** the practitioner is treated as not working that weekday

### Requirement: Schedule exceptions
Owners and staff SHALL be able to add exceptions for a practitioner. An `unavailable` exception covers whole days in an inclusive date range, or a time window repeated on each date in that range. A `customHours` exception sets the hours for a single date, replacing the regular hours. Exceptions SHALL be listable by date range and deletable.

#### Scenario: Whole-day leave
- **WHEN** staff add an `unavailable` exception from 2027-01-10 to 2027-01-12 without times
- **THEN** listing exceptions for January 2027 returns it

#### Scenario: Partial unavailability
- **WHEN** staff add an `unavailable` exception on 2027-01-15 from 14:00 to 16:00
- **THEN** the exception is stored with that window

#### Scenario: Custom hours on a single date
- **WHEN** staff add `customHours` for 2027-01-16 from 08:00 to 11:00
- **THEN** the exception is stored and applies to that date only

#### Scenario: Custom hours spanning several dates rejected
- **WHEN** staff add `customHours` with different start and end dates
- **THEN** the response is 400 with code `validation-failed`

#### Scenario: Delete an exception
- **WHEN** staff delete an existing exception
- **THEN** the response is 204 and it no longer appears in listings

### Requirement: Schedules use clinic-local time
Working hours and exceptions SHALL be clinic-local dates and wall-clock times in the clinic's time zone, and SHALL be returned exactly as entered, without conversion.

#### Scenario: Round trip of local times
- **WHEN** a clinic in `Asia/Manila` sets 09:00–17:00 and reads it back
- **THEN** the returned interval is 09:00–17:00

### Requirement: Schedule access by role and clinic
Owners and staff SHALL read and manage all practitioners' schedules in their clinic. Practitioner-role users SHALL read only their own schedule and SHALL NOT change any schedule. Schedules of another clinic's practitioners SHALL behave as non-existent.

#### Scenario: Practitioner reads own schedule
- **WHEN** a practitioner-role user reads their own working hours
- **THEN** the response is 200

#### Scenario: Practitioner reads a colleague's schedule
- **WHEN** a practitioner-role user reads another practitioner's working hours in the same clinic
- **THEN** the response is 404 with code `not-found`

#### Scenario: Another clinic's practitioner
- **WHEN** staff of clinic A set working hours for a practitioner of clinic B
- **THEN** the response is 404 and clinic B's schedule is unchanged
