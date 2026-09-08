# 명세: 심문 흐름 종료·복귀 및 채팅 용의자 전환 (Interrogation_Flow)

- 작성: 브레인 세션, 2026-09-08
- 상태: **브레인 세션 초안.** ⚠ 표시는 사용자 확정 전 제안값이다. S2 세션은 ⚠ 항목을 임의로 바꾸지 말고, 구현 시 택한 가정을 보고서에 적는다.
- 범위: `Assets/Jeong/Scripts/` 만 수정한다. 씬(`Main_Scene.unity`)·프리팹·다른 폴더는 수정하지 않는다. 필요한 인스펙터 연결은 보고서에 적고 브레인 세션이 통합 시 수행한다.
- 공통 규칙은 `C:\Unity\Workspace\CrimeScene\CLAUDE.md` 를 따른다.

---

## 1. 현재 흐름 (main 기준, 사실)

```
Inter_Trigger(E키) → Inter_Manager.StartInterrogation()
  → MoveToSeatRoutine (플레이어 접근·착석, 카메라 높이 1.6→1.2)
  → OpenSuspectSelectUI (suspectSelectUI.SetActive(true))
     → [Jiho] SuspectManager 심문 버튼: ChatManager.SetCurrentSuspect(id) → POST /api/suspects/interrogate
        → suspectSelectionCanvas.SetActive(false) → SuspectEntrance.TriggerWalkToChair()
           → 도착 후 animator isSitting=true → FindObjectOfType<Inter_Manager>().SetSuspectArrived(true)
              → isPlayerSeated && isSuspectSeated → Inter_UI.mainPanel on, SetupInterrogationUI(10f)
ChatManager.OnClickSend → POST /api/chat → HandleServerResponse
  → 말풍선 갱신, ApplySuspectEmotion(emotion), Inter_UI.UpdateBPM(tension)
```

현재 없는 것:
1. 심문을 **끝내는 경로**가 없다. `Inter_UI.HideUI()` 는 아무도 호출하지 않고, `interrogationTrigger` 는 꺼진 뒤 다시 켜지지 않으며, 플레이어는 앉은 채로 남는다. `SuspectEntrance` 는 `isArrived=true` 가 되면 두 번째 호출을 거부한다.
2. 용의자를 바꿔도 **채팅 말풍선이 그대로** 남는다. `SetCurrentSuspect` 는 ID 만 바꾼다.
3. 서버 응답의 `caseResolved`, `evidenceValid`, `deceptive` 를 **아무도 쓰지 않는다.**

두 S2 세션은 서로 다른 파일을 담당하므로 병렬 진행이 가능하다.

| 세션 | 담당 파일 | 건드리지 않는 파일 |
|---|---|---|
| S2-A 심문 종료/복귀 | `Inter_Manager.cs`, `Inter_UI.cs`, `SuspectEntrance.cs`, `Inter_Trigger.cs`, (필요 시) `PlayerController.cs` | `ChatManager.cs` |
| S2-B 채팅 용의자 전환 | `ChatManager.cs` (+ 같은 폴더의 새 파일 허용) | 위 다섯 파일 |

두 세션의 접점은 아래 3절의 인터페이스뿐이다. S2-A 는 `ChatManager` 의 신규 API 를 **호출하지 않는다** (브레인 세션이 통합 시 연결한다).

---

## 2. S2-A: 심문 종료·복귀 흐름

### 2-1. 요구 동작

1. 심문 UI 가 열린 상태에서 **닫기 버튼** 또는 **ESC 키**(⚠ 확인 필요: `NotebookManager` 가 `OnGUI` 에서 `KeyCode.Escape` 로 수첩을 닫는다. 수첩이 열려 있을 때는 심문 종료 ESC 를 무시하는 등 충돌 회피 방식은 보고서에 적는다) 로 심문을 종료한다.
2. 종료 순서: `Inter_UI.HideUI()` → 용의자 기립·퇴장 (`SuspectEntrance.TriggerLeaveChair()`) → 플레이어 기립 연출 (착석의 역순: 카메라 높이 1.2→1.6, `approachPoint` 로 이동, 수직 회전 0) → 조작 복구 (`playerController.isUIActive=false`, 커서 잠금) → `interrogationTrigger.SetActive(true)` → 상태 플래그 초기화.
3. 종료 후 다시 트리거에서 `E` 를 누르면 처음부터 같은 흐름이 **재진입** 가능해야 한다. (`SuspectEntrance` 의 `isArrived`, `isMoving`, 상체 레이어 가중치, `isSitting`/`isWalking` 파라미터 모두 초기값으로.)
4. 종료 중(코루틴 진행 중)에는 `StartInterrogation()`·`EndInterrogation()` 재호출을 무시한다.
5. 용의자 선택 UI 가 열린 상태(아직 용의자 미선택)에서도 종료할 수 있어야 한다. 이때는 용의자 퇴장 단계를 건너뛴다.

