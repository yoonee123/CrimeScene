# S2 후속 보고서: 심문 엔진 v2 서버 결함 수정 (S3 F1·F2·F3)

- 세션: `[S2 심문엔진v2 후속]`, 2026-09-11
- 수정 위치: S2 워크트리 `C:\Unity\Workspace\CrimeScene\.claude\worktrees\nice-dijkstra-37703a` (브랜치 `claude/nice-dijkstra-37703a`, HEAD fb946fa). **미커밋 상태 그대로.** git 조작 없음.
- 입력: S3 보고서 `Docs/Reviews/2026-09-11_S3_InterrogationEngineV2.md` (a-4, b F1~F3), 명세 `Docs/Specs/Interrogation_Engine_v2.md` 3-1·4장, S2 보고서 1장.
- 범위: F1·F2·F3 세 건만. F4~F7, 다른 기능·데이터·API 는 손대지 않았다. 의존성 추가 없음, ESM 유지, 이모지 없음.

**한 줄 결론: F1(pm2 진입점)·F2(동시 갱신 유실)·F3(reset 시 DB chat_count 미동기화) 모두 수정. `npm test` 55/55 (기존 51 + 신규 4). pm2 방식 기동 재현이 수정 전 실패 → 수정 후 성공. 통합(5-C) 시 pm2 가 `server.js` 를 가리키도록 앱을 다시 등록해야 한다.**

---

## 1. 변경 파일·줄 요약

| 파일 | 상태 | 변경 |
|---|---|---|
| `Server/server.js` | **신규** | pm2·`npm start` 진입점. `import { main } from "./index.js"; main().catch(... exit(1))` 만 담는다 (9줄) |
| `Server/index.js` | 수정 | F1: `main` 을 `export` (`:470`). `isMain` 가드는 그대로 유지 (`:500`, 주석 추가) → `node index.js` 직접 실행도 계속 동작. `server.js` 로 실행하면 argv[1] 이 server.js 라 가드가 false, 이중 기동 없음. 파일 머리 주석 갱신 (`:3-4`) |
| | | F3: `syncChatCount` 를 `createStartHandler` 안의 클로저에서 모듈 수준 공용 함수로 올림 (`:98-116`, 시그니처 `syncChatCount({ pool, logger, tag }, id, sessionsUsed)`, 경고 로그 접두어 `[start]`/`[reset]`). `createStartHandler` 는 같은 함수를 `tag:"start"` 로 호출 (`:138`). `createResetHandler({ store, pool = null, logger })` 가 `store.reset` 뒤 `syncChatCount(..., id, state.sessions_used)` (= 0) 호출 (`:352, :362`). 실패는 경고만, 200 유지. `createApp` 이 reset 라우트에 `pool` 전달 (`:389`) |
| `Server/lib/state.js` | 수정 | F2: `commit(build)` 헬퍼 추가 (`:98-110`). `writeQueue.then(async () => { nextRoot = build(root); await writeAtomic(clone); root = nextRoot; })` 로 **읽기-수정-저장-교체 전체를 큐에서 직렬화**. `build` 는 큐 차례가 왔을 때의 최신 `root` 를 받는다. `update`(`:158`)·`setAccusation`(`:172`)·`reset`(`:182`) 세 함수가 이 헬퍼로 처리. 저장 실패 시 `root` 불변 + 다음 갱신 계속 진행(기존 `persist` 규칙과 동일). 반환값 형식 무변경. `persist` 는 `load()` 가 계속 쓴다. 머리 주석 갱신 (`:4-5`) |
| `Server/package.json` | 수정 | `"start": "node server.js"` (`:8`). `test` 스크립트·의존성 무변경 |
| `Server/test/state.test.js` | 수정 | F2 회귀 3건 추가 (`:124-165`): (a) 다른 용의자 두 `update` 를 `Promise.all` → 메모리·파일 모두 77/66, (b) 같은 용의자 `questions_left` 8 에서 −1 두 번 동시 → 6 (파일도 6), (c) `filePath:null` 에서 (a) 성립 |
| `Server/test/api.test.js` | 수정 | F3 회귀 1건 추가 (`:450-472`): 가짜 pool 로 `reset-tension` 뒤 마지막 쿼리가 `UPDATE interrogation_log SET chat_count = ? ...` + params `[0, "swan"]` 인지 확인. 이어서 `pool.query` 를 던지게 바꿔도 200 이고 메모리 `sessions_used` 는 0 인지 확인 |

API 응답 형식·경로·상태 코드는 바뀌지 않았다. 기존 테스트 51건은 수정 없이 그대로 통과한다.

### F2 헬퍼 (state.js)

