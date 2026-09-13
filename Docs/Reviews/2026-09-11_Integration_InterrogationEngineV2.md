# [통합] 심문 엔진 v2 서버 통합 보고서 (2026-09-11)

- 세션: `[통합] 심문 엔진 v2 서버`. 워크트리 `.claude/worktrees/gifted-noether-b39305`, 브랜치 `feat/interrogation-engine-v2` (origin/main `b82eb0f` 에서 분기).
- 입력: S2 워크트리 `nice-dijkstra-37703a` 의 미커밋 구현·수정본, S3 보고서 `2026-09-11_S3_InterrogationEngineV2.md` (조건부 채택), S2 후속 보고서 `2026-09-11_S2_InterrogationEngineV2_Fix.md` (F1·F2·F3 수정).
- 사용자 결정으로 S3 재검증 세션을 생략하고, 이 세션이 아래 3장 검증을 직접 돌렸다. 새 기능·수정은 추가하지 않았다. F4~F7 은 후속 라운드로 이월.
- 클라이언트(`Assets/`)·씬·프리팹 무수정. Unity MCP 미사용 (필요 없음). Play Mode 확인은 머지 후 사용자가 메인 트리에서 한다.

**한 줄 결론: 서버 v2 를 origin/main 위에 그대로 올렸다. `npm test` 55/55, pm2 fork 재현(`server.js`)·`node index.js`·`npm start` 3방식 모두 기동·`GET /api/interrogation/state/swan` 200·`tension 25`·구동 로그 1회. Gemini 실왕복은 키가 없어 미실행. 배포 시 pm2 앱을 `server.js` 로 재등록해야 한다.**

---

## 1. 가져온 파일

S2 워크트리(`C:\Unity\Workspace\CrimeScene\.claude\worktrees\nice-dijkstra-37703a`)에서 복사. 그 워크트리에서는 git 명령을 실행하지 않았다 (`git status`·`git diff` 읽기만).

| 구분 | 파일 | 비고 |
|---|---|---|
| 수정 | `.gitignore` | origin/main 것 위에 S2 diff 2줄(+주석 1줄)만 추가: `Server/data/*.json`, `Server/data/*.json.*` |
| 수정 | `Server/index.js` | v2 재작성 (S2 워크트리 파일과 `diff` 동일 확인) |
| 수정 | `Server/package.json` | `start: node server.js`, `test: node --test test/*.test.js` |
| 신규 | `Server/server.js` | pm2·`npm start` 진입점 (S3 F1) |
| 신규 | `Server/lib/tension.js`, `Server/lib/state.js`, `Server/lib/prompt.js` | 엔진 코어·상태 영속화·프롬프트 |
| 신규 | `Server/data/suspects.js` | 용의자 데이터 (추적 대상) |
| 신규 | `Server/test/{api,state,prompt,suspects,tension}.test.js` | 55 테스트 |
| 문서 | `Docs/Reviews/2026-09-11_S2_InterrogationEngineV2.md`, `..._S3Handoff.md`, `..._Fix.md` | S2 워크트리 |
| 문서 | `Docs/Reviews/2026-09-11_S3_InterrogationEngineV2.md` | S3 워크트리 `bold-bohr-52fb66` |

가져오지 않은 것: `Server/node_modules`, `Server/data/*.json*`(상태 파일, `.gitignore` 대상), `Server/package-lock.json`(S2 워크트리 것과 origin/main 것이 `diff` 로 동일 → 의존성 무변경 확인).

### `git diff --stat origin/main` (스테이지 기준)

