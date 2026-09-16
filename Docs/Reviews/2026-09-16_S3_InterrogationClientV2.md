# S3 검증: 심문 클라이언트 v2 연동 (409 해결)

- 세션: `[S3 검증]`, 2026-09-16
- 검증 대상: 브랜치 `claude/sharp-visvesvaraya-64c8d3` (`dcf9a87`, `5b9bfaa`, `ccd791e`, 미푸시)
- 입력 명세: `Docs/Specs/Interrogation_Client_v2.md` (origin/main `ae4c1fe` — 1장에 2026-09-16 정정 인용 블록이 있는 최신판 확인)
- S2 보고서: `Docs/Reviews/2026-09-16_S2_InterrogationClientV2.md`
- 검증 워크트리: `.claude/worktrees/s3-verify-64c8d3` (detached `ccd791e`, S2 워크트리와 별개로 새로 만들어 독립 재현)

---

## 최종 판정

> ## 조건부 채택
>
> 코드는 명세 4-1~4-7 을 모두 충족하고, 독립 배치모드 컴파일에서 `error CS` 0 · `warning CS` 0 이다.
> 편집 범위 위반 0, 코딩 규약 위반 0, `/api/interrogation/end` 호출 0 이다.
> 아래 **조건 3건**을 통합 세션이 충족하는 것을 전제로 채택을 권고한다.

| # | 조건 | 이유 |
|---|---|---|
| **C1** | `Inter_UI.noticeText` 를 **반드시** 연결한다 (S2 보고서 3-1 은 "권장" 으로 적었으나 **필수**로 올려야 한다) | 연결하지 않으면 ① 안내 문구가 용의자 말풍선 자리에 떠서 **명세 2장 규칙 4("서버가 거절한 경우 용의자 대사로 표시하지 않는다")를 어기고**, ② 8번째 응답 직후의 능동 잠금(4-2)에서 **안내가 아무 데도 뜨지 않은 채 입력만 잠긴다**. 근거는 3-2·3-4 |
| **C2** | `noticeText` 를 기존 `InterUI/InterPanel/NoticeBox/Text (TMP)` 에 **연결하지 말고 새 오브젝트를 만든다** | 그 오브젝트는 이미 **지호의 `ItemInventoryManager` 가 소유**한다(`noticeBoxObject`=NoticeBox, `noticeText`=그 자식 TMP). 에디터로 직접 확인했다. 두 매니저가 같은 텍스트를 서로 덮어쓰고, `ItemInventoryManager.HideNotice()` 가 박스를 통째로 끄면 심문 안내도 같이 사라진다. 근거는 5-2 |
| **C3** | 명세 8장 시나리오 **1·3·5·6** 을 메인 트리 Play Mode 로 확인한다 | 워크트리에서 확인 불가. 목록은 6장 |

권고(조건 아님, 브레인 판단): 7장의 D1(세션 시작 요청 in-flight 중 재착석), D2(잠금 해제 타이밍), D3(증거 첨부 재해제).

---

## 1. 컴파일 — 독립 재현

S2 워크트리를 재사용하지 않고 `ccd791e` 를 detached 로 새 워크트리에 체크아웃해 `Library` 를 처음부터 빌드했다.

```
Unity.exe -batchmode -quit -nographics \
  -projectPath C:\Unity\Workspace\CrimeScene\.claude\worktrees\s3-verify-64c8d3 \
  -logFile  C:\Unity\Workspace\CrimeScene\.claude\worktrees\s3-verify-64c8d3\s3_compile.log
```

| 항목 | 결과 |
|---|---|
| `grep -c "error CS" s3_compile.log` | **0** |
| `grep -c "warning CS" s3_compile.log` | **0** |
| 종료 코드 | **0** (`Exiting batchmode successfully now!`, 로그 22478행) |
| `Library/ScriptAssemblies/Assembly-CSharp.dll` | 생성됨 (115,712 bytes) |

DLL 안에 새 멤버가 실제로 들어갔는지 바이트 검색으로 재확인 — 전부 존재:
`BeginSession`, `BeginSessionRoutine`, `HandleChatRejected`, `ApplyInputLock`, `ApplySessionCounters`, `ParseApiError`, `UpdateSessionInfo`, `SetInputLocked`, `ShowNotice`, `HasNoticeTarget`, `InterrogationStateResponse`, `ApiErrorResponse`, `evidenceRejected`, `questions_left`, `sessionInfoText`, `noticeText`, `sendButton`.

**S2 가 보고한 0/0 을 독립적으로 재현했다.**

부수 확인: 컴파일 뒤 이 워크트리에도 `.vscode/settings.json` 과 `ProjectSettings/ShaderGraphSettings.asset` 이 수정된 채 남는다. **Unity 배치모드가 만드는 부산물이지 S2 의 편집이 아니다** (S2 보고서 8장 인계 정보의 서술이 맞다). 통합 시 가져가지 않는다.

---

## 2. 명세 준수 판정

