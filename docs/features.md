---
doc_schema: english-sprint-doc-v1
doc_kind: source_spec
doc_id: english_sprint.features
title: English Sprint features and acceptance
status: active
version: "1.2"
last_updated: 2026-12-31
owner: builder
language: en
authority: observable_product_behavior_acceptance_and_delivery_status
source_documents:
  - docs/product.md
  - docs/technical.md
---

# English Sprint features and acceptance

## Delivery snapshot

The foundation covers private sign-in, sign-out, session bootstrap and an admin policy check.
M1 introduces username and password as the sole sign-in credentials, starting with the
synthetic accounts. Public registration is unavailable. Teacher account issuance and learning
workflows are tracked in the milestones below.
Proposed requirements stay subject to Project Owner approval. The [spec index](specs/README.md)
tracks implementation order.

| Milestone | Feature records | Acceptance |
|---|---|---|
| M1 | Private identity, classrooms and grade scope | AT-01/08/10/20 identity portions |
| M2 | Versioned bank, shared question renderer and listening | AT-11/12/13 |
| M3 | Resumable practice and personal practice history | AT-01/02/08/13 |
| M4 | Scheduled mock exams and exam history | AT-03–09/14/19, both-mode checks in AT-01/08/13 |
| M5 | Class reports, exports, administration and support | AT-10/15/20 |
| M6 | Local release | AT-01–20 for approved P0, including AT-16–18 |

## Roles and permissions

### Personas and needs

| Role | Needs | Responsibilities |
|---|---|---|
| Student | Fast access, easy grade selection, readable text, audible questions, progress and scores | Complete own work; do not access peers' data |
| Teacher | Issue accounts, manage ~20 students, administer exams, configure tests, manage bank, review results | Manage assigned classes, personally review additions/edits/deletions and publish questions |
| Content administrator | Import, review, edit, approve and quarantine faulty questions | Ensure provenance, answers, explanations and suitability; no default access to student data |
| System administrator | Manage accounts, classes, configuration, operations and security | Manage permissions, monitor audit trail and provide technical support |
| Project Owner / Product Owner | Approve scope, content and acceptance criteria | Decide Open Questions and approve production releases |

The teacher **is the content reviewer**; by default the Teacher account receives reviewer permissions within assigned bank/class scope pursuant to DEC-06. At a scale of approximately 20 students, a teacher may also act as admin, but system permissions remain separated and critical administrative actions are audited. A separate reviewer role is an extensibility option only.

### RBAC matrix (P)

| Permission | Student | Teacher | Content reviewer | Admin |
|---|---|---|---|---|
| Complete and view own attempts | Yes | Not by default | No | Not by default |
| Issue student accounts and manage assigned-class enrollment | No | Yes | No | Yes |
| Create/open/close class exam assignments | No | Yes | No | Yes |
| View individual student results within class | Own only | Yes | No | As required for support, audited |
| Export class results | No | Yes | No | Yes, audited |
| Create/edit question drafts | No | Yes, within assigned bank | Yes (extension) | Subject to granted content permission |
| Review/publish/quarantine/archive questions | No | Yes, within assigned bank | Subject to permission (extension) | Subject to granted content permission |
| Manage users and system configuration | No | No | No | Yes |
| Access audit records | No | Class-scoped actions if authorized | Authorized content actions | Yes |

The BE checks permissions at every endpoint and object ID; hiding UI buttons is not a substitute for authorization. A teacher of class A cannot read/edit class B even if they know its ID. Do not use shared admin accounts. Separate administrative and learning-content access to minimize privileges.

## User journeys and UX

### Site map

- Unauthenticated (localhost dev/test): login and help/privacy only; no registration/guest access and no questions/answers.
- Student: Home → select grade → Practice/Mock Exam → instructions → questions → results → history/incorrect questions (P1).
- Teacher: Dashboard → Classes → Issue Accounts/Students → Bank (add/edit/delete/review) → Create/Schedule Assignment/Configuration → Results → CSV Export.
- Content: Bank → filters → editor/preview → batch import → validation → review → publish/quarantine.
- Admin: Users/Roles → classes → configuration → audit → system status.

### Student journey – practice

1. Sign in using a teacher-issued account; BE verifies enrollment and displays only the registered grade. The student confirms the grade and cannot select a different one via UI/API; contact the teacher if incorrect.
2. Select Practice, view the "No time limit" information and either resume a previous session or start a new one.
3. The server creates a session with an ordered list of eligible questions within the grade, prioritizing unseen/less encountered items. No requirement to load the entire bank or answers.
4. Display one question, its type and appropriate instructions; enter/select/rearrange tiles/listen.
5. Press Confirm → server request → save response → return correct/incorrect status, correct answer and explanation; listening transcript may appear after confirmation if enabled.
6. Before Confirm and before seeing the explanation, the student may edit/change the selection. After receiving the answer, lock that question against result changes. Read-only review is permitted. Press Next Question; reload restores question and feedback. Unconfirmed drafts do not count toward practice scores.
7. End at any time or complete the session; show correct/incorrect/skipped counts and accuracy, and save history.

### Student journey – mock exam (C/P)

