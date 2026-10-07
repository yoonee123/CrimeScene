# S3 검증: 서버 아이템 조회를 새 DB 열 이름에 맞춤 (UNITY-240)

- 작성: `[S3 검증]` 세션, 2026-10-07
- 대상: PR #326, 브랜치 `fix/unity-240-inventory-columns`, head **`7ef642b`** (원격 head 와 일치 확인)
- 기준 명세: `Docs/Specs/Inventory_Column_Rename.md` (origin/main `1bdc237`)
- S2 보고: `Docs/Reviews/2026-10-07_S2_InventoryColumns.md` (대상 브랜치)
- **판정: 통과 (VERIFIED)**

## 1. 테스트

| 조건 | 결과 |
|---|---|
| `7ef642b` 그대로, `cd Server && npm ci && npm test` | tests 110 / **pass 110** / fail 0 |
| 작업 사본에서 SQL 을 고치기 전(`desc_after, desc_r2`)으로 되돌림 | tests 110 / pass 99 / **fail 11** |
| 작업 사본에서 절반만 되돌림(`desc_round1 AS desc_after` 는 두고 `desc_r2` 만 옛 이름) | tests 110 / pass 99 / **fail 11** |

되돌린 두 경우 모두 실패 11건이 S2 보고서 3장의 목록과 같다(`inventory`·`inventory/reset`·감정 3·4·5·6·7·8·10·11·13). 열 하나만 틀려도 잡히므로 이번 결함(운영 500)의 재발 방지선으로 충분하다. 되돌린 변경은 `git checkout -- Server/index.js` 로 버렸고 커밋하지 않았다. 실서버·DB·EC2 는 호출하지 않았다.

## 2. SQL 과 DB 실제 열

DB 내보내기 머리줄 `item_id,room_id,item_name,item_name_round2,desc_round1,desc_round2,is_appraisable,is_takeable,is_used_in_int` 와 대조했다. `Server/index.js` 에서 `items` 를 읽고 쓰는 SQL 전부:

| 행 | SQL | 열 | DB 에 있나 |
|---|---|---|---|
| 88 | `SELECT item_id FROM items WHERE is_appraisable = 1` | `item_id`·`is_appraisable` | 있음 |
| 621 | `SELECT item_id, room_id, item_name, desc_round1 AS desc_after, desc_round2 AS desc_r2, is_takeable, is_used_in_int FROM items` | 7개 | 전부 있음 |
| 646 | `SELECT item_id, is_takeable FROM items WHERE item_id = ?` | 2개 | 있음 |
| 675 | `UPDATE items SET is_used_in_int = TRUE WHERE item_id = ?` | 2개 | 있음 |

명세 2장의 SQL 과 같다. `item_name_round2` 는 읽지 않는다(명세 4장대로).

## 3. 응답 모양

- 별칭 뒤 코드(`rows.map(({ desc_r2: descR2, ...row }) => …)`)가 `desc_r2` 를 떼어 내므로 응답에 `desc_r2` 가 없다. DB 열 이름 `desc_round1`·`desc_round2` 는 SELECT 단계에서 별칭으로 바뀌므로 응답에 나올 수 없다
- 테스트로 덮인다: 감정 6 이 첫 행 키를 정확히 `item_id, room_id, item_name, desc_after, is_takeable, is_used_in_int, is_acquired, is_forensics_done` 로 단언(이번 PR 에서 `is_appraisable` 제외 필터를 없애 더 엄격해짐), 감정 4 가 `desc_r2` 부재를 단언, `api.test.js:584` 가 기존 6개 필드 존재를 단언
- 클라이언트가 읽는 필드와 대조 — 모두 응답에 있다

| 클라이언트 | 읽는 필드 |
|---|---|
| `Assets/Jeong/Scripts/EvidenceState.cs` (`EvidenceItem`) | `item_id`·`room_id`·`item_name`·`desc_after`·`is_takeable`·`is_used_in_int`·`is_acquired`·`is_forensics_done` |
| `ForensicsReportPanel.cs`·`RoundBreakPanel.cs` | `EvidenceState` 캐시의 `item_name`·`desc_after` |
| `ItemSlotAcquiredFilter.cs` | `item_id` |
| 김서연 `Assets/Sleepyeon/SourceCode/RoomInventoryManager.cs` | `room_id`·`item_name`·`desc_after`·`is_used_in_int` |
| 한지호 `Assets/Jiho/Scripts/ItemInventoryManager.cs`·`ItemSlot.cs` | `item_id`·`item_name`·`is_takeable`·`is_used_in_int` |

## 4. 옛 열 이름 잔존

`Server/` (node_modules·test 제외)에서 `desc_after|desc_r2|desc_round` 검색: SQL 은 621행 하나뿐이고, 나머지(616·617·620·624·629행)는 주석이거나 **응답 필드/별칭** 이름으로서의 `desc_after`·`desc_r2` 다. 옛 이름을 DB 열로 읽는 곳은 더 없다.

## 5. 가짜 풀 변경의 영향

- `fakePool` 의 분기 순서는 그대로다: `UPDATE interrogation_log` → `INSERT` → `FROM items WHERE item_id = ?`(acquire, 열 2개만 반환) → `FROM items WHERE is_appraisable = 1`(감정 대상 목록) → `FROM items`(목록, 여기만 `projectItems`). 바뀐 것은 마지막 분기뿐이고, `projectItems` 의 정규식은 `FROM items` 로 **끝나는** SQL 만 해석하므로 WHERE 가 붙은 쿼리에는 닿지 않는다
- `auth.test.js` 는 자체 가짜 풀을 쓰며 `items` 를 읽지 않는다 — 영향 없음
- `FAKE_ITEMS` 에 `is_appraisable` 열이 없는 것은 변경 전과 같다(감정 대상 조회는 그 픽스처에서 빈 목록 — 기존 동작 유지). 감정 테스트는 `is_appraisable` 를 가진 자체 `ITEMS` 를 쓴다
- 고친 SQL 에서 110건 전부 통과하므로 acquire·상태·심문·감정 쪽 테스트 동작은 바뀌지 않았다

**명세와 다른 판단(브레인 채택)**: 가짜 풀이 없는 열을 고르면 `ER_BAD_FIELD_ERROR` 를 던진다. 위 1장의 되돌림 재현에서 실제로 500 경로로 실패함을 확인했다 — 운영 증상과 같은 꼴이다.

## 6. diff 범위

`git diff --stat origin/main...7ef642b`:

```
 Docs/Reviews/2026-10-07_S2_InventoryColumns.md | 54 ++++++
 Server/index.js                                |  3 +-
 Server/test/forensics.test.js                  | 22 +--
 Server/test/helpers.js                         | 33 +++-
 4 files changed, 93 insertions(+), 19 deletions(-)
```

`Server/`·`Docs/Reviews/` 뿐 → Claude 머지 범위.

## 7. 결함·권고

- 결함 없음
- 참고(비차단): `projectItems` 는 `\w+` 열 이름과 `AS` 별칭만 해석한다. 나중에 목록 SQL 에 함수·`*`·테이블 접두어가 들어가면 가짜 풀이 던져 테스트가 실패한다 — S2 가 의도한 동작이며, 그때 해석기를 넓히면 된다

## 문서 영향

- S2 보고서와 같다: `Docs/206_server.md` 의 `items` DB 열 설명(`desc_after`→`desc_round1`, `desc_r2`→`desc_round2`, `item_name_round2` 추가·서버 미사용). 응답 표는 그대로
