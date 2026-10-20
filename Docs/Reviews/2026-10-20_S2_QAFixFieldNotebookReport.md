# S2 구현 보고 — QA 수정 나 (UNITY-271)

- 작성: `[S2 QA 수정 나]`, 2026-10-20
- 명세: `Docs/Specs/QA_Fix_Field_Notebook_Report.md` (관통 QA F13·F12·F3·F7)
- 브랜치 `fix/qa-field-notebook-report`(origin/main `f100ef6` 에서), 코드 커밋 `cff62b2`, PR https://github.com/yoonee123/CrimeScene/pull/578 — `Assets/Sleepyeon` 이 섞여 있어 **사용자가 머지**한다
- 상태: IMPLEMENTED

## 1. 고친 곳

### F13 — 방 시간 끝 → 문 닫고 문 앞으로 페이드 이동 (`Assets/Jeong/Scripts/FieldRoomTimer.cs`)

| 곳 | 내용 |
|---|---|
| `EndRoom` 436 | 조건을 `!early \|\| door == null \|\| IsLastRoom(index)` 로 — 시간 끝은 문 유무와 상관없이 `BeginRoomEnd` → `TryStartRoomEnd`(페이드) → `ApplyRoomEnd`. 일찍 나가기만 지금처럼 `Ended` + `door.Open()` + `roomLeftFormat` |
| `ApplyRoomEnd` 582~593 | 검은 순간에 `MovePlayer(exitPoint)` 뒤 문이 있으면 `door.Close(true)`·`SetEarlyExitAllowed(false)`, 문이 없으면 `doorBlocker` 켬. 상태 `Spent`·알림 `roomEndedFormat` 은 원래 코드 그대로. `exitPoint` 가 비면 옮기지도 닫지도 않는다(원래 경고 그대로 — 갇히지 않게) |
| `InteractionLocked` 119 | `inField && (endingIndex >= 0 \|\| (지금 방이 Ended))` — 시간 끝 ~ 검은 순간(약 0.4초)에도 증거·가구 조작을 막는다. 마지막 방 페이드도 같이 막힌다 |
| `roomEndedDoorFormat` 89 | 필드는 두고 툴팁만 "쓰지 않음(2026-10-20)" |
| 툴팁 29·32·35, 클래스 주석 11~14 | 새 동작에 맞게 |

- 페이드 중에는 `Update` 가 `endingIndex>=0` 분기에서 돌아가 `UpdateDoors` 를 부르지 않으므로 그 사이 문이 열리지 않는다. 검은 순간 뒤 `Spent` 방은 `UpdateDoors` 의 switch 에 없어 닫힌 채로 남고, `FindCurrentRoom` 이 건너뛰어 다시 들어갈 수 없다(닫힌 문이 막는다)

### F12 — 현장 진입 안내 즉시·그동안 입력 막기

| 곳 | 내용 |
|---|---|
| `Assets/Sleepyeon/SourceCode/HelperDialogueTrigger.cs` 47~89 | 공개 메서드 `TriggerNow()`(64) — `hasTriggered` 확인·설정 → `HideUI(nextUI)` → `timeScale 0` → `FreezePlayer(true)` → `ShowUI` → `ShowSequence`/`WaitAndFinish`. `OnTriggerEnter` 는 Player 확인·`playerObject` 채우기 뒤 `TriggerNow()` 만 부른다(동작 같음). 다른 줄·인스펙터 필드·에셋 가드는 그대로. Edit 도구로 고쳐 편집 권한 확인을 거쳤다 |
| `FieldRoomTimer.cs` 105~107 | 선택 필드 `[Header("진입 안내 (선택)")] HelperDialogueTrigger entryGuide` |
| `EnterField` 296~300 | 구역 전환의 검은 순간(= `OnZoneChanged`, `RequestZone` 의 `UIFocus.ReleaseAll` 뒤)에 `entryGuide` 가 있으면 `UIFocus.Acquire(this)`·대기 표시 |
| `Update` 204 | 대기 중이고 `ScreenFader` 가 페이드 중이 아니면 `ShowEntryGuide()` — `InterrogationGuide.TryOpenPending` 과 같은 패턴 |
| `ShowEntryGuide` 304~315 | `entryGuide.playerObject` 가 비면 `ResolvePlayer()` 의 root 로 채운 뒤 `TriggerNow()`, 그다음 `UIFocus.Release` (트리거 진입 때만 채워지던 `playerObject` 를 즉시 호출에서도 채워 `FreezePlayer` 가 동작하게) |
| `LeaveField` 335·`CancelEntryGuide` | 기다리는 중 현장을 떠나면(F9 등) 차단을 푼다 |