1. Sign in → confirm registered grade → Mock Exam → select an open teacher assignment (standalone attempts only if the teacher enables a controlled configuration).
2. View assignment name, number of questions N, duration D minutes, remaining attempts, maximum score 10 × N, opening/closing window and audio instructions. Reference IOE preset N=200, D=30; other examples include 20 questions/10 minutes or 50 questions/15 minutes.
3. Press Start Exam → BE checks enrollment, schedule, attempt limit and bank, and creates an atomic attempt with configuration snapshot, started_at, deadline_at and exam code. Timer begins only on successful start.
4. Display each question, with a numbered navigator from 1 to N and unanswered/saved/flagged states (P). The student selects/enters/rearranges/listens, uses **Save and Next**, **Previous Question**, **Next Question**, or selects a number to revisit. Questions may be skipped and revisited. Responses may be edited or cleared at any time before submission/expiry; changes are saved by the server and update the revision.
5. Do not display correctness, answers, explanations or transcripts during the exam. Saving an answer is distinct from submitting the exam; do not return per-question grading feedback. Show "Saved" only after server ACK. If connectivity fails, warn of unsaved drafts; do not imply submission.
6. After N answered questions, show "N/N answered" and invite review/submission; **do not automatically submit merely because all questions have been answered**. The student selects Submit, reviews answered/unanswered totals and confirms. Submission before deadline or expiry both finalize exactly once, grading the latest valid answers saved by the server. Skipped/unanswered questions score zero.
7. On successful submission or automatic submission at expiry, all responses are locked; score and statistics appear. Detailed answer review follows the release policy (proposed default: after the assignment and relevant attempts end); no earlier API leakage.
8. Connection loss/reload: the server timer continues. Reconnection restores exam code, deadline, questions/tile order and all ACKed answers; retry with the same key while time remains. After expiry, only read results. Responses cannot be edited after submission/expiry, even if the key has not been viewed.

**Difference from practice:** confirmation in practice reveals the explanation and locks the individual item. The exam only saves responses, with no per-question results before submission. Revisiting and editing during an exam is a C requirement, not an optional UX choice.

### Teacher journey

- Create a class with grade, name and academic year; create/import student roster, issue credentials, and disable/remove enrollment when needed.
- Create an assignment with class/grade, name, opening/closing schedule, question count N, duration D minutes, maximum attempts per student, answer-review policy and question type/mix (P); offer the 200/30 preset. Verify enough suitable active questions before publishing and starting. Versioned configuration: do not change active attempts; create a new version/assignment under policy when changing an assignment that already has attempts.
- Monitor not started/in progress/submitted status, processed question counts and submission time; no need to view current answer contents.
- View scores by assignment or across classes, filter by student/date/mode, export CSV; distinguish "not attempted", "zero score" and "in progress".
- Teachers directly add, edit, delete/hide, import, preview and review/publish questions and see active counts by their assigned grade. Deletion defaults to archive/soft-delete where history exists, preserving earlier results. Quarantine faults or create a new version; extensions/voiding/regrading require audit, not arbitrary point changes.

### Screen requirements (P)

| Screen | Minimum content/interaction |
|---|---|
| Login | Username and password; error messages must not disclose account existence; teacher help; loading state |
| Student home | Display name, authorized grade, active question count by grade from API, mode selector, resume, history |
| Instructions | Mode rules, Start button, neutral audio test, timing guidance |
| Quiz | Current question/dynamic N, progress, timer only in exam; practice Confirm to reveal; exam Save, Previous/Next, question navigator, Submit; explicit error/retry and unsaved/saved states |
| Practice feedback | Correct/incorrect, answer, explanation; indicators not color-only; next button |
| Results | Score, correct/incorrect/skipped/unanswered, N/D, dynamic maximum score, time, exam code; permission/release-based review |
| History | Date/time, grade, mode, status, score; own data only; pagination |
| Teacher | Issue accounts, roster, exam assignment schedule, number of questions, minutes, max attempts, available-bank preview, results; empty/error/loading states |
| Teacher bank | Actual count by grade/type/status, search/filter, add/edit/delete/restore if authorized, preview, review, row-level import errors; warn if reduced bank affects scheduled exams |
| Administration | Users, roles, configuration, audit and operations status within permission scope |

Prioritize child-friendly UI: sufficiently large buttons, concise text and clear Vietnamese; questions and options in English. Do not require hover; ordering tiles supports click/tap and keyboard instead of drag-only. Maintain focus, labels and appropriate aria-live notifications; do not announce the timer every second to screen readers. Support 360 px mobile and computer-lab desktop screens. Do not precisely imitate IOE's proprietary interface.


## Question bank and content management

### Historical source bank and flexible size (C)

| Question type | Grade 3 | Grade 4 | Grade 5 | Total |
|---|---:|---:|---:|---:|
| Choice (four options) | 1,500 | 1,500 | 1,500 | 4,500 |
| Fill (fill-in answer) | 650 | 650 | 650 | 1,950 |
| Order (word/letter ordering) | 500 | 500 | 500 | 1,500 |
| Listen (listen and select) | 350 | 350 | 350 | 1,050 |
| **Total** | **3,000** | **3,000** | **3,000** | **9,000** |

This table describes the reported **historical source bank** only; it is neither a mandatory count nor the number of questions approved by a teacher. The current bank size is dynamic: teachers may add, edit, delete/hide by grade, with no business limit of 3,000 per grade or 9,000 system-wide. The backend counts imported, published/active, draft and archived/quarantined items separately; the FE reflects actual counts. Do not inflate the count with duplicate or unapproved items.

Exam eligibility: the pool of PUBLISHED questions matching grade and filters must contain at least N questions; if a mix is configured, there must be enough of each type. If insufficient, teachers reduce N, change the mix or add/approve questions; do not repeat items within an attempt or use those from another grade. When the bank changes, future/open exam assignments must be revalidated; already-started attempts retain immutable snapshots. Practice uses the entire active pool at session creation; new sessions reflect changes.

### Taxonomy and content

Categories: vocabulary, grammar, spelling, pronunciation, ordering, reading comprehension, listening comprehension and age-appropriate basic general knowledge. Type is the response mechanism; category/topic is the subject matter. Each question has grade, skill, topic, difficulty (EASY/MEDIUM/HARD), source_kind (ORIGINAL/GENERATED_VARIANT/LICENSED/USER_PROVIDED), source_reference (if applicable), rights_status and group_id for similar variants.

Reading comprehension may embed a passage in the prompt; listening contains audio. Listening must provide the actual question rather than a generic instruction where detailed response is needed. Fill questions require clear answers; do not expose answers in prompts except intentional hints/word banks. At least one canonical answer is required, with approved alternative responses curated by the reviewer.

The reviewer calibrates each grade's level to appropriate knowledge; do not assume that IOE officially publishes this structure.

### Question data contract (P)

