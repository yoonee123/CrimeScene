# S3 검증 보고 — 심문 아이템 창에서 미획득 증거 숨기기 (UNITY-226)

- 세션: `[S3] UNITY-226 아이템 미획득 필터 검증`, 2026-09-23
- 대상: PR #261 `feat/item-acquired-filter`, head `d7be163`
- 명세: `Docs/Specs/Item_Slot_Acquired_Filter.md` (확정, `origin/main`)
- S2 보고: `Docs/Reviews/2026-09-23_S2_ItemAcquiredFilter.md`

## 판정

**불채택 — 통합 전 수정 필요.**

컴파일과 명세 대조는 대부분 통과했고, 브리핑이 지목한 "안전 쪽" 방어선 중 **서버를 못 읽었을 때**(`EvidenceState` 없음 / `IsReady == false`)는 정확히 구현돼 있다. 그러나 **서버를 정상으로 읽은 상태에서** 아이템 창을 처음 열면 슬롯 23개가 전부 숨겨져, 명세가 막으려던 바로 그 결과 — 증거를 아예 낼 수 없는 상태 — 가 만들어진다(D1). 응답 순서에 따라 그 상태가 창을 닫을 때까지 남는다.

채택 판단과 수정 방향은 브레인이 정한다. 아래 3장에 선택지를 적었다.

결함 **4건** (높음 1 · 중간 1 · 낮음 1 · 정보 1).

---

## 1. 범위

`git diff --name-status origin/main...d7be163`

| 상태 | 파일 |
|---|---|
| A | `Assets/Jeong/Scripts/ItemSlotAcquiredFilter.cs` (+168) |
| A | `Assets/Jeong/Scripts/ItemSlotAcquiredFilter.cs.meta` (+11) |
| A | `Docs/Reviews/2026-09-23_S2_ItemAcquiredFilter.md` (+74) |

신규 3개, 총 +253. **`Assets/Jiho/` 변경 없음.** 씬·프리팹·`Server/`·`Packages/`·`ProjectSettings/` 변경 없음. 명세 5장 경계를 지켰다.

## 2. 컴파일

배치모드(Unity 2022.3.62f3, 이 워크트리, 최초 임포트 포함):

```
Unity.exe -batchmode -quit -nographics -projectPath <워크트리> -logFile <로그>
→ Exiting batchmode successfully now! (return code 0)
error CS   0건
warning CS 0건
```

새 스크립트가 이번 빌드에 실제로 들어갔음을 `Library/Bee/artifacts/1900b0aE.dag/Assembly-CSharp.rsp` 에 `ItemSlotAcquiredFilter.cs` 가 있는 것으로 확인했다.

임포트 부산물 `.vscode/settings.json`·`ProjectSettings/ShaderGraphSettings.asset` 은 원복했다. 검증 시점 작업 트리 clean.

---

## 3. 결함

### D1 (높음·치명) — 아이템 창을 처음 열면 슬롯 23개가 전부 사라진다

- 파일: `Assets/Jeong/Scripts/ItemSlotAcquiredFilter.cs:98~115` (`Apply` 슬롯 루프), `:38~50` (`OnEnable`), `:72~79` (`DelayedApplyRoutine`)
- 동반 사실: `Assets/Main/Main_Scene.unity` 의 `ItemSlot` 23개가 `itemId` 를 **`fire extinguisher`(공백)** 로 직렬화하고 있다

**재현**

1. `Main_Scene` 에서 Play. 증거를 3개만 줍는다(또는 0개).
2. 심문에 들어가 아이템 창을 **처음** 연다.
3. 창이 열리는 즉시 슬롯 23개가 전부 사라진다. 콘솔에 `[ItemSlotAcquiredFilter] 보임 0 / 숨김 23`.
4. 한지호 쪽 `GET /api/inventory` 응답이 와서 `Setup` 이 진짜 `itemId` 를 채운 **뒤에** `EvidenceState.OnChanged` 가 오면 다시 그려져 정상으로 돌아온다. **먼저 오면 창은 닫을 때까지 빈 채로 남는다** — 증거를 하나도 낼 수 없다.

**근거 (전부 실측)**

