---
task: UNITY-217
role: S2
---
# 명세: 하네스 전용 저장소 `claude-harness` 로 승격 (Harness_Repo)

- 작성: `[브레인] CrimeScene`, 2026-09-17. 상태: **완료 (2026-09-17, 작업 상태 DONE)**. Jira UNITY-217. 보고: 하네스 저장소 `Docs/Reviews/2026-09-17_S2_HarnessRepo.md`·`_S3_HarnessRepo.md`, 이 저장소 `Docs/Reviews/2026-09-17_Integration_HarnessRepo.md`. 인계: `Docs/Handoff/Handoff_2026-09-17_HarnessRepoDone.md`
- **읽는 법**: 본문의 `Docs/Harness/Harness_*`·PDF·생성기 경로는 이전 **대상**을 기술한 것이라 그대로 둔다. 그 파일들은 2026-09-17 에 이 저장소에서 지워졌고(PR #155) 하네스 저장소(`github.com/yoonee123/claude-harness`, 로컬 `C:/Unity/Workspace/claude-harness`)의 같은 상대 경로에 있다. 7장 끝의 Portfolio 항목은 사용자 결정으로 폐기됐다(11장)
- 근거: `Docs/Handoff/Handoff_2026-09-17_HarnessRepo.md`(사용자 결정과 앞 브레인 권고안), 2026-09-17 채팅에서 사용자가 네 가지를 확정(1장)
- 지킬 절차: `Docs/Handoff/Handoff_2026-09-17_HarnessDone.md` 2장(8가지), `Docs/Harness/Harness_Thin.md` 8-8, `Docs/Harness/Harness_Guide.md` 9장
- 이 작업은 **두 저장소에 걸친다.** 작업 상태는 CrimeScene 의 `.git/task_state.json` 하나로 추적한다(2-3)

## 0. 한 줄 요약

하네스의 문서(CrimeScene `Docs/Harness/`)와 버전 관리 밖에 있던 홈의 규약·훅·테스트(`~/.claude/`)를 비공개 저장소 `yoonee123/claude-harness` 로 모은다. **새 저장소가 정본, 홈 `~/.claude/` 는 설치본**이다. 새 저장소에 전부 들어가고 S3 가 통과한 뒤에 CrimeScene 에서 지운다.

## 1. 사용자 확정 사항 (2026-09-17 채팅)

| # | 항목 | 확정 |
|---|---|---|
| 1 | 저장소 | 로컬 `C:/Unity/Workspace/claude-harness`, GitHub **비공개** `yoonee123/claude-harness`. **생성은 세션이 한다**(사용자가 채팅에서 승인함. 이 승인은 이 저장소 하나에 한한다) |
| 2 | 브랜치 방식 | **PR 방식 + `.claude/guard.json`**. 훅은 모든 프로젝트에 걸리는 코드라 S3 검증과 G-task 가 의미가 있다 |
| 3 | `settings.json` | **deny·hooks 조각만** 추적(`home/settings.harness.json`). 홈 `settings.json` 전체는 추적하지 않는다 |
| 4 | 설치·검증 스크립트 | **PowerShell** (`install.ps1`, `verify.ps1`). Windows PowerShell 5.1 에서 돈다 |

**`~/.claude` 자체를 git 저장소로 만들지 않는다.** 그 폴더에는 `.credentials.json`, `history.jsonl`, `sessions/`, `projects/`(대화 기록·메모리), `file-history/` 가 같이 있다. 화이트리스트 `.gitignore` 로 막을 수는 있어도 `git add` 한 번의 실수가 자격 증명 유출이고, 푸시된 것은 되돌릴 수 없다. 되돌릴 수 없는 사고는 구조로 막는다 — 새 저장소 폴더 안에는 민감 파일이 아예 존재하지 않게 한다.

## 2. 구조

### 2-1. 새 저장소의 배치

```
claude-harness/
├─ README.md                  저장소 설명, 설치·검증 방법, 다른 PC 로 옮길 때 고칠 곳
├─ CLAUDE.md                  이 저장소의 프로젝트 바인딩(값). 홈 규약이 아니다
├─ .gitignore                 부트스트랩 커밋에서 확정(3-1)
├─ .claude/guard.json         부트스트랩 커밋에서 확정(3-1)
├─ install.ps1  verify.ps1
├─ home/                      ~/.claude/ 와 같은 모양. 여기 있는 것만 홈에 설치된다
│  ├─ CLAUDE.md               → ~/.claude/CLAUDE.md
│  ├─ hooks/git_guard.py  hooks/task_guard.py
│  ├─ hooks/tests/test_git_guard.py  hooks/tests/test_task_guard.py
│  └─ settings.harness.json   조각. 설치하지 않는다(사용자가 병합, verify 가 포함 여부만 대조)
└─ Docs/
   ├─ HISTORY.md              CrimeScene 에서의 출처
   ├─ Harness/                옮겨 온 문서(2-2). CrimeScene 과 같은 상대 경로를 유지한다
   └─ Specs/  Reviews/  Integration/  Handoff/     이 저장소의 앞으로의 라운드용(파일이 생길 때 만든다)
```

인계서 권고안과 다른 점 두 가지와 이유:

- **`docs/` 를 쓰지 않고 `Docs/Harness/` 를 유지한다.** Windows 에서 `docs` 와 `Docs` 는 같은 폴더라 인계서의 `docs/` + `Docs/Specs` 는 공존할 수 없다. 같은 상대 경로를 유지하면 문서 안 상호 참조(`Docs/Harness/Harness_Thin.md` 8-8 등)를 고칠 필요가 없다
- **홈 규약은 루트가 아니라 `home/CLAUDE.md` 에 둔다.** PR 방식이면 루트 `CLAUDE.md` 는 그 저장소의 프로젝트 바인딩이어야 한다(홈 규약 "적용 조건"). `home/` 을 `~/.claude/` 와 같은 모양으로 두면 설치가 단순 복사가 되고, 테스트가 `os.path.dirname(os.path.dirname(__file__))` 로 훅을 찾으므로 **테스트를 고치지 않아도 새 위치에서 돈다**(지문 유지)

### 2-2. 옮길 것과 남길 것

| 새 저장소로 | 출처 | 비고 |
|---|---|---|
| `Docs/Harness/Harness_Thin.md`, `Harness_Guide.md` | CrimeScene origin/main | 4-3 의 수정 적용 |
| `Docs/Harness/Harness_Overview_2026-09-17.pdf`, `Harness_HowTo_2026-09-17.pdf`, `make_harness_overview_pdf.py`, `make_harness_howto_pdf.py` | 〃 | 생성기를 고치고 PDF 를 다시 뽑는다(4-3) |
| `Docs/Harness/Harness_Session_Rules.md`, `Harness_Core_Portable.md`, `Harness_UserScope_Hooks.md` | 〃 | 폐기 표시된 문서. **본문은 고치지 않는다** |
| `home/CLAUDE.md` | `~/.claude/CLAUDE.md` (sha256 앞 12자 `a5f3bd65611a`) | 4-2 의 수정 적용 |
| `home/hooks/*.py`, `home/hooks/tests/*.py` | `~/.claude/hooks/` | **한 바이트도 고치지 않는다**(5장 지문) |
| `home/settings.harness.json` | `~/.claude/settings.json` 의 `permissions.deny`(21줄)와 `hooks`(등록 4건) | 그 두 키만. `theme`·`autoMode`·`autoUpdatesChannel`·`permissions.allow` 등은 넣지 않는다 |

**CrimeScene 에 남는 것**(옮기지 않는다): `CLAUDE.md`(프로젝트 값), `Docs/Harness/Teammate_CLI_Guide.md`(팀원이 읽는 문서), **`Docs/Specs/Task_Guard.md`·`Task_Guard_Hardening.md`**(`task_guard.py` 가 이 저장소의 `Docs/Specs` front matter 를 읽고 있고 상태 파일에 UNITY-215·216 DONE 이 있다), `Docs/Reviews/`·`Docs/Integration/`·`Docs/Handoff/` 의 하네스 라운드 기록(**시점 기록이라 고치지 않는다** — 옛 경로가 적혀 있어도 그대로 둔다), `.claude/guard.json`·`.claude/settings.json`.

**홈에서 가져오지 않는 것**: `home/` 표에 없는 것은 전부. 특히 `.credentials.json`, `history.jsonl`, `sessions/`, `projects/`, `file-history/`, `shell-snapshots/`, `session-env/`, `telemetry/`, `cache/`, `backups/`, `plugins/`, `skills/`, `mcp-needs-auth-cache.json`, `settings.json` 전체, `harness-backup-*`, `__pycache__/`. **S2 는 홈 폴더를 통째로 복사하는 명령(`cp -r ~/.claude`, 홈 루트를 대상으로 한 `Copy-Item -Recurse`)을 쓰지 않고 파일을 하나씩 지정해 복사한다.**

이력: `git mv` 로는 저장소를 넘지 못한다. `Docs/HISTORY.md` 와 이전 커밋 메시지에 출처(CrimeScene origin/main `83a07be`, 관련 PR #122~#151, 홈 파일은 2026-09-17 의 지문)를 적는 것으로 갈음한다. `git filter-repo` 는 쓰지 않는다.

### 2-3. 작업 상태는 CrimeScene 보드에서

`task_guard.py` 는 **현재 cwd 의 저장소**에서 명세와 상태 파일을 찾는다. 이 명세는 CrimeScene 에 있으므로, cwd 가 새 저장소인 세션(S2·S3)은 상태 명령을 **CrimeScene 의 명세가 있는 트리에서** 실행한다. CrimeScene 메인 트리는 다른 브랜치에 있을 수 있으므로(그 브랜치에는 이 명세가 없다) 브레인의 문서 워크트리를 쓴다 — 라운드가 끝날 때까지 유지한다.

```
cd C:/Unity/Workspace/CrimeScene/.claude/worktrees/goofy-lewin-09e5e5 && python C:/Users/User/.claude/hooks/task_guard.py start UNITY-217 --role S2
```

(한 호출 안에서 `cd` 와 함께 실행한다. 다음 호출에서는 cwd 가 원래대로 돌아온다.) `unknown task` 류의 거부가 나오면 멈추고 브레인에 보고한다.

새 저장소의 보드에는 UNITY-217 이 없다(명세를 두 곳에 두지 않는다). 그래서 새 저장소 PR 의 머지는 **CrimeScene 쪽 cwd 에서 `-R yoonee123/claude-harness` 를 붙여** 실행한다 — 그래야 G-task 가 UNITY-217 의 VERIFIED 를 확인한다(7장).

## 3. 부트스트랩 (사전 단계 — S2 본작업과 다른 세션)

cwd 가 새 저장소인 세션을 열려면 저장소가 먼저 있어야 한다. 부트스트랩 세션은 CrimeScene 칩 워크트리에서 열리고 **상태 명령을 실행하지 않는다**(`start` 는 S2 본작업 세션이 한다).

### 3-1. 할 일

1. `C:/Unity/Workspace/claude-harness` 가 없는지, `gh repo view yoonee123/claude-harness` 가 실패하는지 확인한다. **이미 있으면 멈추고 보고한다.**
2. 로컬 폴더를 만들고 `git init -b main`. 아래 세 파일만 쓴다.
   - `README.md`: 제목과 한 문단(무엇의 정본인지, 설치는 `install.ps1`, 나머지는 첫 PR 에서 채운다)
   - `.gitignore`:
     ```
     __pycache__/
     *.pyc
     .claude/worktrees/
     .claude/settings.local.json
     # 홈(~/.claude)에서 절대 들어오면 안 되는 것 — 방어선
     .credentials.json
     history.jsonl
     sessions/
     projects/
     file-history/
     shell-snapshots/
     session-env/
     telemetry/
     mcp-needs-auth-cache.json
     .env
     *.pem
     *.ppk
     ```
   - `.claude/guard.json`: `{ "main": "main", "merge_deny": [".claude/", ".gitignore"] }`
3. 첫 커밋 `[Docs] 저장소 초기화` (본문에 "CrimeScene UNITY-217, 명세 CrimeScene `Docs/Specs/Harness_Repo.md`"). **저장소의 첫 커밋은 성격상 `main` 에 직접 들어간다** — PR 을 받을 `main` 이 아직 없기 때문이다. 이 한 번뿐이고, 이후는 전부 PR 이다.
4. `gh repo create yoonee123/claude-harness --private --source C:/Unity/Workspace/claude-harness --remote origin --push`. **반드시 `--private`.** 만든 뒤 `gh repo view yoonee123/claude-harness --json visibility` 로 `PRIVATE` 를 확인한다.
5. 보고(채팅): 저장소 URL, 가시성, 첫 커밋 해시, `git -C C:/Unity/Workspace/claude-harness status` 원문.

### 3-2. 막히면

- 첫 커밋이 G-main 에 막히면(훅은 세션 cwd 의 저장소를 보므로 CrimeScene 칩 워크트리에서는 막히지 않을 것으로 예상) 우회하지 않는다. `.claude/guard.json` 을 빼고 `README.md`·`.gitignore` 만으로 첫 커밋을 시도하지도 않는다 — 같은 훅이 같은 이유로 막는다. 멈추고 보고한다. 사용자가 첫 커밋과 푸시를 직접 한다.
- 저장소 생성이 권한·분류기로 막히면 멈추고 보고한다. 사용자가 직접 만든다.

## 4. S2 본작업 (cwd = 새 저장소의 워크트리)

### 편집 허용 파일

새 저장소 안: `README.md`, `CLAUDE.md`, `install.ps1`, `verify.ps1`, `home/**`, `Docs/**`. **`.claude/` 와 `.gitignore` 는 바꾸지 않는다**(부트스트랩에서 확정. 바꿔야 하면 이유를 보고서에 적는다 — 그 PR 은 사용자가 직접 머지하게 된다).

**읽기만**: `~/.claude/` 전체, CrimeScene 저장소 전체. CrimeScene 문서는 `git -C C:/Unity/Workspace/CrimeScene show origin/main:<경로>` 또는 `C:/Unity/Workspace/CrimeScene/.claude/worktrees/goofy-lewin-09e5e5/` 아래 파일로 읽는다(메인 트리는 다른 브랜치일 수 있다). Git Bash 에서 `origin/main:.claude/…` 처럼 `:.` 이 든 인자는 경로 변환으로 깨진다 — 워크트리 파일로 읽는다.

### 4-1. 커밋 순서 (지문을 남기기 위해 나눈다)

1. **원본 그대로 들여오기** — 2-2 표의 파일을 수정 없이 복사해 커밋한다. 커밋 본문에 파일별 sha256 앞 12자를 적는다. 이 커밋의 `home/hooks/**` 네 파일은 5장의 지문과 같아야 한다. `home/CLAUDE.md` 는 `a5f3bd65611a`. **다르면 멈추고 보고한다**(홈이 그 사이 바뀐 것이다)
2. **경로·절차 수정** — 4-2, 4-3
3. **설치·검증 스크립트, README, CLAUDE.md, HISTORY.md** — 4-4 ~ 4-6
4. **구현 보고** — `Docs/Reviews/2026-09-17_S2_HarnessRepo.md`

PR: 브랜치 이름이나 제목에 `UNITY-217` 을 넣는다(예: 제목 `[Feat] 하네스 정본 이전: 규약·훅·문서·설치 스크립트 (UNITY-217)`). `gh pr create --base main`. **머지하지 않는다.**

### 4-2. `home/CLAUDE.md` 수정 (홈 규약)

- "문서 경로는 관례다" 문단에서 `하네스 문서 Docs/Harness/` 관례를 뺀다. 하네스 문서는 프로젝트마다 있는 것이 아니라 하네스 저장소에 있다는 한 문장으로 바꾼다
- 4장 "작업 상태" 문단의 `Harness_Thin.md` 8장·`Harness_Guide.md` 9장 참조, 7장의 "설계와 근거는 프로젝트의 `Docs/Harness/Harness_Thin.md`", 7장의 8-8 참조 → **하네스 저장소**(`github.com/yoonee123/claude-harness`, 로컬 `C:/Unity/Workspace/claude-harness`)의 `Docs/Harness/…` 를 가리키게 한다. 저장소 위치는 문서 머리에 한 번만 적고 본문은 "하네스 저장소의 …" 로 쓴다
- 7장의 훅 수정 절차 요약("사본 구현 → S3 검증 → 사용자 설치 → 통합 확인")을 4-3 의 새 8-8 에 맞춘다
- 문서 머리에 "이 파일의 정본은 하네스 저장소 `home/CLAUDE.md` 이고 `~/.claude/CLAUDE.md` 는 설치본이다. 고칠 때는 저장소에서 PR 로 고치고 `install.ps1` 로 설치한다"를 적는다
- **그 밖의 규칙 문장은 고치지 않는다.** 규칙 변경은 이 작업의 범위가 아니다. CrimeScene 의 파일명이 사례로 든 것(`206_server.md` 등)은 사례이므로 그대로 둔다

### 4-3. `Docs/Harness/` 문서 수정

- `Harness_Thin.md` **8-8 을 저장소 기반 절차로 고쳐 쓴다**:

  | 단계 | 누가 | 무엇 |
  |---|---|---|
  | 구현 | S2 | 하네스 저장소의 워크트리에서 `home/hooks/**` 를 고치고 테스트, 브랜치 커밋·PR. 보고서에 바뀐 파일의 sha256 앞 12자 |
  | 검증 | S3 | PR 브랜치를 검증. 통과면 VERIFIED |
  | 머지 | 통합 | 사용자 승인 뒤 머지 |
  | 설치 | **사용자** | 저장소 `main` 을 받은 뒤 `install.ps1` 실행. 되돌리기는 이전 커밋을 체크아웃해 다시 `install.ps1`(설치 스크립트가 남기는 백업 폴더도 있다) |
  | 확인 | 통합 | `verify.ps1` 로 홈 설치본이 저장소와 같은지, 홈 경로에서 테스트, 필요하면 실제 `gh` 실측 → INTEGRATED |

  "등록된 훅 파일은 Claude 가 못 쓴다. 우회하지 않는다"는 문단과 "검증보다 설치가 먼저 이뤄졌다면 …" 문단은 유지한다. 옛 절차(스크래치패드 `work/`·`orig/`)는 "2026-09-17 까지의 방식"으로 한 줄만 남긴다
- `Harness_Guide.md` 9장의 같은 내용 항목("훅 파일은 Claude 가 고칠 수 없다 …")을 새 절차로 고친다
- 두 문서에서 CrimeScene 의 라운드 기록을 가리키는 참조(`Docs/Specs/Task_Guard*.md`, `Docs/Reviews/…`, `Docs/Integration/…`, `Docs/Handoff/…`)는 **"CrimeScene 저장소의 …"** 로 명시한다. 같은 저장소 안 상호 참조(`Docs/Harness/…`)는 그대로 둔다
- `settings.json` 을 설명하는 절(deny 목록·hooks 등록)에 "정본 조각은 `home/settings.harness.json`" 한 줄을 넣는다
- 생성기 둘(`make_harness_*_pdf.py`): 바닥글과 문서 표(HowTo 7절)의 경로를 새 저장소 기준으로 고치고 **PDF 를 다시 뽑는다.** 출력 경로가 CrimeScene 절대 경로로 박혀 있으면 스크립트 위치 기준으로 바꾼다. 의존 패키지가 없어 못 뽑으면 생성기만 고치고 보고서에 적는다(옛 PDF 는 그대로 둔다)
- 폐기 문서 3건은 본문을 고치지 않는다

### 4-4. `install.ps1`

- 하는 일: `home/CLAUDE.md` → `~/.claude/CLAUDE.md`, `home/hooks/**`(네 파일) → `~/.claude/hooks/…` 복사. 그 전에 덮어쓸 기존 파일을 `~/.claude/harness-backup-<yyyyMMdd-HHmmss>/` 에 같은 상대 경로로 백업한다. 끝에 `verify.ps1` 을 부른다
- 하지 않는 일: `~/.claude/settings.json` 을 **읽지도 쓰지도 않는다**(병합은 사용자 몫, 대조는 `verify.ps1`). `home/` 표 밖의 홈 파일을 건드리지 않는다. 삭제를 하지 않는다
- `-WhatIf` 로 복사 없이 계획만 출력할 수 있어야 하고, 대상 폴더를 `-Target <경로>`(기본값 `$HOME/.claude`)로 바꿀 수 있어야 한다. **S2·S3 는 `-WhatIf` 와 임시 폴더 대상으로만 시험하고, 실제 홈을 대상으로 `install.ps1` 을 실행하지 않는다**(등록된 훅 쓰기다. 설치는 사용자)
- Windows PowerShell 5.1 호환. 5.1 은 BOM 없는 스크립트를 ANSI 로 읽으므로 **스크립트 안의 문자열·주석은 ASCII(영어)만** 쓴다. `&&`·삼항·`??` 금지

### 4-5. `verify.ps1`

- `home/` 의 설치 대상 다섯 파일(`CLAUDE.md` + 훅 넷)의 sha256 을 `-Target`(기본 `$HOME/.claude`)의 같은 경로와 대조해 파일별 `OK` / `DIFF` / `MISSING` 과 앞 12자를 출력한다
- `home/settings.harness.json` 의 `permissions.deny` 각 항목이 대상 `settings.json` 의 `permissions.deny` 에 있는지, `hooks` 의 각 `command` 문자열이 대상의 같은 이벤트 아래에 있는지 대조한다. 빠진 것을 항목별로 출력한다. 대상 `settings.json` 의 **다른 키는 출력하지 않는다**
- 불일치가 하나라도 있으면 exit 1, 전부 맞으면 exit 0
- 읽는 파일은 위 여섯 개(대상 쪽)뿐이다. 홈의 다른 파일을 열지 않는다

### 4-6. `README.md`, 루트 `CLAUDE.md`, `Docs/HISTORY.md`

- `README.md`: 정본/설치본 관계, 폴더 설명, 설치(`git pull` → `install.ps1` → `settings.harness.json` 을 홈 `settings.json` 에 병합하는 법), 검증(`verify.ps1`, 테스트 명령), `~/.claude` 를 저장소로 만들지 않는 이유(1장), 다른 PC 로 옮길 때 고칠 곳(`settings.harness.json` 의 hooks `command` 에 `C:/Users/User/` 절대 경로가 있다 — 값은 그대로 두고 여기 적는다), 새 프로젝트에 하네스를 붙이는 법(`.claude/guard.json` 하나)
- 루트 `CLAUDE.md`(프로젝트 바인딩, CrimeScene 의 것과 같은 절 구성으로 짧게): 저장소(1인, 소유자 정서윤, 기본 브랜치 `main`) / 역할별 편집 허용 경로(브레인 `Docs/`·`CLAUDE.md`·`README.md`, S2 `home/`·`install.ps1`·`verify.ps1`·`Docs/Harness/`·`Docs/Reviews/`, S3 `Docs/Reviews/`, 통합은 통합 명세의 목록) / 머지 범위(**채팅 승인 뒤 머지, `Docs/`·`CLAUDE.md`·`README.md` 만 바꾸는 `docs/*` PR 은 즉시 머지 가능, `.claude/`·`.gitignore` 가 섞인 PR 은 사용자가 직접**. 룰셋이 없으므로 `--admin` 은 붙이지 않는다) / 문서 지도 / 검증 도구(`python -m unittest discover -s home/hooks/tests -v`, `verify.ps1`) / "`home/` 을 고친 PR 이 머지돼도 **사용자가 `install.ps1` 을 돌리기 전에는 아무 세션에도 적용되지 않는다**"
- `Docs/HISTORY.md`: 2-2 의 이력 문단 + 파일별 출처 표(원래 경로, 들여온 시점의 sha256 앞 12자)

### 4-7. S2 가 확인하고 보고서에 적을 것

- 새 위치에서 테스트: `python -m unittest discover -s home/hooks/tests -v` 끝 세 줄(기대 36건 OK)
- 5장 지문 표(저장소 파일 vs 홈 파일, 네 훅 파일은 일치해야 한다. `home/CLAUDE.md` 는 4-2 수정 때문에 달라지는 것이 정상 — 수정 전 커밋에서의 일치를 적는다)
- `verify.ps1` 실제 홈 대상 실행 결과(읽기 전용이라 실행해도 된다): 훅 넷 `OK`, `CLAUDE.md` `DIFF`(설치 전이라 정상), settings 조각 전부 포함
- `install.ps1 -WhatIf` 출력, 임시 폴더 대상 설치 → `verify.ps1 -Target <임시>` 의 파일 대조가 전부 `OK` → 임시 폴더의 파일 하나를 바꾼 뒤 exit 1 과 `DIFF` 가 나오는지
- `git ls-files` 전체 목록과, 그 안에 2-2 "가져오지 않는 것"에 해당하는 이름이 없다는 확인
- 저장소 안의 훅 사본(`home/hooks/*.py`)은 이번에 고치지 않으므로 편집을 시도하지 않는다. **⚠ 확인 필요**: 분류기가 저장소 사본의 편집도 막는지는 다음 훅 라운드에서 드러난다. 막히면 8-8 을 다시 고친다
- `git diff --stat origin/main`

## 5. 지문 (2026-09-17 브레인 실측, sha256 앞 12자)

| 파일 | 지문 |
|---|---|
| `hooks/task_guard.py` | `ece92b668cf7` |
| `hooks/git_guard.py` | `2f660c988838` |
| `hooks/tests/test_task_guard.py` | `93447aecb1af` |
| `hooks/tests/test_git_guard.py` | `3cde187f1e1e` |
| `CLAUDE.md` (수정 전) | `a5f3bd65611a` |

줄 끝 주의: 새 저장소에서 `core.autocrlf` 때문에 체크아웃본의 줄 끝이 바뀌면 지문이 달라진다. 지문은 **작업 트리 파일**로 대조하고, 달라지면 임의로 맞추지 말고 원인을 보고한다. `.gitattributes` 에 `home/** -text` 한 줄을 두는 안은 **⚠ 확인 필요** — 필요해지면 보고서에 제안으로 적고 브레인이 판정한다.

## 6. S3 검증 항목 (cwd = 새 저장소의 워크트리, PR 브랜치를 본다)

1. **민감 파일**: `git ls-files` 와 `git log --all --name-only` 전체에 `.credentials.json`·`history.jsonl`·`sessions/`·`projects/`·`file-history/`·`shell-snapshots/`·`session-env/`·`telemetry/`·`settings.json`(조각이 아닌 전체)·`.env`·`*.pem`·`*.ppk`·`harness-backup-*` 류가 **한 번도** 추적된 적이 없는지. 추적 파일 본문에 토큰·키 모양 문자열(`sk-`, `ghp_`, `Bearer `, `"accessToken"`, `"refreshToken"`)이 없는지. `home/settings.harness.json` 에 deny·hooks 외의 키가 없는지. 저장소가 `PRIVATE` 인지
2. **빠진 파일·지문**: 2-2 표의 파일이 전부 있는지, 네 훅 파일의 지문이 5장·홈과 같은지, 첫 들여오기 커밋의 `home/CLAUDE.md` 가 `a5f3bd65611a` 인지, 그 뒤 diff 가 4-2 의 범위(경로·절차 참조, 머리말)뿐이고 **규칙 문장을 바꾸지 않았는지**
3. **옮긴 문서가 원본과 같은지**: `Docs/Harness/` 각 파일을 CrimeScene origin/main 의 원본과 diff 해 변경이 4-3 범위뿐인지. 폐기 문서 3건은 diff 0
4. **깨진 참조**: 새 저장소 문서 안의 경로 참조가 (a) 같은 저장소에 실제로 있거나 (b) "CrimeScene 저장소의 …" 로 명시돼 있는지
5. **테스트**: 새 위치에서 36건 OK
6. **`verify.ps1` 이 실제로 불일치를 잡는지**: 임시 폴더에 설치 → 파일 대조 전부 `OK` → 훅 파일 한 글자 변경 → `DIFF`·exit 1 / 파일 삭제 → `MISSING`·exit 1 / 임시 `settings.json` 에서 deny 한 줄 제거 → 그 항목 보고·exit 1 / hooks `command` 하나 제거 → 보고·exit 1 / 전부 갖춘 임시 대상 → exit 0. 실제 홈 대상 실행은 읽기 전용이므로 해도 된다
7. **`install.ps1`**: `-WhatIf` 가 아무것도 쓰지 않는지, 임시 대상 설치가 다섯 파일만 쓰고 백업을 남기는지, `settings.json` 을 열지 않는지(코드 리뷰), 5.1 에서 도는지(`powershell.exe` 로 실행), 비 ASCII 문자가 없는지. **실제 홈 대상 설치는 실행하지 않는다**
8. 루트 `CLAUDE.md`·`guard.json` 이 4-6·3-1 과 맞는지, PR 이 `.claude/`·`.gitignore` 를 건드리지 않는지

보고서는 새 저장소 워크트리의 `Docs/Reviews/2026-09-17_S3_HarnessRepo.md` 에 쓰고(**커밋하지 않는다** — 통합 세션이 PR 브랜치에 올린다) 절대 경로를 채팅에 적는다. 판정이 통과·조건부일 때만 2-3 의 방식으로 `set UNITY-217 VERIFIED --role S3`.

## 7. 통합 (CrimeScene 칩 워크트리에서. 상세는 S3 뒤에 브레인이 쓰는 `Docs/Integration/Integration_2026-09-17_HarnessRepo.md`)

순서만 확정한다.

1. S3 보고서를 새 저장소 PR 브랜치에 커밋 → 사용자 승인 → `gh pr merge <숫자> -R yoonee123/claude-harness --merge --delete-branch`(숫자를 직접 적은 한 줄, CrimeScene cwd 에서 — G-task 가 UNITY-217 VERIFIED 를 본다)
2. **사용자**가 `C:/Unity/Workspace/claude-harness` 에서 `git pull --ff-only` 후 `install.ps1` 실행 → 통합이 `verify.ps1` exit 0 과 홈 경로 테스트 36건을 확인
3. CrimeScene docs PR(**메인 트리가 `main` 으로 돌아온 뒤에 연 세션에서**, 브랜치·제목에 `UNITY-217`): `Docs/Harness/` 에서 2-2 의 이전 파일 9개 삭제, `Docs/Harness/README.md` 신설("하네스 문서는 `yoonee123/claude-harness` 로 옮겼다 — 날짜, 새 저장소 커밋"), `CLAUDE.md` 5절 하네스 행·3절의 `Harness_Thin.md` 참조, `Docs/README.md`(1절·Harness 표·`.claude/` 절), `Docs/SUMMARY.md`, `Docs/Specs/Task_Guard.md`·`Task_Guard_Hardening.md` 의 설계·가이드 참조 경로 수정. `Docs/Reviews`·`Integration`·`Handoff` 는 고치지 않는다
4. 상태 전이, 보고서(`## 문서 영향` 포함), 정리: 워크트리 `goofy-lewin-09e5e5`·`docs-harness-final` 과 머지된 브랜치들(앞 라운드 잔여 포함). `goofy-lewin-09e5e5` 는 상태 명령용 트리이므로 **마지막에** 지운다

Portfolio `CLAUDE.md` 47행(CrimeScene 경로를 가리키는 하네스 참조)은 Portfolio 브레인 세션 몫이다 — 통합 보고서 `## 문서 영향` 에 적어 전달한다. 홈 백업 폴더 `~/.claude/harness-backup-20260917-*` 의 삭제는 사용자 판단이다.

## 8. 완료 조건

- 새 저장소 `main` 에 2-1 의 배치가 들어 있고, 네 훅 파일 지문이 홈과 같고, 테스트 36건이 새 위치에서 통과
- 민감 파일이 한 번도 추적되지 않았다(S3 6-1)
- `verify.ps1` 이 불일치를 잡는다(S3 6-6), 사용자 설치 뒤 exit 0
- CrimeScene 의 하네스 문서 참조가 새 저장소를 가리키고, `Docs/Harness/` 에는 `README.md` 와 `Teammate_CLI_Guide.md` 만 남는다

## 9. S2 보고 판정 (브레인, 2026-09-17 저녁)

입력: 하네스 저장소 PR #1(`feat/UNITY-217-harness-repo`, `5d98e92`)의 `Docs/Reviews/2026-09-17_S2_HarnessRepo.md`. 구현은 명세 범위를 지켰다. 아래 두 건을 **같은 PR 에서 재작업한 뒤** S3 로 넘긴다(S3 가 최종 상태를 한 번에 검증하도록). 재작업은 `set UNITY-217 RUNNING --role S2` → 수정·보고서 갱신 → `set … IMPLEMENTED`.

### 9-1. 줄 끝 — A안 채택 (5장의 ⚠ 해소)

- 저장소 루트에 `.gitattributes` 를 두고 내용은 `home/** -text` 한 줄(주석 한 줄은 허용). **이 파일을 S2 편집 허용 목록에 추가한다.**
- 이유: 정본의 의미는 "검증된 바이트가 그대로 설치된다"이다. 그대로 두면 새 체크아웃에서 훅이 CRLF 로 나오고, 사용자가 `install.ps1` 을 돌리면 멀쩡한 등록 훅 네 개가 검증본(UNITY-216)과 다른 지문으로 교체된다. `verify.ps1` 은 "홈 = 이 체크아웃본"만 보므로 그 뒤로는 어긋남이 보이지 않는다. blob 은 이미 LF 라 `-text` 한 줄이면 renormalize 없이 다음 체크아웃부터 LF 로 나온다
- B안(지문 기준을 blob 으로)은 불채택 — 홈에 설치되는 바이트가 검증본과 달라지는 것을 받아들여야 한다
- S2 확인: `.gitattributes` 커밋 뒤 **새 클론**(스크래치패드)에서 `home/` 다섯 파일의 작업 트리 지문이 blob·5장과 같은지. 보고서 2절을 결과로 갱신한다
- S3 6-2 의 지문 대조는 **새 워크트리의 작업 트리 파일과 blob 둘 다** 5장과 같아야 통과다
- `.gitattributes` 는 `merge_deny` 에 없다 — PR #1 은 계속 Claude 머지 범위다

### 9-2. HowTo 생성기의 옛 절차 문구 — 이 PR 에서 고친다

`make_harness_howto_pdf.py` 의 세 곳(보고서 10-4: "훅 파일 설치·교체" 행, "홈 폴더는 버전 관리 밖이다 … 통째로 복사한다" 주, "저장소 (프로젝트마다)" 칸의 Harness 폴더)을 새 8-8·README 에 맞춰 고치고 PDF 를 다시 뽑는다. 이유: 사용자용 설명서가 바로 이 라운드가 없앤 절차("홈을 통째로 복사")를 안내하고 있다 — 1장의 금지와 정면으로 어긋난다. 개요 생성기에 같은 문구가 있으면 함께 고친다. 그 밖의 본문은 건드리지 않는다.

### 9-3. 그대로 받아들이는 것

- 같은 파일은 건너뛰는 `install.ps1`(등록 훅에 대한 불필요한 쓰기를 줄인다), `-WhatIf` 에서 verify 생략, install 의 exit code = verify 의 것
- 기준 커밋 `83a07be`/`fb9706a` 병기, "그 프로젝트 저장소의" 표기(10-6), 6장·8-7 의 표 앞 안내 문장 방식(10-7)
- 가이드·설계 본문이 CrimeScene 을 예시로 읽히는 것(10-5) — 이번 범위 밖. 후속 후보
- `notify_done.ps1`·`hooks.Stop`·`Notification` 은 범위 밖 유지(사용자 2026-09-17: 나중에). 4-7 의 ⚠(분류기가 저장소 사본 편집도 막는지)은 미확인으로 남긴다
- PDF 는 렌더링 확인을 못 했다 — 통합 단계에서 사용자가 한 번 열어 본다

## 10. S3 판정 채택 (브레인, 2026-09-17 밤)

입력: 하네스 저장소 S3 워크트리의 `Docs/Reviews/2026-09-17_S3_HarnessRepo.md`(검증 커밋 `9152dff`). 판정 **조건부 통과 — 채택.** 되돌릴 수 없는 쪽(민감 파일·비밀 0건, 설치되는 바이트 = 검증본, `verify.ps1`·`install.ps1` 동작, 부트스트랩 파일 불변)은 전부 통과다. 결함은 문서 2건이다.

- **PR #1 은 검증된 커밋 `9152dff` 그대로 머지한다.** 검증 뒤에 같은 브랜치에 커밋을 더하지 않는다 — 검증된 바이트와 머지되는 바이트가 같아야 한다. 통합은 머지 직전에 PR #1 의 head 가 `9152dff` 인지 확인하고, 다르면 멈춘다
- **F1**(개요 생성기·개요 PDF 의 옛 훅 수정 절차 문구)·**F2**(`HISTORY.md`·`README.md` 가 재작업 뒤 갱신되지 않음)는 **별도 문서 PR**(`docs/harness-repo-s3-fixes`, PR #1 위에 쌓음)로 처리한다. S3 보고서 원문도 그 PR 에 바이트 그대로 들인다(7장 1번의 "S3 보고서를 PR 브랜치에 커밋"을 이것으로 바꾼다). 이 PR 은 `home/`·`install.ps1`·`verify.ps1`·`.gitattributes`·`.claude/`·`.gitignore` 를 건드리지 않는 문서 PR 이므로 재검증 없이 통합이 범위를 기계적으로 확인하고 머지한다
- S3 관찰 O1~O5 는 이번에 손대지 않는다. 후속 후보: O1 `verify.ps1` 이 hooks 의 `matcher` 를 보지 않는다 / O2 PDF 메타데이터 Author 가 `CrimeScene 브레인 세션` / O3·O4 가이드·개요 본문이 CrimeScene 기준으로 읽힌다 / O5 `install.ps1` 이 소스 트리의 브랜치·깨끗함·줄 끝을 확인하지 않는다
- 통합 지시: `Docs/Integration/Integration_2026-09-17_HarnessRepo.md`

## 11. 마감 (브레인, 2026-09-17 밤)

- 머지: 하네스 저장소 PR #1 `b9879d3`(검증 커밋 `9152dff` 그대로)·#2 `bcc976e`, 이 저장소 #155 `6473023`(문서 9개 삭제·안내문·참조 수정)·#156·#157(통합 보고). 사용자가 `install.ps1` 을 실행했고 `verify.ps1` 은 `RESULT: OK`(exit 0), 홈 `CLAUDE.md` 는 `97e3de31f5d5`. 8장 완료 조건 네 가지 충족. 작업 상태 DONE, Jira 완료
- **사용자 결정 — Portfolio 는 범위 밖이다.** Portfolio 는 별개의 폴더이고 자체 규약으로만 돌린다. 7장 끝의 "Portfolio `CLAUDE.md` … Portfolio 브레인 세션 몫"은 **하지 않는다**(통합 시점에 그 파일에는 하네스 참조가 실제로 없었다). 하네스 저장소 `Docs/Harness/Harness_Thin.md` 6장 표의 Portfolio 행은 2026-09-17 오전의 시점 기록으로 남아 있다 — 다음 하네스 라운드에서 "적용 대상이 아님"을 덧붙일지 그쪽 브레인이 판단한다
- 4-7 의 ⚠(분류기가 저장소 사본 `home/hooks/*.py` 편집도 막는지)은 **미확인으로 닫는다** — 다음 훅 라운드에서 드러난다
- 후속 후보와 다음 브레인이 알아야 할 것은 인계서에 있다