```
 .gitignore                                         |   4 +
 .../Reviews/2026-09-11_S2_InterrogationEngineV2.md | 507 ++++++++++++
 .../2026-09-11_S2_InterrogationEngineV2_Fix.md     | 242 ++++++
 ...026-09-11_S2_InterrogationEngineV2_S3Handoff.md |  52 ++
 .../Reviews/2026-09-11_S3_InterrogationEngineV2.md | 330 ++++++++
 Server/data/suspects.js                            | 208 +++++
 Server/index.js                                    | 875 +++++++++++----------
 Server/lib/prompt.js                               | 170 ++++
 Server/lib/state.js                                | 200 +++++
 Server/lib/tension.js                              | 127 +++
 Server/package.json                                |   4 +-
 Server/server.js                                   |   9 +
 Server/test/api.test.js                            | 484 ++++++++++++
 Server/test/prompt.test.js                         |  99 +++
 Server/test/state.test.js                          | 164 ++++
 Server/test/suspects.test.js                       |  79 ++
 Server/test/tension.test.js                        | 109 +++
 17 files changed, 3256 insertions(+), 407 deletions(-)
```

스테이지에 `.json` 파일은 `Server/package.json` 뿐이다 (상태 파일 미포함).

---

## 2. 범위 확인

`git status` 결과가 `.gitignore`, `Server/`, `Docs/Reviews/` 뿐이다. `Assets/`, `Packages/`, `ProjectSettings/` 무변경.

---

## 3. 검증 원문 (S3 재검증 대체)

환경: Windows 11, Node v24.20.0, npm 11.19.0, Git Bash. 워크트리 `Server/` 에서 `npm ci` 후 실행.

### 3-1. `npm ci` → `npm test`

