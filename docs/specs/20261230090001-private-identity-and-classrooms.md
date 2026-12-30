---
doc_schema: english-sprint-doc-v1
doc_kind: implementation_spec
doc_id: spec-20261230090001-private-identity-and-classrooms
title: English Sprint private identity and classrooms
status: proposed
last_updated: 2026-12-30
owner: builder
language: en
applies_to: M1 private identity and classrooms
source_documents:
  - docs/product.md
  - docs/features.md
  - docs/technical.md
---

# M1 — Private identity and classrooms

This spec defines the first product change after the [private sign-in foundation](../features.md). Resolve outstanding policy details before the affected cutover and classroom slices. Product scope, acceptance, and architecture remain governed by the [product](../product.md), [feature](../features.md), and [technical](../technical.md) source specs.

## Problem and scope

The foundation signs in with seeded email credentials and exposes `User` and `Admin` roles. Public registration is unavailable. The initial PostgreSQL schema generates unique numeric account IDs. Authentication and session owner references use GUIDs until the M1 identity change. English Sprint needs teacher-issued individual accounts and server-enforced class and grade access before any bank, practice, or exam feature references an account.

M1 covers numeric identity cutover, private sign-in and sign-out, class and roster management, credential issuance and recovery, account and enrollment disabling, session revocation, student data minimization, synthetic fixtures, and their API and browser evidence. Teachers manage assigned classes and their rosters. Students sign in individually and see their own registered grade. Admin operations require an explicit administrative policy and are audited where applicable. Access to learning content and reports belongs to the later milestones that introduce those operations.

| PRD reference | M1 contribution |
|---|---|
| DEC-01, FR-001, AT-01 | Teacher-issued accounts, private role-based access, and verification that public registration is unavailable. |
| DEC-02, FR-002–003, AT-01, AT-10 | Class assignment, classroom roster, registered grade, and server-side object scope. Both learning modes exercise the same grade boundary when available. |
| FR-004–005, AT-10, AT-20 | Scoped issuance and password recovery, disable and revocation, and redacted audit evidence. Staff sign-in uses username and password under the approved local scope. |
| FR-006, AT-08 | Account and session handling across browser contexts and repeated requests. Saved responses and attempt resume are verified in M3 and M4. |
| DEC-05, FR-057 | Aspire on localhost with persistent PostgreSQL and fictional classroom fixtures for the identity journeys. |

## Approved defaults and remaining decisions

The Project Owner approved username and password for all roles, teacher-issued usernames
with temporary credentials, aliases, one grade per class and retained enrollment history.
Local AT-20 covers password recovery, audit and privacy. Record remaining decisions in the
source specs before implementing the affected slice.

| Decision | Working proposal and required confirmation |
|---|---|
| OQ-02 — issuance and recovery | Teacher-issued username with temporary credential and teacher-managed reset. Confirm initial credential lifetime and delivery, first-use behavior, reset expiration and reuse, and when each action revokes existing sessions. |
| OQ-04 — grades and classrooms | One grade per classroom, around 20 synthetic students total across Grades 3–5, and retained enrollment history on moves. Confirm permitted concurrent enrollments, who can assign teachers or transfer students, and the effect of a grade move or enrollment disable on access and sessions. |
| OQ-16 — student data | Use aliases and the minimum required data, with no student email or phone. Confirm which fields and profile capabilities are permitted for students and what teachers can view or change within a class. |
| OQ-19 — local configuration | Retain Aspire on Windows. Confirm the loopback URLs and ports for browser, API, and test runner. Verify bindings and dependency privacy on the approved host. |
| Foundation account eligibility | Approve a mapping for the seeded `Admin` and `User` accounts and decide how to handle unmapped rows. Only approved seed or roster mappings grant product roles or classroom access. |
| Staff password recovery | Define reset procedure, operator permissions and evidence under AT-20 for Teacher and Admin accounts. |

## Acceptance criteria

