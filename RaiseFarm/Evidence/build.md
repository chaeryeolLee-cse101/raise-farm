# Windows 64비트 실행과 내구성 검사

[RaiseFarm.exe](../Builds/Windows/RaiseFarm.exe)를 원래 폴더에서 실행한다. 옆의 데이터 폴더와 DLL도 필요하다. Unity 6000.3.30f1에서 HearthWatch 장면을 명시했다. 빌드 시점 ed80788 이후 실행 파일에 포함되는 게임 코드는 바뀌지 않았다. 봇의 포커스 복구 코드는 편집기 전용이다.

| 빌드 | 출력 | 초 | 프레임 | 평균 FPS | 하위 1% FPS | 가장 긴 프레임 | 게임 오류 | 시작 진단 |
|---|---|---:|---:|---:|---:|---:|---:|---:|
| 이전 visible | 1920×1080 | 120.006 | 12,834 | 106.95 | 50.81 | 219.87 ms | 0 | 2 |
| 최종 final | 1920×1080 | 120.010 | 12967 | 108.05 | 52.83 | 134.92 ms | 0 | 2 |

AMD Radeon 760M Graphics에서 시간 가속 없이 Full 225를 돌렸다. 렌더 배율 1.00, 매 프레임 렌더링, 수직동기 끔. 87회 입력해 136알을 거뒀고 철기 첫 밤에 측정을 마쳤다. 가장 느린 130프레임의 소요 시간 합으로 해당 프레임 수를 나눴다. 이틀째 이후의 성능은 이 측정에 포함되지 않는다.

[빌드 결과](build/final-build.json) Succeeded, 235575656바이트, 오류 0, 경고 0. 빌드 ID 6cb20e1247104308a60e498082f47be8. [속도 원본](build/frames.csv) · [플레이 결과](build/release.csv) · [실행 파일 해시와 측정값](build/final-meter.json) · [플레이어 로그](build/final-player.txt) · [마지막 화면](build/release.png). 이전 수치는 [visible](build/visible-meter.json)과 90eaf27의 원본에 있다.

측정 구간의 Unity Error·Assert·Exception은 0건이다. Release.ps1이 시작 진단 두 건 때문에 재검토를 요구하며 종료 코드 1을 냈다. 둘 다 MonoManager 시작 전이다. D3D12 진단 큐를 읽지 못했고 FMOD가 오디오 출력 장치를 찾지 못해 무음 소프트웨어 출력으로 전환했다. 실행 초기화까지 모든 실패 문구가 사라진 상태는 아니다. 실제 스피커 출력은 미확인이다. 최초의 숨겨진 창은 캡처 실패로 폐기했고, 표는 실제로 창을 띄워 측정한 결과만 포함한다.

## 게임 시간 30일씩 두 번

[Endurance.cs](Endurance.cs)가 Full 225로 매 프레임 플레이어와 적의 위치, 점수, 시간, 체력, 식량과 진행률을 확인한다. 첫날부터 매일 아침 가비지 수집 후 Unity 할당량을 Profiler.GetTotalAllocatedMemoryLong으로 측정한다. 두 번째 판은 사흘마다 장면을 다시 열어 저장한 농장을 불러온다.

| 판 | 밤 | 불러오기 | 시작 MiB | 최대 MiB | 마지막 MiB | 증감 | 오류 | 이상 수치 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| [1](build/days0.csv) | 30 | 0 | 457.56 | 498.06 | 495.04 | 8.19% | 0 | 0 |
| [2](build/days1.csv) | 30 | 10 | 458.10 | 495.02 | 462.17 | 0.89% | 0 | 0 |

WindowsReleaseRunsTwoMinutesAtFullHD가 원본 프레임으로 재계산한다. ThirtyDaysBothWithAndWithoutTenReloads는 날짜별 기록을 대조한다. EveryReferenceAndShaderSurvivesAllAges는 [장면과 적, 시대별 셰이더와 참조](test_results/references.txt)를 검사한다.
