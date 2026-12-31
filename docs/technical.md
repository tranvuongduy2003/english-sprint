---
doc_schema: english-sprint-doc-v1
doc_kind: source_spec
doc_id: english_sprint.technical
title: English Sprint architecture and verification
status: active
version: "1.2"
last_updated: 2026-12-31
owner: builder
language: en
authority: architecture_domain_model_data_integrations_operations_and_verification
source_documents:
  - docs/product.md
  - docs/features.md
---

# English Sprint architecture and verification

## Architecture and local topology

Use a .NET modular monolith with Clean Architecture, Domain-Driven Design and CQRS.
Keep pure domain rules in C#, commands and queries in MediatR, EF Core in Infrastructure
and HTTP mapping in thin Minimal API endpoints with explicit Contracts DTOs.
Use ServiceDefaults for API health and OpenTelemetry. Keep `contracts/openapi/api.v1.yaml`
aligned with the runtime contract and generate TypeScript through the repository's Yarn workflow.
React, TypeScript and Vite compose the installed shadcn `base-nova` primitives. The product UI targets
vi-VN, question content uses English, timestamps persist in UTC and display in Asia/Ho_Chi_Minh.

`EnglishSprint.slnx` contains the `EnglishSprint.*` .NET projects. Aspire AppHost orchestrates
the Vite web app, API, PostgreSQL and synthetic seeder. PostgreSQL is authoritative for accounts,
sessions, content, results, audit and durable deadline work. The API uses a bounded in-process
memory cache for disposable entries. Every session authorization checks expiry and revocation in
PostgreSQL, including when memory is empty after restart.

Listening assets will be stored outside the web root with versioned metadata and served through
authorized question or attempt access. Back up the listening assets with PostgreSQL once media
storage is implemented and verify isolated restore. Confirm local socket bindings and keep
dependency endpoints private. The in-memory event channel is available for
non-durable notifications. Deadline processing must recover from downtime through PostgreSQL.

## Cloud staging

The default branch `main` is the development branch and runs CI. Promote selected
commits from `main` to `staging` with provenance-preserving cherry-picks on a
promotion branch. GitHub requires a pull request, a passing promotion check and
passing CI before a rebase merge into `staging`. It blocks direct pushes, force
pushes and deletion. Deployment credentials are scoped to the `staging` environment,
which permits only the `staging` branch.

The `staging` branch uses a separate Render API service, a dedicated synthetic-only Neon
PostgreSQL database and protected Vercel preview deployments. GitHub Actions runs the
local CI suite before releasing the tested commit to Render and publishing the frontend
preview. The frontend proxies `/api` through its own HTTPS origin. Staging session cookies
are Secure, HttpOnly and SameSite=Lax, and authorization remains in the API.
Render terminates HTTPS and the API applies EF Core migrations before starting in Staging.
The staging `admin` fixture requires explicit seeder opt-in and a direct, TLS-verified
connection to the dedicated Neon staging database. The approved synthetic default credential
is scoped to that seeder path. An operator can supply a distinct staging credential.
See [staging deployment](staging.md) for provisioning, validation and recovery.

## Learning modules and capacity

### Module responsibilities

- Identity: login/logout, sessions, roles, rate limiting, account status.
- Classroom: class CRUD, membership/grade policy, roster import, teacher ownership.
- Content: draft/version, taxonomy, review, import pipeline, media references, bank coverage.
- Examination: assignment policy, attempt snapshot, generation, locking, resume/timer, item delivery, scoring/finalization.
- Practice: shared question renderer and scoring core, distinct mode policy, no timer + feedback.
- Reporting: queries by class/user/attempt, export; avoid client-side aggregation.
- Ops/audit: event logs, sweeper, metrics, backup & restore, feature flags.
- Shared domain: typed validation, error format, IDs, timestamps, content sanitization, result invariants.

### Scaling and preliminary sizing

- Future design target: 20 students + 2 teacher/admin users; currently simulated sessions. With preset 200/30, each student averages nine seconds/question, approximately 2.22 saves/s if evenly paced; different N/D and editable navigation change RPS, so measure actual load including repeated saves, fetches and timer updates. Peak bursts occur at simultaneous starts/submissions.
- Proposed localhost load test: 20+2 synthetic sessions; stress 50 concurrent sessions if hardware permits: 50-start burst within 10s, mixed 10–20 RPS depending on workflow, 50 simultaneous deadlines. Confirm by measurement, not average-rate calculation.
- Indicative starting local host: four CPU threads, 8 GB RAM or above (with OS headroom), at least approximately 20 GB free SSD space plus audio/backups. If using container/VM, allocate app 2 vCPU, 2–4 GB and PostgreSQL 1–2 vCPU, 2–4 GB based on load measurements. Estimate audio/media volume by codec and duration; managed services not required. This is sizing guidance, not a benchmark or quote. Test load before choosing configuration.
- Do not preload entire bank to client. Index bank metadata queries, load viewed/authorized items only, batch-create attempt_items, bound connection pool. Dynamic bank may grow; practice snapshots all active pool, consider compact order storage or batch inserts, pagination, one active practice per grade and retention. Preserve version snapshot integrity.
- Cache audio appropriately on localhost; fetch per item through authorized endpoint; no dependence on online CDN/TTS, no caching private answer metadata.

