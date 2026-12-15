# Design

## Context

See architecture-design §9 (outbox, ADR-007) and database-design §3.12 (table and claim query). add-clinic-registration-and-auth provides the tenant context machinery that the dispatcher reuses per row.

## Goals / Non-Goals

**Goals:**
- A generic enqueue/cancel API for features: `INotificationOutbox.Enqueue(NotificationRequest)` and `CancelPending(string dedupeKeyPrefix)`, both participating in the caller's `DbContext` transaction.
- Dispatcher logic that is testable without Hangfire.

**Non-Goals:**
- Specific message kinds (added by add-staff-invitations-and-roles, add-public-booking, add-appointment-management, add-reminders-and-patient-cancellation).
- SMS (deferred; `channel` column only).

## Decisions

- **Enqueue = tracked entity + `ON CONFLICT (dedupe_key) DO NOTHING`.** EF cannot express ON CONFLICT, so `Enqueue` runs a parameterized `INSERT … ON CONFLICT DO NOTHING` through `Database.ExecuteSqlAsync` on the same connection and transaction. Tenant id comes from `ITenantContext`, never from a parameter. This is a reviewed raw-SQL site, listed in the architecture-test allow-list.
- **Dispatcher = `NotificationDispatcher.RunOnceAsync(ct)`:**
  1. Claim up to 50 rows with the `UPDATE … FOR UPDATE SKIP LOCKED … RETURNING id, tenant_id` query (the only cross-tenant read; allow-listed).
  2. For each row: create a DI scope, `ITenantContext.SetForBackgroundJob(row.TenantId)`, then load the notification and related data **through filtered queries**. If a related entity is missing under that tenant, mark it `failed` with "tenant mismatch or missing data".
  3. Resolve `INotificationChannel` by `channel`, then `INotificationRenderer` by `kind`, then send.
  4. Record the outcome: `sent`; retry (`next_attempt_at = now + backoff[attempts]`); `failed`; or `cancelled` when a kind-specific relevance guard says the message is stale.
- **Backoff and classification** live in `Core.Notifications.RetryPolicy` (pure, unit-tested). SMTP 4xx and network/timeout errors are transient; 5xx mailbox errors are permanent.
- **Hangfire:** `AddHangfire(UsePostgreSqlStorage(…, new PostgreSqlStorageOptions { SchemaName = "hangfire" }))`, `AddHangfireServer(WorkerCount = 2)`. The recurring job `dispatch-notifications` runs `Cron.Minutely()` with `[DisableConcurrentExecution(120)]` and `[AutomaticRetry(Attempts = 0)]`, since retries are handled per row. The server is not added when `Hangfire:ServerEnabled=false` (tests). The dashboard is mapped only when `Hangfire:DashboardEnabled=true`.
- **Email:** `IEmailTransport` (`SmtpEmailTransport` via MailKit; `CapturingEmailTransport` for tests). The From address comes from config. Templates are C# functions returning `(subject, html, text)`, with all interpolated values HTML-encoded by a small helper. A shared layout shows the clinic name.
- **Visibility:** later changes expose notification statuses on appointment detail (add-appointment-management).

## Risks / Trade-offs

- [Crash after the SMTP send but before marking `sent`] → possible duplicate email. Accepted, since the window is narrow. Documented as at-least-once delivery.
- [Hangfire.PostgreSql compatibility with .NET 10 / Npgsql] → if a problem appears, host the same dispatcher in a `BackgroundService` with a `PeriodicTimer`. Nothing else changes.
- [Resend 100/day cap in production] → failures surface as `failed` with error text; the provider is swappable via config.
