# DB 담당 협의 사항 (2026-09-11)

- 작성: `[브레인] CrimeScene` 세션. 배포 서버(`http://15.165.65.99:3000`)의 조회 API 로 읽은 실제 DB 값과 저장소 코드·문서를 대조한 결과다. DB 에 직접 접근하지 않았다.
- 목적: 심문 규칙 v2(`100_game_design.md` 5장, `Specs/Interrogation_Engine_v2.md`)를 위해 DB 쪽에서 결정·수정할 것을 한 번에 전달한다. 우선순위순.

---

## A. 새 테이블·컬럼 (v2 에 필요)

### A-1. 용의자별 증거 연관도 표 (D2) — **결정 필요**

서버 `keyItems` 부분 문자열 판정을 DB 표로 옮긴다. 현재 `keyItems` 와 실제 `item_id` 는 거의 안 맞는다 (장심사는 유효 증거 0개).

```sql
CREATE TABLE evidence_relevance (
  suspect_id VARCHAR(32) NOT NULL,
  item_id    VARCHAR(64) NOT NULL,
  tier       ENUM('decisive','related','irrelevant') NOT NULL DEFAULT 'irrelevant',
  note       VARCHAR(255) NULL,
  PRIMARY KEY (suspect_id, item_id),
  FOREIGN KEY (suspect_id) REFERENCES suspects(suspect_id),
  FOREIGN KEY (item_id) REFERENCES items(item_id)
);
```

- 5명 × 23개 중 `decisive`·`related` 만 넣고 나머지는 없음 = `irrelevant`.
- 초안(기획 검토용, `100_game_design.md` 4.3 제안 열 기준):

| suspect_id | decisive | related |
|---|---|---|
| beautiful | yearbook, credit_card, insulin, park_sp | glass_chop, fire_extinguisher, shoulder_girdle |
| director | loan_contract, alimony, training | makeup_bag, glass_chop |
| reporter | hong_notebook, stocking, endorphin | name_card, engagement, victim_sp |
| screening | deposit, paparazzi, victim_sp | engagement |
| swan | dress, park_tb, makeup_bag | energy_drink |

⚠ 기획(정서윤)이 확정할 표이며 DB 담당은 테이블과 입력만. 확정 전에는 서버 상수로 운영한다.

### A-2. 심문 상태 테이블 (세션·긴장도 영속화)

지금은 긴장도가 서버 메모리에만 있어 재시작 시 사라진다. 1차는 서버 파일(`Server/data/*.json`)로 가고, 2차에 DB 로 옮길 때 아래 DDL.

```sql
CREATE TABLE interrogation_state (
  suspect_id            VARCHAR(32) PRIMARY KEY,
  tension               TINYINT UNSIGNED NOT NULL DEFAULT 10,
  sessions_used         TINYINT UNSIGNED NOT NULL DEFAULT 0,
  session_active        BOOLEAN NOT NULL DEFAULT FALSE,
  questions_left        TINYINT UNSIGNED NOT NULL DEFAULT 0,
  session_start_tension TINYINT UNSIGNED NOT NULL DEFAULT 10,
  evidence_left         TINYINT UNSIGNED NOT NULL DEFAULT 2,
  used_item_ids         JSON NOT NULL,
  leaked_secrets        JSON NOT NULL,
  history               JSON NOT NULL,
  updated_at            TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
  FOREIGN KEY (suspect_id) REFERENCES suspects(suspect_id)
);
CREATE TABLE game_state (
  id                  TINYINT PRIMARY KEY DEFAULT 1,
  accused_suspect_id  VARCHAR(32) NULL,
  accused_at          TIMESTAMP NULL
);
```

- 기존 `interrogation_log.chat_count` 는 지호 UI("N번 심문한 용의자")가 읽으므로 `sessions_used` 와 같은 값으로 유지한다. v2 적용 시 **현재 값(beautiful 179, director 42 …)은 0 으로 초기화**해야 한다.

---

## B. 기존 데이터 수정 (불일치)

