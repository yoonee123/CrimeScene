# S3 검증 보고: 증거 제출 제한을 세션당 1회로 변경 (UNITY-211)

- 작성: `[S3 검증]` 세션, 2026-09-17
- 대상: PR #162, 브랜치 `feat/unity-211-evidence-per-session`
- **검증한 head: `43599144ade698f39de61c925a6c2287eababe7d`** (`4359914`, 커밋 2건: `4dfe53f` Feat, `4359914` Fix). 검증 시작 시 원격 head 와 일치함을 확인했다. 이 해시가 아닌 커밋이 머지되면 이 보고서는 무효다
- 명세: `Docs/Specs/Evidence_Per_Session.md` (origin/main `312febc`, 4-3 "질문 소진 자동 종료" 문단 포함 판)
- S2 보고서: PR 브랜치의 `Docs/Reviews/2026-09-17_S2_EvidencePerSession.md`
- 검증 방식: PR head 를 detached 로 체크아웃(브랜치는 움직이지 않음). 코드 수정·PR 브랜치 커밋·배포·배포 서버 요청은 하지 않았다. 변이 테스트와 프로브는 세션 스크래치 폴더의 **복사본/가짜 generate/로컬 임의 포트**로만 했다

---

## 1. 판정

**통과.** (채택 여부는 브레인 판단이다. S3 는 권고만 한다.)

- 명세 2장 규칙 5개, 3장 파일 범위, 4-1~4-4, 5장 "하지 않는 것" 모두 준수
- `npm test` 61 통과 / 실패 0 독립 재현
- 회귀 테스트가 실제로 조건을 검증한다(변이 10개 중 9개 검출, 나머지 1개는 동치 변이 — 4장)
- PR 이 새로 만든 결함은 찾지 못했다. 아래 발견 사항 F1~F3 은 **모두 이 PR 이전부터 있던 동작이거나 명세가 명시적으로 수용한 것**이며 머지를 막지 않는다. F1 은 후속 작업으로 브레인 판단을 권한다

---

## 2. `npm test` 독립 재현

`git checkout --detach 4359914` → `cd Server && npm ci && npm test` (Node v24.20.0)

```
ℹ tests 61
ℹ suites 0
ℹ pass 61
ℹ fail 0
ℹ cancelled 0
ℹ skipped 0
ℹ todo 0
```

S2 보고(61/0)와 일치. `node_modules` 는 `.gitignore` 대상이며 테스트 후 `git status` 가 깨끗함을 확인했다(미추적 산출물 없음).

---

## 3. 명세 대조

### 3-1. 변경 범위 (3장)

`git diff --stat origin/main...4359914`:

```
 Docs/Reviews/2026-09-17_S2_EvidencePerSession.md | 156 ++++++++++++++++++++
 Server/index.js                                  |  12 +-
 Server/lib/state.js                              |   7 +-
 Server/lib/tension.js                            |   6 +-
 Server/test/api.test.js                          | 180 ++++++++++++++++++++---
 Server/test/state.test.js                        |  16 +-
 6 files changed, 347 insertions(+), 30 deletions(-)
```

Server 5파일 + 보고서 1건. 그 밖의 변경 없음. `Assets/` 변경 0건. merge-base 는 `5f4a349` 이고 그 뒤 main 의 변경은 문서뿐이라 PR 은 `MERGEABLE` 상태다.

### 3-2. 2장 규칙

| # | 규칙 | 확인 | 근거 |
|---|---|---|---|
| 1 | 세션 시작마다 1 로 초기화 | ✔ | `Server/index.js:137` (`store.update` 안) |
| 2 | 같은 증거 재제출 금지, 세션을 넘어 유지 | ✔ | `used_item_ids` 를 비우는 코드 없음. `index.js:200` 대소문자 무시 비교 유지. 테스트 5·6 + 변이 M8 |
| 3 | 증거 제출도 질문 1회 소비 | ✔ | `index.js:264~268` 기존 그대로 |
| 4 | 낼 수 없는 상태면 Gemini 없이 거절, 질문·긴장도 불변 | ✔ | `index.js:198~224`. `generate` 호출(242행)보다 앞에서 return, `store.update` 미호출. 테스트가 `generate.calls.length` 와 저장 상태 `deepEqual` 로 확인 |
| 5 | 비활성 세션의 표시값 0 | ✔ | 초기 상태 `state.js:24`, 종료 `index.js:163`, 자동 종료 `index.js:275`. 옛 상태 파일 예외는 F2 |

### 3-3. 4장