```js
function commit(build) {
    const run = writeQueue.then(async () => {
        const nextRoot = build(root);          // 큐 차례가 왔을 때의 최신 root 기준
        await writeAtomic(deepClone(nextRoot)); // filePath 없으면 즉시 반환
        root = nextRoot;                        // 저장 성공 시에만 교체
        return nextRoot;
    });
    writeQueue = run.catch(() => {});           // 실패해도 다음 갱신은 진행
    return run;
}
```

S3 F2 "참고" 항목(chat 핸들러가 호출 전 스냅샷의 `turn.next` 를 mutator 안에서 쓰는 의미론)은 이번 범위 밖이라 그대로 두었다.

---

## 2. F1 재현 (전·후)

래퍼 `pm2like.cjs` (세션 스크래치 폴더, 저장소 밖): pm2 `ProcessContainerFork.js` 와 같이 CJS 에서 `import(pathToFileURL(process.env.pm_exec_path))` 로 앱을 로드하고 2.5초 뒤 `GET /api/interrogation/state/swan` 을 시도한다. 상태 파일은 `INTERROGATION_STATE_FILE` 로 스크래치 폴더를 가리켰다. (`API key should be set` 경고 줄은 .env 가 없어 나오는 것으로 생략.)

### 수정 전

```
=== BEFORE A) 래퍼 동적 import -> index.js ===
argv[1] = ...\scratchpad\pm2like.cjs
pm_exec_path = .../nice-dijkstra-37703a/Server/index.js
module evaluated
GET state/swan -> 연결 실패: ECONNREFUSED
exit=0
상태 파일: ls: cannot access '.../before_A.json': No such file or directory     <- main() 미실행

=== BEFORE B) node index.js 직접 ===
{"success":true,"suspect_id":"swan","sessions_used":0,"sessions_left":2,"session_active":false,...
[state] 상태 파일이 없어 초기화했습니다: .../before_B.json
  CRIME SCENE 통합 API 서버 구동 완료 (Port: 3982, 심문 엔진 v2)
```

### 수정 후

```
=== AFTER A) 래퍼 동적 import -> server.js ===
argv[1] = ...\scratchpad\pm2like.cjs
pm_exec_path = .../nice-dijkstra-37703a/Server/server.js
module evaluated
[state] 상태 파일이 없어 초기화했습니다: .../after_A.json
==================================================
  CRIME SCENE 통합 API 서버 구동 완료 (Port: 3983, 심문 엔진 v2)
  상태 파일: .../after_A.json
==================================================
GET state/swan -> 200 {"success":true,"suspect_id":"swan","sessions_used":0,"sessions_left":2,...
exit=0
상태 파일: .../after_A.json                                                     <- 생성됨

=== AFTER B) node index.js 직접 ===
{"success":true,"suspect_id":"swan","sessions_used":0,"sessions_left":2,"session_active":false,...
[state] 상태 파일이 없어 초기화했습니다: .../after_B.json
  CRIME SCENE 통합 API 서버 구동 완료 (Port: 3984, 심문 엔진 v2)

=== AFTER C) npm start (node server.js) ===
{"success":true,"suspect_id":"swan","sessions_used":0,"sessions_left":2,"session_active":false,...
> crimescene@1.0.0 start
> node server.js
[state] 상태 파일이 없어 초기화했습니다: .../after_C.json
  CRIME SCENE 통합 API 서버 구동 완료 (Port: 3985, 심문 엔진 v2)
```

세 방식 모두 "구동 완료" 1회씩만 출력됐다 (이중 기동 없음). 재현에 쓴 서버 프로세스는 모두 종료했다.

문법 검사: `node --check` index.js / server.js / lib/state.js / test/state.test.js / test/api.test.js 모두 OK. 규약 검사: 변경 6개 파일에 이모지 없음, `require(` 없음.

---

## 3. `npm test` 원문 (`cd <S2 워크트리>\Server && npm test`)

