# S2 보고: 심문 클라이언트 v2 연동 (409 해결)

- 세션: `[S2 심문클라이언트v2]`, 2026-09-16
- 입력 명세: `Docs/Specs/Interrogation_Client_v2.md` (origin/main 470a4fd)
- 계획 항목 **E**, Jira **UNITY-196**
- 워크트리: `.claude/worktrees/sharp-visvesvaraya-64c8d3`, 브랜치 `claude/sharp-visvesvaraya-64c8d3`

---

## 1. 변경 파일

`git diff --stat origin/main`

```
 Assets/Jeong/Scripts/ChatManager.cs   | 363 +++++++++++++++++++++++++++++++++-
 Assets/Jeong/Scripts/Inter_Manager.cs |  46 +++++
 Assets/Jeong/Scripts/Inter_UI.cs      | 131 ++++++++++++
 3 files changed, 537 insertions(+), 3 deletions(-)
```

명세 3장의 범위 그대로다. 서버·팀원 폴더·`.unity`·`.prefab` 은 건드리지 않았다.

### 1-1. `ChatManager.cs`

| 항목 | 내용 |
|---|---|
| 상수 | `StartSessionEndpoint = "/api/interrogation/start"`, 안내 문구 6종 (`NoQuestionsMessage` 등) |
| 상태 | `questionsLeft`·`evidenceLeft`(서버 값 보관, 초기 -1 = 모름), `inputLocked`·`inputLockReason`, `beginSessionRoutine` |
| 공개 API | `BeginSession(string suspectId)`, 읽기 전용 `QuestionsLeft`·`EvidenceLeft`·`IsInputLocked` |
| DTO | `ServerResponse` 에 v2 필드 8개 추가 (명세 4-1 그대로), `StartSessionPayload`·`InterrogationStateResponse`·`ApiErrorResponse` 신설 |
| 세션 시작 | `BeginSessionRoutine` — 200 이면 카운터·BPM 반영, 409 `NO_SESSIONS_LEFT` 면 입력 잠금, 그 외 오류는 로그만 (잠그지 않는다) |
| 409 처리 | `SendRequestWithHumanDelay` 의 실패 분기를 `responseCode == 409` / 그 외로 나눔 → `HandleChatRejected` |
| 증거 거절 | `HandleServerResponse` 맨 앞에 `evidenceRejected` 분기. 말풍선·기록·감정 애니메이션 없음, 첨부 해제, 카운터만 갱신 |
| 질문 소진 | 정상 응답의 `questions_left <= 0` 이면 입력 잠금 (아래 4-2) |
| 전송 가드 | `OnClickSend` 맨 앞에서 `inputLocked` 면 요청을 보내지 않고 안내만 다시 표시 |

`/api/interrogation/end` 는 **호출하지 않는다** (명세 4-4). `EndInterrogation()` 은 그대로 UI 정리·퇴장만 한다.

### 1-2. `Inter_Manager.cs`

- `public ChatManager chatManager` 추가 (비어 있으면 `FindObjectOfType` 보완 — 파일 관례)
- `CheckAndOpenInterrogationUI()` 가 심문 UI 를 연 직후 `BeginInterrogationSession()` 호출
- `BeginInterrogationSession()` 이 용의자 ID 를 정해 `ChatManager.BeginSession` 호출

`SetCurrentSuspect` 에는 넣지 않았다 (명세 4-2 의 함정).

### 1-3. `Inter_UI.cs`

- `[SerializeField]` 4개 추가: `sessionInfoText`, `noticeText`, `sendButton`, `noticeDuration`
- `UpdateSessionInfo(int, int)` — "남은 질문 8 · 남은 증거 2" 표시. 음수면 비움
- `SetInputLocked(bool, string)` — 입력창 `interactable` + 전송 버튼 `interactable` + 사유 표시
- `ShowNotice(string)` — 잠금이 아닌 일시 안내. **표시 대상이 없으면 `false` 반환** (아래 4-3)
- `HasNoticeTarget`, `IsInputLocked` 프로퍼티
- `SetupInterrogationUI` 가 심문을 새로 열 때 잠금 해제 + 표시 초기화

