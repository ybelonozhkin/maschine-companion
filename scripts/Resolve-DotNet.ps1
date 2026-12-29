$ErrorActionPreference = 'Stop'
$candidates = @()
if ($env:DMM_DOTNET) { $candidates += $env:DMM_DOTNET }
if ($env:LOCALAPPDATA) { $candidates += (Join-Path $env:LOCALAPPDATA 'DeluxeMikroManager-Dev\dotnet\dotnet.exe') }
$command = Get-Command dotnet -ErrorAction SilentlyContinue
if ($command) { $candidates += $command.Source }
foreach ($candidate in $candidates | Select-Object -Unique) {
    if (!(Test-Path -LiteralPath $candidate -PathType Leaf)) { continue }
    $version = & $candidate --version 2>$null
    if ($LASTEXITCODE -eq 0 -and $version -match '^10\.0\.4[0-9]{2}$') { return $candidate }
}
throw 'Install the .NET SDK pinned in global.json, or set DMM_DOTNET to its dotnet executable. See CONTRIBUTING.md.'
