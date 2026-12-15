# Proposal

## Why

Appointments are booked with a specific dentist or doctor, so clinics must first record their practitioners. Practitioners are also the anchor for working schedules, service assignments, the double-booking constraint and practitioner logins.

## What Changes

- Tenant-owned `practitioners` with public profile fields (display name, title, specialization, bio) and private fields (email, phone, license number).
- Endpoints for owners and staff to list, view, create, update, deactivate and reactivate practitioners. Practitioners are deactivated, never hard-deleted.
- Composite-key relationships so later tables (memberships, services, schedules, appointments) can reference practitioners only within the same clinic.
- SPA: practitioner list and form pages.

## Capabilities

### New Capabilities
- `practitioners`: The clinic's roster of dentists and doctors, with their public profile and private professional details.

### Modified Capabilities
<!-- none -->

## Impact

- New table `practitioners`; composite FK from `memberships.practitioner_id` added.
- New endpoints under `/api/app/practitioners`, added to the isolation matrix.
