# 통합 보고서: PR #75 로그인 씬 main 병합 충돌 해결 (2026-09-13 ~ 09-14)

- 세션: `[통합]` 칩 워크트리 `angry-bouman-25dcc4`. 입력: `Docs/Integration/Integration_2026-09-13_LoginPR75.md` (대상 브랜치 `feat/Login-page`)
- 결과: 충돌 해결 커밋 `716f082` 를 지호 브랜치에 푸시 → PR #75 MERGEABLE → 사용자 승인("머지") 후 `gh pr merge 75 --merge --delete-branch --admin` → 머지 커밋 `4675344` (2026-09-14 03:47 UTC)
- 명세와 다른 점: 명세 4-3 은 "머지하지 않는다" 였으나, 사용자가 에디터 확인(Login 씬·AuthManager 참조·Main_Scene) 후 채팅에서 예외를 승인해 통합 세션이 머지했다. EC2 배포는 세션의 ssh 가 권한 분류기에 막혀 **미실행**(6장 명령을 사용자가 실행).

---

## 1. 결정 표

| 파일 | 충돌·문제 | 결정 | 확인 |
|---|---|---|---|
| `Server/index.js` | PR 은 v1 에 4줄 추가, main 은 v2 로 재작성 | `git checkout origin/main -- Server/index.js` 후 `import createAuthRouter from "./routes/auth.js";` 와 `createApp` 안 `express.json()`·`cors()` 직후 `app.use("/api/auth", createAuthRouter(pool));` 이식. `pool` 은 `createApp({ pool })` 주입값 | `node --check` 통과, 테스트 55/55 |
| `Server/package.json`, `package-lock.json` | `routes/auth.js` 가 `bcryptjs`·`jsonwebtoken` 을 import 하나 의존성 없음 | `npm install bcryptjs jsonwebtoken` → `bcryptjs ^3.0.3`, `jsonwebtoken ^9.0.3`. 다른 의존성 변경 없음 | `git diff -- Server/package.json` 2줄 추가 |
| `Assets/Main/Main_Scene.unity` | 지호 쪽 변경이 라운드 4 `ResetTensionButton` 블록과 충돌 | 정규화 diff 로 잡음 확인 후 `git checkout origin/main -- Assets/Main/Main_Scene.unity` | 2-1 참조 |
| `Assets/Logs.meta`, `Assets/Logs/*.log.meta` (3개) | Unity 로그 폴더 메타가 커밋됨 | `git rm -r --cached`, `.gitignore` 에 `/Assets/Logs/`·`/Assets/Logs.meta` 추가 | 머지 후 main 에 `Assets/Logs*` 없음 |
| `Server/routes/auth.js`, `Assets/Jiho/**` | 지호 소유 | 수정하지 않음 | PR 코멘트로 전달 |

### 2-1. Main_Scene 정규화 diff (base `e982d3a` → `origin/feat/Login-page`)

- `--- !u!` 블록 수 342 → 342, 추가·삭제 0
- `m_LocalPosition`·`m_AnchoredPosition`·`m_SizeDelta`·`m_Name` 변경 0
- 나머지 차이 9줄: 긴 문자열 줄바꿈 재직렬화, 스크롤바 런타임 값, TMP 해시 재계산 → 잡음으로 판정, main 채택

### 2-2. 최종 변경 범위 (`git diff --stat origin/main` at `716f082`)

지호 파일 9개(`Assets/Jiho/Login.unity`, `Prefabs/AuthManager.prefab`, `Scripts/AuthDTO.cs`, `Scripts/AuthManager.cs` + meta, `Server/routes/auth.js`) + `Server/index.js`(+4) + `Server/package.json`·`package-lock.json` + `.gitignore`. `Assets/Main`·`Assets/Jeong` 은 main 과 동일.

---

## 3. 검증 원문 요약

