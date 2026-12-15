# Proposal

## Why

Once patients can book, staff have to run the clinic day: see the calendar, confirm pending requests, mark visits completed or no-show, cancel, reschedule, and book phone-in patients. Practitioners need to see their own appointments. Every action has to follow a defined lifecycle and stay safe when two staff members act at the same time.

## What Changes

- Appointment lifecycle: Pending → Confirmed or Cancelled; Confirmed → Completed, Cancelled or NoShow. Completed and NoShow are allowed only after the start time. Terminal states are final. History is recorded for every change.
- Staff endpoints: day calendar, filtered paginated list with search, detail (with status history and notification statuses), staff-created appointments, status change, reschedule (same or different practitioner). All use optimistic concurrency.
- Patient emails on clinic actions: confirmed (pending → confirmed), cancelled by clinic, rescheduled.
- Practitioner-role users see only their own appointments.
- Schedule edits report conflicting future appointments without cancelling them. Practitioner deactivation reports a real future-appointment count.
- SPA: day calendar view (practitioner columns), appointment drawer with actions, list view with filters, staff booking form.

## Capabilities

### New Capabilities
- `appointments`: How clinic users view, create, update, reschedule and progress appointments through their lifecycle.

### Modified Capabilities
- `schedules`: adds reporting of existing appointments that fall outside changed working hours or inside new exceptions.

## Impact

- New endpoints under `/api/app/appointments`; schedule write endpoints add `conflictingAppointments` to their responses.
- Notification kinds `booking_cancelled`, `booking_rescheduled`; `booking_confirmed` is reused for staff confirmation.
