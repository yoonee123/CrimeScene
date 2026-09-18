# S2 구현 보고: 심문 라운드제 — 쉬는 시간·2라운드·1라운드 뒤 지목 (UNITY-221)

- 세션: `[S2 심문 라운드제]`, 2026-09-18. 브랜치 `feat/interrogation-rounds` (origin/main `ee502dd` 기준)
- 명세: `Docs/Specs/Interrogation_Rounds.md` (확정, ⚠ 항목은 제안값 그대로 구현하고 인스펙터로 바꿀 수 있게 둠)
- 범위: `Server/`(상태·API·테스트), `Assets/Jeong/Scripts/`(수정 3개 + 신규 3개), 이 보고서. 씬·프리팹·팀원 폴더(`Assets/Jiho` 포함)·`Assets/Main/`·DB 무수정
- 검증: `cd Server && npm test` — **94개 전부 통과** (변경 전 79개 → 후 94개). 배치모드 컴파일 결과는 3장
- 작업 보드: UNITY-221 은 앞 세션이 이미 RUNNING 으로 올려 두었다(`start` 재실행 안 함). 끝에 `set UNITY-221 IMPLEMENTED --role S2`
- 참고: 로컬에 같은 이름 브랜치 `feat/interrogation-rounds` 가 남아 있었다(앞 세션 흔적, 커밋 `c019c55` = origin/main 의 조상, 고유 커밋 없음, 원격 없음, 워크트리 없음). 조상임을 확인하고 `checkout -B` 로 origin/main 위에 다시 만들었다

---

## 1. 변경 파일

| 파일 | 변경 | 명세 |
|---|---|---|
| `Server/lib/tension.js` | 새 상수 `QUESTIONS_PER_ROUND`(8)·`ROUNDS`(2)·`EVIDENCE_PER_ROUND`(1). 옛 이름 `QUESTIONS_PER_SESSION`·`SESSIONS_PER_SUSPECT`·`EVIDENCE_PER_SESSION` 은 새 값을 가리키는 별칭으로 남김. `resolveQuestionsPerRound(env, logger)` — 1~8 정수만, 비어 있으면 8, 그 밖(`0`·`9`·`abc`·`2.5`·`-1`)은 8 + 경고 한 줄 | 3-2 |
| `Server/lib/state.js` | `STATE_VERSION` 3. 루트 `round:1`·`phase:"interrogating"`·`locked_suspect_id:null`. 용의자 초기 상태 = 질문 N·증거 1·`session_active:true`(게임 시작부터 1라운드). `normalizeRoot` 가 옛 파일(round 없음)·잘못된 값을 `1·interrogating·null` 로 채움(용의자 필드는 그대로). 저장소에 `getGame()`·`updateGame(mutator)`(루트 전체를 한 번의 원자적 쓰기, mutator 가 던지면 상태 불변)·`setRound({round, phase}, refill, check)`·`setQuestionsPerRound(n)`·`questionsPerRound`. `reset(id)` 는 루트를 1라운드·잠금 해제로 | 3-1, R9 |
| `Server/index.js` | 아래 2장. `summarizeState(state, game)` 에 `round`·`phase`·`locked_suspect_id`, `summarizeRound`·`canAccuse` export | 3-3·3-4 |
| `Server/test/helpers.js` | 신규. `api.test.js` 에 있던 가짜 generate·DB 풀·`startServer` 를 옮기고 `env`·`store` 주입, `endRoundDirectly(store)`(API 40회 없이 라운드 종료) 추가. 이름이 `*.test.js` 가 아니라 테스트로 돌지 않는다 | — |
| `Server/test/rounds.test.js` | 신규. 명세 3-5 의 1~16 을 한 건씩 | 3-5 |
| `Server/test/api.test.js` | 라운드 규칙으로 수정(4장) | 3-5 |
| `Server/test/state.test.js` | 초기 상태 기대값 3건 수정(4장) | 3-5 |
| `Assets/Jeong/Scripts/RoundState.cs` | 신규(4-1). 아래 5장 | 4-1 |
| `Assets/Jeong/Scripts/RoundBreakPanel.cs` | 신규(4-3·4-4, 최소 지목을 같은 스크립트에 둠 — `AccusePanel.cs` 로 나누지 않음) | 4-3·4-4 |
| `Assets/Jeong/Scripts/SuspectSelectRoundGate.cs` | 신규(4-6) | 4-6 |
| `Assets/Jeong/Scripts/ChatManager.cs` | 응답 필드·phase 문구·잠금·`ShowSystemNotice`·`LastRequestFailed`·`IsProcessing` | 4-2, 4-5 |
| `Assets/Jeong/Scripts/Inter_Manager.cs` | `DismissSuspect`·`RequestDismiss`·`StandUp`·좌석 대기·자동 돌려보내기·`OnSuspectDismissed` | 4-5 |
| `Assets/Jeong/Scripts/Inter_UI.cs` | `OnClickClose` → `Inter_Manager.RequestDismiss` (기존 `EndInterrogation` 대신) | 4-5 4 |

