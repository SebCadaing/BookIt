# Spec Delta

## Purpose

Lets a clinic maintain the practitioners patients can book with, separating publicly visible profile details from private professional and contact details.

## ADDED Requirements

### Requirement: Owners and staff manage practitioners
Owners and staff SHALL be able to create and update practitioners with a required display name and optional title, specialization, bio, email, phone and license number. Updates SHALL require the current version. Practitioner-role users SHALL NOT be able to create or edit practitioners.

#### Scenario: Staff creates a practitioner
- **WHEN** a staff member submits a practitioner with display name "Dr. Maria Reyes" and title "Dentist"
- **THEN** the response is 201 with the new practitioner, active by default

#### Scenario: Missing display name
- **WHEN** a practitioner is submitted without a display name
- **THEN** the response is 400 with code `validation-failed`

#### Scenario: Practitioner user cannot edit
- **WHEN** a practitioner-role user tries to update a practitioner
- **THEN** the response is 403 with code `forbidden`

#### Scenario: Stale update
- **WHEN** an update is submitted with an outdated version
- **THEN** the response is 409 with code `concurrency-conflict`

### Requirement: Practitioners are deactivated, not deleted
Practitioners SHALL be deactivated and reactivated instead of deleted. A deactivated practitioner SHALL stay visible to clinic users, SHALL disappear from public booking, and SHALL keep existing appointments. Deactivation SHALL report how many future active appointments the practitioner still has.

#### Scenario: Deactivate with future appointments
- **WHEN** staff deactivate a practitioner who has 3 future pending or confirmed appointments
- **THEN** the response is 200 with the practitioner inactive and `futureAppointmentCount` equal to 3, and those appointments are unchanged

#### Scenario: Inactive practitioners hidden by default
- **WHEN** staff list practitioners without `includeInactive=true`
- **THEN** only active practitioners are returned

### Requirement: Practitioner listing and detail
Clinic members SHALL be able to list practitioners with pagination and view a practitioner's details, including the services assigned to them.

#### Scenario: Paginated list
- **WHEN** a clinic with 30 practitioners is listed with `pageSize=25`
- **THEN** the first page contains 25 items and `totalCount` is 30

### Requirement: Practitioners belong to exactly one clinic
Practitioners SHALL be visible and changeable only within their own clinic. Any reference to another clinic's practitioner SHALL behave as non-existent.

#### Scenario: Reading another clinic's practitioner
- **WHEN** a member of clinic A requests a practitioner of clinic B by id
- **THEN** the response is 404 with code `not-found`

#### Scenario: Deactivating another clinic's practitioner
- **WHEN** an owner of clinic A deactivates a practitioner id from clinic B
- **THEN** the response is 404 and the practitioner of clinic B stays active

### Requirement: Private practitioner details are never public
A practitioner's email, phone and license number SHALL be visible only to members of the practitioner's clinic, and never on public endpoints.

#### Scenario: Private fields for members only
- **WHEN** a staff member views a practitioner's detail
- **THEN** email, phone and license number are included
