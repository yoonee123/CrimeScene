# S2 보고서: 수첩 Tab 토글 (Round6a_NotebookToggle)

- 세션: `[S2 수첩토글] CrimeScene 수첩 Tab 토글 스크립트 구현`, 2026-09-14
- 입력: `CLAUDE.md` (2장, 5장, 6-3, 6-5), `Docs/Specs/Round6a_NotebookToggle.md` (확정 2026-09-14)
- 참고(읽기만): `Assets/Sleepyeon/SourceCode/NotebookManager.cs`, `Assets/Jeong/Scripts/{UIFocus,PlayerController,Inter_Manager}.cs`, `Docs/204_rooms_notebook.md`
- 기준 코드: origin/main `f952f9d` (워크트리 HEAD 동일, 브랜치 `claude/hopeful-knuth-91909c`)
- 변경 파일: `Assets/Jeong/Scripts/NotebookToggle.cs` **한 파일 신규**. 배치모드 컴파일 중 Unity 가 생성한 `NotebookToggle.cs.meta` 도 함께 둔다(3장). 씬·프리팹·`Assets/Sleepyeon/**`·다른 Jeong 스크립트는 건드리지 않았다.
- 푸시·PR 하지 않았다. 워크트리 경로: `C:\Unity\Workspace\CrimeScene\.claude\worktrees\hopeful-knuth-91909c`

---

## 1. 파일 요약 (`NotebookToggle.cs`, 258줄)

| 줄 | 내용 |
|---|---|
| 1~5 | `using System.Collections; TMPro; UnityEngine; UnityEngine.EventSystems; UnityEngine.UI;` |
| 14 | `public class NotebookToggle : MonoBehaviour` (네임스페이스 없음) |
| 18~28 | `[SerializeField] private` 필드 4개: `notebookManager`, `toggleKey = KeyCode.Tab`, `closeOnStart = true`, `disableEscToggle = true`. 각각 `[Tooltip]` |
| 31~34 | `Coroutine disableEscRoutine` 핸들, `bool warnedMissingReference` 경고 1회 플래그 |
| 39~50 | `public bool IsOpen` : 참조 유효하면 `notebookManager.notebookPanel.activeSelf`, 아니면 false |
| 52~78 | `Start`: `FindObjectOfType<NotebookManager>()` 보완 → 참조 없으면 경고 후 반환 → `closeOnStart` 면 `notebookPanel.SetActive(false)` → `disableEscToggle` 면 코루틴 시작·핸들 보관 |
| 80~94 | `Update`: 참조 없으면 경고(1회) 후 반환. `Input.GetKeyDown(toggleKey) && !IsTypingInInputField()` 면 `Toggle()`. 이어서 `SyncFocus()` |
| 96~105 | `OnDisable`: 코루틴 핸들 `StopCoroutine` 후 null, `ReleaseFocusIfHeld()` |
| 107~110 | `OnDestroy`: `ReleaseFocusIfHeld()` |
| 115~128 | `public void Open()`: `notebookManager.OpenNotebook()` → `UIFocus.Acquire(this)` |
| 130~143 | `public void Close()`: `notebookManager.CloseNotebook()` → `UIFocus.Release(this)` |
| 145~156 | `public void Toggle()`: `IsOpen ? Close() : Open()` |
| 161~171 | `DisableEscToggleRoutine`: `yield return null` 한 프레임 뒤 `notebookManager.enabled = false`, 핸들 null |
| 178~192 | `SyncFocus`: 패널 열림·`!IsHeldBy` 면 `Acquire`, 닫힘·`IsHeldBy` 면 `Release` |
| 197~227 | `IsTypingInInputField`: `EventSystem.current` null → false, `currentSelectedGameObject` null → false, `TMP_InputField.isFocused` 또는 `InputField.isFocused` |
| 229~232 | `HasValidReference`: `notebookManager != null && notebookManager.notebookPanel != null` |
| 237~246 | `WarnMissingReferenceOnce`: `Debug.LogWarning("[NotebookToggle] ...", this)` 한 번 |
| 251~257 | `ReleaseFocusIfHeld`: `UIFocus.IsHeldBy(this)` 면 `Release(this)` |

