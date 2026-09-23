# S3 재검증 보고 — 심문 아이템 창에서 미획득 증거 숨기기 (UNITY-226)

- 세션: `[S3] PR #261 재검증 아이템 창 필터`, 2026-09-23
- 대상: PR #261 `feat/item-acquired-filter`, **head `14e56a0`** (앞 검증 head `d7be163` 위 수정 커밋 1개)
- 앞 검증: `Docs/Reviews/2026-09-23_S3_ItemAcquiredFilter.md` (불채택, 결함 4건)
- S2 수정 보고: `Docs/Reviews/2026-09-23_S2_ItemAcquiredFilter.md` 의 `## S3 결함 수정` 절 (PR 브랜치 안)
- 명세: `Docs/Specs/Item_Slot_Acquired_Filter.md` (확정, `origin/main`)

## 판정

**통과 — 채택 권고.** 채택 결정은 브레인이 한다.

불채택 사유였던 **D1(첫 창이 통째로 빈다)은 소멸했다.** 판정 근거가 씬에 직렬화된 `ItemSlot.itemId` 에서 이 컴포넌트가 직접 받은 `GET /api/inventory` 매핑으로 바뀌었고, 매핑이 도착하기 전에는 `Apply()` 가 슬롯을 아예 건드리지 않는다. 브레인이 지시한 네 가지 질문도 모두 안전 쪽으로 닫혀 있다.

**차단 결함 0건.** 낮음 1건 · 정보 4건. 낮음 1건은 앞 검증 D3 의 잔여 한계로, S2 가 의도적으로 남긴 것이며 통합 때 확인만 하면 된다.

---

## 1. 범위

**수정 범위** `git diff --stat d7be163 14e56a0`

| 파일 | 변경 |
|---|---|
| `Assets/Jeong/Scripts/ItemSlotAcquiredFilter.cs` | +117 / −48 |
| `Docs/Reviews/2026-09-23_S2_ItemAcquiredFilter.md` | +78 |

스크립트 1개 + 보고서만. 지시대로다.

**PR 전체 범위** `git diff --stat origin/main...14e56a0`

| 파일 | 변경 |
|---|---|
| `Assets/Jeong/Scripts/ItemSlotAcquiredFilter.cs` | +237 (신규) |
| `Assets/Jeong/Scripts/ItemSlotAcquiredFilter.cs.meta` | +11 (신규) |
| `Docs/Reviews/2026-09-23_S2_ItemAcquiredFilter.md` | +152 (신규) |

신규 3개, 총 +400. **`Assets/Jiho/`·씬(`.unity`)·프리팹(`.prefab`)·`Server/`·`Packages/`·`ProjectSettings/` 변경 없음.** 명세 5장 경계를 지켰다.

## 2. 컴파일

배치모드(Unity 2022.3.62f3, 이 워크트리, `14e56a0` detached):

```
Unity.exe -batchmode -quit -nographics -projectPath <워크트리> -logFile <로그>
→ Exiting batchmode successfully now!  (exit code 0)
error CS    0건
warning CS  0건
```

이번 빌드에 실제로 들어간 것을 두 곳에서 확인했다.

- `Library/Bee/artifacts/1900b0aE.dag/Assembly-CSharp.rsp` 에 `ItemSlotAcquiredFilter.cs` 1건
- `Library/ScriptAssemblies/Assembly-CSharp.dll` 에 `ItemSlotAcquiredFilter` 심볼 존재

임포트 부산물 `.vscode/settings.json`·`ProjectSettings/ShaderGraphSettings.asset` 은 원복했다. 검증 종료 시점 작업 트리 clean.

---

## 3. D1 은 정말 사라졌나 (핵심)

### 3-1. 판정 근거가 바뀐 것을 확인

`Apply()`(`ItemSlotAcquiredFilter.cs:139~184`)는 더 이상 `slot.itemId` 를 읽지 않는다. 슬롯 `i` 의 증거 id 는 이 컴포넌트가 `FetchSlotOrderRoutine`(`:103~133`)으로 직접 받은 `slotItemIds[i]` 다. 씬의 23개가 `fire extinguisher`(공백)로 직렬화돼 있다는 사실이 **판정에 전혀 닿지 않는다.**

**"슬롯 i = 응답 i" 전제를 실측으로 확인했다.**

