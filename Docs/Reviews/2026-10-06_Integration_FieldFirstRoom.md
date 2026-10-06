# 통합 보고: 현장 틀 1단계 — 대기실과 복도 한 구간, 치수 확정 (UNITY-235)

- 세션 `[통합]`, 2026-10-06. 입력 `Docs/Integration/Integration_2026-10-06_FieldFirstRoom.md`
- 명세 `Docs/Specs/Field_Structure.md`, 도면 `Docs/Specs/Field_Layout.svg`
- 에디터: 메인 트리 `C:\Unity\Workspace\CrimeScene`, Unity 2022.3.62f3, MCP for Unity(`CrimeScene@8d79f934fce3cecd`) — 지시서에는 MCP 가 `ECONNREFUSED` 라고 적혀 있었으나 세션 시작 때 연결돼 있어 에디터 작업을 이 세션이 직접 했다
- 브랜치 `feat/unity-235-field-step1`. 씬(`Assets/Main/Main_Scene.unity`)은 바꾸지 않았다

---

## 1. 치수 측정 (지시서 3장)

에디터 프리뷰 씬에 모듈 프리팹 인스턴스를 놓고 렌더러·콜라이더 bounds 와 메시 정점 좌표로 쟀다.

| # | 항목 | 실측 |
|---|---|---|
| 1 | `W_6x` X 길이 | **6.000 m** (공칭. 메시는 양 끝에 0.063 씩 겹침 여유가 있어 렌더 6.126). **`x` = 1 m** |
| 2 | `W_1x`·`W_2x`·`W_3x` | 정확히 1·2·3 m |
| 3 | `W_6x` Y 높이 | **3.000 m** (모든 벽 모듈 동일) |
| 4 | `Floor_12x4` X·Z | 12 × 4 정확 |
| 5 | `Floor_10x10` X·Z | 10 × 10 정확 |
| 6 | `W_6x_Door` 문 구멍 | 콜라이더 사이 1.00 m, **문틀 안쪽 실제 통로 0.954 m**, 높이 **2.30 m**(문틀 안 2.297). 참고: `W_6x_DoorDouble` 은 1.98 × 2.31 |
| 7 | `Door_Metal_Gray` | 1.001 × 2.297 → 6번 구멍에 정확히 맞는다. 단 **솔리드 BoxCollider** 이고 여는 스크립트가 없다(Animator `Door.controller` 의 `Door_open` 0.83초만 있음). 닫아 두면 통로를 막는다 |
| 8 | 천장 | **`Floor_*` 는 양면 메시다** — 윗면 `Floor_Rock_Gray`, 아랫면 `Roof_Plate`(천장 타일) 재질. 같은 `Floor_*` 를 회전 없이 y = 3 에 놓으면 아래에서 천장으로 보이고 콜라이더도 있다. `Police Department/Prefabs/Modules/Ceiling` 은 2.55 × 2.55 단면 평면·콜라이더 없음 → 쓰지 않는다 |

**추가 사실**

- **벽은 단면이다.** 앞면(+Z)만 있고 두께 0.08 m(메시 z 0.047~0.126). 뒤에서는 컬링돼 안 보인다. 복도와 방이 공유하는 벽은 **등을 맞댄 두 장**이 필요하다
- **플레이어가 모듈보다 컸다.** 씬의 `Player (Field)`(= `Player.prefab`)는 CharacterController radius 0.8, height 4, 카메라 눈높이 4 m. 지름 1.6 m 로는 단문(0.954 m)을 못 지나가고 키·눈높이가 천장 3 m 를 넘는다. → 브레인 결정으로 실척 `Player_Field.prefab` 신설(3장)

## 2. 확정 치수와 도면에서 바뀐 것 (브레인 회신 2026-10-06)

