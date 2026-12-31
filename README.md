# English Sprint

English Sprint is a private IOE preparation application for Grades 3, 4 and 5. Its first release
targets localhost with synthetic accounts and data. The current foundation supports seeded sign-in,
sign-out, protected routes and PostgreSQL sessions. The milestone specs cover
teacher-issued accounts, classrooms, the question bank, practice, scheduled mock exams and reports.

## Local setup

Install the .NET 10 SDK specified in `global.json`, Node.js 22, Yarn 1 and a Docker-compatible
container runtime.
From the repository root, run:

```powershell
.\scripts\Setup-Environments.ps1
.\scripts\Start-Aspire.ps1
```

Aspire starts the web app at `https://localhost:5000`, the API at `https://localhost:8000`,
PostgreSQL and the synthetic seeder. The seed identities and their development fixture password are
defined in `src/DataSeeder/Data/Users.json` and `src/DataSeeder/Program.cs`. Use the seeded identities
to sign in locally. Public account registration is closed.

## Local data

PostgreSQL stores accounts and sessions in the `english-sprint-postgres-data` Docker volume. The
initial EF Core migration creates the schema on first startup. Start with an empty database. If
the default volume already contains a development schema from an earlier checkout, set
`ENGLISH_SPRINT_POSTGRES_VOLUME` to a new name before starting AppHost.

The in-process cache is recreated at startup.

## EF Core migrations

After changing the EF model, generate and review a migration:

```powershell
.\scripts\New-Migration.ps1 -Name AddExample
```

AppHost applies pending migrations at startup. To apply them explicitly to a running development
database, load its PostgreSQL connection string into `ConnectionStrings__App` in the current
PowerShell process and run:

```powershell
.\scripts\Update-Database.ps1
```

Both scripts restore the repository-pinned `dotnet-ef` tool. When updating the EF Core packages,
keep its version in `.config/dotnet-tools.json` aligned with them.

## Requirements and implementation

| Document | Role |
| --- | --- |
| [Product](docs/product.md) | Product scope, decisions and approvals |
| [Features](docs/features.md) | Behavior and acceptance criteria |
| [Technical](docs/technical.md) | Architecture, persistence and verification |
| [Milestone specs](docs/specs/README.md) | Implementation order and slice criteria |
| [OpenAPI workflow](contracts/openapi/README.md) | Generate and verify the web API contract |

## Verification

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/agent/Verify-ChangedCode.ps1
dotnet test EnglishSprint.slnx -c Release
yarn --cwd web api:verify
yarn --cwd web build
yarn --cwd e2e test
```
