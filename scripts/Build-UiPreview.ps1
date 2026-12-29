param([switch]$NoLaunch,[string]$SmokeDir='')
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$project=Join-Path $root 'apps\Windows.UiPreview\DeluxeMikroManager.UiPreview.csproj'
$output=Join-Path $root 'artifacts\bin\DeluxeMikroManager.UiPreview\net10.0-windows10.0.26100.0\win-x64'
$exe=Join-Path $output 'DeluxeMikroManager.UiPreview.exe'
$started=[DateTime]::UtcNow
# Only the UI preview listens to this event. Never signal the real manager.
try { $event=[Threading.EventWaitHandle]::OpenExisting('Local\DeluxeMikroManager.UiPreview.Exit');$event.Set() | Out-Null;$event.Dispose() } catch [Threading.WaitHandleCannotBeOpenedException] {}
$processes=@(Get-Process -Name DeluxeMikroManager.UiPreview -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $exe })
foreach($process in $processes){if(!$process.WaitForExit(5000)){throw 'Close the UI preview before rebuilding.'}}
$dotnet=& (Join-Path $PSScriptRoot 'Resolve-DotNet.ps1')
& python (Join-Path $PSScriptRoot 'localize.py') --check
if($LASTEXITCODE -ne 0){throw 'Text catalog validation failed.'}
& python (Join-Path $PSScriptRoot 'stamp_build.py') --channel preview
if($LASTEXITCODE -ne 0){throw 'Build identity generation failed.'}
$env:DOTNET_CLI_TELEMETRY_OPTOUT='1'
$lock=Join-Path (Split-Path -Parent $project) 'packages.lock.json'
$restore=@('restore',$project,'--nologo');if(Test-Path -LiteralPath $lock){$restore+='--locked-mode'}
& $dotnet @restore
if($LASTEXITCODE -ne 0){throw 'UI preview dependency restore failed.'}
& $dotnet build $project --no-restore -c Debug --nologo
if($LASTEXITCODE -ne 0){throw 'UI preview build failed.'}
foreach($required in @($exe,(Join-Path $output 'resources.pri'),(Join-Path $output 'App.xbf'))){if(!(Test-Path -LiteralPath $required)){throw "Preview resource missing: $required"}}
$guides=Join-Path $output 'Guides'
$documents=@('GETTING-STARTED.md','basic\README.md','integrations\ableton\README.md','PRIVACY.md','docs\user\WINDOWS-INSTALLATION.md')
foreach($relative in $documents){$source=Join-Path $root $relative;$target=Join-Path $guides $relative;New-Item -ItemType Directory -Force (Split-Path -Parent $target) | Out-Null;if(!(Test-Path -LiteralPath $target) -or (Get-FileHash -LiteralPath $source).Hash -ne (Get-FileHash -LiteralPath $target).Hash){Copy-Item -LiteralPath $source -Destination $target}}
& (Join-Path $PSScriptRoot 'Copy-ProductNotices.ps1') -Platform Windows -Destination $guides
# Remove only obsolete generated guide files from earlier preview builds.
foreach($relative in @('LICENSE','launcher\README.md','launcher\CONFIGURATION.md')){$target=Join-Path $guides $relative;if(Test-Path -LiteralPath $target -PathType Leaf){Remove-Item -LiteralPath $target}}
# The preview candidate moves these pages; keep its bundled help consistent without changing product documentation.
foreach($file in Get-ChildItem -LiteralPath $guides -Recurse -Filter '*.md'){
 $text=[IO.File]::ReadAllText($file.FullName)
 $text=$text.Replace('**Settings > App data > Settings folder**','**Data > Settings folder**').Replace('**Settings > App data > Previous settings**','**Data > Previous settings**').Replace('**Settings > App data**','**Data**').Replace('**Help > Logs**','**Data > Logs**').Replace('**Install or update**','**Install or update script**')
 $text=$text.Replace('**Pause manager** at the top of the window','**Pause manager** beside Language').Replace('**Pause manager** stays at the top of every page.','**Pause manager** stays beside Language in the navigation pane.')
 $text=$text.Replace('**MIDI** for channel, aftertouch and recordings','**MIDI** for channel and aftertouch').Replace('**Settings** contains app startup, settings import and About.','**Settings** contains app startup. **Data** contains MIDI recordings, logs and settings import. **About** contains app information, privacy and licenses.')
 $text=$text.Replace('**Settings > Start with Windows**','**Start up > Start with Windows**').Replace('**Settings** contains app startup.','**Start up** contains Windows startup preferences.').Replace('**MIDI > MIDI recordings**','**Data > MIDI recordings**').Replace('hold **Maschine** to turn the controller on','hold **Maschine** to leave standby')
 $text=$text.Replace('**MIDI recordings** opens','**Data > MIDI recordings** opens').Replace("On **MIDI**, choose the controller's MIDI channel and aftertouch, or open your MIDI recordings.","On **MIDI**, choose the controller's MIDI channel and aftertouch. Open **Data > MIDI recordings** for your pattern backups.")
 [IO.File]::WriteAllText($file.FullName,$text,[Text.UTF8Encoding]::new($false))
}
$shell=New-Object -ComObject WScript.Shell
$shortcut=$shell.CreateShortcut((Join-Path ([Environment]::GetFolderPath('Desktop')) 'Deluxe Mikro Manager UI Preview.lnk'))
$shortcut.TargetPath=$exe;$shortcut.WorkingDirectory=$output;$shortcut.Description='UI-only preview. Preferences are held in memory.';$shortcut.IconLocation=(Join-Path $output 'Assets\App.ico');$shortcut.Save()
Write-Host ('UI-only build ready in {0:N1}s: {1}' -f ([DateTime]::UtcNow-$started).TotalSeconds,$exe)
if(!$NoLaunch){$launch=@{FilePath=$exe;WorkingDirectory=$output};if($SmokeDir){$launch.ArgumentList='--smoke-dir "'+$SmokeDir+'"'};Start-Process @launch}
