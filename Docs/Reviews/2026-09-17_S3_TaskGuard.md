# S3 검증 보고: `task_guard.py` (UNITY-215)

- 작성: `[S3 검증] task_guard.py`, 2026-09-17. 워크트리 `.claude/worktrees/elated-chaplygin-394f24`
- 대상: `C:/Users/User/.claude/hooks/task_guard.py`(379줄), `tests/test_task_guard.py`(356줄), `tests/test_git_guard.py`(95줄)
- 규격: origin/main(`ec242b0`) 의 `Docs/Specs/Task_Guard.md`, 설계 `Docs/Harness/Harness_Thin.md` 8장, S2 보고 `claude/vigilant-poitras-b6a075:Docs/Reviews/2026-09-17_S2_TaskGuard.md`
- 이 세션은 코드·테스트·설정을 고치지 않았다. 재현은 전부 스크래치패드의 임시 저장소에서 했고, 실제 저장소에서는 stash·clean·머지를 실행하지 않았다
- 검증 시점 파일 지문(sha256 앞 12자): `task_guard.py 41e511e70b05`, `test_task_guard.py b5fa851269c1`, `test_git_guard.py 58fe2ed45876`, `git_guard.py 13256b6dfed9`

## 0. 판정 권고

**조건부 통과.** 명세 3·4·5장의 판정·출력 형식, 8장 테스트 1~21, 11장 C1(상태 파일 위치)은 전부 충족한다. 훅 등록(홈 `settings.json` 두 줄)을 막을 결함은 없다. 조건은 아래 결함 중 **F1 을 브레인이 판정**하는 것이다(한 줄 재작업이냐, 수용하고 복구 절차를 문서에 적느냐). 나머지는 기록·문서 반영 대상이다. 채택 여부는 브레인 몫이다.

| # | 심각도 | 결함 | 위치 |
|---|---|---|---|
| F1 | 중 | 동시 쓰기에서 "나중 쓰기가 이긴다"(S2 5장)를 넘어 **상태 파일이 깨진 JSON 이 될 수 있다.** 깨지면 `reset` 포함 CLI 전부 exit 1, 훅은 통과(= G-task 꺼짐). CLI 로는 복구할 수 없다 | `task_guard.py:129-132` |
| F2 | 하 | 명세 문법 밖 입력 두 가지에서 **의존이 조용히 사라져 READY 가 된다**(열리는 쪽으로 틀림): `-ID`(하이픈 뒤 공백 없음), 들여쓴 키 | `task_guard.py:83-84` |
| F3 | 하(명세 상속) | G-task 가 못 보는 흔한 형태: 플래그가 번호 앞, 번호 생략, `gh.exe`·전체 경로 호출. 저장소 `CLAUDE.md` 1절이 전체 경로를 안내하고 있어 악의 없이도 나온다 | `task_guard.py:310`, `:367` |
| F4 | 하(명세대로) | 브랜치명의 소문자 id(`feat/unity-220`)는 안 잡힌다. 제목에 대문자 id 가 있어야 걸린다 | `task_guard.py:318` |
| F5 | 정보 | 상태 파일이 JSON 이지만 객체가 아니면(`[]`) 경고 없이 빈 상태로 보고 다음 쓰기에 덮는다 | `task_guard.py:126` |
| F6 | 문서 | 명세 4장 `status` 예시 머리줄이 아직 `…/.claude/task_state.json`(C1 이전). 테스트 파일 docstring 은 "20건"(실제 22건) | `Docs/Specs/Task_Guard.md` 4장, `test_task_guard.py:2` |

실측하지 못한 것: **실제 `gh` 로 G-task 가 차단하는 경로.** 저장소의 PR 중 제목·브랜치에 `[A-Z]+-\d+` 가 있는 것은 #93 하나뿐이고 그것은 `docs/*` 다. 실제 `gh` 로는 통과 경로만 확인했다(4장). 차단 경로는 가짜 `gh` 로만 확인됐다(테스트 20, 이 보고서 4-2).

## 1. 테스트 실행과 명세 8장 대응

`python -m unittest discover -s C:/Users/User/.claude/hooks/tests -v` (Python 3.12.10, cwd 는 `%TEMP%`):

