---
doc_schema: english-sprint-doc-v1
doc_kind: implementation_spec
doc_id: spec-20261231090002-synthetic-question-validation-and-renderer
title: M2 Synthetic question validation and renderer
status: proposed
last_updated: 2026-12-31
owner: builder
language: en
applies_to:
  - FR-014
  - FR-040
  - FR-043
  - FR-045
  - BR-03
source_documents:
  - docs/product.md
  - docs/features.md
  - docs/technical.md
---

# M2 · Synthetic question validation and renderer

## Scope and dependencies

Develop reusable question rules and response controls against original synthetic fixtures.
The [product roadmap](../product.md#implementation-roadmap) allows parallel module
development, and the [import cutover](../technical.md#cutover-and-consistency) permits
synthetic fixtures while source material is pending. The
[integrated M2 milestone](20261230090002-question-bank-and-renderer.md) retains its
[M1 prerequisite](20261230090001-private-identity-and-classrooms.md). The current
identity implementation provides username sign-in and the synthetic Admin fixture.
Bank operations that reference an account depend on the M1 numeric identity and
Teacher, Student, classroom, and grade access work.

This slice provides:

- Pure domain validation and scoring for fixture versions of all four question types.
- Deterministic dry-run reconciliation of already-mapped synthetic rows.
- A learner-safe question projection and pure grade and type shortage calculation.
- A shared, controlled React question renderer and a Playwright fixture that exercises it
  in Chromium using local synthetic audio.

Developers run the fixtures and inspect structural validation outcomes. The renderer
exercises the controls intended for future learners. It has no account dependency or
authority to grant access, publish content, or score responses.

## Question data and validation

Use immutable validated values within the domain. Each version contains a positive
numeric question ID, version ID, and version number, a grade of 3, 4, or 5, a typed
question kind, a nonblank English prompt, and a nonblank private Vietnamese
explanation. A fixture revision may provide a legacy source identifier for each
question row. Option and token IDs are positive integers stable within a version,
independent of presentation position. The test caller provides these IDs and the
private answer references. Validation preserves them without remapping them.

| Type | Required content and validation |
|---|---|
| CHOICE | Four nonblank option labels and four distinct IDs. Compare labels after trimming, Unicode NFC, and ordinal case-insensitive comparison to detect duplicates. The private correct option ID must exist in the version. |
| FILL | A nonblank private canonical answer and zero or more nonblank explicitly listed aliases. The fixture explicitly selects ordinal text comparison for this slice. |
| ORDER | A nonempty token list with nonblank values and distinct IDs, a SPACE or EMPTY joiner, and a private canonical ordering containing each token ID exactly once. Repeated values are valid. |
| LISTEN | The same option and answer rules as CHOICE, with a positive numeric fixture audio reference and an English prompt that states the actual question. A private transcript may be supplied. |

Require a source-kind and rights-status marker for structural fixture validation.
An original fixture with an explicit rights marker can pass the structural check.
This marker records the test input. It does not represent teacher approval or a
decision on what rights are sufficient to publish historical content. Audio
validation checks the presence of the reference. The browser test verifies playback
of the associated fixture separately.

### Synthetic dry run

Accept an already-mapped batch with an explicit fixture revision and ordered source
rows. Each row provides a legacy source ID and the input needed to validate one
question version. Record an outcome for every one-based input row in the original
order. Include the revision, row number, legacy ID when present, grade and type
when valid, and structural disposition. Dispositions are valid and rejected.
Rejected rows carry stable field-level reason codes without including private
answer values or transcript excerpts. An invalid row does not block processing of
other rows.

Reject missing source IDs and every occurrence of a duplicate source ID within
the batch. Compare trimmed source IDs ordinally while retaining the supplied
identifier for reconciliation. Reject every occurrence of a duplicate question or
version ID within the batch, which represents one version per question in this
slice. Return actual total, valid and rejected counts, with a grade/type tally for
rows carrying a valid grade and type. An empty batch returns zero counts and no
row outcomes. A repeated dry run over the same input returns the same identities,
order, dispositions, and counts. Calls do not keep prior batch state or write data.

## Private scoring and learner projection

- Score only against a validated question version. Use distinct results for a
  correct response, a valid but incorrect response, and a malformed response.
  Response-kind mismatch, unrecognized option ID, blank fill text, and partial or
  invalid token permutation are malformed.
- CHOICE and LISTEN compare the submitted stable option ID to the private key.
  The same selection scores the same after options are reordered.
- FILL matches the canonical answer or an explicit alias with the fixture's
  ordinal comparison. Its case and punctuation are significant. This fixture
  comparison makes no release decision about normalization, punctuation, or
  accepted aliases. Preserve the response as typed for scoring.
- ORDER verifies the submitted IDs contain every token once before comparing
  the submitted and expected sequences of token values, position by position.
  Swapping identical tokens scores correctly. Distinct value sequences remain
  distinct, including when joining different token boundaries produces the
  same text. The joiner controls presentation.
- Project the question and version identity, kind, prompt, and the relevant
  option or token labels and IDs, joiner, or an opaque numeric media reference.
  Use a separate allowlisted shape. Its fields give no indication of the key,
  correctness, canonical text, aliases, expected token order, explanation,
  transcript, provenance, or source storage location. Preserve the supplied
  presentation order of elements. Do not derive that order from the key or
  solve the question in the browser.

## Availability calculation

Accept the requested grade, a positive total, optional nonnegative quota by type,
and candidate references with question ID, grade, and type. A caller supplies the
already eligible, already filtered candidate set. Count only distinct question IDs
in the requested grade. Repeated references with identical grade and type count
once. Conflicting grade or type for a repeated question ID is invalid input.

A supplied quota map uses zero for omitted types and must sum to the requested
total. Return available and required counts and any positive shortfall
(`required - available`) for the total and each short type, with the requested
grade. An absent map checks total supply only. Exact supply is sufficient. This
calculation does not select questions, adjust requested counts, or start attempts.

## Frontend and browser fixture

Place the reusable renderer under `web/src/features` and compose installed shadcn
primitives. Its local props carry a discriminated learner-safe question, controlled
draft response, change callback, and optional disabled state. A draft carries an
option ID, the original fill text, or a sequence of token IDs as appropriate. The
caller holds draft state for an item. Use instance-scoped controls with stable
option and token IDs so DOM labels stay associated and repeated labels remain
independently operable. Render English question text as text and use Vietnamese
controls and status messages. The production router and API are outside this slice.

- CHOICE and LISTEN provide a labeled radio group with normal Tab, arrow, and
  selection behavior. A changed draft contains the selected option ID.
- FILL provides a labeled input that retains the typed text, including composition
  and diacritics, without client normalization.
- ORDER provides an initially empty answer and a token bank. Keyboard-operable
  controls add unused tokens, move a chosen token earlier or later, and return a
  token to the bank. Keep distinct accessible controls for equal values using
  their positions. Show the current draft in order with the fixture's joiner.
  Preserve or restore logical focus as controls move, become disabled, or unmount.
  Provide an understandable status for draft order changes.
- The caller supplies the listening source and a separate speaker-check source.
  Both are local original fixture audio. Playback starts on deliberate activation.
  Show pending and failure states and present a keyboard-operable retry for a
  failed source. Retry the failed source without changing the draft. When switching
  to a different media source, stop prior playback and reset playback feedback.
  The speaker check remains separate from the question playback and response.
- A disabled renderer prevents draft changes. No correctness or review feedback is
  inferred or rendered from the draft. Keep the controls usable at 360 px.

Use a dedicated, test-only Playwright harness with its own entry point that mounts
the same renderer. It supplies learner-safe fixtures for all four types, a browser
playable listening clip and a distinct speaker-check clip, and draft observations
needed by tests. Keep the harness and its fixtures out of the normal web bundle.
Use deterministic request failure to exercise retry, with no dependence on an
external media or synthesis service. Preserve the existing auth E2E coverage.

## Acceptance criteria and evidence

| ID | Given, when, then | Verification |
|---|---|---|
| M2-SYN-01 | Given synthetic rows spanning the four types and grades 3–5, an empty batch, and a mixed batch with absent/duplicate IDs, malformed answer references, duplicate normalized options, bad grade/type, missing audio, missing rights marker, or missing explanation, when dry run is invoked twice, then the same count of ordered row outcomes, per-field reasons and tallies reconcile the actual input both times. Valid rows retain their supplied IDs. | Domain tests |
| M2-SYN-02 | Given shuffled options, explicit fill aliases and repeated order tokens, when correct, incorrect and malformed drafts are scored, then stable selections, explicit fill matches and equivalent token-value orders score correctly. Case or punctuation outside the fixture's exact matches, different value orders, unknown IDs, repeated IDs and partial permutations follow their specified result categories. | Domain tests |
| M2-SYN-03 | Given validated fixtures with private values and reordered presentation elements, when a learner view is constructed, then it carries only the allowlisted fields and stable element IDs in presentation order. An English prompt containing markup-like text renders as text. | Domain and Playwright tests |
| M2-SYN-04 | Given mixed-grade candidates, duplicate references, exact supply, insufficient total, or a fixed mix short of one type despite sufficient total supply, when availability is checked, then only distinct IDs from the requested grade count and each positive shortage identifies the applicable grade and type. Invalid requirements and conflicting candidate references are rejected. | Domain tests |
| M2-SYN-05 | Given ready question fixtures, when the learner uses Tab, arrow keys and activation to select an option, enter text with diacritics and build and reorder a draft containing repeated tokens, then the same shared renderer provides labeled controls, logical focus, and accurate ID/text callbacks. At 360 px controls remain reachable and changing a disabled draft does not emit an update. | Playwright Chromium |
| M2-SYN-06 | Given distinct speaker-check and listening audio plus an induced failure of the listening source, when the learner starts each source and retries the failed listening clip, then the correct source starts playing, failure is visible, and retry recovers without changing the draft or exposing a transcript. | Playwright Chromium |

Run Release domain tests, the web build and lint, UI policy checks, the fixture
Playwright suite, and changed-code verification. Capture the browser project and
the commands actually run. Chromium fixture coverage is development evidence.

## Deferred behavior and decisions

- Integrated M2 owns teacher scope, staff search and counts, persistence, authorized
  historical import and checksums, review and publication, archival, audit,
  immutable published references, and private media upload and delivery. These
  require the relevant M1 permissions and an authorized source revision and media
  inventory, including the OQ-14 rights and review workflow decisions.
- OQ-12 is required for the released fill normalization and multiple accepted
  order sequences. OQ-15 and OQ-17 are required for released audio policy and
  supported browser/device acceptance. This scope exercises fixture audio and
  frontend error handling under the test caller's controls.
- M3 and M4 own learner workflows, attempt snapshots and response policy.
  M4 owns FR-047, assignment pool revalidation and AT-14 start and quota handling.
  M5 owns the authorized bank export portion of NFR-20.
- AT-11, AT-12, AT-13, AT-14, NFR-15 and NFR-19 remain milestone-level acceptance.
  Structural fixture results and Chromium playback are evidence for the subset
  criteria above.

No database migration, API endpoint, OpenAPI or code generation change, telemetry,
permissions work, source fetching, or third-party dependency is needed for this
scope. Implement in dependency order with domain rules and tests, the renderer, then
the Playwright harness and browser criteria.
