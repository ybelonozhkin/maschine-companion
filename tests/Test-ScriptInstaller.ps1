param([string]$ArtifactDirectory)
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
if (!$ArtifactDirectory) { $ArtifactDirectory=Join-Path ([IO.Path]::GetTempPath()) ('DmmInstall-'+[guid]::NewGuid().ToString('N').Substring(0,8)) }
New-Item -ItemType Directory -Path $ArtifactDirectory -Force | Out-Null
Write-Output "Installer test evidence: $ArtifactDirectory"
$source=Join-Path $ArtifactDirectory 'source'
New-Item -ItemType Directory -Path (Join-Path $source 'integrations\ableton') -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $root 'Install-AbletonScript.ps1'),(Join-Path $root 'THIRD-PARTY-NOTICES.md') -Destination $source
Copy-Item -LiteralPath (Join-Path $root 'LICENSES') -Destination $source -Recurse
Copy-Item -LiteralPath (Join-Path $root 'integrations\ableton\Deluxe_Mikro_Manager') -Destination (Join-Path $source 'integrations\ableton') -Recurse
$installer=Join-Path $source 'Install-AbletonScript.ps1'
function Check([bool]$Condition,[string]$Message) { if (!$Condition) { throw $Message } }
function TreeHash([string]$Directory) {
    if (!(Test-Path -LiteralPath $Directory)) { return '' }
    return (@(Get-ChildItem -LiteralPath $Directory -Recurse -File -Force | Sort-Object FullName | ForEach-Object { $_.FullName.Substring($Directory.Length)+':'+(Get-FileHash -LiteralPath $_.FullName).Hash }) -join "`n")
}
function Install([string]$Library,[string]$Log,[bool]$ExpectSuccess=$true) {
    $arguments=@('-NoProfile','-ExecutionPolicy','Bypass','-File',('"'+$installer+'"'))
    if ($Library) { $arguments+=@('-UserLibrary',('"'+$Library+'"')) }
    $process=Start-Process -FilePath powershell.exe -ArgumentList $arguments -WindowStyle Hidden -Wait -PassThru -RedirectStandardOutput (Join-Path $ArtifactDirectory $Log) -RedirectStandardError (Join-Path $ArtifactDirectory ($Log+'.err'))
    $code=$process.ExitCode; $process.Dispose()
    Check (($code -eq 0) -eq $ExpectSuccess) "Unexpected installer exit $code; see $Log"
}
$library=Join-Path $ArtifactDirectory 'library with spaces'
New-Item -ItemType Directory -Path $library | Out-Null
Install $library 'first-install.log'
$destination=Join-Path $library 'Remote Scripts\Deluxe_Mikro_Manager'
Check (Test-Path -LiteralPath (Join-Path $destination 'surface.py')) 'First install omitted the script'
Check (@(Get-ChildItem -LiteralPath (Join-Path $library '.dmm-script-backups') -Directory).Count -eq 0) 'First install created an unnecessary backup'

# An incomplete update must not replace even the first installed module.
$model=Join-Path $source 'integrations\ableton\Deluxe_Mikro_Manager\model.py'
Rename-Item -LiteralPath $model -NewName model.py.missing
$before=TreeHash $destination
Install $library 'missing-payload.log' $false
Check ((TreeHash $destination) -eq $before) 'Incomplete update changed the installed version'
Rename-Item -LiteralPath ($model+'.missing') -NewName model.py

