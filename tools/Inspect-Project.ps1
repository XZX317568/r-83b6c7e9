param(
    [string]$Project = (Split-Path -Parent $PSScriptRoot),
    [Parameter(Mandatory=$true)][string]$MigrationConfig
)
$ErrorActionPreference = 'Stop'
$Project = [IO.Path]::GetFullPath($Project)
$config = Get-Content -LiteralPath $MigrationConfig -Raw | ConvertFrom-Json
$guidPaths = @{}
foreach ($root in @((Join-Path $Project 'Assets')) + @($config.Packages.Path)) {
    Get-ChildItem -LiteralPath $root -Filter '*.meta' -Recurse -File | ForEach-Object {
        $match = [regex]::Match([IO.File]::ReadAllText($_.FullName), '(?m)^guid: ([a-f0-9]{32})')
        if ($match.Success) { $guidPaths[$match.Groups[1].Value] = $_.FullName }
    }
}
$missing = [Collections.Generic.List[object]]::new()
$tables = [Collections.Generic.List[object]]::new()
$shared = [Collections.Generic.List[object]]::new()
$scriptPattern = 'm_Script:\s*\{fileID:\s*(-?\d+),\s*guid:\s*([a-f0-9]{32}),\s*type:\s*3\}'
Get-ChildItem -LiteralPath (Join-Path $Project 'Assets') -Recurse -File | Where-Object Extension -In '.asset','.unity','.prefab','.controller','.anim' | ForEach-Object {
    $path = $_.FullName
    $relative = [IO.Path]::GetRelativePath($Project, $path).Replace('\','/')
    $text = [IO.File]::ReadAllText($path)
    foreach ($match in [regex]::Matches($text, $scriptPattern)) {
        if (!$guidPaths.ContainsKey($match.Groups[2].Value)) {
            $missing.Add(@{asset=$relative; guid=$match.Groups[2].Value; fileId=$match.Groups[1].Value})
        }
    }
    if ($relative.ToLowerInvariant().Contains('/localization/') -and $text.Contains('m_TableData:')) {
        $locale = [regex]::Match($text, '(?m)^    m_Code: (.+)$').Groups[1].Value.Trim()
        $sharedGuid = [regex]::Match($text, 'm_SharedData: \{fileID: 11400000, guid: ([a-f0-9]{32})').Groups[1].Value
        $ids = @([regex]::Matches($text, '(?m)^  - m_Id: (\d+)') | ForEach-Object { $_.Groups[1].Value })
        $tables.Add(@{asset=$relative; locale=$locale; sharedGuid=$sharedGuid; entryCount=$ids.Count; duplicateEntryIds=@($ids | Group-Object | Where-Object Count -gt 1 | ForEach-Object Name)})
    }
    if ($relative.ToLowerInvariant().Contains('/localization/') -and [regex]::IsMatch($text, '(?m)^  m_TableCollectionName:')) {
        $name = [regex]::Match($text, '(?m)^  m_TableCollectionName: (.+)$').Groups[1].Value.Trim()
        $shared.Add(@{asset=$relative; collection=$name; entryCount=[regex]::Matches($text, '(?m)^  - m_Id: ').Count})
    }
}
$chineseDialogue = @($tables | Where-Object { $_.asset -match '/Dialogue_zh(?:_0)?\.asset$' })
$collectionNames = @($shared | ForEach-Object {$_.collection} | Sort-Object -Unique)
$report = @{
    scope = 'Static inventory only. Unity import, compilation, runtime loading and rendering are not established.'
    missingScriptGuidReferences = @($missing.ToArray())
    stringTables = @($tables.ToArray() | Sort-Object {$_.asset})
    sharedTables = @($shared.ToArray() | Sort-Object {$_.asset})
    collectionNames = $collectionNames
    chineseDialogue = $chineseDialogue
    placeholderShaders = @(Get-ChildItem -LiteralPath (Join-Path $Project 'Assets') -Filter '*.shader' -Recurse -File | Where-Object { [IO.File]::ReadAllText($_.FullName).Contains('DummyShaderTextExporter') } | ForEach-Object { [IO.Path]::GetRelativePath($Project,$_.FullName).Replace('\','/') })
}
$out = Join-Path $Project 'docs/evidence/project-inventory.json'
$report | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $out -Encoding utf8
Write-Output "Collections=$($collectionNames.Count); string table assets=$($tables.Count); missing script GUID refs=$($missing.Count); remaining placeholder shaders=$($report.placeholderShaders.Count)"
if ($collectionNames.Count -ne 14 -or $tables.Count -ne 154 -or $chineseDialogue.Count -ne 1 -or @($chineseDialogue | Where-Object {$_.entryCount -ne 2544}).Count -ne 0) {
    throw "Rev16 localization baseline differs from 14 collections / 154 tables / Chinese Dialogue 2544 entries. See $out"
}
Write-Output "Localization baseline counts passed. Unresolved GUIDs remain P1 blockers; see $out"