### 2-1. 4-1 응답 DTO — **준수**

`ChatManager.cs:203~210` 의 `ServerResponse` 에 명세가 지정한 8개 필드가 이름·타입까지 그대로 들어갔다: `questions_left`, `evidence_left`, `session_active`, `evidenceRejected`, `rejectReason`, `pressure`, `evidenceDelta`, `leaked`. `InterrogationStateResponse`(`:237`)·`ApiErrorResponse`(`:254`) 도 명세 코드 블록과 필드가 일치하며 `private class` + `[System.Serializable]` 이다.

서버 응답과 대조 확인:

| 확인 | 결과 |
|---|---|
| `/api/chat` 성공 응답이 `questions_left`·`evidence_left` 를 항상 포함하는가 | **포함한다** (`Server/index.js:288~289`). 누락 시 `JsonUtility` 가 0 을 넣어 **첫 질문 만에 오잠금**이 났을 텐데, 그 위험은 없다 |
| `evidenceRejected` 응답도 두 값을 포함하는가 | **포함한다** (`Server/index.js:213~214`) |
| 409 본문에 `code` 가 오는가 | **온다**. 전역 에러 핸들러가 `{success,code,message,...extra}` 로 내려준다 (`Server/index.js:451~465`) |
| `start` 의 이어받기 응답이 `success:true` 인가 | **그렇다** (`Server/index.js:127`, `{success:true, resumed:true, ...summarizeState}`). `BeginSessionRoutine` 의 `!data.success` 조기 반환에 걸리지 않는다 |

### 2-2. 4-3 세션 소진 시 입력 잠금 — **준수**

`ChatManager.cs:718~731`. 409 를 받으면 `NO_SESSIONS_LEFT` 여부와 무관하게 UI 를 닫지 않고 `ApplyInputLock(true, …)` 만 한다. 문구는 `NoSessionsMessage = "이 용의자는 더 이상 심문할 수 없습니다."`(`:39`) 로 **명세 문자열과 정확히 일치**한다. 이 경로에서 말풍선을 만드는 코드는 없다(명세 세 번째 요구 충족).

`Inter_UI.SetInputLocked`(`Inter_UI.cs:168~200`) 가 `chatInputField.interactable`·`sendButton.interactable` 을 함께 내린다.

### 2-3. 4-5 `/api/chat` 409 분기 — **준수**

`ChatManager.cs:478~482` 가 실패 분기를 `responseCode == 409` / 그 외로 정확히 갈랐다. `HandleChatRejected`(`:747~773`):

- `code == "NO_QUESTIONS_LEFT"` → `ApplySessionCounters(…, 0, …)` + `ShowGuidance(bubble, NoQuestionsMessage, true)` → 안내 + 잠금 ✔
- 그 외 코드 → 서버 `message` 를 그대로 안내 ✔
- 그 외 상태 코드 → 기존 `NetworkErrorMessage` 유지 ✔ (`:484~493`)
- 안내 문구를 `AppendHistory` 로 기록하는 경로 없음 — `ChatManager.cs:640~880` 전 구간에 `AppendHistory` 호출 0건 ✔

### 2-4. 4-6 증거 거절 — **준수** (세부는 5-1)

`ChatManager.cs:528~548`. `HandleServerResponse` 의 **맨 앞**에서 분기하므로 `replyText`·`emotionTag` 처리·`UpdateBPM`·감정 애니메이션·`AppendHistory` 를 전부 건너뛴다. 문구 분기는 `rejectReason == "ITEM_ALREADY_USED"` → `"이미 제시한 증거입니다."`, 그 외 → `"지금은 증거를 더 제시할 수 없습니다."` 로 **명세 문자열과 일치**한다.

### 2-5. 4-7 `Inter_UI` 표시 — **준수** (조건 C1·C2 전제)

`UpdateSessionInfo(int, int)`·`SetInputLocked(bool, string)` 의 시그니처가 명세와 동일하다(`Inter_UI.cs:152`, `:168`). `sessionInfoText`·`noticeText`·`sendButton`·`noticeDuration` 네 개를 `[SerializeField] private` 로 추가해 규약 6-5 를 지켰다. `SetupInterrogationUI` 가 심문을 새로 열 때 `SetInputLocked(false,"")` + `UpdateSessionInfo(-1,-1)` 로 잠금·표시를 초기화한다(`Inter_UI.cs:93~94`) — 명세 마지막 요구 충족.

### 2-6. 4-2 세션 시작 호출 지점 — **준수**

`Inter_Manager.CheckAndOpenInterrogationUI` 안, `SetupInterrogationUI(10f)` 직후·`OnInterrogationStarted` 직전(`Inter_Manager.cs:460`). `SetCurrentSuspect` 에는 넣지 않아 명세가 경고한 "같은 ID 조기 반환" 함정을 피했다. `CheckAndOpenInterrogationUI` 의 호출자는 `SetSuspectArrived` 하나뿐이라(`:436`) 착석당 1회만 발화한다.

