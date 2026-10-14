# S3 검증 보고: 로그인 화면 새 기준 그림 — 그림 9장·GuestLogin·PasswordRevealToggle (UNITY-257)

- 작성: `[S3]` 세션, 2026-10-14
- 대상: PR #454 `feat/unity-257-login-reference` — **검증 head `9ff541314c95c213d0318209b8d9d922fc13ffdd`** (`gh pr view 454 --json headRefOid` 와 일치)
- 입력: 명세 `Docs/Specs/Login_Reference.md`(origin/main `0ff2bb4`), 기준 그림 `Docs/Specs/images/Login_Reference.png`, S2 보고서 `Docs/Reviews/2026-10-14_S2_LoginReference.md`(PR 브랜치), 원본 그림 폴더 `C:\Users\User\OneDrive\문서\카카오톡 받은 파일\KakaoTalk_20261014_1042*`(읽기만)
- 방법: 워크트리에서 head 를 detached 로 체크아웃해 배치모드 컴파일, 줄 단위 코드 추적, TMP 3.0.7·ugui 1.0.0 소스 대조, 원본과 해시 대조, 그림을 직접 열어 기준 그림과 비교, **저장소 밖 스크래치 Unity 프로젝트에 두 스크립트 원본을 바이트 그대로 넣고 실제 `StandaloneInputModule` 경로로 PlayMode 테스트 14개**

## 판정: **통과**

명세 3장(그림)·4-1(`GuestLogin`)·4-2(`PasswordRevealToggle`)를 모두 구현했고, S2 판단 가운데 명세를 해치는 것은 없다. 범위는 `Assets/Jeong/` 와 S2 보고서뿐, 최신 main 과 충돌 없음. 배치모드 컴파일 `error CS` 0·`warning CS` 0. 스크래치 PlayMode 테스트 **14/14 통과** — 대조군(보통 버튼은 칸 포커스를 잃는다) 위에서 눈 버튼은 포커스·커서·선택 범위를 되돌리고, 되돌리는 도중 오브젝트가 꺼지거나 파괴돼도 `onFocusSelectAll` 이 원래 값으로 돌아온다. GUEST 는 씬이 없으면 PlayerPrefs 를 건드리지 않고, 있으면 토큰 삭제·`GUEST`·`Main_Scene` 1회 로드.

결함은 없다. 발견은 정보·낮음 11건이고 대부분 통합이 씬에서 할 일이다(8장·9장). 그중 **통합이 놓치면 화면이 틀어지는 것은 F2(`Input_Password` 를 Password 로)** 하나다.

