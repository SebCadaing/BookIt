# Proposal

## Why

Patients book a service (a cleaning, a consultation), and the service's duration determines how long the practitioner is occupied. Clinics need to define their services and choose which practitioners offer each one before availability or booking can work.

## What Changes

- Tenant-owned `services` with name, description and duration (5–480 minutes in 5-minute steps), unique name per clinic, and deactivation instead of deletion.
- Assignment of services to practitioners (`practitioner_services`), with database-enforced same-clinic references.
- Endpoints for owners and staff to manage services and assignments. All members can read them.
- SPA: services list and form; service assignment on the practitioner page.

## Capabilities

### New Capabilities
- `services`: The clinic's catalog of bookable services, their durations, and which practitioners provide each one.

### Modified Capabilities
<!-- none -->

## Impact

- New tables `services`, `practitioner_services`.
- New endpoints `/api/app/services/*` and `PUT /api/app/practitioners/{id}/services`; practitioner and service detail responses gain `serviceIds` and `practitionerIds`.