- 한지호 `ItemInventoryManager.FillDataIntoStaticSlots`(`ItemInventoryManager.cs:95~109`)는 `Mathf.Min(response.inventory.Count, prePlacedSlots.Count)` 만큼 `prePlacedSlots[i] ← inventory[i]` 로 채운다. 필터는 **같은 `prePlacedSlots` 리스트 객체**(`inventoryManager.prePlacedSlots`)를 인덱스로 읽으므로 두 쪽의 인덱스 기준이 같다
- 2026-09-23 실측 `GET http://15.165.65.99:3000/api/inventory` **2회 연속** — 23건, **순서 완전 동일**(`alimony, credit_card, deposit, dress, endorphin, …`). 공백을 쓰는 `item_id` 0건
- 따라서 필터의 요청과 한지호의 요청이 별개 요청이어도 같은 순서를 받는다

### 3-2. 매핑 수신 전/후 모든 조합

`Apply()` 의 가드는 `inventoryManager == null`(`:141`) → `prePlacedSlots == null`(`:144`) → `slotItemIds == null`(`:146`) → `EvidenceState` 없음 또는 `IsReady == false`(`:149`) 순으로 **전부 조기 반환**이다. 조기 반환은 슬롯을 하나도 건드리지 않는다.

| 상태 | 동작 | 획득 증거가 숨는가 |
|---|---|---|
| 매핑 없음 + `EvidenceState` 준비됨 | `:146` 반환 — 23개 전부 보임 | 아니오 |
| 매핑 있음 + `EvidenceState` 없음/`IsReady == false` | `:149` 반환 — 전부 보임 | 아니오 |
| 둘 다 있음 | 매핑 id 로 판정 — 획득 `Show`, 미획득 `TryHide` | 아니오 |
| 매핑 요청 실패 (첫 시도) | `slotItemIds == null` 유지, 경고 한 줄 — 전부 보임 | 아니오 |
| 매핑 요청 실패 (이전 매핑 보유) | 이전 매핑 유지 — 같은 서버·같은 순서이므로 동일 판정 | 아니오 |
| 창을 닫았다 여는 반복 | `OnEnable` 마다 로그 기준 초기화 → `Subscribe` → 보유 매핑으로 즉시 `Apply` → `Refresh` → 매핑 재수신 | 아니오 |

**두 가드가 모두 단조(monotonic)**라는 점이 중요하다. `slotItemIds` 는 `null → 설정` 으로만 가고(실패해도 이전 값을 지우지 않는다), `EvidenceState.IsReady` 는 `false → true` 로만 간다(`EvidenceState.cs:214`, 되돌리는 코드 없음). 숨김이 한 번 일어나려면 두 조건이 이미 참이어야 하므로, **숨긴 뒤에 조기 반환으로 되돌아가 "숨은 채 방치"되는 경로가 없다.**

### 3-3. 판정 자체의 id 일치

매핑 id 는 `GET /api/inventory` 의 `item_id` 이고, `EvidenceState.acquiredIds` 도 **같은 엔드포인트의 같은 필드**에서 `is_acquired == 1` 인 것만 모은 것이다(`EvidenceState.cs:343~353`). 양쪽 모두 `NormalizeId`(`Trim` + `ToLowerInvariant`)를 거치므로 앞 검증 D1 의 "공백 ↔ 밑줄 불일치" 가 구조적으로 생길 수 없다.

### 3-4. 창이 열린 첫 순간

1회차 창: 매핑·획득 목록이 모두 도착할 때까지 **23개가 전부 보인다**(기본 상태 유지). 도착하면 한 번에 걸린다. 앞 검증이 지적한 "빈 창이 수백 ms 스쳐 지나가거나 그대로 남는다" 는 **반대 방향으로 뒤집혔다** — 이제 과도기의 기본값이 "전부 보임" 이다.

2회차 이후 창: 매핑을 이미 들고 있고 `IsReady` 도 참이므로 `OnEnable` 의 `Apply()` 가 **첫 프레임에** 필터를 건다. 깜빡임 없음.

**부착 위치가 더 이상 치명 여부를 가르지 않는다.** 앞 검증 D1 의 "부모 패널에 붙이면 빈 창이 남는다" 는 필터의 `OnEnable` 이 한지호의 `OnEnable` 보다 앞서느냐에 달려 있었는데, 이제 두 `OnEnable` 의 선후가 판정에 영향을 주지 않는다. `OnEnable` 이 불리는 오브젝트여야 한다는 조건만 남는다.

