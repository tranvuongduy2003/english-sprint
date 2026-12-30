---
doc_schema: english-sprint-doc-v1
doc_kind: implementation_spec
doc_id: english_sprint.scheduled_mock_exams
title: M4 Scheduled mock exams
status: proposed
version: "1.0"
last_updated: 2026-12-30
owner: builder
language: en
applies_to:
  - M4
source_documents:
  - docs/product.md
  - docs/features.md
  - docs/technical.md
---

# M4 · Scheduled mock exams

## Scope and dependencies

Starts after [M2](20261230090002-question-bank-and-renderer.md) and integrates with
[M3](20261230090003-student-practice.md) for cross-mode rules. Covers FR-020–030/045/047,
BR-01–04 and the exam part of FR-050. The Project Owner resolves OQ-05–08/10/13, including
preset mix versus all-types, count/duration limits, exhaustion, cutoff, void/retry, detailed
review and how practice exposure affects exam eligibility. The plan proposes a full duration
from valid start, immediate score and detailed review after the window and relevant attempts end.

## Delivery slices

1. Add scoped assignment configuration, scheduling, bank validation and staff previews.
   Version count, duration, limits, window and review rules. Revalidate supply at start.
2. Start atomically after checking grade/enrollment, window, quota and pool. Persist exactly N
   distinct question IDs with pinned versions and permutations, server deadline and the approved
   assignment-scope set uniqueness constraint. Bound retries and preserve quota on failure.
3. Serve learner-safe items one at a time with stable navigation. Persist save, clear and skip
   with revisions and idempotency. Resume the same deadline, layout and acknowledged responses.
4. Serialize responses and explicit completion against the server clock. Use one result per
   attempt and durable PostgreSQL-backed expiry processing. Provide summary and policy-gated
   review. Audit sensitive transitions and record expiry lag.
5. Deliver teacher setup and student instructions, countdown, navigator, explicit submit, score,
   history and authorized review in the typed frontend.

## Acceptance criteria

- **AT-03/04/14/19.** Given sufficient supply across Grades 3–5, when 200/30, 50/15 and
  20/10 assignments start, each paper has exactly N distinct IDs, maximum 10×N and deadline
  per approved policy. Twenty concurrent starts have distinct sets when feasible. Shortage
  and exhausted-set policies preserve quota. Invalid window, duplicate request and quota are
  enforced atomically. Later configuration changes preserve existing snapshots.
- **AT-05/06/08.** Given saved revisions and a disconnect, when the browser resumes or retries,
  its layout, deadline and latest acknowledged response remain. Stale or late writes and
  tampered grade and IDs are rejected. All-correct scores are 2,000 and 500 for N=200 and
  N=50. The 37/8/2/3 example yields 370/500. Only the latest valid answer is graded.
- **AT-07.** Given all N items answered, edits stay possible until explicit submit or expiry.
  A save-versus-finish race and an overdue attempt across restart each yield one immutable
  result and no post-deadline writes.
- **AT-09/19.** Given an active or unreleased exam, network, client bundle, logs and media
  metadata contain no keys, correctness, explanations or private transcripts. The result
  reports score and four status counts. Details are authorized by the approved release rule.
- **AT-01/13.** Validate the registered-grade rule across both modes and exercise all question
  types including private listening.

Use controllable clock and PostgreSQL tests for boundary, quota and concurrency rules, then
verify the OpenAPI client and browser workflows end to end.