```

> crimescene@1.0.0 test
> node --test test/*.test.js

✔ start: 세션 시작 요약, 별칭 경로, chat_count 를 sessions_used 로 동기화 (69.3605ms)
✔ start: 세션 2회 소진 후 409 NO_SESSIONS_LEFT (30.6212ms)
✔ 미등록 suspect_id 는 모든 경로에서 400 (41.347ms)
✔ chat: 활성 세션 없으면 409 NO_QUESTIONS_LEFT, 빈 요청은 400 (11.8371ms)
✔ chat: 기존 응답 필드 유지 + 신규 필드, 점수 반영, 기록 누적 (8.3503ms)
✔ chat: 압박 포인트 키워드 없는 15점 이상은 10으로, 세션 바닥 적용 (9.3264ms)
✔ chat: 질문 소진 시 세션 자동 종료, 이후 409 (55.6917ms)
✔ chat: 증거 등급 반영, 총 2회 제한, 같은 item 재제출 거절 (질문 미소비) (29.0379ms)
✔ chat: 누설 주사위와 사다리 순서, 누설 턴 bpm 스파이크 (17.9615ms)
✔ chat: 40 미만에서는 주사위를 굴려도 누설 지시가 없다 (7.1642ms)
✔ chat: 생성 실패 시 500, 상태 불변 (질문·긴장도·기록) (6.2012ms)
✔ chat: JSON 이 아닌 응답은 원문을 대사로, pressure 0 (4.7501ms)
✔ end: 남은 질문 소멸, 비활성 시 200 무시 (12.2033ms)
✔ state: 전체 상태 (history 포함) (11.8744ms)
✔ accuse: 세션 미소진 409, 전부 소진 후 진범 판정, 2회째 409 (182.0943ms)
✔ accuse: 진범 지목은 true_ending (6.0758ms)
✔ reset-tension: 해당 용의자 전체 초기화, 지목 기록 해제 (18.2505ms)
✔ reset-tension: interrogation_log.chat_count 를 0 으로 동기화, DB 실패 시에도 200 (11.7323ms)
✔ interrogation-log 호환 경로와 DB 경로 ORDER BY (4.0762ms)
✔ 스키마: 필수 필드 4개, emotion enum (1.011ms)
✔ 밴드 규칙 경계 (0.1332ms)
✔ 시스템 프롬프트: persona·압박 포인트·흘린 비밀·누설 지시·밴드·출력 규칙 순서 (0.3687ms)
✔ 시스템 프롬프트: 누설 불허 시 -1 지시, 진범 마지막 단은 killerTell 안내 (0.1478ms)
✔ 시스템 프롬프트: 증거 판정 문구 (0.164ms)
✔ 사용자 프롬프트: 기록 교대 + 이번 질문/증거 (0.163ms)
✔ playerTurnText (0.1151ms)
✔ parseModelResponse: 정상·폴백 (0.3722ms)
✔ 파일 없음 -> 캐릭터별 시작 긴장도로 초기화하고 파일 생성 (9.5845ms)
✔ update 후 새 저장소로 복원하면 같은 상태 (16.3016ms)
✔ get 은 복제본을 돌려준다 (외부 변경이 상태에 반영되지 않음) (0.2384ms)
✔ 손상된 파일은 백업 후 초기화 (4.7081ms)
✔ 필드가 빠진 파일은 기본값으로 보완 (2.29ms)
✔ reset: 해당 용의자만 초기값, 지목 기록도 지움, 다른 용의자는 유지 (0.6499ms)
✔ 알 수 없는 ID 는 예외 (0.4047ms)
✔ 저장 실패 시 메모리 상태 불변 (3.7788ms)
✔ 동시 update: 서로 다른 용의자 두 갱신이 모두 반영된다 (파일 저장소) (14.0595ms)
✔ 동시 update: 같은 용의자 questions_left -1 두 번이면 8 -> 6 (13.961ms)
✔ 동시 update: 메모리 전용 저장소(filePath null)에서도 두 용의자 갱신이 모두 반영된다 (0.3484ms)
✔ 용의자 5명, 필수 필드 (2.3891ms)
✔ 시작 긴장도 N2 (0.1355ms)
✔ 진범은 beautiful 한 명, killerTell 보유 (0.1062ms)
✔ 사다리 순서: index 0..n 연속, 진범은 killerTell 이 마지막 단 (0.2265ms)
✔ 별칭 해석과 미등록 ID (0.1583ms)
✔ 증거 등급 표: 값이 유효하고 미등록 조합은 irrelevant (0.189ms)
✔ clampPressure: 정수·범위 클램프, 비숫자는 0 (1.4957ms)
✔ guardPressure: 압박 포인트 키워드 없이 15 이상이면 10, 키워드 있으면 유지 (0.2633ms)
✔ roundHalfEven: .5 는 짝수 쪽, 나머지는 일반 반올림 (0.1767ms)
✔ evidenceDelta: 명세 2-2 예시 값 (0.3875ms)
✔ applyTurn: 총 변화 클램프 -15 ~ +35 (0.227ms)
✔ applyTurn: 세션 시작 긴장도 아래로 내려가지 않는다 (바닥) (0.0926ms)
✔ applyTurn: 상한 100 (0.0833ms)
✔ leakProbability: 경계값 (0.1533ms)
✔ rollLeak: 남은 비밀 없으면 false, 주사위 경계 (0.1782ms)
✔ tensionToBpm: 명세 2-5 곡선 (0.1987ms)
✔ bpmForTurn: 누설 턴 +15 (0.0999ms)
ℹ tests 55
ℹ suites 0
ℹ pass 55
ℹ fail 0
ℹ cancelled 0
ℹ skipped 0
ℹ todo 0
ℹ duration_ms 775.3447
```

결과: **55/55 통과** (fail 0, skipped 0).

### 3-2. 기동 재현 (4 케이스)

pm2 fork 모드는 CJS 컨테이너가 ESM 스크립트를 동적 `import` 하므로, 저장소 밖(세션 스크래치)에 같은 동작의 래퍼를 두고 재현했다.

```js
// pm2_fork_wrapper.cjs
const { pathToFileURL } = require("url");
console.log("[wrapper] argv[1]=", process.argv[1], "pm_exec_path=", process.env.pm_exec_path);
import(pathToFileURL(process.env.pm_exec_path).href).catch(e => { console.error("[wrapper] import 실패:", e); process.exit(1); });
```

각 케이스: `PORT=<빈 포트> INTERROGATION_STATE_FILE=<스크래치>/state_<케이스>.json` 으로 기동 → 3초 뒤 `GET /api/interrogation/state/swan` → 로그의 "구동 완료" 줄 수 → 프로세스 종료(포트 기준 `Stop-Process`). `.env` 는 없으므로 DB·Gemini 키 없이 기동 ("API key should be set" 경고는 SDK 가 찍는 것으로, 기동을 막지 않는다).

