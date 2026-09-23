# S2 구현 보고: 처음부터 다시 하기 버튼 (UNITY-223)

- 작성: `[S2 다시 하기 버튼]` 세션, 2026-09-23. 입력 명세: `Docs/Specs/Game_Restart_Button.md`(확정)
- 브랜치 `feat/restart-button` (기준 `origin/main` = `025a717`)
- 바꾼 것: `Assets/Jeong/Scripts/GameRestart.cs`(신규), `Assets/Jeong/Scripts/RoundBreakPanel.cs`(버튼·확인 화면). **서버·씬·프리팹·팀원 폴더 변경 없음**

---

## 1. 무엇을 만들었나

### `GameRestart.cs` (신규)

명세 3장 그대로다. 공개 API 는 `RestartGame()` · `IsRunning` · `OnProgress(string)` · `OnFinished(bool)` 이고, 실패 사유를 남기는 `LastError` 를 하나 더 두었다(UI 는 쓰지 않아도 된다 — 4-4 의 고정 문구가 우선이다).

인스펙터: `serverBaseUrl`(기본 `http://15.165.65.99:3000`, 다른 스크립트와 같은 기본값) · `suspectIds`(5명 기본값) · `reloadSceneOnSuccess`(기본 true).

동작 순서:

1. `IsRunning` 이면 로그만 남기고 무시
2. `suspectIds` 를 **코루틴 하나에서 순서대로** — `POST /api/reset-tension {suspect_id}`, 요청마다 `timeout = 10`
3. 이어서 `POST /api/inventory/reset` (`{}`)
4. 어느 단계든 실패하면 **그 자리에서 중단** → `OnProgress(실패 단계 문구)` → `OnFinished(false)`
5. 전부 성공하면 `OnFinished(true)` → `UIFocus.ReleaseAll()` → `SceneManager.LoadScene(활성 씬)`

명세에 없지만 넣은 판단 셋:

| 것 | 이유 |
|---|---|
| 빈 `suspect_id` 는 보내지 않고 건너뛴다 | 서버는 `suspect_id` 가 비면 **전체 초기화**로 해석한다(`ChatManager.ResetTension` 주석·`206_server.md` R9). 인스펙터에서 칸이 비었을 때 의도치 않은 호출이 나가는 것을 막는다 |
| `EvidenceState.ResetAll` 대신 직접 POST | `ResetAll` 의 요청에는 타임아웃이 없어(기본 0 = 무한) 서버가 응답하지 않으면 UI 잠금이 영원히 풀리지 않는다. 대신 씬을 다시 부르지 않는 설정일 때만 `EvidenceState.Refresh()` · `RoundState.Refresh()` 로 캐시를 맞춘다 |
| `OnDisable` 에서 진행 중이면 실패로 끝낸다 | 구역 전환 등으로 컴포넌트가 꺼지면 코루틴이 멈추는데, `IsRunning` 이 true 로 남으면 화면 잠금이 풀리지 않는다 |

씬 재로드는 `buildIndex` 로 하고, Build Settings 에 없는 씬(에디터에서 직접 연 씬)이면 경고 한 줄 뒤 이름으로 부른다.

### `RoundBreakPanel.cs` (수정)

명세 4장. 인스펙터 필드 7개(`restartButton` · `restartConfirmPanel` · `restartConfirmText` · `restartConfirmButton` · `restartCancelButton` · `restartStatusText`(선택) · `gameRestart`)를 `[Header("처음부터 다시 하기")]` 아래에 더했다. 버튼 `OnClick` 은 다른 버튼들과 같이 **`Awake` 에서 코드로 붙인다**(인스펙터 OnClick 에 넣지 않는다).

- `restartButton` → 확인 화면을 연다. 지목 화면이 열려 있으면 먼저 닫는다. 지목 요청 중(`accuseInFlight`)에는 무시한다
- `restartConfirmButton` → `GameRestart.RestartGame()`. 누른 순간 잠금
- `restartCancelButton` → 확인 화면만 닫는다(서버 호출 없음)
- `restartStatusText` 가 비어 있으면 기존 `statusText` 에 진행 문구를 쓴다

---

## 2. 통합이 만들 UI 오브젝트와 연결 필드

기록 화면(`RoundUI/BreakPanel`) 아래에 만든다. 명세 6-1 과 같다.

