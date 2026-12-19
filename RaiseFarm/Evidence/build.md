# Windows 64비트 · 실행 및 내구성 검사

[실행 파일](../Builds/Windows/RaiseFarm.exe)과 동봉한 데이터 폴더를 함께 사용한다. HearthWatch만 명시해 로컬 빌드. 재현은 프로젝트 루트에서 `./Evidence/Release.ps1 -Run visible`. 이 측정은 해당 PC의 AMD Radeon 760M Graphics 기준이다.

| 빌드 | 출력 | 초 | 프레임 | 평균 FPS | 가장 느린 1% FPS | 최대 ms | 게임 오류 | 로그 경보 |
|---|---|---:|---:|---:|---:|---:|---:|---:|
| visible | 1920×1080 | 120.006 | 12834 | 106.95 | 50.81 | 219.87 | 0 | 2 |

시간 가속 없이 첫날 아침부터 실제 입력 Full 225, 렌더 배율 1.00 · 매 1프레임 렌더링 · 수직동기 끔. 입력 87회, 총 수확 136알. 가장 느린 129프레임의 소요 시간 합으로 해당 프레임 수를 나눴다. 원본은 build/frames.csv, release.csv, visible-meter.json과 visible-player.txt. 빌드 Succeeded, 227135192바이트, 전체 오류 0, 경고 0. 빌드 ID 813f02008fcf47f7b75dde15b7124242.

측정 구간의 Unity Error·Assert·Exception은 0건. 원본 로그의 문구 검색은 검토 대상으로 2건을 반환해 Release.ps1이 재검토를 요구했다. 둘 다 MonoManager와 첫 장면이 시작되기 전이다. D3D12 진단 큐 인터페이스 조회 불가, FMOD 오디오 장치 초기화 불가로 소프트웨어 출력 전환. Windows에서 확인된 오디오 단자는 마이크뿐이었다. 스피커 출력 확인 불가. 시작 시 장치 관련 실패까지 0이라고 볼 수 없다. 첫 시도에서 숨긴 창은 캡처에 실패해 폐기했다. 재측정은 표시된 게임 창에서 실제 12834프레임을 그렸다. 마지막 프레임은 build/release.png.

## 게임 시간으로 30일씩 두 번

Unity 편집기에서 Full 225가 실제 입력. 첫 아침과 이후 매일 아침 GC 후 Profiler.GetTotalAllocatedMemoryLong으로 측정한 Unity 할당량 기준. 운영체제 작업 집합과 다르다. 매 프레임 식량, 체력, 점수, 남은 시간, 플레이어와 적의 위치, 시선과 진행도를 확인했다. 2차는 사흘에 한 번 SaveNow 후 장면을 교체하고 이어하기. Endurance.cs와 build/days0.csv, days1.csv.

| 회 | 밤 | 불러오기 | 시작 MiB | 최대 MiB | 마지막 MiB | 증감 | 오류 | 이상 수치 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| 1 | 30 | 0 | 456.54 | 481.87 | 477.90 | 4.68% | 0 | 0 |
| 2 | 30 | 10 | 457.03 | 478.76 | 459.75 | 0.59% | 0 | 0 |

LiveFarm.WindowsReleaseRunsTwoMinutesAtFullHD가 원본 프레임으로 재계산. ThirtyDaysBothWithAndWithoutTenReloads가 날짜별 출력과 상한을 대조. EveryReferenceAndShaderSurvivesAllAges가 장면 전체와 적 프리팹, 시대별 자료와 셰이더를 검사한다. test_results/references.txt에 검사량을 남긴다.
