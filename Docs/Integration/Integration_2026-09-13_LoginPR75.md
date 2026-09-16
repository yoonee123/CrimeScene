# 통합 명세: PR #75 로그인 씬 충돌 해결 (Integration_2026-09-13_LoginPR75)

- 대상 브랜치: feat/Login-page
- 대상 PR: #75 `[Feat] Login Scene 내 로그인, 회원가입, 계정 찾기 기능 구현 및 UI/UX 개선` (작성 지호 wlgh7453, 커밋 `425409b`, base `e982d3a` = 라운드 4·서버 v2 이전)
- Jira 대상 이슈: 로그인 기능 티켓 키 미확인 — 5단계에서 Jira 세션이 `project = UNITY AND summary ~ "로그인"` 으로 찾아 연결
- 작성: `[브레인] CrimeScene`, 2026-09-13. 입력: PR #75 diff·본문, `git merge-tree` 충돌 훅크, `Server/routes/auth.js`, `Server/package.json`(main), 배포 서버 응답
- 통합 세션 역할: 충돌을 해결한 머지 커밋을 **지호의 브랜치 `feat/Login-page` 에 푸시**해 PR #75 를 머지 가능 상태로 만든다. **머지는 하지 않는다.** 팀원 PR 이고 `Assets/Main`·`Assets/Jiho` 가 섞여 있어 6-6 대로 사용자가 에디터에서 확인 후 직접 머지한다.

---

## 0. 한 장 요약

| 충돌·문제 | 원인 | 결정 |
|---|---|---|
| `Server/index.js` | PR 은 v1 `index.js` 에 4줄(`import createAuthRouter`, `app.use('/api/auth', createAuthRouter(pool))`)을 더했는데 main 은 v2 로 재작성됨 | **main 의 v2 를 그대로 두고** 같은 4줄을 v2 구조(`createApp` 안, 주입된 `pool`)에 옮긴다 |
| `Server/package.json` 미변경 | `routes/auth.js` 가 `bcryptjs`·`jsonwebtoken` 을 import 하는데 의존성에 없음 → 머지·배포 시 서버 기동 실패 | `Server/` 에서 `npm install bcryptjs jsonwebtoken` 으로 `package.json`·`package-lock.json` 갱신 |
| `Assets/Main/Main_Scene.unity` | 지호 쪽 변경(2375/1242줄)은 GameObject 추가·삭제 0, 위치·앵커·크기 변경 0 = 재직렬화 잡음. 충돌 훅크는 라운드 4 `ResetTensionButton` 블록이 그쪽에 없어서 발생 | **main 쪽(ours) 전체 채택**, 지호 쪽 씬 변경은 버린다. 단 3-3 의 정규화 diff 로 "잡음뿐"을 먼저 확인 |
| `Assets/Logs.meta`, `Assets/Logs/*.log.meta` | Unity 로그 폴더가 `Assets/` 밑에 들어가 `.meta` 만 커밋됨 | PR 에서 제거, `.gitignore` 에 `/Assets/Logs/` 추가 |
| `users` 테이블 | PR 본문: "DB 접근을 해결하지 못해 실행해도 내용이 안 넘어올 수 있음". 테이블 DDL 이 PR 에 없음 | 통합 범위 밖. 지호(DB 담당, UNITY-195)가 만든다. 서버는 테이블 없이도 기동되며 `/api/auth/*` 만 500 |
| `JWT_SECRET` | `auth.js` 가 `process.env.JWT_SECRET \|\| 'your_jwt_secret_key'` | 배포 시 EC2 `Server/.env` 에 무작위 값 추가 (6장) |

---

## 1. 사실

