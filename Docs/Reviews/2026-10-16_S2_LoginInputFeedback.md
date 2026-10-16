# S2 구현 보고: 로그인 입력 — 시작 때 커서 풀기 · 입력칸 누름 표시 (UNITY-266)

- 작성: `[S2]` 세션, 2026-10-16
- 입력: `Docs/Specs/Login_Input_Feedback.md` (origin/main `d7e6fa2`, PR #542 — 이 브랜치의 분기점)
- 브랜치: `feat/login-input-feedback`
- 바꾼 파일
  - `Assets/Jeong/Scripts/LoginInputFeedback.cs` (신규) + Unity 가 만든 `LoginInputFeedback.cs.meta`
  - 이 보고서
- 씬·프리팹·`.meta` 텍스트·팀원 폴더·`Server/`: 바꾸지 않음. `LoginSceneLoader`·`GuestLogin`·`PasswordRevealToggle`·`AuthManager`: 바꾸지 않음(읽기만)
- ⚠ 값(`focusColor` 알파 0.12, 즉시 바뀜)은 명세 제안값 그대로

## 1. 명세 → 코드 위치

| 명세 2장 | 코드 |
|---|---|
| 커서 — `OnEnable`·`Start` 에 `Cursor.lockState = None`, `visible = true` | `LoginInputFeedback.cs:53~62`(호출), `:84~88`(`UnlockCursor`) |
| `fields`(TMP_InputField[]) — 비면 같은 씬의 `TMP_InputField` 전부(꺼진 것 포함) | `:18`(필드), `:34`(빈 목록이면 찾기), `:111~120`(`FindFieldsInScene`) |
| 포커스된 칸(`isFocused`)의 배경 `Image`(`targetGraphic`)를 `focusColor` 로 | `:70~81`(`Update`), `:91~98`(`FindFocusedIndex`), `:122~127`(`FindBackground`) |
| 포커스가 빠지면 원래 색으로(Awake 에 기억) | `:36~44`(기억), `:100~107`(`RestorePainted`) |
| `focusColor` 기본 `#E8DCC6` 알파 0.12 ⚠1, 알파 0 = 표시 끔 | `:22`(기본값), `:79`(알파 0 이면 원래 색 그대로) |
| 즉시 바뀜(보간 없음) ⚠2 | `:79` — 색을 한 번에 쓴다 |
| 캐럿 — 코드로 바꾸지 않음 | 캐럿 관련 API 를 부르지 않는다. 원인 후보는 4장 |
| 성능 — 포커스 칸이 바뀌었을 때만 색을 쓴다 | `:73` — 포커스 칸(과 `focusColor`)이 그대로면 바로 돌아간다. 매 프레임 하는 일은 칸 수만큼 `isFocused` 읽기뿐(로그인 씬 13칸) |
| 비우면(안 붙이면) 지금 동작 그대로 | 다른 스크립트를 바꾸지 않았으므로 붙이지 않으면 아무 일도 없다 |

## 2. 폴백 · 경계

| 경우 | 동작 |
|---|---|
| `fields` 가 비었다 | 같은 씬의 `TMP_InputField` 를 꺼진 것까지 모은다(회원가입·계정 찾기 패널 칸 포함). 다른 씬·`DontDestroyOnLoad` 의 칸은 넣지 않는다 |
| `fields` 에 `null` 칸 | 건너뛴다 |
| 배경 `Image` 가 없는 칸 | `targetGraphic` 이 `Image` 가 아니면 그 입력칸 오브젝트의 `Image`, 그것도 없으면 그 칸은 건너뛴다(포커스돼도 아무것도 칠하지 않고, 칠해 둔 다른 칸은 되돌린다). 로그는 남기지 않는다 |
| 찾은 칸이 0 개 | 경고 한 줄(`[LoginInputFeedback] 입력칸을 찾지 못해 …`) 뒤 아무것도 하지 않는다. 커서 풀기는 그대로 한다 |
| 꺼져 있던 칸이 켜짐 | 처음부터 목록에 있으므로 켜진 뒤 포커스되면 칠한다 |
| 포커스된 칸의 패널이 꺼짐(패널 전환) | TMP 가 꺼질 때 포커스를 풀므로 다음 프레임에 원래 색으로 되돌린다 |
| 이 컴포넌트가 꺼짐 | `OnDisable` 에서 칠한 칸을 되돌린다. 다시 켜지면 `Update` 가 지금 포커스 칸을 다시 칠하고 커서도 다시 푼다 |
| 포커스 중 `focusColor` 를 바꿈(Play 중 인스펙터) | 다음 프레임에 새 색으로 다시 칠한다. 알파 0 으로 바꾸면 원래 색으로 |

## 3. 판단

1. **씬의 칸 찾기는 `FindObjectsByType(FindObjectsInactive.Include)` 뒤 씬으로 거른다.** 처음에 `gameObject.scene.GetRootGameObjects()` 로 썼다가 바꿨다 — 씬을 읽는 도중의 `Awake` 에서는 그 씬이 아직 "loaded" 가 아니어서 `GetRootGameObjects` 가 `ArgumentException` 을 낼 수 있다. 찾기는 `Awake` 에 한 번뿐이다
2. **포커스 중 `focusColor` 가 바뀌면 다시 칠한다.** 명세는 "포커스 칸이 바뀔 때만 쓰기" 인데, 통합 3층에서 알파 0 / 0.12 / 0.2 를 Play 중 인스펙터로 바꿔 볼 때 칸을 다시 눌러야 보이면 불편하다. 비교 한 번(`paintedColor == focusColor`)을 더했을 뿐 쓰기는 여전히 바뀔 때만이다
3. **`Update` 에서 본다(명세대로).** TMP 는 포커스를 자기 `LateUpdate` 에서 켜므로 표시가 한 프레임 늦게 바뀐다. 눈에 보이지 않는 차이라 명세의 `Update` 를 지켰다
4. **색은 `Image.color` 에 쓴다.** 입력칸 전환이 ColorTint(선택 0.96)라 `CanvasRenderer` 색이 곱해지지만, 그건 `Image.color` 와 따로라 서로 덮어쓰지 않는다. 보이는 색은 `focusColor × 0.96` 정도(거의 같다)
5. **찾은 칸이 0 개일 때만 경고한다.** 배경 없는 칸은 명세대로 조용히 건너뛴다 — 로그인 씬 13칸은 모두 `targetGraphic` 이 이어져 있다(씬 파일 `m_TargetGraphic` 13개 모두 0 이 아님)

## 4. 캐럿이 안 보일 원인 후보 (코드 읽기, 에디터 확인은 통합)

1. **유력 — 커서가 잠긴 채로 누르면 EventSystem 이 선택을 푼다.** `com.unity.ugui@1.0.0` `PointerInputModule.cs:282~286` 은 `Cursor.lockState == Locked` 이면 포인터 위치를 `(-1, -1)` 로 두므로 누름이 아무 UI 도 맞히지 않는다. 그러면 `DeselectIfSelectionChanged(null)`(`:427~435`)이 지금 선택을 풀고, TMP 입력칸은 `OnDeselect` 에서 꺼져 캐럿이 사라진다. `AuthManager.Start` 가 처음에 아이디 칸을 켜 두지만(`AuthManager.cs:83`, `:125~132`) 잠긴 채 한 번 누르면 꺼지고, 그 뒤로는 어느 칸을 눌러도 켜지지 않는다 — "눌러도 캐럿이 안 깜빡인다" 와 맞는다. **이 컴포넌트가 시작 때 잠금을 풀므로 같이 사라질 수 있다** → 통합은 먼저 이걸 붙인 상태에서 캐럿을 본다
2. **원인 아님 — 매 프레임 선택을 다시 켜는 스크립트는 로그인 씬에 없다.**
   - `PasswordRevealToggle.LateUpdate` 는 포커스일 때 선택 위치를 **읽기만** 한다. 다시 켜는 것(`ActivateInputField`)은 눈 아이콘을 누른 그때 한 번(`RestoreFocus`)뿐
   - `AuthManager.Update`(89~121) 는 Tab 을 누른 프레임에만 `FindSelectableOnDown/Up` → `Select()`. 패널 전환 때 `FocusInputField`(`Select` + `ActivateInputField`) 한 번
   - `VolumeSlider.Update` 는 판이 열린 채 누른 프레임에 레이캐스트만 하고 선택을 건드리지 않는다
   - `InputFieldEnterSubmit`(Jiho, 보낸 뒤 `ActivateInputField`)은 로그인 씬에 없다(씬·`AuthManager` 프리팹이 그 스크립트 guid 를 참조하지 않음)
   - TMP 깜빡임은 `Time.unscaledTime` 기준(`TMP_InputField.cs:1156~1180`)이라 `timeScale` 과 무관
3. **값 쪽 후보(참고)** — 캐럿 너비 2 는 캔버스 배율(Scale With Screen Size, 기준 1920×1080, match 0.5) 뒤 실제 픽셀이 된다. 에디터 Game 창이 작으면(예: 960×540 → 배율 0.5 → 1px, 그보다 작으면 1px 미만) 캐럿이 가늘어 잘 안 보이거나 깜빡임이 끊겨 보일 수 있다. 캐럿은 `Text Area` 의 첫 자식 `Caret`(TMP 가 Play 때 만든다)이라 안내 글자(`Placeholder`)·입력 글자 **뒤에** 그려진다 — 빈 칸이면 안내 글자 첫 글자와 겹친다. `RectMask2D` 여백은 −8/−5(마스크를 넓힘)라 잘림 원인은 아니다

## 5. 시험

### 5-1. 배치모드 컴파일

- 띄우기 전 C: 여유 46 GB(첫 임포트 뒤 38 GB)
- `Unity.exe -batchmode -quit -nographics -projectPath <이 워크트리>`(2022.3.62f3) — **`*** Tundra build success`**, 로그의 `error CS` **0**. `Assembly-CSharp.rsp` 에 `LoginInputFeedback.cs` 가 들어 있고 결과 `Library/ScriptAssemblies/Assembly-CSharp.dll` 에 클래스가 있다. `LoginInputFeedback.cs.meta` 는 이 실행에서 Unity 가 만들었다(guid `d00b9ae065f45c343909db8408c8c570`)
- 실행은 `Exiting batchmode successfully now!`, 종료 코드 0 으로 끝났다
- 임포트가 `.vscode/settings.json`·`Assets/Assets/seo/Crime Scene Forensics/Models/Materials/wallet_01.mat`·`ProjectSettings/ShaderGraphSettings.asset` 을 바꿔 놓아 되돌렸다(이 작업과 무관한 임포트 잡음 — 커밋하지 않음)

### 5-2. 스크래치 PlayMode (저장소 밖, 선택)

빈 프로젝트(저장소 밖 스크래치 폴더) + TMP 3.0.7·UGUI·Test Framework 1.1.33 + TMP 기본 리소스, `LoginInputFeedback.cs` 를 그대로 복사. 입력칸은 실제와 같은 구조(`Image` + `Text Area`(`RectMask2D`) + `TextMeshProUGUI` + `TMP_InputField`, `targetGraphic` = 자기 `Image`)로 만들고 포커스는 `EventSystem.SetSelectedGameObject` → TMP 의 실제 활성화 경로로 줬다. 각 시험은 "칸이 실제로 포커스됐다(`isFocused`)" 를 전제로 먼저 확인한다. `-runTests -testPlatform PlayMode`

| 시험 | 결과 |
|---|---|
| 빈 `fields` — A 포커스 → A 만 칠함, B 로 옮김 → A 원래 색·B 칠함, 선택 해제 → 둘 다 원래 색 | 통과 |
| 꺼진 패널 안 칸 — 켜고 포커스 → 칠함, 포커스 중 패널 끔 → 원래 색 | 통과 |
| 배경 `Image` 없는 칸 — 포커스돼도 예외 없음, 칠해 둔 다른 칸은 되돌림 | 통과 |
| `focusColor` 알파 0 — 색 그대로 | 통과 |
| `fields` 지정 — 목록 밖 칸은 안 칠함 | 통과 |
| 포커스 중 `focusColor` 0.12 → 0.2 → 0 — 다음 프레임에 새 색 / 원래 색 | 통과 |
| 컴포넌트 끔 → 원래 색, 다시 켬 → 다시 칠함 | 통과 |
| `DontDestroyOnLoad` 칸(다른 씬) — 목록에서 빠짐(찾은 칸 0 경고 한 줄) | 통과 |
| 커서 — 잠금·숨김 → 켜질 때·첫 프레임에 풀림 | **확인 못 함.** 첫 실행은 통과했지만 전제 확인을 넣어 다시 돌리니 배치모드에서는 `Cursor.lockState = Locked` 가 걸리지 않았다(읽으면 `None`) — 빈 통과였다. 커서는 코드 읽기(두 줄)와 통합 2층으로 본다 |

8 통과 · 1 확인 불가. 시험 코드는 저장소에 넣지 않았다(명세 4장 — 저장소 밖)

## 6. 통합 메모

- **붙일 곳**: `Login.unity` 의 늘 켜진 오브젝트(예: `Canvas`)에 `LoginInputFeedback` 하나. `fields` 는 비워 둔다(= 씬의 입력칸 13개 전부 — 로그인 2·회원가입 5·아이디 찾기 2·비밀번호 재설정 4). `focusColor` 는 기본값 그대로(⚠1 — 3층에서 알파 0 / 0.12 / 0.2)
- **캐럿 확인 요령**
  1. 메인 씬 Play(커서 잠김) → 멈춤 → `Login` 씬 Play. **Esc 없이** 커서가 보이는지 먼저 본다(이 컴포넌트)
  2. 아무 데도 누르기 전에 아이디 칸에서 캐럿이 깜빡이는지 본다(`AuthManager.Start` 가 켜 둔다). 여기서 깜빡이면 캐럿 자체는 정상이고, 4장 1번(잠긴 채 누름)이 원인이었던 것
  3. 아이디 칸을 눌러 Hierarchy `Input_Username/Text Area/Caret` 이 있는지·켜졌는지·`RectTransform` 너비(=캐럿 너비)·`CanvasRenderer` 색 알파를 본다. Game 창 크기를 1920×1080(또는 고정 해상도)로 놓고 다시 본다(4장 3번)
  4. 그래도 안 보이면 Inspector 의 입력칸 `Caret Width` 를 3~4 로 Play 중 바꿔 본다(값 — 고치면 표에 남긴다). 코드가 있어야 하면 브레인에
- **2층**: Tab 이동(아이디 ↔ 비밀번호) 때 누름 표시가 칸을 따라가는지, 회원가입·계정 찾기 화면 칸도 칠해지는지, 눈 아이콘을 눌렀다 떼도 비밀번호 칸 표시가 남는지(눈 아이콘이 포커스를 되돌린다)

## 7. 문서 영향

| 문서 | 바뀔 내용 |
|---|---|
| `Docs/202_interrogation.md` 1장 로그인 스크립트 표 | `LoginInputFeedback` 행 추가 — 로그인 씬의 늘 켜진 오브젝트에 하나, 켜질 때·첫 프레임 커서 풀기, 포커스 칸 배경 `Image` 를 `focusColor`(#E8DCC6 알파 0.12 ⚠)로·빠지면 원래 색, `fields` 비면 씬의 입력칸 전부. 인스펙터 `fields`, `focusColor` |
| `Docs/201_common.md` 8장 핵심 클래스 인덱스 | `LoginInputFeedback` 행 추가. 그리고 `PlayerController` 행의 "**커서는 이 클래스만 만진다**" 를 고친다 — 로그인 씬에서는 `LoginInputFeedback` 이 커서를 푼다 |
| `Docs/Specs/Login_Reference.md` 8장 | "입력칸 하이라이트 — 뺐다" 줄에 덧붙임: 2026-10-16 UNITY-266 에서 **누를 때만 은은한 표시**(포커스 칸 배경 `#E8DCC6` 알파 0.12 ⚠)를 다시 넣었다 |
