---
task: UNITY-215
role: S2
---
# 명세: 작업 그래프·상태 머신 훅 `task_guard.py` (Task_Guard)

- 작성: `[브레인] CrimeScene`, 2026-09-17. 상태: **완료 (2026-09-17, 작업 상태 DONE)**. Jira UNITY-215. 보고: `Reviews/2026-09-17_S2_TaskGuard.md`·`_S3_TaskGuard.md`·`_Integration_TaskGuard.md`. 후속 보강은 `Task_Guard_Hardening.md`(UNITY-216)
- 설계 정본: 하네스 저장소(`github.com/yoonee123/claude-harness`, 로컬 `C:/Unity/Workspace/claude-harness`)의 `Docs/Harness/Harness_Thin.md` 8장 (이 명세는 그 구현 규격이다. 설계와 다르면 설계가 이긴다)
- 사용법 문서: 하네스 저장소의 `Docs/Harness/Harness_Guide.md` 9장
- 이 명세 자체가 첫 작업이다. front matter 의 `task: UNITY-215` 를 S2 가 자기 구현으로 `start`·`IMPLEMENTED` 해 본다(9장)

## 편집 허용 파일

- `~/.claude/hooks/task_guard.py` (신규, 사용자 홈 — 저장소 밖)
- `~/.claude/hooks/tests/test_task_guard.py` (신규)
- `~/.claude/hooks/tests/test_git_guard.py` (신규, 회귀용 최소 5건)
- `Docs/Reviews/2026-09-17_S2_TaskGuard.md` (신규, 구현 보고)

**그 외는 손대지 않는다.** `git_guard.py`, 홈·저장소 `settings.json`, `.gitignore`, `guard.json`, 코드·씬은 범위 밖이다(훅 등록·gitignore 는 통합 세션과 사용자 몫). 워크트리에서 열리므로 저장소 파일은 보고서 하나만 만든다.

---

## 0. 한 장 요약

| 항목 | 결정 |
|---|---|
| 파일 | `~/.claude/hooks/task_guard.py` 하나. 표준 라이브러리만. `git_guard.py` 와 분리 |
| 동작 조건 | cwd 의 저장소(현재 트리 또는 메인 트리)에 `.claude/guard.json` 이 있을 때만. 없으면 조용히 exit 0 |
| 정적 정보 | `<저장소 루트>/Docs/Specs/*.md` 의 front matter (`guard.json` 에 `"specs_dir"` 가 있으면 그 경로) |
| 동적 정보 | `<git 공용 폴더>/task_state.json` — `git rev-parse --path-format=absolute --git-common-dir` 그 자체(보통 `<메인 트리>/.git`). 작업 트리에 두지 않는다(11장 C1) |
| 인터페이스 | CLI 4개(`status`·`start`·`set`·`reset`) + 훅 2개(`--notice`, PreToolUse Bash G-task) |
| 출력 | 사람이 읽는 한 줄 판정(`ALLOW`/`BLOCKED`/`DENY`/`DEPENDENCY_CYCLE`) + 이유. 거부는 exit 2 |
| 실패 | 훅 안의 예외는 통과(exit 0, stderr 에 `[task] 훅 오류(통과)`). CLI 의 예외는 exit 1 |

## 1. 정적 정보 — front matter 파서

파일 첫 줄이 `---` 이면 다음 `---` 까지를 front matter 로 읽는다. 지원 문법은 이 세 가지뿐이다.

```
task: UNITY-220
role: S2
depends_on: [UNITY-218, UNITY-219]
integration_group: round8
```
```
depends_on:
  - UNITY-218
  - UNITY-219
```

- `task` 가 없는 파일은 작업이 아니다(기존 명세 전부). `task` 값은 `^[A-Z]+-\d+$` 이어야 하며 아니면 그 파일을 경고와 함께 건너뛴다.
- 같은 id 가 두 파일에 있으면 `status` 가 오류를 내고(exit 2) 아무 전이도 허용하지 않는다.
- `depends_on` 에 적힌 id 가 어떤 명세에도 없으면 그 의존은 "미충족(UNKNOWN)" 으로 본다 — 시작 차단.
- `role` 은 기록용이다(기본 `S2`). 검사에 쓰지 않는다.
- 값의 앞뒤 공백·따옴표는 벗긴다. 그 외 YAML 문법은 지원하지 않는다(명세에 그렇게 적혀 있다).

