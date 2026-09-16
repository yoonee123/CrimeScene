# 통합 보고서: 하네스 A 세션 규율 훅 (2026-09-14)

- 세션: `[통합] CrimeScene 하네스 A`, 워크트리 `sleepy-tesla-c7684b`, 브랜치 `feat/harness-session-rules`
- 입력: `Docs/Integration/Integration_2026-09-14_HarnessA.md` (대상 브랜치 `feat/harness-session-rules`, 편집 허용 `.claude/**`·`.gitignore`·`Docs/**`)
- 근거 보고서: `Docs/Reviews/2026-09-14_S2_HarnessA_Fix.md`, `Docs/Reviews/2026-09-14_S3_HarnessA_Fix.md`
- 결과: **PR #91 머지 완료** (머지 커밋 `9f3a72e`, 2026-09-14 14:52). 메인 트리 `main` 을 `git pull --ff-only` 로 맞춤. 대상 이슈 UNITY-198 A 단계 완료(B 단계 남음).

## 0. 결과 요약

| 항목 | 결과 |
|---|---|
| 브랜치 | `origin/main`(`996f5e8`, PR #90) 에서 `feat/harness-session-rules` 생성, `git cherry-pick 5857703 7448700 7e73e2b 65bd1c2` 충돌 없음 (`41433d7`·`028b730`·`ffc922f`·`ea1740e`) + S3 보고서 커밋 `49fd371` |
| 변경 범위 (`git diff --stat origin/main`) | 11개 파일, +4397: `.claude/**` 6개(`harness.json`, `settings.json`, `hooks/harness_lib.py`·`role.py`·`session_rules.py`, `hooks/tests/test_session_rules.py`), `.gitignore`, `Docs/Reviews/*` 4개. `Assets/**`·`Server/**`·`Packages/**`·`ProjectSettings/**` 없음 |
| 단위 테스트 | `python -m unittest discover -s .claude/hooks/tests -v` → **65/65 OK** (53.3 s) |
| JSON 유효성 | `settings.json`·`harness.json` 통과 (`harness.json` 은 utf-8 로 열어야 한다. cp949 기본 인코딩으로 열면 `_comment` 의 한글에서 실패하는데 파일 결함이 아니다) |
| 역할 선언 (명세 2-2) | cherry-pick 직후 훅이 붙음(직후 Bash 호출이 `harness.log` 에 세션 `5673d435` 로 기록). `.claude/.session` 을 `python -c` 로 생성 → `python .claude/hooks/role.py integration` → `role.py status` 바인딩 일치 |
| R3 차단 | `Assets/Jeong/Scripts/ChatManager.cs` Edit → 도구 결과에 `차단(R3): 통합 세션은 현재 브랜치 feat/harness-session-rules 의 통합 명세에 있는 ## 편집 허용 파일 절의 파일만 편집한다 … 이 브랜치의 명세: Integration_2026-09-14_HarnessA.md` 표시, 로그 `BLOCK R3` |
| R3 허용 | `.claude/settings.json` Edit → 로그 `ALLOW`, `Docs/Reviews/*` Write·`cp` → 통과 |
| 커밋 형식 | `git add <파일> && git commit -m "$(cat <<'EOF' … EOF)"` 한 줄이 통합 역할에서 통과 (G4·G8 검사 포함) |
| push · PR · merge | 통합 역할에서 `git push -u origin feat/…`, `gh pr create --base main`, `gh pr merge 91 --merge --delete-branch --admin` 모두 통과. 원격 브랜치 삭제됨(로컬 브랜치는 워크트리에 체크아웃 중이라 gh 가 건너뛰어 세션이 직접 `-D`) |
| R5 (머지 후, 메인 트리) | 아래 2장 |
| `permissions.allow` ssh 두 줄 | **미반영.** 훅은 `ALLOW` 였으나 Claude Code 자동 모드 분류기가 편집을 거부. 명세 2-3 4항대로 우회하지 않음 → 사용자가 직접 추가 (3장) |
| G11 실측 | allow 두 줄이 없어 명세 2-5 3항대로 생략 |
| 콘솔 에러·Play Mode | 해당 없음 (Unity 코드·씬 변경 없음) |

## 1. 절차 기록 (시간순, `harness.log` 근거)

1. 14:46 `git checkout -b feat/harness-session-rules origin/main` → cherry-pick 4개 충돌 없음. 이 시점부터 워크트리 `.claude/settings.json` 이 생겨 훅이 이 세션에 붙었다(다음 Bash 호출부터 로그 기록, 역할 `-`).
2. 14:47 `.claude/.session` 생성(세션 ID = 스크래치패드 폴더명 `5673d435-…`) → `role.py integration` → 로그 `role.py declare ALLOW ROLE 수동 선언`.
3. 14:47 S3 보고서 `cp` (원본과 `cmp` 동일) → 커밋 `49fd371`. 단위 테스트 65/65.
4. 14:49 R3 실측 2건(위 표).
5. 14:50 push, PR #91 생성. 사용자 채팅 승인 "머지" → 14:52 `gh pr merge 91 --merge --delete-branch --admin` → 메인 트리 `git pull --ff-only` (`9f3a72e`). 메인 트리에 `.claude/settings.json`·`harness.json`·`hooks/` 생성 확인.
6. 14:53~14:54 R5 실측(2장). 14:55 Jira 세션에 UNITY-198 전달(4장).

## 2. R5 실측 (메인 트리 통합 잠금)

- **1차 시도(잠금 없음, 측정 오류).** `cd <메인> && git checkout -b tmp/r5 && … && git checkout main` 을 **한 명령**에 넣었더니 훅이 같은 명령 안의 두 checkout 을 순서대로 판정해 잠금을 쓰고 바로 지웠다(`_branch_target` 은 `-b <이름>` 도 대상 브랜치로 읽는다). 결함이 아니라 측정 방식 문제.
- **2차(정상).** 명령 1: `git -C <메인> branch tmp/r5 && git -C <메인> checkout tmp/r5` → `C:\Unity\Workspace\CrimeScene\.claude\.integration_lock` 생성: `{"branch": "tmp/r5", "session_id": "5673d435-…", "tree": "c:/unity/workspace/crimescene", "at": "2026-09-14T14:54:05"}`. 명령 2: `git -C <메인> checkout main` → 파일 삭제 확인. `tmp/r5` 삭제, 메인 트리 `main`·클린.
- **다른 세션의 프롬프트 안내 문구는 이 세션에서 관찰할 수 없다.** 잠금이 있는 동안 훅이 붙은 다른 세션이 프롬프트를 보내야 보인다. 지금 열려 있는 브레인 세션(메인 트리, 머지 전 시작)은 훅이 로드되지 않았을 수 있으므로 재시작 뒤 다음 통합 때 확인한다.
- 로그는 hook 입력 `cwd`(이 워크트리)의 `harness.log` 에 남고 메인 트리 `harness.log` 는 생기지 않았다(명세 6-8 "상태 파일은 입력 cwd 의 저장소 루트" 와 일치. 잠금만 메인 트리에 쓴다).

## 3. 사용자 안내 (명세 2-5 1항)

1. **머지로 메인 트리에 훅이 생겼다.** 머지 전에 열린 세션(브레인 `CrimeScene 오케스트레이션 세션` 등)은 재시작하거나, `.claude/.session` 을 `python -c "open('.claude/.session','w').write('<세션 ID>')"` 로 만든 뒤 `python .claude/hooks/role.py <brain|s2|s3|integration>` 으로 선언해야 저장소 안 편집·git 쓰기가 된다. 새 세션은 첫 메시지를 `역할: [브레인]` 등으로 시작하면 자동 선언된다.
2. **`permissions.allow` ssh 두 줄은 사용자가 직접 추가한다.** `C:\Unity\Workspace\CrimeScene\.claude\settings.json` 의 `permissions.allow` 배열에 `"Bash(ssh crimescene-ec2 *)"`, `"Bash(ssh ubuntu@15.165.65.99 *)"`. 이 파일은 커밋 대상이므로 추가 후 통합 세션이 커밋한다(또는 사용자가 GitHub Desktop 으로 커밋하되, 메인 트리가 `main` 인지 확인).
3. 해제 변수(사용자가 셸에서만 켠다): `HARNESS_DISABLE=1`, `HARNESS_ALLOW_SCENE_EDIT`·`_TEAM_PATHS`·`_PROJECT_CONFIG`·`_CLEANUP`·`_MERGE_SCOPE`, `HARNESS_SKIP_SPEC_CHECK`. 1회용은 `python .claude/hooks/role.py allow <규칙> --once`.
4. 로그: `<트리>/.claude/harness.log` (탭 구분: 시각·세션·역할·도구·대상·ALLOW|BLOCK|ERROR·규칙). 상태: `python .claude/hooks/role.py status`, 잠금: `role.py lock` / `lock clear`.
5. Git Bash 가 없는 PC 는 `.claude/settings.local.json` 훅 항목에 `"shell": "powershell"`.

## 4. S3 통합 확인 목록 8건 결과 (S3 보고서 8장)

| # | 항목 | 결과 |
|---|---|---|
| 1 | 세션 재시작·자동 선언 문구 | 이 세션은 훅 통합 전 시작이라 SessionStart 문구는 못 봤다. 수동 선언 경로(`.session` + `role.py integration`)는 통과. `역할: [브레인]` 재선언 exit 2 표시는 미확인 → 다음 세션에서 |
| 2 | R3 | 통과 (0장). 명세 절 `## 편집 허용 파일` 을 훅이 읽어 `Integration_2026-09-14_HarnessA.md` 로 안내 |
| 3 | R5 | 통과 (2장). 다른 세션 안내 문구는 미관찰 |
| 4 | G11 허용 경로 | allow 두 줄 미반영으로 생략. 사용자 추가 후 `ssh crimescene-ec2 hostname` 1회 확인 필요 |
| 5 | R4 브레인 칩 배포 | 이 세션 범위 밖. 머지 후 브레인 첫 칩 배포에서 확인 |
| 6 | 커밋 형식 | 통과 (`git add … && git commit -m "$(cat <<'EOF' …)"`). 출력 파일은 스크래치패드·`Docs/Reviews` 로 |
| 7 | 시작 경고 | 이 세션에서는 settings 가 세션 도중 생겨 관찰 불가. 재시작 세션에서 확인 |
| 8 | 후속 S2 안내 | CLAUDE.md 6-8 에 반영됨(PR #90). 추가 없음 |

## 5. 워크트리·브랜치 정리 (명세 2-5 6항, 사용자 확인 대기)

`git cherry origin/main <브랜치>` 로 main 에 없는 커밋이 없음을 확인했다(패치 기준).

| 워크트리 | 브랜치 | 상태 | 판정 |
|---|---|---|---|
| `agitated-hamilton-cd9110` (S2 후속) | `claude/agitated-hamilton-cd9110` `65bd1c2` | 커밋 전부 main 에 포함, 미커밋 없음. 세션 `[S2 하네스A 후속]` 아직 열려 있음 | 제거 가능(세션 닫은 뒤) |
| `angry-bouman-25dcc4` (S3 재검증) | `claude/jovial-lichterman-9ce65e` `78f066a` | 커밋 포함, 미커밋 `2026-09-14_S3_HarnessA_Fix.md` 는 main 본과 `cmp` 동일. 세션 `[S3 재검증]` 열려 있음 | 제거 가능(세션 닫은 뒤) |
| `lucid-lumiere-6b5a83` (1차 S3) | `claude/lucid-lumiere-6b5a83` `932d402` | 커밋 포함, 미커밋 `2026-09-11_S3_HarnessA.md` 는 main 본과 줄바꿈(CRLF)만 다름 | 제거 가능 |
| `gifted-noether-b39305` (1차 S2) | 현재 `claude/confident-merkle-dfb005` `996f5e8` (1차 S2 브랜치 `claude/distracted-proskuriakova-602897` `aad80f7` 은 main 에 포함) | **`[브레인] Jira 관리 세션 2` 가 이 워크트리에서 실행 중** | **제거 보류.** 브랜치 `claude/distracted-proskuriakova-602897` 만 삭제 가능 |
| `sleepy-tesla-c7684b` (이 세션) | `docs/integration-harness-a-report` | 이 보고서 PR 후 | 세션 종료 후 제거 |

추가로 삭제 가능한 로컬 브랜치: `claude/angry-bouman-25dcc4`(`5ef2920`, main 포함), `claude/sleepy-tesla-c7684b`(`996f5e8` = 머지 전 main). 범위 밖(이 라운드 아님): `claude/bold-lamport-fe5f41`, `claude/peaceful-easley-06c720`.

## 6. 이월·후속

- 명세 12-7 이월(S3 🟡 2건): `cp`·`scp` 원본의 `.pem` 검사, `sftp`·`rsync`·`plink`.
- 사용자: allow 두 줄 추가(3장 2항) → 통합 세션 커밋 → G11 1회 실측.
- 브레인: 재시작 세션에서 확인 목록 1·5·7 확인, R5 다른 세션 안내 문구 확인, 하네스 B(팀 공용) 범위 결정.

## 7. Jira 반영 (워크플로 5단계)

`[브레인] Jira 관리 세션 2` 에 전달함(2026-09-14 14:55): UNITY-198 A 단계 완료(PR #91), B 단계 남음, 근거 보고서 경로. 갱신된 이슈 키: **UNITY-198** (A 단계 통합 완료 코멘트: PR #91·`9f3a72e`·S2/S3/통합 보고서 경로·B 단계 라운드 6 후. 상태는 관례대로 진행 중 유지).

- Jira 세션 회신(2026-09-14): 설명란에 "진행 현황 (2026-09-14)" 한 줄을 추가하는 편집은 그 세션의 분류기에 2회 막혀 **사용자 수동 처리**로 넘김(통합 세션에 대신 요청하지 않음).
- 같은 라운드에서 Jira 세션이 함께 갱신한 키(이 통합과 무관, 기록용): UNITY-202 신규 생성·완료(수첩 UI 메인 씬 통합 및 Tab 토글, 근거 PR #87), UNITY-201 코멘트(로그인 PR #75·#81 머지·EC2 배포 기록 + 미완 3건).
