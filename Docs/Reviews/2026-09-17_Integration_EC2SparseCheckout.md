# 통합 보고: EC2 서버 클론 sparse-checkout 전환 — 디스크 목표 달성, 그러나 ignore 파일 삭제 사고 (UNITY-219)

- 작성: `[통합]` 세션(워크트리 `focused-hodgkin-ebdc0e`), 작업 2026-09-17 (UTC 13:59~15:50), 보고서 마감 2026-09-18
- 입력: `Docs/Integration/Integration_2026-09-17_EC2SparseCheckout.md` (앞 단계 보고 `2026-09-17_Integration_EC2DiskCleanup.md`)
- 결과 요약: **디스크 여유 301MB → 2.2G, 사용률 96% → 69% (목표 달성).** 그러나 전환 과정에서 **`Server/.env`·`Server/data/interrogation_state.json`·`Server/node_modules` 가 지워졌다.** 서비스는 한 번도 내려가지 않았고(메모리에 로드된 상태로 계속 동작), 상태 파일과 `node_modules` 는 복구, `.env` 는 사용자가 다시 작성했다. **재시작 검증은 아직 하지 않았다** — 새 `.env` 가 맞는지는 다음 재시작 때 비로소 확인된다
- **추가(2026-09-18): 재시작 검증을 마쳤다 — 8장. 새 `.env` 로 구동·DB·로그인 경로·Gemini·상태 보존 모두 통과.** 아래 본문은 검증 전 시점의 기록이라 고치지 않았다
- Jira: **UNITY-219 — 디스크 목표는 달성. 완료 전이 여부는 브레인 판단**(남은 것: 재시작 검증, `JWT_SECRET` 결정 — 5장)
- 서버 코드·MySQL·시스템 패키지·볼륨은 건드리지 않았다. `pm2 restart` 없음. 메인 트리에서 git 을 조작하지 않았다. `.env` 의 값은 읽지도 출력하지도 않았다

---

## 1. 조사 (읽기 전용)

| 멈추는 조건 | 결과 |
|---|---|
| 추적 파일의 서버 로컬 수정 | 없음 (`git status --short` 빈 출력) |
| `Server/` 밖의 추적 안 된 파일 | 없음 |
| ignore 파일 (`node_modules` 제외) | `Server/.env`, `Server/data/interrogation_state.json` 둘뿐 |
| pm2 경로 | script `/home/ubuntu/CrimeScene/Server/server.js`, cwd `/home/ubuntu/CrimeScene/Server` |

실행 전 기록: `df` 여유 301M·96% / `main` `855bd80`, sparse 아님, git 2.43.0 / `.env` 270B (2026-09-14 04:44:50) / 상태 파일 2166B (2026-09-17 13:50:32) / `node_modules` 53M / `crime-server` online ↺ 4 pid 302393 / `Assets` 1.9G, `.git` 1.3G.

세 조건 모두 해당 없음 → 사용자에게 보고하고 채팅 승인을 받았다.

## 2. 실행

- 통합 세션의 ssh 실행은 Claude Code auto mode 분류기가 2회 차단했다(첫 번째는 분류기 오류, 같은 명령 1회 재시도에서 확정 차단). 우회하지 않고 사용자에게 PowerShell 한 줄로 건넸고, **사용자가 직접 실행했다** (2026-09-17 14:08 UTC)
- 실행한 명령(지시서 3장 그대로): `git sparse-checkout init --cone` → `git sparse-checkout set Server`
- 결과: `core.sparseCheckout=true`, 목록 `Server`, `You are in a sparse checkout with 1% of tracked files present`, working tree clean. 루트에는 `Server/` 와 루트 파일만 남음. **`df` 여유 2.2G, 68%**

## 3. 사고: ignore 파일 셋이 지워졌다

**발견.** 실행 뒤 확인에서 `Server/.env`, `Server/data/interrogation_state.json`, `Server/node_modules` 가 없었다. `Server/` 는 224K(추적 파일만), 모든 파일의 수정 시각이 14:08 로 새로 체크아웃된 것이었다.