---

## 4. 브레인이 지목한 네 가지

### (1) 첫 창이 비는 경로 소멸 — ✓ 확인

3-2·3-4 대로. `slotItemIds == null` 가드가 앞 검증 D1 의 진입점을 통째로 막는다. `hideUnacquired = false` 여도 같다 — 조기 반환이 `TryHide` 보다 먼저라 "버튼 23개가 전부 잠긴 창" 도 생기지 않는다.

### (2) 근거를 `EvidenceState` 하나로 둔 부작용 — ✓ 안전 쪽

매핑은 왔는데 `IsReady` 가 끝내 false 인 경우: **아무것도 숨기지 않는다.** 필터가 안 걸릴 뿐이고(원래 버그로 되돌아간다) 증거를 못 내는 상태는 만들어지지 않는다. 서버의 `NOT_ACQUIRED` 거절이 2차 방어로 남는다.

**복구 경로가 있다.** `EvidenceState` 는 첫 `Refresh` 실패 시 5초 뒤 1회만 재시도하고 `retryScheduled` 가 영구히 latch 된다(`EvidenceState.cs:235~240`). 그것만 보면 영구 미준비가 가능하지만, 필터가 `OnEnable` 마다 `Refresh()` 를 부르므로(`:76`) **창을 다시 열 때마다 재시도가 걸린다.**

필터 요청만 성공하고 `EvidenceState` 요청만 실패하는 분기는 같은 호스트·같은 엔드포인트라 지속되기 어렵다. 단, 두 컴포넌트가 서로 다른 `serverBaseUrl` 로 설정되면 어긋난다 — **N3** 참고.

### (3) D3 — `currentSelectedSlot` 잔류를 피하는지 — ✓ 피한다

`TryDeselect`(`:229~236`)는 **정상 경로 `slot.OnSlotClicked()` 만** 쓰고, 성공 여부를 `!slot.isSelected` 로 되묻는다. 앞 검증이 지적한 "`isSelected = false` 직접 내리기" 우회는 제거됐다.

`OnSlotClicked` 이 선택을 풀지 못하는 세 분기를 모두 짚었다.

- `isUsed == true` 또는 `inventoryManager == null` → `ItemSlot.cs:80` 즉시 반환 → `TryDeselect` 가 `:232` 에서 **호출 전에** false 반환
- `currentSelectedSlot != null && != this` → `ItemSlot.cs:82~86` 즉시 반환 → `isSelected` 가 true 로 남아 `:235` 가 false 반환

세 경우 모두 `TryHide` 가 **숨기지 않고** `LockVisible()`(오브젝트는 켠 채 버튼만 잠금) 로 남기고 경고를 창마다 한 번 찍는다(`:198~207`). 즉 **`currentSelectedSlot` 이 가리키는 슬롯이 화면에서 사라지는 일이 없다.** 잔류 자체가 해소되는 것은 아니지만 플레이어가 그 선택을 볼 수 있고, 다음 슬롯이 막히는 원인이 화면에 남는다.

정적 필드 잔류의 다른 경로도 봤다. 씬 재로드 시 `private static currentSelectedSlot` 은 살아남지만 그 슬롯 오브젝트가 파괴되면 Unity 의 fake-null 비교로 `!= null` 이 false 가 되어 `OnSlotClicked` 이 정상 진행한다. 아이템 UI 가 상시 root 아래라 파괴되지 않는 구성에서는 `isSelected` 와 정적 필드가 함께 살아남아 계속 일치한다. 어느 쪽이든 어긋나지 않는다.

남는 한 줄기가 **N1** 이다.

### (4) 매핑 길이 ≠ 슬롯 수(23) — ✓ 양쪽 다 안전

- **매핑이 짧다**(응답 < 슬롯): `i >= slotItemIds.Count` 인 슬롯은 `itemId == null` → `:161` 에서 건너뛴다. 한지호 쪽 `Mathf.Min` 이 바인딩하지 않는 슬롯과 **정확히 같은 구간**이므로, 데이터가 없는 슬롯이 보이는 채로 남는다(기존 동작 그대로, 회귀 아님)
- **매핑이 길다**(응답 > 슬롯): 루프가 `slots.Count` 로 끝난다(`:154`). 초과분은 무시
- **`item_id` 가 빈 행**: `IsNullOrWhiteSpace` 로 건너뛴다(`:161`)
- 2026-09-23 실측: 응답 23건 = 씬 슬롯 23개. 현재는 길이가 같다

