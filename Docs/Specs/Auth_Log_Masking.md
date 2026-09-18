---
task: UNITY-220
role: S2
---
# 명세: 로그인 요청 로그에서 비밀번호 제거 (auth.js 로그 마스킹)

- 작성: `[브레인] CrimeScene` 세션, 2026-09-18. **상태: 확정.** 근거: 2026-09-18 통합 세션 관찰(EC2 pm2 `out.log` 에 로그인 비밀번호 평문), `Docs/206_server.md` 7장 K
- Jira **UNITY-220**. 담당 정서윤. 범위: **`Server/routes/auth.js`, `Server/test/`** 만. API 응답·클라이언트 무변경

## 1. 원인 (2026-09-18 조사)

`Server/routes/auth.js:71` — 로그인 핸들러 첫 줄이 요청 본문 전체를 찍는다:

```js
console.log('[Login Request Received]', req.body);
```

`req.body` 에 `password` 가 있으므로 pm2 `out.log` 에 평문으로 남는다. 다른 로그 줄(`[reqId] 실패: …`, `console.error(..., error)`)은 본문을 찍지 않는다. 회원가입·비밀번호 재설정 핸들러는 본문을 통째로 찍는 줄이 없다.

## 2. 변경 (확정)

1. `auth.js:71` 을 **삭제**한다. 필요하면 대신 `console.log(\`[${reqId}] 로그인 요청: username=${username}\`)` 처럼 **아이디만** 남긴다(그 아래 73행의 "요청 시작" 로그가 이미 있으므로 삭제만으로 충분하다 — S2 재량)
2. 파일 전체에서 `req.body` 를 통째로 로그·에러 메시지에 넣는 곳이 더 없는지 확인한다(회원가입·아이디 찾기·재설정 포함). 있으면 같은 방식으로 제거
3. `console.error(..., error)` 는 그대로 둔다(DB 에러 객체에 비밀번호가 들어가지 않는다)

## 3. 테스트 (`Server/test/api.test.js` 또는 새 `auth.test.js`)

- 테스트 앱(`createApp` + fakePool)에서 `console.log`·`console.error` 를 가로챈 뒤 `POST /api/auth/login {username:"probe", password:"SECRET_PW_9x!"}`(fakePool 은 `users` 조회에 빈 결과 → 401/404 "존재하지 않는 유저" 경로) → 가로챈 출력 전체에 `SECRET_PW_9x!` 가 **없다**. 회원가입(`/api/auth/register`)·재설정(`/api/auth/reset-password`)도 같은 방식으로 한 건씩(필수 값 누락 경로여도 된다 — 본문을 찍지 않는지만 본다)
- 기존 테스트 전부 통과. 테스트 수 전/후 기록

## 4. 배포 (통합 지시서에 적을 것)

- `206_server.md` 6장 절차(백업 → pull → `npm ci`·`npm test` → 승인 → `pm2 restart crime-server`)
- **재시작 뒤 `pm2 flush crime-server`** 로 기존 `out.log`·`error.log` 의 평문을 비운다(사용자 승인 항목). 그 전에 로그가 필요하면 `~/backup-<날짜>-authlog/` 에 옮겨 두지 말고 그냥 지운다(비밀번호가 들어 있으므로 사본을 남기지 않는다)
- 확인: 실제 계정으로 로그인 1회 → `pm2 logs crime-server --lines 20 --nostream` 에 비밀번호 문자열이 없다(사용자가 자기 비밀번호로 눈으로 확인 — 세션은 비밀번호를 받지 않는다)

## 5. 범위 밖

- JWT 검증 API, `users` 테이블 스키마, 로그인 UI(한지호)
