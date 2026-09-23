---
task: UNITY-226
role: S2
---
# 명세: 심문 아이템 선택 창에서 미획득 증거 숨기기

- 작성: `[브레인] CrimeScene` 세션, 2026-09-23. **상태: 확정.** 근거: 2026-09-23 사용자 실측 — "아이템을 제출하고 질문하면 *아직 확보하지 못한 증거입니다* 가 뜬다. 확보하지 못했으면 **선택 창에 아예 안 떠야 한다**"
- Jira **UNITY-226**. 선행: UNITY-42(증거 획득, 서버가 `is_acquired` 를 준다). 관련: 한지호에게 2026-09-18 에 요청해 둔 "슬롯 필터" — 이 작업이 그 자리를 채운다
- 담당: 정서윤. 범위: **`Assets/Jeong/Scripts/`(신규 1개)**. 씬 부착은 통합. **서버 변경 없음**
- 팀원 코드·프리팹 원본은 고치지 않는다(`Assets/Jiho/Scripts/ItemInventoryManager.cs`·`ItemSlot.cs` 무수정)

---

## 1. 지금 무슨 일이 일어나나 (2026-09-23 조사)

| 곳 | 사실 |
|---|---|
| `ItemInventoryManager`(한지호) | 창이 열릴 때 `GET /api/inventory` 응답 **23개를 순서대로** `prePlacedSlots[i]` 에 채운다(`ItemInventoryManager.cs:95~110`). **`is_acquired` 를 보지 않는다** — 얻지 않은 증거도 그대로 보인다 |
| `ItemSlot`(한지호) | `public string itemId` 를 들고 있다(`Setup` 이 채운다). 슬롯 오브젝트를 끄고 켜는 것은 아무도 하지 않는다 |
| 서버 `POST /api/chat` | 얻지 않은 증거를 내면 `NOT_ACQUIRED` 로 거절하고 고정 문구를 준다. **질문도 증거 횟수도 소비하지 않는다**(`206_server.md` 2-2) |
| `ChatManager` | 그 거절을 받아 안내 문구 "아직 확보하지 못한 증거입니다." 를 띄운다 — **디버그 메시지가 아니라 의도된 거절 안내다** |
| `EvidenceState`(우리) | 획득 목록을 이미 들고 있다. `IsAcquired(itemId)`·`AcquiredIds`·`IsReady`·`OnChanged`·`Refresh()` 가 공개돼 있다 |

즉 규칙은 서버가 지키고 있고 잘못된 제출이 게임을 망치지도 않는다. 문제는 **UI 가 낼 수 없는 증거를 보여 준다**는 것이다.

## 2. 결정

1. **선택 창에서 미획득 증거 슬롯을 숨긴다**(비활성). 회색 처리가 아니라 **안 보이게** 한다 — 사용자 지시
2. 한지호 코드는 고치지 않는다. `SuspectSelectRoundGate`(용의자 선택 창)와 같은 방식으로 **덧붙이는 컴포넌트**를 쓴다
3. 판단 근거는 `EvidenceState`(이미 서버 `is_acquired` 를 들고 있다). 새 HTTP 호출을 만들지 않는다
4. 서버의 `NOT_ACQUIRED` 거절과 안내 문구는 **그대로 둔다**(2차 방어)

## 3. `ItemSlotAcquiredFilter.cs` (신규, `Assets/Jeong/Scripts/`)

`ItemInventoryManager` 가 붙은 오브젝트(또는 그 창)에 통합이 붙인다.

**인스펙터**

| 필드 | 뜻 |
|---|---|
| `inventoryManager` | 비면 같은 오브젝트 → 부모 순으로 찾는다 |
| `hideUnacquired` (기본 true) | false 면 숨기지 않고 `Button.interactable` 만 끈다(시연 중 급할 때 되돌리는 스위치) |
| `applyDelayFrames` (기본 1) | 한지호 쪽 바인딩이 끝난 뒤 적용하기 위한 지연(⚠ 제안값) |

**동작**

1. `OnEnable`(창이 열릴 때마다): 먼저 **지금 아는 값으로 한 번 적용**하고, `EvidenceState.Instance?.Refresh()` 를 부른다. `EvidenceState.OnChanged` 를 구독해 값이 오면 다시 적용한다. `OnDisable` 에서 구독 해제
2. 적용: `inventoryManager.prePlacedSlots` 를 돌며 슬롯의 `itemId` 로 판단한다
   - `itemId` 가 비어 있으면(아직 바인딩 전) **건드리지 않는다**
   - `EvidenceState` 가 없거나 `IsReady == false` 면 **아무것도 숨기지 않는다**(서버를 못 읽었는데 목록을 비우면 아무 증거도 못 낸다)
   - 획득했으면 슬롯을 켜고, 아니면 `hideUnacquired` 에 따라 슬롯 오브젝트를 끄거나 버튼만 잠근다
3. 한지호 쪽은 창을 열 때마다 슬롯을 다시 `Setup` 한다. 그래서 **바인딩 직후에도 한 번 더 적용**해야 한다 — `applyDelayFrames` 만큼 기다렸다 적용하는 코루틴을 `OnEnable` 에서 함께 돌린다
4. 숨긴 슬롯이 **선택 상태였다면** 선택을 푼다: `ChatManager.ClearSelectedItem()` 을 부른다(공개 메서드). 잘못 선택한 채 창이 닫히는 것을 막는다
5. 로그는 `[ItemSlotAcquiredFilter] 보임 N / 숨김 M` 한 줄만(창을 열 때마다 한 번)

**주의**

- `prePlacedSlots` 의 슬롯 수(23)와 실제 증거 수가 다를 수 있다. 널 슬롯은 건너뛴다
- `ItemSlot.isUsed`(이미 낸 증거)는 이 컴포넌트가 다루지 않는다 — 기존 동작 그대로 둔다

## 4. 통합 메모 (지시서로 옮길 것)

1. `ItemSlotAcquiredFilter` 를 **창이 열릴 때 켜지는 오브젝트**(`ItemInventoryManager` 가 붙은 곳 또는 그 패널)에 붙인다. `OnEnable` 이 불려야 한다
2. Play 확인:
   - 현장에서 증거 3개만 줍고 심문 진입 → 아이템 창에 **그 3개만** 보인다
   - 보이는 증거를 제출 → 정상 판정(안내 문구 없음)
   - "처음부터 다시" 로 초기화 → 창에 아무 증거도 없다(획득 0)
   - 서버를 막고 창을 열면 **전부 보인다**(안전 쪽). 콘솔 에러 0
3. 한지호에게 전달: 슬롯 필터는 우리 쪽 덧붙임으로 해결했다. `ItemInventoryManager` 가 `is_acquired` 를 직접 보게 되면 이 컴포넌트를 떼면 된다

## 5. 경계 — 하지 않는 것

- `ItemInventoryManager`·`ItemSlot` 수정, 프리팹 원본 수정
- 서버 변경, `NOT_ACQUIRED` 거절·안내 문구 변경
- 수첩 증거 목록 필터(김서연, UNITY-46)
- 이미 사용한 증거(`is_used_in_int`) 표시 방식 변경