| Field | Description / constraint |
|---|---|
| question_id | Stable numeric internal ID with a unique legacy source identifier where available |
| version_id / version_no | Immutable numeric version ID and an incrementing version number per question |
| grade | 3/4/5 |
| type | CHOICE, FILL, ORDER, LISTEN |
| category, topic, skill, difficulty | Enum or managed taxonomy; category/difficulty required before publishing |
| prompt | Text or sanitized rich text, no arbitrary HTML |
| options | List of stable option_id + label, exactly four for CHOICE/LISTEN; no normalized duplicates |
| correct_answer | Backend/private storage only; CHOICE/LISTEN use option_id; FILL uses canonical answer + aliases; ORDER uses sequence of token IDs/values |
| tokens, joiner | ORDER: unique token_id even for repeated letters, token text, SPACE/EMPTY joiner |
| audio_asset_id, transcript | LISTEN: standardized audio; transcript private until review; omit listening transcript from exam payload |
| explanation_vi | Vietnamese explanation; optional English explanation_en (P1) |
| group_id | Similar template/skill group; prevent concentration of variants in a single paper |
| source_kind/reference, rights_status | Provenance; source year if authorized and verified; do not fabricate exam-year labels |
| status | DRAFT, IN_REVIEW, PUBLISHED, QUARANTINED, ARCHIVED |
| created_by, reviewed_by, timestamps | Administration/audit; published_at, version_hash |

### Content lifecycle

DRAFT → IN_REVIEW → PUBLISHED → QUARANTINED/ARCHIVED.

- Imports are not automatically published. Check schema, answer consistency, missing media, duplicate content, grade/type/source and subject-matter quality.
- The teacher (reviewer) opens a student-like preview, tries correct and incorrect responses, verifies audio, grammar and explanations; only authorized teachers may approve/publish.
- Editing published questions creates new versions rather than overwriting versions referenced by old attempts. Update the current-version pointer after approval.
- Quarantine/archive/soft-delete prevents distribution in new attempts; previously issued attempts retain their versions (or follow an audited special fault-handling policy). Delete requires confirmation and displays effects on bank/assignments. Hard-delete only unreferenced drafts in accordance with policy; preserve history.
- Duplicates have multiple levels: exact normalized prompt + audio + answer/version; near-duplicates within template groups; identical prompts with differing answers require review. Do not mistakenly remove educationally valuable variants.
- CSV/JSON batch import supports dry-run, row-level errors, type/grade statistics, duplicate reports and source rights. Commit only verified batches; repeated imports do not duplicate records through unique external IDs and version hashes.
- Media: appropriate standardized MP3/OGG files, duration/codec/checksum metadata; validate file type/content and enforce upload limits. Do not use unstable source links or metadata that leaks answers.
- Reported question errors: ticket state and resolution, with impacts on earlier results decided under OQ-13. Do not automatically add points or change keys for scored attempts.

## Acceptance criteria

### M1 · Private identity and classrooms

FR-001–006/057.

- A visitor can sign in with the username and password of a seeded or issued account.
  The sign-in form and API accept credentials by username only. Public registration endpoints and screens
  cannot create accounts. Unauthenticated protected requests return 401 and cross-role or
  cross-class access is denied by the API.
- An operator can explicitly provision the synthetic `admin` fixture on isolated cloud staging.
  The account can sign in and use the existing Admin policy. Repeated provisioning targets the
  same fixture account.
- A teacher can create grade 3, 4 or 5 classes and manage their roster. CSV import
  reports row errors, creates unique accounts and preserves class ownership boundaries.
- A student sees the registered grade. A tampered request cannot confer another grade or
  class. Disable or authorized recovery revokes the applicable sessions and is audited.
  Staff password recovery uses the approved AT-20 recovery and audit criteria.

### M2 · Versioned question bank and listening

FR-014/040–045/047, NFR-15/19/20.

- Teachers can find questions and counts by grade, type and status, preview drafts, and review,
  publish or archive with grade-scoped permissions. Only approved active versions enter new
  attempts. Historical attempts keep their referenced versions after edit or archive.
- Import dry-runs show row issues. Each source row has a traceable imported, quarantined or
  rejected disposition. Replaying the same source revision creates no duplicates.
- Choice, fill, order and listening each work through the shared renderer. Fill and order
  follow approved versioned answer policies, including equivalent repeated-token sequences.
  Private audio plays on target browsers, with a speaker test and retry. Exam and unrevealed practice payloads omit private transcripts.
- A teacher sees shortages by grade and applicable type before publishing an assignment.

### M3 · Student practice and personal history

FR-003/006/010–014/050.

- A new untimed session contains every eligible question ID for the registered grade once,
  prioritizes less-seen questions and delivers one item at a time. Repeated fetches count
  first delivery once.
- Students may revise a draft before confirmation. Successful confirmation durably grades and
  locks the response before answer and Vietnamese explanation are revealed. Refresh restores
  the saved feedback and later writes cannot change that response.
- Skip, pause, resume and finish preserve distinct progress states. A second context resumes
  the active session. New sessions reflect bank changes and existing sessions retain their
  pinned versions. Personal history stays scoped to the signed-in student.

### M4 · Scheduled mock exams

FR-020–030/045/047, BR-01–04.

- A scoped teacher schedules a class, count, duration, window and attempt limit. Across
  Grades 3–5, 200/30, 50/15 and 20/10 produce exactly the configured number of distinct
  items, a server deadline and immutable configuration and layout for each started exam.
  Insufficient pools, attempts outside the window or beyond quota, and exhausted distinct
  sets under the approved policy are rejected without consuming quota. Preview eligibility when the
  teacher publishes an assignment and revalidate on start. Shuffle questions, choices and tiles
  while preserving the versioned answer mapping. Prefer less-exposed items and measure overlap.
- Students may revisit, save, clear and skip before the deadline. Reload restores server-
  acknowledged responses, revisions, layout and deadline. Stale updates are rejected.
  Exam items, media and save responses omit keys, correctness and private transcripts. Completing all items leaves the exam editable until submission or expiry.
