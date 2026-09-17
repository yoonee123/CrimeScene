# S3 검증 보고: `task_guard.py`·`git_guard.py` 보강 (UNITY-216)

- 작성: `[S3 검증]`, 2026-09-17. 워크트리 `.claude/worktrees/funny-cohen-5747df`. 코드·테스트·설정은 고치지 않았다. 홈 `~/.claude/hooks/` 에는 아무것도 쓰지 않았다
- 규격: origin/main(`6cf64f0`) `Docs/Specs/Task_Guard_Hardening.md` H1~H6·2장. 근거: `Docs/Reviews/2026-09-17_S3_TaskGuard.md` F1~F6·4-2 표·5장. S2 보고: `Docs/Reviews/2026-09-17_S2_TaskGuardHardening.md`
- 검증 대상: S2 스크래치패드 `<S>/work/` 의 사본 넷 **과** 홈에 설치된 실물 넷(브레인 갱신 — 사용자가 S3 전에 설치했다). `<S>` = `C:/Users/User/AppData/Local/Temp/claude/C--Unity-Workspace-CrimeScene--claude-worktrees-practical-shamir-d819a6/98751380-8ccb-4f12-b0c7-6e148b5b86d4/scratchpad`
- `gh pr merge` 는 한 번도 실행하지 않았다. 훅에는 stdin JSON 만 넣었고, 실제 `gh` 로 불린 것은 `gh pr view` 뿐이다

**검증한 파일의 지문 (sha256 앞 12자) — 통합 세션은 홈 파일을 이것과 대조한다**

| 파일 | 줄 | `<S>/work/` | 홈 `C:/Users/User/.claude/hooks/` |
|---|---|---|---|
| `task_guard.py` | 453 | `ece92b668cf7` | `ece92b668cf7` |
| `git_guard.py` | 187 | `2f660c988838` | `2f660c988838` |
| `tests/test_task_guard.py` | 524 | `93447aecb1af` | `93447aecb1af` |
| `tests/test_git_guard.py` | 120 | `3cde187f1e1e` | `3cde187f1e1e` |

칩에 적힌 값과 넷 다 같고, 검증을 마친 뒤 다시 재도 같았다. 원본(`<S>/orig/` — 칩은 `work/orig/` 라 했으나 `work/` 옆에 있다): `git_guard.py 13256b6dfed9`, `task_guard.py 41e511e70b05`, `tests/test_task_guard.py b5fa851269c1`, `tests/test_git_guard.py 58fe2ed45876`. 앞 S3 가 남긴 지문과 같다.

## 0. 판정 권고

**통과(채택 권고).** 명세 1장의 확인 항목 여섯이 전부 실측으로 맞았고, 2장의 "하지 않는 것"을 넘지 않았다. 채택 판단은 브레인 몫이다.

| 항목 | 결과 |
|---|---|
| 테스트 | 사본 36건 OK, 홈 36건 OK. 기존 27건은 AST 가 원본과 같다(삭제·완화된 단언 없음) |
| H1 | 16 동시 2,848 프로세스에서 **손상 0, 남은 임시 파일 0**. 2 동시 240 프로세스에서 조용한 유실 0 |
| H2 | 깨진 입력 일곱 가지 × CLI 다섯 명령 = 35건 모두 첫 줄 `DENY` + 경로 + 안내, exit 2. **파일 sha256·mtime 불변, 곁 파일 없음.** 훅은 exit 0 + stderr 에 경로 |
| H3 | `-ID`·들여쓴 키에서 `WARN <파일>:<줄>` 이 `status` 끝·`--json`·`--notice` 에 나오고 판정은 원본과 같다. 실제 명세 11개에서 경고 0 |
| H4 | 4-2 표 아홉 형태: **두 훅 모두 앞의 일곱 차단, `sh -c`·괄호 통과.** 오탐 후보 아홉 개 통과. 값 받는 플래그 뒤의 번호 여덟 형태 모두 옳게 읽음 |
| H5·H6 | 소문자·혼합 대소문자 id 차단, `docs/` 예외 유지. docstring 건수(30 = 21+1+8, 5+1)가 실제와 맞다 |
| `git_guard.py` 회귀 | 바뀐 것은 상수 셋·`merge_target`·`check_merge` 뿐. `check_git`·`notice`·`load_guard`·`pre_tool_use`·`main` 은 AST 동일 |
| 품질 | 표준 라이브러리만. 훅 예외 경로 일곱 가지 모두 exit 0 |

결함은 없다. **낮은 등급 관찰 셋**(N1~N3, 7장)은 명세 범위 밖이고 어느 것도 원본보다 나빠진 것이 아니다. 고칠지는 브레인 판단.

절차상 기록 하나: **검증 전 코드가 실제 훅으로 돌고 있었다**(사용자가 S3 전에 설치, S2 보고 8장). 이 세션의 모든 Bash 호출이 검증 대상 훅을 거쳤고, 그동안 정상 명령이 막히거나 훅 stderr 가 나온 일은 없었다. 결과적으로 되돌릴 이유는 없다.

## 1. 테스트 실행

