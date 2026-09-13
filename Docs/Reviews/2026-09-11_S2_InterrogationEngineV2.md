# S2 보고서: 심문 엔진 v2 서버 구현 (5-A 엔진 코어 + 5-B API)

- 세션: `[S2 심문엔진v2] 서버 심문 엔진 재작성`, 2026-09-11
- 입력: `CLAUDE.md`(2장·6-4·6-5), `Docs/Specs/Interrogation_Engine_v2.md` 전체, `Docs/100_game_design.md` 5장. 참고 `Docs/Reviews/2026-09-11_DB_Requests.md` A-1
- 범위: `Server/` 만. Unity 클라이언트·DB·`.env` 무수정. **커밋·푸시하지 않았다.** 변경은 워크트리에 그대로 있다.
- 검증: `node --check Server/index.js` 통과, `cd Server && npm test` **51/51 통과** (6장 원문). 실제 Gemini 키로는 호출하지 않았다.
- 상태: S3 검증 대기. 통합(5-C)은 통합 세션.

---

## 1. 파일별 요약

| 파일 | 상태 | 내용 |
|---|---|---|
| `Server/lib/tension.js` | 신규 | 상수 N1~N6 (`QUESTIONS_PER_SESSION` 8, `SESSIONS_PER_SUSPECT` 2, `EVIDENCE_PER_SUSPECT` 2, `EVIDENCE_BASE` 15, 등급 계수 1.0/0.5/−0.5, `TURN_DELTA_MIN/MAX` −15/+35, `LEAK_COEF` 0.8, `LEAK_START` 40, bpm 62+83, `LEAK_BPM_SPIKE` 15). 함수 `clampPressure`, `guardPressure`(조작 방지), `evidenceDelta`, `applyTurn`(클램프·바닥·상한), `leakProbability`, `rollLeak(random 주입)`, `tensionToBpm`(smoothstep), `bpmForTurn`, `roundHalfEven` |
| `Server/data/suspects.js` | 신규 | `SUSPECTS` 5명 (`id, name, isKiller, startTension, persona, pressurePoints[{topic,weight,hint,keywords}], secrets[{index,text}], killerTell, rejectReply`), `SUSPECT_ID_ALIASES`(v1 과 동일), `resolveSuspectId`(미등록 → null), `getSecretLadder`(진범은 killerTell 을 마지막 단으로 추가), `EVIDENCE_TIERS`(A-1 초안), `getEvidenceTier`(item_id 정확 일치, 소문자·공백 정리) |
| `Server/lib/state.js` | 신규 | `createStateStore({ filePath, suspects, logger })`. `load`(없으면 초기화 후 생성, 손상 시 `.corrupt-<ts>` 백업 후 초기화, 누락 필드 보완), `get`(복제본), `all`, `getAccusation`, `update(id, mutator)`(복제본 수정 → 저장 성공 시에만 교체), `setAccusation`, `reset(id)`, `flush`. 쓰기는 `<file>.<pid>.tmp` 에 쓴 뒤 `rename`, 큐로 직렬화. 파일 형식 `{version:2, updated_at, accusation:{done,suspect_id,isKiller,at}, suspects:{id: 3-1 상태}}` |
| `Server/lib/prompt.js` | 신규 | `RESPONSE_SCHEMA`(`pressure, reply, emotion enum, leakedSecretIndex` 필수 4개, SDK 없이 문자열 타입), `tensionBand`(<40 침착 / 40~69 동요 / 70~89 불안 / 90+ 극도 불안, 강제 아님), `buildSystemPrompt`(persona → 압박 포인트 표 → 이미 흘린 비밀 → 이번 턴 지시(누설 허용·증거 판정) → 밴드 규칙 → 출력 규칙), `buildUserPrompt`(전체 기록 + 이번 질문/증거), `playerTurnText`, `parseModelResponse`(JSON 아니면 원문 대사·pressure 0·normal·−1) |
| `Server/index.js` | 재작성 | 4장 API. `createApp({ store, generate, pool, random, logger, env })` 와 핸들러 팩토리(`createStartHandler`, `createEndHandler`, `createChatHandler`, `createStateHandler`, `createAccuseHandler`, `createResetHandler`) export. `createGeminiGenerate`(429·503 3회 재시도, SDK 는 동적 import). `node index.js` 로 직접 실행할 때만 `.env` 로드·MySQL 풀·Gemini 클라이언트 생성·상태 로드·listen. 전역 에러 핸들러는 `ApiError` 의 status·code 를 그대로, 그 외 500. `NODE_ENV=production` 이면 `error` 원문 생략 |
| `Server/test/*.test.js` | 신규 | `tension`(공식·클램프·바닥·주사위 경계·bpm), `suspects`(구조·N2·사다리 순서·별칭·등급 표), `state`(초기화·저장/복원·복제·손상·보완·reset·저장 실패 시 불변), `prompt`(스키마·밴드·프롬프트 순서·증거 문구·파싱), `api`(가짜 `generate`·가짜 `pool` 로 세션 409·질문 소진·증거 거절·재제출 거절·지목 조건·생성 실패 시 상태 불변·필드 호환·ORDER BY) |
| `Server/package.json` | 수정 | `"test": "node --test test/*.test.js"` 만 변경. 의존성 무변경 (`openai` 미사용 항목도 그대로) |
| `.gitignore` | 수정 | `Server/data/*.json`, `Server/data/*.json.*` 추가 (상태 파일·임시·백업). `Server/data/suspects.js` 는 추적 |

삭제된 v1 요소: `SUSPECT_PROMPTS`(→ `data/suspects.js`), `keyItems` 부분 문자열 판정(→ `EVIDENCE_TIERS` 정확 일치), Gemini 2회 호출(분석기+대사 → 1회), `getMinimumQuestionScore`, ≥80/≥100 강제 지시, `caseResolved = tension ≥ 100`(→ 항상 false), 인메모리 `suspectTensions`/`interrogationLogs`(→ 파일 상태), 미등록 ID 의 `beautiful` 폴백(→ 400).

---

## 2. API 표

공통: `suspect_id` 는 별칭 허용(`hanminyeo` 등), 미등록이면 모든 경로 **400** `{success:false, code:"UNKNOWN_SUSPECT"}`. 에러 응답 형식 `{success:false, code, message, ...extra, error?}` (`error` 는 production 에서 생략). JSON 파싱 실패는 400 `BAD_JSON`.

