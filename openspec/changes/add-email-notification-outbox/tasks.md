# Tasks

## 1. Pure rules (Core)

- [ ] 1.1 Write failing unit tests for `RetryPolicy` (backoff sequence 1/5/15/60/240 min, max 5 attempts, transient vs permanent classification), then implement it

## 2. Outbox storage and enqueue

- [ ] 2.1 Add the `Notification` entity (tenant-owned) and migration per database-design §3.12, including the unique `dedupe_key` and the partial due index; verify the model has no pending changes
- [ ] 2.2 Write failing integration tests: enqueue inside a committed transaction creates a pending row; inside a rolled-back transaction creates none; a duplicate dedupe key yields one row. Implement `INotificationOutbox.Enqueue`
- [ ] 2.3 Write failing tests for `CancelPending(prefix)` (only pending rows of the current tenant are cancelled); implement it

## 3. Dispatcher

- [ ] 3.1 Add `IEmailTransport`, `CapturingEmailTransport`, a test-only `TestMessage` kind and renderer; write a failing test that a due row is sent once and marked `sent`, and a future row is not sent. Implement `NotificationDispatcher.RunOnceAsync` with the claim query
- [ ] 3.2 Write failing tests for retries (temporary failure then success with backoff timing via `FakeTimeProvider`, permanent failure, attempts exhausted); implement outcome recording
- [ ] 3.3 Write failing tests for lease expiry (a row stuck in `processing` is reclaimed after 5 minutes) and for two concurrent `RunOnceAsync` calls sending each row exactly once; adjust the claim query if needed
- [ ] 3.4 Write failing tests for tenant isolation (A and B rows in one run render only their own clinic; a forged cross-tenant row is marked `failed` and not sent); implement per-row scopes and the tenant context setter for background jobs, and add the dispatcher to the isolation matrix and the `IgnoreQueryFilters` allow-list
- [ ] 3.5 Write a failing test that the payload is cleared after `sent`, `failed` and `cancelled`; implement it
- [ ] 3.6 Write a test that notifications persist across a recreated `ApiFactory` (simulated restart) and are sent afterwards

## 4. Delivery plumbing

- [ ] 4.1 Implement `SmtpEmailTransport` (MailKit) with options validation; write an integration test that sends to a Mailpit Testcontainer and reads the message back through Mailpit's API
- [ ] 4.2 Implement the HTML/text layout and encoding helper; write unit tests that interpolated values are HTML-encoded
- [ ] 4.3 Register Hangfire with PostgreSQL storage, the recurring `dispatch-notifications` job, and the dev-only dashboard; write a smoke test that the recurring job is registered and a due notification is sent by the real server within the polling window
- [ ] 4.4 Update Respawn to exclude the `hangfire` schema; document `Email:*` and `Hangfire:*` settings in the README and confirm they match deployment-design §6