- Explicit submission or server expiry produces one result even when saves race finalization
  or the browser is closed. The latest valid saved response is graded. Correct responses earn
  ten points each, with a maximum of ten times the count. Correct, incorrect, skipped and unanswered counts sum to the exam size. Results include elapsed time and exam code. The immediate score and later details follow the approved review policy.

### M5 · Reporting and administration

FR-050–056, NFR-13/20.

- Students can page through their own history. Teachers can filter progress and results
  for assigned classes and see never attempted, in progress and completed with zero score
  as distinct states. Reports include score/max and expose no live answers.
- Authorized exports match selected filters and defend against spreadsheet formulas.
  Result export and bank version export are audited with redacted metadata.
- Administrators can perform policy-approved staff, configuration, audit and support
  operations. Role changes, recovery, disabling and retention/deletion stay scoped and audited.
  Configuration changes preserve active attempt snapshots.

### M6 · Local release

FR-055/057, NFR-01–22.

- The full stack restarts and runs core flows offline after setup on localhost. Private
  dependencies, persistent PostgreSQL and media, guarded synthetic seed, healthy services
  and isolated restore are demonstrated.
- The team records all approved P0 test results, including 20 student plus two staff sessions,
  race and recovery scenarios, keyboard, zoom, 360 px layout, Vietnamese input and listening
  compatibility. The Project Owner signs off on the synthetic demo and open release gates.

## Functional Requirements (FR)

The following are feature-level acceptance requirements. P0-P items are not yet user commitments; they are proposed to support proper operation of a production application.

### Identity, classrooms and access

| ID | Requirement | Priority/status | Acceptance criteria (AC) |
|---|---|---|---|
| FR-001 | Private login/logout; teacher-issued accounts only; no self-registration/guest access; Student/Teacher/Admin roles (Teacher also reviewer). | P0-C/P | Valid account accesses correct role; invalid login denied; no open registration API; logout/revoke; unauthorized requests return 401/403. |
| FR-002 | Teachers create classes, register grades, issue individual accounts and manage roster of ~20 students; CSV import, add/edit/disable enrollment. | P0-C/P | CSV creates unique student records; teacher issues/resets credentials; row-level errors; teacher of another class cannot modify records. |
| FR-003 | Students may select only registered grade (3/4/5) in practice and exam; server enforces enrollment. | P0-C | Unregistered grades blocked even when request is tampered with; only authorized grade can start; no cross-grade use. |
| FR-004 | Student account recovery through teacher; secure teacher/admin reset process. | P0-P | Reset audited, with single-use code/expiry if applicable; no plaintext passwords. |
| FR-005 | Role- and object-based authorization; account/enrollment disabling. | P0-P | IDOR tests; appropriate token/session revocation; disabled student cannot create new attempt. |
| FR-006 | Account-based synchronization of session/history; manage multiple tabs/devices. | P0-P | Second tab identifies active attempt and resumes instead of starting another; duplicate/stale requests cannot corrupt data. |

### Practice

| ID | Requirement | Priority/status | AC |
|---|---|---|---|
| FR-010 | PRACTICE mode without time limit, one question at a time. | P0-C | No deadline/expiry-based grading; individual-question UI; able to pause and resume. |
| FR-011 | Use the entire dynamic active bank for the grade, randomize, prioritize less seen questions per account. | P0-C | Snapshot contains every active ID for the correct grade once; bank growth/reduction reflected in new sessions; no hard cap of 200. |
| FR-012 | Practice edits allowed before confirmation; after submission of each question, save and reveal correctness, answer, explanation; lock question whose key was revealed. | P0-C | Feedback only after successful response; retained on refresh; no editing a graded/revealed question through API. |
| FR-013 | Skip, navigate, pause, resume; store history and progress. | P0-P | Count skips separately; confirmed responses retained; distinguish pause from finish/exit. |
| FR-014 | Support four question types with suitable widgets, input validation and audio playback. | P0-C/P | Choice, fill, order (including repeated characters), listen work; retry audio failure; no transcript leak before submission. |
| FR-015 | Review incorrect questions and practise by topic. | P1-P | Generate sessions from filters; do not affect exam scoring; track repeat attempts. |

### Mock exams

| ID | Requirement | Priority/status | AC |
|---|---|---|---|
| FR-020 | N questions from authorized grade and duration D minutes, configurable by teacher; default preset 200/30, not hard-coded. | P0-C | Server snapshots N distinct IDs, deadline=start+D×60 per policy; new config does not alter active attempt; insufficient pool/mix blocked. |
| FR-021 | Server-authoritative timer, UI countdown based on D, auto-submit. | P0-C/P | Refresh or changing device clock cannot increase time; deadline rejects late save/update; overdue finalization job within NFR limits. |
| FR-022 | 10 points/correct answer, 0 for wrong/skip, maximum 10×N. | P0-C | 0/N→0, N/N→10×N; N=200→2,000, N=50→500; distrust client-supplied score; grade latest saved response. |
| FR-023 | Server randomization based on N and mix if applicable: select set, shuffle questions/options/tiles, prioritize unseen. | P0-C | N distinct IDs in each paper; distinct sets with sufficient combinations; shuffle preserves answer mapping; no mixing grades. |
| FR-024 | No answers, explanations or correctness shown during exam. | P0-P | Inspect network payload and frontend; no answer key, explanation or private transcript; submission response only ACK/next. |
| FR-025 | Revisit/edit/clear answers, skip and return before submission/expiry in mock exam; no feedback. | P0-C | Navigate to any ordinal in attempt; Save and Next/Previous; server upserts versioned response and ACKs; changing A→B must grade B; submission/expiry locks all; practice locks upon key reveal. |
| FR-026 | Explicit submission or expiry finalizes exactly once; answering all N questions does not auto-submit. | P0-C/P | Editing remains available at N/N before submit; submission/expiry grades latest valid ACKed response; unanswered=0; races do not double-grade. |
| FR-027 | Resume after reload/connectivity loss; retain deadline, exam code, layout and saved responses. | P0-P | Restore index/order/options/latest response/revision; edit before deadline; no new paper; return result after expiry. |
| FR-028 | Results include correct/wrong/skipped/unanswered, score/max_score (10×N), time and exam code; review after release. | P0-C/P | Four status counts sum to snapshot N; denominator and scores match; only permitted statistics before assignment review release. |
| FR-029 | Teacher creates/schedules exam with class/grade, window, N, D minutes, max_attempts and review policy; versioned configuration. | P0-C/P | Teacher creates assignment for correct class; positive valid N/D/limit, sufficient bank; outside window/excess attempts atomically blocked; display config in instructions. |
| FR-030 | Teacher monitors, edits schedule/configuration, opens/closes assignment; revalidates pool after bank change. | P0-C/P | N/D changes do not affect started attempts; if attempts exist, create new config/assignment under policy; validate before publish/start; no silent cancellation/reset; late-entry policy. |
| FR-031 | Standalone mock exams only if teacher enables config and attempt limit; scheduled assignments by default. | P1-P | Standalone cannot bypass enrollment, assignment quota/attempt limits, deadline/review; clear history distinction. |
| FR-032 | Report an issue with the current question without interrupting timer. | P1-P | Ticket records question version/attempt and issue type; student cannot see other students' data. |

