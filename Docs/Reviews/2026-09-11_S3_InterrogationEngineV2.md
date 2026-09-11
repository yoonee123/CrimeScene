# S3 검증 보고서: 심문 엔진 v2 서버 (5-A 엔진 코어 + 5-B API)

- 세션: `[S3 검증] 심문 엔진 v2 서버`, 2026-09-11
- 검증 워크트리: `C:\Unity\Workspace\CrimeScene\.claude\worktrees\bold-bohr-52fb66` (브랜치 `claude/bold-bohr-52fb66`, base `origin/main` b82eb0f). 커밋·푸시 없음.
- 대상: S2 워크트리 `nice-dijkstra-37703a` 의 미커밋 변경 (`Server/`, `.gitignore`). 이 워크트리에 패치·복사로 재현했다.
- 입력: `CLAUDE.md` 2장·6-4·6-5, `Docs/Specs/Interrogation_Engine_v2.md`(확정), `Docs/100_game_design.md` 5장, S2 핸드오프 4장 5개 항목, S2 보고서.
- 원칙: 사용자가 확정한 13개 사안과 가정 14개는 타당성을 다시 묻지 않고 **구현이 그대로인지**만 봤다. 결함은 고치지 않고 파일·줄·이유만 적는다.

**한 줄 결론: 명세 공식·API·클라이언트 호환은 일치하고 `npm test` 51/51 통과. 다만 pm2 fork 모드에서 서버가 기동되지 않는 진입점 결함(🔴 F1) 하나와 동시 갱신 유실(🟠 F2) 하나가 있어, F1 을 고친 뒤 통합(5-C)에 들어가야 한다.**

---

## (a) 적용·테스트 원문

### a-1. 패치 적용

```
$ git fetch origin && git rev-parse --short HEAD origin/main
b82eb0f
b82eb0f
$ git -C ...\nice-dijkstra-37703a diff -- Server .gitignore > s2.patch
$ git apply --check s2.patch && git apply s2.patch      -> APPLIED
$ cp -r nice-dijkstra-37703a/Server/{lib,data,test} Server/   -> COPIED
$ git status --short
 M .gitignore
 M Server/index.js
 M Server/package.json
?? Server/data/
?? Server/lib/
?? Server/test/
$ git diff --stat origin/main
 .gitignore          |   4 +
 Server/index.js     | 874 ++++++++++++++++++++++++++++------------------------
 Server/package.json |   2 +-
 3 files changed, 472 insertions(+), 408 deletions(-)
$ git check-ignore -v Server/data/state.json
.gitignore:106:Server/data/*.json	Server/data/state.json
```

`Server/data/` 에는 `suspects.js` 만 있고 상태 파일은 없다 (테스트 후에도 생성되지 않음). `package.json` 변경은 `"test"` 스크립트 한 줄뿐, 의존성 무변경 (`package-lock.json` 무변경).

### a-2. 문법 검사·설치

```
$ node --version
v24.20.0
$ for f in index.js lib/*.js data/*.js; do node --check $f; done
OK index.js / OK lib/prompt.js / OK lib/state.js / OK lib/tension.js / OK data/suspects.js
$ npm install --no-audit --no-fund      (워크트리 로컬 node_modules, lock 무변경)
```

### a-3. `npm test` 원문

