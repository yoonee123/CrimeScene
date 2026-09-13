# S3 검증 보고서: 라운드 4 긴장도(심박수) 초기화 디버그 버튼

- 세션: `[S3 검증] 라운드 4 긴장도 초기화 컴파일·리뷰`, 2026-09-11
- 입력: `CLAUDE.md`(2장 S3, 6-4, 6-5, 6-7), `Docs/Specs/Round4_TensionReset.md`(docs-round4 워크트리), S2 보고서 `Docs/Reviews/2026-09-11_S2_TensionReset.md`(heuristic-satoshi-cc81de 워크트리), 참고 `Server/index.js` `/api/reset-tension`(330행)
- 검증 워크트리: `C:\Unity\Workspace\CrimeScene\.claude\worktrees\peaceful-curie-154e28` (브랜치 `claude/peaceful-curie-154e28`, HEAD = origin/main `41f2deb`)
- 검증 대상: S2 워크트리 `heuristic-satoshi-cc81de` 의 `Assets/Jeong/Scripts` diff (`ChatManager.cs` +141, `Inter_UI.cs` +13)
- 이 보고서와 패치는 커밋·푸시하지 않았다. 검증 전용 세션이므로 코드는 수정하지 않았다.

---

## (a) 적용·컴파일 원문

### 1. 기준 확인

```
git fetch origin
HEAD:        41f2deb
origin/main: 41f2deb   (merge-base --is-ancestor -> up-to-date, 머지 불필요)
git status --short -> (없음)
```

### 2. 패치 적용

```
git -C ...\heuristic-satoshi-cc81de diff -- Assets/Jeong/Scripts | git apply   -> APPLIED
git status --short
 M Assets/Jeong/Scripts/ChatManager.cs
 M Assets/Jeong/Scripts/Inter_UI.cs
git diff --stat
 Assets/Jeong/Scripts/ChatManager.cs | 141 ++++++++++++++++++++++++++++++++++++
 Assets/Jeong/Scripts/Inter_UI.cs    |  13 ++++
 2 files changed, 154 insertions(+)
```

S2 보고서의 diff --stat 과 일치. 변경 파일은 명세 범위(두 파일)뿐이다.

### 3. 배치모드 컴파일 (a) — 에디터 정의 (기본)

명령:

```
"C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe" -batchmode -quit -nographics
  -projectPath C:\Unity\Workspace\CrimeScene\.claude\worktrees\peaceful-curie-154e28
  -logFile C:\Unity\Workspace\CrimeScene\.claude\worktrees\peaceful-curie-154e28\Logs\s3_compile.log
```

워크트리에 `Library` 가 없어 전체 임포트를 포함했다 (스크립트 컴파일은 임포트 초반에 끝난다). 로그 22,469줄.

| 항목 | 값 |
|---|---|
| 종료 코드 | `EXIT=0` |
| `grep -c "error CS"` | 0 |
| `grep -c "warning CS"` | 0 |
| Csc 단계 원문 (1876행) | `[716/672    1s] Csc Library/Bee/artifacts/1900b0aE.dag/Assembly-CSharp.dll (+2 others)` |
| Tundra 원문 (1894행) | `*** Tundra build success (9.81 seconds), 619 items updated, 672 evaluated` |
| CompileScripts (22162행) | `CompileScripts: 11384.422ms` |
| 종료 원문 (22469행) | `Exiting batchmode successfully now!` |
| 마지막 줄 | `Exiting without the bug reporter. Application will terminate with return code 0` |

배치모드가 건드린 `.vscode/settings.json`, `ProjectSettings/ShaderGraphSettings.asset` 은 `git checkout --` 로 되돌렸다. 최종 `git status --short` 는 두 스크립트 `M` 만 남는다 (보고서 파일은 `Docs/Reviews/` 가 이 워크트리에서 추적되지 않는 신규 파일이라 `??` 로 표시된다).

### 4. 릴리스 조건 컴파일 (b) — `UNITY_EDITOR` 미정의

