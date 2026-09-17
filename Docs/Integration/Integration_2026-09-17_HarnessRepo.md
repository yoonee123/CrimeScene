# 통합 명세: 하네스 저장소 머지·설치 확인과 CrimeScene 하네스 문서 정리 (UNITY-217)

- 대상 브랜치: `docs/unity-217-harness-docs-move`
- 작성: `[브레인] CrimeScene` 세션, 2026-09-17
- 입력: `Docs/Specs/Harness_Repo.md`(특히 7·9·10장), 하네스 저장소의 S2 보고(`Docs/Reviews/2026-09-17_S2_HarnessRepo.md`, PR #1 브랜치)와 S3 보고(`C:/Unity/Workspace/claude-harness/.claude/worktrees/upbeat-poitras-e18d93/Docs/Reviews/2026-09-17_S3_HarnessRepo.md`, 조건부 통과·검증 커밋 `9152dff`)
- 이 통합은 **두 저장소**에 걸친다. A 부는 하네스 저장소 `yoonee123/claude-harness`(PR 머지와 설치 확인), B 부는 CrimeScene(문서 PR), C 부는 정리다. **순서를 지킨다: A 가 전부 끝난 뒤에 B 를 시작한다** — 새 저장소에 정본이 들어가 설치까지 확인되기 전에는 CrimeScene 에서 지우지 않는다
- 이 세션은 CrimeScene 칩 워크트리에서 열린다(cwd 를 바꿀 수 없다). 하네스 저장소는 `git -C C:/Unity/Workspace/claude-harness …` 와 `gh … -R yoonee123/claude-harness` 로 다룬다. CrimeScene 메인 트리는 `main`(2026-09-17 저녁 확인)이어야 한다 — 아니면 멈추고 보고한다
- 머지 명령은 **숫자를 직접 적은 한 줄**로 한다. Git Bash 에서 `MSYS_NO_PATHCONV=1` 을 켠 채 `/c/…` 로 python 을 부르지 않는다. 훅 CLI 는 `C:/Users/User/.claude/hooks/task_guard.py`. `origin/main:.claude/…` 처럼 `:.` 이 든 인자는 경로 변환으로 깨진다
- **등록된 훅·홈 파일은 쓰지 않는다.** `install.ps1` 은 사용자가 실행한다. 통합이 실제 홈을 대상으로 실행해도 되는 것은 `verify.ps1`(읽기 전용)과 `install.ps1 -WhatIf` 뿐이다

## 편집 허용 파일

CrimeScene (브랜치 `docs/unity-217-harness-docs-move`):

- 삭제 9개: `Docs/Harness/Harness_Thin.md`, `Harness_Guide.md`, `Harness_Overview_2026-09-17.pdf`, `Harness_HowTo_2026-09-17.pdf`, `make_harness_overview_pdf.py`, `make_harness_howto_pdf.py`, `Harness_Session_Rules.md`, `Harness_Core_Portable.md`, `Harness_UserScope_Hooks.md`
- 신규: `Docs/Harness/README.md`, `Docs/Reviews/2026-09-17_Integration_HarnessRepo.md`(보고서)
- 수정: `CLAUDE.md`, `Docs/README.md`, `Docs/SUMMARY.md`, `Docs/Specs/Task_Guard.md`, `Docs/Specs/Task_Guard_Hardening.md`

하네스 저장소: **파일을 편집하지 않는다.** 하는 것은 PR 머지, 메인 트리 `git pull --ff-only`, 정리(C 부)뿐이다.

그 외 파일, 특히 `~/.claude/` 아래, 두 저장소의 `.claude/`, `GEMINI.md`, `Docs/Harness/Teammate_CLI_Guide.md`, `Docs/Reviews`·`Docs/Integration`·`Docs/Handoff` 의 기존 기록, 코드·씬은 건드리지 않는다.

---

## A. 하네스 저장소 — 머지와 설치 확인

### A-1. 착수 확인

1. `python C:/Users/User/.claude/hooks/task_guard.py status` 원문 — UNITY-217 **VERIFIED** 기대. 아니면 멈춘다.
2. `gh pr view 1 -R yoonee123/claude-harness --json state,headRefOid,mergeable,files` — `OPEN`, **`headRefOid` 가 `9152dffbd8e625bff97ca63968ef99d8b652c30e`**(S3 가 검증한 커밋), 변경 파일에 `.claude/`·`.gitignore` 없음. **head 가 다르면 멈추고 보고한다** — 검증되지 않은 커밋이 올라온 것이다.
3. 문서 PR(브랜치 `docs/harness-repo-s3-fixes`, 번호는 `gh pr list -R yoonee123/claude-harness` 로 확인. 아래에서 #2 라 부른다)이 열려 있는지. 없으면 S2 가 아직 준비 중이다 — 사용자에게 알리고 기다린다.
4. #2 의 범위를 기계적으로 확인한다: `git -C C:/Unity/Workspace/claude-harness fetch origin` 뒤 `git -C C:/Unity/Workspace/claude-harness diff --stat 9152dff origin/docs/harness-repo-s3-fixes`. 허용되는 파일은 `Docs/Harness/make_harness_overview_pdf.py`, `Docs/Harness/Harness_Overview_2026-09-17.pdf`, `Docs/HISTORY.md`, `README.md`, `Docs/Reviews/2026-09-17_S3_HarnessRepo.md`(신규), `Docs/Reviews/2026-09-17_S2_HarnessRepo.md` 뿐이다. 그리고 `git -C … diff --stat 9152dff origin/docs/harness-repo-s3-fixes -- home install.ps1 verify.ps1 .gitattributes .claude .gitignore` 가 **비어 있어야 한다.** 들여온 S3 보고서가 원문과 같은지: `git -C … show origin/docs/harness-repo-s3-fixes:Docs/Reviews/2026-09-17_S3_HarnessRepo.md | sha256sum` 과 S3 워크트리 파일의 sha256(줄 끝이 달라 다르면 `tr -d '\r'` 로 정규화해 다시 비교). 범위를 벗어나면 #2 는 머지하지 않고 보고한다(#1 은 계속 진행).
5. 착수 전이: `python C:/Users/User/.claude/hooks/task_guard.py set UNITY-217 INTEGRATION_READY --role integration`

### A-2. PR #1 머지 — 사용자 승인 뒤

1. 채팅에 보고하고 승인을 기다린다: S3 판정(조건부 통과, 결함은 문서 2건이고 #2 에서 처리), 테스트 36건, 지문 일치, 민감 파일 0건, `git diff --stat` 범위(22 files, `.claude/`·`.gitignore` 없음), 저장소 PRIVATE. **사용자가 "머지" 라고 하면** 아래 한 줄. 이 승인은 #1 하나에 한한다.
   ```
   gh pr merge 1 -R yoonee123/claude-harness --merge --delete-branch
   ```
   (룰셋이 없어 `--admin` 은 붙이지 않는다. CrimeScene cwd 에서 실행하므로 G-task 가 UNITY-217 의 상태를 본다.) 훅이 막으면 원문을 보고하고 멈춘다 — 우회하지 않는다.
2. **#2 머지** — 문서 PR 이라 하네스 저장소 `CLAUDE.md` 의 머지 범위에 따라 승인 없이 머지해도 된다. #1 머지 뒤 `gh pr view <#2 번호> -R yoonee123/claude-harness --json files,mergeable` 로 diff 가 A-1-4 의 파일만 남았는지 다시 보고:
   ```
   gh pr merge <#2 의 숫자를 직접 적는다> -R yoonee123/claude-harness --merge --delete-branch
   ```
3. 하네스 저장소 메인 트리를 맞춘다: `git -C C:/Unity/Workspace/claude-harness status -sb`(깨끗한 `main` 인지) → `git -C C:/Unity/Workspace/claude-harness pull --ff-only`. 그 뒤 **메인 트리의 작업 트리 파일**로 다섯 지문을 잰다 — 훅 넷이 `ece92b668cf7`·`2f660c988838`·`93447aecb1af`·`3cde187f1e1e`, `home/CLAUDE.md` 가 `97e3de31f5d5`. `git -C … ls-files --eol home` 이 전부 `w/lf` 인지. **다르면 설치를 요청하지 말고 멈춘다.**

### A-3. 설치 — 사용자가 한다

1. 통합이 먼저 계획을 보여 준다(쓰기 없음): `powershell -NoProfile -ExecutionPolicy Bypass -File C:/Unity/Workspace/claude-harness/install.ps1 -WhatIf`. 기대: `OVERWRITE CLAUDE.md`, 훅 넷 `SAME`. **훅이 `OVERWRITE` 로 나오면 멈춘다.**
2. 사용자에게 아래를 PowerShell 에서 실행해 달라고 요청한다(폴더 이동 포함, 한 블록에 한 명령):
   ```
   cd C:\Unity\Workspace\claude-harness
   ```
   ```
   powershell -NoProfile -ExecutionPolicy Bypass -File install.ps1
   ```
   바뀌는 것은 `~/.claude/CLAUDE.md` 하나이고(경로 참조 다섯 곳과 머리말 — 규칙 문장은 그대로, S3 항목 2), 기존 파일은 `~/.claude/harness-backup-<시각>/` 에 백업된다고 알려 준다.
3. 사용자가 끝났다고 하면 확인한다:
   - `powershell -NoProfile -ExecutionPolicy Bypass -File C:/Unity/Workspace/claude-harness/verify.ps1` → `RESULT: OK`, **exit 0**
   - 홈 다섯 파일 지문: 훅 넷은 그대로, `CLAUDE.md` 는 `97e3de31f5d5`
   - `python -m unittest discover -s C:/Users/User/.claude/hooks/tests -v` 끝 세 줄(36건 OK)
   - `~/.claude/hooks/notify_done.ps1` 과 `settings.json` 은 설치가 건드리지 않았는지(수정 시각). 이 둘은 사용자가 따로 넣은 알림 훅이고 범위 밖이다
4. 사용자에게 PDF 두 개(`C:/Unity/Workspace/claude-harness/Docs/Harness/*.pdf`)를 한 번 열어 봐 달라고 한다(S3 가 Read 도구로는 정상 확인했다. 눈으로 본 적은 없다).

A 가 여기까지 통과해야 B 로 간다.

---

## B. CrimeScene — 문서 PR

이 세션의 워크트리에서 origin/main 기준으로 브랜치 `docs/unity-217-harness-docs-move` 를 만든다.

### B-1. 삭제와 안내문

1. "편집 허용 파일"의 9개를 `git rm` 한다. 지우기 전에 9개 각각이 하네스 저장소 `8f1d7e6`(원본 그대로 들여온 커밋)의 blob 과 같은지 한 번 더 확인한다(S3 항목 3 이 확인했다 — 줄 끝을 정규화해 비교). **다른 파일이 있으면 지우지 말고 보고한다.**
2. `Docs/Harness/README.md` 신설(짧게): 하네스 문서·규약·훅의 정본은 2026-09-17 에 `github.com/yoonee123/claude-harness`(비공개, 로컬 `C:/Unity/Workspace/claude-harness`)로 옮겼다 / 옮긴 파일 9개의 이름과 새 위치(`Docs/Harness/` 같은 상대 경로), 들여온 커밋 `8f1d7e6`·머지 커밋 해시 / 이 저장소의 이력은 `git log -- Docs/Harness/` 로 남아 있다 / 이 폴더에 남는 것은 `Teammate_CLI_Guide.md`(팀원용) / 이 프로젝트의 **값**은 계속 저장소 `CLAUDE.md`·`.claude/guard.json`·`.claude/settings.json` 에 있다 / 팀원은 비공개 저장소를 읽을 수 없다 — 팀원이 읽을 문서는 `Teammate_CLI_Guide.md` 와 저장소 `CLAUDE.md` 다 / `Docs/Reviews`·`Integration`·`Handoff`·`Specs/Task_Guard*.md` 의 옛 경로(`Docs/Harness/Harness_*.md`)는 시점 기록이라 고치지 않았고, 하네스 저장소의 같은 상대 경로로 읽으면 된다.

### B-2. 경로 수정 (브레인 실측, origin/main `588f517` 기준 줄 번호)

표기: 처음 나올 때 "하네스 저장소(`github.com/yoonee123/claude-harness`, 로컬 `C:/Unity/Workspace/claude-harness`)", 그 뒤로는 "하네스 저장소의 `Docs/Harness/…`".

| 파일 | 곳 | 고칠 것 |
|---|---|---|
| `CLAUDE.md` | 머리말 | 규약 정본이 `~/.claude/CLAUDE.md` 라는 문장에 "(정본은 하네스 저장소 `home/CLAUDE.md`, 홈은 설치본)" 을 덧붙인다 |
| `CLAUDE.md` | 36행 | `Docs/Harness/Harness_Thin.md` → 하네스 저장소의 … |
| `CLAUDE.md` | 48행 | "`Harness/` 는 프로젝트와 무관한 이식 대상이다" → 하네스 문서는 하네스 저장소로 옮겼고 `Harness/` 에는 안내문과 팀원 CLI 가이드만 남는다 |
| `CLAUDE.md` | 62·63·65행(문서 지도) | 설명서 PDF·가이드·설계 정본 세 행을 하네스 저장소 경로로. 64행(팀원 CLI 가이드)은 그대로. 개요 PDF 행이 없으면 추가하지 않는다 |
| `Docs/README.md` | "저장소 구조" 그림과 표 | `~/.claude/` 줄에 "설치본 — 정본은 하네스 저장소" 를 반영 |
| `Docs/README.md` | 51행 | "훅은 … `git_guard.py` 하나뿐" 은 낡았다 → 홈의 `git_guard.py`·`task_guard.py` 둘(정본은 하네스 저장소 `home/hooks/`). 참조 `Harness/Harness_Thin.md` → 하네스 저장소의 … |
| `Docs/README.md` | 60행 | `Harness/Harness_Thin.md` 8-1 → 하네스 저장소의 … |
| `Docs/README.md` | 77·88행(폴더 그림·수명 표) | `Harness/` 설명을 "안내문 + 팀원 CLI 가이드"로. "발표 후 하네스 전용 저장소로 승격할 때 이력을 붙인다" 류의 문장은 "2026-09-17 승격 완료"로 |
| `Docs/README.md` | 109행 | "강제하는 훅은 `Harness/Harness_Session_Rules.md`" 는 폐기 문서를 가리킨다 → 하네스 저장소의 `Docs/Harness/Harness_Thin.md` |
| `Docs/README.md` | 118~121·155행(문서 표) | 118행(팀원 가이드)은 그대로. 119~121·155행은 지우고 "하네스 문서는 하네스 저장소로 옮겼다 → `Harness/README.md`" 한 행으로 |
| `Docs/SUMMARY.md` | 80행 | 하네스: 정본은 하네스 저장소. 이 저장소에는 값(`CLAUDE.md`·`.claude/`)과 팀원 CLI 가이드만 |
| `Docs/Specs/Task_Guard.md` | 8·9행 | 설계 정본·사용법 문서 경로 → 하네스 저장소의 … |
| `Docs/Specs/Task_Guard_Hardening.md` | 10행 | 같은 방식. 54행 등 경위 서술은 고치지 않는다 |

고친 뒤 확인: `grep -rn "Harness_\|Docs/Harness\|Harness/" CLAUDE.md Docs/README.md Docs/SUMMARY.md Docs/Specs/Task_Guard.md Docs/Specs/Task_Guard_Hardening.md` 의 남은 줄이 전부 (a) 하네스 저장소를 명시했거나 (b) `Harness/README.md`·`Teammate_CLI_Guide.md` 를 가리키는지. `python C:/Users/User/.claude/hooks/task_guard.py status` 에 WARN 이 없는지(명세 front matter 를 건드리지 않았는지). `GEMINI.md` 는 남는 파일(`Teammate_CLI_Guide.md`)을 가리키므로 고치지 않는다.

### B-3. 커밋·PR·머지

1. 커밋 `[Docs] 하네스 문서를 claude-harness 저장소로 이전: 삭제·안내문·참조 수정 (UNITY-217)`. PR 은 `gh pr create --base main`, 템플릿 형식, `git diff --stat origin/main` 범위 기재.
2. `Docs/`·`CLAUDE.md` 만 바꾸는 `docs/*` PR 이므로 승인 없이 머지한다. **머지 전에 워크트리를 다른 브랜치로 옮긴다**(`--delete-branch` 가 현재 브랜치를 지우면 워크트리가 `main` 으로 옮겨져 메인 트리와 충돌한다): `gh pr merge <숫자> --merge --delete-branch --admin`
3. 메인 트리: `git -C C:/Unity/Workspace/CrimeScene status -sb` 가 깨끗한 `main` 이면 `git -C C:/Unity/Workspace/CrimeScene pull --ff-only`. 깨끗하지 않으면 건드리지 말고 보고한다.
4. 전이: `python C:/Users/User/.claude/hooks/task_guard.py set UNITY-217 INTEGRATED --role integration`

보고서 `Docs/Reviews/2026-09-17_Integration_HarnessRepo.md` 는 B-3-1 의 PR 에 함께 넣거나(그때까지의 결과), 머지 뒤 별도 `docs/*` PR 로 올린다. 필수 절: A·B·C 각 단계의 명령과 원문 발췌, 머지된 PR 번호·커밋, 설치 뒤 지문, **`## Jira`**(UNITY-217 → 완료 전이 요청. 근거: 이 보고서. Jira 세션이 없으므로 브레인이 처리한다), **`## 문서 영향`**, 정리 결과.

`## 문서 영향` 에 반드시 적을 것: (1) Portfolio 저장소 `CLAUDE.md` "하네스" 절이 CrimeScene 저장소의 `Docs/Harness/Harness_Thin.md` 를 가리킨다 → 하네스 저장소 경로로(Portfolio 브레인 세션 몫) (2) CrimeScene 메모리·인계서의 옛 경로(브레인 몫) (3) 그 밖에 통합 중 발견한 것.

---

## C. 정리 (7단계)

커밋되지 않은 파일이 남아 있으면 **지우지 말고 무엇이 남았는지 보고한다.** `git worktree remove` 가 실패하면(열린 세션이 cwd 로 잡고 있거나 긴 경로) 경로를 모아 사용자에게 수동 삭제를 요청한다. `branch -D`·`rm -rf` 는 쓰지 않는다 — `git branch -d` 가 거부하면 보고한다.

CrimeScene:

- 워크트리 `docs-harness-final`(앞 브레인), `relaxed-pike-f4555e`(부트스트랩 칩)와 그 브랜치(`docs/handoff-harness-repo`, `claude/relaxed-pike-f4555e`). 그 밖에 머지가 끝난 로컬 브랜치(`claude/goofy-lewin-09e5e5`, `docs/*` 잔여, `Design-chat-ui`, `fix/notebook-inventory`)는 `git branch -d` 로. `branch -d` 는 HEAD 가 origin/main 인 워크트리에서 실행해야 "머지됨"으로 판정된다
- **`goofy-lewin-09e5e5` 는 지우지 않는다** — 브레인 세션이 아직 쓰고 있다(현재 브랜치 `claude/silly-bose-816365`). 브레인이 DONE·인계를 끝낸 뒤 사용자가 세션을 보관하고 지운다. 보고서에 "남김"으로 적는다
- 원격: `origin/claude/elegant-poitras-04e6f7`(앞 라운드 잔여)는 지운다. **`origin/Design-chat-ui`·`origin/fix/notebook-inventory` 는 팀원 브랜치다 — 지우기 전에 사용자에게 묻는다.** 다른 팀원 브랜치는 건드리지 않는다
- 이 통합 세션 자신의 워크트리는 세션이 끝난 뒤 사용자가 지운다

하네스 저장소:

- S3 워크트리 `upbeat-poitras-e18d93` 에는 추적되지 않은 S3 보고서가 있다. #2 에 들어간 사본과 같음을 A-1-4 에서 확인했으면 그 파일을 지우고 워크트리를 제거한다. S2 워크트리 `epic-herschel-ef9815` 는 S2 세션이 cwd 로 잡고 있어 실패할 수 있다 — 실패하면 경로를 보고한다(사용자가 세션 보관 뒤 삭제)
- 머지된 로컬 브랜치(`feat/UNITY-217-harness-repo`, `docs/harness-repo-s3-fixes`, `claude/*`)는 `git -C C:/Unity/Workspace/claude-harness branch -d`

끝나면 채팅에 요약하고 사용자에게 "통합 완료, 브레인 세션에 알려 달라"고 안내한다. 후속 칩은 띄우지 않는다.
