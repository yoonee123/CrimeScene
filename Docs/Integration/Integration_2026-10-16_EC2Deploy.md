# 통합 지시: EC2 서버 배포 — 한지호 유저 세션(#485) + blobless 재클론

- 대상 브랜치: **`main`**(배포 대상 커밋 = 착수 때의 `origin/main`. 서버 코드는 지난 배포 `d559088` 뒤 #485 `98b3f45` 하나 — `Server/` 4개 파일: `index.js`·`middleware/authMiddleware.js`(신규)·`routes/auth.js`·`routes/interrogation.js`(신규), `package.json`·`package-lock.json` 은 그대로). 보고서는 **`docs/ec2-deploy-1016`**(이 세션이 자기 워크트리에서 `origin/main` 으로 만든다)
- 작성: `[브레인] 발표 마감 (10-16 인계)`, 2026-10-16
- 근거: `206_server.md` **6장**(배포 절차·`.env`·DB·발표 모드)·**7장 I**(디스크 — blobless 재클론)·**7장 J**(`JWT_SECRET`·로그인 실측·되돌리기)·**2-7**(#485 내용). 메모리 `feedback-sparse-checkout-deletes-ignored-files` 의 교훈: 서버 작업 트리를 바꾸기 전 저장소 밖 백업, 추정 말고 확인
- 작업 보드 대상 아님(통합 전용)
- 성격: **EC2 만**(`ssh crimescene-ec2`). **메인 트리·Unity 에디터를 쓰지 않는다** — 메인 트리는 다른 통합이 쓰고 있다. 이 세션의 git 은 자기 워크트리(보고서)에서만
- **착수 조건**: ① 브레인이 알림 ② 다른 통합이 실서버로 Play 확인 중이면 재시작(4번) 전에 사용자에게 그 세션이 멈춰도 되는지 묻는다

## 0. 브레인 판단

- **제자리 pull 대신 새 폴더에 blobless 재클론 → 바꿔 끼우기**: 지금 `~/CrimeScene/.git` 은 main 의 모든 객체를 받아 디스크 83%(여유 약 1.2G, 2026-10-14)이고, 그 뒤 #481(약 600 MB)이 main 기록에 들어왔다 — 제자리 `git pull` 은 디스크를 넘길 수 있다. 새 폴더에 `--filter=blob:none --sparse` 로 받으면 `Server/` 의 파일 내용만 내려온다. 옛 폴더는 되돌리기용으로 **이름만 바꿔 둔다**
- **옛 폴더 삭제는 사용자가 한다** — `rm -rf` 는 deny 다. 배포가 확인된 뒤 사용자에게 명령 한 줄을 드린다(5장)
- **로그인 실측(7장 J ②)은 사용자가 직접 로그인한다** — 비밀번호·계정을 Claude 가 넣지 않는다. 이 세션은 결과(200·`save_id`)를 서버 로그·응답으로 확인한다
- 발표 모드(`DEMO_MODE`)는 **꺼진 채** 배포한다. `.env` 의 값은 **출력하지 않는다**(줄 이름만 센다)
- 원격 URL 에 토큰이 들어 있을 수 있다 — **URL 을 출력하지 않는다**(옛 폴더의 `remote get-url` 결과를 그대로 넘겨 clone)

## 편집 허용 파일

- EC2: `~/CrimeScene-new/`(새 클론), `~/backup-2026-10-16-session/`(백업), 바꿔 끼우기 때 `~/CrimeScene` ↔ `~/CrimeScene-old-1016` 이름 바꾸기. **`.env`·`Server/data/` 의 내용은 고치지 않는다**(복사만)
- `Docs/Reviews/2026-10-16_Integration_EC2Deploy.md`

## 1. 순서

ssh 쓰기 명령이 분류기에 막히면 묶지 말고 한 줄씩. 그래도 막히면 우회하지 말고 정확한 문구를 보고한다(지난 배포들 — PowerShell 한 줄로 된 적이 있다).

1. `[통합]` 선언 → 브레인 알림 확인
2. **지금 상태 기록**: `df -h /`, `du -sh ~/CrimeScene/.git`, `cd ~/CrimeScene && git log --oneline -1`(`d559088` 이어야 한다), `pm2 describe crime-server` 의 script path·exec cwd(바꿔 끼운 뒤 같은 경로를 쓰는지 보려고), `ls ~` 의 기존 백업 폴더들
3. **백업**: `~/backup-2026-10-16-session/` 에 `~/CrimeScene/Server/.env` 와 `~/CrimeScene/Server/data/` 복사 → 크기 확인
4. **`.env` 확인(값 출력 금지)**: `grep -c '^JWT_SECRET=' ~/CrimeScene/Server/.env` = 1, `grep -c '^DEMO_MODE' …` = 0. JWT 가 없으면 **멈추고** 사용자에게(값은 사용자가 넣는다)
5. **새 클론**: `cd ~ && git clone --filter=blob:none --sparse "$(git -C ~/CrimeScene remote get-url origin)" CrimeScene-new` → `cd ~/CrimeScene-new && git sparse-checkout set --cone Server`(**한 줄** — `init` 을 따로 먼저 하지 않는다) → `git log --oneline -1` = 착수 때 `origin/main`, `du -sh .git`, `ls`(루트에 `Server/` 와 루트 파일만), `df -h /`. 여유가 300 MB 아래로 떨어지면 멈추고 보고
6. **준비**: `.env` 를 새 `Server/` 로 복사 → `cd ~/CrimeScene-new/Server && npm ci` → `npm test` 전부 통과(수를 적는다 — 지난 배포 123)
7. **활성 심문 확인**: `/api/round`·용의자 상태로 진행 중인 심문이 없는지. 있으면 사용자에게
8. **사용자 승인**(채팅) — "서버를 몇 초 멈추고 새 폴더로 바꿔 끼웁니다"
9. **바꿔 끼우기**(한 줄씩): `pm2 stop crime-server` → 최신 `~/CrimeScene/Server/data/` 를 `~/CrimeScene-new/Server/data/` 로 복사(멈춘 뒤의 상태) → `mv ~/CrimeScene ~/CrimeScene-old-1016` → `mv ~/CrimeScene-new ~/CrimeScene` → `pm2 restart crime-server` → `pm2 describe crime-server` 경로가 2번과 같은지
10. 2장 확인 → 실패하면 3장 되돌리기
11. 4장 보고서 → 5장 정리 요청

## 2. 확인

| # | 확인 | 기대 |
|---|---|---|
| 1 | 기동 로그(`pm2 logs crime-server --lines 30 --nostream`) | 에러 없음, **`[demo]` 없음** |
| 2 | `GET /api/suspects`·`/api/inventory`·`/api/round` | 200, 바꿔 끼우기 전과 같은 상태(라운드·획득 목록 — 상태 파일이 이어졌는지) |
| 3 | `POST /api/demo/end-round` | **404**(발표 모드 꺼짐) |
| 4 | `GET /api/interrogation/swan`(토큰 없이) | **401** `인증 토큰이 필요합니다.`(새 라우터가 붙었다) |
| 5 | `GET /api/interrogation/state/swan` | 지금처럼 200(기존 두 단계 경로가 게임 핸들러로 간다 — 2-7) |
| 6 | **로그인 실측(7장 J ②)** — 사용자에게 "본인 계정으로 한 번 로그인해 주세요(게임 로그인 화면 또는 직접 curl)" 를 부탁 | 서버 로그에 그 요청 200·에러 없음, 응답 `save_id`(사용자가 본 값 또는 클라이언트 콘솔). **로그에 비밀번호가 찍히지 않는지**(K) |
| 7 | 게임 쪽 | 게스트·로그인 뒤 게임 API 는 그대로(클라이언트는 토큰을 보내지 않는다) — 사용자가 로그인한 김에 현장 한 걸음만이면 충분 |
| 8 | 디스크 | `df -h /`(옛 폴더가 남은 상태), `du -sh ~/CrimeScene/.git`(새) |

## 3. 되돌리기 (#6 로그인 500·기동 실패 등)

`pm2 stop crime-server` → `mv ~/CrimeScene ~/CrimeScene-failed-1016` → `mv ~/CrimeScene-old-1016 ~/CrimeScene` → `~/CrimeScene/Server/data/` 를 실패 폴더의 최신 `data/` 로 덮을지는 **사용자에게 묻는다**(되돌리는 동안 쌓인 상태) → `pm2 restart crime-server` → 2장 #1·#2·#3 → 브레인에 보고(원인 — `savelogs` 쿼리 에러면 로그 원문)

## 4. 보고서

`Docs/Reviews/2026-10-16_Integration_EC2Deploy.md` — 배포 커밋 해시(전 `d559088` → 후), 테스트 수, 디스크 전·후(`df`·`.git` 크기 — 옛 폴더 있을 때/없을 때), 백업 경로, 2장 표, `pm2 describe` 경로, 사용자 로그인 결과. `docs/ec2-deploy-1016` 브랜치 → 커밋 `[Docs] EC2 배포 — 유저 세션·blobless 재클론` → PR `--base main` → 문서 전용이라 바로 머지(자기 워크트리 `git switch --detach` 뒤 `--delete-branch`)

`## 문서 영향`: `206_server.md` 6장(서버 사본이 blobless + sparse 클론이라는 것, 새 서버 만들기 명령), 7장 I(디스크 해소 여부·숫자), 7장 J(`JWT_SECRET` 확인·로그인 실측 결과 — 닫힘/열림), 7장 L(배포 기록 한 줄), 2-7 제목의 "EC2 배포 전" → 배포 커밋, `Planning/남은작업_2026-10-27.md` A-8.

## 5. 정리

- **옛 폴더 `~/CrimeScene-old-1016` 삭제는 사용자에게 부탁한다**(2장 통과 뒤, 명령 `rm -rf ~/CrimeScene-old-1016` 을 채팅에 드린다 — Claude 는 실행하지 않는다). 삭제 뒤 `df -h /` 를 다시 재서 보고서에 덧붙인다
- 백업 `~/backup-2026-10-16-session/` 은 둔다(작다)
- 이 세션의 워크트리는 브레인이 보관할 때 앱이 정리한다

**차단**: 우회하지 말고 멈춰서 정확한 문구를 보고한다.
