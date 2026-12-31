---
doc_schema: english-sprint-doc-v1
doc_kind: source_spec
doc_id: english_sprint.product
title: English Sprint product scope
status: active
version: "1.2"
last_updated: 2026-12-31
owner: builder
language: en
authority: product_intent_scope_outcomes_and_decisions
source_documents:
  - docs/features.md
  - docs/technical.md
---

# English Sprint product scope

English Sprint helps students in Grades 3–5 prepare for IOE using untimed practice and
teacher-scheduled mock exams. The first deliverable is a full-stack localhost release with
about 20 synthetic student accounts and two synthetic staff accounts. Students work with
English questions through a Vietnamese interface. Teachers manage classes, review content
and see results for their classes.
Confirmed decisions govern development. Proposed defaults need Project Owner approval before
they become acceptance requirements. Open questions are tracked by milestone.

## Historical source material and content rights

- Name: **English Sprint – IOE Preparation for Grades 3, 4 and 5**.
- The session recorded a [static demo](https://english-sprint-ioe-345.dochungsanh.chatgpt.site). Its current availability and contents are unverified.
- On 28 December 2026, the v3 release was reported as successfully deployed with 9,000 question records. The original 1,676 records were retained and 7,324 additional records were generated.
- Per grade: 1,500 multiple-choice, 650 fill-in, 500 word/letter-order and 350 listening questions. Total: 3,000 questions per grade.
- Two existing modes: practice across the entire grade bank and a 200-question/30-minute mock exam. Static mock-exam configuration: 110 multiple-choice, 30 fill-in, 35 ordering and 25 listening questions.
- Each attempt selects questions and shuffles options/word tiles, prioritizing less frequently encountered questions based on the device's localStorage. It has a unique exam code and stores progress/history in the same browser.
- Scoring and answer keys are client-side; listening content uses the device's speech synthesis. This is not server-authoritative security, timing or centralized data storage.
- Reported technical tests: 3,000 unique IDs per grade, 200 non-repeating IDs per attempt, a perfect 200-question exam scoring 2,000 points, and preservation of the original records. In simulated completed attempts, all 3,000 IDs per grade were encountered. These were logic simulations, not real-user, load, security or per-question pedagogical assessments.
- There is no evidence that all 9,000 items were manually reviewed; many are variations on common templates. The number of IDs does not equate to 9,000 independent knowledge concepts.

The initial source research prioritized recent provincial-level materials for Grades 3, 4 and 5.
The v3 counts are reported inventory figures. Obtain the authorized revision or export before
reconciling records. Verify provenance and reuse rights before adding third-party content.
Use English Sprint branding and teacher-reviewed materials for independent practice.

## People and outcomes

| Role | Outcome |
|---|---|
| Student | Sign in with a teacher-issued account, work in the registered grade, resume saved work and see personal results. |
| Teacher | Issue and manage accounts for assigned classes, review the question bank, schedule exams and report on class progress. |
| Administrator | Manage staff access, sensitive configuration and audited support. |
| Project Owner | Approve scope, policies, content authorization and the synthetic local release. |

## Confirmed decisions

| PRD decision | Product boundary |
|---|---|
| DEC-01 | Private sign-in through teacher-issued student accounts. Students use accounts issued by their teacher. Access to learning and staff features requires sign-in. |
| DEC-02 | Both modes use the student's registered grade, enforced by the server. |
| DEC-03 | Teachers schedule assignments and set attempt limits. |
| DEC-04 | Students can revise answers until confirmation with feedback in practice, or until submission or expiry in exams. Exam review follows the approved release policy. |
| DEC-05 | The first release runs on localhost using synthetic data. A separate cloud staging environment is authorized for synthetic verification. Real accounts, classroom LAN, a production release and a student pilot require a separate release decision. |
| DEC-06 | Teachers review and approve content. |
| DEC-07 | The grade bank changes over time. Active counts follow publication and archival. The reported historical count of 9,000 is an inventory reference. |
| DEC-08 | Teachers configure exam question count and duration. The default preset is 200 questions and 30 minutes. |

## Product outcomes and release measures

- Students can resume practice and exams after refresh or a device change. Practice feedback follows a saved confirmation. Exam scores use the last acknowledged response and detailed review follows the assignment release policy.
- Teachers can find eligible questions by grade, see the real active count and schedule a mock exam the bank can support. Each exam has distinct questions and a maximum score of ten times the configured question count.
- The local release reconciles each authorized source row, verifies published questions have teacher approval, and proves class-scoped results and exports. Historical bank material and rights must be supplied before verifying a real import.
- Local acceptance uses synthetic accounts and verifies save, expiry and recovery under the target workload.
  Compare reports to server-computed scores. Check onboarding and the first practice questions with
  fixtures. The proposed 90% unaided completion target applies to a future, approved student pilot.

## Delivery scope

The P0 target includes private identity and classrooms, a reviewed versioned bank and listening
assets, resumable practice, scheduled exams, class reports and synthetic release verification.
[Feature records and acceptance](features.md)

Topic and incorrect-question practice, skill analytics, question tickets, standalone exams,
multi-teacher classrooms, homework and audited regrading remain P1 proposals.
Parent accounts, school integrations, large-scale multi-tenancy and native apps are future scope. Deployment, production service targets, external account integration and any transfer of historical browser data require separate decisions. Payments, advertising, public leaderboards, live proctoring and use of official IOE branding are outside the local release.

## Approvals and working decisions

English Sprint uses .NET, Aspire and React for OQ-18. OQ-19 fixes localhost
scope. Specific port and browser acceptance still depend on runtime validation. The synthetic
local demo is the target for OQ-25. Approve staffing, materials, review capacity and demo ownership
before committing dates.

| Needed by | Decision for the Project Owner | Working proposal |
|---|---|---|
| M0/M1 | Confirm remaining credential lifecycle, recovery, grade moves, student data fields and local runtime details (OQ-02/04/16/19/25, AT-20). | Use the approved defaults below. Name the staff password recovery owner. |
| M2 | Approve source rights and revision, review authority and capacity, fill/order variants, listening policy and browsers (OQ-12/14/15/17). | Teacher-approved variants and private standardized audio with replay, subject to browser and accommodation decisions. |
| M3/M4 | Confirm practice filtering and exam bounds/mix, duplicate-set exhaustion, cutoff, void/retry, release timing and prior practice exposure (OQ-05–08/10/11/13). | Practice uses the entire eligible pool. Exams are scheduled, with the all-types mix proposed, full duration from valid start and immediate score. Detailed review follows the approved release event. |
| M5/M6 | Approve retention, exports and reporting, restore targets, release ownership and the old demo disposition (OQ-16/20–25). | Filtered CSV, explicit denominators, no public ranking, isolated restore and a synthetic local demo. |

The Project Owner approved username and password as the sole sign-in method for this release,
teacher-issued usernames with temporary credentials, student aliases, one grade per class and
retained enrollment history on grade changes. The local AT-20 scope covers recovery, audit and
privacy. MFA is outside the local release scope.

The Project Owner approved a default synthetic `admin` account for opt-in provisioning on
isolated cloud staging under DEC-05. It supports staging verification of the existing Admin role.

The Project Owner approves policy and release. The technical owner prepares runtime and recovery
evidence. The authorized teacher reviewer approves content. Individual assignments and decisions
remain pending.

## Implementation roadmap

This sequencing is based on dependencies, not a commitment to schedule or price.

| Phase | Deliverables | Gate |
|---|---|---|
| M0 – Discovery | Confirmed DECs; resolve remaining P0 OQs; localhost stack/runtime, UX, content rights, review plan, preliminary data policy | Project Owner signs off on scope and decisions |
| M1 – Foundation | Repo, reproducible local setup, DB migrations, auth/RBAC, teacher-issued accounts, class/enrollment, local test, basic logs | Unit/integration RBAC, migration smoke |
| M2 – Bank & renderer | Import pipeline, versioning, review/publish, media, question renderer for 4 types, QA count | Reconciliation, active availability, audio QA |
| M3 – Practice | Full-bank session, exposure, per-question feedback, pause/resume, history | AT-01/02/08/13 |
| M4 – Exam | N/D/attempt/schedule config, randomization, snapshot, deadline, navigator + editable saves, idempotency, finalize, result/review release | AT-03–09/14/19 |
| M5 – Teacher/admin | Roster, dashboard, report/export, audit, operational controls | AT-10/15/20 |
| M6 – Local verification & production-grade hardening | Synthetic load of 20+2, security/accessibility, restore rehearsal, logs/health, local runbook, PO testing with dummy accounts | AT-16–18, local acceptance, PO sign-off |
| M7 – Iterate | Weak skills, question tickets/regrade, richer analytics, scaling as needed | P1 approval/feedback |
| M8 – Future deployment/pilot (outside P0) | Select LAN/cloud, TLS, production DB/backup, real data according to policy, teacher/student accounts, UAT for a class of ~20 people | Only after PO approval and production readiness |

M1–M5 may be developed in parallel by module if the team is large enough; M2 reviewer work may take longer than coding. Do not use the 9,000 count as justification for automatically approving content. Sprint/person-day estimates will be prepared once the team, stack, budget and review capacity are known.

## Remaining decision register

### Closed questions

Refer to DEC-01–08 in Section 0.1. The corresponding OQs need not be asked again unless the project owner wishes to change the scope.

| Previous ID | Decision |
|---|---|
| OQ-01 | Private website, student accounts issued exclusively by the teacher; no public registration/guest access. |
| OQ-03 | Both practice and mock exams restricted to the registered grade; enforced by BE. |
| OQ-05 (partial) | Teacher schedules exam sessions and limits attempts; the teacher configures the number of attempts. Standalone exams outside scheduled windows remain an open choice, disabled by default. |
| OQ-06 (partial) | N and D are flexibly configurable by the teacher; 200/30 is a preset, the optional mix remains to be finalized. |
| OQ-09 | Students may return and edit answers if not submitted/expired and the answers have not been revealed; no exam feedback before submission. Practice questions are locked after confirmation and reveal. |
| OQ-14 (partial) | Teacher is the reviewer; the bank need not contain exactly 9,000 questions, and the teacher can add/edit/delete them. Sources and the specific review process require verification. |
| OQ-19 (scope finalized) | Localhost development and isolated cloud staging use synthetic data. Production hosting and the classroom LAN remain deferred. |

### Functional Open Questions

| ID | Open question | Recommended default | Milestone |
|---|---|---|---|
| OQ-02 | Define temporary credential lifetime, first sign-in change and reset procedure. | Teacher issues the username and temporary credential. Student recovery is teacher-led. | M1 |
| OQ-04 | Confirm class capacity and procedures for grade changes. | One grade per class and enrollment history retained. Start with 20 simulated concurrent students in total. | M1 |
| OQ-05 | May students take mock exams independently outside the teacher's schedule, or only opened sessions? Are attempts restored on void/retry? | Teacher-scheduled sessions only by default; standalone as an optional P1 feature; void/retry with audit. | M4 |
| OQ-06 | Does the teacher only need to select N/D, or also each question type, topic/difficulty and mix ratio? Maximum technical N/D limits? | N/D required, All types by default, Fixed mix optional; IOE preset; bounds based on benchmarks, no fixed bank count. | M2/M4 |
| OQ-07 | Does "no duplication" mean different sets or entirely disjoint sets? When pool=N or combinations are insufficient, may sets be identical but reordered? | Different sets when feasible + minimized overlap; block/warn of exhaustion by default, teacher reduces N or adds questions; opt-in exception if approved. | M4 |
| OQ-08 | If a session closes midway through an exam, allow the full D minutes or enforce a hard cutoff? Can a network/host incident qualify for retry or extension? | Start window with full D minutes; no automatic additional time; audited void/retry. | M4 |
| OQ-10 | Scores appear immediately after submission; should detailed explanations be released immediately or after all attempts/the session end? | Immediate score; explanations/keys released after the session to avoid leaks. | M4 |
| OQ-11 | Does Practice need an incorrect-question collection, topic filter and review flags? | Practice through the entire active bank, pause/finish at any time; incorrect-question/topic features P1. | M3 |
| OQ-12 | What variants, punctuation and multiple sequences should fill/order questions accept? | Teacher-approved aliases/policies by version, no automatic fuzzy matching. | M2 |
| OQ-13 | If a question is found to be incorrect after an exam: regrade, award points, omit the item or void the exam? | Teacher verifies, audited regrade/void; no silent score changes. | M4/M5 |
| OQ-14 | Which source banks are authorized, which years/types/difficulty levels take priority? Does the teacher prefer review in batches or individually, and bulk creation/editing? | Teacher reviews by batch + preview and validation; only PUBLISHED questions qualify, flexible count. | M2 |
| OQ-15 | Audio voice/speed/replay in exams and practice, accompanying visuals? | Standard audio stored locally, replay enabled unless a different restriction is approved. | M2/M4 |

### Non-functional Open Questions

| ID | Open question | Recommended default | Milestone |
|---|---|---|---|
| OQ-16 | Approve fields, retention, export and deletion policy. | Use student aliases, minimal data and class-scoped access. | M1/M6 |
| OQ-17 | Which local test browsers/devices? Actual student devices, LAN/audio to be finalized later? | Chrome/Edge desktop + responsive dev testing; actual lab/devices at the future pilot. | M2/M6; future pilot |
| OQ-18 | Development stack is resolved. | .NET, React, PostgreSQL and Aspire, with private local files and disposable process memory. | M1 |
| OQ-19 | Localhost is confirmed. Capture host runtime and acceptance browser details. | Use the existing Aspire configuration and keep real-user topology deferred. | M1 |
| OQ-20 | Future load headroom of 50/100? | 20+2 local synthetic sessions, stress of 50 if host allows; production benchmark later. | M6/future deployment |
| OQ-21 | RPO/RTO, downtime during lessons, backup frequency, PITR capability? | Daily/pre-exam backup, restore test; RPO≤1h/RTO≤4h if WAL/PITR is available; state actual local capabilities. | M6 |
| OQ-22 | Who manages the repo/local runtime, and later production operations? | Developer/PO local README; establish production incident owner/backup owner on deployment. | M6/future deployment |
| OQ-23 | Retain old static URL as demo, disable it or redirect it to production later? Migrate localStorage history? | Do not automatically merge localStorage; static demo does not use production accounts/keys; cloud/redirect when needed. | M6 |
| OQ-24 | CSV/Excel/PDF, best/latest/first, leaderboard? | CSV P0, score/max, percentage and individual attempts; no public ranking. | M5 |
| OQ-25 | Local demo milestone, team size, question bank materials and review time? Real pilot date to be finalized later? | Local demo after P0 using synthetic accounts; real pilot only when approved. | M0 |

## Requirement origins

| ID | Requirement/development | Status |
|---|---|---|
| SRC-01 | Find as many provincial-level IOE English exam papers for Grades 3, 4 and 5 as possible, prioritizing recent years. | C |
| SRC-02 | Students select their registered grade before both practice and mock exams. | C (DEC-02) |
| SRC-03 | Two modes: Practice and Mock Exam. | C |
| SRC-04 | Practice has no time limit; questions are answered one at a time; answers and explanations are shown immediately after responding. | C |
| SRC-05 | Mock exam duration and question count are teacher-configurable; 200 questions/30 minutes is the default preset; 10 points per correct answer; score shown after submission/expiry. | C (DEC-08) |
| SRC-06 | Randomize questions across students using the full bank rather than a few fixed papers. | C |
| SRC-07 | The historical source bank contains 9,000 questions; the new bank has a flexible size and is managed by teachers, including additions, edits and deletions. | C (DEC-07) |
| SRC-08 | Intended use is practice, not commercial activity. | C |
| SRC-09 | Build a production-grade full-stack system with FE, BE, DB and server; current phase is localhost development/testing without real users; future target is approximately 20 students. | C (DEC-05, v1.2) |
| SRC-10 | Accounts are issued by teachers; open self-registration is disabled. | C (DEC-01) |
| SRC-11 | Teachers schedule exam assignments and limit attempts. | C (DEC-03) |
| SRC-12 | Before submission/answer reveal, students can revisit and revise responses. | C (DEC-04) |
| SRC-13 | Teachers review, add, edit and delete questions. | C (DEC-06/07) |

## Risks and dependencies

| ID | Risk | Impact | Mitigation / proposed owner |
|---|---|---|---|
| R-01 | 9,000 records include variants, grammatical errors/ambiguities, unreviewed content | Incorrect scores, unreliable experience | Content reviewer + validation, quarantine, replace/review, UAT |
| R-02 | Official exam provenance/usage rights unclear | Content rights risk | PO verifies, prioritize original/licensed content; do not label official |
| R-03 | K×N exceeds active pool or pool=N, insufficient mix | Zero overlap or unique sets not possible | BR-02, validation/preview, reduce N, adjust mix or teacher adds questions; no duplicate IDs within an exam |
| R-04 | Uneven difficulty across exams | Unfair score comparisons | Difficulty labels + target distributions, pilot stats, group diversity |
| R-05 | Weak internet/computer lab, audio errors | Lost time, student frustration | Audio test, retry, state persistence, incident/retest policy |
| R-06 | Student data exposed | Privacy impact | Least privilege, minimal data, TLS, audit, retention, no public rankings |
| R-07 | Client cheating/answer leak | Unreliable mock exams | Server authoritative, DTO sanitization, release delay; do not claim absolute anti-cheating |
| R-08 | Server/DB outage before or during exam | Incomplete exams/affected scores | Monitoring, backups, restore, maintenance windows, void/retry policy |
| R-09 | Enterprise scope creep | Cost/time exceed a 20-student class's needs | Modular monolith, P0/P1/P2, PO approval, avoid microservices |
| R-10 | Unable to obtain source bank revision | Inaccurate migration | PO provides repo/export; checksum, mapping; do not claim migration has occurred |
| R-11 | Reviewing a large source bank is time-consuming | Small initial active pool | Teacher approves in batches, pilot with suitable N, disclose actual numbers, no 9,000 quota |
| R-12 | Incorrect Aspire configuration, insufficient resources or accidental database reset | Non-reproducible tests, loss of test data | Loopback, persistent volume, test DB guard, backup/restore fixture, README; assess real LAN/host later |

## Future deployment gate

- [ ] PO confirms the start of deployment for real users and selects private LAN or cloud/public access.
- [ ] Infrastructure/TLS, secrets, firewall, backup, monitoring, RPO/RTO and owner approved; load tested on the actual host.
- [ ] Question bank reviewed by the teacher according to actual active count; privacy/retention/export policy and real accounts approved.
- [ ] Pilot with 20 students in class and UAT on actual devices/network; provide URL only to students with issued accounts after sign-off.
- [ ] Migrate authorized schema/bank; do not copy dummy user/result fixtures into production.

## Glossary

| Term | Definition |
|---|---|
| Bank | Versioned question bank; distinguish imported from published/active items |
| Attempt | A practice/exam attempt by an account, with snapshot and state |
| Assignment | Teacher-configured exam session for a class; groups cohort and policy |
| Fingerprint | Hash of canonical question ID set, detects duplicate exam sets |
| Exposure | Number of times a question is served to a student by the server; not the same as the number of answers |
| Quarantine | Temporarily exclude from new pools, retain version/history |
| RBAC | Role-Based Access Control; combined with object-level access |
| Idempotency | Retried operations do not duplicate effects |
| ACK | Server confirmation of successful persistence; not equivalent to a local draft |
| RPO/RTO | Maximum tolerable data loss on recovery / target recovery time |
| SLO | Measurable service quality objective |
| UAT | User Acceptance Testing by business users |
| P0/P1/P2 | Scope priorities; C/P/O are confirmation states |

## Specification contract

This is one of exactly three authoritative English Sprint specifications. Product intent and scope belong here.
Observable behavior belongs in [features](features.md), and architecture and verification belong
in [technical](technical.md).
