# English Sprint backend instructions

## Scope

Applies to all code under `src/**`. Read the nearest child `AGENTS.md` before editing a specialized layer.

## Required context

- Read `docs/technical.md` for architecture, persistence, API, security, and verification rules.
- Read `docs/features.md` before changing observable auth/user behavior.
- Read `docs/product.md` before changing scope.

## Backend boundaries

- Preserve `Domain <- Application <- Infrastructure`; `Api` is the composition root.
- Keep Domain pure and behavioral.
- Keep use-case orchestration and ports in Application.
- Keep EF Core, cache/session, password hashing, and local file adapters in Infrastructure.
- Keep HTTP/auth/session transport in Api.
- Return explicit Contracts DTOs from endpoints, never domain entities or EF records.
- Use `int` or `long` (PostgreSQL `integer`/`bigint`) for entity, aggregate, and foreign-key IDs.
  Do not add `Guid` IDs or use GUIDs as opaque internal identifiers. A GUID/UUID is permitted only
  for a separately named external/public identifier that is intentionally exposed through a
  third-party API, is marked `// id-policy: external-id`, and documents that API exposure.
- Authentication and authorization/session identifiers are the only backend exception to the
  numeric-ID rule. They are existing migration debt; do not extend that exception to new domain
  entities, aggregates, foreign keys, contracts, or other application data.
- Use `Result`/`Error` for expected failures.
- Inject `IClock`; do not read system time directly in domain or application logic.
- Keep sensitive values out of logs, errors, comments, fixtures, and telemetry.
- Enforce protected operations on the backend. Frontend guards are not authorization.

## Correctness priorities

Treat these as high risk whenever affected:

- password validation and hashing;
- session creation, revocation, expiry, and cache invalidation;
- cookie security settings;
- role claims and role-protected policies;
- unique email enforcement;
- profile updates and private media access.

## Local runtime

- `.NET Aspire` AppHost is the local topology source of truth.
- Do not add hand-authored Docker Compose.
- PostgreSQL is authoritative.
- Use in-process memory for disposable cache entries. Validate sessions against PostgreSQL.
- Store media outside the web root and serve it through authorized endpoints.
- Configure shared telemetry, service discovery, resilience, and health through `ServiceDefaults`.

## Verification

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/agent/Verify-ChangedCode.ps1
dotnet build EnglishSprint.slnx -c Release
dotnet test EnglishSprint.slnx -c Release
```
