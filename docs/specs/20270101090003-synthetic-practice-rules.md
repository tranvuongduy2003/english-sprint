---
doc_schema: english-sprint-doc-v1
doc_kind: implementation_spec
doc_id: spec-20270101090003-synthetic-practice-rules
title: M3 Synthetic practice rules
status: proposed
last_updated: 2027-01-01
owner: builder
language: en
applies_to:
  - FR-010
  - FR-011
  - FR-012
  - FR-013
  - FR-014
  - BR-02
  - BR-03
  - BR-04
source_documents:
  - docs/product.md
  - docs/features.md
  - docs/technical.md
---

# M3 · Synthetic practice rules

## Scope and dependencies

Implement the pure domain rules for one untimed practice session using already validated,
original synthetic question versions. Tests can exercise ordering, first delivery, draft
revision, confirmation, and progress using the same question rules that future students will use.
The [product roadmap](../product.md#implementation-roadmap) permits parallel module development.
The [practice feature rules](../features.md#m3--student-practice-and-personal-history) and
[data boundaries](../technical.md#data-boundaries-and-integrity) govern this slice.

Reuse `QuestionVersion`, `QuestionResponse`, `QuestionScore`, and `LearnerQuestion` from
[M2 synthetic question validation](20261231090002-synthetic-question-validation-and-renderer.md).
The in-process caller provides the candidate versions, selected fixture grade, prior exposure
counts, and randomness for tie ordering. This is a developer fixture boundary. A grade argument
here filters a pool and conveys no enrollment, authorization, or publication status.

## Snapshot and first delivery

- Start in progress with current ordinal 1, no deliveries, and no timer. Accept grade 3, 4, or 5.
  Select the matching grade from the supplied already-eligible candidates. Require at least one
  match and one current version per question ID within that grade. Reject duplicate question IDs
  or duplicate version IDs among matching candidates as invalid fixture input. A missing exposure
  count defaults to zero. Negative counts for selected questions are invalid.
- Include every matching question with no cap. Order by prior exposure ascending, with caller-
  controlled randomization within each equal-exposure group. Tests supply a reproducible random
  source. Pin each selected immutable `QuestionVersion` and preserve its presentation order.
  Materializing the snapshot isolates it from changes to the input collection and exposure counts.
- Deliver only the current item while in progress. Project it with `LearnerQuestion`, its one-based
  ordinal, state, draft revision and acknowledged response, and feedback only after confirmation.
  Report whether this call first delivered the item. The first call marks it presented. Repeated
  calls for the same ordinal preserve the existing state and report no new delivery. Session
  creation, navigation, and read-only review do not count as deliveries.
- Read-only review retrieves one previously delivered item by ordinal without changing the current
  position, revision, or delivery state. It works in progress, while paused, and after finish.
  A wrong ordinal or an unseen item yields no view. An item read omits the rest of the learner
  pool, the original question version, provenance, and private grading metadata.

## Draft, confirmation, and skip

Use the item ordinal and expected draft revision to associate each save, confirmation, or skip
with the intended state. Revisions start at zero and increase once per successful draft save.
A failed operation leaves the item, counts, and current position intact.

- Save only on the delivered current item while in progress and editable. A `null` response
  clears the draft. A choice/listening draft must match the item kind and select a known option.
  A fill draft preserves the supplied text including incomplete text and whitespace. An order
  draft may be incomplete but must use only known, distinct token IDs. Save returns the
  acknowledged response and revision without scoring or providing feedback. A stale revision
  cannot overwrite the current draft.
- Confirm only the latest acknowledged draft on the delivered current item while in progress.
  Invoke the existing scoring rule on the pinned version. `Malformed` yields no acknowledgement
  or feedback and leaves the draft editable. `Correct` and `Incorrect` both record one immutable
  acknowledgement, lock the item and record its outcome before exposing the acknowledgement.
  The acknowledgement contains the confirmed revision, correctness, canonical answer display,
  and the Vietnamese explanation. Display the correct option label for choice/listening, the
  canonical text for fill, and the canonical token values joined with the version's joiner for
  order. Aliases, scoring metadata, and transcripts remain private. A narrow domain-internal
  operation may read the private display fields from the pinned version at confirmation. Public
  question projections remain unchanged.
- A confirmation retry targeting the same item and confirmed draft revision returns the original
  acknowledgement without scoring again, even after advancing, pausing, or finishing. A retry
  with another revision cannot change the confirmed result. A save or skip cannot change a
  confirmed item. Read-only review returns the retained confirmation for that item.
- Skip the delivered current editable item while in progress at the expected draft revision.
  Record it as skipped with no score or feedback and make it read-only in this fixture session.
  Retain any draft for review without counting it as a confirmed response. As long as the item
  remains current and the session is in progress, a repeat skip at the same revision succeeds
  with the existing state.

## Navigation, pause, finish, and counts

- Advance to the next ordinal only while in progress after the current item is confirmed or
  skipped. Require the current ordinal on advance so a stale call cannot pass over an item.
  Advancing does not deliver the next item. The final ordinal has no successor. Finishing is an
  explicit operation, including when every item is processed.
- Pause preserves position, deliveries, drafts, revisions, and confirmations. Resume continues
  from the same state. Repeated pause and resume in their corresponding states leave them intact.
  While paused, read-only review and confirmation replay remain available. First delivery, new
  edits, new confirmation, skip, and advance require an in-progress session.
- Finish from in progress or paused. Mark the session completed if every item is confirmed or
  skipped and abandoned if any item remains unanswered. Both states are terminal, with read-only
  review and existing confirmation replay. Repeated finish returns the same summary.
- Progress records total, correct, incorrect, skipped, and unanswered counts, where unanswered
  includes unseen, presented, and unconfirmed drafts. The four outcome counts sum to total.
  Processed is correct plus incorrect plus skipped. Accuracy is correct divided by correct plus
  incorrect, or unavailable when neither exists. Skips and unconfirmed drafts never enter the
  accuracy denominator. Review and retries preserve counts.

## Acceptance criteria

| ID | Given, when, then |
|---|---|
| M3-SYN-01 | Given a mixed-grade fixture pool of more than 200 matching items and varied exposure counts, when a session starts, then it includes every matching question once, groups them by ascending exposure with fixture-controlled tie ordering, and preserves each pinned version and presentation. When the input pool changes, the existing session keeps its versions and a new session reflects the changed pool. Unsupported grade, no matching candidates, duplicate matching references, and negative matching exposure counts are rejected. |
| M3-SYN-02 | Given an unused snapshot, when the current item is delivered, repeated, reviewed, and advanced after processing, then each item can be marked as a first delivery once, and no unseen or out-of-range ordinal can be read or touched out of order. Replayed or out-of-sequence advancement cannot skip delivery or processing. Learner views before confirmation expose only the allowed fields and acknowledged response. |
| M3-SYN-03 | Given editable choice, fill, order, and listening fixtures, when a valid draft is revised or cleared, then the next revision contains the new draft, with fill text preserved. Wrong-kind, unknown-option, invalid-token, and stale writes are rejected. Attempting to confirm an empty or incomplete draft yields no acknowledgement or feedback and the student can keep editing. |
| M3-SYN-04 | Given a valid latest draft, when confirmation succeeds, then exactly one outcome is counted and the pinned version supplies correctness, the canonical display, and the Vietnamese explanation. An equivalent repeated-token order scores correctly. Wrong but valid input records an incorrect result. Review and repeat confirmation at the confirmed revision return the same acknowledgement. Later edits, skips, and different revisions cannot change it. Listening views and acknowledgements contain no transcript. |
| M3-SYN-05 | Given delivered items with drafts and confirmations, when a current item is skipped, the session is paused and resumed, and a session is finished, then skips are separate, unconfirmed drafts score nothing, pause preserves positions and acknowledgements, and finish yields completed or abandoned according to the processed count. Read-only review and confirmation replay preserve terminal state. Accuracy uses only confirmed responses or is unavailable. |

## Verification and implementation notes

Keep the model and its operations in `src/Domain` with pure C# and explicit outcomes for expected
rejections. Represent item identity within a session by numeric ordinal. Use original synthetic
fixtures under `tests/Domain.UnitTests`, reusing the existing question fixture builders where
suitable. Cover the snapshot and first delivery, draft and replay rules, and lifecycle and counts
with deterministic tests. Run the Release domain test suite and the repository changed-code
verifier. Run the existing scoring tests to preserve the shared question behavior.

## Deferred integrated behavior

- [M1 identity and classrooms](20261230090001-private-identity-and-classrooms.md) owns authoritative
  numeric account identity, Student role and grade enrollment. [Integrated M2](20261230090002-question-bank-and-renderer.md)
  owns publication, persisted immutable versions, authorized private media, and release scoring
  and audio decisions under OQ-12/14/15/17. The fixture model reuses existing M2 test policies.
- [Integrated M3](20261230090003-student-practice.md) owns registered-grade enforcement, account
  ownership, one active session, PostgreSQL snapshots and exposure counts, transaction and network
  replay guarantees, API and OpenAPI, Vietnamese practice routes using the shared renderer, and
  paginated personal history. It retains AT-01, AT-02, AT-08, and AT-13 as milestone acceptance.
  In-memory operation results here neither prove concurrent write safety nor address lost
  acknowledgements across devices or process restarts.
- Topic filters, incorrect-question collections, and review flags remain OQ-11 follow-up decisions.