## Data boundaries and integrity

| Area | Records and invariants |
|---|---|
| Identity | Accounts, staff class assignments, classes, grade enrollments and sessions. Class ownership, active enrollment and account state are checked at protected operations. Numeric account ownership is required before introducing product foreign keys. |
| Bank and media | Questions, immutable approved versions, private answer specifications, media versions and source/import dispositions. Publication requires validation, authorization and review. Archive removes a version from future selection and preserves historical references. |
| Practice | Persist the grade pool snapshot and ordered items; record first delivery once, retain drafts and atomically confirm and lock before feedback. |
| Exams | Persist assignment versions, attempt state, ordered pinned items, response revisions and one result per attempt. Scope distinct question-set fingerprints and active-attempt uniqueness to the relevant assignment and enrollment rules. |
| Audit and reporting | Record scoped activity and server-computed results. Audit privileged writes and exports with actor, time and redacted metadata. Keep report aggregates scoped to the same records used for detail. |

## Proposed learning data model

### Logical ERD (P)

```text
users ──< user_roles >── roles
users ──< enrollments >── classrooms ──< exam_assignments
users ──< teacher_classrooms >── classrooms
users ──< attempts >── exam_assignments (nullable: self-practice/self-exam)
attempts ──< attempt_items >── question_versions >── questions
attempt_items ── 0..1 responses
attempts ── 0..1 results (result revisions optional)
users ──< question_exposures >── questions
questions ──< question_versions >── media_assets (optional)
question_versions ──< version_options / version_tokens
import_batches ──< import_rows
users ──< audit_events
attempts ──< report_question_tickets (P1)
```

Entity names are logical; implementation may use JSONB for immutable options/tokens/answer specification and separate constrained columns. Answer specifications remain in private service/DB and are not serialized into exam DTOs.

### Core tables

| Table | Key fields | Constraints / indexes |
|---|---|---|
| users | id, login_id, display_name, password_hash, status, created_at, updated_at | Numeric PK; UNIQUE login_id; no raw password; account status |
| roles, user_roles | role_id/name; user_id, role_id | Composite PK/UNIQUE; FK; least privilege |
| sessions | id/token_hash, user_id, expires_at, revoked_at, last_seen | Unique token hash, expiry index; no raw token if self-managed |
| classrooms | id, name, grade, academic_year, status, created_by | Grade CHECK 3/4/5; archiving class does not delete history |
| enrollments | class_id, student_id, status, joined_at | UNIQUE(class_id,student_id); student index; object-scoped |
| teacher_classrooms | class_id, teacher_id | Composite PK; authorization mapping |
| questions | id, legacy_id, grade, group_id, current_version_id, lifecycle | Nullable UNIQUE legacy_id; grade check; active pointer integrity |
| question_versions | id, question_id, version_no, type, prompt, answer_spec (private), explanation_vi, category/topic/difficulty, source_kind/ref, rights_status, status, media_id, transcript_private, content_hash, reviewer/timestamps | UNIQUE(question_id,version_no), grade index via questions/type/status; immutable published version; partial unique current as appropriate |
| version_options/tokens | version_id, stable_element_id, text, default_index | Unique per version; validate normalized option duplicates |
| media_assets | id, storage_key, content_type, duration_ms, checksum, status | Unique storage_key/checksum optional; no answer in filename |
| exam_configs | id, version, total_questions N, duration_sec D×60, points_per_correct=10, mix_mode ALL_TYPES/FIXED, quotas JSON nullable, filters/policy JSON, status | Immutable versions; positive N/D; fixed quota sum=N; default preset 200/30; no hard-coded total/time |
| exam_assignments | id, class_id, grade, config_version_id, title, open_at, close_at, max_attempts, review_release_at/policy, status | Window check, positive max_attempts, enforced transaction per student+assignment; class-grade, scoped index; govern config changes after start |
| attempts | id, user_id, class_id, grade, mode, assignment_id, config_version_id, total_items_snapshot, duration_sec_snapshot, points_snapshot, attempt_no, state, code, set_fingerprint, cohort_scope_id, started_at, deadline_at nullable, last_viewed_ordinal, revision, finalized_at, reason | Unique code, partial unique active attempt, UNIQUE(assignment_id,user_id,attempt_no), unique fingerprint scope under policy, indexes user/state/deadline/assignment; transactional limit |
| attempt_items | id, attempt_id, ordinal, question_id, question_version_id, permutation JSON, state, delivered_at, last_saved_at, confirmed_at (practice), flagged optional | UNIQUE(attempt_id,ordinal), UNIQUE(attempt_id,question_id); immutable version FK, ordered snapshot; exam editable until terminal, practice locked after reveal |
| responses | id, item_id, answer_payload nullable, status SAVED/SKIPPED/UNANSWERED or practice ANSWERED, correct_private nullable, server_received_at, revision, updated_at | UNIQUE(item_id); exam upsert with revision before terminal/deadline; practice confirm immutable after feedback; final scoring private; optional draft |
| question_exposures | user_id, question_id, served_count, last_served_at, answered_count | Composite PK; idempotent update based on served event/attempt item |
| results | id, attempt_id, result_version, correct_count, wrong_count, skipped_count, unanswered_count, total, score, max_score, elapsed_sec, scoring_version, finalized_reason | Unique current result or append-only revisions; total=N snapshot, max_score=10×N; count/score checks; reporting index |
| import_batches / import_rows | batch_id, actor, format, status, counts, source checksum, row_number, legacy_id/error codes | Idempotency; reports; restricted original data access |
| audit_events | id, actor_id nullable, action, object_type/id, class_id, time, outcome, sanitized_metadata, request_id | Append-only access controls; time/action indexes; no passwords/plaintext answers/current exam transcript |
| idempotency_records (if needed) | actor, endpoint/key, request_hash, serialized safe response, expires_at | UNIQUE(actor,operation,key); TTL; reject same key with differing payload |

