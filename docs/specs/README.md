---
doc_schema: english-sprint-doc-v1
doc_kind: index
doc_id: english_sprint.specs.index
title: English Sprint implementation specs
status: active
version: "1.0"
last_updated: 2026-12-30
owner: builder
language: en
---

# Implementation specs

M0 establishes the [product scope](../product.md), [features and acceptance](../features.md)
and [architecture](../technical.md). Implementation specs in `docs/specs/` use the
`YYYYMMDDHHmmss-feature-kebab.md` naming convention.

| Milestone | Proposed implementation spec | Dependency |
|---|---|---|
| M1 | [Private identity and classrooms](20261230090001-private-identity-and-classrooms.md) | M0 exit and M1 decisions |
| M2 | [Versioned question bank, audio and renderer](20261230090002-question-bank-and-renderer.md) | M1 |
| M3 | [Resumable student practice](20261230090003-student-practice.md) | M2 |
| M4 | [Scheduled mock exams](20261230090004-scheduled-mock-exams.md) | M2, then cross-mode verification with M3 |
| M5 | [Reporting, exports and administration](20261230090005-reporting-and-administration.md) | M3 and M4 |
| M6 | [Synthetic localhost release](20261230090006-synthetic-local-release.md) | M5 and release decisions |

The Project Owner approves the P0 scope and open policy choices before the affected slice starts.
Each delivery spec identifies the related requirements, acceptance criteria and verification.
