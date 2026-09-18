# S2 구현 보고: 로그인 요청 로그에서 비밀번호 제거 (UNITY-220)

- 세션: `[S2 로그 마스킹]`, 2026-09-18. 명세 `Docs/Specs/Auth_Log_Masking.md`(PR #209, 상태 확정)
- 브랜치 `fix/auth-log-masking` (origin/main `87dc2b8` 기준). 변경 범위: `Server/routes/auth.js`, `Server/test/auth.test.js`(신규), 이 보고서
- 작업 상태: RUNNING → IMPLEMENTED (S2). 채택·통합 판단은 브레인

## 1. 변경 줄

| 파일 | 줄 | 변경 |
|---|---|---|
| `Server/routes/auth.js` | 71 (구) | `console.log('[Login Request Received]', req.body);` **삭제**. 대체 로그는 넣지 않았다 — 바로 아래 `--- [LOG_xxxx] 로그인 요청 시작 ---` 가 이미 요청 시작을 남긴다(명세 2-1 S2 재량) |
| `Server/test/auth.test.js` | 신규 | 명세 3장 테스트 2건 (아래) |

`auth.js` 의 다른 줄은 손대지 않았다. `console.error(..., error)` 3곳(회원가입 64행, 로그인 133행, 아이디 찾기 170행, 재설정 216행)은 명세 2-3 대로 유지.

## 2. 파일 전체 점검 — `req.body` 를 찍는 곳이 더 있었나

`grep -n "req.body\|console\." Server/routes/auth.js` 로 전수 확인. 결과: **없다.**

`req.body` 가 등장하는 줄은 삭제한 71행 외에 4곳뿐이고 모두 구조 분해 대입이다 (로그·응답 메시지에 넣지 않는다):

| 줄 | 핸들러 | 내용 |
|---|---|---|
| 16 | `/register` | `const { username, password, nickname, real_name, phone_number } = req.body;` |
| 75 | `/login` | `const { username, password } = req.body;` |
| 140 | `/find-id` | `const { real_name, phone_number } = req.body;` |
| 181 | `/reset-password` | `const { username, real_name, phone_number, new_password } = req.body;` |

콘솔 출력 줄 전체(삭제 후 41줄)의 인자는 `reqId` 를 넣은 고정 문자열이거나 `error` 객체다. `password`·`new_password`·`hashedPassword` 변수를 로그에 넣는 줄은 없다. `find-id`·`reset-password` 는 `console.error('[... Error]', error)` 외에 로그가 없다.

## 3. 테스트

`Server/test/auth.test.js` (신규, 2건). `createApp` + fakePool(`users` 조회는 항상 빈 결과, INSERT/UPDATE 는 `affectedRows: 1`). `auth.js` 는 주입 logger 가 아니라 `console` 을 직접 쓰므로 `console.log/error/warn/info/debug/time/timeEnd/timeLog/dir/table/trace` 와 `process.stdout.write`·`process.stderr.write` 를 함께 가로챈다(stdout/stderr 는 기록 후 원래 함수로 통과).

| 테스트 | 요청 | 경로 | 확인 |
|---|---|---|---|
| 1 | `POST /api/auth/login {username:"probe", password:"SECRET_PW_9x!"}` | 401 존재하지 않는 아이디 | 출력 전체에 `SECRET_PW_9x!` 없음, `Login Request Received` 없음, 로그가 0줄은 아님(가로채기 동작 확인) |
| 1 | `POST /api/auth/register {username, password:"SECRET_PW_9x!", nickname, real_name, phone_number}` | 201 (해싱·INSERT 성공) | 출력에 비밀번호 없음 |
| 1 | `POST /api/auth/reset-password {username, real_name, phone_number, new_password:"NEW_SECRET_PW_7q!"}` | 404 정보 불일치 | 출력에 새 비밀번호 없음. 세 응답 본문에도 없음 |
| 2 | 세 API 모두 필수 값 누락(비밀번호만 보냄) | 400 | 출력에 비밀번호 없음 |

가짜 문자열만 쓴다. 실제 계정·비밀번호는 어디에도 없다.

**테스트 수: 전 77 → 후 79, 전부 통과** (`cd Server && npm ci && npm test`, Node v24.20.0).

**회귀 검출 확인:** 삭제한 71행을 임시로 되돌려 `node --test test/auth.test.js` 를 돌리면 2건 모두 실패하고 실패 메시지에 `[Login Request Received] {"username":"probe","password":"SECRET_PW_9x!"}` 가 찍힌다. 확인 뒤 다시 삭제했다(최종 diff 는 1줄 삭제).

## 4. 통합 시 참고 (명세 4장, 통합 지시서에 적을 것)

- `206_server.md` 6장 절차: 백업 → pull → `npm ci`·`npm test` → 승인 → `pm2 restart crime-server`
- 재시작 뒤 `pm2 flush crime-server` 로 기존 `out.log`·`error.log` 의 평문 비우기(사용자 승인 항목, 사본 남기지 않음)
- 확인은 사용자가 자기 계정으로 로그인 1회 뒤 `pm2 logs crime-server --lines 20 --nostream` 을 눈으로 본다

## 5. 범위 밖 관찰 (판정은 브레인)

- `Server/routes/auth.js:6` 의 `router` 가 모듈 최상위 상수라 `createAuthRouter(pool)` 을 두 번 부르면 같은 라우터에 핸들러가 중복 등록되고 첫 번째 pool 클로저가 응답한다. 프로세스당 `createApp` 한 번인 서버 운용에는 영향이 없고, 테스트는 파일마다 별도 프로세스라 문제 없다. 이번 명세 범위(로그)가 아니어서 고치지 않았다.
- `git` 이 `auth.js` 에 "LF will be replaced by CRLF" 경고를 낸다. 저장소 블롭이 LF 이고 autocrlf 설정 때문이며 diff 는 1줄 삭제뿐이다.