- 같은 판에서 두 번 뜨지 않는다: `TriggerNow` 가 `hasTriggered` 로 막고, 이미 뜬 뒤 트리거 상자에 닿아도 `OnTriggerEnter` 첫 줄이 막는다. 현장에 다시 들어오면 페이드 동안만 잠깐 막았다가(안내는 안 뜸) 바로 풀린다
- `entryGuide` 가 비면 아무것도 하지 않는다 → 지금처럼 트리거 진입식

### F3 — Tab 수첩 = 지금 방 탭 (`Assets/Jeong/Scripts/NotebookToggle.cs`)

| 곳 | 내용 |
|---|---|
| 21~22, `Start` 70~73 | 선택 필드 `RoomInventoryManager roomInventoryManager`, 비면 `FindObjectOfType` (notebookManager 와 같은 관례) |
| `Open` 148 | `OpenNotebook()` 뒤 `SelectCurrentRoomTab()` |
| `SelectCurrentRoomTab` 154~175 | `FieldRoomTimer.Instance?.CurrentRoomId` 가 null 이면 아무것도 안 함. 있으면 `roomContentMappings` 에서 그 방의 `roomPageObject` 를 찾고, 그것이 **탭 페이지 자체이거나 그 안에 있는** `tabPages` 인덱스(`IsChildOf`)로 `SwitchTab(i)` → `OnClickTab(mapping.roomId)`. 못 찾으면 아무것도 안 함 |
| `IsSameRoom` 178 | `RoomInventoryManager.IsRoomMatch`(private) 와 같은 규칙 — `keep` 과 `room_keep` 을 같게 본다 |

- 명세의 `Array.IndexOf(tabPages, roomPageObject)` 대신 `IsChildOf` 로 찾는다. 방 페이지가 탭 페이지 자체면 결과가 같고, 방 페이지들이 한 탭 페이지 안의 자식이어도 동작한다(어느 구조인지 씬 텍스트로 단정하지 않으려고). 인덱스는 코드에 박지 않았다
- `RoomContentMapping` 은 struct 라 null 비교는 하지 않는다
- 탭 이름표 엇갈림(F2)은 통합 1단계 몫 — 그 전에는 강조 이름표가 틀려 보일 수 있다

### F7 — 감정 보고서 아이템 이미지 (`Assets/Jeong/Scripts/ForensicsReportPanel.cs`)

| 곳 | 내용 |
|---|---|
| 18~19 | 선택 필드 `Image iconImage` |
| `Show` 74, `ShowIcon` 87~94 | `Resources.Load<Sprite>("ItemIcons/" + itemId)`(`ItemInventoryManager.cs:104` 와 같은 경로) — 있으면 넣고 켜고, 없으면 끈다. 필드가 비면 아무것도 안 함. `Show(string)` 시그니처 그대로 |

## 2. `exitPoint` 확인 (텍스트, `Assets/Jeong/Prefabs/Field.prefab`)

Transform 계층을 따라 월드 좌표를 계산했다(문짝 폭은 경첩 → 문간 막이 중심 거리의 두 배로 어림).

| 방 | exitPoint | 경첩 | openAngle | 열린 문짝 ↔ exitPoint | 문간 중심 ↔ exitPoint |
|---|---|---|---|---|---|
| room_stay | (188.0, 0, 0.6) | (187.31, 0, 1.86) | 90 | 약 0.43 m | 1.4 m |
| room_keep | (200.0, 0, 0.6) | (199.31, 0, 1.86) | 90 | 약 0.43 m | 1.4 m |
| room_lodging | (212.0, 0, 0.6) | (211.31, 0, 1.86) | 90 | 약 0.43 m | 1.4 m |
| room_panel | (194.0, 0, −0.6) | (193.34, 0, −1.86) | −90 | 약 0.39 m | 1.4 m |
| room_press | (206.0, 0, −0.6) | (205.34, 0, −1.86) | −90 | 약 0.39 m | 1.4 m |

