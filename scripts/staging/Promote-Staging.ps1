#Requires -Version 7.0

param(
    [Parameter(Mandatory)]
    [ValidatePattern('^promote/staging-[a-z0-9][a-z0-9-]*$')]
    [string]$BranchName,

    [Parameter(Mandatory)]
    [ValidatePattern('^[0-9a-fA-F]{7,40}$')]
    [string[]]$Commit,

    [switch]$Push
)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true

Push-Location (Join-Path $PSScriptRoot '../..')
try {
    if (git status --porcelain) {
        throw 'Start with a clean working tree.'
    }

    git fetch origin 'refs/heads/main:refs/remotes/origin/main' 'refs/heads/staging:refs/remotes/origin/staging'
    $base = git rev-parse refs/remotes/origin/staging
    $sources = foreach ($sha in $Commit) {
        $source = git rev-parse --verify "${sha}^{commit}"
        git merge-base --is-ancestor $source refs/remotes/origin/main
        $parents = (git rev-list --parents -n 1 $source) -split ' '
        if ($parents.Count -ne 2) {
            throw "Select a non-merge commit with a parent on main instead of $source."
        }
        $source
    }

    git switch --create $BranchName $base
    git cherry-pick -x @sources
    node scripts/staging/verify-promotion.mjs $base (git rev-parse HEAD)

    if ($Push) {
        git push --set-upstream origin $BranchName
    }

    Write-Host "Promotion branch is ready. Open a PR from $BranchName into staging."
} finally {
    Pop-Location
}