배치모드로는 플레이어 빌드 정의를 줄 수 없으므로, Bee 가 생성한 `Library/Bee/artifacts/1900b0aE.dag/Assembly-CSharp.rsp`(정의 119개, 참조 252개, 소스 전체)에서 `-define:UNITY_EDITOR`, `UNITY_EDITOR_64`, `UNITY_EDITOR_WIN` 세 줄만 제거하고(`DEVELOPMENT_BUILD` 는 원래 없음, `UNITY_STANDALONE_WIN` 유지) 출력 경로를 스크래치패드로 바꾼 뒤 Unity 동봉 Roslyn 으로 직접 컴파일했다. 다른 폴더의 스크립트도 모두 포함되므로 Assembly-CSharp 전체의 릴리스 조건 근사치다 (Editor 폴더 스크립트는 별도 어셈블리라 원래 제외).

```
NetCoreRuntime\dotnet.exe DotNetSdkRoslyn\csc.dll @Assembly-CSharp.release.rsp
EXIT=0
error CS: 0
warning CS: 0        (rsp 에 -warn/-nowarn/-warnaserror 없음 -> 경고 억제 아님)
출력 Assembly-CSharp.dll 94,208 bytes (스크래치패드, 워크트리 밖)
```

릴리스 DLL 과 에디터 DLL(`Library/ScriptAssemblies/Assembly-CSharp.dll`) 심볼·문자열 교차 확인:

| 심볼 / 문자열 | 릴리스 DLL | 에디터 DLL | 판정 |
|---|---|---|---|
| `ResetTension` (public 메서드) | 있음 | 있음 | 씬 OnClick 참조 양쪽 유효 |
| `OnTensionReset` (public 이벤트) | 있음 | 있음 | 구독 양쪽 유효 |
| `RaiseTensionReset` | 있음 | 있음 | 이벤트가 참조되므로 CS0067 없음 |
| `ResetTensionRoutine` / `resetTensionRoutine` | 없음 | 있음 | `#if UNITY_EDITOR \|\| DEVELOPMENT_BUILD` 영역이 릴리스에서 제외됨 |
| `resetTensionButton` (Inter_UI) | 있음 | 있음 | 직렬화 필드 양쪽 유지 |
| "긴장도 초기화는 디버그 전용입니다." | 있음 | 없음 | 릴리스에서 `#if !(...)` 분기 선택 |
| "[긴장도 초기화 요청]", "이미 진행 중입니다" | 없음 | 있음 | 에디터에서 `#else` 분기 선택 |

코드 리뷰 관점의 릴리스 분기 판정 (명세 5장 "릴리스 동작은 코드 리뷰로만 확인"에 해당, 위 실측으로 뒷받침):

- `ResetTension` 릴리스 본문은 `LogWarning` + `return` 뿐이고 `#else` 영역은 전처리에서 제거되므로 도달 불가 코드(CS0162) 없음.
- `resetTensionRoutine` 필드는 릴리스에서 존재하지 않으므로 "대입만 하고 읽지 않음"(CS0414) 없음.
- `ResetTensionEndpoint`, `DefaultTension`(private const), `ResetTensionPayload`/`ResetTensionResponse`(private 중첩 클래스), `RaiseTensionReset`(private 메서드)은 릴리스에서 미사용이지만 C# 컴파일러는 이들에 경고를 내지 않는다 (CS0169/CS0414 는 필드 전용). 실측 0건과 일치.
- `Inter_UI.Awake` 는 에디터에서 본문이 비고 릴리스에서 `SetActive(false)` 한 줄. 양쪽 모두 경고 없음.

---

## (b) 발견 목록

🔴 없음. 🟠 없음. 채택을 막는 결함은 발견하지 못했다.

### 🟡-1 초기화 요청 중 채팅 전송(역방향 경합) 미차단 — `ChatManager.cs:231` (`OnClickSend`), `:581` (`ClearHistory(targetId)`)

- 재현: 초기화 버튼 클릭 → 응답이 오기 전(왕복 수백 ms) 질문 전송. `OnClickSend` 는 `isProcessing` 만 보고 `resetTensionRoutine` 은 보지 않는다.
- 영향: 초기화 응답이 먼저 도착하면 `ClearHistory(targetId)` 가 방금 저장된 플레이어 질문을 지우고 `ResetConversation()` 이 질문 말풍선과 대기 말풍선을 파괴한다. 이어 채팅 응답이 오면 `ShowOrUpdateAiBubble(null)` 이 답변 말풍선만 새로 만든다. 결과: 화면·기록에 질문 없이 답변만 남는다. BPM 은 서버가 초기화 후 채팅을 처리하므로 10+점수로 올바르다. 크래시·상태 꼬임 없음. 명세 2-3 은 정방향(응답 대기 중 초기화)만 요구하므로 명세 위반은 아니다.
- 제안(선택, 다음 라운드): `OnClickSend` 첫 줄 가드에 초기화 진행 여부를 포함. 핸들이 `#if` 영역에 있으므로 `ResetTensionRoutine` 이 진행 동안 `isProcessing = true` 로 두고 `finally` 에서 내리는 방법이 `#if` 추가 없이 가장 작다. 디버그 전용 기능이므로 이번 통합은 그대로 진행해도 된다.