| 케이스 | 명령 | HTTP | tension | 구동 로그 | 상태 파일 생성 |
|---|---|---|---|---|---|
| A. pm2 fork 래퍼 → `server.js` | `pm_exec_path=<abs>/Server/server.js node pm2_fork_wrapper.cjs` | **200** | **25** | 1회 | 생성(1647B) |
| B. pm2 fork 래퍼 → `index.js` | `pm_exec_path=<abs>/Server/index.js node pm2_fork_wrapper.cjs` | 000 (listen 안 됨) | - | 0회 | 없음 |
| C. 직접 실행 | `node index.js` | **200** | **25** | 1회 | 생성 |
| D. npm | `npm start` (→ `node server.js`) | **200** | **25** | 1회 | 생성 |

B 는 S3 F1 의 원래 증상 그대로이며, pm2 를 `index.js` 로 등록하면 안 된다는 근거다 (예상된 결과). A·C·D 가 정상.

응답 본문 (A·C·D 동일):

```json
{"success":true,"suspect_id":"swan","sessions_used":0,"sessions_left":2,"session_active":false,"questions_left":0,"evidence_left":2,"tension":25,"bpm":75,"state":{"suspect_id":"swan","tension":25,"sessions_used":0,"session_active":false,"questions_left":0,"session_start_tension":25,"evidence_left":2,"used_item_ids":[],"leaked_secrets":[],"history":[]}}
```

#### A. pm2 fork 래퍼 → server.js 로그 원문

```
[wrapper] argv[1]= C:\Users\User\AppData\Local\Temp\claude\C--Unity-Workspace-CrimeScene--claude-worktrees-gifted-noether-b39305\0c190302-751b-4638-bef0-d83fdabc4b6c\scratchpad\pm2_fork_wrapper.cjs pm_exec_path= C:/Unity/Workspace/CrimeScene/.claude/worktrees/gifted-noether-b39305/Server/server.js
◇ injected env (0) from .env // tip: ◈ secrets for agents [www.dotenvx.com]
[state] 상태 파일이 없어 초기화했습니다: C:/Users/User/AppData/Local/Temp/claude/C--Unity-Workspace-CrimeScene--claude-worktrees-gifted-noether-b39305/0c190302-751b-4638-bef0-d83fdabc4b6c/scratchpad/state_pm2fork_server.json
API key should be set when using the Gemini API.
API key should be set when using the Gemini API.
==================================================
  CRIME SCENE 통합 API 서버 구동 완료 (Port: 3901, 심문 엔진 v2)
  상태 파일: C:/Users/User/AppData/Local/Temp/claude/C--Unity-Workspace-CrimeScene--claude-worktrees-gifted-noether-b39305/0c190302-751b-4638-bef0-d83fdabc4b6c/scratchpad/state_pm2fork_server.json
==================================================
```

#### B. pm2 fork 래퍼 → index.js 로그 원문 (listen 되지 않음, 정상)

```
[wrapper] argv[1]= C:\Users\User\AppData\Local\Temp\claude\C--Unity-Workspace-CrimeScene--claude-worktrees-gifted-noether-b39305\0c190302-751b-4638-bef0-d83fdabc4b6c\scratchpad\pm2_fork_wrapper.cjs pm_exec_path= C:/Unity/Workspace/CrimeScene/.claude/worktrees/gifted-noether-b39305/Server/index.js
```

#### C. `node index.js` 로그 원문