신규 스크립트 3개의 `.meta` 는 배치모드 컴파일(3장)로 유니티가 만든 것을 커밋에 포함했다.

## 2. 서버 규칙 구현 (R1~R10)

| # | 구현 |
|---|---|
| R1 | `/api/chat` 은 `phase == interrogating` 이고 그 용의자 `questions_left > 0` 일 때만. 아니면 409 `NO_QUESTIONS_LEFT`, `extra` 에 `summarizeState` + `round`·`phase`·`locked_suspect_id` |
| R2 | 질문 1회 `questions_left -1`, 0 이면 `session_active=false`·`evidence_left=0` (기존과 같음) |
| R3 | 같은 요청의 같은 쓰기(`updateGame`) 안에서 다섯 명 모두 0 이면 `round 1 → break`, `round 2 → final`. 응답 `round_ended: true` |
| R4 | `POST /api/round/next`: 쓰기 큐 안에서 `phase == break` 와 요청 시점 round 를 다시 확인(동시 두 번이면 한 번만 넘어감, 나머지 409). `round+1`·`interrogating`·다섯 명 질문 N·증거 1·`session_active=true`·`session_start_tension = 현재 tension`·잠금 해제. 아니면 409 `ROUND_NOT_BREAK` |
| R5·R6 | 공식(`applyTurn`) 무수정. 하한은 `session_start_tension`(1라운드 = 캐릭터 시작값, 2라운드 = R4 시점 값). 긴장도·누설·`used_item_ids`·기록은 라운드를 넘어 유지 |
| R7 | 지목 가능 = `round >= 2 || phase == break`. 아니면 409 `ROUND_NOT_FINISHED`, `extra.remaining = [{suspect_id, questions_left}]`(질문 남은 용의자만), `round`·`phase`. `ALREADY_ACCUSED` 검사가 먼저(기존 순서) |
| R8 | 그 라운드에서 그 용의자의 첫 질문(기록에 이번 `round` 줄이 없음)일 때 `sessions_used +1` 후 `syncChatCount`(실패는 경고만). `sessions_left = ROUNDS - round`. start 는 더 이상 DB 를 건드리지 않는다 |
| R9 | `reset-tension`: 그 용의자 초기 상태(질문 N·증거 1), 루트 `1·interrogating`·잠금 해제, 지목 기록 삭제 |
| R10 | 루트 `locked_suspect_id`. 질문이 처리될 때 null 이면 그 용의자로 잠그고, 그 용의자 질문이 0 이 되면 푼다. 잠금 중 다른 용의자 `/api/chat`·`/api/interrogation/start`(별칭 포함) 409 `SUSPECT_LOCKED`(`extra.locked_suspect_id`·`questions_left`, 메시지 "`<이름>`의 심문을 먼저 마쳐야 합니다."). 증거 거절 응답은 잠그지 않는다. 라운드 전환·초기화 때 null |

**LLM 대기 중 경합.** `/api/chat` 은 Gemini 호출 전에 R1·R10 을 검사하고, 응답을 받은 뒤 쓰기 큐 안에서 한 번 더 검사한다(그사이 다른 요청이 잠금을 걸었거나 라운드를 끝냈으면 409, 상태 불변). 같은 용의자에 마지막 질문 두 개가 동시에 오면 둘째는 409 가 된다(기존에는 `Math.max(0, …)` 로 삼켰다).

**API 모양.**

| API | 응답 |
|---|---|
| `POST /api/interrogation/start` (+ `/api/suspects/interrogate`) | 소비·충전 없음, `resumed: true` 고정, `NO_SESSIONS_LEFT` 삭제, `round`·`phase`·`locked_suspect_id` 추가 |
| `POST /api/interrogation/end` | 아무것도 바꾸지 않음, `ended: false` 고정 |
| `POST /api/chat` | 기존 필드 + `round`·`phase`·`round_questions_left`(다섯 명 합)·`round_ended`. 증거 거절 응답에도 같은 네 필드(`round_ended:false`) |
| `GET /api/interrogation/state/:id` | `round`·`phase`·`locked_suspect_id` 추가 |
| `GET /api/round` (신규) | `{ success, round, rounds, phase, questions_per_round, round_questions_left, can_accuse, locked_suspect_id, accusation:{done, suspect_id}, suspects:[{suspect_id, questions_left, evidence_left}] }` — `suspects` 는 `SUSPECT_IDS` 순서, `isKiller` 없음. **`questions_per_round` 는 명세 표에 없던 필드**(클라이언트가 환경변수 값을 알 수 있게 추가) |
| `POST /api/round/next` (신규) | R4, 성공 시 `GET /api/round` 와 같은 모양 |
| `GET /api/interrogation/history/:id` (신규) | `{ success, suspect_id, turns:[{round, role, text, item_id}] }` — 키는 이 넷뿐(긴장도·누설·감정 없음), 옛 기록 `round: null`, `item_id` 는 플레이어 줄만 |

