# Raise Farm 아침 보고서

## 1. 중단 요약

**통과 23 · 막힘 1 · 사람 확인 대기 4 · 안 함 0.** 마지막 재검사를 마쳤고 남은 자동 작업은 Tripo 연결과 모델 교체뿐이다. 09:09~15:41 UTC에 작업했다. 전체 목표는 미달이다. 통과에는 기반 5, 필수 8, 심화 4, 여유 5, 재검사 1을 셌다. 도구 점검과 적 동작에서 겹치는 Tripo 의존성은 한 건으로 분리했다.

## 2. 5분 확인 순서

1. [Windows 실행 파일](Builds/Windows/RaiseFarm.exe)을 그 폴더에서 연다. 기존 농장이 있으면 **이어하기**를 고른다. 새로 시작 확인은 기존 진행을 교체한다.
2. **1**을 누르고 밭을 가까이에서 겨눈다. 왼쪽 버튼을 길게 눌러 파기, 파종, 덮기, 물 주기를 해 본다. 다른 칸을 돌보다가 6~8초 뒤 거둔다. **2**로 표시된 나무를 베면 밭이 넓어진다.
3. 수확 점수가 차면 **G**로 시대를 연다. **Space**로 연출을 넘기거나 끝까지 본 뒤 **Enter**를 누른다. 새 도구로 흙을 갈고 **Q**로 전 시대 작물과 비교한다.
4. 낮에 **R**로 무기를 강화하거나 **Z**로 울타리, **X**로 덫을 놓고 **N**으로 해질녘을 부른다. 밤에는 마우스 왼쪽 공격, 오른쪽 막기, 맞기 직전 막아 받아치기, **Ctrl** 피하기, **C** 길게 눌러 모아치기, **F** 식사를 시험한다. 새벽에 **1·2·3** 중 하나로 보상을 고른다.
5. **J** 도전 과제, **K** 통계, **Esc** 설정과 키 변경을 열어 본다. 저장하고 나간 뒤 다시 이어 본다. 밤에 끝내면 그날 아침으로 돌아온다. 뒤쪽은 [세 단계 대습격 결과](Evidence/ui/ending.png)와 [시대별 전경](Evidence/eras/yard.md)으로 바로 볼 수 있다.

## 3. 현황판

대표 검사 이름을 누르면 최초 통과 또는 복구 때의 결과가 열린다. [전체 대조표](Evidence/test_results/strictFinal-proof.csv)는 27개 기록의 커밋과 파일을 확인했다. 시작 상태의 증거 파일은 `dda2e7c`에 남겼다. [Blender 상자 반입·제거](Evidence/test_results/import.txt)도 확인했다.