---

## 2. 배치모드 컴파일 결과

```
Unity.exe -batchmode -quit -nographics \
  -projectPath C:\Unity\Workspace\CrimeScene\.claude\worktrees\sharp-visvesvaraya-64c8d3 \
  -logFile <스크래치패드>/unity_batch.log
```

- **`error CS` 0 건** (`grep -c "error CS"` = 0). `warning CS` 도 0 건
- 종료 코드 0, 로그 마지막 줄 `Exiting batchmode successfully now!`
- `Library/ScriptAssemblies/Assembly-CSharp.dll` 생성 확인. 새 멤버가 실제로 들어갔는지 DLL 문자열로 재확인: `BeginSession`, `BeginSessionRoutine`, `UpdateSessionInfo`, `SetInputLocked`, `ShowNotice`, `HandleChatRejected`, `ApplyInputLock`, `evidenceRejected` 전부 존재
- 워크트리에 `Library` 가 없어 전체 임포트부터 수행했다 (Rebuilding Library)

Play Mode 확인은 하지 않았다 (워크트리에 에디터·MCP 없음). 8장 시나리오는 S3·통합 몫.

---

## 3. 인스펙터 연결 목록 (통합 세션용)

### 3-1. `Inter_UI` — 오브젝트 `InterUI` (Main_Scene)

| 필드 (인스펙터 표시) | 연결 대상 | 필요도 |
|---|---|---|
| `Session Info Text` (`sessionInfoText`) | **새로 만들 TMP_Text.** 심문 패널(`InterPanel`) 안, BPM 표시(`BpmPanel`) 근처. "남은 질문 8 · 남은 증거 2" 가 들어간다 | 선택 — 비우면 남은 수가 화면에 안 보인다 (동작에는 영향 없음) |
| `Notice Text` (`noticeText`) | **새로 만들 TMP_Text.** 심문 패널 안, 입력창 위. 안내 문구와 잠금 사유가 들어간다 | **권장** — 비우면 안내가 용의자 말풍선 자리에 뜬다 (아래 4-3) |
| `Send Button` (`sendButton`) | 기존 `SendButton` (Button, `OnClick` 에 `ChatManager.OnClickSend` 가 걸린 오브젝트) | **권장** — 비우면 잠금 시 버튼이 회색이 되지 않는다. 전송 자체는 `ChatManager` 가 막는다 |
| `Notice Duration` (`noticeDuration`) | 기본 4 (초). 0 이면 안내를 자동으로 지우지 않는다 | 그대로 |

이미 연결돼 있어 **그대로 두면 되는** 필드: `mainPanel`, `bpmPanel`, `bpmIcon`, `bpmText`, `chatInputField`(= `UserInputField`), `interrogationManager`, `resetTensionButton`.
`chatInputField` 가 연결돼 있으므로 `sendButton` 을 못 넣더라도 입력창 잠금은 동작한다.

### 3-2. `Inter_Manager` — 오브젝트 `InterrogationManager` (Main_Scene)

| 필드 | 연결 대상 | 필요도 |
|---|---|---|
| `Chat Manager` (`chatManager`) | `ChatManager` 컴포넌트가 붙은 오브젝트 | 선택 — 비어 있으면 `FindObjectOfType` 으로 찾는다. 명시 연결 권장 |

### 3-3. 확인만 필요한 기존 값

- 씬의 `SuspectEntrance` 5개 모두 인스펙터 `suspectId` 가 서버 ID(`beautiful`/`director`/`reporter`/`screening`/`swan`) 로 채워져 있는지. 비어 있으면 `SuspectId` 가 모델 오브젝트 이름(`dancer` 등)을 돌려주고, 로그에 경고가 뜬다 (아래 4-1)

---

## 4. 명세와 다르게 구현한 곳 (판단은 브레인)

### 4-1. 세션을 열 용의자 ID 선택 (명세 4-2)

