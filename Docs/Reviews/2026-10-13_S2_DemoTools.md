# S2 구현 보고: 시연 영상 녹화 도구 F8~F11 (UNITY-248)

- 작성: `[S2]` 세션, 2026-10-13
- 입력: `Docs/Specs/Demo_Skip.md` (origin/main `42d28fe`, PR #405). 쓰임새 `Docs/Planning/시연영상_대본.md`
- 브랜치: `feat/unity-248-demo-tools`
- 바꾼 파일: `Server/index.js`, `Server/test/demo.test.js`(신규), `Server/test/helpers.js`(한 줄), `Assets/Jeong/Scripts/DemoSkip.cs`(신규) + `.meta`, 이 보고서
- 씬·프리팹·팀원 폴더·다른 Jeong 스크립트: 바꾸지 않음

## 1. 서버 — `/api/demo/*`

### 1-1. 새로 만든 것 (`Server/index.js`)

| 무엇 | 위치 | 내용 |
|---|---|---|
| `isDemoMode(env)` | `:667` | `DEMO_MODE` 를 앞뒤 공백 빼고 정확히 `"1"` 일 때만 참. `"0"`·`"true"`·없음은 꺼짐 |
| 라우트 등록 | `:703` | `createApp` 안에서 `isDemoMode(env)` 일 때만 세 라우트 등록 + 기동 로그 `[demo] 발표 모드 켜짐`. 꺼지면 라우트가 없어 Express 기본 404 |
| `assertInterrogating` | `:577` | `phase != interrogating` 이면 409 `ROUND_NOT_INTERROGATING`(`extra` 에 `round`·`phase`). 쓰기 큐 밖과 안에서 두 번 본다(`/api/chat` 과 같은 경합 처리) |
| `POST /api/demo/finish-suspect` | `:586` | 그 용의자 `exhaustSuspect` → `endRoundIfExhausted`. 1라운드이고 나머지 넷이 이미 0 이면 감정 대상 목록을 큐 밖에서 미리 읽는다. 응답 `GET /api/round` 모양 + `round_ended` |
| `POST /api/demo/end-round` | `:615` | 다섯 명 `exhaustSuspect` → `endRoundIfExhausted`. 1라운드면 감정 대상을 미리 읽는다. 응답 같은 모양 + `round_ended: true` |
| `POST /api/demo/tension` | `:640` | `tension` 이 숫자가 아니면 400 `INVALID_TENSION`. `Math.round` 후 0~100 으로 잘라 대입. `session_start_tension`·질문 수 그대로. 응답 `{success, suspect_id, tension, bpm}`(`bpm` = `tensionToBpm`) |

없는 `suspect_id` 는 기존 `requireSuspectId` 로 400 `UNKNOWN_SUSPECT`(기존 형식). 세 라우트 모두 대화 기록·누설 기록·`sessions_used`·`chat_count` 를 건드리지 않는다.

### 1-2. 리팩터링 범위 (동작을 바꾸지 않는 공용 함수 추출)

`/api/chat` 쓰기 큐 안에 직접 쓰여 있던 R2·R10·R3·F1 코드를 그대로 함수로 옮기고, `/api/chat` 이 그 함수를 부르게 했다. **옮긴 것과 그 결과를 받는 변수(`roundEnded`·`forensicsPending` → `transition`) 정리 외에 바뀐 줄은 없다.**

| 함수 | 위치 | 옮겨 온 원래 코드 | `/api/chat` 의 호출 |
|---|---|---|---|
| `exhaustSuspect(draft, id)` | `:94` | R2(`session_active=false`·`evidence_left=0`)·R10(그 용의자면 잠금 해제). `questions_left = 0` 대입을 더했다 — `/api/chat` 은 이미 0 일 때만 부르므로 같은 값 | `:399` |
| `endRoundIfExhausted(draft, appraisableIds)` | `:105` | R3(다섯 명 0 이면 break/final·잠금 해제)·F1(break 면 같은 쓰기 안에서 감정, 못 미리 읽었으면 `forensicsPending`). 돌려주는 값 `{roundEnded, forensicsPending}` | `:401` |
| `afterRoundTransition(...)` | `:120` | 쓰기 뒤의 `[round]` 로그·미리 못 읽은 감정의 후속 적용(멱등, 실패는 경고)·`[forensics]` 로그. 로그 순서도 원래와 같다(`[chat]` → `[round]` → 후속 감정 → `[forensics]`) | `:411` |

- 확인: 기존 테스트 110건이 리팩터링 뒤에도 그대로 통과(아래 1-3). 특히 `forensics.test.js` 14(감정 조회 실패 → 500·상태 불변)와 `rounds.test.js` 17·18(동시 요청)이 이 경로를 지난다
- `Server/test/helpers.js`: `startServer` 가 돌려주는 값에 `base`(서버 주소)를 더했다 — 라우트가 없을 때의 404 는 HTML 이라 `call()`(JSON 파싱)로 못 받아서 데모 1 이 `fetch` 를 직접 쓴다. 기존 반환값은 그대로

### 1-3. 테스트 (`cd Server && npm test`)

**123 / 123 통과** (기존 110 + 새 `test/demo.test.js` 13).

| 명세 3장 | 테스트 |
|---|---|
| ① `DEMO_MODE` 없으면 세 라우트 404 | 데모 1(없음·`"0"`·`"true"` 세 경우), 데모 1-1(기동 로그는 `"1"`·`" 1 "` 일 때만) |
| ② finish-suspect → 그 용의자만 0·잠금 해제, 다른 용의자 질문 가능 | 데모 2(응답 키가 `GET /api/round` + `round_ended`, 기록·누설·`sessions_used`·긴장도 불변, 끝낸 용의자는 409 `NO_QUESTIONS_LEFT`), 데모 2-1(다른 용의자가 잠겨 있으면 그 잠금은 그대로) |
| ③ 다섯 번째가 0 → 1R `break`+감정 | 데모 3(앞 넷은 `round_ended:false`, 다섯 번째에서 `break`·감정·`/api/inventory` 2라운드 설명) |
| ④ end-round 1R → `break`+감정(획득한 감정 대상만) | 데모 4(줍지 않은 감정 대상·감정 대상 아닌 획득품 제외, 다섯 명 0·`session_active:false`·잠금 해제), 데모 4-1(감정 조회 실패 → 500·상태 불변, 다시 보내면 정상) |
| ⑤ end-round 2R → `final`, 감정 없음 | 데모 5(2라운드에 새로 주운 감정 대상이 열리지 않는다) |
| ⑥ `break` 에서 세 라우트 → 409 | 데모 6(`break`·`final` 둘 다, 상태 불변), 데모 6-1(없는 `suspect_id` 400, 숫자가 아닌 `tension` 400) |
| ⑦ tension → 대입·bpm, 다음 `/api/chat` 누설 주사위가 새 긴장도로 | 데모 7(주사위 0.5 고정: 시작 긴장도 5 에서는 누설 없음 → 100 대입 → 다음 질문 누설, 바닥·질문 수 불변), 데모 7-1(150→100, −20→0, 84.6→85) |
| ⑧ 이후 `/api/round/next` 정상 | 데모 8(다섯 명 충전, 라운드 시작 긴장도 = 데모로 올린 85, 2라운드 질문 200) |
| ⑨ 기존 테스트 전부 통과 | 110 / 110 |

## 2. 클라이언트 — `Assets/Jeong/Scripts/DemoSkip.cs` (신규)

### 2-1. 명세 2장 → 시나리오와 코드 위치

줄 번호는 이 브랜치의 `DemoSkip.cs` 기준.

| # | 때 | 동작 | 코드 위치 |
|---|---|---|---|
| 0 | `demoMode` 꺼짐 | `Update` 에서 바로 return — 키를 보지 않는다 | `:109` |
| 1 | **F8**, 심문실·`interrogating`, 용의자 앉아 있음 | `finish-suspect`(앉은 용의자) → 라운드 반영 → `Inter_Manager.DismissSuspect` 로 돌려보냄 → 좌석 대기(선택 창, 그 용의자는 회색) | `:134`, 대상 `:141`, 반영 `:298`, 내보내기 `:162`·`:322` |
| 1' | F8, 앉은 용의자 없음·잠긴 용의자 있음 | 잠긴 용의자를 끝낸다(내보낼 용의자 없음) | `:141` |
| 1'' | F8 로 다섯 번째가 0 | 서버가 라운드를 끝냄 → `ApplyChatResponse` 의 단계 변경 → 퇴장 뒤 쉬는 시간(또는 final) 화면 | `:303`·`:306` |
| 2 | **F9**, 현장 | `GameFlowManager.GoInterrogation()` | `:180` |
| 3 | F9, 심문실·1라운드 | `end-round` → `break` 반영(감정 다시 받기) → 앉은 용의자 있으면 돌려보냄 → 쉬는 시간 + 국과수 화면 | `:170`, `:201` |
| 3' | F9, 심문실·2라운드 | 같은 경로로 `final` → 지목 화면 | 같음 |
| 4 | **F10** / **F11**, 용의자 앉아 있음 | `tension`(85 / 100) → 심문 패널이 보이고 그 용의자가 지금 대상이면 `Inter_UI.UpdateBPM(tension)` | `:209`, `:238` |
| 4' | F10·F11, 앉은 용의자 없음 | 로그 한 줄, 아무것도 안 함 | `:209` 안 |
| 5 | 쉬는 시간·final·오프닝·엔딩 등 | 해당 키 무동작, 로그 한 줄 | 구역 `:259`, 단계 `:266` |
| 6 | 요청 진행 중 / 용의자 답 대기 중 | 다음 키 무시, 로그 한 줄 | `:250`, `:274` |
| 7 | 서버 실패(404·409·통신) | 경고 로그 한 줄(404 면 "DEMO_MODE=1 확인" 덧붙임), 409 면 라운드 재조회. 게임은 멈추지 않는다 | `:351` 안, `:375` |
| 8 | `showHint` 켬 | 화면 왼쪽 아래 "발표 모드 · F8 용의자 끝 · F9 단계 끝 · F10 긴장↑ · F11 패닉"(키를 바꾸면 글자도 따라 바뀜) | `:117` |

### 2-2. "평소와 같은 경로" 로 부른 것

| 갱신할 것 | 평소 경로 | DemoSkip 이 부른 것 |
|---|---|---|
| 남은 질문·잠금·단계(→ 선택 창 회색 처리 `SuspectSelectRoundGate`, HUD, 쉬는 시간 화면 자동 열림) | `ChatManager.HandleServerResponse` → `RoundState.ApplyChatResponse(id, questions_left, true, round, phase, round_questions_left)` | 같은 메서드를 `(id, 0, true, …)` 로 (`:303`). 쉬는 시간 진입이면 그 안에서 감정 결과를 다시 받는다 |
| 다섯 명 남은 질문·감정(라운드가 끝났을 때) | — | `RoundState.Refresh()` (`:306`) — F9 의 나머지 넷, `final` 전환은 `ApplyChatResponse` 가 재조회하지 않아서 |
| 심문창 "남은 질문 · 남은 증거" | `ChatManager.ApplySessionCounters` → `Inter_UI.UpdateSessionInfo` | `Inter_UI.UpdateSessionInfo(0, 0)` (`:317`) |
| 용의자 내보내기 → 좌석 대기 → 쉬는 시간 화면 | 마지막 질문 뒤 `Inter_Manager` 자동 돌려보내기 → `DismissSuspect` → `EnterSeatWaiting` | `Inter_Manager.DismissSuspect()` (`:322`) |
| 심박수 판 | `ChatManager` → `Inter_UI.UpdateBPM(tension)` (심문 패널이 보일 때만) | 같은 조건으로 `Inter_UI.UpdateBPM` (`:238`) |

### 2-3. 배치모드 컴파일

- `Unity.exe(2022.3.62f3) -batchmode -quit -nographics -projectPath <워크트리> -logFile <로그>`, Library 없는 첫 임포트. `Wait-Process` 로 종료까지 기다림
- 결과: 종료 코드 0, `Exiting batchmode successfully now!`, `error CS` **0건**, `DemoSkip.cs` 관련 경고 없음. `Csc … Assembly-CSharp.dll` 실제 컴파일(캐시 아님)과 `DemoSkip.cs` 임포트(guid `a267c7aaafee65b4ab07585a8558b2e2`) 확인
- 에디터가 건드린 `.vscode/settings.json`·`ProjectSettings/ShaderGraphSettings.asset` 은 `git restore` 로 되돌렸다(커밋에 없음)

### 2-4. 하지 않은 것

- EditMode 테스트 — `Assets/Jeong` 에 테스트 어셈블리가 없다(명세 5장)
- Play Mode — 워크트리에 에디터가 없다. 명세 6장 통합 확인 몫

## 3. 판단한 것

| # | 내용 | 이유 |
|---|---|---|
| 1 | **앉은 용의자 ID 를 `ChatManager.BoundSuspect.IsSeated` + `ChatManager.currentSuspectId` 로 읽는다** | `Inter_Manager` 에는 앉은 용의자 ID 를 돌려주는 공개 값이 없다(`isSuspectSeated` 는 private, 공개는 `IsSuspectPresent` 뿐이고 입장·퇴장 중도 참). 명세 4장대로 새로 만들지 않고, `Inter_Manager.BeginInterrogationSession` 이 심문 세션을 여는 ID(`currentSuspectId`)와 착석 여부(`SuspectEntrance.IsSeated`)로 대신했다 |
| 2 | F8 은 앉은 용의자를 먼저, 없으면 `RoundState.LockedSuspectId` | 명세 "앉아 있는(또는 잠긴)". 둘 다 없으면 무동작 |
| 3 | `finish-suspect` 로 잠기지 않은 용의자를 끝내면 다른 용의자의 잠금은 그대로 | 잠금 해제는 `/api/chat` 과 같은 규칙(그 용의자가 잠겨 있을 때만, R10)을 공용 함수로 쓴다. 클라이언트는 앉은/잠긴 용의자만 보내므로 실제로는 생기지 않는다(데모 2-1 로 고정) |
| 4 | F8·F9 는 답을 받은 뒤 4초 기다리지 않고 **바로** 돌려보낸다 | 평소 마지막 질문 뒤에는 `autoDismissDelay`(4초) 동안 "심문을 마쳤습니다" 안내를 보여 주고 내보낸다. 녹화 도구는 바로 다음 용의자로 넘어가는 것이 목적이라 대기·안내를 건너뛰고 같은 `DismissSuspect` 를 바로 부른다. 퇴장 뒤 쉬는 시간(또는 final) 화면은 평소와 같은 경로(`EnterSeatWaiting` → `RoundBreakPanel.Open`)로 열린다 |
| 5 | F9 순서: 서버 요청 → 라운드 반영 → 돌려보내기 | 평소 순서(답 → 라운드 반영 → 퇴장 → 쉬는 시간 화면)와 같게. 화면에서는 용의자가 먼저 나가고 그다음 쉬는 시간 화면이 열린다("용의자가 앉아 있으면 먼저 내보낸다") |
| 6 | **용의자 답을 기다리는 중(`ChatManager.IsProcessing`)에는 키를 무시** | 명세의 연타 방지(자기 요청 진행 중 무시)에 더했다. 답 대기 중에 F10 을 받으면 뒤이어 끝나는 그 질문의 쓰기가 옛 긴장도 기준 값으로 긴장도를 덮고, F8·F9 는 그 질문을 409 로 튕긴다. 로그 한 줄 남기고 무시 — 답을 받은 뒤 다시 누르면 된다 |
| 7 | `ChatManager` 내부의 남은 질문 수·입력 잠금은 갱신하지 않는다 | 둘 다 private 이고 바꾸는 공개 경로가 없다. 대신 화면 표시(`Inter_UI.UpdateSessionInfo`)만 0 으로 맞추고 용의자를 바로 내보낸다. 같은 용의자를 다시 앉히면 `BeginSession` 이 서버 값(0)으로 다시 맞추고 입력을 잠근다 |
| 8 | F9 현장은 `GoInterrogation()` 하나 | 현장 타이머(`Assets/Sleepyeon/SourceCode/Stopwatch.cs`)는 0 이 돼도 글자색·소리만 바꾸고 구역을 넘기지 않는다. 그래서 "타이머 종료 경로" 가 따로 없다. 평소 현장 → 심문실은 씬의 `ZoneTriggerVolume` 이 `RequestZone(Interrogation)` 을 부르는 것뿐이고 `GoInterrogation` 은 그 래퍼다 |
| 9 | `tension` 은 JSON 숫자만 받고 정수로 반올림해 저장 | 상태의 긴장도는 늘 정수다. 숫자 문자열(`"85"`)·불린·없음은 400 `INVALID_TENSION`(새 에러 코드). Unity `JsonUtility` 는 `int` 를 숫자로 보낸다 |
| 10 | `finish-suspect` 는 이미 0 인 용의자에게도 200(멱등) | 다섯 명이 모두 0 이면 이미 `break`/`final` 이라 409 가 된다 |
| 11 | 감정 대상 조회가 실패하면 `finish-suspect`·`end-round` 도 500·상태 불변 | `/api/chat` 의 마지막 질문과 같은 처리(전환·감정이 반쪽으로 남지 않게). 데모 4-1 |
| 12 | 클라이언트에서 구역·단계를 먼저 보고 아니면 요청하지 않는다 | 명세 "그 밖의 단계에서는 아무것도 안 함(로그 한 줄)". 관리자·구역 설정이 없는 씬(`None`)은 심문실로 본다 — `RoundBreakPanel.IsInInterrogationZone` 과 같은 판단. `RoundState` 를 아직 못 받았으면(`IsReady` false) 막지 않고 서버 판단(409)에 맡긴다 |
| 13 | 안내 글자는 `OnGUI` 로 | 씬·캔버스 연결 없이 컴포넌트 하나로 끝나게. 기본 꺼짐(⚠3) |
| 14 | 인스펙터 참조 칸을 두지 않았다 | `Inter_Manager`·`ChatManager`·`Inter_UI` 는 키를 누를 때 찾는다(구역이 꺼져 있으면 못 찾으므로 시작 때 찾지 않는다). 통합이 연결할 것이 없다 |

## 4. 통합 메모

- **부착**: `GameManager` 에 `DemoSkip` 추가. 연결할 참조 없음. `demoMode` 는 녹화 때만 켠다(⚠2), `showHint` 끔(⚠3)
- **서버**: `DEMO_MODE=1` 로 띄운다. 로컬이면 `DEMO_MODE=1 npm start`(또는 `Server/.env` 에 한 줄), EC2 면 `.env` 에 `DEMO_MODE=1` → `pm2 restart crime-server` → 녹화 뒤 줄을 지우고 다시 `pm2 restart`. 기동 로그에 `[demo] 발표 모드 켜짐` 이 보이면 켜진 것
- **서버 주소**: `DemoSkip.serverBaseUrl` 기본값은 `RoundState` 와 같은 EC2 주소. 로컬 서버로 녹화하면 다른 스크립트처럼 인스펙터 값만 바꾸고 커밋하지 않는다(`201_common.md` 4.3)
- **`.meta`**: `DemoSkip.cs.meta` 는 배치모드 컴파일이 만든 것을 함께 커밋했다(guid `a267c7aaafee65b4ab07585a8558b2e2`) — 씬에서 컴포넌트를 붙이면 이 guid 를 참조한다
- **명세 6장 확인 순서**를 그대로 하면 된다. 콘솔에는 키마다 `[DemoSkip] …` 한 줄과 서버 쪽 `[demo] …` 한 줄이 남는다
- **배포**: 서버 변경은 데모 라우트 추가 + 공용 함수 추출뿐이고, `DEMO_MODE` 가 없으면 운영 동작이 같다(기존 110 테스트). EC2 반영 여부·시점은 브레인 판단
- 평소 화면은 바뀌지 않는다(녹화 키를 누를 때만 동작). 미리보기(B) 필요 여부는 브레인 판단

## 5. ⚠ 확인 필요 (명세 그대로, 확정하지 않음)

- ⚠1 `highTension` 85 · `panicTension` 100 — 인스펙터 값
- ⚠2 `demoMode` 켜는 방법 — 인스펙터 체크만 구현. 실행 인자(`-demo`)는 구현하지 않았다(통합 때 사용자에게 묻는다)
- ⚠3 `showHint` 기본 끔

## 문서 영향

- `Docs/206_server.md`
  - 머리말 환경변수 목록에 `DEMO_MODE`(선택, `1` 이면 발표 모드 라우트 등록 — 녹화 때만, EC2 `.env` 에는 녹화 동안만) 추가
  - 2장에 "2-6. 발표 모드 `/api/demo/*`(`DEMO_MODE=1` 일 때만)" 표 추가: `POST /api/demo/finish-suspect {suspect_id}`·`POST /api/demo/end-round`·`POST /api/demo/tension {suspect_id, tension}` 의 동작·응답(1-1 표). 꺼져 있으면 404. 대화·누설 기록·`sessions_used` 는 건드리지 않는다
  - 2-5 에러 표에 `ROUND_NOT_INTERROGATING`(409, 발표 모드 라우트를 심문 단계가 아닐 때)·`INVALID_TENSION`(400, `tension` 이 숫자가 아님) 추가
  - 2-2 처리 순서 6번: R2·R10·R3·감정이 `exhaustSuspect`·`endRoundIfExhausted`·`afterRoundTransition` 함수로 묶였다는 것(발표 모드와 공유) 한 줄
  - 6장 실행: `DEMO_MODE=1 npm start` 와 EC2 에서 켜고 끄는 절차(4장 "서버" 줄)
- `Docs/202_interrogation.md` — 녹화 도구 `DemoSkip`(GameManager, F8~F11, `demoMode`) 한 줄과 명세 링크
- `Docs/Planning/남은작업_2026-10-27.md` — UNITY-248 상태 갱신(브레인 판단)