- 다섯 방 모두 문짝이 복도 쪽으로 열리고, **열린 문짝** 끝이 exitPoint 에서 약 0.4 m 떨어진다 — 캡슐 반지름에 따라 스칠 수 있는 거리다
- 다만 새 흐름에서는 방 안에 들어서면 문이 이미 닫혀 있고(진행 중), 검은 순간에 옮긴 바로 뒤 `Close(true)` 로 즉시 닫는다. 그래서 exitPoint 에 서 있을 때 문짝은 닫혀 있어 겹치지 않는다고 본다. 닫힌 문짝·문간 막이와는 1.4 m 떨어져 `Close` 의 문간 끼임 판정에도 걸리지 않는다
- 고치지 않았다. 통합이 Play 로 본다(특히 시간 끝 직전에 문간에 서 있어 문이 열려 있던 경우 — 그때도 `Close(true)` 는 옮긴 뒤라 문간 밖 판정)

## 3. 진입 안내 2번째 줄 새 문구 제안 ⚠

- 지금: "방에 들어가면 문이 닫히고, 2분이 지나야 열린다."
- 제안: **"방에 들어가면 문이 닫힌다. 2분이 지나면 문 앞 복도로 나오고, 그 방에는 다시 못 들어간다."** ⚠ 3층에서 사용자 확인
- 3번째 줄 "증거를 다 찾았으면 문 앞에서 E 를 두 번 눌러 먼저 나올 수 있다." 는 일찍 나가기가 그대로라 맞다

## 4. 인스펙터 연결 (통합 몫)

- `FieldRoomTimer.entryGuide` ← `Field/FieldEntryGuide` 의 `HelperDialogueTrigger` (F12). 진입 안내 `messages[1]` 문구(3장 제안 ⚠), 지시서의 `messages[4]` 동쪽 문구
- `NotebookToggle.roomInventoryManager` — 비어도 `FindObjectOfType` 로 찾는다. 씬에 `RoomInventoryManager` 가 둘 이상이면 연결
- `ForensicsReportPanel.iconImage` ← `RoundUI/BreakPanel/ForensicsReportPanel/Box` 안의 아이콘 Image. Box 를 심문실 안내판 `GuideUI/GuideRoot/Card` 모양으로(RoundedRect Sliced, 테두리 `#2E5877`·안 `#122536`, Pretendard Medium 굵은 제목) (F7)
- 2층: 방 시간 끝 → 검은 화면 → 문 앞(문 닫힘)·다시 못 들어감, 마지막 방 → 심문실, 일찍 나가기 그대로 / 현장 들어서자마자 안내·그동안 이동 안 됨 / 방에서 Tab → 그 방 탭 / 감정 보고서 아이콘
- 3층: 페이드 이동 느낌, 보고서 모양

## 5. 검증

- 배치모드 컴파일(C: 여유 116 GB): `Csc … Assembly-CSharp.dll`, `Tundra build success`, `error CS` 0. `Library/ScriptAssemblies/Assembly-CSharp.dll` 에 `TriggerNow`·`SelectCurrentRoomTab`·`ShowIcon`·`ShowEntryGuide`·`entryGuide` 가 들어갔다. Library 가 없던 첫 임포트라 컴파일 뒤 에셋 임포트 중 `timeout`(590 초)으로 끝났다 — 컴파일 판정은 유효
- `git diff --stat origin/main...HEAD`: 위 4개 `.cs` + 이 보고서. `.unity`·`.prefab`·`.meta` 0, `Assets/Sleepyeon` 은 `HelperDialogueTrigger.cs` 하나
- Play 확인은 하지 않았다(워크트리에 에디터 없음) — 통합 2층
- 보고 직전 `find_worktree_procs.ps1 -Path <이 워크트리>`: CANDIDATE 0

## 6. 명세와 다르게 한 것

- F3: `Array.IndexOf` 대신 `IsChildOf` 로 탭 인덱스를 찾는다(1장 F3 — 같은 결과 + 자식 구조도 동작)
- F12: `TriggerNow` 를 부르기 전에 비어 있는 `playerObject` 를 Jeong 쪽에서 채운다 — 팀원 파일은 명세대로 메서드 하나만 늘렸다
- 나머지는 명세대로

## 문서 영향

- `Specs/Field_Room_Door.md` 2·4-3·4-5·5·6-1: 시간 끝 = 문 유무와 상관없이 페이드 이동(문 앞 exitPoint, 문 닫힘 → 닫힘 상태). 끝남 상태는 일찍 나가기만 거친다. 페이드 중 조작 잠금
- `204_rooms_notebook.md`: Tab 으로 열면 현장 방 안에서는 그 방 탭. 현장 진입 안내는 페이드가 끝나면 바로 뜨고 그동안 조작이 막힌다(`FieldRoomTimer.entryGuide`, `HelperDialogueTrigger.TriggerNow`)
- `202_interrogation.md`: 감정 보고서에 아이템 이미지(`Resources/ItemIcons/<item_id>`)
