# 해안 농장 · 벌목과 밭일

이 PC에서는 `Builds/FieldContact/Windows/RaiseFarm.exe`를 실행한다. 이전 실행 파일과 저장 칸을 공유한다. 켜 둔 게임은 저장하고 닫은 다음 새 버전에서 **이어하기**를 고른다. 새 농장을 시작하면 이어 할 농장이 바뀐다. Unity에서 사용하는 시작 장면은 `Assets/RaiseFarm/Scenes/FiveSeasons.unity`다.

## 직접 해 볼 순서

1. 낮에 **3**으로 전투용 돌도끼를 들고 줄기를 친다. 날이 튕기고 벌목 도끼 안내가 나온다. 흠집과 벌목 횟수는 늘지 않는다.
2. **2**로 벌목 도끼를 든다. 왼쪽 버튼을 한 번 누르면 한 번, 누르고 있으면 계속 휘두른다. 휘두르다 시선을 옆으로 돌려 빗맞혀 본다. 이번에는 **A·D**로 움직이면서 같은 줄기의 다른 면을 맞힌다. 여섯 그루 중 어느 나무부터 베어도 된다. 다른 나무를 치고 돌아와도 이전 흠집이 남는다.
3. 한 그루에 다섯 번 맞히면 그 자리에 밭 한 칸과 통나무 세 개가 남는다. 캐릭터가 저절로 피하거나 시선을 돌리지 않는다. 통나무를 보고 **E**로 들어 올리고, 다시 **E**로 내려놓거나 왼쪽 버튼으로 던진다.
4. **1**로 농사 도구를 들고 익은 조를 보며 왼쪽 버튼을 길게 누른다. 한 손으로 줄기를 모으고 다른 손의 돌칼로 그 아래를 벤다. 완료 전에 놓으면 줄기가 돌아오고 곡식은 늘지 않는다. 청동 낫은 같은 줄의 익은 콩을 함께 거둔다.
5. 빈 밭을 보고 왼쪽 버튼을 길게 누른다. 막대기가 세 지점에서 **찍기 → 멈춤 → 밀기 → 뽑기**를 반복한다. 전체 작업은 1.74초에서 **1.08초**로 줄었다.
6. 집 벽을 비스듬히 보며 모서리를 드나든다. 옆걸음과 함께 좌우로 돌아본다. 자루가 긴 무기는 몸 쪽으로 세우고, 방패는 벽에 닿을 테두리 쪽을 당긴다. 벽에 바짝 붙을 때는 손과 도구가 화면 아래로 내려갈 수 있다.
7. 동쪽 해변의 바위 끝까지 걸어 본다. 낮은 단차는 **Space**로 넘는다. 바위에서 모래로 내려가 물가를 따라 걸어 본다.

## 플레이 장면

[Unity의 영상 기록 기능](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Media.MediaEncoder.html)으로 이 PC에 저장한 무음 녹화본은 `Builds/FieldContact/FieldContact.mp4`다. [입력과 결과](../Evidence/round/field/demo.csv)를 기록했다. 각 장면에서 시작 위치와 시대, 작물 상태를 준비한 다음 게임 입력을 재생했다. 검사용 농장은 개인 저장 파일과 분리했다. 1920×1080, 초당 36장, 총 811장이다.

| 영상 시작 | 동작 | 캡처 |
|---:|---|---|
| 0.00초 | 전투 도끼로 치기 | 타격 뒤 벌목 0회 |
| 1.50초 | 벌목 도끼를 휘두르며 시선 돌리기 | 빗맞힌 뒤 벌목 0회 |
| 3.19초 | 옆으로 돌며 다섯 번 맞히기 | [줄기에 닿는 날](../Evidence/round/field/swing.png) |
| 6.97초 | 한자리에서 통나무 들고 놓기 | [더미](../Evidence/round/field/pile.png) |
| 10.03초 | 돌칼로 조 수확 | [왼손으로 줄기 모으기](../Evidence/round/field/millet.png) |
| 11.75초 | 땅 파기 | [흙에 닿는 끝](../Evidence/round/field/dig.png) |
| 13.92초 | 낫으로 콩 수확 | [줄기 아래로 들어가는 날](../Evidence/round/field/beans.png) |
| 15.83초 | 집 모서리 지나기 | [이전](../Evidence/round/field/wall-before.png) · [같은 위치](../Evidence/round/field/wall-after.png) · [돌창](../Evidence/round/field/spear.png) |
| 19.36초 | 바위 위로 걸어서 수면까지 가기 | [이전](../Evidence/round/field/beach-before.png) · [같은 입력](../Evidence/round/field/beach-after.png) |

영상은 이동과 도구 동작을 보기 위한 것이다. 녹화 후 밭 개간 순서에 따른 낫의 범위와 긴 장비·방패의 모서리 동작을 추가로 수정했다. 이 경우의 결과는 아래의 별도 검사에 남겼다.