### Technical integrity

- FK constraints with migration tests, indexes on frequently scoped queries; explicit delete/archive policy. Do not cascade-delete educational history upon routine question archiving.
- Immutable version reference ensures auditability. Current-version pointer must reference a version of the same question as enforced by domain/DB constraint.
- Timezone-aware server timestamps TIMESTAMPTZ; store UTC, ISO-8601 API; UI local time.
- Attempt creation and finalization use transactions. READ COMMITTED + row locking/unique constraints may suffice; concurrency testing required; use per-assignment advisory lock if generation conflicts persist. Avoid global locking bottlenecks.
- Persist sequence/permutation, latest saved responses/revisions and configuration snapshot; no randomized regeneration on reload; navigation unrestricted within exam snapshot before terminal. Minimize stored data: exposure counters rather than unrestricted behavior telemetry.
- Version-controlled migrations; forward-compatible rollback strategy. Backfill and verify constraints before tightening.
- Prefer anonymizing users and detaching personal identifiers for legitimate deletion requests; retain aggregate data only where policy permits. Exact retention in OQ-16, not a legal conclusion.

## Identifier Policy

Entity, aggregate, actor and foreign-key identifiers use C# `int` or `long` and PostgreSQL
`integer` or `bigint`. Version IDs and references follow the same policy. Expose numeric IDs
as OpenAPI integers and verify round-trip through the JavaScript client.

**Baseline exception.** The initial schema includes a unique, PostgreSQL-generated `bigint` account
identifier. Authentication and session ownership still use GUID references until M1.
Keep opaque session credentials in the existing authentication exception. Any separately
named third-party public UUID follows the repository's
`id-policy: external-id` annotation and documentation rule.

## Cutover and consistency

- **Identity.** Apply `InitialCreate` to an empty database. Before the M1 identity change, back up
  the database, use the generated account IDs for numeric references, and validate ownership
  mappings and row counts. Resolve roles through an approved mapping and revoke existing
  sessions. Rehearse first startup, the M1 identity change and isolated restore.
- **Import.** Inventory the authorized source revision, checksum and actual counts. Preserve
  the source read-only and map question, option, token and audio references deterministically.
  Reconcile every row and verify idempotent reimport. Synthetic fixtures support development
  while historical materials are pending.
- **Exam start.** Under a transaction, authorize the enrollment, check window and quota,
  validate supply and persist the exact configured count with pinned versions and layout.
  Enforce database uniqueness, bound collision retries and roll back failed starts with
  quota intact.
- **Exam finish.** Serialize valid response revisions and finish, use the server deadline and
  reject mutations at or after it. Grade latest acknowledged responses, enforce one result per
  attempt and recover overdue work after restart. Return only the detail authorized for the
  current review state.

## Learning API and data integrity

Keep existing auth and profile routes under `/api`. Define versioned learning operations in the
committed OpenAPI contract before generating the web client. Return explicit DTOs with UTC
timestamps and consistent ProblemDetails. Paginate scoped lists and send sensitive attempt
responses with `Cache-Control: no-store`. Treat grading as a server operation.

Use scoped idempotency keys on attempt start, save, skip, confirmation and finish. A matching
retry returns the previous outcome. Reject key reuse with different content and reject stale
answer revisions. Display saved status only after acknowledgement. Expose actionable errors for
unavailable banks, closed windows, exhausted quota, stale revisions and finalized attempts.

Enforce numeric foreign keys and indexes on class, enrollment, version and attempt queries.
Require a question's current version to belong to that question. Keep attempt snapshots and
educational history intact when a question is archived. Scope locks and uniqueness constraints
to attempts and assignments. Preserve response revisions and server timestamps through restart.

The catalogue and payloads below describe proposed learning contracts. Learning paths are
relative to `/api/v1` unless shown in full. The committed OpenAPI file describes the implemented API.

### Proposed endpoint catalogue

