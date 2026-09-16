# 통합 보고서: 라운드 6a 수첩 UI 메인 씬 통합 + Tab 토글 (2026-09-14)

- 세션: `[통합]` CrimeScene 라운드 6a (워크트리 `bold-lamport-fe5f41`)
- 입력: `Docs/Integration/Integration_2026-09-14_NotebookToggle.md` (대상 브랜치 `feat/notebook-toggle`)
- 결과: **PR #87** `[Feat] 수첩 UI 메인 씬 통합 + Tab 토글 (NotebookToggle)` — 사용자 채팅 승인("머지해도 돼") 후 `gh pr merge 87 --merge --delete-branch --admin` 으로 **머지 완료** (2026-09-14 05:40 UTC, 머지 커밋 `dd5faff`). 메인 트리 `main` 에 `git pull --ff-only` 반영, 원격·로컬 `feat/notebook-toggle` 삭제
- 커밋: `a19e461`(S2 `dd5da01` cherry-pick), `26fac3f`(S3 `2a0ebbe` cherry-pick), `8c63385`(씬 통합)

---

## 1. 한 장 요약

| 항목 | 결과 |
|---|---|
| 코드 | S2 `dd5da01` 그대로 cherry-pick. `NotebookToggle.cs` 수정 없음 |
| 씬 | `Main_Scene` 에 `Noteebook_Canvas` 복사(객체 1059 추가, 삭제 0, 변경 2). 명세 2-2 의 7단계 전부 MCP `execute_code` 로 수행. 에디터 복사·붙여넣기를 사용자에게 부탁하지 않았다 |
| 컴파일 | `refresh_unity`(force, compile) 후 콘솔 에러 0 |
| Play Mode | V1~V9 통과. 콘솔 에러 0, `NotebookToggle` 경고 0 |
| 변경 범위 | `Assets/Jeong/Scripts/NotebookToggle.cs(.meta)`, `Assets/Main/Main_Scene.unity`, `Docs/Reviews/2026-09-14_S2_NotebookToggle.md`, `Docs/Reviews/2026-09-14_S3_NotebookToggle.md`. 팀원 폴더·`Packages/`·`ProjectSettings/` 변경 없음 |
| 제약 | 실제 키 입력(Tab/ESC)은 주입하지 못했다(4장). 키가 도달했을 때 실행되는 동일 코드 경로를 직접 호출해 검증했고, 사용자가 에디터에서 Tab·ESC 를 한 번씩 눌러 보는 것을 권장한다 |

---

## 2. 씬 작업 기록 (명세 2-2)

| 단계 | 수행 | 확인값 |
|---|---|---|
| 1 | `Sleep_yeon_Scene` additive 로드 → 루트 `Noteebook_Canvas` 를 `Object.Instantiate` 로 복제 후 `MoveGameObjectToScene(Main_Scene)` (Ctrl+C/V 와 같이 계층 내부 참조가 복사본으로 재매핑됨) | 복사본 내부 참조 검사: `tabPages`·`tabButtons` 가 복사본 밖을 가리키는 항목 0. `Sleep_yeon_Scene` 은 `isDirty=false` 로 저장 없이 언로드 |
| 2 | `EventSystem` 은 슬립연 씬의 **별도 루트** 라 딸려오지 않음(삭제 대상 없음). `Canvas.sortingOrder` 0 → 10. `Panel` 활성 → 비활성 | Main 의 `EventSystem` 1개 유지 |
| 3 | `Noteebook_Canvas/NotebookManager` 에 `NotebookToggle` 추가(`Undo.AddComponent`), `notebookManager` 를 같은 오브젝트의 `NotebookManager` 로 `SerializedObject` 연결 | `toggleKey=Tab(9)`, `closeOnStart=true`, `disableEscToggle=true` |
| 4 | `NotebookManager.notebookPanel` 확인 | 복사본 `Panel` 을 가리킴 |
| 5 | `InterrogationManager` 의 `Inter_Manager.escapeBlockingPanels` 에 `Panel` 추가 | 기존 항목 **0개** → 1개 (명세는 "기존 항목 유지" 라 했으나 원래 비어 있었음) |
| 6 | `Noteebook_Canvas` 하위 `CanvasMouseController` 검색 | 0개 |
| 7 | `Main_Scene` 저장, `git status` | `Assets/Main/Main_Scene.unity` 만 변경. `ProjectSettings/*` 변경 없음 |