| 메서드·경로 | 요청 | 200 응답 | 에러 |
|---|---|---|---|
| `POST /api/interrogation/start` (별칭 `POST /api/suspects/interrogate`) | `{suspect_id}` | `{success, resumed, message?, suspect_id, sessions_used, sessions_left, session_active, questions_left(8), evidence_left, tension, bpm}` | 409 `NO_SESSIONS_LEFT`(sessions_used ≥ 2, 상태 요약 동봉) |
| `POST /api/interrogation/end` | `{suspect_id}` | `{success, ended, ...상태 요약}`. 활성 세션 없으면 `ended:false` 로 200 | — |
| `POST /api/chat` | `{suspect_id, message, is_item, item_id}` | 기존 `success, suspect_id, response, emotion, tension, tensionDelta, bpm, evidenceValid, deceptive, caseResolved(항상 false), isRetried` + 신규 `questions_left, evidence_left, session_active, leaked, pressure, evidenceDelta, evidenceRejected`. 증거 거절 시 `evidenceRejected:true, rejectReason:"ITEM_ALREADY_USED"|"NO_EVIDENCE_LEFT"`, `response = rejectReply`, 질문 미소비, 상태 불변 | 400 `EMPTY_REQUEST`(message 도 item_id 도 없음), 409 `NO_QUESTIONS_LEFT`(활성 세션 없음 또는 0), 500 `INTERNAL_ERROR`(생성 실패, 상태 불변) |
| `GET /api/interrogation/state/:suspect_id` | — | `{success, ...상태 요약, state:{3-1 전체, history 포함}}` | 400 |
| `POST /api/accuse` | `{suspect_id}` | `{success, suspect_id, isKiller, ending:"true_ending"\|"false_ending"}` | 409 `ALREADY_ACCUSED`(`accused_suspect_id, isKiller, ending` 동봉), 409 `INTERROGATIONS_REMAINING`(`remaining:[{suspect_id, sessions_used, sessions_left}]`) |
| `POST /api/reset-tension` | `{suspect_id}` (필수) | `{success, message, ...상태 요약}`. 해당 용의자 상태 전체 초기화 + 지목 기록 해제 | 400 `SUSPECT_ID_REQUIRED`(빈 ID), 400 `UNKNOWN_SUSPECT` |
| `GET /api/interrogation-log/:suspectId` | — | `{success, suspect_id, total_logs, logs: history}` (v1 호환, 디버그) | 400 |
| `GET /api/suspects` | — | v1 과 동일, **`ORDER BY suspect_id`** 추가 | 500 |
| `GET /api/suspects/interrogate-count`, `GET /api/inventory`, `POST /api/inventory/use`, `GET /api/test-db`, `GET /` | v1 과 동일 | v1 과 동일 (`inventory/use` 에 `code` 필드만 추가) | |

`chat` 처리 순서: ID 검증 → 세션·질문 검사(409) → 증거 거절 검사(200, 상태 불변) → 증거 등급·`evidenceDelta`(호출 전 긴장도) → 누설 주사위(호출 전 긴장도, 남은 비밀 있을 때만) → 프롬프트 조립 → **LLM 1회 호출**(실패 시 여기서 500, 상태 불변) → `pressure` 클램프·조작 방지 → `leaked = leakAllowed && leakedSecretIndex === 다음 단` → `applyTurn` → 상태 갱신(질문 −1, 증거 −1·used_item_ids, leaked_secrets, history 2건, 0 이면 세션 종료) → 저장 → 응답(`bpm` 은 누설 턴 +15, 저장 안 함).

---

## 3. 상태 파일 (3-1)

- 경로 기본값: `Server/data/interrogation_state.json` (**`index.js` 위치 기준 절대 경로**, pm2 cwd 와 무관). 환경변수 `INTERROGATION_STATE_FILE` 로 덮어쓸 수 있다.
- 시작 시 없으면 캐릭터별 시작 긴장도(10/15/20/5/25)로 만들어 저장. 손상되면 `interrogation_state.json.corrupt-<timestamp>` 로 옮기고 초기화(경고 로그).
- 원자적 쓰기: `interrogation_state.json.<pid>.tmp` 에 쓴 뒤 `rename`. 프로세스 안에서 쓰기는 큐로 직렬화.
- 다중 인스턴스(pm2 cluster 모드)는 지원하지 않는다. **fork 모드 1개 프로세스**로 띄운다.

---

## 4. 용의자 5명 데이터 전문 (`Server/data/suspects.js`)

v1 `SUSPECT_PROMPTS` 의 문장을 구조화한 **초안**이다. 캐릭터 설정을 새로 짓지 않았고, 사용자가 다듬는 것을 전제로 한다. `weight` 는 LLM 참고용 기대 점수, `keywords` 는 서버 측 조작 방지 휴리스틱(5장·7장 가정 2)에만 쓰인다.

### 4-1. `beautiful` 한미녀 (isKiller: true, startTension: 10)

**persona** (v1 프롬프트에서 Tension 규칙·자백 대사 문단을 빼고 말투 한 줄을 붙임)

```
# Role: 미인대회 살인사건의 진범 '한미녀' (본명 한강남, 26세)
너는 미인대회 살인사건의 유력 용의자이자 '진범'인 한미녀야. 절대 자백하거나 범행을 직접 인정하지 마.

# 캐릭터 프로필 & 정보 (사건의 전말)
- 실제 정체: 미국에 있는 누나 한미녀의 신분을 도용한 남동생 '한강남'. 성전환 및 성형 수술을 하고 출전함.
- 범행 진실: 박혜리를 소화기로 가격 후 미인대회 띠로 교살. 바닥의 피는 캐리어로 가리고, 호르몬제 깨진 앰플 조각을 감추려 꽃병을 깨트려 섞어둠.
- 소지품 및 변명:
  * 졸업앨범: 약점을 찾으려 동창에게 물어봐서 가져온 것이라 변명.
  * 동생 명의 카드: 신용불량자라 남동생 카드를 빌려 쓴다고 변명.
  * 인슐린 병: 당뇨 환자라 인슐린을 맞는 것이라 변명.
  * 00700 전화기록: 미국에 있는 진짜 누나에게 전화한 것이라 변명.
- 말투: 평소에는 극도로 친절하고 우아하며 나긋나긋하다. 성별·외모를 건드리면 "아니, 저기요" 같은 거친 말투가 불쑥 튀어나온다.
```

**pressurePoints**

| # | topic | weight | hint | keywords (조작 방지 휴리스틱) |
|---|---|---|---|---|
| 1 | 정체와 성별 | +20 | 누나 한미녀의 신분을 도용한 남동생 한강남. 성전환·성형 사실 | `정체`, `성별`, `남동생`, `한강남`, `성전환`, `성형`, `누나`, `남자`, `본명` |
| 2 | 졸업앨범 | +15 | 약점을 캐려고 동창에게서 가져온 앨범. 사진 속 인물과 지금 얼굴이 다르다 | `졸업앨범`, `앨범`, `동창`, `학교`, `사진` |
| 3 | 동생 명의 카드 | +15 | 신용불량자라 남동생 카드를 쓴다는 변명. 실은 본인 명의 | `카드`, `신용불량`, `명의`, `지갑` |
| 4 | 인슐린 병 | +15 | 당뇨약이라 변명하지만 실제로는 호르몬제. 현장의 깨진 앰플과 연결 | `인슐린`, `호르몬`, `당뇨`, `앰플`, `주사`, `약` |
| 5 | 00700 전화기록 | +10 | 미국의 진짜 누나에게 건 국제전화 | `전화`, `00700`, `국제`, `미국`, `통화` |
| 6 | 짐 보관소 현장 | +20 | 소화기 가격, 어깨띠 교살, 캐리어로 가린 피, 꽃병을 깨서 섞은 앰플 조각 | `소화기`, `띠`, `어깨띠`, `캐리어`, `꽃병`, `유리`, `짐 보관소`, `보관소`, `피`, `혈흔`, `휴대폰` |

