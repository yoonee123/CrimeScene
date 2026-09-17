# S2 구현 보고: 작업 그래프·상태 머신 훅 `task_guard.py` (UNITY-215)

- 작성: `[S2 TaskGuard]`, 2026-09-17. 워크트리 `.claude/worktrees/vigilant-poitras-b6a075` (브랜치 `claude/vigilant-poitras-b6a075`)
- 입력: `Docs/Specs/Task_Guard.md` (PR #136), 설계 `Docs/Harness/Harness_Thin.md` 8장
- 상태: **IMPLEMENTED** (7장 재작업 C1 뒤 다시 기록 — 3장의 첫 기록은 상태 파일 유실로 사라졌다). 다음은 S3 검증
- 저장소에 커밋되는 파일은 이 보고서 하나다. 구현 3개는 사용자 홈(저장소 밖)에 있다

## 1. 만든 파일과 줄 수

| 파일 | 줄 수 | 내용 |
|---|---|---|
| `C:/Users/User/.claude/hooks/task_guard.py` | 379 (빈 줄 59 포함) | CLI 4개 + 훅 2개. 표준 라이브러리만 |
| `C:/Users/User/.claude/hooks/tests/test_task_guard.py` | 337 | 명세 8장 1~16·17(공존)·18~20 + 파서 규칙 1건 = 21건 |
| `C:/Users/User/.claude/hooks/tests/test_git_guard.py` | 95 | 회귀 5건 (명세 8장 17번) |
| `Docs/Reviews/2026-09-17_S2_TaskGuard.md` | 이 문서 | |

손대지 않은 것: `git_guard.py`, 홈·저장소 `settings.json`, `.gitignore`, `guard.json`, 코드·씬. 분류기 차단은 없었다(홈 `hooks/` 쓰기 3건 모두 통과).

함수 구성(명세 7장): `load_specs`, `load_state`, `save_state`, `derive`, `find_cycle`, `cmd_status`, `cmd_start`, `cmd_set`, `cmd_reset`, `notice`, `pre_tool_use`, `main` + 보조(`sh`, `norm`, `same`, `main_tree`, `context`, `front_matter`, `state_path`, `unmet`, `below_verified`, `id_key`, `graph_error`, `record`, `board`, `arrows`, `cli`). `sh`·`norm`·`main_tree`·`SPLIT`·`LEAD`·utf-8 재설정은 `git_guard.py` 와 같은 방식이다(공유 모듈 없음).

## 2. 테스트 결과 원문

`python -m unittest discover -s C:/Users/User/.claude/hooks/tests -v` — 임시 폴더에 `git init` + `git worktree add` 두 개 + `.claude/guard.json` + `Docs/Specs/*.md` 를 실제로 만들어 돌린다. 호출은 import 후 `main(argv, cwd=…, data=…)` 로 통일했고, `gh` 호출만 `sh` 를 바꿔 끼웠다.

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
test_18_without_guard_json_nothing_happens (test_task_guard.NoGuard.test_18_without_guard_json_nothing_happens) ... ok
test_front_matter_rules (test_task_guard.Parser.test_front_matter_rules) ... ok

----------------------------------------------------------------------
Ran 26 tests in 15.569s

OK
```

명세 표와의 대응: 1~16·18~20 은 `test_NN_*` 번호 그대로. 17 은 `test_git_guard.py` 의 5건이고, `test_17_*` 는 같은 입력(`git commit`·`git push origin main` 등)에 `task_guard` 가 아무 출력 없이 exit 0 인지(두 훅이 서로 간섭하지 않는지)를 추가로 본다. `test_front_matter_rules` 는 명세 1장(잘못된 id 경고·건너뜀, 따옴표 벗기기, 중복 id → `status`·`start` exit 2, `--role` 누락 exit 1)을 덧붙인 것이다.

20번의 G-task 는 PR 응답을 가짜로 넣어 확인했다: IMPLEMENTED 작업의 PR → 차단(Bash·PowerShell 둘 다), `docs/*` 브랜치·명세에 없는 id·`gh` 실패·Bash 가 아닌 도구 → 통과, VERIFIED 뒤 → 통과. **실제 `gh` 와 실제 PR 로는 돌려 보지 않았다**(S2 는 머지하지 않는다).

## 3. 명세 9장 — 자기 작업으로 실행 (출력 원문)

워크트리 `C:/Unity/Workspace/CrimeScene/.claude/worktrees/vigilant-poitras-b6a075` 에서 실행.

```
$ python C:/Users/User/.claude/hooks/task_guard.py status
TASKS (Docs/Specs, state: C:/Unity/Workspace/CrimeScene/.claude/task_state.json)
  UNITY-215  READY
RUNNABLE NOW: UNITY-215
PARALLEL OK : -
WAITING     : -
exit=0

$ python C:/Users/User/.claude/hooks/task_guard.py start UNITY-215 --role S2
ALLOW UNITY-215 RUNNING (worktree C:/Unity/Workspace/CrimeScene/.claude/worktrees/vigilant-poitras-b6a075)
exit=0

$ python C:/Users/User/.claude/hooks/task_guard.py set UNITY-215 IMPLEMENTED --role S2 --note "Docs/Reviews/2026-09-17_S2_TaskGuard.md"
ALLOW UNITY-215 IMPLEMENTED (S2)
exit=0
```

`start` 와 `IMPLEMENTED` 사이에 실물 저장소에서 덧붙여 확인한 것(상태를 바꾸지 않는 거부와 훅):

```
$ … status
  UNITY-215  RUNNING      S2 @ …/vigilant-poitras-b6a075 since 2026-09-17T12:54
$ … start UNITY-215 --role S2
DENY
UNITY-215: already RUNNING in C:/Unity/Workspace/CrimeScene/.claude/worktrees/vigilant-poitras-b6a075 since 2026-09-17T12:54:39.
exit=2
$ … set UNITY-215 DONE --role S2
DENY
UNITY-215: S2 cannot mark a task as DONE.
exit=2
$ … set UNITY-215 VERIFIED --role S3
DENY
UNITY-215: S3 cannot verify a task that is still RUNNING.
Expected state: IMPLEMENTED
exit=2
$ echo '{"cwd":"…/vigilant-poitras-b6a075"}' | … --notice
[task] RUNNING: UNITY-215(S2)
exit=0
$ echo '{"tool_name":"Bash","tool_input":{"command":"git status && ls"},"cwd":"/c/Unity/Workspace/CrimeScene"}' | …
exit=0                      (출력 없음. Git Bash 식 /c/… cwd 도 통과)
$ echo 'not json' | …
[task] 훅 오류(통과): Expecting value: line 1 column 1 (char 0)
exit=0
```

마지막 상태:

```
TASKS (Docs/Specs, state: C:/Unity/Workspace/CrimeScene/.claude/task_state.json)
  UNITY-215  IMPLEMENTED  (S2, 2026-09-17T12:55)
```

메인 트리에 `.claude/task_state.json` 이 생겼다(`git status` 에 `?? .claude/task_state.json`, 미추적 — 커밋하지 않았다). 메인 트리의 ` M ProjectSettings/EditorBuildSettings.asset`·` M ProjectSettings/ProjectSettings.asset` 은 이 세션 이전부터 있던 변경이며 이 작업과 무관하다.

## 4. 설계·명세와 다르게 한 곳

| # | 다른 점 | 이유 |
|---|---|---|
| D1 | **379줄**이다(명세 7장 "약 250줄 이하"). 빈 줄 59 를 빼면 320 | 판정 문장 형식·`--json`·중복 id·워크트리 소유·그룹 검사·G-task 를 전부 넣으면 250 에 들어가지 않았다. 419 → 379 로 한 번 줄였고, 더 누르면 한 줄이 150자를 넘어 읽기 어려워져 멈췄다. **줄일지(무엇을 뺄지)는 브레인 판단** |
| D2 | 명세 폴더는 **현재 트리**(`git rev-parse --show-toplevel`)의 `Docs/Specs` 를 읽고, 그 폴더가 없을 때만 메인 트리로 넘어간다 | 명세는 "<저장소 루트>" 라고만 적혀 있다. 메인 트리가 뒤처져 명세가 없을 수 있고(이 세션의 지시문이 그 경우를 언급) 9장이 워크트리에서 `status` 를 돌리라 하므로 현재 트리가 맞다. **부작용**: 워크트리와 메인 트리의 명세가 다르면 같은 상태 파일을 두고 그래프가 다르게 보인다 |
| D3 | DENY 문장의 동사는 대상 상태별 고정표다: RUNNING `rework`, IMPLEMENTED `finish`, VERIFIED `verify`, INTEGRATION_READY `take for integration`, INTEGRATED `integrate`, DONE `close`. 현재 상태가 대상보다 뒤면 `still` 대신 `already` | 명세 예문은 `verify` 하나뿐이라 나머지를 같은 틀로 채웠다. 예: `integration cannot integrate a task that is still IMPLEMENTED.` / `Expected state: INTEGRATION_READY` |
| D4 | `set <id> RUNNING` 을 READY·WAITING 에서 거부할 때 셋째 줄 `Use \`start\` to begin a task.` 를 붙인다 | `start` 가 별칭이 아니라는 것을 거부 시점에 알려 준다. 첫 줄·기대 상태 줄은 형식 그대로 |
| D5 | 중복 id 는 첫 줄 `DENY` + `duplicate task id …` 로 `status`·`start`·`set` 을 exit 2 로 막고, **`reset` 은 순환과 같이 허용**한다 | 명세는 "오류"라고만 했다. 첫 줄 네 단어 규칙에 맞추려 DENY 를 썼다. `reset` 은 저장 항목 삭제일 뿐이고 브레인의 회수 경로를 막지 않으려 했다 |
| D6 | `reset` 은 저장 항목이 없으면 `DENY … nothing to reset` (exit 2) | 명세에 없는 경우. 조용한 성공보다 오타를 드러내는 쪽을 골랐다 |
| D7 | `--role` 누락·모르는 역할·인자 수 오류는 사용법 한 줄 + **exit 1** | 판정이 아니라 호출 오류다. 명세 0장 "CLI 의 예외는 exit 1" 쪽으로 분류했다 |
| D8 | `--notice` 는 DONE 이 아닌 저장 상태를 전부 상태별로 낸다(`RUNNING: …(S2) · IMPLEMENTED: …(S2) · READY: … · WAITING: …`). 저장된 것이 전부 DONE 이고 READY·WAITING 도 없으면 `[task] DONE: <개수>` | 명세 예문은 RUNNING·READY·WAITING 만 보여 준다. IMPLEMENTED·VERIFIED 가 보드에서 빠지면 "검증 대기"가 안 보인다 |
| D9 | `status` 는 명세에 없는데 상태 파일에만 남은 id 도 ` (no spec)` 를 붙여 보여 준다 | 명세가 지워지거나 브랜치가 달라 안 보이는 작업을 숨기지 않으려고 |
| D10 | PreToolUse 는 명령에 `gh pr merge` 가 없으면 git 도 부르지 않고 바로 exit 0 | 모든 Bash 호출마다 도는 훅이라 비용을 없앴다. 동작은 같다 |
| D11 | `PARALLEL OK` 는 READY 가 둘 이상일 때 READY 전체다. 서로의 `depends_on` 을 따로 비교하지 않는다 | READY 는 의존 전원이 DONE 이라는 뜻이라 READY 끼리는 서로 의존일 수 없다(코드 주석에 적음) |
| D12 | 상태 파일 키 순서가 `state, role, at, worktree, note, history` 다(명세 예시는 `worktree` 가 `at` 앞) | 내용은 같다. JSON 키 순서에 의미를 두지 않았다 |

설계 8장의 규칙(전이 표, DONE 은 브레인, 구현 의존은 DONE·통합 묶음은 VERIFIED, 순환 시 전면 차단, 워크트리가 소유자, 훅 실패는 통과)은 그대로다.

## 5. 알려진 한계 (S3 가 볼 곳)

- **동시 쓰기**: 읽기→판정→`os.replace` 사이에 잠금이 없다. 두 세션이 같은 순간에 전이하면 나중 쓰기가 이긴다(명세 6장이 잠금을 제외함).
- **G-task 는 제목·브랜치에 id 가 있을 때만** 걸린다. id 없는 PR 은 통과한다(명세대로). 그리고 통합 세션이 메인 트리를 통합 브랜치로 바꿔 둔 상태에서 머지하면 명세는 그 브랜치의 `Docs/Specs` 에서 읽힌다(D2).
- `gh pr merge` 의 대상이 번호가 아니라 URL·브랜치명이어도 `gh pr view` 에 그대로 넘긴다(`git_guard.py` 와 같음).
- `sh -c "gh pr merge …"` 같은 감싼 호출은 못 본다 — `git_guard.py` 와 같은 한계(실수 방지선).
- 훅 timeout: G-task 는 `git` 2회 + `gh` 1회(각 5초 상한). 등록 timeout 15초 안이다.

## 6. 통합 세션·사용자에게 넘길 것

**(a) 홈 `~/.claude/settings.json` 훅 등록 — 기존 두 항목에 `task_guard.py` 줄을 하나씩 더한다** (S2 는 건드리지 않았다. Self-Modification 분류기가 막으면 사용자가 직접 넣는다):

```json
"PreToolUse": [{ "matcher": "Bash|PowerShell", "hooks": [
  { "type": "command", "command": "python C:/Users/User/.claude/hooks/git_guard.py", "timeout": 15 },
  { "type": "command", "command": "python C:/Users/User/.claude/hooks/task_guard.py", "timeout": 15 } ] }],
"UserPromptSubmit": [{ "hooks": [
  { "type": "command", "command": "python C:/Users/User/.claude/hooks/git_guard.py --notice", "timeout": 5 },
  { "type": "command", "command": "python C:/Users/User/.claude/hooks/task_guard.py --notice", "timeout": 5 } ] }]
```

**(b) ~~저장소 `.gitignore` 한 줄 `.claude/task_state.json`~~ — C1 로 불필요.** 상태 파일이 git 공용 폴더(`.git/task_state.json`)로 옮겨져 작업 트리에 나타나지 않는다(7장). `.gitignore` PR 과 사용자 직접 머지가 없어진다.

**(c)** 설정은 새 세션부터 적용된다. 등록 전까지 훅 두 개는 동작하지 않고 CLI 만 쓸 수 있다.

**(d)** 이 브랜치(`claude/vigilant-poitras-b6a075`)에는 이 보고서 커밋 하나뿐이다. 구현 파일은 홈에 이미 놓여 있어 통합할 코드가 없다.

## 문서 영향

없음(S2 범위). 참고로 `Docs/Specs/Task_Guard.md` 7장의 "약 250줄" 과 D2·D5~D8 은 채택되면 명세·`Harness_Guide.md` 9장에 반영할지 브레인이 정한다.

## 7. 재작업 C1 — 상태 파일을 git 공용 폴더로 (2026-09-17, 브레인 판정 PR #139)

명세 11장: D1~D12 전부 채택, 변경 요청은 C1 하나. 첫 실행(3장) 몇 시간 뒤 사용자의 GitHub Desktop 브랜치 전환 과정에서 메인 트리 `.claude/task_state.json` 이 사라져 UNITY-215 가 READY 로 되돌아갔다. 작업 트리의 미추적 파일은 stash·discard·clean 대상이라 정본 자리로 맞지 않는다.

### 7-1. 바꾼 줄 (`task_guard.py`, 379줄 그대로)

| 곳 | 전 | 후 |
|---|---|---|
| `state_path()` | `<메인 트리>/.claude/task_state.json` | `<git 공용 폴더>/task_state.json` — `git rev-parse --path-format=absolute --git-common-dir` 값 그 자체 아래 |
| `main_tree(cwd)` → `common_dir(cwd)` | 공용 폴더의 부모(메인 트리)를 돌려줌 | 공용 폴더 자체를 돌려줌. 메인 트리는 `context()` 가 그 부모로 계산(guard.json·명세 폴백용, 동작 같음) |
| `context()` | `load_state(mt)` | `ctx["common"]` 추가, `load_state(common)` |
| `load_state`·`save_state`·`record`·`cmd_reset` | 인자 `mt` | 인자 `common`. `save_state` 의 `os.makedirs` 제거(`.git` 은 항상 있다) |
| `cmd_status` 머리줄·`--json` 의 `state_file` | `…/.claude/task_state.json` | `…/.git/task_state.json` |
| 모듈 docstring | | 위치와 이유 한 줄 |

판정 로직·출력 문장·훅 동작은 바꾸지 않았다. `git_guard.py`·settings·`.gitignore`·`guard.json` 은 손대지 않았다.

테스트(`tests/test_task_guard.py`, 337 → 356줄): `state()` 도우미와 19번의 경로 기대값을 `.git/task_state.json` 으로 바꾸고 19번에 머리줄 경로·"작업 트리에 없음" 확인을 더했다. **21번 추가** — 메인 트리에서 미추적 파일을 만든 뒤 `git stash push -u -m t` → `git checkout -b feat/other` → `status` 가 그대로 IMPLEMENTED, `git status --porcelain --ignored` 에 `task_state` 없음, 이어서 `git clean -fdx` 뒤에도 상태 유지.

### 7-2. 테스트 결과 원문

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
Ran 27 tests in 14.251s

OK
```

### 7-3. 자기 작업 재실행 (같은 워크트리 `vigilant-poitras-b6a075`, 출력 원문)

상태가 사라졌으므로 `start` 부터가 정상 경로다.

```
$ python C:/Users/User/.claude/hooks/task_guard.py status
TASKS (Docs/Specs, state: C:/Unity/Workspace/CrimeScene/.git/task_state.json)
  UNITY-215  READY
RUNNABLE NOW: UNITY-215
PARALLEL OK : -
WAITING     : -
exit=0

$ python C:/Users/User/.claude/hooks/task_guard.py start UNITY-215 --role S2
ALLOW UNITY-215 RUNNING (worktree C:/Unity/Workspace/CrimeScene/.claude/worktrees/vigilant-poitras-b6a075)
exit=0

$ python C:/Users/User/.claude/hooks/task_guard.py set UNITY-215 IMPLEMENTED --role S2 --note "Docs/Reviews/2026-09-17_S2_TaskGuard.md"
ALLOW UNITY-215 IMPLEMENTED (S2)
exit=0

$ python C:/Users/User/.claude/hooks/task_guard.py status
TASKS (Docs/Specs, state: C:/Unity/Workspace/CrimeScene/.git/task_state.json)
  UNITY-215  IMPLEMENTED  (S2, 2026-09-17T17:04)
RUNNABLE NOW: -
PARALLEL OK : -
WAITING     : -
exit=0
```

### 7-4. `.git/task_state.json` 존재 확인

```
$ ls -la C:/Unity/Workspace/CrimeScene/.git/task_state.json
-rw-r--r-- 1 User 197121 774 Sep 17 17:04 C:/Unity/Workspace/CrimeScene/.git/task_state.json
$ ls C:/Unity/Workspace/CrimeScene/.claude/task_state.json
ls: cannot access '…/.claude/task_state.json': No such file or directory
$ git -C C:/Unity/Workspace/CrimeScene status --porcelain | grep -i task_state
(출력 없음, grep exit=1)
$ (메인 트리 cwd, 브랜치 fix/notebook-inventory) python …/task_guard.py status
TASKS (Docs/Specs, state: C:/Unity/Workspace/CrimeScene/.git/task_state.json)
  UNITY-215  IMPLEMENTED  (S2, 2026-09-17T17:04)
```

메인 트리가 `main` 이 아닌 브랜치(`fix/notebook-inventory`)에 있는 상태에서도 워크트리와 같은 파일·같은 상태를 본다.

### 7-5. 남는 한계

- `.git` 폴더를 통째로 지우거나 저장소를 새로 클론하면 상태도 사라진다(추적하지 않으므로 당연). 그때는 브레인이 명세·PR 이력으로 다시 세운다.
- 5장의 나머지 한계(동시 쓰기 잠금 없음, G-task 실 PR 미실측 등)는 그대로다.
- 통합 세션에 넘길 것은 이제 6장 (a) 홈 `settings.json` 훅 등록 두 줄뿐이다.
