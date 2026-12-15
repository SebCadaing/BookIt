# Spec Delta

## ADDED Requirements

### Requirement: Owners invite staff and practitioners
An owner SHALL be able to invite an email address as `staff` or as `practitioner`. A practitioner invitation SHALL name an active practitioner of the same clinic that has no linked user. The invitation SHALL be emailed with a single-use link that expires after 7 days.

#### Scenario: Invite staff
- **WHEN** an owner invites `staff@example.com` as staff
- **THEN** the response is 201 and an invitation email for that address is queued

#### Scenario: Invite as practitioner of another clinic
- **WHEN** an owner of clinic A invites someone as practitioner using a practitioner id from clinic B
- **THEN** the response is 404 with code `not-found` and no invitation is created

#### Scenario: Practitioner already linked
- **WHEN** an owner invites someone for a practitioner who already has an active user
- **THEN** the response is 409 with code `practitioner-already-linked`

#### Scenario: Duplicate open invitation
- **WHEN** an owner invites an email that already has an open invitation to the same clinic
- **THEN** the response is 409 with code `invitation-exists`

#### Scenario: Invitee already belongs to a clinic
- **WHEN** an owner invites an email whose user already has an active membership
- **THEN** the response is 409 with code `user-belongs-to-another-clinic`, or `already-member` if the membership is in this clinic

#### Scenario: Staff cannot invite
- **WHEN** a staff member calls the invitation endpoint
- **THEN** the response is 403 with code `forbidden`

### Requirement: Invitees accept by creating their account
A visitor holding a valid invitation token SHALL be able to preview the clinic name, email and role, then accept by providing full name and password. Acceptance SHALL create the user and an active membership with the invited role, link the practitioner if applicable, consume the invitation and sign the user in.

#### Scenario: Accept staff invitation
- **WHEN** a visitor accepts a valid staff invitation with a full name and valid password
- **THEN** the response is 201, the user is signed in with role `staff` in the inviting clinic, and the invitation can't be used again

#### Scenario: Accept practitioner invitation
- **WHEN** a visitor accepts a valid practitioner invitation
- **THEN** the session has role `practitioner` and the current-user payload contains the linked practitioner id

#### Scenario: Expired, revoked or used token
- **WHEN** a visitor previews or accepts an invitation that is expired, revoked or already accepted
- **THEN** the response is 404 with code `not-found`

### Requirement: Owners manage invitations and members
Owners SHALL be able to list open invitations, revoke them, list members with role and status, and deactivate or reactivate members. A clinic SHALL always keep at least one active owner. A deactivated member SHALL lose access to the clinic within one minute.

#### Scenario: Revoke invitation
- **WHEN** an owner revokes an open invitation
- **THEN** the response is 204 and the invitation link no longer works

#### Scenario: Deactivate staff member
- **WHEN** an owner deactivates a staff member and that member makes a request more than one minute later
- **THEN** the member's request returns 401

#### Scenario: Last owner protected
- **WHEN** the only active owner tries to deactivate themself
- **THEN** the response is 409 with code `last-owner`

#### Scenario: Members of another clinic
- **WHEN** an owner of clinic A tries to deactivate a member id belonging to clinic B
- **THEN** the response is 404 and the clinic B member stays active

### Requirement: Password reset without account enumeration
Users SHALL be able to request a password reset by email and set a new password with the emailed single-use token. The request endpoint SHALL respond identically whether or not the email exists.

#### Scenario: Reset for existing user
- **WHEN** a registered user requests a reset and then submits the emailed token with a valid new password
- **THEN** the reset succeeds, the old password stops working and the token can't be reused

#### Scenario: Reset request for unknown email
- **WHEN** a reset is requested for an unregistered email
- **THEN** the response is 202, identical to the registered case, and no email is queued

#### Scenario: Reset ends other sessions
- **WHEN** a password is reset
- **THEN** sessions that existed before the reset are rejected within one minute