```
test_1_commit_on_main_blocked (test_git_guard.GitGuardRegression.test_1_commit_on_main_blocked) ... ok
test_2_push_to_main_blocked (test_git_guard.GitGuardRegression.test_2_push_to_main_blocked) ... ok
test_3_worktree_branch_passes (test_git_guard.GitGuardRegression.test_3_worktree_branch_passes) ... ok
test_4_merge_with_denied_path_blocked (test_git_guard.GitGuardRegression.test_4_merge_with_denied_path_blocked) ... ok
test_5_docs_pr_passes (test_git_guard.GitGuardRegression.test_5_docs_pr_passes) ... ok
test_04_cycle_blocks_everything (test_task_guard.Cycle.test_04_cycle_blocks_everything) ... ok
test_01_deps_done_start_allowed (test_task_guard.Graph.test_01_deps_done_start_allowed) ... ok
test_02_dep_verified_blocks_start (test_task_guard.Graph.test_02_dep_verified_blocks_start) ... ok
test_03_no_deps_is_ready (test_task_guard.Graph.test_03_no_deps_is_ready) ... ok
test_05_independent_tasks_parallel (test_task_guard.Graph.test_05_independent_tasks_parallel) ... ok
test_15_unmet_deps_start_and_set_running_refused (test_task_guard.Graph.test_15_unmet_deps_start_and_set_running_refused) ... ok
test_06_ready_to_running (test_task_guard.Machine.test_06_ready_to_running) ... ok
test_07_running_to_implemented_same_worktree (test_task_guard.Machine.test_07_running_to_implemented_same_worktree) ... ok
test_08_implemented_to_verified (test_task_guard.Machine.test_08_implemented_to_verified) ... ok
test_09_integration_ready_needs_whole_group (test_task_guard.Machine.test_09_integration_ready_needs_whole_group) ... ok
test_10_integration_ready_to_integrated (test_task_guard.Machine.test_10_integration_ready_to_integrated) ... ok
test_11_done_by_brain_unlocks_dependents (test_task_guard.Machine.test_11_done_by_brain_unlocks_dependents) ... ok
test_12_s2_cannot_mark_done (test_task_guard.Machine.test_12_s2_cannot_mark_done) ... ok
test_13_s3_cannot_verify_running (test_task_guard.Machine.test_13_s3_cannot_verify_running) ... ok
test_14_implemented_cannot_jump_to_integrated (test_task_guard.Machine.test_14_implemented_cannot_jump_to_integrated) ... ok
test_16_done_is_final (test_task_guard.Machine.test_16_done_is_final) ... ok
test_17_does_not_interfere_with_git_guard_cases (test_task_guard.Machine.test_17_does_not_interfere_with_git_guard_cases) ... ok
test_19_worktree_and_main_tree_share_state (test_task_guard.Machine.test_19_worktree_and_main_tree_share_state) ... ok
test_20_duplicate_run_and_unverified_merge_refused (test_task_guard.Machine.test_20_duplicate_run_and_unverified_merge_refused) ... ok
test_21_state_survives_stash_and_branch_switch (test_task_guard.Machine.test_21_state_survives_stash_and_branch_switch) ... ok
test_18_without_guard_json_nothing_happens (test_task_guard.NoGuard.test_18_without_guard_json_nothing_happens) ... ok
test_front_matter_rules (test_task_guard.Parser.test_front_matter_rules) ... ok

----------------------------------------------------------------------
Ran 27 tests in 15.666s

OK
```

S2 주장(27건 OK)과 같다. 테스트 코드를 읽고 명세 표와 하나씩 맞춘 결과:

