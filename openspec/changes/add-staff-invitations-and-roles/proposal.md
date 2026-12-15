# Proposal

## Why

Owners need staff to manage the calendar, and practitioners need their own logins to see their schedules. Sharing the owner's password isn't acceptable. Invitations by email let users set their own passwords. Users also need a self-service password reset.

## What Changes

- Owners invite staff or practitioners by email. The invitation email carries a single-use link that expires in 7 days. Owners can list and revoke open invitations.
- Invitees preview an invitation and accept it by creating their account, which creates a membership with the invited role. Practitioner invitations link the new user to a practitioner record.
- Owners list members and deactivate or reactivate them; the last active owner can't be deactivated. Deactivated members lose access within one minute.
- Forgot-password and reset-password flow through the notification outbox, without revealing whether an email is registered.
- SPA: members page, invitation form, accept-invitation page, forgot/reset password pages.

## Capabilities

### New Capabilities
<!-- none -->

### Modified Capabilities
- `identity-access`: adds invitations, member administration, practitioner account linking and password reset to the account capability introduced by add-clinic-registration-and-auth.

## Impact

- New table `invitations`. Notification kinds `invitation` and `password_reset`.
- New endpoints: `/api/app/members`, `/api/app/invitations`, `/api/public/invitations/{preview,accept}`, `/api/auth/password/{forgot,reset}`.
- Depends on add-clinic-registration-and-auth, add-email-notification-outbox and add-practitioner-management.