| 항목 | 결과 |
|---|---|
| `cd Server && npm test` | 55/55 통과 (기존 수 유지) |
| `node --check index.js`, `node --check routes/auth.js` | 통과 |
| `.env` 없이 `node server.js` 기동 | 기동 로그 "심문 엔진 v2" |
| `POST /api/auth/login {}` | 400 (404 아님 → 라우터 등록 확인) |
| `GET /api/interrogation/state/swan` | 200 |
| `POST /api/auth/register` | 500 (`users` 테이블 없음, 예상) |
| Unity 2022.3.62f3 배치모드 컴파일(워크트리, Library 신규 생성) | 종료 코드 0, `error CS` 0 |
| Unity MCP `read_console`(에디터, PR 헤드 425409b) | 에러 0 |
| 에디터 리컴파일(메인 트리 `716f082` 로 ff 후, Editor.log) | `Assembly-CSharp.dll` 재컴파일, `error CS` 0 |
| `Assets/Jiho/Login.unity` 로드·`AuthManager` 인스펙터 참조 | 사용자 확인: 에러 없음, 참조 모두 연결 |
| `Main_Scene` 열기 | 사용자 확인: 문제 없음 |
| `Main_Scene` Play Mode 심문 1회 | 심문 시작 200, 채팅 409 (4장 관찰, PR 과 무관) |

MCP 메모: UnityMCP 가 세션 시작 시 연결 실패해 도구가 로드되지 않았고, `http://127.0.0.1:8080/mcp` 에 curl JSON-RPC 로 직접 호출했다. 메인 트리 pull 뒤 도메인 리로드가 일어나자 Unity 쪽 브리지가 keep-alive 실패를 반복해(`ping not answered`) 컴파일 결과는 Editor.log 로 대체 확인했다. 사용자가 MCP 서버를 다시 켠 뒤에는 콘솔 읽기가 됐다.

---

## 4. Play Mode 관찰: 초기화 버튼 후 채팅 409 (PR #75 와 무관)

콘솔 순서: 심문 버튼 클릭 → `POST /api/suspects/interrogate` 200 (`resumed:true, session_active:true, questions_left 7`) → `[ChatManager] 긴장도 초기화: beautiful -> 10` (InterPanel `ResetTensionButton` → `POST /api/reset-tension`) → `POST /api/chat` **409** `NO_QUESTIONS_LEFT`.

원인: 서버 v2 `store.reset(id)` 가 긴장도만이 아니라 용의자 상태 전체(`session_active`, `sessions_used`, `questions_left`)를 초기값으로 되돌린다(`Server/lib/state.js` `reset`). 라운드 4 초기화 버튼(클라이언트 v1 기준)과 라운드 5 서버의 조합 문제로, `Docs/Handoff/Brain_Handoff_2026-09-11.md` 의 라운드 6 항목(409 를 통신 실패와 구분, 초기화 응답 처리)에 해당한다. 임시 대응: 초기화 버튼을 누른 뒤에는 닫기 → 용의자 재선택으로 새 세션을 시작한다.

브레인 제안(라운드 6 명세에 반영): (a) 클라이언트가 초기화 성공 후 `POST /api/interrogation/start` 를 다시 호출하거나, (b) 서버 `reset` 이 활성 세션은 유지하고 긴장도·기록만 되돌리도록 재정의. 결정은 브레인.

---

## 5. PR·머지 기록

- 푸시: `git push origin HEAD:feat/Login-page` (`425409b..716f082`, force 없음)
- PR #75 코멘트: https://github.com/yoonee123/CrimeScene/pull/75#issuecomment-5653298738 (변경 요약, 지호가 할 일)
- `gh pr view 75 --json mergeable` → MERGEABLE (`BLOCKED` 는 main 룰셋 bypass 표시)
- 머지: `gh pr merge 75 --merge --delete-branch --admin` → `4675344`, 원격 `feat/Login-page` 삭제
- 메인 트리: `main` 으로 전환 후 `git pull --ff-only` → `4675344`, 트리는 `716f082` 와 동일(에디터 리임포트 없음). 로컬 `feat/Login-page`·임시 `fix/login-pr75-merge` 삭제

---

## 6. 배포 (미실행, 사용자 수동)

세션의 `ssh ubuntu@15.165.65.99` 가 권한 분류기에 막혀 실행하지 못했다. 사용자가 실행할 명령:

```bash
ssh ubuntu@15.165.65.99
cd CrimeScene && git pull --ff-only && cd Server && npm ci
grep -q '^JWT_SECRET=' .env || echo "JWT_SECRET=$(openssl rand -hex 32)" >> .env
pm2 restart crime-server && pm2 logs crime-server --lines 20 --nostream
```

