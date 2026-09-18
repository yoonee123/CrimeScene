# 통합 지시: 로그인 로그 비밀번호 제거 — PR #210 머지와 EC2 배포, 기존 로그 삭제

- 대상 브랜치: `fix/auth-log-masking` (PR #210, head `ce608c2`. S3 가 다른 해시를 판정했으면 그 해시)
- 작성: `[브레인] CrimeScene` 세션, 2026-09-18
- 명세: `Docs/Specs/Auth_Log_Masking.md`. S2 보고서 `Docs/Reviews/2026-09-18_S2_AuthLogMasking.md`, S3 보고서 `Docs/Reviews/2026-09-18_S3_AuthLogMasking.md`
- Jira: **UNITY-220** (완료 전이는 브레인). 작업 보드: 착수 `set UNITY-220 INTEGRATION_READY --role integration`, 머지 뒤 `set UNITY-220 INTEGRATED --role integration`
- 성격: 서버 코드 머지 + EC2 배포 + **기존 로그 삭제.** 에디터·메인 트리 불필요 — 워크트리(칩)에서 한다. 메인 트리 git 은 건드리지 않는다
- 착수 조건: 작업 보드 `UNITY-220 VERIFIED` **그리고** 0장 채택
- 접속: `ssh crimescene-ec2`, `/home/ubuntu/CrimeScene`(sparse `Server/`), pm2 `crime-server`. **`.env` 는 읽지도 출력하지도 않는다. 로그 파일의 내용도 출력하지 않는다**(비밀번호가 들어 있다) — 줄 수·크기만 본다

## 0. 브레인 채택 (S3 보고 뒤 기입)

- [x] **채택 (2026-09-18, 브레인).** S3 판정: **통과**, 결함 0건, 테스트 79/79 재현, 삭제 줄을 되돌리면 새 테스트 2건이 실패함을 확인(`Docs/Reviews/2026-09-18_S3_AuthLogMasking.md`, PR #211 머지). head `ce608c2` 그대로 머지한다

## 편집 허용 파일

- `Docs/Reviews/<날짜>_Integration_AuthLogMasking.md` (보고서 — docs PR)

## 1. 원칙

1. 머지·재시작·로그 삭제는 각각 **사용자 채팅 승인** 뒤(세 번). PR #210 은 `Server/`·`Docs/` 만이라 Claude 머지 범위
2. 서버 작업 트리를 바꾸기 전 저장소 밖 백업(`.env`, `Server/data`). `rm -rf`·`clean`·`reset --hard`·`stash` 금지
3. **로그 파일 사본을 남기지 않는다.** `pm2 flush` 로만 비운다. `cat`·`tail`·`grep` 으로 내용을 채팅에 올리지 않는다

## 2. 머지

1. `git fetch origin` → `git diff --stat origin/main...origin/fix/auth-log-masking` 가 `Server/routes/auth.js`, `Server/test/auth.test.js`, `Docs/Reviews/` 뿐인지. `gh pr view 210 --json state,headRefOid` 가 S3 판정 해시인지
2. S2·S3 칩 세션 보관은 브레인이 한다(회신을 기다리지 않아도 된다 — 이 지시서를 낼 때 이미 했거나 곧 한다)
3. 사용자 보고 → **"머지"** 승인 → `gh pr merge 210 --merge --admin`(`--delete-branch` 금지) → `git push origin --delete fix/auth-log-masking`(거부되면 사용자 GitHub 삭제) → `set UNITY-220 INTEGRATED --role integration`

## 3. 배포

```
ssh crimescene-ec2
cd /home/ubuntu/CrimeScene && df -h / && git status --short && git log --oneline -1
for id in beautiful director reporter screening swan; do curl -s localhost:3000/api/interrogation/state/$id | grep -o '"session_active":[a-z]*'; done   # 전부 false 가 아니면 재시작을 미룬다
B=~/backup-$(date +%F)-authlog && mkdir -p "$B" && cp Server/.env "$B/" && cp -r Server/data "$B/data" && ls -la "$B"
git pull --ff-only origin main && git log --oneline -1 && git diff --stat HEAD@{1} HEAD -- Server && ls Server/.env Server/data/interrogation_state.json
cd Server && npm ci && npm test && cd ..
```

→ 사용자 **"재시작"** 승인 → `pm2 restart crime-server && sleep 3 && pm2 list && pm2 logs crime-server --lines 20 --nostream`(기동 로그만 — 이 시점 로그에는 옛 평문이 남아 있으므로 **`--lines 20` 을 넘기지 않는다**) → `curl -s -o /dev/null -w '%{http_code}\n' localhost:3000/api/suspects` 200

## 4. 기존 로그 삭제

1. 크기만 본다: `ls -la ~/.pm2/logs/ | grep crime-server` (내용 출력 금지)
2. 사용자 **"로그 삭제"** 승인 → `pm2 flush crime-server` → 다시 `ls -la ~/.pm2/logs/ | grep crime-server` (0 바이트 근처)
3. `pm2 logs` 의 회전 파일(`crime-server-out__*.log` 같은 것)이 있으면 목록만 보고하고 지우지 않는다(브레인·사용자 판단)

## 5. 확인 (사용자)

- 사용자가 자기 계정으로 로그인 1회(Login 씬 Play 또는 게임) → 통합 세션이 `pm2 logs crime-server --lines 15 --nostream` 를 실행하되 **출력은 사용자에게만 보이게 하고 채팅에 옮기지 않는다** — 가능하면 사용자가 직접 터미널에서 본다. 확인 항목: `--- [LOG_xxxx] 로그인 요청 시작 ---` 은 있고 `[Login Request Received]` 줄이 없다

## 6. 보고와 정리

- 보고서: 머지 해시, 배포 출력(전후 `df`·`stat`), 재시작 확인, flush 전후 로그 크기, 5장 결과(사용자 확인 여부만)
- `## 문서 영향`: `206_server.md` 7장 K 해소, 6장에 "배포 때 비밀 값이 찍혔던 로그는 `pm2 flush`" 한 줄, 배포 기록 L
- 정리: S2 워크트리(`fix/auth-log-masking`)·S3 워크트리(`docs/s3-auth-log-masking`) — 세션은 브레인이 보관, `git worktree remove` 가 거부되면 경로만 보고. 원격 `docs/s3-auth-log-masking` 은 브레인이 S3 PR 머지 뒤 삭제
- 브레인에 결과 전송
