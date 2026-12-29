param(
 [Parameter(Mandatory=$true)][string]$PackageZip,
 [Parameter(Mandatory=$true)][string]$ExpectedSha256,
 [Parameter(Mandatory=$true)][string]$TestsExecutable,
 [Parameter(Mandatory=$true)][string]$TestsConfig,
 [Parameter(Mandatory=$true)][string]$InputFixture,
 [Parameter(Mandatory=$true)][string]$EvidenceDirectory
)
$ErrorActionPreference='Stop'
if(Get-Process MaschineCompanion -ErrorAction SilentlyContinue){throw 'Exit Companion first.'}
if(Get-Service NIHostIntegrationAgent,NIHardwareService -ErrorAction SilentlyContinue){throw 'Use a clean VM without NI services.'}
if(Get-PnpDevice -PresentOnly | Where-Object {$_.InstanceId -match 'VID_17CC&PID_1700'}){throw 'This test requires no physical Mikro in the VM.'}
if((Get-FileHash -LiteralPath $PackageZip -Algorithm SHA256).Hash -ne $ExpectedSha256){throw 'Transferred package hash differs.'}
if(Test-Path -LiteralPath $EvidenceDirectory){throw 'Use a fresh evidence directory.'}
New-Item -ItemType Directory -Path $EvidenceDirectory | Out-Null
Expand-Archive -LiteralPath $PackageZip -DestinationPath (Join-Path $EvidenceDirectory 'extracted')
$packages=@(Get-ChildItem -LiteralPath (Join-Path $EvidenceDirectory 'extracted') -Directory)
if($packages.Count -ne 1){throw 'Expected one extracted app folder.'}
$package=$packages[0].FullName;$exe=Join-Path $package 'bin\MaschineCompanion.exe'
$inventory=Get-Content -LiteralPath (Join-Path $package 'SHA256SUMS.txt')
function Verify-Inventory {
 foreach($line in $inventory){
  if($line -notmatch '^([a-f0-9]{64})  (.+)$'){throw 'Invalid package inventory.'}
  $expected=$Matches[1];$path=[IO.Path]::GetFullPath((Join-Path $package $Matches[2]))
  if(!$path.StartsWith($package+'\',[StringComparison]::OrdinalIgnoreCase)){throw 'Inventory escapes its package root.'}
  if((Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash -ne $expected){throw "Package hash mismatch: $path"}
 }
}
Verify-Inventory
$records=New-Object Collections.Generic.List[object]
$principal=New-Object Security.Principal.WindowsPrincipal([Security.Principal.WindowsIdentity]::GetCurrent())
$report=@{success=$false;niServicesInstalled=$false;physicalController=$false;os=[Environment]::OSVersion.Version.ToString();elevated=$principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator);packageHash=$ExpectedSha256;build=(Get-Content -LiteralPath (Join-Path $package 'BUILD-INFO.json') -Raw | ConvertFrom-Json)}
function Run([string]$program,[string]$arguments,[string]$label,[int]$timeout=60000){
 $process=New-Object Diagnostics.Process;$process.StartInfo=New-Object Diagnostics.ProcessStartInfo($program,$arguments)
 $process.StartInfo.WorkingDirectory=$package;$process.StartInfo.UseShellExecute=$false;$process.StartInfo.CreateNoWindow=$true;$process.StartInfo.RedirectStandardOutput=$true;$process.StartInfo.RedirectStandardError=$true
 try{
  [void]$process.Start();$output=$process.StandardOutput.ReadToEndAsync();$errors=$process.StandardError.ReadToEndAsync()
  if(!$process.WaitForExit($timeout)){$process.Kill();throw "Timeout: $label"}
  $text=$output.Result;$errorText=$errors.Result;$code=$process.ExitCode
  [IO.File]::WriteAllText((Join-Path $EvidenceDirectory ($label+'.log')),$text+"`n"+$errorText)
  $records.Add([pscustomobject]@{test=$label;exitCode=$code})
  if($code -ne 0){throw "$label failed: $code. Inspect its log."}
 }finally{$process.Dispose()}
}
try{
 Run $exe '--self-test' 'self-test';Run $exe '--ni-self-test' 'ni-transport-mock';Run $exe '--smoke' 'first-startup';Run $exe '--midi-probe' 'real-midi-port'
 Copy-Item -LiteralPath $TestsExecutable -Destination (Join-Path $package 'bin\DeluxeMikroManager.Windows.Tests.exe')
 Copy-Item -LiteralPath $TestsConfig -Destination (Join-Path $package 'bin\DeluxeMikroManager.Windows.Tests.exe.config')
 New-Item -ItemType Directory -Path (Join-Path $package 'tests\fixtures') -Force | Out-Null
 Copy-Item -LiteralPath $InputFixture -Destination (Join-Path $package 'tests\fixtures\mikro-native-20261017.txt')
 $testExe=Join-Path $package 'bin\DeluxeMikroManager.Windows.Tests.exe'
 Run $testExe '' 'windows-regressions' 120000
 Run $testExe '--midi' 'real-midi-loopback' 180000
 Run $testExe ('--ui-snapshot "'+(Join-Path $EvidenceDirectory 'main-window.png')+'"') 'main-window' 30000
 Verify-Inventory
 $report.productInventoryUnchanged=$true;$report.success=$true
}finally{
 $report.tests=@($records.ToArray());$report | ConvertTo-Json -Depth 7 | Set-Content -LiteralPath (Join-Path $EvidenceDirectory 'RESULTS.json') -Encoding UTF8
}
Write-Output "PASS clean Windows portable runtime, MIDI loopback, regressions and main window. This is separate from installed MSIX acceptance: $EvidenceDirectory"