| 명세 # | 테스트 메서드 | 기대를 실제로 단언하는가 |
|---|---|---|
| 1 | `Graph.test_01` | ✓ exit 0, `ALLOW T-3 RUNNING (worktree `, 저장 상태·history 역할 |
| 2 | `Graph.test_02` | ✓ 첫 3줄 `BLOCKED`/`T-3 cannot start.`/`Waiting for:`, `- T-2 : VERIFIED`, DONE 인 T-1 은 안 나옴, 미저장 |
| 3 | `Graph.test_03` | ✓ READY 파생, RUNNABLE NOW, 미지 의존 `T-9(UNKNOWN)`, front matter 없는 명세 제외, 파일 미생성 |
| 4 | `Cycle.test_04` | ✓ `status`·`start`·`set` 세 가지 exit 2 와 경로 줄, `--notice` 문장. **`reset` 허용은 단언 없음**(2장 (1)에서 수동 확인) |
| 5 | `Graph.test_05` | ✓ `--json` 의 `parallel`, 사람용 `PARALLEL OK : T-1, T-2` |
| 6 | `Machine.test_06` | ✓ 소문자 역할 `s2` 포함 |
| 7 | `Machine.test_07` | ✓ 출력 전문 일치, `--note` 저장, 재작업 IMPLEMENTED→RUNNING |
| 8 | `Machine.test_08` | ✓ 메인 트리 cwd 에서 S3 |
| 9 | `Machine.test_09` | ✓ 거부(`- M-2 : IMPLEMENTED`) 뒤 전원 VERIFIED 에서 허용 |
| 10 | `Machine.test_10` | ✓ |
| 11 | `Machine.test_11` | ✓ DONE 전 `M-3 WAITING … M-1(INTEGRATED)`, 후 READY·RUNNABLE |
| 12 | `Machine.test_12` | ✓ 출력 전문 일치(+S2→VERIFIED 거부) |
| 13 | `Machine.test_13` | ✓ 출력 전문 일치, 상태 불변 |
| 14 | `Machine.test_14` | ✓ `Expected state: INTEGRATION_READY` |
| 15 | `Graph.test_15` | ✓ `start` BLOCKED, `set RUNNING` DENY, 미저장 |
| 16 | `Machine.test_16` | ✓ DONE→RUNNING, DONE `start`, DONE `reset` 거부(+S2 의 reset 거부, 브레인 reset 허용) |
| 17 | `test_git_guard.py` 5건 + `Machine.test_17` | ✓ 명세가 나열한 5건 그대로. `test_17` 은 두 훅의 비간섭 추가 확인 |
| 18 | `NoGuard.test_18` | ✓ CLI 3종·`--notice`·G-task·git 아닌 폴더 모두 `(0, "", "")`, 상태 파일 미생성 |
| 19 | `Machine.test_19` | ✓ `.git/task_state.json` 존재, 작업 트리에 없음, 메인 트리 `status` 머리줄 경로·RUNNING 줄, 다른 워크트리 `--notice` |
| 20 | `Machine.test_20` | ✓ 세 거부 + Bash·PowerShell 차단 문장 전문, docs·미지 id·gh 실패·비 Bash 도구 통과, VERIFIED 뒤 통과 |
| 21 | `Machine.test_21` | ✓ `stash push -u -m t`(미추적 파일이 실제로 치워졌는지까지 단언) → 브랜치 전환 → 상태 유지, `--porcelain --ignored` 에 없음, `clean -fdx` 뒤에도 유지 |
| (추가) | `Parser.test_front_matter_rules` | 잘못된 id 경고·건너뜀, 따옴표, 중복 id exit 2, `--role` 누락 exit 1 |

**빠진 명세 케이스는 없다.** 테스트가 단언하지 않는 명세 동작(빠진 "케이스"가 아니라 8장 표에 없는 것): 순환 중 `reset` 허용, 깨진 훅 JSON·깨진 상태 파일의 훅 통과, CRLF·탭 입력. 셋 다 아래에서 손으로 확인했고 명세대로다.

## 2. 수동 재현 (임시 저장소 + 워크트리 2개, 실물 CLI 를 subprocess 로)

`<S>` = 세션 스크래치패드. 출력의 긴 경로만 `<S>` 로 줄였고 나머지는 원문이다. 명세: `UNITY-1`·`UNITY-2`(의존 없음), `UNITY-3`(`depends_on: [UNITY-1, UNITY-2]`), `UNITY-4`·`UNITY-5`(`integration_group: g1`).

**독립 작업의 PARALLEL OK**
```
$ (wt1) task_guard.py status
TASKS (Docs/Specs, state: <S>/run_170950/repo/.git/task_state.json)
  UNITY-1  READY
  UNITY-2  READY
  UNITY-3  WAITING      depends_on: UNITY-1(READY), UNITY-2(READY)
  UNITY-4  READY
  UNITY-5  READY
RUNNABLE NOW: UNITY-1, UNITY-2, UNITY-4, UNITY-5
PARALLEL OK : UNITY-1, UNITY-2, UNITY-4, UNITY-5   (서로 depends_on 없음)
WAITING     : UNITY-3 ← UNITY-1, UNITY-2
exit=0
```

