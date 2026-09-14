# S3 검증 보고서: 수첩 Tab 토글 (Round6a_NotebookToggle)

- 세션: `[S3 검증] CrimeScene 수첩 Tab 토글(NotebookToggle) 코드 리뷰·컴파일 확인`, 2026-09-14
- 입력: `CLAUDE.md` (2장, 5장, 6-3, 6-5, 6-7), `Docs/Specs/Round6a_NotebookToggle.md` (확정 2026-09-14), S2 보고서 `Docs/Reviews/2026-09-14_S2_NotebookToggle.md`
- 참고(읽기만): `Assets/Sleepyeon/SourceCode/NotebookManager.cs`, `Assets/Sleepyeon/Sleep_yeon_Scene.unity`, `Assets/Jeong/Scripts/{UIFocus,PlayerController,Inter_Manager}.cs`, `Library/PackageCache/com.unity.textmeshpro@3.0.7/Scripts/Runtime/TMP_InputField.cs`
- 검증 대상: 브랜치 `claude/hopeful-knuth-91909c`, 커밋 `dd5da01` (base origin/main `f952f9d`). `git diff --stat origin/main claude/hopeful-knuth-91909c` = 신규 3파일, 400줄 추가, 삭제 0
  - `Assets/Jeong/Scripts/NotebookToggle.cs` (258줄)
  - `Assets/Jeong/Scripts/NotebookToggle.cs.meta` (guid `1b75b7a4be3c88f4fac966f3b0ac19da`)
  - `Docs/Reviews/2026-09-14_S2_NotebookToggle.md`
- 이 세션은 코드를 수정하지 않았다. S2 워크트리 파일도 수정하지 않았다(컴파일이 건드린 `.vscode/settings.json` 만 `git checkout --` 로 되돌림).

---

## 0. 판정 요약

| 항목 | 결과 |
|---|---|
| 컴파일 | 통과 (S2 워크트리 재컴파일 + 이 세션 워크트리 독립 컴파일, 둘 다 `error CS` 0 · `warning CS` 0) |
| 명세 규칙 1~7 | 7/7 준수. S2 보고서 2장 표의 판정과 일치 |
| 결함 | **차단 결함 0건.** 통합 명세에 반영할 권고 2건(R1, R2), 정보 4건(I1~I4) |
| 판정 | **채택 권고** (조건 없음). 최종 채택은 브레인 세션 |

---

## 1. 컴파일 결과

### 1-1. S2 워크트리 재컴파일 (지시 1항)

```
"C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe" -batchmode -quit -nographics
  -projectPath C:\Unity\Workspace\CrimeScene\.claude\worktrees\hopeful-knuth-91909c
  -logFile <스크래치패드>\compile.log
```

| 항목 | 결과 |
|---|---|
| 종료 코드 | 0 (`Exiting batchmode successfully now!`, 570행) |
| `error CS` / `warning CS` | 0 / 0 |
| 빌드 파이프라인 | 220행 `bee_backend.exe ... ScriptAssemblies` 실행, ILPP 실행. `Csc` 호출 없음 = Bee 가 입력 해시 동일로 판정해 재컴파일을 생략(S2 가 만든 `Library` 재사용) |
| DLL 상태 | `Library/ScriptAssemblies/Assembly-CSharp.dll` 수정 시각 12:59:25 > `NotebookToggle.cs` 12:57:26. DLL 안에 `NotebookToggle` 문자열 존재 |
| 부수 효과 | Unity 가 `.vscode/settings.json` 1줄 변경 → `git checkout --` 로 되돌림. 되돌린 뒤 `git status` 깨끗함 |
| 기타 로그 | `[Licensing::Module] Error: Access token is unavailable` 1건. 라이선스 토큰 갱신 실패, 컴파일과 무관(S2 보고서와 동일) |

S2 의 `Library` 를 그대로 쓴 재컴파일은 "변경 없음" 판정만 확인한 셈이라, 아래 1-2 로 독립 컴파일을 추가했다.

### 1-2. 이 세션 워크트리 독립 컴파일 (Library 신규 생성)

`git show claude/hopeful-knuth-91909c:<경로>` 로 `NotebookToggle.cs`·`.meta` 두 파일만 이 워크트리(`beautiful-cerf-9254a5`, origin/main `f952f9d` 기준)에 복사한 뒤 같은 명령으로 컴파일했다. 두 파일은 검증 후 삭제했고 이 세션의 커밋에 포함하지 않는다.