## 2. 동적 정보 — 상태 파일

```json
{
  "UNITY-220": {
    "state": "RUNNING",
    "role": "S2",
    "worktree": "C:/Unity/Workspace/CrimeScene/.claude/worktrees/keen-franklin-417720",
    "at": "2026-09-17T14:02:11",
    "note": "",
    "history": [ {"state": "RUNNING", "role": "S2", "at": "2026-09-17T14:02:11", "worktree": "…", "note": ""} ]
  }
}
```

- 파일이 없으면 빈 객체로 본다. 쓰기는 임시 파일에 쓴 뒤 `os.replace` 로 바꾼다(반쯤 쓰인 파일 방지).
- `worktree` 는 `git rev-parse --show-toplevel` 을 정규화한 값(`/` 구분, 드라이브 소문자 무시하고 비교).
- `note` 는 `--note "…"` 로 받는다(보고서 경로 등). 선택.
- 파일에 없는 작업의 상태는 **파생**한다: `depends_on` 전원이 DONE 이면 `READY`, 아니면 `WAITING`. `READY`·`WAITING` 은 절대 저장하지 않는다.

## 3. 상태와 전이 표 (설계 8-2 그대로)

순서: `RUNNING < IMPLEMENTED < VERIFIED < INTEGRATION_READY < INTEGRATED < DONE`. 역할 문자열은 `S2`·`S3`·`integration`·`brain`(대소문자 무시).

| 역할 | 현재 → 대상 |
|---|---|
| S2 | READY→RUNNING (`start` 전용), RUNNING→IMPLEMENTED, IMPLEMENTED→RUNNING |
| S3 | IMPLEMENTED→VERIFIED |
| integration | VERIFIED→INTEGRATION_READY, INTEGRATION_READY→INTEGRATED |
| brain | INTEGRATED→DONE, `reset`(DONE 제외 어느 상태든 항목 삭제) |

표에 없는 조합은 전부 `DENY`. 이유 문장에 **기대 상태**를 넣는다. 예:

```
DENY
UNITY-220: S3 cannot verify a task that is still RUNNING.
Expected state: IMPLEMENTED
```
```
DENY
UNITY-220: S2 cannot mark a task as DONE.
```
```
DENY
UNITY-220: task is DONE and cannot go back to RUNNING.
```

추가 조건:
- `start` 는 `set … RUNNING` 의 별칭이 아니다. `start` 만 READY→RUNNING 을 만들고, 8-3·8-4 검사를 한다. `set <id> RUNNING` 은 IMPLEMENTED→RUNNING(재작업)만 허용.
- IMPLEMENTED 로 갈 때 cwd 의 저장소 루트가 기록된 `worktree` 와 다르면 `DENY` + "started in <워크트리>". 브레인 `reset` 이 유일한 회수 경로.
- INTEGRATION_READY 로 갈 때 같은 `integration_group` 의 다른 작업 중 VERIFIED 미만이 있으면 `DENY` + 그 작업과 상태. 그룹이 없으면 자기만 본다.
- INTEGRATED 로 갈 때 현재가 INTEGRATION_READY 가 아니면 `DENY` (IMPLEMENTED→INTEGRATED 직행 차단이 여기서 걸린다).

## 4. 의존 검사와 그래프

- `start <id>`: (1) 순환 검사 → 있으면 `DEPENDENCY_CYCLE` 과 경로, exit 2, 아무것도 안 함. (2) id 가 명세에 없으면 `DENY unknown task`. (3) 저장 상태가 있으면 `DENY`(RUNNING 이면 `already RUNNING in <worktree> since <at>`, 그 외는 `already <state>`). (4) `depends_on` 중 DONE 이 아닌 것이 있으면:

```
BLOCKED
UNITY-220 cannot start.
Waiting for:
- UNITY-219 : VERIFIED
- UNITY-221 : WAITING
```
(5) 통과하면 RUNNING 기록 후 `ALLOW UNITY-220 RUNNING (worktree …)`.

- 순환 검출은 DFS 로 하고 경로를 `A → B → C → A` 로 출력한다. 순환이 하나라도 있으면 `status`·`start`·`set` 전부 exit 2 (`reset` 은 허용 — 브레인이 풀어야 하므로).
- `status` 출력(사람용, 고정 순서):