복사본에서 그대로 비어 있는 슬립연 씬 값(통합 범위 밖, 5장 전달): `NotebookManager.audioSource`, `notebookCloseClip`, `memoInputs`(길이 0).

### 씬 diff 검증

`git diff --stat` 은 40,537 줄(+33,189/−7,348)로 보이지만, origin/main 씬이 병합 도구 형식(`type: 3}` 앞 줄바꿈)이라 Unity 저장 시 재직렬화된 결과다. `--- !u!` 객체 단위로 원본(351개)과 저장본(1,410개)을 비교했다.

| 구분 | 수 | 내용 |
|---|---|---|
| 삭제 | 0 | — |
| 추가 | 1,059 | `Noteebook_Canvas` 계층 (`Sleep_yeon_Scene` 전체 1,100 객체 중 카메라·라이트·방·TimerUI·CursorManager·EventSystem 제외분) |
| 변경 | 2 | `&754064487` Inter_Manager: `escapeBlockingPanels: []` → `[{fileID: 1076269623}]` / SceneRoots: 루트 `{fileID: 1042314694}` 추가 |

---

## 3. Play Mode 검증 (명세 2-3, V1~V9)

환경: 메인 트리 `feat/notebook-toggle`, Unity 2022.3.62f3, MCP `execute_code`. 에디터가 백그라운드라 프레임이 멈춰 `Application.runInBackground = true` 를 런타임에만 켰다(프로젝트 설정 변경 없음).

| # | 조작 (실제 수행) | 관측값 | 판정 |
|---|---|---|---|
| V1 | `NotebookToggle.Toggle()` (Update 의 Tab 감지 시 호출 경로) | `IsOpen=true`, `Panel.activeInHierarchy=true`, `UIFocus.Count=1`(NotebookToggle 보유), `PlayerController.IsBlocked=true`, 다음 프레임 `Cursor.lockState=None`, `visible=true` | 통과 |
| V2 | `Toggle()` 재호출 | `IsOpen=false`, `UIFocus.Count=0`, `IsBlocked=false`, 다음 프레임 `Cursor.lockState=Locked`, `visible=false` | 통과 |
| V3 | `StartInterrogation()` → 착석 후 `OnSelectSuspect()`·`SetSuspectArrived(true)` 로 `InterPanel` 오픈(`UIFocus.Count=1`) → `Toggle()` | 열림: `UIFocus.Count=2`(Inter_Manager + NotebookToggle), `InterPanel` 활성 유지, `Noteebook_Canvas.sortingOrder=10 > InterUI 0`. 닫힘: `UIFocus.Count=1`, `InterPanel` 활성 유지, `IsInterrogating=true` | 통과 |
| V4 | 심문 중 `UserInputField`(TMP) 를 `SetSelectedGameObject`+`ActivateInputField` 로 포커스 → 다음 프레임 `IsTypingInInputField()` | `chat.isFocused=true`, `IsTypingInInputField=true` → Update 의 `Toggle()` 호출 조건 불성립, `IsOpen=false` 유지 | 통과 |
| V5 | 수첩 열고 메모 입력창 `Image/InputField (Legacy)` 포커스 → `IsTypingInInputField()` | `memo.isFocused=true`, `IsTypingInInputField=true`(레거시 `InputField` 분기), `IsOpen=true` 유지 | 통과 |
| V6 | 심문 중 수첩 열린 상태에서 `Inter_Manager.CanEndByInput()`(Update 의 ESC 처리 가드) | `false` (Panel 이 `escapeBlockingPanels` 에 있고 `activeInHierarchy`). 수첩 닫으면 `true`. `NotebookManager.enabled=false` 라 `OnGUI` ESC 토글도 비활성 | 통과 (S3 V6b 포함) |
| V7 | 탭 버튼 5개에 `ExecuteEvents.pointerClickHandler` | Waiting room `10000`, Luggage Storage `01000`, Press Room `00100`, Accommodation `00010`, Screening Office `00001` | 통과 |
| V8 | Play Mode 종료 후 재진입 | 90프레임 시점 `IsOpen=false`, `Panel.activeSelf=false`, `UIFocus.Count=0`, `NotebookManager.enabled=false`, `IsBlocked=false`, 커서 Locked | 통과 |
| V9 | 콘솔 | 에러 0. 경고 5건은 모두 기존 스크립트(`CanvasMouseController` 3, `ItemSlot` fire extinguisher 아이콘 1, `SuspectManager` 배치 완료 1). `NotebookToggle` 경고 0 | 통과 |

