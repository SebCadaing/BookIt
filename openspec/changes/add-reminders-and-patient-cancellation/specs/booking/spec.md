# Spec Delta

## ADDED Requirements

### Requirement: Patients cancel through their private link
The patient SHALL be able to open the cancellation link from their booking emails, see the appointment summary, and cancel it. The link SHALL work only for `pending` or `confirmed` appointments until the clinic's cutoff before the start, and only once. Cancelling SHALL set status `cancelled` by `patient`, free the slot, cancel pending reminders and queue a cancellation email.

#### Scenario: Successful cancellation
- **WHEN** a patient submits a valid token 2 days before the appointment with a 120-minute cutoff
- **THEN** the response is 200, the appointment is `cancelled` by `patient`, the slot is offered again and a cancellation email is queued

#### Scenario: Preview before cancelling
- **WHEN** a patient previews a valid token
- **THEN** the response shows the clinic, service, practitioner, local time, status and whether cancellation is still possible, and nothing changes

#### Scenario: Inside the cutoff
- **WHEN** a patient cancels 60 minutes before the start with a 120-minute cutoff
- **THEN** the response is 409 with code `cancellation-window-closed` and the appointment is unchanged

#### Scenario: Link reused
- **WHEN** a patient submits a token that has already been used to cancel
- **THEN** the response is 404 with code `not-found`

#### Scenario: Invalid token
- **WHEN** a request uses a token that matches no appointment
- **THEN** the response is 404 and reveals nothing about any clinic or appointment

#### Scenario: Already completed
- **WHEN** a patient uses the link for an appointment already marked `completed`
- **THEN** the response is 409 with code `invalid-status-transition`

### Requirement: Cancellation tokens are protected
Cancellation tokens SHALL be stored only as hashes, SHALL be sent to the server only in request bodies (never in URLs), and SHALL expose only the data of the single appointment they belong to.

#### Scenario: Token kept out of request URLs
- **WHEN** a patient opens the cancellation link from an email
- **THEN** the browser loads `/book/cancel` with the token in the URL fragment, and API calls send the token only in the JSON body

#### Scenario: Token scope
- **WHEN** a patient previews their token
- **THEN** the response contains no data of other appointments or other clinics
