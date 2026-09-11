# S2 보고서: 긴장도(심박수) 초기화 디버그 버튼 (Round4_TensionReset)

- 세션: `[S2 긴장도초기화] 심문 심박수 초기화 디버그 버튼`, 2026-09-11
- 입력: `CLAUDE.md`, `Docs/Specs/Round4_TensionReset.md` (docs-round4 워크트리)
- 기준 코드: origin/main `41f2deb` (워크트리 HEAD 동일)
- 변경 파일: `Assets/Jeong/Scripts/ChatManager.cs`, `Assets/Jeong/Scripts/Inter_UI.cs` 두 개. 씬·프리팹·다른 폴더·서버는 건드리지 않았다.
- 커밋·푸시하지 않았다. 변경은 워크트리에 그대로 있다.

---

## 1. 변경 요약

### 1-1. `ChatManager.cs` (+141 줄)

| 줄 | 내용 |
|---|---|
| 30~33 | `private const string ResetTensionEndpoint = "/api/reset-tension"`, `private const int DefaultTension = 10` |
| 87~88 | `public event System.Action<string> OnTensionReset` (suspect_id). 서버 초기화 성공 후 로컬 정리까지 끝난 뒤 발행 |
| 163~177 | DTO `ResetTensionPayload { suspect_id }`, `ResetTensionResponse { success, message }`. 둘 다 `[System.Serializable] private class`. `ChatRequestPayload` 를 재사용하지 않는다. 응답의 `tensions` 객체는 파싱하지 않는다 |
| 492~496 | `RaiseTensionReset(string)`: 기존 `RaiseCaseResolved` 와 같은 try/catch 격리 발행 |
| 504~532 | `public void ResetTension()`. 순서: `#if !(UNITY_EDITOR \|\| DEVELOPMENT_BUILD)` 경고 후 반환 → `currentSuspectId` 빈 값 경고 후 반환 → `isProcessing` 이면 "응답 대기 중" 로그 후 반환 → `resetTensionRoutine != null` 이면 로그 후 반환 → 코루틴 시작 |
| 534~609 | `#if UNITY_EDITOR \|\| DEVELOPMENT_BUILD` 영역. `private Coroutine resetTensionRoutine` 핸들과 `ResetTensionRoutine(string targetId)` 코루틴 |

코루틴 동작 (명세 3-1 순서 3~6):

1. `POST {serverBaseUrl}/api/reset-tension`, body `{"suspect_id": targetId}`. `UnityWebRequest` + `UploadHandlerRaw` + `DownloadHandlerBuffer` + `Content-Type: application/json`, UTF-8 인코딩. `SendChatRequest`(`SendRequestWithHumanDelay`) 와 같은 패턴. `request.timeout = 10`.
2. 성공 판정: `Result.Success` 이고 `JsonUtility` 파싱 결과 `success == true`.
3. 성공 시 `ClearHistory(targetId)` → `targetId == currentSuspectId` 이면 `ResetConversation()` 후 `interrogationUI.mainPanel.activeInHierarchy` 일 때만 `UpdateBPM(DefaultTension)`. 다르면 기록만 지우고 로그 1줄. 이어서 `긴장도 초기화: {targetId} -> 10` 로그, `OnTensionReset` 발행.
4. 실패(비 2xx, 네트워크, 파싱 실패, `success == false`) 시 `긴장도 초기화 실패 ({responseCode}): {error}` 경고 1줄, 로컬 변경 없음.
5. `finally` 에서 `request.Dispose()`, `resetTensionRoutine = null`.

### 1-2. `Inter_UI.cs` (+13 줄)

| 줄 | 내용 |
|---|---|
| 36~38 | `[Header("디버그")] [Tooltip(...)] [SerializeField] private GameObject resetTensionButton` |
| 47~54 | `private void Awake()` 추가. `#if !(UNITY_EDITOR \|\| DEVELOPMENT_BUILD)` 일 때만 `resetTensionButton.SetActive(false)`. 에디터·개발 빌드에서는 씬 상태 그대로 |

`HideUI`, `SetupInterrogationUI`, `OnClickClose`, `Start` 는 바꾸지 않았다. `Inter_UI` 에 `ChatManager` 참조를 만들지 않았다.

### 1-3. 불변 확인

다른 폴더가 쓰는 public 시그니처 `SetCurrentSuspect`, `SelectItemForAttack`, `ClearSelectedItem`, `OnClickSend`, `OnClickClose` 는 변경 없음 (diff 가 추가 줄만 있음).

---

## 2. 새 public API

| 위치 | 시그니처 | 용도 |
|---|---|---|
| `ChatManager` | `public void ResetTension()` | 심문 패널 "긴장도 초기화" 버튼 OnClick 대상. 디버그 전용 |
| `ChatManager` | `public event System.Action<string> OnTensionReset` | 초기화 완료 알림 (suspect_id). 현재 구독자 없음 |
| `Inter_UI` | `[SerializeField] private GameObject resetTensionButton` | 인스펙터 연결 필드. 릴리스 빌드에서 버튼 비활성화용 |

---

## 3. 인스펙터 연결 메모 (명세 4장 그대로, 통합 세션 몫)

