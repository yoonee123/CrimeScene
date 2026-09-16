# 명세: 라운드 2 — 감정 애니메이션 용의자 바인딩 · 조작 차단 단일 소유 · 기립 전이 (Round2_SuspectBinding_UIFocus)

- 작성: `[브레인] CrimeScene` 세션, 2026-09-10
- 상태: **확정 (2026-09-10, 사용자가 제안값 채택).** 2-2·3-1·4장의 결정은 확정값이다. 남은 ⚠ 는 5장 팀 전달 항목뿐이며 S2 범위가 아니다. S2 세션은 명세 밖의 판단이 필요하면 임의로 정하지 말고 보고서에 가정으로 적는다.
- 근거: `Docs/Reviews/2026-09-08_S3_main_review.md` H1·H2 ((b)절, (c)절 Jeong 항목만). (d)(e)절의 S3 코드 수정안은 **참고하지 않는다**(불채택).
- 범위: **`Assets/Jeong/Scripts/` 만 수정한다.** 씬(`Main_Scene.unity`)·프리팹·애니메이션 컨트롤러·다른 폴더는 수정하지 않는다. 필요한 인스펙터 연결과 에셋 작업은 보고서에 적고 통합 세션이 한다.
- 공통 규칙은 `C:\Unity\Workspace\CrimeScene\CLAUDE.md` 를 따른다. 문서 체계는 `Docs/README.md`(PR #58).
- 라운드 1(PR #55) 결과가 main 에 있다: 닫기 버튼 종료·복귀, 용의자별 대화 보관, `ChatManager` 이벤트 3종. 이 명세는 그 위에 얹는다.

---

## 1. 현재 상태 (main `8679fcb` 기준, 사실)

### 1-1. 감정 애니메이션 대상 (H1)

```
ChatManager.Awake → ResolveSuspectAnimator()
  → suspectEntrance(인스펙터, Main_Scene 에서 NULL) 가 없으면 FindObjectOfType<SuspectEntrance>() 로 씬의 SuspectEntrance 5개 중 임의의 하나를 잡아
    suspectAnimator 에 영구 캐시 (if (suspectAnimator != null) return;)
ChatManager.ApplySuspectEmotion(emotion) → 캐시된 suspectAnimator 에 IsTalking / EmotionIndex 설정, 4초 뒤 IsTalking=false
```

- `SetCurrentSuspect(id)` 는 ID·말풍선만 바꾸고 애니메이터는 바꾸지 않는다. → 서버가 준 `emotion` 이 **앉아 있는 용의자가 아닌 모델**에 적용될 수 있고, 실행마다 대상이 달라질 수 있다.
- 용의자를 실제로 고르는 곳은 `SuspectManager`(Jiho) 의 심문 버튼: `chatManager.SetCurrentSuspect(id)` → `matchingEntrance.TriggerWalkToChair()`. 호출부에 `SuspectEntrance` 참조(`matchingEntrance`)가 이미 있다.
- 응답 대기 중 용의자를 바꾼 경우 그 응답은 화면·애니메이션에 반영하지 않는 처리가 라운드 1에 이미 있다(보낸 용의자 기록에만 저장).

### 1-2. 조작 차단·커서 (H2)

`PlayerController.isUIActive` 를 쓰는 곳과 방식:

| 위치 | 방식 | 문제 |
|---|---|---|
| `PlayerController.Update` | `isUIActive` 면 매 프레임 `SetCursorLock(false)` 후 return, 아니면 매 프레임 `SetCursorLock(true)` | 커서를 매 프레임 강제하므로 다른 스크립트의 커서 조작과 매 프레임 경쟁 |
| `Inter_Manager.Update → UpdatePlayerControlState()` | 매 프레임 `isUIActive = 선택UI on ‖ 심문패널 on ‖ isInterrogating` 로 **무조건 대입** | 다른 스크립트가 `isUIActive = true` 를 써도 다음 프레임에 덮어써진다 → 수첩·방 인벤토리(Sleepyeon)를 Main 에 넣으면 조작 차단이 안 된다 |
| `Inter_Manager.MoveToSeatRoutine / EndInterrogationRoutine / Start` | 시점별 대입 + `SetCursorLock` | 위 Update 와 중복 |
| `CanvasMouseController.OnEnable/OnDisable` (Sleepyeon) | `isUIActive` 대입 + 커서 직접 조작 + 커서 텍스처 | Main_Scene 에서는 비활성 `Player (Office)` 를 가리켜 실효 없음. 선택 캔버스가 꺼질 때 커서를 잠가 1프레임 깜빡임 |
| `RoomInventoryManager.Update` (Sleepyeon) | 매 프레임 `Cursor.lockState = None` | Main 미포함. 포함 시 `PlayerController` 와 실행 순서 경쟁 |
| `NotebookManager.OnGUI` (Sleepyeon) | ESC 전역 소비, `isUIActive`·커서 미처리 | Main 미포함 |
| `SuspectManager.OnEnable` (Jiho) | 커서 해제 1회 | 씬 로드 시 1회, 무해 |
| `HelperDialogueTrigger`, `OpeningSequence` (Sleepyeon, Yeonju) | 플레이어의 모든 MonoBehaviour `enabled=false` + 커서 직접 조작 + `timeScale` | 정책 불일치(별도 방식). 이번 라운드 범위 밖 |

### 1-3. 기립 애니메이션

- `Suspect.controller` Base Layer: `Idle → Walking → Stand to Sit → Sitting Idle`. **`Sitting Idle` 에서 나가는 전이가 없다.** 기립 클립 fbx 도 없다 (`Assets/Jeong/Animation/` 에 `Stand to Sit.fbx` 만 있음).
- `SuspectEntrance.LeaveChairRoutine` 은 `isSitting=false` 후 `WaitForStandUp()` 에서 두 프레임 안에 전이가 시작되지 않으면 `Idle` 로 `CrossFadeInFixedTime(0.25s)` 하는 폴백을 쓴다. 전이가 있으면 최대 `standUpTimeout`(3s) 까지 기다린다. **컨트롤러에 전이를 추가해도 코드 수정은 필요 없다.**

---

## 2. S2-A: 감정 애니메이션 용의자 바인딩 (`ChatManager`, `SuspectEntrance`)

### 2-1. 요구 동작

1. 감정 애니메이션은 **지금 심문석에 앉아 있는(또는 걸어오는) 용의자**에게만 적용된다. 누가 선택됐는지는 `SuspectEntrance` 가 입장할 때 스스로 알린다.
2. 용의자가 퇴장하면 바인딩이 풀린다. 바인딩이 없을 때 응답이 오면 애니메이션은 건너뛰고 말풍선·BPM 만 갱신한다(에러 없음, 로그 1줄).
3. `FindObjectOfType<SuspectEntrance>()` 폴백은 제거한다. 인스펙터 필드 `suspectEntrance` 는 "초기 바인딩" 용도로만 남긴다(비어 있으면 아무것도 하지 않음).
4. 다른 폴더의 호출부 수정 없이 동작해야 한다. `SuspectManager` 는 그대로 `SetCurrentSuspect(id)` → `TriggerWalkToChair()` 를 부른다.

### 2-2. 인터페이스 (확정)

`ChatManager` 에 추가:

```csharp
// 감정 애니메이션을 적용할 용의자를 지정한다. null 이면 바인딩 해제.
// 같은 SuspectEntrance 를 다시 넘기면 아무것도 하지 않는다.
// 바인딩이 바뀔 때 이전 애니메이터의 IsTalking 을 false 로 내리고 진행 중인 ResetTalkingState 코루틴을 멈춘다.
public void BindSuspect(SuspectEntrance entrance);

// 현재 바인딩된 용의자 (없으면 null). 읽기 전용.
public SuspectEntrance BoundSuspect { get; }
```

`SuspectEntrance` 에 추가:

```csharp
// 이 용의자의 서버 suspect_id. 인스펙터 필드. 비어 있으면 gameObject.name 을 쓴다
// (Main_Scene 의 용의자 오브젝트 이름이 이미 swan/reporter/screening/director/beautiful).
[SerializeField] private string suspectId = "";
public string SuspectId { get; }   // suspectId 가 비면 gameObject.name

// 바인딩 대상 ChatManager. 인스펙터 필드. 비어 있으면 FindObjectOfType<ChatManager>() 로 1회 보완 (기존 관례).
[SerializeField] private ChatManager chatManager;
```

동작 규칙:

- `SuspectEntrance.TriggerWalkToChair()` 성공 경로(이동 코루틴을 시작하는 시점)에서 `chatManager.BindSuspect(this)` 를 호출한다. 도착을 기다리지 않는다(걸어오는 동안 응답이 올 수 있음).
- `SuspectEntrance.LeaveChairRoutine` 종료(상태 초기화 시점)에서 `chatManager.BoundSuspect == this` 이면 `chatManager.BindSuspect(null)` 을 호출한다. 다른 용의자가 이미 바인딩돼 있으면 건드리지 않는다.
- `ChatManager.ApplySuspectEmotion` 은 `BoundSuspect` 의 Animator 만 쓴다. `ResolveSuspectAnimator()` 는 삭제하고, `Awake` 에서는 인스펙터 `suspectEntrance` 가 있을 때만 `BindSuspect(suspectEntrance)` 를 호출한다.
- `SetCurrentSuspect(id)` 는 바인딩을 바꾸지 않는다(ID 와 모델은 각각 `SuspectManager` 와 `SuspectEntrance` 가 알려준다). 단, `BoundSuspect != null && BoundSuspect.SuspectId != currentSuspectId` 인 상태로 응답이 오면 애니메이션을 건너뛰고 경고 로그를 남긴다 (확정: 경고만 남기고 바인딩은 유지한다. 해제는 퇴장 시에만).
- 응답 대기 중 전환된 응답(보낸 용의자 ≠ 현재 용의자)에 애니메이션을 적용하지 않는 라운드 1 규칙은 유지한다.

### 2-3. 구현 지침

- `ChatManager.suspectAnimator` 캐시는 `BindSuspect` 안에서만 갱신한다. `GetComponent<Animator>()` 가 null 이면 바인딩은 유지하되 애니메이션은 건너뛰고 경고 1회.
- `ResetTalkingState` 는 코루틴 핸들(`talkingResetRoutine`)로 관리되고 있다(라운드 1). 바인딩 교체 시 이 핸들을 멈추고 이전 애니메이터의 `IsTalking=false` 를 즉시 적용한다.
- `SuspectEntrance` 의 `FindObjectOfType<Inter_Manager>()`(도착 통지)는 이번 범위에서 손대지 않는다.
- 주석은 한국어, 이모지 없음. 기존 파일의 `public` 필드 관례를 따르되 새 필드는 `[SerializeField] private`.

### 2-4. 인스펙터 연결 메모 (보고서에 그대로 남길 것)

- `Main_Scene` 의 `SuspectEntrance` 5개: **`suspectId` 를 반드시 입력한다** (정정 2026-09-10: 씬 파싱 결과 이 컴포넌트는 `swan` 같은 부모가 아니라 **모델 오브젝트**에 붙어 있어 `gameObject.name` 이 `dancer`, `indian office woman`, `Ch31_nonPBR`, `Male Standing Pose`, `Ch22_nonPBR` 로 나온다). 매핑은 아래 표. `chatManager` 는 `GameManager/ChatManager` 연결 권장(비어 있으면 자동 탐색).

| 모델 오브젝트 (`SuspectEntrance` 호스트) | 부모 | `suspectId` | `SuspectManager.suspectEntrances` 인덱스 |
|---|---|---|---|
| `dancer` | `beautiful` | `beautiful` | 0 |
| `indian office woman` | `director` | `director` | 1 |
| `Ch31_nonPBR` | `reporter` | `reporter` | 2 |
| `Male Standing Pose` | `screening` | `screening` | 3 |
| `Ch22_nonPBR` | `swan` | `swan` | 4 |

  인덱스 순서가 `suspect_id` 알파벳순과 같으므로 DB 가 PK 순으로 돌아오는 동안은 H5 불일치가 나지 않는다.
- `ChatManager.suspectEntrance` 는 비워 둔다(초기 바인딩 불필요).
- Jiho 전달(선택): `SuspectManager` 심문 버튼에서 `chatManager.BindSuspect(matchingEntrance)` 를 명시 호출해도 되지만, 이 명세대로면 **호출하지 않아도 동작**한다. 호출부 변경은 요구하지 않는다.

---

## 3. S2-B: 조작 차단·커서 단일 소유 (`PlayerController`, `Inter_Manager`, 신규 `UIFocus`)

### 3-1. 요구 동작

1. "지금 플레이어 조작을 막아야 하는가" 를 **한 곳**이 판정한다. 여러 UI 가 동시에 열려도 하나라도 열려 있으면 차단, 전부 닫히면 해제(참조 카운트).
2. `Inter_Manager` 는 매 프레임 `isUIActive` 를 덮어쓰지 않는다. 심문 시작~종료 동안 자기 몫의 차단을 **한 번 획득하고 한 번 해제**한다.
3. `PlayerController.isUIActive` 는 **호환용 public 필드로 남긴다**(다른 폴더가 쓰고 있음). 차단 여부는 `isUIActive || UIFocus.IsAnyOpen` 이다.
4. 커서 잠금·표시는 `PlayerController` 만 담당한다. 이번 라운드에서는 기존처럼 매 프레임 강제한다(다른 폴더가 아직 커서를 직접 만지므로, 동작 변화를 최소화). 매 프레임 강제를 상태 변화 시점(edge)으로 바꾸는 것은 Sleepyeon 이관 후 다음 라운드 (확정: 이번 라운드는 매 프레임 강제 유지).
5. 다른 폴더 코드는 수정하지 않는다. `CanvasMouseController` 가 `isUIActive` 를 쓰는 현재 동작(Office 플레이어 참조)은 그대로 두고 통합 세션이 씬 연결만 바로잡는다(3-4).

### 3-2. 인터페이스 (확정)

신규 `Assets/Jeong/Scripts/UIFocus.cs` (전역, 정적 클래스):

```csharp
// 플레이어 조작을 막아야 하는 UI·연출의 참조 카운트. 소유자 단위로 중복 획득을 막는다.
public static class UIFocus
{
    public static bool IsAnyOpen { get; }              // Count > 0
    public static int Count { get; }
    public static event System.Action<bool> OnChanged; // IsAnyOpen 이 바뀔 때만 발행 (true=차단 시작, false=전부 해제)

    public static void Acquire(object owner);   // 같은 owner 의 중복 Acquire 는 무시
    public static void Release(object owner);   // 획득하지 않은 owner 의 Release 는 무시
    public static bool IsHeldBy(object owner);
    public static void ReleaseAll();            // 씬 전환·Play 종료 대비. 로그 1줄
}
```

- 소유자 키는 `object` (보통 `this`). 파괴된 UnityEngine.Object 소유자가 남지 않도록 `Acquire/Release` 시 null 이 된 소유자를 정리한다 (`owner is UnityEngine.Object o && o == null`).
- `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]` 로 정적 상태를 초기화한다 (도메인 리로드 끄기 대비).

`PlayerController` 변경:

```csharp
public bool isUIActive = false;                          // 유지 (호환)
public bool IsBlocked => isUIActive || UIFocus.IsAnyOpen; // 신규, 읽기 전용
```

- `Update`: `IsBlocked` 면 `SetCursorLock(false)` 후 return, 아니면 `SetCursorLock(true)` + 이동·회전 (현재 구조 유지).

`Inter_Manager` 변경:

- `StartInterrogation()` 성공 경로에서 `UIFocus.Acquire(this)`; `EndInterrogationRoutine` 마지막(조작 복구 시점)에서 `UIFocus.Release(this)`; `Start()` 에서 `UIFocus.Release(this)` (재시작 안전).
- `Update` 의 `UpdatePlayerControlState()` 호출과 `isUIActive` 매 프레임 대입을 **제거**한다. `MoveToSeatRoutine`·`EndInterrogationRoutine`·`Start` 의 `playerController.isUIActive = …` 직접 대입도 제거한다 (`SetCursorLock` 직접 호출도 제거 — 커서는 `PlayerController.Update` 가 다음 프레임에 맞춘다).
- `UpdatePlayerControlState()` 는 public 이므로 **시그니처를 남기되** 내용은 "선택 UI·심문 패널이 열려 있는데 UIFocus 를 쥐고 있지 않으면 Acquire, 둘 다 닫혔고 심문 중이 아니면 Release" 로 바꾼다. 에디터에서 UI 를 수동으로 켜고 끌 때의 동기화 용도(기존 주석의 의도)만 남긴다. 호출은 `OnEnable`·`SetSuspectArrived`·`EndInterrogationRoutine` 등 상태 변화 시점에서만 한다.

### 3-3. 구현 지침

- `UIFocus` 는 MonoBehaviour 가 아니다. 씬 오브젝트·인스펙터 연결이 필요 없다.
- `OnChanged` 는 이번 라운드에서 구독자가 없어도 된다(다음 라운드에 `CanvasMouseController` 커서 텍스처 전환 등에 쓸 예정).
- `Inter_Manager.escapeBlockingPanels`·`endWithEscapeKey` 는 건드리지 않는다(ESC 종료 비활성 결정 유지).
- 라운드 1 이벤트 `OnInterrogationStarted/Ended` 발행 시점은 바꾸지 않는다.
- 회귀 확인: 심문 시작 → 선택 UI → 용의자 입장(이 구간에 `CanvasMouseController.OnDisable` 이 커서를 잠그지만 `PlayerController.Update` 가 다음 프레임에 다시 푼다 — 1프레임 깜빡임은 이번 라운드에서 허용) → 심문 패널 → 닫기 → 조작 복구. 라운드 1 과 눈에 띄는 차이가 없어야 한다.

### 3-4. 인스펙터 연결 메모 (보고서에 그대로 남길 것)

- `Main_Scene` 의 `CanvasMouseController` 2개(`InterUI`, `SuspectUI`)의 `playerController` 가 비활성 `Player (Office)` 를 가리킨다 → `Player (Interrogation)` 으로 재연결 (통합 세션). 재연결하면 이 컴포넌트가 쓰는 `isUIActive` 가 활성 플레이어에 반영되며, `IsBlocked = isUIActive || UIFocus` 이므로 심문 흐름과 충돌하지 않는다.
- Sleepyeon 전달(이번 라운드 코드 수정 없음, `Docs/204_rooms_notebook.md` 4장에 이미 기재): `RoomInventoryManager`·`NotebookManager` 를 Main 에 넣을 때 열기/닫기 시점에 `UIFocus.Acquire(this)/Release(this)` 를 호출하고 `Update` 의 매 프레임 커서 조작과 `Start` 의 패널 강제 활성화를 제거한다. `CanvasMouseController` 는 커서 텍스처만 담당하고 `isUIActive` 대입을 지운다. `NotebookManager.OnGUI` 의 ESC 전역 소비는 `Inter_Manager.IsInterrogating` 일 때 무시하도록 가드.

---

## 4. 통합 세션 작업: `Suspect.controller` 기립 전이 (코드 아님)

S2 범위 밖. 통합 세션이 에디터에서 애니메이션 에셋을 수정한다. S2-A 완료와 무관하게 진행 가능.

- 목표: `Sitting Idle` 에서 `isSitting == false` 일 때 일어나서 `Idle` 로 가는 전이. `SuspectEntrance.WaitForStandUp` 은 전이를 감지하면 최대 3초 기다리므로 코드 수정 불필요.
- 방법 (확정: **(a)** 를 먼저 적용하고, 역재생 품질이 나쁘면 (b) 로 교체):
  - (a) 새 상태 `Sit to Stand` = `Stand to Sit` 클립, Speed −1. 전이 `Sitting Idle → Sit to Stand` (조건 `isSitting == false`, Has Exit Time 끔, Duration 0.25) → `Idle` (Has Exit Time 켬, Exit Time 0.9). 에셋 추가 없이 가능하나 역재생 품질 확인 필요.
  - (b) Mixamo 에서 "Sit To Stand" 클립을 받아 `Assets/Jeong/Animation/` 에 추가하고 (a) 와 같은 전이 구성. 에셋은 정서윤이 준비.
- 어느 쪽이든 `UpperBodyTalk` 레이어 가중치는 `SuspectEntrance.LeaveChairRoutine` 이 0 으로 내리므로 상체 레이어는 손대지 않는다.
- 확인: Play Mode 에서 닫기 → 용의자가 일어나 걸어 나가는지, 콘솔에 `기립 전이가 없어 Idle 상태로 강제 전이` 로그가 **더 이상 없는지**.

---

## 5. 팀 전달 사항 (브레인·S2 가 수정하지 않음)

라운드 1 인계에서 이월. 각 폴더 문서의 "알려진 문제" 표와 동일하며 여기서는 목록만 둔다.

| # | 대상 | 내용 | 문서 |
|---|---|---|---|
| H3 | 서버 | `keyItems` 가 DB `item_id` 와 거의 매칭되지 않아 핵심 증거가 −5 처리됨. 유효 증거 표 확정 후 정확 일치로 교체 | `100_game_design.md` 4.3, `206_server.md` 5장 |
| H5 | 서버·지호 | `/api/suspects` ORDER BY 없음. 클라이언트는 인덱스 대신 `suspect_id` 로 `SuspectEntrance` 매칭 (S2-A 의 `SuspectEntrance.SuspectId` 를 쓰면 됨) | `203_suspect_items.md` 4장 |
| M3 | 지호 | `ChatManager.OnEvidenceJudged` 구독 → 슬롯 선택 해제 + `PostUseItem` | `203_suspect_items.md` 4장 |
| M4 | 슬립연 | `MouseInteractor1.cs` 파일명 ≠ 클래스명 | `204_rooms_notebook.md` 4장 |
| M5 | 통합 | 빌드 씬 목록의 존재하지 않는 `SampleScene` | `201_common.md` 1장 |
| M7 | 전원 | 서버 주소 하드코딩 4곳 → 공용 `ServerConfig` (⚠ 도입 시점) | `201_common.md` 4.3 |

---

## 6. 완료 기준 (두 세션 공통)

- 워크트리 배치모드 컴파일 error 0, warning 0 (기존 warning 은 증가하지 않음).
- 변경 파일은 `Assets/Jeong/Scripts/` 안에서만: S2-A `ChatManager.cs`, `SuspectEntrance.cs` / S2-B `PlayerController.cs`, `Inter_Manager.cs`, 신규 `UIFocus.cs`. 서로의 파일을 건드리지 않는다.
- 다른 폴더의 호출부(`SuspectManager`, `ItemSlot`, `CanvasMouseController`)가 쓰는 public 시그니처는 그대로 컴파일된다: `SetCurrentSuspect(string)`, `SelectItemForAttack`, `ClearSelectedItem`, `TriggerWalkToChair()`, `isUIActive`, `UpdatePlayerControlState()`.
- 보고서 `Docs/Reviews/<날짜>_S2_<세션>.md` 에 다음을 적는다: 택한 가정(⚠ 항목), 인스펙터 연결 메모(2-4, 3-4), 테스트한 시나리오, 수정하지 못한 것.
- Play Mode 시나리오 (S3 또는 통합 세션이 MCP 로 확인):
  1. E → 착석 → `swan` 선택 → 질문 → **swan 모델만** 말하기·감정 애니메이션이 재생된다 (다른 4명은 정지).
  2. 닫기 → 퇴장 → `director` 선택 → 질문 → director 모델에만 적용. 콘솔에 바인딩 로그 2줄.
  3. 심문 중 조작 불가·커서 표시, 종료 후 조작 가능·커서 잠김. `UIFocus.Count` 가 종료 후 0.
  4. 응답 대기 중 용의자 전환 → 애니메이션 미적용, `[대답 보류]` 로그 (라운드 1 회귀).

---

## 7. 세션 배포 (브레인 메모)

| 세션 | 입력 | 파일 |
|---|---|---|
| `[S2 애니바인딩]` | 이 문서 1-1, 2장, 6장 | `ChatManager.cs`, `SuspectEntrance.cs` |
| `[S2 UIFocus]` | 이 문서 1-2, 3장, 6장 | `PlayerController.cs`, `Inter_Manager.cs`, `UIFocus.cs` |
| `[S3 검증]` | 두 보고서 + 이 문서 6장 | 배치모드 컴파일, 리뷰 |
| `[통합]` | `Integration/Integration_<날짜>.md` (S3 후 브레인이 작성) | 패치 적용, 4장 컨트롤러 작업, 3-4 씬 재연결, MCP Play Mode |

두 S2 세션은 서로 다른 파일을 담당하므로 병렬 진행이 가능하다. 단, S2-A 의 `SuspectEntrance` 와 S2-B 의 `Inter_Manager` 는 서로를 호출하지 않는다(현재 `FindObjectOfType<Inter_Manager>()` 도착 통지는 그대로).

---

## 8. 브레인 검토 결과 (2026-09-10)

두 S2 결과 모두 **채택**. 코드 재작업 없음. 배치모드 컴파일 각각 error 0 / warning 0.

| 세션 | 워크트리 | 브랜치 | 변경 |
|---|---|---|---|
| `[S2 애니바인딩]` | `.claude/worktrees/fervent-moser-65826a` | `claude/fervent-moser-65826a` | `ChatManager.cs`, `SuspectEntrance.cs` (+99/−11). 보고서 `Docs/Reviews/2026-09-10_S2_SuspectBinding.md` |
| `[S2 UIFocus]` | `.claude/worktrees/jovial-jennings-a4882d` | `claude/jovial-jennings-a4882d` | `PlayerController.cs`, `Inter_Manager.cs` (+41/−21), 신규 `UIFocus.cs`(+`.meta`). 보고서 `Docs/Reviews/2026-09-10_S2_UIFocus.md` |

검토 메모:
- S2-A: 명세 2-2 그대로. 단 2-4 의 "`suspectId` 비워도 됨" 은 씬 구조와 맞지 않아 위와 같이 정정했다. 통합 시 5개 값을 반드시 입력해야 하며, 비우면 모든 응답이 "ID 불일치" 경고로 애니메이션을 건너뛴다.
- S2-B: 명세 3-2 그대로. `Inter_Manager` 에 `isUIActive`·`SetCursorLock` 참조가 남지 않았다. `Inter_UI.SetupInterrogationUI/HideUI` 가 `Cursor` 를 직접 만지는 4줄은 S2-B 범위 밖이라 남아 있다 — `PlayerController.Update` 가 다음 프레임에 덮어쓰므로 동작 문제는 없고, 라운드 3 정리 항목으로 이월.
- 두 패치는 서로 다른 파일만 건드리므로 합치기에 충돌이 없어야 한다. 합친 상태의 컴파일과 정적 리뷰는 S3 가 한다.
- 씬에는 `SuspectEntrance` 가 모델 5개 외에 `Suspect.prefab` 인스턴스(부모 `swan`·`reporter`·`screening`·`director` 등)에도 프리팹 내장으로 존재할 수 있다. `Inter_Manager.EndInterrogationRoutine` 은 `IsSeated/IsMoving` 인 것만 다루므로 영향 없지만, 통합 세션은 Play Mode 에서 `FindObjectsOfType<SuspectEntrance>().Length` 를 콘솔로 확인해 보고서에 적는다.