**원인(증상에서 추정, git 동작으로 설명됨).** 두 단계 명령이 문제였다. `git sparse-checkout init --cone` 은 콘을 "루트 파일만"으로 만든다 → 그 순간 `Server/` 가 콘 밖으로 나간다 → git(2.34 이후)의 cone 모드는 **콘 밖으로 나간 추적 디렉터리에 ignore 된 파일만 남아 있으면 디렉터리째 지운다** → 이어진 `set Server` 는 추적 파일만 되살린다. `git sparse-checkout set --cone Server` 한 줄이었다면 `Server/` 가 콘 밖으로 나가는 순간이 없다. 지시서 3장의 결함이고(브레인 확인), 통합 세션도 실행 전에 이 동작을 잡아내지 못했다. 지시서 1장 2번이 "셋 다 `Server/` 안이라 이 작업의 대상이 아니다"라고 본 가정이 틀렸다.

**서비스가 내려가지 않은 이유.** 프로세스(pid 302393)가 모듈·환경변수를 이미 메모리에 올렸고, `Server/lib/state.js` 는 상태를 메모리(`root`)에 두고 다음 `commit` 때 `mkdir` 까지 해서 파일 전체를 다시 쓴다. 그래서 프로세스가 살아 있는 동안은 심문 상태 유실이 없었다. 반대로 **그 사이 재시작됐다면 서비스가 뜨지 못하고 상태도 잃었을 것이다.**

## 4. 복구 (브레인이 범위 승인, 각 실행은 사용자 채팅 승인)

| # | 항목 | 한 일 | 결과 |
|---|---|---|---|
| 1 | 상태 파일 | 5명 `GET /api/interrogation/state/<id>` 모두 200 (beautiful: 세션 1회 사용·진행 중·대화 1쌍, 나머지 4명 초기 상태). 부작용 없는 쓰기 요청은 없어 세 안(A director reset / B beautiful 세션 종료 / C 보내지 않음)을 부작용과 함께 제시 → 사용자가 **A** 선택. `POST /api/reset-tension {"suspect_id":"director"}` → 200 | `interrogation_state.json` **2166B 로 재생성**(사고 전과 같은 크기), JSON 정상, 최상위 키 `accusation`·`suspects`·`updated_at`·`version`, 5명 존재, beautiful 세션 보존 |
| 2 | `node_modules` | `cd /home/ubuntu/CrimeScene/Server && npm ci` | exit 0, 117개 53M, `git status` 깨끗. (`npm audit` 경고 6건은 기존 의존성의 것으로 이번 범위 밖) |
| 3 | `.env` | 사용자 사본 없음 → **사용자가 서버에서 직접 다시 작성**. 통합은 값에 관여하지 않고 존재·크기·권한·변수 이름·값 유무만 확인 | 133B, 변수 6개(`PORT`·`DB_HOST`·`DB_USER`·`DB_PASSWORD`·`DB_NAME`·`GEMINI_API_KEY`) 모두 값 있음, CR 없음. 권한 664 → 사용자 승인으로 `chmod 600` |

A 안의 부작용(사용자에게 미리 알림): `reset` 은 코드상 **지목 기록도 초기화**하고 DB `interrogation_log.chat_count`(director)를 0 으로 갱신한다. 지목 기록은 읽는 API 가 없어 사고 전 유무를 확인하지 못했다. director 자신의 상태는 이미 초기값이라 변화가 없다.

## 5. 확인과 남은 것

| 항목 | 전환 전 | 최종 |
|---|---|---|
| `df -h /` | 여유 **301M / 96%** | 여유 **2.2G / 69%** — 목표 달성 |
| `crime-server` | online, ↺ 4, pid 302393 | online, ↺ **4**, pid **302393** (동일, 재시작 없음) |
| `state/swan` | 200 | **200** |
| `git fetch` (sparse 상태) | — | exit 0. 서버 `main` 은 `origin/main` 보다 20 커밋 뒤(pull 안 함) |
| `.env` | 270B, 2026-09-14 | **133B, 600, 새로 작성됨** |
| 상태 파일 | 2166B | 2166B (재생성) |
| `node_modules` | 53M | 53M (`npm ci`) |

**남은 위험 — 브레인·사용자 판단이 필요하다.**