배포 후 외부 확인: `POST http://15.165.65.99:3000/api/auth/login {}` → 400, `GET /api/interrogation/state/swan` → 200. 배포 전 현재 응답: `/api/auth/login` 404.

---

## 7. 팀 전달

- 지호: `git pull` 후 작업(브랜치 `feat/Login-page` 는 삭제됨). `users(user_id, username, password_hash, nickname, real_name, phone_number, last_login_at)` DDL 을 `Server/schema.sql` 에 추가. `createAuthRouter` 가 모듈 최상위 `router` 를 재사용해 두 번 호출 시 핸들러가 중복 등록됨(테스트에서 `createApp` 다중 생성 시, 동작 무해). `Login.unity` 의 빌드 씬 목록 포함 여부는 팀 결정.
- 브레인: 4장 관찰을 라운드 6 클라이언트 v2 명세에 추가.

## 8. Jira

`[브레인] Jira 관리 세션` 에 2026-09-14 메시지 전달(머지 커밋, 미완 항목, 4장 관찰). 세션이 오프라인이라 회신 대기. 갱신된 이슈 키: (회신 후 추가)

---

## 9. 배포 결과 (2026-09-14, 사용자 수동 실행)

통합 세션의 ssh 가 권한 분류기에 막혀 6장 명령을 사용자가 직접 실행했다(브레인 세션 경유 보고).

| 단계 | 결과 |
|---|---|
| `git pull --ff-only` | `0419635` |
| `npm ci` | `bcryptjs`·`jsonwebtoken` 설치 확인 |
| `pm2 restart crime-server` | online, 재시작 카운트 2. 첫 시도는 `npm ci` 없이 재시작해 `ERR_MODULE_NOT_FOUND bcryptjs` 로 죽었다가 재설치 후 정상 |
| `JWT_SECRET` | `.env` 에 넣었는지 **⚠ 확인 필요**. 없으면 `auth.js` 기본값 `'your_jwt_secret_key'` 로 토큰이 서명되므로 `echo JWT_SECRET=$(openssl rand -hex 32) >> Server/.env && pm2 restart crime-server` |

외부 확인(통합 세션, 2026-09-14): `POST /api/auth/login {}` → 400 `{"success":false,"message":"아이디와 비밀번호를 입력해주세요."}`, `GET /api/interrogation/state/swan` → 200, `GET /api/suspects` → 200, `/` → "심문 엔진 v2" 기동 문구. `users` 테이블은 아직 없으므로 `/api/auth/register` 등 DB 접근 경로는 500 (지호 DDL 대기).

## 10. 고아 커밋 복구 PR #81

- 배경: 사용자가 2026-09-14 12:39 메인 트리 `feat/Login-page` 에 커밋한 `1ca7691 "Size change"` 가 푸시되지 않은 채 PR #75 머지·브랜치 정리로 빠졌다. 명세 `Docs/Integration/Integration_2026-09-14_LoginRecoveryDeploy.md`.
- 처리: 워크트리에서 `fix/login-scene-size` 를 origin/main 에서 만들고 `git cherry-pick -n 1ca7691`. `Assets/Jiho/Login.unity` 만 남기고(UI 4개 `m_LocalScale` 1 → 2.868, `m_AnchoredPosition` 조정, +8/-8) TMP 폰트 폴백 에셋은 제외. 명세의 에셋 경로 `Assets/TextMesh Pro/...` 가 실제 `Assets/etc/TextMesh Pro/...` 와 달라 첫 커밋 `0082054` 에 섞였고, force push 대신 되돌림 커밋 `5a44e17` 을 추가해 순 변경을 Login.unity 1개로 맞췄다(명세 경로는 PR #82 로 수정됨).
- PR: https://github.com/yoonee123/CrimeScene/pull/81 — 2026-09-14 **머지 커밋 `a894bdd`**. `Assets/Jiho/` 변경이지만 원 커밋이 사용자(정서윤) 본인 커밋의 복구라는 이유로 브레인이 이번 한 번만 6-6 예외를 두었고, 사용자가 통합 세션 채팅에서 "머지" 로 승인해 `gh pr merge 81 --merge --delete-branch --admin` 으로 머지했다(PR 코멘트에 예외 사유 기록). 에디터 MCP 확인은 메인 트리가 `main` 이라 변경본을 열 수 없어 미실행. 머지 후 메인 트리 ff(`a894bdd`).
