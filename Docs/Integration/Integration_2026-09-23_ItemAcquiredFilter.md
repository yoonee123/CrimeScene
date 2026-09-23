# 통합 지시: 심문 아이템 창에서 미획득 증거 숨기기 — PR #261 머지·씬 부착

- 대상 브랜치: `feat/item-acquired-filter` (PR #261, head `14e56a0`. S3 재검증 판정 해시)
- 작성: `[브레인] CrimeScene` 세션, 2026-09-23
- 명세: `Docs/Specs/Item_Slot_Acquired_Filter.md`. 보고서: `Reviews/2026-09-23_S2_ItemAcquiredFilter.md`(끝의 `## S3 결함 수정` 절), `2026-09-23_S3_ItemAcquiredFilter.md`(1차, 불채택), `2026-09-23_S3_ItemAcquiredFilter_Recheck.md`(**재검증 통과, 6장 통합 확인 항목**)
- Jira **UNITY-226**. 작업 보드: 착수 `set UNITY-226 INTEGRATION_READY --role integration`, 머지 뒤 `set UNITY-226 INTEGRATED --role integration`
- 성격: **에디터 통합.** 서버 변경·배포 없음. 메인 트리에서 에디터를 연결한 채 진행한다
- 착수 조건: 보드 `UNITY-226 VERIFIED` **그리고** 0장 채택

## 0. 브레인 채택

- [x] **채택 (2026-09-23).** 1차 S3 불채택(D1: 창을 처음 열면 슬롯 23개가 전부 숨겨져 증거를 낼 수 없음 — 씬의 `ItemSlot.itemId` 가 옛 값 `fire extinguisher` 로 직렬화돼 있었다) → S2 가 **매핑을 직접 받는 방식**으로 재작성(`14e56a0`) → **재검증 통과**(차단 결함 0, 낮음 1·정보 4). 낮음 1건(선택 상태이면서 `isUsed` 인 슬롯은 숨기지 않고 잠근 채 두는데, 그 버튼은 이미 잠겨 있어 플레이어가 눌러 풀 수 없다)은 **그대로 둔다** — 도달 조건이 좁고 다음 창 열기에서 해소된다. 4장 8번에서 확인만 한다

## 편집 허용 파일

- `Assets/Main/Main_Scene.unity` — **에디터로만**(컴포넌트 부착 1건)
- `Docs/Reviews/<날짜>_Integration_ItemAcquiredFilter.md` (보고서 — docs PR)

코드(`.cs`)·`Server/`·팀원 폴더·프리팹 원본은 바꾸지 않는다.

---

## 1. 순서

1. `[통합]` 선언 → 메인 트리 `main`·깨끗 확인 → `git pull --ff-only origin main` → 보드 `INTEGRATION_READY`
2. 범위 확인: `git diff --stat origin/main...origin/feat/item-acquired-filter` 가 `Assets/Jeong/Scripts/ItemSlotAcquiredFilter.cs`(+`.meta`)·`Docs/Reviews/` 뿐인지. `gh pr view 261 --json state,headRefOid` 가 `14e56a0` 인지
3. **사용자 "머지" 승인 뒤** `gh pr merge 261 --merge --admin`(`--delete-branch` 금지) → `git pull --ff-only` → 통합 브랜치 `feat/unity-226-item-filter` 를 `main` 에서 만든 뒤 원격 `feat/item-acquired-filter` 삭제
4. 에디터: 2장 부착 → 3장 Play → 씬 커밋 → PR(**`Assets/Main` 포함이라 사용자가 직접 머지**)
5. 보고서·정리(4·5장)

## 2. 씬 작업 (부착 한 건)

`ItemSlotAcquiredFilter` 를 **아이템 창이 열릴 때 켜지는 오브젝트**에 붙인다(`OnEnable` 이 불려야 한다).

- 1순위: `ItemInventoryManager` 가 붙은 오브젝트. 그 오브젝트가 항상 켜져 있다면, 창을 여닫을 때 실제로 켜고 꺼지는 패널 쪽에 붙인다
- `inventoryManager` 필드는 비워 두면 같은 오브젝트 → 부모 순으로 찾는다. 찾지 못하면 경고가 나오므로 콘솔로 확인
- `hideUnacquired` 는 true(기본). `serverBaseUrl` 은 `ChatManager`·`RoundState`·`EvidenceState` 와 같은 값인지 확인
- **어느 오브젝트에 붙였는지 보고서에 적는다**(1차 결함 때 부착 위치가 증상을 갈랐다)

## 3. Play 확인 (S3 재검증 6장)

서버는 실서버를 쓴다. 시작 전 `POST /api/inventory/reset` 으로 획득 목록을 비우면 관찰이 쉽다.

| # | 확인 | 기대 |
|---|---|---|
| 1 | 현장에서 증거 3개만 줍고 심문 진입 → 아이템 창을 **처음** 연다 | 그 3개만 보인다. **빈 창이 스쳐 지나가지 않는다.** 콘솔 첫 줄 `[ItemSlotAcquiredFilter] 보임 3 / 숨김 20` |
| 2 | 창을 닫았다 다시 열기 | 같은 3개 |
| 3 | 현장으로 돌아가 2개 더 줍고 다시 열기 | 5개 — 숨겼던 슬롯이 다시 보인다 |
| 4 | 보이는 증거를 제출 | 정상 판정. "아직 확보하지 못한 증거입니다" 가 **뜨지 않는다** |
| 5 | "처음부터 다시" → 아이템 창 | 증거 0개(전부 숨김), 콘솔 에러 0 |
| 6 | 서버를 막고(`EvidenceState` 가 한 번도 성공하지 못한 상태) 창 열기 | **전부 보인다**(안전 쪽). 숨김 0 |
| 7 | `hideUnacquired` 를 false 로 두고 열기(확인 후 true 로 되돌린다) | 전부 보이되 미획득 슬롯 버튼만 잠김 |
| 8 | (낮음 결함 확인) 증거를 하나 제출해 `is_used_in_int=1` 로 만든 뒤 `POST /api/inventory/reset` → 그 슬롯이 선택된 상태에서 창 열기 | 그 슬롯은 숨지 않고 잠긴 채 남는다. 경고 한 줄. **게임이 막히지 않으면 통과** |
| 9 | 콘솔 | 에러 0 |

## 4. 보고서

- 머지 해시(PR #261, 씬 PR 번호·사용자 머지 해시), **부착한 오브젝트 경로**, 3장 결과 표(1~9), 콘솔 첫 줄 로그 값, `git diff --stat origin/main...` 범위
- `## 문서 영향`: `201_common.md` 3장(아이템 창에 `ItemSlotAcquiredFilter` 부착), `202_interrogation.md` 스크립트 표(신규 1개), `203_suspect_items.md`(슬롯 필터를 우리 쪽 덧붙임으로 해결 — 한지호가 `is_acquired` 를 직접 보게 되면 뗀다), `SUMMARY.md` 한 줄

## 5. 정리

- 워크트리·세션: 이번 라운드 S2 2개·S3 2개(세션 보관은 브레인). `git status` 확인 뒤 `git worktree remove`, 거부되면 `\\?\` 방식
- 원격 `feat/item-acquired-filter`(1장 3). 브레인 워크트리 `docs-portraits` 는 남긴다
- 통합 브랜치는 사용자 머지 뒤 `main` 복귀·`pull --ff-only`·로컬 삭제
- 브레인에 결과 전송

## 6. 이번 통합에서 하지 않는 것

- 씬의 `ItemSlot.itemId` 옛 값(`fire extinguisher` ×23) 정리 — 새 방식은 이 값을 읽지 않는다. 손대면 씬 diff 만 커진다(다음에 정리)
- `park_diary` 연관도 등급(서버 상수), `suspects.relations` 문구(한지호) — 별도 처리
- 김서연 PR #228 대응