어느 경우에도 건너뛴 슬롯은 **보이는 쪽**으로 남는다. 숨기는 방향의 오판이 없다.

---

## 5. 회귀

| 항목 | 확인 |
|---|---|
| `ItemSlot.isUsed` 잠금 | `Show()`(`:190`)는 `interactable = !slot.isUsed` 로 한지호 규칙을 그대로 따른다. `LockVisible()`(`:222`)은 항상 false. **`isUsed` 인 슬롯의 버튼을 켜는 경로가 없다.** 필터는 `isUsed` 를 쓰지도 않는다 | ✓ |
| 한지호 `Setup` 흐름 | 필터는 `itemId`·`itemName`·아이콘을 읽지도 쓰지도 않는다. 건드리는 것은 `gameObject.activeSelf` 와 `slotButton.interactable` 뿐이고, `Setup`(`ItemSlot.cs:44~76`)은 `SetActive` 를 건드리지 않아 서로 덮어쓰지 않는다. `Setup` 이 비활성 오브젝트에 불려도 정상 동작한다(`SetActive` 무관) | ✓ |
| `prePlacedSlots` 인덱스 | 리스트는 `ItemInventoryManager.Awake`(`:49~52`)에서 한 번만 채워지고, `GetComponentsInChildren<ItemSlot>(true)` 는 비활성 슬롯도 포함한다. 필터가 슬롯을 숨겨도 **리스트 길이·순서가 변하지 않는다** | ✓ |
| 코루틴 중복 | `OnEnable` 이 기존 `fetchRoutine` 을 `StopCoroutine` 후 재시작(`:78~79`), `OnDisable` 이 정지·null(`:84~88`), 코루틴 본문 끝에서 null(`:129`). 중복 실행 경로 없음 | ✓ |
| 구독 해제 | `Subscribe()`(`:93~100`)가 `state == subscribedState` 면 재구독하지 않고, 다른 인스턴스면 옛 구독을 먼저 뗀다. `OnDisable` 이 해제 + `subscribedState = null`. **창을 여닫아도 쌓이지 않는다** | ✓ |
| `OnChanged` 예외 격리 | `EvidenceState.RaiseChanged`(`EvidenceState.cs:400~409`)가 구독자별로 try/catch 한다. `Apply` 가 던져도 다른 구독자를 막지 않는다 | ✓ |
| 로그 1줄 규칙 | `OnEnable` 에서 `loggedVisible/Hidden = -1` 초기화(`:69~70`), 값이 같으면 재출력 안 함(`:178`). 같은 창에서 `Apply` 가 3회(즉시·매핑 응답·`OnChanged`) 불려도 **한 줄**. 획득이 늘면 그때 한 줄 더 | ✓ |
| `applyDelayFrames` 제거 (앞 검증 D2) | 인스펙터 필드·`DelayedApplyRoutine` 모두 삭제. 늦게 생긴 `EvidenceState` 구독은 `FetchSlotOrderRoutine` 끝의 `Subscribe()`(`:131`)가 이어받는다 | ✓ |
| 앞 검증 D4 (늦게 생긴 `EvidenceState`) | 미수정 — 브레인 지시대로. `EvidenceState` 는 GameManager 자식이라 씬 로드 때 만들어진다 | 해당 없음 |

---

## 6. 결함·관찰

### N1 (낮음) — 선택이 잠긴 슬롯은 ChatManager 의 선택까지 풀지 못한다

- 파일: `ItemSlotAcquiredFilter.cs:194~217`, `:229~236`

`isUsed == true` 인 미획득 슬롯이 선택 상태이면 `TryDeselect` 가 실패하고 `LockVisible()` 로 남는다. 이때 `ChatManager` 가 붙들고 있는 선택(`SelectItemForAttack`)이 그대로 남고, 슬롯 버튼이 잠겨 있어 **플레이어가 눌러서 풀 수 없다.** 그 상태로 질문하면 서버가 `NOT_ACQUIRED` 로 거절해 "아직 확보하지 못한 증거입니다" 가 뜬다 — 명세가 없애려던 바로 그 문구다.

