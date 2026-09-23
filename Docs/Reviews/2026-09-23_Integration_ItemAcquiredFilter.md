# 통합 보고: 심문 아이템 창에서 미획득 증거 숨기기 (UNITY-226)

- 작성: `[통합]` 세션, 2026-09-23
- 입력: `Docs/Integration/Integration_2026-09-23_ItemAcquiredFilter.md`
- 작업 보드: `UNITY-226` INTEGRATION_READY → **INTEGRATED**

## 1. 머지

| 항목 | 값 |
|---|---|
| PR #261 (코드) | head `14e56a0` 확인 → `gh pr merge 261 --merge --admin`(`--delete-branch` 없음), 머지 커밋 **`6b5d64e`**. 원격 `feat/item-acquired-filter` 는 따로 삭제 |
| PR #261 범위 | `ItemSlotAcquiredFilter.cs`(+237)·`.meta`(+11)·`Docs/Reviews/2026-09-23_S2_ItemAcquiredFilter.md`(+152) |
| 씬 PR | **#267** `feat/unity-226-item-filter` 커밋 `2299d1f` — **사용자 머지 대기**(`Assets/Main` 포함) |
| 씬 PR 범위 | `git diff --stat origin/main...` → `Assets/Main/Main_Scene.unity | 28 +` 한 파일 |

## 2. 부착 위치

**`InterUI/InterPanel/Itemch`** (아이템 창 자체).

- 1순위였던 `ItemInventoryManager` 의 오브젝트는 `GameManager/ItemInventoryManager` 이고 **항상 켜져 있다** → `OnEnable` 이 게임 시작 때 한 번뿐이라 부적합
- 심문을 시작할 때마다 `Inter_Manager.cs:800` 이 `interrogationUI.mainPanel`(= `InterPanel`)을 켠다. `Itemch` 는 그 자식이라 창이 열릴 때마다 `OnEnable` 이 불린다
- `Itemch` 의 부모 쪽에 매니저가 없으므로 `inventoryManager` 를 비워 두지 않고 **`GameManager/ItemInventoryManager` 를 직접 연결**했다(씬에서는 프리팹 인스턴스의 stripped 참조)
- `hideUnacquired` = true, `serverBaseUrl` = `http://15.165.65.99:3000` — `EvidenceState`·`ChatManager`·`RoundState` 와 같은 값(S3 N3 확인)

## 3. Play 확인 (실서버, 통합 지시 3장)

슬롯 상태는 에디터 코드로 `ItemInventoryManager.prePlacedSlots` 의 `activeSelf`·버튼 `interactable` 을 직접 읽었다. 창 열기는 `InterPanel.SetActive(false→true)`(심문 시작 경로와 같은 활성화), 증거 선택은 슬롯 버튼 `onClick.Invoke()`(실제 클릭 경로), 획득은 `POST /api/inventory/acquire`.

| # | 확인 | 결과 | 판정 |
|---|---|---|---|
| 1 | 3개(`alimony`·`dress`·`insulin`) 획득 → 창 처음 열기 | **여는 프레임에 이미 3개만 보임**(빈 창·23개 스침 없음). 콘솔 `[ItemSlotAcquiredFilter] 보임 3 / 숨김 20` | 통과 |
| 2 | 닫았다 다시 열기 | 같은 프레임에 같은 3개, 로그 `보임 3 / 숨김 20` | 통과 |
| 3 | 2개(`glass_chop`·`yearbook`) 더 획득 → 다시 열기 | 5개, `보임 5 / 숨김 18` | 통과 |
| 4 | 보이는 증거 제출 | `alimony`·`dress` 로 2회 제출. 서버 로그에 **`증거 거절 … NOT_ACQUIRED` 없음** — 거절 판정(`Server/index.js:237~250`)을 지나 Gemini 호출(`:290`)까지 갔다. "아직 확보하지 못한 증거입니다" 안내 **없음**. 다만 용의자 응답은 **Gemini 503 과부하**(3회 재시도 후 500)로 받지 못함 | 통과 (필터 범위) |
| 5 | "처음부터 다시"(`GameRestart.RestartGame`) → 창 | `보임 0 / 숨김 23`, 필터 관련 에러 0 | 통과 |
| 6 | 서버 차단(`EvidenceState`·필터 주소를 `127.0.0.1:9` 로 두고 Play, 저장 안 함) → 창 | **23개 전부 보임**, `EvidenceState.IsReady=False`, 필터 경고 한 줄 `증거 목록 조회 실패 (숨기지 않음)` | 통과 |
| 7 | `hideUnacquired=false` → 창 | 23개 보임, 버튼 활성은 획득한 5개만, `보임 23 / 숨김 0`. true 로 되돌리니 `보임 5 / 숨김 18` | 통과 |
| 8 | (N1) used=1 슬롯 선택 상태로 reset 뒤 창 | **재현하지 않음** — 아래 4장 | 해당 없음 |
| 9 | 콘솔 에러 | 필터 기인 에러 **0**. 에러로 찍힌 것은 ① Gemini 503 에 따른 `[통신 에러] … 500`(외부) ② 6번 서버 차단 중 `EvidenceState` 의 기존 `증거 목록 조회 실패`(의도한 상황) | 통과 |

