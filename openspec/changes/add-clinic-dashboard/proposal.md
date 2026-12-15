# Proposal

## Why

Owners and staff need one screen that answers "what's happening today?": how many appointments are in each status, what's coming next, and which practitioners are working when. This change also completes the MVP user journey, so it carries the end-to-end test suite and the final security review.

## What Changes

- `GET /api/app/dashboard?date=` returns status counts for a clinic-local date, the next upcoming appointments, and per-practitioner working intervals, exceptions and appointments for that date. Practitioner-role users get only their own data.
- SPA dashboard page (default landing page for `/app`): status summary cards, upcoming list with quick actions, and a practitioner schedule strip linking to the calendar.
- Playwright end-to-end suite for the MVP journeys and a documented security review checklist.

## Capabilities

### New Capabilities
- `dashboard`: The clinic's daily overview: appointment status summaries, upcoming appointments and practitioner schedules for a chosen day.

### Modified Capabilities
<!-- none -->

## Impact

- New endpoint `/api/app/dashboard`; no new tables.
- New `e2e/` Playwright project and the compose `e2e` profile; CI `e2e` job.
- `docs/security-review.md` produced from the checklist.
