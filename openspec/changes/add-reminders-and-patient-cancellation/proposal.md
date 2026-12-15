# Proposal

## Why

Reminders reduce no-shows, which is a core pain point for small clinics. Patients also need a way to cancel without phoning, so freed slots can go to someone else. Both must stay correct when an appointment is rescheduled or cancelled: no reminder for a cancelled visit, no duplicate reminders, and a reminder for the new time after a reschedule.

## What Changes

- An email reminder 24 hours before each confirmed appointment, created when the appointment becomes confirmed (at booking or by staff), moved on reschedule, cancelled on cancellation, and re-checked at send time.
- Patient self-cancellation through the single-use link in their booking emails, allowed until the clinic's cancellation cutoff. The clinic and the slot are updated immediately.
- Cancellation confirmation email to the patient.
- SPA: `/book/cancel` page (reads the token from the URL fragment, previews, confirms cancellation).

## Capabilities

### New Capabilities
<!-- none -->

### Modified Capabilities
- `notifications`: adds appointment reminders and their consistency rules.
- `booking`: adds patient self-cancellation via the emailed link.

## Impact

- Notification kind `reminder`; domain-event handlers for status changes and reschedules.
- New public endpoints `/api/public/cancellations/preview` and `/api/public/cancellations`, with the `public-booking` rate limit.
- Uses `appointments.cancel_token_hash` / `cancel_token_used_at` created by add-public-booking.
