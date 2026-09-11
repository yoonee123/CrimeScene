# 명세: 심문 엔진 v2 (Interrogation_Engine_v2)

- 작성: `[브레인] CrimeScene` 세션, 2026-09-11
- 상태: **확정 (2026-09-11).** 규칙 9개·확인 사항 8개·디벨롭 제안 7개를 사용자가 확정했고, 수치 N1~N6 은 기본값대로 진행하기로 했다 (`100_game_design.md` 5장이 확정본). 수치는 전부 상수로 두어 나중에 조정 가능하게 한다. 배포는 **pm2**.
- 대체: `Round5_ServerTensionRules.md` 초안은 **폐기** (질문 상한·고정 +20 전제가 이 규칙과 어긋남).
- 담당: 서버(`Server/`)는 정서윤. 클라이언트 Jeong 폴더는 정서윤. Jiho(`SuspectManager`)·엔딩 연출은 팀 전달.
- 공통 규칙은 `C:\Unity\Workspace\CrimeScene\CLAUDE.md`.

---

## 0. 한 장 요약

플레이어는 용의자마다 **심문 세션 2회**를 갖고, 세션마다 **질문 N회**를 쓴다. 질문은 용의자별 **압박 포인트**와 대조해 −10~+20 으로 긴장도를 움직이고(무관하면 내려감), **증거**는 연관도 등급 × 현재 긴장도로 질문을 보조한다(용의자당 2회, 같은 아이템 재제출 불가). 긴장도가 오르면 서버가 **주사위**를 굴려 용의자의 **비밀 사다리**에서 다음 비밀을 대화 맥락에 맞게 흘리게 한다. 100 에 닿아도 이벤트는 없고 대화는 끝까지 논리적이다. 서버는 **전체 대화 기록**을 갖고 한 번의 LLM 호출로 `{점수, 대사, 감정, 흘린 비밀}` 을 받는다. 긴장도는 JSON 으로만 오가고 화면에는 **심박수**로만 드러난다. 심문을 모두 쓴 뒤 **지목 1회**로 엔딩이 갈린다.

---

## 1. 규칙 (확정)

| # | 규칙 | 출처 |
|---|---|---|
| R1 | 용의자당 심문 세션 2회. 세션 = 심문 버튼 → 닫기 버튼(또는 질문 소진). 세션 간 긴장도·대화·비밀 상태는 **이어진다** | 사용자 규칙 1, 확인 1·3 |
| R2 | 세션마다 질문 N회 (⚠N1: **8**). 질문·증거 제출 모두 1회로 센다. 0 이 되면 세션이 자동 종료된다 | 규칙 1, 확인 2 |
| R3 | 긴장도 0~100, 용의자별 독립, 시작값은 캐릭터별 (⚠N2 표). 서버가 영속화한다 | 규칙 2, 확인 8 |
| R4 | 질문 점수는 용의자별 압박 포인트와 대조해 **−10 ~ +20**. 예리하면 크게 오르고, 무관하면 내려간다. 한 세션 안에서는 **세션 시작 긴장도 아래로 내려가지 않는다** | 규칙 3, 확인 4 |
| R5 | 증거는 용의자당 **총 2회**(세션 합산). 같은 `item_id` 는 한 번만. 연관도 등급(결정적/관련/무관)과 현재 긴장도로 증가·감소분을 계산해 질문 점수에 **더한다** (2-2 공식) | 규칙 4, 확인 1·5 |
| R6 | 긴장도가 높을수록 실수(더듬기·모순)와 **비밀 누설** 확률이 오른다. 누설은 서버 주사위 + 비밀 사다리(용의자별 단계)로 관리하고, 흘린 비밀은 반복하지 않는다. 진범은 자백하지 않고 마지막 단계에서 "범인만 알 수 있는 디테일"을 흘린다 | 규칙 5·8·9, 제안 2 |
| R7 | 긴장도 100 에 특별 이벤트 없음. 어떤 긴장도에서도 대화는 질문에 논리적으로 답한다. "자백·구걸 모드" 강제와 emotion 강제는 폐지 | 규칙 8·9 |
| R8 | 심박수는 실제 범위(안정 60~75, 긴장 90~110, 공황 130~150)에 맞춘 곡선으로 긴장도를 반영하고, 비밀을 흘린 턴은 일시 스파이크 | 규칙 6, 제안 6 |
| R9 | 긴장도·점수는 JSON 으로만 오간다. 채팅창에 수치를 출력하지 않는다. 개발 빌드 전용 오버레이·버튼은 허용 | 규칙 7, 제안 7 |
| R10 | 지목은 1회. **모든 용의자의 세션 2회를 다 쓴 뒤**에만 가능 (⚠N3). 진범 여부로 엔딩 연출이 갈린다 (연출은 별도 기획) | 확인 7 |
| R11 | 서버는 용의자별 **전체 대화 기록**을 보관하고 매 호출에 프롬프트로 넣는다 (상한 2×N 턴이라 유한) | 규칙 9, 제안 3 |
| R12 | 분석과 대사는 **LLM 1회 호출**로 받는다. 점수 클램프·주사위·상태 변경은 서버가 쥔다 | 제안 5 |