명세는 "`SuspectEntrance.SuspectId` 를 쓰고, 비어 있으면 `ChatManager.currentSuspectId` 로 대체" 라고 적혀 있다.
구현은 **두 값이 다르면 `currentSuspectId` 를 쓰고 경고를 남긴다.**

이유: `/api/chat` 이 보내는 것은 `payload.suspect_id = currentSuspectId` 다 (`ChatManager.cs` 의 `OnClickSend`). 다른 ID 로 세션을 열면 채팅은 그대로 409 로 튕겨서, 고치려던 증상이 그대로 남는다.
또 `SuspectEntrance.SuspectId` 는 인스펙터 `suspectId` 가 비어 있어도 빈 문자열이 아니라 **게임오브젝트 이름**을 돌려주므로(`SuspectEntrance.cs:45`), 명세가 말한 "비어 있으면" 분기는 실제로는 걸리지 않는다.

두 값이 일치하는 정상 구성에서는 명세와 동작이 같다. 어긋난 구성에서만 갈린다.

**지금 Main_Scene 에서는 이 차이가 실제로 작동한다** — 5장을 볼 것.

### 4-2. 질문 소진 시 잠금 시점 (명세 8장 시나리오 3)

시나리오 3 은 "질문 8회를 모두 쓴 뒤 **9번째에** 안내가 뜨고 입력이 잠긴다" 로 적혀 있다.
구현은 **8번째 응답을 받은 직후** `questions_left == 0` 을 보고 잠근다 ("이 세션의 질문을 모두 사용했습니다.").

이유: 명세 2장 규칙 3(서버가 준 `questions_left` 를 그대로 쓴다)을 따르면 잠글 시점을 알 수 있는데, 굳이 한 번 더 409 를 받을 이유가 없다. 서버 부하와 대기 시간만 는다.
9번째 시도 경로(`/api/chat` 409 `NO_QUESTIONS_LEFT` → "더 물어볼 수 없습니다." + 잠금)도 그대로 살아 있다. `BeginSession` 이 실패했거나 세션이 다른 경로로 닫힌 경우에 이 경로를 탄다.

> S3 검증 시: 8번째 답변 직후 입력이 잠기는 것이 정상이다. 9번째를 **입력해 볼 수 없다**고 해서 실패가 아니다.

### 4-3. `Inter_UI` 에 메서드 3개 추가 (명세 4-7 은 2개)

명세는 `UpdateSessionInfo`, `SetInputLocked` 두 개를 적었다. 여기에 `ShowNotice(string) : bool`, `HasNoticeTarget`, `IsInputLocked` 를 더했다.

이유: 안내가 필요한 경우가 **잠금과 무관한 것**(증거 거절, 기타 409 코드)까지 있어서 잠금 메서드로는 덮이지 않는다.
그리고 `noticeText` 는 씬에 **아직 없는 오브젝트**라 통합 전까지는 비어 있다. 비어 있을 때 안내가 아무 데도 안 뜨면 이번 수정이 화면에서 확인되지 않으므로, `HasNoticeTarget == false` 면 `ChatManager` 가 기존처럼 말풍선으로 안내를 대체한다. 씬 연결이 끝나면 안내 영역으로 옮겨간다.

---

## 5. 알려진 상호작용 · 확인된 사실 (고치지 않음)

### 5-1. `chat_count` 이중 기록 아님 — `/api/suspects/interrogate` 는 `start` 의 별칭 (명세 6장 철회)

명세 6장은 "SuspectManager 의 `+1` 과 서버의 `syncChatCount` 가 같은 컬럼을 다르게 쓴다" 로 적혀 있으나, **이중 기록이 아니다.** 두 경로가 같은 핸들러다.
(브레인 세션도 2026-09-16 메시지로 6장을 철회했다. 아래는 확인한 사실만 남긴다.)