| | 도면(이전) | 확정 |
|---|---|---|
| 복도 | 36 × 4, 천장 3 | **36 × 4**, 천장 3 — `Floor_12x4` ×3 |
| 방 5개 | 10 × 8 × 3 | **12 × 8 × 3** — 바닥·천장 `Floor_12x4` ×2, 12 = `W_6x`×2(문 벽은 `W_3x`+`W_6x_Door`+`W_3x`), 8 = `W_6x`+`W_2x` |
| 문 | 폭 1.6 | **`W_6x_Door` 단문, 통로 0.95 × 2.30**, 방 벽 가운데 |
| 문짝 | — | **1단계는 문틀만**(문짝은 틀이 다 선 뒤 결정) |
| 천장 | — | `Floor_*` 를 y = 3 에 |
| 플레이어 | — | `Player_Field.prefab` r 0.3 / h 1.8 / 눈높이 1.6, `moveSpeed` 3.0 |

벽 패널이 경계선에서 안쪽으로 0.047 … 0.126 m 를 차지하므로 실제 내부는 각 변에서 약 0.13 m 줄어든다(12 × 8 → 약 11.75 × 7.75). 계약 숫자는 브레인이 "내부 가용 12 × 8 × 3" 으로 갱신한다.

## 3. 만든 것

### 3-1. `Assets/Jeong/Prefabs/Field.prefab` (신규)

- `Field_Mock.prefab` 복제, 루트 이름 `Field`, 루트 (200, 0, 0)
- 김서연 `Assets/Sleepyeon/Prefab/Field.prefab` 의 조력자 트리거 5개(`HelperDialogueTrigger`)를 **같은 계층 경로·같은 위치**로 복사: `Room_room_keep/room_keep_Trigger`, `Room_room_panel/room_panel_Trigger`, 루트의 `room_lodging_Trigger`·`room_stay_Trigger`·`room_press_Trigger`. 참조(`InterragationRoom.prefab`, `Door_M_open.prefab`) 유지
- `EvidencePickup` 23개(`itemId` 빈 값 → 오브젝트 이름 사용, `hideWhenAcquired = true`) 유지, `FieldUI`(`EvidencePrompt`·`EvidenceToastText`) 유지
- 새 자식 `Frame/`
  - `Corridor_West` — 복도 서쪽 구간 x −18 … −6, z −2 … 2. 바닥·천장 `Floor_12x4`, 북쪽 벽(대기실과 공유, 복도 쪽 면) `W_3x`+`W_6x_Door`+`W_3x`, 남쪽 `W_6x`×2, 서쪽 끝 `W_2x`×2, **`TempEndCap_E_A`·`_B`**(동쪽 임시 마감 `W_2x`×2 — 2단계에서 복도를 이으며 지운다), 점광원 `Light_Corridor`
  - `Room_room_stay_Shell` — 대기실 x −18 … −6, z 2 … 10(중심 (−12, 0, 6)). 바닥·천장 `Floor_12x4`×2씩, 남쪽 벽(방 쪽 면) `W_3x`+`W_6x_Door`+`W_3x`, 북 `W_6x`×2, 서·동 `W_6x`+`W_2x`, 점광원 `Light_Room`
  - 조명은 Point, range 10, intensity 3, 그림자 없음 — Play 확인용 기본값이다(⚠3 조명 예산은 미결)
- 삭제: 모의본 바닥 Plane(`Floor`, 60 × 40 — 새 바닥과 같은 높이라 z-fighting), `FloorPlate` 5개, TMP `Label` 5개
- **`Room_*` 부모 5개를 확정 배치의 방 중심으로 옮겼다**: stay (−12, 0, 6), keep (0, 0, 6), lodging (12, 0, 6), panel (−6, 0, −6), press (6, 0, −6). 모의본 배치(한 줄, z = 0)대로 두면 숙소 증거 6개가 새 복도 한가운데(x −12 … −8)에 떠 있게 돼서다. 증거는 부모 기준 상대 위치 그대로이고 **23개를 줄이지 않았다.** 부모 아래에 있던 조력자 트리거 2개는 **월드 위치를 그대로 유지**했다
- `makeup_bag` 을 대기실 중앙 (부모 기준 (0, 0.5, 0))으로. 그 자리에 있던 `training` 은 `makeup_bag` 의 옛 자리 (−2, 0.3, 0)로 바꿨다. 대기실에는 그 방 증거 5개가 다 들어 있다(2단계에서 샘플 1개로 줄인다)