| 만들 오브젝트 | 붙일 곳 | `RoundBreakPanel` 필드 |
|---|---|---|
| `RestartButton` (Button + TMP "처음부터 다시") | BreakPanel 아래쪽, 닫기 버튼 옆 | `restartButton` |
| `RestartConfirmPanel` (GameObject, **비활성으로 저장**) | BreakPanel 자식. 지목 화면처럼 위에 겹친다 | `restartConfirmPanel` |
| └ `RestartConfirmText` (TMP) | 위 패널 자식 | `restartConfirmText` |
| └ `RestartConfirmButton` (Button "다시 시작") | 위 패널 자식 | `restartConfirmButton` |
| └ `RestartCancelButton` (Button "취소") | 위 패널 자식 | `restartCancelButton` |
| `RestartStatusText` (TMP, 선택) | BreakPanel 아래쪽 | `restartStatusText` |
| `GameRestart` 컴포넌트 | 상시 오브젝트(`GameManager` 자식, `RoundState` 옆) | `gameRestart` (비워 두면 `FindObjectOfType` 로 찾는다) |

- 확인 문구는 코드가 `RestartConfirmMessage` 로 덮어쓰므로 TMP 에 미리 적어 둔 글자는 표시되지 않는다. 버튼 글자("다시 시작"·"취소")는 씬에서 적는다
- `GameRestart` 의 `serverBaseUrl` 이 `ChatManager` · `RoundState` 와 같은지 확인한다
- `RestartButton` 은 **항상 보이는 자리**에 둔다(명세 4-6). 코드는 `interactable` 만 만지고 `SetActive` 는 하지 않는다
- `RestartConfirmPanel` 은 `Awake` 에서도 꺼지지만, 씬에는 **꺼진 상태로 저장**해야 첫 프레임에 깜빡이지 않는다

---

## 3. 잠금·해제 흐름 (성공·실패·취소)

잠그는 대상은 `SetRestartInteractable(false)` 하나로 모은다: `restartButton` · `restartConfirmButton` · `restartCancelButton` · `closeButton` · `nextRoundButton` · `accuseButton`. 여기에 더해 `restartInFlight` 가 true 인 동안

- `Update()` 의 **L 키**가 닫기로 가지 않는다
- `Close()` · `OnClickClose()` 가 즉시 반환한다(요청 중 화면이 닫혀 잠금만 남는 일을 막는다 — 2라운드 시작과 같은 방식, S3 F2)
- `OnClickNextRound()` · `OnClickAccuse()` 가 서버 요청을 시작하지 않는다(버튼 비활성과 이중 방어)

| 경로 | 흐름 |
|---|---|
| **성공** | `OnProgress("새로 시작하는 중…")` → `OnFinished(true)` → 패널이 `restartInFlight=false` · 잠금 해제 · 확인 화면 닫기 → `GameRestart` 가 `UIFocus.ReleaseAll()` → `LoadScene` (화면 정리는 어차피 씬과 함께 사라진다. `reloadSceneOnSuccess` 를 꺼 둔 경우를 위해 해제는 해 둔다) |
| **실패** | `OnProgress("용의자 초기화에 실패했습니다 (director)")` → `OnFinished(false)` → 패널이 잠금을 풀고 `restartStatusText` 에 **"초기화에 실패했습니다. 서버 연결을 확인하고 다시 시도하세요."** 를 띄운다. 확인 화면은 열린 채라 그대로 다시 누를 수 있다 |
| **취소** | 잠금을 잡기 전이므로 확인 화면만 닫고 문구를 비운다 |
| **`GameRestart` 없음·비활성** | 패널이 실패 문구를 띄우거나(`gameRestart == null`), `GameRestart.RestartGame()` 이 동기적으로 `OnFinished(false)` 를 내어 잠금이 바로 풀린다 |
| **초기화 중 컴포넌트 비활성화** | `GameRestart.OnDisable` 이 실패로 끝내 잠금을 푼다 |

`UIFocus.ReleaseAll()` 위치: `GameRestart.Succeed()` 안, **`OnFinished(true)` 를 발행한 뒤·`SceneManager.LoadScene` 바로 앞**(명세 5-4). 구독자가 예외를 던져도 재로드가 막히지 않도록 이벤트 발행은 구독자마다 `try/catch` 로 감쌌다.

---

## 4. 확인한 것