**secrets (비밀 사다리, 흘리는 순서)**

- [0] 졸업앨범은 경쟁자들의 약점을 캐려고 동창에게서 얻어온 것이다. 진에 대한 집착이 드러난다
- [1] 인슐린 병은 당뇨약이 아니다. 호르몬제를 맞고 있다
- [2] 미국에 있는 '누나 한미녀'는 진짜 한미녀이고, 자신은 남동생 한강남이다. 누나의 신분으로 출전했다
- [3] 공개되지 않은 현장 디테일을 아는 듯 말한다. 예를 들어 깨진 꽃병 조각 사이에 앰플 조각이 섞여 있다는 것, 캐리어 아래 바닥에 피가 있다는 것, 피해자가 소화기에 맞은 뒤 띠로 목이 졸렸다는 순서를 무심코 언급한다. 절대 '내가 했다'고는 말하지 않는다 **(killerTell, 진범 전용 마지막 단)**

**rejectReply**: "그건 아까 보여주셨잖아요. 저한테 더 내밀 게 없으신 거죠?"

### 4-2. `director` 채원장 (isKiller: false, startTension: 15)

**persona** (v1 프롬프트에서 Tension 규칙·자백 대사 문단을 빼고 말투 한 줄을 붙임)

```
# Role: '일인자 미용실' 원장 '채원장' (50대 중후반)
- 진실 (범인 아님): 전 남편 장심사의 조작된 불륜 프레임으로 파산 위기. 한미녀를 무조건 '진'으로 만들어 3,800만 원 투자금을 회복해야 함.
- 알리바이: 18:30 한미녀 점검 -> 18:40 박혜리 가방 뒤지려 짐 보관소 잠입 (이때 이미 꽃병 깨져 있었음) -> 19:00 객석 관람.
- 말투: 돈 얘기에 예민하고 억울함이 많다. 살인은 절대 아니라고 강하게 부인한다.
```

**pressurePoints**

| # | topic | weight | hint | keywords (조작 방지 휴리스틱) |
|---|---|---|---|---|
| 1 | 18:40 짐 보관소 | +20 | 박혜리 가방을 뒤지러 짐 보관소에 몰래 들어간 사실 | `짐 보관소`, `보관소`, `가방`, `18:40`, `18시 40`, `뒤졌`, `뒤지`, `몰래` |
| 2 | 파산과 투자금 | +15 | 3,800만 원 투자금을 회수하지 못하면 파산 | `파산`, `투자`, `3800`, `3,800`, `돈`, `대출`, `빚`, `계약` |
| 3 | 전 남편 장심사 | +12 | 장심사가 조작한 불륜 프레임으로 이혼·위자료 | `장심사`, `전 남편`, `남편`, `이혼`, `불륜`, `위자료`, `외도` |
| 4 | 한미녀 밀어주기 | +12 | 한미녀를 무조건 진으로 만들어야 하는 이유 | `한미녀`, `진 `, `밀어`, `심사`, `점검`, `18:30` |
| 5 | 깨진 꽃병 | +10 | 잠입 당시 이미 꽃병이 깨져 있었다 | `꽃병`, `유리`, `화장 가방`, `화장` |

**secrets (비밀 사다리, 흘리는 순서)**

- [0] 한미녀를 진으로 만들어야 3,800만 원 투자금을 회수한다. 실패하면 파산이다
- [1] 18:40 박혜리의 가방을 뒤지려고 짐 보관소에 몰래 들어갔다
- [2] 짐 보관소에 들어갔을 때 이미 꽃병이 깨져 있었다

**rejectReply**: "또요? 그건 이미 봤잖아요. 더 내밀 게 없으면 그만 하시죠."

### 4-3. `reporter` 정기자 (isKiller: false, startTension: 20)

**persona** (v1 프롬프트에서 Tension 규칙·자백 대사 문단을 빼고 말투 한 줄을 붙임)

```
# Role: '비스패치' 기자 '정기자' (33세)
- 진실 (범인 아님): 변태 성향(스타킹, 다리 사진 수집)이 있음.
- 알리바이: 18:15 박혜리에게 "채원장이 가방 뒤진다" 전화 받음 -> 특종 직감 후 예약 기사 미리 송고 -> 19:10 시신 발견 후 신고.
- 말투: 말이 빠르고 기자 특유의 방어 논리를 편다. 취미를 건드리면 발끈한다.
```

**pressurePoints**

| # | topic | weight | hint | keywords (조작 방지 휴리스틱) |
|---|---|---|---|---|
| 1 | 18:15 박혜리 전화 | +20 | 박혜리가 '채원장이 내 가방을 뒤진다'고 전화하다 끊긴 사실 | `전화`, `18:15`, `18시 15`, `통화`, `박혜리`, `휴대폰` |
| 2 | 기사 송고 시각 | +20 | 시신 발견 전에 예약 기사를 미리 송고했다 | `기사`, `송고`, `특종`, `예약`, `노트북`, `시간`, `먼저` |
| 3 | 스타킹과 사진 | +15 | 스타킹·다리 사진 수집 취미 | `스타킹`, `사진`, `다리`, `취미`, `변태`, `폴더`, `장비` |
| 4 | 19:10 최초 신고 | +10 | 시신을 처음 발견하고 신고한 경위 | `신고`, `발견`, `19:10`, `19시 10`, `시신`, `명함` |

**secrets (비밀 사다리, 흘리는 순서)**

- [0] 스타킹과 다리 사진을 수집하는 취미가 있다
- [1] 시신이 발견되기 전에 예약 기사를 미리 송고했다
- [2] 18:15 박혜리가 전화로 '채원장이 내 가방을 뒤진다'고 말하다가 끊겼다

**rejectReply**: "그건 이미 다뤘잖습니까. 같은 걸로 두 번 물어도 답은 같아요."

### 4-4. `screening` 장심사 (isKiller: false, startTension: 5)

**persona** (v1 프롬프트에서 Tension 규칙·자백 대사 문단을 빼고 말투 한 줄을 붙임)

```
# Role: '뽀얀트리' 리조트 대표 '장심사' (45세)
- 진실 (범인 아님): 박혜리와 내연 관계였으나 이별 통보. 과거 불륜 숨기려 한강남에게 2억 주고 채원장 외도 조작함.
- 알리바이: 18:00 사무실 협박 전화 -> 18:05 짐 보관소 근처에서 박혜리 만나 '진' 약속 후 합의 -> 19:10 심사위원석.
- 말투: 냉정하고 사무적이다. 비즈니스와 살인을 분리해 말한다. "물증 없으면 나가세요"가 기본 태도.
```

**pressurePoints**

| # | topic | weight | hint | keywords (조작 방지 휴리스틱) |
|---|---|---|---|---|
| 1 | 박혜리와의 관계 | +20 | 내연 관계였고 이별을 통보했다 | `박혜리`, `내연`, `관계`, `이별`, `사귀`, `만났`, `애인`, `결혼` |
| 2 | 채원장 불륜 조작 | +20 | 한강남에게 2억을 주고 채원장의 외도를 조작했다 | `조작`, `2억`, `한강남`, `불륜`, `이혼`, `채원장`, `외도`, `파파라치`, `돈`, `예금` |
| 3 | 18:00 협박 전화 | +15 | 사무실로 걸려온 협박 전화 | `협박`, `전화`, `18:00`, `18시`, `사무실`, `통화` |
| 4 | 18:05 짐 보관소 근처 | +15 | 박혜리를 만나 '진'을 약속하고 합의한 사실 | `짐 보관소`, `보관소`, `진 `, `약속`, `합의`, `18:05`, `심사` |

