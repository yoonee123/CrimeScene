---
task: UNITY-254
role: S2
---
# 명세: 로그인 화면 새 디자인 + 전체 볼륨 조절

- 작성: `[브레인]` 세션, 2026-10-13. **상태: 확정**(⚠ 항목은 제안값)
- Jira **UNITY-254**
- 범위: **S2 는 신규 스크립트 둘만** — `Assets/Jeong/Scripts/VolumeSettings.cs`·`VolumeSlider.cs`. **로그인 화면 디자인은 씬 작업이라 통합 몫**(`Assets/Jiho/Login.unity` — 한지호 폴더, 바인딩 3-1. 사용자가 한지호에게 알림 완료 2026-10-13). `AuthManager`(한지호)·`LoginSceneLoader`·`AudioManager`(채연주)는 바꾸지 않는다
- 병렬: 다른 작업과 파일이 겹치지 않는다
- **기준 그림: `Docs/Specs/images/Login_Screen_Mockup.svg` — 이 그림과 같게**(사용자 확정 2026-10-13)
- **⚠ 2026-10-14 대체**: 로그인 화면 디자인(2장 첫 줄·5장 로그인 화면 부분)은 사용자가 준 새 기준 그림으로 바뀌었다 → **`Specs/Login_Reference.md`(UNITY-257)** 가 정본. 이 명세의 볼륨(`VolumeSettings`·`VolumeSlider`, 3·4장)과 쉬는 시간 화면 소리 버튼은 그대로

## 1. 왜 하나

- 로그인 화면이 Unity 기본 스프라이트에 글자 제목("Crime Scene")뿐이다. Canvas Scaler 가 800×600 고정 픽셀이라 16:9 화면에서 작게 뜬다(203 L7, 한지호에게 요청돼 있던 것)
- 소리를 줄일 방법이 없다. 프로젝트에 오디오 믹서가 없고, 각 스크립트가 자기 `AudioSource` 로 직접 소리를 낸다

## 2. 확정 결정 (2026-10-13 사용자)

- 로그인 화면: 시안 그대로 — 어두운 배경 + 폴리스 라인 두 줄, 왼쪽 제목 `CRIME`/`SCENE`(빨강) + 부제, 오른쪽 로그인 카드, 오른쪽 위 소리 버튼(누르면 슬라이더). 회원가입·계정 찾기 패널도 같은 카드 모양. 배경 그림 에셋 없이 UI 만으로
- 소리: **전체 볼륨 하나**(`AudioListener.volume`). 로그인 화면과 **쉬는 시간 화면**에 둔다. 값은 저장돼 다음 실행에도 유지

## 3. `VolumeSettings` (신규, 정적)

- `public static class VolumeSettings` — `const string Key = "MasterVolume"`, 기본값 `1f` ⚠1
- `public static float Volume { get; }` / `public static void Set(float v)` — 0~1 로 자르고 `AudioListener.volume = v`, `PlayerPrefs.SetFloat` + `Save()`, `public static event Action<float> Changed` 발행
- `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]` 로 시작할 때 저장값을 `AudioListener.volume` 에 적용 — 씬에 아무것도 붙이지 않아도 로그인·메인 씬 모두 적용된다
- `AudioListener.volume` 은 씬을 바꿔도 유지되는 전역 값이다. 다른 코드가 이 값을 쓰는 곳은 없다(2026-10-13 조사) — 쓰는 곳이 생기면 보고

## 4. `VolumeSlider` (신규, UI 묶음)

| 필드 | 뜻 |
|---|---|
| `Slider slider` | 0~1. 켜질 때 `VolumeSettings.Volume` 으로 맞추고, 바꾸면 `Set` |
| `TMP_Text percentLabel` (선택) | `70%` 처럼 |
| `Button toggleButton` (선택) | 누르면 `popup` 을 켜고 끈다(시안의 스피커 버튼) |
| `GameObject popup` (선택) | 슬라이더가 든 작은 판. 처음엔 꺼 둔다 |
| `bool closeOnOutsideClick = true` ⚠2 | 판 밖을 누르면 닫힌다 |

- 다른 `VolumeSlider` 가 값을 바꾸면 `Changed` 를 받아 자기 슬라이더를 맞춘다(되먹임 없이 — `SetValueWithoutNotify`)
- 키보드 포커스·`UIFocus` 는 건드리지 않는다(쉬는 시간 화면은 이미 커서가 풀려 있다)

## 5. 통합 몫

**로그인 화면**(`Assets/Jiho/Login.unity`, 에디터로)
- Canvas Scaler → **Scale With Screen Size, 1920 × 1080**, Match 0.5(203 L7 해소)
- 시안대로 다시 배치: 배경(전체 화면 어두운 그라데이션 `Image` — 단색 두 장 겹치기로 충분), 폴리스 라인 두 줄(노란 띠 `Image` + 검은 글자 TMP, 회전), 제목·부제(Pretendard), 로그인 카드(입력칸 2·로그인 버튼·링크 2·상태 문구), 오른쪽 위 소리 버튼 + 판(`VolumeSlider`)
- **기존 오브젝트를 지우지 말고 옮기고 꾸민다** — `AuthManager` 의 직렬화 참조(입력칸·버튼·패널·`statusText`)와 `LoginSceneLoader.loginButton` 이 그대로 이어져 있어야 한다. 새로 만들면 참조를 다시 잇는다
- 회원가입·계정 찾기 패널도 같은 카드 모양(같은 자리)
- 폰트는 `PRETENDARD-BLACK SDF`(Static, 한글 11,172자) — 새 글자에 아틀라스에 없는 기호(•, ·, ⏱ 등)를 쓰면 네모가 나온다. 안 보이면 다른 기호로 바꾼다(`Specs/Font_Atlas_Static.md` 4장)
- 쓸 효과음이 있으면 버튼에 `Assets/Yeonju/Audio/4_UI/` — 이번엔 선택

**쉬는 시간 화면**(`Main_Scene` `RoundUI/BreakPanel`): 오른쪽 위에 같은 소리 버튼 + 판(`VolumeSlider`)

**Play 확인**: ① 로그인 화면이 시안과 같다(1920×1080·1280×720 두 크기 스크린샷) ② 로그인 성공 → 메인 씬, 실패 → 상태 문구, 회원가입·계정 찾기 패널 오가기 정상 ③ 소리 50% → 메인 씬 소리가 작아짐 → 다시 실행해도 50% ④ 쉬는 시간 화면 슬라이더도 같은 값 ⑤ 콘솔 에러 0

**3층**: 로그인 화면 느낌 한 번

**머지**: `Assets/Jiho/` 가 섞이므로 사용자 직접 머지

## 6. 테스트

- 배치모드 컴파일 `error CS` 0, 3·4장을 시나리오 표로 옮겨 코드 위치를 적는다(보고서)

## 7. ⚠ 확인 필요

- **⚠1 처음 볼륨 100%**
- **⚠2 판 밖을 누르면 닫힘**
