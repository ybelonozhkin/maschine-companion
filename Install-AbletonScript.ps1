param([string]$UserLibrary)
$ErrorActionPreference = 'Stop'

if (!$UserLibrary) {
    $preferencesRoot = Join-Path $env:APPDATA 'Ableton'
    $candidates = if (Test-Path -LiteralPath $preferencesRoot -PathType Container) {
        foreach ($directory in Get-ChildItem -LiteralPath $preferencesRoot -Directory) {
            if ($directory.Name -match '^Live (12\.\d+(?:\.\d+)?)(?:[ab]\d+)?$') {
                [pscustomobject]@{ Directory=$directory; Version=[version]$Matches[1]; Modified=$directory.LastWriteTimeUtc }
            }
        }
    }
    foreach ($candidate in $candidates | Sort-Object Version,Modified -Descending) {
        $config = Join-Path $candidate.Directory.FullName 'Preferences\Library.cfg'
        if (!(Test-Path -LiteralPath $config -PathType Leaf)) { continue }
        try {
            $document = [xml](Get-Content -LiteralPath $config -Raw -Encoding UTF8)
            $entry = $document.SelectSingleNode('//UserLibrary/LibraryProject')
            if ($entry -and $entry.ProjectPath.Value -and $entry.ProjectName.Value) {
                $found = Join-Path $entry.ProjectPath.Value $entry.ProjectName.Value
                if (Test-Path -LiteralPath $found -PathType Container) { $UserLibrary=$found; break }
            }
        } catch { Write-Verbose "Skipping unreadable Live preferences: $config" }
    }
}
if (!$UserLibrary -or !(Test-Path -LiteralPath $UserLibrary -PathType Container)) { throw 'Pass the existing Ableton User Library directory with -UserLibrary.' }
$resolved = Resolve-Path -LiteralPath $UserLibrary
if ($resolved.Provider.Name -ne 'FileSystem') { throw 'UserLibrary must be a filesystem directory.' }
$libraryRoot = [IO.Path]::GetFullPath($resolved.Path).TrimEnd('\','/')
$libraryPrefix = $libraryRoot + [IO.Path]::DirectorySeparatorChar

function Assert-LibraryPath([string]$Path) {
    $full = [IO.Path]::GetFullPath($Path)
    if (!$full.StartsWith($libraryPrefix,[StringComparison]::OrdinalIgnoreCase)) { throw "Path is outside the selected User Library: $full" }
    # Do not traverse directory junctions or symbolic links below the selected root.
    # Cloud placeholders are not links and remain supported.
    $cursor=$full
    while ($cursor.Length -gt $libraryRoot.Length) {
        if (Test-Path -LiteralPath $cursor) {
            $item=Get-Item -LiteralPath $cursor -Force
            if ($item.LinkType) { throw "Linked script directories are not supported: $cursor" }
        }
        $cursor=Split-Path -Parent $cursor
    }
    return $full
}
function Copy-ExistingFiles([string]$From,[string]$To) {
    foreach ($item in Get-ChildItem -LiteralPath $From -Force) {
        if ($item.Name -eq '__pycache__') { continue }
        [void](Assert-LibraryPath $item.FullName)
        $target=Assert-LibraryPath (Join-Path $To $item.Name)
        if ($item.PSIsContainer) { New-Item -ItemType Directory -Path $target -Force | Out-Null; Copy-ExistingFiles $item.FullName $target }
        else { Copy-Item -LiteralPath $item.FullName -Destination $target }
    }
}

$scriptNames=@('__init__.py','model.py','activity.py','clip_activity.py','keyboard.py','editing.py','selection.py','mixer.py','navigation.py','devices.py','browser.py','sequencer.py','pattern.py','ownership.py','controls.py','feedback.py','surface.py')
$notice=Join-Path $PSScriptRoot 'THIRD-PARTY-NOTICES.md'
if(!(Test-Path -LiteralPath $notice -PathType Leaf)){throw 'The package is incomplete. Extract the complete download and retry.'}
$licenseNames=@([regex]::Matches([IO.File]::ReadAllText($notice),'\(LICENSES/([A-Za-z0-9][A-Za-z0-9_-]*\.txt)\)') | ForEach-Object {$_.Groups[1].Value} | Sort-Object -Unique)
if(!$licenseNames.Count){throw 'The package license list is empty.'}
$payload=@(
    foreach ($name in $scriptNames) { [pscustomobject]@{Source="integrations\ableton\Deluxe_Mikro_Manager\$name"; Target=$name} }
    [pscustomobject]@{Source='THIRD-PARTY-NOTICES.md'; Target='THIRD-PARTY-NOTICES.md'}
    foreach ($name in $licenseNames) { [pscustomobject]@{Source="LICENSES\$name"; Target="LICENSES\$name"} }
)
# Validate the complete source before touching an existing installation.
foreach ($entry in $payload) {
    $source=Join-Path $PSScriptRoot $entry.Source
    if (!(Test-Path -LiteralPath $source -PathType Leaf)) { throw "The package is incomplete: $($entry.Source). Extract the complete download and retry." }
    $entry | Add-Member -NotePropertyName Hash -NotePropertyValue (Get-FileHash -LiteralPath $source -Algorithm SHA256).Hash
}
$destination=Assert-LibraryPath (Join-Path $libraryRoot 'Remote Scripts\Deluxe_Mikro_Manager')
if ((Test-Path -LiteralPath $destination) -and !(Test-Path -LiteralPath $destination -PathType Container)) { throw 'The script destination exists as a file.' }
$aliases=@(
    Assert-LibraryPath (Join-Path $libraryRoot 'Remote Scripts\Deluxe Mikro Manager')
    Assert-LibraryPath (Join-Path $libraryRoot 'Remote Scripts\MikroCompanion')
)
foreach($alias in $aliases){if((Test-Path -LiteralPath $alias) -and !(Test-Path -LiteralPath $alias -PathType Container)){throw 'A previous script destination exists as a file.'}}
$existing=@(@($destination)+$aliases | Where-Object {Test-Path -LiteralPath $_ -PathType Container})
$previous=if($existing.Count){$existing[0]}else{''}
$backups=Assert-LibraryPath (Join-Path $libraryRoot '.dmm-script-backups')
$id=[guid]::NewGuid().ToString('N').Substring(0,8)
$stage=Assert-LibraryPath (Join-Path $backups ('.stage-'+$id))
$backup=Assert-LibraryPath (Join-Path $backups ((Get-Date -Format 'yyyyMMdd-HHmmss')+'-'+$id))
$archived=New-Object 'System.Collections.Generic.List[object]'
$movedPrevious=$false
try {
    New-Item -ItemType Directory -Path $stage | Out-Null
    if ($previous) { Copy-ExistingFiles $previous $stage }
    foreach ($entry in $payload) {
        $target=Assert-LibraryPath (Join-Path $stage $entry.Target)
        New-Item -ItemType Directory -Path (Split-Path -Parent $target) -Force | Out-Null
        Copy-Item -LiteralPath (Join-Path $PSScriptRoot $entry.Source) -Destination $target -Force
        if ((Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash -ne $entry.Hash) { throw "Staged file verification failed: $($entry.Target)" }
    }
    New-Item -ItemType Directory -Path (Split-Path -Parent $destination) -Force | Out-Null
    if ($previous) {
        [void](Assert-LibraryPath $previous); [void](Assert-LibraryPath $backup)
        [IO.Directory]::Move($previous,$backup); $movedPrevious=$true
    }
    try {
        foreach($alias in $aliases){
            if($alias -eq $previous -or !(Test-Path -LiteralPath $alias -PathType Container)){continue}
            $aliasBackup=Assert-LibraryPath ($backup+'-legacy-'+$archived.Count)
            [void](Assert-LibraryPath $alias);[IO.Directory]::Move($alias,$aliasBackup)
            $archived.Add([pscustomobject]@{Original=$alias;Backup=$aliasBackup})
        }
        [void](Assert-LibraryPath $stage); [void](Assert-LibraryPath $destination)
        [IO.Directory]::Move($stage,$destination)
    } catch {
        for($index=$archived.Count-1;$index -ge 0;$index--){
            $item=$archived[$index];[void](Assert-LibraryPath $item.Backup);[void](Assert-LibraryPath $item.Original);[IO.Directory]::Move($item.Backup,$item.Original)
        }
        $archived.Clear()
        if ($movedPrevious -and !(Test-Path -LiteralPath $previous)) {
            [void](Assert-LibraryPath $backup); [void](Assert-LibraryPath $previous)
            [IO.Directory]::Move($backup,$previous); $movedPrevious=$false
        }
        throw
    }
} catch {
    if ($movedPrevious) { Write-Warning "The previous installation is preserved at $backup" }
    throw
} finally {
    if (Test-Path -LiteralPath $stage -PathType Container) { [void](Assert-LibraryPath $stage); Remove-Item -LiteralPath $stage -Recurse -Force }
}
Write-Output "Installed: $destination"
if ($movedPrevious) { Write-Output "Previous version backup: $backup" }
foreach($item in $archived){Write-Output "Previous script backup: $($item.Backup)"}
Write-Output 'Restart Live and select Deluxe Mikro Manager as Control Surface and Input in the existing control surface row.'