```
> crimescene@1.0.0 test
> node --test test/*.test.js

✔ start: 세션 시작 요약, 별칭 경로, chat_count 를 sessions_used 로 동기화 (251.0291ms)
✔ start: 세션 2회 소진 후 409 NO_SESSIONS_LEFT (29.7894ms)
✔ 미등록 suspect_id 는 모든 경로에서 400 (67.3273ms)
✔ chat: 활성 세션 없으면 409 NO_QUESTIONS_LEFT, 빈 요청은 400 (9.9227ms)
✔ chat: 기존 응답 필드 유지 + 신규 필드, 점수 반영, 기록 누적 (8.7801ms)
✔ chat: 압박 포인트 키워드 없는 15점 이상은 10으로, 세션 바닥 적용 (15.2435ms)
✔ chat: 질문 소진 시 세션 자동 종료, 이후 409 (89.764ms)
✔ chat: 증거 등급 반영, 총 2회 제한, 같은 item 재제출 거절 (질문 미소비) (29.6225ms)
✔ chat: 누설 주사위와 사다리 순서, 누설 턴 bpm 스파이크 (32.8095ms)
✔ chat: 40 미만에서는 주사위를 굴려도 누설 지시가 없다 (5.8538ms)
✔ chat: 생성 실패 시 500, 상태 불변 (질문·긴장도·기록) (6.2601ms)
✔ chat: JSON 이 아닌 응답은 원문을 대사로, pressure 0 (6.2995ms)
✔ end: 남은 질문 소멸, 비활성 시 200 무시 (21.0007ms)
✔ state: 전체 상태 (history 포함) (12.3097ms)
✔ accuse: 세션 미소진 409, 전부 소진 후 진범 판정, 2회째 409 (286.4331ms)
✔ accuse: 진범 지목은 true_ending (3.6666ms)
✔ reset-tension: 해당 용의자 전체 초기화, 지목 기록 해제 (19.3997ms)
✔ interrogation-log 호환 경로와 DB 경로 ORDER BY (7.5856ms)
✔ 스키마: 필수 필드 4개, emotion enum (1.5948ms)
✔ 밴드 규칙 경계 (0.1863ms)
✔ 시스템 프롬프트: persona·압박 포인트·흘린 비밀·누설 지시·밴드·출력 규칙 순서 (0.3896ms)
✔ 시스템 프롬프트: 누설 불허 시 -1 지시, 진범 마지막 단은 killerTell 안내 (0.145ms)
✔ 시스템 프롬프트: 증거 판정 문구 (0.1594ms)
✔ 사용자 프롬프트: 기록 교대 + 이번 질문/증거 (0.1508ms)
✔ playerTurnText (0.1209ms)
✔ parseModelResponse: 정상·폴백 (0.2475ms)
✔ 파일 없음 -> 캐릭터별 시작 긴장도로 초기화하고 파일 생성 (8.1976ms)
✔ update 후 새 저장소로 복원하면 같은 상태 (18.7573ms)
✔ get 은 복제본을 돌려준다 (외부 변경이 상태에 반영되지 않음) (0.3832ms)
✔ 손상된 파일은 백업 후 초기화 (13.7346ms)
✔ 필드가 빠진 파일은 기본값으로 보완 (2.6875ms)
✔ reset: 해당 용의자만 초기값, 지목 기록도 지움, 다른 용의자는 유지 (0.6088ms)
✔ 알 수 없는 ID 는 예외 (0.4285ms)
✔ 저장 실패 시 메모리 상태 불변 (6.0465ms)
✔ 용의자 5명, 필수 필드 (2.5716ms)
✔ 시작 긴장도 N2 (0.2155ms)
✔ 진범은 beautiful 한 명, killerTell 보유 (0.1603ms)
✔ 사다리 순서: index 0..n 연속, 진범은 killerTell 이 마지막 단 (0.2325ms)
✔ 별칭 해석과 미등록 ID (0.1673ms)
✔ 증거 등급 표: 값이 유효하고 미등록 조합은 irrelevant (0.1962ms)
✔ clampPressure: 정수·범위 클램프, 비숫자는 0 (1.4919ms)
✔ guardPressure: 압박 포인트 키워드 없이 15 이상이면 10, 키워드 있으면 유지 (0.2173ms)
✔ roundHalfEven: .5 는 짝수 쪽, 나머지는 일반 반올림 (0.1744ms)
✔ evidenceDelta: 명세 2-2 예시 값 (0.3455ms)
✔ applyTurn: 총 변화 클램프 -15 ~ +35 (0.2149ms)
✔ applyTurn: 세션 시작 긴장도 아래로 내려가지 않는다 (바닥) (0.1546ms)
✔ applyTurn: 상한 100 (0.1429ms)
✔ leakProbability: 경계값 (0.2141ms)
✔ rollLeak: 남은 비밀 없으면 false, 주사위 경계 (0.2742ms)
✔ tensionToBpm: 명세 2-5 곡선 (0.2751ms)
✔ bpmForTurn: 누설 턴 +15 (0.1861ms)
ℹ tests 51
ℹ suites 0
ℹ pass 51
ℹ fail 0
ℹ cancelled 0
ℹ skipped 0
ℹ todo 0
ℹ duration_ms 5772.095
--- exit: 0
```

### a-4. 추가 실행 검증 (S3 가 직접 돌린 재현, 스크립트는 세션 스크래치 폴더에만 둠)

**pm2 방식 기동 재현** (pm2 `ProcessContainerFork.js` 와 같이 CJS 래퍼가 `import(pathToFileURL(pm_exec_path))` 로 `index.js` 를 로드):

```
=== A) 래퍼가 동적 import (pm2 fork 모드와 동일) ===
argv[1] = ...\scratchpad\pm2like.cjs
exit=0                                  <- 3초 안에 프로세스 종료, listen 없음
상태 파일 미생성 (main 미실행)

=== B) 직접 실행 node index.js ===
curl /api/interrogation/state/swan -> {"success":true,"suspect_id":"swan",...,"tension":25,"bpm":75,...}
[state] 상태 파일이 없어 초기화했습니다: ...
  CRIME SCENE 통합 API 서버 구동 완료 (Port: 3979, 심문 엔진 v2)
```

