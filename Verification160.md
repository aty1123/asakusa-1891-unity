# 아사쿠사선 1.6.0 · 제작 기록과 검증 범위

## 출처

[게이큐 전동차 소개](https://www.keikyu.co.jp/ride/train/)와 [핸드북](https://www.keikyu.co.jp/company/pdf/handbook2021-2022_P019-042.pdf), [1차 갱신차 실내 참고 사진](https://style.design-the-sight.com/?p=13076), [교통국 승강장 자료](https://www.kotsu.metro.tokyo.jp/initiatives/safety/measures_safety/subway/home/)를 참고했다. 갱신 전 초기형의 실측 도면과 동일하다고 볼 수 없다. 제공된 RailSim 모델, 역별 선형과 원본 녹음의 목록은 기존 문서를 유지했다.

[오시아게 평일 시간표](https://www.kotsu.metro.tokyo.jp/subway/timetable/asakusa/A20SD.html)와 [니시마고메 평일 시간표](https://www.kotsu.metro.tokyo.jp/subway/timetable/asakusa/A01ND.html)에서 시작해 도쿄도 교통국의 2026년 11월 24일 개정 역별 분 단위 시간을 사용했다. 남행은 05시 33분 오시아게 출발, 06시 10분 니시마고메 도착을 기준으로 삼았다. [종착 시간 교차 확인](https://www.jorudan.co.jp/time/to/%E6%8A%BC%E4%B8%8A_%E8%A5%BF%E9%A6%AC%E8%BE%BC/?r=%E9%83%BD%E5%96%B6%E6%B5%85%E8%8D%89%E7%B7%9A)

| 역 | 남행 기준 시각 | 평일 자료 |
|---|---|---|
| A20 押上 | 05:33 | [시각표](https://www.kotsu.metro.tokyo.jp/subway/timetable/asakusa/A20SD.html) |
| A19 本所吾妻橋 | 05:34 | [시각표](https://www.kotsu.metro.tokyo.jp/subway/timetable/asakusa/A19SD.html) |
| A18 浅草 | 05:36 | [시각표](https://www.kotsu.metro.tokyo.jp/subway/timetable/asakusa/A18SD.html) |
| A17 蔵前 | 05:38 | [시각표](https://www.kotsu.metro.tokyo.jp/subway/timetable/asakusa/A17SD.html) |
| A16 浅草橋 | 05:40 | [시각표](https://www.kotsu.metro.tokyo.jp/subway/timetable/asakusa/A16SD.html) |
| A15 東日本橋 | 05:41 | [시각표](https://www.kotsu.metro.tokyo.jp/subway/timetable/asakusa/A15SD.html) |
| A14 人形町 | 05:43 | [시각표](https://www.kotsu.metro.tokyo.jp/subway/timetable/asakusa/A14SD.html) |
| A13 日本橋 | 05:45 | [시각표](https://www.kotsu.metro.tokyo.jp/subway/timetable/asakusa/A13SD.html) |
| A12 宝町 | 05:47 | [시각표](https://www.kotsu.metro.tokyo.jp/subway/timetable/asakusa/A12SD.html) |
| A11 東銀座 | 05:49 | [시각표](https://www.kotsu.metro.tokyo.jp/subway/timetable/asakusa/A11SD.html) |
| A10 新橋 | 05:51 | [시각표](https://www.kotsu.metro.tokyo.jp/subway/timetable/asakusa/A10SD.html) |
| A09 大門 | 05:53 | [시각표](https://www.kotsu.metro.tokyo.jp/subway/timetable/asakusa/A09SD.html) |
| A08 三田 | 05:55 | [시각표](https://www.kotsu.metro.tokyo.jp/subway/timetable/asakusa/A08SD.html) |
| A07 泉岳寺 | 05:58 | [시각표](https://www.kotsu.metro.tokyo.jp/subway/timetable/asakusa/A07SD.html) |
| A06 高輪台 | 06:00 | [시각표](https://www.kotsu.metro.tokyo.jp/subway/timetable/asakusa/A06SD.html) |
| A05 五反田 | 06:02 | [시각표](https://www.kotsu.metro.tokyo.jp/subway/timetable/asakusa/A05SD.html) |
| A04 戸越 | 06:05 | [시각표](https://www.kotsu.metro.tokyo.jp/subway/timetable/asakusa/A04SD.html) |
| A03 中延 | 06:07 | [시각표](https://www.kotsu.metro.tokyo.jp/subway/timetable/asakusa/A03SD.html) |
| A02 馬込 | 06:08 | [시각표](https://www.kotsu.metro.tokyo.jp/subway/timetable/asakusa/A02SD.html) |
| A01 西馬込 | 06:10 | 종착 시각 교차 확인 |

북행 8개 운행의 역별 발차 분과 센가쿠지 단축 운행을 참고했다. 실제 운용 차량, 도착 초, 회차, 교행 시각은 미확인이다. 열차가 물리적으로 이동할 시간을 확보하기 위해 북행은 최소 운전 시간을 적용한다. 실제 관제와 연결되지 않으며, 인접 신호의 선행 열차 점유, 운전 제한, 정차 시간, 신호 거리와 방향은 게임용이다. 상행과 하행의 운행 차량을 하나씩만 근접 표시한다.

## 외부 표면과 소품

[Poly Haven의 CC0 에셋](https://polyhaven.com/license)만 별도로 도입했다. 이 표에 있는 모델은 해당 제품의 실제 일본 철도 납품 사양을 뜻하지 않는다. 기존 RailSim 차량, 다른 원자료와 사용자 제공 녹음에 CC0를 적용하지 않는다.

| 모델 또는 재질 | 제작자 | 적용 |
|---|---|---|
| [Concrete Wall 004](https://polyhaven.com/a/concrete_wall_004) | Dario Barresi, Charlotte Baglioni | 기둥 |
| [Gravel Floor 02](https://polyhaven.com/a/gravel_floor_02) | Jenelle van Heerden, Dimitrios Savva | 자갈 |
| [Concrete Slab Wall](https://polyhaven.com/a/concrete_slab_wall) | Dimitrios Savva | 터널벽 |
| [Grey Tiles](https://polyhaven.com/a/grey_tiles) | Amal Kumar | 바닥 |
| [Long White Tiles](https://polyhaven.com/a/long_white_tiles) | Jenelle van Heerden, Sergej Majboroda | 벽타일 |
| [Metal Plate 02](https://polyhaven.com/a/metal_plate_02) | Rob Tuytel | 금속 |
| [Denim Fabric](https://polyhaven.com/a/denim_fabric) | Rob Tuytel | 직물 |
| [Rough Concrete](https://polyhaven.com/a/rough_concrete) | Dimitrios Savva | 콘크리트 |
| [Industrial Wall Lamp](https://polyhaven.com/a/industrial_wall_lamp) | Kuutti Siitonen | 터널등 |
| [Security Camera 01](https://polyhaven.com/a/security_camera_01) | Alexander Otterbeck, Yann Kervran | 승강장카메라 |
| [Metal Toolbox](https://polyhaven.com/a/metal_toolbox) | Mateusz Sadek | 공구함 |
| [Signal Flashlight](https://polyhaven.com/a/signal_flashlight) | Jiří Ptáček | 승무원손전등 |

스캔 재질 원본은 각 2K다. 색상, OpenGL 노멀, AO·거칠기·변위 데이터로 패킹한 8192×4096 아틀라스 3장을 쓴다. 소품은 1K PBR 및 별도 메시다. 역명판은 4096×4096 아틀라스의 일부다. 도장용 클리어 코트, 미세 플레이크, 금속의 시선 방향별 반사 근사, 근거리 시차 차폐와 발광 면을 사용한다. 471개 선로 구간의 발광 면과 주변 표면을 샘플링해 단일 반사 간접광을 정점별로 미리 계산했다. 가림을 포함하는 완전한 레이트레이싱 해석은 아니다.

구현 참고 [Unity URP Forward+](https://docs.unity3d.com/ja/current/Manual/urp/use-built-in-shader-methods-additional-lights-fplus.html) · [반사 프로브](https://docs.unity3d.com/kr/6000.0/Manual/class-ReflectionProbe.html) · [ShaderUtil 검사](https://docs.unity3d.com/cn/6000.0/ScriptReference/ShaderUtil.ShaderHasError.html) · [Android 캡처](https://docs.unity3d.com/ja/current/ScriptReference/ScreenCapture.CaptureScreenshot.html)

## 검증 기록

| 항목 | 확인 범위 |
|---|---|
| 메시 | rmesh 548개의 배열 길이·유한 수·삼각형 인덱스, 471개 간접광 정점 수, 신규 모델 20종 합계 51,567삼각형 |
| 차량 및 소리 | 1891 원본 모델 보존, 161개 OGG에 대한 목록 집계 및 두 구동음 뱅크의 파일 경로 검사 |
| 광원 | 1891 기존 중심선이 약 31.5 mm 앞의 0번 재질 메시와 교차했다. 변경 후 양 편성 좌우 상향·감광의 중심선 8개에서 전면 교차가 없었다. 알파 컷아웃, 그림자 근평면, 실제 광량은 이 시험에서 다루지 않았다. |
| HLSL | Unity Graphics 6000.0/staging 헤더와 DXC의 Vulkan SPIR-V 변환으로 20개 단계·조합 확인. 전방 패스와 그림자, 깊이, 유리 및 공중 효과. 전체 Unity 변형과 GLES 실제 검사는 미실시 |
| C# | 런타임 스크립트를 Roslyn과 Unity 2021 참조 DLL에서 Unity 6의 이름 변경 대응과 URP 임시 선언을 사용해 정적 검사했다. 프로젝트에는 대체 DLL이나 검사 전용 코드가 없다. Editor, IL2CPP, 모바일 렌더링은 미검증 |
| 자동 운전 | 0.02초 간격으로 구배·곡선·노치·공기 및 회생 제동과 정차 로직을 분리해 계산했다. 차량 이동 코드는 프로젝트와 공유하고 엔진의 벡터·수학·문 동작 및 시간은 테스트 대역으로 실행했다. 대기 열차와 강제 정지는 제외했다. |

| 편성 | 점착 | 정차 횟수 | 최종 정차 후 문 열림 완료까지 | 최대 절대 오차 |
|---|---|---|---|---|
| 8량 | 보통 | 19 | 2233.6초 | 0.204 m |
| 8량 | 낮음 | 19 | 2257.8초 | 0.343 m |
| 8량 | 높음 | 19 | 2233.6초 | 0.204 m |
| 4량 | 보통 | 19 | 2243.3초 | 0.205 m |
| 4량 | 낮음 | 19 | 2271.0초 | 0.343 m |
| 4량 | 높음 | 19 | 2243.3초 | 0.205 m |

첫 대기 시간 16초도 포함한다. 정차 오차는 계기·차량·모바일 실측 정밀도를 의미하지 않는다. Unity Cloud의 Android 빌드와 기기에서의 재현 검증이 필요하다.
