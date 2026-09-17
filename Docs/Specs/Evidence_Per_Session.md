---
task: UNITY-211
role: S2
---
# 명세: 심문 증거 제출 제한을 세션당 1회로 변경 (서버)

- **상태: 완료 (2026-09-17, 작업 상태 DONE).** PR #162 머지 `3d48d53`, EC2 배포와 용의자 5명 초기화 완료. 보고: `Reviews/2026-09-17_S2_EvidencePerSession.md`·`_S3_EvidencePerSession.md`·`_Integration_EvidencePerSession.md`, 통합 지시 `Integration/Integration_2026-09-17_EvidencePerSession.md`
- 작성: `[브레인] CrimeScene` 세션, 2026-09-15. **개정 2026-09-17**: front matter 추가, 현재 코드(`origin/main` `648303a`)와 대조해 3장(`api.test.js` 추가)·4-3(거절 문구)·7장(초기화 절차)·9장(보고서 이름)을 고쳤다
- 계획 항목 **T** (`Docs/Planning/Plan_Presentation_2026-10-27.md` 1-2, 2-1), Jira **UNITY-211**
- 담당: 정서윤 / 1주차(~9/21)
- 범위: **`Server/` 만.** 클라이언트는 이 명세에 포함하지 않는다 (8장 참조)

---

## 1. 배경

2026-09-15 팀 결정으로 증거 규칙이 바뀌었다.

| 구간 | 규칙 |
|---|---|
| 현장 조사 | 획득 개수 제한 **없음** |
| 심문 | **채팅 세션 1회당 증거 제출 1번** |

현재 서버는 `EVIDENCE_PER_SUSPECT = 2` 로 **용의자당 공용 풀**이다(`Server/lib/tension.js:9`). 세션이 바뀌어도 초기화되지 않으므로 첫 세션에서 2개를 다 쓰고 두 번째 세션에서는 한 개도 못 내는 상태가 된다. 이것이 새 규칙과 어긋난다.

세션은 용의자당 2회이므로 **총량은 2개로 같다.** 바뀌는 것은 배분이다: 한 세션에 몰아 낼 수 없다.

---

## 2. 확정 규칙

1. 증거 제출 가능 횟수는 **세션 단위**로 관리한다. 세션이 시작될 때마다 1로 초기화한다.
2. **같은 증거를 같은 용의자에게 다시 낼 수 없다.** 이 금지는 세션을 넘어 유지된다(`used_item_ids` 는 세션 초기화 대상이 아니다).
3. 증거 제출도 질문 1회를 소비한다(기존 동작 유지, `QUESTIONS_PER_SESSION` 주석 참조).
4. 증거를 낼 수 없는 상태에서 제출하면 Gemini 호출 없이 거절한다(기존 동작 유지). 질문을 소비하지 않고 긴장도도 바뀌지 않는다.
5. 세션이 활성이 아닌 상태의 `evidence_left` 값은 의미가 없다. 표시용으로는 0 으로 둔다.

---

## 3. 변경 대상 파일

| 파일 | 변경 |
|---|---|
| `Server/lib/tension.js` | 상수 이름·값·주석 |
| `Server/lib/state.js` | 초기 상태, 병합 기본값 |
| `Server/index.js` | 세션 시작 시 초기화, 거절 메시지 문구 |
| `Server/test/state.test.js` | 상수 import 갱신 |
| `Server/test/api.test.js` | 상수 import 갱신(7행)과 기대값 3곳(69·161·446행 근처). 세션 시작 직후는 `EVIDENCE_PER_SESSION`, 세션 밖은 0 |
| `Server/test/` (신규 또는 기존 파일에 추가) | 세션 경계 회귀 테스트 |

이 목록 밖의 파일은 고치지 않는다. 특히 `Assets/` 아래는 건드리지 않는다.

---

## 4. 상세 변경

### 4-1. `Server/lib/tension.js`

`EVIDENCE_PER_SUSPECT` 를 **삭제하고** `EVIDENCE_PER_SESSION` 을 만든다. 이름을 바꾸는 이유는, 이름이 남아 있으면 다음 사람이 다시 용의자 단위로 오해하기 때문이다.