**동시 갱신 재현** (`lib/state.js` 의 `update` 두 개를 `Promise.all` 로):

```
서로 다른 용의자 swan=77 / director=66 동시 갱신 -> 메모리 25 / 66, 파일 25 / 66   (swan 갱신 유실)
같은 용의자 questions_left 8 에서 -1 두 번 동시   -> 7 (기대 6)
메모리 전용 저장소(filePath:null)도 동일         -> 25 / 66
```

**규약 검사**: 신규·변경 Server 파일 10개에 이모지 없음(Node `\p{Extended_Pictographic}` 검사), `require(` 없음(ESM 유지), 외부 import 는 express·cors·dotenv·mysql2·node:* 뿐(의존성 추가 없음), 주석 한국어.

---

## (b) 발견 목록

심각도: 🔴 통합 차단 · 🟠 통합 전 수정 권고 · 🟡 후속 라운드/기획 확인 · 🟢 참고

### 🔴 F1. pm2 fork 모드에서 `main()` 이 실행되지 않아 서버가 기동되지 않는다

- 파일: `Server/index.js:495-501`
  ```js
  const isMain = process.argv[1] && import.meta.url === pathToFileURL(path.resolve(process.argv[1])).href;
  if (isMain) { main()... }
  ```
- 이유: pm2 는 node 인터프리터에서 `spawn(node, [..., ProcessContainerFork.js, ...args])` 로 자식을 띄우고, 그 안에서 `import(pathToFileURL(process.env.pm_exec_path))` 로 앱을 로드한다 (pm2 `lib/God/ForkMode.js`, `lib/ProcessContainerFork.js`, GitHub master 확인). 따라서 앱 안의 `process.argv[1]` 은 **ProcessContainerFork.js** 이고 `isMain` 은 false. `main()` 이 호출되지 않아 listen 도, 상태 파일 로드도 없이 모듈 평가만 끝나고 프로세스가 종료된다. pm2 는 이를 반복 재시작(errored/restart loop)으로 취급한다.
- 재현: a-4 A). 같은 방식의 래퍼로 띄우면 즉시 exit 0, 포트 응답 없음. 직접 `node index.js` 는 정상(a-4 B).
- 영향: 명세·핸드오프가 **pm2 배포를 확정**했으므로 5-C 배포가 그대로는 실패한다. `npm test` 는 `createApp` 만 import 하므로 잡히지 않는다.
- 제안 (S2, `Server/` 담당 정서윤): 다음 중 하나.
  1. **진입 파일 분리(권장)**: `Server/server.js` 를 새로 두고 `import { main } from "./index.js"; main();` 만 담는다. `index.js` 는 `main` 을 export 하고 `isMain` 블록을 지운다. `package.json` `"start": "node server.js"`, pm2 는 `server.js` 를 가리킨다. 테스트는 그대로 `index.js` 의 `createApp` 을 import.
  2. 최소 수정: 가드에 pm2 환경변수를 추가한다. `const self = fileURLToPath(import.meta.url); const isMain = [process.argv[1], process.env.pm_exec_path].filter(Boolean).some(p => path.resolve(p) === self);`
  - 어느 쪽이든 S3 가 a-4 A) 방식으로 재검증하고, 5-C 체크리스트에 `pm2 logs` 의 "구동 완료" 문구 확인을 넣는다.

### 🟠 F2. `state.js` `update()` 가 동시 호출 시 먼저 끝난 갱신을 덮어쓴다 (lost update)

- 파일: `Server/lib/state.js:143-155` (`update`), 같은 패턴 `157-162` (`setAccusation`), `165-177` (`reset`)
  ```js
  const draft = deepClone(root.suspects[id]);      // (1) 호출 시점 root 로 초안
  mutator(draft);
  const nextRoot = { ...root, suspects: { ...root.suspects, [id]: draft } };   // (2) 호출 시점 root 기반
  await persist(nextRoot);                         // (3) 여기서 양보
  root = nextRoot;                                 // (4) 완료 순서대로 통째로 교체
  ```
