# 206 — 서버 (Server/)

> Node.js 18+ / Express 5 / `@google/genai`(Gemini `gemini-3.1-flash-lite`) / `mysql2` / `bcryptjs` / `jsonwebtoken`. 배포 `http://15.165.65.99:3000` (HTTP 평문).
> 소유: 정서윤. 환경변수 `.env`: `PORT`, `GEMINI_API_KEY`, `DB_HOST`, `DB_USER`, `DB_PASSWORD`, `DB_NAME`, `JWT_SECRET`, `INTERROGATION_STATE_FILE`(선택).
> 기획 근거: `100_game_design.md` 3~5장. 구현 명세: `Specs/Interrogation_Engine_v2.md`.
> **기준: 심문 엔진 v2 (2026-09-11 배포, 문서 갱신 2026-09-16).**

## 0. 파일 구성

| 경로 | 내용 |
|---|---|
| `server.js` | 진입점. pm2 fork 모드에서 `index.js` 의 `isMain` 가드가 false 가 되므로 여기서 `main()` 을 직접 호출한다 (PR #68) |
| `index.js` | Express 앱, 라우트 등록, 핸들러 |
| `lib/tension.js` | 상수와 긴장도 공식, 누설 주사위, `tensionToBpm` |
| `lib/state.js` | 용의자별 상태 저장소 (파일 영속) |
| `lib/prompt.js` | 시스템·사용자 프롬프트 조립 |
| `data/suspects.js` | 용의자 정의, 비밀 사다리, 증거 연관도 표 `EVIDENCE_TIERS` |
| `routes/auth.js` | 회원가입·로그인·아이디 찾기·비밀번호 재설정 (PR #75) |
| `test/*.test.js` | `node --test` |

## 1. 심문 세션 규칙

용의자 한 명에 대해 **세션 2회**, 세션마다 **질문 8회**. 질문과 증거 제출 모두 1회로 센다. 상수는 `lib/tension.js`.

| 상수 | 값 | 의미 |
|---|---|---|
| `QUESTIONS_PER_SESSION` | 8 | 세션당 질문 수 |
| `SESSIONS_PER_SUSPECT` | 2 | 용의자당 세션 수 |
| `EVIDENCE_PER_SESSION` | 1 | **세션당** 증거 제출 횟수 (2026-09-17 배포, PR #162 · UNITY-211 · `Specs/Evidence_Per_Session.md`). 용의자당 세션이 2회라 한 용의자에게 낼 수 있는 증거는 최대 2개이고 한 세션에 몰아 낼 수 없다 |

**`evidence_left` 는 세션에 묶인 값이다.** 세션을 시작할 때 1 로 채우고(이어 가기 `resumed: true` 는 채우지 않는다), 세션이 끝나면 — 종료 호출이든 질문 소진 자동 종료든 초기화든 — 0 으로 되돌린다. 세션이 활성이 아닐 때의 값은 항상 0 이다. 같은 증거를 같은 용의자에게 다시 낼 수 없다는 금지(`used_item_ids`)는 세션을 넘어 유지된다. 거절 사유는 같은 증거 반복이면 `ITEM_ALREADY_USED` 가 우선하고, 다른 증거인데 횟수가 없으면 `NO_EVIDENCE_LEFT` 다.

**세션을 열지 않으면 채팅이 거부된다.** `/api/chat` 은 `session_active == false` 이거나 `questions_left <= 0` 이면 409 `NO_QUESTIONS_LEFT` 를 돌려준다 (`index.js:189`).

## 2. API

### 2-1. 심문 세션

| 메서드·경로 | 요청 | 응답 | 호출자 |
|---|---|---|---|
| `POST /api/interrogation/start` | `{suspect_id}` | `{success, resumed, message, ...상태요약}` | (직접 호출자 없음) |
| **`POST /api/suspects/interrogate`** | `{suspect_id}` | **위와 동일 — 같은 핸들러의 별칭** (`index.js:388`) | `SuspectManager` 심문 버튼 |
| `POST /api/interrogation/end` | `{suspect_id}` | `{success, ended, ...상태요약}` | 없음 |
| `GET /api/interrogation/state/:suspect_id` | — | `{success, ...상태요약, state}` | (조회 전용, 세션을 소비하지 않는다) |

> **`/api/suspects/interrogate` 는 v1 의 "심문 횟수 +1" 이 아니다.** v2 에서 세션 시작 핸들러의 별칭이 됐고, `interrogation_log.chat_count` 는 이 핸들러가 `sessions_used` 값으로 덮어쓴다 (`syncChatCount`, `index.js:99`). 지호의 `SuspectManager` 가 이 경로를 그대로 부르고 있어 세션은 정상적으로 열린다.

**이미 활성 세션이 있으면 새 세션을 소비하지 않고 이어 간다** (`resumed: true`, `index.js:126`). 질문을 다 쓰면 서버가 스스로 `session_active` 를 false 로 내린다 (`index.js:270`). 그래서 UI 를 닫을 때 `end` 를 부를 필요가 없고, 부르면 질문이 남아 있어도 세션 하나가 소비된다.

**상태 요약** (`summarizeState`, `index.js:32`):

```json
{ "suspect_id": "beautiful", "sessions_used": 1, "sessions_left": 1, "session_active": true,
  "questions_left": 8, "evidence_left": 1, "tension": 10, "bpm": 72 }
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
  "leaked": false, "pressure": 12, "evidenceDelta": 0, "evidenceRejected": false }
```

처리 순서:

1. 세션 확인. 없거나 질문이 없으면 409 `NO_QUESTIONS_LEFT`
2. **증거 거절 검사** — **획득하지 않은 증거**(루트 상태 `acquired_item_ids` 에 없음, 2026-09-18 UNITY-42)이거나 `evidence_left <= 0` 이거나 이미 낸 증거(`used_item_ids`)면 Gemini 를 부르지 않고 `evidenceRejected: true` 로 200 응답. **질문을 소비하지 않고 긴장도도 바뀌지 않는다.** `rejectReason` 우선순위는 `NOT_ACQUIRED` → `ITEM_ALREADY_USED` → `NO_EVIDENCE_LEFT`. `NOT_ACQUIRED` 의 `response` 는 용의자 대사가 아니라 고정 안내 "그 증거는 아직 확보하지 못했습니다."(클라이언트는 자기 문구로 안내창에 띄운다)
3. 압박 점수 계산 + 증거 등급(`EVIDENCE_TIERS`)으로 증거 델타
4. 시스템·사용자 프롬프트 조립 후 Gemini 호출
5. 긴장도 갱신, 누설 주사위, `questions_left -= 1`, 증거를 냈으면 `evidence_left -= 1` + `used_item_ids` 에 추가
6. `questions_left == 0` 이면 `session_active = false`

### 2-3. 지목 `POST /api/accuse`

`{suspect_id}` → `{success, suspect_id, isKiller, ending}` (`ending` 은 `"true_ending"` 또는 `"false_ending"`).

- **모든 용의자의 세션 2회를 다 쓴 뒤에만** 가능하다. 남아 있으면 409 `INTERROGATIONS_REMAINING` 과 함께 남은 목록을 준다
- 이미 지목했으면 409 `ALREADY_ACCUSED`
- **지목은 상태 파일에 영구 기록된다.** 서버를 재시작해도 남는다. 두 번째 플레이를 하려면 초기화가 필요하다 (`POST /api/reset-tension`, 계획 항목 N "다시 하기")

### 2-4. 나머지

| 메서드·경로 | 요청 | 응답 | 호출자 |
|---|---|---|---|
| `POST /api/reset-tension` | `{suspect_id}` **필수** | 그 용의자 상태 초기화 **+ 지목 기록 삭제**. 빈 값은 400 `SUSPECT_ID_REQUIRED` | `ChatManager.ResetTension` (디버그) |
| `GET /api/suspects` | — | `{success, total_suspects, suspects:[...]}` (`ORDER BY suspect_id`) | `SuspectManager` |
| `GET /api/suspects/interrogate-count` | — | `{interrogations:[{suspect_id, chat_count}]}` | `SuspectManager` |
| `GET /api/interrogation-log/:suspectId` | — | 인메모리 통계 로그 (대사 원문 없음) | 없음 |
| `GET /api/inventory` | — | `{success, total_items, acquired_count, inventory:[...]}` — 항목마다 DB 필드 + **`is_acquired`(0/1, 2026-09-18)** | `ItemInventoryManager`, `RoomInventoryManager`, `EvidenceState` |
| `POST /api/inventory/use` | `{item_id}` | `is_used_in_int = TRUE` | 없음 |
| **`POST /api/inventory/acquire`** | `{item_id}` | `{success, item_id(DB 표기), already, acquired_item_ids}`. 빈 값 400 `ITEM_ID_REQUIRED`, DB 에 없음 404 `ITEM_NOT_FOUND`, `is_takeable=0` 409 `NOT_TAKEABLE`, 이미 있으면 200 `already:true`(멱등). 대소문자 무시 | `EvidenceState.Acquire` (현장 획득) |
| **`POST /api/inventory/reset`** | — | `{success, acquired_item_ids: []}` — 획득 목록만 비운다(DB `is_used_in_int` 는 그대로, ⚠ "다시 하기" 때 별도) | `EvidenceState.ResetAll` (다시 하기, 미연결) |
| `GET /api/test-db` | — | `{db_time}` | 없음 |
| `POST /api/auth/register` · `/login` · `/find-id` · `/reset-password` | — | `routes/auth.js` (bcrypt + JWT) | `AuthManager` (Jiho) |
| `GET /` | — | 상태 문자열 | |

### 2-5. 에러

전역 핸들러가 `{success:false, code, message, ...extra}` 를 **실제 상태 코드**로 내려준다.

| 코드 | 상태 | 언제 |
|---|---|---|
| `SUSPECT_ID_REQUIRED` / `UNKNOWN_SUSPECT` | 400 | 용의자 ID 누락·미등록 |
| `EMPTY_REQUEST` | 400 | `message` 와 `item_id` 가 모두 비었을 때 |
| `NO_QUESTIONS_LEFT` | 409 | 세션이 없거나 질문 소진 |
| `NO_SESSIONS_LEFT` | 409 | 용의자의 세션 2회 소진 |
| `INTERROGATIONS_REMAINING` | 409 | 지목 조건 미달 |
| `ALREADY_ACCUSED` | 409 | 지목 중복 |

> **클라이언트 주의.** `UnityWebRequest` 는 4xx 를 `ProtocolError` 로 분류한다. `request.result` 만 보고 "통신 실패" 로 처리하면 서버가 알려 준 이유가 버려진다. `downloadHandler.text` 에 본문이 들어 있으므로 `code` 로 분기해야 한다 (`Specs/Interrogation_Client_v2.md` 4-5).

## 3. 서버 상태 (파일 영속)

`lib/state.js` 의 `createStateStore({ filePath })`. 기본 경로는 `Server/data/interrogation_state.json` 이고 환경변수 `INTERROGATION_STATE_FILE` 로 바꿀 수 있다. pm2 의 cwd 와 무관하도록 `index.js` 기준 절대 경로로 잡는다.

용의자별로 보관하는 값 (`STATE_VERSION = 2`):

`suspect_id`, `tension`, `sessions_used`, `session_active`, `questions_left`, `session_start_tension`, `evidence_left`, `used_item_ids`, `leaked_secrets`, `history`

루트에는 **`acquired_item_ids: string[]`**(현장에서 획득한 증거, 2026-09-18 UNITY-42)이 있다. 용의자별 초기화(`reset-tension`)는 이 목록을 건드리지 않고, `POST /api/inventory/reset` 만 비운다. 옛 상태 파일(필드 없음)은 로드 때 빈 배열로 보정된다.

루트에는 `accusation: { done, suspect_id, isKiller, at }` 이 들어간다.

- **재시작해도 유지된다.** v1 처럼 인메모리가 아니다
- 모든 클라이언트가 같은 파일을 공유한다. 여러 명이 동시에 테스트하면 서로 영향을 준다

**초기화 (다시 하기의 근거).** `POST /api/reset-tension` 은 `suspect_id` 가 **필수**다. 전체를 한 번에 지우는 API 는 없으므로 **용의자 5명(`beautiful`, `director`, `reporter`, `screening`, `swan`)을 각각 호출**한다.

`reset(id)` 는 그 용의자 상태를 초기화하면서 **루트의 지목 기록(`accusation`)도 함께 지운다** (`lib/state.js:188`). 그래서 5회 호출이면 두 번째 플레이가 가능해진다. 계획 항목 N(다시 하기, UNITY-207)은 서버 변경 없이 클라이언트가 5회 호출하는 것으로 끝난다.

## 4. DB (MySQL)

| 테이블 | 컬럼 (사용되는 것만) |
|---|---|
| `suspects` | `suspect_id` PK, `name`, `profile`, `relations`, `arrest_status` INT |
| `interrogation_log` | `suspect_id`, `chat_count` INT (= `sessions_used`) |
| `items` | `item_id` PK, `room_id`, `item_name`, `desc_after`, `is_takeable` BOOL, `is_used_in_int` BOOL |
| `users` | `user_id` PK, `username`, `password_hash`(bcrypt), `nickname`, `real_name`, `phone_number` (`routes/auth.js` 의 INSERT 기준). RDS 에 있고 실제 로그인이 된다(2026-09-18 확인). DDL 은 아직 저장소에 없다(UNITY-6) |

⚠ 확인 필요: DDL 을 `Server/schema.sql` 로 저장소에 넣을 것 (UNITY-6, 한지호에게 받는다). ~~`items.item_id` 의 `fire extinguisher` 공백~~ 은 해소됐다(2026-09-17 확인, DB·클라이언트 모두 `fire_extinguisher`).

## 5. 증거 연관도

`data/suspects.js` 의 `EVIDENCE_TIERS` 가 용의자 × 증거를 `decisive` / `related` / `irrelevant` 로 매긴다. 표에 없는 조합은 `irrelevant`. 판정은 `item_id` **정확 일치**(소문자·공백 정리).

계수는 `lib/tension.js` 의 `EVIDENCE_TIER_COEF` (`decisive` 1.0, `related` 0.5, `irrelevant` −0.5), 기본값 `EVIDENCE_BASE = 15`.

⚠ 이 표는 **서버 상수**다. 주석에 "DB 표 확정 전까지" 라고 적혀 있다. DB 에 `evidence_relevance` 테이블을 만든다면 같은 라운드에 `getEvidenceTier()` 를 DB 조회로 바꿔야 한다. 두 곳에 두면 갈라진다.

## 6. 실행·배포

```bash
cd Server
npm ci           # 배포 서버에서 반드시. 빠뜨리면 모듈 없음으로 기동 실패한다
npm test         # node --test test/*.test.js
npm start        # node server.js, PORT 기본 3000
```

- EC2 는 pm2 fork 모드로 `crime-server` 앱을 돌린다. 배포 후 `pm2 restart crime-server`
- **배포 전에 `df -h /` 를 먼저 본다.** 볼륨이 6.8G 로 작다
- **서버의 저장소 사본은 sparse-checkout(cone)으로 `Server/` 만 꺼내 놓는다**(2026-09-17). Unity 에셋(`Assets/` 1.9G)은 서버에 필요 없다. `git pull --ff-only origin main` 은 그대로 쓰며 `Server/` 만 갱신된다 — **2026-09-18 실측**: `855bd80 → 459c5d3` 에서 `Server/` 4개 파일만 바뀌고 `.env`·`Server/data/interrogation_state.json`·루트 파일 목록은 전후 동일, `Assets/`·`Docs/` 는 작업 트리에 내려오지 않았다(`Reviews/2026-09-18_Integration_SuspectPersonaCover.md`). 배포 절차: **저장소 밖 백업(`~/backup-<날짜>-<주제>/` 에 `.env` + `data/`) → 활성 심문 세션 확인 → `git pull --ff-only` → `npm ci`·`npm test` → 사용자 승인 → `pm2 restart crime-server` → `/api/suspects`·`/api/inventory` 확인**. 로그에 비밀 값이 찍힌 적이 있으면(K 사례) 재시작 뒤 사용자 승인으로 `pm2 flush crime-server` — 사본을 남기지 않는다
  - 새 서버: `git clone --sparse <url>` 뒤 `git sparse-checkout set --cone Server`
  - 기존 클론을 바꿀 때: **먼저 `.env` 와 `Server/data` 를 저장소 밖(`~/backup-<날짜>/`)에 복사**하고 `git sparse-checkout set --cone Server` **한 줄**로 한다. `git sparse-checkout init --cone` 을 따로 먼저 실행하면 `Server/` 가 잠깐 콘 밖으로 나가고, cone 모드가 그 안의 ignore 파일(`.env`·상태 파일·`node_modules`)을 디렉터리째 지운다(2026-09-17 실제 사고, `Reviews/2026-09-17_Integration_EC2SparseCheckout.md`)
  - 되돌리기: `git sparse-checkout disable` (약 1.9G 가 다시 필요하다. 같은 백업을 먼저 한다)
- **`.env`·`Server/data/interrogation_state.json` 은 서버에만 있는 파일이다.** git 이 작업 트리를 바꾸는 작업(sparse-checkout, 재클론, `clean`) 전에는 저장소 밖에 먼저 복사한다. `.env` 의 사본은 서버 밖(저장소 소유자의 안전한 곳)에도 한 부 둔다
- `.env` 변수 7개: `PORT`·`DB_HOST`·`DB_USER`·`DB_PASSWORD`·`DB_NAME`·`GEMINI_API_KEY`·`JWT_SECRET`. `PORT`(기본 3000)와 `INTERROGATION_STATE_FILE`(기본 `Server/data/interrogation_state.json`)은 없어도 되고, `JWT_SECRET` 이 없으면 저장소에 공개된 기본값 `your_jwt_secret_key` 로 토큰을 서명한다(`routes/auth.js` 의 폴백은 코드에 남아 있다)
- **DB 는 AWS RDS `unity-crime-db`**(MySQL 8.4, 서울 리전, 저장소 소유자의 AWS 계정). `DB_HOST` 는 RDS 엔드포인트 `unity-crime-db.c16skaawqq5b.ap-northeast-2.rds.amazonaws.com` — **서버에 로컬 MySQL 은 없다**(`localhost` 를 넣으면 안 된다). `DB_USER` 는 `root`. **`DB_NAME` 은 `unity_crime_db`**(밑줄, 소문자. RDS 는 대소문자를 구분한다). 헷갈리기 쉬운 이름 둘: `Crime_Scene_DB` 는 RDS 를 만들 때 생긴 DB 로 접속은 되지만 테이블이 없고, `crime_scene` 은 로컬 개발 가이드(Jira UNITY-59)의 이름으로 RDS 에 없다
- 값이 틀렸을 때의 증상: `Unknown database` → `DB_NAME`, `Table '…' doesn't exist` → 다른 DB 를 가리킴, `Access denied` → 계정·비밀번호, `ENOTFOUND`·`ETIMEDOUT` → `DB_HOST`·보안 그룹. `GET /api/test-db` 는 접속만 확인하므로 200 이어도 `DB_NAME` 이 틀릴 수 있다 — `GET /api/suspects` 까지 본다
- 서버 안 백업: `~/backup-2026-09-18/data/`(`Server/data` 사본). `.env` 의 사본은 서버 밖, 저장소 소유자의 안전한 곳에 둔다
- 로컬 서버로 Unity 를 붙일 때는 각 스크립트의 주소를 `http://localhost:3000` 으로 바꾸되 커밋하지 않는다 (`201_common.md` 4.3)

## 7. 알려진 문제

| # | 내용 |
|---|---|
| ~~A~~ | ~~`users` 테이블 없음 → 회원가입·로그인 실패~~ — **해소** (2026-09-18 확인: 실제 계정 로그인 성공). DDL 저장소 반영만 남음(UNITY-6) |
| ~~B~~ | ~~클라이언트가 409 를 통신 에러로 표시~~ — **해결 (2026-09-16, PR #118).** 8번째 답변 직후 `이 세션의 질문을 모두 사용했습니다.`, 세션 소진 시 `이 용의자는 더 이상 심문할 수 없습니다.` 를 안내 영역에 띄우고 입력을 잠근다 |
| C | 클라이언트가 `/api/accuse` 를 부르지 않는다 → 체포·엔딩 미연결 (UNITY-71) |
| ~~D~~ | ~~`items.item_id` 의 `fire extinguisher` 공백~~ — **해소** (2026-09-17 확인: DB 값이 `fire_extinguisher`) |
| E | `EVIDENCE_TIERS` 가 서버 상수 — DB 이관 시 이중 소스 주의 |
| F | HTTP 평문. 로그인 토큰이 평문으로 오간다 (발표 후 과제) |
| G | 같은 세션에 증거 요청이 **동시에** 오면 둘 다 수락될 수 있다(횟수 검사와 갱신 사이에 LLM 대기가 낀다. 질문 횟수·긴장도에도 같은 경합). 클라이언트는 `ChatManager` 의 `isProcessing` 가드로 응답 대기 중 재전송을 막고 있어 우리 클라이언트 경로로는 나지 않는다. 서버 직렬화는 발표 범위 밖 (`Reviews/2026-09-17_S3_EvidencePerSession.md` F1) |
| H | 증거 거절 응답의 대사(`rejectReply`)가 사유와 무관하게 "이미 본 증거" 투다. `NO_EVIDENCE_LEFT` 에서는 어색하다. 클라이언트는 거절 시 말풍선 없이 안내 문구만 띄우므로 화면에는 드러나지 않는다 |
| ~~I~~ | ~~EC2 디스크 98%~~ — **해소** (2026-09-17~18, UNITY-219): 여유 2.2G·69% (apt 캐시 정리 + sparse-checkout). 그 과정에서 지워진 `.env`·상태 파일·`node_modules` 는 복구했고 **재시작 검증도 통과**했다(2026-09-18: DB API·Gemini·심문 상태 보존 확인). `.git` 1.3G 는 남아 있다. 경과는 `Reviews/2026-09-17_Integration_EC2SparseCheckout.md` |
| J | ~~서버 코드가 `main` 보다 뒤다 / sparse 상태 pull 미실측~~ **해소 (2026-09-18, 배포 커밋 `459c5d3`, PR #192·#195).** `JWT_SECRET` 을 2026-09-18 에 새 값으로 넣었으므로 그 전에 발급된 로그인 토큰은 무효다(지금은 토큰을 검증하는 API 가 없어 영향 없음) |
| ~~K~~ | ~~로그인 요청의 비밀번호가 pm2 `out.log` 에 평문으로 남는다~~ — **해소 (2026-09-18, UNITY-220, PR #210).** `auth.js` 의 요청 본문 로그 1줄 삭제, 콘솔 출력에 비밀번호가 없는지 확인하는 테스트 2건(`test/auth.test.js`). 배포 `4393e4a` 뒤 `pm2 flush crime-server` 로 기존 로그(out 63KB·error 93KB)를 비웠고 사용자가 로그인 1회 뒤 직접 확인(`Reviews/2026-09-18_Integration_AuthLogMasking.md`) |
| L | 배포 기록: `459c5d3 → 73b0ec8`(2026-09-18, UNITY-42 증거 획득 API, `Server/` 4개 파일, 백업 `~/backup-2026-09-18-evidence/`, 테스트 77/77, 디스크 70%) → `4393e4a`(2026-09-18, UNITY-220 로그 마스킹, `Server/` 2개 파일, 백업 `~/backup-2026-09-18-authlog/`, 79/79, 디스크 70%, sparse pull 두 번째 실측 정상). `api.test.js` 에 거절 순서 `NOT_ACQUIRED`↔`ITEM_ALREADY_USED` 를 구분하는 테스트가 없다(S3 D2, UNITY-97 라운드에서 추가) |

---
**관련 문서**: `100_game_design.md` · `202_interrogation.md` · `203_suspect_items.md` · `204_rooms_notebook.md` · `201_common.md` · `207_suspect_prompt_rules.md` · `Specs/Interrogation_Engine_v2.md` · `Specs/Interrogation_Client_v2.md` · `Specs/Evidence_Per_Session.md`
