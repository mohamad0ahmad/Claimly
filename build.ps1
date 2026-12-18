[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $project = 'src/Claimly/Claimly.csproj'
    $output = Join-Path $PSScriptRoot 'artifacts/app'
    $checks = Join-Path $PSScriptRoot 'artifacts/tests'
    dotnet publish $project -c Release -o $output --disable-build-servers
    if ($LASTEXITCODE -ne 0) { throw 'Publish failed.' }

    New-Item -Path $checks -ItemType Directory -Force | Out-Null
    Push-Location $checks
    try {
        dotnet (Join-Path $output 'Claimly.dll') --test
        if ($LASTEXITCODE -ne 0) { throw 'Smoke tests failed.' }
    }
    finally { Pop-Location }
    Write-Host "Ready to run from $output"
}
finally { Pop-Location }