---

## 3. 항목별 상세 검증

### 3-1. (검증 3) `/api/interrogation/end` 미호출 — **확인**

`Assets/Jeong/Scripts/` 전체에서 `interrogation/end` 문자열은 **`ChatManager.cs:639` 의 XML 주석 한 줄뿐**이고 실행 코드에는 없다. `EndSession` 류 메서드도 없다. `Inter_Manager.EndInterrogation()` 은 종전대로 UI 정리·퇴장만 한다. **세션 낭비 위험 없음.**

### 3-2. (검증 4) 409 본문 파싱의 안전성 — **확인, 단서 1건**

`ParseApiError`(`ChatManager.cs:775~791`)가 `JsonUtility.FromJson` 을 `try/catch (System.Exception)` 으로 감싸고, 예외·빈 본문·`code` 누락 시 `null` 을 돌려준다. 호출부 `HandleChatRejected:754~760` 은 `error == null` 이면 기존 `NetworkErrorMessage` 로 떨어진다 — **명세 4-5 의 "파싱 실패 시 기존 문구" 요구를 그대로 만족한다.**

단서: `code` 가 빈 문자열이면 `message` 가 있어도 `null` 로 취급돼 서버 문구 대신 통신 에러 문구가 뜬다. 현재 서버는 `ApiError` 에 항상 `code` 를 채우므로(`index.js:456`) 실제로는 걸리지 않는다. 고칠 필요 없음.

### 3-3. (검증 5) 증거 거절 경로 3요건 — **전부 확인**

| 요건 | 결과 | 근거 |
|---|---|---|
| 말풍선을 만들지 않는다 | ✔ (C1 충족 시) | `ShowGuidance(…, lockInput:false)` → `HasNoticeTarget` 이면 `ShowNotice` + `DestroyBubble`(`:816~848`). **`noticeText` 미연결이면 `ShowOrUpdateAiBubble` 로 대체돼 안내가 AI 말풍선 자리에 뜬다 → C1 이 필요한 이유** |
| 첨부를 해제한다 | ✔ | `ClearSelectedItem()` (`:535`) |
| 남은 질문 표시를 줄이지 않는다 | ✔ | `ApplySessionCounters(…, data.questions_left, data.evidence_left)`(`:534`) 로 **서버 값을 그대로** 넣는다. 서버는 거절 시 `state.questions_left` 를 감소 없이 반환한다(`index.js:213`). 클라이언트가 임의로 빼는 코드 없음 — 명세 2장 규칙 3 충족 |
| 잠금이 걸리지 않는다 | ✔ | 거절 분기가 `:547` 에서 `return` 하므로 `:581` 의 `questions_left <= 0` 잠금 판정에 도달하지 않는다 |

### 3-4. (검증 8) 코루틴·상태 누수 — **치명 누수 없음, 관찰 3건은 7장**

| 검사 | 결과 |
|---|---|
| `isProcessing` 이 true 로 남는 경로 | **없다.** `SendRequestWithHumanDelay` 의 응답 처리 전체가 `try { … } finally { pendingBubble 정리; request.Dispose(); isProcessing = false; }` 안에 있다. 새로 추가된 409 분기도 이 `try` 안이다 |
| `beginSessionRoutine` 핸들이 남는 경로 | 정상 경로에서는 없다. `finally` 에서 `request.Dispose()` 와 함께 `null` 로 되돌린다. `yield break` 도 `finally` 를 통과한다. 다만 in-flight 중 재착석은 7장 D1 |
| 코루틴 중복 실행 | `BeginSession` 이 `beginSessionRoutine != null` 로 막는다(`:648`). `CheckAndOpenInterrogationUI` 자체가 착석당 1회 |
| `Inter_UI.noticeRoutine` | `StopNoticeRoutine()` 이 `HideUI`(`:119`)·`OnDisable`(`:142`)·`SetInputLocked`(`:187`)·`ShowNotice`(`:210`) 네 군데에서 정리한다. **`StopCoroutine(핸들)` 방식**이라 규약 6-5 준수 |
| 중복 세션 소비 위험 | 없다. `SuspectManager` 의 `/api/suspects/interrogate` 와 `BeginSession` 의 `/api/interrogation/start` 는 **같은 핸들러**이고(`index.js:388`), 활성 세션이 있으면 `resumed:true` 로 이어 간다(`index.js:126`) — 명세 4-2 의 설계대로다 |

`InputFieldEnterSubmit` 우회 대비도 **실제로 필요한 방어였다**: `Assets/Jiho/Scripts/InputFieldEnterSubmit.cs` 가 `sendButton.onClick.Invoke()` 를 직접 부르므로 버튼 `interactable` 을 보지 않는다. `OnClickSend` 맨 앞의 `inputLocked` 가드(`ChatManager.cs:319~324`)가 이 경로를 막는다. **채택 근거로 기록해 둔다.**

