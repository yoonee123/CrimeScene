# 명세: 세션 규율 훅 (Harness_Session_Rules, 하네스 A 단계)

- 작성: `[브레인] CrimeScene`, 2026-09-11. 상태: **확정 (2026-09-11)**. Jira UNITY-198 의 앞부분. 확정 사항: 통합 명세는 브랜치 매칭(4-3), `gh pr merge` 범위 검사(G6)와 허용 목록, S2 는 자기 `claude/*` 브랜치 커밋 허용, Unity MCP 호출 검사는 제외, PowerShell 은 문서 안내만, `CLAUDE.md` 결정 경계 문구는 이 명세와 같은 PR 에서 반영.
- 범위: **사용자(정서윤) 본인의 Claude Code 세션**에만 적용되는 훅. 팀 공용 하네스(AGENTS.md, Gemini CLI 설정)는 B 단계로 미룬다. 단, 판정 로직은 도구 중립 Python 으로 두어 B 에서 그대로 재사용한다.
- 입력 근거: `CLAUDE.md` 2장·6-2·6-6, 2026-09-11 라운드 5 에서 발생한 역할 침범 3건(통합 세션의 `CLAUDE.md` 규칙 개정 PR #69, S3 재검증 생략 결정, 통합 명세 없이 통합), Claude Code hooks 레퍼런스(`code.claude.com/docs/en/hooks`), 참고 저장소 `XeldarAlz/everything-claude-unity`(Unity 안전 훅 발상)·`donchitos/claude-code-game-studios`(`permissions.deny` 목록).

---

## 0. 한 장 요약

| 무엇 | 어떻게 |
|---|---|
| 세션 역할 선언 | 첫 메시지의 `역할: [브레인]` / `[S2 …]` / `[S3 검증]` / `[통합]` 접두어를 `UserPromptSubmit` 훅이 읽어 `<트리>/.claude/.role` 에 세션 ID 와 함께 기록. 한 세션 = 한 역할, 바꾸려면 새 세션 |
| 편집 경계 | `PreToolUse(Edit|Write|NotebookEdit)`: 역할별 허용 경로 밖이면 차단. 모든 역할 공통으로 `.unity`·`.prefab`·`.meta` 텍스트 편집, 팀원 폴더, `Packages/`·`ProjectSettings/` 차단 |
| git 경계 | `PreToolUse(Bash)`: 역할별로 `git commit/push`, `gh pr` 허용 브랜치 제한. `main` 커밋, 맨 `git stash`, `Packages/`·`ProjectSettings/` 스테이징은 전 역할 차단 |
| 통합 명세 강제 | 통합 세션이 `Assets/`·`Server/` 를 커밋할 때, **현재 브랜치를 `대상 브랜치:` 로 적은** `Docs/Integration/Integration_*.md` 가 없으면 차단 |
| 머지 범위 검사 | `gh pr merge <n>` 시 PR 변경 파일이 사용자 담당 범위 밖(팀원 폴더·`Assets/Main`·`Packages`·`ProjectSettings`)을 포함하면 차단. 통과하면 훅이 문지기이므로 `permissions.allow` 에 `Bash(gh pr merge:*)` 를 둔다 |
| 결정 경계 (문서 규칙) | 채택 판단·검증 생략·규칙 변경·다음 라운드 범위는 브레인만. 다른 세션은 "브레인에 넘긴다"고 답하고 멈춘다 (`CLAUDE.md` 2장에 추가) |
| 구현 | Python 3 스크립트 2개 + `.claude/settings.json`. jq·bash 의존 없음. 해제 스위치 환경변수 |

---

## 1. 배경과 목적

역할 구분은 "어떤 파일을 만지는가"로만 정의돼 있어, 열려 있는 세션에 다음 일을 얹으면 결정까지 그 세션이 내렸다. 훅으로 막을 수 있는 것(파일 경로, git 명령)은 훅이 막고, 훅으로 못 막는 것(결정)은 규칙 문구와 역할 선언으로 세션이 스스로 넘기게 한다.

목표 세 가지:
1. 브레인이 코드를, 통합이 `CLAUDE.md` 를, S2·S3 가 남의 폴더·씬을 건드리는 일이 **도구 호출 단계에서** 막힌다.
2. 세션이 자기 역할을 모르는 상태로 작업하지 못한다 (미선언 = 가장 제한적).
3. 통합은 브레인의 통합 명세 없이 시작할 수 없다.
4. Claude 가 머지하는 PR 은 사용자 담당 범위 안의 파일만 바꾼 것으로 한정된다 (6-6 머지 규칙의 범위 조건을 훅이 강제한다. 채팅 승인 조건은 훅이 대화를 읽지 못하므로 규칙 문구와 로그로 남긴다).

비목표: 팀원 세션 통제, Unity 코드 품질 검사(성능 경고 등), 비용 추적. 이들은 B 단계 또는 별도 라운드.

---

## 2. 역할 선언

### 2-1. 역할 값

| 역할 | 첫 메시지 접두어 (정규식) | 설명 |
|---|---|---|
| `brain` | `^역할:\s*\[브레인\]` | 기획·명세·배포·검토. `Docs/`·`CLAUDE.md` 만 |
| `s2` | `^역할:\s*\[S2[^\]]*\]` | 구현. 워크트리 안 `Assets/Jeong/`·`Server/` |
| `s3` | `^역할:\s*\[S3[^\]]*\]` | 검증. `Docs/Reviews/` 만 |
| `integration` | `^역할:\s*\[통합[^\]]*\]` | 메인 트리 적용·PR·머지 |
| (미선언) | 없음 | 저장소 안 편집·git 쓰기 전부 차단. 안내 메시지로 선언 방법 제시 |

인계 문서의 첫 메시지 형식이 이미 `역할: [브레인] …` 이므로 사용자 습관은 바뀌지 않는다. 칩(spawn_task) 프롬프트도 같은 접두어로 시작하게 브레인이 쓴다.

### 2-2. 저장 위치와 바인딩

- 파일: `<cwd>/.claude/.role` (cwd = 훅 입력의 `cwd`, 워크트리 루트). 내용 `{"role":"brain","session_id":"…","declared_at":"…"}`. gitignore 대상.
- `PreToolUse` 훅은 파일의 `session_id` 가 입력 `session_id` 와 같을 때만 역할로 인정한다. 다르면 미선언으로 본다. 같은 트리를 두 세션이 쓰면 나중 세션이 덮어써 먼저 세션이 미선언이 되는데, 이는 6-6 "같은 트리를 두 세션이 만지지 않는다"와 일치하는 의도된 동작이다.
- `SessionStart`(source `startup`·`clear`) 훅은 `.role` 을 지우고 "역할 미선언" 안내를 출력한다. `resume`·`compact` 는 지우지 않는다.
- `UserPromptSubmit` 훅: 접두어가 있고 `.role` 이 없으면 기록하고 "역할 선언: brain" 을 컨텍스트로 출력. 이미 다른 역할이 기록돼 있으면 **exit 2 로 프롬프트를 차단**하고 "역할 변경은 새 세션에서" 를 표시한다. 같은 역할이면 통과.
- 수동 선언(칩이 아닌 세션이나 접두어를 빠뜨린 경우): `python .claude/hooks/role.py brain` 을 Bash 로 실행. 이 명령은 훅이 항상 허용한다. `role.py` 는 `.claude/.session`(SessionStart 훅이 기록한 현재 세션 ID)을 읽어 바인딩한다.

⚠ 확인 필요: `UserPromptSubmit` 입력의 프롬프트 필드명(`prompt`)과 exit 2 시 표시 문구 위치는 S2 가 구현하며 실제 실행으로 확인한다.

---

## 3. 편집 규칙 (`PreToolUse`, matcher `Edit|Write|NotebookEdit`)

대상 경로 `P` = `tool_input.file_path` 를 절대 경로로 정규화한 뒤, 가장 가까운 상위 `.git`(디렉터리 또는 워크트리의 `.git` 파일)을 저장소 루트로 삼아 만든 상대 경로. 저장소 밖(스크래치패드, 메모리 폴더)은 **항상 허용**.

판정 순서: 공통 차단 → 역할별 허용 → 그 외 차단. 차단은 exit 2 + stderr 한 문단(이유, 대신 할 것, 해제 변수).

### 3-1. 공통 차단 (모든 역할)

| # | 조건 | 메시지 요지 | 해제 |
|---|---|---|---|
| C1 | `P` 확장자 `.unity`·`.prefab`·`.meta`, 또는 `.asset`(단 `*/Scripts/*`, `*/Editor/*`, `*/Plugins/*` 아래는 제외) | 직렬화 파일은 텍스트 편집 금지. Unity MCP `manage_scene`·`manage_gameobject`·`manage_prefabs` 사용 | `HARNESS_ALLOW_SCENE_EDIT=1` |
| C2 | `P` 가 `Assets/Jiho/`, `Assets/Sleepyeon/`, `Assets/Yeonju/`, `Assets/etc/` 아래 | 팀원 폴더. 수정 권고를 보고서에 적는다 (6-2) | `HARNESS_ALLOW_TEAM_PATHS=1` |
| C3 | `P` 가 `Packages/`, `ProjectSettings/`, `UserSettings/`, `Library/` 아래 | 팀 공유 후 커밋 (6-1) | `HARNESS_ALLOW_PROJECT_CONFIG=1` |
| C4 | `P` == `Server/.env` 또는 `.env*` | 비밀 파일 | 없음 |

팀원 폴더·소유 폴더 목록은 `.claude/harness.json`(커밋)의 `owner_paths`·`team_paths` 로 두고, `.claude/harness.local.json`(gitignore)이 있으면 덮어쓴다. 기본값은 정서윤 기준. B 단계에서 팀원별 local 파일로 확장한다.

### 3-2. 역할별 허용 경로

| 역할 | 허용 | 특기 |
|---|---|---|
| `brain` | `Docs/**`, `CLAUDE.md`, `.claude/settings.json`, `.claude/harness*.json` | 코드·씬·프리팹·`Packages` 불가 (2장) |
| `s2` | `Assets/Jeong/**`, `Assets/Tests/**`, `Server/**`, `Docs/Reviews/**`, `.claude/hooks/**` | `Docs/Specs/**` 불가(명세는 브레인), `CLAUDE.md` 불가, `Assets/Main/**` 불가 |
| `s3` | `Docs/Reviews/**` | 재현 스크립트는 스크래치패드에. 기능 수정 불가 |
| `integration` | `Assets/Jeong/**`, `Assets/Main/**`(C1 은 여전히 적용), `Assets/Tests/**`, `Server/**`, `Docs/**`, `.claude/**` | **`CLAUDE.md` 불가** (규칙 개정은 브레인, 2026-09-11 사례) |
| 미선언 | 없음 | 저장소 안 편집 전부 차단. 메시지에 선언 방법 |

`Assets/Resources/**` 는 공용이므로 s2·integration 허용, 나머지 차단.

---

## 4. git 규칙 (`PreToolUse`, matcher `Bash`)

명령 `C` = `tool_input.command`. `&&`·`;`·`|` 로 이어진 복합 명령은 각 조각을 따로 판정하고 하나라도 차단이면 차단. `git -C <경로>` 가 있으면 그 경로를, 없으면 입력 `cwd` 를 대상 트리로 본다. 현재 브랜치는 대상 트리에서 `git rev-parse --abbrev-ref HEAD` 로 읽는다. "메인 트리" = 대상 트리 경로에 `.claude/worktrees/` 가 없는 것.

### 4-1. 전 역할 공통

| # | 조건 | 처리 | 해제 |
|---|---|---|---|
| G1 | 맨 `git stash`, `git stash pop`, `git stash drop` (`push -m`·`apply <sha>`·`list` 는 허용) | 차단. 스택 공유 경고 문구 | 없음 |
| G2 | `git push --force`/`-f`, `git reset --hard`, `git clean -f*`, `rm -rf` | `permissions.deny` 로 막고 훅도 이중 차단 | 없음 |
| G3 | 대상 브랜치가 `main` 인 `git commit`·`git merge`·`git rebase`·`git push origin main` | 차단 (6-6 "main 직접 커밋 금지") | 없음 |
| G4 | `git add`·`git commit` 시 스테이징(인자 또는 `git diff --cached --name-only`)에 `Packages/`, `ProjectSettings/`, 팀원 폴더 포함 | 차단 | `HARNESS_ALLOW_PROJECT_CONFIG=1` / `HARNESS_ALLOW_TEAM_PATHS=1` |
| G5 | `git worktree remove`·`git branch -D` 를 브레인·S2·S3 가 실행 | 차단 (정리는 통합 세션) — 단 브레인은 `docs-*` 워크트리와 `docs/*` 브랜치는 허용 | `HARNESS_ALLOW_CLEANUP=1` |
| G6 | `gh pr merge <n>`: `gh pr view <n> --json files,headRefName,baseRefName` 으로 변경 파일을 읽어, `owner_paths`(`Assets/Jeong/`, `Assets/Tests/`, `Server/`, `Docs/`, `CLAUDE.md`, `.claude/`, `.gitignore`) 밖의 파일이 하나라도 있으면 | 차단. "팀원 폴더·`Assets/Main`·`Packages`·`ProjectSettings` 가 섞인 PR 은 사용자가 직접 머지" 표시. 번호 없이 호출하면 차단. 통과 시 `harness.log` 에 PR 번호·브랜치·파일 수 기록 | `HARNESS_ALLOW_MERGE_SCOPE=1` |
| G9 | git 조회(브랜치·스테이징) 실패 또는 timeout 시 `git commit`·`push`·`gh pr merge`·`gh pr create` | 차단 + `harness.log` `ERROR` (12-2 F10, 2026-09-14 확정) | `HARNESS_DISABLE` 만 |

### 4-2. 역할별

| 역할 | `git commit` | `git push` | `gh pr create` | `gh pr merge` | `git checkout/switch/merge/rebase`(메인 트리) |
|---|---|---|---|---|---|
| `brain` | 브랜치 `docs/*` 이고 대상 트리가 `.claude/worktrees/docs-*` 일 때만 | 같은 조건 | 같은 조건 | headRef 가 `docs/*` 이고 G6 통과 (6-6 docs 즉시 머지) | 차단 |
| `s2` | 브랜치 `claude/*` 인 자기 워크트리만 (로컬 보존용) | 차단 | 차단 | 차단 | 차단 |
| `s3` | 차단 | 차단 | 차단 | 차단 | 차단 |
| `integration` | 브랜치 ≠ `main`; **4-3 통합 명세 검사 통과** | 브랜치 ≠ `main` | 허용 | G6 통과 시 허용. 채팅 승인(6-6)은 훅이 판단하지 못하므로 세션 규칙으로 남고, 머지 기록은 로그로 남는다 | 허용 |
| 미선언 | 차단 | 차단 | 차단 | 차단 | 차단 |

`git status/diff/log/branch/rev-parse/fetch/worktree list/show`, `gh pr view/list`, `npm test`, `node --check` 등 읽기·검증 명령은 역할과 무관하게 훅이 손대지 않는다.

### 4-3. 통합 명세 검사 (integration 의 `git commit`)

스테이징에 `Assets/**` 또는 `Server/**` 가 있으면, 대상 트리의 `Docs/Integration/Integration_*.md` 가운데 **머리 부분에 현재 브랜치를 적은 파일**이 있어야 한다. 형식은 문서 상단 목록의 한 줄:

```
- 대상 브랜치: feat/interrogation-engine-v2
```

훅은 각 `Integration_*.md` 의 앞 40줄에서 `대상 브랜치:\s*(\S+)` 를 찾아 현재 브랜치와 정확히 비교한다. 없으면 차단하고 "브레인 세션에 이 브랜치의 통합 명세를 요청" 을 표시. `Docs/**` 만 스테이징된 커밋은 검사하지 않는다. 브레인은 앞으로 모든 통합 명세에 이 줄을 넣는다(`Integration_*.md` 템플릿 첫 항목). 해제 `HARNESS_SKIP_SPEC_CHECK=1`.

시간 조건은 쓰지 않는다. 하루에 라운드가 여러 번 돌면 이전 라운드 명세가 다음 통합을 통과시키기 때문이다.

---

## 5. 해제 스위치·로그

- `HARNESS_DISABLE=1`: 모든 훅 즉시 exit 0.
- 규칙별 `HARNESS_ALLOW_*`, `HARNESS_SKIP_SPEC_CHECK` 는 위 표대로. 값은 세션이 Bash 로 `export` 해도 훅 프로세스에는 전달되지 않으므로, 사용자가 Claude Code 를 실행하는 셸(또는 `.claude/settings.local.json` 의 `env`)에서 설정한다. 세션 안에서 한 번만 풀고 싶으면 `python .claude/hooks/role.py allow <규칙명> --once` 로 `.claude/.override` 에 1회용 토큰을 남기는 방식을 쓴다 (훅이 읽고 삭제).
- 로그: 차단·허용 판정을 `<cwd>/.claude/harness.log` 에 한 줄씩(시각, 세션 ID 앞 8자, 역할, 도구, 대상, 판정, 규칙 번호). gitignore. 브레인이 라운드 회고에 쓴다.
- 판정은 stderr 로 세션에 보이고, 허용 판정은 조용히 통과(출력 없음).

---

## 6. 파일과 설정

```
.claude/
  settings.json            # 커밋. hooks + permissions.deny + env 없음
  harness.json             # 커밋. owner_paths, team_paths, spec_max_age_hours, 역할 정규식
  harness.local.json       # gitignore. 개인 덮어쓰기 (B 단계에서 팀원별)
  hooks/
    session_rules.py       # PreToolUse(Edit|Write|NotebookEdit, Bash) 판정. stdin JSON → exit 0/2
    role.py                # SessionStart / UserPromptSubmit 처리 + 수동 선언 CLI
    harness_lib.py         # 경로 정규화, 저장소 루트 탐색, 브랜치 조회, 설정 로드, 로그 (도구 중립 코어)
    tests/
      test_session_rules.py  # unittest. 임시 git 저장소·워크트리 만들어 7장 시나리오 재현
  .role / .session / .override / harness.log   # gitignore
```

`.gitignore` 추가: `.claude/.role`, `.claude/.session`, `.claude/.override`, `.claude/harness.log`, `.claude/harness.local.json`, `.claude/settings.local.json`, `.claude/worktrees/`.

`settings.json` (요지):

```json
{
  "permissions": {
    "allow": ["Bash(gh pr merge:*)"],
    "deny": [
      "Bash(git push --force*)", "Bash(git push -f *)", "Bash(git reset --hard*)",
      "Bash(git clean -f*)", "Bash(rm -rf *)", "Read(**/.env*)", "Bash(cat *.env*)"
    ]
  },
  "hooks": {
    "SessionStart": [{ "matcher": "startup|clear", "hooks": [
      { "type": "command", "command": "python \"${CLAUDE_PROJECT_DIR}/.claude/hooks/role.py\" session-start", "timeout": 5 } ] }],
    "UserPromptSubmit": [{ "hooks": [
      { "type": "command", "command": "python \"${CLAUDE_PROJECT_DIR}/.claude/hooks/role.py\" prompt", "timeout": 5 } ] }],
    "PreToolUse": [
      { "matcher": "Edit|Write|NotebookEdit", "hooks": [
        { "type": "command", "command": "python \"${CLAUDE_PROJECT_DIR}/.claude/hooks/session_rules.py\"", "timeout": 10 } ] },
      { "matcher": "Bash", "hooks": [
        { "type": "command", "command": "python \"${CLAUDE_PROJECT_DIR}/.claude/hooks/session_rules.py\"", "timeout": 10 } ] }
    ]
  }
}
```

- `${CLAUDE_PROJECT_DIR}` 는 세션 시작 트리(칩은 워크트리 루트)라 각 워크트리에 커밋된 `.claude/hooks/` 가 그대로 쓰인다. 역할 파일·로그는 입력 `cwd` 기준으로 쓴다.
- 이 PC 는 Git Bash 가 있어 훅이 bash 로 실행된다. Git Bash 가 없는 PC 는 `settings.local.json` 의 훅 항목에 `"shell": "powershell"` 을 넣는다. 이번 구현에는 포함하지 않고 `CLAUDE.md` 6-8 에 한 줄로 안내한다.
- Python 은 3.12 (`python` 명령). 외부 패키지 없음, 표준 라이브러리만.
- MCP 도구(`mcp__UnityMCP__*`)는 이 단계에서 막지 않는다(확정). 브레인이 Unity MCP 로 씬을 고치는 일은 규칙 문구로만 막는다. B 단계 후보: matcher `mcp__UnityMCP__manage_.*` 에 역할 검사.

> **하네스 활성 조건 (2026-09-16).** 훅은 대상 트리에 `.claude/harness.json` 이 있을 때만 검사한다. 워크트리는 메인 트리의 설정도 본다. 따라서
> - **`.claude/harness.json` 은 git 추적 상태를 유지한다.** 빠지거나 `.gitignore` 되면 그 트리의 하네스가 경고 없이 꺼진다
> - **워크트리는 `.claude/worktrees/` 아래에만 만든다.** 메인 트리 판정(`main_tree_of()`)이 이 경로 문자열에 의존하므로, 밖에 만들면 하네스가 경고 없이 꺼진다(`Harness_Core_Portable.md` 9-2)
> - 역할 상태는 `.claude/roles/<세션ID>.json` 에 세션마다 따로 저장한다. 같은 트리를 여러 세션이 써도 덮어쓰지 않는다

---

## 7. 검증 시나리오 (S3 · 자동 테스트)

`test_session_rules.py` 가 임시 저장소를 만들어 아래를 subprocess 로 실행한다. 각 항목은 기대 exit 코드와 stderr 키워드를 검사한다.

| # | 역할 · 트리 | 호출 | 기대 |
|---|---|---|---|
| T1 | brain, `docs-x` 워크트리(`docs/x`) | Edit `Docs/Specs/A.md` | 허용 |
| T2 | brain | Edit `Assets/Jeong/Scripts/A.cs` | 차단, "브레인" |
| T3 | brain | Bash `git commit -m x` (브랜치 `docs/x`) | 허용 |
| T4 | brain, 메인 트리 | Bash `git commit` | 차단 (docs 워크트리 아님) |
| T5 | s2, `claude/x` 워크트리 | Edit `Assets/Jeong/A.cs` / `Server/a.js` | 허용 |
| T6 | s2 | Edit `Assets/Jiho/A.cs` | 차단 C2 |
| T7 | s2 | Edit `Docs/Specs/A.md`, `CLAUDE.md` | 차단 |
| T8 | s2 | Bash `git push` / `gh pr create` | 차단; `git commit`(claude/x) 허용 |
| T9 | s3 | Edit `Docs/Reviews/R.md` 허용, `Server/a.js` 차단 |
| T10 | 모든 역할 | Edit `Assets/Main/Main_Scene.unity`, `X.prefab`, `X.cs.meta` | 차단 C1, 메시지에 MCP 도구명 |
| T11 | integration, `feat/x` | Edit `Assets/Main/Foo.cs` 허용, `CLAUDE.md` 차단 |
| T12 | integration | `git add Packages/manifest.json` | 차단 G4 |
| T13 | integration, `feat/x` | `git commit` with `Assets/` staged: 명세 없음 → 차단; `대상 브랜치: feat/y` 만 있음 → 차단; `대상 브랜치: feat/x` 추가 → 허용 | |
| T14 | integration, 브랜치 `main` | `git commit` | 차단 G3 |
| T15 | 전 역할 | `git stash` / `git stash pop` | 차단 G1; `git stash push -m t` 허용 |
| T16 | 미선언 | Edit `Docs/Reviews/R.md`, Bash `git commit` | 둘 다 차단, 메시지에 선언 방법 |
| T17 | 선언 흐름 | `UserPromptSubmit` "역할: [S2 x] …" → `.role` 생성; 두 번째 "역할: [브레인]" → exit 2 | |
| T18 | 세션 불일치 | `.role` 의 session_id ≠ 입력 | 미선언 취급 |
| T19 | 저장소 밖 | Edit 스크래치패드 경로 | 허용 (역할 무관) |
| T20 | `HARNESS_DISABLE=1` | T2·T14 재실행 | 허용 |
| T21 | 복합 명령 | `git status && git push` (s2) | 차단 |
| T22 | integration | `gh pr merge 12` — PR 파일에 `Assets/Jiho/A.cs` 포함 (gh 를 가짜 실행 파일로 대체) | 차단 G6, "사용자가 직접 머지" |
| T23 | integration / brain | `gh pr merge 13` — 파일이 `Server/`·`Docs/` 만 / headRef `docs/x` 이고 `Docs/` 만 | 허용, 로그 1줄 |
| T24 | integration | `gh pr merge` (번호 없음) | 차단 |

수동 확인(통합 세션, 실제 Claude Code): 이 세션들에서 T2·T10·T13 을 실제로 유발해 차단 문구가 채팅에 보이는지, `harness.log` 에 기록되는지.

---

## 8. `CLAUDE.md` 변경 (브레인이 이 PR 에서 함께 반영)

2장 표 아래에 추가:

> **결정 경계.** 채택·불채택 판단, 검증 단계 생략, 규칙(`CLAUDE.md`) 변경, 다음 라운드 범위 결정은 브레인 세션만 한다. 다른 세션이 이런 요청을 받으면 "브레인 세션에 넘긴다"고 답하고 그 부분은 실행하지 않는다. 통합 세션은 `Docs/Integration/Integration_*.md` 없이 통합을 시작하지 않는다. 세션은 첫 메시지를 `역할: [브레인]`/`[S2 <모듈>]`/`[S3 검증]`/`[통합]` 으로 시작해 역할을 선언하며, 역할을 바꾸려면 새 세션을 연다.

6-8 절 신설(구현 후 통합 PR 에서 채움): 훅 파일 위치, 해제 변수, 로그, 역할 선언 방법.

---

## 9. 도구 중립 고려 (B 단계 대비)

- `harness_lib.py` 의 판정 함수는 `(role, action, target, cwd)` 만 받는다. `action` 은 `edit` / `shell` 두 가지, Claude 의 `tool_name`·Gemini CLI 의 도구명(`write_file`, `replace`, `run_shell_command`)을 얇은 어댑터가 매핑한다.
- 역할 선언 접두어와 `harness.json` 스키마는 AGENTS.md 에 그대로 옮길 수 있게 문구를 문서화한다.
- Gemini CLI 훅 이벤트 이름·입력 형식은 B 단계에서 팀원 버전 확인 후 확정(⚠).

---

## 10. 라운드 분할

| 단계 | 세션 | 산출물 |
|---|---|---|
| A-1 구현 | `[S2 하네스A]` 워크트리 하나 | `.claude/hooks/*.py`, `harness.json`, `settings.json`, `.gitignore`, `tests/`, 보고서 `Docs/Reviews/<날짜>_S2_HarnessA.md` (테스트 원문, ⚠ 항목 확인 결과) |
| A-2 검증 | `[S3 검증]` | 테스트 재실행 + 7장 수동 확인 3건, 코드 리뷰(경로 정규화·Windows 경로·복합 명령 파싱) |
| A-3 통합 | `[통합]` | 브레인이 쓴 `Integration_<날짜>_HarnessA.md` 대로 `feat/harness-session-rules` PR, `CLAUDE.md` 6-8 채움, 라운드 6 을 이 훅 아래서 시작 |

완료 기준: T1~T24 자동 통과, 실제 세션 3건 수동 확인, `HARNESS_DISABLE=1` 로 전부 풀림, 훅 실행 시간 각 1초 미만.

---

## 11. 확정 이력

- 2026-09-11 초안 → 같은 날 확정. 결정: 통합 명세는 시간 조건 대신 `대상 브랜치:` 매칭(4-3); `gh pr merge` 범위 검사 G6 + `permissions.allow`; S2 는 자기 `claude/*` 브랜치 커밋 허용, 푸시·PR 불가; Unity MCP 호출 검사 제외; PowerShell 은 `CLAUDE.md` 6-8 안내만; 결정 경계 문구는 이 명세와 같은 PR 에서 `CLAUDE.md` 2장에 반영.
- 구현 중 실측으로 확정할 것: `UserPromptSubmit` 입력의 프롬프트 필드명과 exit 2 표시 위치 (S2 보고서에 기록).

---

## 12. 후속 수정 확정 (2026-09-14, S3 보고서 `Reviews/2026-09-11_S3_HarnessA.md` 반영)

S3 판정(조건부 통합)과 2026-09-11~14 운영에서 드러난 구멍을 반영해 아래를 **확정**한다. `[S2 하네스A 후속]` 이 구현하고 `[S3 재검증]` 뒤 통합한다.

### 12-1. S3 🔴 (통합 차단)

| # | 확정 |
|---|---|
| F1 | `settings.json` PreToolUse matcher 를 `Bash\|PowerShell` 로. `session_rules.py` 는 `PowerShell` 도구의 `command` 를 Bash 와 같은 4장 규칙으로 판정한다. PowerShell 문법 차이(`;`·`\|` 분리, `&&` 없음)는 조각 분리기에 반영 |
| F2·F3 | `git add <경로들> && git commit` 한 줄에서 add 인자를 **가상 스테이징 집합**에 더해 G4·G8 을 판정한다. `git add .`·`-A`·`--all` 은 `git status --porcelain` 으로 목록을 구한다(S3 실측 27~32ms). 경로 비교는 원본 대소문자를 유지한 채 `normcase` 는 비교용으로만 쓴다(`harness_lib.py:880` 버그 수정) |

### 12-2. S3 🟡 결정

| # | 결정 |
|---|---|
| F4 Bash 파일 쓰기 | **적용한다.** `>`·`>>`·`tee`·`sed -i`·`cp`·`mv`·`rm`·`git rm`·`git checkout -- <경로>`·`git restore` 의 **대상 경로**에 3장 편집 규칙(공통 차단 + 역할별 허용)을 그대로 적용. 브레인이 `Docs/` 에 히어독으로 쓰는 것은 허용 경로라 통과하므로 auto 모드 지시와 충돌하지 않는다. 히어독 본문은 판정하지 않는다(리다이렉션 대상만 본다) |
| F5 래퍼 | `bash -c`·`sh -c`·`python -c`·`eval`·`env`·`command`·`exec`·`time`·`nohup`·`xargs` 뒤 문자열도 재귀적으로 조각 분리해 판정한다. `npm run <script>` 는 `package.json` 의 해당 스크립트 문자열을 읽어 판정한다(없으면 통과) |
| F6 치환 | `$( )`·백틱 안, `{ }`·`if/for/while` 뒤도 조각으로 본다 |
| F7 `gh api` 머지 | `gh api` 인자에 `pulls/<n>/merge` 또는 `mergePullRequest` 가 있으면 전 역할 차단. 머지는 `gh pr merge` 로만 |
| F8 push 변형 | `-uf`·`-fu` 같은 결합 플래그, `+<ref>`, `--mirror`, `--force-with-lease` 도 G2 |
| F9 | `git stash save` 는 맨 `stash` 와 동일하게 G1 |
| F10 fail-open | **git 조회 실패·timeout 시 커밋·푸시·머지는 차단**(브랜치를 모르면 안전 쪽). 훅 내부 예외는 exit 1 유지하되 `harness.log` 에 `ERROR` 로 남긴다. `_GH_TIMEOUT` 은 8초, 훅 timeout 은 15초로 경합 제거 |
| F11 | `--once` 토큰은 그 규칙이 실제로 차단 사유였을 때만 소비한다 |
| F12 프로젝트 밖 저장소 | 역할별 git 규칙(4-2)과 4-3·G6 는 **대상 트리가 CrimeScene 저장소(메인 트리 또는 `.claude/worktrees/*`)일 때만** 적용. 다른 저장소·임시 저장소는 G1·G2 만 적용 |

### 12-3. S2 "명세와 다르게 한 점" 조건부 3건

| # | 결정 |
|---|---|
| (1) 해제 변수의 R1 건너뛰기 | `s2`·`integration` 역할에서만. `brain`·`s3`·미선언은 해제 변수가 있어도 R1 유지 |
| (9) `git add -A` 미탐색 | F2 와 함께 `git status --porcelain` 사용으로 대체 |
| (11) 예외 exit 1 | F10 대로 |

### 12-4. 운영에서 추가된 규칙

| # | 규칙 | 근거 |
|---|---|---|
| **R3** | `integration` 역할은 **현재 브랜치의 통합 명세(`대상 브랜치:` 일치)에 적힌 파일 경로만** Edit/Write/Bash 쓰기 할 수 있다. 명세에 `## 편집 허용 파일` 절(경로 목록, glob 허용)을 두고 훅이 읽는다. 절이 없으면 `Docs/**` 만 허용. 씬(`Assets/Main/*.unity`)은 어차피 C1 로 텍스트 편집 불가 | 통합 세션이 명세 밖 코드를 새로 쓰는 것을 훅이 막지 못함(2026-09-14 409 사례에서 드러남) |
| **R4** | `mcp__ccd_session__spawn_task`(칩 배포)는 `brain` 역할만. matcher `mcp__ccd_session__spawn_task` 로 PreToolUse 에 걸고, 다른 역할은 차단하며 "배포는 브레인 세션" 을 표시 | S2 가 S3 칩을 직접 배포(2026-09-14) |
| **R5** | 통합 세션이 메인 트리에서 `main` 이외 브랜치를 체크아웃한 상태를 `<메인 트리>/.claude/.integration_lock` 에 기록(브랜치·세션 ID·시각)하고, `main` 으로 돌아오면 지운다. `SessionStart`·`UserPromptSubmit` 훅은 이 파일이 있으면 "메인 트리가 통합 중(<브랜치>)이니 거기서 커밋하지 말 것" 을 컨텍스트로 출력한다. GitHub Desktop 은 막지 못하므로 안내용 | 사용자의 메인 트리 커밋 `1ca7691` 고아(2026-09-14) |
| G10 | `.gitignore` 에 `*.pem`·`*.ppk` 추가(이 라운드의 `.gitignore` 변경에 포함). 훅 C4 는 `.pem`·`.ppk` 편집·스테이징도 차단 | EC2 키 배포 시작(2026-09-13) |
| **G11** | `ssh`·`scp` 는 `integration` 역할만, 대상 호스트는 `crimescene-ec2`(사용자 `~/.ssh/config` 별칭) 또는 `ubuntu@15.165.65.99` 만. 다른 역할·다른 호스트는 차단. `settings.json` `permissions.allow` 에 `Bash(ssh crimescene-ec2 *)`·`Bash(ssh ubuntu@15.165.65.99 *)` 를 넣어 분류기 대신 훅이 문지기가 된다. 키 파일은 사용자의 `~/.ssh/` 에만 두고 저장소·세션에 넘기지 않는다(C4·G10) | 통합 세션의 배포 ssh 가 분류기에 3회 차단돼 사용자가 수동 실행(2026-09-13~14) |

### 12-5. 테스트 추가

T25 PowerShell 도구 `git push`(s2) 차단 / T26 `git add Assets/Jeong/A.cs && git commit`(integration, 명세 없음) G8 차단, `git add .` 포함 / T27 `echo x > Assets/Jiho/A.cs`(s2) C2 차단, `cat <<EOF > Docs/Specs/A.md`(brain) 허용 / T28 `bash -c "git push"`(s2) 차단 / T29 `gh api repos/x/pulls/1/merge -X PUT` 차단 / T30 git 실행 실패 주입 시 commit 차단 + 로그 ERROR / T31 스크래치패드 임시 저장소에서 s3 `git commit` 허용 / T32 R3: integration 이 명세 목록 밖 `Assets/Jeong/ChatManager.cs` Edit 차단, 목록 안 파일 허용 / T33 R4: s2 의 `spawn_task` 차단, brain 허용 / T34 R5: lock 파일 있을 때 prompt 훅 출력에 브랜치명 / T35 `.pem` Write·`git add` 차단 / T36 G11: integration 의 `ssh crimescene-ec2 "pm2 restart x"` 허용, s2 의 같은 명령 차단, integration 의 `ssh other-host` 차단.

### 12-6. 통합 명세 템플릿 변경

`Integration_*.md` 머리 항목: `- 대상 브랜치: <branch>`, `- 대상 이슈: <UNITY-n>`, 그리고 `## 편집 허용 파일` 절(R3). 브레인이 앞으로 모든 통합 명세에 넣는다.

### 12-7. 이월 (S3 재검증 2026-09-14, 명세 밖 🟡 2건 — 하네스 B 또는 다음 후속에서)

| # | 내용 | 결정 |
|---|---|---|
| Y-1 | `cp`·`scp` 의 **원본** 인자에 `.pem`·`.ppk` 검사가 없어 키 파일을 저장소 폴더나 원격으로 복사할 수 있다 | 이월. C4 를 "명령 인자 어디에든 비밀 확장자가 있으면 차단"으로 확장 |
| Y-2 | G11 이 `ssh`·`scp` 만 봐서 `sftp`·`rsync -e ssh`·`plink` 은 전 역할 통과 | 이월. G11 대상 명령에 추가 |

S3 재검증 결과: 65/65, F1~F12 전부 해소, R3·R4·R5·G11·F1·F4 실측 통과. 통합 명세 `Integration_2026-09-14_HarnessA.md`.