- 이유: 쓰기(`persist`)는 큐로 직렬화되지만 **읽기-수정-교체 구간은 직렬화되지 않는다.** 두 호출이 (3) 에서 겹치면 둘 다 같은 옛 `root` 로 `nextRoot` 를 만들고, 나중에 완료된 쪽의 `nextRoot` 가 앞선 쪽의 변경을 포함하지 않은 채 `root` 가 된다. 파일에도 마지막 것만 남는다. `filePath:null` 메모리 전용에서도 같다(a-4).
- 재현: a-4 "동시 갱신 재현". 서로 다른 용의자끼리도 유실된다.
- 영향: 
  - 현재 Unity 클라이언트 1대에서는 노출이 작다. `ChatManager.isProcessing` 이 chat 을 직렬화하고, `SuspectManager.PostInterrogateCount`(start) 는 용의자 입장 연출(수 초) 전에 보내지므로 chat 과 겹치지 않는다. `ResetTension` 도 `isProcessing` 중엔 거부한다.
  - 배포 서버(`15.165.65.99`)에 **팀원 둘 이상이 동시에 접속**해 서로 다른 용의자를 심문하면 긴장도·질문 수·기록이 유실된다. 같은 용의자면 `questions_left` 검사(호출 시점 state)와 감산이 어긋나 세션당 9개 이상 답할 수 있고, `history` 도 빠진다. 지목 기록(`setAccusation`)도 같은 창에 chat 이 겹치면 사라질 수 있다.
  - 핸드오프 2-6 "저장 성공 시에만 메모리 교체(실패 시 상태 불변)" 는 지켜지고 있다. 문제는 **동시성**뿐이다.
- 제안: 읽기-수정-저장-교체 전체를 큐(뮤텍스)에 태운다. 예: `update` 안에서 `writeQueue = writeQueue.then(async () => { const draft = deepClone(root.suspects[id]); mutator(draft); const next = {...}; await writeAtomic(deepClone(next)); root = next; return deepClone(draft); }).catch(...)`. `setAccusation`·`reset` 도 같은 헬퍼로. 회귀 테스트: `Promise.all` 로 두 `update` 를 걸고 둘 다 반영되는지(a-4 시나리오 3개). 이 수정은 API 동작을 바꾸지 않는다.
- 참고: chat 핸들러(`index.js:257-268`)는 mutator 안에서 `s.tension = turn.next` 처럼 호출 전 스냅샷 값을 쓰므로, F2 를 고쳐도 같은 용의자 동시 chat 은 "나중 요청이 먼저 요청의 긴장도 변화를 덮는" 의미론이 남는다. 클라이언트가 직렬화하므로 이번 라운드엔 두되 6장 라운드에서 서버 측 per-suspect 잠금 여부를 정한다.

### 🟡 F3. `reset-tension` 이 DB `interrogation_log.chat_count` 를 되돌리지 않는다

- 파일: `Server/index.js:350-365` (`createResetHandler` 에 `pool` 이 전달되지 않음), `385`
- 이유: 명세 3-1 "`chat_count` 는 `sessions_used` 와 같은 값으로 계속 갱신". reset 은 `sessions_used` 를 0 으로 만들지만 DB 는 그대로라 Jiho UI 가 "2번 심문한 용의자" 를 계속 표시한다. 다음 `start` 가 1 로 덮을 때까지 불일치.
- 영향: 디버그 전용 경로라 낮음. 5-C 체크리스트의 "`chat_count` 0 초기화" 를 수동으로 해야 하는 이유이기도 하다.
- 제안: `createResetHandler({ store, pool, logger })` 로 바꾸고 `syncChatCount(id, 0)` 를 호출(실패는 경고만, `start` 와 동일). 테스트 1건 추가.

### 🟡 F4. 조작 방지 키워드가 너무 넓어 가드가 느슨하다 (기획 데이터)

- 파일: `Server/data/suspects.js:26-31, 52-56, 77-80, 101-104, 125-129` (`keywords`), 판정 `Server/lib/tension.js:64-72`
- 이유: 부분 문자열 포함 검사라 `beautiful` 의 `"피"`(커피·피곤), `swan` 의 `"약"`(약속), `"글"`(글쎄), `"진"`(진짜·진술), `director` 의 `"돈"`, `screening` 의 `"관계"` 등 일상어와 겹친다. 매치되면 15 이상을 **허용**하는 방향이라 플레이어에게 불리하진 않지만 5장 휴리스틱의 효과가 줄어든다.
- 제안: 기획이 `keywords` 를 다듬을 때 한 글자 항목을 두 글자 이상으로 바꾼다. 서버 코드 변경 불필요.

### 🟡 F5. 대사 길이 90자를 서버가 강제하지 않는다

- 파일: `Server/lib/prompt.js:18-21` (설명만), `Server/index.js:253`
- 이유: v1 도 `maxLength: 90` 을 스키마 힌트로만 뒀으므로 회귀는 아니다. 말풍선 레이아웃이 긴 답변에 취약하면 서버에서 자르거나 프롬프트를 강화한다.
- 제안: 5-C 실제 Gemini 왕복에서 길이 분포를 보고 결정. 지금은 변경 없음.

