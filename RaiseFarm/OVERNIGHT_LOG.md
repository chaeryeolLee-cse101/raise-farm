시작 2026-12-19 09:09:26 UTC · 기반 시한 10:39:26 · 새 항목 마감 16:09:26 UTC · 원본 b3255fe · codex/raise-farm-overnight-20261219
# 현황판
| 항목 | 상태 | 근거 |
|---|---|---|
| 되돌릴 지점 | 통과 | b3255fe, git show, Evidence/test_results/start.txt |
| 도구 점검 | 통과 | dda2e7c initial.png, single.json, import.txt |
| Tripo 연결·모델 교체 | 막힘 | Evidence/tripo_plan.md |
| 한 번에 돌리는 검증 | 통과 | dda2e7c Verify.ps1, Evidence/test_results/foundation.json |
| 봇 | 통과 | 6d34a5b pilot1, f2a1c13 SameInputBotReplaysAndMatchesNormalSpeed, PilotOnlyUsesTemporaryFocusSettingsAndRestores · pilotRestore2.json |
| 기준선 | 통과 | c3fe5ea BaselineProof.MeasuredDaysAndSevenViews, baselineLocal.json, Evidence/baseline.md |
| 저장과 이어하기 | 통과 | a82dc91 FullSceneArchiveEra0~6, ArchiveCases, Evidence/archive · archive1.json |
| 시대마다 다른 농사 | 통과 | c292a2c farm1, f2a1c13 EachAgeCropPlantedAndReapedInOneCampaign · pilotRestore2.json · farming.md, usage.csv |
| 전투에 선택지 | 통과 | c149f47 raid3 · 6de06c7 FoughtWithTimedAndHeldGuardInOneCampaign, guardCampaign.json · combat.md, session.csv |
| 수확이 선택으로 이어짐 | 통과 | 4506027 Reward00~17ChangesAnAction, ThreeOptionsSaveAndRepeat, NoBranchDominatesBoth, Evidence/rewards.md · gifts2.json |
| 시대가 바뀌면 세상이 바뀜 | 통과 | 8566098 EvolutionStopsTimeIsSkippableAndListsUnlocks 등 3건, Evidence/eras/diff.md · epoch3.json |
| 미래 시대 이후의 목표 | 통과 | 12128f9 ending1, f2a1c13 TrueCampaignFromTitleToLastRaid · pilotRestore2.json 및 PlayMode.xml |
| 처음 하는 사람도 헤매지 않음 | 통과 | 7c56f77 LessonsFollowWorkOnlyThenRetire 등 5건 · Evidence/ui/sizes.csv와 14장, ending.png · welcome.json |
| 안 죽고 잘 돈다 | 통과 | 90eaf27 EveryReferenceAndShaderSurvivesAllAges, ThirtyDaysBothWithAndWithoutTenReloads, WindowsReleaseRunsTwoMinutesAtFullHD · Evidence/build.md, Builds/Windows/RaiseFarm.exe · endurance.json |
| 겉모습과 움직임 | 통과 | 0e4555b TravelMatchesPlantedFeetAtWalkFlankAndRun, NoBindPoseTurnSnapsOrMissingHitAndFall · Evidence/looks/inspection.md · motion.json |
| 시대별 농장 풍경 | 통과 | 4e05298 NineBlenderSetsAndNewClearingsEveryAge, PanoramasCoverAllSevenAges, Evidence/eras/yard.md · diff.md · yard.json |
| 소리 | 통과 | ced0a9b melody2 · 786d44e PlayedAllEighteenCuesAndBothThemesInOneCampaign, audioCampaign.json · usage.csv, events.csv |
| 균형 측정표 | 통과 | 3696537 ThirtyNightsByPolicyAndNoEraConsumesOverThirtyFivePercent · Evidence/balance.md · rates2.json |
| 도전 과제 20개 | 통과 | 9c0f056 TwentyAchievementsHaveDistinctRulesNotifyAndPersist · Evidence/ui/medal.png, medals.png · badges.json |
| 통계 화면 | 통과 | ada0e9b LedgerKeepsThreeTotalsAcrossDaysAndReload · Evidence/ui/ledger.png · ledger2.json |
| 날씨 두 가지 | 통과 | 228066c TailwindAddsGrainWithoutFreePoints, DrizzleOnlyWatersCoveredBedsAndRestores · Evidence/ui/breeze.png, drizzle.png · rewards.csv · weatherFinal.json |
| 조작 키 바꾸기 | 통과 | 8838dd8 RebindThroughPausePersistsAndOnlyNewKeyWorks · Evidence/ui/key-*.png · keyMap.json |
| 게임패드 지원 | 통과 | ed80788 PadStartsNavigatesFarmsAndLooks, PadBuildsFightsAndChooses · Evidence/ui/gamepad*.png · gamepad2.json |
| 마지막 깐깐한 재검사 | 통과 | 3ccf13e strictFinal 73/73 · strictFinal-proof.csv, usage.csv, strictFinal-integrity.txt, MORNING_REPORT.md |
| 적 외형과 관절 | 사람 확인 대기 | Evidence/looks/inspection.md |
| 농장 배치와 시대 연출 | 사람 확인 대기 | Evidence/eras/yard.md, hands.md, unlocks.png |
| 난이도와 입력 감각 | 사람 확인 대기 | Evidence/ui/night-1920.png, gamepad-field.png, key-assigned.png |
| 실제 출력 음량 | 사람 확인 대기 | Evidence/build/final-player.txt, Evidence/ui/options-1920.png |