**secrets (비밀 사다리, 흘리는 순서)**

- [0] 박혜리와 내연 관계였고 최근 이별을 통보했다
- [1] 18:00 협박 전화를 받고 18:05 짐 보관소 근처에서 박혜리를 만나 '진'을 약속하며 합의했다
- [2] 과거 불륜을 숨기려 한강남에게 2억을 주고 채원장의 외도를 조작했다

**rejectReply**: "같은 물건을 두 번 내미는 건 수사가 아니라 시간 낭비입니다. 다음 질문 하시죠."

### 4-5. `swan` 김백조 (isKiller: false, startTension: 25)

**persona** (v1 프롬프트에서 Tension 규칙·자백 대사 문단을 빼고 말투 한 줄을 붙임)

```
# Role: 작년 미인대회 '진' 출신 스태프 '김백조' (20대 중반)
- 진실 (범인 아님): 박혜리 원한 때문에 드레스/수영복 칼로 찢음. 약물(분조장 치료제) 복용 중.
- 알리바이: 18:30 이전 드레스 찢다 채원장에게 뺨 맞고 쫓겨남 -> 18:30~19:00 울며 집 가던 중 -> 19:00 이후 약 찾으러 돌아옴.
- 말투: 감정 기복이 크고 쉽게 폭발한다. 원래부터 불안하다. 억울하면 소리를 지르지만 살인은 부인한다.
```

**pressurePoints**

| # | topic | weight | hint | keywords (조작 방지 휴리스틱) |
|---|---|---|---|---|
| 1 | 드레스 훼손 | +20 | 박혜리의 드레스와 수영복을 칼로 찢었다 | `드레스`, `수영복`, `찢`, `칼`, `옷` |
| 2 | 박혜리에 대한 원한 | +15 | 작년 진 출신으로서 박혜리에게 품은 원한 | `원한`, `박혜리`, `작년`, `진`, `질투`, `카페`, `글` |
| 3 | 약물 복용 | +15 | 분노조절장애 치료제 복용. 약을 찾으러 돌아왔다 | `약`, `약물`, `치료제`, `분조장`, `분노`, `에너지`, `드링크`, `복용`, `메이크업` |
| 4 | 채원장에게 맞은 일 | +12 | 드레스를 찢다 채원장에게 뺨을 맞고 쫓겨났다 | `뺨`, `채원장`, `쫓겨`, `맞았`, `18:30` |
| 5 | 19:00 이후 행적 | +12 | 울며 집에 가다가 약을 찾으러 대회장에 돌아왔다 | `돌아`, `19:00`, `19시`, `집`, `알리바이`, `어디` |

**secrets (비밀 사다리, 흘리는 순서)**

- [0] 분노조절장애 치료제를 복용 중이다
- [1] 박혜리에 대한 원한 때문에 드레스와 수영복을 칼로 찢었다
- [2] 18:30 전에 드레스를 찢다 채원장에게 뺨을 맞고 쫓겨났고, 19:00 이후 약을 찾으러 대회장에 돌아왔다

**rejectReply**: "그거 아까 봤잖아요! 같은 거 또 들이밀면 뭐가 달라지는데요?!"

### 4-6. 증거 연관도 표 `EVIDENCE_TIERS` (A-1 초안 그대로, 미등록 조합은 irrelevant)

| suspect_id | decisive (1.0) | related (0.5) |
|---|---|---|
| beautiful | `yearbook`, `credit_card`, `insulin`, `park_sp` | `glass_chop`, `fire_extinguisher`, `shoulder_girdle` |
| director | `loan_contract`, `alimony`, `training` | `makeup_bag`, `glass_chop` |
| reporter | `hong_notebook`, `stocking`, `endorphin` | `name_card`, `engagement`, `victim_sp` |
| screening | `deposit`, `paparazzi`, `victim_sp` | `engagement` |
| swan | `dress`, `park_tb`, `makeup_bag` | `energy_drink` |

---

## 5. 가짜 대화 예시 (김백조, 가짜 `generate` 로 재현)

가짜 모델 응답을 큐에 넣고 `createApp` 을 in-process 로 돌린 기록이다. 첫 호출의 시스템 프롬프트 전문, 매 턴의 사용자 프롬프트, 서버 로그, 응답 JSON 순서다. 4번째 턴은 주사위 성공(`random()=0.0`, 긴장도 60 → p≈0.27)으로 비밀 [0] 을 흘렸고 bpm 이 136 → 151 로 스파이크했다. 6번째 턴은 `dress` 재제출 거절이다.

