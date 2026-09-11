# 명세: 라운드 5 — 서버 심문 룰 정비 (질문 긴장도 상한, 증거 2회 제한, 판정 일관성) (Round5_ServerTensionRules)

- 작성: `[브레인] CrimeScene` 세션, 2026-09-11
- 상태: **초안 — ⚠ 항목은 사용자 확정 전 제안값.** 확정 결정 2건은 아래 1-1. S2 는 ⚠ 를 임의로 바꾸지 말고 구현 시 택한 가정을 보고서에 적는다.
- 근거: 브레인의 서버 로직 분석 (2026-09-11, 채팅 기록. 요지는 1-2), S3 리뷰 H3·H4·H5·M8 (`Reviews/2026-09-08_S3_main_review.md`).
- 범위: **`Server/` 만 수정한다.** `Server/index.js` 와 신규 `Server/lib/*.js`, `Server/test/*.test.js`, `Server/package.json`(test 스크립트). Unity 클라이언트·DB 스키마·프롬프트 캐릭터 설정은 수정하지 않는다. 서버는 정서윤 담당이다.
- 기준 코드: origin/main `41f2deb` 이후의 `Server/index.js` (라운드 4 까지 서버 변경 없음).
- 공통 규칙은 `C:\Unity\Workspace\CrimeScene\CLAUDE.md`. 커밋 메시지 접두어는 `[Fix]`.

---

## 1. 결정 사항

### 1-1. 확정 (사용자, 2026-09-11)

| # | 결정 |
|---|---|
| D1 | **질문만으로 올릴 수 있는 긴장도에 상한을 둔다.** 질문으로 100 까지 가면 게임이 재미없어진다. |
| D3 | **증거 제시는 용의자별 2회까지.** 기획 확정. |
| — | D2(유효 증거 표를 `item_id` 정확 일치·DB 로) 는 DB 담당자와 협의 후. D4(100 도달 이후 흐름)는 미정. **이번 라운드에서 다루지 않는다.** `keyItems` 부분 문자열 판정은 그대로 둔다. |

### 1-2. 제안 (⚠ 확인 필요 — 확정 후 표시를 지운다)

| # | 항목 | 제안값 | 근거 |
|---|---|---|---|
| ⚠P1 | 질문 상한 `QUESTION_TENSION_CAP` | **60** | 증거 2회 × 20 = 40 이므로 60 + 40 = 100. "질문으로 압박을 쌓고 결정적 증거 두 개로 무너뜨린다" 는 구조가 수치로 맞아떨어진다. 유효 증거가 하나뿐이면 80 에서 멈추므로 두 개를 다 찾아야 한다 |
| ⚠P2 | 상한 적용 방식 | 질문은 `min(current + score, max(current, CAP))`. 즉 60 미만이면 60 까지만 올리고, 이미 60 이상(증거로 올라간 상태)이면 질문은 0 점 | 증거로 올린 긴장도를 질문이 깎지 않는다. 상한 도달 시 응답에 `questionCapReached:true` |
| ⚠P3 | 질문 점수 산출 | **AI 분석 점수(0~20)를 그대로 쓴다.** `getMinimumQuestionScore` 의 15점 바닥은 **AI 호출 실패 시 폴백으로만** 사용 (`?` 만 있으면 5, 압박 단어가 있으면 10) | 현재는 `?` 하나로 15 가 보장돼 AI 분석이 무의미하다. 상한이 생겨도 "?" 네 번이면 60 이라 질문의 질이 여전히 무의미. AI 점수를 살려야 질문 내용이 게임에 반영된다 |
| ⚠P4 | 무효 증거도 횟수 소진 | **소진한다** (2회 = 시도 2회). 무효는 기존대로 −5 | "2회만 제출" 이라는 기획 문구 그대로. 무효를 무제한 허용하면 −5 만 감수하고 전부 찔러볼 수 있다 |
| ⚠P5 | 3회째 제시 처리 | **200 + 정해진 대사, Gemini 호출 없음, 긴장도 변화 0.** `evidenceRejected:true`, `evidenceAttemptsLeft:0`. 대사 예: "더 이상 보여줄 게 있으면 변호사 통해서 하시죠." (캐릭터별 `rejectReply` 로 프롬프트 표에 추가) | 클라이언트는 비 2xx 를 통신 실패("미안해요…")로 표시하므로 200 이어야 한다. 클라이언트 수정 없이 동작 |
| ⚠P6 | 횟수 저장 위치 | 인메모리 `evidenceAttempts[suspectId]` (긴장도와 같은 수명). `POST /api/reset-tension` 이 함께 0 으로 초기화 | 긴장도가 인메모리인 동안은 같은 곳에. 플레이어 단위 상태(H4)는 D4 와 함께 다음 라운드 |
| ⚠P7 | 응답 필드 추가 | `evidenceAttemptsLeft`(int), `evidenceRejected`(bool), `questionCapReached`(bool) | `JsonUtility` 는 모르는 필드를 무시하므로 클라이언트 호환. Jeong `ServerResponse` DTO 확장은 다음 클라이언트 라운드 |
| ⚠P8 | 배포 | 저장소에 배포 설정이 없다. EC2(`15.165.65.99`)에 어떻게 올리는지(pm2? 수동 scp? git pull?) **사용자 확인 필요.** 통합 명세에 배포 절차를 적어야 한다 | |

