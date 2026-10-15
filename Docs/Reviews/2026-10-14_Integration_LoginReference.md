# 통합 보고: 로그인 화면 — 기준 그림(가죽 파우치)·GUEST·비밀번호 보기·해상도 (UNITY-257)

- 작성: `[통합] 로그인 화면 (UNITY-257)` 세션, 2026-10-15 (지시서 날짜 10-14)
- 입력: `Docs/Integration/Integration_2026-10-14_LoginReference.md`(PR #458·#460, 덧붙임 #490 — 2-3 한글 줄바꿈), S2 보고서 5장, S3 보고서 8~10장
- 작업 상태: UNITY-257 VERIFIED → **INTEGRATION_READY**(착수 2026-10-15). 씬 PR 머지 뒤 INTEGRATED

## 1. 머지·PR

| PR | 내용 | 결과 |
|---|---|---|
| #454 | 코드 — `Assets/Jeong/` 그림 9장·`GuestLogin`·`PasswordRevealToggle`·S2 보고서 (검증 head `9ff5413`) | **머지 `d51f692`**(사용자 채팅 승인, `--delete-branch --admin`) |
| **#500** | 씬 — `feat/login-scene` 커밋 셋 (아래) | **사용자 머지 대기**(`Assets/Jiho/`·`Assets/etc/`) |
| #496 | 곁일(브레인 지시) — 한지호 #482 에서 `Login.unity` 를 뺀 판(숙소 연습 씬·그림) | 사용자 머지 대기. #482 는 건드리지 않음 |

#500 커밋:
1. `2edb5b1` `[Design] 로그인 화면 기준 그림대로 — 가죽 파우치·GUEST·비밀번호 보기·소리 버튼` — `Login.unity`, 그림 `.meta` 9개
2. `e788e62` `[Fix] 한글 줄바꿈을 띄어쓰기 단위로 — TMP 설정` — `TMP Settings.asset` 1줄(저장 때 Unity 가 붙인 `m_IsTextObjectScaleStatic: 0` 줄은 담지 않음)
3. `77eba65` `[Design] 로그인 화면 다듬기 — 버튼 역할 문구·또는 구분선·링크 밑줄` — 사용자 3층 요청 반영

범위: `git diff --stat origin/main...feat/login-scene` = `Assets/Jiho/Login.unity`, `Assets/Jeong/Image/Login/*.png.meta` 9개, `Assets/etc/TextMesh Pro/Resources/TMP Settings.asset` — 지시서 편집 허용 파일과 같다. `Packages/*`(MCP 줄)·`.vscode/` 는 담지 않았다. main 과 충돌 없음(`merge-tree`).

## 2. 실제 배치

### 2-1. 캔버스·해상도
- `Canvas` Canvas Scaler: Constant Pixel Size(800×600) → **Scale With Screen Size 1920×1080, Match 0.5**. 로그인 씬 캔버스는 하나
- 옛 패널 셋(`Login Panel`·`Register Panel`·`Find Account Panel_ID`)은 2.87배로 키워 둔 것이었다 → 1배·화면 늘림 앵커, 배경 Image 투명·Raycast 끔
- 모든 부품은 **가운데 앵커**(캔버스 가운데 기준 좌표), 소리 버튼만 **오른쪽 위 앵커**. 늘림 앵커는 화면을 덮는 것(배경·어둡게 하는 막·패널)뿐
- `Background`(새, `Login_Background` 1920×1280): 화면 늘림 + `AspectRatioFitter` Envelope Parent 1.5 — 16:9 에서는 1920×1280 이 위아래 100 씩 잘린다
- `Background_Dim`(새): 검정 알파 0.62(사용자 초안 B). 선형 색 공간이라 반투명 검정이 덜 어둡게 먹어 0.38 로는 약했다

### 2-2. 로그인 (`Login Panel/LoginCard`, 캔버스 가운데 기준, 1920×1080 단위)

| 부품 | 자리(x, y) · 크기 | 비고 |
|---|---|---|
| `Title/Title_Text` (기존 `Login Panel/Title_Text` 를 옮김) `CRIME SCENE :` | (0, 468) · 86pt, 가로 0.92배, 자간 +3 | Pretendard Black, #E2D2B2, 제목 전용 머티리얼(외곽선 끔·굵기 0·그림자) |
| `Title/Title_Sub`(새) `미녀대회 살인사건` | (0, 358) · 92pt, 자간 +3 | 기준 그림 위치(y 523)보다 55 아래 — 1080 에서 첫 줄이 화면 위에 걸려서 |
| `Notebook` | (85, 165) · 340×141 | |
| `Magnifier` | (−145, 176) · 160×134 | 수첩 위에 그림 |
| `Pouch` | (0, −150) · 588×507 (1.4배) | 뒤판 없이(부품 없음) |
| `Plate_Account`·`Plate_Password` + `Input_Username`·`Input_Password` | (0, 30)·(0, −58) · 490×70 | 판 색 (0.72, 0.63, 0.57). 입력칸 배경 Image 투명, Text Area 여백 22(비밀번호 오른쪽 66) |
| `Btn_RevealPassword`(새, `Button` + `PasswordRevealToggle`, target = 로그인 `Input_Password`, 그림 필드 비움) | (209, −58) · 40×24 | 사용자 확정 크기(처음 54×32) |
| `loginButton`(기존) 금색 판 | (0, −173) · 490×92 | 글자 `로그인` 40pt + `Caption`(새) `ENTER CRIME SCENE  ▶` 17pt. `Icon_Fingerprint` 62×76 갈색 알파 0.3 |
| `Divider`(새) `또는` + 선 둘 | (0, −244) | |
| `Btn_Guest`(새, `Button` + `GuestLogin`, OnClick 비움) | (0, −306) · 490×80 | `Plate_Input` 판, `게스트로 바로 시작` 30pt #E8D9BC |
| `Status_Text`(기존, 캔버스 바로 아래) | (0, −432) · 900×40, 24pt | 색은 `AuthManager` 가 정한다(빨강/초록) |
| `Btn_GoToRegister`·`Btn_Find Account`(기존) + `Link_Separator`(새 `·`) | y −476 | 24pt 밑줄, 글자에 색 전환 |
| `VolumeControl`(새) | 오른쪽 위 앵커 | `Main_Scene` `RoundUI/BreakPanel/VolumeControl` 을 복사(Main_Scene 은 저장하지 않고 닫음). `VolumeSlider` 참조 넷 모두 복사본 안. OnClick·OnValueChanged 비움, 판 배경 Raycast 켬 |

- 버튼 색 전환: 평소 0.9 → 마우스 올림 1.0 → 누름 0.72
- **입력칸 하이라이트**(판이 밝아짐)는 넣었다가 사용자 요청으로 뺐다 — 입력칸 `targetGraphic` 은 원래대로 자기 투명 Image

### 2-3. 회원가입·계정 찾기 패널
- 같은 `Pouch` 를 **9-slice**(위 160·아래 30·좌우 30, `pixelsPerUnitMultiplier` 1/1.4 — 홈 두 줄이 로그인과 같은 1.4배 크기)로 588×614, 위 (0, 175) ~ 아래 (0, −439)
- 입력칸마다 `Plate_<입력칸 이름>` 판(490×70), 판 간격 88(첫 두 칸은 파우치 홈 위). 안내 문구(placeholder)가 칸 이름: 회원가입 `아이디·비밀번호·닉네임·이름·전화번호`, 아이디 찾기 `이름·전화번호`, 비밀번호 재설정 `이름·아이디·전화번호·새 비밀번호`(옛 라벨 순서 그대로 — `AuthManager` 필드 이름과 칸 이름이 엇갈린 것은 그대로 둠)
- 옛 라벨 TMP 셋(`Register Panel/Text (TMP)`·`inputBox_name`·`InputBox_name`)은 **끔**(지우지 않음)
- 탭 `Id_Find_Btn`·`pass_Find_Btn` 은 첫 홈 위 반폭 판 둘, 제출 버튼은 금색 판
- 제목·뒤로(`←`)는 파우치 위. 계정 찾기 패널 제목 `아이디 찾기` → **`계정 찾기`**(비밀번호 탭에서도 같은 제목이 떠서)

### 2-4. Content Type `Password` 로 바꾼 칸 (0장)
에디터에서 13칸 모두 **Standard** 였다(S2 의 씬 텍스트 판독과 같음). 셋을 Password 로:
- `Login Panel/LoginCard/Input_Password`
- `Register Panel/Input_Password`
- `Find Account Panel_ID/reset_Password_SubPanel/Input_newPass`

### 2-5. 글자 머티리얼 (씬 안 사본 4개 — 공용 `PRETENDARD-BLACK SDF` 머티리얼은 바꾸지 않음)
공용 머티리얼은 외곽선 0.2·획 줄임 −0.1 이라 어두운 판 위에서 뭉개져 보였다.
- `Login Title Text (thin, shadow)` — 제목 둘(획 0, 그림자)
- `Login Title (no outline, shadow)` — 게스트·링크·패널 제목·구분선(획 +0.05, 그림자)
- `Login Button Text (no outline)` — 금색 판 글자(밝은 그림자)
- `Login Input Text (no outline)` — 입력칸 13칸 글자·안내 문구(획 +0.04, 어두운 그림자)

### 2-6. 그림 가져오기 설정 (`Assets/Jeong/Image/Login/*.png.meta`, Inspector 로)
- 9장 모두 Sprite (2D and UI)·Single, 밉맵 끔, Alpha Is Transparency, 최대 2048
- **압축 끔** — 배경이 DXT1, 금색 판이 DXT5 로 압축돼 흐릿했다(사용자 "전부 흐릿한 느낌"). 배경 RGB24 로 바뀌어 메모리는 약 7 MB
- 9-slice: `Plate_Input` 14, `Plate_Gold`·`Plate_Red` 16, `Pouch` 좌30·아래30·우30·위160
- `Plate_Red` 는 게스트 버튼을 어두운 판으로 바꿔 **이제 쓰지 않는다**(정리 후보)

## 3. 2층 확인

Play 는 `Login` 씬에서. 키·마우스를 넣을 수 없어 버튼은 `onClick.Invoke`, 눈 아이콘의 커서 유지는 **Update 단계에 끼운 PlayerLoop 시스템**으로 실제 입력 모듈 순서(선택 해제 → 포인터 다운 → 다음 프레임 업·클릭)를 재현했다. 에디터 호출(프레임 루프 밖)로만 흉내 내면 전체 선택이 돼 실패처럼 보였다 — 순서 차이일 뿐 코드 결함은 아니다.

| # | 확인 | 결과 |
|---|---|---|
| 1 | 로그인 화면, 기준 그림과 나란히 | `compare_reference_vs_login_1920.jpg`. 자리·크기는 기준 그림과 맞고, 사용자 결정으로 달라진 것은 4장 |
| 1-2 | 해상도 | **1280×720·1600×900·1920×1080·2560×1440 같은 모습**(잘림·겹침 없음). 패널 셋 1280×720. 에디터에서 캔버스를 같은 크기 렌더 텍스처로 그려 확인 |
| 2 | 로그인 | 실패: 없는 아이디 → `존재하지 않는 아이디입니다.`(빨강, 4초 뒤 지워짐). **성공은 확인 못 함** — 실제 계정 비밀번호를 넣지 않았다. 사용자 확인으로 남김(#500 본문) |
| 3 | GUEST | 바로 `Main_Scene`, 오프닝 독백 시작(`play_guest_opening_822x463.png`). 현장 진입까지 플레이는 하지 않음(서버 게임 API 는 인증이 없다 — S2 4-5) |
| 4 | 눈 아이콘 | 처음 가려짐 → 보임 → 가려짐. `ab|cd` 에서 눌러 이어 치기 → `abXcd`(보이기), 다시 눌러 `abX|cd` → `abXYcd`(가리기) — 커서 자리 유지 |
| 5 | 회원가입·계정 찾기 | 링크 → 열림, `←` → 로그인, 탭 전환 정상, 패널 비밀번호 칸 Password |
| 6 | 소리 | 스피커 → 판, 50% → `AudioListener`·`PlayerPrefs MasterVolume` 0.5, `Main_Scene` 에서도 0.5. 판 밖 클릭 닫힘은 마우스 입력이 없어 미확인(S3 T17) |
| 7 | 콘솔 | 이번 작업 에러 0 (Play 두 번) |
| R1 | 커서 자리 이어 쓰기 | 통과(4번) |
| R2 | 칸 안 누르고 눈만 | 보임/가림만 바뀜 |
| R3 | 시작 때 가려짐 | 통과 |
| R4 | 옛 `AuthToken` 남은 채 GUEST | 토큰 지워짐·`UserNickname = GUEST`·Main_Scene. 넣은 테스트 키는 지움 |
| R5 | GUEST 연타 | 한 프레임 세 번 → 로드 1회, 버튼 잠김 |
| R6 | Tab 순서 | 아이디 → 비밀번호 → 로그인 → 게스트 → 찾기. 눈 버튼은 끼지 않아 Navigation 은 그대로 둠 |
| R7 | 1920·1280 스크린샷 | 1번 |
| R8 | 한글 IME 중 눈 | IME 입력을 넣을 수 없어 미확인 |

- 테스트로 바뀐 `PlayerPrefs` 는 되돌렸다: 사용자 `AuthToken`·`UserNickname` 은 백업해 되살리고, `MasterVolume` 은 원래 없던 키라 지움
- 판 밖 클릭·IME·실제 계정 로그인 셋은 사용자 손 확인 몫

## 4. 3층 — 사용자 답·확정값

사용자가 그림을 보고 고른 값이다. 초안은 `drafts_grid.jpg`(현재·A·B·C), 게스트 버튼 후보는 `guest_options.jpg`(①~④).

| 대상 | 전 | 후 (사용자 확정) |
|---|---|---|
| 눈 아이콘 | 54×32 | 40×24 |
| 제목 | 가로 0.74/0.9배, 자간 −5/−7, 획 +0.05 | 0.92/1.0배, 자간 +3, 획 0 ("좌우로 누른 느낌", "획이 너무 가늘어졌다" 두 번 조정) |
| 그림 압축 | DXT1(배경)·DXT5(금색 판) | 압축 끔 |
| 배경 | 그대로 | 어둡게 하는 막 0.62 (초안 B) |
| 입력칸 글자 | 공용 머티리얼(외곽선), 회베이지 | 입력칸 전용 머티리얼, 안내 #D6C9B0·입력 #FBF4E6, 판 조금 어둡게 |
| GUEST 버튼 | 빨간 판 `GUEST 로그인` | 어두운 판(②) `게스트로 바로 시작` |
| 금색 버튼 | `ENTER CRIME SCENE` | `로그인` + 작은 `ENTER CRIME SCENE ▶` ("입장 버튼인지 인지가 안 된다") |
| 두 버튼 사이 | — | `또는` 구분선 |
| 입력칸 안내 | `ACCOUNT`/`PASSWORD` | `아이디`/`비밀번호` |
| 링크 | 작은 글씨, 파우치에서 멂 | 파우치 바로 아래, 밑줄, `·` |
| 입력칸 하이라이트 | — | 넣었다가 뺌 |

- 파우치 뒤판 없음·지문 색·패널 모양: 사용자 "이대로 가도 될 거 같아"(위 하이라이트만 빼고)
- **기준 그림 대비 달라진 것**은 모두 사용자 결정이다 — 명세 `Specs/Login_Reference.md` 의 "이 그림과 같게" 와 다르다(문서 영향)

## 5. 한글 줄바꿈 (2-3)

- `TMP Settings.asset` `m_UseModernHangulLineBreakingRules` 0 → **1**(에디터 `SerializedObject` 로, 저장)
- 측정: 긴 한글 문장 둘을 Pretendard Black 20pt, 폭 180~420(3 간격)으로 줄바꿈 — **끄면 줄바꿈 627번 중 351번이 낱말 가운데**("점/검을", "바/빴어요", "하/지만"), **켜면 661번 중 0번**. 폭 340 한 군데만 재면 우연히 띄어쓰기에 걸려 차이가 안 보인다
- 전·후 그림: `linebreak_before.png`·`linebreak_after.png`(대화창 본문 폭 340·옛 말풍선 프리팹 글자·로그인 상태 문구)
- 메인 씬 대화창(대화창 통합 #486)은 아직 main 에 없어 그 자리 스크린샷은 찍지 않았다 — 같은 규칙이 전역으로 적용된다
- 다른 화면: 수첩(`OpenNotebook`) 화면 깨짐 없음 — 메모 칸은 옛 `InputField`(TMP 아님)라 이 설정과 무관, 수첩 TMP 글자는 모두 한 줄. 현장 안내(`Field/FieldUI` `EvidencePrompt`, 폭 800·40pt)는 긴 안내 두 문장이 띄어쓰기에서만 줄바꿈. 로그인 상태 문구는 가장 긴 것도 한 줄

## 6. 발견·메모

| # | 내용 | 조치 |
|---|---|---|
| N1 | `Login.unity` 를 저장할 때 `Main Camera` 배경색이 검정으로 바뀌어 저장된 적이 두 번 있다(원래 (0.19, 0.30, 0.47, 0), Clear Flags Skybox 라 화면 영향 없음). 같은 렌더 코드를 단계별로 돌리면 재현되지 않아 원인을 못 찾았다 | 커밋마다 원래 값으로 되돌리고 diff 0 줄 확인 |
| N2 | 에디터를 뒤에 두면 MCP 요청에 답하지 않는다(ping not answered, `Keep-alive failed` 반복) | 사용자가 에디터를 앞으로 띄워 해결 |
| N3 | `Plate_Red.png` 는 이제 쓰지 않는다. #496 의 `Assets/Jiho/Image/` 그림 6장은 `Assets/Jeong/Image/Login/` 부품과 같은 그림(바이트 크기 일치) | 정리 후보 |
| N4 | `AuthManager` 는 Enter 키로 로그인하지 않는다(버튼만) | 원하면 후속(코드 — 한지호 폴더) |
| N5 | 상태 문구 빨강 #FF0000 은 어두운 배경에서 대비가 낮다 — 색은 `AuthManager` 코드가 정한다 | 원하면 후속 |

## 7. 스크린샷 (`Docs/Reviews/images/2026-10-14_LoginReference/`)

| 파일 | 내용 |
|---|---|
| `compare_reference_vs_login_1920.jpg` | 기준 그림(1080 으로 자름) / 최종 로그인 화면 |
| `login_1280x720.jpg`·`login_1600x900.jpg`·`login_1920x1080.jpg`·`login_2560x1440.jpg` | 최종, 해상도 넷 |
| `loginsound_1920x1080.jpg` | 소리 판 연 모습 |
| `register_1280x720.jpg`·`findid_1280x720.jpg`·`reset_1280x720.jpg` | 패널 셋 |
| `improve_focus_closeup.jpg` | 다듬기 확대(하이라이트는 이후 뺌) |
| `drafts_grid.jpg`·`guest_options.jpg` | 사용자 선택용 초안 |
| `play_login_fail_822x463.png`·`play_guest_opening_822x463.png` | Play 캡처(다듬기 전 화면 — 실패 문구, GUEST 오프닝) |
| `linebreak_before.png`·`linebreak_after.png` | 한글 줄바꿈 전·후 |

## 8. 정리 (지시서 7장)

- 257 S2·S3 세션 보관: 브레인(`[브레인] 발표 마감 (10-15 인계)`)에 요청 → **보관했다** 회신(사용자 승인, 확인 셋 통과)
- #500 **사용자 머지 `6b2df42`**(2026-10-15) → 메인 트리 `main`·`git pull --ff-only`(TMP Settings 의 `m_IsTextObjectScaleStatic` 잡음 줄은 `git restore` 로 버림, `Packages/*` MCP 줄만 남음) → 작업 보드 UNITY-257 **INTEGRATED**
- 지우기 직전 재확인: `git worktree list`(둘 다 detached `9ff5413`·`1d637a2`), `list_sessions`(그 폴더를 cwd 로 쓰는 세션은 모두 보관됨), 커밋 안 된 파일 0

| 대상 | 결과 |
|---|---|
| 워크트리 `sleepy-euclid-46b775`(257 S2)·`inspiring-elion-07bb17`(257 S3) | **삭제**(`git worktree remove`, 폴더까지 지워짐) |
| 원격 `feat/login-scene` | **삭제**(사용자 머지 때 남아 있어 `git push --delete`) |
| 로컬 `feat/login-scene`·`docs/integration-login-reference` | **삭제**(`git branch -d`, 모두 머지됨) |
| 로컬 `feat/unity-257-login-reference`·`docs/s3-login-reference` | 이미 없었다 |
| 로컬·원격 `design/lodging-practice-from-482` | **남김** — #496 사용자 머지 대기 |
| 이 세션 cwd `xenodochial-cohen-3c92c0`, 브레인 cwd(메인 트리), 열린 세션 cwd | 지우지 않음 |

## 문서 영향

- `Docs/202_interrogation.md:34` `LoginSceneLoader` 줄 — "이 프로젝트의 유일한 씬 로드" 가 낡았다(`GuestLogin` 도 `Main_Scene` 을 로드). 같은 표에 `GuestLogin`(게스트 버튼 `Login Panel/LoginCard/Btn_Guest`, `AuthToken` 삭제·`UserNickname = "GUEST"` ⚠3, 인스펙터 `button`·`nextSceneName`·`guestNickname`)·`PasswordRevealToggle`(눈 `Btn_RevealPassword`, 인스펙터 `target`·`button`·`icon`·`shownSprite`·`hiddenSprite`) 두 줄. `:36` `VolumeSlider` 의 "로그인 화면 배치는 보류(UNITY-257)" → 로그인 씬 `Canvas/VolumeControl`(오른쪽 위)
- `Docs/SUMMARY.md:68` 로그인 화면 줄 — 가죽 파우치 화면(1920×1080 기준, 16:9 네 해상도 같은 모습), 게스트로 바로 시작, 비밀번호 가림·눈 아이콘, 소리 버튼. `:21`·`:72` 은 그대로(로그인 → Main_Scene)
- `Docs/203_suspect_items.md:46` **L7 해소**(Canvas Scaler Scale With Screen Size 1920×1080, Match 0.5 — #500). `:14` `LoginSceneLoader.loginButton` 은 그대로 `Login Panel/LoginCard/loginButton`(부모만 `LoginCard` 로 바뀜). 로그인 씬 화면 구성(패널 셋 1배·가운데 앵커, 옛 라벨 TMP 끔, 비밀번호 칸 셋 Password)
- `Docs/Specs/Login_Reference.md` 3장 부품 "15장" → 14장(S2·S3 지적). 그리고 **사용자 결정으로 기준 그림과 달라진 것**(4장 표 — 금색 버튼 `로그인`, 게스트 어두운 판, `또는`, 아이디/비밀번호, 배경 어둡게, 링크 밑줄) — 정본 명세를 고칠지는 브레인
- `Docs/201_common.md` 7장 근처(TMP·폰트 주의) 또는 `Specs/Font_Atlas_Static.md`: **`TMP Settings` 의 Modern Hangul Line Breaking 을 켰다**(전역 — 한글은 띄어쓰기 단위로 줄바꿈). `Font_Atlas_Static.md:42` "TMP Settings 의 기본 폰트·폴백 목록은 바꾸지 않는다" 와는 다른 칸이라 충돌 없음
- `Docs/Planning/남은작업_2026-10-27.md:59~61` A-6 로그인 화면 — 통합 완료(#500 사용자 머지 후 `[x]`), 해상도 대응 끝. 대화창 F2(한글 줄바꿈)도 #500 으로 해소
- Jira: **UNITY-257**(+ 254 로그인 화면 부분) 완료 전이·한지호 티켓 댓글(Login.unity 다시 꾸밈, #482 → #496)은 브레인
