---
task: UNITY-42
role: S2
---
# 명세: 증거 획득 — 현장에서 줍고, 얻은 것만 수첩·심문에 보인다

- 작성: `[브레인] CrimeScene` 세션, 2026-09-18. **상태: 확정**(⚠ 항목은 제안값). 근거: 현장 설계서(김서연, 2026-09-18 사용자 전달)와 사용자 결정 "구현 범위는 스크립트 셋 — 현장에서 아이템을 찾아 얻는 것, 얻은 것만 수첩에 보이는 것, 얻은 것만 심문에서 제출하는 것"
- Jira **UNITY-42**(증거 획득 상호작용). 관련: UNITY-213(모의 배치, 통합), UNITY-46(수첩 증거 리스트, 한지호·김서연), UNITY-70(구역 전환 시 상태 유지 — 이 명세로 흡수: 상태가 서버에 있으므로 전환과 무관), UNITY-97(제한 시간 종료 전환 — 별도 명세)
- 담당: 정서윤. 범위: **`Server/`(API·상태·테스트) + `Assets/Jeong/Scripts/`(신규 3개)**. 팀원 코드는 8장의 요청으로 전달. 씬·프리팹 연결은 통합(7장)
- 계획 항목 B(현장 증거 획득)의 스크립트 부분. 맵·증거 3D 에셋(A, 채연주)은 기다리지 않는다 — 통합이 기본 도형으로 모의 배치한다(UNITY-213)

---

## 1. 현재 상태 (2026-09-18 조사)

| 곳 | 사실 |
|---|---|
| 서버 | `GET /api/inventory` 가 DB `items` 23개를 `item_id, room_id, item_name, desc_after, is_takeable(전부 1), is_used_in_int` 로 준다. **"얻었다"는 상태는 어디에도 없다.** `POST /api/chat` 의 증거 거절 검사는 세션 횟수·재제출만 본다 |
| `ItemInventoryManager`(Jiho, Main_Scene) | 응답 순서대로 고정 슬롯 23개를 전부 채운다. 얻지 않은 증거도 심문에 낼 수 있다 |
| `RoomInventoryManager`(Sleepyeon, Sleep_yeon_Scene) | 방 탭별 슬롯. `acquiredItemIds` 를 **응답 전체로 채워** 전부 획득으로 본다. `AcquireItem(itemId)` 공개 API 는 있으나 호출부 없음 |
| `NotebookManager`(Sleepyeon, Main_Scene) | 탭·메모만. 증거 목록은 UNITY-46 에서 들어온다 |
| 현장 | Main_Scene 에 현장 구역 없음. `GameZone.Field` 는 예약만 돼 있다 |

## 2. 설계 원칙

1. **획득 상태의 정본은 서버다.** 심문 상태(`interrogation_state.json`)와 같은 저장소에 `acquired_item_ids` 를 둔다. 구역 전환·씬 재로드·재시작과 무관하게 유지되고(UNITY-70 흡수), "다시 하기"가 한 번에 지운다. DB 는 바꾸지 않는다(한지호 의존 없음)
2. **규칙은 서버가 지킨다.** 얻지 않은 증거는 UI 가 숨기든 말든 `POST /api/chat` 이 거절한다. UI 필터는 표시용이다
3. **클라이언트는 `EvidenceState` 하나로 묻는다.** 획득 여부·목록·이벤트를 여기서만 가져간다. 팀원 UI 는 `is_acquired` 필드(서버) 또는 `EvidenceState` 이벤트 중 편한 쪽을 쓴다
4. 상호작용은 기존 심문석과 같은 방식이다 — **트리거 안에서 E 키**(`Inter_Trigger` 패턴). 마우스 클릭 획득은 두지 않는다(1인칭 커서 잠금과 충돌)
5. 3D 에셋·방 모양에 의존하지 않는다. 획득 오브젝트는 "콜라이더 + `EvidencePickup` 컴포넌트"면 무엇이든 된다

## 3. 서버 (`Server/`)

### 3-1. 상태 (`lib/state.js`)

루트 상태에 `acquired_item_ids: string[]` 추가(`createInitialRootState`, `normalizeRoot` 에서 배열 보정). 저장소 메서드:

```js
store.getAcquired()                 // string[] (복제본)
await store.acquire(itemId)         // 없으면 추가, 있으면 그대로. 갱신된 배열 반환
await store.resetAcquired()         // 비운다
```