- **4-1** `tension.js`: `EVIDENCE_PER_SUSPECT` 삭제, `EVIDENCE_PER_SESSION = 1`, 주석은 명세 문구 그대로. 다른 줄 변경 없음 ✔
- **4-2** `state.js`: 초기값 0, 병합 기본값 0, `used_item_ids` 그대로 ✔. import 는 "바꾼다" 대신 **제거**(브레인 채택 편차, 5장)
- **4-3** `index.js`: 시작 핸들러 한 줄 추가 ✔ / 이어 가기 분기(126~128행)는 **무변경** ✔ / 종료 핸들러 0 ✔ / 자동 종료 0 ✔ / 거절 로그 문구만 "세션 횟수 소진" ✔ / import 추가 ✔
- **4-4** 응답 필드: `summarizeState()` 와 `/api/chat` 응답의 `evidence_left` 이름·위치 무변경 ✔

### 3-4. 5장 "하지 않는 것"

| 항목 | 결과 |
|---|---|
| `used_item_ids` 세션마다 비우지 않음 | ✔ (비우는 코드 없음, 변이 M8 이 테스트에 잡힘) |
| `SESSIONS_PER_SUSPECT`(2)·`QUESTIONS_PER_SESSION`(8) 불변 | ✔ (`tension.js` diff 는 R5 상수 4줄뿐) |
| 증거 등급·긴장도 공식·누설 주사위 불변 | ✔ (`Server/data/` 무변경, `tension.js` 의 함수 무변경) |
| DB 스키마 없음 | ✔ |
| 응답 필드 이름·`rejectReason` 값 불변 | ✔ (`NO_EVIDENCE_LEFT`/`ITEM_ALREADY_USED`, 221행 무변경) |
| `Assets/` 무변경 | ✔ (0건) |

---

## 4. 핵심 회귀 지점 (코드 직접 확인)

### (a) 이어 가기(resumed)가 `evidence_left` 를 되살리지 않는다 — ✔

`index.js:126~128`. `session_active && questions_left > 0` 이면 `store.update` 없이 `summarizeState(current)` 를 그대로 돌려준다. 이 PR 에서 이 분기는 한 글자도 바뀌지 않았다. 변이 M2(이 분기에서 1 로 되살림)는 테스트 7 에 정확히 잡힌다.

### (b) 세션이 끝나는 두 경로 모두 0 — ✔. 그 밖의 경로 조사

`Server/` 전체에서 `session_active` 를 쓰는 곳을 전수 확인했다(`index.js`, `lib/state.js` 뿐. `routes/`·`server.js` 에는 없음).

| 경로 | `session_active` | `evidence_left` | 비고 |
|---|---|---|---|
| 종료 핸들러 `index.js:160~164` | false | **0** | ✔ |
| 질문 소진 자동 종료 `index.js:273~276` | false | **0** | ✔ 마지막 질문을 증거로 써도 0 (프로브 P4) |
| `reset-tension` → `store.reset` `state.js:183~193` | false | **0** | `createInitialSuspectState` 로 통째 교체. 테스트 `reset-tension: ...` 가 0 을 단언 |
| 상태 파일 로드 `normalizeRoot` `state.js:56~64` | 파일 값 | **파일 값 그대로** | 유한수면 보존, 아니면 0. → F2 |
| 지목 `/api/accuse` `index.js:326~354` | **안 바꿈** | 안 바꿈 | 세션을 비활성으로 만들지 않는다. → F3 |
| `caseResolved` | — | — | 두 응답 모두 상수 `false`. 상태와 무관 |

결론: **세션을 비활성으로 만드는 코드 경로는 종료·자동 종료·reset 셋이고 셋 다 0 이다.** 명세가 말한 "둘"에 reset 이 빠져 있지만 reset 은 초기 상태 교체라 자동으로 0 이 된다.

### (c) 거절 시 불변 — ✔

거절 분기는 `generate` 호출과 `store.update` 보다 앞에서 return 한다. 테스트 4 와 5·6, 재구성된 기존 테스트가 `deepEqual(store.get(), before)` 와 `generate.calls.length` 로 확인한다. 변이 M7(거절 시 질문 1 소비)은 3개 테스트에 잡힌다.

---

## 5. 테스트 품질

### 5-1. 변이 테스트

`Server/` 를 스크래치 폴더에 복사하고 변이를 하나씩 넣어 `node --test` 를 돌렸다(원본 무수정).