### 3-2. `Assets/Jeong/Prefabs/Player_Field.prefab` (신규)

- `Player.prefab` 복제(태그 `Player`, `PlayerController`·`CharacterController`·자식 `Main Camera`)
- CharacterController **radius 0.3, height 1.8, center (0, 0.9, 0)**, step 0.3 그대로. 카메라 local y **1.6**. `moveSpeed` 3.0 그대로
- 카메라 near clip 0.3 → **0.05**(이 세션이 정한 값). 반지름이 0.3 으로 줄어 벽에 붙었을 때 0.3 이면 벽을 뚫어 보일 수 있어서다
- 원본 `Player.prefab` 은 바꾸지 않았다(세 구역 공유)

### 3-3. 쓴 모듈 프리팹 — 피벗 포함

| 용도 | 프리팹 | 크기 | **피벗** | 앞면 |
|---|---|---|---|---|
| 바닥·천장 | `Floors_Ceilings/Floor_12x4` | 12 × 4 | **+X+Z 모서리** — −X·−Z 방향으로 뻗는다 | 윗면 바닥, 아랫면 천장(양면) |
| 벽 6 m | `Walls/W_6x` | 6 × 3 | **가운데**(x −3 … +3) | +Z (z 0.047 … 0.126) |
| 벽 3 m | `Walls/W_3x` | 3 × 3 | **오른쪽 끝**(x −3 … 0) | +Z |
| 벽 2 m | `Walls/W_2x` | 2 × 3 | **오른쪽 끝**(x −2 … 0) | +Z |
| 벽 1 m | `Walls/W_1x`(측정만) | 1 × 3 | **오른쪽 끝**(x −1 … 0) | +Z |
| 문 벽 | `Walls/W_6x_Door` | 6 × 3, 통로 0.954 × 2.30 | **가운데**, 구멍도 가운데 | +Z |
| 문짝 | `Doors/Door_Metal_Gray`(측정만, 쓰지 않음) | 1.0 × 2.3 | 경첩 쪽 모서리(x −1 … 0) | — |

배치 요령(다음 네 방에 그대로 쓴다): 벽은 **로컬 z = 0 을 경계선에 두고, 로컬 +Z 가 보이는 쪽(방 안)을 향하게** 회전한다. 회전 Y 0 → +Z, 180 → −Z, 90 → +X, 270 → −X. 오른쪽 끝 피벗 모듈은 회전 후 뻗는 방향이 바뀐다(Y 180 이면 +X 쪽, 90 이면 +Z 쪽, 270 이면 −Z 쪽으로 뻗음).

## 4. Play 확인 (지시서 5장) — 씬 저장 안 함

방법: `Main_Scene` 에 `Field.prefab`·`Player_Field.prefab` 을 **임시 인스턴스**(`Field_TEMP`, `Player_Field_TEMP` — 월드 (184, 0, 0), 동쪽을 봄)로 놓고, `GameFlowManager` Field 구역의 roots·player 와 `EvidenceToast.pickupRoot`·`label` 을 임시로 그것에 연결, 임시 `FieldUI` 에 `FieldPrompt` 를 붙였다(씬의 기존 `Field` 와 같은 연결). Play → `GameFlowManager.GoField()`. 끝난 뒤 **씬을 저장하지 않고 다시 열어** `TEMP` 0개·dirty false 를 확인했다.

이동은 `CharacterController.Move` 로 실제 충돌을 거쳐 걸렸다. 키 입력(E)은 자동화가 안 돼 `EvidenceState.Acquire` 를 직접 불렀다(2026-10-06 FieldInteraction 통합과 같은 방식).