### 🟡 F6. `data/suspects.js` 가 v1 프롬프트 밖에서 가져온 문구 (핸드오프 4-4 대조 결과)

v1 `SUSPECT_PROMPTS` 와 한 항목씩 대조했다. **새 사건 설정(사실)을 지어낸 곳은 없다.** 다만 아래는 프롬프트 문장이 아니라 추론이나 아이템 표(`100_game_design.md` 4.2 / A-1)에서 온 것이므로 기획이 훑어본다.

| 용의자 | 항목 | 문구 | 출처 판단 |
|---|---|---|---|
| beautiful | PP2 hint (`:27`) | "사진 속 인물과 지금 얼굴이 다르다" | v1 에 없음. 신분 도용·성형에서 **추론** |
| beautiful | PP3 hint (`:28`) | "실은 본인 명의" | v1 "남동생 카드를 빌려 쓴다고 변명" + 본인이 남동생이라는 설정에서 **추론** |
| beautiful | PP4 hint (`:29`), secret[1] (`:35`) | "실제로는 호르몬제" | v1 범행 진실의 "호르몬제 앰플" 과 인슐린 변명을 연결한 **추론** |
| beautiful | secret[0] (`:34`) | "진에 대한 집착이 드러난다" | v1 "약점을 찾으려" 에서 **표현 확장** |
| beautiful | PP6 keywords | `휴대폰` | v1 없음(아이템 `park_sp` 추정) |
| director | PP3 hint (`:54`) | "이혼·위자료" | 위자료는 아이템 `alimony` 유래 |
| director | PP5 keywords | `화장 가방`, `화장` | 아이템 `makeup_bag` 유래 |
| director | PP2 keywords | `대출`, `빚`, `계약` | 아이템 `loan_contract` 유래 |
| reporter | persona 말투 (`:75`) | "말이 빠르고 기자 특유의 방어 논리" | v1 없음, **창작(말투)** |
| reporter | keywords | `노트북`, `명함`, `폴더`, `장비` | 아이템 `hong_notebook`·`name_card` 유래 / 창작 |
| screening | keywords | `파파라치`, `예금`, `결혼` | 아이템 `paparazzi`·`deposit` 유래 / 창작 |
| swan | keywords | `에너지`, `드링크`, `메이크업`, `카페`, `글` | 아이템 `energy_drink`·`makeup_bag` 유래 / 창작 |

나머지 압박 포인트·비밀 사다리·killerTell·persona 본문은 v1 문장 그대로다. `EVIDENCE_TIERS` 는 A-1 초안 표와 5명 모두 일치. 시작 긴장도 N2, 별칭 표는 v1 과 동일.

### 🟡 F7. 클라이언트 쪽 후속(6장 라운드, 이번 서버 라운드 범위 밖. 기록용)

- `ChatManager.cs:245` 증거 첨부 시 `message` 가 `"[시스템: 플레이어가 '이름'(ID: id) 증거를 제시하며 ...]\n텍스트"` 로 오므로, 서버 `history` 와 프롬프트에 그 시스템 문구가 "수사관:" 발화로 남는다. 6장에서 `message` 는 순수 텍스트만 보내도록 바꾼다.
- `ChatManager.cs:237` 빈 입력은 보내지 않으므로 "말없이 증거" 경로(`pressure 0`)는 현재 클라이언트에서 쓰이지 않는다.
- `ChatManager.cs:33` `DefaultTension = 10` 고정. 서버 reset 은 캐릭터별 시작값(5~25)을 돌려주므로 6장에서 응답 `tension` 을 쓴다 (S2 보고서 8장과 동일).
- `Inter_Manager` 가 닫기 시 `/api/interrogation/end` 를 부르지 않아 세션이 열린 채 남고, 같은 용의자 재선택은 `resumed:true` 로 이어진다 (가정 3 확정 사항대로 동작).

### 🟢 참고 (결함 아님)

- `tensionToBpm(50) = 104` (명세 "~103"). smoothstep(0.5)=0.5 → 103.5 반올림. 명세가 근사값이므로 일치로 본다.
- `start` 의 `chat_count` 동기화는 `UPDATE ... affectedRows === 0 → INSERT` 로 mysql2 의 `affectedRows` 에 의존한다. mysql2 3.22.6 기본 플래그에 `FOUND_ROWS` 가 포함돼(`node_modules/mysql2/lib/connection_config.js:230`) 값이 같아도 매치 행 수를 돌려주므로 중복 INSERT 는 나지 않는다. 풀 옵션에서 `flags` 를 바꾸지 않는 한 문제없음.
- `start` 는 `store.update`(세션 활성) → `syncChatCount` 순서라 DB 가 느려도 이후 `chat` 이 409 가 되지 않는다.
- 테스트 "저장 실패 시 메모리 상태 불변" 은 OS 임시 폴더에 디렉터리·`.tmp` 를 남긴다. 테스트 정리용, 기능 영향 없음.

