#Requires -Version 5.1
[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [ValidatePattern('^[A-Za-z][A-Za-z0-9_]*$')]
    [string]$Name
)

$ErrorActionPreference = 'Stop'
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

    # Configure Npgsql for scaffolding without using credentials or connecting to a database.
    # dotnet tool run and EF each consume one argument separator.
    dotnet tool run dotnet-ef migrations add $Name `
        --project src/Infrastructure/EnglishSprint.Infrastructure.csproj `
        --startup-project $startupProject `
        --context ApplicationDatabaseContext --output-dir Migrations `
        '--' '--' --environment Development '--ConnectionStrings:App=Host=localhost;Database=app'
    exit $LASTEXITCODE
}
finally {
    Pop-Location
}