`PYTHONDONTWRITEBYTECODE=1 python -m unittest discover -s <S>/work/tests -v` (사본. 테스트는 `tests/` 의 부모 폴더에서 훅을 불러오므로 `work/` 의 파일을 시험한다):

```
test_1_commit_on_main_blocked (test_git_guard.GitGuardRegression.test_1_commit_on_main_blocked) ... ok
test_2_push_to_main_blocked (test_git_guard.GitGuardRegression.test_2_push_to_main_blocked) ... ok
test_3_worktree_branch_passes (test_git_guard.GitGuardRegression.test_3_worktree_branch_passes) ... ok
test_4_merge_with_denied_path_blocked (test_git_guard.GitGuardRegression.test_4_merge_with_denied_path_blocked) ... ok
test_5_docs_pr_passes (test_git_guard.GitGuardRegression.test_5_docs_pr_passes) ... ok
test_6_merge_command_forms (test_git_guard.GitGuardRegression.test_6_merge_command_forms) ... ok
test_h3_grammar_inside_is_silent (test_task_guard.CleanSpecsNoWarnings.test_h3_grammar_inside_is_silent) ... ok
test_h1_concurrent_start_never_corrupts (test_task_guard.Concurrency.test_h1_concurrent_start_never_corrupts) ... H1: rounds=6 procs=96 ALLOW=96 error_exit=0 silent_loss=4 corrupt=0 ... ok
test_04_cycle_blocks_everything (test_task_guard.Cycle.test_04_cycle_blocks_everything) ... ok
test_01_deps_done_start_allowed (test_task_guard.Graph.test_01_deps_done_start_allowed) ... ok
test_02_dep_verified_blocks_start (test_task_guard.Graph.test_02_dep_verified_blocks_start) ... ok
test_03_no_deps_is_ready (test_task_guard.Graph.test_03_no_deps_is_ready) ... ok
test_05_independent_tasks_parallel (test_task_guard.Graph.test_05_independent_tasks_parallel) ... ok
test_15_unmet_deps_start_and_set_running_refused (test_task_guard.Graph.test_15_unmet_deps_start_and_set_running_refused) ... ok
test_h2_broken_json_state_file (test_task_guard.Hardening.test_h2_broken_json_state_file) ... ok
test_h2_non_object_json_state_file (test_task_guard.Hardening.test_h2_non_object_json_state_file) ... ok
test_h4_merge_command_forms (test_task_guard.Hardening.test_h4_merge_command_forms) ... ok
test_h5_lowercase_id_in_branch (test_task_guard.Hardening.test_h5_lowercase_id_in_branch) ... ok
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
test_h3_hyphen_without_space (test_task_guard.ParserWarnings.test_h3_hyphen_without_space) ... ok
test_h3_indented_key (test_task_guard.ParserWarnings.test_h3_indented_key) ... ok

----------------------------------------------------------------------
Ran 36 tests in 27.511s

OK
```

홈 경로(`-s C:/Users/User/.claude/hooks/tests`): `... ok` 36줄, `H1: rounds=6 procs=96 ALLOW=96 error_exit=0 silent_loss=20 corrupt=0`, `Ran 36 tests in 27.221s` / `OK`. 목록은 위와 같다.

**기존 27건이 바뀌지 않았는가.** `diff` 로 보면 `test_task_guard.py` 는 docstring(2→2~3행), import 둘 추가(`glob`, `sys`), 352행 뒤 추가분뿐이고 지워진 줄이 없다. `test_git_guard.py` 는 docstring, `hook()` 도우미(지정자 기록 `self.seen` 과 응답의 `number`), `test_6` 추가뿐이다. 줄 단위 diff 에 더해 **AST 로 함수마다 대조**했다(`ast.dump` 비교):

| 파일 | 같음 | 바뀜 | 추가 | 삭제 |
|---|---|---|---|---|
| `tests/test_task_guard.py` | 37 (테스트 22건 전부 + `Repo` 도우미 전부) | 없음 | `MERGE_FORMS`·`OUT_OF_SCOPE`·클래스 넷(테스트 8건) | 없음 |
| `tests/test_git_guard.py` | 11 (테스트 5건 전부) | `hook()` 도우미 | `test_6_merge_command_forms` | 없음 |

`hook()` 의 변경은 가짜 `gh` 응답에 `number: 42` 를 더하고 받은 지정자를 적는 것뿐이라 기존 다섯 건의 단언을 느슨하게 하지 않는다.

## 2. H1 — 동시 쓰기

재현 스크립트는 S2 것을 쓰지 않고 새로 썼다(방법은 앞 S3 5장과 같다: 임시 저장소 + 워크트리, 독립 작업 N개에 실물 CLI `start` 를 `Popen` 으로 동시에, 라운드마다 상태 파일을 지우고 시작). 라운드마다 남은 `task_state.json.*` 를 세고, 파일을 바이트로 읽어 JSON 객체인지 보고, 끝에 `status` 가 exit 0 인지 본다. Windows 11, Python 3.12.