```
TASKS (Docs/Specs, state: C:/…/.git/task_state.json)
  UNITY-218  DONE
  UNITY-219  VERIFIED     (S3, 2026-09-17T13:10)
  UNITY-220  WAITING      depends_on: UNITY-219(VERIFIED)
  UNITY-221  READY
  UNITY-222  RUNNING      S2 @ …/keen-franklin-417720 since 2026-09-17T14:02
RUNNABLE NOW: UNITY-221
PARALLEL OK : UNITY-221, UNITY-223   (서로 depends_on 없음)
WAITING     : UNITY-220 ← UNITY-219
```
`--json` 을 주면 같은 내용을 JSON 으로 낸다(테스트용).

## 5. 훅 두 개

`git_guard.py` 와 같은 입력 규약: stdin 으로 Claude Code 훅 JSON(`tool_name`, `tool_input.command`, `cwd`). `sys.stdout/stderr` 를 utf-8 로 재설정한다(Windows cp949).

- **`--notice`** (UserPromptSubmit): guard.json 이 있고, (순환이 있거나 저장된 작업이 하나라도 있으면) 한 줄을 stdout 에 낸다. 예 `[task] RUNNING: UNITY-222(S2) · READY: UNITY-221 · WAITING: UNITY-220 ← UNITY-219` 또는 `[task] DEPENDENCY_CYCLE UNITY-1 → UNITY-2 → UNITY-1 — 모든 작업 차단`. 아무것도 없으면 출력 없음. exit 0.
- **G-task** (PreToolUse, `tool_name` 이 Bash·PowerShell): 명령을 `git_guard.py` 와 같은 `SPLIT` 로 나눠 `gh pr merge <N>` 을 찾는다. `gh pr view <N> --json title,headRefName` 으로 제목·브랜치를 얻어 `[A-Z]+-\d+` 를 찾고, 명세에 있는 작업 id 이면 저장 상태가 VERIFIED 이상이어야 한다. 아니면:

```
차단(G-task): PR 42 는 UNITY-220 의 통합인데 상태가 IMPLEMENTED 다. S3 검증(VERIFIED) 뒤에 머지한다.
```
exit 2. id 가 없거나 명세에 없는 id 면 통과. `gh` 실패는 통과. `docs/*` 브랜치는 검사하지 않는다.

## 6. 하지 않는 것

- 역할 검증(`--role` 은 자기 선언), 세션 id, 잠금 데몬, 스케줄러, 타임아웃 자동 해제.
- `git_guard.py` 수정, 훅 등록(`settings.json`), `.gitignore`, `guard.json` 스키마 변경(`specs_dir` 선택 키만 읽는다).
- Jira 연동. 상태 파일은 Jira 를 갱신하지 않는다.

## 7. 크기·품질