| 항목 | 상태 | 검사 이름과 결과 | 구현과 추가 증거 |
|---|---|---|---|
| 되돌릴 지점 | 통과 | [git cat-file](Evidence/test_results/start.txt) | `b3255fe` [보기](Evidence/test_results/strictFinal-integrity.txt) |
| 도구 점검 | 통과 | [StartingRules.WatchChecksOnSceneData](Evidence/test_results/single.json) | `dda2e7c` [보기](Evidence/initial.png) |
| Tripo 연결·모델 | 막힘 | 잔액·단가 미확인 | [사전 기록](Evidence/tripo_plan.md) |
| 한 번에 돌리는 검증 | 통과 | [RealFarmLoadsWatchAndSharesField](Evidence/test_results/foundation.json) | `dda2e7c` [검증](Verify.ps1) |
| 봇 | 통과 | [SameInputBotReplaysAndMatchesNormalSpeed](Evidence/test_results/pilot1.json)<br>[PilotOnlyUsesTemporaryFocusSettingsAndRestores](Evidence/test_results/pilotRestore2.json) | `6d34a5b` · `f2a1c13` [보기](Evidence/test_results/session.csv) |
| 기준선 | 통과 | [BaselineProof.MeasuredDaysAndSevenViews](Evidence/test_results/baselineLocal.json) | `c3fe5ea` [보기](Evidence/baseline.md) |
| 저장과 이어하기 | 통과 | [FullSceneArchiveEra0](Evidence/test_results/archive1.json) | `a82dc91` [보기](Evidence/archive/title.png) |
| 시대마다 다른 농사 | 통과 | [SeasonalFarmActionsAndHints](Evidence/test_results/farm1.json)<br>[EachAgeCropPlantedAndReapedInOneCampaign](Evidence/test_results/pilotRestore2.json) | `c292a2c` · `f2a1c13` [보기](Evidence/farming.md) |
| 전투에 선택지 | 통과 | [DodgeParryShovePauseAndFeedback](Evidence/test_results/raid3.json)<br>[FoughtWithTimedAndHeldGuardInOneCampaign](Evidence/test_results/guardCampaign.json) | `c149f47` · `6de06c7` [보기](Evidence/combat.md) |
| 수확이 선택으로 이어짐 | 통과 | [Reward00ChangesAnAction](Evidence/test_results/gifts2.json) | `4506027` [보기](Evidence/rewards.md) |
| 시대가 바뀌면 세상이 바뀜 | 통과 | [EvolutionStopsTimeIsSkippableAndListsUnlocks](Evidence/test_results/epoch3.json) | `8566098` [보기](Evidence/eras/diff.md) |
| 미래 시대 이후의 목표 | 통과 | [TrueCampaignFromTitleToLastRaid](Evidence/test_results/ending1.json)<br>[TrueCampaignFromTitleToLastRaid](Evidence/test_results/pilotRestore2.json) | `12128f9` · `f2a1c13` [보기](Evidence/ui/ending.png) |
| 처음 하는 사람도 헤매지 않음 | 통과 | [LessonsFollowWorkOnlyThenRetire](Evidence/test_results/welcome.json) | `7c56f77` [보기](Evidence/ui/sizes.csv) |
| 안 죽고 잘 돈다 | 통과 | [ThirtyDaysBothWithAndWithoutTenReloads](Evidence/test_results/endurance.json) | `90eaf27` [보기](Evidence/build.md) |
| 겉모습과 움직임 | 통과 | [TravelMatchesPlantedFeetAtWalkFlankAndRun](Evidence/test_results/motion.json) | `0e4555b` [보기](Evidence/looks/inspection.md) |
| 시대별 농장 풍경 | 통과 | [NineBlenderSetsAndNewClearingsEveryAge](Evidence/test_results/yard.json) | `4e05298` [보기](Evidence/eras/yard.md) |
| 소리 | 통과 | [EventPlaybackAndChangingScore](Evidence/test_results/melody2.json)<br>[PlayedAllEighteenCuesAndBothThemesInOneCampaign](Evidence/test_results/audioCampaign.json) | `ced0a9b` · `786d44e` [보기](Evidence/test_results/usage.csv) |
| 균형 측정표 | 통과 | [ThirtyNightsByPolicyAndNoEraConsumesOverThirtyFivePercent](Evidence/test_results/rates2.json) | `3696537` [보기](Evidence/balance.md) |
| 도전 과제 20개 | 통과 | [TwentyAchievementsHaveDistinctRulesNotifyAndPersist](Evidence/test_results/badges.json) | `9c0f056` [보기](Evidence/ui/medals.png) |
| 통계 화면 | 통과 | [LedgerKeepsThreeTotalsAcrossDaysAndReload](Evidence/test_results/ledger2.json) | `ada0e9b` [보기](Evidence/ui/ledger.png) |
| 날씨 두 가지 | 통과 | [TailwindAddsGrainWithoutFreePoints](Evidence/test_results/weatherFinal.json) | `228066c` [보기](Evidence/ui/drizzle.png) |
| 조작 키 바꾸기 | 통과 | [RebindThroughPausePersistsAndOnlyNewKeyWorks](Evidence/test_results/keyMap.json) | `8838dd8` [보기](Evidence/ui/key-assigned.png) |
| 게임패드 지원 | 통과 | [PadStartsNavigatesFarmsAndLooks](Evidence/test_results/gamepad2.json) | `ed80788` [보기](Evidence/ui/gamepad-field.png) |
| 마지막 깐깐한 재검사 | 통과 | [Proof.ps1](Evidence/test_results/strictFinal-proof.csv) · [Observe.ps1](Evidence/test_results/usage.csv) · [FinalChecks.ps1](Evidence/test_results/strictFinal-integrity.txt) | `3ccf13e` [73/73](Evidence/test_results/strictFinal.json) |
| 적 외형과 관절 · 농장 배치와 시대 연출 · 난이도와 입력 감각 · 실제 출력 음량 | 사람 확인 대기 | 아래 4건 | [진행 기록](OVERNIGHT_LOG.md) |

### 재검사 근거