| # | 확인 | 결과 |
|---|---|---|
| 1 | 복도 → 대기실 | ✅ 문 앞 (188, 0) → 방 안 (188, 5.95) 까지 끼지 않고 통과. 나올 때도 통과 |
| 2 | 벽 | ✅ 대기실 북·서·동, 복도 남·서·임시 동쪽 마감 모두 **막힘**. 벽 경계선에서 0.48 m 앞에 멈춤(반지름 0.3 + 패널 두께·skin). 빠져나간 곳 없음 |
| 3 | 천장·바닥 | ✅ 스크린샷상 이음새 벌어짐 없음(`Floor_12x4` 경계·벽 모서리) |
| 4 | `makeup_bag` | ✅ 트리거 진입 → `"[E] 조사하기"` 표시(`FieldPrompt` 경유), `Acquire` → 서버 기록 `[EvidenceState] 획득 makeup_bag, 총 3개`, `makeup_bag` 비활성. 토스트는 표시 시간 2초가 지난 뒤 확인해 문구는 보지 못했다(라벨 연결은 확인) — 아래 ⚠A |
| 5 | 조력자 트리거 | ✅ 5개 모두 `hasTriggered = true`, 연출 뒤 `Time.timeScale` 1 복귀. **단 순간이동으로만 닿았다** — 아래 ⚠B |
| 6 | 1인칭 체감 | 아래 |
| 7 | 콘솔 | ✅ 에러 0. 분홍색 재질 0(첫 프레임의 하늘색은 비동기 셰이더 컴파일 자리표시로, 다음 프레임에 정상) |

**6번 체감.** 눈높이 1.6 m 에서 12 × 8 × 3 방은 **"넓은 회의실·교실" 정도**로 읽힌다. 체육관처럼 느껴지지는 않는다 — 천장 3 m 가 머리 위를 눌러 줘서 공간이 퍼지지 않는다. 다만 지금은 텅 비어 있어 넓어 보이고, 0.4 m 증거 큐브가 바닥에서 아주 작게 보인다. 가구가 들어가면 적당해질 것으로 본다. 복도 4 m 폭은 여유 있게 읽힌다. **판단: 12 × 8 유지로 충분하다.** 줄인다면 12 × 6(`W_6x` 한 장)이 다음 후보다.

스크린샷(로컬, 커밋 안 함): `Temp/Shots/field_step1_corridor2.png`(복도), `field_step1_room_from_door.png`(문에서 본 방), `field_step1_room_corner.png`(구석에서 본 방).

### Play 중 발견 — 결정 필요

- **⚠A 증거 트리거가 실척 플레이어에게 작다.** 모의본 증거는 큐브 스케일 0.4 × BoxCollider 1.5 = **월드 0.6 m** 트리거다. r 0.3 플레이어는 큐브 중심에서 약 0.6 m 안(거의 닿을 만큼)까지 가야 안내가 뜬다 — 0.4 m 앞에서 뜨는 것을 확인했고, 0.8 m 앞이면 캡슐이 트리거에 기하학적으로 닿지 않는다. r 0.8 플레이어 기준 크기였다. 명세 5-1 의 "트리거 콜라이더(크기 1.5)" 를 **월드 1.5 m** 로 읽을지 정해 달라 — 2단계에서 샘플 5개를 만들 때 반영한다
- **⚠B 조력자 트리거 5개가 건물 밖에 있다.** 다섯 개 모두 월드 (180, 0, 0) = 로컬 (−20, 0, 0) 에 겹쳐 있고 크기 1 m 이다. 새 틀의 서쪽 벽은 로컬 x −18 이라 **걸어서는 닿지 않는다**. 모의본 바닥(60 × 40) 위였을 때는 닿았다. 위치는 김서연 몫이라 옮기지 않았다 — UNITY-227 에 함께 전달 필요
- **⚠C 백그라운드 에디터.** Play 중 에디터가 백그라운드면 프레임이 안 돌아 트리거가 오지 않는다. 런타임 `Application.runInBackground = true` 로 풀었다(PlayerSettings 는 안 건드림)

## 5. 부수 발견 — 김서연 코드가 프리팹 에셋을 더럽힌다

