# 통합 보고: EC2 서버 배포 — 유저 세션(#485) + blobless 재클론

- 입력: `Docs/Integration/Integration_2026-10-16_EC2Deploy.md` (PR #534)
- 세션: `[통합] EC2 서버 배포 (10-16)`, 2026-10-16
- 대상: `main` — 배포 커밋 **`724b0c5`**(착수 때 `origin/main`). 서버 코드는 지난 배포 `d559088` 뒤 #485(`98b3f45`, 머지 `c0f969a`) 하나 — `Server/` 4개 파일(`index.js`·`middleware/authMiddleware.js` 신규·`routes/auth.js`·`routes/interrogation.js` 신규). 보고서를 쓸 때 `origin/main` 은 `585ef0c` 이지만 `724b0c5..585ef0c` 의 `Server/` 변경은 없다(배포본 = 지금 main 의 서버 코드)
- 작업 보드 대상 아님(통합 전용). 메인 트리·Unity 에디터는 쓰지 않았다(로그인 실측의 Play 는 사용자가 직접)

## 1. 결과 요약

- EC2 를 **`d559088 → 724b0c5`** 로 배포했다. 제자리 pull 대신 **새 폴더에 blobless + sparse 클론 → 폴더 바꿔 끼우기**(지시서 0장). 옛 폴더는 `~/CrimeScene-old-1016` 으로 남겨 두었다(되돌리기용)
- `npm ci` → `npm test` **123 / 123 통과**. 발표 모드는 꺼진 채(`DEMO_MODE` 0줄, `end-round` 404)
- 새 `.git` **2.4M**(옛 2.0G). 디스크는 옛 폴더가 남아 있어 아직 **84%·여유 1.2G** — 옛 폴더를 지우면 약 2.1G 가 비워진다(5장, #6 뒤)
- 2장 확인 8항목 중 **#1~#5·#8 통과**. **#6 로그인 실측·#7 게임 쪽은 열림** — 로그인 씬에서 입력이 되지 않아(커서 없음·Tab 안 넘어감, 클라이언트 쪽) 실측을 못 했다. 서버는 그 사이 들어온 빈 값 로그인 2건을 400 으로 바르게 거절했고 500·에러 로그는 없다. 되돌리기 조건(로그인 500·기동 실패)이 아니어서 되돌리지 않았다. 원인 확인은 브레인이 맡았다(4장)

## 2. 배포 (지시서 1장 순서)

| 단계 | 결과 |
|---|---|
| 상태 기록(전) | `df -h /`: 6.8G 중 5.6G 사용, 여유 1.2G, **83%**. `du -sh ~/CrimeScene/.git` **2.0G**. `git log -1` = `d559088`(기대와 같음), 작업 트리 깨끗. pm2 `crime-server` online(fork) |
| pm2 경로(전) | script `/home/ubuntu/CrimeScene/Server/server.js`, exec cwd `/home/ubuntu/CrimeScene/Server` |
| 기존 백업 폴더 | `backup-2026-09-18`·`-authlog`·`-evidence`·`-persona`·`-rounds`·`backup-2026-10-07-unity230`·`backup-2026-10-13-demo` |
| 백업 | **`~/backup-2026-10-16-session/`** — `.env`(271 B) + `data/`(`interrogation_state.json` 1849 B·`suspects.js` 17550 B), 합계 36K |
| `.env` 확인(값 미출력) | 변수 이름 7개(`PORT`·`DB_HOST`·`DB_USER`·`DB_PASSWORD`·`DB_NAME`·`GEMINI_API_KEY`·`JWT_SECRET`), **`JWT_SECRET` 1줄**, **`DEMO_MODE` 0줄**, `pm2 describe` 에도 `DEMO_MODE` 없음(셸 환경으로 켜진 적 없음) |
| 새 클론 | `git clone --filter=blob:none --sparse "$(git -C ~/CrimeScene remote get-url origin)" CrimeScene-new`(URL 미출력) → `git sparse-checkout set --cone Server` 한 줄. `git log -1` = **`724b0c5`**, `.git` **2.4M**, 루트는 `Server/` 와 루트 파일(`.gitignore`·`CLAUDE.md`·`README.md` 등)만, sparse 목록 `Server`. 디스크 83% 그대로 |
| 준비 | `.env` 를 새 `Server/` 로 복사 → `npm ci`(완료, `npm audit` 경고 7건 — 1 low·3 moderate·1 high·2 critical, 손대지 않음) → `npm test` **123 / 123**(fail 0). 테스트 뒤 `git status` 는 무시 파일(`.env`·`node_modules/`)만 |
| 활성 심문 | 없음 — `/api/round` 1라운드·`interrogating`·질문 40 남음·잠금 없음·지목 안 함·감정 안 함. 상태 파일 v4, 다섯 명 모두 질문 8·`history` 0줄, 획득 0. 로그 끝은 06:00 UTC 의 획득 목록 초기화(다른 Play 의 흔적) |
| 사용자 승인 | 다른 통합 세션이 실서버를 쓰는지 함께 물었고 **"지금 진행"** |
| 바꿔 끼우기(한 줄씩) | `pm2 stop crime-server` → 멈춘 뒤의 `~/CrimeScene/Server/data/.` 를 새 `Server/data/` 로 복사(md5 동일: 상태 파일 `df83e7ff…`, `suspects.js` 는 저장소본과 같아 `git status` 깨끗) → `mv ~/CrimeScene ~/CrimeScene-old-1016` → `mv ~/CrimeScene-new ~/CrimeScene` → `pm2 restart crime-server`(06:05 UTC) online |
| pm2 경로(후) | 전과 같음 — script `/home/ubuntu/CrimeScene/Server/server.js`, exec cwd `/home/ubuntu/CrimeScene/Server`. `git log -1` = `724b0c5` |

ssh 명령은 분류기에 막힌 것이 없었다.

## 3. 확인 (지시서 2장)

| # | 확인 | 결과 |
|---|---|---|
| 1 | 기동 로그 | **통과** — `injected env (7) from .env`, `[round] 라운드당 질문 8`, 구동 완료, 상태 파일 `/home/ubuntu/CrimeScene/Server/data/interrogation_state.json`. **`[demo]` 없음.** 에러 로그는 마지막 수정이 2026-10-13 11:03 UTC 로 재시작 뒤 새 에러 없음 |
| 2 | `/api/suspects`·`/api/inventory`·`/api/round` | **통과** — 셋 다 200. 바꿔 끼우기 전에 받아 둔 응답과 **md5 가 같다**(inventory `789c46dc…`·suspects `4619f41f…`), `/api/round` 본문 동일, 상태 파일 md5 동일 — 상태가 이어졌다 |
| 3 | `POST /api/demo/end-round` | **통과** — 404(로그에 `[demo]` 가 없는 것을 먼저 본 뒤 호출) |
| 4 | `GET /api/interrogation/swan`(토큰 없이) | **통과** — 401 `{"success":false,"message":"인증 토큰이 필요합니다."}` |
| 5 | `GET /api/interrogation/state/swan` | **통과** — 200, 게임 핸들러 응답(`sessions_used`·`questions_left` 8·`tension` 25·`bpm` 75·`round` 1) |
| 6 | 로그인 실측 | **열림** — 사용자가 메인 트리 에디터(당시 `feat/field-room-stay` `c0f6598`)에서 `Assets/Jiho/Login.unity` 를 Play 했으나 "커서도 없고 탭 눌러도 아이디 비밀번호로 커서가 안 넘어가" 입력이 불가능했다. 서버 로그에는 그 사이 로그인 요청 2건(`[LOG_2220]`·`[LOG_2237]`)이 **`실패: 필수 입력 값 누락`**(400)으로 남았다 — 빈 값이 왔고 서버는 바르게 거절했다. 500·에러 로그 없음, 로그에 비밀번호 없음(보낼 값도 없었다). `savelogs` 를 지나는 성공 경로는 아직 못 봤다 |
| 7 | 게임 쪽 | **열림** — 로그인을 못 해 보지 못했다(위 #2 로 게임 API 자체는 그대로임을 확인) |
| 8 | 디스크 | `df -h /` 6.8G 중 5.6G 사용, 여유 1.2G, **84%**(옛 폴더 남은 상태). `du -sh`: 새 `~/CrimeScene/.git` **2.4M**, 새 `~/CrimeScene` 전체 **53M**, 옛 `~/CrimeScene-old-1016` **2.1G** |

## 4. 로그인 실측이 막힌 것 (열림)

- 증상(사용자): 로그인 씬에 마우스 커서가 없고, Tab 을 눌러도 아이디·비밀번호 칸으로 넘어가지 않아 입력 자체가 안 된다
- 서버는 무관: 빈 값 요청이 와서 400 이 났을 뿐이다(3장 #6)
- 브레인 판단(2026-10-16): 커서가 잠긴 채(`Cursor.lockState = Locked`) 로그인 씬이 시작된 경우와 같은 증상 — 에디터에서 앞서 돌린 메인 씬 Play 가 남긴 상태일 가능성. 사용자에게 Esc 한 번으로 잠금을 풀어 보는 확인을 부탁했고, 결과에 따라 브레인이 수정 또는 조사 칩을 정한다
- 실측이 끝나면 이 보고서에 `## 재확인 (로그인 실측)` 절을 덧붙인다(docs PR 하나 더). 옛 폴더 삭제(5장)도 그 뒤로 미룬다(되돌리기 대비)

## 5. 정리

- 옛 폴더 `~/CrimeScene-old-1016`(2.1G) 삭제는 **#6 이 닫힌 뒤** 사용자에게 명령 한 줄(`rm -rf ~/CrimeScene-old-1016`)로 부탁한다(브레인 동의). Claude 는 실행하지 않는다
- 백업 `~/backup-2026-10-16-session/` 은 둔다(36K)
- EC2 `/tmp` 에 확인용 응답 사본 5개(`inv_before/after.json`·`sus_before/after.json`·`state_swan.json`, 게임 데이터만)를 남겼다 — 재부팅 때 지워진다
- 이 세션의 워크트리는 브레인이 보관할 때 앱이 정리한다

## 문서 영향

- `206_server.md` **6장**: 서버 저장소 사본이 이제 **blobless + sparse 클론**이다(2026-10-16, `.git` 2.4M). 새 서버 만들기 명령을 `git clone --filter=blob:none --sparse <url>` → `git sparse-checkout set --cone Server` 로 바꾼다. 서버 안 백업에 `~/backup-2026-10-16-session/` 추가. 이번 배포는 새 클론이라 `npm ci` 를 했다
- `206_server.md` **7장 I**: `.git` 2.0G → 2.4M. 디스크는 옛 폴더가 남아 84%·여유 1.2G — **옛 폴더 삭제 뒤 숫자로 닫는다**(재확인 절)
- `206_server.md` **7장 J**: ① `JWT_SECRET` 줄 있음 확인(값 미출력) — 닫힘. ② 로그인 실측 — **열림**(클라이언트 입력 불가로 못 함, 서버는 빈 값에 400). ③ 되돌리기 불필요
- `206_server.md` **7장 L**: 배포 기록에 `→ 724b0c5`(2026-10-16, #485 유저 세션 + blobless 재클론, `Server/` 4개 파일, 백업 `~/backup-2026-10-16-session/`, 123/123, `npm ci` 함(새 클론), 디스크 83 → 84%(옛 폴더 남음), `Reviews/2026-10-16_Integration_EC2Deploy.md`) 한 줄
- `206_server.md` **2-7 제목**: "EC2 배포 전" → "EC2 배포 `724b0c5`(2026-10-16)"
- `Planning/남은작업_2026-10-27.md` **A-8**: 서버 EC2 배포 — 2026-10-16 `724b0c5` 배포 완료, `JWT_SECRET` 확인, 로그인 실측은 로그인 씬 입력 문제로 열림. B 표 한지호 줄의 "EC2 배포는 A-8" 도 같은 사실로

## 재확인 (로그인 실측)

2026-10-16, 위 1~5장 뒤(보고서 PR #540 머지 `7c10d20` 다음). 서버 로그 기준은 바꿔 끼운 뒤 826줄째.

**로그인 씬 입력 문제.** 브레인 판단(커서 잠금 — 에디터에서 앞서 돌린 메인 씬 Play 가 남긴 `Cursor.lockState = Locked`)대로, 사용자가 Login 씬 Play 뒤 **Esc 를 한 번** 눌러 에디터의 커서 잠금을 풀자 아이디 칸 클릭·입력·Tab 이 됐다. 원인은 커서 잠금으로 확인됐다. 수정("로그인 씬 시작 때 커서를 풀고 보이게")은 브레인이 따로 맡는다.

| # | 확인 | 결과 |
|---|---|---|
| 6 | 로그인 실측 | **통과(닫힘)** — 사용자가 에디터 Login 씬에서 본인 계정으로 로그인. 서버 로그 `[LOG_3601]`: DB 유저 조회 → bcrypt 검증 → **`신규 세션 생성 완료 (save_id: 1)`**(그 유저의 `savelogs` 행이 없어 새로 만듦) → `savelogs 세션 조회/생성: 22.04ms` → JWT 생성 → `users` 로그인 시간 UPDATE → **`로그인 처리 성공`**(전체 120ms). 그 앞의 두 요청은 `필수 입력 값 누락`(빈 값)·`비밀번호 불일치` — 서버가 바르게 거절. **500 없음, 에러 로그 그대로**(마지막 수정 2026-10-13). 826줄 뒤 21줄을 모두 보았고 "비밀번호" 가 나오는 3줄은 고정 문구(`bcrypt 비밀번호 검증`·`실패: 비밀번호 불일치`)뿐 — **비밀번호 값은 로그에 없다**(K) |
| 7 | 게임 쪽 | **통과(닫힘)** — 로그인 뒤 사용자가 현장 조사. 서버 로그 `[inventory] 획득: autopsy_report (1개)`·`획득: phone_forensics (2개)` — 토큰 없이 게임 API 가 그대로 동작한다. 그래서 운영 상태 파일의 획득 목록에 이 두 개가 남아 있다(발표 전 초기화 때 비워짐) |

**정리(5장).** #6 이 닫힌 뒤 사용자가 `ssh crimescene-ec2 "rm -rf ~/CrimeScene-old-1016"` 을 직접 실행했다. 확인: 옛 폴더 없음, **`df -h /` 6.8G 중 3.6G 사용, 여유 3.2G, 53%**(옛 폴더 남았을 때 84%·1.2G, 배포 전 83%·1.2G), 새 `~/CrimeScene` 전체 56M. 서버 online, `/api/suspects` 200.

**문서 영향 갱신** (위 `## 문서 영향` 중 바뀌는 것만):

- `206_server.md` **7장 I**: **닫힘** — blobless 재클론 + 옛 폴더 삭제로 83% → **53%, 여유 3.2G**(2026-10-16). `.git` 2.0G → 2.4M
- `206_server.md` **7장 J**: ② 로그인 실측 **닫힘** — 200 경로(`savelogs` 생성 `save_id: 1`) 확인, 500 없음. J 전체 닫힘
- `206_server.md` **7장 L**: 배포 기록의 디스크를 "83 → 53%(옛 폴더 삭제 뒤)" 로
- `Planning/남은작업_2026-10-27.md` **A-8**: 서버 EC2 배포 **완료**(2026-10-16 `724b0c5`, `JWT_SECRET` 확인, 로그인 실측 통과, 디스크 53%)
- 로그인 씬 커서 잠금(에디터에서 메인 씬 Play 뒤 Login 씬을 Play 하면 커서가 잠긴 채 시작) — 브레인이 수정할 때 `202_interrogation.md` 1장 표(`LoginSceneLoader`·`GuestLogin` 줄)에 적는다