| Method + path | Actor | Purpose |
|---|---|---|
| POST /api/auth/login and POST /api/auth/logout | Account holder | Existing sign-in and session revocation routes |
| GET /api/auth/me and GET /grades | Authenticated/Student | Current roles/enrollment; only registered grade + live published counts |
| POST /classes; GET /classes/{id}/students | Teacher/Admin scoped | Create classroom, roster |
| POST /classes/{id}/students | Teacher/Admin scoped | Issue student accounts and enrollment; batch import; audited reset endpoint |
| PATCH /classes/{id}/enrollments/{studentId} | Teacher/Admin scoped | Update/disable/grade policy |
| GET /bank/availability?grade=... | Teacher scoped | Active counts by type/filter; validate N/mix; preview overlap capacity |
| POST /exam-configs | Teacher scoped | Create immutable config N/D, points=10, optional mix, filters; preset |
| POST /classes/{id}/assignments | Teacher/Admin scoped | Schedule, grade, config version, max_attempts, review policy; validate bank |
| PATCH /assignments/{id} | Teacher/Admin scoped | Policy transitions/config version before attempts; reject changes affecting active snapshot |
| GET /assignments/{id}/status | Teacher/Admin scoped | Roster progress, used/remaining attempts, no current answer keys |
| GET /me/assignments | Student | Available scheduled assignments, remaining attempts |
| POST /attempts | Student | Create/resume active attempt; enforce window/grade/limit; snapshot configuration |
| GET /attempts/{id} | Student owner | State, N, D, server_now, deadline, last_viewed_ordinal, answered counts, max_score, navigation statuses |
| GET /attempts/{id}/items/{ordinal} | Student owner | Sanitized authorized item; arbitrary exam ordinal 1..N; current saved answer/revision; practice reveal only for confirmed items |
| PUT /attempts/{id}/items/{itemId}/answer | Student owner, exam | Idempotent save/update/clear before deadline/submission; expected_item_revision; no correctness |
| POST /attempts/{id}/items/{itemId}/skip | Student owner | Editable exam skip; practice policy; idempotent |
| POST /attempts/{id}/items/{itemId}/confirm | Student owner, practice only | Save + grade + lock + feedback; reject exam route; no answer leak |
| POST /attempts/{id}/finish | Student owner | Explicit final submission; server worker auto-submit; idempotent |
| GET /attempts/{id}/result | Student owner / Teacher scoped | Score/max, counts, time, release |
| GET /attempts/{id}/review | Authorized after release | Paginated answers/explanations according to mode/release, no editing |
| GET /me/attempts | Student | Own history |
| GET /classes/{id}/reports; GET /classes/{id}/reports/export | Teacher/Admin scoped | Report/filter CSV, audit |
| GET /teacher/questions | Teacher reviewer scoped | Search/filter versioned bank, dynamic counts |
| POST /teacher/questions | Teacher reviewer scoped | Create draft |
| POST /teacher/questions/{id}/versions | Teacher reviewer scoped | Edit as new version |
| POST /teacher/question-versions/{id}/review | Teacher reviewer scoped | Approve/reject/publish/quarantine |
| DELETE /teacher/questions/{id} | Teacher reviewer scoped | Archive/soft-delete, preserve references; confirm/audit; report affected future assignments |
| POST /teacher/imports; GET /teacher/imports/{id}; POST /teacher/imports/{id}/commit | Teacher reviewer scoped | Batch import/dry-run/status/commit draft |
| POST /teacher/media | Teacher reviewer scoped | Persistent local audio upload, validation |
| GET /media/{id}/access | Authorized | Scoped playback for authorized item/review, local media |
| GET /admin/audit | Admin scoped | Sanitized audit pagination |
| GET /health/live; GET /health/ready | Infrastructure | Minimal liveness/readiness; localhost/internal network |

### API examples (illustrative)

**Teacher creates configuration** POST /api/v1/exam-configs:
```json
{
  "total_questions": 50,
  "duration_minutes": 15,
  "mix_mode": "ALL_TYPES",
  "points_per_correct": 10
}
```
If FIXED, include per-type quotas summing to 50. BE returns config_version_id, max_score=500 and validation. Teacher may use the 200/30 preset or create another config. POST assignment with class_id, grade, config_version_id, open_at, close_at, max_attempts and review_policy.

**Start** POST /api/v1/attempts with Idempotency-Key:
```json
{
  "mode": "EXAM",
  "grade": 4,
  "assignment_id": 42
}
```

Response 201 (or 200 on resume):
```json
{
  "attempt_id": 1201,
  "mode": "EXAM",
  "grade": 4,
  "state": "IN_PROGRESS",
  "exam_code": "4-A1B2C3D4",
  "total_items": 50,
  "duration_sec": 900,
  "max_score": 500,
  "current_ordinal": 1,
  "started_at": "2026-12-30T01:00:00Z",
  "deadline_at": "2026-12-30T01:15:00Z",
  "server_now": "2026-12-30T01:00:00Z",
  "attempt_no": 1,
  "max_attempts": 2,
  "revision": 1
}
```

