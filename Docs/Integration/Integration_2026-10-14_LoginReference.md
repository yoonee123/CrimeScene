# 통합 지시: 로그인 화면 — 사용자 기준 그림(가죽 파우치)·GUEST·비밀번호 보기(257)

- 대상 브랜치:
  - **`feat/unity-257-login-reference`** PR **#454** (S2 head `9ff5413` — 검증 head 는 S3 보고서 값) — `Assets/Jeong/` 그림 9장·스크립트 둘 + S2 보고서(Claude 머지 — 사용자 채팅 승인)
  - → 머지 뒤 로그인 씬 배치는 **`feat/login-scene`**(이 세션이 `origin/main` 에서 만든다)
- 작성: `[브레인] 발표 마감 (10-14 인계)`, 2026-10-14
- 명세: `Specs/Login_Reference.md` 5장. **기준 그림 `Specs/images/Login_Reference.png` — 이 그림과 같게**(사용자 2026-10-14). 볼륨은 `Specs/Login_Volume.md`(UNITY-254 — 코드 #434 는 이미 main)
- S2 보고서(PR 브랜치) `Reviews/2026-10-14_S2_LoginReference.md` **5장 통합 메모**(꼭 할 것·부품 자리·크기·9-slice·겹치는 순서) — 이 지시서의 2장은 그것을 그대로 따른다. S3 보고서(main) `Reviews/2026-10-14_S3_LoginReference.md` — **검증 head `9ff541314c95c213d0318209b8d9d922fc13ffdd`**, 통과(발견 11건 모두 정보·낮음), 9장 넘길 것·10장 Play R1~R8
- Jira **UNITY-257**(그리고 254 의 로그인 화면 부분). 작업 보드: 착수 때 257 `INTEGRATION_READY`, 씬 PR 머지 뒤 `INTEGRATED`
- 성격: 코드 PR 머지 + `Login.unity` 다시 꾸미기(에디터) + Play 확인 + 사용자 확인. 메인 트리에서, UnityMCP 인스턴스가 **CrimeScene** 인지 매번 확인
- **착수 조건**: ① 257 **VERIFIED** ② 원격 head 가 S3 보고서 값 ③ **메인 트리가 비어 있다** — 앞 통합이 머지돼 main 으로 돌아온 뒤. 이 통합은 `Login.unity` 만 만지므로 심사 사무실·대화창 통합과 순서를 바꿔도 된다 — 브레인이 알린다 ④ main 의 `Login.unity` 가 오프닝 통합에서 바뀌지 않았다(그 지시서 2-3 은 보류됐다 — `git log origin/main -- Assets/Jiho/Login.unity` 로 확인, 바뀌었으면 그 변경을 보고하고 진행)

## 0. 브레인 판단

- **미리보기 생략** — S2 는 씬을 만지지 않아 띄워 볼 화면이 없다. 사용자 확인은 4장 3층에서 한 번에
- **비밀번호 칸 가리기**: 로그인 `Input_Password` 뿐 아니라 **회원가입·비밀번호 재설정 패널의 비밀번호 칸도 Content Type `Password`** 로 둔다(같은 씬의 값이고, 눈 아이콘은 로그인 칸에만). 씬 텍스트로는 13칸 모두 Standard 로 보였다(S2 5-1) — **에디터에서 실제 값을 확인**하고 바꾼 칸을 보고서에
- **파우치 뒤판**(올리브 안감·위 테두리)은 부품이 없다(사용자 확인 2026-10-14 "없어") — **뒤판 없이** 조립하고 3층에서 확인한다
- **해상도(사용자 2026-10-14)**: 지금 로그인 화면은 Full HD 에서만 제대로 보인다 — 캔버스가 Constant Pixel Size(기준 800×600)라서다. **16:9 크기 전부**(1280×720·1600×900·1920×1080·2560×1440)에서 같은 모습이어야 한다. 16:9 가 아닌 화면은 범위 밖(발표 빌드 16:9 고정, 10-13 결정). 다른 씬은 이번에 바꾸지 않는다(사용자: 문제는 로그인 화면에서만 봤다)
- **눈 아이콘은 한 장** — `shownSprite`·`hiddenSprite` 는 비워 둔다(아이콘 그대로)
- `Login.unity` 는 한지호 폴더 — 바인딩 3-1(사용자 알림 완료), **사용자 직접 머지**

## 편집 허용 파일

- `Assets/Jiho/Login.unity` — 에디터로만
- `Assets/Jeong/Image/Login/*.png` 의 가져오기 설정 — 에디터 Inspector 로만(`.meta` 텍스트 편집 금지)
- `Docs/Reviews/2026-10-14_Integration_LoginReference.md` (보고서 — docs PR)
- **(덧붙임 2026-10-15)** `Assets/etc/TextMesh Pro/Resources/TMP Settings.asset` — 에디터 Inspector(또는 Project Settings > TextMesh Pro > Settings)로만, **`Use Modern Hangul Line Breaking Rules` 한 칸만 켠다**(2-3)

`.cs`·`AuthManager`·`LoginSceneLoader`·`Server/` 는 바꾸지 않는다. 씬 잡음은 hunk 단위로 뺀다.

## 1. 순서

1. `[통합]` 선언 → 착수 조건 넷 → `task_guard.py set UNITY-257 INTEGRATION_READY --role integration`
2. 메인 트리 `main`·깨끗(MCP 줄 제외) → `git pull --ff-only origin main`
3. 범위 확인: `git diff --stat origin/main...origin/feat/unity-257-login-reference` 가 S3 보고서 1장 범위뿐인지
4. **브랜치 점유 확인 — 코드 머지 전에**: 257 S2·S3 세션은 **통합 확인(3장·4장)이 끝날 때까지 보관하지 않는다**(사용자 2026-10-14 — 고칠 것이 나오면 그 S2 에 재작업, 그 S3 에 재확인). 대신 S2 가 브랜치를 놓아 두었다(브레인 요청). `git worktree list` 로 `feat/unity-257-login-reference` 를 잡은 워크트리가 없는지 — 있으면 브레인에 알리고 기다린다
5. 채팅에 검증 결과 보고 → **사용자 채팅 승인 뒤** `gh pr merge 454 --merge --delete-branch --admin` → `git pull --ff-only origin main`
6. `git switch -c feat/login-scene` → 에디터 컴파일 에러 0 → 2장 → 3장 → 4장 → 5장

## 2. 배치 — S2 보고서 5장, 명세 5장

### 2-1. 꼭 할 것 (S2 5-1)
- 비밀번호 칸 Content Type `Password`(0장)
- `PasswordRevealToggle` 은 **눈 아이콘의 Button 과 같은 오브젝트**에, `target = Input_Password`, 그림 필드 비움
- `GuestLogin` 은 새 빨간 판 버튼에(`button` 비워도 됨), **인스펙터 OnClick 은 비워 둔다**(스크립트가 붙인다)
- 그림 9장 Texture Type → **Sprite (2D and UI)**, 배경 최대 크기 2048. 9-slice 가 필요한 판 셋(`Plate_Input`·`Plate_Gold`·`Plate_Red`)은 Sprite Editor 테두리(S2 5-2: 약 14·16·16 px)
- **Tab 순서**(S3 F9): `AuthManager` 의 Tab 이동은 자동 내비게이션이라 새 눈·GUEST 버튼이 끼어 순서가 바뀔 수 있다 — ACCOUNT → PASSWORD → ENTER → GUEST 가 자연스럽지 않으면 눈 버튼의 Navigation 을 None
- 눈 아이콘 대비(S3 F4) — 어두운 판 위에서 안 보이면 Image Color 로 밝게

### 2-2. 조립 (S2 5-2 자리·크기, 5-3 겹치는 순서)
- Canvas Scaler → Scale With Screen Size 1920 × 1080, Match 0.5 (로그인 씬의 캔버스는 하나 — 다른 캔버스가 더 있으면 같은 값으로)
- **해상도 대응(0장)**: 배경은 화면을 덮게(가운데 기준·비율 유지, 화면보다 크게), 파우치·제목 묶음은 **가운데 기준 앵커**로 한 부모 아래, 소리 버튼은 **오른쪽 위 앵커**. 화면 가장자리에 붙는 것 말고는 늘림 앵커를 쓰지 않는다. 회원가입·계정 찾기 패널도 같다
- 배경 `Login_Background`(1920×1280) 비율 유지·화면 덮기 — 1080 에서는 위아래 100 씩 잘린다. 부품 y 는 기준 그림 좌표에서 100 을 뺀다. **제목 첫 줄이 화면 위에 걸리면 제목을 아래로**
- 제목 두 줄 `CRIME SCENE :` / `미녀대회 살인사건` — 베이지 #D9C7A6 근처, Pretendard Black + 자간 좁게(⚠1). 아틀라스에 없는 기호가 네모로 나오면 보고
- 수첩·돋보기 → 파우치 앞판(1.4배) → 입력 판 둘(기존 `Input_Username`·`Input_Password` 를 판 위로 — 입력칸 배경 Image 는 투명, 안내 문구 `ACCOUNT`·`PASSWORD`) → 눈 아이콘 → 금색 판(기존 `loginButton` — 글자 `ENTER CRIME SCENE` + 지문) → 빨간 판(새 GUEST 버튼 — `GUEST 로그인`)
- 지문은 흰 바탕이 차 있다 — Image Color 를 갈색·반투명(알파 0.3 안팎)으로 맞춰 기준 그림과 비교(S2 5-2)
- 파우치 아래: 상태 문구(`Status_Text`) → 링크 둘 `회원가입 · 아이디/비밀번호 찾기`(**기존 `Btn_GoToRegister`·`Btn_Find Account` 를 옮겨 작은 글씨로**)
- 오른쪽 위: 작은 스피커 버튼 + 판(`VolumeSlider` — **늘 켜진 부모에 붙이고 판 오브젝트에 붙이지 않는다**, 판 배경 `Image` 의 Raycast Target 켬, 인스펙터 OnClick·OnValueChanged 칸은 비움 — `Specs/Login_Volume.md` 5장, S2 254 통합 메모)
- 버튼 마우스 올림: 살짝 밝게(`Button` 색 전환)
- 회원가입·계정 찾기 패널: 같은 가죽·판 그림으로(입력칸 수만큼 판을 늘려 파우치 높이를 맞춤 — 파우치를 세로로 늘리면 9-slice 로 위 테두리를 홈 아래까지 잡아 홈이 늘어나지 않게, S2 5-2) ⚠4
- **기존 오브젝트를 지우지 말고 옮기고 꾸민다** — `AuthManager` 직렬화 참조(입력칸·버튼·패널·`statusText`)와 `LoginSceneLoader.loginButton` 이 그대로 이어져 있어야 한다. 브레인 시안(`Login_Screen_Mockup.svg`)의 폴리스 라인·카드는 쓰지 않는다

### 2-3. 한글 줄바꿈 (덧붙임 2026-10-15 — 사용자 "줄바꿈 고쳐")
- 대화창 통합(255) 보고 F2: 한글이 **낱말 가운데서 줄바꿈**된다(예: "사이였 / 죠"). TMP 3.0.7 의 전역 설정 `TMP Settings.asset` 의 **`Use Modern Hangul Line Breaking Rules`**(`m_UseModernHangulLineBreakingRules`, 지금 0)를 켜면 띄어쓰기 단위로 줄바꿈된다
- 에디터로 그 한 칸만 켠다. **로그인 씬과 같은 PR 에 별도 커밋 하나**(`[Fix] 한글 줄바꿈을 띄어쓰기 단위로 — TMP 설정`). `Assets/etc` 가 섞이므로 그 PR 은 원래대로 사용자 직접 머지
- 확인: 로그인 화면 긴 문구 + **메인 씬 대화창 긴 답**(대화창 통합 스크린샷과 같은 자리)에서 낱말 가운데 줄바꿈이 없어졌는지 스크린샷 전·후. 다른 화면(수첩·현장 안내)이 깨지지 않는지 한 번씩
- 전역 설정이라 다른 글자 칸 모두에 영향이 있다 — 이상하면 되돌리고 보고

## 3. 2층 확인 (통합 혼자)

키를 넣을 수 없으면 메서드로 하고 그렇게 적는다. 테스트 계정은 프로젝트에 있는 것만 쓰고, 채팅·보고서에 비밀번호를 적지 않는다. 새 계정을 만들지 않는다(회원가입은 패널 오가기만).

| # | 확인 | 기대 |
|---|---|---|
| 1 | 로그인 화면 | 기준 그림과 나란히 스크린샷 — 1920×1080 |
| 1-2 | 해상도 | **1280×720·1600×900·2560×1440** 에서도 1920×1080 과 같은 모습(잘림·겹침·크기 어긋남 없음) — 셋 다 스크린샷. 회원가입·계정 찾기 패널도 1280×720 한 장 |
| 2 | 로그인 | 성공 → 메인 씬, 실패 → 상태 문구 |
| 3 | GUEST | 바로 메인 씬, 오프닝부터 게임 진행 정상(현장 진입까지) |
| 4 | 눈 아이콘 | 처음엔 가려짐 → 누르면 보임 → 다시 가려짐. 치다가 누르고 바로 이어 치면 커서 자리에 이어 써지는가(S2 P5) |
| 5 | 회원가입·계정 찾기 | 링크 → 패널 열림, 돌아오기 정상, 패널 비밀번호 칸 가려짐 |
| 6 | 소리 | 스피커 → 슬라이더, 50% → 메인 씬 소리 작아짐, 다시 실행해도 50%, 판 밖 클릭 닫힘 |
| 7 | 콘솔 | 이번 작업 에러 0 |
| 8 | S3 10장 R1~R8 | 커서 자리 이어 쓰기, 칸 안 누르고 눈만, 시작 때 가려짐, 옛 `AuthToken` 남은 채 GUEST(넣은 테스트 키는 지운다), GUEST 연타 로드 1회, Tab 순서, 한글 조합 중 눈 — 보고서 표대로 |

스크린샷은 `Docs/Reviews/images/2026-10-14_LoginReference/` 에.

## 4. 3층 — 사용자에게 "이것만 봐 주세요"

1. **기준 그림과 같아 보이는가** — 특히 파우치 뒤판이 없는 것, 제목 글꼴(⚠1), 지문 색. 창 크기를 바꿔도(16:9) 그대로인가
2. **눈 아이콘** — 자리(⚠2)·어두운 판 위에서 잘 보이는가
3. (선택) 회원가입·계정 찾기 패널 모양(⚠4)

색·크기·자리·문구는 그 자리에서 인스펙터로 고치고 "사용자 확정값" 표에 적는다. 부품이 더 필요하면(뒤판·가린 눈 그림·제목 그림) 사용자에게 받을지 묻고 브레인에 알린다.

## 5. git

- **보관 요청 — 씬 PR 머지 전에**: 4장이 끝나면 브레인에 "257 S2·S3 세션 보관 요청" → 회신(보관했다 / 못 했다 + 사유)을 받고 진행
- 범위: `Login.unity`(잡음 hunk 제외), 그림 `.meta`(에디터가 쓴 가져오기 설정). `Packages/*`·`.vscode/`·`ProjectSettings/` 는 담지 않는다
- 커밋 `[Design] 로그인 화면 기준 그림대로 — 가죽 파우치·GUEST·비밀번호 보기·소리 버튼`, PR `--base main`. **PR 제목·브랜치에 작업 id 를 넣지 않는다**
- `Assets/Jiho/` 가 섞이므로 **사용자 직접 머지**
- 머지 뒤 `git switch main` → `git pull --ff-only origin main` → `task_guard.py set UNITY-257 INTEGRATED --role integration`

**차단**: 우회하지 말고 멈춰서 정확한 문구를 보고한다.

## 6. 보고서

`Docs/Reviews/2026-10-14_Integration_LoginReference.md` — 머지한 PR 번호·해시, 2장 실제 배치(부품 자리·9-slice 값·Password 로 바꾼 칸), 3장 표, 사용자 답·확정값, 스크린샷 경로.

`## 문서 영향`(S2 보고서 끝 절을 확인해 적는다):
- `202_interrogation.md` 33행 `LoginSceneLoader`("유일한 씬 로드" 낡음) + `GuestLogin`·`PasswordRevealToggle` 두 줄
- `SUMMARY.md` 로그인 화면 줄, `203_suspect_items.md` 로그인 씬(Canvas Scaler·화면 구성)
- `Specs/Login_Reference.md` 3장(부품 14장)
- `Planning/남은작업_2026-10-27.md` A-6

Jira 반영용: **UNITY-257**(+ 254 로그인 화면 부분) — 완료 전이·한지호 티켓 댓글은 브레인.

## 7. 정리 (지우기 직전에 `git worktree list` 브랜치·`list_sessions` 열린 세션·커밋 안 된 파일 재확인. 어긋나면 지우지 않고 보고. 손으로 지우지 않는다 — 실패하면 `~/.claude/tools/find_worktree_procs.ps1 -Path <폴더>` 목록을 붙여 사용자에게 수동 삭제 요청)

| 대상 | 조건 |
|---|---|
| 257 S2·S3 의 워크트리(보관 때 앱이 정리 — 남았으면 그때 `list_sessions`·`git worktree list` 로 이름 확인), 로컬 브랜치 `feat/unity-257-login-reference`·`docs/s3-login-reference` | 세션 보관 뒤 |
| 원격 `feat/login-scene` | 머지 때 삭제 |

**지우지 않는 것**: 이 세션의 cwd, `brain-presentation-1014`(브레인), 아직 열린 다른 세션의 cwd — 앱이 보관된 폴더를 새 세션에 다시 배정하므로 이름이 아니라 그때의 `list_sessions` cwd 로 판단한다.
