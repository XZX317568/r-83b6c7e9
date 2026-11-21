param(
    [string]$Project = (Split-Path -Parent $PSScriptRoot),
    [string]$PlayerDirectory = 'build/windows-smoke',
    [Parameter(Mandatory=$true)][string]$EvidenceDirectory,
    [int]$TimeoutSeconds = 180,
    [switch]$ResumeLoad,
    [switch]$BusinessDay,
    [switch]$BargainLayout,
    [switch]$TouchInput,
    [switch]$TouchBusinessDay,
    [switch]$TouchPanels,
    [switch]$TouchText,
    [switch]$TouchGrid,
    [switch]$ControlHints,
    [switch]$TouchChoices,
    [switch]$Workshop,
    [switch]$WorkshopRestartOnly,
    [switch]$PhoneLayout
)
$ErrorActionPreference = 'Stop'
if ($WorkshopRestartOnly -and !$Workshop) { throw 'WorkshopRestartOnly requires Workshop.' }
$Project = (Resolve-Path -LiteralPath $Project).Path
$exe = Join-Path $Project "$PlayerDirectory/ProbablyStolenSmoke.exe"
$info = Join-Path $Project "$PlayerDirectory/ProbablyStolenSmoke_Data/app.info"
if (!(Test-Path -LiteralPath $exe) -or
    ((Get-Content -LiteralPath $info) -join '/') -ne 'ProbablyStolenPortTests/ProbablyStolen-WindowsSmoke') {
    throw 'A verified isolated Windows smoke player is required.'
}
if (Test-Path -LiteralPath $EvidenceDirectory) { throw 'Select a fresh evidence directory; previous evidence will not be overwritten.' }
$evidence = (New-Item -ItemType Directory -Path $EvidenceDirectory).FullName
$runtime = Join-Path $env:USERPROFILE 'AppData/LocalLow/ProbablyStolenPortTests/ProbablyStolen-WindowsSmoke/PortSmoke'
$stages = @(
    @{ name='new-save'; args=@('-port-smoke-new-game','-port-smoke-save'); expected='saved-awaiting-fresh-process' },
    @{ name='load-latest'; args=@('-port-smoke-load'); expected='latest-restart-verified' },
    @{ name='load-history'; args=@('-port-smoke-load-history'); expected='history-restart-verified' }
)
$results = @()
if ($TouchInput) {
    if ($BusinessDay -or $BargainLayout -or $ResumeLoad) { throw 'TouchInput is a separate new-game input fixture.' }
    $stages = @(@{ name='touch-input'; args=@('-port-smoke-new-game','-port-smoke-touch','-port-touch-preview'); expected='touch-production-verified' })
}
if ($BusinessDay) {
    $TimeoutSeconds = [Math]::Max($TimeoutSeconds, 360)
    $stages = @(
        @{ name='business-day'; args=@('-port-smoke-new-game','-port-smoke-day'); expected='business-day-saved' },
        @{ name='day-restart'; args=@('-port-smoke-load','-port-smoke-day'); expected='business-day-restart-verified' }
    )
}
if ($TouchBusinessDay) {
    if ($TouchInput -or $BusinessDay -or $BargainLayout) { throw 'TouchBusinessDay is a separate production input run.' }
    $TimeoutSeconds = [Math]::Max($TimeoutSeconds, 480)
    $stages = @(
        @{ name='touch-day'; args=@('-port-smoke-new-game','-port-smoke-touch-day','-port-touch-preview'); expected='touch-day-saved' },
        @{ name='touch-day-restart'; args=@('-port-smoke-load','-port-smoke-touch-day','-port-touch-preview'); expected='touch-day-restart-verified' }
    )
}
if ($ResumeLoad) {
    $expectedFiles = if ($TouchBusinessDay) { @('touch-day-expected.json') } elseif ($BusinessDay) { @('business-day-expected.json') } else { @('save-latest-expected.json','save-history-expected.json') }
    foreach ($name in $expectedFiles) {
        $path = Join-Path $runtime $name
        if (!(Test-Path -LiteralPath $path)) { throw "Missing previous fixture: $path" }
        Copy-Item -LiteralPath $path -Destination $evidence
    }
    $stages = @($stages | Where-Object { $_.name -notin @('new-save','business-day','touch-day') })
}
if ($BargainLayout) {
    if (!$ResumeLoad -or !$BusinessDay) { throw 'BargainLayout requires BusinessDay and ResumeLoad to verify the existing isolated fixture first.' }
    $stages = @(@{ name='bargain-layout'; args=@('-port-smoke-load','-port-smoke-day','-port-smoke-bargain'); expected='bargain-layout-verified' })
}
if ($TouchPanels) {
    if (!$ResumeLoad -or !$TouchBusinessDay) { throw 'TouchPanels requires TouchBusinessDay and ResumeLoad.' }
    $stages = @(@{ name='touch-panels'; args=@('-port-smoke-load','-port-smoke-touch-day','-port-smoke-touch-panels','-port-touch-preview'); expected='touch-panels-verified' })
}
if ($TouchText) {
    if (!$ResumeLoad -or !$TouchBusinessDay -or $TouchPanels) { throw 'TouchText requires TouchBusinessDay and ResumeLoad, without TouchPanels.' }
    $stages = @(@{ name='touch-text'; args=@('-port-smoke-load','-port-smoke-touch-day','-port-smoke-touch-text','-port-touch-preview'); expected='touch-text-verified' })
}
if ($TouchGrid) {
    if (!$ResumeLoad -or !$TouchBusinessDay -or $TouchPanels -or $TouchText) { throw 'TouchGrid requires TouchBusinessDay and ResumeLoad, without TouchPanels/TouchText.' }
    $stages = @(@{ name='touch-grid'; args=@('-port-smoke-load','-port-smoke-touch-day','-port-smoke-touch-grid','-port-touch-preview'); expected='touch-grid-verified' })
}
if ($ControlHints) {
    if (!$ResumeLoad -or !($TouchBusinessDay -or $BusinessDay) -or $TouchPanels -or $TouchText -or $TouchGrid) { throw 'ControlHints requires ResumeLoad and one BusinessDay mode, without other UI fixtures.' }
    $mode = if ($TouchBusinessDay) { @('-port-smoke-touch-day','-port-touch-preview') } else { @('-port-smoke-day') }
    $stages = @(@{ name='control-hints'; args=@('-port-smoke-load','-port-smoke-control-hints') + $mode; expected='control-hints-verified' })
}
if ($TouchChoices) {
    if (!$ResumeLoad -or !$TouchBusinessDay -or $TouchPanels -or $TouchText -or $TouchGrid -or $ControlHints) { throw 'TouchChoices requires TouchBusinessDay and ResumeLoad, without other UI fixtures.' }
    $stages = @(@{ name='touch-choices'; args=@('-port-smoke-load','-port-smoke-touch-day','-port-smoke-touch-choices','-port-touch-preview'); expected='touch-choices-verified' })
}
if ($Workshop) {
    if (!$ResumeLoad -or !$TouchBusinessDay -or $TouchPanels -or $TouchText -or $TouchGrid -or $ControlHints -or $TouchChoices) {
        throw 'Workshop requires TouchBusinessDay and ResumeLoad, without other UI fixtures.'
    }
    $args = @('-port-smoke-load','-port-smoke-touch-day','-port-smoke-workshop','-port-touch-preview')
    $stages = @(
        @{ name='workshop-restart'; args=$args + @('-port-smoke-workshop-restart'); expected='workshop-production-verified' }
    )
    if (!$WorkshopRestartOnly) { $stages = @(@{ name='workshop'; args=$args; expected='workshop-production-verified' }) + $stages }
}
if ($PhoneLayout) {
    if (!$ResumeLoad -or !$TouchBusinessDay) { throw 'PhoneLayout requires TouchBusinessDay and ResumeLoad.' }
    $stages = @(@{ name='phone-layout'; args=@('-port-smoke-load','-port-smoke-touch-day','-port-smoke-phone','-port-touch-preview'); expected='phone-layout-verified' })
}
foreach ($stage in $stages) {
    $dest = (New-Item -ItemType Directory -Path (Join-Path $evidence $stage.name)).FullName
    $log = Join-Path $dest 'player.log'
    $started = Get-Date
    $arguments = @('-screen-fullscreen','0','-screen-width','1280','-screen-height','800','-port-smoke-report') +
        $stage.args + @('-logFile', ('"' + $log + '"'))
    $process = Start-Process -FilePath $exe -WindowStyle Hidden -PassThru -ArgumentList $arguments
    $finished = $process.WaitForExit($TimeoutSeconds * 1000)
    if (!$finished) {
        # Only the process started by this test, never other Unity/game sessions.
        $process.Kill()
        $process.WaitForExit()
    }
    Get-ChildItem -LiteralPath $runtime -File | Where-Object { $_.LastWriteTime -ge $started } |
        ForEach-Object { Copy-Item -LiteralPath $_.FullName -Destination $dest }
    $reportPath = Join-Path $dest 'runtime.json'
    if (!(Test-Path -LiteralPath $reportPath)) { throw "Stage $($stage.name) produced no fresh runtime report; inspect $log" }
    $report = Get-Content -LiteralPath $reportPath -Raw | ConvertFrom-Json
    $earlyErrors = @(Select-String -LiteralPath $log -Pattern 'Burst failed|DllNotFoundException|NullReferenceException|MissingMethodException|TypeLoadException')
    $resourceWarnings = @($report.warnings | Where-Object { $_ -match 'character with Unicode|has no enabled entry|Sprite name .* was not found|Measuring .* under an inactive parent' })
    $expectedTouch = $stage.args -contains '-port-touch-preview'
    $passed = $finished -and $process.ExitCode -eq 0 -and $report.stage -eq $stage.expected -and
        $report.errorCount -eq 0 -and @($report.errors).Count -eq 0 -and $earlyErrors.Count -eq 0 -and $resourceWarnings.Count -eq 0 -and
        $report.touchMode -eq $expectedTouch -and $report.touchBridgeRunning -eq $expectedTouch
    $results += [pscustomobject]@{ stage=$stage.name; pid=$process.Id; exitCode=$process.ExitCode;
        completed=$finished; passed=$passed; runtimeStage=$report.stage; evidence=$dest }
    $results | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $evidence 'result.json') -Encoding utf8
    if (!$passed) { throw "Stage $($stage.name) failed; inspect $dest" }
    Write-Output "PASS $($stage.name): fresh process $($process.Id)"
}
Write-Output "Offline production save/restart checks passed. Evidence: $evidence"