| 실험 | 대상 | 프로세스 | ALLOW | exit 1 | 조용한 유실 | 손상 | 남은 `.tmp` |
|---|---|---|---|---|---|---|---|
| 16 동시 × 6 (1회차) | 사본 | 96 | 96 | 0 | 16 | 0 | 0 |
| 16 동시 × 6 (2회차) | 사본 | 96 | 96 | 0 | 19 | 0 | 0 |
| 16 동시 × 6 (3회차) | 사본 | 96 | 95 | **1** | 6 | 0 | 0 |
| 16 동시 × 40 (1회차) | 사본 | 640 | 640 | 0 | 28 | 0 | 0 |
| 16 동시 × 40 (2회차) | 사본 | 640 | 639 | **1** | 61 | 0 | 0 |
| 16 동시 × 40 (3회차) | 사본 | 640 | 639 | **1** | 38 | 0 | 0 |
| 16 동시 × 40 (4회차) | 사본 | 640 | 640 | 0 | 60 | 0 | 0 |
| 16 동시 × 6 | 홈 실물 | 96 | 96 | 0 | 5 | 0 | 0 |
| 4 동시 × 40 | 사본 | 160 | 160 | 0 | 5 | 0 | 0 |
| 2 동시 × 60 (2회) | 사본 | 240 | 240 | 0 | **0** | 0 | 0 |
| 16 동시 × 40 | 원본 | 640 | 622 | 18 | 15 | 0 | 0 |

- **손상 0** — 사본 16 동시 2,848 프로세스(178 라운드) + 홈 96. 라운드 뒤 `status` 도 매번 exit 0. 명세 H1 의 확인 조건을 만족한다. (원본도 이번 40 라운드에서는 손상이 재현되지 않았다 — S2 도 40 라운드에 1건이었으니 드문 사건이다. 같은 `.tmp` 에 겹쳐 쓰는 경로 자체가 사라졌다는 것은 코드로 확인했다: `task_guard.py:158` 의 `<경로>.<pid>.tmp`.)
- **남은 임시 파일 0.** 마지막 재시도도 실패하면 자기 임시 파일을 지우고 예외를 올린다(`:166-171`).
- **조용한 유실**: 16 동시에서 2,848 중 228(8.0%) — 원본(640 중 15, 2.3%)보다 많다. S2 의 설명(전에는 `PermissionError` 로 죽던 쓰기가 이제 성공해서 옛 상태로 덮는다)과 맞고, 명세 H1 이 "설계가 받아들인 한계"로 적은 그것이다. **2 동시에서는 240 중 0**, 4 동시에서 160 중 5. 드러나는 방식은 앞 S3 5장 (b) 와 같다(다음 `set IMPLEMENTED` 가 `still READY` 로 거부).
- **S2 보고와 다른 점 하나 → N2.** S2 는 보강본의 exit 1 이 928 프로세스에서 0 이라 했으나 여기서는 2,848 중 3건이 나왔다. 세 건 모두 같은 문장이다:

  ```
  [task] 오류: [Errno 13] Permission denied: '<T>/repo/.git/task_state.json'
  ```

  경로가 하나뿐이므로 `os.replace`(두 경로가 찍힌다 — 원본의 오류 문장 참조)가 아니라 **읽기 쪽** `load_state()` 의 `open()`(`task_guard.py:147`)이다. 다른 프로세스가 `os.replace` 하는 순간에 읽으면 Windows 가 거부한다. 재시도는 `os.replace` 에만 있다. 결과는 시끄러운 실패(exit 1, 아무것도 안 씀, 다시 실행하면 됨)이고 명세 H1 은 `os.replace` 의 재시도만 요구했으므로 규격 위반이 아니다. 원본의 18건(전부 쓰기 쪽: `WinError 32` 9, `Errno 13 …tmp` 7, `WinError 5` 1, `WinError 2` 1)에 비하면 1/6 이하로 줄었다.

## 3. H2 — 깨진 상태 파일

실물 CLI 를 subprocess 로 돌렸다. 입력 일곱 가지(잘린 JSON `{"M-1": {"state": "RUNN`, `[]`, **0바이트 빈 파일**, `null`, `"x"`, UTF-8 이 아닌 바이트 `ff fe 7b 00`, 공백만) × 명령 다섯(`status`, `status --json`, `start`, `set`, `reset --role brain`) = 35건. 한 입력의 원문(나머지 여섯도 글자까지 같다):

```
-- 빈 파일(0바이트) (0 bytes)
   status                                   exit=2  DENY | state file is corrupt: <T>/repo/.git/task_state.json
   status --json                            exit=2  DENY | state file is corrupt: <T>/repo/.git/task_state.json
   start M-1 --role S2                      exit=2  DENY | state file is corrupt: <T>/repo/.git/task_state.json
   set M-1 IMPLEMENTED --role S2            exit=2  DENY | state file is corrupt: <T>/repo/.git/task_state.json
   reset M-1 --role brain                   exit=2  DENY | state file is corrupt: <T>/repo/.git/task_state.json
   훅 --notice                              exit=0 stdout='' stderr=[task] 훅 오류(통과): state file is corrupt: <T>/repo/.git/task_state.json
   훅 G-task `gh pr merge 42`               exit=0 stdout='' stderr=[task] 훅 오류(통과): state file is corrupt: <T>/repo/.git/task_state.json
   파일 전후: sha256 같음, mtime 같음, 곁 파일 없음
```

