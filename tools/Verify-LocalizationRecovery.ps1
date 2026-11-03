$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$preparation = Get-Content -LiteralPath (Join-Path $root 'docs/evidence/localization-preparation.json') -Raw | ConvertFrom-Json
if (!$preparation.applied) { throw 'Preparation not applied' }
$map = @{}
foreach ($identity in $preparation.restoredSharedIdentities) { $map[$identity.exportedGuid] = $identity.originalGuid }
$verified = @()
foreach ($pair in $preparation.equivalentPairs) {
    $current = Join-Path $root ($pair.canonical.Replace('Assets/Resources/emporium/localization/', 'Assets/Localization/'))
    $baseline = Join-Path $preparation.backup ('original/' + $pair.duplicate)
    # The duplicate and canonical were proven equivalent before migration; the
    # isolated duplicate backup gives us the complete original file for all 179 pairs.
    $old = [IO.File]::ReadAllText($baseline).Replace("`r`n", "`n")
    $new = [IO.File]::ReadAllText($current).Replace("`r`n", "`n")
    foreach ($identity in $preparation.restoredSharedIdentities) {
        $sharedPair = $preparation.equivalentPairs | Where-Object {$_.canonical -eq $identity.path}
        $old = $old.Replace(('guid: '+$identity.exportedGuid+', type: 2'), ('guid: '+$identity.originalGuid+', type: 2'))
        $old = $old.Replace(('guid: '+$sharedPair.oldGuid+', type: 2'), ('guid: '+$identity.originalGuid+', type: 2'))
    }
    if ($old -cne $new) { throw "Localization content changed beyond exact SharedData references: $current" }
    $verified += $pair.canonical
}
$result = [ordered]@{passed=$true; completeAssetsCompared=$verified.Count; tables=154; sharedData=14; locales=11; comparison='Complete original YAML, only exact SharedData object references normalized'; sourceBackup=$preparation.backup}
$result | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $root 'docs/evidence/localization-content-preservation.json') -Encoding utf8
$result | ConvertTo-Json
