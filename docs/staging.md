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

## Promote changes from main

`main` is the development branch. After its CI passes, fetch and cherry-pick the
selected commits in dependency order onto a fresh branch from `origin/staging`.
The promotion script does this and adds the source SHA to each commit.

```powershell
pwsh -File scripts/staging/Promote-Staging.ps1 -BranchName promote/staging-practice -Commit <main-sha> -Push
```

In a PowerShell session, invoke the script directly with `-Commit <first-sha>,<second-sha>`
to promote several commits. Open a PR into `staging`. After the promotion and CI
checks pass, select **Rebase and merge**. The resulting `staging` push reruns
verification and CI, then deploys automatically when `STAGING_DEPLOY_ENABLED` is
`true`.

If a cherry-pick conflicts, resolve the dependency on `main` or include the
missing prerequisite commits. If `staging` advances, recreate the promotion
from the updated base so CI tests against the current staged code.

To get an early local error when attempting a direct push to `staging`, install
the versioned hook in a clone without an existing hook configuration.

```powershell
git config --local core.hooksPath .githooks
```

## GitHub permissions

The [staging ruleset](../.github/staging-ruleset.json) requires up-to-date PRs,
passing GitHub Actions CI and promotion checks, resolved conversations, and rebase
merges. It blocks direct pushes, force pushes, and deletion without bypass actors.
Repository writers can publish promotion branches and merge eligible PRs. The
ruleset uses zero mandatory approvals so the sole repository maintainer can
release. Only repository administrators can change the ruleset and configure
the staging environment.

To restore the ruleset on this repository if it has been removed, run as a repo
administrator from the root. Edit the existing ruleset in GitHub if it already exists.

```powershell
gh api --method POST 'repos/{owner}/{repo}/rulesets' --input .github/staging-ruleset.json
```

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
to `true`. The next successful promotion deploys both services.

## Synthetic account provisioning

From a trusted shell, inject the direct Neon staging connection into `ConnectionStrings__App`
with `SSL Mode=VerifyFull` and run the seeder with explicit staging opt-in. It provisions the
synthetic `admin` account with the approved default fixture credential. To override the default,
supply a distinct staging password of at least 20 characters through
`ENGLISH_SPRINT_STAGING_SEED_PASSWORD`. It must satisfy the app's password rules.
Rerunning the seeder updates the same admin fixture's credential.

```powershell
$env:ENGLISH_SPRINT_SEED = 'true'
$env:ENGLISH_SPRINT_SEED_TARGET = 'staging'
dotnet run --project src/DataSeeder/EnglishSprint.DataSeeder.csproj -c Release
```

Use the protected preview URL to sign in with the `admin` username and the credential used
for provisioning. Confirm that refreshing preserves the session and that signing out clears it.
Vercel preview protection covers the web origin. The separate Render API origin uses the API's
authentication and authorization for protected operations. Only synthetic data belongs in staging.

## Recovery

Inspect the GitHub Actions run and the Render deploy for the recorded commit. If a release
fails after Render is live, rerun the failed deployment. To revert, land the corrective
commit on `main` and promote it through a new staging PR. Review migration compatibility
before reverting across a schema change.