- 35건 모두: exit 2, 첫 줄 `DENY`, 둘째 줄 `state file is corrupt: <경로>`, 셋째 줄에 `Delete that file, then rebuild …` 안내, stderr 없음. `status --json` 은 `{"error": "DENY\n…"}` 로 감싼다(S2 편차 2 — 순환·중복의 선례와 같은 모양이라 타당하다).
- **파일은 건드리지 않는다**: 입력마다 일곱 번(CLI 5 + 훅 2) 실행한 전후의 sha256 과 `st_mtime_ns` 가 같고 `task_state.json*` 곁 파일이 생기지 않았다. 코드로도 `CorruptState` 경로에는 쓰기·삭제가 없다(`:143-153`, `:398-403`).
- 훅 두 경로는 exit 0·stdout 없음·stderr 에 같은 경로. 명세대로다.
- 원본은 같은 입력에서 `status` 가 잘린 JSON → exit 1, `[]` → **exit 0(빈 보드로 읽음, F5)**, 빈 파일 → exit 1 이었다.
- 안내대로 파일을 지우면 `start` 가 `ALLOW M-1 RUNNING` 으로 돌아온다. `guard.json` 없는 저장소에서는 깨진 파일이 있어도 `status`·`--notice` 가 `(0, '', '')` 이다(상태 파일을 읽지 않는다).

관찰(결함 아님, 명세대로): 파일이 깨져 있는 동안 G-task 는 열려 있고 그 사실은 stderr 에만 나온다. `--notice` 의 stdout 이 비므로 프롬프트에는 아무 줄도 붙지 않는다 — 누군가 CLI 를 돌려야 드러난다.

## 4. H3 — 파서 경고

```
-- orig status                              -- new status
   W-1  READY                                  W-1  READY
   W-2  READY                                  W-2  READY
   W-3  READY                                  W-3  READY
   RUNNABLE NOW: W-1, W-2, W-3                 RUNNABLE NOW: W-1, W-2, W-3
   PARALLEL OK : W-1, W-2, W-3 …               PARALLEL OK : W-1, W-2, W-3 …
   WAITING     : -                             WAITING     : -
                                               WARN W-2.md:5 unparsed front matter line
                                               WARN W-3.md:4 unparsed front matter line
-- new status --json: warnings=['WARN W-2.md:5 …', 'WARN W-3.md:4 …'], warnings 키를 뺀 나머지가 orig 와 같은가: True
-- new --notice (저장 상태 없음): [task] WARN W-2.md:5 …  /  [task] WARN W-3.md:4 …      (orig: 출력 없음)
-- new --notice (상태 있음): [task] RUNNING: W-2(S2) · READY: W-1, W-3  + 경고 두 줄
```

`W-2.md` 5행은 `  -W-1`, `W-3.md` 4행은 `  depends_on: [W-1]`. 경고는 `status` 의 **맨 끝**, `--json` 의 `warnings`, `--notice` 에 나온다. **판정은 그대로다** — `start W-2` 는 여전히 `ALLOW`.

입력 열다섯 가지를 원본과 나란히 돌렸다. **열다섯 모두 `warnings` 를 뺀 `status --json` 이 원본과 같다**(판정 불변).

| 입력 | PT-1 상태 | 읽힌 `depends_on` | WARN |
|---|---|---|---|
| 탭 들여쓴 항목 / CRLF + group / 따옴표 / BOM / 빈 줄·공백 줄 | WAITING | `['PT-9']`(따옴표는 둘) | 없음 |
| 빈 목록 `[]`·값 없는 키 | READY | `[]` | 없음 |
| **`  -PT-9`** | READY | `[]` | `PT-1.md:4` |
| **들여쓴 키** | READY | `[]` | `PT-1.md:3` |
| 여러 줄 목록 `[PT-9,`⏎`PT-8]` | WAITING | `['[PT-9,']` | `PT-1.md:4` |
| 키 없는 목록 항목 / 스칼라 키 아래 항목 | READY | `[]` | 그 줄 |
| 주석 줄 `# comment` | WAITING | `['PT-9']` | `PT-1.md:3` → N3 |
| 닫는 `---` 없음 / front matter 없는 문서 | (작업 아님) | — | 없음 |
| 첫 줄이 가로줄 `---` 이고 뒤에 `---` 가 또 있는 문서 | (작업 아님) | — | `:2`, `:4` → N3 |

**실제 명세에서 오경고가 없는가.** 이 워크트리(origin/main)에서 사본으로 `status` → `UNITY-215 DONE` / `UNITY-216 IMPLEMENTED`, `WARN` 없음, `status --json` 의 `warnings = []`. `Docs/Specs/` 의 11개 파일 전부(front matter 없는 9개 포함)에서 경고가 나오지 않는다.

## 5. H4 — 명령 형태 (가장 중요)

