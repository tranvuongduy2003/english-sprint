---
doc_schema: english-sprint-doc-v1
doc_kind: runbook
doc_id: english_sprint.staging
title: Staging deployment
status: active
owner: builder
language: en
source_documents:
  - docs/technical.md
---

# Staging deployment

Staging uses the `staging` branch and synthetic fixtures. The deployment workflow runs
the same CI suite as `main`, then releases the tested commit to Render and publishes a
protected Vercel preview. GitHub Actions records the preview URL after its smoke checks.

## One-time setup

1. In Neon, create a dedicated staging project with database `english_sprint_staging`.
   Use the direct compute endpoint in the same region as Render.
2. In Render, use the repository's `render.yaml` from the `staging` branch or apply
   those settings to the staging service. Set `ConnectionStrings__App` in Render using
   Npgsql keyword format. Use the Neon hostname, database and role, the role password
   and `SSL Mode=VerifyFull`. Render routes HTTPS traffic to port 10000 and checks
   `/api/health`. The API runs migrations before accepting requests.
3. In Vercel, use the dedicated `english-sprint-staging` project with deployment protection.
   Deployments come from GitHub Actions using the prebuilt output. Keep automatic Vercel
   Git deployments disabled for this project. Vercel serves the SPA and rewrites `/api/*`
   to Render so the session cookie uses the preview origin.
   [Vercel labels a new project's first deployment Production](https://vercel.com/docs/deployments/environments#first-deployment).
   For a replacement project, initialize it with a placeholder deployment before enabling
   the workflow. The workflow verifies that the application artifact was deployed to Preview.
4. In GitHub, configure the `staging` Environment to allow deployments from the `staging`
   branch. Set the following environment variables and secrets.

| Name | Type | Value |
| --- | --- | --- |
| `RENDER_SERVICE_ID` | Variable | ID of the staging API service |
| `RENDER_API_ORIGIN` | Variable | HTTPS origin of that Render service without a trailing slash |
| `VERCEL_ORG_ID` | Variable | Account or team ID for the staging project |
| `VERCEL_PROJECT_ID` | Variable | ID of the staging project |
| `RENDER_API_KEY` | Secret | Render API key with deploy and status access to the staging service |
| `VERCEL_TOKEN` | Secret | Vercel access token with access to the staging project |
| `VERCEL_AUTOMATION_BYPASS_SECRET` | Secret | Staging project's Protection Bypass for Automation secret |

Once the environment is configured, set the **repository** variable `STAGING_DEPLOY_ENABLED`
to `true` and push to `staging`. The next green run deploys both services.

## Synthetic account provisioning

From a trusted shell, inject the staging database connection into `ConnectionStrings__App`
and a generated, unique password of at least 20 characters into
`ENGLISH_SPRINT_STAGING_SEED_PASSWORD`. The password must satisfy the app's password rules.
Run the seeder with explicit staging opt-in. Rerunning it resets the fixture credentials.

```powershell
$env:ENGLISH_SPRINT_SEED = 'true'
$env:ENGLISH_SPRINT_SEED_TARGET = 'staging'
dotnet run --project src/DataSeeder/EnglishSprint.DataSeeder.csproj -c Release
```

Use the protected preview URL to sign in with a synthetic fixture. Confirm that refreshing
preserves the session and that signing out clears it.

## Recovery

Inspect the GitHub Actions run and the Render deploy for the recorded commit. If a release
fails after Render is live, retry that commit or revert it on `staging` and let CI redeploy
both tiers. Review migration compatibility before reverting across a schema change.