도달 조건이 좁다. `POST /api/inventory/reset` 이 `is_used_in_int` 를 지우지 않으므로(`Server/index.js:616~622`), **"처음부터 다시" 직전에 used=1 인 슬롯이 선택돼 있었을 때**만 생긴다.

S2 가 알고 남긴 한계이고(보고서 4장), 경고 한 줄이 콘솔에 남는다(`선택을 풀 수 없어 숨기지 않고 잠급니다: <슬롯> (isUsed=…)`). **차단 사유로 보지 않는다.** 통합 확인 항목 6번으로 넘긴다. 근본 해결은 한지호 `ItemSlot` 에 `ClearSelection()` 같은 공개 경로가 생겨야 하므로 이번 범위 밖이다.

### N2 (정보) — 매핑 전제가 서버 SQL 의 암묵 순서에 걸려 있다

- 파일: `Server/index.js:581`

`SELECT item_id, room_id, item_name, desc_after, is_takeable, is_used_in_int FROM items` 에 **`ORDER BY` 가 없다.** 실측으로는 2회 연속 동일 순서였고(3-1) `item_id` 오름차순 = InnoDB 기본키 스캔 순서로 보여 현재는 안정적이다. 다만 "슬롯 i = 응답 i" 라는 전제가 **명시되지 않은 순서**에 의존한다는 점은 기록해 둔다. 이 전제는 이번 변경이 만든 것이 아니라 한지호 `ItemInventoryManager` 가 이미 쓰고 있던 것이며(`:95~109`), 필터가 같은 전제를 공유할 뿐이다.

권고: 후속 라운드에서 `ORDER BY item_id` 한 줄을 넣으면 전제가 명시된다. **서버 변경은 명세 5장이 금지하므로 이번 PR 에서 하지 않는 것이 맞다.**

### N3 (정보) — 서버 주소가 이제 세 곳에 하드코딩돼 있다

- `ItemSlotAcquiredFilter.serverBaseUrl`(`:30`, `[SerializeField]`), `EvidenceState.serverBaseUrl`(`EvidenceState.cs:31`), `ItemInventoryManager.serverUrl`(`ItemInventoryManager.cs:12`, private 고정)

셋의 기본값은 모두 `http://15.165.65.99:3000` 으로 같다. 그러나 필터와 `EvidenceState` 는 인스펙터에서 각각 바뀔 수 있고, **다르게 설정되면 "어떤 슬롯이 어떤 증거인가"(필터)와 "무엇을 획득했나"(`EvidenceState`)가 서로 다른 서버에서 온다.** 그때는 획득한 증거가 숨겨질 수 있다. 통합 확인 항목 8번으로 넘긴다.

### N4 (정보) — 명세가 구현을 더 이상 기술하지 않는다

`Docs/Specs/Item_Slot_Acquired_Filter.md` 는 확정 상태로 `origin/main` 에 있는데, 다음 세 곳이 실제 구현과 다르다.

| 명세 | 구현 |
|---|---|
| 2장 결정 3 — "판단 근거는 `EvidenceState`. **새 HTTP 호출을 만들지 않는다**" | 매핑 전용 `GET /api/inventory` 를 새로 만든다(획득 판정 근거는 명세대로 `EvidenceState` 하나) |
| 3장 동작 2 — "슬롯의 `itemId` 로 판단한다 / `itemId` 가 비어 있으면 건드리지 않는다" | `slot.itemId` 를 읽지 않는다. 직접 받은 매핑으로 판단 |
| 3장 인스펙터 `applyDelayFrames` | 제거됨 |

브레인 지시에 따른 변경이므로 구현이 틀린 것이 아니다. **통합 6단계 `## 문서 영향` 에 명세 갱신을 올려야 한다** — 그러지 않으면 다음 라운드가 옛 명세를 읽는다(2026-09-16 `206_server.md` 사례와 같은 함정).

### N5 (정보) — 창을 열 때마다 같은 엔드포인트를 세 번 친다

창 1회 열림당 `GET /api/inventory` 가 3회 나간다 — 필터의 매핑 요청(`:79`), 필터가 부른 `EvidenceState.Refresh()`(`:76`), 한지호 `ItemInventoryManager.FetchAndFillItemsCo`(`ItemInventoryManager.cs:59`). `items` 테이블은 사실상 정적이므로 매핑은 한 번 받으면 다시 받을 이유가 적다(`slotItemIds != null` 이면 건너뛰어도 된다). 기능 문제는 없고 **고치지 않아도 채택에 지장 없다.**

