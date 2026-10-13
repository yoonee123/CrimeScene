# S3 검증 보고: 시연 영상 녹화 도구 F8~F11 (UNITY-248, PR #411)

- 작성: `[S3]` 세션, 2026-10-13
- 대상: PR #411 `feat/unity-248-demo-tools`, **검증한 head `de0fcfd830dba1fdda0b81b02dc3baf4aa998102`** (merge-base `42d28fe`)
- 기준: 명세 `Docs/Specs/Demo_Skip.md`(origin/main), 대본 `Docs/Planning/시연영상_대본.md`, 서버 규칙 `Docs/206_server.md`, S2 보고 `Docs/Reviews/2026-10-13_S2_DemoTools.md`(PR 브랜치)
- 방법: 워크트리에서 PR head 를 detached 로 체크아웃해 읽고 실행했다(메인 트리는 건드리지 않음)

## 판정: **통과**

막는 결함 없음. 아래 발견은 모두 낮음·정보 — 통합 확인 때 볼 것과 녹화 요령이다.

## 1. 근거

| 항목 | 결과 |
|---|---|
| 서버 `npm ci` → `npm test` | **123 / 123 통과** (기존 `test/*.test.js` 만 따로 110/110, `test/demo.test.js` 만 따로 13/13) |
| 배치모드 컴파일 (Unity 2022.3.62f3, Library 없는 첫 임포트, `Wait-Process` 로 종료까지 대기) | **종료 코드 0**, `Exiting batchmode successfully now!`, **`error CS` 0건**. `Assembly-CSharp.dll` 실제 컴파일(Bee `Csc`), `DemoSkip.cs` 가 guid `a267c7aa…` 로 임포트. 에디터가 건드린 `.vscode/settings.json`·`ProjectSettings/ShaderGraphSettings.asset` 은 `git restore` 로 되돌림 |
| 변경 범위 `git diff --stat origin/main...HEAD` | 6 파일 — `Assets/Jeong/Scripts/DemoSkip.cs`(+`.meta`), `Docs/Reviews/2026-10-13_S2_DemoTools.md`, `Server/index.js`, `Server/test/demo.test.js`, `Server/test/helpers.js`(1줄). **씬·프리팹·팀원 폴더·다른 스크립트 0**. 기존 테스트 파일은 `helpers.js` 반환값에 `base` 를 더한 1줄 외에 그대로 |
| `DEMO_MODE` 기본 꺼짐 | `isDemoMode` 는 공백 뺀 값이 정확히 `"1"` 일 때만 참(`Server/index.js:667`). `createApp` 기본 `env = process.env`, `main()` 은 env 를 넘기지 않는다. 저장소에 `.env`·pm2 설정 파일 변경 없음(추적되는 `ecosystem`·`.env*` 파일 자체가 없다). 운영 EC2 에 상태를 바꾸지 않는 요청(`POST /api/demo/tension {"suspect_id":"nobody"}`)을 보내 **404** 확인 — EC2 는 이 라우트가 없다 |
| `.meta` guid `a267c7aaafee65b4ab07585a8558b2e2` | origin/main 에 같은 guid 없음 |
| 입력 방식 | `ProjectSettings` `activeInputHandler: 0`(옛 Input Manager) — `Input.GetKeyDown` 이 동작한다(`Inter_Manager` 의 ESC 와 같다) |

## 2. 서버

### 2-1. 명세 3장 테스트 ①~⑨ 대조

