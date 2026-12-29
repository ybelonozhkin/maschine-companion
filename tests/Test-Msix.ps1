param(
 [Parameter(Mandatory=$true)][string]$PackagePath,
 [Parameter(Mandatory=$true)][string]$UpdatePackagePath,
 [Parameter(Mandatory=$true)][string]$CertificatePath,
 [Parameter(Mandatory=$true)][string]$DependencyPath,
 [Parameter(Mandatory=$true)][string]$EvidenceDirectory
)
# Destructive only to this dedicated local-test package. Run in a disposable VM.
$ErrorActionPreference='Stop'
$identity='AcceleratorDeluxe.DeluxeMikroManager.Dev'
if(Get-AppxPackage -Name $identity){throw 'The local-test identity is already installed. Use a clean VM.'}
if(Get-Process MaschineCompanion -ErrorAction SilentlyContinue){throw 'Exit Companion before this test.'}
if(Get-Service -Name NIHostIntegrationAgent,NIHardwareService -ErrorAction SilentlyContinue){throw 'This test requires a VM with no NI services installed.'}
if(Get-PnpDevice -PresentOnly | Where-Object {$_.InstanceId -match 'VID_17CC&PID_1700'}){throw 'Disconnect Mikro from this VM.'}
New-Item -ItemType Directory -Path $EvidenceDirectory -Force | Out-Null
Add-Type -AssemblyName System.IO.Compression.FileSystem
foreach($path in @($PackagePath,$UpdatePackagePath)){
 $zip=[IO.Compression.ZipFile]::OpenRead((Resolve-Path -LiteralPath $path).Path)
 try{$reader=New-Object IO.StreamReader($zip.GetEntry('AppxManifest.xml').Open());try{[xml]$manifest=$reader.ReadToEnd()}finally{$reader.Dispose()}}finally{$zip.Dispose()}
 if($manifest.Package.Identity.Name -ne $identity -or $manifest.Package.Identity.Publisher -ne 'CN=Deluxe Mikro Manager Local Test'){throw 'Only the dedicated local-test identity/publisher is permitted.'}
}
$certificate=New-Object Security.Cryptography.X509Certificates.X509Certificate2((Resolve-Path -LiteralPath $CertificatePath).Path)
$thumbprint=$certificate.Thumbprint
foreach($path in @($PackagePath,$UpdatePackagePath)){if((Get-AuthenticodeSignature -LiteralPath $path).SignerCertificate.Thumbprint -ne $thumbprint){throw 'Unexpected package signer.'}}
$dependencySignature=Get-AuthenticodeSignature -LiteralPath $DependencyPath
if($dependencySignature.Status -ne 'Valid' -or $dependencySignature.SignerCertificate.Subject -ne 'CN=Microsoft Corporation, O=Microsoft Corporation, L=Redmond, S=Washington, C=US'){throw 'The runtime dependency must have a valid Microsoft signature.'}
$trust="Cert:\CurrentUser\TrustedPeople\$thumbprint";$alreadyTrusted=Test-Path -LiteralPath $trust
$registry='HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
function StartupValue {$key=Get-Item -LiteralPath $registry -ErrorAction SilentlyContinue;if($key){return $key.GetValue('MaschineCompanion',$null)}}
$startupBefore=StartupValue
$records=New-Object Collections.Generic.List[object]
function Check([bool]$condition,[string]$message){if(!$condition){throw $message}}
function Invoke-App([string]$exe,[string]$argument){
 $process=New-Object Diagnostics.Process;$process.StartInfo=New-Object Diagnostics.ProcessStartInfo($exe,$argument)
 $process.StartInfo.UseShellExecute=$false;$process.StartInfo.CreateNoWindow=$true;$process.StartInfo.RedirectStandardOutput=$true;$process.StartInfo.RedirectStandardError=$true
 $process.StartInfo.WorkingDirectory=$env:SystemRoot
 try{
  [void]$process.Start();$output=$process.StandardOutput.ReadToEndAsync();$errors=$process.StandardError.ReadToEndAsync()
  if(!$process.WaitForExit(30000)){$process.Kill();throw "Timed out: $argument"}
  $text=$output.Result;$errorText=$errors.Result;$code=$process.ExitCode
  $records.Add([pscustomobject]@{argument=$argument;exitCode=$code;stdout=$text;stderr=$errorText})
  Check ($code -eq 0) "$argument failed: $code $errorText"
  return $text
 }finally{$process.Dispose()}
}
function Diagnostics([string]$exe){$result=@{};foreach($line in (Invoke-App $exe '--package-diagnostics') -split "`n"){$parts=$line.Trim() -split '=',2;if($parts.Length -eq 2){$result[$parts[0]]=$parts[1]}};return $result}
function Hash([string]$path){return (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash}
function Tree([string]$path){return ((Get-ChildItem -LiteralPath $path -Recurse -File -Force | Sort-Object FullName | ForEach-Object {$_.FullName.Substring($path.Length)+':'+(Hash $_.FullName)}) -join "`n")}
$report=@{os=[Environment]::OSVersion.Version.ToString();niInstalled=$false;hardwareUsed=$false;success=$false}
try{
 if(!$alreadyTrusted){Import-Certificate -FilePath $CertificatePath -CertStoreLocation 'Cert:\CurrentUser\TrustedPeople' | Out-Null}
 Add-AppxPackage -Path $PackagePath -DependencyPath $DependencyPath
 $package=Get-AppxPackage -Name $identity;$exe=Join-Path $package.InstallLocation 'bin\MaschineCompanion.exe'
 $initial=Diagnostics $exe;$report.initial=$initial;$report.initialVersion=$package.Version.ToString();$report.family=$package.PackageFamilyName
 Check ($initial.Packaged -eq 'True' -and $initial.Data -ne $initial.Assets) 'Package identity/writable data separation missing'
 Check ($initial.Startup -eq '0') 'Startup must initially be disabled'
 $config=Join-Path $initial.Data 'companion.ini';Check (Test-Path -LiteralPath $config) 'First run did not create default settings'
 $assetsBefore=Tree $package.InstallLocation
 Invoke-App $exe '--self-test' | Out-Null
 Invoke-App $exe '--ni-self-test' | Out-Null
 Invoke-App $exe '--smoke' | Out-Null
 $probe=Invoke-App $exe '--midi-probe';$nativeCrt=@($probe -split "`n" | Where-Object {$_ -like 'CRT=*' -and $_ -notlike '*_CLR0400.dll*'})
 Check ($nativeCrt.Count -gt 0 -and !($nativeCrt | Where-Object {$_ -notlike '*WindowsApps\Microsoft.VCLibs.140.00.UWPDesktop*'})) 'Packaged MIDI did not use its declared VC runtime framework; a global VC install may be masking a dependency'
 $report.runtimeFrameworkUsed=$true
 Check ((Tree $package.InstallLocation) -eq $assetsBefore) 'The app modified installed package files'
 # Use actual per-user files and the production profile store, outside install assets.
 [void][Reflection.Assembly]::LoadFrom((Join-Path $package.InstallLocation 'bin\DeluxeMikroManager.Engine.dll'))
 $values=New-Object 'Collections.Generic.Dictionary[string,string]';$values.Add('DisplayDim','true');$values.Add('FixedVelocity','83');$values.Add('BasicTempo','137');[LocalIni]::Update($config,$values)
 $settings=New-Object BasicDeviceSettings;$settings.Channel=6;$settings.PadBase=52
 $store=New-Object BasicDeviceStore -ArgumentList $initial.Data;$store.Save('TEST0123',$settings)
 $configHash=Hash $config;$devicesHash=Hash (Join-Path $initial.Data 'devices.ini')
 $documents=[Environment]::GetFolderPath('MyDocuments');$midiFolder=Join-Path $documents 'Deluxe Mikro Manager\MIDI Autosave';New-Item -ItemType Directory -Path $midiFolder -Force | Out-Null
 $midi=Join-Path $midiFolder ('msix-test-'+[guid]::NewGuid().ToString('N')+'.mid')
 [IO.File]::WriteAllBytes($midi,[byte[]]@(77,84,104,100,0,0,0,6,0,0,0,1,0,96,77,84,114,107,0,0,0,4,0,255,47,0));$midiHash=Hash $midi
 # Install the real script from the installed read-only package into a fixture library.
 $library=Join-Path $EvidenceDirectory 'User Library';New-Item -ItemType Directory -Path $library | Out-Null
 & (Join-Path $initial.Assets 'Install-AbletonScript.ps1') -UserLibrary $library | Out-File (Join-Path $EvidenceDirectory 'live-install.log')
 $installedScript=Join-Path $library 'Remote Scripts\Deluxe_Mikro_Manager';$scriptHash=Tree $installedScript
 Invoke-App $exe '--startup-enable' | Out-Null;Check ((Diagnostics $exe).Startup -eq '2') 'Startup request was not enabled'
 Add-AppxPackage -Path $UpdatePackagePath -DependencyPath $DependencyPath
 $updated=Get-AppxPackage -Name $identity;$updatedExe=Join-Path $updated.InstallLocation 'bin\MaschineCompanion.exe'
 $after=Diagnostics $updatedExe;$report.updated=$after;$report.updatedVersion=$updated.Version.ToString()
 Check ($updated.Version -gt $package.Version -and $updated.PackageFamilyName -eq $package.PackageFamilyName) 'Update did not replace the same package family'
 Check ($after.Data -eq $initial.Data -and $after.Startup -eq '2') 'Update lost data location or startup choice'
 Check ((Hash $config) -eq $configHash -and (Hash (Join-Path $after.Data 'devices.ini')) -eq $devicesHash) 'Update changed user settings'
 Invoke-App $updatedExe '--smoke' | Out-Null;Invoke-App $updatedExe '--midi-probe' | Out-Null
 $downgradeRejected=$false
 try{Add-AppxPackage -Path $PackagePath -DependencyPath $DependencyPath}catch{if($_.Exception.Message -match '80073D06'){$downgradeRejected=$true}else{throw}}
 Check $downgradeRejected 'Unexpected downgrade behavior'
 Invoke-App $updatedExe '--startup-disable' | Out-Null;Check ((Diagnostics $updatedExe).Startup -eq '0') 'Startup did not disable'
 Remove-AppxPackage -Package $updated.PackageFullName
 Check (!(Get-AppxPackage -Name $identity)) 'Uninstall left the app registered'
 Check ((Hash $midi) -eq $midiHash -and (Tree $installedScript) -eq $scriptHash) 'Uninstall changed exported MIDI or the external Live script'
 Check ((StartupValue) -eq $startupBefore) 'Packaged app changed the portable HKCU Run entry'
 $report.dataRemovedAfterUninstall=!(Test-Path -LiteralPath $after.Data)
 $report.midiRetained=$true;$report.externalLiveScriptRetained=$true;$report.updatePreservedSettings=$true;$report.downgradeRejected=$true;$report.portableStartupUnchanged=$true;$report.success=$true
}finally{
 $report.runs=@($records.ToArray());$report | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $EvidenceDirectory 'RESULTS.json') -Encoding UTF8
 Get-AppxPackage -Name $identity | Remove-AppxPackage
 if(!$alreadyTrusted -and (Test-Path -LiteralPath $trust)){Remove-Item -LiteralPath $trust}
}
Write-Output "PASS MSIX install, real startup/MIDI, writable settings, update, downgrade rejection and uninstall. Evidence: $EvidenceDirectory"
