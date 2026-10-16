# S3 검증 보고: 새 게임 시작 때 서버 상태 비우기 (UNITY-263, PR #526)

- 작성: `[S3]` 세션, 2026-10-16
- 대상: PR #526 `feat/unity-263-new-game-reset`, head **`19fd5bf8de596454df774f249d1ebeab862cfc19`** (`gh pr view 526 --json headRefOid`)
- 기준: 명세 `Docs/Specs/New_Game_Reset.md`(origin/main, UNITY-263), S2 보고 `Docs/Reviews/2026-10-16_S2_NewGameReset.md`(PR 브랜치)
- **운영 서버(15.165.65.99)에는 요청을 한 번도 보내지 않았다.** 동작 시험은 저장소 밖 스크래치 Unity 프로젝트 + `127.0.0.1:39263` 목업으로만 했다. 워크트리 `Assets/` 에 임시 파일을 두지 않았다. 코드는 고치지 않았다

## 판정: **통과**

결함 없음. 명세 2·4·5·7장을 모두 지킨다. 아래 "통합 주의" 는 결함이 아니라 통합·3층에서 알고 갈 것이다.

## 1. 컴파일

- 디스크 여유 90 GB 확인 뒤, 워크트리를 PR head 로 분리 전환(`git switch --detach 19fd5bf`, 커밋 없음)하고 `Unity.exe -batchmode -quit -nographics -projectPath <워크트리> -logFile <스크래치>` 를 `Start-Process` + `WaitForExit` 로 끝까지(첫 임포트, 종료 코드 0, `Exiting batchmode successfully now!`)
- **`error CS` 0**, `warning CS` 0, `*** Tundra build success (11.85 seconds)` — 같은 빌드에 `Csc … Assembly-CSharp.dll` 포함(로그 1135줄)
- 만들어진 `Library/ScriptAssemblies/Assembly-CSharp.dll` 에 새 멤버가 들어 있다: `ServerGameReset`·`PrepareNewGameAndLoad`·`OnResetFinished`·`OnNewGameStarted`
- 임포트가 바꾼 무관한 파일 `.vscode/settings.json`·`ProjectSettings/ShaderGraphSettings.asset` 은 `git restore`

## 2. 범위