- PR #75 변경 파일 14개: `Assets/Jiho/{Login.unity, Prefabs/AuthManager.prefab, Scripts/AuthDTO.cs, Scripts/AuthManager.cs}`(+meta), `Assets/Logs*.meta` 3개, `Assets/Main/Main_Scene.unity`, `Server/index.js`(+4), `Server/routes/auth.js`(+225, 신규).
- `auth.js`: ESM, `export default function createAuthRouter(pool)`, 라우트 `POST /register, /login, /find-id, /reset-password`, 테이블 `users(user_id, username, password_hash, nickname, real_name, phone_number, last_login_at)`. `router` 가 모듈 최상위라 `createAuthRouter` 를 두 번 부르면 같은 라우터에 핸들러가 중복 등록된다(테스트에서 `createApp` 을 여러 번 만들 때 해당, 동작에는 무해).
- `AuthManager.cs`: `serverBaseUrl = "http://15.165.65.99:3000"`(SerializeField, 규약 준수), 씬 전환(`LoadScene`) 없음. `ProjectSettings/EditorBuildSettings.asset` 미변경(빌드 씬 목록은 여전히 존재하지 않는 `SampleScene` 하나).
- 배포 서버: `POST /api/auth/login` → 404 (아직 배포 전). 기존 v2 API 전부 200.
- main 의 `Main_Scene.unity` 는 라운드 4(PR #65)에서 `ResetTensionButton`·`Text (TMP)` 가 추가됐고, 지호 브랜치에는 그 문자열이 0회.

---

## 2. 절차

작업 트리: 이 통합 세션의 워크트리(칩). 메인 트리는 마지막에 `git pull --ff-only` 만.

### 2-1. 브랜치 준비

```bash
git fetch origin
git checkout -b fix/login-pr75-merge origin/feat/Login-page
git merge origin/main
# 충돌: Server/index.js, Assets/Main/Main_Scene.unity
```

### 2-2. `Server/index.js` 해결 — main 버전 채택 후 4줄 이식

1. `git checkout --ours -- Server/index.js` 가 아니라 **`git checkout origin/main -- Server/index.js`** (병합 방향에 따라 ours/theirs 가 바뀌므로 명시).
2. 상단 import 묶음에 추가: `import createAuthRouter from "./routes/auth.js";`
3. `createApp(...)` 안, `express.json()`·`cors()` 미들웨어 등록 직후, 심문 라우트 등록 전에:
   ```js
   // 로그인·회원가입 라우터 (Server/routes/auth.js, PR #75). DB 풀은 createApp 에 주입된 것을 쓴다.
   app.use("/api/auth", createAuthRouter(pool));
   ```
   `pool` 이 `createApp` 의 인자 이름과 다르면 그 이름을 쓴다. `pool` 이 null 인 테스트에서도 `createAuthRouter` 는 생성 시점에 pool 을 쓰지 않으므로 통과한다.
4. `Server/routes/auth.js` 는 수정하지 않는다(지호 작성). 위 "중복 등록" 은 보고서에 참고로만 적는다.

### 2-3. 의존성

```bash
cd Server && npm install bcryptjs jsonwebtoken && cd ..
```

`package.json` `dependencies` 에 두 항목, `package-lock.json` 갱신. 다른 의존성 변경 없음을 `git diff -- Server/package.json` 으로 확인.

### 2-4. `Main_Scene.unity` 해결 — 잡음 확인 후 main 채택

1. 먼저 지호 쪽 변경이 잡음뿐인지 확인한다(라운드 2 통합 보고서의 씬 diff 정규화 요령). 기준: base `e982d3a` 대비 `origin/feat/Login-page` 의 씬 diff 에서 `--- !u!` 블록 추가·삭제 0, `m_LocalPosition`·`m_AnchoredPosition`·`m_SizeDelta`·`m_Name` 변경 0 이면 잡음. 브레인이 같은 방법으로 0 을 확인했다. 결과가 0 이 아니면 **멈추고 브레인에 보고**한다.
2. 잡음이면 `git checkout origin/main -- Assets/Main/Main_Scene.unity`.
3. 에디터에서 `Main_Scene` 을 열어 `InterPanel/ResetTensionButton` 이 있고 씬이 더럽혀지지 않는지(저장 안 함) 확인.

### 2-5. 로그 메타 제거

```bash
git rm -r --cached Assets/Logs.meta Assets/Logs
```
작업 폴더에 `Assets/Logs` 가 있으면 폴더째 지운다. `.gitignore` 에 `/Assets/Logs/` 와 `/Assets/Logs.meta` 추가(기존 `Logs/` 항목이 있으면 그 옆).

### 2-6. 커밋

`git add` 후 머지 커밋 완료. 메시지 첫 줄 `[Fix] PR #75 main 병합 충돌 해결 (index.js v2 이식, 의존성 추가, Main_Scene main 채택, Logs 메타 제거)`, 본문에 파일별 결정과 검증 결과, 마지막 줄 Co-Authored-By.

---

## 3. 검증 (푸시 전)

1. `cd Server && npm test` → 55/55 (기존 수 유지). `node --check index.js`, `node --check routes/auth.js`.
2. `.env` 없이 `node server.js` 스모크: 기동 로그 "심문 엔진 v2", `curl -X POST localhost:<PORT>/api/auth/login -d '{}'` → **400**(404 아님), `GET /api/interrogation/state/swan` → 200. `users` 테이블이 없으므로 register 는 500 이 정상.
3. Unity MCP(사용자가 MCP 서버를 켠 뒤): `refresh_unity` → 콘솔 컴파일 에러 0. `Assets/Jiho/Login.unity` 를 열어 콘솔 에러 없이 로드되는지, `AuthManager` 인스펙터 참조가 비어 있지 않은지(PR 본문의 주의 사항 2건). `Main_Scene` Play Mode 로 심문 1회 시작·종료(기존 기능 회귀 없음).
4. `git diff --stat origin/feat/Login-page` 로 이 세션이 더한 변경이 `Server/index.js`, `Server/package.json`, `Server/package-lock.json`, `Assets/Main/Main_Scene.unity`(main 과 동일), `.gitignore`, `Assets/Logs*` 삭제뿐인지 확인.

---

## 4. 푸시와 PR 갱신

1. `git push origin HEAD:feat/Login-page` (지호 브랜치에 머지 커밋 추가 → PR #75 가 자동 갱신, `mergeable` 이 MERGEABLE 로 바뀌는지 `gh pr view 75 --json mergeable` 로 확인).
2. PR #75 에 코멘트: 무엇을 왜 바꿨는지(2장 표), 지호가 할 일(`git pull` 후 작업, `users` 테이블 DDL 을 `Server/schema.sql` 에 추가, 빌드 씬 목록에 `Login.unity` 추가 여부는 팀 결정), 서버 배포는 머지 후 정서윤이 한다는 것.
3. **머지하지 않는다.** 사용자가 에디터에서 Login 씬과 Main_Scene 을 확인하고 직접 머지한다.
4. 임시 브랜치 `fix/login-pr75-merge` 는 로컬에서 삭제. 이 세션 워크트리는 사용자 확인 후 제거.

---

## 5. 머지 후 (사용자가 머지했다고 알리면)

1. EC2 배포: `ssh ubuntu@15.165.65.99` → `cd CrimeScene && git pull --ff-only && cd Server && npm ci` → `Server/.env` 에 `JWT_SECRET=<openssl rand -hex 32>` 추가 → `pm2 restart crime-server` → `pm2 logs crime-server --lines 20` 에서 기동 로그·재시작 0 확인 → 외부에서 `POST /api/auth/login {}` 400, `GET /api/interrogation/state/swan` 200.
2. 5단계 Jira 반영: `[브레인] Jira 관리 세션` 에 "PR #75 머지, 로그인 티켓 완료(테이블 DDL 은 미완), 근거 `Docs/Reviews/2026-09-13_Integration_LoginPR75.md`" 전달.
3. 통합 보고서 `Docs/Reviews/2026-09-13_Integration_LoginPR75.md`: 결정 표, 검증 원문, 배포 로그, 지호 전달 사항. `docs/*` PR 로 올리고 6-6 대로 머지.

---

## 6. 하지 말 것

- `Assets/Jiho/**` 파일 수정(로그인 씬·스크립트는 지호 소유). 문제가 보이면 PR 코멘트로.
- `Server/routes/auth.js` 수정.
- `Main_Scene` 을 에디터에서 저장(확인만).
- `gh pr merge 75`.
- `--force` 푸시. 지호가 그 사이 브랜치에 커밋했으면 `git pull --rebase` 가 아니라 다시 `git merge origin/feat/Login-page` 로 합친다.
