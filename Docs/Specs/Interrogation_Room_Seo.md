---
role: integration
jira: UNITY-238
---
# 명세: 심문실 겉모습 교체 — seo `Police Department` 팩

- 작성: `[브레인]` 세션, 2026-10-07. **상태: 확정**(1단계 시안 촬영 끝, 2단계 제작은 시안 A — 2026-10-07 사용자 선택). 근거: 같은 날 사용자 결정 7건(2장)
- Jira **UNITY-238** (에픽 UNITY-84)
- **작업 보드 비대상** — `task:` 가 없다. 에디터 전용 작업이라 S2·S3 가 없다(`Field_Structure.md`·`Seo_Asset_Packs.md` 와 같은 이유). 통합 세션이 메인 트리에서 에디터로 만든다
- 범위: `Assets/Jeong/Prefabs/InterragationRoom.prefab`, `Assets/Main/Main_Scene.unity`(심문실 인스턴스 오버라이드 정리만), `git add -f` 로 올릴 `Assets/Assets/seo/` 에셋. **코드는 바꾸지 않는다**

---

## 1. 무엇을 하나

심문실의 **겉모습만** 받은 seo 에셋(`Assets/Assets/seo/Police Department/`)으로 바꾼다. 심문 흐름·용의자·UI·카메라는 그대로 쓴다 — 코드와 시스템 수치는 하나도 바꾸지 않는다.

지금 심문실은 사무실 소품(프린터·파일 캐비닛·선풍기 등)을 모아 놓은 방이고 조명은 씬에서 덧붙인 것이다. 팩에는 취조실 전용 벽 모듈(`Modules/Wall_Interrogation_RoomA/B/C/H`)과 책상·의자·천장등·삼각대 카메라가 있다.

## 2. 확정된 결정 (2026-10-07 사용자)

| # | 주제 | 결정 |
|---|---|---|
| 1 | 스케일 | **seo 에셋을 심문실 스케일로 키운다.** 심문실 루트·용의자·플레이어·카메라 높이는 그대로 둔다 |
| 2 | 배치 | **방 모양도 새로 잡아도 된다.** 방 크기·문 위치·책상 배치를 seo 벽 모듈에 맞춰 다시 잡는다. 단 3장 계약은 지킨다 |
| 3 | 기준 그림 | **통합 세션이 에디터에서 시안 2~3개를 꾸며 촬영하고, 사용자가 고른다.** 고른 그림이 2단계 합격 기준이다 |
| 4 | 순서 | **UNITY-230 국과수 통합이 먼저**, 그 뒤 같은 메인 트리에서 시안 촬영 |
| 5 | **시안** | **A 고전 취조실**(타일 취조실 벽·관찰창·작은 금속 책상 `TableA`·`ChairA`·매단 등·삼각대 카메라). 시안 보고서 `Reviews/2026-10-07_Integration_InterrogationRoomMockups.md`, 그림 `Temp/Shots/InterrogationMockup/A_1~4.png`(메인 트리, git 밖) |
| 6 | **조명** | **용의자 얼굴이 잘 보이게 조명을 손본다.** 시안 A 는 얼굴이 너무 어둡다(사용자). 6-2 |
| 7 | **앉은 눈높이** | **3.5 그대로**(`sittingCameraHeight` 값 바꾸지 않음) |

## 3. 지킬 계약 — 시스템이 붙잡고 있는 것

조사 결과(2026-10-07): 심문 시스템은 심문실을 **전부 인스펙터 참조로** 잡는다. 이름 검색(`GameObject.Find`)·좌표 하드코딩은 없다. 아래를 지키면 코드는 몰라도 된다.

