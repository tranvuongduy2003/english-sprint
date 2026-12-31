# SOLUTION - Codex project instructions

English Sprint is a private IOE preparation application for Grades 3, 4 and 5. The first release runs on localhost with synthetic data. .NET Aspire owns the local topology.

Backend topology:

- `.NET` Minimal API composition root in `Api`
- Clean Architecture layers: `Domain`, `Application`, `Infrastructure`, `Contracts`
- MediatR command/query flows in `Application`
- EF Core persistence in `Infrastructure`
- `ServiceDefaults` shared by local services
- PostgreSQL as authoritative persistence
- In-process memory cache for disposable data
- Planned local filesystem storage for question media

Frontend topology:

- React + TypeScript + Vite
- Yarn
- Complete shadcn `base-nova` component set; UI must compose those primitives
- Generated OpenAPI client/types consumed from the contract pipeline

## Source of truth

Apply the English Sprint source specifications.

| Document | Authority |
|---|---|
| `docs/product.md` | Product intent, scope, and confirmed decisions |
| `docs/features.md` | Observable behavior and acceptance criteria |
| `docs/technical.md` | Architecture, data, security, and verification |

The three English Sprint source specifications define the initial project requirements. Update the appropriate source specification before changing product behavior.

## Non-negotiables

1. Architecture flows `Domain -> Application -> Infrastructure`; `Api` is the composition root.
2. `EnglishSprint.Domain` is pure C#: no EF Core, ASP.NET, MediatR, Infrastructure references,
   persistence annotations, or transport concerns.
3. Commands and queries stay separated in `Application` and flow through MediatR.
4. API endpoints are thin. They map HTTP to application use cases and return `Contracts` DTOs,
   never domain entities.
5. OpenAPI shape lives in `contracts/openapi/api.v1.yaml`; do not hand-edit generated web API output.
6. Aspire AppHost is the local topology source of truth. Do not add hand-authored Docker Compose.
7. `EnglishSprint.ServiceDefaults` is mandatory for `Api`.
8. Protected operations must be enforced on the backend. Frontend guards are UX support only.
9. Do not add production dependencies without explicit approval and a license check.
10. Web UI must compose the installed shadcn primitives in `web/src/components/ui`. Raw
    interactive elements (`button`, `input`, `select`, `textarea`, `table`, `dialog`, etc.)
    are allowed only inside that primitive directory. Follow `web/AGENTS.md`.
11. Backend entity, aggregate, and foreign-key identifiers use `int` or `long` (PostgreSQL
    `integer`/`bigint`). Do not add `Guid` IDs or use GUIDs as opaque internal identifiers. A
    GUID/UUID is allowed only for a separately named external/public identifier intentionally
    exposed through a third-party API, and it must be marked `// id-policy: external-id` with
    the API exposure documented. Authentication, authorization, and session identifiers are the
    only existing exception and are migration debt; see `docs/technical.md`.

## Repository layout

```text
src/       AppHost, ServiceDefaults, Api, Application, Domain, Infrastructure, Contracts, DataSeeder
tests/     Domain.UnitTests, Api.IntegrationTests, Testing.Common
e2e/       Playwright e2e tests
web/       React + Vite frontend; Yarn; run through Aspire web resource
docs/      product, feature and technical specs and implementation-spec index
contracts/ OpenAPI contract and codegen scripts
.codex/    Codex config, hooks, local state, custom agents
.agents/   Repo-local skills and workflow procedures
scripts/   Stable agent and verification scripts
```

## Nested AGENTS routing

Before editing a scoped area, read the nearest matching `AGENTS.md` even when the current session was
started at the repository root.