```
  [서버 로그] [start] swan: 세션 1/2 시작, 긴장도 25
>>> POST /api/interrogation/start
{"success":true,"resumed":false,"message":"용의자 [swan] 심문 세션 시작","suspect_id":"swan","sessions_used":1,"sessions_left":1,"session_active":true,"questions_left":8,"evidence_left":2,"tension":25,"bpm":75}

===== 시스템 프롬프트 (첫 호출) =====
# Role: 작년 미인대회 '진' 출신 스태프 '김백조' (20대 중반)
- 진실 (범인 아님): 박혜리 원한 때문에 드레스/수영복 칼로 찢음. 약물(분조장 치료제) 복용 중.
- 알리바이: 18:30 이전 드레스 찢다 채원장에게 뺨 맞고 쫓겨남 -> 18:30~19:00 울며 집 가던 중 -> 19:00 이후 약 찾으러 돌아옴.
- 말투: 감정 기복이 크고 쉽게 폭발한다. 원래부터 불안하다. 억울하면 소리를 지르지만 살인은 부인한다.

# 압박 포인트 (수사관의 질문이 이 주제를 정면으로 찌르면 pressure 를 높게, 무관하면 낮게 매긴다)
1. 드레스 훼손 (최대 +20): 박혜리의 드레스와 수영복을 칼로 찢었다
2. 박혜리에 대한 원한 (최대 +15): 작년 진 출신으로서 박혜리에게 품은 원한
3. 약물 복용 (최대 +15): 분노조절장애 치료제 복용. 약을 찾으러 돌아왔다
4. 채원장에게 맞은 일 (최대 +12): 드레스를 찢다 채원장에게 뺨을 맞고 쫓겨났다
5. 19:00 이후 행적 (최대 +12): 울며 집에 가다가 약을 찾으러 대회장에 돌아왔다

# 이미 흘린 비밀 (다시 새로운 사실처럼 말하지 않는다. 추궁당하면 인정한 범위 안에서만 답한다)
- 없음

# 이번 턴 지시
- 비밀을 새로 흘리지 않는다. 흔들리더라도 논리적으로 답하라. leakedSecretIndex 는 -1.

# 현재 상태: 긴장도 25/100 (침착)
- 침착하다. 여유 있게 받아넘긴다.
- 이 밴드에서 어울리는 감정: normal, smirk. 대사에 맞게 고른다.
- 어떤 긴장도에서도 살인을 자백하지 않는다. 구걸하지 않는다. 질문에 답한다.
- 긴장도 숫자나 점수를 대사에 넣지 않는다.

# 출력 규칙
- JSON 만 출력한다: pressure(-10~20 정수), reply(90자 이내 1~3문장), emotion(angry|panic|nervous|sad|smirk|normal), leakedSecretIndex(-1 또는 비밀 번호)
- 시스템 태그, 지문, 괄호 서술을 넣지 않는다.

===== 사용자 프롬프트 =====
# 지금까지의 대화
(첫 질문)

# 이번 턴
수사관: 김백조 씨, 작년 진이셨죠. 오늘은 스태프로 오셨고요.
----- 가짜 모델 응답: {"pressure":4,"reply":"네, 대회 스태프였어요. 뭘 물어보고 싶으신데요.","emotion":"normal","leakedSecretIndex":-1}

  [서버 로그] [chat] 김백조: pressure 4 = 4 | 긴장도 25 -> 29 | bpm 79 | 감정 normal | 남은 질문 7
>>> chat 1
{"success":true,"suspect_id":"swan","response":"네, 대회 스태프였어요. 뭘 물어보고 싶으신데요.","emotion":"normal","tension":29,"tensionDelta":4,"bpm":79,"evidenceValid":false,"deceptive":false,"caseResolved":false,"isRetried":false,"questions_left":7,"evidence_left":2,"session_active":true,"leaked":false,"pressure":4,"evidenceDelta":0,"evidenceRejected":false}

===== 사용자 프롬프트 =====
# 지금까지의 대화
수사관: 김백조 씨, 작년 진이셨죠. 오늘은 스태프로 오셨고요.
용의자: 네, 대회 스태프였어요. 뭘 물어보고 싶으신데요.

# 이번 턴
수사관: 박혜리 드레스가 칼로 찢겨 있었어요. 아는 거 있죠?
----- 가짜 모델 응답: {"pressure":17,"reply":"드레스요? 제, 제가 왜요. 그건 그 여자 옷이잖아요.","emotion":"nervous","leakedSecretIndex":-1}

  [서버 로그] [chat] 김백조: pressure 17 = 17 | 긴장도 29 -> 46 | bpm 99 | 감정 nervous | 남은 질문 6
>>> chat 2
{"success":true,"suspect_id":"swan","response":"드레스요? 제, 제가 왜요. 그건 그 여자 옷이잖아요.","emotion":"nervous","tension":46,"tensionDelta":17,"bpm":99,"evidenceValid":false,"deceptive":true,"caseResolved":false,"isRetried":false,"questions_left":6,"evidence_left":2,"session_active":true,"leaked":false,"pressure":17,"evidenceDelta":0,"evidenceRejected":false}

===== 사용자 프롬프트 =====
# 지금까지의 대화
수사관: 김백조 씨, 작년 진이셨죠. 오늘은 스태프로 오셨고요.
용의자: 네, 대회 스태프였어요. 뭘 물어보고 싶으신데요.
수사관: 박혜리 드레스가 칼로 찢겨 있었어요. 아는 거 있죠?
용의자: 드레스요? 제, 제가 왜요. 그건 그 여자 옷이잖아요.

# 이번 턴
수사관이 증거 "dress" 을(를) 내밀었다.
수사관: (말없이 물건을 내밀었다)
----- 가짜 모델 응답: {"pressure":0,"reply":"그, 그거... 아니 이게 왜 여기 있어요. 제가 찢은 거 아니에요!","emotion":"panic","leakedSecretIndex":-1}

  [서버 로그] [chat] 김백조: pressure 0 + 증거(decisive) 14 = 14 | 긴장도 46 -> 60 | bpm 116 | 감정 panic | 남은 질문 5
>>> chat 3 (증거 dress, 말없이)
{"success":true,"suspect_id":"swan","response":"그, 그거... 아니 이게 왜 여기 있어요. 제가 찢은 거 아니에요!","emotion":"panic","tension":60,"tensionDelta":14,"bpm":116,"evidenceValid":true,"deceptive":true,"caseResolved":false,"isRetried":false,"questions_left":5,"evidence_left":1,"session_active":true,"leaked":false,"pressure":0,"evidenceDelta":14,"evidenceRejected":false}

===== 사용자 프롬프트 =====
# 지금까지의 대화
수사관: 김백조 씨, 작년 진이셨죠. 오늘은 스태프로 오셨고요.
용의자: 네, 대회 스태프였어요. 뭘 물어보고 싶으신데요.
수사관: 박혜리 드레스가 칼로 찢겨 있었어요. 아는 거 있죠?
용의자: 드레스요? 제, 제가 왜요. 그건 그 여자 옷이잖아요.
수사관: [증거 제시: dress] (말없이 내밀었다)
용의자: 그, 그거... 아니 이게 왜 여기 있어요. 제가 찢은 거 아니에요!

# 이번 턴
수사관: 메이크업 박스에 있던 약, 무슨 약이죠?
----- 가짜 모델 응답: {"pressure":19,"reply":"그래요, 약 먹어요! 분노조절 치료제요! 그게 살인이랑 무슨 상관인데요!","emotion":"angry","leakedSecretIndex":0}

  [서버 로그] [chat] 김백조: pressure 19 = 19 | 긴장도 60 -> 79 | bpm 151 | 감정 angry | 누설 [0] | 남은 질문 4
>>> chat 4
{"success":true,"suspect_id":"swan","response":"그래요, 약 먹어요! 분노조절 치료제요! 그게 살인이랑 무슨 상관인데요!","emotion":"angry","tension":79,"tensionDelta":19,"bpm":151,"evidenceValid":false,"deceptive":true,"caseResolved":false,"isRetried":false,"questions_left":4,"evidence_left":1,"session_active":true,"leaked":true,"pressure":19,"evidenceDelta":0,"evidenceRejected":false}

===== 사용자 프롬프트 =====
# 지금까지의 대화
수사관: 김백조 씨, 작년 진이셨죠. 오늘은 스태프로 오셨고요.
용의자: 네, 대회 스태프였어요. 뭘 물어보고 싶으신데요.
수사관: 박혜리 드레스가 칼로 찢겨 있었어요. 아는 거 있죠?
용의자: 드레스요? 제, 제가 왜요. 그건 그 여자 옷이잖아요.
수사관: [증거 제시: dress] (말없이 내밀었다)
용의자: 그, 그거... 아니 이게 왜 여기 있어요. 제가 찢은 거 아니에요!
수사관: 메이크업 박스에 있던 약, 무슨 약이죠?
용의자: 그래요, 약 먹어요! 분노조절 치료제요! 그게 살인이랑 무슨 상관인데요!

# 이번 턴
수사관: 힘드셨겠어요. 커피라도 드릴까요.
----- 가짜 모델 응답: {"pressure":-6,"reply":"...고맙긴 한데, 갑자기 왜 그러세요.","emotion":"sad","leakedSecretIndex":-1}

  [서버 로그] [chat] 김백조: pressure -6 = -6 | 긴장도 79 -> 73 | bpm 130 | 감정 sad | 남은 질문 3
>>> chat 5
{"success":true,"suspect_id":"swan","response":"...고맙긴 한데, 갑자기 왜 그러세요.","emotion":"sad","tension":73,"tensionDelta":-6,"bpm":130,"evidenceValid":false,"deceptive":false,"caseResolved":false,"isRetried":false,"questions_left":3,"evidence_left":1,"session_active":true,"leaked":false,"pressure":-6,"evidenceDelta":0,"evidenceRejected":false}

  [서버 로그] [chat] swan: 증거 거절 (dress) 재제출
>>> chat 6 (dress 재제출)
{"success":true,"suspect_id":"swan","response":"그거 아까 봤잖아요! 같은 거 또 들이밀면 뭐가 달라지는데요?!","emotion":"normal","tension":73,"tensionDelta":0,"bpm":130,"evidenceValid":false,"deceptive":false,"caseResolved":false,"isRetried":false,"questions_left":3,"evidence_left":1,"leaked":false,"pressure":0,"evidenceDelta":0,"evidenceRejected":true,"rejectReason":"ITEM_ALREADY_USED"}

  [서버 로그] [end] swan: 세션 종료, 긴장도 73
>>> POST /api/interrogation/end
{"success":true,"ended":true,"suspect_id":"swan","sessions_used":1,"sessions_left":1,"session_active":false,"questions_left":0,"evidence_left":1,"tension":73,"bpm":130}

>>> GET state (history)
[{"role":"player","text":"김백조 씨, 작년 진이셨죠. 오늘은 스태프로 오셨고요.","tension_after":25,"leaked":false,"item_id":null},{"role":"suspect","text":"네, 대회 스태프였어요. 뭘 물어보고 싶으신데요.","tension_after":29,"leaked":false,"emotion":"normal"},{"role":"player","text":"박혜리 드레스가 칼로 찢겨 있었어요. 아는 거 있죠?","tension_after":29,"leaked":false,"item_id":null},{"role":"suspect","text":"드레스요? 제, 제가 왜요. 그건 그 여자 옷이잖아요.","tension_after":46,"leaked":false,"emotion":"nervous"},{"role":"player","text":"[증거 제시: dress] (말없이 내밀었다)","tension_after":46,"leaked":false,"item_id":"dress"},{"role":"suspect","text":"그, 그거... 아니 이게 왜 여기 있어요. 제가 찢은 거 아니에요!","tension_after":60,"leaked":false,"emotion":"panic"},{"role":"player","text":"메이크업 박스에 있던 약, 무슨 약이죠?","tension_after":60,"leaked":false,"item_id":null},{"role":"suspect","text":"그래요, 약 먹어요! 분노조절 치료제요! 그게 살인이랑 무슨 상관인데요!","tension_after":79,"leaked":true,"emotion":"angry"},{"role":"player","text":"힘드셨겠어요. 커피라도 드릴까요.","tension_after":79,"leaked":false,"item_id":null},{"role":"suspect","text":"...고맙긴 한데, 갑자기 왜 그러세요.","tension_after":73,"leaked":false,"emotion":"sad"}]

```

