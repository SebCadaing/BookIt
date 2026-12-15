# Project Brief: Multi-Tenant Clinic Appointment Management SaaS

## 1. Project Overview

### 1.1 Problem Statement

Small dental and medical clinics commonly manage appointments through Facebook Messenger, phone calls, spreadsheets, and physical logbooks.

These approaches create several operational problems:

- Appointment scheduling is largely manual.
- Patients have limited visibility into available appointment slots.
- Double-bookings can occur due to poor coordination.
- Clinics have difficulty tracking cancellations and no-shows.
- Appointment reminders require manual follow-ups.
- Patient and appointment records are scattered across different platforms.

The proposed solution is a centralized, multi-tenant SaaS application that allows multiple clinics to manage their appointments independently through a shared platform.

### 1.2 Project Objective

Develop a web-based clinic appointment management system that allows dental and medical clinics to manage their practitioners, services, schedules, and patient appointments.

The application will use a multi-tenant architecture where multiple clinics share the same application infrastructure and database while maintaining strict data isolation.

The system should be designed with maintainability, security, scalability, and cost efficiency in mind.

---

## 2. Target Users and Roles

### 2.1 Clinic Owner
- Register and create a clinic workspace.
- Manage clinic information and settings.
- Add, update, and remove practitioners.
- Define clinic services and their durations.
- Configure practitioner working schedules.
- View and manage appointments.
- Access clinic-level appointment analytics.

### 2.2 Clinic Staff
- Access their assigned clinic workspace.
- View the clinic's appointment calendar.
- Manage patient appointments.
- Update appointment statuses.

### 2.3 Dentist / Doctor
- View their assigned appointments.
- Review their daily schedule.
- Access relevant appointment information.

### 2.4 Patient
- Access a clinic's public booking page.
- Browse available services.
- Select a preferred practitioner.
- Choose an available appointment slot.
- Provide the required booking information.
- Receive appointment confirmations and reminders.

---

## 3. MVP Functional Requirements

### 3.1 Authentication and Clinic Registration

- Clinic owners can register an account.
- Successful registration creates a clinic workspace (tenant).
- Users authenticate through a secure authentication mechanism.
- Users are associated with a specific tenant.
- Implement role-based authorization.
- Prevent users from accessing workspaces belonging to other clinics.

### 3.2 Clinic Management

- Clinic owners can configure their clinic information.
- Each clinic has its own public booking page.
- Each clinic has its own workspace and dashboard.
- Resolve clinic tenancy using a clinic subdomain or another approved tenant identification mechanism.

### 3.3 Practitioner Management

- Clinic owners and authorized staff can manage practitioners.
- Practitioners belong to a specific clinic.
- Store practitioner information and professional details.
- Configure individual working schedules.
- Support different working hours for different days.
- Support unavailable dates and schedule exceptions.

### 3.4 Service Management

- Clinics can define their available services.
- Each service has a name, description, and duration.
- Services belong to a specific clinic.
- Services can be associated with applicable practitioners.
- Authorized clinic users can create, update, and deactivate services.

### 3.5 Public Appointment Booking

- Each clinic has a publicly accessible booking page.
- Patients can browse the clinic's available services.
- Patients can select a practitioner.
- Patients can view available appointment slots.
- Patients provide the necessary contact and booking information.
- The system validates appointment availability before confirming a booking.
- Prevent duplicate bookings and overlapping appointments.
- Patients receive an appointment confirmation.

Public booking must not expose private clinic information or another clinic's data.

### 3.6 Appointment Management

- Clinic staff can view appointments through a daily calendar interface.
- Appointments display the patient, practitioner, service, and scheduled time.
- Authorized staff can update appointment statuses.

Supported appointment statuses:

- Pending
- Confirmed
- Completed
- Cancelled
- No-show

The final appointment lifecycle and status transitions should be defined during architecture and specification planning.

### 3.7 Appointment Notifications

- Send appointment confirmation notifications.
- Send reminders approximately 24 hours before scheduled appointments.
- Support email and SMS notification channels.
- Notification delivery should be handled asynchronously.
- Implement retry handling for temporary delivery failures.
- Avoid sending duplicate reminders.