1. **재시작 검증 미실시.** 실행 중인 프로세스는 옛 `.env` 값으로 돌고 있다. 새 `.env` 의 DB·Gemini 값이 틀리면 다음 재시작(배포 포함) 때 서비스가 내려간다. 팀원이 서버를 쓰지 않는 시간에, 상태 파일을 먼저 백업하고(`cp`), 사용자 승인으로 한 번 재시작해 확인해야 한다. **그 전까지 배포하지 않는다**
2. **`JWT_SECRET` 이 새 `.env` 에 없다.** 옛 `.env` 는 270B 로 지금(133B)의 두 배였다 — `JWT_SECRET` 줄이 있었을 가능성이 높지만 확인할 방법은 없다. 없는 채로 재시작하면 `routes/auth.js` 의 코드 기본값 `your_jwt_secret_key` 로 동작한다: (a) 옛 값과 다르면 기존 로그인 토큰이 전부 무효가 되고, (b) 저장소에 공개된 값이라 토큰 위조가 가능하다. 재시작 전에 사용자가 임의의 긴 값으로 한 줄 추가하기를 권한다(토큰 무효화는 어느 쪽이든 피할 수 없다)
3. **저장소 밖 백업이 아직 없다.** `~/backup-<날짜>/` 로 `Server/data` 를 복사하는 제안은 이번에 승인되지 않았다. `.env` 의 사본도 서버 밖 어디에도 없다 — 같은 사고가 나면 또 다시 작성해야 한다. 사용자가 `.env` 를 안전한 곳(비밀번호 관리자 등)에 한 부 보관하기를 권한다
4. 서버 `main` 이 20 커밋 뒤다. 다음 배포의 `git pull` 은 sparse 상태에서 `Server/` 만 갱신한다(이번에 실측하지 않음 — `fetch` 만 확인)

## 6. 되돌리는 방법

`cd /home/ubuntu/CrimeScene && git sparse-checkout disable` — `Assets/` 등 약 1.9G 가 다시 풀린다. 실행 전 `df -h /` 로 여유를 확인한다. **되돌릴 때도 ignore 파일을 먼저 저장소 밖으로 백업한다.**

## 7. 교훈

- sparse-checkout·`checkout`·`clean` 처럼 **작업 트리의 모양을 바꾸는 git 명령은 ignore 파일을 지울 수 있다.** "대상 디렉터리 안이라 안전하다"는 추정으로 넘기지 않는다. 실행 전에 `.env`·`Server/data` 를 저장소 밖(`~/backup-<날짜>/`)에 복사한다
- 콘을 정할 때는 `git sparse-checkout set --cone <dir>` **한 줄**로 한다. `init --cone` 을 따로 먼저 실행하지 않는다
- 서버에만 있는 파일(`.env`)은 서버 밖에 사본이 하나는 있어야 한다
- 실행 전후 크기·시각 기록(지시서 1장 2번)이 사고를 즉시 드러냈다 — 이 절차는 유지한다

## 8. 추가 (2026-09-18): 재시작 검증

브레인이 이 세션에 맡겼고(피어 메시지는 승인을 대신하지 못하므로), 백업·재시작·Gemini 확인은 모두 **이 세션 채팅에서 사용자 승인**을 받았다. `.env` 의 값은 끝까지 읽지도 출력하지도 않았다 — 확인한 것은 변수 이름, 값 길이 구간, 공백·따옴표·CR·중복, 그리고 비밀이 아닌 두 값(`DB_HOST`·`DB_NAME`)이 알려진 문자열과 같은지의 참/거짓뿐이다.

### 8-1. `.env` 가 네 번 고쳐졌다

| 시각(UTC) | 크기 | 변화 | 통합이 본 것 |
|---|---|---|---|
| 15:44 | 133B | 첫 재작성(변수 6개) | 7장까지의 기록 |
| 15:57 | 210B | `JWT_SECRET` 추가(사용자, 32자 이상) | `DB_HOST` 값이 8~31자 — RDS 엔드포인트(62자)일 수 없다 |
| 16:02~16:05 | 263B → 271B | `DB_HOST` 를 RDS 엔드포인트로, 비밀번호 수정 | `DB_HOST` = `unity-crime-db.c16skaawqq5b.ap-northeast-2.rds.amazonaws.com` 일치 |
| 16:40 | 268B | `DB_NAME` `Crime_Scene_DB` → `crime_scene` | 1차 재시작 실패 뒤 |
| 16:42 | 271B | `DB_NAME` → **`unity_crime_db`** | 2차 재시작 실패 뒤. 최종 |