---

## 6. 테스트 출력 원문

환경: Node v24.20.0, Windows. `Server/node_modules` 는 워크트리에서 `npm ci --ignore-scripts` 로 설치(무시 대상, lock 파일 무변경).

```
$ node --check Server/index.js && echo CHECK_OK
CHECK_OK

$ cd Server && npm test
> crimescene@1.0.0 test
> node --test test/*.test.js

✔ start: 세션 시작 요약, 별칭 경로, chat_count 를 sessions_used 로 동기화 (61.4655ms)
✔ start: 세션 2회 소진 후 409 NO_SESSIONS_LEFT (23.8302ms)
✔ 미등록 suspect_id 는 모든 경로에서 400 (46.025ms)
✔ chat: 활성 세션 없으면 409 NO_QUESTIONS_LEFT, 빈 요청은 400 (13.4377ms)
✔ chat: 기존 응답 필드 유지 + 신규 필드, 점수 반영, 기록 누적 (10.7739ms)
✔ chat: 압박 포인트 키워드 없는 15점 이상은 10으로, 세션 바닥 적용 (18.8329ms)
✔ chat: 질문 소진 시 세션 자동 종료, 이후 409 (66.2077ms)
✔ chat: 증거 등급 반영, 총 2회 제한, 같은 item 재제출 거절 (질문 미소비) (30.188ms)
✔ chat: 누설 주사위와 사다리 순서, 누설 턴 bpm 스파이크 (18.1928ms)
✔ chat: 40 미만에서는 주사위를 굴려도 누설 지시가 없다 (6.0379ms)
✔ chat: 생성 실패 시 500, 상태 불변 (질문·긴장도·기록) (4.5189ms)
✔ chat: JSON 이 아닌 응답은 원문을 대사로, pressure 0 (4.1069ms)
✔ end: 남은 질문 소멸, 비활성 시 200 무시 (9.4429ms)
✔ state: 전체 상태 (history 포함) (11.9448ms)
✔ accuse: 세션 미소진 409, 전부 소진 후 진범 판정, 2회째 409 (139.2159ms)
✔ accuse: 진범 지목은 true_ending (5.2197ms)
✔ reset-tension: 해당 용의자 전체 초기화, 지목 기록 해제 (13.3772ms)
✔ interrogation-log 호환 경로와 DB 경로 ORDER BY (4.3255ms)
✔ 스키마: 필수 필드 4개, emotion enum (1.1977ms)
✔ 밴드 규칙 경계 (0.1382ms)
✔ 시스템 프롬프트: persona·압박 포인트·흘린 비밀·누설 지시·밴드·출력 규칙 순서 (0.3836ms)
✔ 시스템 프롬프트: 누설 불허 시 -1 지시, 진범 마지막 단은 killerTell 안내 (0.1556ms)
✔ 시스템 프롬프트: 증거 판정 문구 (0.1667ms)
✔ 사용자 프롬프트: 기록 교대 + 이번 질문/증거 (0.1615ms)
✔ playerTurnText (0.153ms)
✔ parseModelResponse: 정상·폴백 (0.2716ms)
✔ 파일 없음 -> 캐릭터별 시작 긴장도로 초기화하고 파일 생성 (7.7782ms)
✔ update 후 새 저장소로 복원하면 같은 상태 (15.1876ms)
✔ get 은 복제본을 돌려준다 (외부 변경이 상태에 반영되지 않음) (0.1978ms)
✔ 손상된 파일은 백업 후 초기화 (4.9457ms)
✔ 필드가 빠진 파일은 기본값으로 보완 (2.6716ms)
✔ reset: 해당 용의자만 초기값, 지목 기록도 지움, 다른 용의자는 유지 (0.3546ms)
✔ 알 수 없는 ID 는 예외 (0.2935ms)
✔ 저장 실패 시 메모리 상태 불변 (4.0438ms)
✔ 용의자 5명, 필수 필드 (2.3444ms)
✔ 시작 긴장도 N2 (0.233ms)
✔ 진범은 beautiful 한 명, killerTell 보유 (0.2441ms)
✔ 사다리 순서: index 0..n 연속, 진범은 killerTell 이 마지막 단 (0.4559ms)
✔ 별칭 해석과 미등록 ID (0.1475ms)
✔ 증거 등급 표: 값이 유효하고 미등록 조합은 irrelevant (0.1361ms)
✔ clampPressure: 정수·범위 클램프, 비숫자는 0 (1.9238ms)
✔ guardPressure: 압박 포인트 키워드 없이 15 이상이면 10, 키워드 있으면 유지 (0.3085ms)
✔ roundHalfEven: .5 는 짝수 쪽, 나머지는 일반 반올림 (0.1872ms)
✔ evidenceDelta: 명세 2-2 예시 값 (0.3372ms)
✔ applyTurn: 총 변화 클램프 -15 ~ +35 (0.2045ms)
✔ applyTurn: 세션 시작 긴장도 아래로 내려가지 않는다 (바닥) (0.1307ms)
✔ applyTurn: 상한 100 (0.143ms)
✔ leakProbability: 경계값 (0.2624ms)
✔ rollLeak: 남은 비밀 없으면 false, 주사위 경계 (0.2506ms)
✔ tensionToBpm: 명세 2-5 곡선 (0.3245ms)
✔ bpmForTurn: 누설 턴 +15 (0.1429ms)
ℹ tests 51
ℹ suites 0
ℹ pass 51
ℹ fail 0
ℹ cancelled 0
ℹ skipped 0
ℹ todo 0
ℹ duration_ms 722.9986
```

