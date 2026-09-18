# S3 검증 보고: 로그인 요청 로그에서 비밀번호 제거 (PR #210, UNITY-220)

- 세션: `[S3 검증]`, 2026-09-18. 검증 전용 — 코드는 고치지 않았다
- 대상: PR #210 `fix/auth-log-masking`, head **`ce608c2`** (origin/main `87dc2b8` 기준). 명세 `Docs/Specs/Auth_Log_Masking.md`(PR #209 확정), S2 보고서 `Docs/Reviews/2026-09-18_S2_AuthLogMasking.md`
- 검증 트리: 워크트리 `cool-bose-8e64a9`, 브랜치 `docs/s3-auth-log-masking`(= `origin/fix/auth-log-masking` 위에 이 보고서만 추가). Node v24, `npm ci` 후 `npm test`
- 작업 상태: IMPLEMENTED → VERIFIED (S3). 채택 판단은 브레인

## 1. 변경 범위 (`git diff --stat origin/main...HEAD`)

```
 Docs/Reviews/2026-09-18_S2_AuthLogMasking.md |  57 ++++++++++++
 Server/routes/auth.js                        |   1 -
 Server/test/auth.test.js                     | 126 +++++++++++++++++++++++++++
 3 files changed, 183 insertions(+), 1 deletion(-)
```

명세 범위(`Server/routes/auth.js`, `Server/test/`)와 S2 보고서 외에 섞인 파일 없음. 담당 밖 파일 없음.

## 2. 검증 항목

| # | 항목 | 방법 | 결과 |
|---|---|---|---|
| F1 | `auth.js` diff 가 71행 삭제뿐인가 | `git diff origin/main -- Server/routes/auth.js` (아래 전문) | **통과.** 1줄 삭제, 추가·수정 없음 |
| F2 | `console.*` 인자에 `req.body`·`password`·`new_password`·`hashedPassword` 가 들어가는 줄이 0개인가 | `grep -n "console\."` 34줄과 `grep -nE "req\.body\|password\|new_password\|hashedPassword"` 15줄을 직접 대조 | **통과.** 교집합 0줄. `console` 줄 인자는 `reqId` 고정 문자열 또는 `error` 객체뿐. 민감 식별자는 구조 분해(16·75·140·181), 조건식, `bcrypt.hash/compare`, SQL 파라미터에만 등장 |
| F3 | 새 테스트 2건이 회귀를 잡는가 | 삭제한 줄을 71행에 임시 복원 → `node --test test/auth.test.js` → `git checkout -- Server/routes/auth.js` | **통과.** 2건 모두 실패. 실패 메시지: `로그인 로그에 비밀번호가 있다: [Login Request Received] {"username":"probe","password":"SECRET_PW_9x!"}`, `로그인(누락) 로그에 비밀번호가 있다: [Login Request Received] {"password":"SECRET_PW_9x!"}`. 복구 후 `git status` 깨끗 |
| F4 | `process.stdout.write` 통과(pass-through)가 다른 테스트 출력에 영향 없는가 | 전체 `npm test` | **통과.** 79 pass / 0 fail / 0 cancelled (S2 보고 77 → 79 와 일치). `captureOutput` 은 `finally` 에서 console 11개 메서드와 stdout/stderr write 를 원래 함수로 복원하므로 가로채기는 각 요청 구간에만 국한된다. 테스트 파일은 프로세스가 분리돼 다른 파일에는 원래부터 닿지 않는다 |
| F5 | S2 5장 관찰(모듈 최상위 `router`)이 이번 변경과 무관한가 | `auth.js:6`, `index.js:397`, `createAuthRouter` 호출처 확인 | **무관.** `router` 가 최상위 상수인 것은 main 에 이미 있던 구조이고 이번 diff 는 그 줄을 건드리지 않는다. 서버는 프로세스당 `createApp` 1회(`index.js:397`)라 영향 없음. 부수 관찰은 3장 |

### F1 — `auth.js` diff 전문

```diff
diff --git a/Server/routes/auth.js b/Server/routes/auth.js
index ace76ee..d207fb1 100644
--- a/Server/routes/auth.js
+++ b/Server/routes/auth.js
@@ -68,7 +68,6 @@ export default function createAuthRouter(pool) {
 
     // [2] 로그인 API (POST /api/auth/login)
     router.post('/login', async (req, res, next) => {
-        console.log('[Login Request Received]', req.body); 
         const reqId = `LOG_${Date.now().toString().slice(-4)}`;
         console.log(`\n--- [${reqId}] 로그인 요청 시작 ---`);
         console.time(`[${reqId}] 전체 처리 시간`);
```

### 테스트 설계 확인 (명세 3장 대조)

- 명세는 `console.log`·`console.error` 가로채기를 요구했고, S2 는 `time/timeEnd/timeLog/dir/table/trace/info/debug/warn` 과 `process.stdout/stderr.write` 까지 넓혔다. `auth.js` 가 `console.time*` 을 많이 쓰므로 넓힌 쪽이 맞다.
- 세 API(login·register·reset-password) 모두 정상 경로 1건 + 필수 값 누락 경로 1건. 응답 본문에도 비밀번호가 없는지까지 확인한다(명세보다 한 단계 더).
- 가짜 문자열(`SECRET_PW_9x!`, `NEW_SECRET_PW_7q!`)만 쓴다. 실제 계정·비밀번호 없음. 검증 세션도 실제 값을 쓰지 않았다.

## 3. 결함

**0건.**

부수 관찰(결함 아님, 판정은 브레인):
- `auth.test.js` 는 한 프로세스에서 `startServer()` 를 두 번 부르므로 모듈 최상위 `router` 에 핸들러가 두 벌 등록되고, 두 번째 테스트의 요청은 첫 번째 테스트의 fakePool 클로저가 처리한다. 두 fakePool 의 동작이 같아 결과에는 영향이 없지만, 나중에 테스트가 pool 별로 다른 응답을 기대하면 그때 드러난다. S2 5장 관찰과 같은 원인이며 이번 명세 범위 밖.
- `git` 의 "LF will be replaced by CRLF" 경고는 S2 보고대로 autocrlf 때문이고 blob 은 LF 그대로다(diff 1줄 삭제만 확인).

## 4. 의견

**통과.** 명세 2장(71행 삭제, 파일 전수 확인, `console.error(..., error)` 유지)과 3장(테스트 2건, 기존 전부 통과, 수 기록)을 그대로 만족한다. 변이 실험으로 테스트가 실효성 있음을 확인했다.

## 5. 통합이 실서버에서 볼 것 (명세 4장)

1. `206_server.md` 6장 절차: 백업 → pull → `npm ci` → `npm test`(79 pass) → 승인 → `pm2 restart crime-server`
2. 재시작 뒤 **`pm2 flush crime-server`** 로 기존 `out.log`·`error.log` 의 평문 비우기 — 사용자 승인 항목. 사본은 남기지 않는다(비밀번호가 들어 있다)
3. 확인은 사용자가 자기 계정으로 로그인 1회 뒤 `pm2 logs crime-server --lines 20 --nostream` 에 `[Login Request Received]` 줄과 비밀번호 문자열이 없는지 눈으로 본다. 세션은 비밀번호를 받지 않는다
4. `--- [LOG_xxxx] 로그인 요청 시작 ---` 줄은 그대로 남으므로 로그인이 들어온 사실 자체는 계속 확인할 수 있다
