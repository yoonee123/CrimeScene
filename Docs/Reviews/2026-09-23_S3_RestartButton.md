# S3 검증 보고: 처음부터 다시 하기 버튼 (UNITY-223)

- 작성: `[S3] PR #249 처음부터 다시 하기 버튼 검증` 세션, 2026-09-23
- 대상: PR #249 `feat/restart-button`, head `bb7bd6a`
- 입력: 명세 `Docs/Specs/Game_Restart_Button.md`(origin/main `5d43221`), S2 보고 `Docs/Reviews/2026-09-23_S2_RestartButton.md`
- 방법: 배치모드 컴파일 + 코드 대조(에디터·서버 호출은 이 세션 범위 밖 — 통합이 Play 로 본다)

## 판정: **통과**

명세 3·4·5·7장 요구가 모두 코드에 있고 컴파일이 깨끗하다. 결함은 **경미 3건·정보 2건**이며 어느 것도 시연 경로를 막지 않는다. 고칠지 통합 확인 항목으로 넘길지는 브레인이 정한다. 채택을 권고한다.

---

## 1. 변경 범위

```
Assets/Jeong/Scripts/GameRestart.cs         | 287 ++ (신규)
Assets/Jeong/Scripts/GameRestart.cs.meta    |  11 ++ (신규)
Assets/Jeong/Scripts/RoundBreakPanel.cs     | 163 ++-
Docs/Reviews/2026-09-23_S2_RestartButton.md | 108 ++ (신규)
4 files changed, 563 insertions(+), 6 deletions(-)
```

`git diff --stat origin/main...bb7bd6a` 기준. **`Server/` 변경 0건**(명세 7장 충족). 씬·프리팹·`.meta`(신규 1개 제외)·팀원 폴더·`Packages/`·`ProjectSettings/` 변경 없음. `Inter_UI.resetTensionButton`·로그인·타이틀 관련 파일은 diff에 없다.

## 2. 컴파일

```
Unity.exe -batchmode -quit -nographics -projectPath <워크트리> -logFile <로그>
```

- Unity 2022.3.62f3, `error CS` **0건**
- `Csc Library/Bee/.../Assembly-CSharp.dll` 생성, `CopyFiles Library/ScriptAssemblies/Assembly-CSharp.dll`
- `Exiting batchmode successfully now!`, 종료 코드 **0**
- 임포트 부산물(`.vscode/settings.json`, `ProjectSettings/ShaderGraphSettings.asset`) 원복 완료 — 작업 트리 clean

참조하는 외부 멤버가 모두 실재함을 컴파일과 별도로 확인했다: `UIFocus.ReleaseAll()`(`UIFocus.cs:108`), `RoundState.Instance`·`Refresh()`(`RoundState.cs:18`·`157`), `EvidenceState.Instance`·`Refresh()`(`EvidenceState.cs:28`·`149`).

## 3. 명세 대조

### 3-1. 3장 `GameRestart`

| 요구 | 결과 | 근거 |
|---|---|---|
| 공개 API 4개 (`RestartGame`·`IsRunning`·`OnProgress`·`OnFinished`) | ✅ | `GameRestart.cs:34·40·43·78`. `LastError` 가 하나 더 있으나 가산이고 명세와 충돌하지 않는다 |
| 중복 실행 방지 | ✅ | `:80` `IsRunning` 가드 + 패널의 `restartInFlight` 가드(이중) |
| **순차** 호출 (5명 → 증거) | ✅ | 코루틴 하나(`:110`)에서 `yield return PostRoutine(...)`(`:129`·`:142`). 동시 전송 없음 |
| 요청 타임아웃 10초 | ✅ | `:28` `RequestTimeoutSeconds = 10`, `:160` `request.timeout` |
| 실패 시 즉시 중단·`OnFinished(false)`·문구 | ✅ | `:131·144` 에서 `yield break`, `Fail()`(`:215`)이 `Report(문구)` → `RaiseFinished(false)` |
| 성공 시 `UIFocus.ReleaseAll()` **뒤** 씬 재로드 | ✅ | `Succeed()`(`:183`): `RaiseFinished(true)` → `:200` `ReleaseAll()` → `:205` `LoadScene(buildIndex)` |
| `Time.timeScale` 무변경 | ✅ | 두 파일 어디에도 `timeScale` 없음 |
| 진행 문구 | ✅ | `용의자 초기화 {i+1}/{total}`(`:125`), `증거 목록 비우는 중`(`:30`), `새로 시작하는 중…`(`:31`) — 명세 3-6 문자열과 같다 |
| 인스펙터 3개 | ✅ | `serverBaseUrl`(`http://15.165.65.99:3000` — `ChatManager`·`RoundState` 등 6개 스크립트와 같은 기본값), `suspectIds` 5명, `reloadSceneOnSuccess` 기본 true |