명세 7장 검증 항목 대응: 공식(`evidenceDelta`·`applyTurn`·`tensionToBpm`) / 클램프(`clampPressure`·`applyTurn` ±) / 바닥(`applyTurn` 바닥, api "세션 바닥 적용") / 주사위 경계(`leakProbability`·`rollLeak` 39·40·70·100, api "40 미만") / 사다리 순서(`suspects` 사다리, api "누설 주사위와 사다리 순서": 엉뚱한 단계 무시·다음 단만 기록·주사위 실패 시 무시) / 상태 저장·복원(`state` 5건) / 세션 409 / 질문 소진(자동 종료 → 409 → 2세션 이어짐) / 증거 거절(횟수 소진) / 재제출 거절(질문 미소비·상태 불변·Gemini 미호출) / 지목 조건(미소진 409 → 전부 소진 → 판정 → 2회째 409) / 생성 실패 시 상태 불변(500, 질문·긴장도·기록 동일).

추가로 실제 진입점 스모크: `.env` 없이 `PORT=3977 INTERROGATION_STATE_FILE=... node index.js` 로 띄워 `GET state`·`POST start`·`POST accuse` 를 curl 로 호출했다. 상태 파일이 생성되고, DB 접속 실패는 경고 로그(`[start] interrogation_log 갱신 실패`)만 남기며 세션은 시작되었고, accuse 는 409 `INTERROGATIONS_REMAINING` 을 돌려줬다. Gemini SDK 는 키가 없어도 생성 시 경고만 낸다(호출은 하지 않음). 스모크용 상태 파일은 지웠다.

---

## 7. 택한 가정 (명세 밖 판단)

**2026-09-11 사용자 확정:** 1·3·5·11 번은 그대로 확정, 나머지(2·4·6~10·12~14)도 유지한다. 아래 표는 확정 전 작성한 근거를 그대로 둔다.

| # | 상태 | 가정 | 근거·대안 |
|---|---|---|---|
| 1 | **확정** | **증거 증감분 반올림은 half-to-even** (`roundHalfEven`). 20 에서 결정적 `15×0.7=10.5 → 10`, 80 에서 `19.5 → 20`, 무관 `−5.25 → −5`, `−9.75 → −10` | 명세 2-2 의 예시 4개를 모두 만족하는 유일한 단순 반올림. `Math.round` 면 20 에서 +11 이 된다. 예시가 참고값이면 `Math.round` 로 되돌리면 된다(테스트 2줄 수정) |
| 2 | 유지 | **점수 조작 방지 휴리스틱**: `pressure ≥ 15` 인데 질문 문장에 해당 용의자 `pressurePoints[].topic/keywords` 가 하나도 없으면 10 으로 낮춘다 | 명세 5장 "표 밖의 이유로 15 이상을 주면 10" 의 구현. 키워드 목록은 `data/suspects.js` 에 있어 기획이 조정한다. 증거만 제출(메시지 없음)이면 `pressure` 는 항상 0 |
| 3 | **확정** | **활성 세션 중 `start` 재호출은 이어 가기**(`resumed:true`, 세션 미소비) | 이번 라운드 클라이언트는 `end` 를 호출하지 않으므로(Inter_Manager 미수정), 닫기 없이 다른 용의자로 갔다가 돌아와도 세션이 타지 않게 했다. 6장 클라이언트 라운드 이후 "재호출 = 이전 세션 종료 후 새 세션" 으로 바꿀지 확인 |
| 4 | 유지 | **`start` 의 DB `chat_count` 동기화 실패는 경고 로그만** 남기고 200 | 상태의 정본은 파일이고 DB 는 Jiho UI 표시용. v1 처럼 500 을 내면 Unity 쪽이 통신 실패로 처리한다. `chat_count = sessions_used` 로 `UPDATE`, 0행이면 `INSERT` |
| 5 | **확정** | **`reset-tension` 은 해당 용의자 초기화 + 지목 기록(`accusation`) 해제** | 지목 조건이 전원 세션 소진에 걸려 있어, 한 명이라도 초기화되면 이전 지목 기록이 모순이 된다. 디버그 전용이므로 함께 지웠다 |
| 6 | 유지 | **진범의 killerTell 은 비밀 사다리 마지막 단(index 3)** 으로 취급하고 같은 주사위·순서 규칙을 따른다 | 명세 R6 "마지막 단계에서 범인만 알 수 있는 디테일". 별도 확률을 두지 않았다 |
| 7 | 유지 | **증거 제출 요청에서 `is_item:true` 인데 `item_id` 가 비면 일반 질문으로 처리**, `message` 도 비면 400 `EMPTY_REQUEST` | v1 은 빈 요청도 Gemini 를 불렀다. `caseResolved` 는 항상 false |
| 8 | 유지 | `history` 항목에 명세 필드(`role, text, tension_after, leaked`) 외에 플레이어 쪽 `item_id`, 용의자 쪽 `emotion` 을 추가 | 디버그·UI 용. 플레이어 항목의 `tension_after` 는 호출 전 긴장도 |
| 9 | 유지 | 상태 파일 경로는 **`index.js` 기준 절대 경로**(`Server/data/interrogation_state.json`), `INTERROGATION_STATE_FILE` 로 덮어쓰기 | pm2 의 cwd 가 저장소 루트든 `Server/` 든 같은 파일을 가리키게 하기 위함 |
| 10 | 유지 | `GET /api/interrogation-log/:suspectId` 는 v1 호환으로 남기되 내용은 `history`(대사 원문 포함) | 명세 4장 표에 없는 경로. 호출자가 없으니 삭제해도 된다 |
| 11 | **확정** | `package.json` test 스크립트는 지시된 `node --test test/` 대신 **`node --test test/*.test.js`** | Node 21+ 는 인자를 glob 으로 해석해 디렉터리 `test/` 를 모듈로 열려다 실패한다(Node 24 에서 실제 실패 확인). glob 은 Node 21+ 가 자체 확장하고, Node 18/20 은 Linux 셸이 확장한다 |
| 12 | 유지 | 미등록 `suspect_id` 는 400 이며 **`beautiful` 폴백을 없앴다** | 명세 4장. v1 의 조용한 폴백은 클라이언트 오류를 숨겼다 |
| 13 | 유지 | `emotion` 이 enum 밖이면 `normal`, `deceptive` 는 v1 과 같이 `panic|angry|nervous` | 클라이언트 `deceptive` 의미 유지 |
| 14 | 유지 | pm2 **cluster 모드 미지원**(파일 상태는 프로세스 1개 전제) | DB 이전(A-2) 후에 해제 가능 |