### 🟡-2 2xx + `success=false` / 파싱 실패 시 실패 로그에 원인 없음 — `ChatManager.cs:576`

- 재현: 서버가 200 으로 `{success:false}` 또는 JSON 이 아닌 본문을 돌려줄 때.
- 영향: `request.error` 가 null 이라 로그가 `긴장도 초기화 실패 (200): ` 로 끝난다. 파싱 실패는 바로 앞 줄에서 예외 메시지를 따로 남기므로 진단 가능. `success=false` 는 현재 서버가 보내지 않는다(라우트가 항상 `success:true`).
- 제안(선택): 실패 로그에 `request.downloadHandler.text` 앞 100자 또는 `data?.message` 를 덧붙인다.

### 🟡-3 빈 ID 가드가 공백·미등록 ID 를 거르지 못함 — `ChatManager.cs:511`

- 재현: `currentSuspectId` 가 `" "` 이거나 별칭 표(`SUSPECT_ID_ALIASES`)에 없는 문자열일 때 버튼 클릭.
- 영향: 서버는 `trim().toLowerCase()` 후 표에 없으면 **전체 용의자**를 초기화한다(`index.js:333~343`). 다만 `SetCurrentSuspect` 는 DB `suspects.suspect_id`(beautiful/director/reporter/screening/swan) 만 받고 서버 별칭 표가 이 5개를 그대로 포함하므로 실제 경로에서는 발생하지 않는다. 명세 2-5 의 "비어 있으면" 은 충족.
- 제안(선택): `string.IsNullOrWhiteSpace`. 근본 해결은 명세 6장의 서버 400 권고(팀 전달)이며 클라이언트에서 별칭 표를 복제하지는 않는다.

### 🟡-4 씬 연결 누락 시 릴리스에서 버튼이 보임 — `Inter_UI.cs:52`

- 재현: 통합 세션이 `Inter_UI.resetTensionButton` 을 연결하지 않고 빌드.
- 영향: 릴리스에서 버튼이 보이나, 클릭해도 `ResetTension` 이 경고만 남기고 반환하므로 동작은 안전하다. 코드 결함이 아니라 (c) 체크리스트 항목.

### 참고 (결함 아님)

- `ResetConversation()` 이 첨부 아이템도 해제한다(기존 동작). 명세 1장이 이 정의를 그대로 쓰므로 의도된 범위.
- 성공 시 cyan 로그가 `대화 기록 삭제: swan` 과 `긴장도 초기화: swan -> 10` 두 줄 남는다. 명세 5장 시나리오 1 의 확인 문구는 후자.
- `ChatManager` 는 씬 직접 오브젝트가 아니라 `GameManager` 아래 프리팹 인스턴스 `Assets/Jiho/Prefabs/ChatManager.prefab`(guid `ce32a80c…`, `Main_Scene.unity:7439` stripped MonoBehaviour)이다. 버튼 OnClick 은 씬(Button 컴포넌트)에 저장되므로 프리팹 수정 없이 연결된다. `Inter_UI.resetTensionButton` 도 `InterUI` 씬 오브젝트(`m_IsActive: 1`)라 남의 프리팹을 건드리지 않는다.

---

## 정적 리뷰 대조표

### 명세 3-1 `ChatManager` 인터페이스

