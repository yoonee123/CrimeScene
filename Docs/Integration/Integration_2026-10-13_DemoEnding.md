# 통합 지시: 시연 녹화 도구(UNITY-248) + 엔딩 영상(UNITY-249)

- 대상 브랜치: **`feat/unity-248-demo-tools`** (PR **#411**, 검증 head **`de0fcfd`**) · **`feat/unity-249-ending-video`** (PR **#408**, 검증 head **`7a85fa9`**) → 두 PR 머지 뒤 씬 배치는 **`feat/demo-ending-scene`**(이 세션이 `origin/main` 에서 만든다)
- 작성: `[브레인] 발표 마감 (10-13 인계)`, 2026-10-13
- 명세: `Docs/Specs/Demo_Skip.md`(6장 통합 확인)·`Docs/Specs/Ending_Video.md`(5장). S2 보고서: 각 PR 브랜치 `Docs/Reviews/2026-10-13_S2_DemoTools.md`(4장 통합 메모)·`2026-10-13_S2_EndingVideo.md`(6장). S3 보고서(main): `Docs/Reviews/2026-10-13_S3_DemoTools.md`(6장)·`2026-10-13_S3_EndingVideo.md`
- Jira **UNITY-248·249**. 작업 보드: 착수 때 둘 다 `INTEGRATION_READY`, 씬 PR 머지 뒤 둘 다 `INTEGRATED`
- 성격: **코드 PR 2개 머지 + EC2 서버 배포 + 씬 배치(에디터).** 메인 트리로 `cd` 해서 작업한다. 사용자가 메인 트리에서 에디터를 연다. UnityMCP 가 세션에 안 붙으면 8080/mcp 직접 호출, **인스턴스가 CrimeScene 인지 매번 확인**
- **착수 조건**: ① 둘 다 **VERIFIED** ② 원격 head 가 위 해시 ③ **메인 트리가 비어 있다** — 짐 보관소 소품·조명 통합(`feat/field-room-keep-props`, 세션 `[통합] 현장 짐 보관소 꾸미기·증거 6개 배치`)이 `main` 으로 돌아올 때까지 기다린다. 브레인이 알린다

## 0. 브레인 판단

- **미리보기 생략**: 248 은 발표 모드를 켤 때만 화면이 바뀌고, 249 는 엔딩 구역이 씬에 있어야 볼 수 있다. 사용자 확인은 4장 3층에서 한 번에 한다
- **엔딩 영상 코덱 HEVC(S3 249 F1) — 그대로 간다(사용자 결정 2026-10-13).** 이 PC 는 HEVC 확장이 있어 재생된다. 다른 PC 에서 발표 빌드를 돌릴 때만 H.264 로 바꾼다(체크리스트 A-8)
- **EC2 배포는 이번에 한다(`DEMO_MODE` 없이).** 마지막 배포 `675491f` 뒤 main 의 `Server/` 변경이 없어, 이번 배포 내용은 #411 의 데모 라우트 + 동작 불변 리팩터링뿐이다. 운영 동작은 같고(기존 110 테스트), 녹화 때는 `.env` 한 줄만 켜면 된다
- **엔딩 중 Tab 으로 수첩이 열리는 것(S3 249 F4)** — 이번 범위 밖. 브레인이 따로 작업으로 만든다

## 편집 허용 파일

- `Assets/Main/Main_Scene.unity` — **에디터로만**. `GameManager` 에 `DemoSkip` 부착, Ending 구역 루트 새로 만들기, `GameFlowManager.zones` 에 Ending 등록
- EC2 서버의 저장소 사본(`/home/ubuntu/CrimeScene`) — `git pull --ff-only` 와 `pm2 restart` 만. `.env` 는 **이번에 바꾸지 않는다**
- `Docs/Reviews/2026-10-13_Integration_DemoEnding.md` (보고서 — docs PR)

`.cs`·프리팹·팀원 폴더는 바꾸지 않는다. 씬 잡음은 hunk 단위로 뺀다.

**덧붙임 (2026-10-13, 짐 보관소 소품 통합 보고 6번 — 브레인 판단): CSF 재질 4개의 URP 버전 표시를 한 번 커밋한다.** `Assets/Assets/seo/Crime Scene Forensics/Models/Materials/` 의 `crime_tape_01.mat`·`handbag_01.mat`·`phone_01.mat`·`phone_02.mat` 은 Unity 가 가져올 때마다 재질 버전 표시 블록(`MonoBehaviour` … `version: 7`, 13줄)을 붙여 다시 저장한다. 메인 트리를 여는 통합마다 같은 잡음이 생기므로 **버전 표시만 담은 별도 커밋 하나**로 씬 PR 에 넣는다(커밋 `[Chore] CSF 재질 4개 URP 버전 표시`). 다른 줄이 바뀌어 있으면 넣지 않고 보고한다. 이 넷은 편집 허용 파일에 더한다(에디터가 만든 변경을 커밋만 한다 — 텍스트로 고치지 않는다).

## 1. 순서

1. `[통합]` 선언 → 착수 조건 셋 확인 → `python "$env:USERPROFILE\.claude\hooks\task_guard.py" set UNITY-248 INTEGRATION_READY --role integration`, 249 도 같게
2. 메인 트리 `main`·깨끗(`Packages/*` MCP 줄 제외) → `git pull --ff-only origin main`
3. 범위 확인: `git diff --stat origin/main...origin/feat/unity-248-demo-tools` 가 `DemoSkip.cs`(+.meta)·`Server/index.js`·`Server/test/demo.test.js`·`Server/test/helpers.js`·S2 보고서뿐, `...origin/feat/unity-249-ending-video` 가 `EndingPlayer.cs`(+.meta)·`Assets/Jeong/Videos/*`(+.meta)·S2 보고서뿐인지
4. **보관 요청 — 머지 전에**: 브레인에 "UNITY-248·249 S2·S3 세션 보관 요청" → 회신 받고 진행. `git worktree list` 로 두 브랜치를 잡은 워크트리가 없는지(S2 `keen-merkle-b78627`·`intelligent-herschel-2f9667` 가 잡고 있으면 G-wt 가 막는다)
5. 채팅에 검증 결과(S3 판정·해시, diff 범위) 보고 → **사용자가 이 세션 채팅에서 PR 마다 직접 승인** → `gh pr merge 411 --merge --delete-branch --admin`, `gh pr merge 408 --merge --delete-branch --admin`(숫자를 직접 적은 한 줄씩) → `git pull --ff-only origin main`
6. 2장 EC2 배포 → 3장 씬 → 4장 확인 → 5장 git

## 2. EC2 배포 (`206_server.md` 6장 절차 그대로)

`ssh crimescene-ec2`, 저장소 `/home/ubuntu/CrimeScene`(sparse `Server` 만). ssh 쓰기 명령이 분류기에 막히면 묶지 말고 한 줄씩. 그래도 막히면 우회하지 말고 문구를 보고한다.

1. `df -h /` → 저장소 밖 백업 `~/backup-2026-10-13-demo/`(`.env` + `Server/data/`)
2. 활성 심문 세션이 없는지(`/api/round` 등으로 확인)
3. `git pull --ff-only origin main` → `cd Server` → `npm ci`(lock 이 바뀌지 않았으면 생략 가능, 보고서에 적음) → `npm test` 전부 통과(123)
4. **사용자 승인** → `pm2 restart crime-server`
5. 확인: 기동 로그에 `[demo]` 가 **없다**, `/api/demo/end-round` 가 **404**, `/api/suspects`·`/api/inventory`·`/api/round` 정상, 로그인 한 번(사용자 또는 기존 확인 방식)
6. 보고서에 배포 커밋 해시·테스트 수·디스크·백업 경로

**녹화 때(나중, 이번 아님)**: `.env` 에 `DEMO_MODE=1` 한 줄 → `pm2 restart crime-server` → 로그 `[demo] 발표 모드 켜짐`. 끝나면 줄을 지우고 `pm2 restart` → `[demo]` 없음 + 404. **셸 환경변수(`--update-env`)로 켜지 않는다**(S3 248 F2 — pm2 가 기억해 `.env` 를 지워도 안 꺼질 수 있다)

## 3. 씬 배치

`git switch -c feat/demo-ending-scene` → 에디터 컴파일 에러 0 →

| 대상 | 할 일 |
|---|---|
| `GameManager` | `DemoSkip` 추가. 참조 연결 없음. **저장 값은 `demoMode` 끔·`showHint` 끔**. 서버 주소는 기본값(EC2) 그대로 |
| Ending 구역 | S2 249 보고서 6장 그대로: 루트(예 `Ending`, **꺼서 저장**) + `EndingPlayer` · 검은 배경 `Camera` + **`AudioListener`** · Overlay `Canvas` + 전체 화면 `RawImage`(→ `screen`) + `afterPanel`(꺼 둠, "다시 하기" `Button` → `restartButton`) · `successClip`/`failClip` 연결 |
| 다시 하기 버튼 | **`OnClick` 은 인스펙터에서 비워 둔다**(코드가 리스너를 붙인다, S3 249 F3) |
| `GameFlowManager.zones` | `Ending` 항목 추가: `roots` = [Ending 루트], `player` 비움 |

`startZone` 은 이번에 바꾸지 않는다(오프닝 출구는 UNITY-97 통합에서).

## 4. 확인

### 2층 (통합 혼자)

키 입력을 넣을 수 없으면 메서드·검증 메뉴로 하고 그렇게 적는다. 실서버 `/use` 금지. 심문·지목은 실서버 상태를 바꾸므로 **끝나면 다시 하기로 되돌린다**.

| # | 확인 | 기대 |
|---|---|---|
| 1 | `검증: Ending 으로 (정답)` / `(오답)` | 성공/실패 영상 전체 화면 → 끝나면 `afterPanel` |
| 2 | 재생 중 건너뛰기(Space·ESC·왼쪽 클릭 — 키를 못 넣으면 코드 경로만 확인) | 바로 `afterPanel` |
| 3 | `검증: Ending 으로 (지목 결과 그대로)`(지목 전) | 경고 한 줄, 영상 없이 `afterPanel` |
| 4 | 다시 하기 | `GameRestart` 초기화 → 씬 다시 불림 |
| 5 | `demoMode` 끔 상태 | F8~F11 무반응(코드 경로) |
| 6 | 콘솔 | 이번 작업 에러 0. 영상 가져오기 경고 2종은 알려진 것 |

### 3층 — 사용자에게 "이것만 봐 주세요" (빌드·창은 통합이 띄워 둔다)

로컬 서버를 `DEMO_MODE=1` 로 띄우고(로컬이면 `Server/.env` 또는 `DEMO_MODE=1 npm start`, **`.env` 를 커밋하지 않는다**), Play 중에만 `demoMode` 를 켜서(저장하지 않음) — 서버 주소는 `DemoSkip`·`RoundState`·`ChatManager` 셋을 같이 바꾼다(S3 248 F4, 저장하지 않음):
1. **녹화 키**: 1라운드 용의자 착석 → 질문 → **F10** → 질문 → **F8** → 다음 용의자 선택 가능 / **F9** → 쉬는 시간·국과수 / 2라운드 착석 → **F11** / **F9** → 지목. F10 이 에디터에서 안 먹으면(Windows 시스템 키, S3 248 F1) 그 자리에서 `DemoSkip` 키 값을 다른 키로 바꾸고 바꾼 값을 보고서에 적는다
2. **엔딩 영상**: 성공·실패 한 번씩 — 색·소리 맞춤이 괜찮은가(가져오기 경고 2종)
3. 끝나면 다시 하기로 서버 상태를 되돌리고 로컬 서버를 끈다

## 5. git

- 범위: `Assets/Main/Main_Scene.unity` 만(잡음 hunk 제외). `Packages/*`·`.vscode/`·`ProjectSettings/`·`Server/.env` 는 담지 않는다
- 커밋 `[Design] 녹화 도구 부착·엔딩 구역 씬 배치`, PR `--base main`, 본문 템플릿 형식. **PR 제목·브랜치에 작업 id 를 넣지 않는다**(두 코드 PR 은 이미 머지됨)
- **`Assets/Main/` 이 섞이므로 사용자가 에디터에서 확인하고 직접 머지한다**(`merge_deny`). 채팅에 범위를 보고하고 머지를 부탁한다
- 머지 뒤 `git switch main` → `git pull --ff-only origin main` → `task_guard.py set UNITY-248 INTEGRATED --role integration`, 249 도 같게

**차단**: 분류기가 "명령이 복잡해 워크트리 안에 머무는지 확인할 수 없다" 며 묶은 명령을 막으면 하나씩 나눠 실행은 된다. 그 밖의 차단은 우회하지 말고 멈춰서 정확한 문구를 보고한다.

## 6. 보고서

`Docs/Reviews/2026-10-13_Integration_DemoEnding.md` — 머지한 PR 번호·해시, EC2 배포(커밋·테스트·디스크·백업·404 확인), 3장 실제 구성, 4장 표, 사용자 답, 바꾼 키 값(있으면), 스크린샷 경로.

`## 문서 영향`(S2 보고서 끝 절 두 개를 그대로 확인해 적는다):
- `Docs/206_server.md` — `DEMO_MODE` 환경변수, 2-6 발표 모드 표, 에러 `ROUND_NOT_INTERROGATING`·**`INVALID_TENSION`**(명세에 없던 것), 공용 함수 한 줄, 6장 켜고 끄기 절차, 7장 L 배포 기록
- `Docs/202_interrogation.md` — `DemoSkip`·`EndingPlayer` 한 줄씩
- `Docs/SUMMARY.md`·`Docs/201_common.md` — Ending 구역 생김, 엔딩 영상

Jira 반영용: **UNITY-248·249** — 완료 전이는 브레인.

## 7. 정리 (지우기 직전에 `git worktree list` 브랜치·`list_sessions` 열린 세션·커밋 안 된 파일 재확인. 어긋나면 지우지 않고 보고. 손으로 지우지 않는다 — 실패하면 `~/.claude/tools/find_worktree_procs.ps1 -Path <폴더>` 목록을 붙여 사용자에게 수동 삭제 요청)

| 대상 | 조건 |
|---|---|
| `keen-merkle-b78627`(248 S2)·`serene-kowalevski-4acb01`(248 S3)·`intelligent-herschel-2f9667`(249 S2)·`sad-diffie-d5cebd`(249 S3), 그 로컬 브랜치(`feat/unity-248-demo-tools`·`feat/unity-249-ending-video`·`docs/s3-demo-tools`·`docs/s3-ending-video`·`claude/*`) | 세션 보관 뒤. 원격은 머지 때 또는 이미 삭제 |
| `docs-interrogation-room`(옛 브레인, 보관됨) | 바로 |
| 로컬 `feat/field-room-keep-props` | PR #422 가 사용자 머지된 뒤(`git branch -d`) — 짐 보관소 통합 세션이 남긴 것 |
| `gracious-allen-502d40`(짐 보관소 통합 세션 cwd) | 그 세션이 보관된 뒤(브레인 회신에) |
| 원격 `feat/demo-ending-scene` | 머지 때 삭제 |

**지우지 않는 것**: 이 세션의 cwd, `brain-presentation-1013`(브레인), 현장 묶음(UNITY-97·250·251·252)의 S2·S3 워크트리(`gracious-edison-dae55f`·`mystifying-wilbur-07a648`·`friendly-noether-b8e5d8` 등 — 다음 통합 몫).