- 씬의 `ItemSlot` 23개 전부 `itemId: fire extinguisher`. `grep -c "propertyPath: itemId" Assets/Main/Main_Scene.unity` → **23**, `value:` 를 모아 `uniq -c` → `23  fire extinguisher` (단일 값). 대상은 `ItemSlotPrefab`(guid `85ec37c7f7cd5334cadafc1e41aec223`) 인스턴스이고, 프리팹 원본의 `itemId` 는 비어 있다
- 서버의 실제 id 는 **`fire_extinguisher`(밑줄)**. 2026-09-23 `GET http://15.165.65.99:3000/api/inventory` 실측 23건 중 공백을 쓰는 id 없음. `Docs/206_server.md:174` 가 2026-09-17 에 밑줄로 통일됐다고 적는다
- `EvidenceState.NormalizeId`(`Assets/Jeong/Scripts/EvidenceState.cs:379`)는 `Trim()` + `ToLowerInvariant()` 만 한다. 공백↔밑줄을 맞추지 않으므로 `IsAcquired("fire extinguisher")` 는 **항상 false**
- 따라서 `Setup` 전에 도는 `Apply` 는 23개를 전부 `Hide()` 로 보낸다. 명세 3-2 의 방어선 "`itemId` 가 비어 있으면 건드리지 않는다"(`:103` `IsNullOrWhiteSpace`)는 **씬 값이 비어 있지 않아 한 번도 작동하지 않는다**
- `ItemSlot.Setup`(`Assets/Jiho/Scripts/ItemSlot.cs:44~76`)은 `SetActive` 를 건드리지 않는다(한지호 주석: "SetActive 관련 코드 전면 제거"). 그래서 바인딩이 끝나도 **스스로 되돌아오지 않는다**
- 바인딩 뒤 재적용을 보장하는 경로가 없다: `OnEnable` 즉시와 `applyDelayFrames`(1프레임)는 둘 다 웹 응답보다 훨씬 이르고, 남은 것은 `EvidenceState.OnChanged` 하나뿐인데 그 타이밍이 한지호 쪽 응답과 **경쟁**한다

**왜 순서가 갈리나**

두 요청 — 필터가 부른 `EvidenceState.Refresh()`(`EvidenceState.cs:149`)와 `ItemInventoryManager.FetchAndFillItemsCo`(`Assets/Jiho/Scripts/ItemInventoryManager.cs:59`) — 이 같은 프레임에 같은 엔드포인트로 나간다. 어느 `OnEnable` 이 먼저 도느냐가 대체로 순서를 정한다:

- 필터를 `ItemInventoryManager` 와 **같은 오브젝트**에 나중에 붙이면 필터의 `OnEnable` 이 뒤 → 대체로 복구된다(그래도 수백 ms 동안 빈 창이 보인다)
- 필터를 **부모 패널**에 붙이면 부모가 먼저 활성화되어 필터의 `OnEnable` 이 앞 → 빈 창이 그대로 남는다

즉 **부착 위치가 치명 여부를 가른다.** S2 보고서 5장은 두 위치를 모두 허용한다.

**참고** — 창을 닫았다 다시 열면 `itemId` 에 진짜 값이 남아 있으므로 정상 동작한다. 즉 증상은 "Play 후 처음 여는 창"에 몰린다. `hideUnacquired = false` 로 두어도 피하지 못한다 — 빈 창 대신 **버튼 23개가 전부 잠긴 창**이 된다.

**수정 방향 (브레인 판단)**

- (a) 씬의 23개 `itemId` 를 비운다 — 통합 몫. 치명 정도는 사라지지만, `Setup` 전 `Apply` 가 전부 skip 되어 **필터가 아예 안 걸리는 경우**가 남는다(원래 버그로 되돌아갈 뿐이라 안전 쪽이긴 하다)
- (b) 바인딩 뒤 재적용을 보장한다 — S2 몫. 선례 `SuspectSelectRoundGate`(`Assets/Jeong/Scripts/SuspectSelectRoundGate.cs:101~128`)는 **자기가 `GET /api/suspects` 를 받아 "슬롯 i = 응답 i" 매핑을 직접 들고** 있어 팀원 쪽 바인딩 타이밍에 의존하지 않는다. 같은 방식을 쓰거나, `applyDelayFrames` 대신 "슬롯의 `itemId` 가 서버가 아는 id 가 될 때까지" 몇 초간 프레임마다 재시도한다
- (c) 둘 다 — **권장**

### D2 (중간) — `applyDelayFrames = 1` 은 명세 3-3 이 요구한 일을 하지 못한다

- 파일: `ItemSlotAcquiredFilter.cs:20`, `:72~79`

명세 3-3 은 "한지호 쪽은 창을 열 때마다 슬롯을 다시 `Setup` 한다. 그래서 바인딩 직후에도 한 번 더 적용해야 한다"고 적는다. 그런데 그 바인딩은 웹 요청 뒤라 보통 수십~수백 프레임 뒤에 끝난다. 1프레임 지연은 언제나 그보다 이르므로 **"바인딩 직후 한 번 더"는 구현돼 있지 않다.**

S2 보고서 6장도 같은 점을 적고 "실질적인 재적용은 `Refresh()` 응답의 `OnChanged` 가 담당한다"고 했는데, 그 `OnChanged` 가 바로 D1 의 경쟁 대상이다. 인스펙터에서 값을 키우는 것으로는 프레임 수가 응답 시간과 무관하므로 안정적으로 해결되지 않는다.

