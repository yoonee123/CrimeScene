# S2 구현 보고: 증거 제출 제한을 세션당 1회로 변경 (UNITY-211)

- 작성: `[S2 Evidence_Per_Session]` 세션, 2026-09-17
- 입력 명세: `Docs/Specs/Evidence_Per_Session.md` (origin/main `5f4a349`, 재작업은 `312febc` 의 4-3 개정판)
- **개정 2026-09-17 (재작업)**: 브레인이 4-3 을 채택해 명세 4-3 에 "질문 소진 자동 종료" 문단을 더했다(PR #164). 같은 브랜치에 `[Fix]` 커밋으로 반영하고 1장·2장·4-3·5장을 갱신했다
- 브랜치: `feat/unity-211-evidence-per-session` (origin/main `5f4a349` 에서 분기)
- 범위: `Server/` 5개 파일 + 이 보고서. `Assets/`·씬·프리팹·메타는 건드리지 않았다
- 배포하지 않았다. 배포 서버(`15.165.65.99`)에는 요청을 보내지 않았다

---

## 1. 변경 파일

| 파일 | 변경 |
|---|---|
| `Server/lib/tension.js` | `EVIDENCE_PER_SUSPECT = 2` 삭제, `EVIDENCE_PER_SESSION = 1` 추가(주석은 명세 4-1 그대로) |
| `Server/lib/state.js` | 초기 상태 `evidence_left: 0`(23~24행), 병합 기본값 `0`(63행), 상수 import 제거(10행, 4장 참조) |
| `Server/index.js` | import 에 `EVIDENCE_PER_SESSION` 추가(14행), 세션 시작 `store.update` 안에서 `s.evidence_left = EVIDENCE_PER_SESSION`(137행), 세션 종료에서 `s.evidence_left = 0`(163행), 거절 로그 "횟수 소진" → "세션 횟수 소진"(202행), **질문 소진 자동 종료 경로에서도 `s.evidence_left = 0`(272~276행, 재작업)**. 이어 가기(resumed) 분기는 손대지 않았다 |
| `Server/test/state.test.js` | 상수 import 갱신, 기대값 2곳을 0 으로, 6장 1번 테스트 추가 |
| `Server/test/api.test.js` | 상수 import 갱신, 기대값 3곳(69·161행 → `EVIDENCE_PER_SESSION`, reset 뒤 → 0), 기존 증거 테스트 1건 재구성(4장 참조), 6장 2~7번 회귀 테스트 4건 추가, 4-3 자동 종료 회귀 테스트 1건 추가(재작업) |

`git diff --stat origin/main` (보고서 제외):

```
 Server/index.js           |  12 +++-
 Server/lib/state.js       |   7 +-
 Server/lib/tension.js     |   6 +-
 Server/test/api.test.js   | 180 +++++++++++++++++++++++++++++++++++++++++-----
 Server/test/state.test.js |  16 ++++-
 5 files changed, 191 insertions(+), 30 deletions(-)
```

응답 모양, `rejectReason` 값, 필드 이름(`evidence_left`)은 바꾸지 않았다. `used_item_ids`·`SESSIONS_PER_SUSPECT`·`QUESTIONS_PER_SESSION`·증거 등급·긴장도 공식·누설 주사위도 그대로다.

---

## 2. `npm test` 결과

`cd Server && npm test` (`node --test test/*.test.js`, Node 는 워크트리에서 `npm ci` 후 실행):

```
ℹ tests 61
ℹ pass 61
ℹ fail 0
ℹ cancelled 0
ℹ skipped 0
```

변경 전 55건 → 61건(신규 6건: 첫 커밋 5건 + 재작업 1건). 명세 6장 항목과 테스트의 대응:

| 6장 | 테스트 | 파일 |
|---|---|---|
| 1 | `새 상태의 evidence_left 는 0, 세션당 제출 횟수 상수는 1` | `state.test.js` |
| 2·3 | `증거 세션 단위 2·3: start 후 evidence_left 1, 1회 제출하면 0 이고 used_item_ids 에 기록` | `api.test.js` |
| 4 | `증거 세션 단위 4: 같은 세션의 두 번째 증거는 NO_EVIDENCE_LEFT 거절, 질문·긴장도·상태 불변` (Gemini 호출 수가 늘지 않는 것, 저장 상태 `deepEqual` 포함) | `api.test.js` |
| 5·6 | `증거 세션 단위 5·6: 종료하면 0, 두 번째 세션에서 다시 1, 1차 세션 증거는 ITEM_ALREADY_USED` (대소문자 다른 `YearBook` 으로 재제출, 거절 뒤 다른 증거는 제출 가능) | `api.test.js` |
| **7** | `증거 세션 단위 7: 활성 세션 중 start 재호출(resumed)은 evidence_left 를 되살리지 않는다` (`/api/interrogation/start` 와 별칭 `/api/suspects/interrogate` 둘 다, 그 뒤 증거 제출이 여전히 거절되는 것까지) | `api.test.js` |
| 4-3 (재작업) | `증거 세션 단위: 증거 없이 질문을 소진해 자동 종료되면 evidence_left 0 (chat 응답·state 조회)` (마지막 질문 전까지는 1, 마지막 `/api/chat` 응답과 `GET /api/interrogation/state/reporter` 가 0, 다음 세션은 다시 1) | `api.test.js` |

---

## 3. 7장 2번 수동 확인

**대체 방식으로 했다.** `.env` 는 읽을 수 없고 워크트리에는 `.env` 가 없어(gitignore) `npm start` 로는 DB·Gemini 키 없이 기동할 수 없다. 그래서 `createApp` 을 **실제 포트(127.0.0.1 임의 포트)에 listen** 시키고 HTTP 로 명세 순서대로 호출했다. 주입한 것은 가짜 `generate`(고정 응답)와 `pool: null` 뿐이고, 라우팅·핸들러·상태 저장소(실제 파일 저장소, 임시 파일)는 진짜 코드다. 실제 Gemini·MySQL 을 붙인 기동 확인은 **통합 세션 몫으로 남는다.**

### A. 명세 7장 2번 순서

```
POST /api/reset-tension {}
  -> 400 {"success":false,"code":"SUSPECT_ID_REQUIRED"}
POST /api/reset-tension {"suspect_id":"beautiful"}
  -> 200 {"success":true,"sessions_used":0,"session_active":false,"questions_left":0,"evidence_left":0,"tension":10}
POST /api/interrogation/start {"suspect_id":"beautiful"}
  -> 200 {"success":true,"resumed":false,"sessions_used":1,"session_active":true,"questions_left":8,"evidence_left":1,"tension":10}
POST /api/chat {"suspect_id":"beautiful","is_item":true,"item_id":"yearbook","message":"이건 뭐죠"}
  -> 200 {"success":true,"session_active":true,"questions_left":7,"evidence_left":0,"tension":24,"evidenceRejected":false}
POST /api/chat {"suspect_id":"beautiful","is_item":true,"item_id":"yearbook","message":"이건 뭐죠"}     (같은 호출 반복)
  -> 200 {"success":true,"questions_left":7,"evidence_left":0,"tension":24,"evidenceRejected":true,"rejectReason":"ITEM_ALREADY_USED"}
POST /api/chat {"suspect_id":"beautiful","is_item":true,"item_id":"dress","message":"이건 뭐죠"}        (다른 증거)
  -> 200 {"success":true,"questions_left":7,"evidence_left":0,"tension":24,"evidenceRejected":true,"rejectReason":"NO_EVIDENCE_LEFT"}
POST /api/interrogation/start {"suspect_id":"beautiful"}                                                (이어 가기)
  -> 200 {"success":true,"resumed":true,"sessions_used":1,"session_active":true,"questions_left":7,"evidence_left":0,"tension":24}
POST /api/interrogation/end {"suspect_id":"beautiful"}
  -> 200 {"success":true,"ended":true,"sessions_used":1,"session_active":false,"questions_left":0,"evidence_left":0,"tension":24}
POST /api/interrogation/start {"suspect_id":"beautiful"}
  -> 200 {"success":true,"resumed":false,"sessions_used":2,"session_active":true,"questions_left":8,"evidence_left":1,"tension":24}
POST /api/chat {"suspect_id":"beautiful","is_item":true,"item_id":"yearbook","message":"이건 뭐죠"}     (1차 세션 증거)
  -> 200 {"success":true,"questions_left":8,"evidence_left":1,"tension":24,"evidenceRejected":true,"rejectReason":"ITEM_ALREADY_USED"}
```

명세의 기대와 전부 일치한다. 한 가지 참고: 명세 7장의 "같은 호출 반복 → `evidenceRejected: true`" 에서 **같은 item 을 반복하면 사유는 `ITEM_ALREADY_USED`** 다(횟수도 소진 상태지만 `index.js:221` 이 재제출을 먼저 본다 — 기존 동작, 바꾸지 않았다). `NO_EVIDENCE_LEFT` 는 **다른 증거**를 냈을 때 나온다. 클라이언트 안내 문구(8장)를 만들 때 이 우선순위를 알고 있어야 한다.

### B. 배포 시 주의 재현 (옛 상태 파일)

활성 세션에 `evidence_left: 2` 가 남은 옛 상태 파일을 읽혀 기동했다.

```
POST /api/interrogation/start {"suspect_id":"swan"}       (옛 파일: 활성 세션, evidence_left 2)
  -> 200 {"success":true,"resumed":true,"sessions_used":1,"session_active":true,"questions_left":8,"evidence_left":2,"tension":25}
POST /api/interrogation/start {"suspect_id":"director"}   (옛 파일: 비활성, evidence_left 2)
  -> 200 {"success":true,"resumed":false,"sessions_used":1,"session_active":true,"questions_left":8,"evidence_left":1,"tension":15}
POST /api/reset-tension {"suspect_id":"swan"}
  -> 200 {"success":true,"sessions_used":0,"session_active":false,"questions_left":0,"evidence_left":0,"tension":25}
POST /api/interrogation/start {"suspect_id":"swan"}
  -> 200 {"success":true,"resumed":false,"sessions_used":1,"session_active":true,"questions_left":8,"evidence_left":1,"tension":25}
```

명세 4-2 의 예상대로다: 비활성 용의자는 다음 세션 시작 때 1 로 덮어써지고, **활성 세션만 2 가 남는다.**

---

## 4. 명세와 다르게 한 점 · 브레인 판단이 필요한 점

### 4-1. `Server/lib/state.js:10` — 상수 import 를 바꾸지 않고 **제거**했다

명세 4-2 는 "import 를 `EVIDENCE_PER_SESSION` 으로 바꾼다" 인데, 같은 절이 초기값과 병합 기본값을 둘 다 리터럴 `0` 으로 정하므로 `state.js` 안에서 이 상수를 쓰는 곳이 없어진다. 바꾸기만 하면 쓰지 않는 import 가 남는다. 그래서 import 목록에서 뺐다. 동작 차이는 없다. 명세대로 두기를 원하면 한 줄 되돌리면 된다.

### 4-2. `Server/test/api.test.js` — 명세 3장이 적은 3곳 외에 **기존 테스트 1건을 재구성**했다

`chat: 증거 등급 반영, 총 2회 제한, ...`(옛 232행)은 한 세션에 증거 2개를 내는 것을 전제로 짜여 있어 새 규칙에서는 통과할 수 없다(247행 `evidence_left 1`, 266행 무관 증거 제출, 277행 `questions_left - 2`). 규칙 변경의 직접 결과이므로 같은 파일 안에서 고쳤다.

- 이름을 `... 세션당 1회 제한 ...` 으로 바꿨다
- 1차 세션: 결정적 증거(`dress`) → `evidence_left 0`, 같은 item 재제출 → `ITEM_ALREADY_USED`, 다른 증거(`park_tb`) → `NO_EVIDENCE_LEFT`·질문 미소비
- 무관 증거 등급(`insulin`, delta −6) 확인은 **2차 세션으로 옮겼다.** 2차 세션의 바닥이 36 이라 긴장도 기대값이 30 → 36(`tensionDelta 0`)으로 바뀌었다. `evidenceDelta: -6` 검증은 유지된다

무관 증거로 긴장도가 실제로 **내려가는** 경로(옛 기대값 30)는 이 테스트에서 더는 확인되지 않는다. 공식 자체는 `tension.test.js` 의 `evidenceDelta`·`applyTurn` 단위 테스트가 덮고 있다.

### 4-3. 질문 소진으로 **자동 종료**된 세션의 `evidence_left` — 브레인 채택(2026-09-17), 반영함

처음 보고한 내용: 세션이 끝나는 경로가 `createEndHandler` 말고 하나 더 있다. `/api/chat` 에서 `questions_left` 가 0 이 되면 `session_active = false` 로 자동 종료하는데, 이 경로는 `evidence_left` 를 건드리지 않아 **증거를 한 번도 안 내고 질문 8개를 다 쓰면** `session_active: false, evidence_left: 1` 을 돌려줬다(명세 2장 5번과 어긋남). 당시에는 명세 4-3 의 변경 목록에 없어 고치지 않고 판단을 넘겼다.

판정과 반영:

- 브레인이 채택해 명세 4-3 에 "질문 소진 자동 종료" 문단을 더했다(origin/main `312febc`, PR #164)
- `Server/index.js:272~276` — 자동 종료 분기에서 `s.session_active = false` 와 함께 `s.evidence_left = 0`
- 회귀 테스트 1건 추가(2장 표의 마지막 줄). 증거 없이 질문 8회를 소진한 마지막 `/api/chat` 응답과 그 뒤 `GET /api/interrogation/state/<id>` 의 `evidence_left` 가 0
- 같은 판정에서 4-1(미사용 import 제거)과 4-2(기존 증거 테스트 재구성)도 채택됐다

### 4-4. 그 밖에는 명세대로다

회귀 테스트 7건은 5개 `test()` 로 묶었다(2·3, 5·6 을 한 흐름으로). 명세 6장이 파일·묶음 방식을 자유로 뒀다.

---

## 5. 배포 시 주의 (통합 세션에 전달)

1. **저장 파일 마이그레이션은 없다.** 배포 시점에 **활성 세션이 있는 용의자**는 그 세션에 한해 `evidence_left: 2` 가 남는다(3장 B 에서 재현). 이어 가기(`resumed: true`)는 초기화하지 않는 것이 의도된 동작이라 저절로 고쳐지지 않는다.
2. 배포 직후 **용의자 5명 각각**에 초기화를 보낸다. 전체 초기화 API 는 없고 `suspect_id` 가 빠지면 400 이다.
   - `POST /api/reset-tension` 본문 `{"suspect_id":"<id>"}`, id 는 `beautiful`, `director`, `reporter`, `screening`, `swan`
   - 이 API 는 그 용의자의 세션·기록·긴장도·`used_item_ids` 를 **전부** 지우고 지목 기록도 해제한다. 진행 중인 플레이가 있으면 날아가므로 시점을 고른다
3. 초기화 뒤 `GET /api/interrogation/state/<id>` 로 `evidence_left: 0, session_active: false` 를, `start` 뒤 `evidence_left: 1` 을 확인한다.
4. 실제 Gemini·MySQL 을 붙인 기동 확인은 이 세션에서 하지 못했다(3장). 통합 세션이 메인 트리에서 `npm start` 로 확인한다.

## 6. 인스펙터 연결 메모

없음. 서버 전용 변경이다. 클라이언트 몫(명세 8장)은 UNITY-196 에서 다루며, 거기에 전달할 추가 사실은 3장 A 의 **거절 사유 우선순위**(같은 item 반복은 `ITEM_ALREADY_USED`)다. 4-3 은 서버에서 해결돼 클라이언트는 끝난 세션의 `evidence_left` 를 0 으로 받는다.
