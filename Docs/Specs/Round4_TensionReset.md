# 명세: 라운드 4 — 긴장도(심박수) 초기화 디버그 버튼 (Round4_TensionReset)

- 작성: `[브레인] CrimeScene` 세션, 2026-09-11
- 상태: **확정.** 사용자 지시 "제안값대로 진행" (2026-09-11). 아래 세 결정은 확정값이며 ⚠ 는 없다.
  1. 초기화 범위: **현재 심문 중인 용의자만** (`currentSuspectId`).
  2. **로컬 대화 기록도 함께 삭제** (말풍선·기록·`caseResolved` 발행 플래그).
  3. **디버그 전용.** 에디터와 Development Build 에서만 버튼이 보이고 동작한다. 정식 기획 여부는 팀 결정 (`100_game_design.md` 5장 ⚠ 항목).
- 근거: 서버 `POST /api/reset-tension` 은 있으나 클라이언트 호출부가 없다 (`206_server.md` 2장 ⚠). 서버 긴장도는 프로세스 재시작 전까지 남아 Play Mode 검증 때마다 이전 상태에 끌려간다 (라운드 2·3 통합 보고서).
- 범위: **`Assets/Jeong/Scripts/ChatManager.cs`, `Inter_UI.cs` 두 파일만.** 씬 버튼 배치와 인스펙터 연결은 통합 세션 (4장). 다른 폴더·서버는 수정하지 않는다.
- 기준 코드: origin/main `41f2deb` (PR #62·#63 머지 후).
- 공통 규칙은 `C:\Unity\Workspace\CrimeScene\CLAUDE.md`.

---

## 1. 현재 상태 (41f2deb 기준, 사실)

- 서버 `POST /api/reset-tension` (`Server/index.js:330`): 요청 `{suspect_id}`. 별칭 표로 정규화해 해당 용의자의 `suspectTensions` 를 10 으로, 인메모리 로그를 비운다. **`suspect_id` 가 비어 있거나 미등록이면 전체 용의자를 초기화한다.** 응답 `{success:true, message:"Tension reset to 10", tensions:{...}}` (`tensions` 는 객체라 `JsonUtility` 로 파싱하지 않는다).
- 서버 긴장도는 인메모리·전 클라이언트 공유다. 초기화는 같은 서버를 보는 모든 테스터에게 반영된다 (디버그 용도로 허용).
- `ChatManager`: `serverBaseUrl`(`[SerializeField]`), `ChatEndpoint` 상수, `UnityWebRequest` POST + `JsonUtility` 패턴, `isProcessing` 중복 전송 가드, `ClearHistory(string)`(기록 + `resolvedSuspects` 삭제), `ResetConversation()`(말풍선 제거 + 첨부 해제 + 대기 말풍선 정리), 이벤트 3종, `interrogationUI` 참조.
- `Inter_UI`: `mainPanel`, `bpmPanel`, `UpdateBPM(int)`, `OnClickClose()`(닫기 버튼 OnClick 에 연결됨), `interrogationManager` 참조. `ChatManager` 참조는 없다.
- `Main_Scene` `InterPanel` 아래 `CloseButton`, `SendButton`, `UserInputField` 가 있다.

---

## 2. 요구 동작

1. 심문 패널에 **"긴장도 초기화" 버튼**이 있다. 누르면 현재 용의자의 서버 긴장도가 10 으로 돌아가고, 화면 말풍선과 로컬 기록이 비워지며, BPM 표시가 긴장도 10 값(65~75)으로 갱신된다.
2. 에디터·Development Build 에서만 보인다. 릴리스 빌드에서는 버튼 오브젝트가 비활성이고, 만약 호출되더라도 아무것도 하지 않는다.
3. 채팅 응답을 기다리는 중(`isProcessing`)에는 초기화를 거부하고 로그만 남긴다 (늦게 온 응답이 옛 긴장도로 BPM 을 덮는 것을 막는다).
4. 서버 실패(비 2xx, 네트워크) 시 로컬 상태를 바꾸지 않고 경고 로그 1줄.
5. `currentSuspectId` 가 비어 있으면 요청을 보내지 않는다 (서버가 전체 초기화로 해석하므로).

---

## 3. 인터페이스 (확정)

### 3-1. `ChatManager`

```csharp
private const string ResetTensionEndpoint = "/api/reset-tension";
private const int DefaultTension = 10;

// (suspect_id). 서버 초기화 성공 후 로컬 정리까지 끝난 뒤 발행.
public event System.Action<string> OnTensionReset;

// 현재 용의자의 서버 긴장도를 10 으로 초기화하고 로컬 대화를 비운다. 디버그 전용.
// 릴리스 빌드에서는 경고 로그만 남기고 반환. isProcessing 이거나 이미 초기화 중이면 로그만 남기고 반환.
public void ResetTension();

// 서버 응답 DTO
[System.Serializable]
private class ResetTensionResponse { public bool success; public string message; }
```

동작 순서 (`ResetTensionRoutine` 코루틴, 핸들 `resetTensionRoutine` 으로 중복 방지):

1. `#if !(UNITY_EDITOR || DEVELOPMENT_BUILD)` → `Debug.LogWarning("[ChatManager] 긴장도 초기화는 디버그 전용입니다.")` 후 반환.
2. 가드: `string.IsNullOrEmpty(currentSuspectId)` → 경고 후 반환. `isProcessing || resetTensionRoutine != null` → `Debug.Log` 후 반환.
3. `POST {serverBaseUrl}/api/reset-tension` body `{"suspect_id": currentSuspectId}` (`ChatRequestPayload` 를 재사용하지 말고 전용 페이로드 클래스 `ResetTensionPayload { public string suspect_id; }`). 헤더·인코딩은 `SendChatRequest` 와 같은 방식. 타임아웃 10초.
4. 성공(`Result.Success` 이고 `success == true`): 요청 시점의 용의자 ID 를 `targetId` 로 보관해 두었다가
   - `targetId == currentSuspectId` 이면 `ClearHistory(targetId)` → `ResetConversation()` → `interrogationUI.mainPanel.activeInHierarchy` 일 때만 `interrogationUI.UpdateBPM(DefaultTension)`.
   - `targetId != currentSuspectId` (요청 중 용의자 전환) 이면 `ClearHistory(targetId)` 만 하고 화면은 건드리지 않는다. 로그 1줄.
   - `OnTensionReset?.Invoke(targetId)` (try/catch 로 구독자 예외 격리, 기존 이벤트와 같은 방식).
   - `Debug.Log($"<color=cyan>[ChatManager]</color> 긴장도 초기화: {targetId} -> {DefaultTension}")`.
5. 실패: `Debug.LogWarning($"[ChatManager] 긴장도 초기화 실패 ({request.responseCode}): {request.error}")`. 로컬 변경 없음.
6. `finally` 로 `resetTensionRoutine = null`.

### 3-2. `Inter_UI`

```csharp
[Header("디버그")]
[Tooltip("긴장도 초기화 버튼. 에디터·Development Build 에서만 활성화된다")]
[SerializeField] private GameObject resetTensionButton;
```

- `Awake()`(없으면 추가)에서 `#if !(UNITY_EDITOR || DEVELOPMENT_BUILD)` 일 때 `resetTensionButton != null` 이면 `SetActive(false)`. 에디터·개발 빌드에서는 건드리지 않는다 (씬 상태 그대로).
- 버튼 OnClick 은 씬에서 **`ChatManager.ResetTension` 에 직접 연결**한다 (통합 세션). `Inter_UI` 에 `ChatManager` 참조를 새로 만들지 않는다.
- `HideUI`/`SetupInterrogationUI` 는 바꾸지 않는다.

---

## 4. 씬 작업 (통합 세션 몫, S2 는 하지 않음)

| 항목 | 내용 |
|---|---|
| 버튼 오브젝트 | `InterPanel` 아래 `ResetTensionButton` (uGUI `Button` + TMP 텍스트 "긴장도 초기화 (디버그)"). `CloseButton` 을 복제해 옆에 배치 |
| OnClick | `GameManager/ChatManager` → `ChatManager.ResetTension` |
| `Inter_UI.resetTensionButton` | ← `ResetTensionButton` |
| 확인 | Play Mode 에서 버튼이 보이고(에디터), 클릭 시 5장 시나리오 |

---

## 5. 완료 기준

- 변경 파일: `ChatManager.cs`, `Inter_UI.cs` 만. 배치모드 컴파일 error 0 / warning 증가 없음.
- 다른 폴더가 쓰는 public 시그니처 불변 (`SetCurrentSuspect`, `SelectItemForAttack`, `ClearSelectedItem`, `OnClickSend`, `OnClickClose`).
- 보고서 `Docs/Reviews/<날짜>_S2_TensionReset.md`: 변경 요약, 새 public API, 인스펙터 연결 메모(4장 그대로), 택한 가정, 컴파일 원문 요약.
- Play Mode (S3 또는 통합, MCP):
  1. `swan` 심문 → 질문 2회(긴장도 상승, BPM > 75) → 초기화 버튼 → 서버 콘솔 `용의자 [swan] 긴장도가 10으로 초기화`, 클라이언트 로그 `긴장도 초기화: swan -> 10`, 말풍선 0개, `bpmText` 65~75 범위, 다음 질문 응답의 `tension` 이 10 + 점수(≤30).
  2. 초기화 직후 `director` 로 전환 → director 기록은 그대로(전환 시 복원됨). 다시 `swan` → 말풍선 0개 유지.
  3. 질문 전송 직후(응답 전) 버튼 → "응답 대기 중" 로그, 서버 요청 없음.
  4. `OnTensionReset` 이 1회 발행 (구독자 없음이 정상).
- 릴리스 동작은 코드 리뷰로만 확인 (`#if` 블록 존재).

---

## 6. 팀 전달 (수정하지 않음)

- 서버: `suspect_id` 가 비어 있으면 전체 초기화되는 동작은 위험하다. 400 으로 바꾸거나 `all: true` 를 별도 플래그로 받는 것을 권고 (`206_server.md` M8 와 함께).
- 기획: 플레이어용 초기화(재심문 비용, 횟수 제한 등)를 둘지는 `100_game_design.md` 5장 ⚠ 로 남긴다.

---

## 7. 세션 배포 (브레인 메모)

| 세션 | 입력 | 파일 |
|---|---|---|
| `[S2 긴장도초기화]` 1개 | 이 문서 전체 | `ChatManager.cs`, `Inter_UI.cs` |
| `[S3 검증]` | S2 보고서 + 5장 | 배치모드 컴파일, 리뷰 |
| `[통합]` | `Integration/Integration_<날짜>.md` (S3 후 브레인 작성) | 패치 적용, 4장 씬 작업, MCP Play Mode, PR |

이 라운드가 끝나면 하네스 명세(`Docs/Specs/Harness.md`, `AGENTS.md` + 공용 훅 + `.gemini/settings.json`)로 넘어간다.