**서버 계약 대조.** `POST /api/reset-tension {suspect_id}` → `{success:true, ...}`(`Server/index.js:454`), `POST /api/inventory/reset` 요청 본문 `{}` → `{success, acquired_item_ids}`(`206_server.md` 2-4). 코드가 `success` 만 읽는 것은 `ChatManager.ResetTensionResponse`·`EvidenceState.ResetRoutine` 과 같은 방식이고, 두 엔드포인트 모두 인증 헤더를 쓰지 않는다. **응답 해석이 서버와 맞는다.**

`SceneManager.LoadScene(buildIndex)` — `EditorBuildSettings.asset` 에 `Assets/Jiho/Login.unity`(0)·`Assets/Main/Main_Scene.unity`(1) 가 있어 게임 씬의 `buildIndex` 는 1 이다. 이름 대체 경로(`:211`)는 타지 않는다.

### 3-2. 4장 `RoundBreakPanel`

| 요구 | 결과 | 근거 |
|---|---|---|
| 버튼·확인 화면·취소 | ✅ | 필드 7개(`:73~82`), `Awake` 에서 `onClick` 연결(`:179~181`), `restartConfirmPanel` 은 `Awake`·`OnDisable`·`Open`·`Close` 에서 꺼진다 |
| 확인 화면 열 때 지목 화면 먼저 닫기 | ✅ | `OnClickRestart`(`:756`)가 `selectedAccuseIndex = -1` 로 되돌리고 `accusePanel.SetActive(false)` |
| 실행 중 두 버튼·닫기·L 키 잠금 | ✅ | `SetRestartInteractable(false)`(`:825`)가 `restartConfirmButton`·`restartCancelButton`·`closeButton` 을 끄고, `Update`(`:232`)·`Close`(`:311`)·`OnClickClose`(`:324`)가 `restartInFlight` 를 본다. `OnClickNextRound`(`:570`)·`OnClickAccuse`(`:598`)도 막혀 이중 방어다 |
| 실패 시 잠금 해제와 안내 | ✅ | `HandleRestartFinished(false)`(`:808`)가 `restartInFlight=false` → `SetRestartInteractable(true)` → 명세 4-4 의 고정 문구 |
| 진행 문구 표시 | ✅ | `HandleRestartProgress` → `SetRestartStatus`. `restartStatusText` 가 비면 기존 `statusText` 로 대체(명세의 "선택" 필드를 살린 처리) |
| `restartButton` 이 조건 없이 보인다 | ✅ | 코드는 `interactable` 만 만지고(`:393`) `SetActive` 는 하지 않는다. `nextRoundButton`·`accuseButton` 과 달리 `RefreshView` 의 표시 조건이 붙지 않았다 |
| 성공 시 화면 정리 없음 | ✅ | 씬 재로드에 맡기고, `reloadSceneOnSuccess` 를 끈 경우만 확인 화면을 닫는다(`:813`) |

### 3-3. 5장 다섯 가지 — 전부 코드로 확인 (위 표 참조)

### 3-4. 7장 경계 — 위반 없음

서버 API·EC2 배포 변경 없음, 로그인·계정·타이틀·저장 슬롯 손대지 않음, `Inter_UI.resetTensionButton` 그대로.

## 4. 특히 본 것 (칩 4항)

