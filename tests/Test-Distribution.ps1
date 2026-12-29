param([string]$PackageDirectory)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$packages = if ($PackageDirectory) { @(Get-Item -LiteralPath $PackageDirectory) } else { @(Get-ChildItem -LiteralPath (Join-Path $root 'dist') -Directory -Filter 'DeluxeMikroManager-development-*-win-x64') }
if ($packages.Count -ne 1) { throw 'Expected one staged distribution.' }
$package = $packages[0].FullName
$expected = @(
    'bin/MaschineCompanion.exe','bin/MaschineCompanion.exe.config','bin/DeluxeMikroManager.Localization.dll','bin/DeluxeMikroManager.Diagnostics.dll','bin/DeluxeMikroManager.Engine.dll','bin/DeluxeMikroManager.Live.dll','bin/DeluxeMikroManager.WindowsShell.dll','bin/CompanionMidi.dll','bin/Windows.Devices.Midi2.dll','bin/Windows.Devices.Midi2.pri',
    'Start-Companion.cmd','Install-AbletonScript.ps1','companion.example.ini','companion.ini','README.md','CHANGELOG.md','ROADMAP.md',
    'THIRD-PARTY-NOTICES.md','GETTING-STARTED.md','PRIVACY.md','CONTRIBUTING.md','BUILD-INFO.json','SHA256SUMS.txt','integrations/ableton/README.md','assets/maschine-button.svg',
    'launcher/README.md','launcher/CONFIGURATION.md','basic/README.md','docs/development/ARCHITECTURE.md','docs/development/PLATFORM-PORTING.md','docs/user/WINDOWS-INSTALLATION.md','apps/Android/README.md'
)
$settings=Get-Content -LiteralPath (Join-Path $package 'SETTINGS-FILES.json') -Raw | ConvertFrom-Json
if($settings.format -ne 1 -or !$settings.selfContained -or $settings.framework -ne 'WinUI 3'){throw 'Invalid Settings runtime inventory'}
$expected+='SETTINGS-FILES.json'
$settingsNames=@()
foreach($entry in $settings.files){
 $relative=[string]$entry.path
 if($relative -match '(^|/)\.\.(/|$)|^[/\\]|:' -or $relative -in $settingsNames){throw 'Unsafe or duplicate Settings entry'}
 $from=[IO.Path]::GetFullPath((Join-Path $package $relative))
 if(!$from.StartsWith($package+'\',[StringComparison]::OrdinalIgnoreCase)){throw 'Settings entry escapes package'}
 if((Get-FileHash -LiteralPath $from -Algorithm SHA256).Hash.ToLowerInvariant() -ne $entry.sha256){throw "Settings hash mismatch: $relative"}
 $settingsNames+=$relative;$expected+=$relative
}
foreach($required in @('DeluxeMikroManager.Settings.exe','DeluxeMikroManager.WindowsShell.dll','Microsoft.WinUI.dll','Microsoft.UI.Xaml.dll','resources.pri','App.xbf','coreclr.dll','DeluxeMikroManager.Settings.runtimeconfig.json')){if($required -notin $settingsNames){throw "Missing self-contained Settings file: $required"}}
foreach ($name in @('__init__.py','model.py','activity.py','clip_activity.py','keyboard.py','editing.py','selection.py','mixer.py','navigation.py','devices.py','browser.py','sequencer.py','pattern.py','ownership.py','controls.py','feedback.py','surface.py')) {
    $expected += "integrations/ableton/Deluxe_Mikro_Manager/$name"
}
$noticeManifest=Get-Content -LiteralPath (Join-Path $root 'packaging\NoticeFiles.json') -Raw | ConvertFrom-Json
foreach ($name in $noticeManifest.Windows) { $expected += "LICENSES/$name" }
$actual = @(Get-ChildItem -LiteralPath $package -Recurse -File | ForEach-Object { $_.FullName.Substring($package.Length+1).Replace('\','/') })
$difference = @(Compare-Object ($expected | Sort-Object) ($actual | Sort-Object))
if ($difference.Count) { throw "Unexpected distribution contents: $($difference | Out-String)" }
if ((Get-FileHash -LiteralPath (Join-Path $package 'companion.ini')).Hash -ne (Get-FileHash -LiteralPath (Join-Path $root 'companion.example.ini')).Hash) { throw 'The packaged config must be the example config.' }
$checked = @()
foreach ($line in Get-Content -LiteralPath (Join-Path $package 'SHA256SUMS.txt')) {
    if ($line -notmatch '^([0-9a-f]{64})  (.+)$') { throw 'Invalid checksum line.' }
    $digest = $Matches[1]; $relative = $Matches[2]
    if ($relative -notin $expected -or $relative -eq 'SHA256SUMS.txt' -or $relative -in $checked) { throw "Unexpected checksum entry: $relative" }
    if ((Get-FileHash -LiteralPath (Join-Path $package $relative) -Algorithm SHA256).Hash -ne $digest) { throw "Checksum mismatch: $relative" }
    $checked += $relative
}
if ($checked.Count -ne $expected.Count-1) { throw 'Not all files have checksums.' }
# Exercise the packaged installer against an empty temporary User Library.
$library = Join-Path ([IO.Path]::GetTempPath()) ('DeluxeMikroManager-install-test-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $library | Out-Null
& (Join-Path $package 'Install-AbletonScript.ps1') -UserLibrary $library
$installed = Join-Path $library 'Remote Scripts\Deluxe_Mikro_Manager'
foreach ($relative in $expected | Where-Object { $_ -like 'integrations/ableton/Deluxe_Mikro_Manager/*' -or $_ -like 'LICENSES/*' -or $_ -in @('LICENSE','THIRD-PARTY-NOTICES.md') }) {
    $target = $relative -replace '^integrations/ableton/Deluxe_Mikro_Manager/', ''
    if ((Get-FileHash -LiteralPath (Join-Path $installed $target)).Hash -ne (Get-FileHash -LiteralPath (Join-Path $package $relative)).Hash) { throw "Installed file differs: $relative" }
}
$archive = "$package.zip"
if (Test-Path -LiteralPath $archive) {
    $archiveHash = Get-Content -LiteralPath (Join-Path $root 'dist\SHA256SUMS.txt') -Raw
    if ($archiveHash.Trim() -ne ('{0}  {1}' -f (Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash.ToLowerInvariant(), [IO.Path]::GetFileName($archive))) { throw 'Archive checksum mismatch.' }
    $unpacked = Join-Path ([IO.Path]::GetTempPath()) ('DeluxeMikroManager-extract-test-' + [guid]::NewGuid().ToString('N'))
    Expand-Archive -LiteralPath $archive -DestinationPath $unpacked
    $extractedPackage = Join-Path $unpacked ([IO.Path]::GetFileName($package))
    $extractedFiles = @(Get-ChildItem -LiteralPath $extractedPackage -Recurse -File)
    if ($extractedFiles.Count -ne $actual.Count) { throw 'Archive file count differs.' }
    foreach ($relative in $actual) {
        if ((Get-FileHash -LiteralPath (Join-Path $extractedPackage $relative)).Hash -ne (Get-FileHash -LiteralPath (Join-Path $package $relative)).Hash) { throw "Archive file differs: $relative" }
    }
}
Write-Output "Distribution verified: $($actual.Count) files; hashes, default config and Live script installation passed."
