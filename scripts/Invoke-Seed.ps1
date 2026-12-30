# Runs the DataSeeder project to populate the database with seed data.
$ErrorActionPreference = 'Stop'
$repositoryRoot = Split-Path -Parent $PSScriptRoot
$previousSeedSetting = $env:ENGLISH_SPRINT_SEED
Push-Location $repositoryRoot
try {
    $env:ENGLISH_SPRINT_SEED = 'true'
    dotnet run --project src/DataSeeder/EnglishSprint.DataSeeder.csproj
}
finally {
    $env:ENGLISH_SPRINT_SEED = $previousSeedSetting
    Pop-Location
}