**재시작 전에 잡은 것.** 사용자는 `DB_HOST` 에 로컬 주소를 적었다. 이 서버에는 MySQL 이 없고(3306 리슨 0), 실행 중이던 프로세스의 3306 연결은 `172.31.32.116` 하나였으며 이것은 RDS 엔드포인트가 해석되는 주소와 같았다 — 옛 `.env` 는 RDS 를 가리켰다는 뜻이다. 이를 보여 주고 재시작 전에 고치게 했다.

### 8-2. 재시작 세 번

재시작 전: pid 302393, ↺ 4, 상태 파일 2166B(14:17), `df` 2.2G·69%. 백업 `~/backup-2026-09-18/data/`(`cp -a Server/data`, 상태 파일 `cmp` 동일).

| # | 시각(UTC) | pid / ↺ | 구동 | 결과 |
|---|---|---|---|---|
| 1 | 16:38 | 306082 / 5 | `injected env (7)`, `구동 완료 (Port: 3000, 심문 엔진 v2)` | `test-db` 200 이지만 `suspects`·`inventory`·`interrogate-count`·로그인 **500** — `Table 'Crime_Scene_DB.users\|suspects\|items' doesn't exist`. 접속은 되나 테이블이 없는 DB |
| 2 | 16:41 | 306558 / 6 | 구동 완료 | 전부 **500** — `Unknown database 'crime_scene'` |
| 3 | 16:43 | **307031 / 7** | 구동 완료, 재시작 루프 없음, error 로그 새 항목 없음 | **전부 통과** (아래) |

1차 실패부터 3차 통과까지 약 5분간 DB 를 쓰는 API(로그인 포함)가 500 이었다. 심문 상태 API 는 내내 200 이었다.

**`unity_crime_db` 를 찾은 방법.** DB 는 조회하지 않았다. 서버의 옛 pm2 error 로그에 `Unknown database 'unity-crime-db'`(초기 세팅 실수) 뒤로 `Table 'unity_crime_db.Suspects' doesn't exist` 가 9회 있었다 — 접속은 됐고 테이블 이름의 대소문자만 틀렸던 시기로, 그 DB 가 실제로 있다는 증거다. 브레인이 준 후보 둘(`Crime_Scene_DB`·`crime_scene`)은 모두 틀렸다. 2차 재시작은 사용자가 "고쳤어"라고만 답한 상태에서 같은 검증의 연속으로 보고 실행했다(로그인이 막혀 있었다).

### 8-3. 최종 확인 (3차 재시작 뒤)

| 항목 | 결과 |
|---|---|
| `GET /api/test-db` | 200 |
| `GET /api/suspects` | 200 (`suspects`, `total_suspects`) |
| `GET /api/inventory` | 200 (`inventory`, `total_items`) |
| `GET /api/suspects/interrogate-count` | 200 |
| `POST /api/auth/login` (없는 계정) | **401 "존재하지 않는 아이디입니다."** — DB 조회 경로 정상. 실제 계정 로그인·토큰 발급은 확인하지 않았다(계정 정보를 다루지 않는다) |
| `GET /api/interrogation/state/<5명>` | 재시작 전과 동일 — beautiful 세션 1회 사용·진행 중·질문 7·증거 1·대화 2건 보존, 나머지 초기 상태 |
| Gemini (사용자 승인, swan) | `start` 200 → `chat` 200 (응답 문장·감정 `normal`·긴장도 25 → 30) → `reset-tension` 200. swan 은 초기 상태로 복귀. `reset` 의 부작용(지목 기록 초기화, DB `chat_count`(swan) 갱신)은 사전 고지 |
| `pm2 list` (20분 뒤) | online, pid 307031, ↺ 7 그대로 |
| `df -h /` | 여유 2.2G, 69% |

### 8-4. 남은 것

