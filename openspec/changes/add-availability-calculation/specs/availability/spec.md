# Spec Delta

## Purpose

Shows patients a clinic's public profile, bookable services and practitioners, and the appointment slots they can actually book, computed in the clinic's local time from schedules and booking rules.

## ADDED Requirements

### Requirement: Public clinic profile by slug
The system SHALL return an active clinic's public profile by slug: name, slug, address, contact phone, contact email, time zone and booking rules (lead time, horizon, slot interval). Unknown or inactive slugs SHALL return 404.

#### Scenario: Active clinic
- **WHEN** a visitor requests `/api/public/clinics/smile-dental`
- **THEN** the response is 200 with only the public profile fields

#### Scenario: Unknown slug
- **WHEN** a visitor requests a slug that does not exist or belongs to an inactive clinic
- **THEN** the response is 404 with code `clinic-not-found`

### Requirement: Public services and practitioners
The public service list SHALL contain only the clinic's active services that have at least one active practitioner assigned, with id, name, description and duration. The public practitioner list for a service SHALL contain only active practitioners assigned to it, with id, display name, title, specialization and bio. It SHALL NOT include email, phone or license number.

#### Scenario: Inactive items hidden
- **WHEN** a clinic has an inactive service and an inactive practitioner
- **THEN** neither appears in the public lists

#### Scenario: Private practitioner fields excluded
- **WHEN** a visitor lists practitioners for a service
- **THEN** no item contains email, phone or license number

#### Scenario: Another clinic's service under this slug
- **WHEN** a visitor lists practitioners at clinic A's slug using a service id of clinic B
- **THEN** the response is 404 with code `not-found`

### Requirement: Slots follow working hours and exceptions
Slots SHALL start on the clinic's slot interval grid in local time. A slot SHALL fit entirely within a working interval for that local date. `customHours` SHALL replace the regular hours for its date, and `unavailable` exceptions SHALL remove the time they cover.

#### Scenario: Slots inside working hours
- **WHEN** a practitioner works 09:00–12:00, the slot interval is 15 minutes and the service lasts 30 minutes
- **THEN** that day's slots start at 09:00, 09:15, … 11:30 local time and none starts after 11:30

#### Scenario: Lunch break respected
- **WHEN** hours are 09:00–12:00 and 13:00–17:00 and the service lasts 60 minutes
- **THEN** no slot starts at 11:15, 11:30 or 11:45, and a slot starts at 13:00

#### Scenario: Day off
- **WHEN** an `unavailable` whole-day exception covers a date
- **THEN** that date has no slots

#### Scenario: Partial unavailability
- **WHEN** an `unavailable` exception covers 14:00–16:00 on a date
- **THEN** no slot on that date overlaps 14:00–16:00

#### Scenario: Custom hours
- **WHEN** a date has `customHours` 08:00–11:00 while the regular hours are 09:00–17:00
- **THEN** that date's slots all fall within 08:00–11:00

### Requirement: Slots respect booking rules
Slots SHALL start no earlier than now plus the clinic's minimum lead time, and no later than the clinic's booking horizon. Inactive practitioners, inactive services and unassigned practitioner-service pairs SHALL have no slots.

#### Scenario: Minimum lead time
- **WHEN** it is 10:00 local time and the minimum lead time is 120 minutes
- **THEN** today's earliest offered slot starts at 12:00 or later

#### Scenario: Beyond horizon
- **WHEN** a visitor requests dates beyond the clinic's maximum advance days
- **THEN** those dates have no slots

#### Scenario: Practitioner does not offer the service
- **WHEN** availability is requested for a practitioner not assigned to the service
- **THEN** the response is 404 with code `not-found`

### Requirement: Time zone correctness
Slots SHALL be computed per clinic-local date and returned as UTC instants together with the clinic's time zone. Local times that don't exist because of a daylight-saving change SHALL NOT be offered. Ambiguous local times SHALL use the earlier offset.

#### Scenario: Manila clinic
- **WHEN** a clinic in `Asia/Manila` offers a 09:00 local slot on 2027-01-11
- **THEN** the slot's start is returned as `2027-01-11T01:00:00Z` with time zone `Asia/Manila`

#### Scenario: Daylight-saving gap
- **WHEN** a clinic in `America/New_York` works 01:00–04:00 on the spring-forward date
- **THEN** no slot starting between 02:00 and 02:59 local time is offered

### Requirement: Bounded availability queries
An availability request SHALL name a service, a practitioner and a local date range of at most 14 days. Public availability endpoints SHALL be rate-limited per client IP.

#### Scenario: Range too long
- **WHEN** a visitor requests availability for 20 days
- **THEN** the response is 400 with code `validation-failed`

#### Scenario: Excessive requests
- **WHEN** one IP exceeds the public read limit
- **THEN** further requests return 429 with code `rate-limited`