```js
// R5: 세션당 증거 제출 횟수 (2026-09-15 변경: 용의자당 공용 풀 -> 세션 단위)
// 세션은 용의자당 SESSIONS_PER_SUSPECT 회이므로 한 용의자에게 낼 수 있는 증거는 최대 2개이고,
// 한 세션에 몰아서 낼 수는 없다.
export const EVIDENCE_PER_SESSION = 1;
```

### 4-2. `Server/lib/state.js`

- import 를 `EVIDENCE_PER_SESSION` 으로 바꾼다.
- `createInitialSuspectState()` 의 `evidence_left` 초기값을 **`0`** 으로 한다. 세션이 활성이 아니므로 `questions_left: 0` 과 같은 이유다.
- 병합 기본값(`merged.evidence_left`)도 `0` 으로 한다.
- `used_item_ids` 는 그대로 둔다.

> **저장 파일 마이그레이션은 하지 않는다.** 기존 상태 파일에 `evidence_left: 2` 가 남아 있어도 다음 세션 시작 때 1로 덮어써진다. 다만 **배포 시점에 활성 세션이 있으면** 그 세션에 한해 2가 남는다. 배포 직후 `POST /api/reset-tension` 으로 한 번 초기화하면 된다. **`suspect_id` 가 필수이고 전체 초기화 API 는 없으므로 5명(`beautiful`, `director`, `reporter`, `screening`, `swan`)에게 각각 보낸다** (`index.js:357`, 빈 본문은 400). 이 절차를 통합 보고서에 적는다.

### 4-3. `Server/index.js`

**세션 시작 핸들러**(`createStartHandler`, 133행 근처)의 `store.update` 안에 한 줄 추가한다.

```js
const updated = await store.update(id, s => {
    s.sessions_used += 1;
    s.session_active = true;
    s.questions_left = QUESTIONS_PER_SESSION;
    s.evidence_left = EVIDENCE_PER_SESSION;   // 추가
    s.session_start_tension = s.tension;
});
```

**주의**: 그 위의 "이미 활성 세션이 있으면 이어 간다"(126행) 분기에서는 **초기화하지 않는다.** 그 분기는 `store.update` 를 타지 않고 바로 응답하므로 지금 코드 그대로 두면 된다. 이어 가기로 증거 횟수가 되살아나면 규칙이 무너진다.

**세션 종료 핸들러**(`createEndHandler`)에서 `s.questions_left = 0` 옆에 `s.evidence_left = 0` 을 추가한다. 5장 규칙대로 비활성 세션의 표시값을 0 으로 맞춘다.

**질문 소진 자동 종료**(2026-09-17 추가, S2 보고 4-3 채택): `/api/chat` 에서 `questions_left` 가 0 이 되어 `session_active = false` 로 바뀌는 경로(272행 근처)에서도 `s.evidence_left = 0` 으로 맞춘다. 세션이 끝나는 경로는 종료 핸들러와 이곳 둘이다. 빠뜨리면 증거를 안 내고 질문을 다 쓴 세션이 `session_active: false, evidence_left: 1` 을 돌려준다(2장 5번 위반). 회귀 테스트 1건을 더한다: 증거 없이 질문 8회를 소진한 마지막 `/api/chat` 응답과 그 뒤 `GET /api/interrogation/state/<id>` 의 `evidence_left` 가 0.