**Exam item** GET /api/v1/attempts/1201/items/1
```json
{
  "item_id": 3101,
  "ordinal": 1,
  "type": "CHOICE",
  "prompt": "Choose the correct word.",
  "options": [
    {"id": 31, "label": "school"},
    {"id": 29, "label": "apple"},
    {"id": 32, "label": "chair"},
    {"id": 30, "label": "book"}
  ],
  "state": "UNANSWERED",
  "saved_answer": null,
  "item_revision": 1
}
```

Exam payload has no answer key/correct_option_id, explanation, transcript, private correctness data or complete bank. saved_answer is only that student's selected response. LISTEN has an opaque media reference; ORDER contains token IDs/text; FILL has input limits.

**Save/update exam** PUT /api/v1/attempts/{id}/items/{itemId}/answer with Idempotency-Key:
```json
{
  "answer": {"option_id": 29},
  "expected_item_revision": 1
}
```
FILL uses answer.text; ORDER uses answer.token_ids. Response: accepted=true, item_state=SAVED, item_revision=2, saved_answer, progress, server_now. Changing a selection before deadline uses a new key and revision=2; server overwrites the current response. Clearing returns UNANSWERED; skipped items remain revisitable. Do not return correctness. The practice confirm endpoint returns correct/canonical_answer_display/explanation_vi/transcript when permitted and locks the item.

**Submit exam** POST /api/v1/attempts/{id}/finish with separate key, body confirm=true. FE sends only after student confirmation, flushing pending saves if time remains; server handles expiry. GET result:
```json
{
  "attempt_id": 1201,
  "state": "SUBMITTED",
  "total": 50,
  "correct": 37,
  "wrong": 8,
  "skipped": 2,
  "unanswered": 3,
  "score": 370,
  "max_score": 500,
  "elapsed_sec": 792,
  "review_available": false
}
```

### Errors and idempotency

| HTTP | Code | FE action |
|---|---|---|
| 400/422 | INVALID_INPUT / INVALID_ANSWER / INVALID_CONFIG | Specific error; retain input; N/D/mix/limit validation |
| 401 | UNAUTHENTICATED | Sign in again; resume if time remains |
| 403 | FORBIDDEN / GRADE_NOT_ALLOWED | Deny access; contact teacher |
| 404 | NOT_FOUND | Do not disclose unauthorized object; consistent 403/404 policy |
| 409 | ACTIVE_ATTEMPT / STALE_REVISION / ITEM_ALREADY_REVEALED / ATTEMPT_FINALIZED | Refresh; latest answer/revision; no editing revealed practice item or terminal exam |
| 409 | BANK_INSUFFICIENT / DUPLICATE_SET_EXHAUSTED | Notify teacher; do not consume attempt or start timer; reduce N/mix or add questions |
| 409/410 | EXAM_EXPIRED / WINDOW_CLOSED / ATTEMPT_LIMIT_REACHED | Navigate to result/notification; do not reset deadline or create new attempt |
| 429 | RATE_LIMITED | Retry with backoff, retain state |
| 5xx | SERVER_ERROR | Error + correlation ID; idempotent retry |

Idempotency-Key for start/save/update/skip/confirm/finish. Same key+payload returns prior outcome (does not overwrite a newer save); different payload conflicts. Expected item revision prevents stale writes; BE verifies attempt state/deadline and ownership. Finish versus save uses transaction locks; no double-grading or writing after finalization. UI displays "Saved" only after ACK.

## Security and operations

Sign-in uses username and password with server-side HttpOnly cookie sessions. PostgreSQL
stores a unique normalized username per account. Email is a profile field. Teacher-issued student
credentials and the numeric identity cutover are separate M1 slices. Enforce role and object scope
server-side, with active enrollment and revocation checks for protected requests. Handle CSRF,
rate limiting and session expiry through the approved identity design. Apply least access to
media and to answer-bearing records. Keep answer keys, explanations and private transcripts
out of in-exam payloads and metadata. Redact credentials, user data, answer contents and
session values from logs. Track request latency and errors, import dispositions, expiry lag
and start/finalization outcomes. Guard synthetic seed/reset so that fixtures can be provisioned
only on loopback development databases or in the approved staging seeder path. Student data fields, password recovery and retention are product
approval gates.

### Practical threat model