### 수치 (확정 기본값, 상수로 구현)

| # | 항목 | 제안 |
|---|---|---|
| N1 | 세션당 질문 수 `QUESTIONS_PER_SESSION` | 8 |
| N2 | 시작 긴장도 | beautiful 10 · director 15 · reporter 20 · screening 5 · swan 25 (성격 반영: 김백조는 원래 불안, 장심사는 냉정) |
| N3 | 지목 조건 | 5명 × 2세션 = 10세션 전부 소진. 너무 길면 "전원 1회 이상" 으로 완화 |
| N4 | 증거 기본값·계수 | 기본 15, 결정적 1.0 / 관련 0.5 / 무관 −0.5 |
| N5 | 누설 확률 | 2-3 공식의 계수 0.8, 시작 구간 40 |
| N6 | 한 턴 총 변화 클램프 | −15 ~ +35 |

---

## 2. 긴장도 공식

### 2-1. 질문

- LLM 이 압박 포인트 표(3-2)와 대조해 `pressure` ∈ [−10, 20] 정수를 낸다. 서버가 정수·범위로 클램프. 실패 시 폴백 0.
- 기준: 압박 포인트 정면 타격 +15~20, 관련 주제 +6~14, 평범한 질문 +1~5, 무관·우호적 −3~−10.

### 2-2. 증거 (질문에 더함)

```
tier ∈ { decisive: 1.0, related: 0.5, irrelevant: -0.5 }        (⚠N4)
evidenceDelta = round( tier × 15 × (0.5 + tension_before / 100) )
```

- 긴장도 20 에서 결정적 증거 +10, 80 에서 +20. 무관은 20 에서 −5, 80 에서 −10 ("여유를 되찾음").
- 연관도 표는 D2(DB 담당 협의) 확정 전까지 **서버 상수** `EVIDENCE_TIERS[suspectId][itemId]` 로 두고, 표에 없는 조합은 `irrelevant`. 초안 표는 `100_game_design.md` 4.3 의 제안 열을 기준으로 S2 가 작성하고 보고서에 남긴다.
- 증거만 제출(메시지 없음)도 허용: `pressure = 0` 으로 두고 증거분만 적용, 프롬프트에는 "말없이 물건을 내밀었다".

### 2-3. 적용

```
delta  = clamp(pressure + evidenceDelta, -15, +35)                  (⚠N6)
floor  = sessionStartTension
next   = clamp(tension + delta, floor, 100)
```

### 2-4. 누설 주사위 (호출 **전에** 현재 긴장도로 굴린다)

```
p = 0                              (tension < 40)
p = 0.8 × (tension - 40) / 60      (40 ≤ tension ≤ 100)           (⚠N5)
leakAllowed = random() < p  &&  남은 비밀이 있음
```

- `leakAllowed` 면 프롬프트에 "이번 답변에서 다음 비밀(<내용>)을 **질문 주제와 연결해** 무심코 흘려라. 직접 자백은 금지" 를 넣는다. 아니면 "흔들리더라도 논리적으로 답하라" 만.
- LLM 응답의 `leakedSecretIndex` 가 다음 단계와 같을 때만 상태에 기록한다 (모델이 임의 단계를 흘렸다고 해도 무시).

### 2-5. 심박수

```
bpm(t) = 62 + 83 × smoothstep(t/100)    → 0:62, 25:~75, 50:~103, 75:~132, 100:145
누설 턴: +15 (응답 필드 bpm 에만 반영, 저장하지 않음)
```

- 서버 `bpm` 이 정본. 클라이언트 `Inter_UI.TensionToBPM` 은 이후 라운드에서 서버값 사용으로 교체.

---

## 3. 데이터

### 3-1. 용의자 상태 (서버 영속, 파일 → DB)