| 명세 | 테스트 (`Server/test/demo.test.js`) | 확인 |
|---|---|---|
| ① `DEMO_MODE` 없으면 세 라우트 404 | 데모 1 — 없음·`"0"`·`"true"` 세 경우, 세 라우트 모두 404, 기존 `GET /api/round` 200 / 데모 1-1 — 기동 로그는 `"1"`·`" 1 "` 일 때만 | ✅ |
| ② finish-suspect → 그 용의자만 0·잠금 해제, 다른 용의자 질문 가능 | 데모 2 — 잠긴 director 를 끝내면 잠금 해제·swan 질문 200·swan 이 새로 잠김, 기록·누설·`sessions_used`·긴장도 불변, 응답 키 = `GET /api/round` + `round_ended` / 데모 2-1 | ✅ |
| ③ 다섯 번째가 0 → 1R `break`+감정 | 데모 3 — 앞 넷 `round_ended:false`, 다섯 번째에서 `break`·감정·`/api/inventory` 2라운드 설명 | ✅ |
| ④ end-round 1R → `break`+감정(획득한 감정 대상만) | 데모 4 — 줍지 않은 감정 대상·감정 대상 아닌 획득품 제외 / 데모 4-1 — 감정 조회 실패 500·상태 불변 → 재시도 정상 | ✅ |
| ⑤ end-round 2R → `final`, 감정 없음 | 데모 5 — 2라운드에 새로 주운 감정 대상이 열리지 않음 | ✅ |
| ⑥ `break` 에서 세 라우트 → 409 | 데모 6 — `break`·`final` 둘 다 409 `ROUND_NOT_INTERROGATING`, 상태 스냅샷 불변 | ✅ |
| ⑦ tension → 대입·bpm, 다음 `/api/chat` 누설 주사위가 새 긴장도로 (가짜 random) | 데모 7 — `random = 0.5` 고정, 시작 긴장도에선 누설 없음 → 100 대입 → 다음 질문 누설·프롬프트 달라짐, 바닥·질문 수 불변 / 데모 7-1 — 150→100, −20→0, 84.6→85 | ✅ |
| ⑧ 이후 `/api/round/next` 정상 | 데모 8 — 다섯 명 충전, 라운드 시작 긴장도 = 데모로 올린 85, 2라운드 질문 200 | ✅ |
| ⑨ 기존 테스트 전부 통과 | 110 / 110 (데모 파일 빼고 따로 실행) | ✅ |
| 없는 `suspect_id` 400 (기존 형식) | 데모 6-1 — `requireSuspectId` → 400 `UNKNOWN_SUSPECT` | ✅ |

### 2-2. 리팩터링 — 동작 불변 (diff 줄 단위)

`/api/chat` 쓰기 큐 안의 코드를 세 함수로 옮긴 것을 원래 줄과 하나씩 맞춰 봤다.

| 원래 (`/api/chat` 안) | 옮긴 곳 | 같은가 |
|---|---|---|
| `s.questions_left === 0` 일 때 R2 `session_active=false`·`evidence_left=0`, R10 `locked===id` 면 해제 | `exhaustSuspect` (`:94`) | 같다. 더한 `questions_left = 0` 은 호출 조건이 이미 `=== 0` 이라 같은 값 |
| R3 다섯 명 모두 0 → `round >= ROUNDS ? final : break`, 잠금 해제, `roundEnded = true` | `endRoundIfExhausted` (`:105`) | 같다. 조건·대입 순서 동일, 결과를 `{roundEnded, forensicsPending}` 로 돌려준다 |
| F1 `break` 면 `appraisableIds` 있으면 같은 쓰기 안에서 감정, 없으면 `forensicsPending = true` | `endRoundIfExhausted` 안 | 같다 |
| 쓰기 뒤 `[round]` 로그 → `forensicsPending` 면 후속 감정(실패는 경고) → `break` 면 `[forensics]` 로그 | `afterRoundTransition` (`:120`) | 같다. `[chat]` 로그 뒤에 부르므로 로그 순서도 같다 |
| `roundEnded`·`forensicsPending` 두 변수 (mutator 안에서 true 로만 바뀜) | `transition` 한 변수 (`if (s.questions_left === 0)` 안에서만 대입) | 같다. 응답의 `round_ended` 는 `transition.roundEnded` |

- 감정 대상 미리 읽기(`mayEndBreak`)·`assertCanAsk`·`assertNotLocked`·R8 `sessions_used`·`syncChatCount`·응답 필드는 diff 에 없다 — 손대지 않았다
- 발표 모드 핸들러도 `/api/chat` 과 같은 경합 처리: 쓰기 큐 밖에서 `assertInterrogating` + 감정 대상 미리 읽기, 큐 안에서 다시 `assertInterrogating`. 미리 못 읽은 채 라운드가 끝나면 `forensicsPending` → `afterRoundTransition` 이 후속 감정(멱등)
- 대화 기록·누설 기록·`sessions_used`·`chat_count`(DB) 를 건드리는 줄 없음

### 2-3. 응답 모양

- finish-suspect·end-round: `{ ...summarizeRound(store), round_ended }` — `GET /api/round` 와 같은 함수(`summarizeRound`)를 후속 감정 뒤에 부르므로 `forensics` 까지 최신이다
- tension: `{ success, suspect_id, tension, bpm }`, `bpm = tensionToBpm(tension)`(기존 곡선 함수). `session_start_tension`·질문 수 그대로

## 3. 클라이언트 `DemoSkip.cs`

### 3-1. 명세 2장·4장 대조