**(1) 초기화 중 코루틴이 씬 재로드로 끊길 때 상태가 남는가 — 남지 않는다.**
`Succeed()` 가 `LoadScene` **전에** `restartRoutine=null`·`IsRunning=false` 로 정리하고, `RestartRoutine` 에는 `Succeed()` 뒤 코드가 없다. `LoadScene` 은 프레임 끝에 실행되므로 그 사이에 도는 코드도 없다. 씬 파괴 때 `GameRestart.OnDisable`(`:97`)이 호출되지만 `IsRunning` 이 이미 false 라 `if (!IsRunning) return;` 으로 빠져 **헛된 실패 이벤트를 내지 않는다.** `Assets/` 전체에 `DontDestroyOnLoad` 는 `Yeonju/AudioManager`·`AudioSystem` 둘뿐이고 둘 다 싱글턴 가드가 있어 재로드로 중복되지 않는다 — 즉 `RoundState`·`EvidenceState`·`ChatManager`·수첩 캐시는 재로드로 실제로 초기화된다(명세 2-3 의 전제가 성립한다).

**(2) 요청 중 오브젝트가 꺼지면 `IsRunning` 이 고착되는가 — 고착되지 않는다.**
`OnDisable` 이 `Fail("초기화가 중단되었습니다")` 로 `IsRunning=false` 를 만들고 `OnFinished(false)` 까지 보낸다. 패널 쪽 구독은 `OnDisable` 이 아니라 `OnDestroy`(`:215`)에서만 끊기므로, 패널이 먼저 꺼져 있어도 이벤트가 도달해 `restartInFlight` 가 풀린다. `RestartGame()` 은 시작 전에도 `isActiveAndEnabled` 를 보고(`:85`) 비활성이면 **동기적으로** `OnFinished(false)` 를 내는데, `OnClickRestartConfirm` 이 `restartInFlight=true` 를 먼저 세워 두므로 이 동기 실패도 정상적으로 잠금을 푼다. 네 경로(성공·실패·취소·비활성) 모두에서 잠금이 남는 조합을 찾지 못했다.

**(3) 5명 중 일부만 초기화된 채 실패했을 때 복구 가능한가 — 가능하다.**
`Fail()` 이 잠금을 풀고 확인 화면은 열린 채라 같은 버튼을 바로 다시 누를 수 있다. 재시도는 5명을 처음부터 다시 도는데, `store.reset(id)` 는 그 용의자를 초기 상태로 덮어쓰는 멱등 연산이라 이미 초기화된 용의자를 다시 불러도 해가 없다. 서버는 `reset` 마다 루트의 지목 기록과 라운드도 함께 지우므로(`206_server.md` R9), 중간에 멈춰도 다음 시도가 끝나면 상태가 수렴한다.

## 5. 결함

