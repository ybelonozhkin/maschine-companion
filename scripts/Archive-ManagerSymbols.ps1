$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$build=Get-Content -LiteralPath (Join-Path $root 'artifacts/build-identity.json') -Raw | ConvertFrom-Json
$target=Join-Path $root ('artifacts/symbols/'+$build.buildId+'/manager')
New-Item -ItemType Directory -Force -Path $target | Out-Null
foreach($stem in @('MaschineCompanion','DeluxeMikroManager.Engine','DeluxeMikroManager.Live','DeluxeMikroManager.Localization','DeluxeMikroManager.Diagnostics','DeluxeMikroManager.WindowsShell')){
 foreach($extension in @('.exe','.dll','.pdb')){$source=Join-Path $root ('bin/'+$stem+$extension);if(Test-Path -LiteralPath $source){Copy-Item -LiteralPath $source -Destination $target}}
}
Copy-Item -LiteralPath (Join-Path $root 'artifacts/build-identity.json') -Destination (Split-Path -Parent $target)