| 대상 | 누가 잡나 | 계약 |
|---|---|---|
| `INTERACTION` 과 그 아래 전부 | — | **오브젝트를 지우거나 새로 만들지 않는다**(fileID 유지 — 씬 참조가 끊긴다). 옮기는 것은 된다 |
| `INTERACTION/Suspect_Chair/SittingPivot` | 용의자 5명 `SuspectEntrance.targetChairTransform` | 용의자가 XZ 로 걸어와 앉는 점. Y 는 용의자 자신의 높이를 쓴다 |
| `INTERACTION/Player_Chair/SeatPos`·`ApproachPos` | `Inter_Manager.seatPoint`·`approachPoint` | 플레이어가 다가가 앉는 점(위치·회전 Lerp) |
| `INTERACTION/Player_Chair/InterrogationTrigger` | `Inter_Manager.interrogationTrigger` | `[E]` 판정. 콜라이더 `ClosestPoint` |
| **의자 두 개** `Suspect_Chair`·`Player_Chair` | 위 기준점들의 **부모** | **의자 오브젝트는 남긴다.** 기존 `MeshRenderer` 는 끄고(콜라이더는 판단 — 4-3), seo 의자를 그 **자식 시각물**로 붙인다. 의자를 지우면 기준점이 같이 사라진다 |
| 용의자 방향 | `SuspectEntrance.YAxisFixAngle`(기본 3°, 앉기 직전 월드 Y 각도 고정) | **방의 축 방향(플레이어 의자 ↔ 용의자 의자)을 지금과 같게 둔다.** 돌리면 이 값을 5명 모두 바꿔야 한다 — 그건 값 변경이라 이 작업 밖이다 |
| 용의자 입장 경로 | `SuspectEntrance` 시작 위치(`startPosition`) → `SittingPivot` 직선 이동, 퇴장은 시작 위치로 | **새 벽·문이 이 경로를 막지 않는다.** 시작 위치가 어디인지 시안 단계에서 실측한다(5장 #4) |
| 카메라 | `Player (Interrogation)` 의 `Main Camera` 높이만 바뀐다(서 있을 때 4, 앉으면 3.5, 아래로 20°) | 값은 그대로. 새 책상·의자가 **앉은 시점에서 용의자 얼굴을 가리지 않게** 높이를 맞춘다 |
| 구역 전환 | `GameFlowManager` Interrogation `roots` = `InterragationRoom` 루트 | **새 메시·조명은 전부 `InterragationRoom` 루트 아래에.** 씬 최상위에 두면 다른 구역에서도 켜져 있다 |
| UI | `RoundUI`·채팅·선택 UI 는 심문실 밖 | 건드리지 않는다 |

## 4. 만드는 방법

### 4-1. 스케일

- seo 팩은 **1 유닛 = 1 m**, 벽 높이 3 m(`Field_Structure.md` 84행)
- 심문실은 큰 스케일이다. 지금 천장(`Floor_3x3_1Side`)이 **y 7.47**, 서 있는 눈높이 4, 용의자 키 4.65~5.08 m
- **⚠1 배율 — 제안 2.5.** 천장 7.47 ÷ 3 ≈ 2.5, 눈높이 4 ÷ 1.6 = 2.5. 시안 단계에서 용의자 옆에 seo 의자를 놓아 보고 실측으로 정한다(5장 #1)
- **배율은 seo 에셋을 담는 부모 하나에만 건다**(예: `InterragationRoom/Room_Seo`, 스케일 2.5). 개별 메시마다 스케일을 걸지 않는다 — 나중에 고칠 때 한 곳만 바꾸면 된다. `INTERACTION` 은 그 부모 아래로 넣지 않는다(기준점 좌표가 배율에 끌려간다)

### 4-2. 쓸 에셋 (후보)

전부 `Assets/Assets/seo/Police Department/Prefabs/`.

| 용도 | 후보 |
|---|---|
| 벽 | `Modules/Wall_Interrogation_RoomA`·`B`·`C`·`Wall_Interrogation_RoomH `(**파일명 끝에 공백**), `Modules/WallA`, `Modules/Wall_Door*`, `Modules/Wall_Window*`(관찰창), `Modules/Column*` |
| 바닥·천장 | `Modules/Floor`, `Modules/Floor_Cementary`, `Modules/Ceiling` |
| 문 | `DoorA`·`DoorB`·`DoorC` |
| 책상·의자 | `TableA`~`E`, `ChairA`~`C` |
| 조명 | `CeilingLampA`~`D`·`W` `_On`/`_Off`, `LampOn`/`LampOff` |
| 소품 | `CameraOnTripod`, `VideoCamera`, `FileCabinet`, `Clock`, `CupA`, `Documents`, `FolderDoc*`, `PaperA`, `PenA_*`, `TrashCan`, `VentilationA`/`B`, `BlindsA`/`B` |

다른 팩(`OfficeAndPoliceStation` 등)을 섞는 것은 시안에서 필요하면 된다. 단 재질이 URP 로 변환돼 있는지(분홍) 확인한다.

### 4-3. 옛 메시 처리

- `INTERACTION` 밖의 루트 직속 옛 메시(`bank`, `Desk`×2, `Box066`, `Plane001`, `Wall_3m_Window_G`, `Door_A_Grp`, `Floor_3x3_1Side`, `OfficeDesk_1`, `printer`, `screen`, `filing-cabinet`, `ceiling-fan`, `Desk`, `Objects_1`)는 **지운다.** 시스템이 잡고 있지 않다(3장)
- 의자 두 개의 옛 `MeshRenderer` 는 끈다. 옛 콜라이더는 seo 의자에 콜라이더가 있으면 끄고, 없으면 남긴다 — 플레이어가 의자를 통과하지 않으면 된다
- **⚠2 씬 덧붙임.** `Main_Scene` 의 심문실 인스턴스에 씬에서 덧붙인 것이 있다: 루트 아래 `Plane001 (1)`·`Point Light`·`Spot Light`·`Spot Light (1)`(각각 자식 하나), 삭제 1건. 새 조명을 프리팹 안에 넣으면 **씬 덧붙임 조명은 지운다**(두 벌이 겹친다). `INTERACTION` 아래 용의자 5명 덧붙임은 **그대로 둔다**

### 4-4. 조명

- 조명은 프리팹 안, `InterragationRoom` 루트 아래. **실시간**(라이트맵 굽지 않는다 — `Field_Structure.md` ⚠3 과 같은 미결)
- 취조실 분위기의 핵심이 조명이다. 시안마다 조명 구성을 다르게 해 비교한다(5장)
- 그림자는 앉은 시점의 용의자 얼굴이 어둡게 뭉개지지 않는 선에서

### 4-5. 다른 사본은 손대지 않는다

`Assets/Sleepyeon/Prefab/InterragationRoom.prefab`(김서연 — 씬에 배치 안 됨, `HelperDialogueTrigger` 가 에셋 참조로만 씀)과 `Assets/Main/Prefabs/InterragationRoom.prefab`(참조 0 인 옛 사본)은 **이번에 바꾸지도 지우지도 않는다.** 사본 정리는 별건이다(`202_interrogation.md` 79행 경고).

## 5. 1단계 — 시안 촬영 (기준 그림)

통합 세션이 한다. 지시서는 `Docs/Integration/Integration_2026-10-07_InterrogationRoomMockups.md`.

- **임시 씬**에서 꾸민다. `Main_Scene` 과 `InterragationRoom.prefab` 은 이 단계에서 바꾸지 않는다. 시안은 커밋하지 않는다
- 시안 **2~3개**. 브레인 제안 방향:
  - **A 고전 취조실** — 취조실 벽 모듈, 금속 책상 하나, 마주 보는 의자 둘, 책상 위 천장등 하나로 어둡게, 한쪽 벽에 관찰창(단방향 거울 느낌), 삼각대 카메라
  - **B 경찰서 상담실** — 같은 벽에 블라인드 창, 서류·파일 캐비닛·시계 등 소품을 더하고 조명을 밝게
  - **C (선택)** — 통합이 팩을 보고 더 어울린다고 판단한 조합
- 시안마다 **같은 네 장면**을 찍는다
  1. **앉은 시점** — 플레이어가 `SeatPos` 에 앉았을 때 카메라(높이 3.5, 아래로 20°)로, 맞은편 `SittingPivot` 에 용의자 1명이 앉은 모습. **가장 중요한 장면**(심문 내내 이 화면이다)
  2. **들어설 때** — 서 있는 높이 4 로 방에 들어서며 본 모습
  3. **전경** — 방 전체가 보이는 높은 각도
  4. **위에서** — 배치 확인용(문·책상·용의자 입장 경로)
- 시안과 함께 실측할 것

| # | 실측 | 왜 |
|---|---|---|
| 1 | seo 의자·책상을 용의자 옆에 놓았을 때 맞는 배율(⚠1) | 2.5 제안의 검증 |
| 2 | 앉은 시점에서 책상·소품이 용의자 얼굴을 가리는가 | 3장 카메라 계약 |
| 3 | 지금 방 크기(바닥 범위)와 시안의 방 크기 | 새 배치의 근거 |
| 4 | 용의자 5명의 시작 위치(`startPosition` = 씬 배치 위치)와 `SittingPivot` 까지의 직선이 시안의 벽·문을 지나는가 | 3장 입장 경로 계약 |
| 5 | 분홍 재질 수 | URP 변환 확인 |

## 6. 2단계 — 제작 (확정 2026-10-07: 시안 A)

제작 지시서: `Docs/Integration/Integration_2026-10-07_InterrogationRoomBuild.md`.

- **선행 UNITY-239 는 DONE**(2026-10-07). 용의자 방향은 의자 기준점 회전을 따른다(`alignToChairRotation`) — 3장 `YAxisFixAngle` 계약은 풀렸고, **기준점 회전을 새 방에 맞게 놓으면 된다.** 의자 좌판 높이는 `useChairHeight` 로 맞출 수 있다
- 앉은 눈높이는 **3.5 그대로**(2장 #7)

### 6-1. 합격 기준 그림

- **시안 A 의 1번 장면(앉은 시점, `A_1.png`)과 같은 방**이다. 다만 아래 6-2 로 **얼굴이 밝아진** 그림이 기준이다
- 매단 등이 앉은 시점 화면 위쪽 약 15% 를 가린다(시안 실측). 등 높이를 올리거나 위치를 옮겨 **얼굴·상체를 가리지 않게** 하는 것은 된다 — 방의 인상(매단 등이 보이는 취조실)은 남긴다

### 6-2. 얼굴 조명 (사용자 요청)

- 목표: **앉은 시점에서 용의자 얼굴 표정이 또렷이 보인다.** 지금 시안 A 는 얼굴이 어둡고 뒤 벽과 섞인다
- 방법(통합이 고른다): 용의자 얼굴을 향한 **키 라이트**(스폿, 매단 등 쪽이나 플레이어 쪽 위에서), 반대쪽 약한 **필 라이트**, 필요하면 머리·어깨 윤곽을 살리는 뒤쪽 약한 빛. 방 전체를 밝히지 않는다 — 취조실의 어두운 분위기는 유지
- **5명 모두**에서 확인한다(피부·머리색이 다르다). 그림자가 얼굴 절반을 덮지 않는다
- 값은 통합이 정하고, 앉은 시점 스크린샷으로 사용자에게 한 번 보인다(3층 느낌 — 홈 규약 4장 E)

### 6-3. 시안 실측에서 넘어온 사실 (시안 보고서)

- **배율 2.6**(⚠1 해소). seo 의자 좌판 0.51 × 2.6 ≈ 앉은 용의자 허벅지 아래 1.33. 천장 6.63
- 실내 3×2 모듈 = 19.9×13.3, 서쪽 벽 용의자용 문 구멍(폭 2.6, 가운데 z −1.01), 밖에 복도 13.3×13.3. 방 껍데기를 Z −0.52 옮겨 입장 경로가 문 구멍을 지난다(벽 충돌 0)
- 용의자 5명 시작 위치는 로컬 (−22.52, −1.67) — 복도 안. 복도도 프리팹에 넣는다
- seo 책상·의자에는 **콜라이더가 없다.** 책상에 박스 콜라이더를 단다. **seo 플레이어 의자에는 콜라이더를 달지 않는다**(ApproachPos 와 겹쳐 다시 낀다) — 옛 `Player_Chair` 박스 콜라이더만 남긴다(4-3)
- seo 모듈 피벗이 제각각이고(WallA·RoomC/H·Wall_WindowC/D 는 가운데 피벗), 벽·바닥·천장은 한 면 판이라 천장은 X 180° 뒤집는다. 취조실 벽 A/B 의 구멍 2.25×1.10 에 `WindowA` 가 맞는다
- 플레이어 시작 위치(−41.50, 0.41, −18.50)가 새 북쪽 벽에서 2.3 — 방 안이면 그대로, 벽에 걸리면 값으로 옮긴다
- 임시 씬 `Assets/Jeong/Scenes/Mockup/InterrogationRoom_Mockup.unity` 의 `Mockup_A` 가 출발점이다(커밋 안 된 파일)

### 6-4. 만들 것과 합격 조건

- 고른 시안 1번 장면(앉은 시점)이 **합격 기준**이다 — "이 그림과 같게"(6-1, 얼굴은 6-2 대로 밝게)
- `InterragationRoom.prefab` 안에서: 4-1 배율 부모 아래 seo 메시, 4-3 옛 메시 삭제, 의자 처리, 4-4 조명. 방 모양이 바뀌면 `INTERACTION` 기준점을 옮긴다(지우지 않는다)
- `Main_Scene`: 4-3 ⚠2 씬 조명 덧붙임 정리만
- `AssetDatabase.GetDependencies` 로 새로 쓰게 된 seo 에셋만 `.meta` 와 함께 `git add -f`(`201_common.md` 외부 에셋 절)
- Play 확인(합격 조건)
  1. 심문실 진입 → 트리거 `[E]` → 착석 → 용의자 선택 → 용의자가 걸어 들어와 앉는다(벽·책상을 뚫지 않는다) → 채팅 → 종료 → 용의자 퇴장, 5명 모두
  2. 앉은 시점이 고른 시안 1번 장면과 같다
  3. 쉬는 시간·2라운드·지목 화면이 그대로 동작한다
  4. 다른 구역(오프닝·현장)으로 가면 새 조명·메시가 꺼진다
  5. 콘솔 에러 0, 분홍 재질 0
  6. 끝난 뒤 `git status` 에 `Assets/Sleepyeon/Prefab/` 이 없다
  7. **일어선 뒤 플레이어가 자유롭게 걸어 나갈 수 있다.** 지금 방은 기립 지점(`ApproachPos`, 월드 약 (−47.85, −19.43))에서 `Player_Chair` 콜라이더와 `Desk` 메시 콜라이더 사이에 끼어 거의 못 움직인다(2026-10-07 미리보기 실측, main 에서도 같다). 새 배치에서 `ApproachPos` 주변을 비우고, 플레이어 캡슐(반지름 0.8·높이 4)이 지나갈 폭을 둔다
  8. **앉은 시점에서 용의자 5명 모두 얼굴 표정이 또렷이 보인다**(6-2). 매단 등이 얼굴·상체를 가리지 않는다
  9. 플레이어가 새 책상·벽을 뚫고 지나가지 못한다(콜라이더). 시작 위치에서 트리거까지 막힘 없이 간다
- **`ApproachPos` 는 바닥 높이(플레이어 루트 Y 와 같게)·Y 회전만**으로 둔다. 기립 연출이 이 점의 위치(Y 포함)와 회전(X·Z 포함)으로 그대로 돌아가기 때문이다(UNITY-239 S3 참고)
- `SittingPivot` 은 UNITY-239 통합에서 의자 가운데로 옮긴다. 새 의자로 바꿀 때도 **기준점이 의자 좌판 가운데**에 오게 둔다
- PR 은 `Assets/Main`·`Assets/Assets/seo/` 가 섞이므로 **사용자가 에디터에서 확인하고 직접 머지**한다

## 7. 하지 않는 것

- 코드 변경(`Inter_Manager`·`SuspectEntrance`·`Inter_Trigger` 등), 카메라·착석 수치, `YAxisFixAngle`
- 용의자 모델·애니메이션, UI
- 다른 심문실 사본(김서연·`Main/Prefabs`) 수정·삭제
- 라이트맵 굽기, 성능 최적화
- 현장(`Field`)·오프닝 구역

## 8. ⚠ 확인 필요

- ~~**⚠1 배율** — 제안 2.5. 시안 실측으로 정한다~~ **해소 (2026-10-07 시안 실측): 2.6**
- ~~**⚠2 씬 조명 덧붙임 정리**~~ **해소 (2026-10-07).** 시안 통합이 에디터로 확인: `Spot Light`·`Spot Light (1)` 의 자식은 둘 다 `Global Volume`(같은 프로필, Vignette·Bloom — 전역 두 벌)인데, **플레이어 카메라 `renderPostProcessing` 이 꺼져 있어 지금 화면에 효과가 없다.** 결정: 씬 덧붙임 4개(`Plane001 (1)`·`Point Light`·`Spot Light`×2)를 **자식 Volume 까지 함께 지운다** — 효과 없는 중복이고 남기면 다음 사람이 헷갈린다. 후처리를 켜는 일은 별건
- **⚠3 조명 값** — 6-2 대로 통합이 정하고 사용자에게 앉은 시점 스크린샷으로 한 번 보인다. 그 자리에서 나온 조정은 값만 고친다
