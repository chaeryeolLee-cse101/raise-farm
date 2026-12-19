# From RaiseFarm, run this once for the action study after capturing the clips.
$ErrorActionPreference = 'Stop'
$before = Join-Path (Split-Path $PSScriptRoot) 'FollowThrough'
function Read-Strike([string]$file, [string]$action) {
    $rows = @(Import-Csv -LiteralPath $file | Where-Object { $_.action -eq $action })
    if ($rows.Count -ne 50 -or $rows[49].index -ne '49') {throw "Missing sample for $action in $file"}
    $peak = ($rows | ForEach-Object { [double]$_.wristDegrees } | Measure-Object -Maximum).Maximum
    return $peak
}
$result = foreach ($action in 'StoneSpear','Axe','Torch','Sword','Sabre','LongBlade') {
    $blade = $action -in 'Sword','Sabre','LongBlade'
    $old = if($blade){'Grip3Arms'}else{'Final'}
    $trial = if($blade){'ReedArms'}else{'Bough2'}
    $new = if($blade){'HiltArms'}else{'Reed'}
    $start = Read-Strike "$before/$old.csv" $action
    $middle = Read-Strike "$PSScriptRoot/$trial.csv" $action
    $finish = Read-Strike "$PSScriptRoot/$new.csv" $action
    if ($finish -ge $start) {throw "Review wrist rotation for $action"}
    [pscustomobject]@{weapon=$action; fps=36; beforeDeg=$start; intermediateDeg=$middle; finalDeg=$finish;
        decreasePct=[math]::Round(100*(1-$finish/$start),1)}
}
$opts = @{}
if ($PSVersionTable.PSVersion.Major -lt 6) { $opts.NoTypeInformation = $true }
$result | Export-Csv -LiteralPath "$PSScriptRoot/Rotation.csv" -Encoding utf8 @opts
$result
