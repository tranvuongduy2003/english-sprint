---
doc_schema: english-sprint-doc-v1
doc_kind: implementation_spec
doc_id: english_sprint.synthetic_local_release
title: M6 Synthetic localhost release
status: proposed
version: "1.0"
last_updated: 2026-12-30
owner: builder
language: en
applies_to:
  - M6
source_documents:
  - docs/product.md
  - docs/features.md
  - docs/technical.md
---

# M6 · Synthetic localhost release

## Scope and dependencies

Starts after [M5](20261230090005-reporting-and-administration.md). Covers FR-055/057 and the
approved P0 acceptance matrix AT-01–20, with direct operational evidence for AT-16–18.
Confirm OQ-17/20–23/25 on browsers, host capacity, restore targets, owner, demo disposition
and acceptance sign-off. The release uses synthetic accounts and approved fixtures.

## Delivery slices

1. Version guarded seed/reset and document operator start/stop, health, migration, rollback,
   restore and teacher workflows. Run Aspire on a fresh local setup and inspect live socket
   bindings, private dependencies and persistence across restart.
2. Rehearse migration rollback and isolated PostgreSQL and media restore. Verify record counts,
   sampled results and attempts, authorization and audio checksums/playback. Record recovery
   time and any data loss under the agreed test scenario.
3. Run acceptance across grade and question-type fixtures. Exercise connection loss and retry,
   actual browser audio and supported browser accessibility checks. Capture race and load results.
4. Assemble evidence for the Project Owner's synthetic demo and acceptance. Record outstanding
   approvals and constraints on real accounts, LAN, hosting and historical material.

## Acceptance criteria

- **AT-16.** Given about 20 students and two staff, exercise concurrent starts, writes and
  expiry, with a 9,000+ synthetic headroom fixture and a 50-session stress run if the host
  permits. Record host, fixtures, p95 measures, overlap, duplicate results and acknowledged
  response loss. Compare against approved targets. Core flows work offline after setup.
- **AT-17.** Given persistent synthetic fixtures and an isolated restore target, show that
  restart and restore preserve samples, counts, checksums and playback. Verify actual loopback
  binds and private dependency access. Record rollback and recovery evidence.
- **AT-18.** Given the approved browsers, verify keyboard order, focus, contrast, zoom, Vietnamese
  input, 360 px layout, failure and recovery messages, and listening playback.
- **AT-01–20.** Given the agreed P0 matrix, link evidence for every approved criterion. Resolve
  access and answer leakage, scoring/deadline defects, lost acknowledged responses, unexplained
  import discrepancies and unverified recovery before local release sign-off.

Run repository verification and applicable CI gates. Keep historical source reconciliation
pending until the authorized source is available and resolve its acceptance disposition with the
Project Owner. A future deployment and pilot need their own approval.