| 위치 | 내용 |
|---|---|
| `Assets/Jiho/Scripts/SuspectManager.cs:199` | 심문 버튼 클릭 → `PostInterrogateCount(suspect_id)` |
| `Assets/Jiho/Scripts/SuspectManager.cs:224` | `POST {serverUrl}/interrogate` = `http://15.165.65.99:3000/api/suspects/interrogate` |
| `Server/index.js:388` | **`app.post("/api/suspects/interrogate", startHandler)`** — v1 의 "+1 카운터" 가 아니라 **`/api/interrogation/start` 와 같은 핸들러**다 |
| `Server/index.js:99~117`, `139` | `syncChatCount` 가 `interrogation_log.chat_count` 를 `sessions_used` 로 **덮어쓴다** |
| `Assets/Jiho/Scripts/SuspectManager.cs:176` | `* {chat_count}번 심문한 용의자` 표시. 이제 이 값은 질문 횟수가 아니라 **세션 사용 수(0~2)** 다 |

현상 정리:

1. 지호 쪽 버튼은 이미 **세션을 하나 소비하고 있다**. 이름만 카운터고 실제로는 `start` 다.
2. 이번에 추가한 착석 시점 `BeginSession` 은 그 세션을 **이어받는다** (`Server/index.js:126`, `resumed: true`). 같은 용의자 ID 인 한 세션이 두 번 소비되지 않는다.
3. 다만 두 호출의 ID 가 어긋나면 **서로 다른 용의자의 세션이 하나씩** 소비된다. 4-1 의 ID 선택 규칙이 이 경우를 막아 준다.
4. `chat_count` 의 의미가 바뀌었으므로 지호 UI 문구("N번 심문한 용의자")도 세션 기준으로 다시 봐야 한다. 이것만 지호와 정리할 사안이다.

**단, 1번은 `SuspectManager` 가 씬에 있을 때만 성립한다. Main_Scene 에는 없다 (5-2).**
그 씬에서는 `/api/suspects/interrogate` 를 부르는 코드가 없어 세션이 아예 열리지 않고, 첫 질문부터 409 가 난다.
이 세션에서 고치지 않았다.

### 5-2. Main_Scene 에 용의자 선택·트리거가 없다 (통합·S3 가 먼저 알아야 함)

`Assets/Main/Main_Scene.unity` 의 스크립트 참조를 세어 보면:

| 스크립트 | Main_Scene 인스턴스 수 |
|---|---|
| `SuspectEntrance` | 5 |
| `ChatManager` / `Inter_UI` / `Inter_Manager` / `InputFieldEnterSubmit` / `NotebookToggle` | 각 1 |
| **`SuspectManager` (지호, 용의자 선택)** | **0** |
| **`Inter_Trigger` (심문석 트리거)** | **0** |
| `ItemInventoryManager` / `ItemSlot` | 0 |

씬의 UnityEvent 연결도 `OnClickSend`·`OnClickClose`·`ResetTension`·수첩 탭뿐이고, `TriggerWalkToChair` 나 `OnSelectSuspect` 는 어디에도 걸려 있지 않다.

결과:

- Main_Scene 에서는 `SetCurrentSuspect` 를 부르는 코드가 없어 **`currentSuspectId` 가 초기값 `"beautiful"` 로 고정**된다. 4-1 의 ID 선택 규칙이 없으면, 착석한 모델이 `beautiful` 이 아닐 때 세션과 채팅의 ID 가 갈려 409 가 그대로 남는다
- 명세 8장 시나리오 1·2·4·5(용의자 선택 → 착석 → 재선택)는 지호의 선택 UI 가 씬에 올라오기 전에는 **Main_Scene 에서 그대로 수행할 수 없다**
- 심문 진입(`Inter_Trigger`)도 씬에 없으므로 `StartInterrogation` 을 부를 경로를 따로 마련해야 한다

씬 편집은 이 세션 범위 밖이라 손대지 않았다. 통합 세션이 씬을 연결할 때 함께 판단할 사안이다.

---

## 6. 8장 시나리오 — 워크트리에서 확인 불가능한 항목