### D3 (낮음) — `Deselect` 의 대체 경로는 `currentSelectedSlot` 정적 필드를 지우지 못한다

- 파일: `ItemSlotAcquiredFilter.cs:151~167`

`slot.isUsed == true` 이거나 `slot.inventoryManager == null` 이면 `OnSlotClicked()` 이 즉시 반환하므로(`ItemSlot.cs:80`), 코드가 `isSelected = false` 를 직접 내리고 `ChatManager.ClearSelectedItem()` 만 부른다. 이때 `ItemSlot.currentSelectedSlot`(`ItemSlot.cs:31`, `private static`)은 그 슬롯을 계속 가리켜, 이후 다른 슬롯을 누르면 "아이템 중복 선택은 불가능합니다" 가 떠 **선택이 막힌다**.

도달 조건이 좁다 — `isSelected == true` 이면서 `isUsed == true` 여야 한다. 서버가 미획득 증거 제출을 `NOT_ACQUIRED` 로 막으므로 보통은 생기지 않지만, `/api/inventory/reset` 은 `is_used_in_int` 를 지우지 않으므로(`Server/index.js:615` 주석) "처음부터 다시" 뒤에는 used=1·acquired=0 인 증거가 생긴다. 그 슬롯이 선택된 상태였다면 재현된다. S2 보고서 4장도 이 한계를 적어 두었다. **통합 때 확인만 하면 되는 수준.**

### D4 (정보) — `EvidenceState` 가 늦게 생기면 그 창에서는 구독을 놓친다

- 파일: `ItemSlotAcquiredFilter.cs:63~70`, `:77`

`Subscribe()` 는 `OnEnable` 과 `applyDelayFrames` 뒤 두 번만 시도한다. 그 뒤에 `EvidenceState.Instance` 가 생기면 그 창이 닫혔다 열릴 때까지 `OnChanged` 를 받지 못한다. `EvidenceState` 는 GameManager 자식이라 씬 로드 때 만들어지므로 실제로는 문제되지 않는다. 기록만 남긴다.

---

## 4. 명세 3장 대조

| 명세 항목 | 구현 | 판정 |
|---|---|---|
| `inventoryManager` 자동 탐색 (같은 오브젝트 → 부모) | `:29~34` `GetComponent` → `GetComponentInParent(true)` → 경고 한 줄 | ✓ |
| `hideUnacquired` 기본 true | `:18` | ✓ |
| `hideUnacquired = false` 면 버튼만 잠근다 | `:141~144` 슬롯을 켠 채 `interactable = false` | ✓ (선택 해제도 함께 하지만 버튼이 잠기므로 모순 없음) |
| `applyDelayFrames` 기본 1 | `:20` | △ 값은 맞으나 목적 미달 — **D2** |
| `OnEnable` 즉시 한 번 적용 | `:44` | ✓ |
| `EvidenceState.Instance?.Refresh()` 호출 | `:46` | ✓ |
| `OnChanged` 구독 / `OnDisable` 해제 | `:43` `Subscribe()` / `:59` `-= Apply` | ✓ |
| `applyDelayFrames` 뒤 한 번 더 | `:48~49`, `:72~79` | △ 코루틴은 있으나 바인딩보다 이르다 — **D2** |
| 코루틴 중복 금지 | `OnEnable` 이 기존 것을 `StopCoroutine`(`:48`), 루틴이 끝나며 `null`(`:75`), `OnDisable` 에서 정지(`:54~58`) | ✓ |
| `itemId` 가 빈 슬롯은 건드리지 않는다 | `:103` `IsNullOrWhiteSpace` | ✓ 코드는 맞으나 씬 값이 비어 있지 않아 **무효** — **D1** |
| 널 슬롯 건너뛴다 | `:101` | ✓ |
| `EvidenceState` 없음 / `IsReady == false` 면 **아무것도 숨기지 않는다** | `:92~93` 조기 반환 | ✓ **정확히 구현됨** |
| `prePlacedSlots` 가 null 이면 반환 | `:89~90` | ✓ |
| 획득 → 켜고, 미획득 → 끄거나 잠근다 | `:105~114`, `:125~145` | ✓ |
| 숨긴 슬롯이 선택돼 있었으면 `ClearSelectedItem()` | `:134` → `:151~167` (정상 경로는 `OnSlotClicked()` 로 토글 되돌림) | ✓ (좁은 예외 **D3**) |
| `ChatManager` 가 없을 때 예외 없음 | `:162~165` `inventoryManager.chatManager` → `FindObjectOfType<ChatManager>(true)` → 널 검사 | ✓ |
| 로그 한 줄 `보임 N / 숨김 M` | `:117~122`, `OnEnable` 에서 기준 초기화(`:40~41`) | ✓ |
| `ItemSlot.isUsed` 는 다루지 않는다 | `Show` 가 `interactable = !isUsed`(`:129`) — `Setup`(`ItemSlot.cs:74`)과 같은 규칙 | ✓ |
| 획득이 늘면 숨겼던 슬롯이 다시 보인다 | `Show`(`:127`) 가 `SetActive(true)` 로 되돌린다. `Acquire` → `OnChanged` → 창이 열려 있으면 즉시, 닫혀 있으면 다음 `OnEnable` | ✓ (단 D1 이 걸린 첫 창에서는 애초에 전부 숨겨져 있다) |
| 팀원 코드·씬·프리팹·서버 무수정 | 1장 diff | ✓ |