### 3-5. (검증 6) 편집 범위 — **위반 0**

```
$ git diff --name-only main...claude/sharp-visvesvaraya-64c8d3
Assets/Jeong/Scripts/ChatManager.cs
Assets/Jeong/Scripts/Inter_Manager.cs
Assets/Jeong/Scripts/Inter_UI.cs
Docs/Reviews/2026-09-16_S2_InterrogationClientV2.md
```

`Assets/Jeong/Scripts/` 와 `Docs/Reviews/` 밖 변경 **0건**. `.unity`·`.prefab`·`.meta`·`Server/`·팀원 폴더·`Packages/`·`ProjectSettings/` 전부 무변경. 합계 4 files / +767 / −3.

### 3-6. (검증 7) 코딩 규약 (`CLAUDE.md` 6-5) — **위반 0**

| 규약 | 결과 |
|---|---|
| 새 코드에 이모지 주석 없음 | ✔ 추가된 767줄 전체를 문자 코드로 스캔해 이모지 0건. (기존 파일의 이모지 주석은 그대로 둬 diff 를 부풀리지 않았다 — 옳은 판단) |
| 코루틴 중지는 핸들 방식 | ✔ 새 `StopCoroutine` 은 `StopCoroutine(noticeRoutine)` 하나뿐. 문자열 방식 없음 |
| 서버 DTO 는 `[System.Serializable] class` + snake_case | ✔ `questions_left`·`evidence_left`·`session_active`·`suspect_id`·`sessions_used`·`sessions_left`. 서버가 camelCase 로 주는 키(`evidenceRejected`·`rejectReason`·`evidenceDelta`)는 **서버 JSON 키와 동일하게** camelCase 로 뒀다 — 규약이 요구하는 "서버 키와 동일" 을 지킨 것이므로 맞다 |
| 새 필드는 `[SerializeField] private` 우선 | ✔ `Inter_UI` 4개 전부 `[SerializeField] private`. 예외는 `Inter_Manager.chatManager` 의 `public` 인데, **같은 파일의 기존 인스펙터 필드가 전부 `public`** 이라 "기존 파일 수정 시 파일 관례를 따른다" 단서에 해당한다. 허용 |
| 네임스페이스 없음 / 전역 | ✔ |
| 한국어 주석 | ✔ |
| `serverBaseUrl` 은 `[SerializeField] string` | ✔ 기존 필드를 재사용하고 새 엔드포인트만 `const` 로 추가. 남의 스크립트 주소는 건드리지 않았다 |

---

## 4. 명세와 다르게 간 2건 — 의견 (결정은 브레인)

### (a) 세션을 열 ID 를 `ChatManager.currentSuspectId` 로 고른 것 — **근거 타당. 채택 권고**

명세 4-2 는 "`SuspectEntrance.SuspectId` 를 쓰고, 비어 있으면 `currentSuspectId` 로 대체" 이고, 구현은 "두 값이 다르면 `currentSuspectId` 를 쓰고 경고" 다(`Inter_Manager.cs:471~499`).

근거를 직접 검증했다.

1. **`/api/chat` 이 실제로 보내는 값이 `currentSuspectId` 다.** `ChatManager.OnClickSend` 가 `payload.suspect_id = currentSuspectId` 로 채운다(`ChatManager.cs:363`). 다른 ID 로 세션을 열면 채팅은 그대로 409 로 튕겨 **고치려던 증상이 그대로 남는다.** 이 논리는 맞다.
2. **명세가 말한 "비어 있으면" 분기는 실제로 걸리지 않는다.** `SuspectEntrance.SuspectId` 는 인스펙터 `suspectId` 가 비면 `gameObject.name` 을 돌려주므로 빈 문자열이 되지 않는다. S2 의 지적이 맞다.
3. 두 값이 일치하는 정상 구성에서는 명세와 동작이 같고, 어긋난 구성에서만 갈린다. 게다가 갈릴 때 **경고 로그를 남겨 원인을 드러낸다** — 조용히 다른 세션을 소비하는 것보다 낫다.

한 줄 요약: **명세 4-2 의 문구가 `SuspectEntrance` 의 실제 동작을 잘못 가정했고, 구현이 그걸 바로잡았다.** 명세 쪽을 구현에 맞춰 정정하기를 권고한다.

### (b) 질문 소진 잠금을 8번째 응답 직후로 당긴 것 — **채택 권고**

`ChatManager.cs:578~584`. 서버가 준 `questions_left <= 0` 을 보고 잠근다.

- 명세 2장 규칙 3("서버가 준 `questions_left` 를 그대로 쓴다")과 **정합적**이다. 서버는 8번째 응답에서 이미 `questions_left:0` + `session_active:false` 를 내려준다(`index.js:270`, `:288~290`). 클라이언트가 세는 게 아니라 서버 값을 읽고 반응하는 것이다.
- 9번째 시도 경로도 **그대로 살아 있다**(`HandleChatRejected` 의 `NO_QUESTIONS_LEFT`). `BeginSession` 실패나 다른 경로로 세션이 닫힌 경우의 안전망이다. 즉 제거가 아니라 **선행 추가**다.
- Gemini 호출 전에 걸러지므로 서버 부하·대기 시간 모두 줄어든다.

