# S2 구현 보고 — 심문 아이템 창에서 미획득 증거 숨기기 (UNITY-226)

- 세션: `[S2 아이템 창 필터]`, 2026-09-23
- 명세: `Docs/Specs/Item_Slot_Acquired_Filter.md` (확정)
- 브랜치: `feat/item-acquired-filter` (기준 `origin/main` = `aec5364`)
- 변경: **신규 1개** — `Assets/Jeong/Scripts/ItemSlotAcquiredFilter.cs` (+ `.meta`)
- 팀원 코드(`Assets/Jiho/`)·씬·프리팹·`Server/` 무수정

---

## 1. 무엇을 만들었나

`ItemSlotAcquiredFilter` (MonoBehaviour). `ItemInventoryManager` 가 붙은 오브젝트 또는 그 창에 통합이 덧붙인다.
`inventoryManager.prePlacedSlots` 를 돌며 슬롯의 `itemId` 를 `EvidenceState.IsAcquired()` 에 물어, 획득한 것만 남기고 나머지는 슬롯 오브젝트를 끈다.

**인스펙터** (명세 3장 그대로)

| 필드 | 기본값 | 뜻 |
|---|---|---|
| `inventoryManager` | 비움 | 비면 `GetComponent` → `GetComponentInParent(true)` 순으로 찾는다. 못 찾으면 경고 한 줄 후 아무것도 하지 않는다 |
| `hideUnacquired` | true | false 면 슬롯을 켠 채 `slotButton.interactable = false` 만 건다 |
| `applyDelayFrames` | 1 | 한지호 쪽 바인딩 뒤 한 번 더 적용하기까지 기다리는 프레임 수 (⚠ 명세의 제안값 그대로) |

## 2. 세 시점의 적용 흐름

창이 열릴 때(`OnEnable`) 다음 순서로 돈다.

1. **즉시** — `Subscribe()` 로 `EvidenceState.OnChanged` 구독 후 `Apply()`. 슬롯의 `itemId` 는 지난번 `Setup` 값이 그대로 남아 있으므로, 창이 뜨는 첫 프레임부터 미획득 슬롯이 보이지 않는다
2. **`EvidenceState.Instance?.Refresh()`** — 서버 재조회를 걸어 둔다(새 엔드포인트를 만들지 않고 기존 창구만 쓴다). 응답이 오면 `OnChanged` → `Apply()`
3. **`applyDelayFrames` 뒤** — 코루틴이 `Subscribe()`(늦게 생긴 `EvidenceState` 대비) + `Apply()`. 한지호 쪽은 창을 열 때마다 `GET /api/inventory` 응답으로 슬롯을 다시 `Setup` 하므로, 바인딩이 끝난 뒤 한 번 더 판단한다

`OnDisable` 에서 코루틴 정지와 구독 해제를 모두 한다(창을 여닫아도 구독이 쌓이지 않는다).

로그는 `[ItemSlotAcquiredFilter] 보임 N / 숨김 M` 한 줄. 같은 값이면 다시 찍지 않고, `OnEnable` 에서 기준을 초기화하므로 **창을 열 때마다 한 줄**이 된다(중간에 획득해서 수가 바뀌면 그때 한 줄 더).

## 3. 서버를 못 읽었을 때의 동작 (안전 쪽)

`Apply()` 는 다음 중 하나라도 해당하면 **슬롯을 하나도 건드리지 않고 그대로 돌아간다.**

- `inventoryManager` 가 없다 / `prePlacedSlots` 가 null
- `EvidenceState.Instance == null`
- `EvidenceState.IsReady == false` (첫 `Refresh` 가 아직 성공하지 않음 — 실패 시 `EvidenceState` 가 5초 뒤 1회 재시도한다)

즉 서버가 죽어 있으면 **전부 보인다.** 목록을 비우면 증거를 아예 낼 수 없기 때문이다(명세 3-2). 이때 잘못된 제출은 서버의 `NOT_ACQUIRED` 거절이 그대로 막는다(2차 방어, 질문·증거 횟수 소비 없음).

슬롯별로도, `itemId` 가 비어 있으면(아직 바인딩 전) 건너뛴다.

## 4. 선택 해제