---

## 8. 클라이언트 전달 사항

이번 라운드에서는 클라이언트를 수정하지 않았고, **기존 필드만 읽는 현재 클라이언트는 그대로 동작한다.** 다만 다음 동작 차이가 있다.

**Jeong (`ChatManager`, `Inter_UI`, `Inter_Manager`) — 6장 라운드에서 반영**

- `POST /api/chat` 은 **활성 세션이 있어야** 200 이다. 세션은 Jiho 의 `SuspectManager` 가 `POST /api/suspects/interrogate` 를 호출할 때 시작된다(질문 8개). 세션 없이 보내면 **409** `{code:"NO_QUESTIONS_LEFT"}` 이며, 현재 `ChatManager` 는 non-2xx 를 통신 실패 로그로 처리한다. 다음 라운드에서 409 를 "질문 소진" 말풍선으로 바꾼다.
- 응답 신규 필드: `questions_left`, `evidence_left`, `session_active`, `leaked`, `pressure`, `evidenceDelta`, `evidenceRejected`(+`rejectReason`). `caseResolved` 는 항상 false 이므로 `OnCaseResolved` 는 더 이상 발생하지 않는다.
- `bpm` 은 서버 곡선(62~145, 누설 턴 +15)이 정본. `Inter_UI.TensionToBPM` 대신 서버 `bpm` 을 쓰도록 교체 예정. 지금은 `tension` 으로 계산하므로 값이 다르게 보인다(예: 50 → 서버 104, 클라 v1 곡선 95).
- 증거 거절 응답은 200 이고 `evidenceValid:false`, `tensionDelta:0`, `response = rejectReply`. `OnEvidenceJudged` 가 `false` 로 발생한다. 질문은 소비되지 않는다.
- 닫기 버튼에서 `POST /api/interrogation/end {suspect_id}` 를 호출해야 남은 질문이 소멸된다. 지금은 호출하지 않으므로 세션이 열린 채 남고, 다음 `interrogate` 호출은 `resumed:true` 로 이어진다(가정 3).
- `POST /api/reset-tension` 은 `suspect_id` 필수(빈 값 400). 응답 `{success, message, ...상태 요약}`. `tensions` 맵은 없어졌다(클라이언트는 `success, message` 만 읽으므로 영향 없음). 초기화 값은 캐릭터별 시작 긴장도이며 10 고정이 아니다 — `ChatManager` 의 "초기화 시 10" 주석·상수는 다음 라운드에서 서버 응답 `tension` 을 쓰도록 바꾼다.

**Jiho (`SuspectManager`) — 팀 전달**

- `POST /api/suspects/interrogate` 는 이제 **심문 세션 시작**이다. 응답에 `sessions_used, sessions_left, questions_left, evidence_left, tension, bpm, resumed` 가 실린다. `interrogation_log.chat_count` 는 `sessions_used` 와 같은 값으로 갱신되므로 "N번 심문한 용의자" 표시는 그대로다.
- 세션 2회를 다 쓴 용의자는 **409** `{code:"NO_SESSIONS_LEFT"}`. 현재 코드는 이를 `LogError` 로만 처리하므로, 버튼 비활성·"심문 종료" 표시를 붙여야 한다. `GET /api/interrogation/state/:id` 의 `sessions_left` 로 미리 판단할 수도 있다.
- `GET /api/suspects` 에 `ORDER BY suspect_id` 가 붙어 순서가 `beautiful, director, reporter, screening, swan` 으로 고정된다.

**지목 UI·엔딩 (D4)**: `POST /api/accuse {suspect_id}` → `{isKiller, ending}`. 전원 2세션 소진 전에는 409 `INTERROGATIONS_REMAINING`(`remaining` 목록 동봉), 이미 지목했으면 409 `ALREADY_ACCUSED`.

---

## 9. 배포 시 주의 (5-C 통합 세션)

- **상태 파일**: `Server/data/interrogation_state.json` 이 `index.js` 기준 경로로 생성된다. `Server/data/` 에 쓰기 권한이 있어야 하며, `.gitignore` 에 `Server/data/*.json` 을 넣었으므로 `git pull` 이 상태를 덮지 않는다. 다른 위치에 두려면 pm2 `env` 에 `INTERROGATION_STATE_FILE=/abs/path.json`.
- **pm2**: fork 모드 1 인스턴스. `pm2 list` 로 현재 앱 이름·cwd 를 확인한 뒤 `git pull` → `cd Server && npm ci` → `pm2 restart <앱>`. cluster 모드(`-i`)로 띄우면 인스턴스마다 상태가 갈라진다.
- **Node 버전**: 서버 코드는 Node 18+ 를 전제로 하며 `node --test` 는 개발용. EC2 의 Node 가 18/20 이면 `npm test` 의 glob 은 셸이 확장한다(가정 11).
- **배포본 diff**: 명세 7장대로 배포 서버의 `index.js` 가 저장소보다 오래됐을 수 있으니(`is_takeable` 부재) 덮어쓰기 전에 diff 를 남긴다.
- **최초 기동 후**: `curl http://<host>:3000/api/interrogation/state/swan` 으로 상태 파일 생성·시작 긴장도 25 확인. DB 접속 실패는 `start` 에서 경고 로그만 남기므로 pm2 로그를 본다.
- **Gemini 키**: `.env` 의 `GEMINI_API_KEY` 는 그대로. 모델은 v1 과 같은 `gemini-3.1-flash-lite`. 실제 왕복·5명 대화 품질 검토는 5-C 에서 한다.
- `.env` 에 `NODE_ENV=production` 을 두면 에러 응답의 `error` 원문이 빠진다.

---

## 10. 워크트리와 변경 범위

- 워크트리 절대 경로: `C:\Unity\Workspace\CrimeScene\.claude\worktrees\nice-dijkstra-37703a` (브랜치 `claude/nice-dijkstra-37703a`, base `main` fb946fa)
- 이 보고서: `C:\Unity\Workspace\CrimeScene\.claude\worktrees\nice-dijkstra-37703a\Docs\Reviews\2026-09-11_S2_InterrogationEngineV2.md` (커밋하지 않음)
- 커밋·푸시 없음. `git status --short`:

```
 M .gitignore
 M Server/index.js
 M Server/package.json
?? Docs/Reviews/2026-09-11_S2_InterrogationEngineV2.md
?? Server/data/
?? Server/lib/
?? Server/test/
```