| 명세 | 코드 | 확인 |
|---|---|---|
| `demoMode` 꺼짐이면 `Update` 에서 바로 return | `:109` — 키를 읽기 전에 return. `OnGUI` 도 `:119` 에서 return | ✅ |
| F8 앉은(또는 잠긴) 용의자 끝 → 평소 돌려보내기 → 다음 용의자 선택 가능 | `:140-141` 앉은 용의자 우선·없으면 `RoundState.LockedSuspectId` → `finish-suspect` → `ApplyChatResponse(id, 0, true, …)`(평소 채팅 응답과 같은 메서드, 잠금 해제·`questionsLeftById=0` → 선택 창 회색) → 앉은 용의자면 `Inter_Manager.DismissSuspect`(평소 자동 돌려보내기가 부르는 것) | ✅ |
| F8 로 다섯 명 0 → 평소처럼 라운드 종료 화면 | `ApplyChatResponse` 가 `OnPhaseChanged` 발행 → `RoundBreakPanel.pendingAutoOpen` → 퇴장 뒤 `Inter_Manager.EnterSeatWaiting` 이 `roundBreakPanel.Open()`. 평소 마지막 질문 뒤 경로와 같다(차이는 4초 대기 없음, S2 판단 4) | ✅ |
| F9 현장 → `GoInterrogation()` (타이머 종료 경로와 같게) | `:177-181`. 현장 타이머(`Assets/Sleepyeon/SourceCode/Stopwatch.cs`)는 0 이 돼도 색·소리만 바꾸고 구역을 넘기지 않는다(직접 확인). UNITY-97 명세(`Field_Flow_Timer.md` 118행)도 "F9 에 따로 맞출 것이 없다" | ✅ |
| F9 1R → 쉬는 시간+감정 / 2R → final, 앉은 용의자 먼저 내보냄 | `:184-202` `end-round` → 반영(`ApplyChatResponse` + `round_ended` 면 `Refresh`) → `DismissSuspectIfPresent`. 쉬는 시간 화면은 용의자 퇴장 뒤 열린다 — 화면 순서는 "먼저 내보낸다" 와 같다(S2 판단 5) | ✅ |
| F10·F11 앉아 있을 때만, 결과로 `Inter_UI.UpdateBPM` | `:214-219` 착석(`SuspectEntrance.IsSeated`) 아니면 로그만. 응답 뒤 `ChatManager.HandleServerResponse` 와 같은 조건(심문 패널 보임 + 지금 대상)에서 `UpdateBPM(data.tension)` | ✅ |
| 그 밖의 단계에선 무동작(로그 한 줄) | `:259-270` 구역(심문실·None 외)·단계(심문 외) 거르기 | ✅ |
| 연타 방지, 실패는 경고 한 줄 | `:250` `requestInFlight`(코루틴 첫 줄에서 바로 켜져 같은 프레임 재진입 없음, `OnDisable` 에서 풂), 실패 `:373` 경고 한 줄 + 409 면 `RoundState.Refresh` | ✅ |
| 인스펙터 값 `demoMode=false`·키 4개·`highTension 85`·`panicTension 100`·`showHint=false` | `:18-38` | ✅ |
| 앉은/잠긴 용의자 id 는 기존 공개 값에서, 없으면 만들지 않음 | `ChatManager.BoundSuspect.IsSeated` + `currentSuspectId`, `RoundState.LockedSuspectId` — 모두 기존 public. 새 공개 값 없음 | ✅ |
| 서버 주소·요청 방식은 `RoundState` 와 같게 | 같은 기본 주소 `http://15.165.65.99:3000` 직렬화 필드, `UnityWebRequest` POST + JSON + timeout 10 | ✅ |
| 다른 스크립트·팀원 폴더 수정 0 | diff 범위 확인 | ✅ |

호출하는 기존 API 시그니처도 대조했다: `RoundState.ApplyChatResponse(string,int,bool,int,string,int)`·`Refresh()`·`IsReady`·`Phase`·`LockedSuspectId`, `ChatManager.BoundSuspect`·`currentSuspectId`·`IsProcessing`·`interrogationUI`, `Inter_Manager.IsInterrogating`·`IsSuspectPresent`·`DismissSuspect()`·`chatManager`·`interrogationUI`, `Inter_UI.mainPanel`·`UpdateBPM(int)`·`UpdateSessionInfo(int,int)`, `SuspectEntrance.IsSeated`, `GameFlowManager.Instance`·`Current`·`GoInterrogation()` — 모두 public 으로 존재(컴파일 결과와 일치).