| 변이 | 결과 | 잡은 테스트 |
|---|---|---|
| M0 변이 없음 | 61/0 | — |
| M1 start 의 초기화 제거 | 실패 8 | 2·3, 4, 5·6, 7, 자동 종료 외 |
| **M2 resumed 분기가 1 로 되살림** | 실패 1 | **테스트 7** |
| M3 종료 핸들러의 `=0` 제거 | 실패 1 | 테스트 5·6 |
| **M4 자동 종료의 `=0` 제거** | 실패 1 | **자동 종료 회귀 테스트** |
| M5 초기 상태 1 | 실패 5 | 6장 1번, state 2건, reset, 2·3 |
| M6 `EVIDENCE_PER_SESSION = 2` | 실패 7 | 6장 1번 외 |
| M7 거절 시 질문 1 소비 | 실패 3 | 테스트 4, 5·6, 재구성 테스트 |
| M8 세션 시작 때 `used_item_ids` 비움 | 실패 1 | 테스트 5·6 |
| M9 거절 조건에서 횟수 검사 제거 | 실패 3 | 테스트 4, 7, 재구성 테스트 |
| M10 병합 기본값 1 | **61/0 (미검출)** | — |

M10 은 사실상 동치 변이다. `normalizeRoot` 는 `{ ...base, ...s }` 로 병합하므로 필드가 **빠진** 파일은 base 의 0 을 받고, 기본값 분기는 파일 값이 비유한(`"abc"`, `null`)일 때만 탄다. 프로브 P2 에서 `evidence_left: "abc"` → 0 을 확인했다. 테스트 공백이긴 하나 영향이 미미하다(F4).

6장 1~7번과 자동 종료 테스트는 **각자 자기 조건을 검증한다.** 항상 통과하는 단언은 없었다.

### 5-2. 재구성된 기존 테스트 (S2 보고 4-2)

옛 테스트에서 사라진 검증과 대체:

| 사라진 것 | 덮이는 곳 |
|---|---|
| 한 세션 증거 2개째 수락 | 규칙상 불가능해짐 (의도된 삭제) |
| 무관 증거로 긴장도가 실제로 **내려감**(36 → 30) | API 수준에서는 더 이상 없음. `evidenceDelta: -6` 단언은 유지되고, 바닥에 막혀 `tensionDelta 0` 인 것을 새로 단언한다. 하강 자체는 `tension.test.js` 의 `evidenceDelta: 명세 2-2 예시 값`·`applyTurn: 총 변화 클램프`·`applyTurn: ... 바닥` 이 단위로 덮는다 |
| `NO_EVIDENCE_LEFT` 때 질문 미소비 | 유지 (`QUESTIONS_PER_SESSION - 1`) + 테스트 4 |

API 통합 수준의 "음수 델타가 저장 상태에 반영" 경로가 하나 줄었지만 공식은 불변이고 단위 테스트가 있어 수용 가능하다고 본다.

---

## 6. 채택된 편차 확인: `state.js` 미사용 import 제거

`git grep EVIDENCE_PER_SUSPECT 4359914 -- Server Assets` → **0건.** `state.js` 안에 `EVIDENCE_PER_SESSION` 참조는 주석(23행)뿐이고 코드 참조가 없으므로 import 제거가 맞다. 남은 참조 없음 ✔

---

## 7. 발견 사항

### F1. 같은 세션에 증거 요청이 **동시에** 오면 둘 다 수락된다 — 심각도 낮음~중간, **기존 결함(PR 범위 밖)**

- 위치: `Server/index.js:190`(`store.get`) ↔ `:242`(`await generate`) ↔ `:262`(`store.update`). 검사와 갱신 사이에 LLM 대기가 끼는 TOCTOU
- 재현(프로브 P1, generate 지연 50ms, `Promise.all` 로 증거 2건):
  ```
  A: {"evidenceRejected":false,"evidence_left":0,"questions_left":7,"tension":24}
  B: {"evidenceRejected":false,"evidence_left":0,"questions_left":6,"tension":11}
  저장: {"evidence_left":0,"questions_left":6,"used_item_ids":["yearbook","dress"],"tension":11}
  ```
  한 세션에 증거 2개가 들어갔고, B 가 낡은 긴장도로 계산해 A 의 상승분(24)을 11 로 덮었다
- 이 PR 이 만든 것이 아니다. 옛 코드(공용 풀 2)에도 같은 구조였고 질문 횟수·긴장도에도 같은 경합이 있다. 다만 **"세션당 1회" 규칙의 유일한 우회로**이므로 기록한다
- 실제 위험: 클라이언트가 응답을 기다린 뒤 다음 요청을 보내면 발생하지 않는다. 실제 Gemini 지연(수 초) 동안 증거 버튼이 연타되는지는 클라이언트(UNITY-196) 쪽 확인이 필요하다
- 권고: 머지를 막지 않는다. 후속으로 (가) 클라이언트가 응답 대기 중 입력을 잠그는지 확인, (나) 필요하면 서버에서 용의자별 요청 직렬화 또는 `store.update` 안 재검사 — 브레인 판단

