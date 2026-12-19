param([int]$Group=0,[string]$File="usage")
$ErrorActionPreference='Stop'
Set-Location -LiteralPath (Split-Path -Parent $PSScriptRoot)
$table=@{}
Import-Csv "Evidence/test_results/$File.csv"|ForEach-Object{$table[$_.counter]=[int]$_.count}
function Measure-Use([string]$key, [int]$minimum=1){
    if(!$table.ContainsKey($key) -or $table[$key] -lt $minimum){throw "No proof of $key ($($table[$key]) < $minimum)"}
    "$key $($table[$key])"
}
if($table['session.errors'] -ne 0){throw 'session errors'}
if($Group -in 0,7){
    foreach($i in 0..6){
        Measure-Use "reap.age$i"
        Measure-Use "cultivar.age$i"
    }
    foreach($control in "phase.Hollow","phase.Seeds","phase.Buried","phase.Wet","phase.Ripe","sky.rainWatered","trees.felled"){Measure-Use $control}
}
if($Group -in 0,8){
    foreach($control in "combat.charges","combat.dodges","combat.parries","combat.shieldsBroken","combat.weakHits","defence.palisades","defence.snares","combat.kills","guard.covered"){Measure-Use $control}
    Measure-Use "motion.enemyKinds" 8
}
if($Group -in 0,16){
    Measure-Use "score.daySamples"
    Measure-Use "score.nightSamples"
    Measure-Use "audio.cuesWithPlayback" 18
    foreach($tag in "dig","seed","cover","water","harvest","chop","build","era","warning","night","attack","block","parry","hit","defeat","dodge","dawn","reward"){Measure-Use "audio.samples.$tag"}
}
if($Group -eq 0){
    Measure-Use "era.advances" 6
    Measure-Use "era.cinematic" 6
    Measure-Use "era.summary" 6
    Measure-Use "ending.siegeStages" 3
    Measure-Use "yard.eras" 7
    Measure-Use "yard.distinctMeshes" 63
    foreach($name in "motion.movingSamples","settings.adjusted","bindings.used","guide.0","guide.1","guide.2","guide.3","guide.4","guide.5","save.fullReload","save.observedWrites","pad.newGame","pad.activeSamples","menu.Pause","menu.Options","menu.Keys","menu.Bind","menu.Medals","menu.Ledger","achievement.toasts","achievement.earned","journal.open","gift.offers","gift.choices","farm.grain","farm.forge","key.F","key.G","weather.Breeze","weather.Drizzle","ending.shown","endless.nights","endless.best","session.days","session.samples"){
        Measure-Use $name
    }
}
"OK $Group"