훅 파일의 `main()` 을 그대로 돌리고 `sh()` 만 감싸 `gh pr view` 를 가짜로 답하게 했다(호출 인자는 전부 기록). 명령마다 **stdin JSON 을 subprocess 로** 넣었고, 도구 이름 `Bash`·`PowerShell` 둘 다, 네 파일(`work`·`orig` × 두 훅) 모두에 돌렸다. 가짜 PR 42 = `[Feat] M-1 구현` / `feat/m-1` / `Assets/Main/Main.unity`, M-1 은 IMPLEMENTED, `merge_deny: ["Assets/Main/"]`. `Bash` 와 `PowerShell` 의 결과가 다른 경우, exit 0 인데 stderr 가 나온 경우, stdout 이 나온 경우는 **하나도 없었다**.

### 5-1. 앞 S3 4-2 표의 아홉 형태

| # | 명령 | G-task 보강 | G-task 원본 | G-merge 보강 | G-merge 원본 | `gh pr view` 가 받은 지정자 |
|---|---|---|---|---|---|---|
| 1 | `gh pr merge 42 --merge --delete-branch --admin` | **차단** | 차단 | **차단** | 차단 | `42` |
| 2 | `cd x && gh pr merge 42 --merge` | **차단** | 차단 | **차단** | 차단 | `42` |
| 3 | `GH_TOKEN=x timeout 30 gh pr merge 42 --merge` | **차단** | 차단 | **차단** | 차단 | `42` |
| 4 | `gh pr merge --merge --admin 42` | **차단** | 통과 | **차단** | 통과 | `42` |
| 5 | `gh pr merge --merge` | **차단** | 통과 | **차단** | 통과 | (인자 없음) |
| 6 | `gh.exe pr merge 42 --merge` | **차단** | 통과 | **차단** | 통과 | `42` |
| 7 | `& "C:\Program Files\GitHub CLI\gh.exe" pr merge 42 --merge` | **차단** | 통과 | **차단** | 통과 | `42` |
| 8 | `sh -c "gh pr merge 42 --merge"` | 통과 | 통과 | 통과 | 통과 | (안 부름) |
| 9 | `(gh pr merge 42 --merge)` | 통과 | 통과 | 통과 | 통과 | (안 부름) |

**앞의 일곱이 두 훅 모두에서 차단되고 `sh -c`·괄호는 설계 5장대로 통과다.** 번호 생략(5)의 차단 문장에는 `gh pr view` 가 돌려준 번호가 들어간다:

```
차단(G-task): PR 42 는 M-1 의 통합인데 상태가 IMPLEMENTED 다. S3 검증(VERIFIED) 뒤에 머지한다.
차단(G-merge): PR 42 은 Claude 가 머지하지 않는 경로를 바꾼다: Assets/Main/Main.unity. 사용자가 에디터에서 확인하고 직접 머지한다 (`gh pr merge 42 --merge --delete-branch --admin`).
```

M-1 을 VERIFIED 로 올린 뒤에는 1·4·5·6·7 에서 G-task exit 0, G-merge 는 여전히 exit 2 — 두 훅이 서로 독립이다.

### 5-2. 오탐 후보 — 전부 통과, `gh` 를 부르지도 않는다

`gh pr merged` · `echo gh pr merge 1` · `gh pr view 1` · `ghx pr merge 42` · `mygh pr merge 42` · `gh pr mergeable 42` · `git log --grep 'gh pr merge 42'` · `gh pr list --search "gh pr merge"` · `gh pr create --title x --body "after review: gh pr merge 42 --merge"`. 네 파일 모두 exit 0, `gh pr view` 호출 0회.

### 5-3. 값 받는 플래그 뒤의 번호 — 전부 `42` 를 지정자로 읽고 차단

| 명령 | 지정자 | 비고 |
|---|---|---|
| `gh pr merge --body "gh pr merge" 42 --merge` | `42` | 따옴표 안의 값을 한 토큰으로 건너뛴다 |
| `gh pr merge --subject 99 42 --merge` | `42` | 값 `99` 를 번호로 읽지 않는다 |
| `gh pr merge -b 'x y' -R o/r 42 2>&1` | `42 -R o/r` | `-R` 을 `gh pr view` 에 넘긴다 |
| `gh pr merge --repo=o/r --merge 42` | `42 -R o/r` | |
| `gh pr merge --body=99 42` | `42` | |
| `gh pr merge -t 7 -F body.md --match-head-commit abc123 --author-email a@b 42` | `42` | |
| `gh pr merge --merge 2>&1` | (인자 없음) | 리다이렉트를 지정자로 보지 않는다 |
| `gh pr merge 42 --merge > out.txt` | `42` | |

### 5-4. 그 밖의 형태