| 명세 | 구현 (줄) | 판정 |
|---|---|---|
| `private const string ResetTensionEndpoint = "/api/reset-tension"` | 30 | 일치 |
| `private const int DefaultTension = 10` | 33 | 일치 |
| `public event System.Action<string> OnTensionReset` | 88 | 일치, 양쪽 빌드 존재 |
| `public void ResetTension()` | 504 | 일치, 양쪽 빌드 존재 |
| `[Serializable] private class ResetTensionResponse { success; message }` | 172~176 | 일치 |
| 전용 페이로드 `ResetTensionPayload { suspect_id }` | 164~168 | 일치, `ChatRequestPayload` 미재사용 |
| 순서 1: 릴리스 `#if !(UNITY_EDITOR \|\| DEVELOPMENT_BUILD)` 경고 후 반환 | 506~508 | 일치, 문구 동일 |
| 순서 2: 빈 ID 경고 / `isProcessing \|\| resetTensionRoutine != null` Log | 511~527 | 일치 (두 조건을 별도 Log 로 분리, 문구에 "응답 대기 중" 포함) |
| 순서 3: POST body `{"suspect_id"}`, 헤더·인코딩 `SendChatRequest` 와 동일, 타임아웃 10초 | 542~553 | 일치 (`UploadHandlerRaw`+`DownloadHandlerBuffer`+`Content-Type`, `timeout = 10`) |
| 순서 4: `targetId` 보관, 같으면 `ClearHistory`→`ResetConversation`→`mainPanel.activeInHierarchy` 일 때 `UpdateBPM(10)`; 다르면 `ClearHistory` 만 + 로그; `OnTensionReset` try/catch 발행; cyan 로그 | 530, 581~601 | 일치. `ClearHistory` 를 분기 앞으로 공통화(S2 가정 4) — 두 분기 모두 포함하므로 동치 |
| 순서 5: 실패 `LogWarning($"... ({responseCode}): {error}")`, 로컬 변경 없음 | 573~577 | 일치 (🟡-2 참고) |
| 순서 6: `finally` 로 `resetTensionRoutine = null` | 603~607 | 일치, `request.Dispose()` 도 여기서 1회 |

### 명세 3-2 `Inter_UI`

| 명세 | 구현 (줄) | 판정 |
|---|---|---|
| `[Header("디버그")] [Tooltip] [SerializeField] private GameObject resetTensionButton` | 36~38 | 일치 |
| `Awake()` 추가(기존 없음), 릴리스에서만 `SetActive(false)` | 47~54 | 일치. origin/main `Inter_UI.cs` 에 `Awake` 없음(`Start` 만, 43행) → 중복 정의 아님 |
| `ChatManager` 참조 신설 금지 | — | 준수 (주석에서만 언급) |
| `HideUI`/`SetupInterrogationUI` 불변 | — | diff 에 없음 |

### 명세 2장 요구 동작

| # | 요구 | 판정 |
|---|---|---|
| 1 | 서버 10 복귀 + 말풍선·기록 비움 + BPM 65~75 | `UpdateBPM(10)` → `TensionToBPM(10)` = 70, `bpmRandomVariation` ±3 → 67~73. 충족 |
| 2 | 에디터·개발 빌드에서만 보이고 동작 | `Inter_UI.Awake` + `ResetTension` 릴리스 분기. (a)-4 실측으로 충족 |
| 3 | `isProcessing` 중 거부 + 로그 | 518~522 충족 (역방향은 🟡-1) |
| 4 | 서버 실패 시 로컬 불변 + 경고 1줄 | 비 2xx(`ProtocolError`)·네트워크(`ConnectionError`, 타임아웃)·파싱 실패·`success=false` 모두 `data == null \|\| !data.success` 로 수렴 → `yield break`. 로컬 상태 접근 없음. 충족 |
| 5 | 빈 ID 면 요청 안 보냄 | 511 충족 (🟡-3 참고) |

### 코루틴 구조 (C# 규칙)

- `yield return request.SendWebRequest()` 는 **try-finally** 안에 있고 catch 가 없다 → C# 허용 (CS1626 은 try-catch 의 try 블록 안 yield 에만 해당). 내부 try/catch(JsonUtility 파싱)에는 yield 가 없다 → 허용.
- `yield break`(577행 실패 경로) 시 iterator 가 완료되며 finally 실행 → 핸들 null, Dispose 1회.
- 외부에서 `StopCoroutine` 되거나 오브젝트가 파괴되면 Unity 가 iterator 를 `Dispose()` 하고 finally 가 실행된다 → 핸들 누수 없음.
- `request.Dispose()` 는 finally 한 곳뿐이고 `responseCode`/`error` 읽기는 그 전에 끝난다 → 중복 Dispose·Dispose 후 접근 없음.
- 필드 `resetTensionRoutine` 과 이를 읽는 `#else` 영역의 조건이 같은 `UNITY_EDITOR || DEVELOPMENT_BUILD` 다 → 한쪽만 컴파일되는 불일치 없음 (a-4 실측).