단, 명세 8장 시나리오 3 의 문구("9번째에 안내가 뜬다")는 그대로 두면 통합 세션이 실패로 오판한다. **시나리오 3 을 "8번째 답변 직후 입력이 잠기고 사유가 표시된다" 로 정정**하기를 권고한다.

**다만 (b) 에는 조건 C1 이 붙는다.** 이 잠금은 `ApplyInputLock` 만 부르고 `ShowGuidance` 를 거치지 않으므로, `noticeText` 가 비어 있으면 **화면에 아무 안내 없이 입력만 잠긴다.** 플레이어는 전송을 한 번 더 눌러야(그때 `OnClickSend:319` 가드가 말풍선으로 사유를 띄운다) 이유를 안다. `noticeText` 를 연결하면 `SetInputLocked(true, "이 세션의 질문을 모두 사용했습니다.")` 가 즉시 사유를 표시한다.

---

## 5. S2 보고서의 사실 오류 — 에디터로 직접 확인

**확인 방법(추정 아님).** Unity MCP 로 `CrimeScene@8d79f934fce3cecd` 인스턴스에 붙어, 열려 있는 `Assets/Main/Main_Scene.unity`(`main` 브랜치 상태)에서 `find_gameobjects` 를 `search_method: by_component`, `include_inactive: true` 로 조회했다.

### 5-1. 틀린 문장 — 정확한 지목

| 보고서 위치 | 틀린 서술 | 에디터 조회 결과 |
|---|---|---|
| **5-1 마지막 문단 (156~158행)** | "단, 1번은 `SuspectManager` 가 씬에 있을 때만 성립한다. **Main_Scene 에는 없다 (5-2).** 그 씬에서는 `/api/suspects/interrogate` 를 부르는 코드가 없어 세션이 아예 열리지 않고, 첫 질문부터 409 가 난다." | **틀렸다.** `SuspectManager` 컴포넌트 1개 존재. GameObject 경로 **`GameManager/SuspectManager`** (instanceID −1296, `activeInHierarchy: true`) |
| **5-2 제목 (160행)** | "Main_Scene 에 용의자 선택·트리거가 **없다**" | **틀렸다.** 선택(`SuspectManager`)·트리거(`Inter_Trigger`) 둘 다 있다 |
| **5-2 표 (168행)** | `SuspectManager` … **0** | 실제 **1** (`GameManager/SuspectManager`) |
| **5-2 표 (169행)** | `Inter_Trigger` … **0** | 실제 **1** (`InterragationRoom/INTERACTION/Player_Chair/InterrogationTrigger`, instanceID 32142) |
| **5-2 표 (170행)** | `ItemInventoryManager` / `ItemSlot` … **0** | 실제 **1 / 23** (`GameManager/ItemInventoryManager`, instanceID −3300) |
| **5-2 본문 (176행)** | "`SetCurrentSuspect` 를 부르는 코드가 없어 `currentSuspectId` 가 초기값 `"beautiful"` 로 고정된다" | **틀렸다.** `SuspectManager` 가 씬에 있으므로 심문 버튼이 `SetCurrentSuspect` 를 부른다 |
| **5-2 본문 (177행)** | "명세 8장 시나리오 1·2·4·5 는 지호의 선택 UI 가 씬에 올라오기 전에는 Main_Scene 에서 그대로 수행할 수 없다" | **틀렸다.** 선택 UI 가 이미 있으므로 **전부 수행 가능하다** |
| **5-2 본문 (178행)** | "심문 진입(`Inter_Trigger`)도 씬에 없으므로 `StartInterrogation` 을 부를 경로를 따로 마련해야 한다" | **틀렸다.** 트리거가 있다 |
| **6장 표 (188·189행)** | 시나리오 1·2 비고 "씬에 선택 UI 없음 (5-2)" / "선택 UI 없음" | **틀렸다.** 근거만 틀렸고 "Play Mode 필요 → 워크트리에서 불가" 라는 결론 자체는 맞다 |

**원인.** `CLAUDE.md` 6-2 의 ⚠ 함정 그대로다. 프리팹 인스턴스는 씬 파일에 **프리팹 guid + 덮어쓰기**만 저장하므로, 씬 텍스트에서 스크립트 `.cs.meta` 의 guid 를 세면 프리팹 안 컴포넌트가 0 으로 나온다. S2 는 이 방식으로 세어 0 을 얻었다. 2026-09-15·16 에 이어 **같은 함정에 걸린 세 번째 사례**다.

### 5-2. 통합 세션 권고