---

## 2. 요구 동작

1. 질문(`is_item=false`)은 긴장도를 `QUESTION_TENSION_CAP` 까지만 올린다 (P1·P2). 상한에 닿은 응답은 `questionCapReached:true`.
2. 증거(`is_item=true`)는 용의자별 2회까지 판정한다 (P4). 3회째부터는 Gemini 를 부르지 않고 캐릭터별 거절 대사를 200 으로 돌려준다 (P5). 남은 횟수를 항상 `evidenceAttemptsLeft` 로 알린다 (P7).
3. 증거 판정 결과(`evidenceValid`)를 **대사 생성 프롬프트에 전달**한다. 유효면 "결정적 증거를 들이밀렸다. 흔들려라", 무효면 "무관한 물건이다. 코웃음 쳐라" 취지의 지시를 붙인다. 점수와 대사가 어긋나지 않게 한다.
4. 긴장도는 **대사 생성이 성공한 뒤에** 저장한다 (H4). 대사 생성이 실패하면 긴장도·횟수 모두 변화 없음. 분석 호출 실패는 폴백 점수로 계속 진행한다.
5. `POST /api/reset-tension` 은 긴장도와 함께 증거 횟수도 초기화한다. `suspect_id` 가 비어 있거나 미등록이면 **400** 을 돌려준다 (전체 초기화 폐지, 라운드 4 팀 전달 항목). 클라이언트 `ChatManager.ResetTension` 은 항상 ID 를 보내므로 영향 없다.
6. `/api/chat` 의 미등록 `suspect_id` 는 400 (M8). `/api/suspects` 에 `ORDER BY suspect_id` (H5). `/api/interrogation-log/:id` 도 별칭 정규화.
7. 재시도 대상에 429 를 추가한다 (`error.status === 429`). 에러 응답의 `error` 필드는 `NODE_ENV === "production"` 이면 생략한다.
8. 순수 로직을 `Server/lib/tension.js` 로 분리하고 `node --test` 로 검증한다 (4장). `index.js` 는 이 함수들을 호출만 한다.

---

## 3. 인터페이스 (확정)

### 3-1. `Server/lib/tension.js` (ESM, 부수효과 없음)

```js
export const DEFAULT_TENSION = 10;
export const QUESTION_TENSION_CAP = 60;          // ⚠P1
export const EVIDENCE_ATTEMPTS_PER_SUSPECT = 2;  // D3
export const VALID_EVIDENCE_SCORE = 20;
export const INVALID_EVIDENCE_SCORE = -5;

// 압박 단어·물음표 기반 폴백 점수 (AI 실패 시에만). ⚠P3: 물음표만 5, 압박 단어 10
export function fallbackQuestionScore(message) → number

// 질문 점수 확정: aiScore 가 유한하면 clamp(0..20), 아니면 fallback
export function resolveQuestionScore(aiScore, message) → number

// 증거 판정: keyItems 부분 문자열 (D2 전까지 유지)
export function judgeEvidence(itemId, keyItems) → boolean

// 긴장도 적용. 반환값은 새 긴장도와 상한 도달 여부
export function applyTension({ current, score, isItem, cap = QUESTION_TENSION_CAP }) → { next, questionCapReached }
//   isItem=false: next = min(current + score, max(current, cap)), 0 이상
//   isItem=true : next = clamp(current + score, 0, 100)

export function tensionToBpm(tension) → number   // 기존 함수 이동, 곡선 불변
```

### 3-2. `Server/index.js` 상태