| # | 항목 | 현재 값 | 문제 | 요청 |
|---|---|---|---|---|
| B-1 | `items.item_id` | `'fire extinguisher'` (공백) | 아이콘 파일 `fire_extinguisher.png`, 다른 22개는 전부 snake_case. 지호 슬롯에서 아이콘 누락 경고 | `fire_extinguisher` 로 변경 (클라이언트 `RoomInventoryManager` 의 `"fire extinguisher"` 도 같이 고쳐야 함 — 슬립연) |
| B-2 | `items.room_id` | `room_stay`, `room_lodging`, `room_panel`, `room_keep`, `room_press` (5종) | 클라이언트 방 탭은 `room_waiting`/`room_keep`/`room_room`/`room_press` 4종을 코드 switch 로 가정(`100_game_design.md` 4.1). DB 값과 다르고 개수도 다름 | **어느 쪽이 정본인지 결정.** DB 5종이 맞다면 문서 4.1 표와 슬립연 탭 구성을 DB 기준으로 바꾸고, 클라이언트는 switch 대신 DB `room_id` 를 쓴다 |
| B-3 | `items.desc_after` 인물명 | 박미녀·박강남·하백조·홍기자·오원장 | `suspects.name` 과 서버 프롬프트는 한미녀·한강남·김백조·정기자·채원장 | **이름 통일** (어느 쪽으로든). 플레이어가 수첩·심문에서 다른 이름을 보게 됨 |
| B-4 | `items.item_name` | `'깨진 유리 조깨진 유리 조각들'` | 오타 | `깨진 유리 조각들` |
| B-5 | `items.is_takeable` | 배포 서버 응답에 **없음** | 저장소 서버 코드는 `SELECT … is_takeable …` 인데 응답에 컬럼이 없다. 컬럼이 없거나, 배포된 서버가 저장소보다 오래됐거나 둘 중 하나 | 컬럼 존재 여부 확인. 없으면 추가(`BOOLEAN DEFAULT TRUE`)하거나 서버 SELECT 에서 제거 |
| B-6 | `items.is_used_in_int` | 전부 0, 아이템 단위 전역 플래그 | v2 는 "같은 아이템을 같은 용의자에게 재제출 불가"라 용의자별 상태(A-2 `used_item_ids`)로 관리. 전역 플래그는 의미가 모호 | 유지할지(전역 소모) 폐지할지 결정. 유지하면 의미를 문서화 |
| B-7 | `suspects.profile` | 채원장 35세 여성, 정기자 34세, 장심사 46세 | 서버 프롬프트는 채원장 50대, 정기자 33, 장심사 45 | 한쪽으로 통일 (프롬프트를 DB 에 맞추는 편이 쉬움) |
| B-8 | `suspects.arrest_status` | 전부 0 | 의미 미정(0/1?). v2 의 지목은 `game_state.accused_suspect_id` 로 관리 | 폐지하거나 의미 확정 |

---

## C. 운영

| # | 요청 |
|---|---|
| C-1 | **DDL 을 저장소에** (`Server/schema.sql`) — 현재 스키마를 코드에서 역추정하고 있다. 시드(용의자 5명, 아이템 23개)도 `Server/seed.sql` 로 |
| C-2 | `items` 획득 상태: 방 탐색으로 아이템을 얻는 흐름이 생기면 `is_acquired`(또는 별도 `player_items`)가 필요하다. 지금은 클라이언트가 전부 획득으로 간주 (`204_rooms_notebook.md` 2장). 기획 확정 후 요청 |
| C-3 | `interrogation_log` 이름이 서버 인메모리 로그와 혼동된다. v2 에서 `interrogation_state` 로 통합하면 이 테이블은 `sessions_used` 뷰로 남기거나 폐지 |

---

## D. 결정 순서 제안

1. B-2(방 정본) 와 B-3(인물명) 은 기획·클라이언트·DB 세 쪽이 걸리므로 먼저.
2. A-1 표는 기획이 확정 → DB 담당이 테이블 생성·입력.
3. B-1·B-4·B-5·B-7 은 DB 단독 수정.
4. A-2 는 서버 v2 5-C 통합 이후(파일 → DB 이전 시점).