| 항목 | 결과 |
|---|---|
| 종료 코드 | 0 (`Exiting batchmode successfully now!`, 22478행) |
| `error CS` / `warning CS` | 0 / 0 |
| `Csc` 실행 | 1872행 `Csc Library/Bee/artifacts/1900b0aE.dag/Assembly-CSharp.dll` 실제 실행(캐시 히트 아님). 12456행 `NotebookToggle.cs` 임포트(guid 동일). `Library/ScriptAssemblies/Assembly-CSharp.dll` 에 `NotebookToggle` 문자열 존재 |
| 로그 행 수 | 22478 (첫 임포트 포함, 약 3분) |
| 부수 효과 | Unity 가 `.vscode/settings.json`, `ProjectSettings/ShaderGraphSettings.asset` 변경 → `git checkout --` 로 되돌림. 임시 복사한 `.cs`·`.meta` 삭제. 최종 `git status` 는 이 보고서 1개만 신규 |

---

## 2. 코드 리뷰 (명세 3장 S3 포인트)

파일: `Assets/Jeong/Scripts/NotebookToggle.cs` (줄 번호는 커밋 `dd5da01` 기준)

| 포인트 | 줄 | 확인 내용 | 결과 |
|---|---|---|---|
| 포커스 동기화 `SyncFocus` | 178~191 | `panel.activeSelf` 와 `UIFocus.IsHeldBy(this)` 를 비교해 열림·미보유면 `Acquire`, 닫힘·보유면 `Release`. `Update` 에서 키 처리 뒤 매 프레임 호출(93). `Open`/`Close` 직후 상태와 모순 없음. `UIFocus.Acquire` 는 같은 owner 중복을 무시하고 `Release` 는 미보유를 무시하므로 매 프레임 호출해도 `OnChanged` 가 튀지 않는다 | 양호 |
| null 처리 `HasValidReference` | 229~232 | `notebookManager != null && notebookManager.notebookPanel != null`. 둘 다 `UnityEngine.Object` 이므로 파괴된 참조도 `== null` 로 잡힌다. `Start`·`Update`·`Open`·`Close`·`IsOpen` 다섯 곳 모두 이 가드를 통과한 뒤에만 역참조. `SyncFocus`(180) 는 가드 없이 역참조하지만 `Update`(82) 가드 뒤에서만 호출되는 private 메서드라 안전 | 양호 |
| 경고 1회 | 237~246 | `warnedMissingReference` 플래그(인스턴스 필드)로 한 번만 `Debug.LogWarning(..., this)`. 컨텍스트 오브젝트를 넘겨 콘솔에서 클릭 추적 가능 | 양호 |
| 코루틴 정지 `OnDisable` | 96~105 | `Coroutine` 핸들 `disableEscRoutine` 을 `StopCoroutine(Coroutine)` 오버로드로 정지 후 null. 코루틴이 정상 완료되면 스스로 null 처리(170) | 양호 (규약 6-5 준수) |
| `EventSystem.current` null | 199~203 | null 이면 false. `currentSelectedGameObject` null 도 별도 처리(205~208). `?.` 대신 명시 분기라 `UnityEngine.Object` null 오버로드 문제 없음 | 양호 |
| `isFocused` 판정 | 211~221 | `TMP_InputField.isFocused` 우선, 없으면 `UnityEngine.UI.InputField.isFocused`. 선택만 되고 편집이 끝난 필드(Enter 제출 뒤)는 `isFocused == false` 라 Tab 이 통과하는데, 타이핑 중이 아니므로 명세 의도와 맞다. 입력창 클릭 시 EventSystem 은 `Selectable` 자신을 선택하므로 `GetComponent` 로 충분(자식 탐색 불필요) | 양호 |
| `OnDestroy` 의 `UIFocus.Release` | 107~110, 251~257 | `OnDisable` 과 `OnDestroy` 양쪽에서 `IsHeldBy` 면 `Release`. 두 번 불려도 두 번째는 무시. 파괴 중 `this` 가 dead 로 판정되더라도 `UIFocus.PruneDeadOwners` 가 정리하므로 잔존 없음 | 양호 |
| ESC 임시 조치 | 74~77, 161~171 | `Start` 에서 코루틴 시작, `yield return null` 한 프레임 뒤 `notebookManager.enabled = false`. `NotebookManager.Start` 는 첫 프레임에 실행되므로 탭 버튼 리스너·`SwitchTab(0)` 가 끝난 뒤다. 비활성 컴포넌트의 `OpenNotebook/CloseNotebook/SwitchTab` 은 일반 메서드라 호출 가능. `NotebookManager.OnDisable → SaveAllMemosNow` 는 `memoInputs` 순회 후 `PlayerPrefs.Save()` 뿐이라 무해 | 양호 (부작용은 R1·R2 참고) |
| 시작 상태 | 66~70 | `notebookPanel.SetActive(false)` 직접 호출. `CloseNotebook()` 을 쓰면 닫힘 효과음이 나므로 의도적 회피(주석 66). `NotebookManager.Start` 와의 실행 순서는 무관(그쪽은 패널 활성 상태를 건드리지 않음) | 양호 |
| 규약 | 전체 | 네임스페이스 없음(14), 주석 전부 한국어, 이모지·특수기호 없음(U+2600~27BF, U+1F000 이상 검색 0건), 필드 4개 모두 `[SerializeField] private`(18~28), `UnityEngine.Input.GetKeyDown`(88) 레거시 Input, `[Header]`·`[Tooltip]` 사용, XML 요약 주석 | 양호 |
| 금지 참조 | 전체 | `Inter_Manager`·`ChatManager`·`isUIActive`·`Cursor` 참조 없음. `PlayerController` 는 11행 주석에서 설명으로만 언급 | 양호 |