**환경변수 `QUESTIONS_PER_ROUND`.** `createApp` 이 `env` 에서 읽고 기동 로그 `[round] 라운드당 질문 N` 을 찍는다. 저장소 값과 다르면 `store.setQuestionsPerRound(N)` 으로 주입한다(아직 한 번도 쓰거나 파일을 읽지 않은 저장소면 초기 상태도 N 으로 다시 만든다 — 테스트용 메모리 저장소). `main()` 은 `load()` 전에 같은 값을 저장소에 넘겨 새 상태 파일의 초기 충전도 N 이 되게 한다. 초기 충전·`/api/round/next`·초기화·응답이 모두 이 값 하나를 쓴다. EC2 `.env` 에는 넣지 않는다.

## 3. 배치모드 컴파일

| 항목 | 값 |
|---|---|
| 명령 | `"C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe" -batchmode -quit -nographics -projectPath <이 워크트리> -logFile <세션 스크래치>\unity_compile.log` |
| 결과 | 종료 코드 0, `Exiting batchmode successfully now!` |
| `error CS` | **0** |
| `warning CS` | 0 |
| `.meta` | `RoundState.cs.meta`·`RoundBreakPanel.cs.meta`·`SuspectSelectRoundGate.cs.meta` 유니티가 생성, 커밋에 포함 |
| 커밋에서 뺀 것 | 임포트가 건드린 `.vscode/settings.json`·`ProjectSettings/ShaderGraphSettings.asset` (범위 밖, 되돌림) |

워크트리에는 에디터가 없어 Play Mode·씬 연결은 확인하지 않았다(통합 몫, 명세 7장 5).

## 4. 기존 테스트 수정 (라운드 규칙에 맞게)

| 파일 | 테스트 | 수정 |
|---|---|---|
| `api.test.js` | start 요약·별칭·chat_count | start 는 소비·DB 갱신 없음(`resumed:true`, `sessions_used 0`, 라운드 필드), chat_count 는 첫 질문에서 1 |
| `api.test.js` | `start: 세션 2회 소진 후 409 NO_SESSIONS_LEFT` | **삭제** (코드가 없어짐. 대체: rounds 7) |
| `api.test.js` | `chat: 활성 세션 없으면 409 …` | start 없이도 질문 가능하므로 409 부분 삭제, 빈 요청 400 만 남김 (대체: rounds 1) |
| `api.test.js` | 질문 소진 뒤 다음 세션 | 다음 "세션" 을 `endRoundDirectly` + `/api/round/next` 로 |
| `api.test.js` | 증거 등급 테스트 2라운드 부분, 증거 단위 2·3·5·6·자동 종료 | 같은 방식. 새 상태 `evidence_left` 기대 0 → 1, `resumed` 기대 false → true, end 는 `ended:false`·질문 유지 |
| `api.test.js` | end | "남은 질문 소멸" → "지우지 않는다" |
| `api.test.js` | accuse 두 건 | `INTERROGATIONS_REMAINING` → `ROUND_NOT_FINISHED`, 소진 조건을 `endRoundDirectly`(break) 로 |
| `api.test.js` | reset 두 건 | 초기 증거·질문 기대 1·8, chat_count 선행을 start → chat |
| `state.test.js` | 새 상태·필드 보완·초기 evidence | 초기 질문 8·증거 1·`session_active:true`, `version 3`·`round`·`phase`·`locked_suspect_id` 확인 |

## 5. 테스트 수

| 파일 | 전 | 후 |
|---|---|---|
| `api.test.js` | 29 | 28 (−1, NO_SESSIONS_LEFT 삭제) |
| `auth.test.js` | 2 | 2 |
| `prompt.test.js` | 12 | 12 |
| `rounds.test.js` | — | 16 (명세 3-5 의 1~16) |
| `state.test.js` | 17 | 17 |
| `suspects.test.js` | 8 | 8 |
| `tension.test.js` | 11 | 11 |
| **합계** | **79** | **94** |

## 6. 클라이언트 구현 요약