| Risk | P0 mitigation |
|---|---|
| Student obtains key via source/DevTools | Server retains answers/explanations; sanitized DTO by mode/release; no bank JS/key distribution; no correct ordering in media path |
| Changing clock/reloading to cheat timer | Server deadline based on config snapshot; persistent state; timer display only |
| Student changes score payload or another question ID | DTO validation, ownership, item belongs to attempt/current, server grading, constraints |
| Guessing peer class/attempt IDs or changing requested grade | RBAC + object-level access, authoritative grade enrollment, numeric IDs authorized by resource ownership, negative tests |
| Double submit, stale edit, multi-tab, excess attempt starts | Idempotency/revisions, DB uniqueness, row locks; enrollment/assignment limits; serialize save vs finalize |
| Brute-force password/class code | Appropriate account/IP rate limits, short-lived invite/reset, monitoring and approved staff recovery |
| XSS through imports/rich text | Sanitization/escaping in FE, CSP, file checks; no HTML/script execution from content |
| SQL injection/CSV injection | Parameterized ORM/queries, allowlisted filters; escape formula injection in CSV export |
| CSRF/session theft | Secure HttpOnly SameSite cookie, CSRF token/origin checks, TLS, rotation/revoke, logout |
| Logs/backups expose children's data | Redaction, encryption, restricted access, retention, no key/credential logging |
| Malicious upload | MIME/content checks, size limits, storage outside executable path, least privilege, malware scanning if available |
| Bots or resource exhaustion | Rate limits, max request size, pagination, bounded generation retries/DB pool |
| Shared-device use | Clear logout, no credentials/keys/exam answers in localStorage; private data browser cache no-store |

### Student privacy (P)

- Collection purpose: authentication, class placement and learning assessment. Minimize to alias/display name, grade, class_id, results and access information required for security. Avoid requesting exact birth date, national ID, address, phone, images, biometrics, location or child's third-party accounts.
- Local server does not mean risk-free; currently bind loopback, no LAN/Internet exposure, private DB. Do not collect/import real PII in dev/test. Consider networking only after PO approves deployment/security. No camera/microphone monitoring; playback audio is learning content, not student recording. No advertising analytics or unnecessary third-party tracking.
- Teachers view only assigned classes; students view only themselves; reviewers do not access PII unless separately authorized; admin support access is need-to-know and audited.
- Provide understandable data processing notices to students/teachers; school/parent approval process where appropriate, and a contact for access/correction/deletion requests. Do not assert specific legal compliance without verifying deployment context.
- Proposed retention: attempts/results during academic year plus PO-approved period; time-limited and access-limited audit/logs; scheduled backup expiry. Resolve retention, deletion/anonymization, promotion and request workflow under OQ-16. Do not use real data in dev/staging.
- Incident detection: isolate, revoke credentials, preserve minimal logs, notify responsible person and follow incident procedure; see backup and recovery below.

## Monitoring and recovery

- Local metrics/structured logs: health/5xx/p95, CPU/RAM/disk, DB connections, worker heartbeat, overdue backlog, imports/audio, backup status and auth errors. Do not log secrets/current keys or real PII.
- Dev console/log rotation, health checklist. Cloud tooling or 24/7 alerts not required now. Define production monitoring/runbook when deployment owner and infrastructure exist.

### Backup & recovery

- Test PostgreSQL and local media-volume backup; restore to separate test DB/volume, compare counts/hash and sample attempts/responses/results/media. No real data.
- Backup before schema changes or reset; explicit confirmation/environment guard for dev reset. No committed production RPO/RTO yet; future production needs off-host backups, retention, restore drills and incident policy.
- Simulated disconnect/restart tests: deadline does not reset, latest ACK is restored, auto-submit at expiry, no double-grading. No need to keep host running throughout a class lesson now; that requirement arises only at real deployment.


## Question bank import and release

### Sources and prerequisites

Obtain an **authorized** checkout/export from v3 repository/site or source file supplied by the Project Owner. The reported static version contains JS data and legacy IDs by grade; acquire the correct revision, check checksum and mapping. The historical source bank must be supplied separately. Validate the received inventory and review status.

### Pipeline

1. Inventory source version (historical v3 with 9,000 records if fully available), store checksum/count/schema; preserve read-only; exact count not required to proceed.
2. Convert to canonical JSON/CSV import: legacy_id, grade, type, prompt, options, answer, explanation, category, group, tokens/joiner, text audio/transcript, origin. Preserve origin when known; explicitly mark unknown.
3. Normalize Unicode and map type/grade; generate stable option/token IDs; preserve answer mapping; identify aliases/difficulty as requiring review.
4. Automated validation of 100%: schema, actual total/type counts (not fixed), duplicate IDs, prompt/audio duplication, answer ∈ options or reconstructable order tokens, missing explanations, invalid grade/text, rights metadata. Report near-duplicates; do not claim pedagogical review completed.
5. Import into DB as DRAFT/QUARANTINED on errors, with import_id and row errors; reconcile every source ID to imported or explicitly mapped rejected; no lost rows; idempotent rerun.
6. Teacher personally reviews subject-matter quality, creates revisions if needed, checks audio, grade level, possible multiple free-text answers, context, pronunciation/vocabulary and source rights. PUBLISHED only when policy is satisfied.
7. Audio: static listening items contain TTS text. Propose generating audio files from valid transcripts using a licensed/authorized standard voice. Create asset mapping and checksum; QA audio; avoid device-dependent voices that could make organized exams unfair.
8. Reconcile actual counts per grade/type/status; no fixed 3,000-per-grade count. Teacher adds/edits/deletes/approves as needed. Exam requires only a sufficient active pool according to assignment N/mix; no requirement to replenish to 9,000.
9. Simulate generation/coverage per grade, validate randomization and scoring; teacher UAT.
10. Cutover: import approved release into local DB, with ongoing dynamic teacher management; old static site is demo-only or disabled under OQ-23; do not automatically migrate localStorage history due to unreliable identity. If necessary, separately collect export and mapping consent.