## 3. 명세 규칙 1~7 대조 (S2 보고서 2장 표 재확인)

| # | 명세 규칙 | 코드 확인(줄) | S2 판정 | S3 판정 |
|---|---|---|---|---|
| 1 | `Start`: 참조 보완 → `closeOnStart` 면 `SetActive(false)` → `disableEscToggle` 면 한 프레임 뒤 `enabled = false` | 55~58 `FindObjectOfType`, 60~64 가드, 67~70, 74~77 + 161~171 | 준수 | **일치.** 순서·조건 그대로 |
| 2 | `Update`: `GetKeyDown(toggleKey) && !IsTypingInInputField()` 면 `Toggle()`, 이어 `SyncFocus()` | 88~93 | 준수 | **일치.** `SyncFocus` 는 키와 무관하게 매 프레임 |
| 3 | `IsTypingInInputField`: `EventSystem.current?.currentSelectedGameObject` 의 `TMP_InputField`/`InputField` `isFocused` | 197~224 | 준수 | **일치** |
| 4 | `OnDisable`/`OnDestroy`: `IsHeldBy(this)` 면 `Release(this)` | 96~110, 251~257 | 준수 | **일치.** `OnDisable` 은 코루틴도 정지 |
| 5 | 참조 null 이면 경고 1회, `Update` 무동작 | 60~64, 82~86, 237~246 | 준수 | **일치.** `Open/Close/IsOpen` 도 같은 가드(명세 외 결정 2건, I3) |
| 6 | `Inter_Manager`·`ChatManager` 참조 없음 | 파일 전체 grep | 준수 | **일치** |
| 7 | 네임스페이스 없음·한국어 주석·이모지 없음·`[SerializeField] private`·코루틴 핸들 정지 | 14, 18~28, 31, 98~103 | 준수 | **일치** |

인터페이스(명세 1장 코드 블록)도 일치: 필드 4개 이름·타입·기본값 동일, `public bool IsOpen { get; }`, `public void Open/Close/Toggle`. 추가 public 멤버 없음.

---

## 4. 결함·권고 목록

차단 결함(컴파일 오류, 명세 위반, 런타임 예외 경로)은 없다. 아래는 통합 명세에 반영할 권고와 정보 사항이다. 코드 수정은 하지 않았다.

### R1 (권고, 중간) 심문 중 ESC 가 심문을 끝내면서 수첩은 열린 채 남는다