**오전이 4: 의존 미충족 `start` · `set RUNNING`**
```
$ (wt1) task_guard.py start UNITY-3 --role S2
BLOCKED
UNITY-3 cannot start.
Waiting for:
- UNITY-1 : READY
- UNITY-2 : READY
exit=2

$ (wt1) task_guard.py set UNITY-3 RUNNING --role S2
DENY
UNITY-3: S2 cannot rework a task that is still WAITING.
Expected state: IMPLEMENTED
Use `start` to begin a task.
exit=2
```

**의존 하나 VERIFIED → BLOCKED / 전부 DONE → ALLOW** (UNITY-1 DONE, UNITY-2 VERIFIED 뒤)
```
$ (wt1) task_guard.py start UNITY-3 --role S2
BLOCKED
UNITY-3 cannot start.
Waiting for:
- UNITY-2 : VERIFIED
exit=2
  … UNITY-2 를 INTEGRATION_READY → INTEGRATED → DONE (각각 ALLOW, exit=0) …
$ (wt1) task_guard.py start UNITY-3 --role S2
ALLOW UNITY-3 RUNNING (worktree <S>/run_170950/wt1)
exit=0
```

**RUNNING 재시작 거부 / 다른 워크트리 IMPLEMENTED 거부 / 오전이 2: S3 가 RUNNING→VERIFIED**
```
$ (wt2) task_guard.py start UNITY-3 --role S2
DENY
UNITY-3: already RUNNING in <S>/run_170950/wt1 since 2026-09-17T17:09:55.
exit=2

$ (wt2) task_guard.py set UNITY-3 IMPLEMENTED --role S2
DENY
UNITY-3: started in <S>/run_170950/wt1. Only that worktree can mark it IMPLEMENTED (here: <S>/run_170950/wt2). brain `reset` is the only way back.
exit=2

$ (wt1) task_guard.py set UNITY-3 VERIFIED --role S3
DENY
UNITY-3: S3 cannot verify a task that is still RUNNING.
Expected state: IMPLEMENTED
exit=2
```

**오전이 1·3: S2→DONE, 통합이 IMPLEMENTED→INTEGRATED** (UNITY-3 IMPLEMENTED 뒤)
```
$ (wt1) task_guard.py set UNITY-3 DONE --role S2
DENY
UNITY-3: S2 cannot mark a task as DONE.
exit=2

$ (wt1) task_guard.py set UNITY-3 INTEGRATED --role integration
DENY
UNITY-3: integration cannot integrate a task that is still IMPLEMENTED.
Expected state: INTEGRATION_READY
exit=2
```

**오전이 5: DONE→RUNNING · DONE `reset`**
```
$ (wt1) task_guard.py set UNITY-1 RUNNING --role S2
DENY
UNITY-1: task is DONE and cannot go back to RUNNING.
exit=2

$ (repo) task_guard.py reset UNITY-1 --role brain
DENY
UNITY-1: task is DONE and cannot be reset.
exit=2
```

**`integration_group` 한 명이 IMPLEMENTED** (UNITY-4 VERIFIED, UNITY-5 IMPLEMENTED)
```
$ (repo) task_guard.py set UNITY-4 INTEGRATION_READY --role integration
DENY
UNITY-4: integration_group g1 is not fully VERIFIED.
Waiting for:
- UNITY-5 : IMPLEMENTED
exit=2
```

