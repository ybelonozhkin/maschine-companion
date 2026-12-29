param([switch]$Archive)
$projectRoot = Split-Path -Parent $PSScriptRoot
$ErrorActionPreference = 'Stop'
Set-Location $projectRoot
$build=Get-Content -LiteralPath (Join-Path $projectRoot 'artifacts/build-identity.json') -Raw | ConvertFrom-Json
$version=[string]$build.version
$binaryVersion=[Diagnostics.FileVersionInfo]::GetVersionInfo((Join-Path $projectRoot 'bin/MaschineCompanion.exe')).ProductVersion
if(!$binaryVersion.StartsWith($version+'+'+$build.buildId)){throw 'Rebuild the manager: compiled build identity differs from the build record.'}
if ($env:GITHUB_REF_TYPE -eq 'tag' -and $env:GITHUB_REF_NAME -ne "v$version") { throw 'Tag and application version do not match.' }
$stamp = [DateTime]::UtcNow.ToString('yyyyMMddTHHmmssfffZ')
$name = "DeluxeMikroManager-development-$stamp-win-x64"
$distribution = Join-Path $projectRoot 'dist'
$output = Join-Path $distribution $name
# Never copy an existing bin directory or reuse a possibly contaminated staging folder.
if (Test-Path -LiteralPath $output) { throw "Staging directory already exists: $output. Use a fresh checkout or rename the existing directory." }
$binaries = @('MaschineCompanion.exe','MaschineCompanion.exe.config','DeluxeMikroManager.Localization.dll','DeluxeMikroManager.Diagnostics.dll','DeluxeMikroManager.Engine.dll','DeluxeMikroManager.Live.dll','DeluxeMikroManager.WindowsShell.dll','CompanionMidi.dll','Windows.Devices.Midi2.dll','Windows.Devices.Midi2.pri')
foreach ($nameRequired in $binaries) {
    if (!(Test-Path -LiteralPath (Join-Path $projectRoot "bin\$nameRequired") -PathType Leaf)) { throw "Build the Live integration first: missing $nameRequired" }
}
New-Item -ItemType Directory -Path (Join-Path $output 'bin') -Force | Out-Null
foreach ($file in $binaries) { Copy-Item -LiteralPath (Join-Path $projectRoot "bin\$file") -Destination (Join-Path $output 'bin') }
$settingsBuild=Get-Content -LiteralPath (Join-Path $projectRoot 'artifacts\settings-publish.json') -Raw | ConvertFrom-Json
$settingsSource=[string]$settingsBuild.directory
$settingsInventory=Get-Content -LiteralPath (Join-Path $settingsSource 'SETTINGS-FILES.json') -Raw | ConvertFrom-Json
if(!$settingsInventory.selfContained -or $settingsInventory.format -ne 1){throw 'Build the self-contained WinUI settings app first'}
foreach($entry in $settingsInventory.files){
 $from=[IO.Path]::GetFullPath((Join-Path $settingsSource $entry.path))
 if(!$from.StartsWith($settingsSource.TrimEnd('\')+'\',[StringComparison]::OrdinalIgnoreCase)){throw 'Settings inventory escapes its publish folder'}
 if((Get-FileHash -LiteralPath $from -Algorithm SHA256).Hash.ToLowerInvariant() -ne $entry.sha256){throw "Settings runtime hash mismatch: $($entry.path)"}
 $to=Join-Path $output $entry.path;New-Item -ItemType Directory -Path (Split-Path -Parent $to) -Force | Out-Null;Copy-Item -LiteralPath $from -Destination $to
}
Copy-Item -LiteralPath (Join-Path $settingsSource 'SETTINGS-FILES.json') -Destination $output
foreach ($file in @('Start-Companion.cmd','Install-AbletonScript.ps1','companion.example.ini','README.md','CHANGELOG.md','ROADMAP.md','CONTRIBUTING.md','GETTING-STARTED.md','PRIVACY.md')) {
    Copy-Item -LiteralPath (Join-Path $projectRoot $file) -Destination $output
}
Copy-Item -LiteralPath (Join-Path $projectRoot 'companion.example.ini') -Destination (Join-Path $output 'companion.ini')
New-Item -ItemType Directory -Path (Join-Path $output 'integrations\ableton\Deluxe_Mikro_Manager'),(Join-Path $output 'basic'),(Join-Path $output 'launcher'),(Join-Path $output 'LICENSES'),(Join-Path $output 'assets') -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $projectRoot 'basic\README.md') -Destination (Join-Path $output 'basic')
foreach ($file in @('README.md','CONFIGURATION.md')) {
    Copy-Item -LiteralPath (Join-Path $projectRoot "launcher\$file") -Destination (Join-Path $output 'launcher')
}
$scriptFiles = @('__init__.py','model.py','activity.py','clip_activity.py','keyboard.py','editing.py','selection.py','mixer.py','navigation.py','devices.py','browser.py','sequencer.py','pattern.py','ownership.py','controls.py','feedback.py','surface.py')
foreach ($file in $scriptFiles) {
    Copy-Item -LiteralPath (Join-Path $projectRoot "integrations\ableton\Deluxe_Mikro_Manager\$file") -Destination (Join-Path $output 'integrations\ableton\Deluxe_Mikro_Manager')
}
foreach ($file in @('README.md')) { Copy-Item -LiteralPath (Join-Path $projectRoot "integrations\ableton\$file") -Destination (Join-Path $output 'integrations\ableton') }
New-Item -ItemType Directory -Force -Path (Join-Path $output 'docs\development') | Out-Null
Copy-Item -LiteralPath (Join-Path $projectRoot 'docs\development\ARCHITECTURE.md') -Destination (Join-Path $output 'docs\development')
Copy-Item -LiteralPath (Join-Path $projectRoot 'docs\development\PLATFORM-PORTING.md') -Destination (Join-Path $output 'docs\development')
New-Item -ItemType Directory -Force -Path (Join-Path $output 'docs\user') | Out-Null
Copy-Item -LiteralPath (Join-Path $projectRoot 'docs\user\WINDOWS-INSTALLATION.md') -Destination (Join-Path $output 'docs\user')
New-Item -ItemType Directory -Force -Path (Join-Path $output 'apps\Android') | Out-Null
Copy-Item -LiteralPath (Join-Path $projectRoot 'apps\Android\README.md') -Destination (Join-Path $output 'apps\Android')
& (Join-Path $PSScriptRoot 'Copy-ProductNotices.ps1') -Platform Windows -Destination $output
Copy-Item -LiteralPath (Join-Path $projectRoot 'assets\maschine-button.svg') -Destination (Join-Path $output 'assets')
$commit = (& git rev-parse HEAD).Trim()
if ($LASTEXITCODE -ne 0) { throw 'Cannot identify the source commit.' }
if($build.revision -ne $commit){throw 'Rebuild after changing the source commit.'}
if($settingsBuild.buildId -ne $build.buildId){throw 'Rebuild Settings with the same build identity as the manager'}
if($settingsBuild.commit -ne $commit){throw 'Rebuild Settings for the current source commit'}
$dirty = @(& git status --porcelain).Count -gt 0
@{version=$version;buildId=$build.buildId;buildChannel=$build.channel;sourceHash=$build.sourceHash;buildUtc=$build.buildUtc;commit=$commit;sourceModified=$dirty;platform='windows-x64';signed=$false;channel='development';product='Deluxe Mikro Manager'} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $output 'BUILD-INFO.json') -Encoding UTF8
$hashes = foreach ($file in Get-ChildItem -LiteralPath $output -Recurse -File | Sort-Object FullName) {
    $relative = $file.FullName.Substring($output.Length+1).Replace('\','/')
    '{0}  {1}' -f (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash.ToLowerInvariant(), $relative
}
$hashes | Set-Content -LiteralPath (Join-Path $output 'SHA256SUMS.txt') -Encoding ASCII
# Use pending changes for development and the exact version for tagged builds.
$changelog = Get-Content -LiteralPath CHANGELOG.md -Raw -Encoding UTF8
$notes = ''
$headings = if ($env:GITHUB_REF_TYPE -eq 'tag' -or ($build.channel -in @('store','github'))) { @($version) } else { @('Unreleased', $version) }
foreach ($heading in $headings) {
    $entryPattern = '(?ms)^## \[' + [regex]::Escape($heading) + '\][^\r\n]*\r?\n(.*?)(?=^## \[|\z)'
    $notes = [regex]::Match($changelog, $entryPattern).Groups[1].Value.Trim()
    if ($notes -match '(?m)^(?!#)\S') { break }
    $notes = ''
}
if (!$notes) { throw "The changelog entry for $version is missing or empty." }
New-Item -ItemType Directory -Force -Path $distribution | Out-Null
$notes | Set-Content -LiteralPath (Join-Path $distribution 'RELEASE-NOTES.md') -Encoding UTF8
if ($Archive) {
    $archivePath = Join-Path $distribution "$name.zip"
    if (Test-Path -LiteralPath $archivePath) { throw "Archive already exists: $archivePath" }
    Compress-Archive -LiteralPath $output -DestinationPath $archivePath
    '{0}  {1}' -f (Get-FileHash -LiteralPath $archivePath -Algorithm SHA256).Hash.ToLowerInvariant(), "$name.zip" | Set-Content -LiteralPath (Join-Path $distribution 'SHA256SUMS.txt') -Encoding ASCII
}
Write-Host "Prepared development package: $output"
Write-Output $output