```
> crimescene@1.0.0 test
> node --test test/*.test.js

✔ start: 세션 시작 요약, 별칭 경로, chat_count 를 sessions_used 로 동기화 (61.4834ms)
✔ start: 세션 2회 소진 후 409 NO_SESSIONS_LEFT (22.8636ms)
✔ 미등록 suspect_id 는 모든 경로에서 400 (41.3864ms)
✔ chat: 활성 세션 없으면 409 NO_QUESTIONS_LEFT, 빈 요청은 400 (17.3357ms)
✔ chat: 기존 응답 필드 유지 + 신규 필드, 점수 반영, 기록 누적 (17.9558ms)
✔ chat: 압박 포인트 키워드 없는 15점 이상은 10으로, 세션 바닥 적용 (18.0691ms)
✔ chat: 질문 소진 시 세션 자동 종료, 이후 409 (65.2077ms)
✔ chat: 증거 등급 반영, 총 2회 제한, 같은 item 재제출 거절 (질문 미소비) (24.3632ms)
✔ chat: 누설 주사위와 사다리 순서, 누설 턴 bpm 스파이크 (23.5653ms)
✔ chat: 40 미만에서는 주사위를 굴려도 누설 지시가 없다 (4.5075ms)
✔ chat: 생성 실패 시 500, 상태 불변 (질문·긴장도·기록) (4.7817ms)
✔ chat: JSON 이 아닌 응답은 원문을 대사로, pressure 0 (4.4724ms)
✔ end: 남은 질문 소멸, 비활성 시 200 무시 (6.7937ms)
✔ state: 전체 상태 (history 포함) (8.1618ms)
✔ accuse: 세션 미소진 409, 전부 소진 후 진범 판정, 2회째 409 (115.9801ms)
✔ accuse: 진범 지목은 true_ending (4.1997ms)
✔ reset-tension: 해당 용의자 전체 초기화, 지목 기록 해제 (7.7526ms)
✔ reset-tension: interrogation_log.chat_count 를 0 으로 동기화, DB 실패 시에도 200 (11.4315ms)
✔ interrogation-log 호환 경로와 DB 경로 ORDER BY (4.7028ms)
✔ 스키마: 필수 필드 4개, emotion enum (1.4795ms)
✔ 밴드 규칙 경계 (0.1594ms)
✔ 시스템 프롬프트: persona·압박 포인트·흘린 비밀·누설 지시·밴드·출력 규칙 순서 (0.416ms)
✔ 시스템 프롬프트: 누설 불허 시 -1 지시, 진범 마지막 단은 killerTell 안내 (0.1545ms)
✔ 시스템 프롬프트: 증거 판정 문구 (0.1563ms)
✔ 사용자 프롬프트: 기록 교대 + 이번 질문/증거 (0.143ms)
✔ playerTurnText (0.1086ms)
✔ parseModelResponse: 정상·폴백 (0.2315ms)
✔ 파일 없음 -> 캐릭터별 시작 긴장도로 초기화하고 파일 생성 (7.6284ms)
✔ update 후 새 저장소로 복원하면 같은 상태 (14.7684ms)
✔ get 은 복제본을 돌려준다 (외부 변경이 상태에 반영되지 않음) (0.2473ms)
✔ 손상된 파일은 백업 후 초기화 (4.9001ms)
✔ 필드가 빠진 파일은 기본값으로 보완 (2.1219ms)
✔ reset: 해당 용의자만 초기값, 지목 기록도 지움, 다른 용의자는 유지 (0.4015ms)
✔ 알 수 없는 ID 는 예외 (0.2746ms)
✔ 저장 실패 시 메모리 상태 불변 (4.9661ms)
✔ 동시 update: 서로 다른 용의자 두 갱신이 모두 반영된다 (파일 저장소) (12.3318ms)
✔ 동시 update: 같은 용의자 questions_left -1 두 번이면 8 -> 6 (13.4883ms)
✔ 동시 update: 메모리 전용 저장소(filePath null)에서도 두 용의자 갱신이 모두 반영된다 (0.3314ms)
✔ 용의자 5명, 필수 필드 (1.7233ms)
✔ 시작 긴장도 N2 (0.1211ms)
✔ 진범은 beautiful 한 명, killerTell 보유 (0.0988ms)
✔ 사다리 순서: index 0..n 연속, 진범은 killerTell 이 마지막 단 (0.1655ms)
✔ 별칭 해석과 미등록 ID (0.1076ms)
✔ 증거 등급 표: 값이 유효하고 미등록 조합은 irrelevant (0.1258ms)
✔ clampPressure: 정수·범위 클램프, 비숫자는 0 (1.4063ms)
✔ guardPressure: 압박 포인트 키워드 없이 15 이상이면 10, 키워드 있으면 유지 (0.2068ms)
✔ roundHalfEven: .5 는 짝수 쪽, 나머지는 일반 반올림 (0.103ms)
✔ evidenceDelta: 명세 2-2 예시 값 (0.2158ms)
✔ applyTurn: 총 변화 클램프 -15 ~ +35 (0.1278ms)
✔ applyTurn: 세션 시작 긴장도 아래로 내려가지 않는다 (바닥) (0.0788ms)
✔ applyTurn: 상한 100 (0.1412ms)
✔ leakProbability: 경계값 (0.1527ms)
✔ rollLeak: 남은 비밀 없으면 false, 주사위 경계 (0.1581ms)
✔ tensionToBpm: 명세 2-5 곡선 (0.2306ms)
✔ bpmForTurn: 누설 턴 +15 (0.1219ms)
ℹ tests 55
ℹ suites 0
ℹ pass 55
ℹ fail 0
ℹ cancelled 0
ℹ skipped 0
ℹ todo 0
ℹ duration_ms 713.3693
--- exit: 0
```