### Question bank and management

| ID | Requirement | Priority/status | AC |
|---|---|---|---|
| FR-040 | Import authorized existing bank of any size; preserve legacy ID, grade, type, prompt, answer, explanation, group and audio metadata. | P0-C/P | Reconcile actual records, checksum and ID mapping; no mandatory 9,000/3,000; quarantine errors/dry-run; idempotent re-run. |
| FR-041 | Teachers search/filter and see dynamic active counts by grade/type/category/difficulty/status/source. | P0-C/P | Add/delete/approve updates counts; server pagination; students cannot access bank administration. |
| FR-042 | Teachers create, edit, delete/hide, preview, review, publish, quarantine/archive questions; versioning. | P0-C | Create→review→active; edits create versions; deletion excludes new exams; old attempts keep versions, counts update, audit; unapproved questions excluded. |
| FR-043 | Validate answers/options/tokens, uniqueness, audio, provenance and rights status. | P0-P | Missing key, duplicate options, missing audio or insufficient source information blocks publishing or reports clear errors. |
| FR-044 | Upload and serve authorized audio assets; appropriate caching. | P0-P | Audio plays on target browsers, correct MIME, URL/access scope; no transcript in exam payload. |
| FR-045 | Dynamic bank availability: active counts by grade/type/filter, validate N/mix and warn of shortages. | P0-C/P | Start when sufficient pool for N and mix; otherwise block clearly, suggest reducing N/adding questions; never silently reduce question count/duration/quota. |
| FR-046 | Controlled, audited issue resolution/regrading. | P1-P | No direct result editing; revised result version + reason + approver. |
| FR-047 | Teacher has 200-question/30-minute preset and creates/edits per-lesson configuration with automatic max_score; optional mix. | P0-C/P | Create 20 questions/10 minutes or 50 questions/15 minutes; select grade, validate N/D/mix/limit, save config version; same preset must not alter history; technical min/max configurable. |

### Reporting, administration and operations

| ID | Requirement | Priority/status | AC |
|---|---|---|---|
| FR-050 | Students view their own history. | P0-P | Pagination, survives refresh/device change; no access to other students' history. |
| FR-051 | Teacher dashboard by class/assignment: roster, progress, question counts, scores, time and rates. | P0-P | Correct enrollment; distinguish not attempted/in progress/zero score; correct timezone; no answer contents during exam. |
| FR-052 | Authorized CSV export of class results. | P0-P | Headers and record count match filters; CSV injection defense; audit export; no credentials. |
| FR-053 | Skill/incorrect-question/difficulty reports. | P1-P | Clear denominators; no ability labeling based on limited data. |
| FR-054 | Role administration, versioned configuration/feature flags, audit. | P0-P | Sensitive changes include actor, timestamp and redacted before/after values; config does not change active attempts. |
| FR-055 | Health endpoints, logs/metrics, backup and restore capability. | P0-P | DevOps performs restore tests and alerting; health does not leak sensitive information publicly. |
| FR-056 | Support processes, account disabling, data hiding/deletion according to policy. | P0-P | Requests have actor/approval; handle foreign keys/audit; backup data follows approved retention. |
| FR-057 | Full-stack local development server, persistent DB/media, entirely synthetic seeded accounts; no cloud dependency for core flow and no LAN/public exposure. | P0-C/P | Run FE/API/PostgreSQL/media on localhost; test synthetic Teacher/Student roles (simulated roster ~20); simulate concurrency; restart retains data; dev backup/restore; private DB, no real accounts. |


## Business rules and algorithms

### Dynamic exam configuration (BR-01)

**DEC-08 (C):** Teachers determine question count N and duration D minutes for each assignment/lesson; 200 questions/30 minutes is no longer hard-coded. Each correct answer still earns 10 points; max_score = N × 10.

| Illustrative preset (C/P) | N | D (minutes) | Maximum score |
|---|---:|---:|---:|
| Reference provincial IOE (default) | 200 | 30 | 2,000 |
| Quick assessment (example) | 20 | 10 | 200 |
| End-of-lesson practice (example) | 50 | 15 | 500 |
| Teacher customization | N | D | 10×N |

**P:** Use the historical mix of 110 choice, 30 fill, 35 order and 25 listen as the default preset distribution, subject to OQ-06. The UI allows All types (total N, randomly drawn from eligible pool) or Fixed mix (teacher enters per-type counts, sum=N); the preset pre-populates the historical mix. A proportional distribution may be suggested but must be confirmed by the teacher before publishing, with no silent change. If N and D are the only mandatory parameters, type/mix is optional. OQ-06 resolves mix/difficulty UX.

**Validation (server-authoritative):**