---

## (b') 핸드오프 4장 항목별 정적 리뷰 결과

### 항목 2-1. `lib/tension.js` 공식 ↔ 명세 2장·수치 N1~N6

| 명세 | 구현 | 판정 |
|---|---|---|
| N1 질문 8 / R1 세션 2 / R5 증거 2 | `:5,7,9` 상수 | 일치 |
| 2-1 pressure −10~+20 정수 클램프, 비숫자 0 | `clampPressure :49-53` (`Math.trunc`) | 일치 |
| 5장 표 밖 15 이상 → 10 | `guardPressure :57-61`, `matchesPressurePoint :64-72` (topic+keywords 부분 문자열) | 일치 (키워드 품질은 F4) |
| 2-2 `round(tier×15×(0.5+t/100))`, 계수 1.0/0.5/−0.5 | `evidenceDelta :83-88`, `EVIDENCE_TIER_COEF :24-28`, 반올림 half-to-even `:75-80` (확정 사안 2) | 일치. 예시 4개(+10/+20/−5/−10) 테스트로 확인 |
| 2-3 턴 클램프 −15~+35, 바닥 = 세션 시작, 상한 100 | `applyTurn :91-96` | 일치 |
| 2-4 p = 0.8×(t−40)/60, t<40 → 0, 남은 비밀 있을 때만 | `leakProbability :99-103`, `rollLeak :106-111` (`random() < p`) | 일치 |
| 2-5 bpm = 62+83×smoothstep(t/100), 누설 +15 (저장 안 함) | `tensionToBpm :119-122`, `bpmForTurn :125-127`; index.js 는 `updated.tension` 만 저장 | 일치 |

### 항목 2-2. `createChatHandler` 처리 순서와 실패 시 불변 (`index.js:171-297`)

순서: ID 검증(400) → 빈 요청(400) → 세션·질문 검사(409, `:186`) → 증거 거절 검사(200 즉시 반환, 상태 불변, Gemini 미호출, `:193-219`) → 증거 등급·delta(호출 전 긴장도, `:222-225`) → 주사위(호출 전 긴장도, `:228-231`) → 프롬프트 → **LLM 1회**(`:237`) → 클램프·가드(`:241-244`) → 누설 판정(다음 단 일치 시만, `:245`) → `applyTurn` → `store.update` 1회(`:257-268`) → 응답. 명세 2장·5장 순서와 일치.

- 호출 실패: `generate` 가 던지면 `store.update` 전이라 긴장도·질문·증거·기록 모두 불변, 500 `INTERNAL_ERROR` (테스트 확인).
- 저장 실패: `update` 가 던지면 `root` 교체 전이라 메모리 불변 (테스트 확인). 단 Gemini 호출은 이미 소비됨(불가피).
- 증거 거절 경로는 질문을 소비하지 않고 `questions_left` 그대로 응답 (테스트 확인).
- 증거만 제출은 `pressure = 0` (`:241-244`). 증거+메시지는 메시지 점수 + 증거 delta.
- 동시 호출 문제는 F2.

### 항목 2-3. `lib/state.js`

- 원자적 쓰기: `<file>.<pid>.tmp` 에 `writeFile` 후 `rename` (`:80-87`). 쓰기 요청은 `writeQueue` 로 직렬화(`:90-95`). `.gitignore` 의 `Server/data/*.json.*` 이 `.tmp`·`.corrupt-*` 를 덮는다.
- 시작 시 로드: 없으면 초기화 후 저장(`:103-108`), 손상 시 `.corrupt-<ts>` 백업 후 초기화(`:111-120`), 누락 필드 보완(`normalizeRoot :43-69`). 초기값은 캐릭터별 `startTension`, `evidence_left 2`, `session_active false`, `questions_left 0` (`:14-27`).
- 직렬화: `used_item_ids`·`leaked_secrets`·`history` 는 배열 그대로 `JSON.stringify` (`:85`), 복원 시 `Array.isArray` 검사(`:63-65`). 저장/복원 round-trip 테스트 통과.
- 결함: F2 (동시 갱신 유실).

### 항목 2-4. API