- [전체 재실행](Evidence/test_results/strictRestart.json) 후 [최종 편집 3건](Evidence/test_results/strictFinal-EditMode.xml)과 [실행 70건](Evidence/test_results/strictFinal-PlayMode.xml)이 모두 통과했다. [컴파일](Evidence/test_results/strictFinal-compile.json)과 [콘솔](Evidence/test_results/strictFinal-console.json) 오류·경고 0, 건너뜀 0. 목표 원문은 시작 때와 git 객체 및 SHA-256이 같다.
- [실전 한 판](Evidence/test_results/session.csv)에서 [30,434프레임](Evidence/test_results/usage.csv)을 기록했다. 처음에 확인되지 않은 시대별 수확, 방어, 소리는 통과를 취소한 뒤 다시 측정했다. 이번엔 7종 파종·수확, 개간 1, 저장 기록 76, 다시 불러오기 1, 울타리·덫 각 1, 회피 4, 막기·받아치기 각 1, 적 8종, 소리 18종, 보상 21회, 도전 알림 19회, 설정·패드·날씨 모두 사용했다. 도전 과제 20종의 개별 규칙은 별도 검사했다.
- 사용 확인용 봇은 비를 볼 때까지 발전을 늦췄다. 22번의 밤 동안 32,147알과 251처치를 기록했고 끝없는 밤에서 17연승 뒤 패했다. [별도 진행 기록](Evidence/final-story.csv)은 시간 가속과 일반 입력으로 처음부터 2일, 661알, 마지막 대습격 3단계까지 갔다. 시작점, 검증 도구, 기준선, 측정표는 게임 메뉴가 아니어서 각 원본과 실행 이력으로 대조했다.
- 한 줄씩 고장 낸 [쇠촉](Evidence/test_results/audit01-check.json), [회전](Evidence/test_results/audit02-check.json), [도전 과제](Evidence/test_results/audit03-check.json), [통계](Evidence/test_results/audit04-check.json), [날씨](Evidence/test_results/audit05-check.json)에서 매번 지정한 한 건만 실패하고 72건은 통과했다. 다섯 번 모두 [원본과 같은 해시로 복구](Evidence/test_results/strictFinal-integrity.txt)했다.

## 4. 사람 확인 대기

- **적 외형과 관절** · [전후 네 쌍](Evidence/looks/inspection.md)에서 늑대 등 털 각짐, 부츠 겹침, 망토와 총구 각도를 본다. 실전 발 속도 오차 최대 10.054%, 팔 벌림 0회다.
- **농장 배치와 시대 연출** · [밭과 건물](Evidence/eras/diff.md), [바깥 풍경](Evidence/eras/yard.md), [전환](Evidence/eras/unlocks.png)에서 철기 그늘, 현대 지붕, 미래 발광과 숲의 조화를 본다.
- **난이도와 입력 감각** · [방어](Evidence/ui/night-1920.png), [패드](Evidence/ui/gamepad-field.png), [키 변경](Evidence/ui/key-assigned.png)에서 첫 수확 속도와 방어 타이밍을 본다. 가상 장치로 시험했다. 실물 패드와 진동은 확인하지 않았다.
- **실제 출력 음량** · [설정 화면](Evidence/ui/options-1920.png)에서 낮, 밤, 전투 소리의 음량 차이를 듣는다. 재생 커서는 확인했다. 이 PC에서 실행 파일은 출력 장치를 찾지 못했다.

## 5. 막힘

[Tripo 사전 기록](Evidence/tripo_plan.md)에서 계정 연결과 무료 잔액·작업별 단가를 확인할 수 없었다. 무료 여부를 확정하기 전 모델 생성은 하지 않았다. 추후 가격과 잔액을 읽을 수 있는 계정 연결이 생기면 늑대, 멧돼지, 근접 약탈자 순으로 비교할 수 있다. 기존 적을 유지했다.

## 6. 주인이 정할 것

일곱 시대 색과 이름, 보상 문구, 합성 음악의 분위기, 끝없는 밤의 난이도 증가폭 13%는 임시 선택이다. 새로 공유된 다섯 시대안은 다음 진행 구성을 정할 때 쓸 자료로만 검토했다. 기존 검증판은 석기부터 미래까지 유지했다.

## 7. 임시 자산

Tripo 생성 0개, 크레딧 사용 0, 결제 0이다. [효과음과 시대별 음악](Evidence/test_results/events.csv)은 기존 소리와 코드로 합성한 임시 음원을 쓴다. 출시 전 물리 출력과 음질, 기존 외부 자산의 배포 조건을 점검해야 한다.

## 8. 되돌리는 법

Unity와 게임을 닫고 변경 사항을 보관한 깨끗한 작업 트리에서 `git switch -c codex/raise-farm-before-night b3255fe`를 실행하면 시작 상태를 별도 가지로 볼 수 있다. 복귀는 `git switch codex/raise-farm-overnight-20261219`다. 항목별 커밋은 3번에 있다. 로컬 실행 파일은 Git 관리 대상에서 빠져 있어 가지를 바꿔도 유지된다. 원격 업로드는 하지 않았다.

## 9. 기준선 대비 수치

[변경 전](Evidence/baseline.md)과 [최종 3일](Evidence/baseline/after.csv)은 같은 1920×1080 편집기, Full 225, 한 프레임당 게임 시간 1/15초다. 시대와 밤 규칙이 진행에 미치는 영향까지 합친 값이다. 아래 FPS는 편집기 실측이며 실행 파일 성능은 별도로 적었다.

