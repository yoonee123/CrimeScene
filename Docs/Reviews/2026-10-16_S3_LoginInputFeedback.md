# S3 검증 보고: 로그인 입력 — 시작 때 커서 풀기 · 입력칸 누름 표시 (UNITY-266, PR #546)

- 작성: `[S3]` 세션, 2026-10-16
- 대상: PR #546 `feat/login-input-feedback`, head **`07ddbb4f1197e298d69587b80d514b3f0bf4e934`** (보고서 쓰기 직전 `gh pr view 546 --json headRefOid` 로 다시 확인 — 같음, `MERGEABLE`)
- 기준: 명세 `Docs/Specs/Login_Input_Feedback.md`(origin/main, PR #542), S2 보고 `Docs/Reviews/2026-10-16_S2_LoginInputFeedback.md`(PR 브랜치)
- 코드는 고치지 않았다. 워크트리 `Assets/` 에 임시 파일을 두지 않았다(동작 시험은 저장소 밖 스크래치 Unity 프로젝트). 운영 서버에는 요청하지 않았다

## 판정: **통과**

결함 없음. 명세 2장 표를 모두 지킨다. 아래 "정보" 는 결함이 아니라 통합·3층에서 알고 갈 것이다. 커서 잠금 자체는 배치모드에서 걸리지 않아 실측하지 못했다(4장) — 코드 경로와 에디터 코드로 확인했고, 실측은 통합 2층 몫이다.

## 1. 범위 · 충돌

| 확인 | 결과 | 근거 |
|---|---|---|
| 바뀐 파일 | `Assets/Jeong/Scripts/LoginInputFeedback.cs`(+128)·`.cs.meta`(+11)·S2 보고서(+101) — 3개, 추가만 | `git diff --stat origin/main...07ddbb4`, `gh pr view 546 --json files` |
| 씬·프리팹·팀원 폴더·`Server/`·다른 스크립트 | 무변경 | 위 목록 |
| 새 `.meta` guid `d00b9ae065f45c343909db8408c8c570` | origin/main 의 `.meta` 와 겹치지 않음. #517·#544(`GameAudio`·`Sfx`·`UiClickSound`)·#526(`ServerGameReset`) 의 새 guid 4개와도 다름 | `git grep` 0건, 각 브랜치 `.meta` 의 guid 비교 |
| 클래스 이름 `LoginInputFeedback` | origin/main 에 같은 이름 없음 | `git grep` 0건 |
| #516·#517·#526·#544 와 파일 겹침 | **0** — 그쪽은 `ChatManager`·`Inter_UI`·`EvidencePickup`·`GameAudio` 등·`GuestLogin`·`LoginSceneLoader`·`ServerGameReset`·`AudioManager` | `gh pr view <n> --json files` |
| main 과 충돌 | 없음 — 검증 중 main 이 `324e707` → `f7280d1`(#526·#516 머지)로 움직였고, 최신 main 과 `git merge-tree --write-tree` 충돌 0 | 명령 출력 |
| 분기점(`d7e6fa2`) 뒤 main 의 코드 변경 | #526(`GuestLogin`·`LoginSceneLoader`·`ServerGameReset`)·#516(`ChatManager`·`Inter_UI`). 커서·입력칸·선택을 건드리지 않음(`Cursor.`·`TMP_InputField`·`SetSelectedGameObject` 검색 — 버튼 `interactable` 만) | `git grep` |

## 2. 컴파일

- 띄우기 전 C: 여유 34 GB. 워크트리를 PR head 로 분리 전환(`git switch --detach 07ddbb4`, 커밋 없음) → `Unity.exe -batchmode -quit -nographics -projectPath <워크트리> -logFile <스크래치>`(2022.3.62f3), `Start-Process` + `WaitForExit` 로 끝까지
- **`error CS` 0**, `*** Tundra build success`, 종료 코드 0(`Exiting batchmode successfully now!`). `LoginInputFeedback.cs` 를 guid `d00b9ae0…` 로 임포트, `Library/ScriptAssemblies/Assembly-CSharp.dll` 에 클래스 이름이 들어 있다
- **최신 main(`f7280d1`, #526·#516 머지 뒤) + PR 두 파일**로도 한 번 더 컴파일했다(`git switch --detach origin/main` 뒤 `git checkout 07ddbb4 -- <두 파일>`, 끝나고 되돌림): **`error CS` 0**, `Tundra build success`, 종료 코드 0, `Assembly-CSharp.dll` 다시 빌드(`Csc … Assembly-CSharp.dll`)되어 `ServerGameReset`·`LoginInputFeedback` 이 함께 들어 있다
- 임포트가 바꾼 무관한 파일 `.vscode/settings.json`·`wallet_01.mat`·`ProjectSettings/ShaderGraphSettings.asset` 은 `git restore`(S2 보고와 같은 잡음)

## 3. 명세 2장 대조

| 명세 2장 | 코드 | 판정 · 근거 |
|---|---|---|
| 켜질 때(`OnEnable`)·첫 프레임(`Start`)에 `lockState = None`, `visible = true` | `:53~56`·`:59~62` → `UnlockCursor` `:84~88` | 맞음. 다시 켜질 때(`OnEnable`)도 푼다 |
| `fields` 비면 같은 씬의 `TMP_InputField` 전부(꺼진 것 포함, 다른 씬 제외) | `:34` → `FindFieldsInScene` `:111~119` — `FindObjectsByType(FindObjectsInactive.Include)` 뒤 `field.gameObject.scene == gameObject.scene` | 맞음. **실제 씬 로드**(저장한 씬을 `LoadSceneAsyncInPlayMode`/`LoadSceneInPlayMode` 로 읽음)에서 켜진 2칸 + 꺼진 패널 칸 + 꺼진 서브패널 칸 = 4칸, `DontDestroyOnLoad` 칸은 빠짐(T1·T9) |
| 포커스 칸(`isFocused`)의 배경 `Image`(`targetGraphic`)를 `focusColor` 로 | `:70~82`, `FindFocusedIndex` `:91~98`, `FindBackground` `:122~127`(`targetGraphic` 이 `Image` → 그것, 아니면 자기 `Image`) | 맞음. 실제 입력 모듈 클릭으로 칠해지고 옮겨 감(T2), 코드 `Select()`(Tab 경로)도 따라감(T8) |
| 빠지면 Awake 에 기억한 원래 색 | 기억 `:36~45`, 되돌림 `RestorePainted` `:100~107` | 맞음(T2·T3·T5·T6). 다른 칸으로 옮길 때·빈 곳 클릭·패널 꺼짐 모두 |
| 알파 0 = 표시 끔 | `:79` | 맞음(T6 — 포커스 중 알파 0 으로 바꾸면 원래 색) |
| 바뀔 때만 쓰기 | `:73` — 포커스 칸·`focusColor` 가 그대로면 돌아감 | 맞음. 포커스 중 다른 누가 배경 색을 바꿔도 다시 덮지 않는다(T6 — 3프레임 그대로) |
| 배경 없는 칸 건너뜀 | `backgrounds[i] == null` 이면 찾기에서 빠짐 `:95` | 맞음(코드). S2 시험 `FieldWithoutImage_Skipped` 와 같은 경로. 로그인 씬 13칸은 모두 `targetGraphic` = 자기 `Image`(씬 파일 13/13) |
| 컴포넌트 껐다 켤 때 색 복원 | `OnDisable` `:65~68` → `RestorePainted` | 맞음(T7 — 끄면 원래 색, 꺼진 동안 안 칠함, 켜면 다시 칠함) |
| 캐럿 설정을 코드로 바꾸지 않음 | 캐럿 API 호출 없음 | 맞음 |

**S2 판단 검토**

1. `FindObjectsByType` + 씬 필터 — **결과는 맞다**(T1·T9). 다만 근거 문구("씬을 읽는 중의 `Awake` 에서 `GetRootGameObjects` 가 not loaded 로 실패할 수 있다")는 Play 에서 재현되지 않았다: 씬 로드 중 `Awake` 에서 `scene.isLoaded` 는 `false` 였지만 `GetRootGameObjects()` 는 비동기·동기 로드 모두 예외 없이 루트 2개를 돌려줬다(스크래치 `AwakeProbe`). 그 예외는 Play 가 아닐 때의 검사로 보인다. 어느 쪽이든 지금 코드는 맞으므로 바꿀 것 없음
2. 포커스 중 `focusColor` 가 바뀌면 다시 칠함 — 쓰기는 여전히 바뀔 때만. 3층에서 Play 중 알파를 바꿔 보기에 맞는 판단
3. TMP 는 포커스를 자기 `LateUpdate` 에서 켠다 — 맞음(`TMP_InputField.cs:1437~1443`). 표시는 한 프레임 늦는다
4. `Image.color` 와 ColorTint(`CanvasRenderer` 색)는 따로다 — 맞음. T2 실측: `Image.color` = `focusColor` 그대로, `CanvasRenderer` 는 선택 틴트(0.986, 페이드 중)
5. 찾은 칸 0 개일 때만 경고 — 맞음

## 4. 커서 경로

- **코드**: `OnEnable`·`Start` 두 곳에서 두 줄(`:86~87`). 로그인 씬에 붙는 스크립트는 `AuthManager`(프리팹)·`GuestLogin`·`LoginSceneLoader`·`PasswordRevealToggle`·`VolumeSlider` 와 UGUI·TMP·URP 내장뿐이고(씬 파일의 스크립트 guid 전수), 이 중 `Cursor` 를 만지는 것은 없다. 프로젝트 전체에서 `Cursor.lockState = Locked` 를 쓰는 곳은 `PlayerController`·`OpeningSequence`·`CanvasMouseController`·`HelperDialogueTrigger` 뿐이고 모두 로그인 씬 밖이다. `DontDestroyOnLoad` 를 쓰는 `GameFlowManager`·`AudioManager`·`AudioSystem` 중 커서를 만지는 것은 `GameFlowManager:207`(풀기)뿐 → **이 컴포넌트가 푼 뒤 로그인 씬에서 다시 잠그는 코드는 없다**
- **에디터 쪽(읽기 전용, `UnityEditor.CoreModule.dll` IL 을 Cecil 로 읽음)**: `GameView.OnGUI` 는 Play 중 Game 창 안을 누르면 `AllowCursorLockAndHide(true)`, Esc 키면 `AllowCursorLockAndHide(false)` 를 부르고, 이 함수는 `Unsupported.SetAllowCursorLock`·`SetAllowCursorHide` 만 바꾼다. `OnPlayModeStateChanged`·`OnLostFocus` 도 같은 '허용' 만 끈다. 에디터 관리 DLL(`UnityEditor*.dll` 전부)에는 `Cursor.set_lockState`·`set_visible` 을 부르는 곳이 **0 건**이다(Cecil 전수 검색, 네이티브 쪽은 보지 못함) → **스크립트가 요청한 `Cursor.lockState` 를 에디터가 되돌리는 코드는 찾지 못했다** — 메인 씬 Play 의 `Locked` 요청이 다음 Play 까지 남는다는 사용자 관찰과 맞는다. 이 컴포넌트는 요청 자체를 `None` 으로 바꾸므로 Game 창이 다시 '허용' 해도 잠글 것이 없다
- **스크래치 실측(T4)**: `-nographics` 없이(그래픽 D3D11), `runInBackground` 켜고 `Cursor.lockState = Locked` 를 넣어도 읽으면 `None` 이었다(`visible = false` 는 걸림) → **배치모드에서는 잠금이 걸리지 않아 판정 불가(Inconclusive)**. S2 와 같은 한계다. 에디터 GUI 로 띄우면 사용자의 실제 마우스를 잡을 수 있어 하지 않았다 → 통합 2층에서 본다(6장 순서 2)

## 5. 캐럿 원인 분석 (S2 보고 4장) — 결론

**S2 의 유력 후보 1 은 소스와 맞고, 사용자 증상 두 개를 한 원인으로 설명한다. 이 컴포넌트가 잠금 요청을 풀면 캐럿 문제도 사라질 것으로 판단한다**(에디터 확인은 통합).

| 고리 | 소스 (UGUI 1.0.0 · TMP 3.0.7, `Library/PackageCache`) | 확인 |
|---|---|---|
| 잠금 중 포인터는 (-1,-1) | `PointerInputModule.cs:282~286` — `Cursor.lockState == Locked` 이면 위치 (-1,-1), delta 0 | 소스 |
| 누르면 지금 선택을 푼다 | `StandaloneInputModule.cs:590~599` `ProcessMousePress` → `PointerInputModule.cs:427~435` `DeselectIfSelectionChanged(null)` → `SetSelectedGameObject(null)` | 소스 + T3 |
| 입력칸이 꺼진다 | `TMP_InputField.cs:4203~4208` `OnDeselect` → `DeactivateInputField` `:4159~4201`(`m_AllowInput = false`) | 소스 + T3 |
| 캐럿을 그리지 않는다 | `:4186~4194` — `m_ResetOnDeActivation` 이면 `ReleaseSelection`(선택 잔상 끔) → `OnFillVBO` `:3550` 이 빈 메시. 로그인 씬 13칸 모두 `m_ResetOnDeActivation: 1` | 소스 + 씬 값 + T3(`m_SelectionStillActive` false) |
| 잠금이 이어지면 다시 안 켜진다 | 다음 누름도 (-1,-1) → 아무 칸도 안 맞음 | T3 |
| Esc 로 커서가 보여도 누르는 순간 다시 잠김 | 4장 에디터 IL — Game 창 클릭 = 잠금 다시 허용, 요청은 여전히 `Locked` | IL. `lockState` 읽기가 요청값이든 실제값이든 결과는 같다(누르는 프레임에 이미 다시 잠김) — 추정 |

- 첫 포커스: `AuthManager.Start` 가 아이디 칸을 켠다(`AuthManager.cs:83` → `:125~132`). 그래서 **아무것도 누르기 전에는 캐럿이 깜빡여야 하고**, 잠긴 채 한 번 누르면 꺼진다 — "눌러도 캐럿이 안 보인다" 와 맞는다
- 나머지 후보(S2 4장 2·3): 매 프레임 선택을 다시 켜는 스크립트 없음 — 맞음(`PasswordRevealToggle.LateUpdate` 는 읽기만, `AuthManager.Update` 는 Tab 프레임만). 깜빡임은 `Time.unscaledTime`(`:1168`)
- **값 쪽 참고(이 컴포넌트로는 안 사라짐)**: 글자가 왼쪽 정렬(`halign=Left`)이고 `Caret` 은 `Text Area` 의 첫 자식(`:1042~1046`, T2 확인)이라 **빈 칸에서는 캐럿이 안내 글자("아이디" 등, `#D6C9B0`) 첫 글자 뒤에 깔린다**. 캐럿 색 `#E8DCC6` 도 안내 글자와 비슷해 빈 칸에서는 위아래 끝만 보일 수 있다. 판(`Plate_Input.png` 가운데 RGB 71·71·73, 틴트 `#B8A191`)은 어둡고 글자·캐럿은 밝아 대비 자체는 충분하다

## 6. 통합이 에디터에서 볼 순서 (제안)

1. **(원인 확인, 선택)** 붙이기 전: 메인 씬 Play(커서 잠김) → 정지 → `Login` Play. **아무것도 누르지 말고** 아이디 칸 캐럿이 깜빡이는지 본다 → 깜빡이면 캐럿 그리기는 정상. 이어서 Esc → 아이디 칸 클릭 → 커서가 다시 사라지고 캐럿이 꺼지며 `EventSystem` 의 Selected 가 None 이면 5장 원인 확정
2. `Canvas` 에 `LoginInputFeedback` 을 붙이고 같은 순서: **Esc 없이** 커서가 보이는지(4장 T4 의 빈칸), 아이디 칸이 처음부터 칠해져 있는지(시작 포커스), 클릭 → 캐럿 깜빡임 + 표시, Tab ↔ 비밀번호, 회원가입·계정 찾기 칸
3. 그래도 캐럿이 안 보이면: **빈 칸에서만인지 글자를 친 뒤에도인지** 나눠 본다(5장 값 쪽). Game 창을 1920×1080 고정으로, `Input_Username/Text Area/Caret` 의 켜짐·너비·색. 값(캐럿 너비 등)으로 고칠 수 있으면 표에, 코드가 필요하면 브레인에
4. 2층 덤: 눈 아이콘을 누르고 있는 동안(누름~뗌) 비밀번호 칸 표시와 캐럿이 잠깐 꺼졌다 다시 켜진다 — 버튼이 선택을 가져갔다가 `PasswordRevealToggle.RestoreFocus` 가 되돌리는 기존 흐름이다. 결함 아님

## 7. 로그인 씬에서 어떻게 보이나 (`Assets/Jiho/Login.unity`, 씬 파일 파싱)

13칸 모두 같은 구조다: 입력칸 오브젝트 자체가 **490×70** `Image`(내장 입력칸 배경 스프라이트 — fileID **10911 = `InputFieldBackground`**(스크래치에서 `GetBuiltinExtraResource` 로 확인, `UISprite` 는 10905), Sliced, 원래 색 흰색 **알파 0**, `raycastTarget` 켜짐)를 가지고, **같은 위치·같은 크기의 `Plate_*` 판(`Plate_Input.png`, 틴트 `#B8A191`) 바로 위**에 있다. 칠해지는 것은 그 입력칸 `Image` 하나 — 판 위에 크림색 막이 겹친다.

| # | 칸 (계층) | 처음 상태 | 아래 판 | 표시 |
|---|---|---|---|---|
| 1 | `Login Panel/LoginCard/Input_Username` | 켜짐 · **`AuthManager.Start` 가 포커스 → 열리자마자 칠해진 채** | `Plate_Account` | `#E8DCC6` 알파 0.12 |
| 2 | `Login Panel/LoginCard/Input_Password` | 켜짐 | `Plate_Password` | 같음. 오른쪽 끝 눈 아이콘(40×24)은 그 위에 그대로 |
| 3~7 | `Register Panel/` `Input_Username`·`Input_Password`·`Input_Nickname`·`Input_RealName`·`Input_Phone` | 패널 꺼짐 → 회원가입 화면에서 | `Plate_Input_*` | 같음 |
| 8~9 | `Find Account Panel_ID/find_Id_SubPanel/` `Input_name`·`Input_phone` | 패널·서브패널 꺼짐 | `Plate_Input_name`·`_phone` | 같음 |
| 10~13 | `Find Account Panel_ID/reset_Password_SubPanel/` `Input_nickName`·`Input_realName`·`Input_phone`·`Input_newPass` | 패널 꺼짐(서브패널은 켜짐) | `Plate_Input_*` | 같음 |

- 모든 칸의 글자 `#FBF4E6`, 캐럿 `#E8DCC6`(custom), 너비 2, 깜빡임 0.85, ColorTint 선택색 `#F5F5F5`(`CanvasRenderer` 쪽이라 표시 색에 0.96 정도 곱해짐)
- 한 번에 칠해지는 칸은 하나(포커스는 하나). 칸이 바뀌면 앞 칸은 원래 알파 0 으로
- **진하기(정보, ⚠1 은 그대로)**: 프로젝트가 Linear 색 공간(`m_ActiveColorSpace: 1`)이고 캔버스가 Overlay 라 UI 섞기가 선형으로 된다. 판 가운데 화면색을 `#332D2A` 정도로 보면, 알파 0.12 는 감마 계산으로 `#48423C`, **선형 계산으로 `#635C53` 정도**(밝기 약 2배)로 추정된다 — "은은함" 보다 진하게 보일 수 있다. 3층 후보(0 / 0.12 / 0.2)에 더 낮은 값(예: 0.06)도 넣어 볼 만하다(결정은 3층)
- 내장 배경 스프라이트는 9-slice 가장자리 모양이 판 그림과 다를 수 있다 — 가장자리가 어색하면 3층에서 본다(값 아님 → 브레인)

## 8. 시험 (스크래치 PlayMode, 저장소 밖)

빈 프로젝트(`com.unity.ugui` 1.0.0·`textmeshpro` 3.0.7·`test-framework` 1.1.33, TMP 기본 리소스는 `-importPackage` 로 Unity 가 가져옴)에 `git show 07ddbb4:Assets/Jeong/Scripts/LoginInputFeedback.cs` 를 바이트 그대로 넣었다. `IPrebuildSetup` 이 Play 전에 **씬 파일을 저장**(EventSystem + `StandaloneInputModule`, Canvas 에 `LoginInputFeedback`(`fields` 빔) + `AwakeProbe`, 켜진 패널 2칸, 꺼진 패널 1칸, 켜진 패널 안 꺼진 서브패널 1칸 — 로그인 씬과 같은 입력칸 구조: 490×70 `Image`(InputFieldBackground, 흰색 알파 0) + `Text Area`(`RectMask2D`) + 안내 글자 + 글자, `targetGraphic` = 자기 `Image`, 캐럿 `#E8DCC6`·2·0.85)하고, 각 시험은 그 씬을 **실제로 읽어 들여**(`Awake` 가 씬 로드 중에 돈다) 시작한다. 클릭은 `BaseInput` 가짜 마우스를 `StandaloneInputModule.inputOverride` 로 넣어 **실제 입력 모듈 경로**(레이캐스트 → 선택 해제 → 누름 → 클릭)로 태웠다. 다른 씬 칸은 `DontDestroyOnLoad` 캔버스의 칸 하나. `-batchmode -runTests -testPlatform PlayMode`(`-nographics` 없이), `runInBackground` 켬.

| 시험 | 결과 |
|---|---|
| T1 씬 로드 — `fields` = 같은 씬 4칸(꺼진 패널·꺼진 서브패널 칸 포함), DDOL 칸 빠짐 | 통과 |
| T2 실제 클릭 — 아이디 칸 포커스 → 칠함·`Caret` 이 `Text Area` 첫 자식, 비밀번호로 옮김 → 앞 칸 원래 색, 빈 곳 클릭 → 선택 없음·원래 색 | 통과 |
| T3 잠금 중 누름(포인터 (-1,-1)) — 시작 포커스 칸이 꺼지고 선택 잔상 없음(캐럿 안 그림)·원래 색, 다시 눌러도 안 켜짐, 실제 위치로 누르면 켜짐·칠함 | 통과 |
| T4 실제 `Cursor.lockState = Locked` → 컴포넌트 켜기 → 풀림 | **판정 불가** — 배치모드에서 잠금이 안 걸림(읽기 `None`) |
| T5 꺼진 패널 — 회원가입 패널 켜고 클릭 → 칠함, 포커스 중 패널 끔 → 원래 색, 서브패널 켜고 클릭 → 칠함 | 통과 |
| T6 바뀔 때만 쓰기 — 포커스 중 남이 바꾼 색을 3프레임 동안 덮지 않음, 빠질 때 Awake 원래 색, 알파 0 → 원래 색 | 통과 |
| T7 컴포넌트 끔 → 원래 색·꺼진 동안 안 칠함, 켬 → 다시 칠함 | 통과 |
| T8 코드 `Select()`(Tab 경로) — 표시가 따라감 | 통과 |
| T9 동기 로드 — `fields` 4칸, `AwakeProbe`(로드 중 `isLoaded=false`, `GetRootGameObjects` 성공) | 통과 |

**8 통과 · 1 판정 불가 · 실패 0**, 로그에 예외·`error CS` 0. 시험 코드는 저장소에 넣지 않았다.

## 9. 정보 (결함 아님)

1. 커서 잠금 실측은 배치모드에서 불가 → 통합 2층(6장 순서 2)
2. 빈 칸 캐럿은 안내 글자 첫 글자 뒤에 깔린다(5장 값 쪽) → 통합 6장 순서 3
3. 선형 색 공간이라 알파 0.12 가 예상보다 진할 수 있다(7장) → 3층
4. 로그인 화면이 열리면 아이디 칸이 처음부터 칠해져 있다(시작 포커스) — 명세대로의 결과. 3층에서 보고 판단
5. 포커스 중 다른 스크립트가 배경 색을 바꾸면 빠질 때 Awake 값으로 덮인다(T6) — 로그인 씬에는 그런 스크립트 없음
6. S2 판단 1 의 근거 문구는 Play 에서 재현되지 않았다(3장) — 코드는 그대로 맞음

## 10. 문서 영향

없음(이 보고서는 시점 기록). S2 보고 7장의 문서 영향(`202_interrogation.md`·`201_common.md`·`Specs/Login_Reference.md`)은 그대로 맞다. 참고로 검증 지시는 입력칸 배경을 `UISprite` 로 적었지만 씬 값은 내장 `InputFieldBackground`(fileID 10911)다(7장) — 문서에 스프라이트 이름을 적게 되면 이쪽으로.
