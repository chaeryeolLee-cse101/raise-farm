param([Parameter(Mandatory=$true)][ValidateRange(1,5)][int]$Case,[ValidatePattern("^[a-zA-Z0-9]+$")][string]$Series="mutation")
$ErrorActionPreference='Stop'
Set-Location -LiteralPath (Split-Path -Parent $PSScriptRoot)
$plans=@(
    @('WatchRules','Has(6)?7:0','Has(6)?0:0','Reward06ChangesAnAction'),
    @('Raider','305*dt','1500*dt','NoBindPoseTurnSnapsOrMissingHitAndFall'),
    @('Milestones','Grant(0,s.Reaped>=1)','Grant(0,s.Reaped>=91)','TwentyAchievementsHaveDistinctRulesNotifyAndPersist'),
    @('WatchRules','Kills++;TotalDefeats++;','Kills++;TotalDefeats+=7;','LedgerKeepsThreeTotalsAcrossDaysAndReload'),
    @('HarvestGifts','FieldWeather.Breeze?1:0','FieldWeather.Breeze?2:0','TailwindAddsGrainWithoutFreePoints')
)
$file,$from,$to,$name=$plans[$Case-1]
$run="${Series}0$Case"
$base="Evidence/test_results/$run"
if(Test-Path "$base.json"){throw "Evidence already exists"}
$target="Assets/RaiseFarm/Scripts/Forest/Watch/$file.cs"
git diff --quiet HEAD -- Assets
if($LASTEXITCODE){throw 'Restore baseline before mutation'}
$before=(Get-FileHash -LiteralPath $target).Hash
$bytes=[IO.File]::ReadAllBytes((Resolve-Path $target))
$source=Get-Content -Raw -Encoding UTF8 -LiteralPath $target
if(([regex]::Matches($source,[regex]::Escape($from))).Count -ne 1){throw "Not a single change"}
$head=git rev-parse HEAD
$change=$source.Replace($from,$to)
$start=[DateTime]::UtcNow
try {
    [IO.File]::WriteAllText((Resolve-Path $target),$change,[Text.UTF8Encoding]::new($false))
    $bad=(Get-FileHash -LiteralPath $target).Hash
    "Challenge $Case $file $from -> $to"
    powershell.exe -NoProfile -ExecutionPolicy Bypass -File ./Verify.ps1 -Run $run 2>&1 | Out-File "$base-run.txt" -Encoding utf8
    $exit=$LASTEXITCODE
} finally {
    if([IO.File]::ReadAllText((Resolve-Path $target)) -cne $change){throw 'Unexpected concurrent source change'}
    [IO.File]::WriteAllBytes((Resolve-Path $target),$bytes)
}
$after=(Get-FileHash -LiteralPath $target).Hash
$r=Get-Content -Raw -Encoding UTF8 "$base.json"|ConvertFrom-Json
$failures=@($r.results|Where-Object status -ne 'Passed')
$hit=$failures|Where-Object fullName -eq "LiveFarm.$name"
$proof=[ordered]@{file=$target;change="$from -> $to";head=$head;started=$start;restored=[datetime]::UtcNow;before=$before;altered=$bad;after=$after;target=$name;status=$hit.status;message=$hit.message;summary=$r.summary;otherFailures=@($failures|Where-Object fullName -ne "LiveFarm.$name" |ForEach-Object {$_.fullName})}
$proof|ConvertTo-Json -Depth 5|Set-Content -LiteralPath "$base-check.json" -Encoding utf8
if(!$exit -or $r.summary.skipped -or !$r.summary.total -or $hit.status -ne 'Failed' -or $before -ne $after -or $before -eq $bad){throw "Review $run"}
git diff --quiet HEAD -- Assets
if($LASTEXITCODE){throw 'Source mismatch after restoration'}
"$run expected red $name=$($hit.status), $($r.summary.failed) red, $($r.summary.passed) green, matched SHA256 $after"