- 약 400줄 이하(처음엔 250 으로 적었으나 2026-09-17 판정 D1 로 완화), 함수 단위로 나눈다(`load_specs`, `load_state`, `save_state`, `derive`, `find_cycle`, `cmd_status`, `cmd_start`, `cmd_set`, `cmd_reset`, `notice`, `pre_tool_use`, `main`).
- 모든 판정 문장은 위 형식 그대로. 첫 줄은 항상 `ALLOW`/`BLOCKED`/`DENY`/`DEPENDENCY_CYCLE` 중 하나.
- Windows 경로(`\`)와 Git Bash 경로(`/c/…`) 둘 다 `norm()` 으로 맞춘다. `git_guard.py` 의 `norm`·`main_tree` 를 복사해 써도 된다(공유 모듈은 만들지 않는다 — 파일 하나가 원칙).

## 8. 테스트 (`tests/test_task_guard.py`, `python -m unittest`)

임시 폴더에 `git init` 한 저장소 + `git worktree add` 한 워크트리 + `.claude/guard.json` + `Docs/Specs/*.md` 를 만들어 실제 파일로 돌린다. 모듈을 import 해 `main(argv, cwd=…)` 를 호출하거나 subprocess 로 실행한다(둘 중 하나로 통일).

| # | 케이스 | 기대 |
|---|---|---|
| 1 | 의존 전부 DONE → `start` | ALLOW, RUNNING 저장 |
| 2 | 의존 하나 VERIFIED → `start` | BLOCKED, `Waiting for` 에 그 id 와 VERIFIED |
| 3 | 의존 없음 → `status` | READY 로 파생, RUNNABLE NOW 에 포함 |
| 4 | A→B→C→A 순환 → `start`·`status` | DEPENDENCY_CYCLE 경로 출력, exit 2 |
| 5 | 독립 작업 둘 → `status` | PARALLEL OK 에 둘 다 |
| 6 | READY → `start` (S2) | ALLOW |
| 7 | RUNNING → IMPLEMENTED (S2, 같은 워크트리) | ALLOW |
| 8 | IMPLEMENTED → VERIFIED (S3) | ALLOW |
| 9 | VERIFIED → INTEGRATION_READY (integration, 그룹 전원 VERIFIED) | ALLOW |
| 10 | INTEGRATION_READY → INTEGRATED (integration) | ALLOW |
| 11 | INTEGRATED → DONE (brain) | ALLOW, 이후 의존하던 작업이 READY 로 파생 |
| 12 | IMPLEMENTED → DONE (S2) | DENY `S2 cannot mark a task as DONE` |
| 13 | RUNNING → VERIFIED (S3) | DENY, `Expected state: IMPLEMENTED` |
| 14 | IMPLEMENTED → INTEGRATED (integration) | DENY |
| 15 | 의존 미충족 작업 `start` 와 `set RUNNING` | 둘 다 거부 |
| 16 | DONE → RUNNING (S2)·`reset` (brain) | 둘 다 거부 |
| 17 | 회귀: `tests/test_git_guard.py` — G-main 커밋 차단, G-main push main 차단, 워크트리 브랜치 통과, G-merge 금지 경로 차단, docs PR 통과(`sh` 를 monkeypatch) | 5건 통과 |
| 18 | guard.json 없는 저장소에서 CLI·훅 | 아무것도 안 하고 exit 0 |
| 19 | 워크트리에서 `start` 뒤 메인 트리에서 `status` | 같은 상태 파일을 본다(RUNNING 표시) |
| 20 | 다른 워크트리에서 IMPLEMENTED 시도 / RUNNING 인 작업 재 `start` / G-task: IMPLEMENTED 작업의 PR 머지 | 셋 다 거부, VERIFIED 뒤 G-task 통과 |
| 21 | 메인 트리에서 `git stash push -u -m t`·브랜치 전환 뒤 `status` / `git status --porcelain` | 상태가 그대로이고, 상태 파일이 porcelain 출력에 나오지 않는다(C1) |

18·19·20 이 명세 10장의 "기존 permissions 정책과 충돌 없음·워크플로 정상·docs PR 정상" 에 해당한다.

## 9. 구현 뒤 — 자기 작업으로 실행해 본다

이 명세의 `task: UNITY-215` 가 첫 작업이다. 구현이 끝나면 워크트리에서:

```
python ~/.claude/hooks/task_guard.py status
python ~/.claude/hooks/task_guard.py start UNITY-215 --role S2
python ~/.claude/hooks/task_guard.py set UNITY-215 IMPLEMENTED --role S2 --note "Docs/Reviews/2026-09-17_S2_TaskGuard.md"
```

출력 원문을 보고서에 붙인다. 이때 `.git/task_state.json` 이 생긴다(git 밖이라 `git status` 에 보이지 않는다).

## 10. 보고서 (`Docs/Reviews/2026-09-17_S2_TaskGuard.md`)

파일별 줄 수, 테스트 20건 결과 원문, 9장 출력 원문, 설계 8장과 다르게 한 곳(있으면 이유), 통합 세션에 넘길 것: 홈 `settings.json` 등록 두 줄(아래). `.gitignore` 는 건드리지 않는다(C1 로 필요 없어졌다).

```json
"PreToolUse": [{ "matcher": "Bash|PowerShell", "hooks": [
  { "type": "command", "command": "python C:/Users/User/.claude/hooks/git_guard.py", "timeout": 15 },
  { "type": "command", "command": "python C:/Users/User/.claude/hooks/task_guard.py", "timeout": 15 } ] }],
"UserPromptSubmit": [{ "hooks": [
  { "type": "command", "command": "python C:/Users/User/.claude/hooks/git_guard.py --notice", "timeout": 5 },
  { "type": "command", "command": "python C:/Users/User/.claude/hooks/task_guard.py --notice", "timeout": 5 } ] }]
```

## 11. 브레인 판정 (2026-09-17, S2 보고 `Docs/Reviews/2026-09-17_S2_TaskGuard.md` 에 대해)

- **D1~D12 전부 채택.** D1(379줄): 함수 최대 34줄로 잘게 나뉘어 있고 250 은 브레인의 추정치였다 — 줄이지 않는다. D2(명세는 현재 트리에서 읽음): 채택, 부작용(트리마다 그래프가 다르게 보일 수 있음)은 D9 의 `(no spec)` 표시로 드러난다. D3~D12: 명세의 빈칸을 같은 틀로 채운 것이라 그대로 명세로 삼는다. D11 의 논리(READY 끼리는 서로 의존일 수 없다)는 옳다.
- **C1 (변경 요청, 재작업).** 상태 파일 위치를 메인 트리 `.claude/task_state.json` 에서 **git 공용 폴더 `task_state.json`** 으로 옮긴다. 근거: 첫 실행 뒤 몇 시간 만에 사용자의 GitHub Desktop 브랜치 전환으로 상태 파일이 사라져 UNITY-215 가 READY 로 되돌아갔다(설계 8-1). 바꿀 곳은 `state_path()` 와 `status` 머리줄, 테스트 19 의 경로 기대값, 새 테스트 21. `.gitignore` 작업은 없어진다.
- 재작업 절차: 상태가 사라졌으므로 S2 가 같은 워크트리에서 `start UNITY-215 --role S2` 부터 다시 한다(정상 경로). 끝나면 보고서에 "## 7. 재작업 C1" 절을 덧붙이고 `set … IMPLEMENTED`.

## 12. 브레인 판정 2 (2026-09-17, S3 보고 `Docs/Reviews/2026-09-17_S3_TaskGuard.md` 에 대해)

**조건부 채택. 훅 등록 진행(같은 날 홈 `settings.json` 에 두 줄 반영).** 테스트 27건 통과, 명세 3·4·5장 형식·8장 1~21·C1 충족. S3 가 UNITY-215 를 VERIFIED 로 올렸다.

| 결함 | 판정 |
|---|---|
| F1 동시 쓰기 손상 | **수용 + 후속.** 16개 동시 `start` 폭주에서만 재현됐고(2개 동시 60라운드 손상 0), 훅은 고장 시 열리며, 복구는 파일 삭제다. 복구 절차를 가이드 9장에 적는다. 코드 보강(pid 임시 파일·`os.replace` 재시도·깨진 파일 안내)은 UNITY-216 |
| F2 파서가 열리는 쪽으로 틀림(`-ID`, 들여쓴 키) | **수용 + 후속.** 브레인이 명세를 쓴 뒤 `status` 로 `depends_on` 표시를 눈으로 확인한다(가이드 9장). 경고 출력은 UNITY-216 |
| F3 G-task 가 못 보는 명령 형태 | **규약으로 먼저 막고 후속.** 머지는 `gh pr merge <번호> …` 형태로만 한다(가이드 9장, 통합 명세). `git_guard.py` G-merge 도 같은 구멍이라 두 훅을 함께 고친다 — UNITY-216 |
| F4 브랜치명 소문자 id | 수용. 통합 PR **제목에 작업 id 를 대문자로** 적는 것을 규약으로 한다. 코드는 UNITY-216 |
| F5 객체가 아닌 JSON 상태 파일 | 후속(UNITY-216) |
| F6 명세 4장 예시 경로·테스트 docstring | 명세는 이 PR 에서 정정. docstring 은 UNITY-216 |

실제 `gh` 로 G-task 가 차단하는 경로는 통합 세션이 초안 PR #142 로 **실측해 통과**했다(PreToolUse 훅이 `차단(G-task)` 로 거부, 머지 없음, PR 닫음 — `Docs/Reviews/2026-09-17_Integration_TaskGuard.md` 3장). 같은 날 브레인이 `set UNITY-215 DONE` 으로 마감했고 UNITY-216 이 READY 로 풀렸다.

**후속 완료 (2026-09-17 18:35).** 위 표의 "후속" 항목(F1~F6)은 UNITY-216 으로 같은 날 코드 보강까지 끝났다(`Task_Guard_Hardening.md` 4장). 이 명세 1·2·5장이 말하는 동작 중 달라진 것: 깨진 상태 파일은 `DENY` 로 거부, 문법 밖 front matter 줄은 `WARN`, G-task 가 보는 머지 명령 형태가 넓어짐, 임시 파일 이름은 `task_state.json.<pid>.tmp`.