### Content release gate

- Reconcile status for all imported source records; do not release answer keys not approved by the teacher.
- Display accurate active counts by grade/type; no schema errors or answer mismatches in pool.
- Establish source and usage rights; assess variant quality and near-duplicates.
- Teacher approves difficulty criteria, grammar, pronunciation standards and fill/order scoring; reviewer staffing/workflow is a major dependency.
- Report imported, approved/published, quarantined, replaced counts and review completion rate. Do not equate import count with quality.

## Verification strategy

- Run the changed-code verifier and applicable CI checks. Test pure rules with unit tests,
  persistence, migration and races with PostgreSQL integration tests, and authorization and
  contract shapes at the API. Verify the generated web client and test core journeys in
  Playwright. Use a controllable clock for exact deadline boundaries.
- Exercise duplicate and retried requests, cross-class access, stale revisions, save-versus-
  submit, network loss after an ACK and overdue work after restart. Include approved browsers,
  keyboard and focus, 360 px layout, zoom, Vietnamese input, listening and privacy checks.
- Record host and fixture sizes. The local capacity target uses 20 students plus two staff and a 9,000+
  synthetic question fixture, with 50-session stress if the host permits. Under target load
  measure p95 ≤500 ms for question fetch/write, ≤2 s for preset exam creation and reports,
  and expiry processing p95 ≤15 s with a normal-operation maximum of 60 s.
- Verify actual loopback bindings, private dependencies and offline core flows after setup.
  Restore PostgreSQL and media to isolated volumes, comparing counts, sample attempts/results
  and media checksums and playback. Record recovery time and rollback evidence.

| NFR area | Proposed checks for the synthetic release |
|---|---|
| Capacity and performance (01, 02, 03, 14) | Record p50/p95/p99, errors, host characteristics and fixture counts. Target a usable initial quiz within three seconds, load media on demand, and test pagination. |
| Availability and recovery (04, 07, 08, 16, 21, 22) | Verify process health, restart, no lost acknowledged answers, isolated DB and file restore, offline core operation and guarded seeding. Real deployment owns uptime and recovery objectives. |
| Security and privacy (05, 13) | Verify session/cookie and CSRF policies, cross-role and ownership denials, rate limits, media access and log/export redaction. |
| Timer and network (06, 18) | Timestamp against server time, target two seconds or less display deviation when synchronized, reject late writes and test reconnect, retries and expiry races. |
| Accessibility, localization and audio (09, 10, 17, 19) | Target WCAG 2.2 AA for core flows. Check Vietnamese IME, formatted counts, browser/device coverage, listening playback and retry. |
| Observability and maintainability (11, 12) | Track latency/errors, DB health, attempt state, expiry lag and import outcomes. Run checks in CI and record upgrade/rollback evidence. |
| Content quality and portability (15, 20) | Validate and reconcile all source dispositions, approved active versions, asset checksums, bank version export and scoped result CSV. |

## Non-functional Requirements (NFR)

All parameters below are **proposed production-grade targets (P)**. Local acceptance plans use localhost fixtures and synthetic data, 20+2 simulated sessions (stress 50 if hardware permits), authorized bank and a 9,000+ record fixture; report p50/p95/p99 and errors. No real users or LAN pilot currently. Remeasure production SLOs and acceptance on actual devices once deployment is approved. Do not report targets as achieved performance.