Prioritize free-tier notification providers and open-source solutions.

SMS providers may include Semaphore or comparable Philippine SMS providers, subject to their current pricing, availability, and test-mode capabilities.

Email providers may include Resend or SendGrid, subject to their current free-tier restrictions.

Email can serve as the fallback notification channel when SMS is unavailable or requires paid credits.

### 3.8 Dashboard

The clinic dashboard should provide:

- Daily appointment overview.
- Appointment calendar.
- Appointment status summaries.
- Practitioner schedules.
- Basic appointment management actions.

---

## 4. Proposed Technology Stack

The following technologies are initial proposals, not finalized architectural decisions.

Claude should evaluate their suitability, identify alternatives when appropriate, and explain architectural trade-offs before implementation.

### 4.1 Backend
- ASP.NET Core Web API
- C#
- Entity Framework Core
- RESTful API architecture

### 4.2 Database
- PostgreSQL
- EF Core with the Npgsql provider
- Database migrations for schema management

PostgreSQL is the proposed primary relational database and should remain the default unless a significant architectural concern justifies reconsideration.

### 4.3 Frontend
- React
- TypeScript
- Vite

React will be used for both:
- Clinic management dashboard.
- Public patient booking interface.

The frontend architecture should prioritize reusable components, maintainability, and clear separation of application responsibilities.

### 4.4 Background Processing
- Hangfire

Proposed responsibilities:
- Scheduling appointment reminders.
- Processing notification delivery.
- Retrying failed notification jobs.
- Handling other asynchronous background tasks when needed.

Evaluate the appropriate Hangfire storage configuration and its compatibility with PostgreSQL.

### 4.5 Notifications
Proposed providers:

**SMS**
- Semaphore or a comparable Philippine SMS provider.
- Prefer test mode or free testing capabilities during development.

**Email**
- Resend or SendGrid.
- Prefer available free-tier transactional email capabilities.

Notification providers should be abstracted behind appropriate application interfaces to avoid tight coupling to a specific provider.

### 4.6 Testing
- xUnit
- ASP.NET Core integration testing
- Testcontainers for PostgreSQL
- Appropriate frontend testing tools

Integration tests must use a real PostgreSQL instance through Testcontainers rather than relying exclusively on EF Core's in-memory provider.

### 4.7 Deployment and Infrastructure
- Microsoft Azure for application hosting.
- Azure Database for PostgreSQL or another suitable PostgreSQL hosting arrangement.
- Azure Blob Storage if file storage becomes necessary.
- Docker for local development and deployment consistency.

Prefer Azure free tiers and cost-effective services where available.

Do not assume that every Azure service has a permanent free tier.

---

## 5. Proposed Architectural Requirements

### 5.1 Multi-Tenancy

The application must support multiple clinics using a shared application and database infrastructure.

Proposed approach:

- Shared database.
- Shared database schema.
- TenantId column on every tenant-owned entity.
- Tenant resolution through clinic subdomains or authenticated user claims.
- EF Core global query filters for automatic tenant scoping.
- Tenant-aware authorization and validation.
- Tenant isolation enforced beyond the frontend.

The final tenant resolution strategy must be evaluated before implementation.

### 5.2 Tenant Isolation and Security

Tenant isolation is a critical architectural requirement.

The system must prevent one clinic from accessing or modifying another clinic's information.

Requirements:

- All tenant-owned records must be associated with a tenant.
- Tenant ownership must be validated on every relevant operation.
- Never trust a TenantId supplied directly by an untrusted client.
- Global query filters must not be treated as the only security boundary.
- Prevent insecure direct object references (IDOR).
- Ensure tenant isolation applies to background jobs and scheduled notifications.
- Consider database-level safeguards where appropriate.

Integration tests must create at least two separate tenants and verify that:

- Tenant A cannot retrieve Tenant B's records.
- Tenant A cannot modify Tenant B's records.
- Tenant A cannot delete Tenant B's records.
- Guessing another tenant's resource IDs does not bypass authorization.
- Public booking endpoints cannot expose another clinic's information.
- Background jobs cannot accidentally process another tenant's data.

### 5.3 Appointment Concurrency

