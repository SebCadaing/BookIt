# Tasks

## 1. Dashboard API

- [ ] 1.1 Write failing tests for status counts (local date boundaries in Manila, default today via `FakeTimeProvider`), then implement the summary query
- [ ] 1.2 Write failing tests for the upcoming list (from now, limit 10, ordering, only pending/confirmed); implement it
- [ ] 1.3 Write failing tests for practitioner day schedules (effective intervals after `customHours`/`unavailable`, reusing the availability interval logic); implement them
- [ ] 1.4 Write failing tests for role and clinic scope (practitioner sees own only; clinic A sees nothing of B); add the endpoint to the isolation and role matrices

## 2. Dashboard UI

- [ ] 2.1 Write component tests for summary cards, the upcoming list with quick confirm/cancel actions (reusing the appointment drawer), and the schedule strip; implement the dashboard page as the `/app` landing route
- [ ] 2.2 Write a test that the date picker switches the dashboard day in clinic time; implement it

## 3. End-to-end suite

- [ ] 3.1 Add the multi-stage `Dockerfile` (deployment-design §2) and the compose `full` profile; verify `docker compose --profile full up` serves the SPA and `/health/ready` on port 8080
- [ ] 3.2 Add the Playwright project, the compose `e2e` profile (app image + Postgres + Mailpit) and the Turnstile test keys; verify a smoke test loads `/login`
- [ ] 3.3 Implement E2E journeys 1–3 from testing-strategy §11 (owner onboarding, auto-confirm booking with the email checked in Mailpit, pending flow confirmed by staff); verify they pass locally
- [ ] 3.4 Implement E2E journeys 4–6 (patient cancellation via the emailed link, staff invitation acceptance, two-clinic "not found" check); verify they pass
- [ ] 3.5 Add the CI `e2e` job (main branch and `e2e`-labelled PRs); verify it runs green

## 4. Security review

- [ ] 4.1 Walk through the checklist in architecture-design §10 against the code (headers, cookie flags, CSRF, rate limits, PII in logs, token handling, `IgnoreQueryFilters` allow-list) and record findings and fixes in `docs/security-review.md`; verify every finding is fixed or explicitly accepted