- N is a positive integer, D a positive integer in minutes, max_attempts a positive integer. Configure technical min/max bounds through policy and benchmarks, not the historical 200/30 or 3,000/9,000 business limits.
- The eligible pool comprises only active questions matching grade/enrollment and filters/types. N≤pool; fixed mix is non-negative, sums to N, and per-type quota≤active count for that type. All types does not require representation of every type.
- Schedule open_at < close_at; validate schedule, max_attempts and pool before both publish and start. If pool changes, display BANK_INSUFFICIENT with available/shortfall counts for the teacher; do not create incomplete attempts.
- Persist immutable config_version in assignment and attempt. Once an attempt starts, N, duration, points_per_correct, max_score, mix and review policy remain fixed. If changing configuration after attempts exist, propose a new assignment version or assignment (do not compare differing denominators without identifying them). An assignment with no attempts may be adjusted through a new version.
- Count successfully started attempts only; failed generation/idempotent retry do not count, and resume does not consume another attempt. Whether void/retry restores an attempt requires an audited policy. Check-and-increment atomically per student+assignment to prevent multi-tab limit bypass.

### Randomization and distinctive papers (BR-02)

- *Within one paper:* exactly N different question_id values.
- *Between students:* different complete sets of IDs (canonical fingerprint) while valid combinations remain; shuffling order alone is insufficient if the set is identical. Reduce cohort overlap, prioritize unseen questions and diversify groups. Do not promise zero individual-question overlap if the pool is insufficient.
- *No overlap at all:* for K same-grade attempts from active pool B, a necessary condition is B≥K×N. Fixed mix q_t requires B_t≥K×q_t, also dependent on filters/difficulty. Historical example: 20 students × 200=4,000 question uses with 3,000 IDs per grade cannot be fully disjoint. For mix 110/30/35/25 and pool 1500/650/500/350, at most 13 fully disjoint sets are possible, with at least 1,050 excess uses due to quotas (700 choice, 200 order, 150 listen). This is a historical illustration, not a new bank constraint; teachers can reduce N or expand the pool. When N=B, there is exactly one set; warn teachers before opening multiple attempts.
- **P:** Assignment preview shows capacity: pool/mix, maximum disjoint papers under simple assumptions, availability of distinct sets (or warning when pool=N). If distinct combinations are insufficient, do not silently issue identical sets under default policy; recommend changing N/mix or expanding bank. Only if PO approves duplicates on exhaustion should this be an explicit opt-in, still shuffling order/options and logging the exception (OQ-07).

**Server-side algorithm:**

1. Verify actor/enrollment/assignment/window/attempt limit; select active versions matching grade, rights, status and filters; exclude archived/quarantined items.
2. Select N IDs using All types or per-type quotas from config; diversify groups, balance difficulty if labelled, prioritize low exposure, reduce cohort exposure, and use a secure RNG for ties.
3. If using fixed mix, do not silently relax quotas. Stop and report to teacher if pool is insufficient. Never repeat IDs within a paper.
4. Hash a canonical sorted question_id list for fingerprint. Enforce uniqueness by assignment/grade/scope where policy requires; transactional insert, bounded resampling on conflict (e.g. 10 attempts). On exhaustion, return an error or apply explicitly approved opt-in policy; do not create a partial attempt.
5. Shuffle display order and option/token IDs; save immutable snapshot/permutation and exam code. Do not use exam code as a predictable seed.
6. One transaction creates attempt, checks/increments attempts used, snapshots items/versions, deadline, config and fingerprint. Lock by assignment/user where needed; roll back on failure, without consuming an attempt.
7. Increment exposure when the server first serves an item, idempotently; reload/revisiting must not increment it. Practice snapshots all eligible IDs at creation, prioritizing unseen and shuffling ties. Bank updates appear in new sessions; old snapshots remain fixed.

**Test:** Vary N/D, grades and types; 20 concurrent distinct fingerprints if combinations remain; verify count/order/quota where present, overlap reporting, bank additions/deletions/edits, grade restrictions, exposure coverage, pool=N, pool<N, quota shortage, repeated token IDs and bounded exhaustion. Do not set an absolute overlap threshold before benchmarking.

### Scoring (BR-03)

- CHOICE/LISTEN: correct when option_id matches the version's key; no duplicate labels.
- FILL: normalize using versioned policy (trim, Unicode NFC, lowercase except case-sensitive items, whitespace, apostrophe, context-dependent punctuation), match teacher-approved canonical answer/aliases. No uncontrolled fuzzy/AI grading.
- ORDER: validate token sequence, SPACE/EMPTY joiner; repeated letters are equivalent if the value sequence is correct; allow multiple sequences if approved in the version.
- **Practice:** on Confirm, server grades and locks the question before revealing answer/explanation; unconfirmed drafts do not count. Students can edit before reveal, not afterward. Accuracy = correct/(correct+wrong), skipped separately; no response → N/A.
- **Exam:** Save/update/clear answers before submission, with no student-facing per-item grading/feedback. Finalization grades **the latest valid server-ACKed answer** per item; skip/unanswered=0. No editing after terminal state. Do not accept client-provided points/correctness.
- score=10×correct_count, max_score=10×N; 0≤score≤max_score; correct+wrong+skipped+unanswered=N. Standard 200 questions → maximum 2,000; 50 questions → maximum 500, 37 correct → 370. Reports display score/max_score, N, D and accuracy; compare differing N using raw scores with denominators or clearly labelled percentages.
- Configuration/question/scoring snapshots are immutable. For faulty items (quarantine/key correction), do not silently change historical points; regrade/void with reason, approval and audit. Do not automatically convert to a 10-point scale/ranking without approval.

### Timer, navigation, editing and states (BR-04)

Server UTC, displayed in Asia/Ho_Chi_Minh. Deadline=started_at + duration_sec (D×60), or the minimum with cutoff if teacher selects that policy. Proposed default: the window restricts starting time and a student who starts receives the full D minutes (OQ-08).

