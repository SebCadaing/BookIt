# Tasks

## 1. Reminder rules (Core)

- [ ] 1.1 Write failing unit tests for `ReminderRules` (due time = start − 24h, none if due ≤ now, dedupe key format, relevance check), then implement them

## 2. Reminder scheduling

- [ ] 2.1 Write failing integration tests: an auto-confirmed booking schedules a reminder; a pending booking doesn't until staff confirm; a booking < 24h ahead gets none; implement the `ReminderScheduler` handlers
- [ ] 2.2 Write failing tests: cancel, complete and no-show cancel the pending reminder; reschedule moves it; there-and-back leaves exactly one pending reminder; a sent reminder is never revived; implement the unschedule/revive logic
- [ ] 2.3 Write failing dispatcher tests: the stale guard cancels a mismatched reminder; restart around the due time sends exactly one; two parallel dispatchers send one; implement `ReminderRelevanceGuard`
- [ ] 2.4 Implement the reminder email template; write a test for its content (local time with zone, address, cancel link)

## 3. Patient cancellation

- [ ] 3.1 Write failing tests for preview (valid token summary, nothing changes, invalid token 404 with no data); implement `POST /api/public/cancellations/preview`
- [ ] 3.2 Write failing tests for cancel (success frees the slot and queues the email and cancels the reminder; cutoff 409; reuse 404; completed 409; concurrent staff change 409); implement `POST /api/public/cancellations`
- [ ] 3.3 Add the cancellation endpoints to the isolation matrix (token of clinic A's appointment never exposes clinic B data) and the `public-booking` rate-limit test; verify the meta-test passes

## 4. Frontend

- [ ] 4.1 Write tests for the `/book/cancel` page (reads the fragment, never puts the token in the query string, shows the preview, disabled when not cancellable, success state, error states); implement it