1. **S2 보고서 5-1 마지막 문단(156~158행)과 5-2 절 전체를 무시한다.** 거기서 파생된 "씬 미연결 항목 판단" 작업은 **불필요하다.** (S2 보고서 8장 "다음 단계 2. 통합 — 5-2 의 씬 미연결 항목 판단" 도 함께 무효)
2. 다만 **5-2 본문 176행이 짚은 위험 자체**는 남는다: 만약 어떤 경로로든 `SetCurrentSuspect` 가 불리지 않으면 `currentSuspectId` 가 `"beautiful"` 로 고정된다. 4장 (a) 의 ID 선택 규칙이 이 경우를 덮으므로 **채택 근거로는 여전히 유효**하다.
3. **보고서 파일은 이 세션이 고치지 않았다** (다른 세션의 워크트리 산출물). 통합 세션이 브랜치를 가져올 때 해당 절에 정정 주석을 넣거나, 브레인이 별도 정정 문서를 남기는 편이 좋다.
4. S2 보고서 1장의 `git diff --stat` 은 **3 files / +537** 로 적혀 있는데, 보고서 자신을 커밋한 뒤의 실제 값은 **4 files / +767 / −3** 이다. 오류는 아니지만 PR 본문에는 실제 값을 쓴다.

### 5-3. 부수 확인 (브레인 요청)

| 컴포넌트 | Main_Scene 존재 | 경로 |
|---|---|---|
| `SuspectManager` | **1** | `GameManager/SuspectManager` |
| `ItemInventoryManager` | **1** | `GameManager/ItemInventoryManager` |
| `NotebookManager` | **1** | instanceID 30702 |
| `NotebookToggle` | **1** | instanceID 30702 (같은 오브젝트) |
| `Inter_Trigger` | **1** | `InterragationRoom/INTERACTION/Player_Chair/InterrogationTrigger` |
| `Inter_UI` | **1** | `InterUI` |
| `ItemSlot` | **23** | — |

**브레인의 프리팹 guid 28회 추정은 결론이 맞았다.** 에디터 조회로 정본 확인됨.

**`main` 기준 콘솔 베이스라인** (통합 후 비교용): **에러 0건 · 경고 0건.** 전체 로그 4건은 전부 MCP 기동 메시지(`Server ready on http://127.0.0.1:8080` 등)다. Play Mode 는 진입하지 않았다.

---

## 6. 인스펙터 연결 — 검토 의견 (통합 세션용)

에디터에서 `InterUI` 하위를 직접 읽어 **구체적 경로**를 확정했다. S2 보고서 3장에 아래를 덮어쓴다.

### 6-1. `Inter_UI` — 오브젝트 `InterUI` (instanceID 31694)

| 필드 | 연결 대상 | 판정 |
|---|---|---|
| `sendButton` | **`InterUI/InterPanel/Scroll View/InputArea/SendButton`** (instanceID 29698, `Button` 보유) — 새로 만들 필요 없음 | **연결 권장.** 미연결이어도 `ChatManager.OnClickSend` 가드가 전송을 막지만, 버튼이 회색이 되지 않아 잠금이 눈에 보이지 않는다 |
| `noticeText` | **새 `TMP_Text` 를 만든다.** 위치는 `InterUI/InterPanel/Scroll View/InputArea` 바로 위(입력창 위) 권장. 이름 예: `SessionNoticeText` | **필수 (조건 C1).** ⚠ **기존 `InterUI/InterPanel/NoticeBox/Text (TMP)`(instanceID 31546) 에 연결하면 안 된다 — 조건 C2** |
| `sessionInfoText` | **새 `TMP_Text`.** `InterUI/InterPanel/BpmPanel`(instanceID 31454) 옆. 이름 예: `SessionInfoText`. "남은 질문 8 · 남은 증거 2" 가 들어간다 | 선택 (미연결이어도 동작에 영향 없음). 다만 명세 4-7 이 요구한 표시이므로 연결 권장 |
| `noticeDuration` | 기본값 `4` 유지 | 그대로 |

**조건 C2 의 근거 (에디터 확인).** `ItemInventoryManager`(instanceID −3300) 의 인스펙터가 이렇게 잡혀 있다.

```
noticeBoxObject : NoticeBox        (instanceID 30756)
noticeText      : Text (TMP)       (instanceID 31552 — GameObject 31546 의 TMP 컴포넌트)
```

즉 `InterUI/InterPanel/NoticeBox` 는 **지호 코드가 이미 소유**한다(`ItemInventoryManager.cs:29~30`, `ShowNotice`/`HideNotice` 가 박스를 켜고 끈다). 여기에 `Inter_UI.noticeText` 를 겹쳐 연결하면

- 아이템 선택 안내와 심문 안내가 같은 텍스트를 서로 덮어쓰고,
- `ItemInventoryManager.HideNotice()` 가 `NoticeBox` 를 `SetActive(false)` 하면 잠금 사유까지 사라지며,
- 반대로 `Inter_UI.ClearNotice()` 는 **자식 Text 만** 끄므로 `NoticeBox` 배경 이미지가 빈 채로 남는다.