참조하는 외부 API: `NotebookManager.OpenNotebook()`, `CloseNotebook()`, `notebookPanel`(public 필드), `enabled`; `UIFocus.Acquire/Release/IsHeldBy`. `Inter_Manager`, `ChatManager`, `PlayerController`, `Cursor`, `isUIActive` 는 참조하지 않는다.

---

## 2. 명세 1장 동작 규칙 대조

| # | 명세 규칙 | 구현 (줄) | 판정 |
|---|---|---|---|
| 1 | `Start`: 참조 보완 → `closeOnStart` 면 `notebookPanel.SetActive(false)` → `disableEscToggle` 면 코루틴으로 한 프레임 대기 후 `notebookManager.enabled = false` | 55~58 `FindObjectOfType`, 67~70 `SetActive(false)`, 74~77 코루틴 시작, 161~171 `yield return null` 후 `enabled = false` | 준수. 패널을 `CloseNotebook()` 이 아니라 `SetActive(false)` 로 끄므로 시작 시 닫힘 효과음이 나지 않는다(명세 문구 그대로) |
| 2 | `Update`: `GetKeyDown(toggleKey)` 이고 타이핑 중 아니면 `Toggle()`, 이어서 `SyncFocus()` | 88~93 | 준수. `SyncFocus` 는 키 입력과 무관하게 매 프레임 호출 |
| 3 | `IsTypingInInputField`: `EventSystem.current?.currentSelectedGameObject` 에서 `TMP_InputField`/`InputField` 의 `isFocused` | 197~227 | 준수. `EventSystem` null·선택 오브젝트 null 모두 false |
| 4 | `OnDisable`/`OnDestroy`: `IsHeldBy(this)` 면 `Release(this)` | 96~110, 251~257 | 준수. `OnDisable` 은 코루틴 핸들도 정지 |
| 5 | `notebookManager`/`notebookPanel` null 이면 경고 1회, `Update` 무동작 | 60~64, 82~86, 237~246 | 준수. `Open/Close` 도 같은 가드로 무동작 |
| 6 | `Inter_Manager`·`ChatManager` 참조 없음, 심문 중 판단 없음 | 파일 전체 | 준수 |
| 7 | 네임스페이스 없음, 한국어 주석, 이모지 없음, `[SerializeField] private`, 코루틴 핸들 정지 | 14, 18~28, 31, 98~103 | 준수. `StopCoroutine(Coroutine)` 오버로드 사용 |

인터페이스(명세 1장 코드 블록)와의 대조: 필드 4개 이름·기본값 동일, `IsOpen` 읽기 전용 프로퍼티, `Open/Close/Toggle` public void. 추가된 public 멤버 없음.

---

## 3. 컴파일 결과

배치모드 컴파일을 이 워크트리에서 실행했다. 워크트리에 `Library` 가 없어 첫 임포트를 포함해 약 3분 걸렸다.

```
"C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe" -batchmode -quit -nographics
  -projectPath C:\Unity\Workspace\CrimeScene\.claude\worktrees\hopeful-knuth-91909c
  -logFile <스크래치패드>\compile.log
```

| 항목 | 결과 |
|---|---|
| 종료 코드 | 0 (`Exiting batchmode successfully now!`, 22481행) |
| `error CS` | 0건 |
| `warning CS` | 0건 |
| `Assembly-CSharp.dll` 빌드 | 1872행 `Csc Library/Bee/artifacts/1900b0aE.dag/Assembly-CSharp.dll` 1회, ILPostProcess 완료 |
| `NotebookToggle` 포함 | `Library/ScriptAssemblies/Assembly-CSharp.dll` 에 `NotebookToggle` 문자열 존재(클래스 컴파일 확인) |
| 스크립트 임포트 | 12456행 `Start importing Assets/Jeong/Scripts/NotebookToggle.cs using Guid(1b75b7a4be3c88f4fac966f3b0ac19da)` |
| 컴파일 외 로그 | `[Licensing::Module] Error: Access token is unavailable` 1건 — 라이선스 토큰 갱신 실패로 컴파일과 무관(오프라인 배치모드에서 통상 발생) |