**(1) 순환 A→B→C→A — 전면 차단, `reset` 만 허용** (`UNITY-4` 는 순환이 생기기 전 RUNNING 이었다고 두고 상태 파일에 직접 심었다)
```
$ task_guard.py status
DEPENDENCY_CYCLE
UNITY-1 → UNITY-2 → UNITY-3 → UNITY-1
No task can start or change state until the cycle is removed.
exit=2

$ task_guard.py status --json
{"error": "DEPENDENCY_CYCLE\nUNITY-1 → UNITY-2 → UNITY-3 → UNITY-1\nNo task can start or change state until the cycle is removed."}
exit=2

$ task_guard.py start UNITY-1 --role S2          → 같은 3줄, exit=2
$ task_guard.py set UNITY-4 IMPLEMENTED --role S2 → 같은 3줄, exit=2   (순환 밖 작업도 막힌다)

$ task_guard.py --notice
[task] DEPENDENCY_CYCLE UNITY-1 → UNITY-2 → UNITY-3 → UNITY-1 — 모든 작업 차단
exit=0

$ task_guard.py reset UNITY-4 --role S2
DENY
UNITY-4: S2 cannot reset a task. Only brain can.
exit=2

$ task_guard.py reset UNITY-4 --role brain
ALLOW UNITY-4 reset (was RUNNING, now READY)
exit=0
```

**형식 대조 결과.** 모든 판정의 첫 줄은 `ALLOW`/`BLOCKED`/`DENY`/`DEPENDENCY_CYCLE` 중 하나다. 명세 3장의 예문 세 개(`S3 cannot verify … still RUNNING.` + `Expected state: IMPLEMENTED`, `S2 cannot mark a task as DONE.`, `task is DONE and cannot go back to RUNNING.`)와 4장 `BLOCKED` 블록·`ALLOW <id> RUNNING (worktree …)`·`A → B → C → A`·`status` 줄 형식(상태 칸 12자, `RUNNABLE NOW:`/`PARALLEL OK :`/`WAITING     :`)이 글자 단위로 같다. 명세에 예문이 없는 문장은 D3~D6 채택분과 같다. 편차 없음.

## 3. 상태 파일 위치 (C1)

```
-rw-r--r-- 1 User 197121 8009 Sep 17 17:09 <S>/run_170950/repo/.git/task_state.json
$ find repo wt1 wt2 -name 'task_state*' -not -path '*/.git/*'      → 출력 없음
$ git status --porcelain --ignored   (repo, wt1, wt2 각각)          → 세 곳 모두 출력 없음
$ echo x > repo/untracked.txt; git -C repo stash push -u -m t
Saved working directory and index state On main: t
$ git -C repo checkout -q -b feat/other; ls repo/untracked.txt
ls: cannot access '…/untracked.txt': No such file or directory      (stash 가 미추적 파일을 실제로 치웠다)
$ (repo) task_guard.py status
  UNITY-1  DONE
  UNITY-2  DONE
  UNITY-3  IMPLEMENTED  (S2, 2026-09-17T17:09)
  UNITY-4  VERIFIED     (S3, 2026-09-17T17:09)
  UNITY-5  IMPLEMENTED  (S2, 2026-09-17T17:09)
exit=0                                                                (전환 전과 같다)
```

워크트리에서 기록한 상태도 `<메인 트리>/.git/task_state.json` 한 곳에만 생긴다(워크트리의 `.git/worktrees/<이름>/` 아래가 아니다). guard.json 없는 저장소에서는 `start` 를 불러도 파일이 생기지 않았다. 실제 저장소: `C:/Unity/Workspace/CrimeScene/.git/task_state.json`, 메인 트리가 `fix/notebook-inventory` 인 지금도 이 워크트리에서 `UNITY-215 IMPLEMENTED (S2, 2026-09-17T17:04)` 로 읽힌다. C1 충족.

## 4. 훅 경로 (stdin JSON 을 직접 넣음. `gh pr merge` 는 한 번도 실행하지 않았다)

### 4-1. 실제 `gh`, 실제 저장소 워크트리 cwd

```
gh pr view 118: {"headRefName":"feat/interrogation-client-v2","state":"MERGED","title":"[Feat] 심문 클라이언트 v2 세션 연동 (409 해결)"}
gh pr view 124: {"headRefName":"refactor/harness-thin","state":"MERGED","title":"[Refactor] 얇은 하네스로 전환: …"}
gh pr view 93:  {"headRefName":"docs/integration-harness-a-jira","state":"MERGED","title":"[Docs] 하네스 A 통합 보고서: Jira 갱신 키(UNITY-198) 첨부"}

$ task_guard.py --notice            stdin {"cwd": "…/elated-chaplygin-394f24"}
[task] IMPLEMENTED: UNITY-215(S2)
exit=0
$ task_guard.py   stdin {"tool_name":"Bash","tool_input":{"command":"gh pr merge 118 --merge --delete-branch --admin"},"cwd":"…"}
exit=0            (id 없는 PR 통과)
$ 같은 입력, tool_name "PowerShell", PR 124      → exit=0
$ PR 93 (docs/*, 제목에 UNITY-198)               → exit=0
$ PR 999999 (없는 PR → gh 실패)                  → exit=0
$ stdin "not json {{{"
[stderr] [task] 훅 오류(통과): Expecting value: line 1 column 1 (char 0)
exit=0
$ stdin 빈 문자열                                 → 같은 stderr, exit=0
```

