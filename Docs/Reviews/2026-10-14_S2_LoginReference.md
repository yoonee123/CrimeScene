# S2 구현 보고: 로그인 화면 그림·GUEST 로그인·비밀번호 보기 (UNITY-257)

- 작성: `[S2]` 세션, 2026-10-14
- 입력: `Docs/Specs/Login_Reference.md`(PR #451), 기준 그림 `Docs/Specs/images/Login_Reference.png`
- 브랜치: `feat/unity-257-login-reference` (origin/main `0fa375c` 에서)
- 범위: `Assets/Jeong/` 만 — 그림 9장(`Assets/Jeong/Image/Login/`), 신규 `Assets/Jeong/Scripts/GuestLogin.cs`·`PasswordRevealToggle.cs`. 로그인 씬·`AuthManager`·`LoginSceneLoader`·팀원 폴더·`Server/` 는 건드리지 않았다
- 작업 상태: RUNNING → IMPLEMENTED

## 1. 결과 요약

| 항목 | 결과 |
|---|---|
| 그림 가져오기 | 원본 18장을 모두 열어 보고 9장만 복사(합계 **4,306,714 바이트 ≈ 4.1 MB**, 배경이 3.2 MB). 원본은 그대로, 복사본 해시 일치 |
| 기준 그림 사본 | `Docs/Specs/images/Login_Reference.png` 가 원본 `KakaoTalk_20261014_104232167.png` 와 해시가 같아 생략 |
| `GuestLogin` | 신규. 누르면 버튼 잠금 → `AuthToken` 삭제·`UserNickname = "GUEST"`(⚠3) → `Main_Scene` 로드 |
| `PasswordRevealToggle` | 신규. 누를 때마다 `Password` ↔ `Standard`, `ForceLabelUpdate()`, 아이콘 그림 교체(선택), 누르기 직전에 칸이 포커스였으면 포커스·커서·선택 위치를 되돌림 |
| 배치모드 컴파일 | **`error CS` 0**, `Tundra build success`, 종료 코드 0. `Assembly-CSharp.dll` 에 두 클래스 이름이 들어 있음 |
| `.meta` | 그림 9장·폴더·스크립트 2개 모두 배치모드가 생성(텍스트로 쓰지 않음). 임포트가 바꾼 무관한 `.vscode/settings.json` 은 되돌림 |
| 런타임 동작 | **확인 못 함**(워크트리에 에디터 없음). 4장 시나리오는 통합 Play 확인(명세 5장 ③④)으로 간다 |

## 2. 그림 — 원본 이름 ↔ 새 이름

원본 폴더 `C:\Users\User\OneDrive\문서\카카오톡 받은 파일\`. **부품은 명세의 15장이 아니라 14장**(`104238442.png`, `_01`~`_13`)이다 — 폴더에 그 이상은 없다.

### 2-1. 복사한 것 (`Assets/Jeong/Image/Login/`)

| 원본 (`KakaoTalk_20261014_` 뒤) | 새 이름 | 픽셀 | 바이트 | 무엇 |
|---|---|---|---|---|
| `104232167_01.png` | `Login_Background.png` | 1920×1280 | 3,390,447 | 배경(파우치·글자 없음), 불투명 |
| `104238442_01.png` | `Magnifier.png` | 349×291 | 152,393 | 돋보기, 투명 배경 |
| `104238442_02.png` | `Pouch.png` | 420×362 | 195,776 | 파우치 앞판. **위쪽에 입력칸 홈 두 줄이 새겨져 있다** |
| `104238442_03.png` | `Notebook.png` | 710×294 | 324,487 | 수첩(어두운 가죽 수첩 + 종이 서류철 한 장), 아래 가장자리가 잘린 모양 — 파우치 뒤에 꽂히는 부분 |
| `104238442_05.png` | `Plate_Gold.png` | 432×108 | 79,945 | 로그인 버튼 금색 판 |
| `104238442_06.png` | `Plate_Red.png` | 431×104 | 71,258 | 게스트 버튼 빨간 판 |
| `104238442_08.png` | `Plate_Input.png` | 431×87 | 58,069 | 입력칸 어두운 판 |
| `104238442_11.png` | `Icon_Fingerprint.png` | 83×113 | 21,421 | 지문. **검은 선 사이가 흰색으로 차 있다**(투명 아님) |
| `104238442_13.png` | `Icon_Eye.png` | 102×60 | 12,918 | 눈 아이콘(어두운 회색 몸통 + 흰 눈동자) |
| | **합계** | | **4,306,714** | |

### 2-2. 넣지 않은 것

| 원본 | 픽셀 | 바이트 | 안 넣은 이유 |
|---|---|---|---|
| `104232167.png` | 1920×1280 | 3,203,494 | 기준 그림 — 이미 `Docs/Specs/images/Login_Reference.png`(해시 같음) |
| `104232167_02.png` | 1920×1280 | 3,195,952 | 다른 시안(네모난 파우치·글자 박힌 버튼). 기준 그림이 아니다 |
| `104232167_03.png` | 1920×1280 | 3,283,917 | 위 시안의 글자 없는 판 |
| `104238442.png` | 713×653 | 632,670 | `Notebook`(`_03`) + `Pouch`(`_02`) 를 같은 크기로 겹쳐 둔 합본 — 더 큰 판이 아니다. 겹치는 자리 참고용으로만 봤다 |
| `104238442_04.jpg` | 513×166 | 13,135 | 금색 판의 JPG — 흰 바탕에 투명이 없다. 같은 부품의 PNG(`_05`)를 씀 |
| `104238442_07.png` | 431×80 | 47,811 | 입력칸 판의 다른 판(조금 밝고 낮다). 같은 부품 두 개 중 큰 `_08` 을 씀 |
| `104238442_09.png` | 183×207 | 55,035 | 빈 종이 묶음 — 기준 그림에 없음 |
| `104238442_10.png` | 206×231 | 91,552 | 작은 수첩 — 기준 그림에 없음(⚠4 회원가입 패널 장식이 더 필요하면 후보) |
| `104238442_12.png` | 84×111 | 21,853 | 지문의 다른 판(거의 같다). 면적이 조금 큰 `_11` 을 씀 |

## 3. 시나리오 표 (명세 4장)

### 3-1. `GuestLogin` (`Assets/Jeong/Scripts/GuestLogin.cs`)

| # | 명세 | 동작 | 코드 |
|---|---|---|---|
| G1 | 버튼에 붙인다 | `button` 이 비면 같은 오브젝트의 `Button`. 둘 다 없으면 경고만 하고 아무것도 안 한다. 클릭 연결은 Awake 에서(인스펙터 OnClick 불필요) | 33–44행 |
| G2 | 누르면 계정 없이 바로 `Main_Scene` | `SceneManager.LoadScene(nextSceneName)`, `nextSceneName = "Main_Scene"` 기본(`LoginSceneLoader` 와 같다) | 25, 73행 |
| G3 | (판단) 씬이 빌드 목록에 없을 때 | 에러 로그만 남기고 **PlayerPrefs·버튼을 건드리지 않는다**(로그인 상태를 망가뜨리지 않게). `LoginSceneLoader` 와 같은 검사·같은 문구 | 55–60행 |
| G4 | 눌린 뒤 버튼을 잠근다(연타 방지) | `started = true`, `button.interactable = false`. 두 번째 호출은 `started` 로 무시 | 53, 63–64행 |
| G5 | `UserNickname = "GUEST"` ⚠3 | `guestNickname` 인스펙터 값(기본 `"GUEST"`, 툴팁에 ⚠) | 28, 68행 |
| G6 | `AuthToken` 은 지운다 | `PlayerPrefs.DeleteKey("AuthToken")` 후 `Save()` | 67, 69행 |

### 3-2. `PasswordRevealToggle` (`Assets/Jeong/Scripts/PasswordRevealToggle.cs`)

| # | 명세 | 동작 | 코드 |
|---|---|---|---|
| P1 | 눈 아이콘 버튼에 붙인다 | `button` 이 비면 같은 오브젝트의 `Button`. **포커스 되돌리기(P5)는 Button 과 같은 오브젝트에 붙어야 동작한다** | 50–67행 |
| P2 | `TMP_InputField target` | 비면 경고, 눌러도 아무것도 안 함 | 19, 56, 113행 |
| P3 | 누를 때마다 `Password` ↔ `Standard` + `ForceLabelUpdate()` | 지금 `Password` 면 `Standard`, 아니면 `Password`. 보이는지 여부는 `target.contentType` 으로만 판단(따로 상태를 들지 않는다) | 48, 111–126행 |
| P4 | `Image icon` + `shownSprite`/`hiddenSprite`, 없으면 아이콘 그대로 | 켜질 때·바꿀 때 맞춘다. 해당 그림이 비었으면 `icon.sprite` 를 바꾸지 않는다 | 69–72, 154–160행 |
| P5 | 포커스·커서 위치를 잃지 않게(가능하면 `caretPosition` 유지) | 아래 4-2. 칸이 포커스인 동안 매 프레임 선택 위치를 적어 두고(`LateUpdate`), 포인터 다운 때 "직전 프레임에 포커스였나"를 정한 뒤, 바꾼 다음 칸을 다시 켜고 다음 프레임에 선택 위치(문자열 기준 anchor·focus)를 되돌린다 | 91–108, 119–144행 |
| P6 | (판단) 되돌리는 도중 꺼질 때 | 코루틴을 멈추고 잠시 끈 `onFocusSelectAll` 을 원래 값으로 | 74–83, 146–152행 |

## 4. 판단한 것

### 4-1. 그림 고르기
- **파우치는 앞판(`_02`)만 있다.** 기준 그림의 파우치 **뒤판**(위 테두리 바느질·올리브색 안감, 돋보기·수첩 뒤에 보이는 부분)은 부품에 없다. 사용자가 준 합본(`104238442.png`)도 뒤판 없이 수첩이 앞판 위로 나온 모양이다. 통합은 뒤판 없이 조립하고, 3층에서 "기준 그림과 같아 보이는가"(명세 5장)에 걸리면 브레인이 정한다 — 사용자에게 뒤판 부품을 받거나, 어두운 둥근 판으로 대신하거나
- 같은 부품이 둘인 것(금색 판 JPG/PNG, 입력칸 판 `_07`/`_08`, 지문 `_11`/`_12`)은 투명이 있는 것 → 큰 것 순으로 하나만 골랐다
- 눈 아이콘은 **한 장뿐**(가린 상태용 빗금 눈이 없다). 그래서 `shownSprite`·`hiddenSprite` 는 비워 두고 아이콘은 그대로 두는 것이 기본이다(명세 4-2 "없으면 아이콘은 그대로"). 상태를 그림으로 구분하고 싶으면 사용자에게 두 번째 그림을 받아야 한다

### 4-2. 포커스 되돌리기 방식 (`PasswordRevealToggle`)
- 프로젝트 입력 처리는 옛 Input Manager(`activeInputHandler: 0`) → `StandaloneInputModule` 이다. 이 모듈은 다른 Selectable 을 누르는 순간 **포인터 다운을 보내기 전에** 지금 선택(입력칸)을 풀어 버린다. 그래서 누른 시점에는 이미 포커스가 없고, 직전 프레임 기록(`LateUpdate`)으로 판단한다
- TMP 3.0.7 은 포커스를 잃어도 커서 위치를 지우지 않지만(`DeactivateInputField` 의 초기화가 주석 처리돼 있다), 다시 켤 때 `onFocusSelectAll`(기본 켬)이면 **전체 선택**을 한다. 그래서 되돌릴 때만 잠시 끄고 다음 프레임에 원래 값으로 돌린다. 선택 위치는 길이로 잘라서(`Clamp`) 다시 넣는다
- 키보드로 눈 버튼을 누른 경우(Tab 으로 버튼 선택 후 Enter)는 칸이 포커스가 아니었으므로 되돌리지 않는다
- 남는 경우: 눈 버튼을 누른 채 밖으로 끌어 놓으면(클릭 아님) "되돌릴 것" 표시가 남고, 그 상태에서 키보드로 눈 버튼을 누르면 칸으로 포커스가 돌아간다 — 해가 없어 두었다

### 4-3. `GuestLogin`
- 다른 버튼(로그인·회원가입)은 잠그지 않는다 — 명세에 없다. 씬 로드는 다음 프레임에 끝나므로 그 사이에 다른 버튼을 누를 틈은 사실상 없다
- **아주 드문 겹침**: 로그인 요청이 날아가는 중에 GUEST 를 누르고, 그 응답이 씬 전환 직전의 같은 프레임에 도착하면 `AuthManager` 가 `AuthToken`·`UserNickname` 을 실제 계정 값으로 다시 쓴다. 그래도 `Main_Scene` 으로 한 번만 넘어가고(`LoginSceneLoader` 는 1초 기다리는 중에 씬과 함께 사라진다), 지금 `UserNickname` 을 읽는 코드가 없어 화면에 차이가 없다. `AuthManager` 를 고칠 수 없어 그대로 둔다

### 4-4. `UserNickname`·`AuthToken` 을 쓰는 곳 (2026-10-14 다시 찾음)
- `Assets`·`Server`·`ProjectSettings` 전체 텍스트 검색 결과 **`Assets/Jiho/Scripts/AuthManager.cs`**(239–240행, 로그인 성공 때 둘 다 쓴다)와 **`Assets/Jeong/Scripts/LoginSceneLoader.cs`**(16·65·82행, `AuthToken` 을 지우고 읽는다)뿐 — 2026-10-13 조사와 같다. 여기에 이번 `GuestLogin` 이 더해진다
- **`UserNickname` 을 읽는 코드는 하나도 없다.** 게스트 표시 `"GUEST"` 는 지금은 표시용 흔적일 뿐 화면 어디에도 나오지 않는다

### 4-5. 계정 없이 게임이 도는가 (명세 4-1 재확인)
- 서버는 `Server/index.js` 에서 `/api/auth` 라우터 하나만 따로 달고(688행), 토큰을 검증하는 미들웨어가 없다. `user_id`·`req.user`·`authorization` 을 쓰는 곳은 `Server/routes/auth.js` 뿐
- 클라이언트 C# 에 `Authorization` 헤더를 보내는 코드가 없다(`SetRequestHeader` 는 `Content-Type` 뿐)
- `206_server.md` 156행 "다른 게임 API 와 같이 인증 없음", 263행 "지금은 토큰을 검증하는 API 가 없어 영향 없음" 과 맞는다 → **GUEST 로 게임 진행 가능**

### 4-6. 손대지 않은 것
- `LoginSceneLoader.cs` 의 주석 "이 프로젝트의 유일한 씬 로드다"(7행)는 이제 사실이 아니다(`GuestLogin` 도 씬을 로드한다). 명세가 `LoginSceneLoader` 를 바꾸지 말라고 해서 두었다 → `## 문서 영향`

## 5. 통합 메모 (명세 5장, `Assets/Jiho/Login.unity` — 에디터로)

### 5-1. 꼭 할 것
1. **`Input_Password` 의 Content Type 을 `Password` 로.** 씬 텍스트로는 로그인 씬의 입력칸 13개가 모두 `m_ContentType: 0`(Standard)으로 보인다 — 지금은 비밀번호가 가려지지 않는 것 같다(텍스트 판단이라 에디터에서 확인할 것). Standard 인 채로 두면 처음부터 보이는 상태로 시작하고 눈 아이콘의 첫 클릭이 "가리기" 가 된다. 회원가입·비밀번호 재설정 패널의 비밀번호 칸도 같아 보인다 — 범위 밖이라 브레인 판단(⚠4 패널 작업 때)
2. `PasswordRevealToggle` 은 **눈 아이콘의 Button 과 같은 오브젝트**에 붙이고 `target = Input_Password`. `icon`·`shownSprite`·`hiddenSprite` 는 비워 둔다(그림 한 장뿐)
3. `GuestLogin` 은 새 빨간 판 버튼에 붙인다(`button` 비워도 됨). 인스펙터 OnClick 은 비워 둔다(스크립트가 붙인다)
4. 그림 9장 Texture Type → **Sprite (2D and UI)**. 지금은 배치모드 기본값(Default, 최대 2048)이다. 배경은 1920 이라 최대 2048 그대로 둔다

### 5-2. 부품 쓰는 곳·크기 (기준 그림 1920×1280 좌표, 그림 가운데 = (960, 640))

기준 그림은 **파우치 부품을 약 1.4배로 키워 만든 것**이다 — 앞판 홈 두 줄이 ACCOUNT·PASSWORD 칸 자리와 맞는다.

| 부품 | 기준 그림에서의 자리(대략, 왼쪽-오른쪽 × 위-아래) | 크기 | 9-slice |
|---|---|---|---|
| `Login_Background` | 전체 | 1920×1280 — 1920×1080 화면에서는 위아래 100씩 잘린다(비율 유지·Envelope) | 불필요 |
| `Magnifier` | x 735–895, y 398–530 | 약 160×134 (0.46배) | 불필요 |
| `Notebook` | x 885–1205, y 393–앞판 뒤로 숨음 | 가로 약 320–340 (0.45–0.48배) | 불필요 |
| `Pouch` | x 668–1255, y 535–1045 | 약 587×506 (1.4배, 비율 그대로) | 비율대로 키우면 불필요. ⚠4 회원가입 패널처럼 높이를 늘리면 필요 — 위 테두리를 홈 아래까지(약 160px) 잡아 홈이 늘어나지 않게 |
| `Plate_Input` ×2 | x 716–1205, ACCOUNT y 572–642 / PASSWORD y 660–730 | 약 490×70 | **필요** — 원본 비율 4.95 → 칸 비율 7.0. 테두리 약 14px |
| `Icon_Eye` | PASSWORD 판 안 오른쪽 끝(⚠2), 오른쪽 여백 약 16 | 높이 약 32 (0.53배) | 불필요. **어두운 판 위에서 몸통(진회색)이 잘 안 보일 수 있다** — 3층 |
| `Plate_Gold` | x 716–1205, y 768–856 | 약 490×90 | **필요** — 원본 비율 4.0 → 5.4. 테두리 약 16px |
| `Icon_Fingerprint` | 금색 판 오른쪽 끝 안, x 약 1130–1195 | 약 65×80 (0.72배) | 불필요. 흰 바탕이 차 있어 그대로 두면 하얗게 뜬다 — Image Color 를 갈색·반투명(예: 알파 0.3 안팎)으로, 2층에서 기준 그림과 비교 |
| `Plate_Red` | x 716–1205, y 882–972 | 약 490×90 | **필요** — 원본 비율 4.1 → 5.4. 테두리 약 16px |

- 1920×1080 캔버스에 놓을 때는 y 에서 100 을 빼면 배경과 맞는다. 그러면 제목 첫 줄(기준 그림 y 85–150)이 화면 위에 걸리므로 제목은 아래로 내려야 한다
- 제목: 베이지(#D9C7A6 근처), 첫 줄 `CRIME SCENE :` 글자 높이 약 65, 둘째 줄 `미녀대회 살인사건` 약 85(1920 기준) — Pretendard Black + 자간 좁게(⚠1)
- 버튼 글자: 금색 판 `ENTER CRIME SCENE`(어두운 갈색 굵게), 빨간 판 `GUEST 로그인`(흰 굵게), 입력칸 안내 `ACCOUNT`·`PASSWORD`(회색 베이지)

### 5-3. 겹치는 순서 (아래 → 위)

1. `Login_Background`
2. 제목 글자
3. `Notebook` → `Magnifier`(기준 그림에서 돋보기가 수첩 왼쪽 끝을 살짝 덮는다)
4. `Pouch` — 수첩·돋보기의 아래쪽을 가린다
5. `Plate_Input` ×2 → 그 위 기존 `Input_Username`·`Input_Password`(배경 Image 는 투명으로, 글자·placeholder 만) → `Icon_Eye`(Password 판의 자식이 아니라 형제여도 됨 — `PasswordRevealToggle` 은 위치와 무관)
6. `Plate_Gold`(기존 `loginButton`) → 글자 → `Icon_Fingerprint`
7. `Plate_Red`(새 GUEST 버튼) → 글자
8. 파우치 아래: 상태 문구(`Status_Text`) → 링크 둘(`Btn_GoToRegister`·`Btn_Find Account`)
9. 오른쪽 위: 소리 버튼(`VolumeSlider`)

## 6. 검증

- **디스크**: 배치모드 직전 `Get-PSDrive C` 여유 **116.0 GB**(기준 10 GB 이상)
- **컴파일**: `Unity.exe -batchmode -quit -nographics -projectPath <워크트리> -logFile <스크래치>/batch_compile.log` → `Wait-Process` 로 종료까지 기다림, 종료 코드 0. 로그에 `error CS` **0건**, `*** Tundra build success (2.36 seconds), 10 items updated`, `Exiting batchmode successfully now!`. 새 두 파일에 대한 `warning CS` 도 없음
- **어셈블리**: `Library/ScriptAssemblies/Assembly-CSharp.dll`(11:05 갱신)에 `GuestLogin`·`PasswordRevealToggle` 이름이 들어 있음
- **그림 임포트**: 로그에 9장 모두 `Start importing Assets/Jeong/Image/Login/...` — `.meta` 9개 + 폴더 `.meta` 생성
- **되돌린 것**: 임포트가 바꾼 `.vscode/settings.json`(한 줄) — 이번 작업과 무관
- **런타임**: 하지 못함. 3장 G1–G6·P1–P6 은 통합 Play 확인(명세 5장 ③ GUEST → 메인 씬·게임 진행, ④ 눈 아이콘)에서 본다. P5 는 "비밀번호를 치다가 눈을 누르고 바로 이어 치면 커서 자리에 이어 써지는가" 로 확인

## 문서 영향

- `Docs/202_interrogation.md` 33행 `LoginSceneLoader` 줄: "이 프로젝트의 유일한 씬 로드" → `GuestLogin` 도 `Main_Scene` 을 로드한다. 같은 표에 `GuestLogin`(GUEST 버튼, `AuthToken` 삭제·`UserNickname = "GUEST"` ⚠3, 인스펙터 `button`·`nextSceneName`·`guestNickname`)과 `PasswordRevealToggle`(눈 아이콘, 인스펙터 `target`·`button`·`icon`·`shownSprite`·`hiddenSprite`) 두 줄 추가 — **통합 후**
- `Docs/SUMMARY.md` 59행 로그인 화면 줄: 기준 그림(가죽 파우치) 화면·GUEST 로그인·비밀번호 보기 — **통합 후**
- `Docs/Specs/Login_Reference.md` 3장: 부품은 15장이 아니라 14장(정본 명세를 고칠지는 브레인 판단)
- `Assets/Jeong/Scripts/LoginSceneLoader.cs` 7행 주석 "유일한 씬 로드" 가 낡았다 — 다음에 그 파일을 고치는 작업에서 함께(코드 주석이라 문서 갱신 대상은 아님)
