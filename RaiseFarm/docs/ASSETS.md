# 외부 에셋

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