Prevent multiple patients from successfully booking the same appointment slot.

The database must enforce the relevant booking constraints.

Evaluate:

- Unique database constraints.
- PostgreSQL exclusion constraints where appropriate.
- Transaction isolation.
- Optimistic concurrency.
- Handling simultaneous booking requests.

The selected solution must account for appointment durations and overlapping schedules, not merely duplicate start times.

The database, rather than frontend validation alone, must enforce booking consistency.

### 5.4 Time Zone Management

- Store appointment timestamps in UTC.
- Display clinic appointment schedules in the appropriate local time zone.
- Use Asia/Manila as the initial default clinic time zone.
- Ensure appointment reminders execute at the correct local schedule.
- Account for time zone conversion when scheduling background jobs.

Avoid storing ambiguous local timestamps.

### 5.5 Background Job Reliability

- Schedule reminders based on confirmed appointments.
- Avoid duplicate reminder delivery.
- Handle appointment cancellations and rescheduling.
- Implement retry policies.
- Ensure jobs have sufficient tenant context.
- Consider persistent job storage and application restarts.

---

## 6. Non-Functional Requirements

### Security
- Secure authentication and authorization.
- Strict tenant isolation.
- Input validation.
- Protection against common web application vulnerabilities.
- Secure handling of patient information.

### Maintainability
- Clear separation of responsibilities.
- Consistent naming conventions.
- Reusable components and services.
- Automated tests.
- Documented architectural decisions.

### Reliability
- Prevent double-booking.
- Handle notification delivery failures.
- Preserve appointment data consistency.
- Support application restarts without losing scheduled jobs.

### Performance
- Efficient database queries.
- Appropriate database indexing.
- Pagination for large datasets.
- Avoid unnecessary database operations.

### Cost Efficiency
- Prefer free and open-source dependencies.
- Use Azure free tiers where practical.
- Prioritize free-tier email and SMS testing capabilities.
- Clearly identify services that require paid usage.
- Avoid unnecessary infrastructure.

---

## 7. Stretch Goals (Not Part of the Initial MVP)

These features should not be implemented until the MVP requirements are completed and approved.

### 7.1 Subscription Management
- Subscription plans per clinic.
- Free and paid plan support.
- Plan-based feature restrictions.
- Practitioner limits per subscription.
- Subscription status management.

Example:
- Free plan: One practitioner.
- Paid plans: Additional practitioners and features.

Do not integrate a paid billing provider without prior approval.

### 7.2 Appointment Waitlist
- Patients can join a waitlist when no slots are available.
- Cancelled appointments can trigger waitlist notifications.
- Patients can accept an available appointment slot.

### 7.3 No-Show Analytics
- Track appointment no-show rates.
- Display clinic-level statistics.
- Analyze appointment cancellation patterns.

### 7.4 Patient Records
- Maintain relevant patient information.
- Track patient appointment history.
- Implement appropriate consent management.
- Document data privacy considerations.

Consider the Philippine Data Privacy Act of 2012 (Republic Act No. 10173) when designing patient data collection, processing, retention, and consent mechanisms.

---

## 8. Important Architectural Considerations

The following topics require explicit architectural evaluation before implementation:

1. Shared-database multi-tenancy versus alternative tenancy models.
2. Subdomain-based tenant resolution versus JWT claim-based resolution.
3. EF Core global query filters and additional tenant isolation safeguards.
4. Appointment overlap prevention at the PostgreSQL level.
5. Hangfire storage and notification scheduling strategy.
6. Authentication and role management.
7. Notification provider abstraction.
8. React application organization for the clinic dashboard and public booking page.
9. Local development and Docker configuration.
10. Azure deployment architecture and operational costs.

Do not assume the proposed solutions are final.

Document important decisions and their trade-offs.

---

## 9. Development Priorities

The development process must follow Specification-Driven Development and Test-Driven Development.

Use OpenSpec to manage feature specifications and implementation changes.

Recommended implementation priorities:

### Phase 1: Foundation
- Project structure.
- Development environment.
- Database configuration.
- Authentication.
- Clinic registration.
- Tenant resolution.

### Phase 2: Clinic Management
- Practitioner management.
- Service management.
- Working schedules.
- Schedule exceptions.