**거절 분기**(199~220행): 응답 본문은 용의자 대사 `suspect.rejectReply` 이고 서버에 별도 안내 문구가 없다(2026-09-17 확인). **응답 모양과 `rejectReason` 값은 바꾸지 않는다** — 안내 문구는 클라이언트가 `rejectReason` 으로 띄운다(PR #118). 고칠 것은 200행 로그의 "횟수 소진" 을 "세션 횟수 소진" 으로 바꾸는 것뿐이다.

**import**: `index.js` 는 현재 이 상수를 import 하지 않는다. `QUESTIONS_PER_SESSION` 을 가져오는 import 에 `EVIDENCE_PER_SESSION` 을 추가한다.

### 4-4. 응답 필드

`summarizeState()` 의 `evidence_left` 는 이름·위치를 그대로 둔다. `/api/chat` 응답의 `evidence_left` 도 그대로다. 클라이언트가 이미 이 이름을 보고 있을 수 있으므로 **필드 이름을 바꾸지 않는다.**

---

## 5. 하지 않는 것

- `used_item_ids` 를 세션마다 비우지 않는다. 같은 증거 재제출 금지는 유지된다.
- `SESSIONS_PER_SUSPECT`(2), `QUESTIONS_PER_SESSION`(8) 은 건드리지 않는다.
- 증거 등급(`EVIDENCE_TIERS`)·긴장도 공식·누설 주사위는 건드리지 않는다.
- DB 스키마를 만들지 않는다. 상태는 지금처럼 파일에 둔다.
- 클라이언트(`Assets/`)를 고치지 않는다.

---

## 6. 테스트

`Server/test/` 에 아래를 추가한다. 기존 테스트 파일에 넣어도 되고 새 파일이어도 된다.

1. 새 상태의 `evidence_left` 가 0 이다.
2. `/api/interrogation/start` 후 `evidence_left` 가 1 이다.
3. 증거를 1회 제출하면 `evidence_left` 가 0 이 되고 `used_item_ids` 에 들어간다.
4. 같은 세션에서 두 번째 증거를 제출하면 **거절**된다(`evidenceRejected: true`, `rejectReason: "NO_EVIDENCE_LEFT"`). 이때 `questions_left` 가 줄지 않고 `tension` 이 그대로다.
5. 세션을 종료하고 두 번째 세션을 시작하면 `evidence_left` 가 **다시 1** 이다.
6. 두 번째 세션에서 **1차 세션에 썼던 증거**를 내면 거절된다(`rejectReason: "ITEM_ALREADY_USED"`).
7. 활성 세션이 있는 상태에서 `start` 를 다시 호출하면(`resumed: true`) `evidence_left` 가 **되살아나지 않는다.**

7번이 이 변경의 핵심 회귀 지점이다. 반드시 포함한다.

기존 테스트 중 `EVIDENCE_PER_SUSPECT` 를 import 하는 `Server/test/state.test.js` 는 상수 이름과 기대값을 함께 고친다.

---

## 7. 검증 방법

1. `cd Server && npm test` — 전 테스트 통과, 실패 0
2. 로컬 기동 후 수동 확인 (배포 서버가 아니라 로컬에서)
   - `POST /api/reset-tension {"suspect_id":"beautiful"}` → 그 용의자 초기화 (본문이 비면 400 이다. 4-2 참조)
   - `POST /api/interrogation/start {"suspect_id":"beautiful"}` → `evidence_left: 1`
   - `POST /api/chat {"suspect_id":"beautiful","is_item":true,"item_id":"yearbook","message":"이건 뭐죠"}` → 정상 응답, `evidence_left: 0`
   - 같은 호출 반복 → `evidenceRejected: true`, `questions_left` 변화 없음
   - `POST /api/interrogation/end` → `POST /api/interrogation/start` → `evidence_left: 1`
3. 위 결과를 보고서에 붙인다.

배포는 하지 않는다. 검증 후 통합 세션이 한다.

---

## 8. 클라이언트 몫 (이 명세 범위 밖)

남은 증거 제출 횟수 표시는 **항목 E(심문 엔진 v2 클라이언트 연동, UNITY-196)** 에서 함께 한다. 그쪽 세션에 아래만 전달하면 된다.

- `/api/chat` 과 `/api/interrogation/start` 응답의 `evidence_left` 를 그대로 쓴다. 클라이언트가 따로 세지 않는다.
- `evidenceRejected: true` 이면 말풍선을 만들지 말고 안내 문구만 띄운다. 질문 횟수는 줄지 않았다.
- `rejectReason` 은 `NO_EVIDENCE_LEFT`(이번 세션 소진)와 `ITEM_ALREADY_USED`(이미 낸 증거) 두 가지다. 문구를 구분한다.

---

## 9. 보고

`Docs/Reviews/<작업한 날짜>_S2_EvidencePerSession.md` 로 남긴다. 포함할 것:

- 변경 파일 목록과 `git diff --stat`
- `npm test` 결과 (통과 수)
- 7장 2번 수동 확인 결과
- **배포 시 주의**: 활성 세션이 있으면 `evidence_left` 가 2 로 남을 수 있으니 배포 직후 전체 초기화가 필요하다는 점
