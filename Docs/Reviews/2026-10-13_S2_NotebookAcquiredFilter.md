# S2 구현 보고: 수첩 — 아직 안 주운 증거 숨기기 (UNITY-46)

- 작성: `[S2]` 세션, 2026-10-14
- 입력: `Docs/Specs/Notebook_Acquired_Filter.md` (origin/main `a0c9777`, PR #432)
- 브랜치: `feat/unity-46-notebook-filter`
- 바꾼 파일: `Assets/Sleepyeon/SourceCode/RoomInventoryManager.cs`(**김서연 폴더 — 바인딩 3-1**), 이 보고서
- 씬·프리팹·`.meta`·`NotebookManager`·다른 스크립트·`Server/`: 바꾸지 않음
- 파일 인코딩: 원래대로 UTF-8(BOM 없음)·CRLF·끝 줄바꿈 없음. 수정 뒤 다시 재서 같음을 확인했다(CRLF 665 = LF 665, 첫 바이트 `75 73 69`)

## 1. 바꾼 것

줄 번호는 이 브랜치의 `RoomInventoryManager.cs` 기준. `git diff --stat origin/main -- Assets/` → `RoomInventoryManager.cs | 99 +++-` (95 추가, 4 삭제). 지운 4줄은 `OnEnable` 의 `StartCoroutine` 한 줄, `ParseAllItems` 의 `acquiredItemIds.Clear()`·전부 획득으로 넣던 조건 줄, 첫 탭을 여는 조건 줄(처음 받을 때만으로 바뀜)이다.

| 위치 | 변경 |
|---|---|
| `ItemData` `:19` | `public int is_acquired;` 추가 |
| 필드 `:112~115` | `subscribedState`(구독 중인 `EvidenceState`)·`fetchRoutine`(진행 중 요청)·`fetchQueued`(끝난 뒤 한 번 더) |
| `OnEnable` `:157~163` | `StartCoroutine(FetchAllItemsCo())` → `SubscribeEvidenceState()` + `RequestFetch()`. **커서 두 줄은 그대로** |
| `OnDisable` `:165~180` (신규) | 구독 해제, 진행 중 요청 멈춤, 대기 플래그 지움 |
| `Update` `:182~195` | 맨 앞에 지연 구독 3줄. **커서 처리 그대로** |
| `SubscribeEvidenceState` `:197~208` (신규) | `EvidenceState.Instance` 의 `OnChanged` 구독(이미 같은 인스턴스면 그냥 둠, 바뀌었으면 옛것 해제) |
| `HandleEvidenceChanged` `:210~214` (신규) | `RequestFetch()` |
| `RequestFetch` `:217~227` (신규) | 진행 중이면 `fetchQueued = true` 만, 아니면 `FetchAllItemsCo` 시작 |
| `FetchAllItemsCo` 끝 `:246~252` | `fetchRoutine = null`, 대기 중이었으면 한 번 더 |
| `ParseAllItems` `:263~295` | 획득 목록을 `is_acquired == 1` 인 것만으로. 처음 받을 때만 첫 탭을 연다 |
| `PopulateRoomContent` `:543~547` | 주운 것이 0 개면 상세 패널을 비운다(`else` 한 갈래) |

**바꾸지 않은 것**: 커서 처리(`OnEnable`·`Update` 의 `Cursor` 4줄), 탭(`OnClickTab`)·요약문 switch·아이콘 매핑 규칙, 빈칸 6칸, `AcquireItem`, 상세·서브 팝업, 인스펙터 필드(직렬화 필드 추가·삭제·이름 변경 없음 — 새 필드는 모두 `private`), 서버 주소.

## 2. 명세 2장 → 시나리오와 코드 위치

| # | 명세 | 때 | 동작 | 코드 위치 |
|---|---|---|---|---|
| 1 | `ItemData.is_acquired` | 서버 응답 해석 | `JsonUtility` 가 `is_acquired` 를 읽는다 | `:19` |
| 2 | `is_acquired == 1` 만 | 목록을 받을 때마다 | `cachedAllItems` 는 응답 전체(설명·아이콘 조회용). `acquiredItemIds` 는 응답에서 `is_acquired == 1` 인 것만. 서버가 획득으로 안 주는 id 는 목록에서 빠진다 | `:264`(전체 보관), `:268~275`(서버 획득 집합), `:277`(빠진 것 제거), `:278~284`(새것 추가) |
| 3 | 새로 주우면 다시 받기 | 현장에서 증거를 주움 | `EvidenceState.Acquire` 성공 → `OnChanged` → `HandleEvidenceChanged` → `RequestFetch` → 다시 받아 모든 방을 다시 그림. **열린 탭은 그대로**(첫 탭으로 안 튐) | 구독 `:159`·`:197~208`, 핸들러 `:211~214`, 다시 그리기 `:288~295` |
| 3 | 〃 | 다시 하기 | `GameRestart.cs:229` 가 `EvidenceState.Refresh` → `OnChanged` → 다시 받음 → 모든 방 빈칸 | 같은 경로. 획득 0 이면 `:277` 이 목록을 비운다 |
| 3 | 〃 | 쉬는 시간 국과수 감정 | `RoundState.cs:408~415` 가 감정 상태가 바뀌면 `EvidenceState.Refresh` → `OnChanged` → 다시 받음 → `cachedAllItems` 의 `desc_after` 가 2라운드 값 | 같은 경로. 상세·슬롯 설명은 `cachedAllItems` 의 `desc_after` 에서 읽는다(`:392`·`:442`) |
| 3 | 〃 | 심문 아이템 창 열기 | `ItemSlotAcquiredFilter.cs:76` 가 `EvidenceState.Refresh` → `OnChanged` → 다시 받음(결과는 같은 서버 상태) | 같은 경로 |
| 3 | 지연 구독 | `EvidenceState` 가 이 컴포넌트보다 늦게 `Awake` | `OnEnable` 때 `Instance == null` 이면 그냥 지나가고, `Update` 첫 프레임들에서 구독 | `:185~188` |
| 3 | 구독 해제 | 컴포넌트·오브젝트가 꺼짐 | 구독 해제, 진행 중 요청 멈춤. 다시 켜지면 `OnEnable` 이 새로 받는다 | `:165~180` |
| 3-1 | 겹쳐 보내지 않기 | 요청이 진행 중인데 `OnChanged` 가 또 옴 | 새로 보내지 않고 `fetchQueued = true`. 진행 중인 요청이 끝나면 한 번 더 받는다(여러 번 와도 한 번) | `:221~225`, `:246~252` |
| 4 | 방에 주운 것 0 개 | 다시 그릴 때 | 빈칸(`unsearchedSlotPrefab`) 6칸만, 상세 패널 이름·설명은 빈 문자열, 아이콘 숨김 | 빈칸 `:515~526`(기존), 비우기 `:543~547` |
| 4 | 첫 아이템 자동 상세 | 다시 그릴 때 | 주운 것 중 첫째(아래 판단 1의 순서) | `:529~542`(기존 코드, 대상만 주운 것으로 바뀜) |
| 5 | 빈칸 6칸 | 다시 그릴 때 | 그대로. 방마다 증거 수를 드러내지 않는다 | `:515~526`(기존) |
| 6 | `AcquireItem`·브리지 | 현장에서 주움 | `EvidenceState.AcquireRoutine` 이 `BridgeToRoomInventory`(→ `AcquireItem`, 즉시 반영)를 먼저 부르고 그다음 `OnChanged`(→ 다시 받기). 다시 받은 결과에도 그 id 가 있으니 같은 결과 | `AcquireItem` `:304~311`(무수정), `EvidenceState.cs:296~304` |
| 7 | 그 밖은 그대로 | — | 커서·탭·요약문·아이콘 | 1장 "바꾸지 않은 것" |
| — | 받기 실패 | 서버 오류 | 기존대로 `[아이템 서버 연결 실패]` 에러 로그, 이전 목록 유지 | `:237`(기존) |

## 3. 판단한 것

1. **주운 순서를 지킨다.** 기존 코드가 "플레이어가 아이템을 주운 순서(`acquiredItemIds`)대로" 슬롯을 그린다(`:390` 주석). 다시 받을 때마다 목록을 서버 응답 순서(DB 순)로 새로 채우면 줍고 나서 순서가 바뀐다. 그래서 이미 들고 있던 id 는 순서를 지키고 서버가 획득으로 주지 않는 것만 빼며(`:277`), 새로 획득된 것은 응답 순서대로 뒤에 붙인다(`:278~284`). 씬을 처음 열 때(다시 하기로 씬을 다시 연 경우 포함)는 들고 있던 것이 없으므로 서버 응답 순서다.
2. **다시 받은 뒤에는 `OnClickTab` 이 아니라 `RefreshAllRooms()` 로 그린다.** `OnClickTab` 은 탭 넘김 효과음을 내고 서브 팝업을 닫는다 — 수첩이 닫힌 채 현장에서 증거를 주울 때마다 효과음이 나게 된다. `Main_Scene` 의 방 매핑 5개는 상세 패널(`detailNameText`·`detailDescText` 등)이 방마다 따로라, `RefreshAllRooms()` 가 열린 탭의 목록과 상세까지 다시 그린다(씬은 읽기만 했다). **처음 받을 때만**(`currentSelectedRoomId` 가 빈 동안) 기존처럼 `OnClickTab(첫 탭)` 을 부른다 — 기존 동작(시작 때 첫 탭)과 같다.
3. **0 개 방의 상세 비우기는 기존 `ShowDetailForMapping(mapping, "", "", null)` 을 그대로 쓴다.** 상세 패널 오브젝트 자체는 끄지 않는다 — `OnClickTab` 이 탭을 바꿀 때마다 상세 패널을 켜는 기존 규칙과 맞춘다. 비운 상태에서 서브 팝업 열기 버튼을 누르면 빈 팝업이 열린다(버튼 규칙은 범위 밖이라 그대로).
4. **요청 시작 조건은 `gameObject.activeInHierarchy`** 다. `StartCoroutine` 은 꺼진 오브젝트에서 실패하므로 그것만 막는다. 컴포넌트만 꺼질 때(`enabled = false`)는 Unity 가 코루틴을 멈추지 않으므로 `OnDisable` 에서 직접 멈추고 `fetchRoutine` 을 비운다 — 안 비우면 다시 켰을 때 "진행 중" 으로 남아 영영 안 받는다.
5. **시작 때 요청이 두 번 나간다.** `OnEnable` 의 첫 요청 + `EvidenceState.Start` 의 `Refresh` 가 낸 `OnChanged`. 겹치면 3-1 규칙대로 끝난 뒤 한 번 더 받는다. 마지막 상태를 남기기 위한 의도된 결과이고, 응답은 23행이다.
6. **획득 근거.** 명세대로 이 컴포넌트가 받은 응답의 `is_acquired` 를 쓰고, `EvidenceState` 는 "다시 받아라" 는 신호로만 쓴다. 두 곳 모두 같은 엔드포인트(`GET /api/inventory`)의 같은 필드라 `OnChanged` 뒤에는 같아진다. id 비교는 기존대로 대소문자 그대로(서버 문자열 기준)이고, `AcquireItem` 으로 다른 대소문자가 들어와도 다음 다시 받기에서 서버 값으로 바뀐다.
7. **테스트 씬(`Sleep_yeon_Scene`)**: `EvidenceState` 가 없어 구독은 안 되고(매 프레임 `null` 확인만), 처음 한 번 받은 `is_acquired` 대로 보인다. 서버 세션에 주운 것이 없으면 그 씬에서는 모든 방이 빈칸이다 — 의도된 동작이다(4장 김서연 단락에 적음).

## 4. 검증

- 배치모드 컴파일: `Unity.exe -batchmode -quit -nographics -projectPath <워크트리> -logFile <로그>` → **`error CS` 0**(5장)
- 에디터·Play Mode 확인은 워크트리에서 못 한다 → 통합 몫(6장)

## 5. 컴파일 결과

- Unity 2022.3.62f3 배치모드(`-batchmode -quit -nographics`), 워크트리에 `Library` 가 없어 전체 임포트부터 했다. `Wait-Process` 로 끝까지 기다림 → 종료 코드 0, `Exiting batchmode successfully now!`
- `Assembly-CSharp.dll` Csc → `*** Tundra build success`(두 번 모두). **`error CS` 0 건**, 이 파일 관련 경고 없음
- 임포트가 바꾼 무관한 파일 6개(`.vscode/settings.json`, `Assets/Assets/seo/.../Materials/` 재질 4개, `ProjectSettings/ShaderGraphSettings.asset`)는 `git restore` 로 되돌렸다. 커밋에는 이 파일과 보고서만 들어간다
- 컴파일 뒤에 바꾼 것은 기존 줄 `currentSelectedRoomId = "";` 끝 공백 하나를 원래대로 되살린 것뿐이다(Edit 도구가 지운 것 — 범위 밖 변경을 남기지 않으려고). 코드 의미는 같다

## 6. 통합 메모

- **코드만이라 씬 연결 없음.** 인스펙터에 새 필드 없음
- Play 확인은 명세 4장 ①~⑥ 그대로. 추가로 볼 것:
  - ② 에서 **수첩을 닫은 채** 줍고 나서 열었을 때도 그 증거가 보이는지, 줍는 순간 탭 넘김 효과음이 **나지 않는지**(판단 2)
  - ② 에서 다른 방 탭을 열어 둔 채 수첩을 닫고 → 줍고 → 다시 열었을 때 그 탭이 그대로인지
  - 콘솔에 `[아이템 서버 연결 실패]`·`[아이템 JSON 파싱 예외 발생]` 이 없는지
- 실서버 상태를 바꾸므로 끝나면 다시 하기로 되돌린다(명세 4장)

## 7. 문서 영향

- `Docs/204_rooms_notebook.md`
  - 1장 표 `RoomInventoryManager` 행: "전체 아이템을 받아 방 탭별로 슬롯 생성" → **`is_acquired == 1` 인 것만 방 탭에 슬롯, 나머지 칸은 빈칸. `EvidenceState.OnChanged` 마다 다시 받는다(열린 탭 유지)**
  - 2장 `:27`: "현재 서버 응답의 전체 아이템을 획득으로 간주(⚠ 김서연 수정 요청 …)" → **해소(UNITY-46, 2026-10-14)**. "호환 브리지, 이 클래스 무수정" 의 "무수정" 은 더는 맞지 않다(이번에 김서연 폴더를 3-1 절차로 고쳤다). "수첩 증거 페이지의 데이터 소스는 `EvidenceState.AcquiredIds`·`TryGetItem`·`OnChanged`" → **실제는 자기 `GET /api/inventory` 의 `is_acquired`, 다시 받는 신호가 `EvidenceState.OnChanged`**
  - 5장 체크리스트 "각 방의 아이템 슬롯·미획득 슬롯 표시" — 미획득은 빈칸으로 보인다는 뜻으로 맞음(그대로 둬도 됨)
- `Docs/Specs/Evidence_Acquisition.md` `:170`(처방 이행됨), `:171`(데이터 소스를 `EvidenceState` 로 하라는 권고와 실제 구현이 다름 — `Notebook_Acquired_Filter.md` 가 자기 응답 + `OnChanged` 로 정했다)
- `Docs/Specs/Field_Structure.md` 6-1 `:240` "수첩이 지금 안 주운 것까지 전부 보여 준다" — 머지 뒤 해소
- `Docs/SUMMARY.md` `:36` "방별 인벤토리 UI 의 '얻은 것만' 필터와 수첩 증거 페이지는 팀원 몫" — 머지 뒤 "수첩 방 탭은 얻은 것만(UNITY-46)" 으로
- `Docs/Planning/남은작업_2026-10-27.md` `:39` — 머지 뒤 완료 표시

## 8. 김서연에게 남길 한 단락 (UNITY-46 댓글용)

> 서연님, 수첩 `RoomInventoryManager.cs`(`Assets/Sleepyeon/SourceCode/`)를 3-1 절차(사전 알림)로 직접 고쳤습니다. **왜**: 현장에서 23개 중 10개쯤만 줍게 설계했는데, 수첩 방 탭이 서버 응답 전체를 "획득" 으로 넣고 있어(`ParseAllItems`) 안 주운 증거까지 다 읽을 수 있었고, 목록도 씬 시작 때 한 번만 받아 새로 주운 것·2라운드 감정 설명이 반영되지 않았습니다. **무엇을**: ① `ItemData` 에 `int is_acquired` 를 더하고 `ParseAllItems` 에서 `is_acquired == 1` 인 것만 `acquiredItemIds` 에 넣습니다(이미 있던 건 주운 순서 유지, `cachedAllItems` 는 전체 그대로). ② `EvidenceState.OnChanged`(줍기·다시 하기·감정 뒤에 옴)를 구독해 목록을 다시 받고 모든 방을 다시 그립니다 — 열린 탭은 그대로이고 효과음은 안 납니다(처음 받을 때만 기존처럼 첫 탭). 요청이 겹치면 끝난 뒤 한 번만 더 받습니다. 구독은 `OnEnable`/`OnDisable`, `EvidenceState` 가 늦게 생기면 `Update` 에서 합니다. ③ 주운 게 없는 방은 빈칸 6칸에 상세 패널 이름·설명을 비우고 아이콘을 숨깁니다. **안 바꾼 것**: 커서 처리 4줄, 탭·요약문 switch·아이콘 매핑, 빈칸 6칸, `AcquireItem`, 인스펙터 필드(새 필드는 전부 private). 테스트 씬에서는 서버에 주운 기록이 없으면 방 탭이 모두 빈칸으로 보이는 게 정상입니다. 자세한 줄 위치는 `Docs/Reviews/2026-10-13_S2_NotebookAcquiredFilter.md` 에 있습니다.
