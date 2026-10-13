# S2 구현 보고: 전체 볼륨 설정 — VolumeSettings·VolumeSlider (UNITY-254)

- 작성: `[S2]` 세션, 2026-10-14
- 입력: `Docs/Specs/Login_Volume.md` (origin/main `a0c9777`, PR #432), 시안 `Docs/Specs/images/Login_Screen_Mockup.svg`
- 브랜치: `feat/unity-254-volume`
- 바꾼 파일: `Assets/Jeong/Scripts/VolumeSettings.cs`(신규)·`VolumeSlider.cs`(신규)와 각 `.meta`(배치모드 임포트가 만든 것), 이 보고서
- 로그인 화면 디자인·씬 배치(명세 5장)·`AuthManager`·`LoginSceneLoader`·`AudioManager`·팀원 폴더·씬·프리팹·`Server/`: 바꾸지 않음

## 1. 만든 것

- **`VolumeSettings`** (정적 클래스) — 전체 볼륨 하나. `Set` 이 0~1 로 자르고 `AudioListener.volume` 에 적용·`PlayerPrefs` 저장·`Changed` 발행. 첫 씬이 불리기 전에 저장값을 적용하므로 씬에 붙일 것이 없다
- **`VolumeSlider`** (MonoBehaviour) — 슬라이더 + 퍼센트 글자 + 소리 버튼 + 판. 값은 `VolumeSettings` 에만 두고, 다른 `VolumeSlider` 가 바꾸면 `Changed` 로 받아 되먹임 없이 맞춘다

## 2. 명세 3·4장 → 시나리오와 코드 위치

줄 번호는 이 브랜치의 파일 기준.

### 2-1. `VolumeSettings` (명세 3장)

| # | 때 | 동작 | 코드 위치 |
|---|---|---|---|
| 1 | — | `public static class`, 키 `"MasterVolume"`, 기본값 `1f` ⚠1 | `VolumeSettings.cs:9`, `:12` `Key`, `:15` `DefaultVolume` |
| 2 | 값을 읽을 때 | `Volume` (읽기 전용 공개, 안에서만 씀) | `:18` |
| 3 | 게임 시작(첫 씬 로드 전) | 저장값(없으면 1)을 읽어 0~1 로 자르고 `AudioListener.volume` 에 적용. 씬에 아무것도 붙이지 않아도 로그인 씬부터 적용된다 | `:35~40` `[RuntimeInitializeOnLoadMethod(BeforeSceneLoad)] ApplySaved` |
| 4 | `Set(v)` | 0~1 로 자름 → `AudioListener.volume = v` → `PlayerPrefs.SetFloat` + `Save()` → `Changed(v)` 발행 | `:46~56` (자르기 `:48`, 적용 `:49`, 저장 `:53~54`, 발행 `:55`) |
| 4' | `Set` 에 지금과 같은 값 | `AudioListener.volume` 만 다시 적용하고 저장·발행은 건너뜀 | `:50` |
| 4'' | `Set(NaN)` / 저장값이 NaN | NaN 은 `Mathf.Clamp01` 을 그대로 통과하므로 따로 거름 — `Set` 은 지금 값 유지, 시작 때는 기본값 | `:59~63` `Sanitize` |
| 5 | 씬 전환 | `AudioListener.volume` 은 전역 값이라 그대로 유지(로그인 → `Main_Scene`) | 별도 코드 없음 — 3번 한 번으로 충분 |
| 6 | 도메인 리로드를 끈 Play 반복 | 지난 Play 의 `Changed` 구독자를 비움, 3번이 저장값을 다시 읽음 | `:26~30` `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)] ResetStatics` (`UIFocus` 와 같은 관례) |

### 2-2. `VolumeSlider` (명세 4장)

| # | 때 | 동작 | 코드 위치 |
|---|---|---|---|
| 1 | 처음 켜질 때(Awake) | 슬라이더 범위를 0~1·연속값으로 맞추고 `onValueChanged` 를 코드로 붙임. 소리 버튼 `onClick` 도 붙임. **판(`popup`)은 끔** | `VolumeSlider.cs:37~58` (범위 `:46~48`, 이벤트 `:49`·`:56`, 판 끔 `:57`) |
| 2 | 켜질 때마다(OnEnable) | `Changed` 구독 + 슬라이더·글자를 `VolumeSettings.Volume` 으로 맞춤(되먹임 없이) | `:60~64` |
| 3 | 사용자가 슬라이더를 움직임 | `VolumeSettings.Set(value)` → 글자 갱신 | `:92~96` |
| 4 | 다른 `VolumeSlider` 가 값을 바꿈 | `Changed` 를 받아 `SetValueWithoutNotify` 로 맞춤 — `onValueChanged` 가 다시 불리지 않으므로 `Set` 되먹임이 없다 | `:98~101` → `:104~108` `Sync` (`:106`) |
| 5 | `percentLabel` 연결됨 | `70%` 처럼 반올림 정수 + `%` | `:107` |
| 6 | 소리 버튼(`toggleButton`) 누름 | 판을 켜고 끈다 | `:56` → `:114~118` `TogglePopup` |
| 7 | 판이 열린 채 마우스 왼쪽을 누름 (⚠2 `closeOnOutsideClick` 켬) | 누른 자리의 UI 가 판 또는 소리 버튼의 자손이 아니면 판을 닫음. 소리 버튼은 '안' 으로 본다(닫고 버튼이 다시 여는 일을 막는다) | `:80~86` `Update` → `:122~147` `IsPointerOverPopupOrButton` (`EventSystem.RaycastAll`) |
| 7' | `closeOnOutsideClick` 끔 | 판 밖을 눌러도 안 닫힘 (소리 버튼으로만) | `:82` |
| 7'' | 씬에 `EventSystem` 이 없음 | 닫지 않음 (그때는 UI 자체를 누를 수 없다) | `:125` |
| 8 | 컴포넌트가 꺼짐(쉬는 시간 화면 닫힘 등) | 구독 해제 + 판 닫기 — 다시 켜지면 닫힌 채로 시작 | `:66~72` |
| 9 | 선택 필드(`percentLabel`·`toggleButton`·`popup`) 비어 있음 | 해당 동작만 건너뜀. `slider` 가 비면 경고 한 줄 | 각 null 검사, 경고 `:53` |
| 10 | `popup` 을 이 컴포넌트와 같은 오브젝트로 연결 | 경고 한 줄 (닫힌 동안 버튼이 동작하지 않는다 — 통합 메모 참조) | `:39~42` |
| — | 키보드 포커스·`UIFocus` | 건드리지 않음 | 두 파일에 `UIFocus`·`SetSelectedGameObject` 호출 없음 |

## 3. `AudioListener.volume` 을 쓰는 다른 곳 — 다시 확인 (명세 3장 끝)

- `git grep AudioListener -- "Assets/*.cs"` (origin/main `a0c9777`): **0건**. 이번 브랜치에서는 `VolumeSettings.cs:39`·`:49` 둘뿐
- 씬·프리팹의 `AudioListener` 일치는 카메라·플레이어에 붙은 **컴포넌트**이고 볼륨 코드가 아니다(`201_common.md:80`)
- `AudioMixer`·`VideoPlayer`·`.mute` 를 쓰는 스크립트: main 에 0건 → 모든 소리가 `AudioSource` 로 나므로 전체 볼륨이 다 곱해진다
- **아직 main 에 없는 엔딩 영상**(UNITY-249, PR #408 head `7a85fa9`) `EndingPlayer.cs` 는 `VideoAudioOutputMode.AudioSource`(`:169`) 또는 `None`(`:165`) — `Direct` 가 아니므로 영상 소리에도 전체 볼륨이 적용된다. 누가 `Direct` 로 바꾸면 Unity 오디오 믹싱을 거치지 않아 이 볼륨이 안 먹을 수 있다
- `PlayerPrefs` 키 충돌 없음: 기존 키는 `AuthToken`·`UserNickname`(`AuthManager`), `NotebookMemo_Tab_<i>`(`NotebookManager`). `PlayerPrefs.DeleteAll` 호출 0건(`LoginSceneLoader` 는 `DeleteKey(AuthToken)` 뿐) — 로그인 때 볼륨이 지워지지 않는다

## 4. 검증

### 4-1. 배치모드 컴파일

- `Unity.exe(2022.3.62f3) -batchmode -quit -nographics -projectPath <워크트리> -logFile <로그>`, `Wait-Process` 로 종료까지 기다림
- 1차: `error CS1061` — `PointerEventData.eventSystem` 이 공개 속성이 아니다. 만든 때의 `EventSystem` 을 필드(`pointerDataOwner`)로 따로 기억하게 고침
- 2차(최종): 종료 코드 0, `error CS` **0건**, `Tundra build success`, `Exiting batchmode successfully`. 두 파일 관련 `warning CS` 0건
- 임포트가 건드린 무관한 파일(`.vscode/settings.json`, `Assets/Assets/seo/Crime Scene Forensics/Models/Materials/` 의 `crime_tape_01`·`handbag_01`·`phone_01`·`phone_02.mat`) 은 `git restore` 로 되돌렸다(커밋에 없음)
- 새 파일은 UTF-8(BOM 없음)·LF — 기존 스크립트의 저장소 안 형식(`i/lf`)과 같다

### 4-2. 하지 않은 것

- Play Mode — 워크트리에 에디터가 없다. 명세 5장 통합 확인 몫(③ 50% → 메인 씬 소리 작아짐 → 다시 실행해도 50%, ④ 쉬는 시간 화면 슬라이더도 같은 값)
- EditMode 테스트 — 명세 6장에 없다

## 5. 판단한 것

| # | 내용 | 이유 |
|---|---|---|
| 1 | `Volume` 은 `AudioListener.volume` 을 읽지 않고 따로 든 값(`private set`) | 저장값·발행값과 늘 같게 둔다. 다른 코드가 `AudioListener.volume` 을 쓰지 않으므로(3장) 둘이 어긋날 일도 없다 |
| 2 | `Set` 에 같은 값이 오면 저장·발행을 건너뜀 (`AudioListener.volume` 은 매번 다시 적용) | 슬라이더를 끄는 동안 같은 값이 거듭 들어온다. 값이 바뀐 프레임마다 `PlayerPrefs.Save()` 는 명세대로 부른다 — Windows 에선 레지스트리 쓰기라 체감 문제는 없을 것으로 본다. 문제가 되면 "손을 뗄 때 저장" 으로 바꿀 수 있다(브레인 판단) |
| 3 | NaN 을 거름 | `Mathf.Clamp01(NaN)` 은 NaN 을 돌려준다. `AudioListener.volume = NaN` 을 막는다 |
| 4 | `SubsystemRegistration` 에서 `Changed` 를 비움 | `UIFocus` 와 같은 관례. 도메인 리로드를 끈 Play 반복에서 파괴된 슬라이더가 구독자로 남지 않게 |
| 5 | 슬라이더 범위·연속값을 `Awake` 에서 코드로 0/1/false 로 맞춤 | 명세 "0~1" 을 인스펙터 설정에 맡기지 않는다. 리스너를 붙이기 **전**에 맞추므로 범위 설정이 `Set` 을 부르지 않는다 |
| 6 | 판 밖 판정을 `EventSystem.RaycastAll` 로 — 누른 자리 UI 가 판·소리 버튼의 자손이면 '안' | 판 자기 사각형만 보면 사각형 밖으로 튀어나온 손잡이 등을 '밖' 으로 본다. 소리 버튼을 '안' 으로 보지 않으면 `Update` 가 닫고 버튼 `onClick` 이 다시 여는 순서 문제가 생긴다(두 `Update` 순서는 정해져 있지 않다). UI 가 없는 빈 곳을 누르면 닫힌다 |
| 7 | 컴포넌트가 꺼질 때 판도 닫음 | 명세 "처음엔 꺼 둔다" 를 화면을 열 때마다로 읽었다 — 쉬는 시간 화면을 다시 열면 판이 닫힌 채로 시작한다 |
| 8 | 마우스 왼쪽만 본다 (`Input.GetMouseButtonDown(0)`) | 프로젝트 입력이 옛 Input Manager(`activeInputHandler: 0`)이고 PC 전용이다. 다른 스크립트(`RoundBreakPanel` 등)도 `Input` 을 쓴다 |
| 9 | `Key`·`DefaultVolume` 을 `public const` 로 | 명세는 `const string Key` 만 적었다. 공개해도 해가 없고 통합·테스트에서 키를 다시 적지 않아도 된다 |
| 10 | 버튼·슬라이더 이벤트를 `Awake` 에서 코드로 붙임 | `RoundBreakPanel` 관례. 인스펙터 `OnClick`·`OnValueChanged` 칸은 비워 둔다(두 번 불리지 않게) |
| 11 | ESC 로 판 닫기·버튼 효과음은 넣지 않음 | 명세에 없다 |

## 6. 통합 메모 (명세 5장 — 씬 작업은 통합 몫)

### 6-1. 오브젝트 구조 (로그인·쉬는 시간 공통)

```
VolumeControl        ← VolumeSlider 를 여기 붙인다 (늘 켜진 오브젝트)
├─ SoundButton       ← Button + 원형 Image + 스피커 아이콘   → toggleButton
└─ VolumePopup       ← 판 배경 Image (Raycast Target 켬)     → popup  (처음엔 꺼 둬도, 켜 둬도 Awake 가 끈다)
   ├─ Label          ← TMP "소리"
   ├─ Slider         ← UI Slider (범위는 코드가 0~1 로 맞춘다)  → slider
   └─ Percent        ← TMP "70%"                              → percentLabel
```

- **`VolumeSlider` 를 `VolumePopup` 에 붙이지 않는다.** 판이 꺼져 있는 동안 버튼이 동작하지 않는다(경고 한 줄이 뜬다)
- 판 배경 `Image` 의 **Raycast Target 을 켜 둔다.** 꺼져 있으면 판 빈 곳을 눌러도 '밖' 으로 보고 닫힌다
- Slider·Button 의 인스펙터 `OnValueChanged`·`OnClick` 칸은 **비워 둔다**(코드가 붙인다)
- 판은 같은 Canvas 안에서 다른 UI 보다 **아래쪽(나중에 그려지는) 형제**로 두어 위에 겹쳐 보이게 한다
- 글자: `소리`·숫자·`%` 뿐 — `PRETENDARD-BLACK SDF` 에 있는 글자다(명세 5장 폰트 주의와 무관)

### 6-2. 배치 값 (시안 1600×900 → 1920×1080, ×1.2. 오른쪽 위 앵커)

| 것 | 시안 | 1920×1080 기준 (대략) |
|---|---|---|
| 소리 버튼 | 원 중심 (1530, 62), 반지름 28 | 68×68, 오른쪽에서 ~50·위에서 ~40 (중심 오른쪽 84·위 74) |
| 판 | x 1236~1566, y 104~180 | 396×91, 오른쪽에서 ~41·위에서 ~125 |
| 슬라이더 막대 | 폭 230, 높이 6, 채움 빨강 `#c81e1e`, 손잡이 흰 원 r11 | 폭 ~276, 높이 ~7, 손잡이 ~26 |
| 퍼센트 | 슬라이더 오른쪽 `70%` | 글자 크기 ~20 |

### 6-3. 붙이는 곳

- **로그인 화면**(`Assets/Jiho/Login.unity`): 로그인 Canvas 아래 오른쪽 위에 6-1 구조. `AuthManager`·`LoginSceneLoader` 연결과 무관하다(따로 잇는 것 없음)
- **쉬는 시간 화면**(`Main_Scene` `RoundUI/BreakPanel`): `BreakPanel` 의 자식으로 오른쪽 위에 같은 구조. `RoundBreakPanel` 이 화면을 닫으면 `VolumeSlider` 가 꺼지며 판도 닫힌다. 지목·초기화 확인 화면이 오른쪽 위에 겹치는지 2층에서 본다
- 두 곳은 같은 씬에 동시에 있지 않지만, 있어도 `Changed` 로 서로 맞춰진다. 두 곳 모양을 같게 하려면 통합이 프리팹으로 만들어 써도 된다(선택)

### 6-4. 확인 요령 (명세 5장 ③④)

- ③: 로그인 화면에서 50% → 로그인 → 메인 씬 소리가 작음 → Play 를 껐다 켬 → 로그인 화면 슬라이더가 50%. 저장 위치는 `PlayerPrefs` `MasterVolume`
- ④: 쉬는 시간 화면을 열면 슬라이더가 같은 값. 여기서 바꾸고 닫았다 다시 열어도 그 값
- 처음 상태(⚠1 100%)를 다시 보려면 `PlayerPrefs.DeleteKey("MasterVolume")` 뒤 Play
- 화면이 바뀌는 작업이지만 S2 산출은 스크립트뿐이라 이 브랜치만으로는 미리보기할 화면이 없다 — 미리보기 여부는 브레인 판단

## 7. ⚠ 확인 필요 (명세 그대로, 확정하지 않음)

- ⚠1 처음 볼륨 100% — `VolumeSettings.DefaultVolume = 1f` (`VolumeSettings.cs:15`)
- ⚠2 판 밖을 누르면 닫힘 — `VolumeSlider.closeOnOutsideClick = true` (`VolumeSlider.cs:28`, 인스펙터에서 끌 수 있다)

## 문서 영향

- `Docs/202_interrogation.md` — `Assets/Jeong` 스크립트 표에 두 줄 추가: `VolumeSettings`(정적, 전체 볼륨 `AudioListener.volume`·`PlayerPrefs` `MasterVolume`, 시작 때 자동 적용, 씬 연결 없음)·`VolumeSlider`(슬라이더·퍼센트·소리 버튼·판, 인스펙터 `slider`·`percentLabel`·`toggleButton`·`popup`·`closeOnOutsideClick`). 통합(INTEGRATED) 뒤 브레인 판단
- `Docs/205_audio_sequence.md` — 1장 `AudioManager` 근처에 "전체 볼륨은 `VolumeSettings`(`AudioListener.volume`)가 모든 `AudioSource` 위에 곱한다. `AudioManager` 의 소스별 볼륨과 별개" 한 줄. 통합 뒤 브레인 판단
- 그 밖: 없음 (`203_suspect_items.md` L7 해소·`Planning/남은작업_2026-10-27.md` 49줄은 통합 결과로 브레인이 갱신)