- **`RoundState`** (싱글턴, `EvidenceState` 패턴): `Start` 에서 `GET /api/round`, 첫 실패 시 5초 뒤 1회 재시도. 공개 `IsReady`·`LastRequestFailed`·`Round`·`Rounds`·`Phase`(enum `RoundPhase`)·`QuestionsPerRound`·`RoundQuestionsLeft`·`CanAccuse`·`LockedSuspectId`·`AccusationDone`·`QuestionsLeft(id)`(모르면 −1). `Refresh()`, `ApplyChatResponse(round, phase, roundQuestionsLeft)`(명세 모양) + 용의자·잠금까지 반영하는 오버로드(ChatManager 가 씀), `RequestNextRound(onDone)`. 이벤트 `OnChanged`·`OnPhaseChanged`(첫 조회로 값을 채울 때는 발행하지 않는다 — 쉬는 시간 판을 이어서 열었을 때 화면이 저절로 뜨지 않게). 서버 URL 은 인스펙터 필드(기본값 `ChatManager` 와 같음)
- **`ChatManager`**: 응답 클래스에 `round`·`phase`·`round_questions_left`·`round_ended`(시작 응답에는 `round`·`phase`·`locked_suspect_id`). 채팅 성공·증거 거절 모두 `RoundState.ApplyChatResponse`. 질문 0 이 되면 답은 평소대로 표시한 뒤 "심문을 마쳤습니다. 용의자를 돌려보냅니다." 로 입력 잠금, 이 답으로 라운드가 끝났으면 다음 줄에 break/final 문구. 409 `NO_QUESTIONS_LEFT` 는 `extra.phase` 로 4-2 의 세 문구, 409 `SUSPECT_LOCKED`(채팅·시작 모두)는 서버 문구 "`<이름>`의 심문을 먼저 마쳐야 합니다." 로 잠금. `NO_SESSIONS_LEFT` 분기·`NoSessionsMessage`·`SessionEndedMessage` 삭제(플레이어에게 보이는 "세션" 문구 없음). `BeginSession` 은 그대로 부르고 응답 뒤 `RoundState.Refresh()`
- **`Inter_Manager`**: 닫기 = `RequestDismiss()` → (응답 대기 중이면 "답을 기다리는 중입니다." 로 보류) → 잠긴 용의자이고 질문이 남았으면 "아직 질문이 N개 남았습니다. 심문을 끝까지 마쳐야 합니다."(`ChatManager.ShowSystemNotice`, 안내 영역이 있으면 덮어쓰고 없으면 시스템 말풍선 하나를 다시 씀 — 연속으로 쌓이지 않음) → 아니면 `DismissSuspect()`: 심문 UI 숨김 → 기존 종료 루틴 2-2 를 뗀 `LeaveSuspectsRoutine` → 좌석 대기. 좌석 대기에서 `interrogating` 이면 선택 UI, `break`/`final` 이면 쉬는 시간 화면을 앉은 자리에서 연다. **탈출구**: `RoundState` 미조회·마지막 요청 통신 실패(`RoundState.LastRequestFailed` 또는 `ChatManager.LastRequestFailed`)면 막지 않는다. 8회째 답을 받으면 `autoDismissDelay`(⚠ 4초) 뒤 자동 `DismissSuspect`, 그 사이 닫기를 누르면 바로. `StandUp()` = 기존 `EndInterrogation`(선택 UI·쉬는 시간 화면·일어나기 버튼 정리 추가). `OnInterrogationEnded` 는 일어났을 때만, 돌려보내기는 새 `OnSuspectDismissed`. **ESC 는 이제 돌려보내기 요청**(용의자가 앉아 있거나 입장 중일 때만, 같은 잠금 규칙) — 예전처럼 ESC 로 일어나면 잠긴 심문을 빠져나갈 수 있어서다. 좌석 대기에서 ESC 는 무시(일어나기는 버튼만)
- **`RoundBreakPanel`**: 4-3 표의 필드 전부 + `logScrollRect`·`statusText`(선택)·`suspectNames`(선택)·`openKey`(⚠ L)·`interManager`·`chatManager`·`notebookToggle`(비면 탐색). 자동 열림은 `OnPhaseChanged` 가 Break/Final 이면 표시해 두고 앉은 용의자가 퇴장한 뒤(좌석 대기) 또는 서 있으면 바로. L 키는 용의자 착석·입장·퇴장 중, 착석·기립 연출 중, 수첩 열림, 입력창 타이핑 중에는 무시. 열 때 `UIFocus.Acquire(this)`, 닫을 때 `Release`. 좌석 대기에서 열면 선택 UI 를 가리고, 닫으면(interrogating 일 때) 선택 UI 로 돌아간다. 첫 탭 = 마지막으로 심문한 용의자(이번 실행에서 받은 채팅 응답 기준), 없으면 첫 번째. 탭을 누를 때마다 기록 API 로 새로 받는다(캐시 없음, 라운드 전환 뒤 열린 탭은 다시 받음). 기록 형식: 라운드 머리글 `— 1라운드 —`(옛 기록은 `— 이전 기록 —`), `나: …`, `<이름>: …`, 증거 줄 `나: [증거] <item_name>`(이름은 `EvidenceState`, 없으면 item_id) 다음 줄에 그때 한 말. 긴장도·심박수·누설은 표시하지 않는다. HUD 문구는 4-3·4-5 7 그대로, 심문실 구역 밖에서 숨김, `hudText` 가 비면 경고 한 줄
- **최소 지목**: 용의자 버튼 → 확인 문구 → 확인 → `POST /api/accuse`(요청 중 버튼 잠금) → 200 또는 409 `ALREADY_ACCUSED` 의 `isKiller` 로 "체포 성공"/"오인 체포" 2초(`accuseResultDelay`) → `GameFlowManager.RequestEnding(isKiller)`(없거나 Ending 구역이 없으면 문구가 남고 닫기 버튼만 다시 켜짐). 409 `ROUND_NOT_FINISHED` 는 "1라운드를 마친 뒤 지목할 수 있습니다.", 통신 실패는 "서버에 연결하지 못했습니다. 다시 시도하세요." + 잠금 해제. 진범 ID 는 클라이언트에 없다. `useExternalAccuseUI` 를 켜면 `onAccuseRequested` 만 부른다
- **`SuspectSelectRoundGate`**: 선택 창 `OnEnable` 마다 `RoundState.Refresh()` + `GET /api/suspects` 직접 1회 → 슬롯 i ↔ 응답 i 번째 `suspect_id`. `interrogating` 이고 `questions_left == 0` 이면 슬롯 `CanvasGroup.alpha = dimAlpha`(없으면 추가)·`interrogate_Button.interactable = false`·`doneLabelName` 오브젝트 켬, 아니면 원래대로. `RoundState.OnChanged` 에도 다시 적용. 받기 전·실패 시 아무것도 가리지 않는다. 잠긴 용의자만 고르게 하는 처리는 하지 않았다(명세 8장에서 한지호 쪽 선택 사항, 서버가 409 로 막는다)