| ID | Given, when, then |
|---|---|
| M1-01 | Given an empty PostgreSQL database and a separate database initialized with `InitialCreate` and synthetic accounts, when the M1 migrations run, both databases reach the same M1 schema. Accounts have unique numeric primary keys. Session owner references map to the intended accounts. Row counts and mappings reconcile against the approved disposition, with zero orphaned references and numeric classroom foreign keys. |
| M1-02 | Given a pre-cutover session and a warm in-process cache, when cutover completes, then the old session cannot authorize through cache or PostgreSQL and the browser must sign in again. Given a forced migration failure during rehearsal, when the backup is restored to an isolated database, then counts and ownership reconcile and public registration cannot be reached throughout recovery. |
| M1-03 | Given a visitor requesting `/register` or sending a direct `POST /api/users` request, when they attempt sign-up, then no registration form, account, or session is provided. Given a teacher assigned to a classroom, when they issue an approved individual account for a valid roster entry, then the student can sign in under the Student policy. The teacher’s browser remains signed in as the teacher. |
| M1-04 | Given valid student, teacher, and admin accounts, when each signs in and reloads, then session bootstrap reflects that account and role. Invalid or disabled credentials receive no authenticated session. After sign-out, the signed-out session cannot bootstrap. Anonymous access to protected operations returns `401`, and a signed-in role without the permission receives `403`. |
| M1-05 | Given teacher assignments for separate classes, when Teacher A lists, edits, issues, resets, or disables a class B roster record by its identifier, then the operation is denied and class B data and credentials remain unchanged. A Student cannot access roster or admin operations. Any authorized admin support action has the agreed scope and audit entry. |
| M1-06 | Given mixed valid, duplicate, and invalid CSV rows, when an authorized teacher imports a roster into an assigned class, then row-level outcomes identify invalid grades, malformed records, and duplicate identities. The approved import policy governs committed rows. Retrying a completed import cannot create duplicate identities or enrollments. A denied import produces no writes. |
| M1-07 | Given a student and an active approved enrollment in Grade 3, 4, or 5, when they bootstrap their session, then the UI displays the registered grade and the backend permits only that grade for scoped learning access. Supplying another grade or enrollment identifier cannot change access. A disabled enrollment loses the corresponding scope and an approved grade move preserves the history required by the chosen policy. Verify the backend guard in M1 and rerun direct start requests for both modes in M3 and M4. |
| M1-08 | Given two browser contexts using a student’s account, when an authorized reset, disable, or revocation takes effect, then every session covered by that action loses protected access, including with warm cache and after restart. A stale session cache cannot restore revoked access. Recovery follows the approved expiry and single-use policy where applicable, and retries cannot consume or issue multiple valid credentials for the same operation. |
| M1-09 | Given a student’s authenticated session, when using the browser or sending requests directly to the generic profile endpoint, then the approved student field and action restrictions apply to reads and mutations. Identity DTOs, roster responses, audit entries, and application logs contain only approved fields. Audit evidence records the actor, target, action, time, and result without credential material or raw roster data. |
| M1-10 | Given Teacher and Admin accounts, when staff sign in, then valid usernames and passwords establish their respective sessions. The approved password reset procedure revokes covered sessions. Unauthorized staff reset attempts grant no access and produce the agreed audit evidence. |
| M1-11 | Given a clean local Aspire boot from synthetic fixtures, when staff issue accounts, students sign in and out, and staff perform scoped recovery and disable checks in the browser, then the typed client and actual API agree, service access is loopback-only, dependencies are private, and classroom records survive restart. |

## Data, API, and UI contract

- Make the generated numeric account identity authoritative before introducing classroom foreign keys. Use a verifiable mapping from the authentication GUID to the numeric account ID and enforce database uniqueness and integrity. Account, class, enrollment, and actor identities follow the numeric policy. Existing opaque session credentials remain within the session exception.
- Keep PostgreSQL authoritative for identity and revocation, with a disposable in-process cache. Reuse the password-hashing and server-side cookie-session mechanisms. Use backend policies and resource ownership checks for class access, grade scope, and student profile restrictions. Make revocation and authorized access changes observable across browser contexts.
- Use the existing `/api/auth/login`, `/api/auth/logout`, and `/api/auth/me` operations for the sign-in journey. Publish the approved credential fields, DTOs, numeric identifier formats, allowed roles, and auth outcomes in the runtime contracts and `contracts/openapi/api.v1.yaml` together. Keep public registration unavailable in the API and typed client.
- Document scoped operations for classroom creation, teacher assignment, roster read and import, account issuance, enrollment changes, and credential reset/disable. Define the accepted CSV schema, duplicate rules, partial-success behavior, and stable row-error codes before implementing import. Use explicit request and response DTOs and standard ProblemDetails for request failures. Only the approved issuance or reset flow can deliver temporary credentials.
- Compose the Vietnamese sign-in, student grade display, and staff roster views from installed shadcn primitives. Use separate synthetic Teacher, Admin, and Student identities and multiple classes so access checks can distinguish assigned and unassigned classes. Show loading, empty, pending, error, and success states for roster operations.

## Implementation order and verification

1. Verify that a clean PostgreSQL database initializes with `InitialCreate`, generates unique numeric account IDs, and preserves valid account and session relationships under the foundation model.
2. Resolve remaining cutover decisions and document mapping, backup and rollback. Make numeric account identity authoritative and ship session revocation, username/password transport, the generated client, and updated auth journeys together.
3. Add classroom, teacher assignment, enrollment, roster import, and lifecycle operations on numeric keys. Verify scope and atomic state transitions with PostgreSQL integration tests and cover cached revocation paths.
4. Verify the typed UI and synthetic identity journeys through Aspire. Run the repository changed-code verifier, the contract check, backend tests, web build, and Playwright auth coverage. Record first startup, the M1 identity migration, and isolated restore evidence and carry the staged both-mode checks forward into M3 and M4.

### Initial schema acceptance

- **M1-01A.** Given an empty PostgreSQL database, applying the initial migration creates the
  account and session tables. PostgreSQL generates a distinct positive `bigint` account ID for each
  account and enforces uniqueness.
- **M1-01B.** The initial sign-in and session contract uses GUIDs. New product foreign keys use
  the numeric account identity once the M1 migration makes it authoritative.