`store.reset(suspectId)`(용의자별 초기화)는 획득 목록을 **건드리지 않는다.**

### 3-2. API (`index.js`)

| 메서드 | 경로 | 요청 | 응답 | 규칙 |
|---|---|---|---|---|
| GET | `/api/inventory` | — | 기존 필드 + **`is_acquired`(0/1)** 각 항목, 루트에 `acquired_count` | 기존 호출자 무영향(필드 추가만) |
| POST | `/api/inventory/acquire` | `{item_id}` | `{success, item_id, already: bool, acquired_item_ids}` | `item_id` 비면 400 `ITEM_ID_REQUIRED`. DB 에 없으면 404 `ITEM_NOT_FOUND`. `is_takeable` 이 0 이면 409 `NOT_TAKEABLE`. 이미 있으면 200 `already: true`(멱등) |
| POST | `/api/inventory/reset` | — | `{success, acquired_item_ids: []}` | 획득 목록만 비운다. DB `is_used_in_int` 는 건드리지 않는다(⚠ 아래) |
| POST | `/api/chat` | (기존) | (기존) | **증거 거절 검사에 한 조건 추가**: `is_item` 인데 `item_id` 가 획득 목록에 없으면 Gemini 를 부르지 않고 `evidenceRejected: true, rejectReason: "NOT_ACQUIRED"`. 질문·긴장도 불변. `response` 는 고정 문구 `"그 증거는 아직 확보하지 못했습니다."`(용의자 대사가 아니라 시스템 안내 — 클라이언트가 안내창에 띄운다) |

거절 우선순위: `NOT_ACQUIRED` → `ITEM_ALREADY_USED` → `NO_EVIDENCE_LEFT`(얻지 않은 증거를 세션 횟수와 무관하게 먼저 걸러낸다).

⚠ 확인 필요: DB `is_used_in_int` 는 플레이를 넘어 남는다(`POST /api/inventory/use` 가 TRUE 로만 바꾼다). "다시 하기"(N)에서 되돌리려면 DB 쪽 `POST /api/inventory/unuse-all` 같은 것이 필요하다 — 이 명세 범위 밖, UNITY-71/N 에서 다룬다.

### 3-3. 테스트 (`test/`)

- `state.test.js`: 초기 `acquired_item_ids` 빈 배열, `acquire` 멱등·저장 후 복원, `resetAcquired`, `reset(suspectId)` 가 획득 목록을 유지
- `api.test.js`: `GET /api/inventory` 에 `is_acquired` 가 붙고 acquire 뒤 1 로 바뀜, acquire 400/404/409/멱등, reset, **chat 에서 미획득 증거 → `NOT_ACQUIRED` 거절(Gemini 미호출·`questions_left` 불변)**, 획득 뒤에는 통과. 기존 테스트 전부 통과

## 4. 클라이언트 (`Assets/Jeong/Scripts/`, 신규 3개)

### 4-1. `EvidenceState` (씬에 1개, `GameManager` 자식)

```csharp
public class EvidenceState : MonoBehaviour {
    public static EvidenceState Instance { get; }
    public bool IsReady { get; }                       // 첫 Refresh 완료
    public IReadOnlyCollection<string> AcquiredIds { get; }
    public bool IsAcquired(string itemId);
    public bool TryGetItem(string itemId, out EvidenceItem item);   // 이름·방·설명 (서버 응답 캐시)
    public void Refresh();                             // GET /api/inventory → 캐시·획득 집합 갱신 → OnChanged
    public void Acquire(string itemId, System.Action<bool> onDone = null);  // POST acquire → 성공 시 집합 갱신, OnAcquired(itemId), OnChanged
    public void ResetAll(System.Action<bool> onDone = null);                 // POST reset → 집합 비움, OnChanged
    public event System.Action<string> OnAcquired;    // 이번에 새로 얻은 것만 (already=true 면 발행 안 함)
    public event System.Action OnChanged;             // Refresh·Acquire·Reset 뒤
    [SerializeField] string serverBaseUrl = "http://15.165.65.99:3000";
}
[System.Serializable] public class EvidenceItem { public string item_id, room_id, item_name, desc_after; public int is_takeable, is_used_in_int, is_acquired; }
```