- Server accepts save/update/clear/skip only while attempt is IN_PROGRESS and server_received_at < deadline_at; reject at or after deadline. Do not trust client timestamps. FE receives server_now/deadline, uses monotonic/offset countdown, synchronizes on focus/reconnect and periodically; no reset on reload.
- **Exam editable state:** UNSEEN → PRESENTED/UNANSWERED; may transition SAVED (valid saved response) ↔ SKIPPED/UNANSWERED; SAVED can be updated repeatedly. Optional "flag for review" does not affect score. Navigate to any item in snapshot; leaving a question must not lock it, and all SAVED does not auto-submit. Each server save upserts the response row with revision and updated_at; audit revision/change events without logging plaintext responses if needed.
- **Practice state:** UNSEEN → PRESENTED → optional DRAFT → ANSWERED/REVEALED or SKIPPED. After receiving confirmation feedback, read-only; before reveal, edit/resume allowed. No deadline.
- Before Submit, FE shows N total, saved and unanswered counts; flush pending saves before finish if time remains and warn of unsaved errors. Submission is explicit; expiry auto-submits independently on server. At expiry, score the latest saved answers; client-only, invalid or undelivered drafts do not count. No additional time for reconnection.
- Attempt states: internal CREATED → IN_PROGRESS → SUBMITTED/EXPIRED/CANCELLED/VOIDED; practice → COMPLETED/ABANDONED. Pausing is not terminal. After submit/expire, all items become FINALIZED with final outcome, immutable except audited regrade.
- Transaction locks attempt row; saving compares item revision + expected item revision, verifies ownership and membership, and does not require strict current_index in exam. Stale concurrent-tab conflict → fetch latest; retry with same operation/key cannot overwrite newer change. Finish locks attempt, verifies state, aggregates snapshot, inserts result UNIQUE(attempt_id) and transitions to terminal within one transaction. Save vs finish serialized: changes committed before finalization count, later writes conflict.
- Timeout worker (proposed 5–10 seconds) finalizes overdue attempts; reading expired attempt also triggers idempotent logic. If job is delayed, late saves are still rejected by deadline.
- As no submission/reveal has occurred, FE can fetch any item by ordinal; API excludes key, explanation, correctness and transcript. After terminal state, disclose only under review-release policy. The practice confirm endpoint is distinct from exam save.
- Network loss: display unacknowledged status, retry with backoff; temporary local drafts if appropriate, but do not store keys. Widespread network outage: teacher voids/retests under audited policy; do not directly adjust clock or points.

## Reporting and learning metrics

### Student

- History: time, grade, mode, code/assignment (if applicable), score, total, correct/wrong/skipped/unanswered.
- Practice: processed count, correct/accuracy with clear denominator, resume, review answered questions according to policy.
- Exam: score/max_score (=10×N), N, D, elapsed time, submitted/expired state and review if released.
- P1: incorrect questions by topic, trend and practice recommendations; no automatic "strong/weak" labeling.

### Teacher

One row per student within assignment scope, status NOT_STARTED/IN_PROGRESS/SUBMITTED/EXPIRED/VOIDED. Show attempt count, latest/best score according to policy (proposed default: display all attempts with best/latest flag), correct/wrong/skipped/unanswered, elapsed time, submitted_at, exam_code. Filter date/grade/assignment/status, sort score/time, export filtered view. No public ranking.

KPIs: completion rate = students with valid terminal result / eligible enrolled students; average score only for completed valid attempts with same configuration/denominator, excluding not-attempted as zeros. When comparing differing N, use score/max_score with clear denominator. For multiple attempts, choose latest/best/first for aggregation and avoid ambiguous mixing. Accuracy shows denominator; missing data N/A. For a 20-student class, avoid inferring difficulty/reliability from a small sample.

### CSV export (P)

UTF-8 (optional BOM for Vietnamese text in Excel), columns: class_name, assignment_title, student_alias, grade, attempt_no, exam_code, status, started_at_local, submitted_at_local, score, max_score, correct_count, wrong_count, skipped_count, unanswered_count, elapsed_sec, total_questions, duration_sec, config_version_id, attempt_no/max_attempts (if needed). Prevent formula injection through safe escaping; do not export password/session or private answer key. Log export actor, filters/time, not the entire dataset.

## Acceptance traceability