# Preserve unknown user files and the complete previous version; discard old caches
# from the active installation without inspecting their bytecode.
Set-Content -LiteralPath (Join-Path $destination '__init__.py') -Value '# previous version' -Encoding UTF8
New-Item -ItemType Directory -Path (Join-Path $destination 'local'),(Join-Path $destination '__pycache__') | Out-Null
Set-Content -LiteralPath (Join-Path $destination 'local\preferences.json') -Value '{"keep":true}' -Encoding UTF8
Set-Content -LiteralPath (Join-Path $destination '__pycache__\old.pyc') -Value 'synthetic cache marker' -Encoding ASCII
$previous=TreeHash $destination
Install $library 'upgrade.log'
$backup=@(Get-ChildItem -LiteralPath (Join-Path $library '.dmm-script-backups') -Directory)
Check ($backup.Count -eq 1) 'Upgrade did not retain exactly one previous version'
Check ((TreeHash $backup[0].FullName) -eq $previous) 'Previous installation backup differs'
Check ((Get-Content -LiteralPath (Join-Path $destination 'local\preferences.json') -Raw).Contains('true')) 'Upgrade lost a custom user file'
Check (!(Test-Path -LiteralPath (Join-Path $destination '__pycache__'))) 'Upgrade retained stale active bytecode'
Check ((Get-FileHash -LiteralPath (Join-Path $destination '__init__.py')).Hash -eq (Get-FileHash -LiteralPath (Join-Path $source 'integrations\ableton\Deluxe_Mikro_Manager\__init__.py')).Hash) 'Upgrade did not install current source'

# Source validation is complete before any old destination is moved.
$notice=Join-Path $source 'LICENSES\helvetica-x11-LICENSE.txt'
Rename-Item -LiteralPath $notice -NewName helvetica-x11-LICENSE.txt.missing
$before=TreeHash $destination
Install $library 'missing-notice.log' $false
Check ((TreeHash $destination) -eq $before) 'Missing license left a partial installation'
Rename-Item -LiteralPath ($notice+'.missing') -NewName helvetica-x11-LICENSE.txt

# A real filesystem failure after staging must leave the old installation intact.
Add-Type @'
using System;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
public static class DmmInstallerTestLock {
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
 public static extern SafeFileHandle CreateFile(string path,uint access,uint share,IntPtr security,uint disposition,uint flags,IntPtr template);
}
'@
$before=TreeHash $destination
$directoryLock=[DmmInstallerTestLock]::CreateFile($destination,2147483648,3,[IntPtr]::Zero,3,0x02000000,[IntPtr]::Zero)
Check (!$directoryLock.IsInvalid) 'Cannot create the directory-lock test fixture'
try { Install $library 'locked-destination.log' $false } finally { $directoryLock.Dispose() }
Check ((TreeHash $destination) -eq $before) 'Failed directory replacement changed the installed files'
Check (@(Get-ChildItem -LiteralPath (Join-Path $library '.dmm-script-backups') -Directory).Count -eq 1) 'Failed update left staging files or moved the previous version'

# A path conflict remains untouched and produces a failure.
$conflictLibrary=Join-Path $ArtifactDirectory 'conflict'
New-Item -ItemType Directory -Path (Join-Path $conflictLibrary 'Remote Scripts') -Force | Out-Null
$conflict=Join-Path $conflictLibrary 'Remote Scripts\Deluxe_Mikro_Manager'
Set-Content -LiteralPath $conflict -Value 'keep this file' -Encoding ASCII
Install $conflictLibrary 'conflict.log' $false
Check ((Get-Content -LiteralPath $conflict -Raw).Contains('keep this file')) 'Destination conflict was overwritten'

