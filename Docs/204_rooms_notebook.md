# 204 — 방별 증거 인벤토리 · 수첩 · 조력자 · 문 · 커서 (Assets/Sleepyeon)

> 소유: 슬립연. 스크립트 `Assets/Sleepyeon/SourceCode/`, 프리팹 `Assets/Sleepyeon/Prefab/`, 테스트 씬 `Sleep_yeon_Scene.unity`.
> 기획 근거: `100_game_design.md` 4장(장소·증거), 7장(조작). 서버: `206_server.md` 4장.
> **2026-09-16 갱신.** `CanvasMouseController` 에 더해 **수첩(`NotebookManager`)이 `Main_Scene` 에 올라가 있다** (PR #87·#88). 열고 닫는 키는 **Tab** 이다. `RoomInventoryManager`·`HelperDialogueTrigger`·`DoorController`·`Stopwatch` 는 아직 `Main_Scene` 에 없다. (2026-10-14: `RoomInventoryManager` 는 메인 씬에 있고(`201_common.md` 3장), `HelperDialogueTrigger` 는 현장 `Field.prefab` 안에 있다 — 아래 1장 표)

## 1. 구성 요소

| 클래스 | 역할 | public API |
|---|---|---|
| `RoomInventoryManager` | `GET /api/inventory` 로 전체 아이템을 받아 **`is_acquired == 1` 인 것만 방(room_id) 탭별** 로 슬롯 생성, 나머지 칸은 빈칸(`unsearchedSlotPrefab`, 방마다 6칸). **`EvidenceState.OnChanged` 마다 다시 받아 모든 방을 다시 그린다 — 열린 탭은 그대로**(2026-10-14 UNITY-46, 코드 PR #435). 슬롯 클릭 → 우측 상세 패널(이름·요약·아이콘) → 서브 팝업(전체 설명 `desc_after`, 큰 이미지). 탭 전환·팝업 효과음 | `OnClickTab(roomId)`, `RefreshAllRooms()`, `AcquireItem(itemId)`, `OnClickOpenSubDetail(roomId)`. 최상위 DTO `ItemData`, `ItemResponse.ParseItemsFromJson` |
| `NotebookManager` | 탭 N개(페이지·버튼·메모 입력창). **탭 i 의 버튼 이름표·`OnClickTab` = `RoomInventoryManager.roomContentMappings[i]` 의 방, 페이지 = `tabPages[i]`**(2026-10-20 관통 QA F2, #574 — 이름표가 엇갈려 있던 것을 맞춤): 0 심사 사무실 · 1 숙소 · 2 프레스 룸 · 3 대기실 · 4 짐 보관소 · 5 용의자(방 호출 없음). 게임 오브젝트 이름(`Waiting room` 등)은 옛 이름 그대로다. 메모는 `PlayerPrefs["NotebookMemo_Tab_i"]` 에 즉시 저장(한글 조합 문자열 포함) | `OpenNotebook()`, `CloseNotebook()`, `SwitchTab(int)` |
| `NotebookToggle` (Jeong) | **Tab 키로 수첩 열기/닫기.** 현장 방 안에서 열면 **그 방 탭**으로 연다(`FieldRoomTimer.CurrentRoomId` → `roomContentMappings` 의 그 방 페이지가 든 `tabPages` 인덱스 → `SwitchTab`·`OnClickTab`, 인스펙터 `roomInventoryManager` 비면 찾음 — 2026-10-20 UNITY-271 F3). `Main_Scene` 에서 수첩을 여닫는 공식 경로다. `closeOnStart` 로 시작 시 닫고, `disableEscToggle` 로 `NotebookManager` 의 ESC 처리를 비활성화한다. 심문 중에도 열 수 있다. **2026-10-14 구역 가드 (UNITY-252, 코드 PR #427, `Specs/Notebook_Zone_Guard.md`)**: `GameFlowManager.OnZoneChanged` 를 구독해 **구역이 바뀌면 열린 수첩을 소리 없이 닫고**(`notebookPanel.SetActive(false)`) 자기 차단을 푼다 — 수첩을 연 채 전환돼 새 플레이어가 막히던 문제. Tab 은 **허용 구역(`allowedZones`, 기본 Field·Interrogation)에서만** 연다 — 오프닝·엔딩에서는 무반응, 이미 열린 수첩을 닫는 Tab 은 언제나 받는다. 관리자가 없는 씬(연습 씬 등)은 어디서나 Tab | `IsOpen`, `Open()`, `Close()`, `Toggle()`. 인스펙터 `notebookManager`, `toggleKey`(기본 Tab), **`allowedZones`(기본 Field·Interrogation — 오프닝에서도 열게 하려면 `Opening` 을 더한다)** |
| `HelperDialogueTrigger` | **2026-10-20(UNITY-271 F12)**: 공개 `TriggerNow()` — 현장 진입 안내는 `FieldRoomTimer.entryGuide`(= `Field/FieldEntryGuide`)가 구역 전환 페이드가 끝나자마자 이것으로 띄운다(그동안 조작 막음, 같은 판 한 번). 트리거 진입 시 `Time.timeScale = 0`, 플레이어·카메라 스크립트 비활성, 조력자 대사를 `messageTime` 간격으로 순차 출력 → 종료 후 `[M]` 안내 UI(`nextUI`) 표시. **현장에서는 방마다가 아니라 현장 진입 때 한 번 (2026-10-14, 현장 후속 PR #470)**: 다섯 방 트리거(`room_*_Trigger`)는 꺼 두었고(지우지 않음, 문구 남음 — 스크립트도 그대로), 시작 자리 바로 앞 `Field/FieldEntryGuide` 가 첫 걸음에 안내 4줄을 띄운다(2026-10-15 방 문 UNITY-258 씬 PR #505 부터 **5줄** — `Specs/Field_Room_Door.md` 5장)(대사창 `FieldUI/HelperDialogue` — 정서윤 `Field.prefab` 안, `nextUI` 비움, `messageTime` 2). 한 번 뜬 뒤 다시 안 뜨고(`hasTriggered`), 다시 하기(`GameRestart`, 씬 재로드)면 다시 뜬다. 근거 `Reviews/2026-10-14_Integration_FieldFollowup.md` 4장 | 인스펙터 `messages[]`, `messageTime` |
| `DoorController` | 플레이어가 `openDistance` 안에서 M 키 → 플레이어 반대편으로 `openAngleY` 회전, `autoCloseDelay` 후 자동 닫힘. 열릴 때 `interrogationRoomObject.SetActive(true)` | `OpenDoor()`, `CloseDoor()` |
| `CanvasMouseController` | UI 캔버스 `OnEnable/OnDisable` 에서 `playerController.isUIActive` 토글 + 커서 잠금/해제 + 커서 텍스처(`cursorTexture` 가 비면 텍스처를 바꾸지 않아 기본 커서). **`Main_Scene` 의 `InterUI`·`SuspectUI` 두 곳은 2026-10-16 부터 `cursorTexture` 를 비웠다**(UNITY-259 통합 씬 PR #508, 사용자 확정 — `Assets/Sleepyeon/Image/cursor.png` 의 검은 화살표가 어두운 심문실에서 안 보였다. 씬 값만 바꿨고 스크립트·그림 파일은 그대로) | 인스펙터 `playerController`, `cursorTexture`, `hotspot` |
| `MouseInteractor` (`MouseInteractor1.cs`) | 시작 시 커서 표시·텍스처 | ⚠ 파일명≠클래스명이라 컴포넌트가 로드되지 않음 (S3 M4) |
| `Stopwatch` | 240초 카운트다운 `00:MM:SS:ms`, 60초 이하 점멸 + 경고음 루프, 0 에서 정지 | 인스펙터 `countdownTime` |

## 2. 방·아이템 매핑

- 탭 = `RoomContentMapping` 목록(인스펙터). 각 항목: `roomId`, 페이지 오브젝트, 슬롯 부모, 큰 흰 배경, 상세 패널(이름·설명·아이콘), 서브 팝업(이름·설명·아이콘·큰 이미지·열기/닫기 버튼)
- `room_id` 매칭은 대소문자 무시, `room_` 접두어 유무 무시
- 아이템 → 방 배정은 `GetRoomIdFromItemId` switch (`100_game_design.md` 4.2 표). ⚠ DB `room_id` 가 있으므로 switch 대신 DB 값을 쓰는 방향 검토
- 상세 패널 요약문은 코드 안 switch (`case "alimony": …` 23건). DB `desc_after` 의 앞부분을 줄인 문장이며 `item_id` 23개와 인물명은 DB 와 일치한다(2026-09-17 확인). 방 배치는 DB `room_id` 로 거른다 — 방은 `room_stay`·`room_keep`·`room_lodging`·`room_panel`·`room_press` 5곳이다 (`100_game_design.md` 4장)
- 아이콘 매핑: `iconMappings[]`(matchKey → Sprite). `Resources/ItemIcons` 와 중복 경로 (⚠ 하나로)
- 획득 상태 `acquiredItemIds` 는 **자기 응답에서 `is_acquired == 1` 인 것만** 넣는다(DTO `ItemData` 에 `int is_acquired`. 이미 있던 id 는 주운 순서 유지, 새로 획득된 것은 응답 순서로 뒤에. `cachedAllItems` 는 설명·아이콘 조회용으로 응답 전체). ~~현재 서버 응답의 전체 아이템을 획득으로 간주(⚠ 김서연 수정 요청)~~ **해소 (2026-10-14, UNITY-46 — 코드 PR #435, `Specs/Notebook_Acquired_Filter.md`. 김서연 폴더를 바인딩 3-1 절차로 고쳤다).** **획득의 정본은 서버**다(2026-09-18 UNITY-42): `GET /api/inventory` 의 `is_acquired`, 현장에서 줍는 흐름은 `Assets/Jeong` 의 `EvidencePickup` → `EvidenceState.Acquire` 이고, 성공하면 `EvidenceState` 가 이 클래스의 공개 API `AcquireItem(itemId)` 를 호출한다(호환 브리지, 즉시 반영). 수첩 방 탭의 데이터 소스는 **자기 `GET /api/inventory` 의 `is_acquired`** 이고, `EvidenceState.OnChanged`(줍기·다시 하기·감정 뒤)는 다시 받으라는 신호로만 쓴다(구독은 `OnEnable`/`OnDisable`, `EvidenceState` 가 늦게 생기면 `Update` 에서. 요청이 겹치면 끝난 뒤 한 번만 더). 주운 것이 0 개인 방은 빈칸 6칸에 상세 패널 이름·설명을 비우고 아이콘을 숨긴다. **다시 하기는 씬 재시작으로 비워진다**(재로드 뒤 첫 요청과 `EvidenceState.Start` 의 `Refresh` 가 낸 `OnChanged` 로 받는다)

## 3. 조력자·문 흐름 (`InterragationRoom.prefab`, Sleepyeon 버전)

```
플레이어가 HelperDialogueTrigger 진입 → timeScale 0, 조작 정지 → 대사 N개 (WaitForSecondsRealtime) → 대사창 off, timeScale 1 → nextUI "[M]" 표시
DoorController: 거리 ≤ openDistance && interactText 활성 && M → 문 열림 → interrogationRoomObject 활성 → autoCloseDelay 후 닫힘
```

⚠ `HelperDialogueTrigger` 가 대사 중 파괴·비활성되면 `Time.timeScale` 이 0 으로 남는다 (S3 L3). `OnDisable` 에서 복구 필요.

## 4. 알려진 문제 (2026-09-09)

| # | 내용 | 권고 |
|---|---|---|
| H2 | `RoomInventoryManager.Update` 가 매 프레임 `Cursor.lockState = None`, `Start` 가 `inventoryPanel` 을 강제로 켬. `PlayerController.Update` 의 매 프레임 잠금과 실행 순서 경쟁 → 통합 시 인벤토리 클릭 불가 또는 시점 튐. **2026-09-18 실제 발현**: `Main_Scene` 의 `Noteebook_Canvas` 에 붙은 이 컴포넌트의 `inventoryPanel` 이 캔버스 자신(항상 활성)이라 플레이 중 커서가 프레임 단위로 깜빡였다. 임시 조치는 씬에서 `inventoryPanel` 을 **None 으로 비움**(PR #206 — `Panel` 로 바꾸면 `Start()` 의 `SetActive(true)` 가 수첩을 열린 채 시작시켜 폐기, `Reviews/2026-09-18_Integration_NotebookCursorFlicker.md`). 비워도 수첩 열고 닫기·커서·방 탭은 `NotebookToggle`·`UIFocus`·`PlayerController` 경로로 정상 | **김서연: `OnEnable`·`Update` 의 `Cursor` 줄 4개를 지운다.** 커서는 `PlayerController` 가 `UIFocus` 로 관리하고 수첩 열고 닫기는 `NotebookToggle` 이 `UIFocus` 를 잡는다(`201_common.md` 4.2) |
| ~~H2~~ | ~~`NotebookManager.OnGUI` 의 `e.Use()` 가 ESC 를 전역 소비~~ | **해결 (2026-09-14, PR #87·#88).** `NotebookToggle` 이 Tab 키로 여닫고 `disableEscToggle` 로 ESC 처리를 끈다 |
| M4 | `MouseInteractor1.cs` 파일명/클래스명 불일치 | 파일명을 `MouseInteractor.cs` 로 (에디터에서 rename, guid 유지). `CanvasMouseController` 와 기능 중복 정리 |
| M6 | 최상위 `ItemData/ItemResponse` 가 Jiho 중첩 DTO 와 이름 충돌. `item_icon` 필드는 서버가 주지 않음, `is_takeable` 누락, 빈 목록을 실패로 취급 | 공용 DTO |
| M7 | 서버 주소 하드코딩 | `ServerConfig` |
| ~~L3~~ | ~~`"fire extinguisher"`(공백) vs `fire_extinguisher`~~ — **해소** (2026-09-17 확인, DB·클라이언트 모두 언더스코어) | — |
| L3 | `Stopwatch.timerText` 자동 탐색 실패 시 매 프레임 NRE | null 가드 |

## 5. 테스트 체크리스트

- [ ] 탭 4개 전환, 각 방의 아이템 슬롯·미획득 슬롯 표시
- [ ] 슬롯 클릭 → 상세 → 서브 팝업 열기/닫기, 효과음
- [ ] 수첩 **Tab** 토글, 탭 전환 시 메모 유지, 재시작 후 메모 복원 (메모 입력창은 `TMP_InputField` 로 교체 예정 — UNITY-209)
- [ ] 조력자 대사 중 이동 불가, 종료 후 [M] 안내 → 문 열림 → 자동 닫힘

---
**관련 문서**: `100_game_design.md` · `201_common.md` · `206_server.md` · `202_interrogation.md`

## 용의자 탭 (2026-09-23, UNITY-222·224 — `Assets/Jeong`)

수첩의 **여섯 번째 탭**이다. 방 탭과 같은 얼개를 쓰되 좌우가 반대다.

- 왼쪽 페이지: 상단 중앙 초상화, 하단에 설명 카드(**방 탭 상세보기 카드를 복제**해 씀) — 이름·프로필·관계
- 오른쪽 페이지: 용의자 5명 스크롤 목록(**방 탭 아이템 목록을 복제**해 씀) — 썸네일·이름·한 줄 요약
- 값은 서버 `GET /api/suspects`(이름·`profile`·`relations`)와 `Assets/Resources/SuspectPortraits/<id>.png`
- 탭 버튼: 수첩 배경 그림에 탭 모양이 **5개만** 그려져 있어, 여섯 번째는 같은 스프라이트를 `RectMask2D` 로 잘라 붙였다(새 에셋 없음)
- `NotebookManager`(김서연)는 고치지 않았다 — `tabPages`·`tabButtons` 배열에 한 칸 늘리고 공개 `SwitchTab`·`OpenNotebook` 만 쓴다. `memoInputs` 는 원래 0개라 메모 키가 밀릴 일이 없었다