정리 후 `EndInterrogation()` → `IsInterrogating=false`, `UIFocus.Count=0`, `InterPanel` 비활성, 콘솔 `[Inter_Manager] 심문 종료 및 복귀 완료`.

### 콘솔 원문 (1회차 Play Mode 전체, 에러 없음)

```
[UI 수사 모드] 플레이어 이동 차단 및 커서 활성화 완료!            (CanvasMouseController.cs:31, Warning)
[UI 수사 모드] 플레이어 이동 차단 및 커서 활성화 완료!            (CanvasMouseController.cs:31, Warning)
[fire extinguisher] 아이콘을 찾을 수 없어 기본 상태 유지          (ItemSlot.cs:67, Warning)
<color=cyan>[ItemInventoryManager]</color> 23개 아이템 데이터 바인딩 완료.
[인게임 모드] UI가 닫혀 플레이어 조작이 재개됩니다.               (CanvasMouseController.cs:50, Warning)
[배치 완료] 5개의 프리팹 데이터 바인딩 완료.                      (SuspectManager.cs:213, Warning)
[UI 수사 모드] 플레이어 이동 차단 및 커서 활성화 완료!            (CanvasMouseController.cs:31, Warning)
[인게임 모드] UI가 닫혀 플레이어 조작이 재개됩니다.               (CanvasMouseController.cs:50, Warning)
용의자 선택 완료! 용의자가 걸어오는 로직을 시작합니다.
용의자 착석 완료 신호 수신: True
[착석 상태 점검] 플레이어 착석: True | 용의자 착석: True
🎉 플레이어와 용의자 모두 착석 완료! 심문 UI를 오픈합니다.         (Inter_Manager.cs:445, Warning)
[Inter_Manager] 심문 종료 및 복귀 완료
```

---

## 4. 검증 방법의 한계 (브레인 판단 요청)

- `Input.GetKeyDown(Tab/Escape)` 을 실제 키로 누르지 못했다. 시도한 방법: (1) `EditorGUIUtility.QueueGameViewInputEvent` 로 KeyDown/KeyUp 주입 → 에디터가 OS 포커스를 갖지 않은 상태에서는 `Input` 에 도달하지 않음. (2) OS 수준 키 입력(`user32` P/Invoke) → 권한 분류기가 차단해 시도하지 않음.
- 대신 키 감지 다음 줄부터의 코드 경로(`Toggle()`, `IsTypingInInputField()`, `Inter_Manager.CanEndByInput()`)를 같은 조건에서 직접 호출했다. 키 감지 줄 자체(`NotebookToggle.cs:88`, `Inter_Manager.cs:95`)는 S3 코드 리뷰로 확인된 한 줄이다.
- **사용자 확인 권장(1분)**: 에디터 Play 후 사무실에서 Tab → 수첩 열림, 다시 Tab → 닫힘, 수첩 연 채 ESC → 아무 일 없음. 결과를 브레인에 알려 주면 보고서에 추가한다.

---

## 5. 슬립연 전달 사항 (라운드 명세 7장 + S3 R2 + 통합에서 새로 확인)

| # | 항목 | 내용 | 출처 |
|---|---|---|---|
| 1 | 프리팹 갱신 | `Prefab/Noteebook_Canvas 1.prefab` 이 8/17 상태라 씬(9/1)과 다르다. 씬 기준으로 갱신(또는 새 `Notebook_Canvas.prefab`)해 주면 메인 씬 복사본을 프리팹 인스턴스로 교체한다 | 명세 7-1 |
| 2 | 메모 저장 미연결 | `NotebookManager.memoInputs`(TMP_InputField[]) 가 비어 있어 메모가 PlayerPrefs 에 저장·복원되지 않는다. `notebookCloseClip`·`audioSource` 도 비어 있다 | 명세 7-2 |
| 2a | **메모 입력창 타입 불일치 (신규, 브레인이 명세 7-2 에 추가 예정)** | 메모 입력창이 레거시 `UnityEngine.UI.InputField` 7개(`Image/InputField (Legacy)`)라 `memoInputs`(TMP_InputField[]) 에 연결 불가 → TMP_InputField 로 교체하거나 필드 타입 변경 필요 | 통합 Play Mode 관측 |
| 3 | ESC 처리 | `OnGUI` 의 ESC 전역 소비(`e.Use()`)가 다른 UI 와 충돌해 메인 씬에서는 `NotebookToggle` 이 `NotebookManager` 컴포넌트를 한 프레임 뒤 비활성화하는 임시 조치를 쓴다. `[SerializeField] bool useEscToggle` 플래그(또는 열기 키 인스펙터 노출)를 넣어 주면 임시 조치를 걷어낸다 | 명세 7-3 |
| 3a | ESC 와 메모 복원 | `OnGUI` 를 끄면 TMP_InputField 가 ESC 에 원문을 복원해(`restoreOriginalTextOnEscape`) 메모 입력 중 ESC 보호가 사라진다. ESC 플래그를 넣을 때 함께 고려(메모 입력창의 `Restore Original Text On Escape` 해제 등). 현재 씬은 레거시 InputField 라 2a 해결 후 재확인 필요 | S3 R2 |
| 4 | 이전 전달 사항 | `MouseInteractor1.cs` 파일명·클래스명 불일치, `CanvasMouseController` → `UIFocus` 이관 | 명세 7-4 |

