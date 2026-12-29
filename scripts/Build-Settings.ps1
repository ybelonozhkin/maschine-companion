$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$dotnet=& (Join-Path $PSScriptRoot 'Resolve-DotNet.ps1')
$target=Join-Path $root ('artifacts\publish\settings-'+[DateTime]::UtcNow.ToString('yyyyMMddTHHmmssfffZ'))
if(Test-Path -LiteralPath $target){throw 'Settings publish directory exists'}
& $dotnet publish (Join-Path $root 'apps\Windows.Settings\DeluxeMikroManager.Settings.csproj') --no-restore -c Release --nologo -o $target -p:DebugSymbols=true -p:DebugType=portable
if($LASTEXITCODE -ne 0){throw 'WinUI settings publish failed'}
$build=Get-Content -LiteralPath (Join-Path $root 'artifacts/build-identity.json') -Raw | ConvertFrom-Json
$symbols=Join-Path $root ('artifacts/symbols/'+$build.buildId+'/settings');New-Item -ItemType Directory -Force -Path $symbols | Out-Null
foreach($file in Get-ChildItem -LiteralPath $target -Recurse -Filter '*.pdb' -File){
 if($file.Name.StartsWith('DeluxeMikroManager.')){Copy-Item -LiteralPath $file.FullName -Destination $symbols;$binary=[IO.Path]::ChangeExtension($file.FullName,'.dll');if(Test-Path -LiteralPath $binary){Copy-Item -LiteralPath $binary -Destination $symbols}}
 Remove-Item -LiteralPath $file.FullName
}
$allowedExtensions=@('.dll','.mui','.winmd','.json','.pri','.exe','.png','.xbf','.ico','.html','.txt')
$files=@()
foreach($file in Get-ChildItem -LiteralPath $target -Recurse -File | Sort-Object FullName){
 $relative=$file.FullName.Substring($target.Length+1).Replace('\','/')
 if($file.Extension.ToLowerInvariant() -notin $allowedExtensions){throw "Unexpected settings runtime file: $relative"}
 if($file.Extension -eq '.exe' -and $file.Name -notin @('DeluxeMikroManager.Settings.exe','createdump.exe','RestartAgent.exe')){throw "Unexpected settings executable: $relative"}
 $files+=@{path=$relative;sha256=(Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash.ToLowerInvariant()}
}
@{format=1;framework='WinUI 3';windowsAppSdk='2.6.5';selfContained=$true;files=$files} | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $target 'SETTINGS-FILES.json') -Encoding UTF8
$build=Get-Content -LiteralPath (Join-Path $root 'artifacts/build-identity.json') -Raw | ConvertFrom-Json
@{directory=$target;buildId=$build.buildId;commit=([string](& git -C $root rev-parse HEAD)).Trim();sourceModified=[bool](& git -C $root status --porcelain)} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $root 'artifacts\settings-publish.json') -Encoding UTF8
Write-Output $target