`Field.prefab` 첫 저장 때 `Assets/Sleepyeon/Prefab/Door_M_open.prefab`(CanvasGroup 추가)·`InterragationRoom.prefab`(`guideText` 끊김)이 함께 디스크에 쓰였다. `HelperDialogueTrigger` 의 `ShowUI`/`HideUI`(`Assets/Sleepyeon/SourceCode/HelperDialogueTrigger.cs:126`·`:142`)가 **프리팹 에셋을 직접 참조한 채 `AddComponent<CanvasGroup>`** 해서 Play 중 에셋을 바꿔 두고, 에디터의 에셋 저장 때 flush 된 것으로 보인다. 두 파일은 `git restore` 로 되돌렸고 커밋하지 않았다. 브레인이 UNITY-227 에 전달한다. 이번 Play 뒤에는 재발하지 않았다(`git status` 확인).

## 6. git — 쓰는 에셋만 (지시서 6장)

- `AssetDatabase.GetDependencies(Field.prefab, Player_Field.prefab)` 로 의존 목록을 뽑았다(`Edit > Select Dependencies` 와 같은 결과)
- `Assets/Assets/seo/` 의존 **30개** + 각 `.meta` 30개 + 경로 폴더 `.meta` 9개 = **69개를 `git add -f`**. 30개 원본 합계 **123.9 MB**(가장 큰 파일 16.8 MB — `Wall_Stucco_White_MaskMap.tga`·`Windowframe_MaskMap.tga`). LFS 없음
  - 머티리얼 5(`Floor_Rock_Gray`·`Roof_Plate`·`Wall_Stucco_White`·`Other_WoodBlack_Tiled`·`Windowframe`), 메시 5, 프리팹 5(`Floor_12x4`·`W_2x`·`W_3x`·`W_6x`·`W_6x_Door`), 텍스처 15
  - `Floor_Marble_MaskMap.tga` 는 `Floor_Rock_Gray.mat` 이 마스크로 참조해서 딸려 왔다
- seo 밖의 의존(조력자 트리거가 참조하는 김서연 프리팹과 그 하위 에셋 등)은 **전부 이미 git 에 있음**을 확인했다
- `git status`: 커밋 뒤 남은 변경은 `Packages/manifest.json`·`packages-lock.json`(MCP 줄, 원래 커밋하지 않음)뿐. `seo/` 의 다른 파일은 ignore 상태 그대로

## 7. 문서 영향

- `Docs/Specs/Field_Structure.md` 4장(레이아웃 치수 10 × 8 → 12 × 8, 방 중심의 x 간격, 문 폭 1.6 → 0.95), 5장(계약 "내부 가용 12 × 8 × 3", 개인 테스트는 `Player_Field.prefab`), 5-1(증거 트리거 크기 ⚠A), 7장(살릴 것에 `Player (Field)` → `Player_Field.prefab` 교체 추가) — **브레인이 갱신 중**
- `Docs/Specs/Field_Layout.svg` — 방 12 × 8, 문 0.95 — **브레인이 갱신 중**
- `Docs/201_common.md` 3장 — `Field` 정본이 `Assets/Jeong/Prefabs/Field.prefab` 으로 돌아오고 Field 구역 플레이어가 `Player_Field` 로 바뀐다. **씬 교체는 2단계이므로 그때** 고친다
- 2단계 씬 교체 때 다시 걸 연결: `GameFlowManager` Field 구역 roots·player, `EvidenceToast.pickupRoot`·`label`, `FieldUI` 에 `FieldPrompt`(root·label = `EvidencePrompt`) 와 `EvidencePrompt` 문구 비우기 — 지금 씬의 `Field` 인스턴스 오버라이드 6건이 이것이다

## 8. 하지 않은 것

- 씬 변경(`Field`·`Player (Field)` 교체) — 2단계
- 방 네 개, 복도 나머지 24 m — 2단계
- 증거 23 → 5 — 2단계
- 문짝, 가구, 라이트맵
- `Field_Mock.prefab`·`Assets/Sleepyeon/Prefab/Field.prefab` 삭제