- 파일: 코드 결함 아님. 통합 씬 설정(`Inter_Manager.escapeBlockingPanels`)
- 이유: `NotebookManager.OnGUI` 가 꺼지면 ESC 를 소비하는 곳이 없어지고, `Inter_Manager.Update`(95) 의 `endWithEscapeKey` 가 그대로 ESC 를 받는다. 심문 중 수첩을 열고 ESC 를 누르면 심문이 끝나고 수첩은 열린 채 남는다(`UIFocus` 는 `NotebookToggle` 이 계속 쥐므로 조작 차단 자체는 정상).
- 권고: 통합 세션이 `Inter_Manager.escapeBlockingPanels` 배열에 수첩 `Panel` 을 추가한다(인스펙터만, 코드 변경 없음. `CanEndByInput` 136~144 가 `activeInHierarchy` 인 패널이 있으면 ESC 종료를 막는다). V6 에 "심문 중 수첩 열고 ESC → 심문 유지" 를 추가한다.

### R2 (권고, 낮음·명세 수준) 메모 입력 중 ESC 는 TMP 가 원문으로 되돌린다

- 파일: 코드 결함 아님. 명세 0장 "ESC 임시 조치" 의 부작용, 슬립연 전달 사항(명세 7-3)에 추가할 내용
- 이유: 슬립연 주석(NotebookManager 151·157)은 `OnGUI` 의 `e.Use()` 로 "입력창이 ESC 를 보고 글자를 지우는 현상" 을 막으려는 의도다. 컴포넌트를 끄면 이 코드도 같이 꺼진다. TMP 3.0.7 `TMP_InputField` 는 ESC 를 편집 취소로 처리해(2050~2054 `m_WasCanceled = true`) `restoreOriginalTextOnEscape`(기본 true, 4175) 면 `text = m_OriginalText` 로 되돌린다. 즉 메모를 치다가 ESC 를 누르면 그 편집 세션의 입력이 사라진다. `onValueChanged` 로 저장된 `PlayerPrefs` 도 뒤이은 `SaveAllMemosNow` 가 원문으로 덮는다.
- 현재 영향: 없음. `Sleep_yeon_Scene` 의 `memoInputs` 가 비어 있어(명세 7-2) 메모 입력창이 연결되지 않은 상태다.
- 권고: 슬립연에게 7-3 과 함께 "메모 `TMP_InputField` 의 `Restore Original Text On Escape` 를 끄거나, ESC 플래그 도입 시 이 방어를 어떻게 유지할지" 를 전달. 슬립연 원래 코드에서 `e.Use()` 가 실제로 TMP 를 막았는지는 확인하지 않았다(TMP 는 `EventSystem` 갱신 단계에서 `Event.PopEvent` 로 키를 읽어 `OnGUI` 보다 먼저 볼 가능성이 있다). 통합 Play Mode 에서 메모 입력창이 연결된 뒤 확인할 항목.

### I1 (정보) `SyncFocus` 는 `activeSelf` 기준 — 명세 그대로

- 줄 180. `Inter_Manager.UpdatePlayerControlState` 는 `activeInHierarchy` 를 쓰지만 이 스크립트는 명세 0장·1장이 `activeSelf` 로 명시했다. `Noteebook_Canvas` 전체가 꺼지면 `Panel.activeSelf` 는 true 로 남지만, 같은 캔버스 아래 있는 `NotebookToggle` 도 함께 꺼져 `OnDisable` 이 `Release` 하므로 잔존 없음. 이 전제는 `NotebookToggle` 이 캔버스 하위에 붙을 때만 성립한다. S2 인스펙터 메모(`Noteebook_Canvas/NotebookManager` 오브젝트에 추가)가 그 전제를 만족한다.

### I2 (정보) 씬 계층 확인 — `NotebookToggle` 부착 위치가 `Panel` 바깥이어야 한다

- `Sleep_yeon_Scene.unity` 를 파싱해 확인: `NotebookManager` 컴포넌트는 `Noteebook_Canvas/NotebookManager` 오브젝트에 있고, `notebookPanel` 은 형제 오브젝트 `Noteebook_Canvas/Panel` 을 가리킨다. `NotebookManager` 오브젝트가 `Panel` 의 자식이 아니므로 `closeOnStart` 로 `Panel` 을 꺼도 `NotebookToggle` 의 `Update` 는 계속 돈다. 통합 세션이 다른 오브젝트(특히 `Panel` 하위)에 붙이면 Tab 으로 다시 열 수 없게 되므로 S2 메모대로 `NotebookManager` 오브젝트에 붙여야 한다.
- 같은 파싱에서 확인한 통합 체크 항목: `Panel` 은 씬에 **활성(m_IsActive 1)** 으로 저장돼 있음(명세 2장 3항 "비활성으로 저장" 과 다르므로 통합 시 끌 것. 스크립트의 `closeOnStart` 가 안전망), `Noteebook_Canvas` 의 `sortingOrder 0`(통합 시 10 으로), 씬에 `EventSystem` 오브젝트 있음(복사 시 딸려오면 삭제), `CanvasMouseController` 참조 0건(제거 불필요), `memoInputs` 빈 배열·`audioSource`·`notebookCloseClip` null(명세 7-2 그대로).