```js
{
  suspect_id, tension, sessions_used, session_active, questions_left, session_start_tension,
  evidence_left, used_item_ids: [], leaked_secrets: [],       // 사다리 인덱스
  history: [{ role: "player"|"suspect", text, tension_after, leaked }]
}
```

- 1차: `Server/data/interrogation_state.json` (폴더는 `.gitignore` 의 `/ServerData` 를 `Server/data/` 로 정정하거나 새 항목 추가). 2차: DB 테이블 `interrogation_state` (DB 담당 협의 후, `206_server.md` 3장 DDL).
- 기존 `interrogation_log.chat_count` 는 Jiho UI("N번 심문한 용의자")가 읽으므로 `sessions_used` 와 같은 값으로 계속 갱신한다.

### 3-2. 용의자 정의 (`Server/data/suspects.js`, 프롬프트에서 분리)

```js
{
  id, name, isKiller, startTension,
  persona: "...캐릭터 프롬프트 (현재 SUSPECT_PROMPTS 의 prompt 에서 Tension 규칙 문단 제거)...",
  pressurePoints: [ { topic: "18:40 짐 보관소", weight: 20, hint: "가방을 뒤진 사실" }, ... ],
  secrets: [ { index: 0, text: "특종 기사를 미리 송고했다" }, { index: 1, text: "스타킹을 수집한다" }, ... ],  // 흘리는 순서
  killerTell: "범인만 알 수 있는 디테일 (진범만)",
  rejectReply: "증거 제한 초과 시 대사"
}
```

- 압박 포인트·비밀 사다리는 현재 프롬프트의 알리바이·비밀 문장을 구조화한 것. S2 가 5명분을 작성하고 보고서에 전문을 적는다 (사용자가 다듬는다).

---

## 4. API

| 메서드·경로 | 요청 | 응답 | 비고 |
|---|---|---|---|
| `POST /api/interrogation/start` | `{suspect_id}` | 상태 요약 `{sessions_used, questions_left, evidence_left, tension, bpm}` | 세션 시작. `sessions_used ≥ 2` 면 **409** `{code:"NO_SESSIONS_LEFT"}`. 기존 `POST /api/suspects/interrogate` 는 이 동작의 별칭으로 유지 (Jiho 호출부 호환) |
| `POST /api/interrogation/end` | `{suspect_id}` | 상태 요약 | 닫기 버튼. 남은 질문은 소멸. 활성 세션 없으면 200 무시 |
| `POST /api/chat` | 기존 `{suspect_id, message, is_item, item_id}` | 기존 필드 + `questions_left, evidence_left, leaked, pressure, evidenceDelta` | 활성 세션 없거나 `questions_left == 0` 이면 **409** `{code:"NO_QUESTIONS_LEFT"}`. 증거: `evidence_left == 0` 또는 재제출이면 Gemini 없이 `rejectReply` 200 (질문은 소비하지 않음, `evidenceRejected:true`) |
| `GET /api/interrogation/state/:suspect_id` | — | 전체 상태 (history 포함) | UI·디버그 |
| `POST /api/accuse` | `{suspect_id}` | `{isKiller, ending:"true_ending"\|"false_ending"}` | R10 조건 미달이면 409 `{code:"INTERROGATIONS_REMAINING"}`. 1회만, 이후 409 `{code:"ALREADY_ACCUSED"}` |
| `POST /api/reset-tension` | `{suspect_id}` | 200 | **디버그.** 해당 용의자 상태 전체 초기화(세션·증거·비밀·기록). 빈 ID 는 400 |
| 응답 필드 유지 | `success, suspect_id, response, emotion, tension, tensionDelta, bpm, evidenceValid, deceptive, isRetried` | | `caseResolved` 는 **항상 false** 로 남겨 클라이언트 호환 (다음 클라이언트 라운드에서 제거) |

- 미등록 `suspect_id` 는 모든 경로에서 400. 에러 `error` 필드는 production 에서 생략. 429·503 재시도.

---

## 5. LLM 호출 (1회)

- 모델: 현재와 동일. 구조화 출력 스키마:
  ```json
  { "pressure": -10..20, "reply": "≤90자, 1~3문장", "emotion": "angry|panic|nervous|sad|smirk|normal", "leakedSecretIndex": -1|0.. }
  ```
