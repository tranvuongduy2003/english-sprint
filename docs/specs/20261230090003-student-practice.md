---
doc_schema: english-sprint-doc-v1
doc_kind: implementation_spec
doc_id: english_sprint.student_practice
title: M3 Resumable student practice
status: proposed
version: "1.0"
last_updated: 2026-12-30
owner: builder
language: en
applies_to:
  - M3
source_documents:
  - docs/product.md
  - docs/features.md
  - docs/technical.md
---

# M3 · Resumable student practice

## Scope and dependencies

Starts after [M2](20261230090002-question-bank-and-renderer.md) and reuses its renderer,
scoring rules and pinned question versions. Covers FR-003/006/010–014 and the practice part
of FR-050. OQ-11's topic and incorrect-question filters are P1 proposals.

## Delivery slices

1. Enforce registered grade and one resumable active practice session per account. Snapshot all
   eligible distinct questions with pinned versions and prioritize the least-seen items. Persist
   first delivery so refreshes and retries count it once.
2. Implement one-item reads, draft edits, confirmation, skip, pause/resume and finish. Confirm
   in one transaction before returning correctness, accepted answer and Vietnamese explanation.
   Preserve confirmed feedback and treat a retry as the same underlying confirmation.
3. Add the Vietnamese practice and personal history journeys using the shared renderer. Persist
   progress and handle pending, resume and connectivity states across contexts.

## Acceptance criteria

- **AT-01.** Given a registered student, when a tampered request uses another grade or another
  student's practice session, the API denies access. The authorized grade works.
- **AT-02.** Given a session, when a student edits a draft and confirms, the final draft is
  durably graded, locked and only then revealed. Skip, pause and finish produce distinct states.
  Reload restores progress and feedback. A stale write cannot change a graded item.
- **AT-08.** Given a lost confirmation ACK or a second browser context, when the student
  retries or resumes, the same session, item version and latest acknowledgement are restored.
  Confirmations and seen counts remain unique under retries and races.
- **AT-13.** Given listening and order items, when used in practice, playback, retry and
  equivalent token sequences follow M2 policy.
- **FR-011/050.** Given a bank change, a new session contains the new complete pool and
  an active session retains its snapshot. History is paginated and scoped to the student.

Use domain scoring tests, PostgreSQL transaction/scoping tests, API contract verification and
Playwright with Vietnamese input and two browser contexts.