1. **`JWT_SECRET` 이 새 값이다.** 옛 값은 알 수 없다. 재시작 전에 발급된 로그인 토큰은 무효일 수 있다 — 팀원이 로그인 오류를 겪으면 다시 로그인하면 된다
2. **`.env` 의 서버 밖 사본.** 사용자에게 서버 내 `cp -p … ~/backup-2026-09-18/env.bak` 과 PC 로의 `scp` 방법을 안내했다. 16:38 시점에 `~/backup-2026-09-18/` 에는 `data/` 만 있었다. 그 뒤 `.env` 가 두 번 더 바뀌었으므로 **사본은 16:42 이후의 최종본으로** 만들어야 한다
3. **배포는 하지 않았다.** 서버 `main` 은 `origin/main` 보다 20 커밋 넘게 뒤다. sparse 상태의 `git pull` 은 아직 실측 전이다(브레인이 다음 지시서에서 다룬다). 배포 전 `.env`·`Server/data` 백업 먼저
4. 실제 계정 로그인, 클라이언트(Unity)에서의 접속은 사용자 확인 몫이다

### 8-5. 문서 영향 (추가)

- `Docs/206_server.md` — DB 접속 정보를 적는 곳에 **RDS 의 DB 이름은 `unity_crime_db`**(밑줄)임을 적는다. `Crime_Scene_DB` 는 RDS 에 있지만 테이블이 없는 DB 이고, `crime_scene` 은 한지호 로컬 가이드의 이름으로 RDS 에 없다. `DB_HOST` 는 RDS 엔드포인트(서버에 로컬 MySQL 없음). `.env` 변수는 7개(`PORT`·`DB_HOST`·`DB_USER`·`DB_PASSWORD`·`DB_NAME`·`GEMINI_API_KEY`·`JWT_SECRET`)
- 7장 알려진 문제의 "`.env` 재작성, 재시작 검증 전" 항목은 **해소**(2026-09-18 검증 통과). "`JWT_SECRET` 미설정" 항목도 해소(설정됨) — 코드의 공개 기본값 폴백 자체는 남아 있다(`routes/auth.js`)
- 서버 백업 위치 `~/backup-2026-09-18/` 를 6장 실행·배포에 적을지 브레인 판단

## 문서 영향

- `Docs/206_server.md` 6장 실행·배포 — 추가: "서버 클론은 sparse-checkout(cone)으로 `Server/` 만 꺼내 놓는다(2026-09-17). 새 서버에서는 `git clone --sparse <url> && cd CrimeScene && git sparse-checkout set --cone Server`. 이미 있는 클론을 바꿀 때는 **먼저 `.env`·`Server/data` 를 저장소 밖에 백업하고** `git sparse-checkout set --cone Server` 한 줄로 한다 — `init --cone` 을 따로 먼저 실행하면 `Server/` 가 잠깐 콘 밖으로 나가 ignore 파일(`.env`·상태 파일·`node_modules`)이 지워진다. 되돌리기는 `git sparse-checkout disable`(약 1.9G 필요, 같은 백업 먼저)". `.env` 변수 목록을 적는 곳이 있으면 현재 6개(`PORT`·`DB_HOST`·`DB_USER`·`DB_PASSWORD`·`DB_NAME`·`GEMINI_API_KEY`)이고 `JWT_SECRET` 은 미정임을 반영
- `Docs/206_server.md` 7장 알려진 문제 I(디스크) — **해소: 여유 2.2G·69% (2026-09-17, apt 캐시 정리 + sparse-checkout)**. `.git` 1.3G 는 남아 있다. 새 알려진 문제 후보: "`.env` 를 2026-09-17 에 다시 작성했고 재시작 검증 전이다", "`JWT_SECRET` 미설정 시 공개된 기본값으로 동작한다"
- 지시서 `Integration_2026-09-17_EC2SparseCheckout.md` 3장의 정정은 브레인이 한다(브레인 회신)

## 정리 결과

- 이 라운드에서 만든 코드 브랜치·워크트리 없음. 보고서 브랜치 `docs/ec2-sparse-checkout-report` 는 머지 뒤 원격·로컬 모두 지운다(머지 전에 detached `origin/main` 으로 옮김)
