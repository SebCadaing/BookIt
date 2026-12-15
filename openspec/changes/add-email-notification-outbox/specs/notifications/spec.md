# Spec Delta

## Purpose

Delivers notifications such as invitations, booking confirmations and reminders asynchronously and reliably, without duplicates and without ever mixing one clinic's data into another clinic's messages.

## ADDED Requirements

### Requirement: Notifications are recorded atomically with their cause
A notification SHALL be recorded in the same transaction as the business change that causes it. A rolled-back change SHALL leave no notification behind, and a committed change SHALL always have its notification recorded.

#### Scenario: Business change rolled back
- **WHEN** an operation that enqueues a notification fails and its transaction rolls back
- **THEN** no notification record exists for it

#### Scenario: Business change committed
- **WHEN** an operation that enqueues a notification commits
- **THEN** a pending notification exists with its due time, recipient and channel `email`

### Requirement: Asynchronous delivery when due
Pending notifications SHALL be delivered by a background process no earlier than their due time and within about two minutes after it, without blocking the request that created them.

#### Scenario: Due notification delivered
- **WHEN** a pending notification's due time has passed and the dispatcher runs
- **THEN** one email is sent to the recipient and the notification is marked `sent` with its sent time

#### Scenario: Future notification not delivered early
- **WHEN** the dispatcher runs before a notification's due time
- **THEN** the notification stays `pending` and nothing is sent

### Requirement: Duplicate notifications are prevented
Each notification SHALL have a dedupe key. Enqueueing a notification whose key already exists SHALL NOT create a second notification, and a notification that was sent SHALL never be sent again.

#### Scenario: Same notification enqueued twice
- **WHEN** a notification is enqueued twice with the same dedupe key
- **THEN** exactly one notification record exists and at most one email is sent

### Requirement: Retries for temporary failures
Temporary delivery failures SHALL be retried with increasing delays of 1, 5, 15, 60 and 240 minutes. After 5 attempts, or on a permanent failure, the notification SHALL be marked `failed` with the last error, which clinic staff can see.

#### Scenario: Temporary failure then success
- **WHEN** the email provider returns a temporary failure on the first attempt and succeeds on the second
- **THEN** the second attempt happens no earlier than 1 minute later and the notification ends `sent` with 2 attempts

#### Scenario: Permanent failure
- **WHEN** the email provider rejects the recipient address permanently
- **THEN** the notification is marked `failed` without further retries

#### Scenario: Attempts exhausted
- **WHEN** 5 attempts fail temporarily
- **THEN** the notification is marked `failed` and is never sent again

### Requirement: Delivery survives restarts and runs once across instances
Pending notifications SHALL persist across application restarts. A notification SHALL never be processed by two dispatcher runs at the same time. If processing is interrupted, the notification SHALL be retried after a 5-minute lease expires.

#### Scenario: Restart with pending notifications
- **WHEN** the application restarts while notifications are pending
- **THEN** they are delivered after the restart without being re-enqueued

#### Scenario: Concurrent dispatchers
- **WHEN** two dispatcher runs execute at the same time over the same due notifications
- **THEN** each notification is sent exactly once

#### Scenario: Interrupted processing
- **WHEN** a dispatcher claims a notification and stops before recording an outcome
- **THEN** after the lease expires a later run claims and delivers it

### Requirement: Tenant isolation in background delivery
Each notification SHALL be rendered using only data from its own clinic. A notification referencing a record of a different clinic SHALL be marked `failed` and SHALL NOT be sent.

#### Scenario: Two clinics' notifications due together
- **WHEN** notifications for clinic A and clinic B are due in the same dispatcher run
- **THEN** each email contains only its own clinic's name and details

#### Scenario: Corrupted cross-tenant notification
- **WHEN** a notification of clinic A references an appointment of clinic B
- **THEN** it is marked `failed` and no email is sent

### Requirement: Pending notifications can be cancelled
The system SHALL let a business operation cancel pending notifications it no longer wants sent. Cancelled notifications SHALL never be delivered.

#### Scenario: Cancel before due
- **WHEN** a pending notification is cancelled before its due time
- **THEN** it is marked `cancelled` and no email is sent

### Requirement: Sensitive payload is cleared after completion
Data stored only to render a notification, such as one-time links, SHALL be erased once the notification reaches `sent`, `failed` or `cancelled`.

#### Scenario: Payload cleared after send
- **WHEN** a notification carrying a one-time link is sent
- **THEN** its stored payload is empty afterwards