신규 4건: `동시 update: ...` 3건 (state.test.js), `reset-tension: interrogation_log.chat_count 를 0 으로 동기화, DB 실패 시에도 200` (api.test.js).

---

## 4. `git diff --stat` (S2 워크트리, 미커밋 상태 그대로)

S2 브랜치 HEAD(fb946fa) 는 `origin/main`(b82eb0f) 보다 문서 커밋 4개가 뒤에 있어 `git diff --stat origin/main` 에는 `Docs/` 삭제가 섞여 나온다. 실제 작업 변경은 HEAD 대비 diff + 미추적 파일이다.

```
$ git status --short
 M .gitignore
 M Server/index.js
 M Server/package.json
?? Docs/Reviews/2026-09-11_S2_InterrogationEngineV2.md
?? Docs/Reviews/2026-09-11_S2_InterrogationEngineV2_S3Handoff.md
?? Docs/Reviews/2026-09-11_S2_InterrogationEngineV2_Fix.md      <- 이 보고서
?? Server/data/
?? Server/lib/
?? Server/server.js
?? Server/test/

$ git diff --stat HEAD
 .gitignore          |   4 +
 Server/index.js     | 875 ++++++++++++++++++++++++++++------------------------
 Server/package.json |   4 +-
 3 files changed, 476 insertions(+), 407 deletions(-)

$ git ls-files --others --exclude-standard Server
Server/data/suspects.js
Server/lib/prompt.js
Server/lib/state.js
Server/lib/tension.js
Server/server.js
Server/test/api.test.js
Server/test/prompt.test.js
Server/test/state.test.js
Server/test/suspects.test.js
Server/test/tension.test.js

$ git diff --stat origin/main   (참고: Docs 항목은 브랜치가 뒤처져서 나오는 것, 작업 변경 아님)
 .gitignore                             |   4 +
 Docs/100_game_design.md                |  36 +-
 Docs/206_server.md                     |   1 -
 Docs/README.md                         |   4 -
 Docs/Reviews/2026-09-11_DB_Requests.md |  99 ----
 Docs/Specs/Interrogation_Engine_v2.md  | 187 -------
 Server/index.js                        | 875 ++++++++++++++++++---------------
 Server/package.json                    |   4 +-
 8 files changed, 493 insertions(+), 717 deletions(-)
```

`Server/data/interrogation_state.json` 은 생성되지 않았다 (재현은 모두 스크래치 폴더 경로 사용). `package-lock.json` 무변경.

---

## 5. 통합 세션(5-C) 이 알아야 할 것

1. **pm2 는 `server.js` 를 가리켜야 한다.** 기존 앱이 `index.js` 로 등록돼 있으면 `pm2 restart` 만으로는 F1 이 그대로다. 배포 시:
   ```
   cd Server && npm ci
   pm2 delete <앱>
   pm2 start server.js --name <앱>        # 또는: pm2 start npm --name <앱> -- start
   pm2 save
   pm2 logs <앱> --lines 30               # "CRIME SCENE 통합 API 서버 구동 완료 ... 심문 엔진 v2" 와 "상태 파일: ..." 확인, 재시작 루프 없음
   ```
   `node index.js` 직접 실행은 종전대로 동작하므로 로컬 Gemini 왕복 확인(체크리스트 1)은 어느 쪽으로 해도 된다.
2. **S3 재검증 항목**: `npm test` 55/55, a-4 A) 방식 재현을 `pm_exec_path=.../Server/server.js` 로 (index.js 로 하면 여전히 listen 되지 않는 것이 정상: 그 경로는 pm2 가 쓰지 않는다).
3. **F3 로 인해 체크리스트 5 가 바뀐다.** 배포 직후 기존 DB 값(v1 의 chat 누적 수)을 0 으로 맞추는 `UPDATE interrogation_log SET chat_count = 0;` 는 여전히 한 번 필요하다. 그 뒤로는 `POST /api/reset-tension {suspect_id}` 가 해당 용의자의 `chat_count` 를 0 으로 되돌리므로 수동 UPDATE 를 반복할 필요가 없다.
4. 커밋 시 이 워크트리의 미추적 파일(`Server/data/`, `Server/lib/`, `Server/test/`, `Server/server.js`, `Docs/Reviews/2026-09-11_S2_*.md`)과 수정 3개(`.gitignore`, `Server/index.js`, `Server/package.json`)를 함께 올린다. 브랜치는 origin/main 보다 뒤처져 있으므로 origin/main 위에 얹거나 rebase 한다 (충돌 파일 없음: Docs 는 이 브랜치에서 손대지 않았다).
5. 통합 후 `pm2 describe <앱>` 의 `script path` 가 `.../Server/server.js` 인지 확인해 체크리스트 2 에 남긴다.
