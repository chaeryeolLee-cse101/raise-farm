param([string]$Run="release", [switch]$MeasureOnly, [switch]$NoLaunch, [switch]$Direct3D11, [switch]$AnalyzeOnly)
$ErrorActionPreference='Stop'
Set-Location -LiteralPath (Split-Path -Parent (Split-Path -Parent $PSScriptRoot))
function Read-EditorBuild {
    $raw=unity command --caller plugin --skill unity-pipeline --format json @args
    if(!$raw){throw "No response to $args"}
    return (($raw -join "`n")|ConvertFrom-Json)
}
$folder=Join-Path $PSScriptRoot "build"
if($Direct3D11){$folder=Join-Path $folder "D3D11"}
[IO.Directory]::CreateDirectory($folder)|Out-Null
$game=Join-Path $PWD "Builds/FiveSeasons/RaiseFarm.exe"
if(!$MeasureOnly -and !$AnalyzeOnly){
    $editor=Read-EditorBuild editor status
    if ($editor.playMode -ne 'stopped' -or $editor.sceneDirty) {throw 'Unresolved editor changes'}
    $fresh=Read-EditorBuild asset refresh
    if($fresh.compiling){Start-Sleep -Seconds 5}
    unity status --until-ready --timeout 85 |Out-Null
    $compile=Read-EditorBuild script recompile_status
    if($compile.failed -or $compile.compilationFailed){throw "Compile failed"}
    $build=Read-EditorBuild build run --target StandaloneWindows64 --scenes '["Assets/RaiseFarm/Scenes/FiveSeasons.unity"]' --output-path Builds/FiveSeasons/RaiseFarm.exe --confirm true
    if(!$build.buildId){throw "No build id: $build"}
    $until=[DateTime]::UtcNow.AddMinutes(18)
    Write-Output "Building $($build.buildId)"
    do {
        Start-Sleep -Seconds 7
        $r=Read-EditorBuild build status --id $build.buildId --timeout 900
        if([DateTime]::UtcNow -ge $until){throw "Check build status"}
    }while($r.status -eq 'building' -or $r.status -eq 'queued')
    $r|ConvertTo-Json -Depth 12|Set-Content -LiteralPath "$folder/$Run-build.json" -Encoding utf8
    $r|Select-Object status,result,failed,totalSizeBytes,buildTimeMs,totalErrors,totalWarnings |Format-List
    if($r.failed -or $r.status -ne "completed" -or $r.result -ne "Succeeded"){throw "Check build report"}
}
if(!(Test-Path -LiteralPath $game -PathType Leaf)){throw "Missing exe"}
if($NoLaunch){return}
$log="$folder/$Run-player.log"
if($AnalyzeOnly){
    $when=(Get-Item -LiteralPath $log).CreationTimeUtc
}else{
$when=[datetime]::UtcNow
$argsPlayer='-farmAudit -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -logFile "'+$log+'"'
if($Direct3D11){$argsPlayer="-force-d3d11 "+$argsPlayer}
# The interactive game needs a visible swap chain for the requested screen test.
$meter=Start-Process -FilePath $game -WorkingDirectory (Split-Path -Parent $game) -ArgumentList $argsPlayer -PassThru -WindowStyle Normal
Write-Output "Measuring player $($meter.Id)"
if(!$meter.WaitForExit(220000)){throw 'Player did not finish in time'}
if($meter.ExitCode -ne 0){throw "Exit code $($meter.ExitCode)"}
}
if(!(Test-Path -LiteralPath $log)){throw 'Missing log'}
Get-Content -LiteralPath $log | Set-Content "$folder/$Run-player.txt" -Encoding UTF8
$messages=Get-Content -LiteralPath $log|Select-String -Pattern '(?i)(exception|error[: ]|failed to|OutOfMemory|assertion failed)'
if($Direct3D11){
    # The player always writes raw frames next to the default build report.
    foreach($item in 'frames.csv','release.csv','release.png'){
        $capture=Join-Path "$PSScriptRoot/build" $item
        if((Get-Item -LiteralPath $capture).LastWriteTimeUtc -lt $when){throw 'Stale capture'}
        Copy-Item -LiteralPath $capture -Destination (Join-Path $folder $item)
    }
}
foreach($file in 'frames.csv','release.csv'){
    if((Get-Item -LiteralPath "$folder/$file").LastWriteTimeUtc -lt $when){throw 'Stale results'}
}
$meta=Import-Csv -LiteralPath "$folder/release.csv"|Select-Object -First 1
$line=(Get-Content -LiteralPath "$folder/release.csv" | Select-Object -Last 1)
if(!(Select-String -LiteralPath $log -SimpleMatch "Release measurement complete $line" -Quiet)){throw 'Log and CSV do not match'}
$delta=[double[]](Get-Content -LiteralPath "$folder/frames.csv")
[Array]::Sort($delta)
$n=[math]::Ceiling($delta.Length/100)
$d=[Linq.Enumerable]::Sum($delta)
$tail=0.
for($i=$delta.Length-$n;$i -lt $delta.Length;$i++){$tail+=$delta[$i]}
$avg=$delta.Length/$d
$low=$n/$tail
$measure=[ordered]@{run=$Run;startUTC=$when;game="Builds/FiveSeasons/RaiseFarm.exe";bytes=(Get-Item -LiteralPath $game).Length;hash=(Get-FileHash -Algorithm SHA256 -LiteralPath $game).Hash;frames=$delta.Length;seconds=$d;average=$avg;low1=$low;slowFrames=$n;maxMs=1000*$delta[-1];logAlerts=$messages.Count;player=$meta}
$measure|ConvertTo-Json|Set-Content "$folder/$Run-meter.json" -Encoding UTF8
$measure|ConvertTo-Json
if($messages){$messages|Select-Object -First 6}
if(!(Test-Path -LiteralPath "$folder/release.png") -or (Get-Item "$folder/release.png").LastWriteTimeUtc -lt $when){throw 'Missing final rendered screen'}
if($avg -lt 60 -or $low -lt 30 -or $d -lt 120 -or $meta.errors -ne '0' -or $messages.Count -gt 0 -or $meta.width -ne '1920' -or $meta.height -ne '1080' -or $meta.interval -ne '1' -or [int]$meta.rendered -lt ($delta.Length-1) -or [int]$meta.inputs -eq 0){throw 'Player measurement requires review'}