덧붙여, 창을 닫는 순간 요청이 진행 중이면 `OnDisable` 의 `StopCoroutine` 이 `using (UnityWebRequest …)` 블록 한가운데서 코루틴을 멈춘다. 이때 `Dispose` 가 불리는지는 이 검증에서 확인하지 못했다. 불리지 않더라도 finalizer 가 정리하므로 실사용에서 문제될 가능성은 낮다.

---

## 7. 통합이 Play 로 확인할 것

부착 위치는 **아이템 창이 열릴 때 `SetActive(true)` 되는 오브젝트**(`ItemInventoryManager` 가 붙은 오브젝트 또는 그 패널). `OnEnable` 이 불려야 한다. 이제 두 위치 중 어느 쪽이든 판정 결과는 같다(3-4).

1. **첫 창 로그** — 심문 아이템 창을 처음 열고 콘솔에서 `[ItemSlotAcquiredFilter] 보임 N / 숨김 M` **한 줄**을 확인한다. 증거 3개를 주웠으면 **`보임 3 / 숨김 20`**. `보임 0 / 숨김 23` 이면 수정이 듣지 않은 것이다
2. **로그가 아예 없으면** 매핑이나 획득 목록이 도착하지 않은 것이다 — 그 자체가 "아무것도 숨기지 않음"(안전) 상태이므로 실패가 아니다. 함께 찍힌 경고(`증거 목록 조회 실패` / `[EvidenceState] 증거 목록 조회 실패`)를 보고 서버 쪽을 본다
3. **과도기** — 창이 열린 직후 빈 목록이 스쳐 지나가지 않는지. 1회차는 23개가 보이다가 한 번에 걸리고, 2회차부터는 첫 프레임에 걸린다
4. **반복** — 창을 닫았다 다시 열기 → 같은 3개, 로그 한 줄. 현장에서 2개 더 줍고 다시 열기 → 5개
5. **제출** — 보이는 증거를 제출 → "아직 확보하지 못한 증거입니다" 가 뜨지 않는다
6. **N1 확인** — "처음부터 다시" 직후 창을 열어 경고 `선택을 풀 수 없어 숨기지 않고 잠급니다` 가 찍히는지 본다. 찍혔다면 그 슬롯이 보이는 채 잠겨 있고, 그 상태로 질문했을 때 거절 문구가 뜨는지까지 확인해 브레인에 보고한다(찍히지 않으면 해당 없음)
7. **초기화** — "처음부터 다시" → 창에 증거 0개(`보임 0 / 숨김 23`), 콘솔 에러 0
8. **N3 확인** — 인스펙터에서 `ItemSlotAcquiredFilter.serverBaseUrl` 과 `EvidenceState.serverBaseUrl` 이 **같은 값**인지 눈으로 확인한다
9. **서버 차단** — 서버를 막고 창 열기 → **전부 보인다**, 경고 한 줄, 에러 0
10. **시연 스위치** — `hideUnacquired = false` → 전부 보이되 미획득 버튼만 잠김(`보임 23 / 숨김 0`)
11. **부착 위치를 통합 보고서에 적는다**

## 8. 확인하지 못한 것

- **Play Mode 실측 전부.** 이 워크트리에는 에디터가 없다. 위 7장은 전부 통합 몫이다
- `hideUnacquired = false` 경로의 실제 화면
- N1 의 실제 재현(reset 직후 used=1 슬롯이 선택돼 있는 상태를 만들지 못했다)
- 코루틴 중단 시 `UnityWebRequest` 의 `Dispose` 여부(N5)

---

## 9. 후속 (브레인 판단)

1. **명세 갱신** — `Docs/Specs/Item_Slot_Acquired_Filter.md` 2장 결정 3·3장 동작 2·`applyDelayFrames` (N4). 통합 `## 문서 영향` 에 올릴 것
2. `Server/index.js:581` 에 `ORDER BY item_id` (N2) — 별도 작업
3. 한지호에게: `ItemInventoryManager` 가 `is_acquired` 를 직접 보게 되면 이 컴포넌트를 떼면 된다(명세 4-3 그대로). 덧붙여 `ItemSlot` 에 선택 해제 공개 경로가 있으면 N1 이 닫힌다
