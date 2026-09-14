# 통합 명세: 로그인 씬 고아 커밋 복구 PR + EC2 배포 (Integration_2026-09-14_LoginRecoveryDeploy)

- 대상 브랜치: fix/login-scene-size
- 대상 이슈: 로그인 티켓(Jira 세션이 `summary ~ "로그인"` 으로 찾는다)
- 작성: `[브레인] CrimeScene`, 2026-09-14 (폰트 에셋 경로 정정 같은 날, 통합 세션 지적). 결과: 복구 PR #81. 담당: 기존 `[통합] PR #75 로그인 씬 충돌 해결` 세션.

## 편집 허용 파일

- `Assets/Jiho/Login.unity` (cherry-pick 으로만 변경, 텍스트 편집 금지)
- `Docs/Reviews/2026-09-13_Integration_LoginPR75.md` (배포·복구 기록 추가)

---

## 1. 배경

- 2026-09-14 12:39 사용자가 메인 트리의 `feat/Login-page` 에 커밋한 `1ca7691 "Size change"` 가 푸시되지 않은 채 PR #75 머지·브랜치 정리로 고아가 됐다. 내용: `Assets/Jiho/Login.unity` UI 4개의 `m_LocalScale` 1 → 2.868, `m_AnchoredPosition` 조정(16줄), 그리고 `Assets/etc/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF - Fallback.asset`(TMP 자동 갱신 잡음, 65줄).
- main 의 `Login.unity` 는 `1ca7691~1` 이후 변경이 없어 cherry-pick 이 깨끗하게 적용된다.
- PR #75 통합 명세 5장의 EC2 배포가 아직 실행되지 않았다(로그인 API 404). 이 세션의 SSH 가 분류기에 막혔던 상태.

## 2. 절차

### 2-1. 복구 PR

```bash
git fetch origin
git checkout -b fix/login-scene-size origin/main
git cherry-pick -n 1ca7691                          # 스테이징만
git restore --staged --worktree -- "Assets/etc/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF - Fallback.asset"   # 폰트 잡음 제외
git status --short                                  # Assets/Jiho/Login.unity 하나만 남아야 한다
git commit -m "[Fix] 로그인 씬 UI 크기·위치 조정 복구 (고아 커밋 1ca7691)"
git push -u origin fix/login-scene-size
gh pr create --base main ...                        # 6-6 형식. 본문에 "원 커밋 1ca7691(2026-09-14 12:39, 정서윤), 폰트 폴백 에셋 제외" 명시
```

- `1ca7691` 은 브랜치에 없고 reflog 에만 있다. `git cat-file -t 1ca7691` 로 존재를 먼저 확인한다. 없으면 `git reflog` 에서 `Size change` 를 찾는다.
- **머지하지 않는다.** `Assets/Jiho/` 변경이라 6-6 대로 사용자가 확인 후 직접 머지한다. PR 코멘트로 지호에게 "정서윤이 로그인 씬 UI 크기를 조정한 커밋" 임을 알린다.
- Unity 확인: MCP 로 `Login.unity` 를 열어 콘솔 에러 0 만 본다(저장 안 함).

### 2-2. EC2 배포 (PR #75 통합 명세 5장 그대로)

```bash
ssh ubuntu@15.165.65.99 "cd CrimeScene && git pull --ff-only && cd Server && npm ci && (grep -q '^JWT_SECRET=' .env || echo JWT_SECRET=$(openssl rand -hex 32) >> .env) && pm2 restart crime-server && pm2 logs crime-server --lines 20 --nostream"
```

- 확인: 외부에서 `POST /api/auth/login {}` → 400, `GET /api/interrogation/state/swan` → 200, `pm2 list` 재시작 카운트 증가 없음.
- SSH 가 분류기에 막히면 **우회하지 말고** 위 명령을 사용자에게 그대로 넘겨 실행하게 한 뒤, 사용자가 알리면 외부 확인만 한다.

### 2-3. 기록

- `Docs/Reviews/2026-09-13_Integration_LoginPR75.md` 끝에 "배포 결과"와 "고아 커밋 복구 PR #번호" 절을 추가해 docs PR 로 올리고 머지(`--admin`).
- 5단계: Jira 세션에 "PR #75 배포 완료, 복구 PR 번호" 전달.

## 3. 하지 말 것

- `Login.unity` 텍스트 편집, 다른 `Assets/Jiho/**` 변경, `CLAUDE.md` 수정, 복구 PR 머지, force push, 메인 트리 브랜치 전환(이 작업은 워크트리에서 한다).