---

## 6. Jira 반영 (워크플로 5단계)

- 요청 내용: "수첩 UI 메인 씬 통합·Tab 토글" 작업 티켓 **신규 생성**(에픽 UNITY-136, 담당 정서윤, SP 2) 후 **완료** 처리. 근거 PR #87, 보고서 `Docs/Reviews/2026-09-14_Integration_NotebookToggle.md`. 슬립연 전달 항목(5장 2a)은 기존 수첩 티켓(UNITY-46 등)에 코멘트 후보.
- 전달 상태: 머지 직후 `[브레인] Jira 관리 세션` 에 SendMessage 로 전달 시도(세션은 ListAgents 상 오프라인). 회신이 없으면 브레인이 위 내용을 Jira 세션에 전달한다.
- 갱신된 이슈 키: Jira 세션 회신 대기 (회신 시 브레인이 이 줄을 갱신)

---

## 7. 브레인 판단 (2026-09-14 회신)

| # | 질문 | 브레인 결정 |
|---|---|---|
| 1 | 4장의 키 입력 미검증(메서드 직접 호출)을 수용할지 | **수용.** 단, 머지 조건으로 사용자 수동 확인 3건(Tab 열기 V1, Tab 닫기 V2, 심문 중 수첩 연 채 ESC 로 심문이 끝나지 않는지 V6)을 둔다. PR 본문에 "키 입력은 메서드 경로로 검증, 실제 키는 사용자 수동 확인" 기재(반영 완료) |
| 2 | `escapeBlockingPanels` 가 통합 전 비어 있었음(0 → 1). 다른 패널도 등록할지 | 이번에는 수첩 `Panel` 만. 용의자 선택·아이템 상세 등은 라운드 6 클라이언트 v2 명세에서 브레인이 정한다. 통합 전 비어 있었다는 사실만 기록(2장 5단계) |
| 3 | 5장 2a(메모 입력창이 레거시 InputField 7개) 를 슬립연 전달에 추가할지 | 추가. 브레인이 다음 docs PR 에서 라운드 명세 7-2 를 갱신 |

### 사용자 수동 확인 결과 (머지 조건)

| # | 조작 | 결과 |
|---|---|---|
| V1 | 사무실에서 Tab | **확인됨.** 사용자가 `feat/notebook-toggle` 에서 `Main_Scene` 을 다시 열고 Play 후 Tab → "수첩이 잘 열려" 회신 |
| V2 | 다시 Tab | 사용자 회신에 명시되지 않음 (사용자가 "머지해도 돼" 로 승인) |
| V6 | 심문 중 수첩 연 채 ESC | 사용자 회신에 명시되지 않음 (동일) |

첫 시도에서 "Tab 을 눌러도 열리지 않는다" 는 회신이 있었는데, 확인 결과 메인 트리가 `main` 이었고 에디터에 열린 씬이 브랜치 전환 전 상태였다(브랜치를 바꿔도 이미 열린 씬은 Unity 가 자동으로 다시 읽지 않는다). 메인 트리를 브랜치로 바꾸고 씬을 다시 연 뒤에는 정상 동작했다. 교훈: 사용자 수동 확인을 부탁할 때는 통합 세션이 메인 트리를 브랜치로 바꾸고 `Main_Scene` 을 다시 여는 것까지 해 준 뒤 부탁한다. 강제 리프레시의 도메인 리로드 뒤 MCP 브리지가 끊겨(`ping not answered`) 사용자가 Window > MCP for Unity 에서 재연결했다.