`gh` 는 Git Bash·PowerShell·python `shutil.which` 모두에서 PATH 로 풀린다(`C:\Program Files\GitHub CLI\gh.exe`).

guard.json 없는 저장소(`GH_REPO` 를 줘서 gh 가 동작하는 조건에서도)·git 이 아닌 폴더: G-task·`--notice`·`status`·`start` 모두 출력 없이 exit 0, 상태 파일 미생성.

깨진 상태 파일(`{"UNITY-1": {"state": "RUNN`):
```
$ task_guard.py status
[stderr] [task] 오류: Unterminated string starting at: line 1 column 23 (char 22)
exit=1
$ task_guard.py reset UNITY-1 --role brain        → 같은 오류, exit=1   ← CLI 로는 복구 불가 (F1 과 연결)
$ task_guard.py --notice
[stderr] [task] 훅 오류(통과): Unterminated string …
exit=0
$ G-task (PR 118)                                  → 같은 stderr, exit=0
```
명세 0장(훅 예외는 통과, CLI 예외는 exit 1)대로다. 상태 파일 내용이 `[]` 면 오류 없이 빈 상태로 본다(F5).

### 4-2. G-task 가 보는 명령 형태 (가짜 `gh`: PR 42 = `[Feat] M-1 구현`/`feat/m-1`, M-1 은 IMPLEMENTED)

```
exit=2  gh view 인자=['42']       gh pr merge 42 --merge --delete-branch --admin
exit=2  gh view 인자=['42']       cd x && gh pr merge 42 --merge
exit=2  gh view 인자=['42']       GH_TOKEN=x timeout 30 gh pr merge 42 --merge
exit=0  gh view 인자=['--merge']  gh pr merge --merge --admin 42
exit=0  gh view 인자=['--merge']  gh pr merge --merge
exit=0  gh view 인자=[]           gh.exe pr merge 42 --merge
exit=0  gh view 인자=[]           & "C:\Program Files\GitHub CLI\gh.exe" pr merge 42 --merge
exit=0  gh view 인자=[]           sh -c "gh pr merge 42 --merge"
exit=0  gh view 인자=[]           (gh pr merge 42 --merge)
```

아래 여섯 줄이 **F3** 다. `sh -c`·괄호는 설계 5장이 이미 "실수 방지선"으로 적어 둔 한계지만, 앞의 넷은 우회 의도 없이 나온다 — 플래그를 앞에 쓰는 습관, 브랜치에서 번호 없이 머지, 그리고 저장소 `CLAUDE.md` 1절이 `gh` 를 전체 경로로 안내한다(이 세션도 처음에 그 경로로 `gh` 를 불렀다). 매칭 정규식은 `git_guard.py:91` 과 같아서 **G-merge 도 같은 형태를 놓친다**(명세 5장이 "같은 SPLIT" 을 요구했으므로 S2 의 편차가 아니다). 권고: 코드 대신 규약으로 막는다면 통합 명세·가이드에 "머지는 `gh pr merge <번호> …` 형태로만" 한 줄. 코드로 막는다면 두 훅을 함께 손봐야 하므로 별도 라운드.

## 5. 회귀·품질

