param([Parameter(Mandatory=$true)][string]$PackageFullName,[Parameter(Mandatory=$true)][string]$EvidenceDirectory)
$ErrorActionPreference='Stop'
$principal=New-Object Security.Principal.WindowsPrincipal([Security.Principal.WindowsIdentity]::GetCurrent())
if(!$principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)){throw 'WACK requires an administrator console in the active test-user session. Run this explicitly in the test VM.'}
if([Diagnostics.Process]::GetCurrentProcess().SessionId -eq 0){throw 'WACK must run in an active user session, not Session 0.'}
$package=Get-AppxPackage | Where-Object {$_.PackageFullName -eq $PackageFullName}
if(!$package -or $package.Name -notlike '*DeluxeMikroManager*'){throw 'Choose the exact installed Deluxe Mikro Manager test package.'}
$appcert=Join-Path ${env:ProgramFiles(x86)} 'Windows Kits\10\App Certification Kit\appcert.exe'
if(!(Test-Path -LiteralPath $appcert)){throw 'Install the official Windows SDK Windows App Certification Kit in this test VM first.'}
New-Item -ItemType Directory -Path $EvidenceDirectory -Force | Out-Null
$report=Join-Path (Resolve-Path -LiteralPath $EvidenceDirectory).Path 'wack-report.xml'
if(Test-Path -LiteralPath $report){throw 'Choose a fresh evidence directory; do not overwrite a previous certification report.'}
& $appcert reset *> (Join-Path $EvidenceDirectory 'wack-reset.log')
if($LASTEXITCODE -ne 0){throw 'WACK reset failed.'}
& $appcert test -packagefullname $PackageFullName -reportoutputpath $report *> (Join-Path $EvidenceDirectory 'wack-test.log')
$code=$LASTEXITCODE
if(!(Test-Path -LiteralPath $report)){throw "WACK produced no XML report; exit $code. Inspect the log."}
[xml]$xml=Get-Content -LiteralPath $report -Raw
$result=$xml.SelectSingleNode('//*[@OVERALL_RESULT]')
$tests=@($xml.SelectNodes('//TEST') | ForEach-Object {
 [pscustomobject]@{name=$_.NAME;optional=$_.OPTIONAL -eq 'TRUE';result=$_.RESULT.InnerText;messages=@($_.MESSAGES.MESSAGE | ForEach-Object {$_.TEXT})}
})
$required=@($tests | Where-Object {!$_.optional})
[pscustomobject]@{overall=if($result){$result.GetAttribute('OVERALL_RESULT')}else{'MISSING'};processExitCode=$code;requiredCount=$required.Count;requiredAllPassed=$required.Count -gt 0 -and @($required | Where-Object {$_.result -ne 'PASS'}).Count -eq 0;tests=$tests} | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $EvidenceDirectory 'wack-summary.json') -Encoding UTF8
if(!$result -or $result.GetAttribute('OVERALL_RESULT') -ne 'PASS'){throw "WACK did not report PASS; inspect $report"}
if($code -ne 0){throw "WACK reported a process failure ($code); inspect both report and logs."}
Write-Output "PASS Windows App Certification Kit: $report. Store certification and physical acceptance are separate."