- `Start` 에서 `Refresh()`. 실패하면 로그 남기고 `IsReady=false` 유지, 5초 뒤 1회 재시도
- **호환 브리지**: `OnAcquired` 발행 직후 씬에 `RoomInventoryManager` 가 있으면 그 공개 API `AcquireItem(itemId)` 를 호출한다(팀원 코드 무수정으로 방별 인벤토리가 갱신되게). 없으면 아무것도 안 한다
- 통신은 프로젝트 관례(`UnityWebRequest` + `JsonUtility`, DTO 는 snake_case). 응답 `inventory` 배열은 `ItemInventoryManager` 와 같은 껍데기(`{success, total_items, inventory[]}`)

### 4-2. `EvidencePickup` (현장의 증거 오브젝트마다 1개)

> **2026-10-06 변경 (UNITY-236).** 안내는 `promptUI` 를 직접 켜는 대신 **`FieldPrompt` 를 거친다**(`promptText` 로 문구를 준다). `promptUI` 필드는 `FieldPrompt` 가 없을 때의 폴백으로 남아 있다. 획득 로직은 그대로다.

```csharp
public class EvidencePickup : MonoBehaviour {
    [SerializeField] string itemId;            // DB item_id. 비면 오브젝트 이름을 쓴다
    [SerializeField] GameObject promptUI;      // "[E] 조사하기" 안내 (공유 오브젝트여도 됨, Inter_Trigger 와 같은 방식)
    [SerializeField] bool hideWhenAcquired = true;
    public string ItemId { get; }
    public bool IsAcquired { get; }
}
```

- 트리거 콜라이더(`isTrigger`) 필수. **2026-10-06 (UNITY-237)**: 콜라이더가 여럿이면 첫 것이 아니라 **`isTrigger` 인 첫 콜라이더**를 쓴다 — 막는 콜라이더를 먼저 붙여도 된다. 트리거가 하나도 없으면 첫 콜라이더로 폴백하고 경고 한 줄. `Player` 태그 진입/이탈로 `promptUI` 표시/숨김(`Inter_Trigger` 와 같은 재진입 보정 포함)
- `Update`: 안에 있고 `E` 를 눌렀고 `PlayerController.IsBlocked` 가 아니고 `EvidenceState.IsReady` 이고 아직 미획득이고 요청 중이 아니면 → `EvidenceState.Instance.Acquire(itemId, ok => …)`. 성공 시 `promptUI` 숨기고 `hideWhenAcquired` 면 자신을 비활성화. 실패 시 로그, 프롬프트는 그대로
- `OnEnable`: `EvidenceState.OnChanged` 구독 → 이미 획득이면 즉시 숨김(구역 재진입·`Refresh` 뒤 일관), 초기화로 미획득이 되면 다시 켬(`hideWhenAcquired` 로 껐던 오브젝트는 **부모가 켤 때** `OnEnable` 에서 다시 판정한다 — 자기 자신이 꺼진 상태에서는 이벤트를 못 받으므로 4-3 이 부모 단위로 처리)
- 프롬프트 문구는 `promptUI` 안의 텍스트가 정한다(스크립트가 문자열을 만들지 않는다)

### 4-3. `EvidenceToast` (씬에 1개, 안내 텍스트)

> **2026-10-06 규칙 변경 (UNITY-236).** `SyncPickups` 가 **처음부터 꺼져 있던 증거를 켜지 않는다.** `Awake` 에서 각 `EvidencePickup` 의 초기 활성 상태를 기록해 두고, 기록에 있는 것(= 가구 안에 숨긴 증거)은 동기화에서 건너뛴다. 켜는 일은 `FieldInteractable` 만 한다.
>
> 그전에는 `shouldBeActive = !(acquired && HideWhenAcquired)` 라 **안 주운 증거를 무조건 켰다.** 숨긴 증거가 시작 몇 프레임 뒤 저절로 드러나 숨기는 기능 자체가 서지 않았다. 획득한 것을 숨기는 쪽은 그대로다. 설계는 `Field_Interaction.md` 3-1·6장.

```csharp
public class EvidenceToast : MonoBehaviour {
    [SerializeField] TMP_Text label; [SerializeField] float seconds = 2f;
    [SerializeField] string format = "「{0}」 확보";
}
```

- `EvidenceState.OnAcquired` 를 구독해 `item_name` 을 `format` 으로 `seconds` 동안 표시. 겹치면 마지막 것으로 교체
- 부수 역할: `EvidenceState.OnChanged` 뒤 씬의 모든 `EvidencePickup`(비활성 포함, `GetComponentsInChildren(true)` 대상은 인스펙터 `pickupRoot`)을 돌며 획득 여부에 맞춰 활성/비활성을 맞춘다 — "다시 하기" 뒤 증거가 현장에 되살아나게