| 명령 | 보강(두 훅) | 원본 | 평가 |
|---|---|---|---|
| `"C:/Program Files/GitHub CLI/gh.exe" pr merge 42 --merge` (Git Bash) | 차단 | 통과 | 맞음 |
| `& 'C:\…\gh.exe' pr merge 42 --merge` (작은따옴표) | 차단 | 통과 | 맞음 |
| `C:/tools/gh.exe pr merge --admin 42` · `& gh pr merge 42` · `GH PR MERGE 42` · `$env:GH_TOKEN='x'; gh.exe pr merge 42` | 차단 | 통과 | 맞음 |
| `gh   pr    merge   42` · `git status; gh pr merge 42 --merge; git pull` · `gh pr merge 42 --merge &` | 차단 | 차단 | 그대로 |
| `gh pr merge https://github.com/o/r/pull/42 --merge` · `gh pr merge feat/m-1 --merge` | `gh pr view` 에 그대로 넘김 | 같음 | 맞음(실제 `gh` 가 URL·브랜치를 푼다. 가짜 `gh` 는 모르는 지정자라 exit 1 → 통과) |
| **`gh pr merge --merge > out.txt`** · **`gh pr merge --merge 2> err.txt`** · **`gh pr merge > out.txt 42 --merge`** | **통과** — 지정자를 `out.txt`/`err.txt` 로 읽는다 | 통과 | **N1** |
| `gh pr -R o/r merge 42` · `gh -R o/r pr merge 42` · `env GH_TOKEN=x gh pr merge 42` · `winpty gh pr merge 42` · `/c/Program\ Files/GitHub\ CLI/gh.exe pr merge 42` · `cmd /c gh pr merge 42` · `Start-Process gh -ArgumentList 'pr merge 42'` | 통과 | 통과 | 범위 밖(원본과 같다). `sh -c` 와 같은 부류 |
| heredoc `cat > f <<'EOF'`⏎`gh pr merge 42 --merge`⏎`EOF` · `git commit -m 'x' -m 'next:`⏎`gh pr merge 42 --merge'` | 차단 | 차단 | 기존 오탐 그대로(닫히는 쪽) |
| heredoc 안의 `gh.exe pr merge --admin 42` | 차단 | 통과 | 오탐이 **넓어진 만큼만** 넓어졌다 — 6장 |

### 5-5. 실제 `gh`, 이 워크트리 cwd (`gh pr view` 만 불린다)

```
gh pr merge --merge --delete-branch                            work/task_guard.py  exit=0 gh=['gh pr view --json title,headRefName,number']
gh pr merge --merge --delete-branch                            work/git_guard.py   exit=0 gh=['gh pr view --json files,headRefName,number']
gh pr merge --admin --merge 118                                work/task_guard.py  exit=0 gh=['gh pr view 118 --json title,headRefName,number']
gh pr merge --admin --merge 118                                work/git_guard.py   exit=2 gh=['gh pr view 118 --json files,headRefName,number']
      stderr: 차단(G-merge): PR 118 은 Claude 가 머지하지 않는 경로를 바꾼다: Assets/Main/Main_Scene.unity. …
& "C:\Program Files\GitHub CLI\gh.exe" pr merge 142 --merge    work/task_guard.py  exit=2 gh=['gh pr view 142 --json title,headRefName,number']
      stderr: 차단(G-task): PR 142 는 UNITY-216 의 통합인데 상태가 IMPLEMENTED 다. S3 검증(VERIFIED) 뒤에 머지한다.
& "C:\Program Files\GitHub CLI\gh.exe" pr merge 142 --merge    work/git_guard.py   exit=0
gh.exe pr merge 999999 --merge                                 (두 훅)             exit=0   ← 없는 PR, gh 실패는 연다
gh pr merge 93 --merge                                         (두 훅)             exit=0   ← docs/* PR
```

- **번호 생략 + PR 없는 브랜치 → 통과(열림).** 이 워크트리 브랜치(`claude/funny-cohen-5747df`)에는 PR 이 없고, 두 훅 모두 `gh pr view` 를 인자 없이 부른 뒤 exit 0·stderr 없음이다. 가짜 `gh`(현재 브랜치에 PR 없음 → exit 1)로도 같다.
- S2 가 "실측하지 못했다"고 적은 **실제 `gh` 로 새 형태가 차단되는 경로**가 여기서 둘 확인됐다: 플래그 선행(`--admin --merge 118`)의 G-merge, 따옴표 전체 경로(`& "C:\…\gh.exe" … 142`)의 G-task. PR 142 는 UNITY-215 때 만든 실측용 PR(`[Feat] UNITY-216 G-task 실측 (머지하지 않음)` / `feat/UNITY-216-gtask-probe`, CLOSED)이고, 그 시점에 UNITY-216 이 IMPLEMENTED 였다.

## 6. `git_guard.py` 회귀

