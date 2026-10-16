# S2 구현 보고: 새 게임 시작 때 서버 상태 비우기 (UNITY-263)

- 작성: `[S2]` 세션, 2026-10-16
- 입력: `Docs/Specs/New_Game_Reset.md` — origin/main `aae2abf`(PR #522, 이 브랜치의 분기점)
- 브랜치: `feat/unity-263-new-game-reset`
- 바꾼 파일
  - `Assets/Jeong/Scripts/ServerGameReset.cs` (신규) + Unity 가 만든 `ServerGameReset.cs.meta`
  - `Assets/Jeong/Scripts/LoginSceneLoader.cs` (수정)
  - `Assets/Jeong/Scripts/GuestLogin.cs` (수정)
  - 이 보고서
- **`GameRestart.cs` diff 0**(`git diff origin/main -- Assets/Jeong/Scripts/GameRestart.cs` 빈 출력). 씬(`Login.unity`)·프리팹·`.meta` 텍스트·팀원 폴더(`AuthManager` 포함)·`Server/`: 바꾸지 않음. 열린 PR #516(`ChatManager`·`Inter_UI`)·#517(`GameAudio` 등)의 파일: 바꾸지 않음
- ⚠ 값·문구는 명세 제안값 그대로(⚠1~⚠3). 명세에 없던 실패 안내 문구·시간은 S2 제안값으로 ⚠ 를 붙였다(3장 판단 5)

## 1. 바꾼 것

### 1-1. `ServerGameReset.cs` (신규, 명세 4장)

- **작은 컴포넌트 + 정적 입구.** 씬에 붙이지 않는다(`[AddComponentMenu("")]`). `TryStart` 가 숨은 오브젝트 `[ServerGameReset]` 를 만들어 그 위에서 코루틴 하나를 돌리고, 끝나면 지운다(이유는 3장 판단 1)
- `Settings`(직렬화 클래스): `serverBaseUrl = "http://15.165.65.99:3000"`, `suspectIds = { beautiful, director, reporter, screening, swan }` — `GameRestart` 와 같은 기본값. 부르는 두 컴포넌트가 인스펙터에 하나씩 둔다
- 공개: `TryStart(settings, onStatus, onFinished, failureNoticeSeconds)` → 이미 진행 중이면 `false`. `IsRunning`(숨은 오브젝트가 살아 있는 동안 true), `event Started`(시작 순간 — 다른 쪽 버튼이 이걸 듣고 잠근다), 상수 `PreparingMessage`·`FailedNotice`·`FailedNoticeSeconds`
- 절차: 용의자 5명 `POST /api/reset-tension` `{"suspect_id": …}` → `POST /api/inventory/reset` `{}`. 요청 모양(`CreateJsonPost`·`Content-Type: application/json`·`success` 판정·4xx 본문 로그)은 `GameRestart` 를 그대로 옮겼다. 요청당 10초(⚠3). **첫 실패에서 멈춘다**(`GameRestart` 와 같다, 판단 3)
- 시작 전 확인: 서버 주소가 http(s) 절대 주소, 용의자 5명이 비지 않음(`GameRestart` 의 부분 초기화 방지 기준) — 아니면 요청 없이 실패로 끝낸다(→ 그래도 시작)
- 진행 안내(`onStatus`): `새 사건을 준비하는 중…`(⚠2) → `새 사건을 준비하는 중… (용의자 초기화 3/5)` → `… (증거 목록 비우는 중)`. 실패면 경고 로그 + `서버 초기화에 실패해 그대로 시작합니다`(⚠) 를 보이고 `failureNoticeSeconds` 기다린 뒤 `onFinished(false)`. 성공이면 바로 `onFinished(true)`
- 도메인 리로드를 끈 설정(`EnterPlayModeOptions: 3`)이므로 정적 참조·이벤트를 `SubsystemRegistration` 에서 비운다(`ScreenFader`·`UIFocus` 와 같은 관례). `IsRunning` 은 숨은 오브젝트의 Unity null 비교라 Play 를 멈춰 오브젝트가 사라지면 저절로 false 다

### 1-2. `LoginSceneLoader.cs` (명세 2·4장)

- 새 필드: `serverReset`(`ServerGameReset.Settings`, 기본값 위와 같음), 선택 `statusText`(`TMP_Text`, 비면 로그만)
- 토큰을 알아채면 → 씬이 빌드 목록에 있는지 먼저 본다(없으면 지금처럼 에러 한 줄·로드 안 함·**서버도 비우지 않음**) → `loginButton` 잠금 → 초기화 시작 → **환영 문구를 읽을 시간(`delayAfterSuccess` 1초)과 초기화가 둘 다 끝나면** 로드. 1초 안에 끝나면 지금과 똑같이 1초 뒤 로드된다
- 글자칸은 1초가 지난 뒤에만 쓴다(같은 글자칸이 AuthManager 의 환영 문구 칸이어도 덮지 않게). 실패면 1초 뒤 실패 안내를 1.5초 보이고 로드(글자칸이 없으면 기다리지 않음)
- GUEST 쪽이 시작하면(`Started`) 로그인 버튼을 잠그고 토큰 감시를 멈춘다. 클릭도 `IsRunning` 이면 무시

### 1-3. `GuestLogin.cs` (명세 2·4장)

- 새 필드: `serverReset`, 선택 `statusText`
- 클릭 → (씬 확인 — 없으면 지금처럼 PlayerPrefs·서버 모두 그대로) → 잠금·게스트 표시(지금 그대로) → **초기화** → 끝나면(실패해도) 게스트 표시를 한 번 더 쓰고 씬 로드(판단 4)
- 기다리기는 숨은 오브젝트가 한다 — `Btn_Guest` 는 `Login Panel` 아래라 회원가입·계정 찾기로 패널이 꺼져도 멈추지 않게(판단 1). 실패 안내는 글자칸이 있을 때만 1.5초
- 로그인 쪽이 시작하면(`Started`) GUEST 버튼을 잠근다. 클릭도 `IsRunning` 이면 무시

## 2. 명세 → 코드 위치

| 명세 | 코드 |
|---|---|
| 2장 언제 — 로그인 성공(토큰 감지) 뒤 | `LoginSceneLoader.cs:98~111`(감지) → `:124` `PrepareNewGameAndLoad` |
| 2장 언제 — GUEST 버튼 뒤 | `GuestLogin.cs:62~87` `OnGuestClicked` |
| 2장 무엇 — 같은 두 API·같은 순서 | `ServerGameReset.cs:124~158` `ResetRoutine`(용의자 루프 `:136`, 증거 `:154`) |
| 2장·4장 요청 모양 — `CreateJsonPost`·`success` 판정 | `ServerGameReset.cs:210~235` `PostRoutine`, `:274` `CreateJsonPost` |
| 2장 기다리기 — 끝난 뒤 씬 로드 | 로그인 `LoginSceneLoader.cs:147~163`, GUEST `GuestLogin.cs:83`(`onFinished`) → `:89~96` `OnResetFinished` |
| 2장 실패하면 그래도 시작(⚠1) — 경고 로그 + 안내 | `ServerGameReset.cs:163~170`, 로그인 `LoginSceneLoader.cs:157~161`, GUEST `GuestLogin.cs:82` |
| 2장 진행 중 버튼 잠금 | 로그인 `LoginSceneLoader.cs:128`, GUEST `GuestLogin.cs:75`. 다른 쪽 잠금 `LoginSceneLoader.cs:167~178`·`GuestLogin.cs:99~105`, 클릭 무시 `LoginSceneLoader.cs:75`·`GuestLogin.cs:64` |
| 2장 안내 문구 `새 사건을 준비하는 중…`(⚠2) | `ServerGameReset.cs:30` |
| 2장 하지 않는 때 — 에디터에서 `Main_Scene` 바로 Play | 부르는 곳이 `Login.unity` 의 두 컴포넌트뿐(`grep -rn "ServerGameReset\." Assets` → 두 파일만) |
| 2장 서버 주소·용의자 id 인스펙터 | `ServerGameReset.cs:20~27` `Settings`, 필드 `LoginSceneLoader.cs:36`·`GuestLogin.cs:34` |
| 4장 요청당 10초(⚠3) | `ServerGameReset.cs:42` |
| 4장 진행 콜백·끝 콜백 | `TryStart` `ServerGameReset.cs:104` 의 `onStatus`·`onFinished` |
| 4장 선택 `statusText` | `LoginSceneLoader.cs:39`, `GuestLogin.cs:37` |
| 4장 새 필드가 빈 `Login.unity` 에서도 기본값으로 돈다 | 필드 초기화 식(`new ServerGameReset.Settings()`) — 직렬화 데이터에 키가 없으면 그대로 남는다(5장 시험 `MissingSerializedField_KeepsDefaults`) |
| 7장 씬이 빌드 목록에 없을 때 지금 동작 유지 | 로그인 `LoginSceneLoader.cs:104~108`, GUEST `GuestLogin.cs:67~71` |

## 3. 판단한 것

1. **도우미를 "숨은 오브젝트에서 도는 작은 컴포넌트"로 했다.** 씬을 읽어 보니 `GuestLogin` 은 `Canvas/Login Panel/LoginCard/Btn_Guest` 에 있고, `AuthManager` 는 회원가입·계정 찾기로 갈 때 `loginPanel`(= `Canvas/Login Panel`, 씬의 프리팹 덮어쓰기 값) 을 끈다. GUEST 를 누른 뒤 초기화 도중(서버가 느리면 몇 초) 그 버튼을 누르면 `GuestLogin` 의 코루틴이 멈춰 **씬이 영영 안 불리고 진행 표시도 남아 로그인까지 막힌다.** 그래서 기다리기·실패 안내 대기·끝 알림을 `[ServerGameReset]` 오브젝트가 맡는다(시험 `Guest_PanelHiddenMidway_StillLoads`). `LoginSceneLoader` 는 꺼지지 않는 `AuthManager` 루트 오브젝트(프리팹 인스턴스)에 있어 환영 문구 대기는 자기 코루틴에서 한다. 숨은 오브젝트는 `DontDestroyOnLoad` 하지 않는다 — 로그인 씬과 함께 사라져 다른 씬에 남지 않게
2. **로그인 경로는 환영 문구 1초와 초기화를 함께 돌린다**(명세 3장 "S2 판단"). 로드 시점 = max(1초, 초기화). 정상 서버(요청 6개, 각 수십 ms)면 지금과 똑같이 1초 뒤 로드된다. 글자칸은 1초가 지난 뒤에만 써서 AuthManager 환영 문구를 덮지 않는다
3. **첫 실패에서 멈춘다**(`GameRestart` 와 같은 동작). 서버가 응답하지 않으면 시간 초과 한 번(10초)만 기다리고 시작한다 — 남은 요청을 다 보내면 최악 60초를 기다린다. 일부만 비워진 상태는 게임 안 [처음부터 다시]로 다시 비운다(명세 2장)
4. **GUEST 는 게스트 표시를 로드 직전에 한 번 더 쓴다.** 초기화를 기다리게 되면서 생긴 틈 — 계정 로그인을 누르고 응답이 오기 전에 GUEST 를 누르면, 늦게 온 로그인 응답(AuthManager)이 `AuthToken`·`UserNickname` 을 다시 쓴다. 로그인 쪽 감시는 `Started` 로 멈추지만 AuthManager 의 쓰기는 막을 수 없어서(팀원 파일) 로드 직전에 게스트로 되돌린다(시험 `Cross_GuestThenLogin_LoginLockedGuestWins`). 누를 때의 게스트 표시(지금 그대로)는 그대로 둔다
5. **실패 안내 문구·시간은 S2 제안값 ⚠**: `서버 초기화에 실패해 그대로 시작합니다`, 1.5초. 글자칸이 없으면 기다리지 않는다(안 보이는 안내를 기다릴 이유가 없다)
6. **로그인 쪽에서 씬이 빌드 목록에 없으면 서버도 비우지 않는다.** 지금처럼 로드하지 않고 에러 한 줄 — 시작하지 못할 게임 때문에 전역 서버 상태를 지우지 않게. 원래 있던 1초 대기 뒤 에러가 바로 에러로 바뀐 것 말고는 같다(PlayerPrefs 는 원래도 AuthManager 가 쓴 그대로)
7. **두 버튼이 겹칠 때**: 먼저 시작한 쪽이 `Started` 를 알리고, 다른 쪽은 버튼을 잠근다(로그인 쪽은 토큰 감시도 멈춘다). 로그인 버튼을 잠그면 같은 버튼에 붙은 AuthManager 의 클릭도 막힌다(비활성 `Button` 은 `onClick` 을 부르지 않는다). 그래서 요청은 한 번(6개), 로드도 한 번이다
8. **안내 줄에 진행 단계를 붙였다** — `새 사건을 준비하는 중… (용의자 초기화 3/5)`. 서버가 느릴 때 멈춘 것처럼 보이지 않게. 단계 없이 문구만 원하면 `ServerGameReset.Report` 를 부르는 세 줄만 고치면 된다
9. **`GameRestart` 와 겹치는 코드**(DTO·`CreateJsonPost`·`ParseJson`·`DescribeError`)는 명세대로 복사했다. 나중에 `GameRestart` 를 이 도우미로 옮기는 정리는 범위 밖(명세 1·5장 — 리팩터링 금지)

## 4. 경로 (코드로 따라간 것 + 5장 시험)

| 경로 | 동작 | 시험 |
|---|---|---|
| 성공 (GUEST) | 클릭 → 잠금·게스트 표시 → 요청 6개(용의자 5명 이름 순 → 증거) → 마지막 응답 뒤 로드 1회 | `Guest_Success_ResetsInOrderThenLoads` |
| 성공 (로그인, 빠름) | 토큰 감지 → 잠금 → 요청 6개 → 1초 뒤 로드. 글자칸은 환영 문구 그대로 | `Login_FastReset_KeepsWelcomeThenLoads` |
| 성공 (로그인, 느림) | 1초 뒤부터 진행 안내 → 초기화가 끝나면 로드 | `Login_SlowReset_ShowsProgressAfterDelayAndWaits` |
| 일부 실패 (용의자 3번째 500) | 3번째에서 멈춤(증거 요청 없음) → 경고 + 실패 안내 1.5초 → 로드 | `Guest_PartialFailure_StopsAndStillLoadsAfterNotice` |
| 일부 실패 (증거 500) | 요청 6개 → 실패 안내 → 로드 | `Guest_InventoryFailure_StillLoads` |
| 응답 해석 실패 (200 + JSON 아님) | 실패로 보고 멈춤 → 로드 | `Guest_BadResponse_CountsAsFailure` |
| 실패 (로그인) | 첫 요청 500 → 1초 + 실패 안내 1.5초 뒤 로드 | `Login_Failure_ShowsNoticeThenLoads` |
| 시간 초과 (첫 요청 무응답) | 10초 뒤 실패 → (글자칸 없음: 대기 없이) 로드 | `Guest_Timeout_StartsAfterTenSeconds` |
| 서버 주소 없음·끊김 | 연결 실패는 바로 오류 → 실패 경로와 같다. 주소가 http(s) 가 아니거나 용의자가 5명이 아니면 요청 없이 실패 → 로드 | `Guest_InvalidSettings_SkipsRequestsButStarts` |
| 연타 (같은 버튼) | 첫 클릭에 잠금. 잠긴 버튼 클릭·`onClick.Invoke()` 직접 호출 모두 무시 → 요청 6개·로드 1회 | `Guest_Success…` 안 |
| 연타 (두 버튼 — 로그인 뒤 GUEST) | GUEST 잠김·무시 → 계정 로그인 그대로, 로드 1회 | `Cross_LoginThenGuest_GuestLockedSingleLoad` |
| 연타 (두 버튼 — 로그인 요청 중 GUEST) | 로그인 버튼 잠김·감시 멈춤, 늦은 로그인 응답을 게스트로 되돌림, 로드 1회 | `Cross_GuestThenLogin_LoginLockedGuestWins` |
| 초기화 도중 패널 꺼짐 (GUEST → 회원가입) | 숨은 오브젝트가 계속 → 로드 | `Guest_PanelHiddenMidway_StillLoads` |
| 씬이 빌드 목록에 없음 (GUEST) | 지금처럼: 에러 한 줄, 잠그지 않음, PlayerPrefs 그대로, **요청 0** | `Guest_SceneMissing_TouchesNothing` |
| 씬이 빌드 목록에 없음 (로그인) | 지금처럼 로드 안 함·에러 한 줄, **요청 0**, PlayerPrefs(새 토큰) 그대로 | `Login_SceneMissing_NoResetNoLoad` |
| 에디터에서 `Main_Scene` 바로 Play | 두 컴포넌트가 없으니 아무것도 안 부른다 — 지금처럼 비우지 않음 | 코드(`ServerGameReset.TryStart` 를 부르는 곳은 두 파일뿐) |
| Play 를 도중에 멈춤 (도메인 리로드 끔) | 숨은 오브젝트가 사라져 `IsRunning` false, 다음 Play 에서 `SubsystemRegistration` 이 정적 값을 비움 | 코드 |

## 5. 검증

### 5-1. 배치모드 컴파일 (워크트리)

- 디스크 여유 99 GB 확인 뒤 `Unity.exe -batchmode -quit -nographics -projectPath <워크트리> -logFile <스크래치>` 를 `Start-Process` + `Wait-Process` 로 끝까지(종료 코드 0)
- **`error CS` 0**, `*** Tundra build success`, 세 파일의 `warning CS` 0
- 임포트가 바꾼 무관한 파일 `.vscode/settings.json`·`ProjectSettings/ShaderGraphSettings.asset` 은 `git restore`

### 5-2. 스크래치 PlayMode 시험 (로컬 목업)

**운영 서버(15.165.65.99)에는 요청을 한 번도 보내지 않았다.** 이 저장소 밖 스크래치 Unity 프로젝트(2022.3.62f3, TMP 3.0.7·ugui·test-framework 1.1.33)에 **세 스크립트를 그대로 복사**하고, `127.0.0.1:39263` 의 Node 목업(`reset-tension`·`inventory/reset` 만 흉내, 지연·N번째 실패·N번째 무응답·N번째 JSON 아님을 바꿔 가며)에 `serverBaseUrl` 을 돌려 붙였다. 클릭은 `ExecuteEvents.pointerClickHandler`(실제 `Button.Press` 경로 — 잠긴 버튼은 무시된다), AuthManager 는 `PlayerPrefs` `AuthToken` 쓰기 + 같은 글자칸에 환영 문구로 흉내 냈다. 빈 `Main_Scene` 을 빌드 목록에 넣고 `sceneLoaded` 로 로드 횟수·시각을 쟀고, 목업이 받은 요청 시각과 비교해 "마지막 응답 뒤 로드"를 확인했다. PlayerPrefs 는 스크래치의 회사·제품 이름으로 분리했다

**결과 16/16 통과**(`-runTests -testPlatform PlayMode`, 종료 코드 0, 시험 시작 직전 세 사본이 워크트리 파일과 해시가 같은 것을 확인). 첫 실행은 13/16 이었고, 실패 3개는 모두 시험 쪽 문제였다 — 씬 없음·잘못된 설정 경로가 **일부러 남기는** `Debug.LogError` 를 시험 틀이 "처리되지 않은 에러"로 잡았다. 그 셋에 `LogAssert.Expect`(그 에러 문구가 실제로 나오는지까지 확인)를 넣고 다시 돌렸다. 제품 코드는 바꾸지 않았다

| 시험 | 확인한 것 | 시간 |
|---|---|---|
| `Settings_DefaultsMatchGameRestart` | 기본 주소·용의자 5명이 `GameRestart` 와 같다 | 0초 |
| `MissingSerializedField_KeepsDefaults` | 직렬화 데이터에 `serverReset`·`statusText` 키가 없을 때(지금 `Login.unity`) 기본값이 남는다(`JsonUtility.FromJsonOverwrite` 로 흉내) | 0초 |
| `Guest_Success_ResetsInOrderThenLoads` | 요청 6개 모양·순서·`Content-Type`, 마지막 응답 **뒤** 로드(목업 시각과 비교), 로드 1회, 연타 무시(잠긴 버튼 클릭 + `onClick.Invoke()`), 숨은 오브젝트 정리, 게스트 표시, 진행 안내 `(용의자 초기화 3/5)`·`(증거 목록 비우는 중)` | 1.8초 |
| `Guest_PartialFailure_StopsAndStillLoadsAfterNotice` | 3번째 500 → 요청 3개에서 멈춤, 실패 안내, 실패 응답 1.4초+ 뒤 로드 | 1.7초 |
| `Guest_InventoryFailure_StillLoads` | 증거 500 → 요청 6개, 실패 안내, 로드 | 1.7초 |
| `Guest_BadResponse_CountsAsFailure` | 200 + JSON 아님 → 실패로 멈춤, 로드 | 0.04초 |
| `Guest_Timeout_StartsAfterTenSeconds` | 첫 요청 무응답 → 9.5~12.5초 사이에 로드, 요청 1개 | 10.0초 |
| `Guest_SceneMissing_TouchesNothing` | 에러 한 줄, 잠그지 않음, PlayerPrefs 그대로, 요청 0, 로드 0 | 1.0초 |
| `Guest_PanelHiddenMidway_StillLoads` | 초기화 도중 부모 패널을 끄면 → 그래도 요청 6개·로드 | 1.3초 |
| `Guest_InvalidSettings_SkipsRequestsButStarts` | 용의자 4명 → 에러 한 줄, 요청 0, 로드 | 0.03초 |
| `Login_FastReset_KeepsWelcomeThenLoads` | 토큰 감지 → 시작·버튼 잠금, 환영 문구를 한 번도 덮지 않음, 토큰 0.98초+ 뒤 로드, 요청 6개 | 1.2초 |
| `Login_SlowReset_ShowsProgressAfterDelayAndWaits` | 요청당 0.4초: 0.9초까지 환영 문구 그대로 → 그 뒤 진행 안내 → 마지막 응답 뒤 로드 | 2.7초 |
| `Login_Failure_ShowsNoticeThenLoads` | 첫 요청 500 → 실패 안내, 토큰 2.45초+(1초 + 안내 1.5초) 뒤 로드 | 2.7초 |
| `Login_SceneMissing_NoResetNoLoad` | 에러 한 줄, 요청 0, 로드 0, 새 토큰 그대로 | 2.2초 |
| `Cross_LoginThenGuest_GuestLockedSingleLoad` | 로그인 쪽 시작 → GUEST 잠김, GUEST 클릭·직접 호출 무시, 요청 6개, 로드 1회, 계정 토큰 그대로 | 3.6초 |
| `Cross_GuestThenLogin_LoginLockedGuestWins` | GUEST 쪽 시작 → 로그인 버튼 잠김, 늦은 로그인 응답(토큰·닉네임)을 게스트로 되돌림, 요청 6개, 로드 1회 | 3.5초 |

- 시험이 보지 못한 것: 실제 `Login.unity`·`AuthManager` 와 함께 돈 모습(통합 2층), 도메인 리로드를 끈 에디터에서 Play 를 도중에 멈췄다 다시 켤 때(코드로만 — `SubsystemRegistration`), 운영 서버 응답(모양은 `Server/index.js` 의 두 핸들러 `{success: true, …}` 를 읽어 목업에 맞췄다)

## 6. 통합 메모

- **코드 머지만으로 돈다.** 새 필드는 지금 `Login.unity` 에 없어도 기본값(운영 서버·용의자 5명)으로 동작한다 — 안내 글자만 안 보인다
- **`statusText` 연결(선택, 3층)**: 잇는다면 로그인·GUEST 두 컴포넌트에 같은 글자칸 하나. 후보는 AuthManager 의 `statusText` 가 가리키는 `Canvas/Status_Text`(패널 밖이라 회원가입 화면으로 가도 꺼지지 않는다) — 이 경우
  - 로그인 경로는 1초(환영 문구) 뒤에만 쓰므로 환영 문구는 그대로 보인다
  - AuthManager 는 환영 문구 4초 뒤 글자칸을 비우지만, 초기화 중이면 다음 프레임에 다시 쓴다(값이 다를 때만 쓰는 방식)
  - 글자 색은 건드리지 않는다 — 환영 문구의 초록색이 남는다(실패 안내도 초록). 색을 바꾸려면 별도 결정
  - 이으면 `Login.unity`(한지호 폴더) 가 바뀌므로 사용자 머지. 잇지 않으면 **`Login.unity` 를 저장하지 않는다**(열고 저장만 해도 새 필드가 씬에 써질 수 있다)
- **2층 확인법** — 실서버 초기화는 전역이라 **사용자 확인 아래**에서(명세 6장). 순서: ① 에디터 `Main_Scene` 을 Play 해 증거 하나를 줍고 질문 하나 → Play 멈춤 ② `Login` 씬 Play → **GUEST** → Console 에 `[ServerGameReset] 새 사건을 준비하는 중… (용의자 초기화 1/5)` … `새 게임 서버 초기화 완료` → `[GuestLogin] 게스트로 'Main_Scene' 씬을 로드합니다.` 순서 ③ `Main_Scene` 에서 `[EvidenceState]` 획득 0개, `GET /api/round` 1라운드 처음 ④ 버튼 연타해도 위 로그가 한 번만 ⑤ 계정 로그인 경로는 사용자 계정이 필요 — 사용자에게 부탁(비밀번호를 넣지 않는다). 끝나면 서버를 처음 상태로(지금 경로가 이미 비운 상태다)
- 실패 경로를 실서버로 보지 않으려면 인스펙터 `serverReset.serverBaseUrl` 을 잠깐 `http://127.0.0.1:1` 로 바꿔 Play(연결 실패 → 경고 + 바로 시작) — 씬은 저장하지 않는다
- 정상 서버에서 로그인 경로 체감은 그대로(1초). GUEST 경로는 지금 즉시 → 요청 6개만큼(수십~수백 ms) 늦어진다

## 7. 문서 영향

- `202_interrogation.md`
  - `LoginSceneLoader` 행: "`delayAfterSuccess`(1초) 뒤 로드" → "토큰 감지 뒤 서버 초기화(`ServerGameReset`)를 시작하고, 1초와 초기화가 둘 다 끝나면 로드. 실패해도 로드. 진행 중 `loginButton` 잠금. 씬이 빌드 목록에 없으면 초기화도 안 함". 인스펙터에 `serverReset`·`statusText`(선택)
  - `GuestLogin` 행: "계정 없이 **바로** 로드" → "게스트 표시 → 서버 초기화 → 로드(실패해도). 기다리기는 숨은 오브젝트가 하므로 패널이 꺼져도 멈추지 않는다". 인스펙터에 `serverReset`·`statusText`(선택)
  - 새 행 `ServerGameReset`: 씬에 붙이지 않는 도우미, `TryStart`·`IsRunning`·`Started`, `GameRestart` 와 같은 두 API·순서, 첫 실패에서 멈춤, 요청당 10초
- `206_server.md`
  - 2-4 엔드포인트 표: `POST /api/reset-tension`·`POST /api/inventory/reset` 의 "호출처"에 `ServerGameReset`(새 게임 시작 — 로그인·GUEST) 추가(지금 `ChatManager.ResetTension`(디버그)·`EvidenceState.ResetAll` 만 적혀 있다 — `GameRestart` 도 빠져 있다)
  - 180줄 "게스트 시작(`GuestLogin`)은 서버를 부르지 않으므로 무관하다" → "게스트 시작은 로그인 API 를 부르지 않으므로 무관하다(초기화 두 API 만 부른다)"
  - 전역 상태 주의 한 줄: 로그인·GUEST 로 새 게임을 시작할 때마다 서버 게임 상태 전체가 비워진다 — 같은 서버에서 동시에 하던 다른 사람의 게임도 지워진다
- `Planning/남은작업_2026-10-27.md`: 69줄 UNITY-263 항목·116줄 F2 "볼 것" — 통합 뒤 해소로