| Test ID | Scenario / expected result | FR/NFR |
|---|---|---|
| AT-01 | Teacher issues accounts; no self-registration/guest access; students can access only their registered grade in both modes; grade tampering is blocked. | FR-001–003, 011, 020 |
| AT-02 | Practice has no timer; editing before confirmation, feedback after confirmation and locking; skip/resume; cannot edit a question whose key has been revealed. | FR-010–014, NFR-07 |
| AT-03 | Teacher creates N/D=200/30, 50/15, 20/10; exactly N distinct IDs, deadline D×60, max_score=10×N, fixed mix if configured; all 3 grades. | FR-020–023, 047 |
| AT-04 | 20 concurrent starts for the same grade/assignment with a pool containing sufficient combinations -> unique fingerprints, no duplicates within an exam; report overlap; pool=N -> warn/block exhaustion according to policy. | FR-023, NFR-01 |
| AT-05 | All correct for N=200 yields 2,000; N=50 yields 500; 37 correct/8 incorrect/2 skipped/3 unanswered=370/500; grade the last-saved answer. | FR-022, 028 |
| AT-06 | Modify JS/grade/clock/reload, payload/ID; late saves rejected; valid navigation and A→B answer edits before deadline, no correctness leak. | FR-021, 024, 025, 027; NFR-05/06 |
| AT-07 | Completing all N questions does not yet submit the exam; edit a question; explicit submission or expiry with tab closed -> 1 result; save vs finish race; no edits after terminal state. | FR-025, 026, NFR-06/07 |
| AT-08 | Simulate a browser context change/local connection loss before/after ACK, retry with the same key; latest saved answer, revision, layout/deadline unchanged; stale edits do not overwrite newer edits. | FR-006, 025, 027, NFR-18 |
| AT-09 | Inspect exam responses/static bundle: no answer key/explanation/private transcript or bank dump; saves/updates/navigation do not reveal correctness. | FR-024, NFR-05 |
| AT-10 | Student A cannot access attempt B; Teacher A cannot access class B; reviewers cannot read reports without the appropriate role. | FR-001, 005, 051 |
| AT-11 | Import actual source count (e.g., 9,000), reconcile by grade/type/status; rerun without duplicates; schema/audio errors quarantined. | FR-040, 043, 045 |
| AT-12 | Teacher adds/edits/deletes/approves questions, changing active count dynamically; old attempts/results retain their versions; new exams exclude archived items; only teacher reviewers may publish. | FR-041, 042, 046 |
| AT-13 | Specific listening question, correct audio; no transcript before review; speaker test, retry; repeated tokens accept equivalent answers. | FR-014, 044, NFR-19 |
| AT-14 | Pool<N or insufficient fixed mix, clearly blocked start; no attempt deduction/partial attempt; valid lower N can start; teacher adds/deletes and revalidates. | FR-020, 045, 047 |
| AT-15 | Export correct class/filters; not-attempted status differs from score 0; CSV injection-safe. | FR-051, 052 |
| AT-16 | 20+2 concurrent synthetic sessions on localhost, stress of 50 if host allows; burst expiry, p95/lost ACK/race, core offline; no real users or actual LAN. | NFR-01–03/06/07/22, FR-057 |
| AT-17 | Local dev restart/restore of DB/media fixtures; smoke-test results; isolated test DB, loopback only, no real PII; reassess production RPO/RTO later. | NFR-08/16/22, FR-055/057 |
| AT-18 | Keyboard navigation, zoom, mobile, contrast, audio compatibility; connection errors displayed. | NFR-09/10/18/19 |
| AT-19 | Teacher sets window/max_attempts=2: starts outside schedule/above limit blocked, same-key/resume does not consume another attempt, config changes do not alter active snapshots, review release. | FR-029–031, 047 |
| AT-20 | Retention/deletion, audit actions, no PII leaked through logs/exports; approved staff password recovery. | FR-004, 054, 056; NFR-13 |

**Release blockers:** failure to pass AT-01–20 for approved P0 requirements; authentication/answer leaks, incorrect scores/deadlines, data loss, bank reconciliation errors, untested restore, or inability to roll back production deployment. P1 items may be omitted if they do not affect P0 and the PO approves. Current local acceptance uses test roles and a simulation of 20 students, with no actual pilot required. Real-user UAT/pilot is a separate gate before a real exam and is outside the current phase scope.

### Requirement traceability

| Session source | Main FR | Test |
|---|---|---|
| SRC-02 | FR-003 | AT-01 |
| SRC-03/04 | FR-010–014 | AT-02, AT-13 |
| SRC-05/12 | FR-020–022, 025–028 | AT-03, AT-05–08 |
| SRC-06 | FR-011, 023, 045 | AT-03/04/14 |
| SRC-01/07/08 | FR-040–045, NFR-15 | AT-11/12/13 |
| SRC-09 | FR-001–006, 029–031, 050–057, NFR-01–22 | AT-08–10/15–20; UAT/DR |
| SRC-10/13 | FR-001/002/003, 040–045 | AT-01/10/11/12 |
| SRC-11/DEC-08 | FR-020/029/030/047 | AT-03/14/19 |
| SRC-12 | FR-012/025/026/027 | AT-02/05/06/07/08 |

P1 candidates include topic and incorrect-question practice (FR-015), standalone exams (FR-031),
question issue reporting (FR-032), audited regrading (FR-046) and deeper reporting (FR-053).

## Definition of done

- FRs have approved ACs and traceable passing tests; UX/error/accessibility states implemented.
- Backend owner/role checks, validation, transaction/idempotency, logs redacted, no answer leak.
- DB migration + rollback/forward strategy, constraints/backfill tested.
- Unit/integration/E2E coverage of invariants; peer review, dependency scan, CI green.
- API documentation, admin/teacher quick guide, operational runbook, network/audio troubleshooting.
- Local testing verifies synthetic load/browser/role, loopback, fresh setup/seed/restart/backup/restore; no LAN/real users; production deployment later.
- Content gate: count reconciliation + teacher review status, dynamic active counts, approved source rights; exactly 9,000 not required.
- PO local acceptance with dummy data, release notes/dev runbook; real UAT/monitoring owner/support finalized at the subsequent deployment gate.

## Local development acceptance checklist

- [ ] Project owner approves P0 and blocking Open Questions; scope/name do not misrepresent the platform as official IOE.
- [ ] Valid source bank; reconcile actual source content and correct dynamic published counts; no quota of 9,000/3,000.
- [ ] Active questions pass teacher review; add/edit/delete/version, answer/explanation/audio/provenance, archive/quarantine function correctly.
- [ ] Seed simulated Teacher/Student accounts for ~20 students with correct roles/grades, no real PII, no self-registration/guest access; test account issuance/reset using dummy data.
- [ ] Full-bank Practice, per-question feedback, pause/resume and 4 types pass UAT.
- [ ] Configurable exam N/D (preset 200/30 + at least 50/15 and 20/10), max score 10×N; schedule/attempt limits, return and edit, save/revision, explicit/auto-submit, no key before finish; fingerprint/overlap.
- [ ] Load test of 20 concurrent students + 2 staff passes, stress benchmark of 50 recorded if the host permits; finalize SLO.
- [ ] Security review, RBAC, leak tests, HTTPS, secrets, rate limits, backups/restore.
- [ ] Localhost runs complete FE/BE/DB/media, loopback only, state survives restart, backup/restore fixture, logs/health, rollback, dev reset guard; no LAN/cloud.
- [ ] Privacy/retention/access/export policy approved; support process for handling requests.
- [ ] Teacher dashboard/export tested; no answer leaks before release.
- [ ] PO runs local tests with dummy roles/fixtures, audio/browser/synthetic load tests; no real accounts issued or links shared with students.

See [product scope](product.md) for approval status and [technical](technical.md) for verification.