- `diff -u <S>/orig/git_guard.py <S>/work/git_guard.py`: 헝크 둘(`@@ -22,6 +22,11 @@`, `@@ -87,18 +92,42 @@`), 바뀐 줄 35. **S2 보고 3장의 diff 와 본문이 글자까지 같다**(`<S>/gg.diff` 와 대조).
- AST 대조: 같음 14(`TIMEOUT`·`SPLIT`·`LEAD`·`sh`·`norm`·`repo_root`·`main_tree`·**`load_guard`**·`current_branch`·`block`·**`check_git`**·`pre_tool_use`·**`notice`**·`main`), 바뀜 `check_merge` 하나, 추가 `GH_MERGE`·`TOKEN`·`VALUE_FLAGS`·`merge_target`, 삭제 없음. **G-main·N-tree·`load_guard` 는 그대로다.** `check_merge` 에서 차단 문장과 `merge_deny` 비교도 그대로다.
- 회귀 5건 + 새 1건 통과(1장). `test_6` 은 일곱 형태의 차단·지정자, 금지 경로가 없을 때의 통과, 범위 밖 넷에서 `gh` 를 부르지 않음을 단언한다.
- 두 훅의 `GH_MERGE`·`TOKEN`·`VALUE_FLAGS`·`merge_target` 은 글자까지 같다(5장의 모든 행에서 두 훅의 지정자가 같았다).
- **heredoc 오탐.** 줄바꿈으로 나누는 `SPLIT` 은 손대지 않았으므로 기존 오탐(heredoc·여러 줄 커밋 메시지 안의 `gh pr merge 42 …` 줄)은 그대로다. 새로 잡는 형태(`gh.exe`, 플래그 선행, 번호 생략)로 쓴 줄도 이제 같은 식으로 읽힌다 — 매칭을 넓힌 데 따르는 몫이지 새 종류의 오탐이 아니다. 조각의 **맨 앞**에서만 맞추는 고정(`^`)은 유지돼서 5-2 의 `echo …`·`--body "…"` 은 안 걸린다. 닫히는 쪽이고, 걸려도 금지 경로·미검증 id 가 있는 PR 일 때만 막힌다. 회피법은 전과 같다(Write 도구로 파일에 쓰고 실행, 커밋 메시지는 `-F`).
- **비용**(브레인 추가 항목). `gh pr merge` 가 없는 명령에서 훅 한 번이 부르는 외부 프로세스와 벽시계 시간(5회 중앙값):

  | 훅 | `ls -la` | `git status` | 외부 호출 |
  |---|---|---|---|
  | 홈 `task_guard.py` | 84 ms | 86 ms | **0** — `GH_HINT` 에서 바로 끝난다(`:441`) |
  | 원본 `task_guard.py` | 89 ms | 85 ms | 0 |
  | 홈 `git_guard.py` | 129 ms | 125 ms | 2 (`git rev-parse` 둘 — `load_guard`) |
  | 원본 `git_guard.py` | 129 ms | 129 ms | 2 |

  `git_guard.py` 의 `git rev-parse` 둘은 G-main 때문에 원래 있던 것이고(`load_guard` 불변) 늘지 않았다. `gh` 는 어느 쪽도 부르지 않는다. 대부분은 파이썬 기동 시간이다.

## 7. H5·H6·품질, 관찰

**H5.** 가짜 PR 다섯: 브랜치 `feat/unity-220`(제목에 id 없음) → 보강 exit 2 / 원본 0. 제목 `Unity-220` → 2 / 0. `docs/unity-220` → 0 / 0(docs 예외 유지). 제목 `utf-8 처리, sha-256` → 0 / 0(`.upper()` 로 `UTF-8`·`SHA-256` 이 id 모양이 되지만 명세에 없는 id 는 검사하지 않는다). 대문자 `UNITY-220` → 2 / 2. VERIFIED 뒤 → 0.

**H6.** `test_task_guard.py` docstring "30건 = 8장 21 + 파서 1 + 보강 8(H1 1, H2 2, H3 3, H4 1, H5 1)" — 실제 `def test_` 30개와 맞다. `test_git_guard.py` "5건 + 1건" — 6개와 맞다.

**표준 라이브러리만.** `sys.stdlib_module_names` 로 전수 확인: `task_guard.py` 는 `datetime, glob, json, os, re, subprocess, sys, time`(새로 `time`), `git_guard.py` 는 `json, os, re, subprocess, sys`. 테스트 둘도 표준 라이브러리뿐.

**예외 시 훅이 여는가.** 사본·홈 네 파일을 감싸지 않고 직접 실행: JSON 아님 / 빈 stdin / JSON 배열 / `tool_input` 이 문자열 / 없는 폴더 cwd(+ 머지 명령) / `--notice` + JSON 아님 / `command: null` — **28건 모두 exit 0, stdout 없음.** `task_guard.py` 는 stderr 에 `[task] 훅 오류(통과): …`, `git_guard.py` 는 `[guard] 훅 오류(통과): …`(JSON 파싱 실패는 조용히 통과 — 원본과 같다).

**동작 규칙 불변(명세 2장).** `task_guard.py` AST 대조: 같음 25 — `ORDER`·`ROLES`·`TRANS`·`VERB`·`USAGE`·`derive`·`unmet`·`below_verified`·`find_cycle`·`graph_error`·`record`·`board`·`cmd_start`·`cmd_set`·`cmd_reset` 등. 전이 표·의존 조건·판정 문장은 한 글자도 바뀌지 않았다. 바뀐 열(`context`·`front_matter`·`load_specs`·`load_state`·`save_state`·`cmd_status`·`notice`·`pre_tool_use`·`cli`·`main`)은 전부 H1~H5 가 요구한 자리다. 잠금 파일·세션 id·자동 복구는 없다.