## 7. 통합이 만들 UI 오브젝트와 연결할 필드 (Main_Scene, 심문실 구역)

`GameFlowManager` roots 규칙상 상시 UI 에 넣지 않는다 — 심문실 구역 루트 아래에 둔다(명세 7장 2).

| # | 오브젝트 (제안 이름) | 부모 | 컴포넌트 / 연결 |
|---|---|---|---|
| 1 | `RoundState` | GameManager 자식 등 **항상 켜진** 오브젝트 (EvidenceState 옆) | `RoundState`. `serverBaseUrl` 은 기본값(EC2) 그대로, 로컬 서버 확인 때만 바꾼다 |
| 2 | `RoundUI` | 심문실 구역 Canvas | `RoundBreakPanel` 을 **여기(켜진 오브젝트)** 에 붙인다. 아래 3~5 를 자식으로 |
| 3 | `RoundUI/HudText` (TMP) | `RoundUI` | `RoundBreakPanel.hudText` (**필수**). 화면 모서리 한 줄 |
| 4 | `RoundUI/BreakPanel` (처음 꺼짐) | `RoundUI` | `panel`. 자식: `TitleText`(TMP) → `titleText`, 용의자 탭 버튼 5개 → `suspectButtons[0..4]`, `LogScroll`(ScrollRect) → `logScrollRect`, 그 Content 안 `LogText`(TMP, 여러 줄·세로 자동 크기) → `logText`, `NextRoundButton`("2라운드 시작") → `nextRoundButton`, `AccuseButton`("지목하기") → `accuseButton`, `CloseButton`("닫기") → `closeButton`, 선택 `StatusText`(TMP) → `statusText` |
| 5 | `RoundUI/BreakPanel/AccusePanel` (처음 꺼짐, BreakPanel 위에 겹침) | `BreakPanel` | `accusePanel`. 자식: 용의자 버튼 5개 → `accuseSuspectButtons[0..4]`, `ConfirmText`(TMP) → `accuseConfirmText`, `ConfirmButton`("지목") → `accuseConfirmButton`, `CancelButton`("취소") → `accuseCancelButton`, `ResultText`(TMP) → `accuseResultText`. `useExternalAccuseUI` 는 끈다 |
| 6 | `RoundBreakPanel.suspectIds` | — | 기본값 `beautiful, director, reporter, screening, swan`(서버 `SUSPECT_IDS` 순서). 탭 버튼·지목 버튼을 이 순서로 놓거나 배열을 버튼 순서에 맞게 바꾼다. `suspectNames` 는 비우면 탭 버튼 글자를 이름으로 쓴다 |
| 7 | `RoundBreakPanel.interManager`·`chatManager`·`notebookToggle` | — | 비워도 탐색으로 채워진다(연결 권장) |
| 8 | 일어나기 버튼 `StandUpButton`("일어나기", 처음 꺼짐) | 용의자 선택 UI 옆(선택 UI 와 같은 Canvas, **선택 UI 자식이 아니게** — 쉬는 시간 화면을 연 좌석 대기에서도 보여야 한다) | `Inter_Manager.standUpButton` 에 GameObject 연결, 버튼 OnClick → `Inter_Manager.StandUp`. 보이기·숨기기는 `Inter_Manager.Update` 가 한다 |
| 9 | `Inter_Manager.roundBreakPanel` | — | 2 의 `RoundBreakPanel` (비면 탐색). `autoDismissDelay` 기본 4(⚠) |
| 10 | 심문 UI 닫기 버튼 | 기존 | OnClick 은 이미 `Inter_UI.OnClickClose` 면 그대로 둔다(코드가 돌려보내기로 바뀜). **글자를 "돌려보내기" 로**. OnClick 이 `Inter_Manager.EndInterrogation` 에 직접 연결돼 있다면 `Inter_UI.OnClickClose` 로 바꾼다 |
| 11 | `SuspectSelectRoundGate` | `SuspectManager` 가 붙은 선택 창 오브젝트 (**씬 인스턴스에만**, `Assets/Jiho` 프리팹 원본 무수정) | `suspectManager` 비면 같은 오브젝트·부모에서 찾음. `dimAlpha` 0.35. 선택: 슬롯마다 "심문 완료" 글자 오브젝트(처음 꺼짐)를 만들고 그 이름을 `doneLabelName` 에. 이 컴포넌트는 선택 창이 켜질 때(`OnEnable`) 동작하므로 **창이 열릴 때 켜지는 오브젝트**에 붙인다 |
| 12 | `Inter_Manager.escapeBlockingPanels` | — | 기존 그대로. 쉬는 시간 화면이 열려 있으면 코드가 ESC 를 무시한다 |

