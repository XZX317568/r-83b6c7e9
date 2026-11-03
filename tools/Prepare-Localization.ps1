param([switch]$Apply)
$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$source = Join-Path $root 'Assets/Resources/emporium/localization'
$backup = [IO.Path]::GetFullPath((Join-Path $root '../work/localization-backup-p2'))
$utf8 = [Text.UTF8Encoding]::new($false)
function ReadText($path) { [IO.File]::ReadAllText($path).Replace("`r`n", "`n") }
function GuidOf($path) {
    $match = [regex]::Match((ReadText ($path + '.meta')), '(?m)^guid: ([a-f0-9]{32})$')
    if (!$match.Success) { throw "Invalid meta: $path" }; $match.Groups[1].Value
}
function Relative($path) { [IO.Path]::GetRelativePath($root, $path).Replace('\','/') }
$pairs = @(Get-ChildItem -LiteralPath $source -Recurse -Filter '*_0.asset' | ForEach-Object {
    $canonical = $_.FullName -replace '_0\.asset$', '.asset'
    if (!(Test-Path -LiteralPath $canonical)) { throw "Missing counterpart: $canonical" }
    [pscustomobject]@{ duplicate=$_.FullName; canonical=$canonical; oldGuid=(GuidOf $_.FullName); newGuid=(GuidOf $canonical) }
})
$map = @{}; foreach ($pair in $pairs) { $map[$pair.oldGuid] = $pair.newGuid }
$referencePattern = '(\{fileID:\s*11400000,\s*guid:\s*)([a-f0-9]{32})(,\s*type:\s*2\})'
function NormalizeReferences([string]$text) {
    [regex]::Replace($text, $referencePattern, [Text.RegularExpressions.MatchEvaluator]{param($m)
        $guid = $m.Groups[2].Value
        if ($map.ContainsKey($guid)) { return $m.Groups[1].Value + $map[$guid] + $m.Groups[3].Value }
        $m.Value
    })
}
# Full preflight before changing anything: metadata, text, Smart Strings and all entry IDs.
foreach ($pair in $pairs) {
    if ((NormalizeReferences (ReadText $pair.duplicate)) -cne (NormalizeReferences (ReadText $pair.canonical))) {
        throw "Non-equivalent duplicate; preserve both and investigate: $($pair.duplicate)"
    }
}
# AssetRipper assigned new asset GUIDs, while LocalizedString still stores the
# original SharedData GUID. Restore that existing identity (not a generated GUID).
$sharedIdentities = @(Get-ChildItem -LiteralPath $source -Recurse -Filter '*.asset' | Where-Object { $_.Name -notlike '*_0.asset' } | ForEach-Object {
    $m = [regex]::Match((ReadText $_.FullName), '(?m)^  m_TableCollectionNameGuidString: ([a-f0-9]{32})$')
    if ($m.Success) { [pscustomobject]@{path=$_.FullName; oldGuid=(GuidOf $_.FullName); originalGuid=$m.Groups[1].Value} }
})
if ($sharedIdentities.Count -ne 14) { throw 'Expected 14 shared identities' }
foreach ($shared in $sharedIdentities) {
    $collision = @(Get-ChildItem -LiteralPath (Join-Path $root 'Assets') -Recurse -Filter '*.meta' | Select-String -Pattern ('^guid: '+$shared.originalGuid+'$'))
    if ($collision.Count -gt 0) { throw "Original SharedData GUID already used: $($shared.originalGuid)" }
    foreach ($key in @($map.Keys)) { if ($map[$key] -eq $shared.oldGuid) { $map[$key] = $shared.originalGuid } }
    $map[$shared.oldGuid] = $shared.originalGuid
}
$stubs = @(Get-ChildItem -LiteralPath $source -Recurse -Filter '*.asset' | Where-Object {
    (ReadText $_.FullName).Contains('guid: 6315fadc4f9a36e58f91b9b759837147')
})
if ($stubs.Count -ne 14) { throw "Expected 14 empty exported collections, found $($stubs.Count)" }
$quarantine = @($pairs.duplicate) + @($stubs.FullName) + @(Join-Path $root 'Assets/Resources/GridlySettings.asset')
$stubGuids = @{}; foreach ($path in @($stubs.FullName) + @(Join-Path $root 'Assets/Resources/GridlySettings.asset')) {
    # These exported editor assets contain no serialized data beyond their header.
    if ((ReadText $path) -notmatch '(?s)m_EditorClassIdentifier:\s*$') { throw "Nonempty editor asset: $path" }
    $stubGuids[(GuidOf $path)] = $path
}
$changes = @()
$referenceCount = 0
$textFiles = @(Get-ChildItem -LiteralPath (Join-Path $root 'Assets') -Recurse -File | Where-Object {
    $_.Extension -in '.asset','.unity','.prefab','.mat','.controller','.anim','.overrideController','.playable','.cs','.json'
})
foreach ($file in $textFiles) {
    $text = ReadText $file.FullName
    foreach ($guid in $stubGuids.Keys) {
        if ($text.Contains($guid)) { throw "Editor stub is referenced by $($file.FullName): $($stubGuids[$guid])" }
    }
    $updated = NormalizeReferences $text
    if ($updated -cne $text) {
        $referenceCount += @([regex]::Matches($text, $referencePattern) | Where-Object { $map.ContainsKey($_.Groups[2].Value) }).Count
        $changes += [pscustomobject]@{ path=$file.FullName; text=$updated }
    }
}
$legacy = Join-Path $root 'Assets/StreamingAssets/aa'
$report = [ordered]@{
    applied=[bool]$Apply; equivalentPairs=@($pairs | ForEach-Object { @{duplicate=(Relative $_.duplicate); canonical=(Relative $_.canonical); oldGuid=$_.oldGuid; newGuid=$_.newGuid} })
    rewrittenReferences=$referenceCount; rewrittenFiles=@($changes | ForEach-Object {Relative $_.path})
    unreferencedEmptyEditorAssets=@($stubGuids.Values | ForEach-Object {Relative $_})
    restoredSharedIdentities=@($sharedIdentities | ForEach-Object { @{path=(Relative $_.path); exportedGuid=$_.oldGuid; originalGuid=$_.originalGuid} })
    legacyContent=(Relative $legacy); backup=$backup
}
if ($Apply) {
    if (Test-Path -LiteralPath $backup) { throw "Backup already exists; inspect checkpoint instead of reapplying: $backup" }
    # All originals are copied before any rewrite/move. Refuse to overwrite recovery data.
    foreach ($path in @($quarantine + $changes.path + $sharedIdentities.path | Sort-Object -Unique)) {
        $destination = Join-Path $backup ('original/' + (Relative $path))
        [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($destination)) | Out-Null
        Copy-Item -LiteralPath $path -Destination $destination
        if (Test-Path -LiteralPath ($path+'.meta')) { Copy-Item -LiteralPath ($path+'.meta') -Destination ($destination+'.meta') }
    }
    foreach ($change in $changes) { [IO.File]::WriteAllText($change.path, $change.text, $utf8) }
    foreach ($shared in $sharedIdentities) {
        $meta = $shared.path + '.meta'
        [IO.File]::WriteAllText($meta, ((ReadText $meta) -replace ('(?m)^guid: '+$shared.oldGuid+'$'), ('guid: '+$shared.originalGuid)), $utf8)
    }
    foreach ($path in $quarantine) {
        $absolute = [IO.Path]::GetFullPath($path)
        if (!$absolute.StartsWith($root + [IO.Path]::DirectorySeparatorChar)) { throw "Move outside project refused: $absolute" }
        $destination = Join-Path $backup ('isolated/' + (Relative $path))
        [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($destination)) | Out-Null
        Move-Item -LiteralPath $absolute -Destination $destination
        Move-Item -LiteralPath ($absolute+'.meta') -Destination ($destination+'.meta')
    }
    if (Test-Path -LiteralPath $legacy) {
        $absolute = (Resolve-Path -LiteralPath $legacy).Path
        if ($absolute -ne (Join-Path $root 'Assets/StreamingAssets/aa')) { throw 'Unexpected legacy content location' }
        Move-Item -LiteralPath $absolute -Destination (Join-Path $backup 'legacy-aa')
        if (Test-Path -LiteralPath ($absolute+'.meta')) { Move-Item -LiteralPath ($absolute+'.meta') -Destination (Join-Path $backup 'legacy-aa.meta') }
    }
}
$report | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $root 'docs/evidence/localization-preparation.json') -Encoding utf8
"Equivalent duplicate pairs: $($pairs.Count); exact references: $referenceCount; empty unreferenced editor assets: $($stubGuids.Count); applied: $Apply"