숨기려는 슬롯이 `isSelected` 면 선택을 푼다. `ItemSlot` 은 선택된 슬롯을 **`private static currentSelectedSlot`** 으로 들고 있어 밖에서 지울 수 없다 — 이것을 남겨 두면 다음 슬롯을 누를 때 "아이템 중복 선택은 불가능합니다" 가 뜬다. 그래서 공개 메서드 `slot.OnSlotClicked()` 로 토글을 되돌린다. 그 안에서 `currentSelectedSlot = null`, `HideNotice()`, `ChatManager.ClearSelectedItem()` 까지 처리된다.

그 경로가 막힌 경우(`isUsed == true` 이거나 `slot.inventoryManager == null` 이면 `OnSlotClicked` 이 즉시 반환한다)에는 `isSelected = false` 를 직접 내리고, `inventoryManager.chatManager`(없으면 `FindObjectOfType<ChatManager>(true)`)의 `ClearSelectedItem()` 과 `HideNotice()` 를 부른다.

## 5. 통합이 붙일 오브젝트 조건

- **`OnEnable` 이 불리는 오브젝트여야 한다** — 즉 아이템 창을 열 때 `SetActive(true)` 되는 오브젝트. `ItemInventoryManager` 가 붙은 오브젝트가 그렇다면 같은 오브젝트에 붙이는 것이 가장 단순하다(`inventoryManager` 자동 탐색이 바로 맞는다)
- 창 패널이 따로 켜지고 `ItemInventoryManager` 가 그 **부모**에 있다면 패널에 붙여도 된다(`GetComponentInParent` 로 찾는다). 반대로 매니저가 **자식**에 있으면 자동 탐색이 실패하므로 인스펙터에서 직접 꽂는다
- 창이 켜진 채로 유지되는(꺼지지 않는) 오브젝트에 붙이면 창을 다시 열어도 `OnEnable` 이 불리지 않아 재적용이 `OnChanged` 뿐이 된다 — 피할 것
- 씬 부착·Play 확인은 명세 4장 그대로

## 6. 확인한 것 / 못 한 것

**확인한 것**

- 배치모드 컴파일(Unity 2022.3.62f3, 이 워크트리): `error CS` **0건**, `warning CS` 0건. `Library/ScriptAssemblies/Assembly-CSharp.dll` 에 `ItemSlotAcquiredFilter` 심볼이 들어간 것으로 이번 빌드에 포함됐음을 확인
- 새 스크립트 `.meta`(guid `e0a5aa9cf6b108e4d8fb2e37dce16ac1`) 생성·커밋 포함. 임포트 부산물(`.vscode/settings.json` 수정)은 원복해 작업 트리에 신규 2개 파일만 남겼다
- 사용한 API가 모두 공개 멤버임을 원본에서 확인: `ItemInventoryManager.prePlacedSlots`·`chatManager`·`HideNotice()`, `ItemSlot.itemId`·`isUsed`·`isSelected`·`slotButton`·`inventoryManager`·`OnSlotClicked()`, `EvidenceState.Instance`·`IsReady`·`IsAcquired()`·`OnChanged`·`Refresh()`, `ChatManager.ClearSelectedItem()`

**못 한 것 (통합·S3 몫)**

- **Play Mode 실측 전부.** 워크트리에는 에디터가 없다 — 증거 3개만 줍고 진입했을 때 그 3개만 보이는지, 초기화 뒤 0개인지, 서버를 막았을 때 전부 보이는지는 메인 트리에서 확인해야 한다
- `applyDelayFrames = 1` 이 실제로 충분한지. 한지호 쪽 바인딩은 웹 요청 뒤라 보통 1프레임보다 늦게 끝나므로, 실질적인 재적용은 **`Refresh()` 응답의 `OnChanged`** 가 담당한다. 1프레임 지연은 "이미 응답이 캐시된 채 창을 다시 여는" 경우를 위한 보조다. 실측에서 늦으면 값을 키우면 된다(코드 변경 불필요)
- 슬롯 수(23)와 서버 증거 수가 다를 때의 실제 매핑. 코드는 `prePlacedSlots` 전체를 돌며 null·빈 `itemId` 를 건너뛰므로 어느 쪽이 길어도 안전하지만, 실제 개수 조합은 확인하지 못했다
- `hideUnacquired = false` 경로(버튼만 잠그기)는 컴파일만 확인했고 동작은 미실측