**씬 연결 확인 필요 (S2 는 코드 경로만 봄).** 한지호 `SuspectManager` 는 용의자를 고르면 `suspectSelectionCanvas` 를 끈다. `Inter_Manager.OpenSuspectSelectUI` 는 이제 그 오브젝트가 꺼져 있으면 다시 켠다(같은 오브젝트면 무영향). 좌석 대기에서 선택 창이 다시 보이는지 Play 로 확인한다.

## 8. 옛 상태 파일 처리

- 옛 파일(v2, `round` 없음)을 읽으면 루트를 `round:1, phase:"interrogating", locked_suspect_id:null` 로 채우고 **용의자 필드는 그대로 둔다**(테스트 rounds 10). 잘못된 값(`round:"x"`, `phase:"nap"`, 없는 용의자 잠금)도 같은 기본값
- 그래서 EC2 의 지금 파일을 그대로 읽으면 세션 밖이던 용의자는 `questions_left 0` 으로 남아 1라운드가 진행되지 않는다. **배포 직후 5명 `POST /api/reset-tension`** 이 필요하다(명세 7장 1). 초기화 뒤 `GET /api/round` 가 `round 1 · interrogating`·`round_questions_left 40` 이면 정상
- 옛 기록 줄(`round` 없음)은 기록 API 에서 `round: null`, 화면에서 `— 이전 기록 —`. 초기화하면 기록도 지워지므로 실제로는 보이지 않는다
- 저장 파일에 `version: 3` 이 들어간다. `version` 을 읽어 분기하는 코드는 없다

## 9. 4-5 9 `SuspectEntrance` 재입장 확인 (코드 경로)

- **같은 용의자 재호출**: 퇴장 루틴(`LeaveChairRoutine`) 끝에서 `isMoving=false`·`isArrived=false`·`leaveRoutine=null`, 시작 포즈로 스냅, `isSitting`·`isWalking`·`IsTalking` false, 상체 레이어 0, 자기 바인딩 해제. `TriggerWalkToChair` 의 가드(`isMoving || isArrived`)를 통과하고 시작 포즈 캐시는 그대로(`hasStartPose`) → 재입장 가능. **수정 없음**
- **다른 용의자 연속 호출**: 용의자마다 독립 인스턴스. `Inter_Manager` 가 퇴장이 끝날 때까지(최대 `suspectLeaveTimeout`) 기다린 뒤 선택 UI 를 다시 열므로 두 용의자가 겹치지 않는다. 새 용의자 도착 → `SetSuspectArrived` → `isPlayerSeated` 가 좌석 대기 동안 true 로 남아 있어 심문 UI 가 열리고 `BeginSession` 호출
- **선택 버튼 → `SuspectEntrance` 매핑**: `SuspectManager` 가 슬롯 i(= `/api/suspects` 의 i 번째, `ORDER BY suspect_id`)의 버튼에 `suspectEntrances[i]` 를 붙인다. 씬의 `suspectEntrances` 목록 순서가 DB 정렬 순서와 맞아야 한다 — 씬 연결이라 통합이 확인
- 주의: 퇴장 도중 같은 용의자를 다시 부르면 `TriggerWalkToChair` 가 경고만 하고 무시한다. 새 흐름은 퇴장 완료 뒤에만 선택 UI 를 여므로 이 경우가 생기지 않는다

## 10. 알려진 한계·통합 확인 항목