### 네 경로 추적

| 경로 | 로컬 상태 변화 | 명세 |
|---|---|---|
| 요청 중 용의자 전환 (`targetId != currentSuspectId`) | `historyBySuspect[targetId]`·`resolvedSuspects[targetId]` 삭제만. 화면·BPM·현재 용의자 기록 불변. 이벤트 `targetId` 로 발행 | 3-1 순서 4 둘째 분기와 일치 |
| 응답 대기 중 클릭 (`isProcessing`) | 변화 없음, `Debug.Log` 1줄, 서버 요청 없음 | 2-3 일치 |
| 빈 ID | 변화 없음, `LogWarning` 1줄, 서버 요청 없음 | 2-5 일치 |
| 서버 실패 (비 2xx / `success=false` / 파싱 실패 / 타임아웃) | 변화 없음, `LogWarning`(파싱 실패는 2줄) | 2-4 일치 |

### 서버 라우트 대조 (`Server/index.js:330~345`, 읽기만)

- `express.json()` 등록(13행) → `req.body.suspect_id` 수신 가능.
- 정규화 `String(suspect_id).trim().toLowerCase()` 후 `SUSPECT_ID_ALIASES` 조회. 표(93~104행)에 `beautiful, director, reporter, screening, swan` 5개가 자기 자신으로 등록되어 있어 그대로 통과. 별칭 `hanminyeo/chaewonjang/jeonggija/jangsimsa/gimbaekjo` 도 통과.
- 응답 `res.json({ success: true, message: "Tension reset to 10", tensions: suspectTensions })` → `success` 필드가 실제로 오고 항상 `true`. `tensions` 객체는 `JsonUtility` 가 무시한다(미정의 필드).
- 표에 없으면 전체 초기화 (🟡-3, 명세 6장 팀 전달 유지).

### 외부 호출부·씬 UnityEvent 불변

| 호출부 | 사용 멤버 | 상태 |
|---|---|---|
| `Assets/Jiho/Scripts/SuspectManager.cs:194` | `SetCurrentSuspect(string)` | 시그니처 불변 (diff 에 해당 줄 없음) |
| `Assets/Jiho/Scripts/ItemSlot.cs:97,107` | `SelectItemForAttack(string,string)`, `ClearSelectedItem()` | 불변 |
| `Assets/Sleepyeon/SourceCode/CanvasMouseController.cs` | `ChatManager` 참조 없음 | 해당 없음 |
| `Assets/Jeong/Scripts/SuspectEntrance.cs` | `BindSuspect` | 불변 |
| `Main_Scene.unity:1856` | `m_MethodName: OnClickSend` | 불변 |
| `Main_Scene.unity:10307` | `m_MethodName: OnClickClose` | 불변 |
| `Inter_Manager`, `SuspectEntrance` | `Inter_UI.interrogationUI` public 필드 | 불변 |

diff 는 추가 줄(+154)만 있고 삭제·수정 줄이 없다.

### 코딩 규약 (6-5)

- 추가 줄에 이모지 없음 (🟢🔴🟡🟣🎭🔄⚠🕵🌐🎯📝⌨✅❌ 검색 0건). 주석 한국어.
- 네임스페이스 추가 없음 (추가 줄 `namespace` 0건).
- 새 필드 `[SerializeField] private` (`resetTensionButton`, `resetTensionRoutine`), 상수 `private const`.
- DTO `[System.Serializable] class` + `JsonUtility`, 필드 `suspect_id`/`success`/`message` 는 서버 키와 동일.
- 코루틴 핸들 `Coroutine` 타입, 문자열 `StopCoroutine` 없음.
- 서버 주소는 기존 `serverBaseUrl` 재사용, 엔드포인트만 상수 추가.

---

## (c) 통합 체크리스트 (통합 세션용)

전제: 이 패치를 메인 트리 브랜치(`feat/round4-tension-reset` 등)에 적용 후.

### 씬 작업 (명세 4장)

