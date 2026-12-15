# Spec Delta

## Purpose

Gives clinic users a daily overview of appointment status counts, upcoming appointments and practitioner schedules, scoped to their clinic and role.

## ADDED Requirements

### Requirement: Daily status summary
For a clinic-local date (default today), the dashboard SHALL report the number of appointments in each status (`pending`, `confirmed`, `completed`, `cancelled`, `no_show`) that start on that date.

#### Scenario: Counts for today
- **WHEN** today has 3 confirmed, 1 pending and 1 cancelled appointment and staff open the dashboard
- **THEN** the counts are confirmed 3, pending 1, cancelled 1, completed 0, no_show 0

#### Scenario: Local date boundaries
- **WHEN** a Manila clinic has an appointment at 2027-01-11T15:30Z, which is 23:30 local time on 2027-01-11
- **THEN** it is counted on 2027-01-11, not 2027-01-12

### Requirement: Upcoming appointments
The dashboard SHALL list up to 10 `pending` or `confirmed` appointments starting from the current time, ordered by start, with the same details as the calendar.

#### Scenario: Next appointments
- **WHEN** staff open the dashboard at 10:00 with appointments at 09:00, 11:00 and 14:00 today
- **THEN** the upcoming list starts with the 11:00 appointment and excludes the 09:00 one

### Requirement: Practitioner schedules for the day
For the chosen date, the dashboard SHALL show each active practitioner's effective working intervals (after exceptions) and their appointments.

#### Scenario: Practitioner on leave
- **WHEN** a practitioner has a whole-day `unavailable` exception on the chosen date
- **THEN** their entry shows no working intervals and lists the exception

### Requirement: Dashboard scope by role and clinic
Owners and staff SHALL see the whole clinic. Practitioner-role users SHALL see only their own counts, appointments and schedule. No dashboard data SHALL ever include another clinic's records.

#### Scenario: Practitioner dashboard
- **WHEN** a practitioner-role user opens the dashboard
- **THEN** the counts, upcoming list and schedules include only their own appointments

#### Scenario: Two clinics with appointments the same day
- **WHEN** clinics A and B both have appointments today and a member of clinic A opens the dashboard
- **THEN** no count, appointment or practitioner from clinic B is included
