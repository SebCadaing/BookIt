# Spec Delta

## Purpose

Lets a clinic define the services patients can book, each with a fixed duration, and control which practitioners provide each service.

## ADDED Requirements

### Requirement: Owners and staff manage services
Owners and staff SHALL be able to create and update services with a required name, an optional description and a duration between 5 and 480 minutes in multiples of 5. Service names SHALL be unique within a clinic, ignoring case. Updates SHALL require the current version.

#### Scenario: Create a service
- **WHEN** staff create "Teeth Cleaning" with a 45-minute duration
- **THEN** the response is 201 with the active service

#### Scenario: Invalid duration
- **WHEN** a service is submitted with a 7-minute duration
- **THEN** the response is 400 with code `validation-failed`

#### Scenario: Duplicate name in the same clinic
- **WHEN** staff create "teeth cleaning" while "Teeth Cleaning" exists in the same clinic
- **THEN** the response is 409 with code `name-taken`

#### Scenario: Same name in a different clinic
- **WHEN** clinic B creates "Teeth Cleaning" while clinic A already has it
- **THEN** the service is created for clinic B

### Requirement: Services are deactivated, not deleted
Services SHALL be deactivated and reactivated instead of deleted. Inactive services SHALL be hidden from public booking and excluded from listings unless `includeInactive=true`, and SHALL remain on existing appointments.

#### Scenario: Deactivated service disappears from booking
- **WHEN** staff deactivate a service
- **THEN** it is excluded from the default service listing but remains readable by id for clinic members

### Requirement: Practitioners are assigned to services
Owners and staff SHALL be able to set the complete list of services a practitioner provides. Every referenced service SHALL belong to the same clinic as the practitioner. Practitioner and service details SHALL show their assignments.

#### Scenario: Assign services
- **WHEN** staff set practitioner P's services to [Cleaning, Extraction]
- **THEN** P's detail lists exactly those two services and each service's detail lists P

#### Scenario: Assign another clinic's service
- **WHEN** staff of clinic A include a service id from clinic B in a practitioner's service list
- **THEN** the response is 404 with code `not-found` and the practitioner's assignments are unchanged

### Requirement: Services are isolated per clinic
Services and assignments SHALL be visible and changeable only within their clinic, and the database SHALL reject any assignment linking records of different clinics.

#### Scenario: Read another clinic's service
- **WHEN** a member of clinic A requests a service of clinic B by id
- **THEN** the response is 404 with code `not-found`

#### Scenario: Database rejects cross-clinic assignment
- **WHEN** an assignment row linking clinic A's practitioner to clinic B's service is inserted directly
- **THEN** the database raises a foreign-key violation