# Detect a valid beta profile and skip corrupt/newer and unrelated profile names.
$fakeAppData=Join-Path $ArtifactDirectory 'appdata'
$beta=Join-Path $fakeAppData 'Ableton\Live 12.4.7b1\Preferences'
$broken=Join-Path $fakeAppData 'Ableton\Live 12.5.0\Preferences'
$autoLibrary=Join-Path $ArtifactDirectory 'automatic-library'
New-Item -ItemType Directory -Path $beta,$broken,$autoLibrary,(Join-Path $fakeAppData 'Ableton\Live 12.invalid') -Force | Out-Null
$escaped=[Security.SecurityElement]::Escape((Split-Path -Parent $autoLibrary)+'\')
"<Root><UserLibrary><LibraryProject><ProjectPath Value=`"$escaped`"/><ProjectName Value=`"automatic-library`"/></LibraryProject></UserLibrary></Root>" | Set-Content -LiteralPath (Join-Path $beta 'Library.cfg') -Encoding UTF8
Set-Content -LiteralPath (Join-Path $broken 'Library.cfg') -Value '<broken XML' -Encoding UTF8
$savedAppData=$env:APPDATA
try {
    $env:APPDATA=$fakeAppData
    Install '' 'automatic-library.log'
} finally { $env:APPDATA=$savedAppData }
Check (Test-Path -LiteralPath (Join-Path $autoLibrary 'Remote Scripts\Deluxe_Mikro_Manager\surface.py')) 'Automatic selection used the wrong library'
# Migrate the previous package name, preserving the entire installation in a backup.
$migration=Join-Path $ArtifactDirectory 'migration-library'
$legacy=Join-Path $migration 'Remote Scripts\MikroCompanion'
New-Item -ItemType Directory -Force $legacy | Out-Null
Set-Content -LiteralPath (Join-Path $legacy 'surface.py') -Value '# previous script' -Encoding UTF8
Set-Content -LiteralPath (Join-Path $legacy 'custom.json') -Value '{"keep":true}' -Encoding UTF8
$legacyHash=TreeHash $legacy
Install $migration 'migration.log'
$current=Join-Path $migration 'Remote Scripts\Deluxe_Mikro_Manager'
Check ((Test-Path -LiteralPath (Join-Path $current 'surface.py')) -and !(Test-Path -LiteralPath $legacy)) 'Previous script name remains active after migration'
Check (Test-Path -LiteralPath (Join-Path $current 'custom.json')) 'Migration lost a custom user file'
$migrationBackups=@(Get-ChildItem -LiteralPath (Join-Path $migration '.dmm-script-backups') -Directory)
Check ($migrationBackups.Count -eq 1 -and (TreeHash $migrationBackups[0].FullName) -eq $legacyHash) 'Migration backup differs from the original'

# If both names exist, back up both versions and activate the current package.
New-Item -ItemType Directory -Force $legacy | Out-Null
Set-Content -LiteralPath (Join-Path $legacy 'legacy-user-file.json') -Value '{"keep":2}' -Encoding UTF8
$dualLegacy=TreeHash $legacy
Install $migration 'dual-name.log'
Check (!(Test-Path -LiteralPath $legacy)) 'Dual-name update kept the old control surface active'
$retired=@(Get-ChildItem -LiteralPath (Join-Path $migration '.dmm-script-backups') -Directory | Where-Object {$_.Name -match '-legacy-\d+$'})
Check ($retired.Count -eq 1 -and (TreeHash $retired[0].FullName) -eq $dualLegacy) 'Dual-name update lost the retired installation'

# A locked old name rolls back the modern installation as well.
New-Item -ItemType Directory -Force $legacy | Out-Null
Set-Content -LiteralPath (Join-Path $legacy 'keep.txt') -Value 'locked previous folder' -Encoding UTF8
$beforeCurrent=TreeHash $current;$beforeLegacy=TreeHash $legacy
$directoryLock=[DmmInstallerTestLock]::CreateFile($legacy,2147483648,3,[IntPtr]::Zero,3,0x02000000,[IntPtr]::Zero)
Check (!$directoryLock.IsInvalid) 'Cannot lock previous package fixture'
try {Install $migration 'locked-legacy.log' $false} finally {$directoryLock.Dispose()}
Check ((TreeHash $current) -eq $beforeCurrent -and (TreeHash $legacy) -eq $beforeLegacy) 'Failed migration changed an existing installation'
Write-Output "PASS script installer: install, upgrade, name migration, dual-name backup/rollback, custom files and Live profile detection. Evidence: $ArtifactDirectory"

# Retire the early spaced-name package too, preserving all three versions.
$spaced=Join-Path $migration 'Remote Scripts\Deluxe Mikro Manager'
New-Item -ItemType Directory -Force $spaced | Out-Null
Set-Content -LiteralPath (Join-Path $spaced 'spaced-user-file.json') -Value '{"keep":3}' -Encoding UTF8
$spacedHash=TreeHash $spaced
Install $migration 'spaced-migration.log'
Check (!(Test-Path -LiteralPath $spaced)) 'Invalid spaced package remains discoverable'
Check (@(Get-ChildItem -LiteralPath (Join-Path $migration '.dmm-script-backups') -Directory | Where-Object {(TreeHash $_.FullName) -eq $spacedHash}).Count -eq 1) 'Spaced package backup differs'
Write-Output 'PASS migration from the early spaced package name'
