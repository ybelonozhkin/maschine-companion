param([string]$AndroidSdkDirectory, [string]$JavaSdkDirectory, [string]$InstallSerial)
$ErrorActionPreference = 'Stop'
$options = @()
if ($AndroidSdkDirectory) { $options += @('--android-sdk', $AndroidSdkDirectory) }
if ($JavaSdkDirectory) { $options += @('--java-sdk', $JavaSdkDirectory) }
if ($InstallSerial) { $options += @('--install-serial', $InstallSerial) }
& python (Join-Path $PSScriptRoot 'build_android.py') @options
if ($LASTEXITCODE -ne 0) { throw 'Android build failed.' }