## 확인한 내용

| 구분 | 결과 |
|---|---|
| 벌목 | [시점을 돌리는 입력](../Evidence/round/field/swing.csv), 앞뒤와 양옆 타격, 빗나감, 빈 곳에서 시작해 줄기로 돌아와 맞히기를 확인했다. 조준점은 타격 순간에 보이는 줄기와 만나는 곳을 쓴다. 자루나 날 옆면이 스치는 것까지 맞힌 것으로 세지 않는다. 밤에도 휘두를 수 있고 밭 개간은 낮에 한다. |
| 나무에 바짝 붙어 치기 | 초당 60장으로 도끼마다 70장씩 확인했다. [이전](../Evidence/round/field/bark-before.csv)과 [수정 후](../Evidence/round/field/bark-after.csv)의 손목 최대 이동은 벌목용 35.55→4.96cm, 전투용 28.25→5.84cm였다. 나무 뒤로 도구 표본이 들어간 프레임은 37·36개에서 각각 0개로 줄었다. |
| 가지와 통나무 | 줄기 중심에서 54cm 이상 뻗은 가지의 최저 높이는 1.25m에서 2.81m로 올라갔다. 여섯 그루의 개간 순서와 통나무 18개를 저장·복원했다. 손에 들고 저장한 통나무는 다시 열면 중력으로 내려온다. 바다로 던진 통나무는 떠올라 해안으로 움직인다. |
| 수확 | 조와 콩에서 날이 손으로 쥔 줄기에 4.7cm 이내로 접근했다. 앞뒤로 번갈아 연 네 칸을 저장하고 다시 열었을 때 다른 줄까지 베던 문제를 재현했다. 개간한 순서로 묶던 부분을 고쳤다. [네 칸 중 같은 줄 두 칸만 휘고 콩 18알이 늘었다.](../Evidence/round/field/rows.txt) |
| 땅 파기 | 초당 30·60·120장에서 검사했다. [초당 60장으로 본 첫 타격](../Evidence/round/field/dig.csv)에서 끝이 세 프레임 같은 위치에 멈췄고 약 14.4cm를 밀고 빠졌다. |
| 집 모서리 | 막대기와 두 도끼로 같은 길을 이동했다. 1,032프레임에서 벽을 뚫은 프레임은 [10개](../Evidence/round/field/wall-before.csv)에서 [0개](../Evidence/round/field/wall-after.csv)로, 손목이 한 프레임에 이동한 최대 거리는 26.50cm에서 4.67cm로 줄었다. |
| 나머지 장비 | 추가 검사에서 [돌창이 한 프레임에 29.69도 회전하고, 청동 창과 방패가 각각 1·19프레임 벽과 겹쳤다.](../Evidence/round/field/weapons-before.csv) 반대쪽으로 더 크게 돌아볼 때는 활의 곡선이 걸렸다. 조정 후 [장비 8개를 440프레임씩 확인한 기록](../Evidence/round/field/equipment.csv)에서 도구가 벽 안으로 들어간 경우는 0건이었다. 손목 최대 이동은 4.92cm, 장비의 최대 회전은 9.11도 미만이었다. |
| 해변 | 같은 입력으로 동쪽 바위에서 0.52→7.26m, 남쪽 모래에서 0.93→5.81m 이동했다. 바위는 수면 위에 드러난 부분으로 판정했고, 땅이 수면보다 약 10cm 아래로 내려가면 멈추게 했다. 북쪽 바위, 점프, 밤에 회피한 뒤 육지로 돌아오기까지 검사했다. |

### 자동 검사와 빌드

[전체 검사](../Evidence/test_results/Contact04.json) **114개가 모두 통과했다.** [편집기 3개](../Evidence/test_results/Contact04-EditMode.xml)와 [플레이 111개](../Evidence/test_results/Contact04-PlayMode.xml)이고 실패와 생략은 없었다. [컴파일](../Evidence/test_results/Contact04-compile.json)과 [콘솔](../Evidence/test_results/Contact04-console.json)에 오류와 경고가 없었다. 숲 소품 검사에서 렌더러 115개를 확인했고 누락은 없었다.

기존 104개를 유지하고 10개를 추가했다. 처음 [112개](../Evidence/test_results/Contact01.json)가 통과한 뒤 밭을 여는 순서에 따라 낫이 다른 줄을 베는 문제를 찾았다. 저장 후 같은 줄을 거두는 검사를 더해 [113개](../Evidence/test_results/Contact02.json)가 통과했다. 이후 집 모서리에서 대조한 장비를 여덟 개로 늘리고 반대 방향으로 몸을 돌리는 동작도 검사했다.

