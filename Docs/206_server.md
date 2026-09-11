# 206 — 서버 (Server/index.js)

> Node.js 18+ / Express 5 / `@google/genai`(Gemini `gemini-3.1-flash-lite`) / `mysql2`. 배포 `http://15.165.65.99:3000` (HTTP 평문, 무인증).
> 소유: ⚠ 확인 필요. 환경변수 `.env`: `PORT`, `GEMINI_API_KEY`, `DB_HOST`, `DB_USER`, `DB_PASSWORD`, `DB_NAME`.
> 기획 근거: `100_game_design.md` 3~5장.
> **⚠ 2026-09-11: 이 문서는 v1 서버를 기술한다.** 심문 규칙 v2(`100_game_design.md` 5장) 에 따라 `/api/chat` 로직·상태·API 가 `Specs/Interrogation_Engine_v2.md` 대로 재작성될 예정이며, 완료 후 이 문서를 갱신한다.

## 1. 심문 `POST /api/chat`

요청 (`ChatManager.ChatRequestPayload`):

```json
{ "suspect_id": "beautiful", "message": "어제 저녁 어디 있었죠?", "is_item": false, "item_id": "" }
```

응답:

```json
{ "success": true, "suspect_id": "beautiful", "response": "…(최대 90자)", "emotion": "nervous",
  "tension": 35, "tensionDelta": 15, "bpm": 85, "evidenceValid": false, "deceptive": true,
  "caseResolved": false, "isRetried": false }
```

처리 순서:

1. `suspect_id` 정규화 (소문자, 별칭 표 `SUSPECT_ID_ALIASES`). **미등록 ID 는 조용히 `beautiful` 로 폴백** (⚠ 400 권장)
2. 압박 점수: `is_item` 이면 `keyItems` 포함 여부로 +20 / −5. 아니면 Gemini 분석기(0~20) 와 `getMinimumQuestionScore`(5 또는 15) 중 큰 값. 503 시 최대 3회 재시도(1.5s → 배수)
3. `tension = clamp(이전 + 점수, 0, 100)` 을 **대사 생성 전에 저장** (⚠ 대사 생성 실패 시 이중 가산, S3 H4)
4. 캐릭터 프롬프트 + 긴장도 규칙 + (≥80 / ≥100 특수 지시) 로 Gemini 호출, JSON `{reply, emotion}` 스키마
5. `deceptive = emotion ∈ {panic, angry, nervous}`, `caseResolved = tension ≥ 100`, `bpm = tensionToBpm(tension)`
6. 인메모리 `interrogationLogs[id]` 에 통계 push (대사 원문 없음)

## 2. 나머지 API

| 메서드·경로 | 요청 | 응답 | 호출자 |
|---|---|---|---|
| `POST /api/reset-tension` | `{suspect_id?}` | 해당(없으면 전체) tension=10, 로그 비움 | `ChatManager.ResetTension` (디버그 버튼, PR #65). ⚠ 빈 `suspect_id` 는 전체 초기화 → 400 권고 |
| `GET /api/test-db` | — | `{db_time}` | 없음 |
| `GET /api/suspects` | — | `{success, total_suspects, suspects:[{suspect_id,name,profile,relations,arrest_status}]}` — `ORDER BY` 없음 (⚠ S3 H5) | `SuspectManager` |
| `GET /api/suspects/interrogate-count` | — | `{interrogations:[{suspect_id, chat_count}]}` | `SuspectManager` |
| `POST /api/suspects/interrogate` | `{suspect_id}` | `chat_count+1` (없으면 INSERT 1) | `SuspectManager` |
| `GET /api/interrogation-log/:suspectId` | — | 인메모리 로그 (별칭 미정규화 → 404) | 없음 |
| `GET /api/inventory` | — | `{success, total_items, inventory:[{item_id, room_id, item_name, desc_after, is_takeable, is_used_in_int}]}` | `ItemInventoryManager`, `RoomInventoryManager` |
| `POST /api/inventory/use` | `{item_id}` | `is_used_in_int = TRUE` | 없음 (⚠ S3 M3) |
| `GET /` | — | 상태 문자열 | |

에러: 전역 핸들러가 모두 **500** `{success:false, message, error}` (⚠ `err.status` 반영 권장). Unity 는 non-2xx 를 통신 실패로 처리하므로 형식은 호환된다.

## 3. DB (MySQL) — 코드에서 역추정한 스키마

| 테이블 | 컬럼 (사용되는 것만) |
|---|---|
| `suspects` | `suspect_id` PK, `name`, `profile`, `relations`, `arrest_status` INT |
| `interrogation_log` | `suspect_id`, `chat_count` INT |
| `items` | `item_id` PK, `room_id`, `item_name`, `desc_after`, `is_takeable` BOOL, `is_used_in_int` BOOL |

⚠ 확인 필요: 실제 DDL, `room_id` 값 목록, `arrest_status` 의 의미(0/1?). DDL 을 `Server/schema.sql` 로 저장소에 넣을 것.

## 4. 서버 상태 (인메모리)

- `suspectTensions` — 용의자별 긴장도. **프로세스 재시작 시 10 으로 초기화**, 모든 클라이언트가 공유 (⚠ 다중 테스트 시 서로 영향, S3 H4)
- `interrogationLogs` — 상한 없음

권고 (S3 H4): 긴장도를 `interrogation_log.tension` 컬럼으로 영속화하거나 `GET /api/tension/:id` 를 추가하고, tension 저장을 대사 생성 성공 뒤로 옮긴다.

## 5. 증거 판정 상수 `keyItems`

`SUSPECT_PROMPTS[id].keyItems` 의 키워드가 `item_id.toLowerCase()` 에 **포함**되면 유효. 현재 값과 실제 `item_id` 가 거의 맞지 않는다 (`100_game_design.md` 4.3). 확정 후 **정확 일치(`===`) 목록**으로 교체하고, 장기적으로는 `items` 테이블에 `key_for`(suspect_id 목록) 컬럼을 두어 DB 에서 판정한다.

## 6. 실행

```bash
cd Server
npm install
npm start        # node index.js, PORT 기본 3000
```

- `package.json` 의 `openai` 의존성은 미사용 (⚠ 제거)
- 로컬 서버로 Unity 를 붙일 때는 각 스크립트의 주소를 `http://localhost:3000` 으로 바꾸되 커밋하지 않는다 (`201_common.md` 4.3)

## 7. 알려진 문제 요약 (2026-09-09)

| # | 내용 |
|---|---|
| H3 | `keyItems` ↔ `item_id` 불일치 → 핵심 증거가 −5 |
| H4 | tension 을 Gemini 실패 전에 커밋 / 인메모리 / 전 클라이언트 공유 / 클라이언트 초기값 10 하드코딩 |
| H5 | `/api/suspects` `ORDER BY` 없음 |
| M8 | 미등록 `suspect_id` 폴백, `message` 길이·타입 미검증, `is_item=true && item_id=""` 처리, 에러 코드 500 통일, 로그 API 별칭 미정규화 |
| L | `interrogationLogs` 무한 증가, `openai` 미사용 |

---
**관련 문서**: `100_game_design.md` · `202_interrogation.md` · `203_suspect_items.md` · `204_rooms_notebook.md` · `201_common.md`
