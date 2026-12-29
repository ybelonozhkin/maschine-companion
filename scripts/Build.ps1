param([switch]$Package, [switch]$Msix,[switch]$Installer, [string]$SdkPath)
$ErrorActionPreference = 'Stop'
if($Installer -and $Msix){throw 'Build each distribution channel separately.'}
if($Installer){$Package=$true}
$channel=if($Installer){'github'}else{'development'}
if($Msix -and !$Package){throw 'Use -Package -Msix to create a verified MSIX candidate.'}
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root
python -m unittest discover -s tests -p 'test_ableton_*.py'
if ($LASTEXITCODE -ne 0) { throw 'Live script tests failed.' }
& (Join-Path $PSScriptRoot 'Build-Ableton.ps1') -SdkPath $SdkPath -Channel $channel
if ($Package) {
    & (Join-Path $root 'tests\Test-ScriptInstaller.ps1')
    $packageDirectory = & (Join-Path $PSScriptRoot 'Prepare-Distribution.ps1') -Archive
    & (Join-Path $root 'tests\Test-Distribution.ps1') -PackageDirectory $packageDirectory
    if($Installer){
        & python (Join-Path $root 'scripts/build_installer.py') $packageDirectory
        if($LASTEXITCODE){throw 'Installer creation failed.'}
    }
    if($Msix){& (Join-Path $PSScriptRoot 'Build-Msix.ps1') -PackageDirectory $packageDirectory}
}
