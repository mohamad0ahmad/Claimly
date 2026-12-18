[CmdletBinding()]
param([Parameter(Mandatory)][string]$Tag)

$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $project = 'src/Claimly/Claimly.csproj'
    $version = ([xml](Get-Content -Raw $project)).Project.PropertyGroup.Version
    if ($Tag -cne "v$version") { throw "Tag $Tag does not match project version $version." }

    $out = 'artifacts/win-x64'
    dotnet publish $project -c Release -r win-x64 --self-contained false -o $out -p:DebugType=None -p:DebugSymbols=false --disable-build-servers
    if ($LASTEXITCODE -ne 0) { throw 'Windows publish failed.' }

    $name = "Claimly-$Tag-win-x64.zip"
    $archive = Join-Path 'artifacts' $name
    $files = 'Claimly.exe', 'Claimly.dll', 'Claimly.deps.json', 'Claimly.runtimeconfig.json', 'LICENSE'
    $paths = $files | ForEach-Object { Join-Path $out $_ }
    Compress-Archive -LiteralPath $paths -DestinationPath $archive -Force
    $check = Join-Path 'artifacts' ("check-" + [guid]::NewGuid().ToString('N'))
    Expand-Archive -LiteralPath $archive -DestinationPath $check
    $actual = (Get-Item "$check/Claimly.exe").VersionInfo.ProductVersion.Split('+')[0]
    if ($actual -cne $version) { throw "Unexpected executable version $actual." }
    Push-Location $check
    try {
        dotnet ./Claimly.dll --test
        if ($LASTEXITCODE -ne 0) { throw 'Packaged app failed smoke tests.' }
    }
    finally { Pop-Location }

    $hash = (Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash.ToLowerInvariant()
    "$hash  $name" | Set-Content -LiteralPath "$archive.sha256" -Encoding ascii
    Write-Host "Verified $name ($hash)"
}
finally { Pop-Location }
