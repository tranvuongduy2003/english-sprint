---
doc_schema: english-sprint-doc-v1
doc_kind: implementation_spec
doc_id: english_sprint.question_bank_and_renderer
title: M2 Versioned question bank, audio and renderer
status: proposed
version: "1.0"
last_updated: 2026-12-30
owner: builder
language: en
applies_to:
  - M2
source_documents:
  - docs/product.md
  - docs/features.md
  - docs/technical.md
---

# M2 · Versioned question bank, audio and renderer

## Scope and dependencies

Starts after [private identity and classrooms](20261230090001-private-identity-and-classrooms.md).
Covers FR-014/040–045 and NFR-15/19/20. Implement grade-scoped staff administration, import,
versioning, private media and the shared learner renderer. Synthetic fixtures support development.
Actual AT-11 reconciliation needs an authorized source revision and media inventory. The owner
and teacher reviewer approve review authority, rights checks, variants, replay and browser policy
under OQ-12/14/15/17.

## Delivery slices

1. Model grade-scoped questions, draft and immutable approved versions, private scoring rules,
   media versions and row dispositions. Review/edit affects future selection and preserves the
   version already referenced by an attempt.
2. Add staff search/counts, structured dry-run/import, preview and publish/archive operations.
   Map stable source IDs and option/token references deterministically. Capture revision and
   checksum, disposition and reason per row. Attach private audio and audit privileged actions.
3. Build a shared choice, fill, word/letter order and listening renderer with stable input IDs,
   keyboard order/reordering, loading/error/retry states and a speaker check. Keep private answer
   fields in server-side contracts and score approved equivalent repeated-token orders.
4. Provide grade/type pool validation and safe bank projections for practice and exam consumers.
   Return shortage details to the scoped staff actor.

## Acceptance criteria

- **AT-11.** Given a known source fixture, when validation and import run twice, each row
  reconciles to one reviewed status or a rejected reason without duplicate records. Invalid
  keys, audio and rights metadata block publication. Repeat and record actual counts after the
  authorized export becomes available.
- **AT-12.** Given draft, reviewed and previously used questions, when a teacher publishes an
  approved version or archives it, active counts and future eligibility change while prior
  records retain their version. Other grades and student callers cannot administer the bank.
- **AT-13.** Given approved items of each type, when exercised in an authorized browser, inputs
  remain usable via keyboard and listening can retry and play the correct asset. Unreleased
  payloads omit private transcripts and equivalent repeated-token sequences score correctly.
- **AT-14 setup.** Given an insufficient pool, when staff request availability, the API
  identifies the grade/type shortage. M4 verifies start and quota behavior.

Verify scoring through domain tests, import/version/scoping through PostgreSQL API tests, and
renderer/audio through the typed frontend and Playwright. Sync OpenAPI with API changes.
