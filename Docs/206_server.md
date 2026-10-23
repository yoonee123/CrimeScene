# 206 — 서버 (Server/)

> Node.js 18+ / Express 5 / `@google/genai`(Gemini `gemini-3.1-flash-lite`) / `mysql2` / `bcryptjs` / `jsonwebtoken`. 배포 `http://15.165.65.99:3000` (HTTP 평문).
> 소유: 정서윤. 환경변수 `.env`: `PORT`, `GEMINI_API_KEY`, `DB_HOST`, `DB_USER`, `DB_PASSWORD`, `DB_NAME`, `JWT_SECRET`, `INTERROGATION_STATE_FILE`(선택), **`DEMO_MODE`**(선택, `1` 이면 발표 모드 라우트 등록 — 녹화 때만, EC2 `.env` 에는 녹화 동안만. 2-6·6장).
> 기획 근거: `100_game_design.md` 3~5장. 구현 명세: `Specs/Interrogation_Engine_v2.md`.
> **기준: 심문 엔진 v2 (2026-09-11 배포, 문서 갱신 2026-09-16).** 국과수 자동 감정(UNITY-230, `Specs/Forensics_Round2.md`)·`items` 열 이름 변경(UNITY-240, `Specs/Inventory_Column_Rename.md`) 반영 2026-10-07 (배포 `675491f`). 발표 모드 `/api/demo/*`(UNITY-248, `Specs/Demo_Skip.md`) 반영 2026-10-14 (배포 `d559088`, 꺼진 채). **유저 세션(`save_id`, 한지호 PR #485 머지 `c0f969a`) 반영 2026-10-16 — EC2 에는 아직 배포 전**(2-7·4장·7장 J). 용의자 프롬프트 피해자 박혜리 명시·Gemini 500 재시도(UNITY-274, `Specs/Suspect_Victim_Context.md`) 반영 2026-10-20 (배포 `8ee2396`, 2-2).

## 0. 파일 구성

| 경로 | 내용 |
|---|---|
| `server.js` | 진입점. pm2 fork 모드에서 `index.js` 의 `isMain` 가드가 false 가 되므로 여기서 `main()` 을 직접 호출한다 (PR #68) |
| `index.js` | Express 앱, 라우트 등록, 핸들러 |
| `lib/tension.js` | 상수와 긴장도 공식, 누설 주사위, `tensionToBpm` |
| `lib/state.js` | 용의자별 상태 저장소 (파일 영속) |
| `lib/prompt.js` | 시스템·사용자 프롬프트 조립 |
| `data/suspects.js` | 용의자 정의, 비밀 사다리, 증거 연관도 표 `EVIDENCE_TIERS` |
| `routes/auth.js` | 회원가입·로그인·아이디 찾기·비밀번호 재설정 (PR #75). 로그인 때 `savelogs` 세션 조회·생성과 토큰에 `saveId` (PR #485, 2-7) |
| `routes/interrogation.js` | **2026-10-16 (PR #485)** 유저 세션별 심문 상태 조회·저장 두 엔드포인트(2-7). `index.js` 가 `/api/interrogation` 에 붙인다 |
| `middleware/authMiddleware.js` | **2026-10-16 (PR #485)** `Authorization: Bearer <토큰>` 검증 → `req.user = { userId, username, saveId }`. 위 두 엔드포인트만 쓴다 |
| `test/*.test.js` | `node --test` |

## 1. 심문 라운드 규칙 (2026-09-18 배포 `fd94d66`, UNITY-221, `Specs/Interrogation_Rounds.md`)

심문은 **게임 전체 라운드 2회**다. 한 라운드 = 용의자 다섯 명 각자 **질문 8회·증거 1회**. 질문과 증거 제출 모두 1회로 센다. 상수는 `lib/tension.js`.

| 상수 | 값 | 의미 |
|---|---|---|
| `QUESTIONS_PER_ROUND` | 8 | 라운드당 용의자별 질문 수. **환경변수 `QUESTIONS_PER_ROUND`(1~8 정수, 그 밖은 8 + 경고)로 줄일 수 있다** — 로컬 테스트·촬영용, EC2 `.env` 에는 넣지 않는다. 기동 로그 `[round] 라운드당 질문 N` |
| `ROUNDS` | 2 | 라운드 수 |
| `EVIDENCE_PER_ROUND` | 1 | 라운드당 용의자별 증거 제출 횟수 |

옛 이름 `QUESTIONS_PER_SESSION`·`SESSIONS_PER_SUSPECT`·`EVIDENCE_PER_SESSION` 은 같은 값의 별칭으로 남아 있다.

**게임 단계** (루트 상태 `round`·`phase`):

```
round 1 · interrogating ─(다섯 명 질문 0)→ round 1 · break ─(POST /api/round/next)→ round 2 · interrogating ─(다섯 명 질문 0)→ round 2 · final
```

| # | 규칙 |
|---|---|
| R1 | 질문은 `phase == interrogating` 이고 그 용의자 `questions_left > 0` 일 때만. 아니면 409 `NO_QUESTIONS_LEFT`(`extra` 에 `round`·`phase`) |
| R2 | 질문 1회에 `questions_left -1`. 0 이면 그 용의자 `session_active=false`·`evidence_left=0` |
| R3 | 다섯 명 모두 0 이면 같은 쓰기 안에서 round 1 → `break`, round 2 → `final`. 응답 `round_ended: true`. **`break` 로 바뀔 때만 같은 쓰기 안에서 국과수 감정도 한다**(2026-10-07, UNITY-230 — 3장 "국과수 감정"). `final` 에서는 감정하지 않는다 |
| R4 | `POST /api/round/next` 는 `break` 에서만. round+1·`interrogating`·다섯 명 질문 8·증거 1·`session_start_tension = 현재 tension`·잠금 해제. 아니면 409 `ROUND_NOT_BREAK` |
| R5 | 긴장도 하한은 **라운드 시작 긴장도**. 공식은 그대로 |
| R6 | 긴장도·누설 사다리·`used_item_ids`·기록은 라운드를 넘어 이어진다 |
| R7 | 지목 가능 = `round >= 2` 또는 `phase == break`. 아니면 409 `ROUND_NOT_FINISHED`(`extra.remaining`) |
| R8 | `sessions_used` = **그 용의자를 심문한 라운드 수**. 그 라운드 첫 질문에서 +1 하고 `interrogation_log.chat_count` 를 맞춘다(한지호 선택 창 "N번 심문한 용의자") |
| R9 | `reset-tension`(용의자별): 그 용의자 초기 상태(질문 8·증거 1), 루트 `1 · interrogating`·잠금 해제, 지목 기록 삭제 |
| R10 | **심문 중 잠금:** 한 용의자에게 첫 질문이 처리되면 루트 `locked_suspect_id` 가 그 용의자가 되고, 그 용의자 질문이 0 이 되면 풀린다. 잠금 중 다른 용의자의 `/api/chat`·`/api/interrogation/start` 는 409 `SUSPECT_LOCKED`. 증거 거절 응답은 잠그지 않는다 |

**경합.** `/api/chat` 은 Gemini 호출 전과, 응답을 받은 뒤 쓰기 큐 안에서 R1·R10 을 두 번 검사한다(동시 요청은 하나만 통과, `rounds.test.js` 17·18). `/api/round/next` 도 큐 안에서 phase 를 다시 본다.

**`evidence_left`.** 라운드 시작(초기 상태·R4·초기화) 때 1, 그 용의자 질문이 0 이 되면 0. 같은 증거를 같은 용의자에게 다시 낼 수 없다는 금지(`used_item_ids`)는 라운드를 넘어 유지된다. 거절 사유 우선순위는 2-2 의 2번.

## 2. API

### 2-1. 심문 상태·라운드

| 메서드·경로 | 요청 | 응답 | 호출자 |
|---|---|---|---|
| `POST /api/interrogation/start` | `{suspect_id}` | `{success, resumed:true, message, ...상태요약}` — **아무것도 소비·충전하지 않는다**(조회 겸 잠금 검사). 잠금 중 다른 용의자면 409 `SUSPECT_LOCKED` | `ChatManager.BeginSession`(착석 때) |
| **`POST /api/suspects/interrogate`** | `{suspect_id}` | 위와 같은 핸들러의 별칭 | `SuspectManager` 심문 버튼(한지호) |
| `POST /api/interrogation/end` | `{suspect_id}` | `{success, ended:false, ...상태요약}` — **아무것도 바꾸지 않는다** | 없음 |
| `GET /api/interrogation/state/:suspect_id` | — | `{success, ...상태요약, state}` | 조회 전용 |
| **`GET /api/round`** | — | `{success, round, rounds, phase, questions_per_round, round_questions_left, can_accuse, locked_suspect_id, accusation:{done, suspect_id}, suspects:[{suspect_id, questions_left, evidence_left}], forensics:{done, item_ids, new_item_ids}}` — `isKiller` 는 없다. `forensics`(2026-10-07, UNITY-230): `done` 감정했는지, `item_ids` 감정 완료 목록, `new_item_ids` 이번 감정에서 새로 열린 것(비면 쉬는 시간 화면이 "확보하지 못했습니다") | `RoundState` |
| **`POST /api/round/next`** | — | R4. 성공 시 `GET /api/round` 와 같은 모양 | `RoundState.RequestNextRound`(쉬는 시간 화면 "2라운드 시작") |
| **`GET /api/interrogation/history/:id`** | — | `{success, suspect_id, turns:[{round, role, text, item_id}]}` — 긴장도·누설·감정 없음. 옛 기록 `round:null` | `RoundBreakPanel`(쉬는 시간 기록 화면) |

**상태 요약** (`summarizeState`):

```json
{ "suspect_id": "beautiful", "sessions_used": 1, "sessions_left": 1, "session_active": true,
  "questions_left": 8, "evidence_left": 1, "tension": 10, "bpm": 72,
  "round": 1, "phase": "interrogating", "locked_suspect_id": null }
```

### 2-2. 심문 `POST /api/chat`

요청:

```json
{ "suspect_id": "beautiful", "message": "어제 저녁 어디 있었죠?", "is_item": false, "item_id": "" }
```

응답:

```json
{ "success": true, "suspect_id": "beautiful", "response": "…", "emotion": "nervous",
  "tension": 35, "tensionDelta": 15, "bpm": 85, "evidenceValid": false, "deceptive": true,
  "caseResolved": false, "isRetried": false,
  "questions_left": 7, "evidence_left": 1, "session_active": true,
  "leaked": false, "pressure": 12, "evidenceDelta": 0, "evidenceRejected": false,
  "round": 1, "phase": "interrogating", "round_questions_left": 39, "round_ended": false }
```

처리 순서:

1. 라운드·잠금 확인(R1·R10). 409 `NO_QUESTIONS_LEFT` / `SUSPECT_LOCKED`
2. **증거 거절 검사** — **획득하지 않은 증거**(루트 상태 `acquired_item_ids` 에 없음, 2026-09-18 UNITY-42)이거나 `evidence_left <= 0` 이거나 이미 낸 증거(`used_item_ids`)면 Gemini 를 부르지 않고 `evidenceRejected: true` 로 200 응답. **질문을 소비하지 않고 긴장도도 바뀌지 않는다.** `rejectReason` 우선순위는 `NOT_ACQUIRED` → `ITEM_ALREADY_USED` → `NO_EVIDENCE_LEFT`. `NOT_ACQUIRED` 의 `response` 는 용의자 대사가 아니라 고정 안내 "그 증거는 아직 확보하지 못했습니다."(클라이언트는 자기 문구로 안내창에 띄운다)
3. 압박 점수 계산 + 증거 등급(`EVIDENCE_TIERS`)으로 증거 델타
4. 시스템·사용자 프롬프트 조립 후 Gemini 호출. **429·500·503 이면 재시도**(최대 3회, 1.5초부터 늘려 기다림, 로그 `[gemini] <상태> 응답. …ms 후 재시도`, 응답 `isRetried: true`) — 500 은 2026-10-20(UNITY-274, 배포 `8ee2396`)에 더했다. 시스템 프롬프트 맨 앞에 공통 사건 블록(피해자 박혜리, `207_suspect_prompt_rules.md` 2장 ⓪)이 붙는다
5. 긴장도 갱신, 누설 주사위, `questions_left -= 1`, 증거를 냈으면 `evidence_left -= 1` + `used_item_ids` 에 추가
6. 쓰기 큐 안에서 R1·R10 재검사 → 잠금 걸기(첫 질문)·`questions_left == 0` 이면 `session_active = false`·잠금 해제 → 라운드 종료 판정(R3), `break` 전환이면 감정. 이 라운드 첫 질문이면 `sessions_used +1`·`chat_count` 동기화(R8)
   - R2·R10·R3·감정은 `exhaustSuspect`·`endRoundIfExhausted`·`afterRoundTransition` 공용 함수로 묶였다(2026-10-13 UNITY-248 — 발표 모드 2-6 과 공유, 동작 불변)

**1라운드 마지막 질문일 수 있는 턴**(1라운드이고 다섯 명 남은 질문 합 ≤ 1)에는 4번의 Gemini 호출과 **동시에** 감정 대상 목록(`SELECT item_id FROM items WHERE is_appraisable = 1`)을 읽어 둔다 — 쓰기 큐 안에서는 DB 를 기다릴 수 없어서다. 평소 질문에는 DB 조회가 늘지 않는다. **이 조회가 실패하면 Gemini 실패와 같이 500 이고 상태는 그대로**(질문 소비·전환·감정 모두 없음)이며, 같은 질문을 다시 보내면 정상 전환한다. 미리 읽지 못한 턴이 동시 요청 때문에 라운드를 끝냈으면 전환 쓰기 바로 뒤에 감정만 한 번 더 쓴다(멱등, 실패는 경고 로그). 로그 `[forensics] 감정 N건 (id, …)`

### 2-3. 지목 `POST /api/accuse`

`{suspect_id}` → `{success, suspect_id, isKiller, ending}` (`ending` 은 `"true_ending"` 또는 `"false_ending"`).

- **1라운드가 끝난 뒤 언제든**(쉬는 시간·2라운드 도중·2라운드 뒤, R7). 그 전이면 409 `ROUND_NOT_FINISHED` 와 질문이 남은 용의자 목록. 클라이언트는 쉬는 시간 화면의 최소 지목(`RoundBreakPanel`)이 부른다(2026-09-18, 한지호 UNITY-71 이 오면 교체)
- 이미 지목했으면 409 `ALREADY_ACCUSED`
- **지목은 상태 파일에 영구 기록된다.** 서버를 재시작해도 남는다. 두 번째 플레이 전에는 초기화가 필요한데(`POST /api/reset-tension`), **로그인·GUEST 로 새 게임을 시작하면 자동으로 비워진다**(`ServerGameReset`, 2026-10-16 UNITY-263 — 에디터에서 `Main_Scene` 을 바로 Play 하면 안 비워진다). 게임 안에서는 다시 하기(`GameRestart`, 계획 항목 N)가 비운다

### 2-4. 나머지

| 메서드·경로 | 요청 | 응답 | 호출자 |
|---|---|---|---|
| `POST /api/reset-tension` | `{suspect_id}` **필수** | 그 용의자 상태 초기화 **+ 지목 기록 삭제 + 감정 상태 비움**(2026-10-07). 빈 값은 400 `SUSPECT_ID_REQUIRED` | `ChatManager.ResetTension` (디버그), `GameRestart` (다시 하기 — 다섯 명), `ServerGameReset` (새 게임 시작 — 로그인·GUEST, 다섯 명, 2026-10-16 UNITY-263) |
| `GET /api/suspects` | — | `{success, total_suspects, suspects:[...]}` (`ORDER BY suspect_id`) | `SuspectManager` |
| `GET /api/suspects/interrogate-count` | — | `{interrogations:[{suspect_id, chat_count}]}` | `SuspectManager` |
| `GET /api/interrogation-log/:suspectId` | — | 인메모리 통계 로그 (대사 원문 없음) | 없음 |
| `GET /api/inventory` | — | `{success, total_items, acquired_count, inventory:[...]}` — **`item_id` 오름차순 고정**(`ORDER BY item_id`, 2026-10-20 UNITY-270 F1, 배포 `0a47945` — 클라이언트 슬롯 i = 응답 i 전제). 항목마다 `item_id, room_id, item_name, desc_after, is_takeable, is_used_in_int` + **`is_acquired`(0/1, 2026-09-18)** + **`is_forensics_done`(0/1, 2026-10-07)**. `desc_after` 는 DB `desc_round1` 의 별칭이고, **감정 완료 행만 `desc_round2` 로 바꿔 준다**(2라운드 값이 NULL·빈 문자열이면 원래 값). `item_name` 은 바꾸지 않는다. 2라운드 열 자체(`desc_round2`)는 응답에 싣지 않는다 — 감정 전 아이템의 답이 새면 안 된다. 행 수·순서는 감정과 무관하게 그대로(`ORDER BY` 없음) | `ItemInventoryManager`, `RoomInventoryManager`, `EvidenceState` |
| `POST /api/inventory/use` | `{item_id}` | `is_used_in_int = TRUE` | 없음(호출처 없음). **되돌리는 엔드포인트가 없다** — `POST /api/inventory/reset` 은 획득 목록(과 2026-10-07 부터 감정 상태)만 비운다(2026-09-23 확인) |
| **`POST /api/inventory/acquire`** | `{item_id}` | `{success, item_id(DB 표기), already, acquired_item_ids}`. 빈 값 400 `ITEM_ID_REQUIRED`, DB 에 없음 404 `ITEM_NOT_FOUND`, `is_takeable=0` 409 `NOT_TAKEABLE`, 이미 있으면 200 `already:true`(멱등). 대소문자 무시 | `EvidenceState.Acquire` (현장 획득) |
| **`POST /api/inventory/reset`** | — | `{success, acquired_item_ids: []}` — 획득 목록과 **감정 상태**(2026-10-07)를 비운다. 용의자 상태·지목 기록은 그대로(DB `is_used_in_int` 도 그대로, ⚠ "다시 하기" 때 별도) | `GameRestart` (다시 하기), `ServerGameReset` (새 게임 시작 — 로그인·GUEST, 2026-10-16 UNITY-263). `EvidenceState.ResetAll` 은 부르는 곳이 없다 |
| `GET /api/test-db` | — | `{db_time}` | 없음 |
| `POST /api/auth/register` · `/login` · `/find-id` · `/reset-password` | — | `routes/auth.js` (bcrypt + JWT). **`/login` 성공 응답은 `{success, token, save_id, user:{user_id, username, nickname, real_name, phone_number}}`** — `save_id` 는 2026-10-16(PR #485)에 더해졌다. 로그인 절차와 토큰 내용은 2-7 | `AuthManager` (Jiho) |
| `GET /` | — | 상태 문자열 | |

### 2-5. 에러

전역 핸들러가 `{success:false, code, message, ...extra}` 를 **실제 상태 코드**로 내려준다.

| 코드 | 상태 | 언제 |
|---|---|---|
| `SUSPECT_ID_REQUIRED` / `UNKNOWN_SUSPECT` | 400 | 용의자 ID 누락·미등록 |
| `EMPTY_REQUEST` | 400 | `message` 와 `item_id` 가 모두 비었을 때 |
| `NO_QUESTIONS_LEFT` | 409 | 심문 단계가 아니거나 그 용의자의 이번 라운드 질문 소진 |
| `SUSPECT_LOCKED` | 409 | 다른 용의자를 심문 중(R10). `extra.locked_suspect_id`·`questions_left` |
| `ROUND_NOT_BREAK` | 409 | 쉬는 시간이 아닌데 `/api/round/next` |
| `ROUND_NOT_FINISHED` | 409 | 1라운드 전 지목 |
| `ALREADY_ACCUSED` | 409 | 지목 중복 |
| `ROUND_NOT_INTERROGATING` | 409 | 심문 단계(`interrogating`)가 아닐 때 발표 모드 라우트(2-6). `extra` 에 `round`·`phase` |
| `INVALID_TENSION` | 400 | `POST /api/demo/tension` 의 `tension` 이 숫자가 아님(숫자 문자열·불린·없음 포함) — 명세에 없던 것(S2 248 판단 9) |

> **클라이언트 주의.** `UnityWebRequest` 는 4xx 를 `ProtocolError` 로 분류한다. `request.result` 만 보고 "통신 실패" 로 처리하면 서버가 알려 준 이유가 버려진다. `downloadHandler.text` 에 본문이 들어 있으므로 `code` 로 분기해야 한다 (`Specs/Interrogation_Client_v2.md` 4-5).

### 2-6. 발표 모드 `/api/demo/*` (`DEMO_MODE=1` 일 때만, UNITY-248)

시연 영상 녹화용(`Specs/Demo_Skip.md` 3장, `Planning/시연영상_대본.md`). 호출자는 클라이언트 `DemoSkip`(F8·F9·F10·F11, `202_interrogation.md` 1장).

- **환경변수 `DEMO_MODE` 가 앞뒤 공백을 빼고 정확히 `1` 일 때만 라우트를 등록**한다(`"0"`·`"true"`·없음은 꺼짐). 기동 로그 `[demo] 발표 모드 켜짐`. 꺼져 있으면 라우트가 없어 Express 기본 **404**(HTML "Cannot POST"). 켜고 끄는 법은 6장
- 다른 게임 API 와 같이 인증 없음
- 세 라우트 모두 `phase == interrogating` 이 아니면 409 `ROUND_NOT_INTERROGATING`(쓰기 큐 밖·안에서 두 번 본다 — `/api/chat` 과 같은 경합 처리). 없는 `suspect_id` 는 400 `UNKNOWN_SUSPECT`(기존 형식)
- **대화 기록·비밀 누설 기록·`sessions_used`·`chat_count` 는 건드리지 않는다.** 라운드 종료·감정·잠금 해제는 `/api/chat` 과 같은 공용 함수(2-2 의 6번)를 쓴다

| 메서드·경로 | 요청 | 동작 | 응답 |
|---|---|---|---|
| `POST /api/demo/finish-suspect` | `{suspect_id}` | 그 용의자 `questions_left = 0`·`session_active = false`·(그 용의자가 잠겨 있으면) 잠금 해제. 이미 0 이어도 200(멱등). 그걸로 다섯 명 모두 0 이면 R3 전환(1R → `break`+감정, 2R → `final`) — 1라운드 마지막이 될 수 있으면 감정 대상 목록을 쓰기 큐 밖에서 미리 읽는다(실패하면 500·상태 불변) | `GET /api/round` 모양 + `round_ended` |
| `POST /api/demo/end-round` | — | 다섯 명 모두 위와 같이 0·잠금 해제 → R3 전환. 1R → `break`+감정(**획득한** 감정 대상만), 2R → `final`·감정 없음 | `GET /api/round` 모양 + `round_ended: true` |
| `POST /api/demo/tension` | `{suspect_id, tension}` | `tension` 은 JSON 숫자만(아니면 400 `INVALID_TENSION`). 반올림 뒤 0~100 으로 잘라 대입. `session_start_tension`(바닥)·질문 수는 그대로. 다음 `/api/chat` 의 누설 주사위는 새 긴장도로 굴러간다 | `{success, suspect_id, tension, bpm}`(`bpm` = `tensionToBpm`) |

테스트 `test/demo.test.js` 13건(전체 123). 상세는 `Reviews/2026-10-13_S2_DemoTools.md` 1장.

### 2-7. 유저 세션 `save_id` (한지호 PR #485, 2026-10-16 머지 `c0f969a` — EC2 배포 `724b0c5`(2026-10-16))

**로그인 절차** (`POST /api/auth/login`, `routes/auth.js`). 아이디·비밀번호가 맞으면:

1. `SELECT save_id FROM savelogs WHERE user_id = ? ORDER BY updated_at DESC LIMIT 1` — 그 유저의 가장 최근 세이브
2. 없으면 `INSERT INTO savelogs (user_id, current_room_id, inventory_items) VALUES (?, 1, '[]')` 로 만들고 그 `insertId` 를 쓴다(`current_room_id` 는 varchar 라 `'1'` 로 들어간다)
3. JWT 발급 — 내용 **`{ userId, username, saveId }`**, `JWT_SECRET` 으로 서명, **24시간**(`expiresIn: '24h'`). `saveId` 가 PR #485 에서 더해졌다
4. `users.last_login_at = NOW()`
5. 응답 `{success, token, save_id, user}`(2-4)

- **`savelogs` 조회·생성이 실패하면(테이블이 없는 DB 등) 로그인이 500 이다**(전역 에러 핸들러 `INTERNAL_ERROR`). 운영 RDS 에는 테이블이 있다(2026-10-16 사용자가 정의를 받아 옴, 4장). 게스트 시작(`GuestLogin`)은 로그인 API 를 부르지 않으므로 무관하다(초기화 두 API 만 부른다 — `reset-tension` 다섯 번 + `inventory/reset`, 2026-10-16 UNITY-263)
- 테스트 `test/auth.test.js` 는 로그 마스킹만 본다(빈 `users` → 401, 값 누락 → 400). **로그인 성공 경로(`savelogs` 조회·생성)를 도는 테스트는 없다** — 배포 뒤 실측으로 확인한다(7장 J)

**새 엔드포인트 둘** (`routes/interrogation.js`). `index.js` 가 다른 게임 라우트보다 먼저 `app.use('/api/interrogation', …)` 로 붙인다.

| 메서드·경로 | 요청 | 응답 |
|---|---|---|
| `GET /api/interrogation/:suspectId` | 헤더 `Authorization: Bearer <토큰>` | `SELECT * FROM interrogation_state WHERE save_id = ? AND suspect_id = ?` → `{success:true, data:<행>}`. 행이 없으면 404 `{success:false, message}` |
| `POST /api/interrogation/:suspectId/update` | 같은 헤더 + `{tension, questions_left, used_item_ids, leaked_secrets, history}` | `interrogation_state` 에 `INSERT … ON DUPLICATE KEY UPDATE`(`save_id`·`suspect_id` + 다섯 값 — 배열 셋은 JSON 문자열, 갱신 때 `updated_at = NOW()`) → `{success:true, message:'저장 완료'}` |

- **인증** (`middleware/authMiddleware.js`): 토큰이 없으면 **401** `{success:false, message:'인증 토큰이 필요합니다.'}`, 서명이 틀리거나 만료면 **403** `{success:false, message:'유효하지 않은 토큰입니다.'}` — 2-5 의 `code` 가 없는 모양이다. `save_id` 는 토큰의 `saveId` 에서만 온다(요청 본문으로 바꿀 수 없다)
- **경로가 겹치지 않는다**: 이 라우터는 한 단계 경로 `GET /api/interrogation/<id>` 와 `POST /api/interrogation/<id>/update` 만 받는다. 기존 `POST /api/interrogation/start`·`/end` 와 `GET /api/interrogation/state/:id`·`/history/:id`(두 단계)는 그대로 게임 핸들러(2-1)로 간다
- 업서트가 뜻대로 되려면 `interrogation_state` 의 PK(또는 유니크 키)가 `(save_id, suspect_id)` 여야 한다 — PR 본문이 마이그레이션이 필요하다고 적었다. **운영 RDS 에 적용됐는지는 확인하지 않았다**(4장)

**지금 게임과의 관계.** **클라이언트는 이 두 엔드포인트를 부르지 않고 토큰도 보내지 않는다**(`Assets` 스크립트에 `Authorization` 헤더가 없다, 2026-10-16 확인). 게임 엔진(`/api/chat`·`/api/round`·`/api/interrogation/start`·`/api/accuse`·`/api/inventory/*` 등)은 여전히 **인증 없이 전역 JSON 상태 파일 하나**(3장)를 쓴다 — 유저별 세션 분리는 아직 게임에 적용되지 않았다. 두 엔드포인트가 쓰는 DB `interrogation_state` 는 상태 파일과 별개이고 서로 맞추지 않는다.

### 2-8. #561 새 엔드포인트 (2026-10-20, 한지호 PR #561 + 배포 전 수정 UNITY-273, 배포 `0a47945`)

모두 토큰 인증(`Authorization: Bearer`). 게스트 토큰(`isGuest`)이면 DB 를 건드리지 않고 빈 값·임시 응답을 준다. **클라이언트는 아직 이 엔드포인트들을 부르지 않는다**(`Assets` 스크립트 검색, 2026-10-20) — 게임 진행은 여전히 JSON 상태 파일(3장)이다.

| 메서드·경로 | 하는 일 |
|---|---|
| `POST /api/auth/guest-login` | 게스트 토큰 발급(`userId: guest_<8자>`, `saveId: null`, `isGuest: true`, 24시간). 인증 없이 부른다. DB 안 씀 |
| `GET /api/savelogs/inventory` | 그 `save_id` 의 `savelogs.inventory_items`(JSON) |
| `GET /api/savelogs/session-check` | 그 `save_id` 의 `save_id`·`user_id`·`current_room_id`·`updated_at` |
| `POST /api/savelogs/inventory` | `{inventory_items:[...]}` 로 `savelogs.inventory_items` 갱신 |
| `POST /api/interrogation/:suspectId/dialogue` | `interrogation_state (save_id, suspect_id)` 의 `history` 에 대화 추가·갱신(INSERT … ON DUPLICATE KEY) |
| `GET /api/interrogation/:suspectId/dialogue` | 그 대화 `history`(없으면 `[]`) |

- 테스트: `test/guest_mode.test.js`·`savelogs.test.js`·`session_isolation.test.js`(save_id 끼리 섞이지 않음). 배포 뒤 실측은 7장 L

## 3. 서버 상태 (파일 영속)

`lib/state.js` 의 `createStateStore({ filePath })`. 기본 경로는 `Server/data/interrogation_state.json` 이고 환경변수 `INTERROGATION_STATE_FILE` 로 바꿀 수 있다. pm2 의 cwd 와 무관하도록 `index.js` 기준 절대 경로로 잡는다.

용의자별로 보관하는 값 (`STATE_VERSION = 4`, 2026-10-07 — v3 은 2026-09-18):

`suspect_id`, `tension`, `sessions_used`, `session_active`, `questions_left`, `session_start_tension`, `evidence_left`, `used_item_ids`, `leaked_secrets`, `history`

루트에는 **`acquired_item_ids: string[]`**(현장에서 획득한 증거, 2026-09-18 UNITY-42)이 있다. 용의자별 초기화(`reset-tension`)는 이 목록을 건드리지 않고, `POST /api/inventory/reset` 만 비운다. 옛 상태 파일(필드 없음)은 로드 때 빈 배열로 보정된다.

루트에는 `accusation: { done, suspect_id, isKiller, at }` 과 **`round`·`phase`·`locked_suspect_id`**(UNITY-221)가 들어간다. 기록 한 줄(`history`)에는 `round` 가 붙는다. 옛 파일(round 없음)은 `1 · interrogating · null` 로 채우고 용의자 필드는 그대로 두므로, **배포 뒤 5명 초기화가 필요하다**(2026-09-18 배포 때 했다).

**국과수 감정 (v4, 2026-10-07, UNITY-230, `Specs/Forensics_Round2.md`).** 루트에 세 칸이 더 있다.

| 칸 | 뜻 |
|---|---|
| `forensics_done` | 감정을 했는지 (`/api/round` 의 `forensics.done`) |
| `forensics_item_ids` | 감정 완료 `item_id` 목록. `/api/inventory` 가 이 목록의 행만 2라운드 설명으로 바꾼다 |
| `forensics_new_item_ids` | 이번 감정에서 새로 열린 것 (`forensics.new_item_ids`). 쉬는 시간 내내·재시작 뒤에도 같은 값을 돌려주려고 저장한다 |

- 감정 대상 = DB `is_appraisable = 1` ∩ `acquired_item_ids`(대소문자 무시). 이미 감정한 것은 건너뛴다(멱등)
- 감정서 2종(`autopsy_report`·`phone_forensics`)은 감정 대상이 아니다 — 현장에서 줍는 일반 아이템이다(자동 지급 없음)
- `POST /api/round/next` 는 감정 칸을 건드리지 않는다(2라운드에도 남는다). 초기화 두 경로(`reset-tension`·`inventory/reset`)는 세 칸을 비운다
- v3 이하 파일은 로드 때 세 칸을 빈 값으로 채우고, 첫 쓰기 때 `"version": 4` 로 저장된다(2026-10-07 배포 때 확인)

- **재시작해도 유지된다.** v1 처럼 인메모리가 아니다
- 모든 클라이언트가 같은 파일을 공유한다. 여러 명이 동시에 테스트하면 서로 영향을 준다 — **유저 세션(PR #485, 2-7) 뒤에도 같다**(게임 엔진은 `save_id` 를 보지 않는다)
- **새 게임을 시작할 때마다(로그인·GUEST) 서버 게임 상태 전체가 비워진다**(2026-10-16 UNITY-263, `ServerGameReset` — 다섯 명 `reset-tension` + `inventory/reset`). 같은 서버에서 동시에 하던 다른 사람의 게임도 지워진다

**초기화 (다시 하기의 근거).** `POST /api/reset-tension` 은 `suspect_id` 가 **필수**다. 전체를 한 번에 지우는 API 는 없으므로 **용의자 5명(`beautiful`, `director`, `reporter`, `screening`, `swan`)을 각각 호출**한다.

`reset(id)` 는 그 용의자 상태를 초기화하면서 **루트의 지목 기록(`accusation`)과 감정 상태도 함께 지우고 라운드를 `1 · interrogating`·잠금 해제로 돌린다.** 그래서 5회 호출이면 두 번째 플레이가 가능해진다. 계획 항목 N(다시 하기, UNITY-207)은 서버 변경 없이 클라이언트가 5회 호출하는 것으로 끝난다. 새 게임 시작(로그인·GUEST)의 `ServerGameReset` 도 같은 두 API 를 같은 순서로 부른다(2026-10-16 UNITY-263).

## 4. DB (MySQL)

| 테이블 | 컬럼 (사용되는 것만) |
|---|---|
| `suspects` | `suspect_id` PK, `name`, `profile`, `relations`, `arrest_status` INT |
| `interrogation_log` | `suspect_id`, `chat_count` INT (= `sessions_used`) |
| `items` | `item_id` PK, `room_id`, `item_name`, **`desc_round1`**(1라운드 설명 — 서버가 `AS desc_after` 로 읽는다), **`desc_round2`**(2라운드 설명 — `AS desc_r2` 로 읽어 감정 완료 행에만 쓴다), **`is_appraisable`** BOOL(감정 대상), `is_takeable` BOOL, `is_used_in_int` BOOL. `item_name_round2` 열도 있으나 서버는 읽지 않는다(이름은 라운드가 바뀌어도 그대로). 2026-10-07 한지호가 `desc_after`→`desc_round1` 로 바꾸고 2라운드 열을 `desc_round2` 로 만들어, 서버가 별칭으로 맞췄다(UNITY-240) — 그 사이 운영 `/api/inventory` 가 500 이었다 |
| `users` | `user_id` PK, `username`, `password_hash`(bcrypt), `nickname`, `real_name`, `phone_number` (`routes/auth.js` 의 INSERT 기준). RDS 에 있고 실제 로그인이 된다(2026-09-18 확인). DDL 은 아직 저장소에 없다(UNITY-6) |
| **`savelogs`** | **2026-10-16 (PR #485, 로그인이 쓴다 — 2-7).** 운영 RDS 정의(사용자가 2026-10-16 받아 옴): `save_id` int NOT NULL AUTO_INCREMENT **PK**, `user_id` varchar(64) NULL(FK → `users.user_id`, 인덱스), `current_room_id` varchar(64) NULL, `updated_at` timestamp NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP, `inventory_items` json NULL — InnoDB utf8mb4. 로그인 때마다 그 유저의 최근 행(`updated_at` 내림차순)을 읽고, 없으면 `(user_id, 1, '[]')` 로 만든다. **이 테이블이 없는 DB 에서는 로그인이 500**. 성능 최적화를 위해 복합 인덱스 권장: `ALTER TABLE savelogs ADD INDEX idx_user_updated (user_id, updated_at DESC);` |
| `interrogation_state` | **2026-10-16 (PR #485).** 새 엔드포인트 둘(2-7)만 읽고 쓴다 — 게임 엔진의 상태는 이 테이블이 아니라 JSON 파일(3장). 쓰는 열: `save_id`, `suspect_id`, `tension`, `questions_left`, `used_item_ids`·`leaked_secrets`·`history`(JSON 문자열), `updated_at`. PR 본문: PK 를 `(save_id, suspect_id)` 복합키로 바꾸는 마이그레이션이 필요하다 — **운영 적용 미확인**(지금 게임과 무관) |

운영 DB 이름은 **`unity_crime_db`** 다(6장). 2026-10-07 실측: `is_appraisable = 1` 7행(`credit_card`·`energy_drink`·`fire_extinguisher`·`glass_chop`·`hong_notebook`·`insulin`·`park_sp`), 감정서 2행(`autopsy_report`·`phone_forensics`) 있음.

⚠ 확인 필요: DDL 을 `Server/schema.sql` 로 저장소에 넣을 것 (UNITY-6, 한지호에게 받는다). ~~`items.item_id` 의 `fire extinguisher` 공백~~ 은 해소됐다(2026-09-17 확인, DB·클라이언트 모두 `fire_extinguisher`).

## 5. 증거 연관도

`data/suspects.js` 의 `EVIDENCE_TIERS` 가 용의자 × 증거를 `decisive` / `related` / `irrelevant` 로 매긴다. 표에 없는 조합은 `irrelevant`. 판정은 `item_id` **정확 일치**(소문자·공백 정리).

계수는 `lib/tension.js` 의 `EVIDENCE_TIER_COEF` (`decisive` 1.0, `related` 0.5, `irrelevant` −0.5), 기본값 `EVIDENCE_BASE = 15`.

**2026-10-20 (#561 UNITY-273, 배포 `0a47945`)부터 판정은 DB 표 `evidence_relevance` 를 먼저 본다** — `getEvidenceTier(pool, suspectId, itemId)` 가 `SELECT tier FROM evidence_relevance WHERE suspect_id = ? AND LOWER(item_id) = ?`(표: `suspect_id`·`item_id` PK, `tier` enum `decisive`/`related`/`irrelevant`, `note`), 행이 없으면 `irrelevant`. **`pool` 이 없거나 DB 조회가 실패하면 이 상수 표로 대체**한다(RDS 가 잠깐 끊겨도 판정 유지). 운영 표 26행 = 상수 26행(2026-10-20 S3 대조). **표를 바꿀 때 상수도 같이 고친다** — 두 곳이라 갈라지면 DB 장애 때만 결과가 달라진다. ~~이 표는 서버 상수다~~(2026-10-20 까지)

## 6. 실행·배포

```bash
cd Server
npm ci           # 배포 서버에서 반드시. 빠뜨리면 모듈 없음으로 기동 실패한다
npm test         # node --test test/*.test.js
npm start        # node server.js, PORT 기본 3000
```

- EC2 는 pm2 fork 모드로 `crime-server` 앱을 돌린다. 배포 후 `pm2 restart crime-server`
- **배포 전에 `df -h /` 를 먼저 본다.** 볼륨이 6.8G 로 작다
- **서버의 저장소 사본은 blobless + sparse-checkout(cone) 클론으로 `Server/` 만 꺼내 놓는다**(sparse 2026-09-17, blobless 재클론 2026-10-16 — `.git` 2.0G → 2.4M, `Reviews/2026-10-16_Integration_EC2Deploy.md`). 파일 내용(blob)은 `Server/` 것만 받으므로 main 에 큰 에셋이 들어와도 `.git` 이 크게 늘지 않는다. Unity 에셋(`Assets/` 1.9G)은 서버에 필요 없다. `git pull --ff-only origin main` 은 그대로 쓰며 `Server/` 만 갱신된다 — **2026-09-18 실측**: `855bd80 → 459c5d3` 에서 `Server/` 4개 파일만 바뀌고 `.env`·`Server/data/interrogation_state.json`·루트 파일 목록은 전후 동일, `Assets/`·`Docs/` 는 작업 트리에 내려오지 않았다(`Reviews/2026-09-18_Integration_SuspectPersonaCover.md`). 배포 절차: **저장소 밖 백업(`~/backup-<날짜>-<주제>/` 에 `.env` + `data/`) → 활성 심문 세션 확인 → `git pull --ff-only` → `npm ci`·`npm test` → 사용자 승인 → `pm2 restart crime-server` → `/api/suspects`·`/api/inventory` 확인**. 로그에 비밀 값이 찍힌 적이 있으면(K 사례) 재시작 뒤 사용자 승인으로 `pm2 flush crime-server` — 사본을 남기지 않는다
  - 새 서버: `git clone --filter=blob:none --sparse <url>` 뒤 `git sparse-checkout set --cone Server`(**한 줄**). 2026-10-16 배포는 이 방법으로 새 폴더(`~/CrimeScene-new`)에 받아 `.env`·`Server/data` 를 옮기고 `npm ci` 뒤 서버를 잠깐 멈춰 폴더를 바꿔 끼웠다(pm2 경로는 그대로)
  - 기존 클론을 바꿀 때: **먼저 `.env` 와 `Server/data` 를 저장소 밖(`~/backup-<날짜>/`)에 복사**하고 `git sparse-checkout set --cone Server` **한 줄**로 한다. `git sparse-checkout init --cone` 을 따로 먼저 실행하면 `Server/` 가 잠깐 콘 밖으로 나가고, cone 모드가 그 안의 ignore 파일(`.env`·상태 파일·`node_modules`)을 디렉터리째 지운다(2026-09-17 실제 사고, `Reviews/2026-09-17_Integration_EC2SparseCheckout.md`)
  - 되돌리기: `git sparse-checkout disable` (약 1.9G 가 다시 필요하다. 같은 백업을 먼저 한다)
- **`.env`·`Server/data/interrogation_state.json` 은 서버에만 있는 파일이다.** git 이 작업 트리를 바꾸는 작업(sparse-checkout, 재클론, `clean`) 전에는 저장소 밖에 먼저 복사한다. `.env` 의 사본은 서버 밖(저장소 소유자의 안전한 곳)에도 한 부 둔다
- `.env` 변수 7개: `PORT`·`DB_HOST`·`DB_USER`·`DB_PASSWORD`·`DB_NAME`·`GEMINI_API_KEY`·`JWT_SECRET`. `PORT`(기본 3000)와 `INTERROGATION_STATE_FILE`(기본 `Server/data/interrogation_state.json`)은 없어도 되고, `JWT_SECRET` 이 없으면 저장소에 공개된 기본값 `your_jwt_secret_key` 로 토큰을 서명**·검증**한다(`routes/auth.js`·`middleware/authMiddleware.js` 두 곳의 폴백이 코드에 남아 있다). **PR #485 부터 토큰을 검증하는 API 가 있으므로 `JWT_SECRET` 은 필수다** — 없으면 누구나 기본값으로 아무 `saveId` 의 토큰을 만들 수 있다(7장 J)
- **DB 는 AWS RDS `unity-crime-db`**(MySQL 8.4, 서울 리전, 저장소 소유자의 AWS 계정). `DB_HOST` 는 RDS 엔드포인트 `unity-crime-db.c16skaawqq5b.ap-northeast-2.rds.amazonaws.com` — **서버에 로컬 MySQL 은 없다**(`localhost` 를 넣으면 안 된다). `DB_USER` 는 `root`. **`DB_NAME` 은 `unity_crime_db`**(밑줄, 소문자. RDS 는 대소문자를 구분한다). 헷갈리기 쉬운 이름 둘: `Crime_Scene_DB` 는 RDS 를 만들 때 생긴 DB 로 접속은 되지만 테이블이 없고, `crime_scene` 은 로컬 개발 가이드(Jira UNITY-59)의 이름으로 RDS 에 없다
- 값이 틀렸을 때의 증상: `Unknown database` → `DB_NAME`, `Table '…' doesn't exist` → 다른 DB 를 가리킴, `Access denied` → 계정·비밀번호, `ENOTFOUND`·`ETIMEDOUT` → `DB_HOST`·보안 그룹. `GET /api/test-db` 는 접속만 확인하므로 200 이어도 `DB_NAME` 이 틀릴 수 있다 — `GET /api/suspects` 까지 본다
- 서버 안 백업: `~/backup-2026-09-18/data/`(`Server/data` 사본), `~/backup-2026-10-16-session/`(`.env` + `data/`). `.env` 의 사본은 서버 밖, 저장소 소유자의 안전한 곳에 둔다
- 로컬 서버로 Unity 를 붙일 때는 각 스크립트의 주소를 `http://localhost:3000` 으로 바꾸되 커밋하지 않는다 (`201_common.md` 4.3)
- **발표 모드(`/api/demo/*`, 2-6) 켜고 끄기** — 녹화 때만 켠다(2026-10-14)
  - 로컬: `DEMO_MODE=1 npm start`
  - EC2 켜기: `.env` 에 `DEMO_MODE=1` 한 줄 → `pm2 restart crime-server` → 기동 로그에 `[demo] 발표 모드 켜짐` 확인
  - **켰을 때는 기동 로그로만 확인한다 — `/api/demo/*` 를 확인용으로 부르지 않는다.** 켜진 상태의 `POST /api/demo/end-round` 는 확인 목적이어도 **운영 서버의 라운드를 실제로 끝낸다**(2026-10-16 흐름 플레이 F1 — 다섯 명 `reset-tension` 으로 복구). `end-round` 404 확인은 **끌 때만** 한다
  - EC2 끄기(녹화가 끝나면): 그 줄을 지우고 `pm2 restart crime-server` → 로그에 `[demo]` 가 없고 `POST /api/demo/end-round` 가 404 인지 확인
  - **셸 환경변수(`--update-env`)로 켜지 않는다** — pm2 가 그 값을 기억해 `.env` 를 지워도 안 꺼질 수 있다
  - `.env` 만 바꾸므로 pull·`npm ci` 는 필요 없다(7장 I)
  - **이 PC 에서는 로컬 서버가 RDS 에 붙지 않는다**(`/api/suspects` 500, `ETIMEDOUT`, 2026-10-14) — **녹화는 EC2 발표 모드로** 한다(`Reviews/2026-10-13_Integration_DemoEnding.md` 5-3)

## 7. 알려진 문제

| # | 내용 |
|---|---|
| ~~A~~ | ~~`users` 테이블 없음 → 회원가입·로그인 실패~~ — **해소** (2026-09-18 확인: 실제 계정 로그인 성공). DDL 저장소 반영만 남음(UNITY-6) |
| ~~B~~ | ~~클라이언트가 409 를 통신 에러로 표시~~ — **해결 (2026-09-16, PR #118).** 안내 영역에 사유를 띄우고 입력을 잠근다(문구는 2026-09-18 라운드제로 바뀜 — `202_interrogation.md`) |
| C | ~~클라이언트가 `/api/accuse` 를 부르지 않는다~~ — 최소 지목이 쉬는 시간 화면에 들어갔다(2026-09-18, UNITY-221). ~~엔딩 구역이 씬에 없어 `RequestEnding` 은 경고만 남긴다(엔딩 영상 채연주)~~ — **해소: 엔딩 구역·영상 연결**(2026-10-14, UNITY-249, 코드 PR #408 + 씬 PR #437 — 지목 결과로 `EndingPlayer` 가 성공/실패 영상 재생). 한지호 지목 UI(UNITY-71)는 이것을 대체한다 |
| ~~D~~ | ~~`items.item_id` 의 `fire extinguisher` 공백~~ — **해소** (2026-09-17 확인: DB 값이 `fire_extinguisher`) |
| E | ~~`EVIDENCE_TIERS` 가 서버 상수~~ **2026-10-20 DB 표 `evidence_relevance` 로 이관(#561) — 상수는 DB 장애 때 대체로 남는다. 표를 바꿀 때 상수도 같이 고친다(5장)** |
| F | HTTP 평문. 로그인 토큰이 평문으로 오간다 (발표 후 과제) |
| G | ~~질문·증거 횟수 경합~~ — 쓰기 큐 안 재검사로 막혔다(2026-09-18, UNITY-221). **긴장도만** 같은 용의자 동시 요청 시 한 번분 반영되는 경합이 남는다(`Reviews/2026-09-18_S3_InterrogationRounds.md` F9, 클라이언트 직렬화로 실제로는 안 남). 옛 기술: 같은 세션에 증거 요청이 **동시에** 오면 둘 다 수락될 수 있다(횟수 검사와 갱신 사이에 LLM 대기가 낀다. 질문 횟수·긴장도에도 같은 경합). 클라이언트는 `ChatManager` 의 `isProcessing` 가드로 응답 대기 중 재전송을 막고 있어 우리 클라이언트 경로로는 나지 않는다. 서버 직렬화는 발표 범위 밖 (`Reviews/2026-09-17_S3_EvidencePerSession.md` F1) |
| H | 증거 거절 응답의 대사(`rejectReply`)가 사유와 무관하게 "이미 본 증거" 투다. `NO_EVIDENCE_LEFT` 에서는 어색하다. 클라이언트는 거절 시 말풍선 없이 안내 문구만 띄우므로 화면에는 드러나지 않는다 |
| I | **해소 (2026-10-16, 배포 `724b0c5`)**: blobless 재클론 + 옛 폴더 삭제로 83% → **53%, 여유 3.2G**, `.git` 2.0G → 2.4M(`Reviews/2026-10-16_Integration_EC2Deploy.md`). 앞으로 배포는 이 클론에서 `git pull --ff-only` 로(6장). 이하 옛 기술: ~~EC2 디스크 83%, 여유 1.2G (2026-10-14) — 열림.~~ sparse-checkout 이라도 `.git` 이 main 의 모든 객체(seo 에셋 포함)를 받아 pull 마다 는다 — 2026-10-14 배포 한 번에 +0.8G(72 → 83%, `Reviews/2026-10-13_Integration_DemoEnding.md` 3장). **브레인 결정(2026-10-14)**: 녹화 때 발표 모드는 `.env` 만 바꾸므로 pull 하지 않는다. 다음에 서버 코드를 배포해야 하면 그 전에 저장소 밖 백업(`.env`·`Server/data`) 뒤 **blobless 재클론**(`git clone --filter=blob:none --sparse <url>` → `git sparse-checkout set --cone Server`)으로 `.git` 을 줄인다 — 통합 지시서로. 재클론 뒤에는 백업을 되돌리고 `npm ci` 가 필요하다(6장). 이하 옛 기술: ~~EC2 디스크 98%~~ — **해소** (2026-09-17~18, UNITY-219): 여유 2.2G·69% (apt 캐시 정리 + sparse-checkout). 그 과정에서 지워진 `.env`·상태 파일·`node_modules` 는 복구했고 **재시작 검증도 통과**했다(2026-09-18: DB API·Gemini·심문 상태 보존 확인). `.git` 1.3G 는 남아 있다. 경과는 `Reviews/2026-09-17_Integration_EC2SparseCheckout.md` |
| J | ~~서버 코드가 `main` 보다 뒤다 / sparse 상태 pull 미실측~~ **해소 (2026-09-18, 배포 커밋 `459c5d3`, PR #192·#195).** `JWT_SECRET` 을 2026-09-18 에 새 값으로 넣었으므로 그 전에 발급된 로그인 토큰은 무효다. ~~(지금은 토큰을 검증하는 API 가 없어 영향 없음)~~ → **2026-10-16 다시 열림 (PR #485, 2-7)**: 토큰을 검증하는 API(`GET /api/interrogation/:suspectId`·`POST …/update`)가 생겼으므로 **`JWT_SECRET` 은 필수**다 — 없으면 공개 기본값 `your_jwt_secret_key` 로 동작해 토큰을 위조할 수 있다. **다음 EC2 배포 때**: ① 배포 전 `.env` 에 `JWT_SECRET` 줄이 있는지 **값을 출력하지 않고** 확인(줄 이름만 — 예: `grep -c '^JWT_SECRET=' .env`) ② 배포 직후 시험 계정으로 `POST /api/auth/login` → **200 과 응답의 `save_id`** 를 실측(로그인 성공 경로는 테스트가 없다 — `savelogs` 가 없거나 실패하면 500) ③ 실패하면 이전 배포 커밋(`d559088`)으로 되돌리고 `pm2 restart crime-server`. 클라이언트는 아직 토큰을 보내지 않으므로 게임 동작은 바뀌지 않는다. → **다시 해소 (2026-10-16, 배포 `724b0c5`)**: ① `JWT_SECRET` 줄 있음(값 미출력) ② 사용자 계정 로그인 200 — `savelogs` 신규 생성 `save_id: 1` → JWT, 500 없음, 로그에 비밀번호 없음 ③ 되돌리기 불필요(`Reviews/2026-10-16_Integration_EC2Deploy.md` 재확인 절) |
| ~~K~~ | ~~로그인 요청의 비밀번호가 pm2 `out.log` 에 평문으로 남는다~~ — **해소 (2026-09-18, UNITY-220, PR #210).** `auth.js` 의 요청 본문 로그 1줄 삭제, 콘솔 출력에 비밀번호가 없는지 확인하는 테스트 2건(`test/auth.test.js`). 배포 `4393e4a` 뒤 `pm2 flush crime-server` 로 기존 로그(out 63KB·error 93KB)를 비웠고 사용자가 로그인 1회 뒤 직접 확인(`Reviews/2026-09-18_Integration_AuthLogMasking.md`) |
| L | 배포 기록: `459c5d3 → 73b0ec8`(2026-09-18, UNITY-42 증거 획득 API, `Server/` 4개 파일, 백업 `~/backup-2026-09-18-evidence/`, 테스트 77/77, 디스크 70%) → `4393e4a`(2026-09-18, UNITY-220 로그 마스킹, `Server/` 2개 파일, 백업 `~/backup-2026-09-18-authlog/`, 79/79, 디스크 70%, sparse pull 두 번째 실측 정상) → `fd94d66`(2026-09-18, UNITY-221 심문 라운드제, `Server/` 7개 파일, 백업 `~/backup-2026-09-18-rounds/`, 96/96, 디스크 70%, 배포 뒤 5명 초기화). `api.test.js` 에 거절 순서 `NOT_ACQUIRED`↔`ITEM_ALREADY_USED` 를 구분하는 테스트가 없다(S3 D2, UNITY-97 라운드에서 추가) → `675491f`(2026-10-07, UNITY-230 국과수 감정 + UNITY-240 열 이름 맞춤, PR #312·#326, 백업 `~/backup-2026-10-07-unity230/`, 110/110, `npm ci` 생략(lock 불변), 운영 `/api/inventory` 500 복구, `Reviews/2026-10-07_Integration_Forensics.md`) → `d559088`(2026-10-14, UNITY-248 발표 모드 라우트 — 꺼진 채 배포, PR #411·#408, 백업 `~/backup-2026-10-13-demo/`, 123/123, `npm ci` 생략(lock 불변), 디스크 72 → 83%, `Reviews/2026-10-13_Integration_DemoEnding.md` 3장) → `724b0c5`(2026-10-16, #485 유저 세션 + **blobless 재클론**(새 폴더로 바꿔 끼움), `Server/` 4개 파일, 백업 `~/backup-2026-10-16-session/`, 123/123, `npm ci` 함(새 클론), 디스크 83 → 53%(옛 폴더 삭제 뒤), `Reviews/2026-10-16_Integration_EC2Deploy.md`); **`724b0c5 → 0a47945`(2026-10-20, #579 `/api/inventory` 정렬 + #561 DB 연동·save_id 격리·게스트, `Server/` 13개 파일, 백업 `~/backup-2026-10-20-qafix/`, EC2 테스트 131/131, 디스크 55%, 실측: API 200·정렬·증거 결정적 `evidenceValid` true/무관 false·`[getEvidenceTier Error]` 0·로그인 성공 `save_id` 1, 실측 뒤 실서버 새 게임 초기화)** → **`8ee2396`(2026-10-20 15:05 KST, UNITY-274 피해자 박혜리 명시 + Gemini 500 재시도, PR #597, `Server/` 5개 파일, 백업 `~/backup-2026-10-20-victim/`, EC2 테스트 135/135, `npm ci` 생략(lock 불변), 디스크 55%, `DEMO_MODE=1` 유지(14:53 켬), 실측: 다섯 명 "피해자와는 무슨 관계죠?" 박혜리 기준·누설 0·재시도 0, 실측 뒤 새 게임 초기화, `Reviews/2026-10-20_Integration_VictimContext.md`)** |

---
**관련 문서**: `100_game_design.md` · `202_interrogation.md` · `203_suspect_items.md` · `204_rooms_notebook.md` · `201_common.md` · `207_suspect_prompt_rules.md` · `Specs/Interrogation_Engine_v2.md` · `Specs/Interrogation_Client_v2.md` · `Specs/Evidence_Per_Session.md` · `Specs/Forensics_Round2.md` · `Specs/Inventory_Column_Rename.md` · `Specs/Demo_Skip.md`