## 5. 회귀

- **`ItemSlot.isUsed`(이미 낸 증거)** — `Show` 가 `slotButton.interactable = !slot.isUsed` 로 `Setup`(`ItemSlot.cs:74`)과 같은 규칙을 쓴다. `Setup` 은 필터의 즉시 적용보다 늦게 도므로 최종값은 `Setup` 이 정한다. 이미 낸 증거의 잠금은 유지된다. **문제 없음**
- **한지호 `Setup` 흐름** — 필터는 `Setup` 을 부르지도 막지도 않는다. `ItemInventoryManager.Awake`(`:51`)의 `GetComponentsInChildren<ItemSlot>(true)` 는 `includeInactive` 라 숨긴 슬롯도 목록에 남고, `FillDataIntoStaticSlots`(`:95~109`)는 `prePlacedSlots[i]` 를 인덱스로 쓰므로 숨김이 슬롯↔응답 매핑을 어긋나게 하지 않는다. **문제 없음**
- **다른 사용처** — `ItemSlot`·`slotButton`·`prePlacedSlots` 를 쓰는 코드는 `SuspectSelectRoundGate`(다른 매니저의 동명 필드) 뿐. 충돌 없음
- **공개 API** — `ItemInventoryManager.prePlacedSlots`·`chatManager`·`HideNotice()`, `ItemSlot.itemId`·`isUsed`·`isSelected`·`slotButton`·`inventoryManager`·`OnSlotClicked()`, `EvidenceState.Instance`·`IsReady`·`IsAcquired()`·`OnChanged`·`Refresh()`, `ChatManager.ClearSelectedItem()`(`ChatManager.cs:445`) 모두 원본에서 공개 확인. `ClearSelectedItem()` 은 선택이 없을 때 불러도 안전하다(필드 초기화 + 널 검사뿐)

## 6. 통합 확인 항목 (D1 수정 뒤)

1. 콘솔의 `[ItemSlotAcquiredFilter] 보임 N / 숨김 M` **첫 줄**을 본다. 창을 처음 열 때 `보임 0 / 숨김 23` 이 찍히면 **D1 이 남아 있는 것**이다
2. 증거 3개만 줍고 심문 진입 → 창을 **처음** 열었을 때 그 3개만 보이는가 (빈 창이 스쳐 지나가지 않는가)
3. 창을 닫았다 다시 열기 → 같은 3개
4. 현장에서 2개 더 줍고 다시 열기 → 5개 (숨겼던 슬롯이 다시 보이는가)
5. 보이는 증거 제출 → "아직 확보하지 못한 증거입니다" 가 뜨지 않는가
6. "처음부터 다시" → 창에 증거 0개, 콘솔 에러 0
7. 서버를 막고(`EvidenceState` 가 한 번도 성공하지 못한 상태) 창 열기 → **전부 보인다**(안전 쪽), 콘솔 에러 0
8. `hideUnacquired = false` 로 바꿔 열기 → 전부 보이되 미획득 버튼만 잠김
9. **부착 위치를 통합 보고서에 적는다** — `ItemInventoryManager` 와 같은 오브젝트인지, 부모 패널인지. D1 재발 여부가 여기 달린다
10. 씬 `itemId` 를 비우기로 하면 23개 전부인지 확인: `grep -c "propertyPath: itemId" Assets/Main/Main_Scene.unity` → `23`, 그 뒤 `0`

## 7. 확인하지 못한 것

- **Play Mode 실측 전부.** 워크트리에 에디터가 없다. D1 의 "빈 창이 뜬다"까지는 코드·씬·서버 값으로 확정했지만, **그 뒤 복구되는지는 응답 순서에 달려 있어** 코드만으로 어느 쪽이라고 단정할 수 없다. 실제 부착 위치가 정해진 뒤 통합이 측정해야 한다
- 실제 부착 위치 (통합이 정한다)
- `hideUnacquired = false` 경로의 런타임 동작 (컴파일만 확인)
- D3 의 재현 (`is_used_in_int = 1` + 미획득 + 선택 상태를 동시에 만드는 시나리오)