### 2-2. 인터페이스 (확정)

```csharp
public class Inter_Manager : MonoBehaviour
{
    public bool IsInterrogating { get; }              // 신규. 시작~종료 완료 사이 true
    public event System.Action OnInterrogationStarted; // 신규. 심문 UI 가 열릴 때
    public event System.Action OnInterrogationEnded;   // 신규. 복귀 연출까지 끝난 뒤
    public void StartInterrogation();                  // 기존
    public void SetSuspectArrived(bool arrived);       // 기존
    public void EndInterrogation();                    // 신규. 2-1 의 2번 순서 수행
}

public class SuspectEntrance : MonoBehaviour
{
    public bool IsSeated { get; }                      // 신규
    public void TriggerWalkToChair();                  // 기존
    public void TriggerLeaveChair();                   // 신규. 기립 → 시작 위치/회전으로 걸어감 → 상태 초기화
}

public class Inter_UI : MonoBehaviour
{
    public Inter_Manager interrogationManager;         // 신규 public 필드 (인스펙터 연결, 비면 FindObjectOfType)
    public void SetupInterrogationUI(float tension);   // 기존
    public void HideUI();                              // 기존
    public void OnClickClose();                        // 신규. 닫기 버튼 OnClick 용 → interrogationManager.EndInterrogation()
}
```

### 2-3. 구현 지침

- `SuspectEntrance.Start()` 에서 시작 위치·회전을 저장해 둔다. `TriggerLeaveChair()` 는 `isSitting=false` → (기립 애니메이션이 컨트롤러에 있으면 대기, 없으면 즉시) → `isWalking=true` 로 시작 위치까지 `MoveTowards` → 도착 후 `isWalking=false`, 상체 레이어 0, `isArrived=false`, `isMoving=false`. **새 fbx/anim 은 추가하지 않는다.** `Suspect.controller` 에는 `Stand to Sit`, `Sitting Idle` 상태만 있고 기립 상태가 없다(사실). 초안은 `isSitting=false` 전이 후 바로 걷기 상태로 넘어가는 것으로 하고, 어색하면 보고서에 적는다.
- `Inter_Manager` 의 기존 착석 코루틴 수치(1.0s 접근, 0.8s 착석 등)는 그대로 두고, 기립은 같은 수치의 역순으로 한다. (⚠ 확인 필요: 기립 연출 길이)
- `Inter_Trigger` 는 종료 후 `playerInside` 상태와 안내 UI 가 올바르게 복구되어야 한다. 트리거 콜라이더 안에서 종료하면 `OnTriggerEnter` 가 다시 오지 않으므로, 트리거 재활성 시 안내 UI 표시 여부를 처리한다.
- `PlayerController` 는 수정하지 않는 것을 우선한다. 꼭 필요하면 public 메서드 추가만 허용하고 기존 동작은 바꾸지 않는다.
- 문자열 `StopCoroutine("...")` 을 쓰지 않는다. 코루틴 핸들을 보관한다.

### 2-4. 인스펙터 연결 메모 (보고서에 그대로 남길 것)

- `InterUI` 오브젝트의 `Inter_UI.interrogationManager` ← `InterrogationManager`
- 심문 패널에 닫기 `Button` 을 추가하고 OnClick → `Inter_UI.OnClickClose` (브레인 세션이 씬에서 수행)

---

## 3. S2-B: 채팅 용의자 전환·응답 이벤트

### 3-1. 요구 동작