첫 줄 로그 값: `[ItemSlotAcquiredFilter] 보임 3 / 숨김 20`.

관찰: 획득을 클라이언트 밖(`curl` 로 `acquire`)에서 바꾼 직후 창을 열면 `보임 0 → 보임 1` 처럼 **한 번 갱신된다**(`EvidenceState` 캐시가 옛 값 → `Refresh` 응답). 실제 게임은 `EvidenceState.Acquire` 로 줍기 때문에 캐시가 이미 최신이라 생기지 않는다.

## 4. 8번(N1)을 재현하지 않은 이유

- DB `items.is_used_in_int` 를 1 로 만드는 경로는 `POST /api/inventory/use`(`Server/index.js:628`) 하나뿐이고, 클라이언트에서 이것을 부르는 `ItemInventoryManager.PostUseItem` 은 **호출처가 없다**. 채팅으로 증거를 내도 DB 플래그는 바뀌지 않는다
- 이 값을 되돌리는 엔드포인트가 없어(`inventory/reset` 은 획득 목록만 비움, `:615`) 실서버 DB 에 켜면 **그 증거가 모든 사람에게 영구히 잠긴다**
- 따라서 **현재 게임에서는 N1 조건이 생기지 않는다.** 누군가 `/use` 를 연결하게 되면 그때 다시 본다

## 5. 서버 상태 원복

- 테스트 뒤 `POST /api/inventory/reset` 으로 획득 목록을 비웠다(`acquired_item_ids: []`). 5번의 `GameRestart` 가 용의자 상태도 초기화했다
- 6번 때 바꾼 씬 주소는 Play 종료 뒤 원래 값으로 되돌리고 저장 — 씬 diff 는 부착 한 건(+28줄) 그대로
- 에디터 조작 중 `PlayerSettings.runInBackground` 가 `ProjectSettings.asset` 에 저장된 것을 발견해 원래 값(0)으로 되돌렸다. 커밋에 포함되지 않음

## 6. 정리

| 대상 | 결과 |
|---|---|
| 원격 `feat/item-acquired-filter` | 삭제 완료 |
| 워크트리 `pensive-zhukovsky-d977c3`(S2, 로컬 `feat/item-acquired-filter`), `loving-chatelet-d028fc`(S2), `admiring-carson-c2de4d`(S3), `determined-haslett-a47189`(S3) | 커밋되지 않은 파일 없음 확인. 브레인에 세션 보관 요청 → 회신 뒤 제거 (결과는 브레인 전송 메시지에 적는다) |
| `docs-portraits`(브레인) | 지시대로 남김 |
| 통합 브랜치 `feat/unity-226-item-filter` | PR #267 사용자 머지 뒤 `main` 복귀·`pull --ff-only`·로컬 삭제 |
| 이 보고서 워크트리 `docs-int-item-filter` | 이 세션에서 제거 예정 |

## 7. Jira

- **UNITY-226**: 코드 PR #261 머지(`6b5d64e`), 씬 PR #267 사용자 머지 대기. 근거: 이 보고서

## 문서 영향

- `Docs/Specs/Item_Slot_Acquired_Filter.md`: 2장 결정 3("새 HTTP 호출을 만들지 않는다") → 매핑 전용 `GET /api/inventory` 를 직접 받는다. 3장 동작 2(`slot.itemId` 로 판단) → 응답 순서 매핑으로 판단. 3장 인스펙터의 `applyDelayFrames` 삭제, `serverBaseUrl` 추가(S3 재검증 N4)
- `Docs/Specs/Item_Slot_Acquired_Filter.md` / 4장 부착 위치: "`ItemInventoryManager` 오브젝트 또는 그 패널" → 이 씬에서는 **`InterUI/InterPanel/Itemch`**, `inventoryManager` 직접 연결 필요(매니저가 항상 켜진 `GameManager` 에 있음)
- `201_common.md` 3장(통합 씬 구성): `InterUI/InterPanel/Itemch` 에 `ItemSlotAcquiredFilter` 부착
- `202_interrogation.md` 스크립트 표: `ItemSlotAcquiredFilter` 신규 1개(아이템 창에서 미획득 증거 숨김, 근거 `EvidenceState`)
- `203_suspect_items.md`: 슬롯 필터는 우리 쪽 덧붙임(`Itemch` 의 `ItemSlotAcquiredFilter`)으로 해결 — `ItemInventoryManager` 가 `is_acquired` 를 직접 보게 되면 뗀다. 참고로 `ItemInventoryManager.OnEnable` 은 `GameManager` 가 항상 켜져 있어 게임 시작 때 한 번만 돈다
- `SUMMARY.md`: 한 줄 — 심문 아이템 창은 현장에서 획득한 증거만 보인다(UNITY-226)
- `206_server.md`: `POST /api/inventory/use` 의 사용처 "없음" 은 그대로 맞다(재확인). 덧붙일 것: `is_used_in_int` 를 되돌리는 엔드포인트가 없음
