# S3 검증 보고: 전체 볼륨 설정 — VolumeSettings·VolumeSlider (UNITY-254)

- 작성: `[S3]` 세션, 2026-10-14
- 대상: PR #434 `feat/unity-254-volume` — **검증 head `b69c7369b1e163edbd69ecdd8d2ceb5ae8cc9472`** (`gh pr view 434 --json headRefOid`)
- 입력: 명세 `Docs/Specs/Login_Volume.md`(origin/main), 시안 `Docs/Specs/images/Login_Screen_Mockup.svg`, S2 보고서 `Docs/Reviews/2026-10-13_S2_LoginVolume.md`(PR 브랜치)
- 방법: 워크트리에서 PR head 를 detached 로 체크아웃해 배치모드 컴파일, 줄 단위 코드 추적, 저장소 밖 스크래치 Unity 프로젝트에서 **두 스크립트 원본 그대로** PlayMode 테스트(5장)
- 브레인 판단(결함으로 올리지 않음): 드래그 중 값이 바뀐 프레임마다 `PlayerPrefs.Save()` — 그대로 둔다

## 판정: **통과**

명세 3장(`VolumeSettings`)과 4장(`VolumeSlider`)의 동작이 모두 구현돼 있고, S2 판단 11건 가운데 명세 뜻을 해치는 것은 없다. 컴파일 `error CS` 0·`warning CS` 0. 스크래치 프로젝트에서 두 스크립트를 그대로 넣고 실제 Play 생명주기로 돌린 PlayMode 테스트 **13/13 통과**. 쉬는 시간 화면이 판이 열린 채 닫히는 경우, 씬이 내려가는 경우에도 에러 로그·구독 누수가 없다. 발견은 정보 3건뿐이고 고칠 것은 없다.

검증 중 **C: 드라이브 여유가 0.4 GB 까지 줄었다**(10장). 코드와 무관하지만 통합 전에 공간을 확보해야 한다.

## 1. 범위 (볼 것 5)