| ID | Category | Measurable requirement |
|---|---|---|
| NFR-01 | Capacity | Design for 20 concurrent students + 2 staff; local test with 20+2 synthetic sessions, stress 50 if host permits, burst start/finish; no duplicate active attempt or double result. Benchmark real deployment later. |
| NFR-02 | API latency | p95 ≤ 500 ms for fetch/save/update/skip/practice confirm under target load; p95 exam creation ≤ 2s with N preset; report ≤ 2s; record benchmarks for other N; exclude audio download. |
| NFR-03 | FE performance | Initial quiz usable within 3s on computer-lab-class machine and test network; non-blocking interaction afterward; audio loaded on demand. Measure on representative device; do not bundle entire bank. |
| NFR-04 | Availability | Current local phase: service health/restart, no real-user uptime SLA. Classroom-hour availability target, 99.5% monthly and maintenance policy considered only at real deployment. |
| NFR-05 | Auth/security | Authentication + object scope, loopback only, private DB, password hashing, session/CSRF/XSS/SQLi/rate limiting; test secure-cookie/TLS config. HTTPS mandatory for public production; dev HTTP only localhost with synthetic data. |
| NFR-06 | Deadline accuracy | Deadline based on duration_sec snapshot D×60; UI deviation ≤2s when online/synchronized; reject late save/update; finalization job p95 ≤15s after deadline, max 60s under normal operation. |
| NFR-07 | Consistency/durability | Zero lost ACKed answers in reload/service restart tests; unique attempt/item/result; transactional finalization; race tests. Whole DB instance loss governed by RPO; do not promise zero loss in all disasters. |
| NFR-08 | Backup/recovery | Local test: backup synthetic DB/media, verify restore, backup before schema change; proposed future production RPO/RTO ≤1h/≤4h if PITR suitable, subject to infrastructure approval. No current SLA commitment. |
| NFR-09 | Accessibility | Target WCAG 2.2 AA for core flows (keyboard, contrast, labels, focus, text resize, alt/feedback); manual and automated checks; listening accommodations require specific approval. Do not claim certified compliance. |
| NFR-10 | Compatibility | Stable Chrome/Edge versions used by school; mobile Android Chrome/iOS Safari if needed; responsive ≥360 px. Confirm device list OQ-17. Test actual audio playback. |
| NFR-11 | Observability | Metrics for API errors/latency, DB health, attempts started/finalized/expired, overdue sweeper and import errors; structured logs with correlation ID and redaction; alert if 5xx >1% over 5 minutes or persistent p95 threshold breach (proposed tuning). |
| NFR-12 | Maintainability | Type checks, lint, unit/integration/E2E CI; module boundaries; versioned migrations; OpenAPI; runbook; code review; required invariant tests, not coverage percentage alone. |
| NFR-13 | Privacy | No unnecessary PII, individual accounts, no default public leaderboard; audited exports; approved deletion/retention policy, restricted access, synthetic test environment data. |
| NFR-14 | Scalability | Support growth in classes/records with indexes/pagination; increase resources first, consider cache/worker when measurements require it; no hard-coded 20 learners. |
| NFR-15 | Content quality | 100% active questions validated and teacher-approved; reconcile actual source records, dynamic counts, media checksum, quarantine errors; no mandatory 9,000 active questions. |
| NFR-16 | Release safety | Separate local test/staging from real data; reproducible builds, backup/migration/rollback; do not update/restart host during active exam except incident. Cloud later requires staging/prod isolation. |
| NFR-17 | Localization | UI vi-VN, question content en; UTC storage, Asia/Ho_Chi_Minh display; Unicode Vietnamese diacritics, local numeric formatting (e.g. 2.000); keyboard/IME compatibility. |
| NFR-18 | Network resilience | Refresh/reconnect does not reset timer/state; clear saved/error state; exponential retry; no offline points after deadline; simulate packet loss. |
| NFR-19 | Media quality | Audio playable on target browsers, clear pronunciation and accurate transcripts, consistent volume if feasible; URL does not contain answer; retry and audio test before exam. |
| NFR-20 | Data portability | Authorized result CSV and bank version exports; DB/media backup and restore documentation; no browser/client data lock-in. |
| NFR-21 | Cost/ops | Local dev/testing, no paid hosting/domain or real accounts; use development host and local resources. Real deployment budget not required now. |
| NFR-22 | Local development portability | Start/stop/restart via Aspire AppHost; persistent volumes, loopback only; core flows offline after setup; safe synthetic seed/reset; synthetic concurrency testing; cloud/LAN migration later. |

**SLO scope:** Currently report localhost tests and simulated technical incidents only; no real SLA. When deployed for real users, remeasure based on host/LAN/cloud, exam hours, maintenance, backups and owner (OQ-19–22); do not arbitrarily exclude errors to improve metrics.

### Test levels

| Level | Scope |
|---|---|
| Unit | Normalization/aliases/order, point formula, quota/randomizer, fingerprint, policy/deadline, status transition |
| Property-based | Multiple seeds: quota, unique IDs, valid options/token mapping, score invariants, nonnegative counts; insufficient pool/overlap |
| Integration | PostgreSQL transactions, idempotency, enrollment/RBAC, item locks, timeout sweeper, import versioning, audio access |
| E2E | 3 grades × 2 modes × 4 types, login, skip, feedback, resume, exam auto-submit, reports/import flows |
| Load/concurrency | 20 students + 2 staff, stress/burst of 50 if supported by the host; simultaneous starts, save/update/finish race, reporting during exams, overdue worker |
| Security | IDOR, auth bypass, response key leak, XSS, injection, CSRF, rate limiting, sensitive logs, role checks |
| Accessibility & compatibility | Keyboard-only, screen reader sample, zoom, mobile/desktop, English audio, input IME |
| Data migration | Hash, row/grade/type/status reconciliation, import repeat, preserve legacy IDs, version changes |
| DR/ops | Restore sample DB/media, deployment rollback, service restart, network interruption, clock sync |
| Local acceptance / future UAT | Currently, the PO/developer runs simulated roles, checklist/E2E and synthetic load tests; no real students. Computer lab/device UAT and a student pilot are deferred to the subsequent deployment gate. |

## Feature completion

Match each milestone's tests to [feature acceptance](features.md) and [product scope](product.md).
Record test commands and results, open approvals and release evidence in the applicable spec.