- **`git_guard.py` 미수정.** 수정 시각 `2026-09-17 09:27:14`(158줄, 5750 bytes) — S2 의 첫 산출물(`test_git_guard.py` 12:51, 첫 `start` 12:54)보다 3시간 이상 앞선다. `task_guard.py` 17:04:13, `test_task_guard.py` 17:04:30 은 C1 재작업 시각(S2 7-3 의 17:04)과 맞는다. 회귀 5건 통과. 저장소에 `git_guard.py` 사본이 없어 내용 대조는 못 했다 — 다음에 대조할 수 있게 지문을 머리말에 남겼다.
- **표준 라이브러리만.** import 는 `datetime, glob, json, os, re, subprocess, sys` — `sys.stdlib_module_names` 로 전수 확인. 함수 28개, 최장 `main` 34줄, 명세 7장의 필수 함수 12개 모두 있음.
- **동시 쓰기 (F1).** `save_state()` 는 모든 프로세스가 **같은 이름** `task_state.json.tmp` 에 쓰고 `os.replace` 한다. 그래서 잠금이 없을 때의 결과가 "덮어쓰기"로 끝나지 않는다.

  | 실험 | 결과 |
  |---|---|
  | 독립 작업 16개 동시 `start` × 6 라운드 | 1라운드에서 **상태 파일 손상**: `Extra data: line 18 column 2` — 파일 끝이 `…}\r\n}}` (두 프로세스가 같은 `.tmp` 에 겹쳐 씀). 그 라운드 ALLOW 4 / exit 1 12(`WinError 32 다른 프로세스가 파일을 사용 중`). 나머지 라운드는 유효, exit 1 이 2건 더(`Errno 13 Permission denied`) |
  | 2개 동시 `start` × 60 라운드 | 손상 0, exit 1 오류 1, **조용한 유실 1**(`ALLOW … RUNNING` 을 출력했는데 파일에 그 항목이 없음 — S2 가 밝힌 "나중 쓰기가 이긴다") |

  세 가지 결과가 나온다: (a) 시끄러운 실패(exit 1, 다시 실행하면 됨), (b) 조용한 유실(세션은 RUNNING 이라 믿지만 보드는 READY — 다음 `set IMPLEMENTED` 가 `still READY` 로 거부되므로 뒤늦게 드러난다), (c) 손상. (c) 가 나면 4-1 처럼 `reset` 포함 CLI 전부가 exit 1 이고 훅은 통과하므로 **G-task 가 꺼진 채** 사람이 `.git/task_state.json` 을 직접 고치거나 지울 때까지 간다.
  현실 노출은 낮다 — 쓰기 창은 수 ms 이고 세션들은 분·시간 간격으로 전이한다. (c) 는 16개 동시 폭주에서만 나왔다. 그래도 (c) 는 잠금 없이 없앨 수 있다: `.tmp` 이름에 pid 를 붙이면 겹쳐 쓰기가 사라지고 (a)(b)만 남는다(명세 6장의 "잠금 데몬 없음"과 충돌하지 않는다). **고칠지, 수용하고 가이드 9장에 "상태 파일이 깨지면 `.git/task_state.json` 을 지우고 보고서로 다시 세운다"를 적을지는 브레인 판단.** 재현: `<S>/manual3.py`(이 세션 스크래치패드, 임시 저장소에서만 실행).

## 6. 파서 읽기 리뷰 (명세 1장 문법 밖 입력)

임시 저장소에 raw 바이트로 명세를 만들어 `status --json` 으로 파싱 결과를 봤다(`PT-8`·`PT-9` 는 실재하는 작업).

| 입력 | 파싱된 `depends_on` | 상태 | 평가 |
|---|---|---|---|
| 탭 들여쓰기 `\t- PT-9` | `['PT-9']` | WAITING | 맞음 |
| CRLF (+`integration_group: g`) | `['PT-9']`, group `'g'` | WAITING | 맞음 |
| 따옴표 `task: "PT-3"`, `["PT-9", 'PT-8']` | `['PT-9','PT-8']` | WAITING | 맞음 |
| 빈 목록 `[]` / 값 없는 `depends_on:` | `[]` | READY | 맞음 |
| BOM | `['PT-9']` | WAITING | 맞음 |
| **`  -PT-9`** (하이픈 뒤 공백 없음) | **`[]`** | **READY** | **F2 — 의존이 조용히 사라짐** |
| **`  depends_on: [PT-9]`** (들여쓴 키) | **`[]`** | **READY** | **F2 — 같음** |
| 줄 끝 주석 `[PT-9]  # 주석` | `['[PT-9]  # 주석']` | WAITING | 닫히는 쪽(UNKNOWN 의존 → 영구 BLOCKED). 문장만 불친절 |
| 여러 줄 `[PT-9,`⏎`PT-8]` | `['[PT-9,']` | WAITING | 닫히는 쪽 |
| 괄호 없는 `PT-9, PT-8` | `['PT-9, PT-8']` | WAITING | 닫히는 쪽 |
| 닫는 `---` 없음 | 작업으로 안 읽힘 | (보드에 없음) | 명세대로("닫는 --- 가 없으면 front matter 가 아니다"). 조용하긴 하다 |