### 4-4. 심문 클라이언트 (`ChatManager`, 기존 파일 — 최소 수정)

- `rejectReason == "NOT_ACQUIRED"` 를 인식해 안내 문구 상수 `NotAcquiredMessage`("아직 확보하지 못한 증거입니다.")로 `Inter_UI.ShowNotice`. 나머지 흐름은 `ITEM_ALREADY_USED` 와 같다(말풍선 없음, 첨부 해제)

## 5. 데이터: 방과 증거 (설계서 ↔ DB, 2026-09-18)

설계서의 증거 묶음 5개는 DB `room_id` 별 묶음과 **정확히 일치**한다. 다른 것은 **방 이름표**뿐이다.

| DB `room_id` | DB 의 뜻 | 증거 (`item_id`) | 설계서가 붙인 이름 |
|---|---|---|---|
| `room_keep` | 짐 보관소 (**범행 현장**) | `dress`, `fire_extinguisher`, `glass_chop`, `name_card`, `shoulder_girdle`, `victim_sp` | 심사 사무실 |
| `room_lodging` | 숙소 (한미녀) | `credit_card`, `insulin`, `park_diary`, `park_sp`, `park_tb`, `yearbook` | 짐 보관소 |
| `room_stay` | 대기실 | `alimony`, `energy_drink`, `loan_contract`, `makeup_bag`, `training` | 숙소 |
| `room_panel` | 심사위원실 (장심사 사무실) | `deposit`, `engagement`, `paparazzi` | 대기실 |
| `room_press` | 프레스룸 | `endorphin`, `hong_notebook`, `stocking` | 프레스 룸 ✓ |

⚠ 확인 필요(사용자·김서연): **이름표는 DB 쪽이 이야기와 맞다.** 용의자 비밀 사다리가 "18:40 짐 보관소에서 꽃병이 깨져 있었다"(채원장), "19:10 짐 보관소에서 시신 발견"(정기자)이라 소화기·드레스·유리 조각이 있는 곳은 짐 보관소여야 하고, 한미녀의 다이어리·휴대폰·인슐린은 숙소가 자연스럽다. **이 명세는 DB `room_id` 를 따른다.** 설계서 이름표를 채택하려면 DB `room_id` 와 서버 페르소나·사다리 문안까지 같이 바꿔야 한다(권하지 않는다). 설계서의 "깨진 요리 조각"은 DB `glass_chop` "깨진 유리 조각들", "박강남 명의의 신용카드"는 DB "한강남"이다 — 설계서 쪽 오기.

한국어 표시명 확정(`100_game_design.md` 4.1 ⚠ 해소): `room_keep` 짐 보관소 · `room_lodging` 숙소 · `room_stay` 대기실 · `room_panel` 심사 사무실 · `room_press` 프레스룸.

## 6. 파일

| 파일 | 변경 |
|---|---|
| `Server/lib/state.js` | 3-1 |
| `Server/index.js` | 3-2 (inventory 응답 필드, acquire·reset 라우트, chat 거절 조건) |
| `Server/test/state.test.js`, `Server/test/api.test.js` | 3-3 |
| `Assets/Jeong/Scripts/EvidenceState.cs`, `EvidencePickup.cs`, `EvidenceToast.cs` | 4-1~4-3 신규 |
| `Assets/Jeong/Scripts/ChatManager.cs` | 4-4 |
| `Docs/Reviews/<날짜>_S2_EvidenceAcquisition.md` | 보고서: 변경 파일, 테스트 수, 인스펙터 연결 메모(7장 재료), 명세와 다르게 한 것 |

`.meta` 는 워크트리에서 만들지 않는다(통합이 에디터로 만든다 — UNITY-206 때 확정한 방식).

## 7. 통합 (별도 지시서 — UNITY-213 모의 배치와 함께)