**S2 편차 8건**(S2 보고 6장)은 실측과 어긋나는 것이 없고 명세를 거스르는 것도 없다. 2(`--json` 포장)·3(`[task] ` 접두어, 상태 없을 때도 경고)·7(`-R` 전달, `number` 필드)은 위에서 직접 확인했다.

### 낮은 등급 관찰 (결함 아님 — 고칠지는 브레인 판단)

| # | 내용 | 위치 | 재현 |
|---|---|---|---|
| N1 | **번호를 생략하고 리다이렉트 대상을 띄어 쓰면 그 파일 이름을 PR 지정자로 읽는다**(`> out.txt`, `2> err.txt`; 번호가 리다이렉트 뒤에 와도 같다). `gh pr view out.txt` 가 실패하므로 **열린다**. `2>&1`·`2>/dev/null` 처럼 붙여 쓰면 옳게 건너뛴다. 원본도 이 형태를 못 봤으므로 퇴보는 아니고 명세의 일곱 형태 밖이다. 번호를 먼저 쓰면(`gh pr merge 42 … > out.txt`) 문제없다 | `task_guard.py:365`, `git_guard.py:112` — 리다이렉트 **연산자** 토큰만 거르고 그 다음 토큰은 안 거른다 | 5-4 의 굵은 세 명령을 훅 stdin JSON 으로. `gh pr view` 인자가 `['out.txt']` |
| N2 | 읽기 쪽 `PermissionError` 는 재시도하지 않는다 — 16 동시에서 2,848 중 3건 exit 1. 시끄러운 실패라 해가 없다. S2 보고 2장의 "오류 0"은 이 PC 에서 재현되지 않았다 | `task_guard.py:147` (`load_state` 의 `open`) | `<이 세션 스크래치패드>/h1.py <task_guard.py> 16 40` 을 서너 번 |
| N3 | H3 가 **주석 줄(`# …`)에도 경고**한다(의존은 옳게 읽혔는데도). 또 명세 폴더에 첫 줄이 가로줄 `---` 이고 뒤에 `---` 가 또 있는 일반 문서가 있으면 그 사이의 글줄마다 경고가 나고, 이 경고는 **모든 프롬프트에 붙는다**. 지금 `Docs/Specs/` 11개에서는 0건이다. "문법 밖이면 경고"라는 명세 문장 그대로의 동작이다 | `task_guard.py:104-105` | 4장 표의 아래 두 줄 |

## 8. 상태 전이 (보고서 작성 뒤 실행)

판정이 통과 권고이므로 실행했다. 홈에 설치된(=검증한 지문의) `task_guard.py` 로, 이 워크트리에서:

```
$ python C:/Users/User/.claude/hooks/task_guard.py set UNITY-216 VERIFIED --role S3 --note "Docs/Reviews/2026-09-17_S3_TaskGuardHardening.md"
ALLOW UNITY-216 VERIFIED (S3)
exit=0

$ python C:/Users/User/.claude/hooks/task_guard.py status
TASKS (Docs/Specs, state: C:/Unity/Workspace/CrimeScene/.git/task_state.json)
  UNITY-215  DONE
  UNITY-216  VERIFIED     (S3, 2026-09-17T18:07)
RUNNABLE NOW: -
PARALLEL OK : -
WAITING     : -
exit=0
```

첫 시도에 통과했다(그 시점에 IMPLEMENTED 였다). 불채택이면 브레인이 `reset UNITY-216 --role brain`. 설치는 이미 돼 있으므로 통합 세션에 남은 일은 홈 파일 넷의 지문을 머리말 표와 대조하는 것이다.

## 문서 영향

S2 보고의 `## 문서 영향` 세 항목(`Harness_Guide.md` 9장 ①②③, `Harness_Thin.md` 8-5·8-1, 명세 상태 줄)에 **동의한다 — 실측과 맞다.** 거기에 더할 것:

- `Docs/Harness/Harness_Guide.md` 9장: "머지는 `gh pr merge <번호> …` 형태로만" 을 풀 때, 남는 한계를 `sh -c`·괄호만으로 적지 말고 **"번호를 생략할 때 `> 파일` 을 띄어 쓴 리다이렉트"(N1)와 `gh pr -R … merge`·`env …`·`winpty`·`cmd /c`** 도 함께 적는다. 가장 간단한 문장은 그대로 "번호를 먼저 쓴다"이다.
- `Docs/Harness/Harness_Guide.md` 9장: 상태 파일이 깨져 있는 동안 **프롬프트에는 아무 표시가 없다**(훅은 stderr 로만 말한다). "보드 줄 `[task] …` 이 갑자기 사라지면 `status` 를 돌려 본다" 한 줄.
- `Docs/Harness/Harness_Guide.md` 9장: 명세 front matter 에 주석 줄을 쓰지 않는다(N3 — 경고가 모든 프롬프트에 붙는다).
- `Docs/Harness/Harness_Thin.md` 8-1: 조용한 유실의 실측(2 동시 0 / 4 동시 3% / 16 동시 8%)을 적을지는 브레인 판단. "동시에 여러 세션이 같은 순간 전이할 때만"이라는 기존 문장은 여전히 맞다.
- 그 외 없음.