| 확인 | 결과 | 근거 |
|---|---|---|
| 바뀐 파일 | `ServerGameReset.cs`(+`.meta`)·`LoginSceneLoader.cs`·`GuestLogin.cs`·S2 보고서 — 5개뿐 | `git diff --name-only origin/main...19fd5bf` |
| `GameRestart.cs` diff | **0 줄** (세 점·두 점 모두) | `git diff origin/main...19fd5bf -- Assets/Jeong/Scripts/GameRestart.cs \| wc -l` → 0 |
| 씬·프리팹·팀원 폴더(`AuthManager` 포함)·`Server/` | 무변경 | 위 목록 |
| 새 `.meta` guid `608c8190f17ebeb4ea33370ac2914092` | origin/main 의 `.meta` 와도, PR #517 의 새 `.meta` 3개(`GameAudio`·`Sfx`·`UiClickSound`)와도 겹치지 않음 | `git grep` 0건, #517 guid 비교 |
| 열린 PR #516(`ChatManager`·`Inter_UI`)·#517(`GameAudio` 등 13개)과 파일 겹침 | 없음 | `gh pr view 516/517 --json files` |
| `git merge-tree --write-tree` | origin/main — 검증 시작 때 `6537e1b`, 보고 직전 `f1cdf50`(#481 대기실 머지 뒤) 둘 다 — 와 `feat/unity-262-leak-cue`·`feat/unity-261-sound` 모두 충돌 없음(종료 0) | 명령 출력 |
| 분기점(`aae2abf`) 뒤 main 변경 | 문서와 #481(팀원 대기실 에셋 1,084개 — 주로 `Assets/Yeonju/`). 이 PR 의 세 파일·`GameRestart.cs`·`Login.unity`·`EditorBuildSettings`·`AuthManager` 는 없음, 새 guid 와 겹치는 것도 없음 | `git diff --name-only aae2abf origin/main`, `git grep 608c8190…` 0건 |
| 줄바꿈 | 세 파일 모두 저장소에 LF(`i/lf`) — 기존 `GameRestart.cs` 와 같음 | `git ls-files --eol` |

## 3. 요청 — `GameRestart` 와 같은가

| 항목 | `GameRestart`(main) | `ServerGameReset`(PR) | 판정 |
|---|---|---|---|
| 엔드포인트 | `/api/reset-tension`·`/api/inventory/reset` (`GameRestart.cs:26~27`) | 같음 (`ServerGameReset.cs:38~39`) | 같음 |
| 본문 | `{"suspect_id": id.Trim()}` (`:162`), 증거 `"{}"` (`:176`) | 같음 (`:138·142`, `:154`) | 같음 |
| 순서 | 용의자 5명 배열 순 → 증거 (`:148~176`) | 같음 (`:136~154`) | 같음 |
| 요청 모양 | `CreateJsonPost` — POST·`UploadHandlerRaw`·`Content-Type: application/json` (`:288~296`) | 글자 그대로 같음 (`:274~282`) | 같음 |
| 성공 판정 | `result == Success` 이고 `success == true` (`:198~201`) | 같음 (`:220~223`) | 같음 |
| 시간 제한 | 요청당 10초 (`:28·194`) | 같음 (`:42·216`) | 같음 |
| 첫 실패에서 멈춤 | 예 (`:165~170`·`:178~182`) | 예 (`:136` 루프 조건 `failure == null`, `:149`) | 같음(브레인 결정) |
| 대상 확인 | 용의자 5명·빈칸 없음 (`:110~127`) | 같음 + 서버 주소가 http(s) 절대 주소 (`:177~208`) | 더 엄격 — 요청 없이 실패로 끝내고 시작한다 |
| 기본값 | `http://15.165.65.99:3000`, `beautiful, director, reporter, screening, swan` | 같음 (`:23·26`) | 같음 (시험 `Settings_DefaultsMatchGameRestart`) |
| 서버 응답 | `reset-tension` → `{success: true, message, …}` (`Server/index.js` `createResetHandler`), `inventory/reset` → `{success: true, acquired_item_ids}` (`index.js:799`) | `SimpleResponse.success` 로 읽음 | 맞음 |

**끝난 뒤에만 씬 로드.** GUEST 는 `onFinished` 안에서만 로드한다(`GuestLogin.cs:83` → `:89~96`). 로그인은 `resetDone` 이 참이 되고 1초가 지나야 루프를 빠져 로드한다(`LoginSceneLoader.cs:147~163`). `ServerGameReset.Finish` 는 숨은 오브젝트를 지운 뒤 `onFinished` 를 부르므로(`:239~248`) 로드 시점에 `IsRunning` 은 이미 false 다. 시험에서 목업이 받은 마지막 요청 시각 + 지연 **뒤에** 로드됐다(`Guest_Success…` 마지막 요청 +190 ms 이후, `Login_SlowReset…` +390 ms 이후).

## 4. 경로

부르는 곳: `ServerGameReset.TryStart` 를 부르는 곳은 `LoginSceneLoader.cs:135`·`GuestLogin.cs:83` 둘뿐이고(`git grep "ServerGameReset\."`), 두 컴포넌트는 `Assets/Jiho/Login.unity` 에만 있다(스크립트 guid `766ccaf1…`·`6cbe460c…` 를 `*.unity`·`*.prefab` 에서 찾으면 `Login.unity` 하나). `LoginSceneLoader` 는 `AuthManager` 프리팹 인스턴스 루트(씬에서 덧붙인 컴포넌트, `m_TransformParent: 0`)에, `GuestLogin` 은 `Btn_Guest` 에 붙어 있다 — S2 판단 1 의 전제가 맞다.

| 경로 | 동작 | 근거 |
|---|---|---|
| 성공 (GUEST) | 클릭 → 잠금·게스트 표시 → 요청 6개(이름 순) → 마지막 응답 뒤 로드 1회, 숨은 오브젝트 정리 | `Guest_Success_ResetsInOrderThenLoads` |
| 성공 (로그인) | 토큰 감지 → 로그인 버튼 잠금·GUEST 잠금 → 요청 6개 → 1초 뒤 로드. 첫 1초 동안 환영 문구를 덮지 않음 | `Login_FastReset…`, `Login_SlowReset…`, **`S3_LoginNormal_NoStatusText_LoadsAboutOneSecond`** |
| 일부 실패 | 그 자리에서 멈추고(뒤 요청 없음) 경고 + 실패 안내 → 로드. 글자칸이 없으면 실패 직후 로드 | `Guest_PartialFailure…`(3번째 500 → 3개), `Guest_InventoryFailure…`, `Login_Failure…`, **`S3_GuestFailure_NoStatusText_StartsImmediately`**(2번째 500 → 2개, 실패 응답 뒤 600 ms 안에 로드) |
| 응답 해석 실패 | 200 + JSON 아님 → `ParseJson` null → 실패로 멈춤 → 로드 | `Guest_BadResponse_CountsAsFailure` |
| 시간 초과 (실패해도 시작) | 첫 요청 무응답 → 10초 뒤 실패 → 로드, 요청 1개 | `Guest_Timeout…`(10.0초), **`S3_LoginTimeout_StartsAfterTenSeconds`**(토큰 뒤 9.5~12.5초, 토큰 그대로) |
| 서버 꺼짐(연결 거부) | 시간 제한을 기다리지 않고 실패 → 로드 | **`S3_GuestServerDown_StartsQuickly`**(`127.0.0.1:1`, 약 2.1초 — 아래 통합 주의 2) |
| 연타 (GUEST) | 첫 클릭에 잠금, 잠긴 버튼 클릭·`onClick.Invoke()` 직접 호출 모두 무시 → 요청 6개·로드 1회 | `Guest_Success…` 안 |
| 연타 (로그인) | 진행 중 잠긴 버튼 클릭 + 직접 호출 5번 → `successDetected` 로 무시, **방금 받은 토큰을 지우지 않음**, 요청 6개·로드 1회 | **`S3_LoginMash_DuringReset_KeepsTokenSingleLoad`** |
| 겹침: 로그인 → GUEST | GUEST 잠김·무시, 계정 로그인 그대로, 로드 1회 | `Cross_LoginThenGuest…` |
| 겹침: 로그인 초기화가 끝나고 환영 1초를 기다리는 틈(`IsRunning` false)에 GUEST | `GuestLogin.started`(`:101~104` 에서 이미 참)로 무시 → 새 초기화 없음, 계정 그대로, 로드 1회 | **`S3_LoginWelcomeWindow_GuestIgnored`** |
| 겹침: 로그인 요청 중 GUEST | 로그인 버튼 잠금·감시 멈춤, 늦은 로그인 응답을 게스트로 되돌림, 로드 1회 | `Cross_GuestThenLogin…` |
| 겹침: GUEST 실패 안내 1.5초 동안 로그인 | 안내 동안에도 `IsRunning` true(대기를 숨은 오브젝트가 한다), 로그인 버튼 잠김·직접 호출 무시, 게스트로 시작 | **`S3_GuestFailureNotice_LoginIgnored`** |
| 겹침: 토큰이 써진 그 프레임(감지 전)에 GUEST | GUEST 가 먼저 시작 → 초기화 1번, 로그인 감시 멈춤 → 게스트로 시작(`Cross_GuestThenLogin` 과 같은 결과) | 1차 실행에서 S3 시험이 우연히 이 순서로 돌아 확인(6장) |
| 초기화 도중 패널 꺼짐 (GUEST → 회원가입) | 숨은 오브젝트가 계속 → 로드 | `Guest_PanelHiddenMidway_StillLoads` |
| 씬이 빌드 목록에 없음 | GUEST: 잠그기·게스트 표시·`TryStart` **전에** 확인(`GuestLogin.cs:67~71`) → 에러 한 줄, 버튼 그대로, PlayerPrefs 그대로, 요청 0. 로그인: `PrepareNewGameAndLoad` **전에** 확인(`LoginSceneLoader.cs:104~108`) → 지금처럼 로드 안 함·에러 한 줄, 요청 0, 토큰 그대로 | `Guest_SceneMissing_TouchesNothing`, `Login_SceneMissing_NoResetNoLoad` |
| 에디터에서 `Main_Scene` 바로 Play | 두 컴포넌트가 없고, `ServerGameReset` 의 정적 초기화(`ResetStatics`, `:60~65`)는 참조만 비운다 — 요청을 보내지 않는다 | 코드(위 "부르는 곳") |
| 로그인 실패 (토큰 안 생김) | 감시 시간이 지나 멈출 뿐 요청 0, 로그인 버튼 다시 누를 수 있음, **GUEST 도 그대로 동작**(그 뒤 GUEST → 요청 6개·로드) | **`S3_LoginFailed_NoReset_GuestStillWorks`**(감시 시간 1초로 줄여서) |
| 잘못된 설정 | 용의자 4명 → 에러 한 줄, 요청 0, 그래도 시작 | `Guest_InvalidSettings…` |
| Play 를 도중에 멈춤 (도메인 리로드 끔) | 이 프로젝트는 `m_EnterPlayModeOptions: 3`(도메인·씬 리로드 끔). `instance`·`Started` 를 `SubsystemRegistration` 에서 비우고(`ScreenFader`·`RoundState` 등과 같은 관례), `IsRunning` 은 Unity null 비교라 오브젝트가 사라지면 false, 두 컴포넌트는 `OnDestroy` 에서 구독을 푼다 | 코드 (시험 못 함 — S2 와 같음) |

S3 가 덧붙인 시험은 **굵게** 적었다. 그중 4개(`S3_LoginFailed…`·`S3_LoginMash…`·`S3_LoginWelcomeWindow…`·`S3_LoginNormal…`)는 처리되지 않은 예외·에러 로그가 하나도 없는지도 본다(`Application.logMessageReceived` 로 모아 `Exception`·`Error`·`Assert` 0건 확인 — S2 시험 틀은 `LogAssert.ignoreFailingMessages = true` 라 이것을 보지 않는다).

## 5. 기존 동작

- **로그인 성공 → 환영 문구 1초 뒤 로드**: 정상 서버(목업 지연 20 ms)·글자칸 없음(지금 `Login.unity`)에서 토큰 → 로드 **1.0~1.3초**(`S3_LoginNormal…`). main 은 `WaitForSecondsRealtime(1)` 뒤 로드였다 — 체감 같음. 다른 점은 씬이 빌드 목록에 없을 때 에러가 1초 기다리지 않고 바로 나는 것뿐(S2 판단 6, 로드하지 않는 결과는 같다)
- **GUEST 의 PlayerPrefs**: 누를 때 `AuthToken` 지움·`UserNickname = guestNickname`·`Save` — main 의 세 줄(`GuestLogin.cs:67~69`)과 같은 내용이 `MarkGuest`(`:107~112`)로 옮겨져 누를 때(`:78`) 그대로 불린다. 로드 직전에 한 번 더(`:92`, 브레인 결정). 씬이 없으면 건드리지 않음도 그대로
- **GUEST 체감**: 지금은 즉시 → 요청 6개를 기다린 뒤(정상 서버 수십~수백 ms). 명세 2장 "끝난 뒤 씬을 부른다" 대로
- **회원가입·계정 찾기**: `AuthManager.cs` 무변경. `AuthManager` 는 버튼 `interactable` 을 만지지 않고 씬도 부르지 않는다(`grep interactable|LoadScene` 0건). 이 PR 이 잠그는 것은 로그인 버튼(`LoginSceneLoader` 가 초기화 중에만)과 GUEST 버튼뿐이고 회원가입·계정 찾기 버튼과 패널 전환 경로는 손대지 않는다. 초기화 도중 패널을 바꿔도 멈추지 않는다(`Guest_PanelHiddenMidway…`)
- **로그인 실패 경로**: 바뀌지 않았다 — 감시 15초, 초기화 없음(`S3_LoginFailed…`)

## 6. 목업 PlayMode 재현

S2 의 스크래치 프로젝트(Unity 2022.3.62f3, TMP 3.0.7·test-framework 1.1.33)와 목업(`mock.js`)을 **이 세션의 스크래치로 복사**해 돌렸다. 세 스크립트는 PR head `19fd5bf` 의 blob 을 `git show` 로 그대로 덮어썼다(SHA-1 일치 확인 — S2 사본 중 `ServerGameReset.cs` 는 내용이 같고 줄바꿈만 달랐다). 목업은 `127.0.0.1` 에만 묶인다. 실행: `Unity.exe -batchmode -projectPath <스크래치> -runTests -testPlatform PlayMode`(-nographics 없이).

| 실행 | 결과 |
|---|---|
| 1차 — S2 시험 16 + S3 시험 8 | **23/24**. S2 시험 16개 전부 통과. 실패 1개는 S3 시험 설계 문제: `S3_LoginWelcomeWindow_GuestIgnored` 가 토큰을 쓴 바로 그 프레임(로그인 쪽 감지 전)에 GUEST 를 눌러 "GUEST 가 먼저 시작" 경로가 됐다 — 로그에 초기화 시작이 한 번뿐이고 제품 동작은 맞다(4장 해당 행) |
| 2차 — 그 시험이 로그인 쪽 시작(`IsRunning` true)을 먼저 기다리게 고쳐 S3 시험 8개만 | **8/8 통과** |

S3 가 덧붙인 시험 파일은 저장소 밖(`scratchpad/scratch_reset/Assets/Tests/S3ExtraTests.cs`)에만 있다. 제품 코드는 바꾸지 않았다.

시험이 보지 못한 것(통합 2층 몫): 실제 `Login.unity`·`AuthManager` 와 함께 돈 모습, 운영 서버 응답, 도메인 리로드를 끈 에디터에서 Play 를 초기화 도중 멈췄다 다시 켜기.

## 결함

없음.

## 통합 주의

1. **`Login.unity` 를 열고 저장하면 새 필드(`serverReset`·`statusText`)가 씬에 써진다.** `statusText` 를 잇지 않기로 하면 씬을 저장하지 않는다. 이으면 `Login.unity`(한지호 폴더) 변경이라 사용자 머지(S2 6장과 같음). 잇지 않아도 기본값으로 초기화는 돈다(`MissingSerializedField_KeepsDefaults`)
2. **실패 경로를 `http://127.0.0.1:1` 로 볼 때 "바로" 가 아니라 약 2초 뒤 시작한다.** Windows 는 닫힌 로컬 포트 연결 거부까지 재시도로 약 2초가 걸린다(`S3_GuestServerDown…` 2.1초). 결함 아님
3. **글자칸이 없으면(지금) 서버가 느릴 때 화면 변화가 없다.** GUEST 는 버튼만 잠기고, 로그인은 환영 문구 뒤 그대로다 — 서버가 응답하지 않으면 최대 10초(+로그인 1초) 멈춘 것처럼 보인다. `statusText` 연결 여부를 3층에서 정할 때의 근거. 이으면 실패 안내도 AuthManager 의 초록색을 물려받는다(S2 6장)
4. **2층 실서버 초기화는 전역이다** — 같은 서버에서 하던 다른 사람 게임도 비워진다. 사용자 확인 아래에서(명세 6장)
5. 참고(이 PR 범위 밖): `LoginSceneLoader.cs:8` 의 요약 주석 "이 프로젝트의 유일한 씬 로드다" 는 이 PR 전부터 낡은 문장이다(`GuestLogin` 도 로드한다 — `202_interrogation.md` 34줄은 이미 고쳐져 있다). 동작과 무관하다

## 문서 영향

S2 보고서 7장에 동의하고 하나를 더한다.

- `202_interrogation.md` — `LoginSceneLoader` 행(34줄: "`delayAfterSuccess`(1초) 뒤 로드" → 초기화와 1초가 둘 다 끝나면 로드, 실패해도 로드, 진행 중 `loginButton` 잠금, 씬이 없으면 초기화도 안 함, 인스펙터 `serverReset`·`statusText`), `GuestLogin` 행(35줄: "계정 없이 **바로**" → 게스트 표시 → 초기화 → 로드, 인스펙터 두 필드), 새 행 `ServerGameReset`
- `206_server.md` — 123·130줄 "호출처"에 `ServerGameReset`(새 게임 시작)과 빠져 있던 `GameRestart` 추가, 180줄 "게스트 시작은 서버를 부르지 않으므로" → 로그인 API 는 안 부르고 초기화 두 API 만 부른다, 전역 상태 주의 한 줄. **S3 추가**: 117줄 "두 번째 플레이를 하려면 초기화가 필요하다" → 로그인·GUEST 로 새 게임을 시작하면 자동으로 비워진다
- `Planning/남은작업_2026-10-27.md` — 69줄 UNITY-263·116줄 F2 를 통합 뒤 해소로
