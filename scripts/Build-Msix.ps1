param(
 [Parameter(Mandatory=$true)][string]$PackageDirectory,
 [string]$IdentityName='AcceleratorDeluxe.DeluxeMikroManager.Dev',
 [string]$Publisher='CN=Deluxe Mikro Manager Local Test',
 [string]$PublisherDisplayName='Accelerator Deluxe',
 [ValidateRange(0,65535)][int]$TestRevision=0,
 [string]$CertificateThumbprint,
 [switch]$Store
)
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$package=(Resolve-Path -LiteralPath $PackageDirectory).Path
$info=Get-Content -LiteralPath (Join-Path $package 'BUILD-INFO.json') -Raw | ConvertFrom-Json
$packagingCommit=(& git -C $root rev-parse HEAD).Trim()
if($LASTEXITCODE -ne 0){throw 'Cannot identify packaging source.'}
$packagingModified=@(& git -C $root status --porcelain).Count -gt 0
if($Store){
 & python (Join-Path $PSScriptRoot 'store_preflight.py')
 if($LASTEXITCODE -ne 0){throw 'Store readiness checks have unresolved items. See the preflight report.'}
 $storeIdentity=Get-Content -LiteralPath (Join-Path $env:DMM_STORE_DIR 'StoreIdentity.json') -Raw | ConvertFrom-Json
 if($IdentityName -eq 'AcceleratorDeluxe.DeluxeMikroManager.Dev'){$IdentityName=$storeIdentity.name}
 if($Publisher -eq 'CN=Deluxe Mikro Manager Local Test'){$Publisher=$storeIdentity.publisher}
 if($IdentityName -cne $storeIdentity.name -or $Publisher -cne $storeIdentity.publisher -or $PublisherDisplayName -cne $storeIdentity.publisherDisplayName){throw 'Store identity differs from the reserved Partner Center product.'}
 $currentBuild=Get-Content -LiteralPath (Join-Path $root 'artifacts/build-identity.json') -Raw | ConvertFrom-Json
 if($info.buildId -ne $currentBuild.buildId){throw 'Package payload differs from the reviewed current build.'}
 if($info.buildChannel -ne 'store'){throw 'Payload must be built with -Channel store.'}

 if($IdentityName -eq 'AcceleratorDeluxe.DeluxeMikroManager.Dev' -or $Publisher -eq 'CN=Deluxe Mikro Manager Local Test'){throw 'Pass the exact Partner Center IdentityName and Publisher for a Store build.'}
 if($TestRevision -ne 0){throw 'The fourth Store version component must be zero. TestRevision is for local update tests only.'}
 if($info.sourceModified -or $packagingModified -or $packagingCommit -ne $info.commit){throw 'Store candidates require the same clean source checkout as their payload.'}
 if($CertificateThumbprint){throw 'Local test signing is separate from Store packaging.'}
}
if($IdentityName -notmatch '^[A-Za-z0-9.-]{3,50}$'){throw 'Invalid package identity name.'}
$version=([version]$info.version).ToString(3)+'.'+$TestRevision
if(!$info.buildId){throw 'Rebuild with an embedded build identity before packaging.'}
$sdk=Join-Path ${env:ProgramFiles(x86)} 'Windows Kits\10\bin\10.0.26100.0\x64'
$makeAppx=Join-Path $sdk 'makeappx.exe';$signTool=Join-Path $sdk 'signtool.exe'
if(!(Test-Path -LiteralPath $makeAppx)){throw 'Windows SDK 10.0.26100.0 MakeAppx is required.'}
$output=Join-Path $root ('dist\msix-'+[DateTime]::UtcNow.ToString('yyyyMMddTHHmmssfffZ')+'-'+$TestRevision)
if(Test-Path -LiteralPath $output){throw 'MSIX staging directory already exists.'}
$payload=Join-Path $output 'payload';New-Item -ItemType Directory -Path $payload -Force | Out-Null
# Consume the verified distribution inventory; never sweep development bin or docs.
$checksums=Get-Content -LiteralPath (Join-Path $package 'SHA256SUMS.txt')
foreach($line in $checksums){
 if($line -notmatch '^([0-9a-f]{64})  (.+)$'){throw 'Invalid distribution hash manifest.'}
 $digest=$Matches[1];$relative=$Matches[2];$from=[IO.Path]::GetFullPath((Join-Path $package $relative))
 if(!$from.StartsWith($package.TrimEnd('\')+'\',[StringComparison]::OrdinalIgnoreCase)){throw 'Distribution entry escapes its root.'}
 if((Get-FileHash -LiteralPath $from -Algorithm SHA256).Hash -ne $digest){throw "Distribution checksum mismatch: $relative"}
 if($relative -in @('companion.ini','Start-Companion.cmd','BUILD-INFO.json','CONTRIBUTING.md','ROADMAP.md','CHANGELOG.md','README.md') -or $relative.StartsWith('docs/development/') -or $relative.StartsWith('apps/')){continue}
 $target=Join-Path $payload $relative;New-Item -ItemType Directory -Path (Split-Path -Parent $target) -Force | Out-Null;Copy-Item -LiteralPath $from -Destination $target
}
New-Item -ItemType Directory -Path (Join-Path $payload 'Assets') -Force | Out-Null
Get-ChildItem -LiteralPath (Join-Path $root 'packaging\windows\Assets') -File | Copy-Item -Destination (Join-Path $payload 'Assets')
$name=[Security.SecurityElement]::Escape($IdentityName);$publisherXml=[Security.SecurityElement]::Escape($Publisher);$display=[Security.SecurityElement]::Escape($PublisherDisplayName)
$title=if($Store){'Deluxe Mikro Manager'}else{'Deluxe Mikro Manager (local test)'}
$uiLanguages=(Get-Content -LiteralPath (Join-Path $root 'src/Localization/languages.json') -Raw | ConvertFrom-Json).windows
$languageResources=($uiLanguages | ForEach-Object { $tag=if($_ -eq 'en'){'en-US'}else{$_}; '<Resource Language="'+$tag+'" />' }) -join ''

$manifest=@"
<?xml version="1.0" encoding="utf-8"?>
<Package xmlns="http://schemas.microsoft.com/appx/manifest/foundation/windows10"
 xmlns:uap="http://schemas.microsoft.com/appx/manifest/uap/windows10"
 xmlns:uap5="http://schemas.microsoft.com/appx/manifest/uap/windows10/5"
 xmlns:uap10="http://schemas.microsoft.com/appx/manifest/uap/windows10/10"
 xmlns:rescap="http://schemas.microsoft.com/appx/manifest/foundation/windows10/restrictedcapabilities"
 IgnorableNamespaces="uap uap5 uap10 rescap">
 <Identity Name="$name" Publisher="$publisherXml" Version="$version" ProcessorArchitecture="x64" />
 <Properties><DisplayName>$title</DisplayName><PublisherDisplayName>$display</PublisherDisplayName><Logo>Assets\Logo50.png</Logo></Properties>
 <Resources>$languageResources</Resources>
 <Dependencies>
  <TargetDeviceFamily Name="Windows.Desktop" MinVersion="10.0.26200.0" MaxVersionTested="10.0.26200.0" />
  <PackageDependency Name="Microsoft.VCLibs.140.00.UWPDesktop" Publisher="CN=Microsoft Corporation, O=Microsoft Corporation, L=Redmond, S=Washington, C=US" MinVersion="14.0.33321.0" />
 </Dependencies>
 <Applications><Application Id="Companion" Executable="bin\MaschineCompanion.exe" EntryPoint="Windows.FullTrustApplication">
  <uap:VisualElements DisplayName="$title" Description="Play Maschine Mikro MK3 in MIDI instruments and Ableton Live." BackgroundColor="#161C22" Square150x150Logo="Assets\Logo150.png" Square44x44Logo="Assets\Logo44.png" />
  <Extensions><uap5:Extension Category="windows.startupTask" Executable="bin\MaschineCompanion.exe" EntryPoint="Windows.FullTrustApplication" uap10:Parameters="--background">
   <uap5:StartupTask TaskId="DeluxeMikroManagerStartup" Enabled="false" DisplayName="Deluxe Mikro Manager" />
  </uap5:Extension></Extensions>
 </Application></Applications>
 <Capabilities><rescap:Capability Name="runFullTrust" /></Capabilities>
</Package>
"@
[IO.File]::WriteAllText((Join-Path $payload 'AppxManifest.xml'),$manifest,[Text.UTF8Encoding]::new($false))
$msix=Join-Path $output ('DeluxeMikroManager-'+$version+'-x64.msix')
& $makeAppx pack /d $payload /p $msix /h SHA256 /o *> (Join-Path $output 'makeappx.log')
if($LASTEXITCODE -ne 0){throw "MSIX validation failed: $output\makeappx.log"}
if($CertificateThumbprint){
 & $signTool sign /fd SHA256 /sha1 $CertificateThumbprint /s My $msix *> (Join-Path $output 'signing.log')
 if($LASTEXITCODE -ne 0){throw "MSIX signing failed: $output\signing.log"}
}
& (Join-Path $root 'tests\Test-MsixManifest.ps1') -PackagePath $msix | Write-Host
@{package=$msix;sha256=(Get-FileHash -LiteralPath $msix -Algorithm SHA256).Hash.ToLowerInvariant();buildId=$info.buildId;buildChannel=$info.buildChannel;sourceHash=$info.sourceHash;commit=$info.commit;packagingCommit=$packagingCommit;sourceModified=($info.sourceModified -or $packagingModified);identity=$IdentityName;publisher=$Publisher;version=$version;storeIdentity=$Store.IsPresent;localTestRevision=$TestRevision;signed=[bool]$CertificateThumbprint} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $output 'BUILD-INFO.json') -Encoding UTF8
Write-Output $msix