| 항목 | 내용 |
|---|---|
| 버튼 오브젝트 | `InterPanel` 아래 `ResetTensionButton` (uGUI `Button` + TMP 텍스트 "긴장도 초기화 (디버그)"). `CloseButton` 을 복제해 옆에 배치 |
| OnClick | `GameManager/ChatManager` → `ChatManager.ResetTension` |
| `Inter_UI.resetTensionButton` | ← `ResetTensionButton` |
| 확인 | Play Mode 에서 버튼이 보이고(에디터), 클릭 시 명세 5장 시나리오 |

---

## 4. 택한 가정

1. **핸들 필드와 코루틴을 `#if UNITY_EDITOR || DEVELOPMENT_BUILD` 영역으로 묶었다.** 명세는 `ResetTension` 안의 `#if` 만 말하지만, 릴리스에서 `ResetTension` 이 `#else` 본문을 버리면 `resetTensionRoutine` 이 `finally` 에서 쓰이기만 하고 읽히지 않아 CS0414 경고가 날 수 있다. 필드·코루틴을 함께 제외해 릴리스 빌드에 경고와 죽은 코드가 남지 않게 했다. `ResetTension`, `OnTensionReset`, DTO 는 양쪽 빌드에 모두 존재한다 (씬 OnClick 참조가 깨지지 않는다).
2. **응답 파싱 실패와 `success == false` 도 실패로 취급**해 로컬 상태를 바꾸지 않는다 (명세 2-4 의 "서버 실패" 를 넓게 해석).
3. `interrogationUI` 가 비어 있으면 `FindObjectOfType<Inter_UI>()` 로 보완한다. `HandleServerResponse` 와 같은 관례.
4. `ClearHistory(targetId)` 는 용의자 전환 여부와 무관하게 먼저 실행한다 (명세 3-1 순서 4 의 두 분기 모두 `ClearHistory` 를 포함하므로 공통으로 뺐다).
5. 로그 문구: "응답 대기 중이라 긴장도 초기화를 건너뜁니다" (명세 5장 시나리오 3 의 "응답 대기 중" 을 포함).

---

## 5. 배치모드 컴파일 결과

명령:

```
"C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe" -batchmode -quit -nographics -projectPath C:\Unity\Workspace\CrimeScene\.claude\worktrees\heuristic-satoshi-cc81de -logFile C:\Unity\Workspace\CrimeScene\.claude\worktrees\heuristic-satoshi-cc81de\Logs\s2_compile.log
```

두 번 실행했다. 1회차는 워크트리에 `Library` 가 없어 재구축을 포함했고, 그 도중 4장 1번 정리를 적용했으므로 최종 소스로 2회차를 다시 돌렸다.

| 회차 | 종료 코드 | `error CS` | `warning CS` | CompileScripts | 마지막 줄 |
|---|---|---|---|---|---|
| 1 (`Logs/s2_compile_first.log`) | 0 | 0 | 0 | 13031 ms | `Exiting batchmode successfully now!` |
| 2 (`Logs/s2_compile.log`) | 0 | 0 | 0 | 881 ms | `Exiting batchmode successfully now!` |

- `grep "error CS"` / `grep "warning CS"` 모두 0건이라 원문 없음. 경고 증가 없음 (기준 트리도 0건이었다고 별도 확인하지는 않았으나 총 0건이므로 증가는 없다).
- 2회차 이후 `Library/ScriptAssemblies/Assembly-CSharp.dll` (11:03:59) 이 최종 `ChatManager.cs` (11:03:06) 보다 뒤에 생성됐고, DLL 안에 `ResetTensionRoutine`, `RaiseTensionReset`, `resetTensionButton` 심볼이 있다.
- 배치모드가 건드린 `.vscode/settings.json`, `ProjectSettings/ShaderGraphSettings.asset` 은 `git checkout --` 로 되돌렸다. `git status` 에는 두 스크립트만 남아 있다.

---

## 6. 확인하지 못한 것

- **Play Mode 검증 전부** (명세 5장 시나리오 1~4). 워크트리에는 Unity MCP 가 없다. S3 또는 통합 세션이 메인 트리에서 확인한다.
- 실제 서버(`http://15.165.65.99:3000`)에 대한 `POST /api/reset-tension` 왕복. 응답 형식은 `Server/index.js` 330행 근처를 읽고 맞췄다.
- 릴리스 빌드(`UNITY_EDITOR`·`DEVELOPMENT_BUILD` 모두 미정의) 컴파일. 명세대로 코드 리뷰로만 확인 (`#if` 블록 존재).

---

## 7. 팀 전달 (명세 6장 재게, 수정하지 않음)

- 서버 `/api/reset-tension` 은 `suspect_id` 가 비어 있으면 전체 초기화한다. 클라이언트는 빈 ID 를 보내지 않도록 가드했지만, 서버 쪽 400 처리 권고는 그대로 유효하다.

---

워크트리: `C:\Unity\Workspace\CrimeScene\.claude\worktrees\heuristic-satoshi-cc81de` (브랜치 `claude/heuristic-satoshi-cc81de`, HEAD `41f2deb`)

```
 Assets/Jeong/Scripts/ChatManager.cs | 141 ++++++++++++++++++++++++++++++++++++
 Assets/Jeong/Scripts/Inter_UI.cs    |  13 ++++
 2 files changed, 154 insertions(+)
```
