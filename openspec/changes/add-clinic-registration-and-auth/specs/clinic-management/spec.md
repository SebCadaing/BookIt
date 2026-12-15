# Spec Delta

## Purpose

Lets clinic owners maintain their clinic's public profile, URL slug, time zone and booking settings.

## ADDED Requirements

### Requirement: Unique, URL-safe clinic slug
Each clinic SHALL have a unique slug of 3–63 characters: lowercase letters, digits and inner hyphens. Reserved words SHALL be refused. If none is supplied at registration, the slug SHALL be derived from the clinic name and made unique.

#### Scenario: Slug derived from name
- **WHEN** an owner registers "Smile Dental Clinic" without a slug
- **THEN** the clinic slug is `smile-dental-clinic`, or that value plus a numeric suffix if it is taken

#### Scenario: Requested slug already taken
- **WHEN** an owner registers with a slug another clinic already uses
- **THEN** the response is 409 with code `slug-taken`

#### Scenario: Reserved slug
- **WHEN** an owner registers with the slug `admin`
- **THEN** the response is 400 with code `validation-failed`

### Requirement: Clinic time zone
Each clinic SHALL have an IANA time zone, defaulting to `Asia/Manila`. Unknown zone identifiers SHALL be rejected.

#### Scenario: Default time zone
- **WHEN** a clinic is registered without a time zone
- **THEN** its time zone is `Asia/Manila`

#### Scenario: Invalid time zone
- **WHEN** an owner sets the time zone to `Mars/Olympus`
- **THEN** the response is 400 with code `validation-failed`

### Requirement: Owners manage clinic profile and booking settings
Owners SHALL be able to update the clinic name, contact email, contact phone, address, time zone, auto-confirm setting, slot interval, minimum lead time, maximum advance days and patient cancellation cutoff. All clinic members SHALL be able to read them. Updates SHALL require the current version.

#### Scenario: Owner updates settings
- **WHEN** an owner submits valid settings with the current version
- **THEN** the response is 200 with the new values and a new version

#### Scenario: Stale version
- **WHEN** an owner submits settings with an outdated version
- **THEN** the response is 409 with code `concurrency-conflict` and nothing changes

#### Scenario: Out-of-range setting
- **WHEN** an owner sets the slot interval to 7 minutes
- **THEN** the response is 400 with code `validation-failed`

#### Scenario: Members of another clinic cannot read settings
- **WHEN** a member of clinic B calls `GET /api/app/clinic`
- **THEN** they receive clinic B's settings and never clinic A's

### Requirement: Default booking settings
A new clinic SHALL start with auto-confirm enabled, a 15-minute slot interval, a 120-minute minimum lead time, a 60-day booking horizon and a 120-minute patient cancellation cutoff.

#### Scenario: Defaults after registration
- **WHEN** an owner registers a clinic and reads its settings
- **THEN** the settings show the default values