- 시스템 프롬프트 구성: persona → 압박 포인트 표 → 이미 흘린 비밀 목록(반복 금지) → 이번 턴 지시(`leakAllowed` 여부, 증거 판정 결과와 등급) → 긴장도 밴드별 말투·감정 규칙(강제 아님, 밴드 안에서 대사에 맞게 선택) → 출력 규칙.
- 사용자 프롬프트: 전체 대화 기록(플레이어/용의자 교대) + 이번 질문(+증거 설명).
- 밴드 규칙: <40 침착(normal/smirk), 40~69 동요(nervous/sad/angry), 70~89 불안·더듬(nervous/angry/panic), 90+ 극도 불안하지만 **질문에는 답한다**(panic/nervous). 자백·구걸 지시 없음.
- 점수 조작 방지: `pressure` 는 서버가 클램프하고, 압박 포인트 표 밖의 이유로 15 이상을 주면 10 으로 낮춘다 (⚠ 간단 휴리스틱, S2 가정으로 보고).

---

## 6. 클라이언트 영향 (이후 라운드, 이번 서버 라운드에서는 무수정)

| 대상 | 변경 | 담당 |
|---|---|---|
| `ChatManager` | 응답 필드 `questions_left, evidence_left, leaked` 파싱, 409 처리(질문 소진 안내 말풍선), 서버 `bpm` 을 `Inter_UI` 에 전달, `ResetTension` 유지 | Jeong |
| `Inter_UI` | 남은 질문·증거 카운터 표시, 서버 bpm 사용, 누설 턴 스파이크 | Jeong |
| `Inter_Manager` | 닫기 시 `POST /api/interrogation/end`, 세션 시작은 Jiho 호출 그대로 | Jeong |
| `SuspectManager` | `interrogate` 409 시 버튼 비활성·"심문 종료" 표시, 세션 2회 소진 표시 | Jiho (전달) |
| 지목 UI·엔딩 씬 | `POST /api/accuse` 호출, 정답·오답 연출 | 팀 기획 (D4) |
| `Stopwatch` | 세션 타이머로 쓸지는 ⚠ (질문 수 제한이 있으므로 선택) | Sleepyeon |

---

## 7. 라운드 분할 (S2 배포 단위)

| 라운드 | 내용 | 파일 | 검증 |
|---|---|---|---|
| **5-A 엔진 코어** | `lib/tension.js`(2장 공식·주사위·bpm), `data/suspects.js`(3-2, 5명), `lib/state.js`(3-1 파일 영속), `lib/prompt.js`(5장 프롬프트 조립·스키마) | `Server/lib/*`, `Server/data/*`, `Server/test/*` | `node --test`: 공식·클램프·바닥·주사위 경계·사다리 순서·상태 저장/복원 |
| **5-B API** | `index.js` 를 4장 API 로 재구성, `generate` 주입으로 핸들러 테스트, 별칭 유지, `caseResolved:false` | `Server/index.js`, 테스트 | 가짜 `generate` 로 세션 409·질문 소진·증거 거절·지목 조건 |
| 5-C 통합 | 로컬 `.env` 로 실제 Gemini 왕복, 5명 각 세션 1회 대화 로그 검토(논리·누설 품질), **pm2 배포** (EC2 `15.165.65.99`: `git pull` 후 `npm ci`, `pm2 restart <앱>`. 상태 파일 `Server/data/` 는 pm2 cwd 기준 경로로. 배포 전 `pm2 list`·현재 프로세스명 확인). 배포 서버 응답에 `is_takeable` 이 없어 **배포본이 저장소보다 오래됐을 가능성**이 있으니 배포 전에 서버의 `index.js` 와 저장소를 diff 한다 | — | 통합 세션 |
| 6 클라이언트 | 6장 Jeong 항목 | `Assets/Jeong/Scripts` | S2→S3→통합 |
| 7 지목·엔딩 | D4 기획 후 | 팀 | — |

5-A 와 5-B 는 의존하므로 한 S2 세션에서 순서대로 한다. 완료 기준: 변경은 `Server/` 안에서만, `npm test` 통과, 기존 응답 필드 의미 유지(클라이언트가 그대로 동작), 보고서에 5명 압박 포인트·비밀 사다리 전문과 가짜 대화 예시.

---

## 8. 확인 필요 (⚠, S2 배포 전)

- (확정) N1~N6 기본값, 배포 pm2 — 2026-09-11.
- DB 협의 사항은 `Reviews/2026-09-11_DB_Requests.md`. A-1 연관도 표 확정 전까지 서버 상수 표로 운영.
- 압박 포인트·비밀 사다리 5명분은 S2 가 초안을 쓰고 사용자가 다듬는 흐름으로 간다.