| # | 볼 것 | 결과 |
|---|---|---|
| 1 | 범위·충돌·겹침 | 24개 파일 전부 `Assets/Jeong/`(그림 9·스크립트 2·`.meta` 12) + S2 보고서. 씬·프리팹·팀원 폴더·`AuthManager`·`LoginSceneLoader`·`Server/` 0. merge-tree 충돌 없음, 열린 PR(#449·#440)과 겹침 0 |
| 2 | 컴파일 | 실제 컴파일(`Tundra build success`, 10 items updated), `error CS` 0·`warning CS` 0, DLL 에 두 클래스 |
| 3 | `GuestLogin` | 명세대로. 씬 없음 → PlayerPrefs·버튼 그대로(S2 판단 타당). 두 키를 쓰는 곳은 `AuthManager`·`LoginSceneLoader` 뿐, `UserNickname` 을 읽는 곳 0. 서버 게임 API 인증 없음 → GUEST 로 진행 가능 |
| 4 | `PasswordRevealToggle` | 명세대로. TMP·ugui 소스로 근거 확인, PlayMode 로 포커스·커서·선택 유지와 `onFocusSelectAll` 복원(꺼짐·파괴 포함) 실측 |
| 5 | 그림 | 9장 모두 원본과 해시 같음, 이름·픽셀·용량·합계(4,306,714 B) 보고서와 일치. 기준 그림 요소 전부 덮음(파우치 뒤판만 부품 없음). 안 쓰는 부품 0. `.meta` 는 Unity 생성본 |
| 6 | S2 판단·⚠ | 부품 14장(명세 15장은 오기), 뒤판 없음, 눈 한 장, `Input_Password` Standard — 모두 사실이고 명세를 해치지 않음. 텍스트 판독의 한계는 6장 |
| 7 | 런타임 화면 | 워크트리에 에디터 없음 → 10장(통합 Play 확인 목록) |

## 1. 범위 (볼 것 1)

| 확인 | 결과 |
|---|---|
| `git diff --stat origin/main...9ff5413` | 24 files, +1570, 삭제 0. `Assets/Jeong/Image/Login.meta`, `Assets/Jeong/Image/Login/*.png`(9)·`.png.meta`(9), `Assets/Jeong/Scripts/GuestLogin.cs`(+75)·`PasswordRevealToggle.cs`(+161)·각 `.meta`, `Docs/Reviews/2026-10-14_S2_LoginReference.md`(+161). 커밋 1개(`9ff5413`) |
| 씬·프리팹·팀원 폴더(`Assets/Jiho/` 포함)·`AuthManager`·`LoginSceneLoader`·`Server/` | 0 |
| 최신 main(`0ff2bb4`)과 병합 | `git merge-tree --write-tree origin/main 9ff5413` 충돌 없음(분기점 `0fa375c` 뒤 main 은 docs 커밋 4개뿐) |
| 열린 PR 과 파일 겹침 | #449(`feat/unity-255-chat-ui`)·#440(`Field_room_press02`) 와 0 |
| 진행 중 통합 브랜치 | 메인 트리가 `feat/opening-login-scene`(로그인 씬 통합) 중이나 커밋된 변경이 아직 없고, 이 PR 은 씬을 건드리지 않아 겹칠 곳이 없다 |
| guid | 새 `.meta` 12개의 guid 가 저장소 안에서 각각 1번씩만 나온다 |

## 2. 배치모드 컴파일 (볼 것 2)

- 디스크: 배치모드 직전 `Get-PSDrive C` 여유 **116.0 GB**(기준 10 GB 이상)
- `Unity.exe(2022.3.62f3) -batchmode -quit -nographics -projectPath <워크트리> -logFile <스크래치>` → `Wait-Process` 로 종료까지, 종료 코드 0
- 이 폴더의 Library 는 02:20 에 만들어진 것(이전 세션)이고 새 스크립트 둘은 그 뒤 파일이다. 로그 `Requested script compilation because: Assetdatabase observed changes in script compilation related files` → `*** Tundra build success (3.26 seconds), 10 items updated, 652 evaluated` — **캐시가 아닌 실제 컴파일**. `Exiting batchmode successfully now!`
- `error CS` **0건**, `warning CS` **0건**(로그 전체)
- `Library/ScriptAssemblies/Assembly-CSharp.dll`(11:15:24 갱신)에 `GuestLogin`·`PasswordRevealToggle`·`OnGuestClicked`·`RestoreFocus`·`IPointerDownHandler` 이름이 있음
- 임포트가 바꾼 무관한 파일 `.vscode/settings.json`(`dotnet.defaultSolution` 한 줄)은 `git restore` 로 되돌림. 새 `.meta` 는 다시 임포트해도 바뀌지 않았다(`git status` 깨끗)

## 3. `GuestLogin` — 명세 4-1 (볼 것 3)

| 명세 | 위치 | 확인 |
|---|---|---|
| 버튼에 붙인다 | `GuestLogin.cs:33-44` | `button` 이 비면 같은 오브젝트의 `Button`, 둘 다 없으면 경고만. 리스너는 Awake 에서, `OnDestroy` 에서 뗀다(`:46-49`) |
| 누르면 계정 없이 바로 `Main_Scene` | `:25`, `:73` | `nextSceneName = "Main_Scene"` 기본, `LoginSceneLoader.cs:24` 와 같은 이름. `Main_Scene` 은 빌드 목록 1번(`EditorBuildSettings.asset`) |
| 눌린 뒤 버튼 잠금 | `:53`, `:63-64` | `started` 로 두 번째 호출 무시 + `interactable = false`. PlayMode Z01: 같은 프레임에 두 번 눌러도 `Main_Scene` 로드 **1회** |
| `UserNickname = "GUEST"` ⚠3 | `:28`, `:68` | 인스펙터 `guestNickname`(툴팁에 ⚠). ⚠ 값은 그대로 두었다 |
| `AuthToken` 지움 | `:67`, `:69` | `DeleteKey` 후 `Save()`. Z01: 옛 토큰이 있던 상태에서 누른 직후 `HasKey("AuthToken") == false` |
| (S2 판단) 씬이 빌드 목록에 없을 때 | `:56-60` | 에러 로그만, **PlayerPrefs·버튼을 건드리지 않는다.** 검사·문구가 `LoginSceneLoader.cs:101-104` 와 같다. 로그인 상태를 망가뜨리지 않고 다시 시도할 수 있어 타당. G01: 두 번 눌러 에러 2번, `AuthToken`·`UserNickname` 원래 값, `interactable` 그대로 |

**두 키를 쓰는 곳 전수**(`Library` 를 뺀 저장소 전체 검색): `Assets/Jiho/Scripts/AuthManager.cs:239-240`(로그인 성공 때 둘 다 쓴다), `Assets/Jeong/Scripts/LoginSceneLoader.cs:16·65·82`(`AuthToken` 을 지우고 읽는다), 그리고 이번 `GuestLogin.cs:67-68`. **`UserNickname` 을 읽는 코드는 없다.** `PlayerPrefs.DeleteAll` 호출 0건. S2 보고서 4-4 와 같다.

**계정 없이 게임이 도는가**: `Server/index.js:688` 에서 `/api/auth` 라우터만 따로 달고, 토큰을 검증하는 미들웨어가 없다. `jwt` 는 `Server/routes/auth.js` 에서 서명(`:105`)만 한다. 서버에서 `user_id`·`req.headers` 를 쓰는 곳은 `routes/auth.js` 뿐. 클라이언트 `SetRequestHeader` 14곳이 모두 `Content-Type` 뿐(`Authorization` 없음). `Docs/206_server.md:156`("다른 게임 API 와 같이 인증 없음")·`:263`("토큰을 검증하는 API 가 없어 영향 없음")과 맞다 → **GUEST 로 게임 진행 가능.**

로그 문구는 `[GuestLogin]` 접두어(코딩 규약 5장). 로그를 화면 자막으로 띄우는 `ConsoleToUI`(`Assets/Yeonju`)는 `Login.unity` 에 없어 로그인 화면에 글자가 뜨지 않는다.

## 4. `PasswordRevealToggle` — 명세 4-2 (볼 것 4)

| 명세 | 위치 | 확인 |
|---|---|---|
| 눈 아이콘 버튼에 붙인다 | `PasswordRevealToggle.cs:50-67` | `button` 이 비면 같은 오브젝트의 `Button`. 리스너는 Awake 에서, `OnDestroy` 에서 뗀다 |
| `TMP_InputField target` | `:19`, `:54-57`, `:113` | 비면 경고, 눌러도 아무것도 안 함(P11: 예외 없음) |
| `Password` ↔ `Standard` + `ForceLabelUpdate()` | `:48`, `:115-116` | 상태를 따로 들지 않고 `target.contentType` 으로만 판단 — 바깥에서 바꿔도 어긋나지 않는다. P01: 보일 때 표시 글자가 실제 비밀번호, 가릴 때 원문이 없음 |
| `Image icon` + `shownSprite`/`hiddenSprite`, 없으면 그대로 | `:69-72`, `:154-160` | P09: 켜질 때 가린 그림, 누를 때마다 교체. P10: 그림이 비면 `icon.sprite` 를 안 바꾼다 |
| 포커스·커서 위치 유지 | `:91-108`, `:119-144` | 아래 근거 + P01·P02·P03 |
| (S2 판단) 되돌리는 중 꺼질 때 | `:74-83`, `:146-152` | P05·P06 |

**TMP 3.0.7·ugui 1.0.0 소스 근거** (`Library/PackageCache/…`):

- 선택이 포인터 다운보다 먼저 풀린다: `PointerInputModule.cs:427-435` `DeselectIfSelectionChanged` 가 `StandaloneInputModule.cs:343` 에서 `:361` 의 `pointerDownHandler` 보다 먼저 불린다. 그래서 누른 순간에는 이미 포커스가 없고, 직전 프레임 기록(`LateUpdate`, `:91-98`)으로 판단하는 S2 방식이 맞다. 로그인 씬의 EventSystem 도 `StandaloneInputModule` 하나다(`activeInputHandler: 0`)
- 포인터 다운은 같은 오브젝트의 모든 핸들러가 받는다: `ExecuteEvents.ExecuteHierarchy`(`ExecuteEvents.cs:290`)가 핸들러를 가진 첫 오브젝트에서 `GetComponents` 로 모은다(`:329`, `:350`) → `Button` 과 같은 오브젝트에 붙어야 한다는 S2 메모가 맞다
- 포커스를 잃어도 커서 위치가 남는다: `TMP_InputField.DeactivateInputField`(`:4159-4201`)의 위치 초기화가 주석 처리돼 있다(`:4188-4190`)
- 다시 켤 때 전체 선택: `ActivateInputField` 는 표시만 하고(`:4065`) 실제 활성화는 `LateUpdate`(`:1437-1444`) → `ActivateInputFieldInternal` → `OnFocus`(`:1210-1214`)가 `m_OnFocusSelectAll` 이면 `SelectAll`. 그래서 잠시 끄는 방식이 맞다
- 선택 위치 setter(`:957-992`)는 내부에서 다시 길이로 자른다(`ClampStringPos`) — S2 의 `Mathf.Clamp` 와 이중 안전
- `contentType` setter(`:790`) → `EnforceContentType`: `Standard` 는 줄 형식을 건드리지 않고(`:4234-4241`), `Password` 는 한 줄로(`:4290-4297`). Password 로 시작한 칸이면 한 줄이 유지된다

**`onFocusSelectAll` 이 꺼진 채 남는 길이 있는가** — 없다. ① 정상: 다음 프레임 `:138` 에서 복원 ② 오브젝트·컴포넌트가 꺼짐: `OnDisable`(`:74-83`)이 코루틴을 멈추고 복원(GameObject 가 꺼지면 코루틴이 멈추지만 `OnDisable` 은 불린다) ③ 파괴: `OnDisable` 이 `OnDestroy` 보다 먼저 불린다 ④ 복원 중 다시 누름: `:121-122` 에서 멈추고 **먼저 복원한 뒤** 새로 시작하므로 원래 값을 잃지 않는다 ⑤ 컴포넌트가 꺼진 채 버튼만 눌림: `isActiveAndEnabled` 검사(`:119`)로 코루틴을 시작하지 않는다. ①②③은 PlayMode 로 실측(P01·P05·P06), 원래 값이 false 인 칸은 false 로 돌아온다(P07)

S2 4-2 "눌러 끌어 놓으면 표시가 남는다"는 사실이다. 남은 `restoreFocus` 는 다음 `Toggle` 끝(`:125`)이나 `OnDisable`(`:76`)에서 지워지고, 그사이 키보드로 눈 버튼을 누르면 칸에 포커스가 돌아갈 뿐이라 해가 없다.

## 5. 그림 (볼 것 5)

**해시·크기**: 9장 모두 원본과 SHA-256 이 같다.

| 새 이름 | 원본(`KakaoTalk_20261014_` 뒤) | 픽셀 | 바이트 | 보고서 |
|---|---|---|---|---|
| `Login_Background.png` | `104232167_01.png` | 1920×1280 | 3,390,447 | 일치 |
| `Magnifier.png` | `104238442_01.png` | 349×291 | 152,393 | 일치 |
| `Pouch.png` | `104238442_02.png` | 420×362 | 195,776 | 일치 |
| `Notebook.png` | `104238442_03.png` | 710×294 | 324,487 | 일치 |
| `Plate_Gold.png` | `104238442_05.png` | 432×108 | 79,945 | 일치 |
| `Plate_Red.png` | `104238442_06.png` | 431×104 | 71,258 | 일치 |
| `Plate_Input.png` | `104238442_08.png` | 431×87 | 58,069 | 일치 |
| `Icon_Fingerprint.png` | `104238442_11.png` | 83×113 | 21,421 | 일치 |
| `Icon_Eye.png` | `104238442_13.png` | 102×60 | 12,918 | 일치 |
| **합계** | | | **4,306,714** | 일치 |

- 원본 폴더는 기준 그림 묶음 4장(`104232167`, `_01`~`_03`) + 부품 묶음 **14장**(`104238442`, `_01`~`_13`) = 18장. 안 넣은 9장의 바이트도 S2 보고서 2-2 와 같다
- 기준 그림 사본 `Docs/Specs/images/Login_Reference.png` = 원본 `104232167.png`(해시 같음)
- **기준 그림 요소를 다 덮는가**(그림을 직접 열어 비교):

| 명세 2장 요소 | 부품 | 판단 |
|---|---|---|
| 배경 | `Login_Background`(`_01`) | 기준 그림과 같은 사무실. 다른 곳은 파우치에 가려지는 자리(큰 스탠드 갓·두루마리·깃펜)뿐 → "파우치·글자 없는 배경"이 맞다 |
| 파우치 | `Pouch`(`_02`) | **앞판만**. 위쪽에 입력칸 홈 두 줄. 기준 그림의 뒤판(위 테두리·올리브색 안감)은 부품에 없다 — 합본 `104238442.png` 에도 없다(F3) |
| 돋보기·수첩 | `Magnifier`(`_01`)·`Notebook`(`_03`) | 기준 그림과 같은 물건(수첩 = 가죽 수첩 + 종이 서류철) |
| 입력 판 | `Plate_Input`(`_08`) | `_07` 보다 큰 쪽. 둘 다 같은 어두운 판 |
| 금색 판·빨간 판 | `Plate_Gold`(`_05`)·`Plate_Red`(`_06`) | 금색은 투명 있는 PNG. `_04.jpg`(513×166)는 흰 바탕에 투명이 없어 픽셀이 커도 쓸 수 없다 — "큰 것 하나" 규칙의 타당한 예외 |
| 지문 | `Icon_Fingerprint`(`_11`) | `_12` 보다 면적이 조금 크다. **선 사이가 불투명 흰색**(표본 29%) — S2 지적 사실(F6) |
| 눈 | `Icon_Eye`(`_13`) | 한 장뿐(가린 눈 그림 없음). 투명 바탕 위 진회색 몸통 + 흰 눈동자 |
| 제목·문구 | — | 그림이 아니라 글자(⚠1). `PRETENDARD-BLACK SDF`(Static)에 `·`(U+00B7)·`/`·`:` 가 있다 |

- **안 쓰는 부품이 들어갔는가**: 0. 안 넣은 `_09`(빈 종이 묶음)·`_10`(작은 수첩)은 기준 그림에 없고, `104232167_02`·`_03` 은 다른 시안(네모난 파우치)이다
- **`.meta`**: 그림 9·폴더 1·스크립트 2. 키 구조가 저장소의 다른 그림 `.meta`(`Assets/Jeong/Image/pngegg (1).png.meta`)와 같고(TextureImporter serializedVersion 13), 인덱스 줄끝 `i/lf` 로 기존 파일과 같다. 이번 배치모드 임포트가 다시 쓰지 않았다 → Unity 생성본으로 본다. 9장 모두 `textureType: 0`(Default)·`spriteMode: 0`·`maxTextureSize: 2048`·9-slice 없음 — 통합이 Sprite 로 바꿀 몫(F5)

## 6. S2 판단·⚠ 가 명세 2장·4장을 해치는가 (볼 것 6)

| S2 판단 | 판정 |
|---|---|
| 부품 14장(명세는 15장) | **사실**(5장). 명세 3장 오기 → 문서 영향 |
| 파우치 뒤판 없음 → 뒤판 없이 조립, 3층에서 걸리면 브레인 | **사실**(합본에도 없음). 명세 2장 "파우치 … 부품 겹쳐 조립" 을 해치지 않지만 "이 그림과 같게"(합격 기준)에서 차이가 날 수 있다 — 브레인 판단 몫으로 둔 것이 맞다(F3) |
| 눈 아이콘 한 장 → `shownSprite`·`hiddenSprite` 비움 | 명세 4-2 "없으면 아이콘은 그대로" 그대로. 해치지 않음(F4) |
| `Input_Password` 가 Standard 라 통합이 Password 로 | **사실**(아래). 해치지 않음 — 씬은 통합 몫(F2) |
| 다른 버튼은 잠그지 않는다 | 명세에 없음. 해치지 않음 |
| `LoginSceneLoader` 주석 낡음은 두었다 | 명세가 `LoginSceneLoader` 를 바꾸지 말라 함. 맞다(F8) |

**`Input_Password` Standard — 텍스트 판독과 그 한계**: `Assets/Jiho/Login.unity` 에 `TMP_InputField`(스크립트 guid `2da0c512…`) 컴포넌트 13개가 직접 들어 있고 `m_ContentType: 0`·`m_InputType: 0` 이 13개 모두다. `AuthManager.cs:18-45` 의 입력칸 필드도 13개. 씬의 유일한 프리팹 인스턴스는 `Assets/Jiho/Prefabs/AuthManager.prefab` 이고 그 안에 `TMP_InputField` 는 0개라, **프리팹 덮어쓰기에 숨은 입력칸이 있는 함정은 없다**. 그래도 이것은 origin/main 의 커밋된 씬을 텍스트로 읽은 것이다 — 메인 트리에서 진행 중인 로그인 씬 통합(커밋 전)이 이 값을 바꿨을 수 있으므로 통합은 에디터 인스펙터로 확인한다(홈 규약 5장).

## 7. 스크래치 PlayMode 테스트 (볼 것 4·3 보강)

- 세션 임시 폴더의 새 Unity 2022.3.62f3 프로젝트(textmeshpro 3.0.7·ugui 1.0.0·test-framework 1.1.33), TMP Essential Resources 는 `-importPackage` 로 Unity 가 가져옴. 대상 스크립트는 `git show 9ff5413:…` 로 꺼내 **블롭 해시가 head 와 같음**(`ab704b1…`·`f2d7210…`)을 확인
- PlayerPrefs 보호: 준비 스크립트가 `productName` 을 `LoginS3Scratch` 로 바꾸고, 테스트 `OneTimeSetUp` 이 그 값이 아니면 실패하게 했다(CrimeScene 의 `My project` 와 레지스트리가 섞이지 않음). 빈 `Main_Scene` 을 만들어 빌드 목록에 넣음
- 클릭은 **실제 `StandaloneInputModule`** 을 탄다: `BaseInput` 을 덮은 가짜 입력(`inputOverride`)으로 한 프레임 다운·다음 프레임 업 → 모듈의 레이캐스트·선택 해제·포인터 다운·클릭 순서가 그대로 돈다. `-batchmode -runTests -testPlatform PlayMode`, `-nographics` 없이
- 결과 **14/14 통과**, 종료 코드 0

| 테스트 | 내용 | 결과 |
|---|---|---|
| P00 대조군 | 포커스된 칸 옆 **보통 버튼** 클릭 → 클릭 1회 들어감, 칸은 포커스를 잃음 | 통과 (모듈 경로가 실제로 선택을 푼다) |
| P01 | 포커스·커서 3 에서 눈 클릭 → Standard, 포커스·선택 대상 = 칸, 커서 3/3, `onFocusSelectAll` 복원, 보이는 글자 = 비밀번호. 다시 클릭 → Password, 같은 유지, 원문 안 보임 | 통과 |
| P02 | 선택 범위 2→6 유지 | 통과 |
| P03 | 눈이 입력칸의 **자식**(칸 안 오른쪽)일 때도 같음 | 통과 |
| P04 | 칸이 포커스가 아닐 때 클릭 → 바뀌기만, 칸을 켜지 않음 | 통과 |
| P05 | 클릭 처리 직후(되돌리기 대기 중) `onFocusSelectAll == false` 를 확인한 뒤 눈 오브젝트를 끔 → 즉시 true, 몇 프레임 뒤에도 true | 통과 |
| P06 | 같은 시점에 눈 오브젝트 파괴 → true | 통과 |
| P07 | 원래 `onFocusSelectAll = false` 인 칸 → false 로 복원, 포커스·커서 유지 | 통과 |
| P08 | 키보드 Submit 으로 누름 → 바뀌기만(되돌리지 않음) | 통과 |
| P09·P10 | 아이콘 그림 교체 / 그림 없으면 그대로 | 통과 |
| P11 | `target` 없음 → 경고, 클릭해도 예외 없음 | 통과 |
| G01 | 씬 이름이 빌드 목록에 없음 → 에러 2회(두 번 누름), PlayerPrefs 원래 값, 버튼 다시 누를 수 있음 | 통과 |
| Z01 | 같은 프레임 두 번 → 잠금·토큰 삭제·`GUEST`, `Main_Scene` 로드 1회 | 통과 |

한계: 스크래치 화면은 640×480 오버레이 캔버스이고 로그인 씬의 실제 배치·그림·폰트가 아니다. 화면 모습·실제 마우스·IME 는 10장에서 본다.

## 8. 발견

| # | 심각도 | 위치 | 내용 | 조치 |
|---|---|---|---|---|
| F1 | 정보 | `Docs/Specs/Login_Reference.md:33` | "부품 15장" → 실제 14장(`104238442`, `_01`~`_13`) | 문서 영향 |
| F2 | **낮음(통합 필수)** | `Assets/Jiho/Login.unity` `Input_Password` | 텍스트상 Content Type 이 Standard(입력칸 13개 모두). 그대로 두면 처음부터 비밀번호가 보이고 눈 첫 클릭이 "가리기" 가 된다. 회원가입 `regPasswordInput`·재설정 `resetPasswordNewPassInput` 칸도 Standard | 통합이 `Input_Password` 를 Password 로(9장 1). 다른 두 칸은 브레인 판단(⚠4 패널 작업 때) |
| F3 | 정보 | 부품 | 파우치 뒤판이 없어 기준 그림의 위 테두리·안감이 재현되지 않는다 | 3층에서 걸리면 브레인 — 사용자에게 뒤판 부품을 받거나 대체 |
| F4 | 정보 | `Icon_Eye.png` | 한 장뿐이라 보임/가림을 그림으로 구분하지 못한다. 진회색 몸통이 어두운 입력 판 위에서 잘 안 보일 수 있다 | 2층·3층에서 확인, 필요하면 Image Color 로 밝게 |
| F5 | 정보 | 그림 9장 `.meta` | `textureType: 0`(Default). Sprite 로 바꾸면 `.meta` 가 바뀌어 통합 PR 에 들어간다 | 통합(9장 4) |
| F6 | 정보 | `Icon_Fingerprint.png` | 선 사이가 불투명 흰색(표본 29%) — 그대로 두면 금색 판 위에 하얗게 뜬다 | 통합이 Image Color 로 낮춤(S2 5-2) |
| F7 | 정보 | `GuestLogin.cs:51-74` × `LoginSceneLoader.cs:84-86` | 실제 로그인이 성공한 뒤 1초 대기 중에 GUEST 를 누르면 방금 받은 토큰을 지우고 `GUEST` 로 들어간다. 대기가 끝나는 바로 그 프레임이면 `LoadScene` 이 두 번 걸릴 수 있다(둘 다 `Main_Scene`). S2 4-3 의 겹침과 같은 계열 | 두 키를 읽는 코드가 없어 화면 차이 없음. 조치 불필요 |
| F8 | 정보 | `Assets/Jeong/Scripts/LoginSceneLoader.cs:7` | 주석 "이 프로젝트의 유일한 씬 로드다" 가 낡았다(S2 지적과 같음) | 다음에 그 파일을 고칠 때 |
| F9 | 정보(통합) | `Assets/Jiho/Scripts/AuthManager.cs:87-121` | Tab 이동이 자동 내비게이션(`FindSelectableOnDown/Up`)이다. 눈·GUEST 버튼이 새 Selectable 로 들어오면 Tab 순서가 바뀔 수 있다 | Play 에서 확인(10장), 눈 버튼이 끼면 그 버튼의 Navigation 을 None |
| F10 | 정보(통합) | `PasswordRevealToggle.cs:61` | 스크립트가 Awake 에서 `Toggle` 을 붙이므로 인스펙터 OnClick 에도 넣으면 한 번 눌러 두 번 바뀌어 제자리다. `GuestLogin` 은 `started` 로 무해(Z01) | OnClick 비움(S2 5-1 2·3 그대로) |
| F11 | 정보 | `PasswordRevealToggle.cs:101-108` | 눌러 끌어 놓기 뒤 표시가 남는 경우(S2 4-2) — 해 없음 확인(4장 끝) | 없음 |

## 9. 통합에 넘길 것 (`Assets/Jiho/Login.unity`, 에디터로)

1. **`Input_Password` 의 Content Type → Password**(F2). 인스펙터로 지금 값을 먼저 본다(텍스트 판독의 한계, 6장)
2. `PasswordRevealToggle` 은 **눈 아이콘 `Button` 과 같은 오브젝트**에, `target = Input_Password`. 눈은 칸의 자식이어도 형제여도 된다(P03). `icon`·`shownSprite`·`hiddenSprite` 는 비워 둔다(그림 한 장)
3. `GuestLogin` 은 새 빨간 판 버튼에. 두 스크립트 모두 **인스펙터 OnClick 은 비운다**(F10)
4. 그림 9장 Texture Type → Sprite (2D and UI), 판 셋은 9-slice 테두리(S2 5-2 표), 배경 최대 2048 그대로. 바뀐 `.meta` 는 통합 PR 에 들어간다(F5)
5. 지문 Image Color 낮춤(F6), 눈 아이콘 대비 확인(F4)
6. 새 Selectable 이 Tab 순서를 흐리지 않는지(F9)
7. 기존 오브젝트를 지우지 말고 옮긴다 — `AuthManager` 직렬화 참조 13개와 `LoginSceneLoader.loginButton`(명세 5장)

## 10. 통합 Play 에서 볼 것 (런타임 화면 — 워크트리에서 못 본 것)

명세 5장 ①~⑦ 에 더해:

| # | 할 일 | 기대 |
|---|---|---|
| R1 | 비밀번호를 몇 글자 치고 커서를 가운데로 옮긴 뒤 눈을 누르고 바로 이어 친다 | 비밀번호가 보이고, **커서 자리에 이어 써진다**(전체 선택돼 덮어써지지 않는다). 다시 누르면 가려지고 같은 동작 |
| R2 | 칸을 누르지 않은 채 눈만 누른다 | 보임/가림만 바뀐다 |
| R3 | 시작 화면 | 비밀번호 칸이 처음엔 가려진 상태(F2 반영 확인) |
| R4 | 옛 `AuthToken` 이 남은 상태에서 GUEST | 곧바로 `Main_Scene`, `AuthToken` 없음·`UserNickname = GUEST`, 게임 진행(심문·현장) 정상. 확인 뒤 테스트로 넣은 키는 지운다 |
| R5 | GUEST 연타 | 로드 1회, 콘솔 에러 0 |
| R6 | Tab: ACCOUNT → PASSWORD → ENTER → GUEST … | 순서가 자연스럽다(F9) |
| R7 | 1920×1080·1280×720 스크린샷을 기준 그림과 나란히 | 파우치 뒤판 차이(F3)·눈 대비(F4)·지문(F6)·제목 글꼴(⚠1)을 3층 후보로 묶는다 |
| R8 | 한글 IME 로 비밀번호 칸에 입력 중 눈 누르기 | 조합 중이면 TMP 가 선택 위치 쓰기를 무시한다(`compositionLength != 0`) — 깨지지 않는지만 본다 |

## 문서 영향

- `Docs/Specs/Login_Reference.md:33`(3장): 부품 "15장" → **14장**(`KakaoTalk_20261014_104238442.png`·`_01`~`_13`). 정본 명세 수정 여부는 브레인 판단 — S2 보고서와 같은 지적
- 나머지는 S2 보고서 `## 문서 영향` 과 같다(`Docs/202_interrogation.md:33` 표에 `GuestLogin`·`PasswordRevealToggle` 두 줄 + "유일한 씬 로드" 정정, `Docs/SUMMARY.md:59` 로그인 화면 줄 — 둘 다 **통합 후**). S3 가 더할 사실은 없다