| 지표 | 시작 전 | 최종 |
|---|---:|---:|
| 첫 세 낮 수확 | 102 · 235 · 431 | 136 · 564 · 1248 |
| 낮 평균 | 256.00알 | 649.33알 |
| 밤 | 승 · 승 · 휴식 | 승 · 승 · 승 |
| 편집기 평균 FPS | 100.63 | 88.46 |
| 게임 오류 | 0 | 0 |

[처음 만든 측정표](Evidence/baseline/after-at-dawn.csv)는 엔딩 선택 전의 휴식 예정을 셋째 밤 결과로 기록했다. 실제 밤의 적 출현과 방어 결과를 읽도록 측정기를 고쳐 다시 실행했다.

- [농사](Evidence/farming.md)에서 같은 9칸·108초 수확량은 45 → 153 → 324 → 600 → 855 → 1,449 → 3,240알이다. 최소 증가 42.5%, 입력당 수확량도 매번 증가했다. [실전 농기구와 작물 사진 14장](Evidence/eras/hands.md)에서는 작물이 뚜렷이 달라도 농기구는 손잡이가 같고 주로 빗살이 달랐다. [고정 시점의 한낮 18쌍](Evidence/eras/recount.csv)에서는 전체 화면 픽셀의 64.65~89.29%가 달랐다.
- [전투 160판](Evidence/combat.md)에서 숙련 봇은 무리별 처치 시간이 63.3~95.5% 짧았다. 미처치 시 38초다. [보상](Evidence/rewards.md)은 6일간 농사 7,341알, 전투와 시설 각각 5,238알이고 세 갈래 모두 6승이다.
- [균형 120일](Evidence/balance.md)에서 전체 플레이 봇은 조정 전 29/30승에서 25/30승으로 내려갔다. 무행동은 0/22승이다. 첫 엔딩은 메뉴 제외 276.20초, 최장 시대 비중은 23.53%다.
- [Windows 실측](Evidence/build.md)에서 Radeon 760M, 1920×1080, 120.010초, 12,967프레임, 평균 **108.05 FPS**, 하위 1% **52.83 FPS**였다. 첫날 철기 밤까지 측정했다. 별도 30일 연속과 10번 불러온 30일 모두 오류·이상 수치 0건, 메모리 +8.19%, +0.89%다.

## 10. 조건 이의와 한계

- 최상위 원문은 [OVERNIGHT_GOAL (1).md](OVERNIGHT_GOAL%20%281%29.md) 한 개였다. 이름과 내용 모두 유지했다. 미래 대습격과 기계 부대까지 시험하는 기준과 새 다섯 시대안의 화약 시대 종료는 동시에 적용할 수 없다.
- [실행 로그](Evidence/build/final-player.txt)의 120초 게임 구간에서 Unity 오류·예외·단언은 0건이다. 다만 `Release.ps1`은 게임 로딩 전 D3D12 진단 큐와 FMOD 출력 장치 초기화 실패 두 줄을 잡아 종료 코드 1로 재검토를 요구했다. 이 두 줄은 게임 구간과 분리해 기록했다. 시작부터 무진단인 빌드로 볼 수 없고, 실제 스피커 출력은 미확인이다.
- 첫 시험에서 Unity 성능 패키지가 프로젝트 밖 LocalLow에 기본 결과 XML을 자동 생성했다. 발견 후 검증 출력 경로를 프로젝트 안으로 바꿨다. 그 외부 파일은 열거나 지우지 않았다. 편집기 종료 뒤에는 같은 버전으로 다시 열어 첫 재접속에 성공했다.
- 픽셀 차이는 그림의 완성도를 보장하지 않는다. 조명도 변화량에 기여한다. 두 해상도 [14장](Evidence/ui/sizes.csv)을 직접 열어 본 결과 한글 잘림과 겹침은 발견하지 못했다. 30일간 싸움만 하는 봇은 석기에 머물러, 미래까지 진행한 봇과 적의 난이도가 다르다.

## 11. 다음에 하면 좋을 것 세 가지

1. 첫날 45.4초에 청동기, 87.6초에 철기에 닿아 석기와 청동기의 밤을 건너뛴다. 새 시대안에서는 초과 점수를 보존하고 예고 적을 본 다음 아침에 발명을 여는 방식을 시험한다.
2. 조·콩·밀·벼·수수와 손 파종·낫·쇠 쟁기·물레방아·파종기를 짝지어, 새 도구가 줄여 주는 동작을 첫 수확에서 보여 준다.
3. 소리 출력이 있는 장치와 실물 패드로 첫날을 시험하고, 늑대 발 접지와 근접전 가독성을 밤 화면에서 비교한다.
