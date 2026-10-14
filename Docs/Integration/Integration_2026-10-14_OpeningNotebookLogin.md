# 통합 지시: 오프닝 전화(253)·수첩 필터(46)·로그인 화면과 볼륨(254)

- 대상 브랜치(코드 PR 셋 — 검증 head 는 각 S3 보고서에 적힌 값):
  - **`feat/unity-253-opening-phone`** PR **#433** (S2 head `ffdc736`) — `Assets/Yeonju/PhoneTrigger.cs`(**채연주 폴더 → 사용자 머지**)
  - **`feat/unity-46-notebook-filter`** PR **#435** (S2 head `f58d8e5`) — `Assets/Sleepyeon/SourceCode/RoomInventoryManager.cs`(**김서연 폴더 → 사용자 머지**)
  - **`feat/unity-254-volume`** PR **#434** (S2 head `b69c736`) — `Assets/Jeong/Scripts/VolumeSettings.cs`·`VolumeSlider.cs`(Claude 머지 — 사용자 승인)
  - → 셋 머지 뒤 씬·프리팹 배치는 **`feat/opening-login-scene`**(이 세션이 `origin/main` 에서 만든다)
- 작성: `[브레인] 발표 마감 (10-13 인계)`, 2026-10-14
- 명세: `Specs/Opening_Phone.md`(4장)·`Specs/Notebook_Acquired_Filter.md`(4장)·`Specs/Login_Volume.md`(5장, **기준 그림 `Specs/images/Login_Screen_Mockup.svg` — 이 그림과 같게**)
- S2 보고서(각 PR 브랜치): `Reviews/2026-10-13_S2_OpeningPhone.md`·`S2_NotebookAcquiredFilter.md`·`S2_LoginVolume.md`(통합 메모 장). S3 보고서(main): `Reviews/2026-10-14_S3_OpeningPhone.md`·`S3_NotebookAcquiredFilter.md`·`S3_LoginVolume.md`
- Jira **UNITY-253·46·254**. 작업 보드: 착수 때 셋 다 `INTEGRATION_READY`, 씬 PR 머지 뒤 셋 다 `INTEGRATED`
- 성격: 코드 PR 셋 머지 + 사무실 프리팹·로그인 씬·메인 씬 배치(에디터) + Play 확인 + 사용자 확인. 메인 트리에서, UnityMCP 인스턴스가 **CrimeScene** 인지 매번 확인
- **착수 조건**: ① 셋 다 **VERIFIED** ② 원격 head 가 S3 보고서 값 ③ **메인 트리가 비어 있다** — 현장 묶음 통합(씬 PR #445)이 머지되고 main 으로 돌아온 뒤 ④ **현장 묶음 통합이 머지돼 사무실 문에 `ZoneDoor`(`FieldExitDoor`, `startLocked = false`)가 있다**(오프닝 전화의 문 열림 신호를 잇는 곳). 브레인이 알린다
- **순서 변경 (2026-10-14 브레인)**: 처음엔 심사 사무실 통합 뒤였으나 **이 통합을 먼저** 한다 — 현장 묶음 3층에서 사용자가 "전화 받은 뒤 텍스트가 없어 흐름이 끊긴다", "시작 독백이 너무 길다" 고 했고, 둘 다 이 통합의 사무실 프리팹 작업으로 풀린다. 심사 사무실(`Field.prefab`)과는 파일이 겹치지 않는다

## 0. 브레인 판단

- 세 작업 모두 **미리보기 생략** — 사용자 확인은 4장 3층에서 한 번에
- 팀원 폴더 PR 둘(#433·#435)은 **사용자가 에디터에서 확인하고 직접 머지**한다(바인딩 4절). 이 세션은 범위·검증 결과를 채팅에 보고하고 머지를 부탁한다. #434 는 사용자 채팅 승인 뒤 이 세션이 머지
- 머지 뒤 브레인이 팀원 티켓에 "왜·어디를·무엇을" 을 남긴다(3-1 절차) — 이 세션은 머지 커밋 해시만 보고하면 된다

## 편집 허용 파일

- `Assets/Main/Office Room.prefab` — 에디터로만. `PhoneTrigger` 연결, 사무실 문 `ZoneDoor.startLocked`, 오프닝 독백(줄·속도)
- `Assets/Jiho/Login.unity` — 에디터로만(한지호 폴더 — 바인딩 3-1, 사용자 알림 완료). 시안대로 다시 꾸미기
- `Assets/Main/Main_Scene.unity` — 에디터로만. 쉬는 시간 화면(`RoundUI/BreakPanel`)에 소리 버튼·판
- `Docs/Reviews/2026-10-14_Integration_OpeningNotebookLogin.md` (보고서 — docs PR)

`.cs`·`Server/` 는 바꾸지 않는다. 씬 잡음은 hunk 단위로 뺀다.

## 1. 순서

1. `[통합]` 선언 → 착수 조건 넷 → 셋 다 `task_guard.py set <id> INTEGRATION_READY --role integration`
2. 메인 트리 `main`·깨끗(MCP 줄 제외) → `git pull --ff-only origin main`
3. 범위 확인: 각 PR 의 `git diff --stat origin/main...origin/<브랜치>` 가 위 파일(+`.meta`)·S2 보고서뿐인지
4. **보관 요청 — 머지 전에**: 브레인에 "UNITY-253·46·254 S2·S3 세션 보관 요청" → 회신 받고 진행. `git worktree list` 로 세 브랜치를 잡은 워크트리가 없는지
5. 채팅에 검증 결과 보고 → **#434 는 사용자 채팅 승인 뒤** `gh pr merge 434 --merge --delete-branch --admin` / **#433·#435 는 사용자가 직접 머지**(머지됐다는 답을 받고 진행) → `git pull --ff-only origin main`
6. `git switch -c feat/opening-login-scene` → 에디터 컴파일 에러 0 → 2장 → 3장 → 4장 → 5장

## 2. 배치

### 2-1. 오프닝 (`Office Room.prefab`) — 명세 `Opening_Phone.md` 4장
- `PhoneTrigger.acceptAudioSource` ← `INTERACTION/Phone_System/Accept_Audio`
- `PhoneTrigger.onCallFinished` → 사무실 문 `ZoneDoor.Unlock`, 그 `ZoneDoor.startLocked = true`
- 사무실 문 오브젝트가 `Office Room` 이 켜질 때 **함께 켜져 있는지** 확인(S2 253 통합 메모 — 꺼져 있다 나중에 켜지면 `Unlock` 이 `Awake` 보다 먼저 불릴 수 있다)
- **오프닝 독백 줄이기**(사용자 선택 2026-10-14 — "4줄 + 속도 0.05", 약 35초 → 12초): `OpeningSequence.monologueLines` 를 아래 4줄로, `typingSpeed` 0.1 → **0.05**. 문구는 현장 묶음 통합의 제안이라 **3층에서 사용자에게 확인**(⚠). "용의자 4명"·마지막 지시 줄은 반장 통화(253)가 대신한다
  1. `2026년. 범죄는 점점 더 치밀해졌다.`
  2. `당신은 강력 범죄 수사팀의 신입 수사관이다.`
  3. `오늘도 평범한 하루가
시작될 것이라 생각했다.`
  4. `하지만... 전화 한 통이
모든 것을 바꾸게 된다.`
- 줄 사이 대기 1.5초는 코드 상수(채연주 `OpeningSequence.cs`)라 이번엔 그대로
- 안내 문구의 키가 E 로 보이는지(`PhoneTrigger` 가 만든다)

### 2-2. 수첩 — 코드만, 씬 연결 없음

### 2-3. 로그인 화면 (`Login.unity`) — 명세 `Login_Volume.md` 5장, S2 254 통합 메모(시안 1920×1080 환산 배치 값)
- Canvas Scaler → Scale With Screen Size 1920 × 1080, Match 0.5
- 시안대로: 배경(어두운 그라데이션 — 단색 두 장 겹치기로 충분), 폴리스 라인 두 줄(노란 띠 + 검은 글자, 회전), 제목 `CRIME`/`SCENE`(빨강) + 부제 두 줄, 오른쪽 로그인 카드(제목·안내·입력칸 둘·로그인 버튼·링크 둘·상태 문구), 오른쪽 위 소리 버튼 + 판(`VolumeSlider` — **늘 켜진 부모에 붙이고 판 오브젝트에 붙이지 않는다**, 판 배경 `Image` 의 Raycast Target 켬, 인스펙터 OnClick·OnValueChanged 칸은 비움)
- **기존 오브젝트를 지우지 말고 옮기고 꾸민다** — `AuthManager` 의 직렬화 참조(입력칸·버튼·패널·`statusText`)와 `LoginSceneLoader.loginButton` 이 그대로 이어져 있어야 한다. 회원가입·계정 찾기 패널도 같은 카드 모양·같은 자리
- 폰트 `PRETENDARD-BLACK SDF`(Static) — 아틀라스에 없는 기호가 네모로 나오면 다른 기호로

### 2-4. 쉬는 시간 화면 (`Main_Scene` `RoundUI/BreakPanel`)
- 오른쪽 위에 같은 소리 버튼 + 판(`VolumeSlider`) — 다른 버튼·감정 목록과 겹치지 않게

## 3. 2층 확인 (통합 혼자)

키를 넣을 수 없으면 메서드로 하고 그렇게 적는다. 실서버 획득·심문은 끝나면 다시 하기로 되돌린다. 실서버 `/use` 금지.

| # | 확인 | 기대 |
|---|---|---|
| 1 | 오프닝: 독백 4번째 줄 | "용의자는 5명" |
| 2 | 벨 | 받을 때까지 계속 울림(1분 이상) |
| 3 | 받기 전 사무실 문 | `현장으로 출발 [E]` 안 뜸(잠김) |
| 4 | 전화기 앞 E | 벨 멈춤·수신음·대사 4줄(2.5초씩)·문 안내 → 문 `현장으로 출발 [E]` → 현장 |
| 5 | 수첩 — 다시 하기 직후 | 방 탭마다 빈칸만 |
| 6 | 수첩 — 증거 하나 주움 | 그 증거만, 열린 탭 유지, 수첩을 닫은 채 주울 때 탭 넘김 소리 없음 |
| 7 | 수첩 — 쉬는 시간 감정 뒤 | 상세 설명이 2라운드 설명으로 |
| 8 | 로그인 화면 | 시안과 같다 — 1920×1080·1280×720 두 크기 스크린샷 |
| 9 | 로그인 동작 | 성공 → 메인 씬, 실패 → 상태 문구, 회원가입·계정 찾기 오가기 정상 |
| 10 | 볼륨 | 50% → 메인 씬 소리 작아짐, 다시 실행해도 50%, 쉬는 시간 슬라이더도 같은 값, 판 밖 클릭 닫힘 |
| 11 | 콘솔 | 이번 작업 에러 0 |

스크린샷은 `Docs/Reviews/images/2026-10-14_OpeningNotebookLogin/` 에.

## 4. 3층 — 사용자에게 "이것만 봐 주세요"

1. **오프닝 전체** — 독백 4줄 문구·속도, 통화 대사 4줄·속도(2.5초)가 괜찮은가, 전화 → 문 → 현장 흐름이 끊기지 않는가(⚠ 제안값)
2. **로그인 화면** — 시안 느낌이 나는가
3. (선택) 볼륨 슬라이더 감

값·문구는 그 자리에서 인스펙터로 고치고 "사용자 확정값" 표에 적는다.

## 5. git

- 범위: `Office Room.prefab`·`Login.unity`·`Main_Scene.unity`(잡음 hunk 제외). `Packages/*`·`.vscode/`·`ProjectSettings/` 는 담지 않는다
- 커밋 `[Design] 오프닝 전화 연결·로그인 화면 새 디자인·소리 버튼`, PR `--base main`. **PR 제목·브랜치에 작업 id 를 넣지 않는다**
- `Assets/Main/`·`Assets/Jiho/` 가 섞이므로 **사용자 직접 머지**
- 머지 뒤 `git switch main` → `git pull --ff-only origin main` → 셋 다 `task_guard.py set <id> INTEGRATED --role integration`

**차단**: 우회하지 말고 멈춰서 정확한 문구를 보고한다.

## 6. 보고서

`Docs/Reviews/2026-10-14_Integration_OpeningNotebookLogin.md` — 머지한 PR 번호·해시, 2장 실제 배치, 3장 표, 사용자 답·확정값, 스크린샷 경로.

`## 문서 영향`(S2 보고서 끝 절을 확인해 적는다):
- `100_game_design.md` 조작 표(M 전화 받기 → E), `205_audio_sequence.md` 2장(⚠ 셋 해소)·1장(`PhoneTrigger`)·4장 L1(BOM 이중은 이미 사실이 아님)
- `204_rooms_notebook.md`(1장 표·`:27` 해소), `Specs/Evidence_Acquisition.md` 170~171, `Specs/Field_Structure.md`(UNITY-46 해소), `SUMMARY.md`
- `203_suspect_items.md` L7(Canvas Scaler 해소), `202_interrogation.md` 스크립트 표(`VolumeSettings`·`VolumeSlider`)
- `Planning/남은작업_2026-10-27.md`

Jira 반영용: **UNITY-253·46·254** — 완료 전이·팀원 티켓 댓글은 브레인.

## 7. 정리 (지우기 직전에 `git worktree list` 브랜치·`list_sessions` 열린 세션·커밋 안 된 파일 재확인. 어긋나면 지우지 않고 보고. 손으로 지우지 않는다 — 실패하면 `~/.claude/tools/find_worktree_procs.ps1 -Path <폴더>` 목록을 붙여 사용자에게 수동 삭제 요청)

| 대상 | 조건 |
|---|---|
| 253·46·254 의 S2·S3 워크트리(이름은 브레인 보관 회신에), 그 로컬 브랜치 | 세션 보관 뒤 |
| 원격 `feat/opening-login-scene` | 머지 때 삭제 |

**지우지 않는 것**: 이 세션의 cwd, `brain-presentation-1013`(브레인), 아직 열린 다른 세션의 cwd.
