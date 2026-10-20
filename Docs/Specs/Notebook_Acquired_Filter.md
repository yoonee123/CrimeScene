---
task: UNITY-46
role: S2
---
# 명세: 수첩 — 아직 안 주운 증거 숨기기

- 작성: `[브레인]` 세션, 2026-10-13. **상태: 확정**
- Jira **UNITY-46**
- 범위: **`Assets/Sleepyeon/SourceCode/RoomInventoryManager.cs` 수정만**(김서연 폴더 — 바인딩 3-1. 사용자가 김서연에게 알림 완료 2026-10-13). `NotebookManager`·다른 파일·씬·프리팹은 바꾸지 않는다
- 병렬: 다른 작업과 파일이 겹치지 않는다
- 함께 보는 문서: `204_rooms_notebook.md`(수첩 구조·`:27` 획득 정본), `Specs/Evidence_Acquisition.md`(170~171 줄에 같은 처방), `Specs/Field_Structure.md` 6-1장("이 결정이 UNITY-46 을 필수로 만든다")

## 1. 왜 하나

현장은 23개 중 약 10개만 줍도록 설계했다(`Field_Structure.md` 6-1). 그런데 수첩의 방별 증거 목록이 **안 주운 증거까지 전부 보여 준다** — 수첩에서 23개를 다 읽을 수 있으면 난이도 설계가 무의미하다.

원인(2026-10-13 조사): `RoomInventoryManager.ParseAllItems`(`:185-216`)가 `GET /api/inventory` 응답 **전체**를 `acquiredItemIds` 에 넣는다(`:195-202`). DTO `ItemData`(`:10-19`)에는 `is_acquired` 필드가 없다. 그리고 목록은 씬 시작 때 한 번만 받는다(`OnEnable` → `FetchAllItemsCo`) — 2라운드 감정 결과(`desc_after`)도 수첩에 반영되지 않는다.

## 2. 동작

1. **`ItemData` 에 `public int is_acquired;`** 를 더한다(서버 응답 필드, 정본)
2. **`ParseAllItems` 에서 `is_acquired == 1` 인 것만** `acquiredItemIds` 에 넣는다. `cachedAllItems` 는 지금처럼 전체를 둔다(설명·아이콘 조회용)
3. **새로 주우면 다시 받는다**: `EvidenceState.Instance`(`Assets/Jeong/Scripts/EvidenceState.cs`)의 `OnChanged` 를 구독해 `FetchAllItemsCo()` 를 다시 돌리고, 끝나면 **지금 열린 탭**을 다시 그린다(첫 탭으로 튀지 않게). 구독은 `OnEnable`/`OnDisable`, `EvidenceState` 가 늦게 깨어나면 `Update` 에서 지연 구독(`Assets/Jeong/Scripts/ItemSlotAcquiredFilter.cs` 와 같은 방식). 다시 받으면 2라운드 `desc_after` 도 같이 반영된다
   - 요청이 진행 중이면 겹쳐 보내지 않는다(끝난 뒤 한 번 더 — 마지막 상태가 남게)
4. **방에 주운 것이 0 개면** 빈칸(`unsearchedSlotPrefab`)만 채우고 상세 패널은 비운다(이전 방·이전 상태의 상세가 남지 않게). 첫 아이템 자동 상세(`:443-456`)는 주운 것 중 첫째
5. 빈칸 6칸 채우기(`:430-440`)는 그대로 — 방마다 증거 수를 드러내지 않는다
6. `AcquireItem(string)`(`:218`)·`EvidenceState.BridgeToRoomInventory` 경로는 그대로 둔다(3번과 겹쳐도 같은 결과)
7. **그 밖은 바꾸지 않는다** — 커서 처리(`:154-165`, 204 H2), 탭·요약문·아이콘 규칙 그대로(3-1 "범위를 넘지 않는다")

## 3. 범위 밖 (기록)

- 국과수 감정서 탭(`room_forensics`, 7번째 탭) — **사용자 결정 2026-10-13: 지금은 생략**(아이템 창·쉬는 시간 감정 목록으로 읽을 수 있다. 발표 뒤 후보)
- 6번째(용의자) 탭 버튼에 남은 `OnClickTab("room_keep")` 잔재 — 무해, 씬 값이라 이번에 손대지 않는다 — **2026-10-20 지움**(관통 QA F2, #574)

## 4. 통합 몫

- 코드만이라 씬 연결 없음
- **Play 확인**(`Main_Scene`): ① 다시 하기 직후 수첩(Tab) — 방 탭마다 **빈칸만**(획득 0) ② 현장에서 증거 하나 주움 → 수첩에 그 증거만, 열려 있던 탭 유지 ③ 짐 보관소 6개 모두 → 6개 ④ 쉬는 시간 국과수 감정 뒤 수첩 상세 설명이 2라운드 설명으로 바뀜 ⑤ 다시 하기 → 다시 빈칸 ⑥ 콘솔 에러 0. 실서버 상태를 바꾸므로 끝나면 다시 하기로 되돌린다

## 5. 테스트

- 배치모드 컴파일 `error CS` 0, 2장을 시나리오 표로 옮겨 코드 위치를 적는다(보고서)
- **3-1 절차**: 보고서에 "왜·어디를·무엇을" 을 김서연이 읽을 수 있게 적고, 같은 내용을 Jira 댓글용 한 단락으로 둔다(브레인이 UNITY-46 에 남긴다)
