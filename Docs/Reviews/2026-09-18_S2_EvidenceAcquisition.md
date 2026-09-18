# S2 구현 보고: 증거 획득 — 서버 획득 상태·API와 현장 획득 스크립트 (UNITY-42)

- 세션: `[S2 증거 획득]`, 2026-09-18. 브랜치 `feat/evidence-acquisition` (origin/main `b9470da` 기준, 명세 PR #198)
- 명세: `Docs/Specs/Evidence_Acquisition.md` (확정). 참고 `Docs/206_server.md` 2·4장, `Docs/202_interrogation.md` 1장, `Docs/201_common.md` 4·5장
- 범위: `Server/`(상태·API·테스트), `Assets/Jeong/Scripts/`(신규 3개 + `ChatManager.cs` 최소 수정), 이 보고서. 씬·프리팹·`.meta`·팀원 폴더·DB 무수정
- 검증: `cd Server && npm ci && npm test` — **77개 전부 통과** (변경 전 67개 → 후 77개, +10). 워크트리 배치모드 컴파일 결과는 3장

---

## 1. 변경 파일

| 파일 | 변경 | 명세 |
|---|---|---|
| `Server/lib/state.js` | 루트 상태에 `acquired_item_ids: []` 추가(`createInitialRootState`), `normalizeRoot` 에서 배열 보정(배열 아니면 빈 배열, 문자열 아닌 항목·빈 문자열·중복 제거). 저장소 메서드 `getAcquired()`(복제본) · `acquire(itemId)`(멱등, 빈 id 는 예외) · `resetAcquired()`. 셋 다 기존 `commit` 큐를 타므로 저장 실패 시 메모리 불변. `reset(suspectId)` 는 `...current` 를 펼치므로 획득 목록을 건드리지 않는다 | 3-1 |
| `Server/index.js` | 상수 `NOT_ACQUIRED_MESSAGE`(export). `GET /api/inventory` 항목마다 `is_acquired`(0/1), 루트 `acquired_count`. `POST /api/inventory/acquire`(400/404/409/멱등), `POST /api/inventory/reset`. `POST /api/chat` 증거 거절에 `NOT_ACQUIRED` 조건 추가, 우선순위 `NOT_ACQUIRED → ITEM_ALREADY_USED → NO_EVIDENCE_LEFT`, `NOT_ACQUIRED` 의 `response` 만 고정 안내 문구(나머지는 기존 `rejectReply`) | 3-2 |
| `Server/test/state.test.js` | 테스트 5개 추가 (초기 빈 배열·파일 저장, acquire 멱등·복원·복제본, normalizeRoot 보정, resetAcquired 가 용의자·지목 유지, reset(suspectId) 가 획득 유지) | 3-3 |
| `Server/test/api.test.js` | `fakePool` 에 가짜 `items` 5건(`FAKE_ITEMS`, 그중 `fixed_vase` 는 `is_takeable 0`) 응답 추가. 테스트 5개 추가 (inventory `is_acquired`·`acquired_count`, acquire 400/404/409/멱등/대소문자, reset 이 DB 미호출·용의자 불변, chat `NOT_ACQUIRED` 거절 후 획득하면 통과, 거절 우선순위 3단). **기존 증거 제출 테스트 6개에 `s.store.acquire(...)` 선행 줄 추가**(아래 4장) | 3-3 |
| `Assets/Jeong/Scripts/EvidenceState.cs` | 신규. `Instance`·`IsReady`·`AcquiredIds`·`IsAcquired`·`TryGetItem`·`Refresh`·`Acquire`·`ResetAll`·`OnAcquired`·`OnChanged`, DTO `EvidenceItem`(최상위, snake_case). `Start` 에서 `Refresh`, 실패 시 5초 뒤 1회 재시도. `RoomInventoryManager.AcquireItem` 호환 브리지 | 4-1 |
| `Assets/Jeong/Scripts/EvidencePickup.cs` | 신규. 트리거 안 E 키 획득, `Player` 태그 진입/이탈 + 재진입 보정(`ClosestPoint`), `PlayerController.IsBlocked` 존중, `OnChanged` 구독으로 획득 상태 반영 | 4-2 |
| `Assets/Jeong/Scripts/EvidenceToast.cs` | 신규. `OnAcquired` → `format` 으로 `seconds` 표시(겹치면 교체). `OnChanged` → `pickupRoot` 아래 `EvidencePickup`(비활성 포함) 활성/비활성 동기화 | 4-3 |
| `Assets/Jeong/Scripts/ChatManager.cs` | 3곳만: 상수 `NotAcquiredMessage`("아직 확보하지 못한 증거입니다."), 거절 문구 선택에 `NOT_ACQUIRED` 분기, `rejectReason` 주석. 나머지 흐름(안내창·말풍선 없음·첨부 해제·카운터 반영)은 기존 그대로 | 4-4 |

`.meta` 는 만들지 않았다(통합이 에디터로 생성).

## 2. 테스트 수

| 파일 | 전 | 후 |
|---|---|---|
| `api.test.js` | 24 | 29 |
| `prompt.test.js` | 12 | 12 |
| `state.test.js` | 12 | 17 |
| `suspects.test.js` | 8 | 8 |
| `tension.test.js` | 11 | 11 |
| **합계** | **67** | **77** |

## 3. 배치모드 컴파일

| 항목 | 값 |
|---|---|
| 명령 | `"C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe" -batchmode -quit -nographics -projectPath <이 워크트리> -logFile <이 워크트리>\Logs\s2_compile.log` |
| 결과 | 종료 코드 0, `Batchmode quit successfully invoked - shutting down!` / `Exiting batchmode successfully now!` |
| `error CS` | **0** (`grep -c "error CS"`) |
| 비고 | 워크트리에 `Library` 가 없어 전체 임포트 뒤 컴파일. 에디터가 `.vscode/settings.json`·`ProjectSettings/ShaderGraphSettings.asset` 을 바꿨으나 `git checkout` 으로 되돌렸다. 새 스크립트 3개의 `.meta` 도 에디터가 만들었는데, 이 세션은 `.meta` 삭제 권한이 없어 **워크트리에 untracked 로 남아 있고 커밋하지 않았다**(통합이 에디터로 생성하는 방식 유지, UNITY-206 확정). 이 워크트리를 정리할 때 함께 지워진다 |

## 4. 명세와 다르게 한 것·판단

| 항목 | 내용 | 이유 |
|---|---|---|
| 기존 테스트 6개 수정 | 증거를 제출하는 기존 테스트(`chat: 증거 등급 반영…`, `증거 세션 단위 2·3 / 4 / 5·6 / 7`, `reset-tension: …`)에 `await s.store.acquire(id)` 를 제출 앞에 넣었다. 단언은 바꾸지 않았다 | 명세 3-2 대로 미획득 증거는 `NOT_ACQUIRED` 로 **먼저** 거절되므로, 획득 없이 제출하던 기존 테스트는 그대로 두면 깨진다. 기존 단언이 검사하던 규칙(등급·횟수·재제출)은 유지된다 |
| `fakePool` 에 `items` 응답 | 가짜 풀이 `SELECT … FROM items` 와 `WHERE item_id = ?` 에 5건을 돌려준다 | acquire 의 404/409 와 inventory 의 `is_acquired` 를 API 경로로 검증하려면 DB 조회가 필요하다. 실제 DB 는 쓰지 않는다 |
| 획득 id 의 표기 | `acquire` 는 DB 가 돌려준 `item_id` 표기를 저장하고, 판정(chat·inventory)은 대소문자를 무시한다 | 기존 `used_item_ids` 재제출 판정이 대소문자를 무시하므로 같은 규칙으로 맞췄다. 명세에 명시가 없어 서버 관례를 따랐다 |
| `acquire` 응답의 `item_id` | 요청 표기가 아니라 DB 표기(정본)를 돌려준다 | 클라이언트 캐시 키를 서버와 같게 하기 위해 |
| `EvidencePickup.HideWhenAcquired` 공개 getter 추가 | 명세 4-2 의 공개 멤버 두 개(`ItemId`·`IsAcquired`) 외에 읽기 전용 getter 하나 | 4-3 의 `EvidenceToast` 가 "획득했고 숨기기 옵션이 켜진 것"만 끄기 위해 필요했다. 옵션이 꺼진 증거를 토스트가 끄면 안 된다 |
| `EvidenceToast.pickupRoot` 가 비면 | `FindObjectsOfType<EvidencePickup>(true)` 로 씬 전체(비활성 포함) | 명세는 `pickupRoot` 를 대상으로 적었다. 인스펙터 미연결 시에도 "다시 하기" 복구가 동작하게 폴백을 뒀다. 연결하면 명세 그대로 |
| 이벤트 지연 구독 | `EvidencePickup`·`EvidenceToast` 는 `OnEnable` 에 `EvidenceState.Instance` 가 아직 없으면 `Update`/`Start` 에서 다시 구독한다 | `Awake` 순서를 보장할 수 없다(둘 다 `GameManager` 자식이어도 마찬가지). 구독 실패로 조용히 동작하지 않는 것을 막는다 |
| `EvidencePickup.OnDisable` 의 안내 숨김 | `playerInside` 였을 때만 `promptUI` 를 끈다 | `promptUI` 를 여러 증거가 공유하므로, 다른 증거가 띄운 안내를 무관한 오브젝트의 비활성화가 끄지 않게 |
| `Refresh` 중복 호출 | 진행 중이면 끝난 뒤 한 번 더 돈다 | 획득 직후 `Refresh` 가 겹쳐도 마지막 상태를 놓치지 않게 |
| 브리지 대상 탐색 | `FindObjectOfType<RoomInventoryManager>(true)` (비활성 포함) | 현장에서 줍는 동안 수첩은 보통 닫혀(비활성) 있다. 없으면 아무것도 하지 않는다. 팀원 코드는 고치지 않았다 |
| `is_takeable` 판정 | `Number(item.is_takeable)` 이 0 이면 409 | MySQL 이 `TINYINT`/`BOOLEAN` 을 숫자로 돌려주므로 문자열 `"0"` 도 안전하게 0 으로 본다 |

명세의 ⚠ 항목(DB `is_used_in_int` 되돌리기, 방 이름표)은 손대지 않았다.

## 5. API 응답 예시 (메모리 서버, 가짜 `items` 2건)

`POST /api/chat` 미획득 증거 거절 (`start` 직후, 질문 8·증거 1 그대로):

```json
{
  "success": true, "suspect_id": "swan",
  "response": "그 증거는 아직 확보하지 못했습니다.",
  "emotion": "normal", "tension": 25, "tensionDelta": 0, "bpm": 75,
  "evidenceValid": false, "deceptive": false, "caseResolved": false, "isRetried": false,
  "questions_left": 8, "evidence_left": 1,
  "leaked": false, "pressure": 0, "evidenceDelta": 0,
  "evidenceRejected": true, "rejectReason": "NOT_ACQUIRED"
}
```

`POST /api/inventory/acquire {"item_id":"dress"}` → 200 (두 번째 호출은 `already: true`):

```json
{ "success": true, "item_id": "dress", "already": false, "acquired_item_ids": ["dress"] }
```

`POST /api/inventory/acquire {"item_id":"nope"}` → 404 · `{}` → 400:

```json
{ "success": false, "code": "ITEM_NOT_FOUND", "message": "등록되지 않은 item_id: nope", "item_id": "nope" }
{ "success": false, "code": "ITEM_ID_REQUIRED", "message": "item_id 가 필요합니다." }
```

`GET /api/inventory` (dress 획득 뒤):

```json
{
  "success": true, "total_items": 2, "acquired_count": 1,
  "inventory": [
    { "item_id": "dress", "room_id": "room_keep", "item_name": "드레스", "desc_after": "찢긴 드레스",
      "is_takeable": 1, "is_used_in_int": 0, "is_acquired": 1 },
    { "item_id": "yearbook", "room_id": "room_lodging", "item_name": "졸업앨범", "desc_after": "졸업앨범",
      "is_takeable": 1, "is_used_in_int": 0, "is_acquired": 0 }
  ]
}
```

`POST /api/inventory/reset` → 200:

```json
{ "success": true, "acquired_item_ids": [] }
```

`NOT_TAKEABLE`(409) 은 `{ "success": false, "code": "NOT_TAKEABLE", "message": "획득할 수 없는 증거입니다: <id>", "item_id": "<id>" }`. 실제 DB 는 23건 전부 `is_takeable 1` 이라(명세 1장) 실서버에서는 나오지 않는다.

## 6. 인스펙터 연결 메모 (명세 7장 재료, 통합 세션용)

### 6-1. `EvidenceState` (씬에 1개)

- 배치: `GameManager` 자식으로 빈 오브젝트 `EvidenceState` → 컴포넌트 `EvidenceState`. 상시 활성
- 필드: `serverBaseUrl` 기본 `http://15.165.65.99:3000` (다른 스크립트와 동일, 로컬 테스트 시 바꾸되 커밋하지 않는다)
- 씬에 둘 이상 있으면 두 번째부터 경고 후 컴포넌트 비활성

### 6-2. `EvidenceToast` (씬에 1개)

- 배치: `GameManager` 자식 `EvidenceToast` → 컴포넌트 `EvidenceToast`. 상시 활성(꺼져 있으면 획득 안내·복구 동기화가 멈춘다)
- 필드
  - `label`: 상시 캔버스의 `TMP_Text` 하나(예: `InterUI` 나 별도 `FieldUI` 캔버스의 `EvidenceToastText`). 스크립트가 표시할 때 켜고 끝나면 끄므로 **초기 상태는 비활성으로 저장**해도 된다
  - `seconds`: 2 · `format`: `「{0}」 확보` (기본값 그대로)
  - `pickupRoot`: 현장 루트 `Field`(그 아래의 `EvidencePickup` 전부를 획득 여부에 맞춰 켜고 끈다). 비우면 씬 전체 폴백

### 6-3. `EvidencePickup` (증거 오브젝트 23개 각각)

- 오브젝트: 큐브 등 콜라이더 **`isTrigger` 체크** (미체크면 경고 로그, 진입 판정 안 됨). 이름을 `item_id` 로 두면 `itemId` 필드를 비워도 된다
- 필드
  - `itemId`: DB `item_id`(비면 오브젝트 이름). 명세 5장 표대로 방별 배치
  - `promptUI`: 공유 안내 오브젝트 하나(예: `Field` 캔버스의 `EvidencePrompt`, 텍스트 "[E] 조사하기"). 초기 비활성. 문구는 그 텍스트가 정한다
  - `hideWhenAcquired`: true (기본)
  - `player`: 비워 두면 `Player` 태그로 탐색 (활성 플레이어만 찾히므로 구역별 플레이어 셋이 있어도 된다)
- 플레이어 쪽: `Player (Field)` 에 `Player` 태그 + `PlayerController`(`IsBlocked` 판정에 씀). 없으면 차단 판정 없이 진행

### 6-4. 프롬프트 오브젝트

- `Inter_Trigger.interrogationUI` 와 같은 방식의 `GameObject` 하나. 여러 `EvidencePickup` 이 같은 것을 가리켜도 된다. 획득하거나 트리거를 벗어나면 꺼진다

### 6-5. Play Mode 확인 순서 (명세 7장)

1. `Field` 진입 → 콘솔 `[EvidenceState] 증거 23개, 획득 N개`
2. 큐브 앞에서 안내 표시 → E → 토스트 `「드레스」 확보`, 큐브 비활성
3. `검증: Interrogation 으로` → 얻은 증거 제출은 통과, 안 얻은 증거는 안내창 "아직 확보하지 못한 증거입니다."(말풍선 없음, 첨부 해제, 질문 수 불변)
4. `curl -X POST <서버>/api/inventory/reset` → `EvidenceState.Refresh()`(또는 구역 재진입) → 큐브 복구

## 7. 팀원 전달 (명세 8장, 이 PR 에서 고치지 않음)

명세 8장 표 그대로. 추가로 김서연 쪽 `ItemData` 에 `int is_acquired` 를 넣으면 `ParseAllItems` 에서 `is_acquired == 1` 만 획득으로 채울 수 있다. `AcquireItem(string)` 시그니처는 이 PR 의 브리지가 호출하므로 바꿀 때 알려 달라.

## 8. S3 확인 요청 (명세 9장 2번)

- 3-2 거절 우선순위와 질문·긴장도 불변: `api.test.js` `chat: 거절 우선순위 …`, `chat: 미획득 증거는 NOT_ACQUIRED …`
- 4-2 `IsBlocked`·재진입: `EvidencePickup.Update`(컨트롤러 없으면 통과), `OnEnable` 의 `IsPlayerInsideTrigger`
- `OnAcquired` 가 `already=true` 에 발행되지 않는지: `EvidenceState.AcquireRoutine` 의 `newlyAcquired`
- 브리지가 `RoomInventoryManager` 부재 시 안전한지: `BridgeToRoomInventory` (null 이면 반환, 예외는 격리)
- `ChatManager` 기존 거절 경로: 문구 선택 한 줄만 바뀌었고 `ITEM_ALREADY_USED`·`NO_EVIDENCE_LEFT` 결과는 이전과 같다
