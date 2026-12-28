param([Parameter(Mandatory=$true)][ValidatePattern('^[A-Za-z0-9_-]+$')][string]$Run)
$ErrorActionPreference='Stop'
Set-Location -LiteralPath $PSScriptRoot
$dest="Evidence/test_results/$Run"
if(Test-Path "$dest.json"){throw "Use a new run name"}
[IO.Directory]::CreateDirectory("$PSScriptRoot/Evidence/test_results") | Out-Null
function Read-Unity {
    $raw=unity command --caller plugin --skill unity-pipeline --format json @args
    if(!$raw){throw "No editor response to $args"}
    return (($raw -join "`n")|ConvertFrom-Json)
}
function Save-Result($record,$suffix){
    [IO.File]::WriteAllText("$PSScriptRoot/$dest$suffix.json",($record|ConvertTo-Json -Depth 12),[Text.UTF8Encoding]::new($false))
}
function Wait-Ready {
    unity status --until-ready --timeout 85 | Out-Null
    if($LASTEXITCODE){throw 'Editor unavailable'}
}
$initial=Read-Unity editor status
if ($initial.playMode -ne 'stopped' -or $initial.sceneDirty) {throw 'Stop play or resolve unsaved changes first'}
$refresh=Read-Unity asset refresh
if($refresh.compiling){Start-Sleep -Seconds 5}
Wait-Ready
$compile=Read-Unity script recompile_status
$before=Read-Unity console status
Save-Result @{compiler=$compile;groundTruth=$before.groundTruth;utc=[DateTime]::UtcNow.ToString('o');head=(git rev-parse HEAD)} '-compile'
if ($compile.compilationFailed -or $compile.failed -or $before.groundTruth.compilationFailed -or $before.groundTruth.compiling) {
    Save-Result (Read-Unity console get --level warn --tail 80) '-diagnostics'
    throw 'Compilation failed'
}
[IO.File]::WriteAllText("$PSScriptRoot/Temp/raise-farm-verify.txt",$Run)
try {
$job=Read-Unity test run --mode all --async-tests true --timeout 2100
$id=$job.operation.id
if(!$id){throw 'Unity did not start tests'}
$until=[DateTime]::UtcNow.AddSeconds(2160)
# Entering PlayMode unloads the Pipeline listener. Let the test runner create
# its new domain before asking for the command list (CLI 1.4, Unity 6000.3).
Start-Sleep -Seconds 12
do {
    Start-Sleep -Seconds 3
    Wait-Ready
    $result=Read-Unity test status --id $id --detail summary
    if([DateTime]::UtcNow -gt $until){throw 'Runner timed out'}
} while($result.status -eq 'running')
$all=Read-Unity test status --id $id --detail full
Save-Result $all ''
} finally {
    Remove-Item -LiteralPath "$PSScriptRoot/Temp/raise-farm-verify.txt" -ErrorAction SilentlyContinue
}
Wait-Ready
$end=Read-Unity console status
Save-Result $end.groundTruth '-console'
$all.summary | Format-List
if ($all.status -ne 'completed' -or !$all.summary.total -or $all.summary.passed -ne $all.summary.total -or $all.results.Count -ne $all.summary.total -or
    !($all.results.fullName -match '^StartingRules\.') -or !($all.results.fullName -match '^LiveFarm\.') -or
    $end.groundTruth.consoleErrors -or $end.groundTruth.compilationFailed) {
    Save-Result (Read-Unity console get --level warn --tail 80) '-diagnostics'
    $all.results | Where-Object status -ne 'Passed' | Format-List
    throw 'Verification failed'
}
Write-Output "GREEN $Run ($($all.summary.total))"
