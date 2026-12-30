---
doc_schema: english-sprint-doc-v1
doc_kind: implementation_spec
doc_id: english_sprint.reporting_and_administration
title: M5 Reporting, exports and administration
status: proposed
version: "1.0"
last_updated: 2026-12-30
owner: builder
language: en
applies_to:
  - M5
source_documents:
  - docs/product.md
  - docs/features.md
  - docs/technical.md
---

# M5 · Reporting, exports and administration

## Scope and dependencies

Uses the [identity](20261230090001-private-identity-and-classrooms.md),
[bank](20261230090002-question-bank-and-renderer.md), [practice](20261230090003-student-practice.md)
and [exam](20261230090004-scheduled-mock-exams.md) records. Covers P0 FR-050–056 and NFR-13/20.
Confirm OQ-16/22/24 reporting, data visibility, authorized actions and retention rules, plus
the staff password recovery criteria for M1 and AT-20.

## Delivery slices

1. Complete student history and teacher class/assignment progress projections using stable
   filters, paging and the learner's relevant enrollment. Distinguish never attempted,
   in progress and completed with zero. Show score/max and display timestamps locally.
2. Add filtered result CSV and authorized bank version exports. Defend spreadsheet cells against
   formulas, keep report and export projections scoped, and audit exports with redacted metadata.
3. Add scoped admin role/configuration controls, audit queries and approved support and retention
   workflows. Version configuration used by active work and capture sensitive changes with
   actor, timestamp and redacted before/after values.
4. Deliver student history, teacher dashboard/export and admin/support journeys through the
   shared frontend primitives and typed API.

## Acceptance criteria

- **AT-10.** Given two classes, two students and users with different permissions, when a
  caller requests history, progress or reports outside their scope, API access is denied.
  Staff review permissions confer reporting access only when the role and object checks allow it.
- **AT-15.** Given filtered records including a zero score and a never-attempted student,
  when the authorized teacher views and exports the report, records and headers match the
  filters, statuses remain distinct and all cells are safe for spreadsheets.
- **AT-20.** Given approved staff authentication and lifecycle rules, when sensitive changes,
  recovery or retention actions occur, authorization and audited approvals match policy.
  Logs and exports exclude inappropriate personal data. Role and configuration changes
  preserve prior attempts and applicable session rules.
- **FR-050/NFR-20.** Given authorized history and export requests, pagination and bank version
  portability preserve relevant references. No live-exam key or response is released by reports.

Verify API scoping and auditing with integration tests, CSV formula handling with representative
inputs, and the typed web journeys through Playwright. Validate lifetime behavior against the
approved policy and keep regrading and richer analytics in P1.