### I3 (정보) 명세 외 결정 2건 — 타당

- `IsOpen` 이 참조 null 이면 false(43~46): 규칙 5 와 일관. 예외 대신 "닫힘" 으로 보고하는 편이 호출자에게 안전.
- `Open/Close` 의 null 가드(117~121, 132~136): UnityEvent 나 다른 스크립트가 참조 연결 전에 호출해도 NRE 없음. 경고는 `WarnMissingReferenceOnce` 로 합쳐져 콘솔이 넘치지 않는다.

### I4 (정보) 사소한 사항

- 코루틴이 첫 프레임에 `OnDisable` 로 끊기고 나중에 다시 활성화되면 `Start` 가 재실행되지 않아 ESC 차단이 적용되지 않는다. 씬 로드 직후 한 프레임 안에 컴포넌트를 껐다 켜는 경우뿐이라 실용상 무시 가능. 필요하면 `OnEnable` 에서 코루틴을 다시 시작하는 구조로 바꿀 수 있으나 명세 범위 밖.
- 작업 트리의 `NotebookToggle.cs` 는 LF 줄바꿈이고 다른 Jeong 스크립트는 CRLF 다. 저장소에는 둘 다 LF 로 저장되어 있고(`git show` 로 확인) `core.autocrlf=true` 라 체크아웃 시 CRLF 로 맞춰지므로 결함 아님.
- 관련 사실: TMP 3.0.7 `TMP_InputField` 는 `KeyCode.Tab` 을 특별히 처리하지 않는다(소스 grep 0건). 입력창 포커스 중 Tab 은 `NotebookToggle` 이 무시하고, TMP 는 탭 문자를 텍스트로 넣거나 무시한다. V4·V5 "입력창 포커스 유지" 는 Play Mode 에서 확인.

---

## 5. `.meta` 커밋 포함 의견

**포함이 적절하다.**

- Unity 2022.3.62f3 배치모드가 정상 생성한 `MonoImporter` 기본값이고, guid `1b75b7a4be3c88f4fac966f3b0ac19da` 는 저장소(`Assets/`, `Packages/`, `ProjectSettings/`)의 다른 파일과 충돌하지 않는다(grep 0건).
- 통합 세션이 이 `.meta` 를 그대로 쓰면 메인 트리 에디터가 새로 만들지 않아 guid 가 고정된다. 통합 세션이 `Main_Scene` 에 `NotebookToggle` 을 붙이면 씬이 이 guid 를 참조하게 되므로, 그 전에 guid 가 확정돼 있는 편이 안전하다.
- 지금은 참조하는 씬·프리팹이 없어 통합 세션이 재생성해도 무해하지만, 재생성할 이유가 없다.

---

## 6. 통합 세션에 넘길 확인 항목 (명세 3장 V1~V9 에 추가)

| # | 조작 | 기대 | 출처 |
|---|---|---|---|
| V6b | 심문 중 수첩 열고 ESC | 심문 유지, 수첩 유지 (`escapeBlockingPanels` 에 `Panel` 추가 후) | R1 |
| V5b | 메모 입력창(연결 후)에 글자 입력 → ESC | 입력이 되돌아가는지 확인해 슬립연에게 전달 | R2 |
| 부착 위치 | `NotebookToggle` 이 `Noteebook_Canvas/NotebookManager` 에 있는지, `Panel` 하위가 아닌지 | Tab 재열기 가능 | I2 |
| 씬 저장 상태 | `Panel` 비활성 저장, `sortingOrder 10`, `EventSystem` 1개 | 명세 2장 | I2 |

---

## 7. 판정

- **채택 권고.** 컴파일 통과, 명세 규칙 7/7 준수, 차단 결함 0건.
- 코드 수정 권고 없음. 권고 R1·R2 는 통합 명세(인스펙터 설정)와 슬립연 전달 사항에 반영할 내용이다.
- 최종 채택·통합 명세 작성은 브레인 세션 몫.
