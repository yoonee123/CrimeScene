# 통합 보고: 시연 녹화 도구(UNITY-248) + 엔딩 영상(UNITY-249)

- 입력: `Docs/Integration/Integration_2026-10-13_DemoEnding.md` (PR #419, 덧붙임 #429)
- 세션: `[통합] 녹화 도구·엔딩 영상 (UNITY-248·249)`, 2026-10-13 ~ 14
- 대상 브랜치: `feat/unity-248-demo-tools`(PR #411, `de0fcfd`) · `feat/unity-249-ending-video`(PR #408, `7a85fa9`) → 씬 `feat/demo-ending-scene`(PR **#437**)
- Jira **UNITY-248·249**. 작업 보드: 착수 때 둘 다 `INTEGRATION_READY`. `INTEGRATED` 는 씬 PR #437 사용자 머지 뒤

## 1. 결과 요약

- 코드 PR 두 개를 사용자 승인 뒤 머지했다: **#411 → `552da05`**, **#408 → `d559088`**
- EC2 를 `675491f → d559088` 로 배포했다. 발표 모드는 꺼진 채이고 데모 라우트는 404, 테스트 123/123
- 씬: `GameManager` 에 `DemoSkip` 부착, Ending 구역을 새로 만들어 `GameFlowManager.zones` 에 등록했다. **PR #437 은 `Assets/Main/` 이 섞여 사용자 직접 머지 대기**다. CSF 재질 4개 버전 표시 커밋도 같은 PR 에 있다
- 2층 확인 6항목 통과. 3층은 엔딩 영상(성공·실패·끝난 뒤 화면)을 사용자가 보고 **"다 괜찮음"**. **녹화 키(F8~F11) 확인은 사용자 결정으로 녹화 리허설 때로 미뤘다**(5-3)

## 2. 코드 PR 머지

| PR | S3 판정·검증 head | 범위 (`git diff --stat origin/main...`) | 머지 |
|---|---|---|---|
| #411 UNITY-248 | 통과, `de0fcfd`(원격 head 같음) | `DemoSkip.cs`(+.meta)·`Server/index.js`·`Server/test/demo.test.js`·`Server/test/helpers.js`·S2 보고서, 6 files +1039 −33 | `552da05` |
| #408 UNITY-249 | 통과, `7a85fa9`(원격 head 같음) | `EndingPlayer.cs`(+.meta)·`Assets/Jeong/Videos.meta`·`Ending_Success.mp4`·`Ending_Fail.mp4`(+.meta)·S2 보고서, 8 files +430 | `d559088` |

- 보관: 머지 전에 브레인에 S2·S3 네 세션 보관을 요청했고 **"보관했다"** 회신을 받았다. 네 워크트리가 detached 로 브랜치를 놓았다. 머지 직전 `git worktree list` 로 두 브랜치를 잡은 워크트리가 없는 것을 다시 확인했다
- 승인: 사용자가 이 세션 채팅에서 "머지"라고 답했다(두 PR 을 함께 물은 질문에 대한 답). 명령은 `gh pr merge 411 …`·`gh pr merge 408 … --merge --delete-branch --admin` 한 줄씩
- 메인 트리 `git pull --ff-only` → `d559088`, 에디터 강제 새로고침 뒤 컴파일 에러 0(`DemoSkip`·`EndingPlayer` 가 `Assembly-CSharp` 에 있음)

## 3. EC2 배포 (`206_server.md` 6장 절차)

| 단계 | 결과 |
|---|---|
| 디스크(전) | `6.8G` 중 4.8G 사용, 여유 1.9G, **72%** |
| 백업 | `~/backup-2026-10-13-demo/`(`.env` + `data/` — `interrogation_state.json`·`suspects.js`) |
| 활성 심문 | 없음 — `/api/round` 1라운드·질문 40 남음·잠금 없음·지목 안 함, 상태 파일 5명 모두 `history` 빈 값 |
| `git pull --ff-only origin main` | `675491f → d559088`. 작업 트리는 sparse 그대로(`Server` 만, `Assets/` 없음), `Server/` 변경 3개(`index.js`·`test/demo.test.js`·`test/helpers.js`), `.env`·`data/` 그대로 |
| `npm ci` | **생략** — `package-lock.json` 변경 없음 |
| `npm test` | **123 / 123 통과** |
| `DEMO_MODE` | `.env` 0줄, `pm2 env` 0줄(셸 환경에서도 안 켜짐) |
| `pm2 restart crime-server` | **사용자 승인("재시작해") 뒤** 실행, online |
| 기동 로그 | `injected env (7) from .env`, 구동 완료, **`[demo]` 없음** |
| 데모 라우트 | `POST /api/demo/finish-suspect`·`end-round`·`tension` 셋 다 **404**(Express 기본 "Cannot POST") |
| 기존 API | `/api/suspects` 200(5명), `/api/inventory` 200(25개, 획득 0), `/api/round` 정상(초기값 그대로) |
| 로그인 | 실제 계정 로그인은 하지 않았다. 없는 아이디로 `POST /api/auth/login` → **401 "존재하지 않는 아이디입니다."**(DB `users` 조회까지 정상) |
| 디스크(후) | 5.6G 사용, 여유 **1.2G, 83%** — 아래 주의 |

**디스크 주의(브레인 판단 요청).** pull 한 번에 약 0.8G 가 늘었다. sparse-checkout 은 작업 트리만 줄이고 **`.git` 은 main 의 모든 객체(seo 에셋 포함)를 받는다.** 지난 배포(10-07) 뒤 main 에 들어온 에셋이 그대로 쌓였다. 이대로면 다음 몇 번의 배포로 다시 가득 찬다(2026-09-17 98% 사례). 부분 클론(`--filter=blob:none`) 전환이나 `git gc` 같은 대책이 필요하다 — 이번 범위가 아니라 손대지 않았다.

## 4. 씬 구성 (`Assets/Main/Main_Scene.unity`, 에디터 UnityMCP)

| 대상 | 실제 구성 |
|---|---|
| `GameManager` | `DemoSkip` 추가. `demoMode` 끔·`showHint` 끔, 키 F8/F9/F10/F11, `highTension` 85·`panicTension` 100(기본값), 서버 주소 기본값 `http://15.165.65.99:3000` |
| `Ending`(루트, **꺼서 저장**) | `EndingPlayer` + `VideoPlayer`(playOnAwake 끔, RenderTexture 모드) + `AudioSource`(playOnAwake 끔). `videoPlayer`·`screen`·`successClip`(`Ending_Success`)·`failClip`(`Ending_Fail`)·`afterPanel`·`restartButton` 연결, `allowSkip` 켬(기본) |
| `Ending/EndingCamera` | Clear Flags Solid Color 검정, Culling Mask 없음(그릴 것 없음), **`AudioListener`**, 태그 없음 |
| `Ending/EndingCanvas` | Screen Space Overlay, **정렬 순서 100**, `CanvasScaler` 1920×1080·0.5, `GraphicRaycaster`. 엔딩 동안에도 켜져 있는 상시 UI(`RoundUI` 20·`Noteebook_Canvas` 10·`InterUI` 0)보다 위에 그리려고 100 으로 했다 |
| `…/Screen` | 전체 화면 `RawImage`(흰색) → `screen` |
| `…/AfterPanel`(꺼 둠) | 전체 화면 `Image` 검정 알파 0.6 + 가운데 `RestartButton`(280×72, 색 0.22/0.22/0.26, Pretendard Black SDF 28 흰 글자 "다시 하기" — `RoundUI` 버튼과 같은 모양). **`OnClick` 영속 리스너 0**(S3 249 F3) |
| `GameFlowManager.zones` | `[3] Ending` 추가: `roots` = [`Ending`], `player` 비움. `startZone` 은 Interrogation 그대로 |

명세에 끝난 뒤 화면 모양이 없어 "반투명 검정 막 + 가운데 버튼"으로 만들었고, 3층에서 사용자가 괜찮다고 했다.

## 5. 확인

### 5-1. 2층 (통합 혼자, Play, 인스턴스 CrimeScene)

키 입력을 넣을 수 없어 검증 메뉴 메서드와 코드 경로로 했다.

| # | 확인 | 결과 |
|---|---|---|
| 1 | `검증: Ending 으로 (정답)` / `(오답)` | **통과.** 성공은 `Ending_Success`(31.0초, 1920×1080, 소리 AudioSource), 실패는 `Ending_Fail` 을 고른다. Ending 구역에서 켜진 카메라는 `EndingCamera` 하나, 리스너도 그것 하나, 커서 풀림. 끝(`loopPointReached` 경로) → `afterPanel` 켜짐(`demoending_1_success_after.png`) |
| 2 | 재생 중 건너뛰기 | **통과(코드 경로).** `Finish()` → `IsPlaying` false·영상 멈춤·`afterPanel`. `Update` 는 `IsPlaying && allowSkip` 일 때 Space·ESC·왼쪽 클릭으로 `Finish()`(`EndingPlayer.cs:115~121`) |
| 3 | `검증: Ending 으로 (지목 결과 그대로)`(지목 전) | **통과.** 경고 `[EndingPlayer] 지목 결과가 없어 영상을 재생하지 않습니다.` 한 줄, `screen` 꺼짐, `afterPanel` 켜짐(`demoending_3_no_accuse.png`) |
| 4 | 다시 하기 | **통과.** 버튼 `onClick` → `GameRestart` 용의자 초기화 5/5 → 증거 목록 비움 → 씬 다시 불림(씬 핸들 바뀜) → Interrogation, 지목 결과 null. EC2 상태는 원래 초기값이라 바뀐 것 없음 |
| 5 | `demoMode` 끔 | **통과(코드 경로).** `DemoSkip.Update` 첫 줄 `if (!demoMode) return;`(`DemoSkip.cs:109`), Play 중 값 `demoMode=False`·`showHint=False` |
| 6 | 콘솔 | **에러 0.** 경고는 영상 가져오기 2종(첫 프레임 0.08초·색 정보 없음, 알려진 것), 3번의 기대 경고, 이번 작업과 무관한 기존 아이콘 경고(`autopsy_report`·`phone_forensics`)뿐 |

**에디터를 뒤에 두면 `VideoPlayer` 가 일시정지된다.** `Application.runInBackground = true` 로 게임 루프는 돌아도, 에디터가 포커스를 잃으면 `isPrepared` 뒤 `isPaused=True`·frame −1 로 멈춰 있었다(`Play()` 를 다시 불러도 같음). 사용자가 에디터를 앞으로 띄우자 정상 재생됐다(5-2). 코드 결함이 아니고 에디터 포커스 동작이다. 빌드에서는 해당 없다.

### 5-2. 3층 (사용자)

에디터 Play 에서 성공 영상 → 끝나고 3초 뒤 실패 영상이 자동으로 이어지게 걸어 두고, 사용자가 에디터를 앞으로 띄워 봤다. 기록: 성공 최대 재생 30.8초, 실패 37.5초(둘 다 끝까지), 콘솔 에러 0.

| 질문 | 답 |
|---|---|
| 성공·실패 영상의 색·소리(가져오기 경고 2종) | **"다 괜찮음"** |
| 끝난 뒤 화면(반투명 막 + "다시 하기") | **"다 괜찮음"** |

### 5-3. 녹화 키(F8~F11) — 녹화 리허설로 미룸 (사용자 결정)

지시서는 로컬 서버를 `DEMO_MODE=1` 로 띄워 확인하게 했으나, **이 PC 에서는 로컬 서버가 RDS 에 붙지 못했다**(`/api/suspects` 500, 서버 로그 `Error: connect ETIMEDOUT`). 감정 대상 조회가 DB 를 거치므로 F8·F9 도 500 이 된다(S2 248 판단 11). 서버는 DB 포트를 환경변수로 받지 않고(`DB_HOST` 만), 이 PC 의 3306 포트는 이미 다른 프로그램이 쓰고 있어 SSH 터널도 간단하지 않았다.

사용자에게 셋(녹화 리허설로 미룸 / EC2 를 잠깐 발표 모드로 / SSH 터널)을 물었고 **"녹화 리허설 때로 미룸"** 을 골랐다. 그래서 **F10 이 에디터에서 잡히는지(S3 248 F1)와 F8~F11 동작은 아직 확인되지 않았다.** 바꾼 키 값은 없다.

녹화 때 알아 둘 것:
- 녹화는 **EC2 를 발표 모드로**(`.env` 에 `DEMO_MODE=1` → `pm2 restart`) 해야 한다. 로컬 서버로는 DB 가 안 붙는다
- 로컬 서버로 녹화한다면 바꿔야 할 주소는 지시서의 셋(`DemoSkip`·`RoundState`·`ChatManager`)만이 아니다. 같은 EC2 주소를 직렬화한 것이 `GameRestart`·`RoundBreakPanel`(지목)·`EvidenceState`·`SuspectSelectRoundGate`·`SuspectNotebookTab`·`ItemSlotAcquiredFilter` 에, 코드 상수로 한지호 `SuspectManager`·`ItemInventoryManager`·`AuthManager`, 김서연 `RoomInventoryManager` 에 있다. EC2 로 녹화하면 바꿀 것이 없다
- 녹화 첫 회차에 F10 한 번 → `[DemoSkip]` 로그가 안 찍히면 인스펙터 `highTensionKey` 만 바꾼다(S3 248 F1)

## 6. 스크린샷 (메인 트리 `Temp/Shots/`, git 밖)

- `demoending_1_success_after.png` — 정답 → 끝난 뒤 화면(영상이 에디터 포커스로 멈춰 있어 배경은 검정)
- `demoending_3_no_accuse.png` — 지목 없음 → 영상 없이 `afterPanel`

## 7. git

- 브랜치 `feat/demo-ending-scene`(origin/main `d559088` 에서), PR **#437** `[Design] 녹화 도구 부착·엔딩 구역 씬 배치`
  - `a3fff70` `[Chore] CSF 재질 4개 URP 버전 표시` — `crime_tape_01`·`handbag_01`·`phone_01`·`phone_02.mat` 각 +13(버전 표시 블록만, 다른 줄 변경 없음 확인). 에디터가 만든 변경을 그대로 커밋
  - `b10a9c8` `[Design] 녹화 도구 부착·엔딩 구역 씬 배치` — `Main_Scene.unity` +813 −0
- **씬 잡음 제외.** 저장된 씬에는 내 변경 말고도 잡음이 있었다: 다른 스크립트에 새로 생긴 필드의 기본값(`hideWhileIdle` 5곳·`maxFallSpeed`/`fallResetDepth` 2곳), TMP(`m_TextStyleHashCode`·`rgba`·캔버스 `m_AdditionalShaderChannelsFlag`)·스크롤바(`m_Value`·`m_Size`) 값, `InterragationRoom` 프리팹 인스턴스 조명 3개에 URP 가 붙인 `UniversalAdditionalLightData`. 줄 diff 가 새 오브젝트 삽입 자리에서 어긋나 hunk 고르기 대신 **오브젝트(fileID) 단위로** HEAD 씬에 내 변경(새 오브젝트 32개, `GameManager`·`GameFlowManager`·`SceneRoots` 3개)만 얹은 정리본을 만들고, 그 패치를 `git apply --cached` 로 인덱스에만 올렸다(인덱스 blob 해시 = 정리본 해시). 작업 트리의 씬 파일은 텍스트로 고치지 않았다 — 잡음은 작업 트리에만 남아 있다
- `Packages/*`(MCP 줄)·`.vscode/`·`ProjectSettings/`·`Server/.env` 는 담지 않았다
- **머지: `Assets/Main/` 이 섞여 사용자 직접 머지 대기.** 머지 뒤 통합이 메인 트리를 `main` 으로 되돌리고 `UNITY-248·249 INTEGRATED`

**차단 기록(우회하지 않음)**
- 메인 트리 `Server/.env` 존재 확인(`Test-Path`)이 막혔다: "test-path targeting '…\Server\.env' was blocked". 내용을 보지 않고 로컬 서버를 띄웠다(서버가 `.env` 를 스스로 읽음)
- scratchpad 로 `.unity` 확장자 사본을 리다이렉트하는 명령이 deny 에 막혔다: "Output redirection to '…/scene_index.unity' was blocked by a deny rule". 그 전에 비교용 사본 3개(`scene_old`·`scene_new`·`scene_clean.unity`, scratchpad)는 `cd … &&` 로 묶은 명령·`cp`·Python 쓰기로 만들어졌는데 막히지 않았다 — 프로젝트 씬이 아니라 scratchpad 사본이지만 같은 deny 의 구멍으로 보여 적어 둔다. 막힌 뒤로는 파일을 쓰지 않고 해시 비교(`git hash-object`)로 확인했다
- 로컬 브랜치 삭제·워크트리 제거가 auto 분류기에 막혔다(8장)
- 로컬 서버를 한 번 띄워 메인 트리에 `Server/data/interrogation_state.json`(git 무시 파일, 초기값)이 새로 생겼다

## 문서 영향

S2 보고서 두 개의 끝 절을 확인해 옮긴다.

- `Docs/206_server.md`
  - 머리말 환경변수: **`DEMO_MODE`**(선택, `1` 이면 발표 모드 라우트 등록 — 녹화 때만, EC2 `.env` 에는 녹화 동안만)
  - 2장에 **2-6 발표 모드 `/api/demo/*`** 표: `POST /api/demo/finish-suspect {suspect_id}`·`POST /api/demo/end-round`·`POST /api/demo/tension {suspect_id, tension}`. 꺼져 있으면 404. 대화·누설 기록·`sessions_used` 는 건드리지 않는다
  - 2-5 에러 표: `ROUND_NOT_INTERROGATING`(409, 심문 단계가 아닐 때 발표 모드 라우트)·**`INVALID_TENSION`**(400, `tension` 이 숫자가 아님 — 명세에 없던 것)
  - 2-2 처리 순서 6번: R2·R10·R3·감정이 `exhaustSuspect`·`endRoundIfExhausted`·`afterRoundTransition` 공용 함수로 묶였다(발표 모드와 공유) 한 줄
  - 6장: `DEMO_MODE=1 npm start` 와 EC2 에서 켜고 끄는 절차(`.env` 한 줄 → `pm2 restart` → `[demo] 발표 모드 켜짐` / 지우고 `pm2 restart` → `[demo]` 없음 + 404. 셸 환경변수 `--update-env` 로 켜지 않는다). **이 PC 에서는 로컬 서버가 RDS 에 붙지 않는다(ETIMEDOUT) — 녹화는 EC2 로**
  - 7장 L 배포 기록: `675491f → d559088`(2026-10-14, UNITY-248 발표 모드 라우트 — 꺼진 채 배포, PR #411·#408, 백업 `~/backup-2026-10-13-demo/`, 123/123, `npm ci` 생략(lock 불변), 디스크 72 → 83%)
  - 7장 C: "엔딩 구역이 씬에 없어 `RequestEnding` 은 경고만" → 엔딩 구역·영상 연결됨(UNITY-249)
  - 7장 I(디스크): sparse 라도 `.git` 이 main 의 모든 객체를 받아 pull 마다 는다(이번 +0.8G, 83%) — 3장 주의
- `Docs/202_interrogation.md` — `Assets/Jeong` 스크립트 표에 두 줄: `DemoSkip`(GameManager, 발표 모드 F8 용의자 끝·F9 단계 끝·F10 긴장 85·F11 100, `demoMode` 켤 때만, `Specs/Demo_Skip.md`) · `EndingPlayer`(Ending 구역, 지목 결과로 성공/실패 영상, 끝나거나 Space·ESC·클릭으로 건너뛰면 다시 하기, 소리는 `AudioSource` → `EndingCamera` 의 `AudioListener`, `Specs/Ending_Video.md`)
- `Docs/SUMMARY.md`
  - 게임 흐름 관리자 행: 구역 **4개**(Interrogation·Opening·Field·Ending — 지금 문서는 "구역 2개, Field·Ending 구역 없음")
  - 체포 행: "엔딩 구역·영상 없음" → 지목 → `RequestEnding` → `EndingPlayer` 가 영상 재생(UNITY-249)
  - 엔딩 행: "재생 화면 UNITY-205" → `EndingPlayer`(UNITY-249) 로 재생, 끝나면 다시 하기
  - 녹화 도구 `DemoSkip`(UNITY-248) 한 줄
- `Docs/201_common.md` 통합 씬 구성: "Ending 구역과 `ZoneTriggerVolume` 은 아직 없다" → Ending 구역 있음(`Ending` 루트 꺼서 저장, `EndingCamera`+`AudioListener`, `EndingCanvas` 정렬 100). `ZoneTriggerVolume` 은 그대로
- `Docs/Planning/남은작업_2026-10-27.md` — UNITY-248·249 상태(녹화 키 확인은 녹화 리허설로)

Jira 반영용: **UNITY-248·249** — 완료 전이는 브레인.

## 8. 정리

지우기 직전에 `git worktree list`·`list_sessions`·커밋 안 된 파일을 다시 확인했다.

| 대상 | 결과 |
|---|---|
| `keen-merkle-b78627`(248 S2) | 워크트리 목록에 이미 없음 |
| `serene-kowalevski-4acb01`(248 S3)·`sad-diffie-d5cebd`(249 S3)·`intelligent-herschel-2f9667`(249 S2)·`gracious-allen-502d40`(짐 보관소 통합) | **지우지 않음** — 앱이 새 세션에 다시 배정했다(각각 `[S2] UNITY-254 전체 볼륨 설정`, `[통합] 현장 묶음`, `[S2] 오프닝 전화 연출 (UNITY-253)`, `[S2] 수첩 필터 (UNITY-46)` 의 cwd) |
| 로컬 `feat/unity-248-demo-tools`·`feat/unity-249-ending-video`·`feat/field-room-keep-props` | 이미 없음(머지 때 삭제됨). PR #422 는 사용자가 머지함 |
| 로컬 `docs/s3-demo-tools`·`docs/s3-ending-video`·`claude/keen-merkle-b78627`·`claude/intelligent-herschel-2f9667`·`claude/serene-kowalevski-4acb01`·`claude/sad-diffie-d5cebd` | 모두 `origin/main` 에 머지됨, 체크아웃한 곳 없음. **`git branch -d` 가 auto 분류기에 막힘**("[Interfere With Workloads]") → 사용자 수동 |
| `docs-interrogation-room`(옛 브레인, 보관됨) | cwd 로 쓰는 열린 세션 없음, 커밋 안 된 파일 없음. **`git worktree remove` 가 auto 분류기에 막힘**("[Irreversible Local Destruction]") → 사용자 수동 |
| 원격 `feat/demo-ending-scene` | #437 머지 때 삭제 |

사용자 수동 명령(저장소 루트에서):

```
git branch -d docs/s3-demo-tools docs/s3-ending-video claude/keen-merkle-b78627 claude/intelligent-herschel-2f9667 claude/serene-kowalevski-4acb01 claude/sad-diffie-d5cebd
git worktree remove .claude/worktrees/docs-interrogation-room
```

**지우지 않은 것**: 이 세션 cwd(`xenodochial-meitner-e1c2cc`), `brain-presentation-1013`(브레인), 현장 묶음 S2·S3 워크트리(다음 통합 몫).