## 작업 시작 시점
편집기에서 열린 HearthWatch.unity의 FarmWatch와 WatchPlan을 조회했다. WatchRules에서 낮 108초, 밤 최대 38초, 패배 손실은 식량의 1/4 내림과 12 중 작은 값, 시대와 밭은 유지한다. 시작 식량 5, 저장고와 체력 각 100. 빌드 목록은 SampleScene만 등록돼 있다.
석기 조·맨손·돌창·늑대와 멧돼지 → 청동기 콩·청동 괭이·청동검·약탈 부족 → 철기 밀·철제 쟁기·쇠뇌·철갑 약탈자 → 중세 배추·물길 쟁기·장궁·기사단 → 산업 옥수수·증기 경운기·소총·소총 용병 → 현대 해바라기·트랙터·자동소총·기계화 부대 → 미래 빛이삭·자동 경작기·전기 발사기·드론과 보행 기계. 생장 6/7/6/8/7/8/6초. 다음 시대 목표 100/148/192/246/295/360점.
선택 기록 — 최상위에서 전달받은 유일한 원문 `OVERNIGHT_GOAL (1).md`를 그대로 사용했다. 이름 변경 및 사본 생성은 하지 않았다. 기존 장면과 자산을 먼저 보존했다.
## 작업 기록 (UTC)
09:11 | 되돌릴 지점 | 변경 전 컴파일 오류 0, WatchChecks 123/123, WoodlandProps 121개 이상 0 | b3255fe | 도구와 검증
09:14 | 도구·검증 | FBX 로컬 단위와 배율 대신 실제 렌더러 크기로 1m·12면을 확인하고 상자를 삭제. TestRunner 중복 참조 제거 후 실제 장면을 여는 검사 포함 3/3. Tripo 무료 잔액 조회 수단 없음. 유료 가능성 있는 대체 생성은 배제.
09:15 | 도구·검증 | dda2e7c | 컴파일 오류 0, 전체 3/3 | 다음은 실제 입력 봇
09:17 | 봇 | 실제 입력 장치를 가상 키보드·마우스로 대체하고 게임의 이동과 행동 함수는 공유. 순간 이동·수치 직접 대입은 제외 | 6d34a5b 4/4, 12초에 일반·가속 모두 10알 42점, 가속 재현. 오디오 스레드 일시 지연 경고 1개 | 다음은 기준선
Unity Test Framework가 자동으로 쓰는 기본 결과 XML을 로그에서 발견했다. 직접 다루는 모든 출력은 프로젝트 안으로 제한한다.
09:22 | 기준선 | c3fe5ea 5/5. 낮 102·235·431알, 두 밤 승리, 셋째 휴식. 1920×1080 편집기 100.63 FPS, 오류 0. 같은 자리 7장을 열어 확인. 다음은 저장.
검사 환경 — Unity 성능 패키지가 자동 생성하던 XML 경로를 검증 실행 동안만 프로젝트의 Evidence/test_results로 돌렸다. 기존 시스템 파일은 열거나 삭제하지 않았다.
09:26 | 저장과 이어하기 | 첫날·매일 아침·시대 전환·종료 저장, 밤은 그날 아침 복구. 독립 JSON과 직전 백업을 선택하고 PlayerPrefs는 제외. 손상·구판·장면 교체 검사 및 화면 3장 확인 | 16/16 a82dc91 | 다음은 시대마다 다른 농사
09:30 | 시대마다 다른 농사 | 맨손부터 전 구역 경작까지, 마지막 수확은 새 입력. 무입력 자동수확 제외. 같은 9칸·108초, 45→153→324→600→855→1449→3240알. 최소 증가 42.5%, 알/입력 매번 증가. 작물 기본량 5·9·7·12·11·13·15에서 5·9·12·15·19·23·30으로 조정. | 20/20 c292a2c | 다음은 전투에 선택지
09:39 | 전투 첫 검증 실패 | 첫 160판에서 일부 밤 38.1초, 약탈자 상대 시간 단축 22.2%로 미달. 남은 초 누적값에 배정밀도를 쓰고 두 봇 모두 시야 확보를 위해 옆걸음·뒷걸음을 치도록 수정. 판정선 38초와 30%는 그대로.
09:44 | 전투 두 번째 검증 실패 | 밤 38초 이내. 약탈자 처리 77/80, 기본 80/80. 추적 결과 멧돼지가 우회 후 느릅나무 안으로 진입. 복귀 때 전체 연결 칸과 통과 폭을 검사하도록 고침. 마지막 검증 시작.
09:49 | 전투에 선택지 | 세 번째 측정 160판, 처치 시간 63.3~95.5% 감소. 38초 이내. Blender 14개와 화면 8장 확인. 모아치기와 약점 위주였고 받아치기는 별도 검사. 측정에서 미처치 적은 38초로 반영. | 23/23 c149f47 | 다음은 수확이 선택으로 이어짐
09:55 | 수확이 선택으로 이어짐 | 밤 생존 보상 3개 중 1개를 선택. 6일 주기로 같은 기술 대신 4알. 세 갈래 6일 모두 생존. 농사 7,259알, 나머지 각각 5,173알. 중복 필드명 수정 후 검증. | 43/43 4506027 | 다음은 시대가 바뀌면 세상이 바뀜
10:05 | 시대가 바뀌면 세상이 바뀜 | 카메라 시야각 결함 수정, 두 번째 측정 최소 9.92%. 외벽·지붕과 하늘빛을 조정한 세 번째 측정 61.12~83.35%. 4초·건너뛰기와 새 기술 안내. 밝기와 테마 선호도는 사람 확인. | 46/46 8566098 | 다음은 미래 시대 이후의 목표
10:09 | 미래 시대 이후의 목표 | 제목부터 정상 입력 150회로 두 밤, 635알, 마지막 12기 처치. 연속 생존 최고 기록을 선택하고 누적 패배 후 밤도 포함하는 기록은 제외. 엔딩 뒤 기존 HUD 잔상이 보여 편의 항목에서 정리 예정. | 48/48 12128f9 | 다음은 처음 하는 사람도 헤매지 않음
10:17 | 처음 하는 사람도 헤매지 않음 | 대상의 위치와 다음 손동작을 안내. 자동 진행은 제외. Esc 메뉴와 다시 열기, 1920·1280 각각 7장 잘림·겹침 없음. 실제 엔딩 재확인, 전투 잔상 해소. | 53/53 7c56f77 | 다음은 안 죽고 잘 돈다
10:28 | 안정성 첫 검증 실패 | 30일 연속과 10회 재진입 각각 오류 0, 메모리 +4.68%, +0.59%. 숨긴 창에서 GPU 출력 없이 3,657 FPS로 잡히고 캡처 실패. 첫 측정은 폐기하고 게임 창을 실제로 띄워 재측정.
10:33 | 안 죽고 잘 돈다 | 실제 창으로 120초, 전체 106.95 FPS, 하위 1% 50.81. 플레이 오류 0, 컴파일 경고 0, 빌드 생성 설정 6개 원복. 실행 전 장치 메시지 2개는 별도 검토, 음성 단자 없음. 오류로 집계하는 범위는 Unity의 Error·Exception·Assert와 120초 동안의 로그. | 56/56 90eaf27 | 다음은 겉모습과 움직임
10:39 | 겉모습과 움직임 | 기존 모델의 보행 속도 오차 실전 최대 10.054%, 팔 벌림 0. 교체 막힘은 유지. 관절과 재질 사진 네 쌍은 사람 확인 대기. | 58/58 0e4555b | 다음은 시대별 농장 풍경
10:46 | 시대별 농장 풍경 | Blender 63개, 시대마다 9종. 숲은 두고 작업장·먼 풍경 교체. 새 밭에 걸친 그루터기와 뜬 국자를 숨겼다. 18쌍 64.65~89.29%. 색감과 배치 선호는 사람 확인 대기. | 60/60 4e05298 | 다음은 소리
10:51 | 소리 첫 검증 실패 | 60/61. 첫 낮 배경음 검사에서 재생 표시만 켜지고 재생 지점 0, DSP 시계 정지. 물리 출력 단자가 없어 Unity 오프라인 렌더러에서 실제 샘플을 읽는 방식으로 전환.
10:52 | 소리 진단 | AudioRenderer로 PCM 최고 절댓값 0.0496을 얻었으나 정지 때 FMOD 출력 복귀 오류. Unity 오디오 구성값을 유지한 채 재초기화해 시계와 일반 재생 복구를 확인했다. 시계가 멎으면 1회만 복구하고 빈 클립을 다시 만든다.
10:55 | 소리 | 두 번째 검증에서 사건별 재생 커서와 음원 18개 확인, 낮·밤·새벽 배경음 전환. 기존 합성음 재사용, 새 종소리와 효과음은 임시 자산. 물리 출력은 확인 불가. | 61/61 ced0a9b | 다음은 균형 측정표
11:06 | 균형 첫 검증 실패 | rates1 61/62. 첫 엔딩 276.2초, 무행동 0/22, 전체 29/30으로 95% 초과. 네 정책 첫 자료를 Evidence/balance/first에 보존. 낮·밤과 엔딩 전 전투는 유지하고 끝없는 밤 증가폭만 9.5%에서 13%로 조정.
11:15 | 균형 측정표 | 다시 120일. 전체 25/30(83.33%), 무행동 0/22, 최대 철기 23.53%, 엔딩 276.20초. 26~30일에 4패. 사람 취향은 확인 대기. | 62/62 3696537 | 다음은 도전 과제 20개
11:20 | 도전 과제 20개 | J 목록과 일회 알림. 도전 기록은 새 농장에도 이어지도록 선택. Steam 연동 없음. | 63/63 9c0f056 | 다음은 통계 화면
11:23 | 통계 첫 화면 검사 실패 | 64/64였으나 보상 직후 통계를 열면 뒤에 선택지가 남았다. 보상 메뉴를 먼저 닫고 두 화면이 겹치지 않는지도 검사에 추가.
11:26 | 통계 화면 | 농장별 누적 통계를 K로 열고 새 농장에서 초기화. 보상 직후 화면 재확인. 수확 112알, 방어 1회, 처치 5기. | 64/64 ada0e9b | 다음은 날씨 두 가지
11:33 | 날씨 첫 검증 | 66/66 후 기존 갈래 측정을 새로 돌리자 대습격 엔딩에서 선택 전 번호 -1 기록. 보상 적용은 다음 날 정상. 최초 자료 rewards-before-continue.csv 보존. 엔딩과 선택 종료를 기다리고 18개 번호까지 대조.
11:37 | 날씨 두 가지 | 3일 주기 맑음·산들바람(+1알)·이슬비(덮은 땅에 물). 불이익과 자동 수확은 제외. 두 화면 열람. 18개 선택 번호 일치. 6일 총 7,341알·5,238알·5,238알. | 66/66 228066c | 다음은 조작 키 바꾸기
11:42 | 조작 키 바꾸기 | Esc → 조작 키 → Enter에서 키 변경. 중복 거절·취소·초기화와 메시지, 새 장면에서 이동과 도움말 입력 검증. 확인·뒤로·메뉴 방향키와 마우스는 고정. | 67/67 8838dd8 | 다음은 게임패드 지원
11:47 | 패드 첫 검증 | gamepad 68/69. 시설·회피·모아치기·보상 성공. 200프레임 검사 전체가 3.42초라 맨손 6.6초를 채우지 못했다. 작업 시간과 프레임 수는 유지하고 검사 시각을 프레임당 0.05초로 고정.
11:51 | 게임패드 지원 | 기존 입력 체계에서 스틱·트리거·LB 조합을 쓰고 화면도 전환. 긴 패드 키 설명이 넘쳐 안내 폭 수정 후 4장 확인. 가상 패드로 검증, 물리 기기 감각은 사람 확인. | 69/69 ed80788 | 다음은 마지막 깐깐한 재검사
11:59 | 재검사 1~3 | strictStart 69/69. Proof 22개 결과와 커밋 일치. 새 빌드 120.01초 108.05/52.83 FPS, 실행 전 두 장치 진단은 동일. 자동 설정 6개 원복. usage-first 30,378프레임, 대습격과 끝없는 밤 17연승, 22밤 후 첫 패배. 청동기 수확 및 막기·받아치기 소리가 관측되지 않아 3개 통과 취소. 9번 4·5 후 5번으로 복귀.
12:12 | 재검사 4·5 | 쇠촉·회전·도전 과제·통계·날씨 각각 한 줄만 바꿨을 때 지정한 검사 1개만 실패, 68개 성공. 5회 모두 바이트 복원. XML과 JSON 각 69개, 건너뛰기 0개. 시작 대비 git blob 및 SHA-256 일치. 9.6에 따라 농사부터 재검사.
12:19 | 농사 재검증 도중 회귀 | cropProof 68/70, 농사 일곱 시대는 통과했지만 SameInputBotReplaysAndMatchesNormalSpeed와 TrueCampaignFromTitleToLastRaid에서 입력 0. Unity foreground false, editor focus도 OS가 거절. 가상 장치 연결 중 메모리에서만 백그라운드 이벤트를 허용하고 원복하기로 함. 수치 변경 없음. 두 번째 실전도 막기·받아치기 0, 다음 전투 검증 전 관찰.
12:21 | 봇 두 번째 실패 | pilotRestore 56/71. InputManager.settings가 HideAndDontSave 상태의 원본을 즉시 삭제해 다음 연결부터 MissingReferenceException. 마지막 방법으로 소유권을 바꾸는 동안만 임시 원본을 보존하고 마친 뒤 참조와 표시 플래그 모두 비교.
12:24 | 봇·농사 재검증 | 71/71 f2a1c13. 포커스 없는 편집기에서도 일반과 가속 각 10알·7입력, 임시 설정 원복. 새 엔딩 2일 661알 149입력. 농사 재생에서 나무 1그루와 시대별 파종→수확 모두 관측. 다음 전투.
14:58 | 전투 실전 | 72/72 6de06c7. 가상 패드 시야가 늑대를 따라가지 못해 마우스로 추적. 막기 1, 받아치기 1, 방패 파괴 3. 12:31 검증 완료 뒤 14:57 재개 시 편집기 종료 확인. 동일 버전으로 다시 열고 30초 후 첫 재접속 성공, 오류 0. 다음은 소리.
15:01 | 소리 실전 | 73/73 786d44e. 18종 재생과 낮·밤 배경음 재생 지점 변화. 접속 복구 직후 검사 전 콘솔 수치 1, 컴파일 오류 없음, 종료 오류·경고 0. 실제 스피커는 사람 확인. 다음은 마지막 재검사.
15:41 | 마지막 깐깐한 재검사 | 3ccf13e strictRestart·strictFinal 73/73, 건너뜀·오류·경고 0. 증거 27건 대조. 한 판 30,434프레임에서 시대별 수확·막기와 받아치기·소리 18종까지 사용. 고장 5건은 각 72/73으로 지정한 1건만 실패 후 원본 해시 복구. 목표 원문 동일.
15:41 | 재측정 | 120일 네 정책 재실행, 전체 25/30승. 메모리 +8.19%·+0.89%. 화면 18쌍 재계산. 셋째 날 아침의 휴식 예정과 엔딩 뒤 실제 습격이 달라 밤에 다시 관측해 승리 확인. 최종 낮 평균 649.33알, 편집기 88.46 FPS. 실행판 108.05 FPS와 장치 진단 2건은 별도 기록.
15:41 | 화면 | 두 해상도 14장과 엔딩 점검. 추가 요청에 맞춰 실전 농기구·작물 사진 14장 대조. 다섯 시대안은 자료로 검토하고 이번 검증의 일곱 시대는 유지했다. 기본 손잡이와 자세가 비슷한 점은 사람 확인 대기.
15:41 | 남은 작업 전부 막힘 | Tripo 잔액·가격 연결 없음. 크레딧 사용 0, 결제 0. 목표 미달로 중단하고 MORNING_REPORT.md에 증거 및 제약 기록. 편집기 Play 종료, 자동 틱 해제. 원격 전송 없음.
