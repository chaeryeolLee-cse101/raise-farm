param([string]$Run='strictStart')
$ErrorActionPreference='Stop'
Set-Location -LiteralPath (Split-Path -Parent $PSScriptRoot)
$dir='Evidence/test_results'
$entries=@"
item,group,commit,file,test
0,되돌릴 지점,b3255fe,start.txt,git cat-file · 기준 SHA-256
1,도구 점검,dda2e7c,single.json,StartingRules.WatchChecksOnSceneData
3,한 번에 돌리는 검증,dda2e7c,foundation.json,RealFarmLoadsWatchAndSharesField StartingRules.NoMissingInvaderPrefabs
4,봇,6d34a5b,pilot1.json,SameInputBotReplaysAndMatchesNormalSpeed
5,기준선,c3fe5ea,baselineLocal.json,BaselineProof.MeasuredDaysAndSevenViews
6,저장과 이어하기,a82dc91,archive1.json,FullSceneArchiveEra0 NewGameRequiresConfirmation CorruptionFallsBackAndWarns DawnAdvanceQuitAndNightRollback ReadLegacyAndInterruptedWrite
7,시대마다 다른 농사,c292a2c,farm1.json,SeasonalFarmActionsAndHints HarvestPerDayAndPerInputRise AppendCultivarAtRuntime EveryEraNeedsPlayerInput
8,전투에 선택지,c149f47,raid3.json,DodgeParryShovePauseAndFeedback FarmPaysForPalisadeAndSnare MatchedRaidsAndEnemyResponses
9,수확이 선택으로 이어짐,4506027,gifts2.json,Reward00ChangesAnAction Reward17ChangesAnAction NoBranchDominatesBoth ThreeOptionsSaveAndRepeat
10,시대가 바뀌면 세상이 바뀜,8566098,epoch3.json,EvolutionStopsTimeIsSkippableAndListsUnlocks EveryEraUsesDistinctLiveAssets ThreeMiddayViewsChangeByAtLeastAQuarter
11,미래 시대 이후의 목표,12128f9,ending1.json,TrueCampaignFromTitleToLastRaid EndlessRecordAndEscalation
12,처음 하는 사람도 헤매지 않음,7c56f77,welcome.json,LessonsFollowWorkOnlyThenRetire EscapeStopsClockAndShowsControls OptionsAffectSceneAndPersist LeaveToTitleSaves SkipFirstDaySurvivesRestart
13,안 죽고 잘 돈다,90eaf27,endurance.json,ThirtyDaysBothWithAndWithoutTenReloads EveryReferenceAndShaderSurvivesAllAges WindowsReleaseRunsTwoMinutesAtFullHD
14,겉모습과 움직임,0e4555b,motion.json,TravelMatchesPlantedFeetAtWalkFlankAndRun NoBindPoseTurnSnapsOrMissingHitAndFall
15,시대별 농장 풍경,4e05298,yard.json,NineBlenderSetsAndNewClearingsEveryAge PanoramasCoverAllSevenAges
16,소리,ced0a9b,melody2.json,EventPlaybackAndChangingScore
17,균형 측정표,3696537,rates2.json,ThirtyNightsByPolicyAndNoEraConsumesOverThirtyFivePercent
18,도전 과제 20개,9c0f056,badges.json,TwentyAchievementsHaveDistinctRulesNotifyAndPersist
19,통계 화면,ada0e9b,ledger2.json,LedgerKeepsThreeTotalsAcrossDaysAndReload
20,날씨 두 가지,228066c,weatherFinal.json,TailwindAddsGrainWithoutFreePoints DrizzleOnlyWatersCoveredBedsAndRestores
21,조작 키 바꾸기,8838dd8,keyMap.json,RebindThroughPausePersistsAndOnlyNewKeyWorks
22,게임패드 지원,ed80788,gamepad2.json,PadStartsNavigatesFarmsAndLooks PadBuildsFightsAndChooses
4,봇 입력 복구,f2a1c13,pilotRestore2.json,PilotOnlyUsesTemporaryFocusSettingsAndRestores SameInputBotReplaysAndMatchesNormalSpeed
7,시대별 작물 실전,f2a1c13,pilotRestore2.json,EachAgeCropPlantedAndReapedInOneCampaign
8,전투 실전,6de06c7,guardCampaign.json,FoughtWithTimedAndHeldGuardInOneCampaign
11,엔딩 재검증,f2a1c13,pilotRestore2.json,TrueCampaignFromTitleToLastRaid
16,18종 실전 소리,786d44e,audioCampaign.json,PlayedAllEighteenCuesAndBothThemesInOneCampaign
"@ | ConvertFrom-Csv
function Check-Suite([string]$path){
    $suite=Get-Content -LiteralPath $path -Raw -Encoding utf8 | ConvertFrom-Json
    if($suite.status -ne 'completed' -or $suite.summary.skipped -or $suite.summary.passed -ne $suite.summary.total -or
       $suite.summary.passed -ne $suite.results.Count -or @($suite.results | Where-Object status -ne Passed).Count) {throw "Suite $path"}
    return $suite.results.fullName
}
$full=Check-Suite "$dir/$Run.json"
$root=git rev-parse --show-prefix
$matched=[Collections.Generic.HashSet[string]]::new()
$log=foreach($row in $entries){
    $rev=$row.commit
    git merge-base --is-ancestor $rev HEAD
    if($LASTEXITCODE){throw "commit $rev"}
    $path="$dir/$($row.file)"
    $src=if($row.item -eq 0){'dda2e7c'}else{$rev}
    $sha=git rev-parse --verify "${src}:${root}$path"
    if($LASTEXITCODE -or !$sha -or $sha -ne (git -c core.safecrlf=false hash-object -- $path)){throw "file $path"}
    if($row.item -eq 0){
        git cat-file -e "$rev^{commit}"
        if($LASTEXITCODE -or !(Select-String -Quiet -LiteralPath $path -SimpleMatch $rev)){throw "start"}
    }else{
        if($row.item -eq 1){
            $record=Get-Content -Raw $path|ConvertFrom-Json
            if($record.status -ne "Passed" -or !(Test-Path "Evidence/initial.png") -or !(Select-String -Quiet -LiteralPath "$dir/import.txt" -SimpleMatch -Pattern "remains: false")){throw "tool check"}
            $original=@($record.fullName)
        }else{$original=Check-Suite $path}
        $names=$row.test.Split(' ')
        if($row.item -eq 6){$names+=1..6|ForEach-Object {"FullSceneArchiveEra$_"}}
        if($row.item -eq 9){$names+=1..16|ForEach-Object {'Reward{0:00}ChangesAnAction' -f $_}}
        foreach($n in $names){
            $t=if($n.Contains('.')){$n}else{"LiveFarm.$n"}
            [void]$matched.Add($t)
            if($original -notcontains $t -or $full -notcontains $t){throw "test $t"}
        }
    }
    [pscustomobject]@{id=$row.item;group=$row.group;implementation=$rev;evidence=$src;result=$path;blob=$sha;test=$row.test;status="matched"}
}
$missed=@($full|Where-Object {!$matched.Contains($_)})
if($missed.Count){throw "Unmatched tests $missed"}
$log|Export-Csv "$dir/$Run-proof.csv" -Encoding utf8
"Matched $($log.Count) evidence records. $($full.Count) tests passed."