- [ ] `Main_Scene` `InterPanel` 아래 `CloseButton` 을 복제해 `ResetTensionButton` 생성. uGUI `Button` + TMP 텍스트 "긴장도 초기화 (디버그)". 위치는 `CloseButton` 옆.
- [ ] `ResetTensionButton` `Button.OnClick` → 대상 `GameManager/ChatManager`(프리팹 인스턴스, `Assets/Jiho/Prefabs/ChatManager.prefab`) → `ChatManager.ResetTension`. 복제된 `OnClickClose` 항목은 제거.
- [ ] `InterUI` 오브젝트 `Inter_UI` 컴포넌트 `디버그 > Reset Tension Button` ← `ResetTensionButton` (🟡-4: 비우면 릴리스에서 버튼이 남는다).
- [ ] 씬 diff 가 `ResetTensionButton` 관련 블록과 `Inter_UI` 필드 1개뿐인지 `git diff` 로 확인 (프리팹 `ChatManager.prefab` 변경이 없어야 한다).
- [ ] MCP `refresh_unity` → `read_console` 에러 0.

### Play Mode 시나리오 (명세 5장, 서버 `http://15.165.65.99:3000` 가동 필요)

- [ ] **1.** `swan` 심문 → 질문 2회(BPM > 75 확인) → 버튼 클릭. 확인: 서버 콘솔 `용의자 [swan] 긴장도가 10으로 초기화되었습니다.`, 클라이언트 콘솔 `[긴장도 초기화 요청] suspect_id=swan` → `대화 기록 삭제: swan` → `긴장도 초기화: swan -> 10`, `Content` 자식 0개, `bpmText` 65~75, 다음 질문 응답 `tension` ≤ 30.
- [ ] **2.** 초기화 직후 `director` 로 전환 → `용의자 전환: swan -> director (복원된 기록 N건)` 에서 director 기록 유지. 다시 `swan` → `복원된 기록 0건`, 말풍선 0개.
- [ ] **3.** 질문 전송 직후(응답 전) 버튼 → `응답 대기 중이라 긴장도 초기화를 건너뜁니다`, `[긴장도 초기화 요청]` 로그 없음, 서버 콘솔에 초기화 로그 없음.
- [ ] **4.** `OnTensionReset` 발행 1회: 구독자가 없으므로 `긴장도 초기화: swan -> 10` 로그 1회로 대체 확인 (예외 로그 없음).
- [ ] 추가(권장): 심문 종료(`OnClickClose`) 후 `InterPanel` 이 닫힌 상태에서는 버튼이 함께 사라지는지. 서버를 끄고 버튼 클릭 → `긴장도 초기화 실패 (0): ...` 경고 1줄, 말풍선 유지.

### 릴리스 확인 (선택)

- [ ] File > Build Settings 에서 Development Build 해제 후 빌드 → 심문 패널에 버튼이 보이지 않는지. (a)-4 의 Roslyn 릴리스 컴파일로 코드 수준은 확인됨.

---

## (d) 채택 권고

**채택 (통합 진행 권고).**

근거:

1. 에디터 정의 배치모드 컴파일 error 0 / warning 0, 릴리스 정의 Roslyn 컴파일 error 0 / warning 0. 두 DLL 의 심볼로 `#if` 분기가 의도대로 갈린 것을 실측했다.
2. 명세 3-1·3-2 인터페이스와 2장 요구 동작 1~5 를 줄 단위로 대조해 불일치가 없다. S2 가 명세와 다르게 한 결정(핸들·코루틴을 `#if` 로 묶음)은 `ResetTension`·`OnTensionReset` 을 양쪽 빌드에 남기므로 씬 OnClick 과 구독을 깨뜨리지 않는다.
3. 코루틴 try/finally 구조가 C# 규칙에 맞고 핸들·`UnityWebRequest` 정리가 모든 경로에서 1회다.
4. 다른 폴더 호출부와 씬 UnityEvent 가 쓰는 public 멤버가 불변이다. 코딩 규약 위반 없음.
5. 🟡 4건은 모두 디버그 전용 기능의 가장자리 경우이거나 체크리스트 항목이며, 통합을 막지 않는다. 🟡-1 은 다음 라운드 후보로 브레인에 전달.

---

## S2 보고서와의 차이

- S2 는 배치모드 2회(에디터 정의)만 돌렸다. 본 검증은 릴리스 정의 컴파일을 추가해 S2 가 "코드 리뷰로만 확인" 한 항목을 실측으로 바꿨다. 결과는 S2 판단과 같다.
- S2 가정 1~5 는 모두 타당하다고 판단했다. 가정 2(파싱 실패·`success=false` 도 실패)는 명세 2-4 의 취지(로컬 불변)에 부합한다.