1. **배치모드 컴파일**: `Unity.exe -batchmode -quit -nographics -projectPath <워크트리>` → `error CS` **0건**, `Csc … Assembly-CSharp.dll` 정상, 종료 코드 0. 새 스크립트 `.meta`(guid `9d16796502af8d24c8b0e018730dd6df`)를 함께 커밋했다
2. **임포트 부산물 원복**: `.vscode/settings.json`, `ProjectSettings/ShaderGraphSettings.asset` 을 되돌려 diff 는 스크립트 2개뿐이다
3. 명세 5장 다섯 가지를 코드로 확인:
   - 중복 실행 방지 — `RestartGame()` 의 `IsRunning` 가드 + 패널의 `restartInFlight` 가드(둘 다 있어야 확인 버튼 연타에도 요청이 하나다)
   - 순차 호출 — 코루틴 하나에서 `yield return PostRoutine(...)`, 앞 요청이 끝난 뒤 다음
   - 실패 시 즉시 중단·이벤트·문구 — `Fail()` 한 곳으로 모았다
   - 성공 시 `UIFocus.ReleaseAll()` → 씬 재로드 순서 — 위 3장
   - 잠금·해제가 성공·실패·취소 모든 경로에서 맞는지 — 위 3장 표

## 5. 확인하지 못한 것 (통합이 볼 것)

1. **실제 서버 호출**: 워크트리에 에디터가 없어 `/api/reset-tension` 5회 + `/api/inventory/reset` 이 실제로 성공하는지, 응답 `success` 해석이 맞는지 확인하지 못했다. `reset-tension` 응답의 `tensions` 는 객체라 `JsonUtility` 로 파싱하지 않고 `success` 만 읽는다(`ChatManager` 와 같은 방식)
2. **씬 재로드 뒤 상태**: `GET /api/round` 가 `round 1 · 40`, 선택 창의 "N번 심문" 0, 현장 증거 큐브 복구, 수첩 용의자 탭 초기화 — 명세 6-3·6-4 의 Play 확인이 필요하다
3. **로그인 상태**: 씬 재로드가 로그인 씬을 거치지 않으므로 서버 세션·계정은 그대로라고 보았다(명세 7장, 범위 밖). 재로드 직후 첫 요청이 401 로 떨어지지 않는지는 Play 에서 봐야 안다
4. **10초 타임아웃의 체감**: 서버가 죽어 있으면 실패 문구까지 최대 10초가 걸린다. 그동안 진행 문구는 "용의자 초기화 1/5" 에 멈춰 있다 — 시연에서 답답하면 통합·브레인이 숫자를 조정한다
5. UI 배치·글자 크기·확인 화면이 지목 화면과 겹치는 모양은 씬에서 만들며 확인한다

## 6. 담당 밖 권고 (고치지 않았다)

없다. 팀원 코드·서버는 읽기만 했다.

---

## S3 결함 수정 (2026-09-23, 이어서 커밋)

- 입력: S3 보고 `Docs/Reviews/2026-09-23_S3_RestartButton.md`(origin/main `369770c`), 판정 **통과**
- 브레인 결정으로 **F2·F3·F1 세 건만** 고쳤다. F4(코루틴 중단 시 `Dispose` 미실행)·F5(비활성 패널에 실패 문구)는 정보 등급이라 그대로 둔다
- 대상 PR #249 `feat/restart-button` head `bb7bd6a` 에 이어서 커밋. 작업 보드는 건드리지 않았다(UNITY-223 VERIFIED 유지)

### F2 — 대상이 잘못 설정되면 시작 전에 실패 (`GameRestart.cs`)

부분 초기화가 성공으로 보이던 경로를 없앴다. 전에는 `suspectIds` 의 빈 칸을 `continue` 로 건너뛰고 나머지가 성공하면 `OnFinished(true)` 로 씬이 재로드돼, 그 용의자만 옛 상태로 남은 것을 사용자가 알 수 없었다.

- `RequiredSuspectCount = 5`, `InvalidTargetsMessage = "초기화 대상이 잘못 설정됐습니다"` 추가 (`:32~36`)
- `HasValidTargets()` 신설 (`:107~127`). **판정 조건은 둘**이고 하나라도 걸리면 false 다:
  1. `suspectIds` 가 `null` 이거나 길이가 5가 **아니다** → `Debug.LogError` 에 실제 개수를 적는다
  2. 다섯 칸 중 하나라도 `string.IsNullOrWhiteSpace` 다 → `Debug.LogError` 에 그 인덱스를 적는다
