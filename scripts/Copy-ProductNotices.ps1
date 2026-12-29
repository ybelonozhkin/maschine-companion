param(
 [Parameter(Mandatory=$true)][ValidateSet('Windows','Android')][string]$Platform,
 [Parameter(Mandatory=$true)][string]$Destination
)
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$targetRoot=[IO.Path]::GetFullPath($Destination)
$licenses=Join-Path $targetRoot 'LICENSES'
$sourceLicenses=[IO.Path]::GetFullPath((Join-Path $root 'LICENSES'))
if($licenses.TrimEnd('\') -eq $sourceLicenses.TrimEnd('\')){throw 'Choose an output directory for product notices.'}
$manifest=Get-Content -LiteralPath (Join-Path $root 'packaging\NoticeFiles.json') -Raw | ConvertFrom-Json
$files=@($manifest.$Platform)
if(!$files.Count){throw 'The platform notice list is empty.'}
$notice=if($Platform -eq 'Windows'){Join-Path $root 'THIRD-PARTY-NOTICES.md'}else{Join-Path $root 'ANDROID-NOTICES.md'}
foreach($file in $files){if([IO.Path]::GetFileName($file) -ne $file -or !(Test-Path -LiteralPath (Join-Path $sourceLicenses $file) -PathType Leaf)){throw "License file missing: $file"}}
New-Item -ItemType Directory -Force $licenses | Out-Null
Copy-Item -LiteralPath $notice -Destination (Join-Path $targetRoot 'THIRD-PARTY-NOTICES.md')
foreach($file in $files){Copy-Item -LiteralPath (Join-Path $sourceLicenses $file) -Destination (Join-Path $licenses $file)}
# Refresh only known license files left by earlier generated packages.
foreach($file in Get-ChildItem -LiteralPath $sourceLicenses -File){if($file.Name -notin $files){$stale=Join-Path $licenses $file.Name;if(Test-Path -LiteralPath $stale -PathType Leaf){Remove-Item -LiteralPath $stale}}}
# The full project MIT text is included in additional-copyright-notices.txt.
$oldLicense=Join-Path $targetRoot 'LICENSE'
if((Test-Path -LiteralPath $oldLicense -PathType Leaf) -and (Get-FileHash -LiteralPath $oldLicense).Hash -eq (Get-FileHash -LiteralPath (Join-Path $root 'LICENSE')).Hash){Remove-Item -LiteralPath $oldLicense}