부수 효과와 처리:
- Unity 가 `Assets/Jeong/Scripts/NotebookToggle.cs.meta` 를 생성했다(guid `1b75b7a4be3c88f4fac966f3b0ac19da`, `MonoImporter` 기본값). 지시서는 에디터가 없어 `.meta` 를 만들지 말라고 했으나 에디터가 정상 생성한 파일이므로 **함께 커밋**한다. 통합 세션은 이 `.meta` 를 그대로 쓰면 된다(에디터에서 다시 생성하면 guid 가 달라지지만 아직 참조하는 씬·프리팹이 없어 어느 쪽이든 무해).
- Unity 가 `.vscode/settings.json`, `ProjectSettings/ShaderGraphSettings.asset` 도 건드렸다. 범위 밖이므로 `git checkout --` 으로 되돌렸다.
- `Library/` 는 `.gitignore` 대상이라 커밋에 포함되지 않는다.


---

## 4. 인스펙터 연결 메모 (통합 세션)

명세 2장 3항에 해당한다. `Main_Scene` 에 `Noteebook_Canvas` 를 복사한 뒤:

| 대상 | 작업 |
|---|---|
| `Noteebook_Canvas/NotebookManager` 오브젝트 | `Add Component` → `NotebookToggle` |
| `NotebookToggle.notebookManager` | 같은 오브젝트의 `NotebookManager` 컴포넌트를 드래그. 비워 두면 `Start` 에서 `FindObjectOfType` 로 찾지만, 씬에 `NotebookManager` 가 둘 이상이면 어느 것이 잡힐지 보장되지 않으므로 **명시 연결 권장** |
| `NotebookToggle.toggleKey` | 기본 `Tab` 그대로 |
| `NotebookToggle.closeOnStart` | 기본 `true` 그대로. 패널(`Panel`)은 씬에 비활성으로 저장하면 이 옵션은 안전망 역할만 한다 |
| `NotebookToggle.disableEscToggle` | 기본 `true` 그대로 (ESC 전역 소비 임시 차단). 슬립연이 `NotebookManager` 에 ESC 플래그를 넣어 주면 `false` 로 돌리고 임시 조치를 걷어낸다 |
| `NotebookManager.notebookPanel` | 이미 슬립연 씬에서 연결되어 있어야 한다. 비어 있으면 `NotebookToggle` 이 경고 한 줄 내고 동작하지 않으므로 Play Mode 진입 직후 콘솔을 확인 |
| `Noteebook_Canvas` 의 `Canvas.sortingOrder` | 10 (명세 2장 2항, 스크립트와 무관) |

주의: `disableEscToggle` 이 켜져 있으면 Play Mode 두 번째 프레임부터 `NotebookManager` 컴포넌트 체크박스가 꺼진 상태로 보인다. 정상 동작이며 `OpenNotebook/CloseNotebook/SwitchTab` 은 비활성 컴포넌트에서도 호출된다(Unity 는 `enabled` 와 무관하게 일반 메서드 호출을 허용). 탭 버튼 리스너는 첫 프레임 `NotebookManager.Start` 에서 이미 등록된 뒤라 V7 은 살아 있다.

---

## 5. 명세와 다르게 한 점

없음. 명세에 없는 세부 결정 두 가지만 적어 둔다.

1. `IsOpen` 은 참조가 없으면 예외 대신 `false` 를 반환한다. 명세는 `notebookPanel.activeSelf` 라고만 적었고, 규칙 5(null 이면 무동작)와 맞추기 위해 가드를 넣었다.
2. `Open()`/`Close()` 도 `Update` 와 같은 null 가드를 둔다. 외부(다른 스크립트·UnityEvent)가 참조 연결 전에 호출해도 NRE 가 나지 않게 하기 위해서다.

---

## 6. 통합 세션 Play Mode 확인 항목 (명세 3장 그대로)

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

S3 검토 포인트(명세 3장): 포커스 동기화(`SyncFocus`, 178~192), null 처리(`HasValidReference`, 229~232), 코루틴 정지(`OnDisable`, 98~103), `EventSystem` null(199~203).

---

## 7. 다음 단계

- `[S3 검증]`: 이 파일 코드 리뷰 + 컴파일 재확인 → `Docs/Reviews/2026-09-14_S3_NotebookToggle.md`
- `[통합]`: 브레인의 `Integration_<날짜>_NotebookToggle.md`(`- 대상 브랜치: feat/notebook-toggle`) 대로 씬 작업·V1~V9 → PR → 사용자 승인 후 머지 → Jira