1. 잠금 판단은 `RoundState` 캐시다. 채팅 응답으로 바로 갱신되지만, 다른 경로(다른 클라이언트, 디버그 초기화)로 서버가 바뀌면 다음 `Refresh` 까지 어긋날 수 있다. 어긋나도 서버가 409 로 막는다
2. 응답을 기다리는 중 닫기는 보류한다("답을 기다리는 중입니다."). 명세에 없는 동작이다 — 그 질문이 서버에서 잠금을 거는데 클라이언트는 이미 돌려보낸 상태가 되는 것을 막으려고 넣었다. 채택 여부는 브레인 판단
3. ESC 의 뜻이 "일어나기" 에서 "돌려보내기 요청" 으로 바뀌었다(6장). 좌석 대기에서 ESC 는 아무것도 하지 않는다
4. 쉬는 시간 판을 게임 도중 이어서 연 경우(서버가 이미 break) 첫 조회로는 화면이 저절로 뜨지 않는다. 앉으면 좌석 대기에서 열리고, L 로도 열 수 있다
5. 최소 지목 뒤 Ending 구역이 없으면 결과 문구가 남고 닫기만 된다(명세 4-4 마지막 문단)
6. 한지호 `SuspectManager` 의 클릭 경로는 여전히 `POST /api/suspects/interrogate` 를 부른다. 잠금 중이면 409 를 받아 그쪽에서 에러 로그 한 줄이 찍히지만 동작에는 영향이 없다(8장 요청 대상)

## 11. 문서 영향 (브레인 전달)

- `Docs/206_server.md`: 세션 규칙 → 라운드 규칙(R1~R10), 새 API 3개(`GET /api/round`·`POST /api/round/next`·`GET /api/interrogation/history/:id`), start·end 동작 변경, 에러 코드 `NO_SESSIONS_LEFT`·`INTERROGATIONS_REMAINING` 삭제·`ROUND_NOT_FINISHED`·`ROUND_NOT_BREAK`·`SUSPECT_LOCKED` 추가, 환경변수 `QUESTIONS_PER_ROUND`, 상태 파일 v3(`round`·`phase`·`locked_suspect_id`, 기록 줄 `round`), `GET /api/round` 의 `questions_per_round` 필드
- `Docs/202_interrogation.md`: 닫기 = 돌려보내기, 일어나기 버튼, 좌석 대기, ESC 동작, 자동 돌려보내기, 새 스크립트 3개
- `Docs/203_suspect_items.md`: "N번 심문" = 심문한 라운드 수, 선택 창 회색 처리(`SuspectSelectRoundGate`), 슬롯 순서 = `/api/suspects` 순서 가정

## 12. S3 결함 수정 (2026-09-18)

- 입력: S3 보고서 `Docs/Reviews/2026-09-18_S3_InterrogationRounds.md`(origin/main `976ee5e`), 브레인 채택 결정(2026-09-18). 명세 밖 동작 둘(응답 대기 중 돌려보내기 보류, ESC = 돌려보내기 요청)은 채택되어 그대로 둔다
- 같은 브랜치 `feat/interrogation-rounds`(이전 head `b28910b`)에 이어서 커밋. 작업 보드 UNITY-221 은 IMPLEMENTED 그대로(상태 명령 실행하지 않음)
- 줄 번호는 이 커밋 기준