### 3-2. S2 판단 14건 (S2 보고 3장)

| # | 판단 | S3 |
|---|---|---|
| 1 | 앉은 용의자 = `ChatManager.BoundSuspect.IsSeated` + `currentSuspectId` | 수용 — 명세 4장 "공개 값이 없으면 만들지 말고 다른 공개 값으로". `Inter_Manager.BeginInterrogationSession` 도 둘이 다르면 `currentSuspectId` 를 쓴다 |
| 2 | F8 은 앉은 용의자 먼저, 없으면 잠긴 용의자 | 수용 — 명세 "앉아 있는(또는 잠긴)" |
| 3 | 잠기지 않은 용의자를 끝내면 다른 용의자 잠금은 그대로 | 수용(해석) — 발견 F3 참고 |
| 4 | F8·F9 는 4초 대기 없이 바로 돌려보냄 | 수용 — 명세는 "평소 돌려보내기 경로" 만 요구, 같은 `DismissSuspect` |
| 5 | F9 순서: 요청 → 반영 → 돌려보내기 | 수용 — 실패하면 내보내지 않아 상태가 어긋나지 않는다. 화면상 퇴장 → 쉬는 시간 순서는 명세와 같다 |
| 6 | 용의자 답 대기 중(`IsProcessing`) 키 무시 | 수용 — 명세보다 한 겹 더 막는 것. 답 대기 중 F10 이면 그 질문의 쓰기가 옛 긴장도 기준으로 덮고, F8·F9 면 그 질문이 409 가 되는 것을 서버 코드로 확인 |
| 7 | `ChatManager` 내부 남은 질문·입력 잠금은 갱신 안 함 | 수용 — private, 공개 경로 없음. 바로 내보내므로 화면에 안 남고, 다시 앉히면 `BeginSession` 이 서버 값(0)으로 잠근다 |
| 8 | F9 현장은 `GoInterrogation()` 하나 | 수용 — `Stopwatch.cs` 직접 확인(구역 전환 없음) |
| 9 | `tension` 은 JSON 숫자만, 반올림 저장, 아니면 400 `INVALID_TENSION`(새 코드) | 수용 — 명세에 없는 에러 코드지만 기존 형식(`ApiError`). S2 문서 영향에 206 에러 표 추가로 올라 있다 |
| 10 | 이미 0 인 용의자에게 finish-suspect 는 200(멱등) | 수용 |
| 11 | 감정 대상 조회 실패면 finish-suspect·end-round 도 500·상태 불변 | 수용 — `/api/chat` 과 같음, 데모 4-1 |
| 12 | 클라이언트가 구역·단계를 먼저 보고, `RoundState` 미준비면 서버 판단(409)에 맡김 | 수용 — `RoundBreakPanel.IsInInterrogationZone` 과 같은 판단 |
| 13 | 안내 글자는 `OnGUI` | 수용 — 씬 연결 없이, 기본 꺼짐 |
| 14 | 인스펙터 참조 칸 없음, 키를 누를 때 찾음 | 수용 — 통합이 연결할 것 없음 |

명세와 어긋나는 판단은 없다.

## 4. 보안

- 발표 모드 API 는 인증 없이 라운드를 끝내고 긴장도를 바꾼다. 다른 게임 API 와 같은 수준(명세 3장)이고, **`DEMO_MODE=1` 일 때만 라우트가 생긴다** — 꺼져 있으면 Express 기본 404(핸들러 자체가 없음)
- 기본 꺼짐 보장: 정확히 `"1"` 만 켜짐(`"true"`·`"0"`·없음은 꺼짐, 데모 1). 저장소에 `DEMO_MODE` 를 켜는 설정 파일 없음. 운영 EC2 는 이 PR 코드가 배포되지 않았고 404 확인
- 클라이언트 `demoMode` 가 실수로 켜진 채 빌드돼도 서버가 꺼져 있으면 404 경고만 남고 상태는 바뀌지 않는다(두 겹)
- 남는 위험은 운영 절차뿐 — 발견 F2

## 5. 발견

