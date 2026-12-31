#Requires -Version 5.1
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
if ([string]::IsNullOrWhiteSpace($env:ConnectionStrings__App)) {
    throw 'Set ConnectionStrings__App in this process to the intended development PostgreSQL database before running this script.'
}

Push-Location -LiteralPath (Split-Path -Parent $PSScriptRoot)
try {
    dotnet tool restore
    if ($LASTEXITCODE -ne 0) {
        exit $LASTEXITCODE
    }

    $startupProject = 'src/Api/EnglishSprint.Api.csproj'
    dotnet restore $startupProject
    if ($LASTEXITCODE -ne 0) {
        exit $LASTEXITCODE
    }

    # The API reads ConnectionStrings__App from the environment so credentials stay out of arguments.
    # dotnet tool run and EF each consume one argument separator.
    dotnet tool run dotnet-ef database update `
        --project src/Infrastructure/EnglishSprint.Infrastructure.csproj `
        --startup-project $startupProject `
        --context ApplicationDatabaseContext '--' '--' --environment Development
    exit $LASTEXITCODE
}
finally {
    Pop-Location
}
