# Proposal

## Why

Invitations, password resets, booking confirmations and reminders all need email delivery that is asynchronous, retried, deduplicated, survives restarts and never mixes clinics' data. One outbox mechanism built now serves every later sender. SMS is deferred because no free Philippine SMS tier is available.

## What Changes

- A tenant-owned `notifications` outbox table, written in the same transaction as the business change that triggers it.
- A dispatcher that claims due rows safely across instances, sends them per tenant, and records sent, retry, failed or cancelled outcomes.
- A Hangfire recurring job (PostgreSQL storage) that runs the dispatcher every minute. The Hangfire dashboard is enabled in development only.
- Email channel: MailKit SMTP transport (Mailpit in dev; Resend/Brevo SMTP in production by configuration) and an HTML + text template renderer.
- An enqueue API for later changes, with dedupe keys and cancellation by key prefix.

## Capabilities

### New Capabilities
- `notifications`: Asynchronous, reliable, deduplicated, tenant-safe delivery of messages to patients and clinic users (email only in the MVP).

### Modified Capabilities
<!-- none -->

## Impact

- New table `notifications`; new `hangfire` schema managed by Hangfire.PostgreSql.
- Dependencies: Hangfire.Core, Hangfire.AspNetCore, Hangfire.PostgreSql, MailKit.
- Configuration: `Email:Smtp:*`, `Email:From`, `Hangfire:DashboardEnabled`.
- Test harness: Hangfire server disabled in tests; `CapturingEmailTransport`; Respawn excludes the `hangfire` schema.