새 오브젝트에는 배경 `Image` 를 두지 않거나, 두려면 `Inter_UI.ClearNotice()` 가 끄는 대상(= `noticeText` 가 붙은 GameObject)에 직접 붙인다.

### 6-2. `Inter_Manager` — 오브젝트 `InterrogationManager` (instanceID 30290)

| 필드 | 연결 대상 | 판정 |
|---|---|---|
| `chatManager` | `ChatManager` 컴포넌트가 붙은 오브젝트 (instanceID 31010) | **명시 연결 권장.** 비어 있으면 `FindObjectOfType` 으로 찾지만, 명시가 관례(6-5)에 맞고 실패 로그를 피한다 |

### 6-3. 그대로 두는 기존 연결 (에디터에서 확인함)

`mainPanel`=`InterPanel`, `bpmPanel`=`BpmPanel`, `bpmIcon`=`Image`, `bpmText`=`BpmPanel/…/Text (TMP)`, `chatInputField`=`UserInputField`(`InterUI/InterPanel/Scroll View/InputArea/UserInputField`), `interrogationManager`=`InterrogationManager`, `resetTensionButton`=`ResetTensionButton` — 전부 연결돼 있다.

`chatInputField` 가 연결돼 있으므로 **`sendButton` 을 못 넣더라도 입력창 잠금은 동작한다** (S2 보고서 87행의 서술이 맞다).

### 6-4. 확인만 필요한 기존 값

씬의 `SuspectEntrance` 5개 인스펙터 `suspectId` 가 서버 ID(`beautiful`/`director`/`reporter`/`screening`/`swan`)로 채워져 있는지 확인한다. 비면 `SuspectId` 가 모델 오브젝트 이름(`dancer` 등)을 돌려주고 `Inter_Manager.cs:489` 의 경고가 뜬다 — 동작은 하지만(4장 (a) 의 ID 선택이 덮는다) 로그가 시끄럽다.

---

## 7. 관찰 사항 — 조건 아님, 브레인 판단

### D1. 세션 시작 요청이 떠 있는 동안 다른 용의자가 착석하면 그 세션이 안 열린다

`ChatManager.cs:648~652` 의 중복 방지 가드는 **대상 ID 를 보지 않는다.**

> 용의자 A 착석 → `BeginSession("A")` 요청 진행 중(타임아웃 10초) → 플레이어가 닫고 B 선택 → B 착석 → `BeginSession("B")` 가 `beginSessionRoutine != null` 로 **조기 반환** → B 세션 미개설 → B 에게 첫 질문 → 409 → "더 물어볼 수 없습니다." + 잠금

서버가 건강하면 창(窓)이 1초 미만이라 실제로 만나기 어렵다. 심문을 닫고 다시 열면 `BeginSession` 이 다시 돌아 **복구된다.** 다만 문구가 사실과 다르다(질문을 다 쓴 게 아니다).

권고: 가드를 `beginSessionRoutine != null && pendingSessionId == suspectId` 로 좁히거나, 다른 ID 면 기존 코루틴을 `StopCoroutine(핸들)` 로 끊고 다시 시작한다. **이번 라운드에 필수는 아니다.**

### D2. 심문을 다시 열 때 서버 응답 전까지 입력이 잠깐 열려 있다

`Inter_UI.SetupInterrogationUI` 가 `SetInputLocked(false,"")` 로 먼저 풀고(`Inter_UI.cs:93`), 잠글지 여부는 `BeginSession` 응답이 와야 정해진다. 그 사이(네트워크 왕복) 세션을 다 쓴 용의자에게도 입력창이 활성이다. 전송하면 `/api/chat` 409 → 안내 + 잠금으로 **안전하게 수습된다.** 표시상의 깜빡임이다.

### D3. 증거 거절 시 `ClearSelectedItem()` 이 이미 해제된 첨부를 한 번 더 지운다

`OnClickSend` 는 전송 직후 이미 `ClearSelectedItem()` 을 부른다(`ChatManager.cs:374`). 따라서 거절 응답이 올 때의 `ClearSelectedItem()`(`:535`)은 보통 무해하지만, **응답을 기다리는 동안 플레이어가 다음 증거를 첨부해 뒀다면 그 첨부가 지워진다.** 명세 4-6 이 명시적으로 요구한 동작이므로 구현은 명세를 따른 것이 맞다. 관찰만 남긴다.

---

## 8. 명세 8장 시나리오 — 워크트리 확인 가능 여부

워크트리에는 Unity 에디터가 없다. 에디터가 열고 있는 프로젝트는 **메인 작업 트리**이고 현재 `main` 브랜치라 S2 코드가 없으며, 메인 트리를 다른 브랜치로 바꾸는 것은 통합 세션의 일(`CLAUDE.md` 6-6)이다. **따라서 이 세션은 Play Mode 검증을 하지 않았다.**