| 확인 항목 | 결과 |
|---|---|
| 미등록 ID 400 전 경로 | `requireSuspectId` 가 start/end/chat/state/accuse/reset/interrogation-log 7개 경로에서 400 `UNKNOWN_SUSPECT`. 테스트가 7개 모두 확인. v1 `beautiful` 폴백 제거됨 |
| `POST /api/suspects/interrogate` 별칭 | `index.js:378-380` 같은 핸들러 인스턴스 등록. 테스트가 별칭 경로로 2세션째 시작·`chat_count=2` 확인 |
| `chat_count` 동기화 | `UPDATE ... SET chat_count = sessions_used` → 0행이면 INSERT (`:99-115`). 실패는 경고만(확정 사안 10). reset 미동기화는 F3 |
| `GET /api/suspects` ORDER BY | `:408` `ORDER BY suspect_id`. 테스트 확인 |
| `caseResolved` 항상 false | `:208`, `:283`. 두 200 경로 모두 |
| 기존 응답 필드 이름·타입 | `success bool, suspect_id string, response string, emotion string, tension int, tensionDelta int, bpm int, evidenceValid bool, deceptive bool, caseResolved bool, isRetried bool` 11개 모두 두 200 경로에 존재. 테스트가 타입까지 확인 |
| `/api/accuse` | 이미 지목 시 409 `ALREADY_ACCUSED`(`:322-327`) → 전원 `sessions_used ≥ 2` 검사, 미달 409 `INTERROGATIONS_REMAINING` + `remaining`(`:328-334`) → 판정 저장. 테스트가 5명 미소진→4명→전원→오답→2회째 409 흐름 확인 |
| `reset-tension` 400 | 빈/누락 ID 400 `SUSPECT_ID_REQUIRED`(`:354-356`), 미등록 400. 해당 용의자 전체 초기화 + 지목 해제(확정 사안 9) |
| 에러 형식 | `ApiError` status·code 그대로, JSON 파싱 실패 400 `BAD_JSON`, 그 외 500. production 에서 `error` 생략(`:456`) |
| 429·503 재시도 | `createGeminiGenerate :63-92` 3회, 1.5s 배수. v1 은 503 만 재시도했으나 명세 4장대로 429 포함 |

### 항목 3. 클라이언트 호환 (읽기만)

- `ChatManager.ServerResponse`(`ChatManager.cs:149-160`) 10개 필드 모두 응답에 있고 타입 동일. `JsonUtility` 는 신규 필드를 무시하므로 파싱 영향 없음.
- 세션 없이 `chat` → 409 → `UnityWebRequest.Result.ProtocolError` → `ChatManager.cs:392-398` 통신 실패 처리("미안해요..." 말풍선, 기록 미저장). 이는 S2 보고서 8장과 같으며 6장 라운드에서 "질문 소진" 안내로 바꾼다.
- 실제 씬 흐름: `SuspectManager.cs:187-210` 심문 버튼 → `SetCurrentSuspect` → `PostInterrogateCount`(= `POST /api/suspects/interrogate` = start, fire-and-forget) → 선택 UI 닫기 → `TriggerWalkToChair`(수 초 걸음) → 도착 → `Inter_Manager.SetSuspectArrived` → `Inter_UI` 오픈 → 플레이어 입력 → `chat`. **start 가 chat 보다 항상 먼저** 나가고 걸음 시간이 있어 순서는 맞는다. start 응답을 기다리지 않으므로 409 `NO_SESSIONS_LEFT` 여도 UI 는 열리고 이후 chat 이 모두 409 가 된다 (Jiho 전달 사항, S2 보고서 8장과 동일).
- `ChatManager.ResetTension`(`:504-531`): `suspect_id` 를 항상 채워 보내고(빈 ID 는 보내지 않음, `:509-513`), 응답은 `success`·`message` 만 읽는다(`:172-176`). v2 응답에 두 필드가 있으므로 호환. 로컬 BPM 을 10 으로 되돌리는 것은 F7.
- `SuspectManager` 가 읽는 `GET /api/suspects`·`interrogate-count` 응답 형식은 v1 과 동일(ORDER BY 만 추가).

### 항목 4. `data/suspects.js` ↔ v1 `SUSPECT_PROMPTS`

F6 표 참조. 사실 창작 없음, 추론·아이템 표 유래 문구 몇 개는 기획 검토 대상.

### 코딩 규약 (CLAUDE.md 6-5)

한국어 주석, 이모지 없음, 네임스페이스 없음(ESM 모듈), `[System.Serializable]` 해당 없음, 의존성 추가 없음, 서버 주소 무관. 준수.

---

## (c) 통합 세션(5-C) 체크리스트

