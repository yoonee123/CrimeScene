# 통합 보고: 하네스 저장소 머지·설치 확인과 CrimeScene 하네스 문서 정리 (UNITY-217)

- 세션: `[통합]`, 2026-09-17, CrimeScene 칩 워크트리 `upbeat-shtern-0ba786`
- 입력: `Docs/Integration/Integration_2026-09-17_HarnessRepo.md` (대상 브랜치 `docs/unity-217-harness-docs-move`)
- 결과: **통합 완료.** 머지된 PR 세 건 — 하네스 저장소 #1(`b9879d3`)·#2(`bcc976e`), CrimeScene #155(`6473023`). 작업 상태 `VERIFIED → INTEGRATION_READY → INTEGRATED`. DONE 은 브레인 몫
- 순서: A(하네스 저장소) 전부 통과 → B(CrimeScene 문서 PR) → C(정리). A 가 끝나기 전에는 CrimeScene 에서 아무것도 지우지 않았다

## A. 하네스 저장소 `yoonee123/claude-harness`

### A-1. 착수 확인

```
$ python C:/Users/User/.claude/hooks/task_guard.py status
  UNITY-217  VERIFIED     (S3, 2026-09-17T20:28)
```

| 확인 | 결과 |
|---|---|
| PR #1 | `OPEN`·`MERGEABLE`, `headRefOid` = `9152dffbd8e625bff97ca63968ef99d8b652c30e` (S3 검증 커밋과 일치). 22 files, `.claude/`·`.gitignore` 없음 |
| 저장소 가시성 | `PRIVATE` |
| 문서 PR | #2 (`docs/harness-repo-s3-fixes`) 열려 있음 |
| #2 범위 `git diff --stat 9152dff origin/docs/harness-repo-s3-fixes` | 6 files — `Docs/HISTORY.md`, `Docs/Harness/Harness_Overview_2026-09-17.pdf`, `Docs/Harness/make_harness_overview_pdf.py`, `Docs/Reviews/2026-09-17_S2_HarnessRepo.md`, `Docs/Reviews/2026-09-17_S3_HarnessRepo.md`(신규), `README.md`. 전부 허용 목록 안 |
| 금지 경로 diff (`home install.ps1 verify.ps1 .gitattributes .claude .gitignore`) | 비어 있음 |
| #2 의 커밋 | `9152dff` 위 4개 (`050c44f`·`bfce024`·`1042023`·`79d891a`), merge-base `9152dff` |
| 들여온 S3 보고서 | sha256 `7756c8ae…dc3e73` — 브랜치 blob 과 S3 워크트리 원문이 정규화 없이 일치 |
| CrimeScene 메인 트리 | `## main...origin/main`, 깨끗함 |

```
$ python C:/Users/User/.claude/hooks/task_guard.py set UNITY-217 INTEGRATION_READY --role integration
ALLOW UNITY-217 INTEGRATION_READY (integration)
```

### A-2. 머지