| # | 시나리오 | 이 세션에서 | 비고 |
|---|---|---|---|
| 1 | 질문 1회 → 정상 응답, 남은 질문 7 | **불가** | Play Mode 필요. 씬에 선택 UI 없음 (5-2) |
| 2 | 진범(beautiful) 첫 선택에도 동작 | **불가** | 선택 UI 없음. 코드상 `SetCurrentSuspect` 를 거치지 않는 경로라 함정은 피했다 |
| 3 | 질문 8회 소진 → 안내 + 잠금 | **불가** | 잠금 시점이 8번째 응답 직후로 바뀌었다 (4-2) |
| 4 | 닫고 다시 고르면 세션 이어받기/2회차 | **불가** | 서버 `resumed` 동작에 의존. `end` 를 부르지 않으므로 이어받기가 정상 경로다 |
| 5 | 세션 2회 소진 후 재선택 → 잠금 | **불가** | `NO_SESSIONS_LEFT` 분기는 구현·컴파일까지 확인 |
| 6 | 같은 증거 재제출 → 안내, 질문 수 유지 | **불가** | `evidenceRejected` 분기 구현. 서버가 질문을 소비하지 않으므로 표시도 그대로 둔다 |
| 7 | 콘솔 에러 0 건 | **부분** | 배치모드 컴파일 기준 `error CS` 0. 런타임 콘솔은 미확인 |

전부 Unity 에디터가 필요한 항목이다. S3·통합 세션이 메인 트리에서 수행한다.
서버 초기화는 `POST /api/reset-tension` 을 **용의자별로** 보내야 한다 — `Server/index.js:357` 이 빈 `suspect_id` 를 400 으로 막으므로, 명세 8장 서두의 "본문 없이 전체 초기화" 는 현재 서버에서 동작하지 않는다. (명세 정정 필요)

---

## 7. 눈에 띈 개선점 (구현하지 않음, 브레인 판단)

1. **`ChatManager.currentSuspectId` 초기값 `"beautiful"`.** 선택 전에도 진범을 가리키고 있어 5-2 같은 미연결 상태를 조용히 덮는다. 빈 문자열로 두고 선택 전 전송을 막는 편이 안전하다. `SetCurrentSuspect` 의 동일 ID 조기 반환과 함께 봐야 한다
2. **`chat_count` 의미 정리** (5-1). 지호와 합의 후 서버·UI 문구를 한쪽으로 맞추는 것이 좋다
3. **서버 주소 중복.** `ChatManager`(`serverBaseUrl`)·`SuspectManager`(`serverUrl`)·`RoomInventoryManager` 가 각각 문자열로 들고 있다. 공용 설정으로 뺄 여지가 있다 (남의 파일이라 이번엔 손대지 않음)
4. **명세 8장 초기화 절차 정정** (6장 마지막 줄)

---

## 8. 다음 단계

1. **S3 검증** — 코드 리뷰 + 메인 트리에서 Play Mode. 4-1·4-2 의 판단이 타당한지 함께 봐 달라
2. **통합** — 3장 인스펙터 연결(TMP_Text 2개 신설 포함), 5-2 의 씬 미연결 항목 판단

### 인계 정보

| 항목 | 값 |
|---|---|
| 브랜치 | `claude/sharp-visvesvaraya-64c8d3` (워크트리 로컬, 미푸시) |
| 커밋 | `dcf9a87` `[Feat] 심문 클라이언트 v2 세션 연동 (409 해결)` |
| 워크트리 | `.claude/worktrees/sharp-visvesvaraya-64c8d3` |
| 정리 대상 | 로컬 브랜치 `feat/interrogation-client-v2` (커밋 없음, `470a4fd` 를 가리킴). 통합 세션이 지운다 |

**PR 은 만들지 못했다.** 작업 지시는 "PR 까지"였으나 세션 규율 훅이 막았다
(G7: S2 세션의 커밋은 자기 워크트리 `claude/*` 브랜치에서만, 푸시·PR·머지는 검증 뒤 통합 세션).
훅 해제는 세션이 스스로 하지 않는 규칙이라 그대로 멈췄다. 푸시·PR 은 통합 세션 몫이다.

워크트리에는 Unity 배치모드 컴파일 부산물로 `.vscode/settings.json` 과
`ProjectSettings/ShaderGraphSettings.asset` 이 수정된 채 남아 있다. **커밋하지 않았다.**
통합 시 가져가지 말 것.
