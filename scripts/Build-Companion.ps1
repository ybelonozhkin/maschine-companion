param([ValidateSet('development','preview','store','github')][string]$Channel='development')
$projectRoot = Split-Path -Parent $PSScriptRoot
$ErrorActionPreference = 'Stop'
Set-Location $projectRoot
if (Get-Process -Name MaschineCompanion -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq (Join-Path $projectRoot 'bin\MaschineCompanion.exe') }) {
    throw 'Exit this development copy of the companion before building.'
}
& python (Join-Path $PSScriptRoot 'localize.py') --check
if($LASTEXITCODE -ne 0){throw 'Text catalog validation failed.'}
& python (Join-Path $PSScriptRoot 'stamp_build.py') --channel $Channel
if($LASTEXITCODE -ne 0){throw 'Build identity generation failed.'}
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$dotnet = & (Join-Path $PSScriptRoot 'Resolve-DotNet.ps1')
& $dotnet restore DeluxeMikroManager.sln --locked-mode --nologo
if ($LASTEXITCODE -ne 0) { throw 'Locked dependency restore failed.' }
& $dotnet build DeluxeMikroManager.sln --no-restore --configuration Release --nologo
if ($LASTEXITCODE -ne 0) { throw 'SDK build failed.' }
& $dotnet artifacts\bin\DeluxeMikroManager.Engine.Tests\net10.0\DeluxeMikroManager.Engine.Tests.dll
if ($LASTEXITCODE -ne 0) { throw 'Portable Engine tests failed.' }
& $dotnet artifacts\bin\DeluxeMikroManager.Live.Tests\net10.0\DeluxeMikroManager.Live.Tests.dll
if ($LASTEXITCODE -ne 0) { throw 'Portable Live tests failed.' }
& $dotnet artifacts\bin\DeluxeMikroManager.Localization.Tests\net10.0\DeluxeMikroManager.Localization.Tests.dll
if ($LASTEXITCODE -ne 0) { throw 'Shared interface text tests failed.' }
& $dotnet artifacts\bin\DeluxeMikroManager.Diagnostics.Tests\net10.0\DeluxeMikroManager.Diagnostics.Tests.dll
if ($LASTEXITCODE -ne 0) { throw 'Diagnostics tests failed.' }
& .\bin\DeluxeMikroManager.Windows.Tests.exe
if ($LASTEXITCODE -ne 0) { throw 'Windows regression tests failed.' }
& (Join-Path $PSScriptRoot 'Archive-ManagerSymbols.ps1')
& (Join-Path $PSScriptRoot 'Build-Settings.ps1') | Write-Host
if (!(Test-Path -LiteralPath companion.ini)) { Copy-Item -LiteralPath companion.example.ini -Destination companion.ini }
& (Join-Path $PSScriptRoot 'Copy-ProductNotices.ps1') -Platform Windows -Destination (Join-Path $projectRoot 'bin')