| 결함 | 수정 | 파일·줄 |
|---|---|---|
| **F1** 응답 없으면 갇힘 | 채팅 요청에 타임아웃 인스펙터 필드 `chatRequestTimeoutSeconds = 45`(0 이하면 없음). 타임아웃은 `ConnectionError` 라 기존 식대로 `LastRequestFailed = true` → `IsDismissBlocked` 탈출구가 열린다. 타임아웃이면 대기 말풍선을 지우고 시스템 안내 "서버 응답이 없습니다. 다시 질문하거나 돌려보낼 수 있습니다." (그 밖의 통신 실패 문구는 그대로). `Inter_Manager` 는 응답 대기 중 돌려보내기를 요청받으면 `dismissPendingOnReply` 를 세우고, 요청이 끝났을 때 통신 실패(타임아웃 포함)면 `RequestDismiss` 로 탈출구 판단을 다시 한다. 답을 받았으면 보류만 푼다(플레이어가 답을 읽고 다시 닫는다) | `ChatManager.cs:29-30`(필드), `:50-51`(문구), `:484-485`(timeout), `:522-529`(타임아웃 분기), `:550-556`(`IsTimedOut`); `Inter_Manager.cs:68-69`, `:205-215`(`ResolvePendingDismiss`), `:437`(보류 표시), `:460`(돌려보내기 시 해제) |
| **F2** 2라운드 시작 중 닫기 | 요청 중에는 쉬는 시간 화면의 닫기 버튼(`OnClickClose` 가드 + `interactable=false`)과 L 을 막는다. 내부 `Close()`(일어나기 루틴 등)는 막지 않는다. 추가로 `Inter_Manager` 가 `RoundState.OnPhaseChanged(Interrogating)` 를 구독해, 좌석 대기이고 선택 UI·쉬는 시간 화면이 모두 닫혀 있으면 선택 UI 를 연다 | `RoundBreakPanel.cs:158`, `:202`, `:288-293`, `:537`, `:543`; `Inter_Manager.cs:183-203` |
| **F3** 낡은 `LastRequestFailed` | `RoundState.ApplyChatResponse`(채팅 성공·증거 거절 둘 다 거침) 첫 줄에서 `LastRequestFailed = false` | `RoundState.cs:175-176` |
| **F4** 기록 창 위로 착석 | `Inter_Trigger` 는 `UIFocus.IsAnyOpen` 이면 E 를 무시. `EnterSeatWaiting` 은 쉬는 시간 화면이 열려 있으면 선택 UI 를 열지 않는다(닫히면 `NotifyBreakPanelClosed` 가 연다) | `Inter_Trigger.cs:67-68`; `Inter_Manager.cs:546-550` |
| **F5** ESC 가 수첩·입력창을 안 봄 | `CanDismissByInput` 이 `escapeBlockingPanels` 와 별개로 `NotebookToggle.IsOpen` 과 채팅 입력창 포커스를 직접 본다. TMP 입력창이 ESC 로 포커스를 먼저 풀 수 있어 `LateUpdate` 에 남긴 직전 프레임 포커스도 함께 본다 | `Inter_Manager.cs:173-181`, `:264-267` |
| **F6** 선택 창 열린 직후 공백 | `OnEnable` 의 `RestoreAll()`·`slotSuspectIds = null` 삭제. 열 때 이전에 받은 슬롯 순서 + `RoundState` 캐시로 먼저 적용하고, 응답이 오면 다시 적용. 데이터가 없으면 `Apply` 는 마지막 적용 값을 그대로 둔다(`RestoreAll` 제거) | `SuspectSelectRoundGate.cs:55-66`, `:120-130` |
| **F7** 공개 `EndInterrogation` 가드 | 착석 뒤 용의자가 앉아 있거나 입장·퇴장 중이면 무시하고 경고 한 줄. `StandUp` 은 가드 없는 `BeginStandUp` 을 불러 그대로 동작 | `Inter_Manager.cs:308`, `:314-331` |
| **F8** 큐 안 재검사 테스트 공백 | 경합 테스트 둘 추가. 라운드 17: 잠금 없을 때 swan·director 첫 질문 동시(generate 30ms·60ms) → 200 하나·409 `SUSPECT_LOCKED` 하나, 진 쪽 질문 8·기록 0·`sessions_used` 0, 잠금은 이긴 쪽. 라운드 18: swan 질문 1 에서 동시 둘 → 200 하나·409 `NO_QUESTIONS_LEFT` 하나, 질문 0·기록 2줄·잠금 null. 둘 다 generate 가 2회 불렸는지(= 두 요청 모두 앞 검사 통과) 먼저 확인한다 | `Server/test/rounds.test.js:418-470` |
| F9 | 범위 밖(브레인 결정). 손대지 않음 | — |

### 12-1. 검증

| 항목 | 결과 |
|---|---|
| `cd Server && npm test` | **96 / 96 통과**(94 → 96), 실패 0 |
| `node --test test/rounds.test.js` 5회 반복 | 5회 모두 18 / 18 (경합 테스트 흔들림 없음) |
| F8 변이: `index.js` chat `updateGame` 안의 `assertNotLocked(g, id, draft.suspects)` 제거(M1) | **라운드 17 만 실패** (17 통과·1 실패) |
| F8 변이: 같은 곳 `assertCanAsk(g, s)` 제거(M6) | **라운드 18 만 실패** (17 통과·1 실패) |
| 변이 뒤 원복 | `git diff -- Server/index.js` 비어 있음 확인 |
| 배치모드 컴파일 (2022.3.62f3, 워크트리) | 종료 코드 0, `error CS` **0**, `Assembly-CSharp.dll` 생성. 임포트 부산물 `.vscode/settings.json` 은 되돌림 |

### 12-2. 남은 한계 (통합·브레인 참고)

1. F6: 게임을 켠 뒤 **처음** 선택 창을 여는 순간에는 슬롯 순서(`/api/suspects`)를 아직 받지 않았으므로 응답 전 공백이 남는다(이전 값 = 아무것도 가리지 않음). 1라운드 첫 선택에는 다 쓴 용의자가 없으므로 실제로는 해가 없다. 2차 방어(질문 0 문구 → 돌려보내기)는 그대로
2. F1: 타임아웃이 난 질문을 서버가 뒤늦게 처리했을 수 있다(서버 Gemini 호출에는 타임아웃이 없다). 그 경우 서버는 그 용의자로 잠그고, 탈출구로 돌려보낸 뒤 다른 용의자를 부르면 서버가 409 `SUSPECT_LOCKED` 로 막고 안내 문구를 보여 준다. 규칙은 깨지지 않는다
3. F2: `RoundState` 가 요청 도중 꺼지면 콜백이 오지 않아 `nextRoundInFlight` 가 true 로 남고 닫기가 막힐 수 있다(요청 중 구역 전환이 있어야 하므로 가능성 낮음. S3 참고 3번과 같은 부류)
4. Play Mode 는 확인하지 않았다(워크트리에 에디터 없음). 통합 확인 항목은 S3 보고서 6장 그대로이고, 여기에 더해: 채팅 요청 중 서버를 멈추고(또는 `chatRequestTimeoutSeconds` 를 작게) 닫기를 눌러 두면 타임아웃 뒤 용의자가 돌려보내지는지
