#Requires -Version 5.1
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath (Split-Path -Parent $PSScriptRoot)
try {
    dotnet run --project src/AppHost/EnglishSprint.AppHost.csproj
    exit $LASTEXITCODE
}
finally {
    Pop-Location
}
