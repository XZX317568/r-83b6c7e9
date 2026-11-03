param(
    [Parameter(Mandatory=$true)][string]$Dotnet,
    [Parameter(Mandatory=$true)][string]$MigrationConfig,
    [Parameter(Mandatory=$true)][string]$ScratchRoot
)
$ErrorActionPreference='Stop'
$config=Get-Content -LiteralPath $MigrationConfig -Raw|ConvertFrom-Json
$project=Split-Path -Parent $PSScriptRoot
$scratch=[IO.Path]::GetFullPath($ScratchRoot)
if(Test-Path -LiteralPath $scratch) { throw "Choose a new scratch directory: $scratch" }
New-Item -ItemType Directory -Path "$scratch/project/Assets/Plugins" -Force|Out-Null
foreach($extension in @('.dll','.dll.meta')) {
    Copy-Item -LiteralPath (Join-Path $config.Backup "UnityEngine.UI$extension") -Destination "$scratch/project/Assets/Plugins/UnityEngine.UI$extension"
}
$mapping=(Get-Content -LiteralPath $config.Report -Raw|ConvertFrom-Json).Mappings|Where-Object Type -eq 'UnityEngine.UI.Image'|Select-Object -First 1
$asset="$scratch/project/Assets/Test.asset"
$valid="  m_Script: {fileID: $($mapping.OldFileId), guid: $($mapping.OldGuid), type: 3}"
$invalid="  m_Script: {fileID: 123456, guid: $($mapping.OldGuid), type: 3}"
$fixture="%YAML 1.1`n$valid`n  KeepMe: 987`n$invalid`n"
[IO.File]::WriteAllText($asset,$fixture)
$testConfig=@{Project="$scratch/project";Backup="$scratch/backup";Report="$scratch/report.json";Packages=$config.Packages;Dlls=@('Assets/Plugins/UnityEngine.UI.dll')}
$testConfig|ConvertTo-Json -Depth 8|Set-Content "$scratch/config.json" -Encoding utf8
$dll=Join-Path $PSScriptRoot 'ScriptReferenceMigration/bin/Debug/net8.0/ScriptReferenceMigration.dll'
& $Dotnet $dll "$scratch/config.json" --apply
if($LASTEXITCODE -eq 0) {throw 'Unresolved reference unexpectedly passed'}
if([IO.File]::ReadAllText($asset) -ne $fixture -or !(Test-Path "$scratch/project/Assets/Plugins/UnityEngine.UI.dll")) {throw 'Failed migration modified input'}
[IO.File]::WriteAllText($asset,"%YAML 1.1`n$valid`n  KeepMe: 987`n")
& $Dotnet $dll "$scratch/config.json" --apply
if($LASTEXITCODE -ne 0) {throw 'Valid migration failed'}
& $Dotnet $dll "$scratch/config.json" --verify
if($LASTEXITCODE -ne 0) {throw 'Valid migration verification failed'}
$summary=@{result='passed';tests=@('Unknown DLL fileID blocks apply without modifying any input','Valid full type maps to package GUID and fileID','Post-apply comparison preserves non-script content and original backup');scratch=$scratch}
$summary|ConvertTo-Json -Depth 5|Set-Content (Join-Path $project 'docs/evidence/migration-tool-tests.json') -Encoding utf8
Write-Output 'Migration safety tests passed.'
