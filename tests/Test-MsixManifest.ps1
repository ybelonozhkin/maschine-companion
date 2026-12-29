param([Parameter(Mandatory=$true)][string]$PackagePath)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip=[IO.Compression.ZipFile]::OpenRead((Resolve-Path -LiteralPath $PackagePath).Path)
function Check([bool]$condition,[string]$message){if(!$condition){throw $message}}
try{
 $reader=New-Object IO.StreamReader($zip.GetEntry('AppxManifest.xml').Open())
 try{[xml]$manifest=$reader.ReadToEnd()}finally{$reader.Dispose()}
 $package=$manifest.Package;$application=$package.Applications.Application
 Check ($package.Identity.ProcessorArchitecture -eq 'x64') 'Unexpected architecture'
 Check ($application.Executable -eq 'bin\MaschineCompanion.exe' -and $application.EntryPoint -eq 'Windows.FullTrustApplication') 'Unexpected desktop entry point'
 Check ($package.Dependencies.TargetDeviceFamily.MinVersion -eq '10.0.26200.0') 'Unsupported Windows minimum'
 $capabilities=@($package.Capabilities.ChildNodes | Where-Object {$_.NodeType -eq 'Element'})
 Check ($capabilities.Count -eq 1 -and $capabilities[0].Name -eq 'runFullTrust') 'Unexpected capabilities'
 $extension=$application.Extensions.Extension
 Check ($extension.Category -eq 'windows.startupTask' -and $extension.StartupTask.Enabled -eq 'false' -and $extension.StartupTask.TaskId -eq 'DeluxeMikroManagerStartup') 'Startup must be opt-in with the production task ID'
 Check ($extension.GetAttribute('Parameters','http://schemas.microsoft.com/appx/manifest/uap/windows10/10') -eq '--background') 'Startup must run quietly'
 $files=@($zip.Entries.FullName)
 foreach($name in @('DeluxeMikroManager.Settings.exe','Microsoft.WinUI.dll','Microsoft.UI.Xaml.dll','resources.pri','App.xbf','coreclr.dll','bin/DeluxeMikroManager.WindowsShell.dll','LICENSES/windows-app-sdk-terms.txt','LICENSES/community-toolkit-MIT.txt')){Check ($files -contains $name) "Missing WinUI runtime or notice: $name"}
 foreach($name in @('bin/MaschineCompanion.exe','bin/MaschineCompanion.exe.config','bin/DeluxeMikroManager.Localization.dll','bin/DeluxeMikroManager.Diagnostics.dll','bin/DeluxeMikroManager.Engine.dll','bin/DeluxeMikroManager.Live.dll','bin/CompanionMidi.dll','bin/Windows.Devices.Midi2.dll','bin/Windows.Devices.Midi2.pri','companion.example.ini','Install-AbletonScript.ps1','PRIVACY.md','THIRD-PARTY-NOTICES.md','GETTING-STARTED.md','docs/user/WINDOWS-INSTALLATION.md','Assets/Logo44.png','Assets/Logo150.png')){Check ($files -contains $name) "Missing packaged file: $name"}
 $noticeManifest=Get-Content -LiteralPath (Join-Path (Split-Path -Parent $PSScriptRoot) 'packaging\NoticeFiles.json') -Raw | ConvertFrom-Json
 foreach($name in $noticeManifest.Windows){Check ($files -contains "LICENSES/$name") "Missing Windows notice: $name"}
 Check (!($files | Where-Object {$_ -match '(^|/)(companion.ini|devices.ini|.*\.pfx|.*\.cer|.*\.keystore)$' -or $_ -match '^(research|logs|tests|apps|docs/development)/'})) 'Package contains mutable settings, keys or development material'
 $scripts=@($files | Where-Object {$_ -like 'integrations/ableton/Deluxe_Mikro_Manager/*.py'})
 Check ($scripts.Count -eq 17) 'The packaged Live script is incomplete'
 Write-Output "PASS MSIX manifest, opt-in background startup and product payload: $PackagePath"
}finally{$zip.Dispose()}