1. `SetCurrentSuspect(id)` 가 **다른 ID** 로 호출되면: 현재 화면의 대화를 이전 ID 의 로컬 기록으로 보관 → 말풍선 전부 제거 → 첨부 아이템 해제 → 새 ID 의 로컬 기록이 있으면 말풍선으로 복원. 같은 ID 면 아무것도 하지 않는다.
2. 서버에는 대사 원문이 없으므로 (`/api/interrogation-log` 는 통계만) 기록은 **세션 내 메모리** 에만 둔다. (⚠ 확인 필요: 씬 재시작 시 기록 유지 여부. 초안은 유지하지 않음)
3. 응답 대기 중(`isProcessing`)에 용의자가 바뀌면, 도착한 응답은 **보낸 시점의 용의자 기록**에만 저장하고 화면에는 그리지 않는다. 감정 애니메이션·BPM 갱신도 건너뛴다.
4. `ServerResponse` 의 `caseResolved`, `evidenceValid`, `deceptive` 를 이벤트로 노출한다. UI 연출은 이 명세 범위 밖이다 (이벤트만 발행하고 `Debug.Log`).
5. 서버 주소 문자열을 `[SerializeField] private string serverBaseUrl = "http://15.165.65.99:3000"` 로 빼고 `/api/chat` 을 붙여 쓴다. 기본값은 현재 주소와 같아야 한다.
6. 기존 public 시그니처(`SetCurrentSuspect`, `SelectItemForAttack`, `ClearSelectedItem`, `OnClickSelectItemByName`, `OnClickSend`, 필드 `currentSuspectId`)는 **유지**한다. Jiho 쪽 스크립트가 호출하고 있다.

### 3-2. 인터페이스 (확정)

```csharp
public class ChatManager : MonoBehaviour
{
    // 기존 유지
    public string currentSuspectId;                        // 필드 유지 (외부에서 읽음)
    public void SetCurrentSuspect(string suspectId);       // 동작 확장 (3-1의 1·3)
    public void SelectItemForAttack(string itemName, string itemId);
    public void ClearSelectedItem();
    public void OnClickSend();

    // 신규
    public void ResetConversation();                       // 화면 말풍선 제거 + 첨부 해제 + 대기 말풍선 정리. 로컬 기록은 지우지 않음
    public void ClearHistory(string suspectId);            // 해당 용의자 로컬 기록 삭제 (null 이면 전체)
    public event System.Action<string, ServerResponse> OnResponseReceived;  // (suspect_id, 응답)
    public event System.Action<string> OnCaseResolved;                     // (suspect_id). caseResolved 가 처음 true 가 된 응답에서 1회
    public event System.Action<string, string, bool> OnEvidenceJudged;     // (suspect_id, item_id, evidenceValid). is_item 요청의 응답에서만
}
```

로컬 기록 자료형(파일 내부, 이름은 자유): `{ bool isPlayer; string text; }` 의 목록을 `Dictionary<string, List<...>>` 로 용의자별 보관.

### 3-3. 구현 지침

- 말풍선 제거는 `content` 의 자식을 모두 `Destroy`. 복원은 기존 `CreateMessage` 재사용.
- `StopCoroutine("ResetTalkingState")` 는 동작하지 않는 코드다 (`IEnumerator` 로 시작한 코루틴은 문자열로 못 멈춤). 핸들 방식으로 고친다.
- `attachedItemText`, `interrogationUI`, `suspectEntrance` 가 null 이어도 예외 없이 동작해야 한다 (테스트 씬에는 없을 수 있음).
- `ItemInventoryManager.PostUseItem` 호출은 **하지 않는다.** 증거 사용 처리는 `OnEvidenceJudged` 를 Jiho 쪽이 구독하는 방식을 팀에 제안한다 (보고서에 적는다).

---

## 4. 완료 기준 (두 세션 공통)

- `Assets/Jeong/Scripts` 외 파일 변경 없음 (`git status` 로 확인해 보고서에 첨부).
- 새 코드에 이모지 주석 없음, 네임스페이스 추가 없음.
- 보고서: 워크트리의 `Docs/Reviews/2026-09-08_S2_<모듈>.md` 에 (1) 변경 파일 목록, (2) 채택한 ⚠ 가정, (3) 인스펙터 연결 메모, (4) 남의 폴더에서 발견한 문제(수정하지 않고 파일·줄·이유), (5) 통합 후 Play Mode 로 확인해야 할 시나리오 3개 이상.
- 컴파일 검증은 브레인 세션이 통합 시 Unity MCP 로 수행한다. S2 세션은 C# 문법·참조 오류가 없는지 스스로 정독한다.
