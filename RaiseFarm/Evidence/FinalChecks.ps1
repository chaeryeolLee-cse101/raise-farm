param([string]$Run="strictFinal")
$ErrorActionPreference="Stop"
Set-Location -LiteralPath (Split-Path -Parent $PSScriptRoot)
$name="OVERNIGHT_GOAL (1).md"
$prefix=git rev-parse --show-prefix
$start=git rev-parse ("b3255fe:"+$prefix+$name)
$end=git -c core.safecrlf=false hash-object -- $name
$bytes=(Get-FileHash -LiteralPath $name -Algorithm SHA256).Hash
git -c core.safecrlf=false diff --quiet b3255fe -- $name
if($LASTEXITCODE -or $start -ne $end -or $bytes -ne '75AE87716E2DD6B06F42881109DD46FBFF3E338BE326F4E8F64C7ECB09E921C1'){throw "changed criteria"}
$attr=rg -n 'Assert\.Ignore\(|Assert\.Inconclusive\(|\[(Ignore|Explicit|Timeout\(0)' Assets/RaiseFarm/Tests
if($attr -or $LASTEXITCODE -ne 1){throw "Review exclusions $attr"}
$d="Evidence/test_results"
$full=Get-Content -Raw "$d/$Run.json"|ConvertFrom-Json
$baseline=@($full.results.fullName|Sort-Object)
if($baseline.Count -ne 73){throw "Expected all 73"}
$checks=foreach($p in @("strictRestart","audit01","audit02","audit03","audit04","audit05",$Run)){
    $s=Get-Content -Raw "$d/$p.json"|ConvertFrom-Json
    $compiler=Get-Content -Raw "$d/$p-compile.json"|ConvertFrom-Json
    $console=Get-Content -Raw "$d/$p-console.json"|ConvertFrom-Json
    if($compiler.compiler.failed -or $compiler.compiler.compilationFailed -or $console.compilationFailed){throw "compile $p"}
    $xmlnames=@()
    foreach($mode in 'EditMode','PlayMode'){
        [xml]$x=Get-Content -Raw "$d/$p-$mode.xml"
        $c=$x.SelectNodes('//test-case')
        if(@($c|Where-Object {$_.result -notin 'Passed','Failed'}).Count -gt 0){throw "Skipped $p"}
        $xmlnames+=$c.fullname
    }
    if($s.summary.skipped -or $s.summary.inconclusive -or $s.summary.total -ne $xmlnames.Count -or $s.summary.total -ne 73){throw "suite count $p"}
    if((Compare-Object $baseline $xmlnames) -or (Compare-Object $baseline $s.results.fullname)){throw "test name mismatch $p"}
    if($p.StartsWith("audit")){
        $c=Get-Content -Raw "$d/$p-check.json"|ConvertFrom-Json
        if($c.before -ne $c.after -or $c.before -eq $c.altered -or $c.after -ne (Get-FileHash -LiteralPath $c.file).Hash){throw "restore $p"}
        if($s.summary.failed -ne 1 -or $c.status -ne "Failed" -or $c.otherFailures.Count){throw "mutation $p"}
        "$p  $($c.target)  $($c.change)  SHA256 restored $($c.after)"
    }else{
        if($s.summary.passed -ne 73 -or $console.consoleErrors -or $console.consoleWarnings){throw "final errors $p"}
    }
    "$p  JSON $($s.summary.total)  XML $($xmlnames.Count)  passed $($s.summary.passed) failed $($s.summary.failed) skipped $($s.summary.skipped)"
}
$meter=Get-Content -Raw Evidence/build/final-meter.json|ConvertFrom-Json
$exe=(Get-FileHash -LiteralPath $meter.game).Hash
if($exe -ne $meter.hash){throw 'Player changed'}
@("Time $([datetime]::UtcNow.ToString('u'))",$name,"start git blob $start","current git blob $end","SHA256 $bytes","git diff b3255fe clean. No test exclusions in farm test sources.","Player SHA256 $exe")+$checks|Tee-Object -FilePath "$d/$Run-integrity.txt"