- `RestartGame()` (`:96~101`): `IsRunning` · `isActiveAndEnabled` 가드 **뒤**, `IsRunning = true` 와 코루틴 시작 **앞**에서 검사한다. 실패하면 `Fail(InvalidTargetsMessage)` 로 끝난다 — 요청은 한 건도 나가지 않고, `Fail()` 이 진행 문구와 `OnFinished(false)` 를 내므로 패널의 `restartInFlight` 잠금도 그 자리에서 풀린다(`OnClickRestartConfirm` 이 호출 전에 `restartInFlight = true` 를 세우는 기존 동기 실패 경로와 같다)
- `RestartRoutine()` (`:146~158`): `total` 을 `suspectIds.Length` 로 단순화했다. 검사를 통과한 배열이므로 **분모가 실제 초기화 대상 수와 같다**(전에는 빈 칸을 건너뛰어도 분모가 5 그대로였다). 루프 안의 빈 칸 처리는 `continue` 에서 `Fail(InvalidTargetsMessage)` + `yield break` 로 바꿨다 — 플레이 중 인스펙터를 고치지 않는 한 닿지 않는 방어선이고, 닿더라도 부분 초기화로 끝나지 않는다

### F3 — 2라운드 요청 중에는 초기화를 시작하지 않는다 (`RoundBreakPanel.cs`)

- `OnClickRestart()` `:758` — `if (restartInFlight || accuseInFlight || nextRoundInFlight) return;` (`nextRoundInFlight` 추가)
- `OnClickRestartConfirm()` `:779~781` — `if (restartInFlight || nextRoundInFlight) return;` 로 바꾸고 이유를 주석으로 남겼다

이로써 `/api/round/next` 응답 전에 `/api/reset-tension` 이 나가는 창이 닫힌다. S3 가 같은 항목에서 덧붙인 `SetRestartInteractable(true)` 의 `closeButton` 표시 어긋남(`:830`)은 **원인이 사라져** 따로 고치지 않았다 — 2라운드 요청 중에는 초기화 자체가 시작되지 않으므로 그 조합에 닿지 않는다. `SetRestartInteractable` 은 그대로다.

`OnClickRestartConfirm` 은 여전히 `accuseInFlight` 를 보지 않는다. 확인 화면은 `OnClickRestart` 를 거쳐야만 열리고 그 입구에서 `accuseInFlight` 를 막으므로 실제 경로는 없다고 보았고, 브레인이 지시한 범위(`nextRoundInFlight` 한 항목)를 넘지 않았다.

### F1 — 주석의 사실 오류

`GameRestart.cs:120` 의 "빈 `suspect_id` 는 서버가 '전체 초기화' 로 해석하므로 보내지 않는다 (206_server.md R9)" 를 지웠다. 그 자리(위 F2 의 방어선, `:151~154`)에 사실대로 적었다 — **서버는 빈 `suspect_id` 를 400 `SUSPECT_ID_REQUIRED` 로 거절한다**(`Server/index.js:446`, `206_server.md` 2-4). 이 보고서 1장의 같은 서술도 이 절이 정정한다.

**담당 밖 권고 (고치지 않았다).** 같은 오해가 `Assets/Jeong/Scripts/ChatManager.cs:972` 에 먼저 있다. 이 PR 의 편집 범위 밖이라 손대지 않았다. 문구는 이 PR 이 지운 것과 같은 취지이며, 고칠 때도 주석 한 줄이고 동작 변경은 없다 — 다음에 `ChatManager` 를 여는 라운드에서 함께 정리하기를 권한다.

### 컴파일

```
Unity.exe -batchmode -quit -nographics -projectPath <워크트리> -logFile <로그>
```

- Unity 2022.3.62f3, `error CS` **0건**, 종료 코드 **0**
- `Csc Library/Bee/.../Assembly-CSharp.dll` → `CopyFiles Library/ScriptAssemblies/Assembly-CSharp.dll`, `Exiting batchmode successfully now!`
- 임포트 부산물 `.vscode/settings.json` · `ProjectSettings/ShaderGraphSettings.asset` 원복 — diff 는 스크립트 2개와 이 보고서뿐이다
- 씬·프리팹·`.meta`·팀원 폴더·`Server/` 변경 0건

### 통합 확인 항목 보탬

S3 보고 6장의 2번(`suspectIds` 5칸을 눈으로 확인)은 **여전히 유효하되 성격이 바뀌었다.** 빠진 칸이 있으면 이제 조용히 부분 초기화되지 않고, 버튼을 누른 즉시 "초기화 대상이 잘못 설정됐습니다" 가 뜨고 콘솔에 `Debug.LogError` 로 어느 칸인지 나온다. 6장 6번(F3 확인)은 이제 재현되지 않아야 한다 — 2라운드 요청 중에는 "처음부터 다시" 와 "다시 시작" 이 모두 반응하지 않는 것이 정상이다.