### Phase 3: Appointment Booking
- Public clinic booking pages.
- Availability calculation.
- Appointment creation.
- Double-booking prevention.
- Appointment confirmation.

### Phase 4: Appointment Management
- Clinic dashboard.
- Daily calendar.
- Appointment status management.

### Phase 5: Notifications
- Email integration.
- SMS integration where feasible.
- Hangfire configuration.
- Reminder scheduling.
- Retry and duplicate prevention.

### Phase 6: Testing and Hardening
- Tenant isolation integration tests.
- Appointment concurrency tests.
- Authentication and authorization tests.
- Background job tests.
- End-to-end workflow testing.

### Phase 7: Deployment Preparation
- Docker configuration.
- Azure hosting evaluation.
- PostgreSQL deployment.
- Environment configuration.
- Deployment documentation.
- Cost assessment.

These phases are provisional and may be reorganized based on architectural dependencies.

---

## 10. Portfolio and Technical Objectives

The project should demonstrate practical software engineering skills, particularly:

- Multi-tenant SaaS architecture.
- ASP.NET Core backend development.
- PostgreSQL database design.
- Entity Framework Core.
- Secure authentication and authorization.
- Database-level concurrency control.
- Background job processing.
- Automated integration testing.
- React and TypeScript development.
- Cloud deployment using Microsoft Azure.

Important technical achievements should be documented and supported by automated tests.

The project should prioritize demonstrating sound engineering decisions rather than maximizing the number of technologies used.

---

## 11. Instructions for Architecture and Implementation Planning

This document describes the proposed product and initial technical direction. It does not authorize immediate implementation.

Before writing application code, review:

- CLAUDE.md for development rules.
- This project brief for project requirements.
- Existing project files and repository structure, if available.

### Required planning deliverables

After reviewing the project requirements, create the following documentation:

1. **architecture-design.md**
   - Proposed system architecture.
   - Architectural style and justification.
   - Backend and frontend organization.
   - Multi-tenancy design.
   - Database architecture.
   - Authentication and authorization.
   - Appointment scheduling and concurrency strategy.
   - Background job architecture.
   - Notification architecture.
   - Azure deployment architecture.
   - Architecture trade-offs and alternatives.

2. **database-design.md**
   - Proposed entities and relationships.
   - Database schemas.
   - Tenant ownership.
   - Primary and foreign keys.
   - Unique constraints and indexes.
   - Appointment concurrency constraints.
   - Migration strategy.

3. **api-design.md**
   - Proposed API organization.
   - Endpoint definitions.
   - Request and response structures.
   - Authentication requirements.
   - Authorization requirements.
   - Tenant resolution.
   - Error handling conventions.

4. **implementation-roadmap.md**
   - Development phases.
   - Feature dependencies.
   - Implementation sequence.
   - Testing requirements.
   - Milestones and completion criteria.

5. **testing-strategy.md**
   - Unit testing.
   - Integration testing.
   - PostgreSQL Testcontainers.
   - Tenant isolation testing.
   - Appointment concurrency testing.
   - Background job testing.
   - Frontend testing.
   - End-to-end testing.

6. **deployment-design.md**
   - Local development environment.
   - Docker configuration strategy.
   - Proposed Azure services.
   - Environment configuration.
   - Deployment process.
   - Estimated operational costs.
   - Free-tier limitations.

7. **OpenSpec specifications**
   - Identify the major MVP capabilities.
   - Organize them into manageable feature specifications.
   - Define functional requirements and scenarios.
   - Identify implementation dependencies.
   - Establish acceptance criteria.
   - Prepare implementation changes following the OpenSpec workflow.

### Planning restrictions

- Do not generate application implementation code.
- Do not install dependencies.
- Do not modify existing application files.
- Do not provision Azure resources.
- Do not create paid services or incur charges.
- Do not treat proposed technologies as finalized without architectural evaluation.
- Identify ambiguities and missing requirements.
- Challenge decisions that introduce unnecessary complexity.
- Present the proposed architecture and planning deliverables for review and approval.

**The immediate objective is to produce a complete, internally consistent technical design and implementation plan. Actual development begins only after approval.**