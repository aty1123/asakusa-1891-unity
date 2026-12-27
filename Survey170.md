# 아사쿠사선 역과 터널 · 1.7.0

## 범위와 정확도

도쿄도 교통국이 2026년 1월 촬영한 [오시아게 → 니시마고메](https://www.youtube.com/watch?v=FmpgAZxxFFA)와 [니시마고메 → 오시아게](https://www.youtube.com/watch?v=m7wb1VLg8H4)를 참고했다. 영상 설명의 운행 시각은 각각 12시 13분부터 12시 54분까지, 11시 16분부터 11시 54분까지다. 게임은 기존 남행 운행 시나리오를 유지한다.

- **영상에서 확인한 단서**. 양방향 320×180 미리보기 중 유효 표본 248장과 233장으로 역별 벽, 기둥, 색 띠, 터널 형태와 전환 순서를 대조했다. 표지 화면도 사진 수에 포함했다. 연속 영상 데이터는 받지 못했다. 원본 장면, 오디오 및 로고를 텍스처로 사용하지 않았다.
- **재구성한 부분**. 게임의 기존 거리와 평면 선형을 기준으로 20개 역의 승강장과 선로 주변, 계단, 일부 계단참·개찰구 주변, 배선 및 역간 터널을 만들었다. 남행 운전석에서 보이는 구간을 우선했다. 역 구내 도보 동선 전부, 외부 출입구, 환승 통로, 기계실은 실측하지 않았다. 전면 카메라로 볼 수 없는 공간은 생략하거나 추정했다.
- **치수를 읽는 방법**. 일반 직선의 레일 안쪽 간격은 1.435 m를 목표로 삼았다. 플랫폼 폭·높이, 세부 곡률, 기둥 간격, 분기기와 신호의 위치는 게임용이다. 일부 벽, 천장, 기둥은 모듈을 공유한다. 실제 철도 운전이나 안전 판단에는 사용할 수 없다. CC0 표면 자료는 별도 스캔 재질이며 현장 스캔 자료가 아니다.

## 역별 표본 대조표

시간은 10초 단위 미리보기에서 해당 역으로 구분한 첫 표본과 마지막 표본이다. 정확한 정차·개문 시각과 차이가 있으며, 역의 일부만 보이는 진입부나 정차 후 앞쪽 터널이 보이는 표본도 묶었다. 시각을 누르면 원본의 해당 위치가 열린다. 문 방향은 게임의 남행 열차 기준이다.

|역|남행|북행|문|관찰한 형태와 색|
|---|---|---|---|---|
|A20 오시아게 · 押上|[00:10–00:30](https://www.youtube.com/watch?v=FmpgAZxxFFA&t=10s)|[38:00–38:40](https://www.youtube.com/watch?v=m7wb1VLg8H4&t=2280s)|왼쪽|대형 각기둥, 측면 가새, 복선 분기부|
|A19 혼조아즈마바시 · 本所吾妻橋|[01:30–02:20](https://www.youtube.com/watch?v=FmpgAZxxFFA&t=90s)|[36:10–37:00](https://www.youtube.com/watch?v=m7wb1VLg8H4&t=2170s)|왼쪽|밝은 분절 기둥, 굽은 승강장|
|A18 아사쿠사 · 浅草|[03:20–04:10](https://www.youtube.com/watch?v=FmpgAZxxFFA&t=200s)|[34:10–35:10](https://www.youtube.com/watch?v=m7wb1VLg8H4&t=2050s)|왼쪽|붉은 원주와 금속 띠, 곡선 승강장|
|A17 구라마에 · 蔵前|[05:00–05:40](https://www.youtube.com/watch?v=FmpgAZxxFFA&t=300s)|[32:30–33:10](https://www.youtube.com/watch?v=m7wb1VLg8H4&t=1950s)|왼쪽|회색 사각 중앙 기둥, 끝단 펜스|
|A16 아사쿠사바시 · 浅草橋|[06:40–07:30](https://www.youtube.com/watch?v=FmpgAZxxFFA&t=400s)|[30:50–31:30](https://www.youtube.com/watch?v=m7wb1VLg8H4&t=1850s)|오른쪽|곡선 진입, 자주색 띠와 벽부등|
|A15 히가시니혼바시 · 東日本橋|[08:20–09:00](https://www.youtube.com/watch?v=FmpgAZxxFFA&t=500s)|[29:10–30:00](https://www.youtube.com/watch?v=m7wb1VLg8H4&t=1750s)|왼쪽|흰색 사각 열주와 가는 붉은 띠|
|A14 닌교초 · 人形町|[10:20–11:10](https://www.youtube.com/watch?v=FmpgAZxxFFA&t=620s)|[27:20–28:10](https://www.youtube.com/watch?v=m7wb1VLg8H4&t=1640s)|오른쪽|옅은 미색 패널과 와인색 띠, 낮은 광고판|
|A13 니혼바시 · 日本橋|[12:10–13:10](https://www.youtube.com/watch?v=FmpgAZxxFFA&t=730s)|[25:20–26:10](https://www.youtube.com/watch?v=m7wb1VLg8H4&t=1520s)|왼쪽|가로 줄눈이 있는 중앙 기둥, 벽면 타일|
|A12 다카라초 · 宝町|[14:00–14:40](https://www.youtube.com/watch?v=FmpgAZxxFFA&t=840s)|[23:50–24:30](https://www.youtube.com/watch?v=m7wb1VLg8H4&t=1430s)|왼쪽|크림색 기둥, 밝은 승강장 벽, 계단식 기둥 머리|
|A11 히가시긴자 · 東銀座|[15:40–16:30](https://www.youtube.com/watch?v=FmpgAZxxFFA&t=940s)|[22:10–23:00](https://www.youtube.com/watch?v=m7wb1VLg8H4&t=1330s)|왼쪽|작은 가로 타일, 벽 상단 적색 띠와 매립 표지|
|A10 신바시 · 新橋|[17:50–18:40](https://www.youtube.com/watch?v=FmpgAZxxFFA&t=1070s)|[19:50–20:40](https://www.youtube.com/watch?v=m7wb1VLg8H4&t=1190s)|왼쪽|분홍색 승강장 기둥, 노출 콘크리트 중앙 기둥|
|A09 다이몬 · 大門|[19:50–20:50](https://www.youtube.com/watch?v=FmpgAZxxFFA&t=1190s)|[17:50–18:40](https://www.youtube.com/watch?v=m7wb1VLg8H4&t=1070s)|왼쪽|회백색 선로 분리기둥, 길게 이어지는 모서리 조명|
|A08 미타 · 三田|[22:20–23:10](https://www.youtube.com/watch?v=FmpgAZxxFFA&t=1340s)|[15:30–16:10](https://www.youtube.com/watch?v=m7wb1VLg8H4&t=930s)|오른쪽|잔 줄눈 벽돌, 짙은 적색 띠와 황갈색 기둥|
|A07 센가쿠지 · 泉岳寺|[24:40–28:40](https://www.youtube.com/watch?v=FmpgAZxxFFA&t=1480s)|[12:20–13:50](https://www.youtube.com/watch?v=m7wb1VLg8H4&t=740s)|왼쪽|녹회색 기둥, 승강장 끝 계단, 중앙 선로 열주|
|A06 다카나와다이 · 高輪台|[30:30–31:10](https://www.youtube.com/watch?v=FmpgAZxxFFA&t=1830s)|[09:50–10:30](https://www.youtube.com/watch?v=m7wb1VLg8H4&t=590s)|오른쪽|양쪽 원형 갱구, 낮은 벽 개구부와 아치형 천장|
|A05 고탄다 · 五反田|[32:00–32:50](https://www.youtube.com/watch?v=FmpgAZxxFFA&t=1920s)|[08:00–08:40](https://www.youtube.com/watch?v=m7wb1VLg8H4&t=480s)|오른쪽|아이보리 패널, 연홍 띠, 온백색 천장|
|A04 토고시 · 戸越|[34:30–35:20](https://www.youtube.com/watch?v=FmpgAZxxFFA&t=2070s)|[05:40–06:20](https://www.youtube.com/watch?v=m7wb1VLg8H4&t=340s)|오른쪽|밝은 회색 벽체, 가는 검정 이음, 출구측 설비|
|A03 나카노부 · 中延|[36:30–37:20](https://www.youtube.com/watch?v=FmpgAZxxFFA&t=2190s)|[03:40–04:20](https://www.youtube.com/watch?v=m7wb1VLg8H4&t=220s)|오른쪽|패널 세로 줄눈, 높은 적색 띠|
|A02 마고메 · 馬込|[38:20–39:00](https://www.youtube.com/watch?v=FmpgAZxxFFA&t=2300s)|[02:00–02:30](https://www.youtube.com/watch?v=m7wb1VLg8H4&t=120s)|오른쪽|백색 큰 패널과 낮은 선홍 띠, 밝은 천장|
|A01 니시마고메 · 西馬込|[40:40–41:10](https://www.youtube.com/watch?v=FmpgAZxxFFA&t=2440s)|[00:10–00:30](https://www.youtube.com/watch?v=m7wb1VLg8H4&t=10s)|오른쪽|회색 사각 분리기둥, 검정 상부 도어, 말단 황색 주의판|

## 형태와 주행에 반영한 차이

- A18 아사쿠사에는 굽은 승강장과 적색 원주, 두 줄의 은색 띠를 배치했다. 양방향 승강장은 약 한 량의 위치 차이를 16 m로 근사했다.
- A06 다카나와다이 인근은 원형 터널 두 개와 역의 아치형 천장, 가운데 벽과 개구부를 구성했다. 원형 구간의 시작과 끝은 추정치다. A10 신바시에는 분홍 계열 기둥을, A11 히가시긴자에는 타일 격벽을 썼다.
- A07 센가쿠지와 A20 오시아게에는 2면 4선 배치를 썼다. 추가 선로의 분기는 시각적으로 단순화했다. A07에서 남행 열차는 안쪽 선로에 서며 왼쪽 문이 열린다. A01 니시마고메에서 분기를 거쳐 오른쪽 문을 연다. 종착 분기 구간이 겹칠 때는 대향 열차를 숨긴다.
- 선로를 따라 보이는 침목·체결구·측구·케이블과 조명, 역명판, 점자블록과 승강장 문의 캐비닛, 유리창 자리와 하부 주의 띠를 분리했다. 남행 측 문은 게임에서 열리며 반대편 문은 고정 모형이다. 미리보기에는 투명판 대신 창 개구부가 있다.

## 표본과 사진측량 시험

[frames.csv](Survey170/frames.csv)의 밝기는 각 이미지의 상단 136픽셀을 왼쪽, 중앙, 오른쪽으로 나눈 8비트 회색조 평균이다. 실제 조도나 노출 보정값이 아니다. SIFT 특징점과 근접 이웃 거리비 0.78을 이용해 다음 표본과 대응을 찾았다. 로고·자막 영역 일부와 미소 이동점을 제거하고, 초점 거리 188픽셀과 화면 중앙 주점을 가정해 필수행렬을 RANSAC으로 추정했다. 두 시점의 양의 깊이, 진행 방향, 최소 일치 수, 재투영 오차 0.86픽셀을 기준으로 후보를 걸렀다.

[sparse.csv](Survey170/sparse.csv)는 19쌍에서 남은 1,046개 후보점이다. 방향 0은 남행, 1은 북행이다. 각 쌍의 첫 카메라를 원점으로 X는 오른쪽, Y는 아래쪽, Z는 전방이며 이동 길이가 1인 상대 좌표다. 수치가 미터 단위가 아니며 같은 역에서도 쌍마다 좌표계가 다르다. 정차·반복 구조·반사에 의해 가짜 대응이 남을 수 있다. 점들을 연결해 역 전체를 측량하거나, 해당 점들을 그대로 메시로 변환하지 않았다. 고해상도 연속 영상은 역 진입 약 20초 전부터 출발 후 10초까지가 유용하다. 계단 뒤, 대합실과 출구의 양면 관측은 별도 자료가 필요하다.

## 검사

게임용 본선은 버퍼 구간을 포함해 40 m 단위 471개 페이지에 정적 삼각형 3,370,248개로 나눴다. 이 수치는 동시에 그리는 삼각형 수가 아니다. 메시 인덱스와 데이터 길이, 유한 좌표, 면적을 검사했다. 양 방향의 궤도 중심선 좌우 1.49 m, 레일 위 0.08–4.0 m에 걸치는 고정면을 검사했고 노선 끝 벽을 제외한 잔여 교차는 없었다. 이동하는 물체와 곡선에서 차량 끝이 더 돌출되는 경우까지 검증한 결과는 아니다.

독립 실행한 운전 로직에서 두 편성과 세 가지 조건으로 남행 6회, 정차 114회 중 최대 정차 오차는 0.343 m였다. 런타임 스크립트는 참조용 Unity DLL과 호환용 대체 선언을 사용해 별도 컴파일했고, 셰이더 20개 단계·조건을 DXC로 검사했다. Android 실제 셰이더 변형, Unity Editor 임포트, Unity Cloud 빌드, S26 Ultra 성능과 화면은 아직 확인하지 않았다.

## 추가 참고 자료와 표시

- [도쿄도 교통국 시설 자료](https://www.kotsu.metro.tokyo.jp/about/service/pdf/kotsu_aramashi_2019.pdf) · [도쿄도 구간 고시](https://www.reiki.metro.tokyo.lg.jp/reiki/reiki_honbun/g101RG00001683.html) · [홈도어](https://www.kotsu.metro.tokyo.jp/initiatives/safety/measures_safety/subway/home/)
- [아사쿠사 역 사진 및 구조](https://ekikabe.net/a18) · [다카나와다이 역안내](https://www.kotsu.metro.tokyo.jp/subway/stations/takanawadai.html) · [구내 관찰](https://ameblo.jp/s-limited-express/entry-12587426226.html) · [센가쿠지 관련 평가서](https://www.kotsu.metro.tokyo.jp/about/subway_evaluation/pdf/evaluation_r8_01.pdf#page=6)
- 승강장 계단과 차량별 출구 정보 [1](https://wadattsu261.com/content/a-toeiasakusahome-all-info/) · [2](https://wadattsu261.com/content/a-toeiasakusahome-all-info/2/) · [3](https://wadattsu261.com/content/a-toeiasakusahome-all-info/3/)
- 出典：国土交通省「国土数値情報（鉄道データ・令和5年度）」を加工して作成。 [원자료](https://nlftp.mlit.go.jp/ksj/gml/datalist/KsjTmplt-N02-2024.html) · [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/)
- 역별 glTF의 재질은 Poly Haven이 [CC0](https://polyhaven.com/license)로 제공한 자료를 가공했다. 역명 그래픽은 개별 제작했다.
  - [gravel_floor_02](https://polyhaven.com/a/gravel_floor_02)
  - [concrete_slab_wall](https://polyhaven.com/a/concrete_slab_wall)
  - [grey_tiles](https://polyhaven.com/a/grey_tiles)
  - [long_white_tiles](https://polyhaven.com/a/long_white_tiles)
  - [metal_plate_02](https://polyhaven.com/a/metal_plate_02)
  - [concrete_wall_004](https://polyhaven.com/a/concrete_wall_004)
  - [anti_skid_tiles](https://polyhaven.com/a/anti_skid_tiles)
