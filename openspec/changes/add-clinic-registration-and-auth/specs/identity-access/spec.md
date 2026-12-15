# Spec Delta

## Purpose

Lets clinic users create accounts, sign in securely, and reach only the clinic workspace and actions their membership role allows.

## ADDED Requirements

### Requirement: Owner registration creates a clinic workspace
The system SHALL let an anonymous visitor register with clinic name, owner full name, email and password, optional slug and optional time zone. Registration SHALL atomically create the user, the clinic and an active owner membership, then start a signed-in session.

#### Scenario: Successful registration
- **WHEN** a visitor submits valid registration details with a passing human-verification token
- **THEN** the response is 201 with the current-user payload showing role `owner` and the new clinic, and a session cookie is set

#### Scenario: Email already registered
- **WHEN** a visitor registers with an email that already belongs to a user
- **THEN** the response is 409 with code `email-taken` and no clinic is created

#### Scenario: Human verification fails
- **WHEN** the human-verification token is missing or rejected
- **THEN** the response is 400 with code `human-verification-failed` and nothing is created

#### Scenario: Weak password
- **WHEN** the password is shorter than 10 characters
- **THEN** the response is 400 with code `validation-failed` naming the password field

### Requirement: Cookie session sign-in and sign-out
The system SHALL authenticate users by email and password and maintain the session in an HttpOnly, Secure, SameSite=Lax cookie. API endpoints SHALL answer unauthenticated calls with 401, never a redirect.

#### Scenario: Valid credentials
- **WHEN** a user with an active membership signs in with correct credentials
- **THEN** the response is 200 with the current-user payload and an HttpOnly session cookie

#### Scenario: Invalid credentials
- **WHEN** a user signs in with a wrong password
- **THEN** the response is 401 with code `invalid-credentials`, with the same response shape whether or not the email exists

#### Scenario: Sign-out ends the session
- **WHEN** a signed-in user signs out and then calls `GET /api/auth/me` with the old cookie
- **THEN** the second call returns 401

#### Scenario: Unauthenticated API call
- **WHEN** a request without a session calls any `/api/app/` endpoint
- **THEN** the response is 401 with code `unauthenticated`

### Requirement: Account lockout
The system SHALL lock an account for 15 minutes after 5 consecutive failed sign-in attempts. Locked-out attempts SHALL return the same response as invalid credentials.

#### Scenario: Lockout after repeated failures
- **WHEN** 5 consecutive sign-ins fail for one account and a sixth uses the correct password within 15 minutes
- **THEN** the sixth attempt returns 401 `invalid-credentials`

#### Scenario: Lockout expires
- **WHEN** 15 minutes pass after the lockout began and the correct password is supplied
- **THEN** sign-in succeeds

### Requirement: CSRF protection for session-authenticated changes
State-changing requests authenticated by the session cookie SHALL carry an antiforgery token header matching the antiforgery cookie, or be rejected.

#### Scenario: Missing antiforgery header
- **WHEN** a signed-in user sends `PUT /api/app/clinic` without the antiforgery header
- **THEN** the request is rejected with status 400 and the clinic is unchanged

#### Scenario: Valid antiforgery header
- **WHEN** the same request includes the token obtained from `GET /api/auth/antiforgery`
- **THEN** the request is processed normally

### Requirement: Rate-limited authentication endpoints
Registration and sign-in SHALL be limited per client IP; requests over the limit SHALL return 429 with a `Retry-After` header.

#### Scenario: Too many sign-in attempts from one IP
- **WHEN** one IP sends more sign-in requests than the configured per-minute limit
- **THEN** the excess requests return 429 with code `rate-limited` and a `Retry-After` header

### Requirement: Membership role governs access
Each session SHALL carry the user's clinic and role from their single active membership. Endpoints SHALL enforce the role matrix: owner-only actions return 403 to staff and practitioners of the same clinic.

#### Scenario: Staff cannot edit clinic settings
- **WHEN** a staff member of a clinic calls `PUT /api/app/clinic`
- **THEN** the response is 403 with code `forbidden`

#### Scenario: Current user payload
- **WHEN** a signed-in owner calls `GET /api/auth/me`
- **THEN** the response contains user id, full name, email, role `owner` and the clinic's id, name, slug and time zone