전제: **F1 수정 후** (F2 도 같은 S2 후속에서 함께 권고). 수정본은 S3 가 `npm test` + pm2 방식 기동 재현으로 재검증한 뒤 통합.

1. **로컬 실제 Gemini 왕복**: `.env` 의 `GEMINI_API_KEY` 로 `node index.js` (또는 수정된 진입 파일) 기동. 5명 × 세션 1회(질문 8개: 압박 포인트 정면 2, 관련 2, 평범 2, 우호 1, 증거 1). 확인: 대사 논리·90자 이내(F5)·`pressure` 분포가 5장 기준대로인지·누설 턴에 `leakedSecretIndex` 가 다음 단으로 오는지·`emotion` 이 밴드 안인지·진범 killerTell 이 자백처럼 읽히지 않는지. 대화 로그를 `Docs/Reviews/2026-09-11_Integration_round5.md` 에 첨부.
2. **배포본 diff**: EC2 에서 `pm2 list`(앱 이름·cwd·모드 확인, **fork 1 인스턴스**여야 함), `pm2 describe <앱>` 의 `script path`, 그리고 서버의 `Server/index.js` 와 저장소 `origin/main` 의 `git diff --no-index` 를 남긴다 (배포본이 `is_takeable` 이전 버전일 가능성).
3. **배포**: `git pull` → `cd Server && npm ci` → `pm2 restart <앱>` (진입 파일이 바뀌면 `pm2 delete` 후 `pm2 start <새 파일> --name <앱>`, `pm2 save`). `pm2 logs <앱> --lines 30` 에서 "CRIME SCENE 통합 API 서버 구동 완료 ... 심문 엔진 v2" 와 "상태 파일: ..." 출력 확인. 재시작 루프(`↺` 카운트 증가)가 없는지 확인.
4. **`Server/data/` 경로·권한**: `curl http://15.165.65.99:3000/api/interrogation/state/swan` → `tension 25`. 서버에서 `ls -la Server/data/` 에 `interrogation_state.json` 생성 확인, pm2 실행 사용자에게 쓰기 권한. 다른 위치를 쓰려면 pm2 `env` 에 `INTERROGATION_STATE_FILE`.
5. **DB `interrogation_log.chat_count` 0 초기화**: v1 은 chat 마다 +1 이었으므로 기존 값이 세션 수와 다르다. `UPDATE interrogation_log SET chat_count = 0;` 실행 후 `GET /api/suspects/interrogate-count` 로 확인. (F3 때문에 `reset-tension` 으로는 되돌아가지 않는다.)
6. **클라이언트 무수정 동작**: `Main_Scene` Play Mode 로 심문 1세션. 확인: 심문 버튼 → 콘솔 `[DB 저장 성공]` 응답에 `questions_left:8` → 채팅 8회 200(BPM 갱신, 감정 애니메이션) → 9번째는 409 로 "미안해요" 말풍선 → 닫기 → 같은 용의자 재선택 시 `sessions_used:2` → 증거 재제출 시 `rejectReply` 말풍선. 콘솔 에러 0건.
7. **Node 버전**: EC2 `node -v` 18 이상. `npm test` 는 개발용이라 배포에서는 안 돌려도 된다.
8. **`.env`**: `NODE_ENV=production` 을 넣으면 에러 응답에서 `error` 원문이 빠진다(선택).

---

## (d) 채택 권고

**조건부 채택.** 근거:

- 명세 2장 공식·수치, 4장 API, 5장 프롬프트 구성이 코드와 일치하고, 확정 사안 13개·가정 14개가 모두 구현대로다. `npm test` 51/51, 문법 검사 통과, 규약 준수. 클라이언트는 무수정으로 동작한다(409 경로는 문서화된 대로).
- **F1 은 확정된 배포 방식(pm2)에서 서버가 아예 뜨지 않는 문제**라 통합 전 반드시 고쳐야 한다. 수정은 진입점 몇 줄이며 API·테스트에 영향이 없다.
- **F2 는 팀원 여럿이 배포 서버를 동시에 쓰는 순간 상태가 유실**되는 문제라, 같은 S2 후속에서 함께 고치는 것을 권고한다(`state.js` 내부만, API 무변경). 클라이언트 1대 데모만 목적이면 뒤로 미룰 수 있다.
- F3~F7 은 통합을 막지 않는다. F3 은 원하면 같이, F4·F6 은 기획이 데이터를 다듬을 때, F5·F7 은 6장 클라이언트 라운드로.

절차: S2(정서윤, `Server/`) 가 F1(+F2, 선택 F3) 수정 → S3 재검증(`npm test`, a-4 A 방식 기동 재현, F2 회귀 테스트) → 통합 세션이 (c) 대로 5-C 진행.