```
◇ injected env (0) from .env // tip: ◈ secrets for agents [www.dotenvx.com]
[state] 상태 파일이 없어 초기화했습니다: C:/Users/User/AppData/Local/Temp/claude/C--Unity-Workspace-CrimeScene--claude-worktrees-gifted-noether-b39305/0c190302-751b-4638-bef0-d83fdabc4b6c/scratchpad/state_node_index.json
API key should be set when using the Gemini API.
API key should be set when using the Gemini API.
==================================================
  CRIME SCENE 통합 API 서버 구동 완료 (Port: 3903, 심문 엔진 v2)
  상태 파일: C:/Users/User/AppData/Local/Temp/claude/C--Unity-Workspace-CrimeScene--claude-worktrees-gifted-noether-b39305/0c190302-751b-4638-bef0-d83fdabc4b6c/scratchpad/state_node_index.json
==================================================
```

#### D. `npm start` 로그 원문

```

> crimescene@1.0.0 start
> node server.js

◇ injected env (0) from .env // tip: ◈ encrypted .env [www.dotenvx.com]
[state] 상태 파일이 없어 초기화했습니다: C:/Users/User/AppData/Local/Temp/claude/C--Unity-Workspace-CrimeScene--claude-worktrees-gifted-noether-b39305/0c190302-751b-4638-bef0-d83fdabc4b6c/scratchpad/state_npm_start.json
API key should be set when using the Gemini API.
API key should be set when using the Gemini API.
==================================================
  CRIME SCENE 통합 API 서버 구동 완료 (Port: 3904, 심문 엔진 v2)
  상태 파일: C:/Users/User/AppData/Local/Temp/claude/C--Unity-Workspace-CrimeScene--claude-worktrees-gifted-noether-b39305/0c190302-751b-4638-bef0-d83fdabc4b6c/scratchpad/state_npm_start.json
==================================================
```

띄운 프로세스는 모두 종료했다 (포트 3901~3904 listen 없음 확인).

### 3-3. Gemini 실왕복

**키 없음, 미실행.** 메인 트리·S2 워크트리·이 워크트리 어디에도 `Server/.env` 가 없다. 실제 대사·pressure·emotion 확인은 배포 후 사용자 체크리스트 5(Unity Play Mode 심문 1세션)에서 한다.

---

## 4. 사용자 배포 체크리스트

1. EC2: `pm2 list`·`pm2 describe <앱>` 로 현재 앱 이름·script path 기록. `git pull` → `cd Server && npm ci`.
2. `pm2 delete <앱>` → `pm2 start server.js --name <앱>` → `pm2 save` → `pm2 logs <앱> --lines 30` 에서 "구동 완료 ... 심문 엔진 v2" 와 "상태 파일: ..." 확인, 재시작 루프(↺) 없음. (`pm2 restart` 만으로는 S3 F1 이 그대로다.)
3. `curl http://15.165.65.99:3000/api/interrogation/state/swan` → `tension 25`. `ls -la Server/data/` 에 `interrogation_state.json` 생성·쓰기 권한 확인.
4. DB: `UPDATE interrogation_log SET chat_count = 0;` 1회 → `GET /api/suspects/interrogate-count` 확인. 이후는 `POST /api/reset-tension` 이 용의자별로 0 으로 되돌린다.
5. Unity `Main_Scene` Play Mode 로 심문 1세션: 심문 버튼 → 채팅 8회 200(BPM·감정) → 9번째 409 → 닫기 → 재선택 시 `sessions_used 2`. 콘솔 에러 0건.
6. Node 18 이상. `.env` 에 `NODE_ENV=production` 은 선택. 상태 파일 경로는 `INTERROGATION_STATE_FILE` 로 덮어쓸 수 있다.

---

## 5. 이월 (이 PR 범위 밖)

- S3 F4(조작 방지 키워드 범위), F5(대사 90자 서버 강제), F6(`suspects.js` 문구 기획 검토), F7(클라이언트 로컬 BPM 초기값 등 6장 라운드).
- S3 F2 "참고": chat 핸들러가 호출 전 스냅샷 `turn.next` 를 mutator 안에서 쓰는 의미론. 클라이언트가 직렬화하므로 이번 라운드는 유지.
- S2 워크트리 `nice-dijkstra-37703a` 의 미커밋 변경과 S3 워크트리 `bold-bohr-52fb66` 는 머지 후 정리(사용자).