| # | 심각도 | 파일:줄 | 내용 | 재현·근거 | 권고 |
|---|---|---|---|---|---|
| F1 | 정보 | `Assets/Jeong/Scripts/DemoSkip.cs:26` | F10 기본 키는 Windows 에서 시스템 키(메뉴 바 활성, `WM_SYSKEYDOWN`)로 오는 키다. 에디터 Play 중 Game 뷰가 F10 을 못 받거나 메뉴로 포커스가 갈 수 있다 — **미확인**(워크트리에 에디터가 없다) | 통합 확인에서 F10 한 번 눌러 `[DemoSkip] F10 긴장도 85` 로그가 찍히는지 | 안 되면 인스펙터에서 `highTensionKey` 만 바꾼다(코드 수정 불필요). 빌드로 녹화하면 해당 없음 |
| F2 | 낮음 | 운영 절차 (`Server/index.js:839` `dotenv.config()`) | `dotenv` 는 이미 있는 환경변수를 덮지 않는다. EC2 에서 `.env` 대신 셸에서 `DEMO_MODE=1 pm2 restart … --update-env` 로 켜면 pm2 가 그 환경을 기억해, `.env` 를 고치고 `pm2 restart` 해도 계속 켜져 있을 수 있다 | 코드 읽기(dotenv 기본 동작) | EC2 에서는 **`.env` 한 줄로만** 켜고 끈다(S2 통합 메모와 같음). 끈 뒤 기동 로그에 `[demo] 발표 모드 켜짐` 이 없는지 + `POST /api/demo/tension {"suspect_id":"nobody"}` 가 **404** 인지 확인 |
| F3 | 정보 | `Server/index.js:94-101`, `DemoSkip.cs:140-141` | finish-suspect 의 "잠금 해제" 는 **그 용의자가 잠겨 있을 때만**(R10 공용 함수) 푼다. 명세 문구를 전역 해제로 읽으면 다르다. 정상 흐름에선 앉은 용의자 = 잠긴 용의자라 차이가 안 드러나고, 드문 경우(통신 실패 탈출구로 잠긴 A 를 내보내고 B 를 앉힌 상태)엔 F8 을 두 번(B → 잠긴 A) 누르면 풀린다 | 데모 2-1 이 이 동작을 고정 | 수용. 명세 고칠 필요 없음(브레인 판단) |
| F4 | 정보 | `DemoSkip.cs:42` | 서버 주소가 `RoundState`·`ChatManager` 와 따로 직렬화된다. 로컬 서버로 녹화하면 `DemoSkip.serverBaseUrl` 도 같이 바꿔야 한다 — 안 바꾸면 EC2 로 가서 404 경고(상태 변화 없음) | 코드 읽기 | 통합 확인·녹화 준비 때 주소를 셋 다 같은 값으로. 커밋하지 않는다(`201_common.md` 4.3) |
| F5 | 정보 | `DemoSkip.cs:214-219` | F10·F11 은 용의자가 **착석을 마친 뒤**에만 동작한다(걸어오는 중엔 로그만). 명세대로다 | 대본 5번 "선택 → **F11**" | 녹화 요령: 용의자가 앉고 심문창이 열린 뒤 누른다 |

## 6. 통합에 넘길 것

- **부착**: 항상 켜진 `GameManager` 에 `DemoSkip` 추가, 연결할 참조 없음. **커밋하는 씬에는 `demoMode` 꺼짐·`showHint` 꺼짐**(⚠2·⚠3)
- **명세 6장 확인 순서** 그대로. 더해서 볼 것: F10 이 에디터에서 잡히는지(F1), 서버 주소 셋이 같은지(F4), F10·F11 은 착석 뒤(F5)
- **EC2 에서 켤 때**: `.env` 한 줄 → `pm2 restart crime-server` → 기동 로그 `[demo] 발표 모드 켜짐`. 녹화 뒤 줄 지우고 `pm2 restart` → 로그에 `[demo]` 없음 + 404 확인(F2). `.env` 를 만지기 전 저장소 밖 백업은 `206_server.md` 배포 절차대로
- 서버 변경은 데모 라우트 + 동작 불변 리팩터링뿐이라 `DEMO_MODE` 없이 배포하면 운영 동작이 같다(기존 110 테스트). 배포 시점은 브레인 판단
- 문서 영향은 S2 보고서 끝 절 그대로(`206_server.md` 환경변수·2-6 표·에러 코드 2개·6장 실행, `202_interrogation.md` 한 줄). 에러 코드 `INVALID_TENSION` 은 명세에 없던 것이라 206 에 꼭 올린다

## 7. 하지 않은 것

- Play Mode·실제 키 입력 — 워크트리에 에디터가 없다. 명세 6장 통합 확인 몫
- EC2 `.env` 내용 확인 — `.env` 읽기는 막혀 있다(deny). 대신 저장소 diff 와 상태를 바꾸지 않는 404 요청으로 확인