| # | 심각도 | 위치 | 내용 |
|---|---|---|---|
| F1 | 경미 | `Assets/Jeong/Scripts/GameRestart.cs:120` | 주석이 "빈 `suspect_id` 는 서버가 **전체 초기화**로 해석하므로 보내지 않는다"고 적었으나, 서버는 빈 값을 400 `SUSPECT_ID_REQUIRED` 로 **거절**한다(`Server/index.js:446`, `206_server.md` 2-4). 건너뛰는 동작 자체는 안전하므로 기능 결함이 아니라 **사실과 다른 주석**이다. S2 보고 1장의 같은 서술도 마찬가지. 같은 오해가 `ChatManager.cs:972` 에 먼저 있었으므로 이 PR 이 만든 것은 아니다. **재현**: 코드를 읽는 사람이 "빈 칸 = 전체 초기화 API 가 있다" 고 믿고 다음 라운드 설계에 쓸 수 있다 |
| F2 | 경미 | `Assets/Jeong/Scripts/GameRestart.cs:114~137` | 인스펙터 `suspectIds` 의 한 칸이 비면 그 항목을 건너뛰지만 진행 문구의 분모 `total` 은 5 그대로이고, 나머지가 성공하면 **부분 초기화인데 `OnFinished(true)` 로 끝나 씬이 재로드된다.** 사용자에게는 정상 초기화로 보인다. **재현**: `suspectIds[2]` 를 비우고 실행 → "용의자 초기화 3/5" 가 지나가고 `reporter` 만 옛 상태로 남는다. 코드 수정 없이 통합 확인 항목(6장 2번)으로 막을 수 있다 |
| F3 | 경미 | `RoundBreakPanel.cs:756`·`777`·`830` | `OnClickRestart`·`OnClickRestartConfirm` 이 `accuseInFlight` 는 보지만 **`nextRoundInFlight` 는 보지 않는다.** "2라운드 시작" 응답을 기다리는 동안 확인 화면을 열고 "다시 시작" 을 누르면 `/api/round/next` 와 `/api/reset-tension` 이 동시에 나가, 도착 순서에 따라 초기화 뒤 서버가 `round 2` 로 남을 수 있다(재로드 뒤 조용히 2라운드에서 시작). 또 그 상태에서 초기화가 실패로 끝나면 `SetRestartInteractable(true)` 가 `closeButton.interactable` 을 되살려 2라운드 요청 중 닫기 버튼이 눌리는 모양이 된다 — 다만 `OnClickClose`(`:324`)가 `nextRoundInFlight` 를 보고 막으므로 실제로 닫히지는 않는다(표시만 어긋난다). **재현**: 쉬는 시간에 "2라운드 시작" 을 누르고 응답 전에 "처음부터 다시" → "다시 시작". 클릭 두 번이 필요한 좁은 창이라 심각도는 낮다. 고친다면 두 핸들러의 가드에 `nextRoundInFlight` 를 더하는 한 줄이다 |
| F4 | 정보 | `GameRestart.cs:154~177` | `OnDisable` 로 코루틴이 중단되면 Unity 가 `finally` 를 돌리지 않으므로 `using (UnityWebRequest ...)` 의 `Dispose` 가 실행되지 않는다. 진행 중 1건이고 GC 로 회수된다 |
| F5 | 정보 | `RoundBreakPanel.cs:200` | 초기화 중 구역 전환 등으로 패널이 비활성화되면 실패 문구가 꺼진 화면에 쓰여 사용자가 보지 못한다(잠금은 풀리므로 고착은 아니다). 기존 지목 흐름도 같은 성질이다 |

**차단 결함(심각·중대) 없음.**

## 6. 통합 확인 항목

1. **오브젝트 생성·연결** — S2 보고 2장 표대로. `RestartConfirmPanel` 은 씬에 **꺼진 상태로 저장**, `RestartButton` 은 라운드와 무관하게 늘 보이는 자리(명세 4-6)
2. **F2 대비** — `GameRestart` 의 `suspectIds` 5칸이 `beautiful`·`director`·`reporter`·`screening`·`swan` 으로 모두 차 있는지, `serverBaseUrl` 이 `ChatManager`·`RoundState` 와 같은지 인스펙터에서 눈으로 확인
3. **정상 경로** — 심문 몇 번 + 증거 몇 개 획득 → 기록 화면 → 처음부터 다시 → 확인 → 씬 재로드 후 `GET /api/round` 가 `round 1 · 40`, 한지호 선택 창의 "N번 심문" 이 0, 현장 증거 큐브 복구, 수첩 용의자 탭 초기화
4. **잠금** — 초기화 중 "다시 시작"·"취소"·닫기·**L 키**가 모두 먹지 않는지
5. **실패 경로** — 서버를 막고 눌러 최대 10초 뒤 "초기화에 실패했습니다. 서버 연결을 확인하고 다시 시도하세요." 가 뜨고 잠금이 풀리는지, 그 상태에서 **다시 눌러 복구되는지**(4-(3))
6. **F3 확인(선택)** — "2라운드 시작" 응답 전에 초기화를 걸어 보고 재로드 뒤 라운드가 1 인지. 2 로 나오면 F3 의 한 줄을 반영한다
7. **오디오 지속** — `AudioManager`·`AudioSystem` 은 `DontDestroyOnLoad` 라 재로드 뒤에도 살아 있다. BGM 이 이어지는지, 오프닝 연출이 다시 돌아 소리가 겹치지 않는지 한 번 본다(코드 결함은 아니고 씬 재로드의 부수효과다)
8. **콘솔 에러 0**, `[GameRestart]` 로그가 단계마다 한 줄씩 나오는지

## 7. 담당 밖 권고

없다. 서버·팀원 코드는 읽기만 했다.