| Instructions | Applies to |
|---|---|
| `src/AGENTS.md` | All backend and host code under `src/**` |
| `src/Domain/AGENTS.md` | User aggregate, value objects, and domain events |
| `src/Application/AGENTS.md` | Commands, queries, handlers, validators, behaviors, ports |
| `src/Infrastructure/AGENTS.md` | EF Core, repositories, migrations, cache, storage |
| `src/Api/AGENTS.md` | Endpoints, HTTP mapping, auth/session transport, ProblemDetails |
| `src/Contracts/AGENTS.md` | Explicit request/response contract types |
| `contracts/AGENTS.md` | Committed OpenAPI source and contract-generation workflow |
| `tests/AGENTS.md` | Domain unit, API integration, and shared fixtures |
| `web/AGENTS.md` | React/Vite frontend, forms, server/client state, accessibility, route guards |
| `web/src/components/ui/AGENTS.md` | shadcn primitive ownership, API compatibility, variant rules |
| `web/src/generated/AGENTS.md` | Generated API output; source-only changes are forbidden here |
| `e2e/AGENTS.md` | Playwright auth/session journeys |

## Matching skills

Use the relevant skill first for scoped work:

| Trigger | Skill |
|---|---|
| Full idea/spec/task loop | `$cook` |
| Backend, EF, endpoint, auth/session, backend test | `$backend` |
| Frontend route/component/form/styling | `$frontend` |
| UI composition, component choice, raw-HTML audit | `$component-first` |
| Playwright browser journeys | `$e2e` |
| shadcn UI primitives / `components.json` | `$shadcn` |
| Zustand stores | `$zustand-web` |
| Library/framework/API docs | `$context7-research` |
| OpenAPI contract sync | `$openapi-contract-sync` |
| Open a PR handoff | `$create-pr` |

## Build and test

Use the repository scripts for local Aspire and EF Core operations:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Start-Aspire.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/New-Migration.ps1 -Name AddExample
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Update-Database.ps1
```

- Start the local stack through `Start-Aspire.ps1`. Provision local services through AppHost.
- Scaffold migrations only through `New-Migration.ps1`. Do not hand-create migration files or edit
  generated designers or the model snapshot. Review the generated operations. If a migration needs
  a backfill or other data transition, customize only the scaffolded `Up` and `Down` methods.
- Use `Update-Database.ps1` for an explicit development database update. Set `ConnectionStrings__App`
  to the intended database in the current process. Use the existing deployment workflow for staging.
- The Codex pre-tool hook blocks direct EF CLI commands to scaffold or apply migrations and points
  to the corresponding script.

Default changed-code verification:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/agent/Verify-ChangedCode.ps1
```

Common direct checks:

```powershell
dotnet build EnglishSprint.slnx -c Release
dotnet test EnglishSprint.slnx -c Release
yarn --cwd web api:verify
yarn --cwd web build
yarn --cwd e2e test
```

On Windows PowerShell, prefer `yarn.cmd` when `yarn.ps1` is blocked by execution policy; the
agent scripts resolve the Yarn entry point automatically.

## GitHub operations

Opening, updating, or merging PRs requires explicit human approval. Use the configured GitHub MCP
surface for repository metadata, issues, pull requests, checks, and reviews when available.

## Current scope

The implementation starts with seeded account sign-in, authorization, PostgreSQL sessions, the protected web shell, and verification. Follow the milestone specs for teacher-issued accounts, classrooms, bank, practice, mock exams, reporting, and synthetic release acceptance. Public account registration is unavailable.

## Do not touch

Do not edit, regenerate, delete, or commit these unless the owning workflow explicitly requires it
and approval/verification is clear:

- `.env`, `.env.*`, `.mcp.json`, local secret files, private keys, credential files, `secrets/`
- `web/src/generated/`
- generated OpenAPI build output
- generated files such as `*.g.ts`, `*.generated.*`

Additional project rules:

- Do not run destructive git operations.
- Do not use npm in `web/`; use Yarn.
- Do not hand-author Docker Compose for local service topology.
- Do not log or document secrets, cookies, tokens, passwords, raw uploaded content, or sensitive user
  data.