이때 [기존 창 투척 검사 3개가 실패했다.](../Evidence/test_results/Contact03.json) 적을 맞히고 떨어진 창의 두꺼운 돌날이 30·60·120Hz에서 바닥 아래로 2.32~2.38mm 파고들었다. [양 끝 높이만으로 보정한 시도](../Evidence/test_results/ContactRest-PlayMode.xml)에서는 두 건이 남았다. 뾰족한 끝과 두꺼운 돌날 아래의 지면 높이가 달랐다. 창을 여덟 구간으로 나누고, 각 구간에서 가장 낮은 부분 바로 아래의 높이에 맞췄다. [같은 세 가지 검사](../Evidence/test_results/ContactSurface-PlayMode.xml)에서 기존 2mm 허용 기준을 그대로 사용했다.

[Windows 빌드](../Evidence/round/field/builds.csv)와 [배포 파일 176개](../Evidence/round/field/windows.csv)를 확인했다. 최종 실행 파일은 이 PC의 내장 그래픽에 맞춰 Direct3D 11로 빌드했다. 프로젝트의 그래픽 API 기본 설정은 유지했다.

### Windows 실행 성능

Radeon 760M에서 1920×1080, Mobile 품질, 배율 100%, 초당 72장 제한으로 실행했다. 청동 시대 18일째 밤에 적 12명 중 최소 11명이 시야에 들었다. 12초 예열 후 60초의 모든 프레임을 셌다. 숨긴 창에서 카메라와 화면 글자를 매 프레임 렌더링했다. 모니터로 전송하는 시간은 포함하지 않았다.

| 실행과 원본 기록 | 그린 프레임 수 | 평균 FPS | 순간 최저 FPS | 가장 느린 1초 FPS | 33.33ms 초과 | 평균 60·최저 30 |
|---|---:|---:|---:|---:|---:|---|
| [조작 수정본 1차](../Evidence/round/field/Perf_Contact01/night.csv) | 4,293 | 71.55 | 15.56 | 61.694 | [6개](../Evidence/round/field/Perf_Contact01/frames.csv) | 최저 미달 |
| [같은 빌드와 프로세스 기록](../Evidence/round/field/Perf_ContactCounters/night.csv) | 4,313 | 71.87 | 40.76 | 69.474 | [0개](../Evidence/round/field/Perf_ContactCounters/frames.csv) | 통과 |
| [같은 빌드의 배포 폴더](../Evidence/round/field/Perf_ContactRelease/night.csv) | 4,307 | 71.78 | 14.96 | 66.891 | [3개](../Evidence/round/field/Perf_ContactRelease/frames.csv) | 최저 미달 |
| [최종 배포 폴더](../Evidence/round/field/Perf_ContactFinal/night.csv) | 4,294 | 71.55 | 10.80 | 59.805 | [4개](../Evidence/round/field/Perf_ContactFinal/frames.csv) | 최저 미달 |

첫 빌드에서는 세 번 중 한 번만 최저 기준을 넘었다. 첫 측정은 18초대와 40초대에서 총 6프레임이 길어졌다. 같은 빌드를 배포 폴더에서 돌렸을 때는 25.101초, 25.146초, 42.110초에 세 번 지연됐다. 이때 가장 긴 프레임은 66.84ms였다.

낫으로 수확하는 범위, 벽 옆에서 장비를 드는 자세, 투척한 창이 바닥에 닿는 높이를 고친 뒤 새 빌드를 한 번 더 검사했다. **최종 측정도 순간 최저 30FPS 조건을 충족하지 못했다.** 가장 긴 프레임은 92.56ms였다. 측정을 시작하고 1.274초, 37.023초, 37.126초, 37.348초에 33.33ms를 넘었다. [프로세스 사용량](../Evidence/round/field/Perf_ContactFinal/host.csv)은 약 0.2초 간격으로 기록해서 개별 프레임이 늦어진 원인은 특정할 수 없었다.

## 남은 차이와 저장 시 주의할 점

- 집 한 곳의 정해진 경로와 여러 곳의 바닷가에서 확인했다. 다른 물체와 접근 각도에 따라 차이가 남을 수 있다. 높은 바위와 가파른 면에서는 점프해도 오르지 못할 수 있다. 수영은 추가하지 않았다.
- 이전 농장의 목재 수량을 유지한다. 새로 벤 나무부터 위치와 통나무를 기록한다. 이전 버전으로 새 저장을 덮어쓰면 그 항목을 잃을 수 있다.
- 단독 수확 검사 중 Unity가 프로젝트 밖에 원래 있던 `%USERPROFILE%/AppData/LocalLow/DefaultCompany/RaiseFarm/TestResults.xml`을 갱신했다. 파일을 삭제하지 않았다. 전체 검사 기록은 프로젝트 안에 저장했다.
- 이 저장소에는 게임 소스와 검사 기록을 올렸다. 외부 에셋 원본, 개인 저장 파일, Windows 실행 파일과 녹화 원본은 제외했다.
