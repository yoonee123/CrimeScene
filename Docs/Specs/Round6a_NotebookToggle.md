# 명세: 라운드 6a 수첩 UI 메인 씬 통합 + Tab 토글 (Round6a_NotebookToggle)

- 작성: `[브레인] CrimeScene`, 2026-09-14. 상태: **완료** (PR #87 머지 dd5faff, 통합 보고서 `Reviews/2026-09-14_Integration_NotebookToggle.md`). 결정 3건은 브레인 권고대로. 후속: 슬립연 전달 7장, `escapeBlockingPanels` 다른 패널 등록은 라운드 6 명세에서.
- 목적: 슬립연의 수첩 UI(`NotebookManager`, `Noteebook_Canvas`)를 `Main_Scene` 에 넣고 **Tab 키**로 열고 닫는다.
- 범위: S2 는 `Assets/Jeong/Scripts/NotebookToggle.cs` **한 파일**만 만든다. 씬 작업(캔버스 복사·참조 연결)은 통합 세션. `Assets/Sleepyeon/**` 는 읽기만 하고 수정하지 않는다(요청 사항은 7장).
- 입력 근거: `Assets/Sleepyeon/SourceCode/NotebookManager.cs`(origin/main), `Docs/204_rooms_notebook.md`, `Assets/Jeong/Scripts/{UIFocus,PlayerController,Inter_Manager}.cs`, `Main_Scene` 캔버스 구성.

---

## 0. 한 장 요약

| 항목 | 결정 |
|---|---|
| 토글 키 | `Tab` (`KeyCode.Tab`, 레거시 Input). 인스펙터에서 바꿀 수 있게 `[SerializeField] KeyCode toggleKey` |
| 열기·닫기 | `NotebookManager.OpenNotebook()` / `CloseNotebook()` 공개 API 호출. 열려 있는지는 `notebookManager.notebookPanel.activeSelf` |
| 조작 차단·커서 | 열 때 `UIFocus.Acquire(this)`, 닫을 때 `Release(this)`. 커서는 `PlayerController.IsBlocked` 가 처리하므로 **커서 코드 없음** |
| 입력창 보호 | `EventSystem.current.currentSelectedGameObject` 가 포커스된 `TMP_InputField`(또는 `InputField`)이면 Tab 무시. 채팅 입력·메모 입력 중 오작동 방지 |
| 심문 중 | 허용. 수첩 캔버스 `sortingOrder = 10` (SuspectUI·InterUI 는 0) 으로 심문 UI 위에 그린다 |
| ESC | `NotebookManager.OnGUI` 가 ESC 를 전역 소비해 수첩을 여닫는 문제(204 H2). **임시 조치**: `NotebookToggle` 이 `NotebookManager.Start` 가 끝난 다음 프레임에 그 컴포넌트를 `enabled = false` 로 꺼 `OnGUI` 를 멈춘다(공개 메서드는 그대로 호출 가능). 정식 조치는 슬립연에게 요청(7장). 인스펙터 `disableEscToggle`(기본 true) |
| 시작 상태 | 씬 시작 시 수첩 패널은 닫힘. 스크립트도 `Start` 에서 `closeOnStart`(기본 true)면 패널을 끈다 |
| 동기화 | 다른 경로(슬립연 UI 의 닫기 버튼 등)로 패널이 닫히거나 열려도 `UIFocus` 상태가 어긋나지 않게 매 프레임 `panel.activeSelf` 와 `UIFocus.IsHeldBy(this)` 를 맞춘다 |
| 씬 소스 | 통합 세션이 `Sleep_yeon_Scene` 의 `Noteebook_Canvas` 계층을 `Main_Scene` 으로 복사(프리팹 `Noteebook_Canvas 1.prefab` 은 8/17 로 오래됨). 프리팹 갱신 후 교체는 후속 |

---

## 1. `NotebookToggle.cs` 인터페이스 (S2)

```csharp
// 수첩 UI 를 단축키로 열고 닫는다. 슬립연의 NotebookManager 공개 API 만 호출한다.
public class NotebookToggle : MonoBehaviour
{
    [SerializeField] private NotebookManager notebookManager;   // 비어 있으면 FindObjectOfType 로 보완 (프로젝트 관례)
    [SerializeField] private KeyCode toggleKey = KeyCode.Tab;
    [SerializeField] private bool closeOnStart = true;          // 씬 시작 시 패널을 닫는다
    [SerializeField] private bool disableEscToggle = true;      // NotebookManager 의 ESC OnGUI 를 막는다 (컴포넌트 비활성화)

    public bool IsOpen { get; }            // notebookPanel.activeSelf
    public void Open();                    // OpenNotebook + UIFocus.Acquire(this)
    public void Close();                   // CloseNotebook + UIFocus.Release(this)
    public void Toggle();
}
```

동작 규칙:
1. `Start`: 참조 보완 → `closeOnStart` 면 `notebookPanel.SetActive(false)` → `disableEscToggle` 면 코루틴으로 **한 프레임 대기 후** `notebookManager.enabled = false` (그 사이 `NotebookManager.Start` 가 탭 버튼 리스너·메모 로드를 끝낸다). 비활성화 시 `OnDisable` 이 메모를 저장하는 것은 무해.
2. `Update`: `Input.GetKeyDown(toggleKey)` 이고 `IsTypingInInputField()` 가 false 면 `Toggle()`. 그 뒤 `SyncFocus()`: 패널이 열려 있는데 `!UIFocus.IsHeldBy(this)` 면 `Acquire`, 닫혀 있는데 `IsHeldBy` 면 `Release`.
3. `IsTypingInInputField()`: `EventSystem.current?.currentSelectedGameObject` 에서 `TMP_InputField`(`isFocused`) 또는 `UnityEngine.UI.InputField`(`isFocused`) 를 찾아 true/false.
4. `OnDisable`/`OnDestroy`: `UIFocus.IsHeldBy(this)` 면 `Release(this)` (포커스 잔존 방지).
5. `notebookManager` 또는 `notebookPanel` 이 null 이면 `Debug.LogWarning` 한 번 내고 `Update` 는 아무것도 하지 않는다.
6. `Inter_Manager`·`ChatManager` 를 참조하지 않는다. 심문 중 판단 불필요(허용).
7. 규약: 네임스페이스 없음, 주석 한국어, 이모지 없음, `[SerializeField] private`, 코루틴 핸들로 정지.

---

## 2. 씬 작업 (통합 세션, `Integration_<날짜>_NotebookToggle.md` 에서 상세)

1. `Sleep_yeon_Scene` 을 additive 로 열어 루트 `Noteebook_Canvas`(자식 `NotebookManager` 오브젝트 포함) 를 복사해 `Main_Scene` 루트에 붙인다. 이름은 그대로 둔다(슬립연 프리팹 교체 시 대응 쉽게).
2. `Noteebook_Canvas` 의 `Canvas.sortingOrder = 10`. `EventSystem` 은 `Main_Scene` 의 것 하나만 남긴다(복사본에 딸려오면 삭제).
3. `NotebookManager` 오브젝트에 `NotebookToggle` 추가, `notebookManager` 참조 연결. 패널(`Panel`)은 비활성으로 저장.
4. `Player (Office)`·`Player (Interrogation)` 의 `PlayerController` 는 이미 `UIFocus` 를 본다. 추가 연결 없음.
5. 슬립연 캔버스에 `CanvasMouseController` 가 없음을 확인(있으면 제거 — `UIFocus` 와 이중 제어).

---

## 3. 검증 시나리오 (S3 코드 리뷰 + 통합 Play Mode)

| # | 조작 | 기대 |
|---|---|---|
| V1 | 사무실에서 Tab | 수첩 열림, 플레이어 이동·회전 멈춤, 커서 보임 |
| V2 | 다시 Tab | 수첩 닫힘, 조작 재개, 커서 잠김 |
| V3 | 심문 중(채팅 패널 열림) Tab | 수첩이 채팅 UI **위에** 열림. 닫으면 채팅 UI 는 그대로, 조작 차단 유지(`UIFocus.Count` 가 2→1) |
| V4 | 채팅 입력창에 커서를 두고 Tab | 수첩 안 열림, 입력창에 포커스 유지 |
| V5 | 수첩 메모 입력창에 커서를 두고 Tab | 수첩 안 닫힘 |
| V6 | 수첩 열린 상태에서 ESC | 아무 일 없음(`disableEscToggle`). 콘솔 경고 없음 |
| V7 | 수첩 탭 버튼 5개 클릭 | 페이지 전환 동작(`NotebookManager.Start` 리스너가 살아 있음) |
| V8 | 수첩 열고 Play Mode 종료·재시작 | 시작 시 닫혀 있음, `UIFocus.Count == 0` |
| V9 | 콘솔 | 에러 0, `NotebookToggle` 경고 0 |

S3 는 코드 리뷰(포커스 동기화, null 처리, 코루틴 정지, `EventSystem` null)와 컴파일 확인. Play Mode 는 통합 세션(Unity MCP).

---

## 4. 라운드 분할

| 단계 | 세션 | 산출물 |
|---|---|---|
| 6a-1 | `[S2 수첩토글]` | `Assets/Jeong/Scripts/NotebookToggle.cs`, 보고서 `Docs/Reviews/<날짜>_S2_NotebookToggle.md`(인스펙터 연결 메모 포함) |
| 6a-2 | `[S3 검증]` | 컴파일(배치모드 또는 MCP)·리뷰 보고서 |
| 6a-3 | `[통합]` | 브레인의 `Integration_<날짜>_NotebookToggle.md`(첫 항목 `- 대상 브랜치: feat/notebook-toggle`)대로 씬 작업·Play Mode V1~V9·PR → 사용자 승인 후 머지 → 5단계 Jira |

---

## 5. Jira

수첩 관련 기존 티켓(UNITY-46 수첩 증거 리스트 등)과 별개로 "수첩 UI 메인 씬 통합·Tab 토글" 작업 티켓이 필요하다. 통합 명세 5단계에서 Jira 세션이 찾거나 만든다(에픽 UNITY-136 UI 추정, 담당 정서윤, SP 2).

---

## 6. 하지 말 것

- `Assets/Sleepyeon/**` 수정(`NotebookManager.cs`, 프리팹, 씬). 문제는 7장으로 전달.
- 커서 잠금·`isUIActive` 직접 조작.
- `Main_Scene` 편집(S2·S3). 씬은 통합 세션만.

---

## 7. 슬립연에게 전달 (브레인이 정리, 사용자가 전달)

1. **프리팹 갱신**: `Prefab/Noteebook_Canvas 1.prefab` 이 8/17 상태라 씬(9/1)과 다르다. 씬 기준으로 프리팹을 갱신(또는 새 프리팹 `Notebook_Canvas.prefab`)해 주면 메인 씬의 복사본을 프리팹 인스턴스로 교체한다.
2. **메모 저장 미연결**: 씬의 `NotebookManager.memoInputs` 가 비어 있어 메모가 `PlayerPrefs` 에 저장·복원되지 않는다. 탭 순서대로 `TMP_InputField` 5개를 연결해야 한다. `notebookCloseClip` 도 비어 있다.
   - (통합 시 확인, 2026-09-14) 씬의 메모 입력창은 **레거시 `UnityEngine.UI.InputField` 7개**라 `memoInputs`(`TMP_InputField[]`) 에 연결할 수 없다. 입력창을 `TMP_InputField` 로 교체하거나 `memoInputs` 타입을 바꿔야 메모 저장이 동작한다.
3. **ESC 처리**: `OnGUI` 의 ESC 전역 소비(`e.Use()`)가 다른 UI 와 충돌한다. 우리 쪽 임시 조치로 `OnGUI` 를 끄면 `TMP_InputField` 가 ESC 에 원문을 복원하는 기본 동작도 되살아나므로(S3 R2), 플래그를 넣을 때 입력창 ESC 보호를 함께 고려해 달라. `[SerializeField] bool useEscToggle` 플래그를 두거나, 열기 키를 인스펙터로 빼 주면 우리 쪽 임시 조치(컴포넌트 비활성화)를 걷어낸다.
4. `MouseInteractor1.cs` 파일명·클래스명 불일치, `CanvasMouseController` → `UIFocus` 이관은 이전 전달 사항 그대로.
