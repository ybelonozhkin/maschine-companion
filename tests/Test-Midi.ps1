param([switch]$BasicOnly)
$root = Split-Path -Parent $PSScriptRoot
$ErrorActionPreference = 'Stop'
Set-Location $root
if (Get-Process -Name MaschineCompanion -ErrorAction SilentlyContinue) { throw 'Exit the companion before running the MIDI loopback test.' }
if (!(Test-Path -LiteralPath bin\CompanionMidi.dll)) { throw 'Build the native MIDI bridge first: scripts\Build.ps1.' }
$dotnet = & (Join-Path $root 'scripts\Resolve-DotNet.ps1')
& $dotnet build tests\Windows\DeluxeMikroManager.Windows.Tests.csproj --configuration Release --nologo
if ($LASTEXITCODE -ne 0) { throw 'MIDI test build failed.' }
if ($BasicOnly) { & .\bin\DeluxeMikroManager.Windows.Tests.exe --basic-midi }
else { & .\bin\DeluxeMikroManager.Windows.Tests.exe --midi }
if ($LASTEXITCODE -ne 0) { throw 'Windows MIDI Services loopback failed.' }