### F2. 옛 상태 파일의 **비활성** 용의자는 `evidence_left: 2` 가 표시값으로 남는다 — 심각도 낮음, 명세가 수용한 범위

- 위치: `Server/lib/state.js:63` (유한수면 파일 값 보존). 명세 4-2 "마이그레이션은 하지 않는다"
- 재현(프로브 P2): `sessions_used: 2, session_active: false, evidence_left: 2` 인 용의자는 `GET state`·`start`(409 본문)·`end`(`ended:false`) 가 모두 `evidence_left: 2` 를 돌려준다. 세션을 다 쓴 용의자는 다음 `start` 가 없으므로 **저절로 고쳐지지 않는다**
- 기능 영향 없음: 비활성이라 `/api/chat` 은 409 `NO_QUESTIONS_LEFT`. 표시값만 2장 5번과 어긋난다
- 활성 세션에 2 가 남는 경우(S2 보고 3장 B)도 재현했다: `resumed:true, evidence_left:2` 뒤 증거 2연속 수락
- 대응: 아래 8장의 배포 직후 5명 `reset-tension` 으로 둘 다 해소된다

### F3. 지목(`/api/accuse`)은 활성 세션을 끝내지 않는다 — 정보, 기존 동작(PR 범위 밖)

- 위치: `Server/index.js:337~347`. 조건이 `sessions_used` 뿐이라 마지막 세션이 활성인 채로 지목할 수 있고, 지목 뒤에도 `session_active:true, evidence_left:1` 이며 증거 제출이 수락된다(프로브 P3)
- 세션이 활성이므로 2장 5번 위반은 아니다. 과제의 "비활성이 되는 다른 경로" 조사 결과로 남긴다. 지목 뒤 심문을 막을지는 기획 판단(브레인)

### F4. 병합 기본값(비유한 값 → 0) 분기에 테스트가 없다 — 정보

- `state.js:63`, 변이 M10 미검출. 동작은 프로브로 확인(`"abc"` → 0). 추가 여부는 선택

### F5. 테스트 이름 오타 — 사소

- `Server/test/api.test.js:232` `"... 세션당 1회 제한,같은 item ..."` 쉼표 뒤 공백 누락. 동작 무관

---

## 8. 통합 세션에 넘길 주의

1. **머지 대상은 `4359914` 그대로여야 한다.** head 가 다르면 재검증이 필요하다
2. 배포 직후 **용의자 5명 각각** `POST /api/reset-tension {"suspect_id":"<id>"}` — `beautiful`, `director`, `reporter`, `screening`, `swan`. 전체 초기화 API 는 없고 빈 본문은 400 이다. 활성 세션에 남은 2(F2)와 세션을 다 쓴 비활성 용의자의 표시값 2 를 함께 없앤다. 이 API 는 세션·기록·긴장도·`used_item_ids`·지목 기록을 전부 지우므로 진행 중인 플레이가 없을 때 한다
3. 초기화 뒤 `GET /api/interrogation/state/<id>` 로 `evidence_left: 0, session_active: false`, `start` 뒤 `evidence_left: 1` 확인
4. **실제 Gemini·MySQL 을 붙인 기동 확인은 S2·S3 모두 하지 못했다**(`.env` 접근 불가, 가짜 generate + `pool: null`). 통합 세션이 메인 트리에서 `npm start` 로 명세 7장 2번 순서를 확인한다
5. 클라이언트(UNITY-196) 전달: 같은 item 반복은 `ITEM_ALREADY_USED` 가 `NO_EVIDENCE_LEFT` 보다 우선(S2 보고 3장 A), 그리고 F1(응답 대기 중 증거 제출 잠금)

## 9. 문서 영향 (브레인 참고)

머지되면 사실이 달라지는 문서 — PR 에는 포함돼 있지 않다(S2 편집 범위 밖이므로 정상).

- `Docs/206_server.md:29` — 상수 표의 `EVIDENCE_PER_SUSPECT | 2` → `EVIDENCE_PER_SESSION | 1`, "변경 예정" 문구 제거, 비활성 세션 `evidence_left: 0` 규칙
- `Docs/Harness/Teammate_CLI_Guide.md:208` — `EVIDENCE_PER_SUSPECT` 언급
- `Docs/Planning/Plan_Presentation_2026-10-27.md:63` — "서버 수정이 필요하다" 문단(항목 T 완료 반영)
