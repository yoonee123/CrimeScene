# 통합 보고: 심문실 시안 촬영 — seo 팩 3안 (UNITY-238 1단계)

- 작성: `[통합]` 세션, 2026-10-07
- 입력: `Docs/Integration/Integration_2026-10-07_InterrogationRoomMockups.md`, 명세 `Docs/Specs/Interrogation_Room_Seo.md`
- 기준 커밋: `main` `fcdae06` (PR #335 UNITY-239 착석 기준점 머지 뒤)
- 성격: 에디터 작업. **커밋한 것은 이 보고서뿐이다.** `Main_Scene`·`InterragationRoom.prefab`·`.cs`·팀원 폴더·seo 원본 프리팹은 바꾸지 않았다

## 0. 결과물 위치

- 임시 씬: `Assets/Jeong/Scenes/Mockup/InterrogationRoom_Mockup.unity` (**커밋하지 않음**, 2단계 출발점으로 남겨 둠)
  - `InterragationRoom` 프리팹 인스턴스 1개(원점, 연결 유지, Apply 없음). 씬 안 덧붙임: 옛 메시 끄기, 옛 의자 `MeshRenderer` 끄기, 프리팹 안 `INTERACTION/Suspect` 끄기(씬 오버라이드 29건, 프리팹 에셋 변경 없음)
  - `Mockup_A`·`Mockup_B`·`Mockup_C`: 각각 `Room_Seo`(배율 2.6) 아래 seo 인스턴스 + `Lights`(Unity Light, 월드 단위)
  - `Ref_Suspect (beautiful)`: `Main_Scene` 의 용의자 `beautiful` 복사본(스크립트 끔), `Sitting Idle` 자세로 `SittingPivot` 에 앉힘
  - `Ref_SceneLights`·`Ref_Plane001 (1)`: `Main_Scene` 의 씬 덧붙임 조명 3개·복도 바닥을 같은 위치로 복사(지금 방 촬영용)
  - 저장 상태: `Mockup_A` 만 켜짐, 옛 메시·참조 조명 꺼짐
- 스크린샷(git 밖): `Temp/Shots/InterrogationMockup/` — 1920×1080, 후처리 끔(게임 카메라와 같음)

| 장면 | 지금 방 | A | B | C |
|---|---|---|---|---|
| 1 앉은 시점 (3.5) | `Before_1.png` | `A_1.png` | `B_1.png` | `C_1.png` |
| 1 높이 3.0 | `Before_1_h30.png` | `A_1_h30.png` | — | — |
| 1 높이 2.8 | `Before_1_h28.png` | `A_1_h28.png` | — | — |
| 2 들어설 때 | `Before_2.png` | `A_2.png` | `B_2.png` | `C_2.png` |
| 3 전경 | `Before_3.png` | `A_3.png` | `B_3.png` | `C_3.png` |
| 4 위에서 | `Before_4.png` | `A_4.png` | `B_4.png` | `C_4.png` |

탑뷰 표식: 빨강 = 용의자 시작점과 `SittingPivot` 까지의 직선, 노랑 = `SittingPivot`, 큰 파랑 = `SeatPos`, 초록 = `ApproachPos`(지름 1.6 = 플레이어 캡슐), 작은 파랑 = 플레이어 시작 위치. 위쪽이 +Z(플레이어 쪽)다.

## 1. 촬영 조건

| 항목 | 값 | 출처 |
|---|---|---|
| 앉은 시점 카메라 | `SeatPos` + 높이 h, 회전 (20, 180, 0) | `Inter_Manager.sittingCameraHeight` 3.5·`verticalRot` 20, `SeatPos` 회전 Y180 |
| FOV·근거리 평면 | 90(세로) / 0.3 / 1000, 후처리 끔 | `Main_Scene` 의 `Player (Interrogation)/Main Camera` |
| 들어설 때 | 플레이어 시작 위치 (−0.86, 4.41, 6.60) 로컬, Y270, 아래로 10° | PR #335 의 시작 위치 (−41.50, 0.41, −18.50) Y270 |
| 전경 | (5, 14, 13) 에서 방 가운데를 봄, 천장 끔 | — |
| 위에서 | 직교, 천장 바로 아래 높이, 천장 끔 | — |
| 조명 | 지금 방은 `Main_Scene` 덧붙임 3개 복사, 시안은 시안별 조명. 해 세기 0.1·하늘 기본 | `Main_Scene` |

좌표는 모두 **심문실 루트 기준 로컬**(`Main_Scene` 의 루트는 월드 (−40.64, 0, −25.10), 회전·배율 없음)이다.

## 2. 시안

세 시안 공통: 배율 부모 `Room_Seo` 위치 (−7.21, 0.40, 2.80) 스케일 **2.6**, 실내 3×2 모듈(아래 실측 3), 방 축(플레이어 의자 ↔ 용의자 의자, Z 방향)은 지금과 같다. seo 의자는 `SittingPivot`·`SeatPos` 위에 좌판 가운데를 맞춰 겹쳐 놓았다(용의자 의자 +Z 를 봄, 플레이어 의자 −Z 를 봄). 서쪽 벽에 용의자용 문 개구부(`Wall_DoorA`, 문짝 없음)를 두고 그 밖에 2×2 모듈 복도를 붙였다(용의자 시작점이 여기 들어간다). 북쪽 벽 동쪽 칸에 플레이어 쪽 문.

### A — 고전 취조실

- 흰·검은 타일 취조실 벽, 동쪽 벽에 관찰창(`Wall_Interrogation_RoomA` 구멍 + `WindowA` 유리) 뒤로 불 꺼진 관찰실, 금속 책상 하나, 마주 보는 의자 둘, 책상 위 매단 등 하나(스폿 1 + 약한 보조광), 구석 삼각대 카메라
- 쓴 프리팹: `Modules/Floor_Cementary`, `Modules/Floor`(복도), `Modules/Ceiling`, `Modules/WallA`(복도·관찰실), `Modules/Wall_DoorA`, `Modules/Wall_Interrogation_RoomA`, `Modules/Wall_Interrogation_RoomC`, `Modules/Wall_Interrogation_RoomH `(파일명 끝 공백), `WindowA`, `DoorA`, `TableA`, `ChairA`, `CeilingLampA_On`, `CameraOnTripod`, `VentilationB`, `Documents`, `PenA_1`, `CupA`, `Clock`

### B — 경찰서 상담실

- 밝은 콘크리트 벽·카펫 바닥, 동쪽 벽 창 2개(`Wall_WindowB` + `WindowB`)에 블라인드, 뒤 벽에 시계·사건 게시판·서류 캐비닛 2개·휴지통, 서쪽 구석 선반, 책상 위 노트북·전화·서류. 천장 패널등 2개(점광 2) + 창 쪽 보조광
- 쓴 프리팹: `Modules/Floor`, `Modules/Ceiling`, `Modules/WallA`, `Modules/Wall_DoorA`, `Modules/Wall_WindowB`, `WindowB`, `BlindsB_Open`, `BlindsB_Closed`, `DoorB`, `TableB`, `ChairB`, `Laptop`, `FolderDocA`, `TelephoneB`, `GlassForPencil_Full`, `CupB_1`, `FileCabinet`, `Rack`, `Clock`, `BoardA_Full`, `TrashCan`, `CeilingLampD_On`

### C — 어두운 거울방 (통합 제안)

- A 의 타일 벽에 **관찰 거울을 용의자 뒤쪽 벽**(`Wall_Interrogation_RoomB` + `WindowA`)에 두고, 그 뒤 관찰실에 아주 약한 붉은 빛. 조명은 책상 스탠드 하나가 용의자 얼굴을 비추는 스폿(+ 아주 약한 천장 보조광)이라 가장 어둡고 얼굴에 시선이 모인다. 책상은 서랍 달린 사무용(`TableC`)
- 쓴 프리팹: `Modules/Floor_Cementary`, `Modules/Floor`(복도), `Modules/Ceiling`, `Modules/WallA`, `Modules/Wall_DoorA`, `Modules/Wall_Interrogation_RoomB`, `Modules/Wall_Interrogation_RoomC`, `Modules/Wall_Interrogation_RoomH `, `WindowA`, `DoorC`, `TableC`, `TableE`(관찰실), `ChairA`, `ChairC`(관찰실), `LampOff`(스탠드 모양, 빛은 따로 단 스폿), `PaperA`, `PenB_1`, `FolderDocD`, `FolderDocD_2`, `CupB_2`, `CameraOnTripod`, `CeilingLampW_On`, `Exit`

조명은 seo 프리팹에 빛이 없어서(`LampOn` 의 작은 스폿 하나뿐) 모두 Unity `Light` 를 따로 달았다. 2단계에서 그대로 옮길 값은 임시 씬의 `Mockup_*/Lights` 에 있다.

## 3. 실측

| # | 실측 | 결과 |
|---|---|---|
| 1 | 배율 | **2.6 이 맞다.** seo 의자 좌판 0.51 m·책상 상판 0.81 m(레이캐스트 실측). `Sitting Idle` 로 앉힌 용의자(모델 배율 2.6)의 허벅지 아래면이 바닥 위 약 1.33 → 1.33 ÷ 0.51 = **2.6**. 용의자 배율 2.6·옛 의자 2.7 과도 맞는다. 2.5 면 좌판이 5 cm 낮아(실척 2 cm) 눈으로는 차이가 없다. 2.6 이면 벽 높이 2.55 m → **6.63**(지금 천장 7.06), 모듈 한 칸 6.63 |
| 2 | 앉은 시점 가림 | 아래 3-1 표 |
| 3 | 방 크기 | **지금 방** 바닥(`Plane001`) x −15.73~16.53 × z −5.56~12.01(32.3 × 17.6), 칸막이(`Wall_3m_Window_G`, x≈3.3)로 심문 구역은 약 19 × 17.6, 천장 높이 7.06. **시안 A·B·C 공통** 실내 x −17.15~2.74 × z −4.35~8.91(**19.9 × 13.3**, 실척 7.65 × 5.1 m), 천장 높이 6.63. 서쪽 복도 13.3 × 13.3. 관찰실: A 동쪽 6.6 × 13.3, C 남쪽 13.3 × 6.6 |
| 4 | 용의자 입장 경로 | 아래 3-2 |
| 5 | 분홍 재질 | **0.** A 렌더러 90·B 163·C 101 의 재질 셰이더가 모두 URP. 팩 `Police Department/Prefabs` 148개 전체도 비-URP 0 |
| + | 기립 지점(`ApproachPos`) 비움 | 아래 3-3 |

### 3-1. 앉은 시점 가림 (높이별)

카메라에서 용의자 뼈(머리·목·가슴·척추·엉덩이)로 선을 그어 책상 경계 상자에 걸리는지 계산하고 그림으로 확인했다. 소품은 어느 시안에서도 얼굴을 가리지 않는다.

| 높이 | 지금 방 | A | B | C |
|---|---|---|---|---|
| 3.5 (지금) | 큰 책상(깊이 3.3)이 허리 아래를 가림. 용의자가 멀고 작다 | **엉덩이까지 전부 보임.** 매단 등이 화면 위 약 15% 를 차지 | 엉덩이만 가림 | 엉덩이만 가림. 스탠드는 화면 왼쪽, 얼굴과 겹치지 않음 |
| 3.0 | 가슴 아래 가림 | 엉덩이만 가림, 매단 등이 위로 빠져 거의 안 보임 | — | — |
| 2.8 | 머리·어깨만 보임 | 엉덩이만 가림. **화면 맨 아래에 플레이어 자기 의자 좌판이 보인다** | — | — |

높이 비교 대상 시안은 통합이 가장 낫다고 본 **A** 로 했다(4장).

### 3-2. 용의자 입장 경로

- 시작 위치: `Main_Scene` 에서 에디터로 읽은 5명(`beautiful`·`director`·`reporter`·`screening`·`swan`)의 `SuspectEntrance` 위치가 모두 **로컬 (−22.52, −1.67)**(월드 (−63.16, −26.77)), 회전 Y90(`beautiful` 만 Y270, 높이 0.54 — 나머지 0.47). `SittingPivot` 로컬 (−7.21, 0.15) 까지 직선 15.4
- 지금 방: 직선이 서쪽 벽 `Box066`(x −16.47)을 **문 없이 통과**한다(높이 1·2.5·4 모두 충돌). 용의자는 트랜스폼으로 움직여 벽을 뚫고 들어오는 것이다
- 시안 A·B·C: 서쪽 벽을 x −17.15 에서 문 개구부(폭 1.0 × 2.6 = 2.6, 가운데 z −1.01) 가운데로 지난다(그 자리의 경로 z −1.03). 높이 1·2.5·4 와 좌우 ±0.6(몸 폭) 레이 9개 모두 **벽·문 충돌 0**. 이를 위해 방 껍데기를 Z 로 −0.2 모듈(−0.52) 옮겼다(의자·기준점은 그대로)
- 걸리는 것: A·C 는 마지막 0.9 안쪽에서 용의자가 **자기 의자(`ChairA`) 옆면을 스친다**(옆으로 걸어와 앉기 때문). 의자는 콜라이더 없는 시각물이라 막히지는 않고 겹쳐 보일 수 있다. B 는 처음에 서쪽 구석 선반(`Rack`)이 경로에 있어 북쪽으로 옮겼다 → 0
- 시작점은 서쪽 벽 밖 5.4 거리라, 복도가 없으면 문 너머가 비어 보인다. 시안은 복도 2×2 모듈을 붙였다

### 3-3. 기립 지점(`ApproachPos`) 주변 비움 — 명세 6장 합격 조건 7

플레이어 캡슐(반지름 0.8·높이 4)을 `ApproachPos`(로컬 (−7.21, 0.40, 5.15))에 놓고 계산했다.

| | 책상까지 | 옛 `Player_Chair` 박스 콜라이더까지 | 캡슐 겹침 | 비움 |
|---|---|---|---|---|
| 지금 방 | **0.21**(`Desk` 메시 콜라이더, z 1.65~4.94) | 1.41(z 6.55~7.32) | `Desk` | **아니오** — 책상과 의자 콜라이더 틈 1.61 ≈ 캡슐 지름 1.6 이라 끼인다(미리보기 실측과 같음) |
| A | 1.19 | 1.41 | seo 의자뿐(콜라이더 없음) | **예** — 틈 2.61 |
| B | 1.19 | 1.41 | seo 의자뿐 | **예** |
| C | 1.21 | 1.41 | seo 의자뿐 | **예** |

시안이 비는 이유는 seo 책상이 옛 `Desk` 보다 얕아서(깊이 2.29 대 3.29)다. 단 2단계에서 주의할 점 둘:
- seo 책상·의자에는 **콜라이더가 없다**(팩 전체에서 콜라이더 있는 것은 `BoardA_Full`·`InformationBoard_Full` 둘뿐). 책상에 박스 콜라이더를 달아야 플레이어가 책상을 통과하지 않는다. 그 크기로도 여유는 위 표와 같다
- seo 플레이어 의자가 `SeatPos` 위에 있어 `ApproachPos` 와 겹친다. **seo 의자에 콜라이더를 달면 다시 낀다** — 옛 박스 콜라이더(의자 뒤쪽)만 남기는 명세 4-3 처리가 맞다

## 4. 통합 의견

- **앉은 시점은 A 가 가장 낫다.** 책상이 작아 용의자가 엉덩이까지 보이고, 타일 벽 앞에 앉아 있어 취조실임이 바로 읽힌다. 걸리는 점은 매단 등(`CeilingLampA_On`)이 3.5 높이에서 화면 위를 가리는 것 — 등 높이를 올리거나 납작한 등(`CeilingLampB/D`)으로 바꾸면 된다(값 수준)
- **C 는 분위기가 가장 강하다**(얼굴만 밝음, 뒤 거울). 다만 서랍 책상(`TableC`)이 화면 아래 절반을 덮는다. "C 조명 + A 책상" 조합도 가능하다
- **B 는 밝고 정보가 많지만** 심문보다 상담 느낌이다
- **앉은 높이**: A 기준으로 3.0 이 "마주 앉은" 느낌에 가장 가깝다(책상에 가리는 것은 엉덩이뿐, 등도 화면 밖). 2.8 은 자기 의자 좌판이 화면 아래에 걸린다. 선택은 사용자 몫이다
- 지금 방 3.5 시점은 책상이 크고 용의자가 멀어 작게 보인다(`Before_1`)

## 5. 2단계에 넘길 사실

- **⚠2 확인**: `Main_Scene` 씬 덧붙임 `Spot Light`·`Spot Light (1)` 의 자식은 각각 `Global Volume`(Volume, 프로필 `Assets/Main/Main_Scene/Global Volume Profile 2.asset` — Vignette·Bloom)이다. 둘 다 전역(Global)이라 같은 프로필이 두 번 들어가 있다. 다만 **플레이어 카메라의 후처리(`renderPostProcessing`)가 꺼져 있어** 지금 게임 화면에는 효과가 나오지 않는다. 지울 때 Volume 하나는 루트로 옮겨 살릴지 브레인 판단
- seo 모듈 피벗이 제각각이다: `WallA`·`Wall_Interrogation_RoomC/H`·`Wall_WindowC/D` 는 가운데 피벗(y +1.275 올려야 함), 나머지 벽·문 모듈은 바닥 피벗. 벽·바닥·천장은 **한 면만 보이는 판**(앞면 +Z / 바닥·천장 +Y)이라 천장은 X 180° 뒤집어야 아래에서 보인다
- 벽 구멍 크기(모듈 단위): 취조실 벽 A/B 2.25 × 1.10(가운데 y 1.57) → `WindowA` 가 딱 맞음, `Wall_WindowB` 2.2 × 1.5 → `WindowB`, `Wall_DoorA` 문 개구부 1.0 × 1.74
- seo 의자는 기본으로 +Z 를 본다(등받이 −Z). `ChairA` 좌판 가운데는 피벗에서 (−0.09, 0.03)
- 플레이어 시작 위치는 시안 북쪽 벽에서 2.3 떨어져 있어 들어설 때 오른쪽 벽이 가깝다(`A_2`)
- `Assets/Jeong/Prefabs/Suspect.prefab` 자체의 모델은 자리표시자(`character`)이고, `Main_Scene` 의 용의자 모델은 씬 오버라이드다

## 6. 정리

- `git status`(메인 트리, `main`): `Packages/manifest.json`·`packages-lock.json`(MCP 줄, 착수 전부터) 외에 **untracked `Assets/Jeong/Scenes/Mockup/`·`Assets/Jeong/Scenes/Mockup.meta` 뿐**. `InterragationRoom.prefab`·`Assets/Sleepyeon/Prefab/`·`Main_Scene` 변경 없음
- 에디터는 `Main_Scene` 을 다시 열어 둠(변경 없음, dirty 아님)
- 콘솔: 이번 작업에서 생긴 에러 없음

## 문서 영향

없음. 명세 ⚠1(배율)의 실측값 2.6 은 브레인이 명세에 반영한다.