- `Main_Scene` 에 루트 `Field`(비활성 저장): 바닥 평면 1개 + 방 5곳을 구분하는 큐브 벽·바닥 색, 방마다 3D 텍스트(5장 한국어 이름) — 전부 기본 도형. 증거 23개는 작은 큐브(이름 = `item_id`, 트리거 콜라이더 + `EvidencePickup`), 방별로 5장 표대로 배치
- `Player (Field)`: `Player.prefab` 인스턴스, 비활성 저장. `GameFlowManager.zones` 에 `Field = roots[Field] + Player (Field)` 추가. 전환은 당분간 검증 메뉴(`검증: Field 로`)로. 오프닝→현장·현장→심문실 전환은 UNITY-97 명세에서
- `GameManager` 자식에 `EvidenceState`·`EvidenceToast`(캔버스 텍스트 하나). `EvidencePickup.promptUI` 는 공유 안내 오브젝트 하나
- 서버 배포: 백업 → pull → `npm ci`·`npm test` → 승인 → 재시작(`206_server.md` 6장 절차). 배포 뒤 `curl /api/inventory` 에 `is_acquired` 확인
- Play Mode 확인: Field 에서 큐브 3개 획득(토스트·큐브 사라짐) → `검증: Interrogation 으로` → 심문에서 얻은 증거는 제출되고 안 얻은 증거는 안내창(`NOT_ACQUIRED`) → `POST /api/inventory/reset` 뒤 Field 재진입 시 큐브 복구

## 8. 팀원에게 전달할 것 (이 명세로 고치지 않는다)

| 누구 | 무엇 | 왜 |
|---|---|---|
| 한지호 (`ItemInventoryManager`, `ItemSlot`) | 슬롯을 채울 때 `is_acquired == 0` 인 항목은 **건너뛰거나 잠금 표시**(`Setup` 에 `acquired` 인자 추가 또는 슬롯 비활성). 심문 중 획득이 바뀌는 일은 없으므로 `OnEnable` 의 한 번 조회로 충분 | 서버가 거절하므로 규칙은 지켜지지만, 못 내는 증거가 보이면 혼란 |
| 김서연 (`RoomInventoryManager`) | `ParseAllItems` 에서 `acquiredItemIds` 를 응답 전체가 아니라 **`is_acquired == 1` 인 것만**으로 채운다. DTO `ItemData` 에 `int is_acquired` 추가. `AcquireItem` 은 그대로(브레인 브리지가 호출한다) | 현재는 전부 획득으로 보여 "얻은 것만 보이는" 요구를 못 지킨다 (2026-10-14 해소: UNITY-46 코드 PR #435 로 이행 — `is_acquired == 1` 만, `int is_acquired` 추가, `AcquireItem` 그대로) |
| 한지호·김서연 (UNITY-46 수첩) | 증거 목록의 데이터 소스는 `EvidenceState.AcquiredIds` + `TryGetItem`, 갱신 이벤트는 `OnChanged`. 서버를 직접 다시 부르지 않아도 된다 | 한 곳에서 묻게 (2026-10-14 실제 구현은 다르다: `Specs/Notebook_Acquired_Filter.md` 대로 수첩 방 탭은 자기 `GET /api/inventory` 응답의 `is_acquired` 를 쓰고, `EvidenceState.OnChanged` 는 다시 받으라는 신호로만 쓴다 — PR #435) |
| 한지호 (N 다시 하기) | 초기화 순서에 `POST /api/inventory/reset`(또는 `EvidenceState.ResetAll`) 포함 | 획득이 남으면 두 번째 판에 증거가 다 있음 |
| 채연주 (A 맵·B 에셋) | 증거 3D 오브젝트에 필요한 것은 **트리거 콜라이더 + `EvidencePickup`(itemId)** 뿐. 모의 큐브를 에셋으로 바꿀 때 컴포넌트만 옮기면 된다 | 에셋 교체가 스크립트와 독립 |

## 9. 검증

1. S2: `cd Server && npm test` 통과(추가 테스트 수 기록). 워크트리 배치모드 컴파일 `error CS` 0
2. S3: 3-2 거절 우선순위와 "질문·긴장도 불변", 4-2 의 `IsBlocked`·재진입 처리, `OnAcquired` 가 `already=true` 에 발행되지 않는지, 브리지가 `RoomInventoryManager` 부재 시 안전한지, `ChatManager` 수정이 기존 거절 경로를 깨지 않는지
3. 통합: 7장 Play Mode 확인 + 실서버 `curl` 로 acquire/reset/chat 거절

## 10. 범위 밖

- 현장 제한 시간·종료 전환(UNITY-97, 별도 명세 — 설계서에 제한 시간 수치가 없다 ⚠), 오프닝→현장 전환 방식
- 맵·증거 3D 에셋(채연주), 수첩 증거 페이지 UI(UNITY-46), 지목·다시 하기(UNITY-71·N)
- DB 변경(`is_used_in_int` 되돌리기 포함)
