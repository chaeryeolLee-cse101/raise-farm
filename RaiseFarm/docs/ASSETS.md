# 외부 에셋

## 다섯 시대의 해안 농장

- 절벽에는 Poly Haven의 [Rock Face](https://polyhaven.com/a/rock_face)를 썼다. Greg Zaal이 촬영하고 Dario Barresi가 가공한 [CC0](https://polyhaven.com/license) 자료다. 1K JPEG 원본 `rock_face_diff_1k.jpg`와 `rock_face_nor_gl_1k.jpg`는 `Assets/ThirdParty/PolyHaven/`에 `rock_face_Diffuse.jpg`와 `rock_face_nor_gl.jpg`로 보관한다. 다른 PC에서 복원할 때는 이 폴더의 원본과 .meta를 함께 복사한다. 외부 자료는 공개 저장소에서 제외한다.
- 농장 바닥은 기존 Forest Floor와 Mossy Rock을 사용한다. 절벽, 먼 산, 하늘, 들풀, 바다와 네 가지 깃발은 이 프로젝트에서 제작했다. 깃발의 천과 받침은 Blender 4.5에서 만들고 문양은 Unity에서 천의 좌표에 맞춰 그린다.
- 동쪽 해변은 모래 지형과 수면이 같은 해안선을 참조한다. `Ocean.shader`가 시간에 따라 파도, 흰 거품, 수면의 반짝임을 그린다.
- `Assets/RaiseFarm/Audio/PassWind.wav`는 Sound로 만든 협곡 바람 환경음이다. 19초 원본에서 양 끝 1초를 겹쳐 18초로 만들었다. 효과음 음량에 따라 조절된다.
- `Assets/RaiseFarm/Audio/Shorebreak.wav`는 Sound로 만든 파도 소리다. 17초 분량의 양 끝을 1초 겹쳐 반복한다. 물가에 고정한 입체 음원이라 해변으로 걸어갈수록 크게 들리고 효과음 설정을 따른다.

- 나무 여섯 그루는 Blender에서 직접 만든 줄기와 잎을 사용한다. 각 나무의 밑동과 벌목 지점은 기존 장면의 것을 유지한다. 바위에는 실제 표면 모양의 충돌체를 붙인다. 개울 자갈은 원본을 복제한 뒤 새 땅의 높이에 맞춰 놓는다.

해안 농장을 다시 만들려면 Unity에서 프로젝트를 연 상태로 프로젝트 폴더에서 Blender 명령 두 개를 실행한다. 저장한 FiveSeasons 장면을 Unity 편집 모드로 연 뒤 마지막 명령을 실행한다. 생성한 지형과 표식이 갱신되고 장면을 저장하므로 수동 편집은 먼저 따로 보존한다.

```powershell
blender --background --factory-startup --python-exit-code 1 --python Assets/RaiseFarm/ArtSource~/PassMarkers.py -- Temp/BasinWaymarks
blender --background --factory-startup --python-exit-code 1 --python Assets/RaiseFarm/ArtSource~/CoastalTrees.py -- Temp/BasinWaymarks
unity command script eval --caller plugin --skill unity-pipeline -- --file Assets/RaiseFarm/ArtSource~/BuildBasin.cs --timeout 70000
```

## ForestClearing 숲 재질

2026-12-16에 사용자 동의를 받고 Poly Haven의 1K JPEG 색상 및 OpenGL 노멀 맵을 가져왔다. 모두 [CC0 1.0](https://polyhaven.com/license)이다. 원본 파일은 `Assets/ThirdParty/PolyHaven/`에 보관한다.

| 이름과 출처 | 파일 접두어 | 적용 |
| --- | --- | --- |
| [Bark Brown 01](https://polyhaven.com/a/bark_brown_01) | bark_brown_01 | 느릅나무 껍질 |
| [Forest Floor](https://polyhaven.com/a/forest_floor) | forest_floor | 숲 바닥의 흙과 낙엽 |
| [Mossy Rock](https://polyhaven.com/a/mossy_rock) | mossy_rock | 개울과 숲의 바위 |

각 재질에 `_Diffuse.jpg`와 `_nor_gl.jpg`를 사용한다. 공개 저장소에 올리지 않는다.

## ForestClearing 1인칭 손과 팔

2026-12-16에 para의 [fps arms (rigged only)](https://lpc.opengameart.org/content/fps-arms-rigged-only)를 가져왔다. OpenGameArt 배포본은 [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/)이며 원형 메시와 피부 텍스처의 출처는 MakeHuman이다. `Assets/ThirdParty/ParaFPSArms/`에 기본 자세의 `FPS ARMS RIG 1.fbx`와 `new_diff.png`만 가져왔다. 동작 예제와 Blender 파일은 사용하지 않았다.

편집기에서 `ForestWorkshop.FitForager()`를 실행하면 소매 안에 가려지는 부분을 제외한 `Forager hands.asset` 메시를 같은 폴더에 만든다. 장면에는 원본 뼈와 파생 메시를 연결했다. 손가락 관절 동작과 옷, 손목 가죽띠는 프로젝트에서 따로 만들었다. 원본과 파생 파일은 저장소에서 제외한다.
