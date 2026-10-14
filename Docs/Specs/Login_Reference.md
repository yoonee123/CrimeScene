---
task: UNITY-257
role: S2
---
# 명세: 로그인 화면 — 사용자 기준 그림(가죽 파우치)대로 + GUEST 로그인·비밀번호 보기

- 작성: `[브레인]` 세션, 2026-10-14. **상태: 확정**(⚠ 항목은 제안값)
- Jira **UNITY-257**. **`Specs/Login_Volume.md` 의 로그인 화면 시안(2장·5장 로그인 부분)을 대체한다** — 볼륨(`VolumeSettings`·`VolumeSlider`, UNITY-254)은 그대로 쓴다
- 범위: **S2 는 `Assets/Jeong/` 만** — 그림 파일 가져오기(`Assets/Jeong/Image/Login/`), 신규 스크립트 `GuestLogin.cs`·`PasswordRevealToggle.cs`. 로그인 씬(`Assets/Jiho/Login.unity`, 한지호 폴더 — 바인딩 3-1, 사용자가 한지호에게 알림 완료 2026-10-13) 배치는 **통합 몫**(5장). `AuthManager`(한지호)·`LoginSceneLoader` 는 바꾸지 않는다
- **기준 그림: 사용자 제공 `C:\Users\User\OneDrive\문서\카카오톡 받은 파일\KakaoTalk_20261014_104232167.png` — 이 그림과 같게**(사용자 2026-10-14 "첫번째 사진처럼 로그인 화면을 만들어야 해"). 저장소 사본은 `Docs/Specs/images/Login_Reference.png`

## 1. 왜 하나

사용자가 로그인 화면 기준 그림과 부품 이미지를 직접 줬다(2026-10-14). 어제 브레인 시안(`Login_Screen_Mockup.svg`, 어두운 배경 + 카드)은 쓰지 않는다.

## 2. 기준 그림 요소 (위에서 아래로)