```js
const suspectTensions = { beautiful: 10, ... };      // 기존
const evidenceAttempts = { beautiful: 0, ... };       // 신규 (⚠P6)
```

### 3-3. `POST /api/chat` 응답 (추가 필드, 기존 필드 불변)

```json
{ "...기존...": "...",
  "evidenceAttemptsLeft": 1,
  "evidenceRejected": false,
  "questionCapReached": false }
```

- 거절(3회째) 응답: `success:true, response: rejectReply, emotion:"normal"`(긴장도 ≥70 이면 "nervous"), `tension` 현재값, `tensionDelta:0`, `evidenceValid:false`, `evidenceRejected:true`, `evidenceAttemptsLeft:0`, `deceptive`·`caseResolved`·`bpm` 은 현재 긴장도 기준, `isRetried:false`.
- 미등록 `suspect_id`: `400 {success:false, message:"unknown suspect_id"}`.

### 3-4. `SUSPECT_PROMPTS[id].rejectReply` (문자열 5개)

캐릭터 말투에 맞춘 한 문장. S2 가 캐릭터 프롬프트 톤을 보고 작성하고 보고서에 5개를 그대로 적는다 (사용자가 다듬을 수 있게).

### 3-5. 대사 생성 프롬프트에 붙일 증거 지시

```
★[증거 제시 결과]
수사관이 '<item_id>' 를 제시했다. 이 물건은 너에게 <결정적인 증거다 | 사건과 무관한 물건이다>.
<결정적이면: 겉으로는 부인하려 하지만 동요를 숨기지 못한다. | 무관하면: 어이없어하며 여유를 되찾는다.>
```

---

## 4. 검증 (S2 가 직접 실행)

- `Server/package.json` 의 `"test": "node --test test/"`. Node 18+ 내장 러너, 의존성 추가 없음.
- `Server/test/tension.test.js` 최소 케이스:
  1. `applyTension`: 질문 55+15 → 60(상한 도달 true); 질문 60+15 → 60; 질문 70+15 → 70(증거로 올라간 상태 유지); 증거 60+20 → 80; 증거 95+20 → 100; 증거 3−5 → 0.
  2. `resolveQuestionScore`: AI 3 → 3, AI 25 → 20, AI NaN + "왜?" → 10, AI NaN + "안녕" → 0 또는 5(⚠P3 값).
  3. `judgeEvidence("credit_card", [...beautiful.keyItems])` → true, `("yearbook", ...)` → false (현재 불일치가 사실임을 테스트로 고정. D2 이후 갱신).
  4. `tensionToBpm`: 0→65, 20→75, 50→95, 80→125, 100→160.
- `/api/chat` 흐름은 Gemini 호출을 주입 가능하게 (`createChatHandler({ generate })` 형태) 만들어 가짜 `generate` 로 테스트: 질문 상한, 증거 3회째 거절, 생성 실패 시 긴장도 불변.
- `node --check Server/index.js`, `npm test` 통과를 보고서에 원문으로.
- 실제 Gemini·DB 연결 테스트는 통합 세션이 로컬 `.env` 로 수행 (⚠P8 배포와 함께).

---

## 5. 완료 기준

- 변경은 `Server/` 안에서만. `package.json` 은 `test` 스크립트만 추가 (`openai` 의존성 제거는 하지 않는다 — 별도 결정).
- 기존 응답 필드·값의 의미는 바뀌지 않는다 (클라이언트 무수정으로 동작). 바뀌는 것은 질문 상한, 증거 횟수, 400 두 곳, 프롬프트 지시뿐.
- 보고서 `Docs/Reviews/<날짜>_S2_ServerTensionRules.md`: 변경 요약, `rejectReply` 5개, 테스트 출력 원문, 택한 가정(⚠ 항목별), 클라이언트에 전달할 응답 필드 변경.

---

## 6. 다음 라운드로 넘길 것

- D2 유효 증거 표 → DB `items.key_for` (DB 담당 협의).
- D4 100 도달 이후 흐름 (체포·오답·종료).
- 플레이어(세션) 단위 상태, 대화 기록(최근 N턴) 유지, 분석+대사 1회 호출 통합 — 대화 품질 개선 묶음.
- 클라이언트: `ServerResponse` DTO 에 새 필드 3개, 남은 증거 횟수 표시, Jiho `OnEvidenceJudged` 구독 시 `evidenceRejected` 는 사용 처리하지 않도록 전달.