| 확인 | 결과 |
|---|---|
| `git diff --stat origin/main...b69c736` | `Assets/Jeong/Scripts/VolumeSettings.cs` +64, `VolumeSlider.cs` +148, 각 `.meta` +11, `Docs/Reviews/2026-10-13_S2_LoginVolume.md` +138. **이 다섯뿐**, 전부 신규(삭제 0) |
| 씬·프리팹·팀원 폴더·`AuthManager`·`LoginSceneLoader`·`AudioManager`·`Server/` | 0 |
| `.meta` | 표준 `MonoImporter`. guid `48b72a27…`·`5d22b637…` 는 origin/main 과 열린 PR 6개(#435·#433·#427·#421·#418·#417) 어디에도 없음 |
| 줄끝·인코딩 | `i/lf` — 기존 스크립트(`RoundBreakPanel.cs` 등)와 같음 |
| 열린 PR 과 파일 겹침 | 0 |
| 최신 main(`08730e4`)과 병합 | `git merge-tree --write-tree origin/main b69c736` 충돌 없음 |

## 2. 배치모드 컴파일 (볼 것 1)

- `Unity.exe(2022.3.62f3) -batchmode -quit -nographics -projectPath <워크트리> -logFile <로그>`, `Start-Process … | Wait-Process` 로 종료까지 기다림
- `Csc Library/Bee/artifacts/…/Assembly-CSharp.dll (+2 others)` — CacheHit 표시 없는 실제 컴파일 → `*** Tundra build success`. **`error CS` 0건, `warning CS` 0건**(로그 전체)
- 만들어진 `Library/ScriptAssemblies/Assembly-CSharp.dll` 안에 `VolumeSettings`·`VolumeSlider`·`ApplySaved`·`ResetStatics`·`IsPointerOverPopupOrButton` 이름이 있음 — 두 파일이 실제로 컴파일에 들어갔다
- **종료 코드는 1** 이었다. 원인은 컴파일이 아니라 디스크: 컴파일이 끝난 뒤 이어진 패키지 에셋 임포트(`.uss` 등)에서 `Failed to write the asset file` / `Assertion failed on expression: 'success && actual == size'` 가 이어지다 `Exiting batchmode` 줄 없이 끝났다. 그때 C: 여유 0.43 GB(10장). 컴파일 판정에는 영향 없다
- 임포트가 건드린 저장소 파일: 없음(`git status` 깨끗)

## 3. `VolumeSettings` — 명세 3장 (볼 것 2)

| 명세 | 위치 | 확인 |
|---|---|---|
| `public static class`, `Key = "MasterVolume"`, 기본값 `1f` ⚠1 | `VolumeSettings.cs:9`, `:12`, `:15` | ⚠1 은 확정하지 않고 `DefaultVolume` 상수로만 둠 |
| `public static float Volume { get; }` | `:18` (`private set`) | 공개 읽기만 |
| `Set(v)`: 0~1 자르기 → `AudioListener.volume` → `SetFloat`+`Save` → `Changed` | `:46~56` | 순서 그대로. 발행값은 자른 값(T03) |
| 같은 값이면 저장·발행 건너뜀 | `:50` | `AudioListener.volume` 적용(`:49`)이 **검사보다 먼저**라 같은 값이어도 다시 적용된다(T03: 밖에서 0.8 로 바뀐 뒤 `Set(0.3)` → 0.3) |
| ↳ 처음 적용을 막지 않는가 | `:35~40` | 시작 적용은 `Set` 을 거치지 않고 `Volume`·`AudioListener.volume` 을 직접 쓴다 → 건너뜀 검사와 무관. 저장값이 기본값(1)과 같아도 적용된다(T02 마지막 줄: 시작 전 0.9 → 1) |
| NaN | `:59~63` | `Set(NaN)` → 지금 값 유지·발행 없음, 저장값 NaN → 기본값. `+Inf` → 1, 저장값 5 → 1, −2 → 0 (T02·T03) |
| 시작 때 저장값 적용 `BeforeSceneLoad` | `:35~40` | 첫 씬 `Awake` 전에 돈다 → 첫 씬의 `VolumeSlider.OnEnable` 이 이미 적용된 값을 읽는다. 실제 Play 진입에서 저장값 0.37 이 `Volume`·`AudioListener.volume` 에 들어온 것을 확인(T01) |
| 정적 이벤트 초기화 | `:26~30` `SubsystemRegistration` | `BeforeSceneLoad` 보다 먼저 돈다. 구독자를 비움(T99). `Volume` 은 비우지 않지만 바로 뒤 `ApplySaved` 가 다시 읽으므로 도메인 리로드를 끈 Play 반복에서도 저장값으로 시작한다. `UIFocus.cs:33`·`RoundState.cs:126`·`GameFlowManager.cs:60` 과 같은 관례 |

## 4. `VolumeSlider` — 명세 4장 (볼 것 3)

| 명세·볼 것 | 위치 | 확인 |
|---|---|---|
| 켜질 때 값 맞춤 | `:60~64` → `:104~108` | `SetValueWithoutNotify` 로 맞춘다 — 켜질 때 `Set` 이 불리지 않는다(T10) |
| `Awake` 의 범위 0~1·연속값 | `:44~50` | 리스너를 붙이기 **전**에 바꾸므로 범위 조정이 `Set` 을 부르지 않는다. 인스펙터에서 0~10·정수로 둔 슬라이더도 0~1·연속으로 바뀌고 볼륨은 그대로(T10) |
| 바꾸면 `Set` | `:92~96` | 슬라이더 0.65 → `Volume`·`AudioListener.volume`·`PlayerPrefs` 모두 0.65(T10) |
| 다른 슬라이더 변경 반영, 되먹임 없음 | `:98~101` → `:106` | A 를 바꾸면 B 가 따라오고 B 의 `onValueChanged` 는 0회, `Changed` 는 1회. 반대 방향·코드에서 `Set` 해도 같다(T12) |
| `percentLabel` | `:107` | `70%`·`0%`·`100%`·`25%`. 같은 값이라 `Changed` 가 오지 않아도 `:95` 가 글자를 맞춘다(T16). `%`·숫자는 `PRETENDARD-BLACK SDF`(Static) 에 있음(`m_Unicode: 37`·`48`) |
| 펼치기 버튼 | `:56` → `:114~118` | 열고 닫기, `IsPopupOpen` 일치(T13) |
| 판 밖 클릭 닫기 ⚠2 | `:80~86` → `:122~147` | 판정 함수를 실제 `EventSystem.RaycastAll` 로 확인(T17): 판 위·**소리 버튼 위**·판 밖으로 나간 판의 자손(손잡이) 위 → '안', 다른 UI·빈 곳 → '밖', `EventSystem` 없음 → 닫지 않음 |
| ↳ 소리 버튼을 눌렀을 때 닫혔다 다시 열리는 순서 문제 | 위 | `Update` 는 **누를 때**(`GetMouseButtonDown`), `Button.onClick` 은 **뗄 때** 돈다. 열린 판에서 소리 버튼을 누르면 버튼이 '안' 이라 `Update` 가 닫지 않고, 뗄 때 토글이 닫는다 → 한 번에 닫힘. 닫힌 판에서는 `Update` 가 `:82` 에서 바로 돌아가므로 토글만 연다. 누름·뗌이 한 프레임에 들어와도 버튼이 '안' 이라 `Update`·`EventSystem` 순서와 무관 |
| 꺼질 때 판 닫기 | `:66~72` | 판이 열린 채 **부모(쉬는 시간 화면)를 끄면** `OnDisable` 이 자식인 판을 끈다 — 부모 비활성화 도중의 `SetActive` 지만 에러·경고 로그 0. 다시 열면 판은 닫힌 채, 꺼진 동안 바뀐 값으로 맞춤. 컴포넌트 오브젝트 자체를 끌 때·캔버스째 끌 때도 같다(T11) |
| 구독 해제·누수 | `:62`, `:68` | 켜고 끄기를 거듭해도 구독자는 하나(T11), 켜진 채 파괴 → 해제(T14), 판이 열린 채 씬이 내려감(로그인 → 메인 전환과 같은 경로) → 해제·에러 0(T15). 버튼·슬라이더 리스너는 `OnDestroy`(`:74~78`)에서 뗀다 |
| 키보드 포커스·`UIFocus` | 두 파일 | `UIFocus`·`SetSelectedGameObject` 호출 없음 |

## 5. 런타임 확인 — 스크래치 PlayMode 테스트

워크트리에는 에디터가 없고 메인 트리 에디터는 통합 세션 몫이라, 세션 임시 폴더에 최소 Unity 2022.3.62f3 프로젝트(`ugui 1.0.0`·`textmeshpro 3.0.7`·`test-framework 1.1.33`)를 만들고 **PR head 의 두 파일을 바이트 그대로 복사**(`cmp` 일치)해 `-batchmode -runTests -testPlatform PlayMode` 로 돌렸다. 비공개 필드는 오브젝트를 켜기 전에 리플렉션으로 연결해 통합 메모 6-1 구조(`Panel > VolumeControl(VolumeSlider) > [SoundButton, VolumePopup > Slider(, Percent)]`)를 만들었다. 에러·예외 로그는 `Application.logMessageReceived` 로 모아 테스트마다 0 인지 보았다(T16·T18 은 TMP 기본 리소스가 없는 프로젝트라 제외). 스크래치 프로젝트의 `productName` 을 따로 두고(`VolTest254`) 확인한 뒤에만 `PlayerPrefs` 를 썼으므로 CrimeScene 에디터의 `PlayerPrefs` 는 건드리지 않았다.

| # | 내용 | 결과 |
|---|---|---|
| T01 | Play 진입 전 저장값 0.37 → 진입 직후 `Volume`·`AudioListener.volume` = 0.37 (`BeforeSceneLoad`) | 통과 |
| T02 | `ApplySaved` 저장값 0.42 / 5 / −2 / NaN / 없음 / +Inf / 1(시작 전 0.9) → 0.42 / 1 / 0 / 1 / 1 / 1 / 1 | 통과 |
| T03 | `Set` 자르기·저장·발행 1회, 같은 값 건너뜀(발행 0·적용은 다시), NaN 유지, +Inf → 1 | 통과 |
| T10 | 켜질 때 판 닫힘·범위 0~1 연속·값 맞춤(`Set` 안 부름), 슬라이더 → `Set` | 통과, 로그 0 |
| T11 | 쉬는 시간 흐름: 꺼진 패널 → 열기(활성화 안에서 Awake) → 판 열기 → 패널 닫기 → 꺼진 동안 값 변경 → 다시 열기, 컴포넌트·캔버스째 끄기 | 통과, 로그 0 |
| T12 | 슬라이더 둘 — 서로 따라옴, 되먹임 0 | 통과 |
| T13 | 소리 버튼 토글 | 통과 |
| T14 | 켜진 채 파괴 → 구독 해제, 이후 `Set` 예외 없음 | 통과 |
| T15 | 판이 열린 채 씬 언로드 → 구독 해제, 로그 0 | 통과 |
| T16 | 퍼센트 글자 | 통과 |
| T17 | 판 밖 판정 (실제 레이캐스트, 화면 640×480) | 통과 |
| T18 | (정보) 잘못 붙인 구조 — `popup` = 자기 오브젝트: 경고 한 줄 후 스스로 꺼짐. `popup` = 조상: 경고 없음·에러 0·버튼으로 열고 닫기 동작 | 판정에 안 씀 |
| T99 | `ResetStatics` 가 구독자를 비움 | 통과 |

**못 본 것**: `Update` 의 입력 부분(`Input.GetMouseButtonDown(0)`) — 배치모드에서는 마우스를 누를 수 없다. 판정 함수는 T17 로 보았으므로 남는 것은 "누르면 판정 함수를 부른다" 한 줄(`:83~85`)이다 → 통합 2층(9장).

## 6. `AudioListener.volume`·`pause` 를 쓰는 다른 곳 (볼 것 4)

- `git grep -E "AudioListener\.|ignoreListenerVolume|ignoreListenerPause|AudioSettings\.|AudioMixer|PlayerPrefs\.DeleteAll"` — origin/main(`08730e4`, #408 머지 포함) `Assets/*.cs`: **0건**. 열린 PR 6개 head: **0건**. PR 브랜치에서는 `VolumeSettings.cs:39`·`:49` 둘뿐
- `AudioSource.ignoreListenerVolume`(이 볼륨을 무시하는 속성) 사용 0 → 모든 `AudioSource` 에 전체 볼륨이 곱해진다
- **엔딩 영상**(#408, 이제 main): `EndingPlayer.SetupAudio`(`EndingPlayer.cs:161~173`)가 `Prepare`(`:157`) 전에 `audioOutputMode` 를 `AudioSource`(`:169`) 또는 `None`(`:165`)으로 정한다 → 영상 소리도 `AudioSource` 를 거쳐 전체 볼륨이 적용된다. 단, 씬 직렬화 값은 `Direct` 다 — 7장 F1
- `PlayerPrefs` 키 충돌 없음: 기존 키는 `AuthToken`·`UserNickname`(`AuthManager.cs:239~240`), `NotebookMemo…`(`NotebookManager.cs:89`·`:100`). 지우는 곳은 `LoginSceneLoader.cs:65` `DeleteKey(AuthTokenKey)` 하나 — 로그아웃·재로그인 때 볼륨이 지워지지 않는다

## 7. 발견

| # | 심각도 | 파일:줄 | 내용 | 재현·근거 |
|---|---|---|---|---|
| F1 | 정보 | `Assets/Main/Main_Scene.unity:14392` (origin/main) | `Ending` 오브젝트 `VideoPlayer` 의 직렬화 값이 `m_AudioOutputMode: 2`(**Direct**). 지금은 `EndingPlayer.SetupAudio` 가 재생 전에 `AudioSource`/`None` 으로 바꾸므로 전체 볼륨이 먹는다. 이 VideoPlayer 를 `EndingPlayer` 를 거치지 않고 재생하거나 `SetupAudio` 를 바꾸면 Direct 출력은 `AudioListener.volume` 을 거치지 않는다 | `git grep -n m_AudioOutputMode origin/main -- "Assets/*.unity"` (씬 전체에 VideoPlayer 1개). 고칠 것 없음 — 엔딩 쪽을 바꿀 때 참고 |
| F2 | 정보 | `VolumeSlider.cs:83~85` | 판 밖 닫기의 입력 부분은 실행으로 확인하지 못했다(5장 끝). 판정 함수는 T17 로 확인 | 통합 2층 확인 항목으로 넘김(9장 2) |
| F3 | 정보 | `VolumeSlider.cs:39~42` | 잘못 붙임 경고는 `popup == gameObject` 만 본다. `popup` 이 컴포넌트의 조상인 구조는 경고가 없지만 실측으로 에러 없이 동작한다(T18) | 고칠 것 없음. 통합은 6-1 구조를 따른다 |

## 8. S2 판단 11건 (보고서 5장) — 명세 3·4장 뜻을 해치는가

| # | 판단 | 의견 |
|---|---|---|
| 1 | `Volume` 을 따로 든 값으로 | 문제없음. 다른 코드가 `AudioListener.volume` 을 쓰지 않으므로(6장) 어긋날 경로가 없고, `Set` 이 매번 다시 적용한다 |
| 2 | 같은 값이면 저장·발행 건너뜀 | 문제없음. 상태가 안 바뀌면 알릴 것이 없다. 건너뛰어도 `AudioListener.volume` 은 다시 적용(T03). 프레임마다 `Save` 는 브레인 판단대로 유지 |
| 3 | NaN 거름 | 명세 "0~1 로 자르고" 를 강화. 문제없음 |
| 4 | `SubsystemRegistration` 초기화 | 기존 관례와 같음. 문제없음 |
| 5 | 범위를 `Awake` 에서 코드로 | 명세 "0~1" 그대로이고 `Set` 을 부르지 않음(T10). 문제없음 |
| 6 | 판 밖 판정에 `RaycastAll`, 소리 버튼은 '안' | ⚠2 "판 밖을 누르면 닫힌다" 의 뜻대로이고, 소리 버튼을 '안' 으로 봐야 토글이 한 번에 닫힌다(4장). 문제없음 |
| 7 | 꺼질 때 판 닫기 | 명세 "처음엔 꺼 둔다" 를 화면을 열 때마다로 읽음 — 시안의 펼침 판과 맞고 부모 비활성화 중에도 에러 없음(T11). 문제없음 |
| 8 | 마우스 왼쪽만 | `activeInputHandler: 0`(옛 Input Manager) 확인. PC 전용이라 문제없음 |
| 9 | `Key`·`DefaultVolume` 을 `public const` | 명세보다 넓게 공개했지만 해가 없음 |
| 10 | 이벤트를 `Awake` 에서 코드로 | `TogglePopup`·`OnSliderChanged` 는 `private` 이라 인스펙터에서 이중 연결될 수 없다. 문제없음 |
| 11 | ESC 닫기·효과음 없음 | 명세에 없음. 문제없음 |

## 9. 통합에 넘길 것

1. **구조**: S2 보고서 6-1 그대로 — `VolumeSlider` 는 늘 켜진 `VolumeControl` 에, 판(`VolumePopup`) 배경 `Image` 의 Raycast Target 켬, Slider·Button 의 인스펙터 `OnValueChanged`·`OnClick` 은 비움. 쉬는 시간 화면에서 `BreakPanel` 의 자식으로 두면 화면이 닫힐 때 판도 닫힌다(T11 로 에러 없음 확인)
2. **2층 추가 확인(F2)**: 판을 연 채 ① 판 밖 빈 곳 클릭 → 닫힘 ② 소리 버튼 다시 클릭 → 한 번에 닫힘(깜빡임 없음) ③ 슬라이더 끌다가 판 밖에서 놓기 → 닫히지 않음 ④ 쉬는 시간 화면의 다른 버튼 클릭 → 판 닫히고 그 버튼도 동작
3. **명세 5장 ③④**: 저장 위치는 에디터 `PlayerPrefs`(`DefaultCompany`/`My project`) 의 `MasterVolume`. 확인 뒤 처음 상태(⚠1 100%)로 되돌리려면 `PlayerPrefs.DeleteKey("MasterVolume")`
4. **디스크(10장)**: 통합 에디터가 임포트·씬 저장 중 쓰기에 실패할 수 있으니 통합 전에 공간부터 확보

## 10. 환경 — C: 드라이브 여유 부족

- 검증 시작 때 이 워크트리에 `Library` 가 없어 배치모드 컴파일이 전체 임포트를 했고, `Library` 가 **3.5 GB** 로 자란 뒤 C: 여유가 **0.43 GB** 가 됐다(이후 0.41 GB). 2장의 종료 코드 1 이 그 결과다
- 늘어난 것: `C:\Unity\Workspace\CrimeScene\.claude\worktrees\practical-ramanujan-e8b66a\Library`(3.5 GB, 다시 만들 수 있는 캐시), 이 세션 임시 폴더의 스크래치 프로젝트 `VolTest254`(0.24 GB)
- **지우지 않았다** — 하네스 규약상 폴더를 손으로 재귀 삭제하지 않는다. 이 워크트리 정리(홈 규약 4장 7단계) 때 함께 지워지며, 그 전에 공간이 필요하면 사용자가 지운다

## 문서 영향

없음. S2 보고서의 문서 영향(`202_interrogation.md`·`205_audio_sequence.md` 한 줄씩, 통합 뒤 브레인 판단)에 동의한다.
