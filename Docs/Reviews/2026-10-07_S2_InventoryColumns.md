# S2 구현 보고: 서버 아이템 조회를 새 DB 열 이름에 맞춤 (UNITY-240)

- 작성: `[S2 InventoryColumns]` 세션, 2026-10-07
- 입력: `Docs/Specs/Inventory_Column_Rename.md` (origin/main `1bdc237`)
- 브랜치: `fix/unity-240-inventory-columns` (origin/main `1bdc237` 기준)
- 상태: IMPLEMENTED

## 1. 바꾼 것

| 파일 | 내용 |
|---|---|
| `Server/index.js` | `/api/inventory` SELECT 를 `desc_round1 AS desc_after, desc_round2 AS desc_r2` 로. 그 아래 코드(F4 감정 행 교체, `desc_r2` 응답 제외)는 그대로. 주석 한 줄 추가 |
| `Server/test/helpers.js` | `FAKE_ITEMS` 열을 실제 DB 이름(`desc_round1`·`desc_round2`)으로. 가짜 풀이 `SELECT … FROM items`(WHERE 없는 목록 조회)에 대해 **SQL 이 고른 열만, 별칭을 반영해** 돌려주는 `projectItems` 추가. 다른 쿼리(`WHERE item_id = ?`·`WHERE is_appraisable = 1`·INSERT·UPDATE)의 동작은 그대로 |
| `Server/test/forensics.test.js` | 자체 픽스처 `ITEMS` 열 이름을 `desc_round1`·`desc_round2` 로. 감정 10 의 기대값을 `item.desc_round1` 로(응답 쪽 `row.desc_after` 단언은 그대로). 감정 6 의 키 순서 단언에서 `is_appraisable` 제외 필터를 없앴다 — 이제 가짜 풀이 SELECT 열만 주므로 필요 없고, 응답에 `desc_round1`·`desc_round2`·`desc_r2`·`is_appraisable` 같은 열이 새지 않는다는 것까지 정확히 검사한다 |

서버 안에서 `desc_after`·`desc_r2` 를 SQL 로 읽는 곳은 `/api/inventory` 하나뿐이었다(`grep` 확인). `is_appraisable` 조회(`index.js` 88행)와 `/api/inventory/acquire` 의 `item_id, is_takeable` 은 이름이 같아 손대지 않았다.

## 2. 명세와 다른 판단

- **가짜 풀이 없는 열을 고르면 던진다.** 명세는 "SQL 이 고른 열만 돌려주게" 이고 그러면 옛 SQL 은 "응답에 `desc_after` 가 없어" 실패한다고 적었다. 나는 고른 열이 픽스처에 없으면 실제 MySQL 처럼 `Unknown column '…' in 'field list'`(`code: ER_BAD_FIELD_ERROR`)를 던지게 했다. 운영 증상(500)과 같은 모양으로 실패하고, 열 이름이 틀린 SQL 을 조용히 `undefined` 로 넘기지 않는다. 옛 SQL 로 실패하는 것은 명세 의도대로다(아래 3장)
- 정규식은 `SELECT <열[, 열 AS 별칭]…> FROM items` 꼴만 해석한다. 해석 못 하는 열 표현(함수·`*` 등)이 오면 던지므로, 나중에 목록 SQL 꼴이 바뀌면 테스트가 바로 알린다

## 3. 테스트 결과

`cd Server && npm ci && npm test` (`node --test test/*.test.js`)

**고치기 전 SQL(`desc_after, desc_r2`) + 새 픽스처·가짜 풀**: tests 110 / pass 99 / **fail 11** — 모두 `GET /api/inventory` 가 500(`500 !== 200`) 이거나 그 응답의 `inventory` 가 없어서다.

```
✖ inventory/reset: 획득 목록만 비운다. 용의자 상태·DB 는 건드리지 않는다
✖ inventory: 항목마다 is_acquired(0/1), 루트 acquired_count. acquire 뒤 1 로 바뀐다
✖ 감정 3: 감정 대상이 아닌 아이템(yearbook·makeup_bag)은 주웠어도 목록에 없다
✖ 감정 4: 감정 뒤 GET /api/inventory 는 그 행만 2라운드 텍스트, is_forensics_done 1. desc_r2 는 응답에 없다
✖ 감정 5: desc_r2 가 NULL 인 감정 대상은 설명이 그대로, 이름은 언제나 그대로
✖ 감정 6: 행 수와 순서가 감정 전후로 같다 (F5)
✖ 감정 7: 감정서 2종은 감정 대상이 아니다 — 주워도 forensics_item_ids 에 들지 않고 설명도 그대로 (옛 F6 삭제)
✖ 감정 8: 아무것도 안 주우면 감정서도 자동으로 들어오지 않는다. done 은 참, 목록은 빈 배열
✖ 감정 10: inventory/reset 뒤 전부 1라운드 텍스트로 돌아간다
✖ 감정 11: reset-tension 5회 뒤도 1라운드 텍스트
✖ 감정 13: 2라운드로 넘어가도 감정 상태가 남는다 (F9)
```

**고친 SQL**: tests 110 / **pass 110** / fail 0.

응답 모양: 감정 6 이 첫 행의 키를 정확히 `item_id, room_id, item_name, desc_after, is_takeable, is_used_in_int, is_acquired, is_forensics_done` 로 단언한다 → `desc_r2`·`desc_round1`·`desc_round2` 키가 응답에 없다(명세 5장의 배포 뒤 확인 항목과 같은 내용을 테스트로 덮음). 실서버·DB 호출은 하지 않았다.

## 4. 통합 메모

- `Server/` 만 바꾼다 → Claude 머지 범위. 배포는 명세대로 UNITY-230 통합 세션이 이 PR 머지 뒤 함께 한다
- 배포 뒤 확인(명세 5장): 운영 `curl localhost:3000/api/inventory` 200, `credit_card` 의 `desc_after` 가 1라운드 설명, 응답에 `desc_r2`·`desc_round1`·`desc_round2` 키 없음

## 문서 영향

- `Docs/206_server.md`: `items` 테이블 열 이름이 `desc_after` → `desc_round1`, `desc_r2` → `desc_round2` 로 바뀌었고 `item_name_round2` 열이 생겼다(서버는 읽지 않음). `/api/inventory` 응답 필드 이름은 `desc_after` 그대로(별칭) — 문서의 응답 표는 그대로, DB 열 설명만 갱신
