---
task: UNITY-240
role: S2
---
# 명세: 서버 아이템 조회를 새 DB 열 이름에 맞춘다

- 작성: `[브레인]` 세션, 2026-10-07. **상태: 확정**
- Jira **UNITY-240**. **운영 장애 복구** — 2026-10-07 운영 `GET /api/inventory` 가 500 이다. UNITY-230(국과수) 배포의 선행
- 범위: **`Server/index.js` 한 줄 + `Server/test/`**. 클라이언트·팀원 폴더·DB 는 바꾸지 않는다

## 1. 무슨 일이 있었나

한지호가 `items` 열 이름을 처음 명세(UNITY-231 본문)대로 바꿨다(2026-10-07 사용자가 받은 DB 내보내기 `crimeScene_DB.csv` 기준).

| 뜻 | 옛 이름 (서버가 읽는 것) | 지금 DB |
|---|---|---|
| 1라운드 설명 | `desc_after` | **`desc_round1`** |
| 2라운드 설명 | `desc_r2` (UNITY-230 코드, 미배포) | **`desc_round2`** |
| 2라운드 이름 | — | `item_name_round2` (새 열) |
| 감정 대상 | `is_appraisable` | `is_appraisable` (같다) |

운영 서버(`fd94d66`)가 `desc_after` 를 SELECT 하므로 지금 500 이다. main 의 UNITY-230 코드는 `desc_r2` 까지 읽어 역시 500 이 난다.

**사용자 결정(2026-10-07)**: DB 이름을 되돌리지 않고 **서버가 맞춘다.** `item_name_round2` 는 **이번에 쓰지 않는다**(이름은 라운드가 바뀌어도 그대로 — `Forensics_Round2.md` F4 유지).

## 2. 고칠 것

`Server/index.js` `/api/inventory`(origin/main 기준 620행)의 SELECT 만 바꾼다.

```sql
SELECT item_id, room_id, item_name,
       desc_round1 AS desc_after,
       desc_round2 AS desc_r2,
       is_takeable, is_used_in_int
FROM items
```

- **별칭으로 응답 필드 이름(`desc_after`)을 지킨다.** 그 아래 코드(감정 행 교체 F4, `desc_r2` 응답 제외)는 그대로 둔다
- 클라이언트(`EvidenceState`·`RoundBreakPanel`·`ForensicsReportPanel`·`RoundState`, 김서연 `RoomInventoryManager`)가 `desc_after` 를 읽으므로 **응답 모양이 바뀌면 안 된다**
- 다른 SQL(`is_appraisable` 조회, `/api/inventory/acquire` 의 `item_id, is_takeable`)은 이름이 같으니 손대지 않는다. 서버 안에 `desc_after`·`desc_r2` 를 SQL 로 읽는 곳이 더 있으면 같이 고치고 보고서에 적는다

## 3. 테스트

**이번 결함을 테스트가 못 잡은 이유**: `Server/test/helpers.js` 의 가짜 풀이 SELECT 문과 상관없이 행의 모든 열을 돌려준다. 그래서 SQL 이 없는 열을 골라도 통과했다.

- 가짜 풀 픽스처의 열 이름을 **실제 DB 이름(`desc_round1`·`desc_round2`)으로** 바꾼다. 그리고 `/api/inventory` SELECT 에 대해서는 **SQL 이 고른 열만**(별칭 반영) 돌려주게 한다. 정규식으로 SELECT 목록을 해석하는 수준이면 된다 — 다른 쿼리의 동작은 바꾸지 않는다
- 그러면 옛 SQL(`desc_after`)로는 응답에 `desc_after` 가 없어 기존 테스트가 실패해야 한다. **고치기 전 SQL 로 한 번 돌려 실패하는 것을 보이고**(보고서에 결과), 고친 SQL 로 전부 통과
- 기존 테스트 기대값(`desc_after` 로 단언)은 응답 기준이라 그대로 둔다

## 4. 하지 않는 것

- DB 수정(한지호 몫: `fire_extinguisher` 2라운드 설명의 '오원장' → '채원장', 감정서 2종 본문 전문)
- `item_name_round2` 사용
- 배포 — UNITY-230 통합 세션이 이 PR 머지 뒤 함께 한다
- `Docs/206_server.md` 갱신 — 문서 영향으로 적기만 한다

## 5. 통합 메모

- 이 PR 은 `Server/` 만 바꾼다 → Claude 머지 범위
- 배포 뒤 확인: 운영 `curl localhost:3000/api/inventory` 200, `desc_after` 가 1라운드 설명(예: `credit_card` "한미녀의 지갑, 특별한건 없어보인다."), 응답에 `desc_r2`·`desc_round1`·`desc_round2` 키가 없다