- 채팅에 검증 결과(S3 조건부 통과·결함은 문서 2건 F1·F2, 테스트 36건, 지문 일치, 민감 파일 0건, 22 files, PRIVATE)를 보고 → 사용자가 **"머지"** 로 승인(#1 하나). 머지 직전 head 가 `9152dff…` 그대로임을 다시 확인하고 `gh pr merge 1 -R yoonee123/claude-harness --merge --delete-branch`. 훅 차단 없음. **머지 커밋 `b9879d3ecd4aa35a93e59d59dfe334508dfdcbcd`**
- #2: #1 머지 직후 `gh pr view 2 --json files` 가 23개(캐시된 옛 목록)를 돌려줬다. 범위는 `git diff --stat origin/main...origin/docs/harness-repo-s3-fixes`(6 files, 금지 경로 diff 없음)와 GitHub compare API(`ahead_by 4`, merge-base `9152dff`, 같은 6 files)로 확인했고 head 는 `79d891a` 그대로였다. `gh pr merge 2 -R yoonee123/claude-harness --merge --delete-branch`. **머지 커밋 `bcc976e5f2ddb45314651e230c3b66cb6224b66a`**
- 하네스 메인 트리: `## main...origin/main [behind 8]`(깨끗) → `pull --ff-only` → HEAD `bcc976e`

메인 트리 작업 파일의 지문(sha256 앞 12자)과 줄 끝:

| 파일 | 지문 | 기대 |
|---|---|---|
| `home/hooks/git_guard.py` | `2f660c988838` | 일치 |
| `home/hooks/task_guard.py` | `ece92b668cf7` | 일치 |
| `home/hooks/tests/test_git_guard.py` | `3cde187f1e1e` | 일치 |
| `home/hooks/tests/test_task_guard.py` | `93447aecb1af` | 일치 |
| `home/CLAUDE.md` | `97e3de31f5d5` | 일치 |

`git ls-files --eol home` — 6개 전부 `i/lf w/lf attr/-text`. CRLF 바이트 0.

### A-3. 설치 (사용자 실행)

`install.ps1 -WhatIf` (쓰기 없음):

```
OVERWRITE CLAUDE.md                            repo=97e3de31f5d5 target=a5f3bd65611a
SAME      hooks/git_guard.py                   repo=2f660c988838 target=2f660c988838
SAME      hooks/task_guard.py                  repo=ece92b668cf7 target=ece92b668cf7
SAME      hooks/tests/test_git_guard.py        repo=3cde187f1e1e target=3cde187f1e1e
SAME      hooks/tests/test_task_guard.py       repo=93447aecb1af target=93447aecb1af
WhatIf: nothing was written. verify.ps1 was not run.
```

기대대로(`CLAUDE.md` 만 OVERWRITE, 훅 넷 SAME). 사용자가 PowerShell 에서 `cd C:\Unity\Workspace\claude-harness` → `powershell -NoProfile -ExecutionPolicy Bypass -File install.ps1` 을 실행했다. 통합 세션은 `~/.claude/` 에 쓰지 않았다.

설치 뒤:

```
$ powershell -NoProfile -ExecutionPolicy Bypass -File C:/Unity/Workspace/claude-harness/verify.ps1
OK      CLAUDE.md                            repo=97e3de31f5d5 target=97e3de31f5d5
OK      hooks/git_guard.py                   repo=2f660c988838 target=2f660c988838
OK      hooks/task_guard.py                  repo=ece92b668cf7 target=ece92b668cf7
OK      hooks/tests/test_git_guard.py        repo=3cde187f1e1e target=3cde187f1e1e
OK      hooks/tests/test_task_guard.py       repo=93447aecb1af target=93447aecb1af
OK      permissions.deny 21/21
OK      hooks commands 4/4
RESULT: OK          (exit 0)

$ python -m unittest discover -s C:/Users/User/.claude/hooks/tests -v
Ran 36 tests in 49.739s
OK
```

| 홈 파일 | 설치 전 | 설치 후 | 수정 시각 |
|---|---|---|---|
| `CLAUDE.md` | `a5f3bd65611a` | **`97e3de31f5d5`** | 18:37:02 → 20:45:42 |
| `hooks/git_guard.py` | `2f660c988838` | 같음 | 17:39:35 그대로 |
| `hooks/task_guard.py` | `ece92b668cf7` | 같음 | 17:39:13 그대로 |
| `hooks/tests/test_git_guard.py` | `3cde187f1e1e` | 같음 | 17:42:38 그대로 |
| `hooks/tests/test_task_guard.py` | `93447aecb1af` | 같음 | 17:41:49 그대로 |
| `hooks/notify_done.ps1` (범위 밖) | `4e2338b6ca84` | 같음 | 19:50:03 그대로 |
| `settings.json` (범위 밖) | `2133417f9ecf` | 같음 | 19:53:15 그대로 |

백업 폴더 `~/.claude/harness-backup-20260917-204712/`(`CLAUDE.md` 하나)가 새로 생겼다. PDF 두 개는 사용자가 열어 보고 확인했다("두 pdf 다 맘에 든다").

## B. CrimeScene 문서 PR

- 브랜치 `docs/unity-217-harness-docs-move`, origin/main `226fbdf` 기준
- **삭제 전 대조**: 9개 파일 각각을 `git show HEAD:Docs/Harness/<파일>` 과 `git -C …/claude-harness show 8f1d7e6:Docs/Harness/<파일>` 로 비교 — **9개 전부 바이트 일치**(정규화 불필요). `Harness_Thin.md 66686d3be215`, `Harness_Guide.md 1a8a8e4d8f45`, `Harness_Overview…pdf cf8a9038e450`, `Harness_HowTo…pdf b029b12df4e4`, `make_harness_overview_pdf.py 5cfc30eb2872`, `make_harness_howto_pdf.py cc711cc52a41`, `Harness_Session_Rules.md d604b900c6de`, `Harness_Core_Portable.md d0dfb6e4bf2b`, `Harness_UserScope_Hooks.md 39945ed9f57b`
- 9개 `git rm`, `Docs/Harness/README.md` 신설, B-2 표의 참조 수정(`CLAUDE.md`, `Docs/README.md`, `Docs/SUMMARY.md`, `Docs/Specs/Task_Guard.md`, `Docs/Specs/Task_Guard_Hardening.md`)
- 지시서 표에 없던 것 두 가지를 `Docs/README.md` 에 더했다(허용 파일 안): 31행 `~/.claude/CLAUDE.md` 행의 "정본" → "설치본 — 정본은 하네스 저장소 `home/CLAUDE.md`"(저장소 구조 표 반영의 일부), 변경 이력에 2026-09-17 한 줄(그 문서의 "문서 규칙"이 요구)
- 고친 뒤 grep: 남은 줄이 전부 하네스 저장소를 명시하거나 `Harness/README.md`·`Teammate_CLI_Guide.md` 를 가리킨다. `Task_Guard_Hardening.md` 54행(`Harness_Thin.md` 8-8)은 경위 서술이라 그대로. `task_guard.py status` WARN 없음(front matter 불변)
- 커밋 `86a366f`, `git diff --stat origin/main`: 15 files changed, 60 insertions(+), 1551 deletions(-), 전부 `Docs/`·`CLAUDE.md`
- **PR #155** — 머지 전 워크트리를 `claude/upbeat-shtern-0ba786` 으로 옮긴 뒤 `gh pr merge 155 --merge --delete-branch --admin`. **머지 커밋 `6473023f685c7c1ee3fa783bb9ef24e005c03167`**
- 메인 트리 `## main...origin/main`(깨끗) → `pull --ff-only` → `6473023`. `Docs/Harness/` 에는 `README.md`·`Teammate_CLI_Guide.md` 만 남았다

```
$ python C:/Users/User/.claude/hooks/task_guard.py set UNITY-217 INTEGRATED --role integration
ALLOW UNITY-217 INTEGRATED (integration)
  UNITY-217  INTEGRATED   (integration, 2026-09-17T20:54)
```

## C. 정리 결과

CrimeScene:

| 대상 | 결과 |
|---|---|
| 워크트리 `docs-harness-final` | 미커밋 0 확인 → `worktree remove` 성공 |
| 워크트리 `relaxed-pike-f4555e` | 미커밋 0 확인 → git 등록 해제됨. **빈 폴더가 남았다**(`Permission denied`, 파일 0개) → 사용자 수동 삭제 |
| 워크트리 `goofy-lewin-09e5e5` | **남김** — 브레인 세션이 사용 중(`claude/silly-bose-816365`) |
| 워크트리 `upbeat-shtern-0ba786` | 이 통합 세션. 세션이 끝난 뒤 사용자가 지운다 |
| 로컬 브랜치 `docs/handoff-harness-repo`, `claude/relaxed-pike-f4555e`, `claude/goofy-lewin-09e5e5`, `Design-chat-ui`, `fix/notebook-inventory` | 전부 origin/main 에 포함됨을 확인하고 `git branch -d` 성공(HEAD = origin/main 인 이 워크트리에서) |
| 원격 `origin/claude/elegant-poitras-04e6f7` | origin/main 에 포함 확인 → 삭제 |
| 원격 `origin/Design-chat-ui`, `origin/fix/notebook-inventory` | **남김** — 팀원 브랜치라 사용자에게 묻는다(채팅). 다른 팀원 브랜치는 건드리지 않았다 |

하네스 저장소:

| 대상 | 결과 |
|---|---|
| S3 워크트리 `upbeat-poitras-e18d93` | 추적되지 않은 S3 보고서가 `main` 의 사본과 sha256 `7756c8ae…` 로 같음을 확인하고 그 파일만 삭제 → git 등록 해제. **빈 폴더 남음**(`Permission denied`) → 사용자 수동 삭제 |
| S2 워크트리 `epic-herschel-ef9815` | 미커밋 0 → git 등록 해제. **빈 폴더 남음**(`Permission denied`, S2 세션이 cwd 로 잡고 있는 것으로 보임) → 세션 보관 뒤 사용자 수동 삭제 |
| 로컬 브랜치 `feat/UNITY-217-harness-repo`, `docs/harness-repo-s3-fixes`, `claude/epic-herschel-ef9815`, `claude/upbeat-poitras-e18d93` | `git branch -d` 성공. 남은 것은 `main` 뿐 |
| 원격 | `origin/main` 만 남음(두 PR 브랜치는 `--delete-branch` 로 삭제) |

수동 삭제 요청 경로(전부 빈 폴더):

- `C:\Unity\Workspace\CrimeScene\.claude\worktrees\relaxed-pike-f4555e`
- `C:\Unity\Workspace\claude-harness\.claude\worktrees\upbeat-poitras-e18d93`
- `C:\Unity\Workspace\claude-harness\.claude\worktrees\epic-herschel-ef9815`

`branch -D`·`rm -rf` 는 쓰지 않았다. 후속 칩은 띄우지 않았다.

## Jira

- **UNITY-217 → 완료 전이 요청.** 근거: 이 보고서(하네스 저장소 PR #1·#2, CrimeScene PR #155 머지, 설치 뒤 `verify.ps1` exit 0·테스트 36건). Jira 세션이 없으므로 브레인이 처리한다. 작업 상태 DONE 전이도 브레인 몫이다

## 문서 영향

1. **Portfolio 저장소 `CLAUDE.md`** — 지시서는 "하네스" 절이 CrimeScene 의 `Docs/Harness/Harness_Thin.md` 를 가리킨다고 적었으나, 통합 시점에 확인하니 `C:/Unity/Workspace/Portfolio/CLAUDE.md` 의 **작업본과 HEAD(`91fa394`) 어디에도 "하네스"·`Harness` 문자열이 없다**(이미 빠졌거나 다른 파일에 있다. 작업본은 미커밋 수정 상태이고 main 이 origin 보다 43 커밋 앞서 있다). Portfolio 브레인 세션이 그 저장소에서 옛 경로 참조가 남았는지 직접 확인할 것 — 있으면 하네스 저장소 경로로
2. **CrimeScene 메모리·인계서의 옛 경로**(브레인 몫) — 메모리 `MEMORY.md`, `harness-thin-2026-09-17.md`, `harness-thin-verdict-2026-09-17.md`, `task-guard-2026-09-17.md`, `task-guard-hardening-integration-2026-09-17.md` 가 `Docs/Harness/Harness_*` 를 가리킨다(특히 "사용자용 설명서 `Docs/Harness/Harness_HowTo_2026-09-17.pdf`"). 인계서 `Docs/Handoff/Handoff_2026-09-17_*.md` 는 시점 기록이라 고치지 않되, 다음 인계서에는 새 위치를 적는다
3. **`Docs/Specs/Harness_Repo.md`** — 정본 명세인데 옛 경로가 11줄 남아 있다(이전 대상을 기술하는 문맥이라 대부분 그대로 맞지만, 상태 줄·완료 표시와 함께 브레인이 한 번 볼 것). 이번 편집 허용 파일 밖이라 손대지 않았다
4. **사용자 홈 `~/.claude/CLAUDE.md`** — 설치로 경로 참조 다섯 곳과 머리말이 바뀌었다(`97e3de31f5d5`). 열려 있던 세션은 옛 본문을 읽은 상태이므로 새 세션부터 반영된다
5. `GEMINI.md`, `Docs/Harness/Teammate_CLI_Guide.md`, `Docs/1xx`·`2xx`, `Docs/Planning/` — 옮긴 파일을 가리키는 줄 없음. 변경 불필요

## 관찰 (브레인 참고)

- `gh pr view <N> --json files` 는 base 가 바뀐 직후(앞 PR 머지 직후) 옛 파일 목록을 돌려줄 수 있다. 범위 확인은 `git diff --stat origin/main...<브랜치>` 나 compare API 가 정확하다. 다음 통합 지시서에서 "머지 뒤 재확인" 명령을 이쪽으로 적는 것을 권한다
- `git switch -c <브랜치> origin/main` 은 upstream 을 `origin/main` 으로 잡는다. 푸시는 `git push -u origin <브랜치>` 로 이름을 명시했다

## 후속 (같은 날, 보고서 PR #156 머지 뒤 사용자 결정)

- **팀원 원격 브랜치 두 개 삭제** — 사용자가 채팅에서 지우라고 승인했다. 삭제 직전 둘 다 origin/main 에 포함됨을 다시 확인: `origin/Design-chat-ui`(`c124ceb`), `origin/fix/notebook-inventory`(`b8b4d19`). `git push origin --delete Design-chat-ui fix/notebook-inventory` 성공. 위 C 표의 "남김"은 이것으로 해소됐다. 다른 팀원 브랜치는 건드리지 않았다
- **Portfolio 는 범위에서 뺀다** — 사용자 결정: Portfolio 는 별개의 폴더이고 **자체 규약으로만** 돌린다. 위 `## 문서 영향` 1번(Portfolio `CLAUDE.md` 의 하네스 참조 확인)은 **할 일이 아니다.** 하네스 저장소 경로로 돌릴 필요도, Portfolio 브레인 세션에 전달할 필요도 없다. (통합 시점에 그 파일에는 하네스 참조가 실제로 없었다)
- 보고서 PR 은 #156(`edb1c46`)