| 요소 | 내용 |
|---|---|
| 배경 | 사무실 일러스트 전체 화면 — 원본 `KakaoTalk_20261014_104232167_01.png`(파우치·글자 없는 배경) |
| 제목 | 두 줄, 베이지(#D9C7A6 근처), 굵은 장체: `CRIME SCENE :` / `미녀대회 살인사건` — **그림 글자 그대로**(⚠1 글꼴) |
| 파우치 | 가운데 가죽 파우치. 위로 돋보기·수첩이 꽂혀 나온 모양(부품 겹쳐 조립) |
| 입력칸 둘 | 파우치 안 어두운 판 두 장, 안내 문구 `ACCOUNT`·`PASSWORD`(회색 베이지) |
| 비밀번호 눈 | 부품의 눈 아이콘 — 비밀번호 칸 오른쪽 안. 누르면 비밀번호가 보였다 가려진다(⚠2 — 기준 그림에는 안 보인다. 부품으로 왔으니 이 자리) |
| 로그인 버튼 | 금색 판 `ENTER CRIME SCENE`(어두운 갈색 굵은 글자) + 오른쪽 끝 지문 무늬(부품) |
| 게스트 버튼 | 빨간 판 `GUEST 로그인`(흰 굵은 글자) |
| 회원가입 | **파우치 아래 작은 글씨 링크 둘** `회원가입 · 아이디/비밀번호 찾기`(사용자 확정 2026-10-14 — 그림에는 없음). **새 기능이 아니라 기존 버튼 `Btn_GoToRegister`·`Btn_Find Account` 를 옮기고 글씨로 꾸민 것** — 누르면 지금처럼 `AuthManager` 의 회원가입·계정 찾기 패널이 열린다 |
| 소리 | **오른쪽 위 작은 스피커 버튼**(누르면 슬라이더, `VolumeSlider`, 사용자 결정 2026-10-14) |
| 상태 문구 | 로그인 실패 등 — 파우치 아래 링크 위쪽, 작게(그림에 없음) |

## 3. S2 — 그림 가져오기

- 원본 폴더 `C:\Users\User\OneDrive\문서\카카오톡 받은 파일\` 의 `KakaoTalk_20261014_104232167*.png`(4장, 각 약 3 MB)·`KakaoTalk_20261014_104238442*.png`·`.jpg`(**14장**, 부품 — `104238442.png`·`_01`~`_13`, S2·S3 확인 2026-10-14. 파우치 뒤판 부품은 없다 — 사용자 확인)를 **열어 보고** 쓸 것을 고른다. 원본은 그대로 두고 **복사**
- 복사 위치·이름: `Assets/Jeong/Image/Login/` — 알아보기 쉬운 이름으로(예: `Login_Background.png`, `Pouch.png`, `Magnifier.png`, `Notebook.png`, `Plate_Input.png`, `Plate_Gold.png`, `Plate_Red.png`, `Icon_Fingerprint.png`, `Icon_Eye.png` …). 원본 이름 ↔ 새 이름 표를 보고서에. **안 쓰는 부품은 넣지 않는다**(용량). 같은 부품이 두 크기로 왔으면 큰 것 하나
- 기준 그림 `KakaoTalk_20261014_104232167.png` 는 `Docs/Specs/images/Login_Reference.png` 로 복사(문서용 — 브레인이 이미 넣었으면 생략)
- 배치모드로 한 번 열어 `.meta` 를 만든다(텍스트로 쓰지 않는다). 스프라이트 가져오기 설정은 통합이 에디터에서
- 용량: 배경 약 3 MB 는 그대로 둔다(1920×1280 이면 통합이 최대 크기 2048 로). 합계를 보고서에

## 4. S2 — 스크립트 둘 (`Assets/Jeong/Scripts/`)

### 4-1. `GuestLogin`
- 버튼에 붙인다. 누르면 **계정 없이 바로 `Main_Scene`** 을 불러온다(`LoginSceneLoader` 와 같은 다음 씬 이름 — 인스펙터 `nextSceneName = "Main_Scene"` 기본)
- 눌린 뒤 버튼을 잠근다(연타 방지). 게스트 표시: `PlayerPrefs` 에 `UserNickname = "GUEST"` ⚠3 를 넣고 `AuthToken` 은 지운다(이전 로그인 흔적이 남아 다른 로그인으로 보이지 않게). 다른 코드가 이 두 키를 어떻게 쓰는지 찾아 보고서에(2026-10-13 조사로는 `AuthManager`·`LoginSceneLoader` 뿐)
- 게임은 계정 없이도 돈다(서버 게임 API 는 인증이 없다 — `206_server.md`). 이 점을 보고서에서 다시 확인

### 4-2. `PasswordRevealToggle`
- 눈 아이콘 버튼에 붙인다. 필드 `TMP_InputField target`. 누를 때마다 `contentType` 을 `Password` ↔ `Standard` 로 바꾸고 `ForceLabelUpdate()`. 선택 필드 `Image icon` + `Sprite shownSprite/hiddenSprite`(없으면 아이콘은 그대로)
- 입력창 포커스·커서 위치를 잃지 않게(가능하면 `caretPosition` 유지)

## 5. 통합 몫 (`Assets/Jiho/Login.unity` — 에디터로, 사용자 직접 머지)

- Canvas Scaler → Scale With Screen Size 1920 × 1080, Match 0.5
- 2장 표대로 조립: 배경(전체 화면, 비율 유지 — 1920×1280 이면 위아래 잘림), 제목, 파우치(부품 겹치기 순서: 수첩·돋보기 → 파우치 앞판 → 입력 판 → 버튼 판), 입력칸 둘(기존 `Input_Username`·`Input_Password` 를 옮겨 판 위에 — 안내 문구 `ACCOUNT`·`PASSWORD`), 눈 아이콘(`PasswordRevealToggle`), 로그인 버튼(기존 `loginButton` 을 금색 판으로 — 글자 `ENTER CRIME SCENE` + 지문), 게스트 버튼(새 빨간 판 + `GuestLogin`), 링크 둘(기존 `Btn_GoToRegister`·`Btn_Find Account` 를 작은 글씨로), 상태 문구(`Status_Text`), 소리 버튼(`VolumeSlider`)
- **기존 오브젝트를 지우지 말고 옮기고 꾸민다** — `AuthManager` 직렬화 참조와 `LoginSceneLoader.loginButton` 이 끊기면 안 된다
- 회원가입·계정 찾기 패널: 같은 가죽·판 그림으로(입력칸 수만큼 판을 늘려 파우치 높이를 맞춤) ⚠4
- 버튼 마우스 올림: 살짝 밝게(그림의 빛나는 테두리 느낌) — `Button` 색 전환으로 충분
- 그림 가져오기 설정: Sprite(2D and UI), 판·파우치는 9-slice 가 필요하면 테두리 지정, 배경 최대 크기 2048
- **Play 확인**: ① 기준 그림과 나란히 스크린샷(1920×1080·1280×720) ② 로그인 성공 → 메인 씬, 실패 → 상태 문구 ③ GUEST → 바로 메인 씬, 게임 진행 정상 ④ 눈 아이콘 → 비밀번호 보임/가림 ⑤ 회원가입·계정 찾기 오가기 ⑥ 소리 버튼·슬라이더 ⑦ 콘솔 에러 0
- **3층**: 기준 그림과 같아 보이는가

## 6. 테스트 (S2)

- **배치모드 전에 `Get-PSDrive C` — 10 GB 미만이면 멈추고 보고**
- 배치모드 컴파일 `error CS` 0, 4장을 시나리오 표로 옮겨 코드 위치를 적는다

## 7. ⚠ 확인 필요

- **⚠1 제목 글꼴** — 그림은 굵은 장체. 프로젝트에는 Pretendard Black 뿐이다. Pretendard Black + 자간 좁게로 맞추고, 차이가 크면 3층에서 사용자에게(제목만 그림 파일로 받을 수도 있다)
- **⚠2 눈 아이콘 자리** — 비밀번호 칸 오른쪽 안
- **⚠3 게스트 닉네임 "GUEST"**
- **⚠4 회원가입 패널 모양**