| # | 시나리오 | S3 결과 | 통합 세션에 넘김 |
|---|---|---|---|
| 1 | 질문 1회 → 정상 응답, 남은 질문 7 표시 | **불가** (Play Mode) | **필요.** `sessionInfoText` 연결 후 표시 확인 |
| 2 | 진범(`beautiful`) 첫 선택에도 동작 | **코드상 통과** — `SetCurrentSuspect` 를 거치지 않는 경로라 조기 반환 함정을 피했다(2-6) | 권장 (회귀 확인) |
| 3 | 질문 8회 소진 → 안내 + 잠금, 통신 에러 문구 아님 | **불가** (Play Mode) | **필수 — 이 작업의 핵심.** 단, **판정 기준을 바꿔야 한다**: "9번째 시도에서" 가 아니라 **"8번째 답변 직후 입력이 잠기고 사유가 표시된다"** (4장 (b)) |
| 4 | 닫고 다시 고르면 이어받기 / 2회차 시작 | **불가** (서버 상태 의존) | **필요** |
| 5 | 세션 2회 소진 후 재선택 → 잠금 | **불가** (Play Mode) | **필요** |
| 6 | 같은 증거 재제출 → 안내, 질문 수 유지 | **불가** (Play Mode) | **필요** |
| 7 | 콘솔 에러 0건 | **부분 통과** — 배치모드 `error CS` 0 / `warning CS` 0. `main` 런타임 베이스라인도 에러 0·경고 0(5-3) | **필요** (통합 후 런타임 콘솔을 베이스라인과 비교) |

**서버 초기화 주의.** `POST /api/reset-tension` 은 `suspect_id` 가 **필수**다(`index.js:357~358`, 빈 값 400). 전체 초기화 API 는 없으므로 `beautiful`·`director`·`reporter`·`screening`·`swan` 5명에게 각각 보낸다. 명세 8장 서두가 이미 이렇게 적혀 있다(S2 보고서 6장 마지막 줄이 "명세 정정 필요" 라고 했으나, **현재 명세판에는 이미 반영돼 있다**). 초기화하면 **지목 기록도 함께 지워진다**(`lib/state.js:188`).

---

## 9. 통합 세션에 넘기는 것 — 요약

1. **브랜치 `claude/sharp-visvesvaraya-64c8d3` 를 푸시하고 PR 을 만든다.** S2·S3 모두 훅 G7 로 푸시가 막힌다. 통합 명세(`Docs/Specs/Integration_*.md`)에 `- 대상 브랜치: claude/sharp-visvesvaraya-64c8d3` 을 적는다.
2. **인스펙터 연결** — 6장. `TMP_Text` 2개 신설(`SessionNoticeText` 필수, `SessionInfoText` 권장), `sendButton`·`chatManager` 연결. **`NoticeBox` 재사용 금지(C2).**
3. **Play Mode 시나리오 1·3·4·5·6·7** — 8장. 시나리오 3 의 판정 기준 변경에 유의.
4. **S2 보고서 5-1 마지막 문단·5-2 절 무시** — 5장. 거기서 파생된 "씬 미연결 판단" 작업은 불필요.
5. **가져가지 말 것** — `.vscode/settings.json`, `ProjectSettings/ShaderGraphSettings.asset` (배치모드 부산물). 로컬 브랜치 `feat/interrogation-client-v2`(커밋 없음) 정리.
6. **콘솔 비교 기준** — 통합 전 `main` 기준 에러 0 · 경고 0.

## 10. 브레인에 넘기는 것

1. **4장 (a)·(b) 채택 여부** — 둘 다 채택 권고. 채택하면 **명세 4-2 의 "비어 있으면" 문구**와 **8장 시나리오 3 의 "9번째에"** 를 정정해야 한다.
2. **조건 C1 을 명세 4-7 에 못박을지** — `noticeText` 미연결 시 명세 2장 규칙 4 를 어기므로, 명세에 "필수 연결" 로 올리기를 권고.
3. **D1~D3** (7장) 의 후속 처리 여부.
4. **S2 보고서 5-2 정정 방식** — 이 세션은 남의 워크트리 산출물이라 고치지 않았다.
5. **`chat_count` 의미 정리** (S2 보고서 5-1 표는 사실관계가 맞다. 지호와 합의할 사안).

---

## 부록: 검증 방법

- 코드: `git diff main...claude/sharp-visvesvaraya-64c8d3`, 파일 원문은 `git show <브랜치>:<경로>`
- 컴파일: 새 detached 워크트리 `.claude/worktrees/s3-verify-64c8d3` 에서 배치모드. 로그 `s3_compile.log`
- 씬: Unity MCP `set_active_instance CrimeScene@8d79f934fce3cecd` → `find_gameobjects(by_component, include_inactive)` + `mcpforunity://scene/gameobject/{id}[/components]`. **씬은 읽기만 했고 수정하지 않았다.**
- 서버 대조: `Server/index.js` (`main` 기준) 읽기
- 코드는 한 줄도 고치지 않았다.