문법 **안**의 입력은 전부 맞다. 문법 밖 입력은 대부분 UNKNOWN 의존으로 **닫히는 쪽**으로 틀리는데, 위 두 가지만 **열리는 쪽**으로 틀린다(`task_guard.py:83` 의 `-\s+` 와 `:84` 의 줄머리 고정). 키 오타(`depend_on:`)도 같은 결과지만 그건 어떤 파서도 못 잡는다. 명세 1장이 "그 외 YAML 문법은 지원하지 않는다"고 했으므로 규격 위반은 아니다. 권고: 브레인이 명세를 쓸 때 `status` 로 `depends_on:` 표시를 눈으로 확인하는 절차 한 줄(가이드 9장)이면 충분하고, 코드로 한다면 "front matter 안에서 어느 규칙에도 안 걸린 비어 있지 않은 줄"에 경고를 내는 정도다.

## 7. 설계 8장 대조

8-1(정본 두 곳, git 공용 폴더), 8-2(전이 표·DONE 은 브레인·READY/WAITING 미저장), 8-3(구현 의존 DONE·통합 묶음 VERIFIED·순환 전면 차단), 8-4(RUNNING 재시작 거부·시작 워크트리만 IMPLEMENTED·세션 id 없음), 8-5(CLI 4·훅 2·guard.json 조건·훅 실패 통과), 8-6(`git_guard.py` 불변) — 모두 구현과 일치한다. 설계와 다른 곳은 찾지 못했다.

## 8. 상태 전이 (보고서 작성 뒤 실행)

조건부 통과 권고이므로 이 세션 워크트리(`.claude/worktrees/elated-chaplygin-394f24`, 브랜치 `docs/s3-task-guard`)에서 실행했다. 출력 원문:

```
$ python C:/Users/User/.claude/hooks/task_guard.py set UNITY-215 VERIFIED --role S3 --note "Docs/Reviews/2026-09-17_S3_TaskGuard.md"
ALLOW UNITY-215 VERIFIED (S3)
exit=0

$ python C:/Users/User/.claude/hooks/task_guard.py status
TASKS (Docs/Specs, state: C:/Unity/Workspace/CrimeScene/.git/task_state.json)
  UNITY-215  VERIFIED     (S3, 2026-09-17T17:17)
RUNNABLE NOW: -
PARALLEL OK : -
WAITING     : -
exit=0
```

S2 가 시작한 워크트리(`vigilant-poitras-b6a075`)가 아닌 곳에서 VERIFIED 가 허용된 것은 명세대로다(워크트리 소유 검사는 IMPLEMENTED 에만 있다). 브레인이 불채택하면 `reset UNITY-215 --role brain` 으로 되돌린다.

## 문서 영향

- `Docs/Specs/Task_Guard.md` 4장: `status` 예시 머리줄 `state: C:/…/.claude/task_state.json` → `…/.git/task_state.json` (C1 반영 누락, F6).
- `Docs/Harness/Harness_Guide.md` 9장: (브레인이 F1·F2·F3 을 수용하는 경우) ① 상태 파일이 깨졌을 때의 수동 복구 절차, ② 명세 작성 뒤 `status` 로 `depends_on` 이 읽혔는지 확인, ③ 머지 명령은 `gh pr merge <번호> …` 형태로만 — 각 한 줄.
- `Docs/Harness/Harness_Thin.md` 8-5 또는 5장(구멍 목록): G-task·G-merge 가 못 보는 명령 형태(플래그 선행, 번호 생략, `gh.exe`·전체 경로)를 기존 `sh -c` 한계 옆에 추가.
- 그 외 없음. 이 보고서는 시점 기록이다.
