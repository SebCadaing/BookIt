# Proposal

## Why

This is the core of the product: a patient picks a slot and gets a guaranteed appointment, even when several patients try for the same time at once. Booking has to be correct under concurrency, enforced by the database, resistant to abuse, and followed by a confirmation email.

## What Changes

- `appointments` table with patient contact snapshot, consent timestamp, duration snapshot, cancel-token hash, idempotency key and status history. The PostgreSQL exclusion constraint prevents overlapping Pending/Confirmed appointments per practitioner.
- `POST /api/public/clinics/{slug}/appointments`: validates the slot with the availability rules, applies the clinic's auto-confirm setting, enforces idempotency, Turnstile, rate limits and a per-email cap, and maps constraint violations to 409.
- Existing Pending/Confirmed appointments become busy time in availability, so booked slots stop being offered.
- Booking notifications are enqueued in the same transaction: "booking confirmed" (auto-confirm) or "booking request received" (pending). The email includes the cancellation link (cancellation itself comes in add-reminders-and-patient-cancellation).
- SPA: patient details step with consent checkbox and Turnstile, confirmation page, and "slot just taken" recovery.

## Capabilities

### New Capabilities
- `booking`: How a patient books an appointment online, how a slot is guaranteed to a single patient, and what the patient is told afterwards.

### Modified Capabilities
<!-- none -->

## Impact

- New tables `appointments`, `appointment_status_history`; `btree_gist` extension; exclusion constraint.
- Availability endpoint now subtracts existing appointments.
- New `public-booking` rate-limit policy; notification kinds `booking_received`, `booking_confirmed`.
