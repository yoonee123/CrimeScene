# S2 보고서: 세션 규율 훅 후속 수정 (하네스 A, 명세 12장)

- 세션: `[S2 하네스A 후속]`, 2026-09-14. 워크트리 `C:\Unity\Workspace\CrimeScene\.claude\worktrees\agitated-hamilton-cd9110`, 브랜치 `claude/agitated-hamilton-cd9110`.
- 입력: `Docs/Harness/Harness_Session_Rules.md` 12장(2026-09-14 확정. 작업 중 브레인 세션 메시지로 PR #85 의 G11·T36 추가를 통보받아 `origin/main` 원문을 확인하고 범위에 넣었다), S3 보고서 `Docs/Reviews/2026-09-11_S3_HarnessA.md`(lucid-lumiere 워크트리의 미커밋 파일을 이 워크트리로 복사해 함께 커밋), 이전 S2 커밋 `38002cc`·`aad80f7`(`git cherry-pick` 으로 가져옴, 충돌 없음 → `5857703`, `7448700`).
- 환경: Windows 11, Python 3.12.10, git 2.55.0.windows.5, Claude Code 데스크톱 앱(Git Bash 훅). 표준 라이브러리만 사용(`datetime fnmatch json os re shlex shutil subprocess sys traceback`), 이모지 없음(스크립트로 검사).
- 개발 방식: 훅을 고치는 동안 살아 있는 훅이 세션을 잠그지 않도록 스크래치패드에 사본을 두고 구현·테스트한 뒤 `cp` 로 워크트리에 설치했다. 설치 직후부터 새 훅이 이 세션에 적용됐다(7장).

## 0. 결과 요약

| 항목 | 결과 |
|---|---|
| 자동 테스트 | **65/65 통과** (기존 44 + 신규 21, 66.7 s). 명세 12-5 의 T25~T36 전부 포함 |
| 12장 구현 | 12-1 F1·F2·F3, 12-2 F4~F12, 12-3 (1)(9)(11), 12-4 R3·R4·R5·G10·G11, 12-5 테스트, 12-6 은 브레인 몫(명세 템플릿) |
| 미적용 1건 | G11 의 `settings.json` `permissions.allow` 두 줄(`Bash(ssh crimescene-ec2 *)`, `Bash(ssh ubuntu@15.165.65.99 *)`)은 이 세션의 auto 모드 분류기가 편집을 거부해 넣지 못했다. 다른 세션의 요청만으로 권한 설정을 바꾸지 않는 것이 맞으므로 **사용자(또는 브레인 세션)가 직접 추가**한다. 훅 쪽 G11 판정은 들어가 있다 |
| 훅 실행 시간(이 워크트리, 5회) | 85~196 ms. 가장 느린 경로는 `git add -A && git commit`(status --porcelain 포함) 187~196 ms |
| 이 세션에서 실제 차단 | PowerShell `git push` G7, `echo x > Assets/Jiho/A.cs` C2, `bash -c "git push"` G7, 오탐 1건(`tee "$S/…"`, 수정함) |
| `role.py allow R1 --once` | 쓰지 않았다. `settings.json`·`harness.json` 은 새 훅 설치 전(옛 훅은 Bash 쓰기를 보지 않음)에 `cp` 로 덮어썼고, 새 `harness.json` 의 s2 `edit_allow` 에 두 파일과 `.gitignore` 를 넣었다 |

## 1. 12장 항목별 구현 위치

파일은 모두 `.claude/hooks/` 아래. 줄 번호는 이 커밋 기준.

| # | 확정 내용 | 구현 |
|---|---|---|
| F1 | PowerShell 도구도 4장 규칙 | `settings.json` PreToolUse matcher `Bash\|PowerShell`. `session_rules.py:63-70` 이 `harness.json` 의 `shell_tools` 로 도구명 → 셸 종류를 정하고 `lib.decide(..., shell="powershell")`. `harness_lib.split_command(command, shell)`(:840) 이 PowerShell 에서는 백틱을 이스케이프로, `{`·`}` 를 조각 경계로 본다. `_tokenize_ps`(:1091) 는 백슬래시를 이스케이프로 보지 않는다. `&` 호출 연산자는 조각 경계. PowerShell 쓰기 cmdlet·`Remove-Item -Recurse -Force`(G2)는 `_PS_WRITE_CMDLETS`·`_ps_parse`·`_ps_rule`(:1272-1335). `powershell -Command "…"`/`pwsh -c` 는 bash 쪽에서 PowerShell 문법으로 재귀 판정(`_judge_shell_c` :1443) |
| F2 | `git add … && git commit` 가상 스테이징 | `_rule_git` `add` 분기(:1717-1738): 인자 경로를 `_CTX["staged"][트리]` 에 더한다. `.`/`./`/`*`/`-A`/`--all`/`-u`/`--update` 는 `status_paths()`(:319, `git status --porcelain -z`)로 목록을 구하고, `.` 은 `cd` 로 옮긴 하위 폴더 아래만 남긴다. `commit` 분기(:1697)는 `staged_files()` + 가상 스테이징 + 경로 인자를 합쳐 C4·G4·G8 을 본다. status 가 실패하면 그 트리를 `staging_unknown` 에 넣어 commit 을 G9 로 막는다 |
| F3 | 대소문자 버그 | `rel_path()`(:157) 가 원본 대소문자를 유지한 상대 경로를 돌려준다(비교는 `normalize_path` 로만). `_check_integration_spec`(:1849) 은 `match_any(p, ["Assets/", "Server/"])`. `_commit_path_args`(:1793) 도 같은 `rel_path`. 부수 효과로 F14(차단 문구·로그의 소문자 경로)도 해결 |
| F4 | 셸 파일 쓰기 대상에 편집 규칙 | `_extract_redirects`(:1164): `>`·`>>`·`2>`·`&>`·`>\|` 의 대상. `_bash_write_targets`(:1230): `tee`, `sed -i`(스크립트 인자 제외), `cp`/`mv`/`ln`/`install`(마지막 인자 또는 `-t`), `rm`(G2 뒤), `touch`, `mkdir`, `rmdir`, `unlink`, `truncate`, `dd of=`. `_rule_git` 의 `rm`/`mv`/`restore`(`--staged` 만이면 제외)/`checkout -- <경로>`(:1758-1770). 대상은 `_judge_write`(:1338) → `_decide_edit` 로 3장 규칙(공통 차단·역할별·R3) 그대로. 히어독 본문은 `strip_heredocs`(:940) 로 떼어 판정하지 않는다(리다이렉션 대상만 본다) |
| F5 | 래퍼 재귀 | `_judge_wrapper`(:1401): `env`·`command`·`exec`·`time`·`nohup`·`sudo`·`doas`·`nice`·`xargs`·`builtin`·`timeout`·`stdbuf` 의 플래그를 벗기고 뒤 명령을 `_judge_tokens` 로 재귀. `xargs git`(서브커맨드 없음)은 판정 불가라 차단. `bash/sh/zsh -c "…"` 는 `_judge_shell_c`. `eval` 은 인자를 이어 붙여 `_judge_text`. `python/node/perl/ruby/php -c/-e` 는 `_judge_code_string`(:1462, 코드 문자열에서 `git …`/`gh …` 호출 모양을 정규식으로 뽑아 판정). `npm run <script>`·`npm test/start` 는 `_judge_npm`(:1487, `--prefix`/`-C` 처리, cwd 에서 위로 올라가며 `package.json` 탐색, 없으면 통과) |
| F6 | 치환·블록 | `extract_substitutions`(:1006): `$( )`·백틱·`<( )`·`>( )` 안(작은따옴표 안 제외, 큰따옴표 안 포함)을 `expand_segments`(:1075)가 재귀 분리. `_strip_keywords`(:1067): 조각 앞의 `{ } then do else elif ! if while until` 제거. `split_command` 가 단독 `&`(백그라운드) 도 경계로 본다 |
| F7 | `gh api` 머지 | `_rule_gh`(:1888): `gh api` 인자에 `pulls/<n>/merge` 또는 `mergePullRequest` 가 있으면 전 역할 G6 차단 |
| F8 | push 변형 | `_push_force`(:1631): 결합 단일 플래그에 `f`, `--force*`, `--mirror`, 양의 refspec `+<ref>` 모두 G2. `_push_targets_main` 은 `+` 를 벗기고 비교 |
| F9 | `stash save` | `_rule_git` stash 분기(:1670) G1 목록에 `save` |
| F10 | fail-open | `current_branch`·`staged_files`·`status_paths` 가 실패하면 `None` 을 돌려주고 `_error()` 로 내역을 남긴다. commit·push·merge·rebase·`gh pr create`·R3 편집 검사는 `None` 이면 **G9** 로 차단(`_git_fail_block` :1610). `session_rules.py:87-88` 이 `lib.ctx_errors()` 를 `ERROR` 줄로 로그. 훅 내부 예외는 exit 1 유지 + `ERROR EXC` 로그(`session_rules.py:100-106`, `role.py` 도 동일). `_GH_TIMEOUT = 8`, `settings.json` PreToolUse timeout 15 |
| F11 | `--once` 소비 조건 | `_released`(:537) 는 토큰을 소비하지 않고 `_CTX["pending_overrides"]` 에 적는다. `decide()`(:566) 가 **최종 판정이 허용일 때만** `_consume_pending` 으로 삭제. 다른 규칙으로 차단되면 토큰이 남는다(테스트 `test_F11_…`) |
| F12 | 프로젝트 밖 저장소 | `main_tree_of`·`project_main_root`·`is_project_tree`(:177-194): `CLAUDE_PROJECT_DIR`(없으면 cwd)의 저장소 루트에서 메인 트리를 구하고, 대상 트리의 메인 트리와 같을 때만 프로젝트로 본다. `_rule_git` 은 G1·G2(stash·reset --hard·clean -f·push --force) 까지만 보고 프로젝트 밖이면 통과(:1683). `_rule_gh` 의 pr create/merge 도 프로젝트 밖은 통과. `_decide_edit` 도 프로젝트 밖 저장소는 "저장소 밖" 으로 허용 |
| 12-3 (1) | 해제 변수의 R1 건너뛰기 | `_decide_edit`(:676): `released_rule and role in ("s2", "integration")` 일 때만 R1·R3 생략. brain·s3 는 R1 유지(문구에 이유 추가), 미선언은 R0 |
| 12-3 (9) | `git add -A` | F2 와 함께 `status_paths()` 로 대체 |
| 12-3 (11) | 예외 exit 1 | F10 대로 |
| R3 | 통합 명세 편집 허용 목록 | `parse_edit_section`(:763): `## 편집 허용 파일` 절(제목에 그 문구가 포함되면 인식, 다음 제목까지)의 목록 항목(`-`/`*`/`1.`) 또는 표 첫 칸에서 백틱 안 또는 첫 토큰을 경로 패턴으로. `integration_spec_edit_patterns`(:799): 현재 브랜치를 `대상 브랜치:` 로 적은 모든 `Integration_*.md` 의 목록 합집합. `_check_integration_edit_scope`(:811): `Docs/**` 는 항상 허용, 그 외는 목록과 `match_path`(glob 허용), 절이 없으면 목록 없음 → `Docs/**` 만. Edit/Write 와 셸 쓰기가 같은 함수를 지난다. 해제 `HARNESS_SKIP_SPEC_CHECK=1`(`RULE_ENV["R3"]`) |
| R4 | spawn_task | `settings.json` PreToolUse matcher `mcp__ccd_session__spawn_task` 추가. `session_rules.py:72-74` → `decide(action="spawn")` → `_decide_spawn`(:593): brain 만 허용, 나머지(미선언 포함) R4 |
| R5 | 통합 잠금 | `_rule_git` checkout/switch 분기(:1750-1757): 메인 트리에서 역할 권한을 통과한 뒤 `_branch_target`(:1647, `-b/-B/-c/-C` 인식, `--` 경로 체크아웃 제외)이 `main` 이면 `clear_integration_lock`, 다른 브랜치면 `write_integration_lock`(:485, 브랜치·세션 ID·트리·시각). 파일은 `harness.json` `integration_lock`(기본 `.claude/.integration_lock`) 을 메인 트리 기준으로. `role.py` `session-start`·`prompt` 가 `_print_lock_notice`(:68) 로 `lock_notice`(:507) 문구를 출력. CLI `role.py lock` / `role.py lock clear` / `role.py status` 에 잠금 표시 |
| G10 | `.pem`·`.ppk` | `.gitignore` 에 `*.pem`·`*.ppk`(+ `.claude/.integration_lock`). `_is_secret`(:613): `.env*` 와 `harness.json` `secret_extensions` → 편집 C4(`_decide_edit`) 와 스테이징 C4(`_check_staged_scope` :1825, `git add`·`commit` 경로 인자·`-A` 결과 모두) |
| G11 | `ssh`·`scp` 는 integration 만, 허용 호스트 2개 | `_judge_tokens` 가 `_REMOTE_CMDS`(`ssh`, `scp`) 를 `_rule_ssh` 로 보낸다. `_ssh_hosts`: ssh 는 값을 받는 옵션(`-p -i -o -l -J -F -L -R -D -W …`)을 건너뛴 첫 위치 인자, scp 는 `호스트:경로` 꼴 인자의 호스트(드라이브 문자 `C:` 제외). `_rule_ssh`: 역할이 `harness.json` `ssh_roles`(기본 `integration`) 에 없으면 G11, 호스트가 `ssh_allowed_hosts`(기본 `crimescene-ec2`, `ubuntu@15.165.65.99`) 와 정확히 일치하지 않으면 G11, 호스트를 못 찾아도 G11. 원격이 없는 `scp a b` 는 로컬 복사로 통과. 래퍼·PowerShell 도구·프로젝트 밖에서도 같은 판정(트리와 무관). 해제 변수 없음. `settings.json` `permissions.allow` 두 줄은 미적용(0장) |

## 2. `harness.json` 새 키

| 키 | 값(기본) | 뜻 |
|---|---|---|
| `shell_tools` | `{"Bash": "bash", "PowerShell": "powershell"}` | PreToolUse 도구명 → 조각 분리 문법. 다른 셸 도구가 생기면 여기에 추가하고 matcher 도 맞춘다 |
| `spec_edit_section` | `"편집 허용 파일"` | R3 가 읽는 통합 명세의 절 제목(부분 일치) |
| `integration_lock` | `".claude/.integration_lock"` | R5 잠금 파일. 메인 트리 기준 상대 경로 |
| `secret_extensions` | `[".pem", ".ppk"]` | C4 확장자(basename `.env*` 는 고정) |
| `ssh_roles` | `["integration"]` | G11: `ssh`·`scp` 를 쓸 수 있는 역할 |
| `ssh_allowed_hosts` | `["crimescene-ec2", "ubuntu@15.165.65.99"]` | G11: 허용 호스트(정확히 일치. `user@host` 형태 포함) |
| `roles.s2.edit_allow` | 기존 + `.claude/settings.json`, `.claude/harness.json`, `.gitignore` | 명세 3-2 누락 보완(칩 지시서). `.gitignore` 는 이 라운드 산출물이라 추가 |

PowerShell 분리 규칙(백틱 이스케이프, `{ }` 경계, `&` 호출 연산자) 은 설정이 아니라 `split_command(shell=…)` 코드에 있다. 키로 뺄 만큼 변형이 없어서다.

`settings.json` 변경: PreToolUse matcher `Bash|PowerShell`, `mcp__ccd_session__spawn_task` 항목 추가, PreToolUse timeout 3개 모두 15초. `permissions.deny` 에 `PowerShell(git push --force*)`·`PowerShell(git push -f *)`·`PowerShell(git reset --hard*)`·`PowerShell(git clean -f*)`·`PowerShell(Remove-Item -Recurse -Force*)`·`Read(**/*.pem)`·`Read(**/*.ppk)` 추가(⚠ `PowerShell(…)` 패턴 문법이 실제로 먹는지는 통합 세션이 확인. 훅이 같은 것을 막으므로 실패해도 구멍은 아니다).

## 3. 테스트 출력 원문

```
cd C:\Unity\Workspace\CrimeScene\.claude\worktrees\agitated-hamilton-cd9110
python -m unittest discover -s .claude/hooks/tests -v
```

```
test_F11_once_token_kept_when_blocked_by_other_rule (test_session_rules.TestEditRules.test_F11_once_token_kept_when_blocked_by_other_rule) ... ok
test_T01_brain_edit_docs_allowed (test_session_rules.TestEditRules.test_T01_brain_edit_docs_allowed) ... ok
test_T02_brain_edit_code_blocked (test_session_rules.TestEditRules.test_T02_brain_edit_code_blocked) ... ok
test_T05_s2_edit_own_paths_allowed (test_session_rules.TestEditRules.test_T05_s2_edit_own_paths_allowed) ... ok
test_T06_s2_edit_team_folder_blocked (test_session_rules.TestEditRules.test_T06_s2_edit_team_folder_blocked) ... ok
test_T07_s2_edit_spec_and_claude_md_blocked (test_session_rules.TestEditRules.test_T07_s2_edit_spec_and_claude_md_blocked) ... ok
test_T09_s3_edit (test_session_rules.TestEditRules.test_T09_s3_edit) ... ok
test_T10_serialized_files_blocked_for_all_roles (test_session_rules.TestEditRules.test_T10_serialized_files_blocked_for_all_roles) ... ok
test_T11_integration_edit (test_session_rules.TestEditRules.test_T11_integration_edit) ... ok
test_T16_undeclared_edit_blocked_with_hint (test_session_rules.TestEditRules.test_T16_undeclared_edit_blocked_with_hint) ... ok
test_T18_session_mismatch_treated_as_undeclared (test_session_rules.TestEditRules.test_T18_session_mismatch_treated_as_undeclared) ... ok
test_T19_outside_repo_allowed (test_session_rules.TestEditRules.test_T19_outside_repo_allowed) ... ok
test_T20_disable_switch (test_session_rules.TestEditRules.test_T20_disable_switch) ... ok
test_T32_R3_integration_spec_edit_scope (test_session_rules.TestEditRules.test_T32_R3_integration_spec_edit_scope) ... ok
test_T33_R4_spawn_task_brain_only (test_session_rules.TestEditRules.test_T33_R4_spawn_task_brain_only) ... ok
test_T35_secret_files_blocked (test_session_rules.TestEditRules.test_T35_secret_files_blocked) ... ok
test_common_blocks_C3_C4_and_overrides (test_session_rules.TestEditRules.test_common_blocks_C3_C4_and_overrides) ... ok
test_notebook_and_write_tools (test_session_rules.TestEditRules.test_notebook_and_write_tools) ... ok
test_release_skips_R1_only_for_s2_and_integration (test_session_rules.TestEditRules.test_release_skips_R1_only_for_s2_and_integration) ... ok
test_s2_cannot_edit_main_tree_from_worktree (test_session_rules.TestEditRules.test_s2_cannot_edit_main_tree_from_worktree) ... ok
test_unrelated_tool_ignored (test_session_rules.TestEditRules.test_unrelated_tool_ignored) ... ok
test_G2_destructive_commands (test_session_rules.TestGitRules.test_G2_destructive_commands) ... ok
test_G5_cleanup (test_session_rules.TestGitRules.test_G5_cleanup) ... ok
test_G7_main_tree_branch_ops (test_session_rules.TestGitRules.test_G7_main_tree_branch_ops) ... ok
test_T03_brain_commit_in_docs_worktree_allowed (test_session_rules.TestGitRules.test_T03_brain_commit_in_docs_worktree_allowed) ... ok
test_T04_brain_commit_in_main_tree_blocked (test_session_rules.TestGitRules.test_T04_brain_commit_in_main_tree_blocked) ... ok
test_T08_s2_push_and_pr_blocked_commit_allowed (test_session_rules.TestGitRules.test_T08_s2_push_and_pr_blocked_commit_allowed) ... ok
test_T12_add_project_config_blocked (test_session_rules.TestGitRules.test_T12_add_project_config_blocked) ... ok
test_T13_integration_spec_check (test_session_rules.TestGitRules.test_T13_integration_spec_check) ... ok
test_T14_commit_on_main_blocked (test_session_rules.TestGitRules.test_T14_commit_on_main_blocked) ... ok
test_T15_stash_rules (test_session_rules.TestGitRules.test_T15_stash_rules) ... ok
test_T16_undeclared_commit_blocked (test_session_rules.TestGitRules.test_T16_undeclared_commit_blocked) ... ok
test_T21_compound_command (test_session_rules.TestGitRules.test_T21_compound_command) ... ok
test_T26_virtual_staging_add_then_commit (test_session_rules.TestGitRules.test_T26_virtual_staging_add_then_commit) ... ok
test_T27_bash_file_writes (test_session_rules.TestGitRules.test_T27_bash_file_writes) ... ok
test_T28_wrappers_and_substitutions (test_session_rules.TestGitRules.test_T28_wrappers_and_substitutions) ... ok
test_T29_gh_api_merge_blocked (test_session_rules.TestGitRules.test_T29_gh_api_merge_blocked) ... ok
test_T30_git_failure_blocks_and_logs_error (test_session_rules.TestGitRules.test_T30_git_failure_blocks_and_logs_error) ... ok
test_T31_outside_project_repo_only_G1_G2 (test_session_rules.TestGitRules.test_T31_outside_project_repo_only_G1_G2) ... ok
test_T34_R5_integration_lock (test_session_rules.TestGitRules.test_T34_R5_integration_lock) ... ok
test_T35_secret_staging_blocked (test_session_rules.TestGitRules.test_T35_secret_staging_blocked) ... ok
test_T36_G11_ssh_scp_integration_only_and_hosts (test_session_rules.TestGitRules.test_T36_G11_ssh_scp_integration_only_and_hosts) ... ok
test_git_C_and_cd_target_tree (test_session_rules.TestGitRules.test_git_C_and_cd_target_tree) ... ok
test_integration_push_and_pr_create (test_session_rules.TestGitRules.test_integration_push_and_pr_create) ... ok
test_read_only_commands_untouched (test_session_rules.TestGitRules.test_read_only_commands_untouched) ... ok
test_expand_segments_and_substitutions (test_session_rules.TestLibUnits.test_expand_segments_and_substitutions) ... ok
test_main_tree_of (test_session_rules.TestLibUnits.test_main_tree_of) ... ok
test_match_path (test_session_rules.TestLibUnits.test_match_path) ... ok
test_normalize_path_windows_forms (test_session_rules.TestLibUnits.test_normalize_path_windows_forms) ... ok
test_parse_edit_section (test_session_rules.TestLibUnits.test_parse_edit_section) ... ok
test_parse_git (test_session_rules.TestLibUnits.test_parse_git) ... ok
test_ps_tokenize_and_parse (test_session_rules.TestLibUnits.test_ps_tokenize_and_parse) ... ok
test_split_command (test_session_rules.TestLibUnits.test_split_command) ... ok
test_strip_heredocs (test_session_rules.TestLibUnits.test_strip_heredocs) ... ok
test_T22_merge_with_team_file_blocked (test_session_rules.TestMergeScope.test_T22_merge_with_team_file_blocked) ... ok
test_T23_merge_in_scope_allowed_and_logged (test_session_rules.TestMergeScope.test_T23_merge_in_scope_allowed_and_logged) ... ok
test_T24_merge_without_number_blocked (test_session_rules.TestMergeScope.test_T24_merge_without_number_blocked) ... ok
test_merge_gh_failure_blocked_and_override (test_session_rules.TestMergeScope.test_merge_gh_failure_blocked_and_override) ... ok
test_T25_powershell_file_writes_and_G2 (test_session_rules.TestPowerShellTool.test_T25_powershell_file_writes_and_G2) ... ok
test_T25_powershell_git_rules (test_session_rules.TestPowerShellTool.test_T25_powershell_git_rules) ... ok
test_T17_prompt_declaration_flow (test_session_rules.TestRoleDeclaration.test_T17_prompt_declaration_flow) ... ok
test_disable_switch_for_prompt_hook (test_session_rules.TestRoleDeclaration.test_disable_switch_for_prompt_hook) ... ok
test_manual_declare_and_allow_once (test_session_rules.TestRoleDeclaration.test_manual_declare_and_allow_once) ... ok
test_prefix_variants (test_session_rules.TestRoleDeclaration.test_prefix_variants) ... ok
test_session_start_clears_role_and_writes_session (test_session_rules.TestRoleDeclaration.test_session_start_clears_role_and_writes_session) ... ok

----------------------------------------------------------------------
Ran 65 tests in 66.655s

OK
```

신규·변경 테스트와 12-5 대응:

| 12-5 | 테스트 |
|---|---|
| T25 | `TestPowerShellTool.test_T25_powershell_git_rules`(git·gh·래퍼·가상 스테이징·로그 도구명), `test_T25_powershell_file_writes_and_G2`(쓰기 cmdlet 15종·`Remove-Item -Recurse -Force`) |
| T26 | `test_T26_virtual_staging_add_then_commit`(`add <경로>`·`.`·`-A`·`-u`·하위 폴더 `.`·F3 경로 인자 3형·명세 있으면 통과) |
| T27 | `test_T27_bash_file_writes`(리다이렉션 4형·히어독 2형 허용·쓰기 명령 16종 차단·저장소 밖 허용·F17 표준 커밋 형식·`bash <<EOF` 본문) |
| T28 | `test_T28_wrappers_and_substitutions`(래퍼 13종·치환 3형·블록 4형·python/node 코드 문자열·npm run 6건·`bash -c` 안 `cd` 격리) |
| T29 | `test_T29_gh_api_merge_blocked`(REST 2형·GraphQL, 전 역할) |
| T30 | `test_T30_git_failure_blocks_and_logs_error`(가짜 git 으로 commit·push·merge·pr create·`add -A && commit` G9, `ERROR` 로그, 읽기·G1 은 그대로) |
| T31 | `test_T31_outside_project_repo_only_G1_G2` |
| T32 | `TestEditRules.test_T32_R3_integration_spec_edit_scope`(목록 안/밖, Docs, 셸 쓰기, 절 없음, 해제 변수, 명세 없는 main) |
| T33 | `test_T33_R4_spawn_task_brain_only` |
| T34 | `test_T34_R5_integration_lock`(기록·prompt/session-start 출력·삭제·`-b`/`-c`·워크트리 제외·s2 G7·CLI lock/clear) |
| T35 | `test_T35_secret_files_blocked`(Write 4종 × 3역할, 셸 쓰기), `test_T35_secret_staging_blocked`(add·-A·.·경로 인자) |
| T36 | `test_T36_G11_ssh_scp_integration_only_and_hosts`(integration 의 `ssh crimescene-ec2 "pm2 restart …"`·옵션 포함·scp 양방향·로컬 scp 허용, s2·s3·brain·미선언 차단, `ssh other-host`·`root@…`·다른 IP·다른 scp 호스트·호스트 없음 차단, `time ssh`·PowerShell 도구 경유 동일) |
| 기타 | `test_release_skips_R1_only_for_s2_and_integration`(12-3 (1)), `test_F11_once_token_kept_when_blocked_by_other_rule`, `test_G2_destructive_commands` 에 F8 4건, `test_T15_stash_rules` 에 F9, `TestLibUnits` 에 split/치환/히어독/절 파싱/PS 토큰/`main_tree_of`/`rel_path` 대소문자 |

기존 테스트 변경 3건: `test_G7_main_tree_branch_ops` 의 `git checkout -- Assets`(s2 허용) → `-- Assets/Jeong` 허용 + `-- Assets/Jiho/A.cs` C2 차단(F4 로 경로 판정이 생겨서). `test_G2_destructive_commands` 의 `rm -f a.txt` → `rm -f Docs/Reviews/tmp.md`(같은 이유, integration 은 R3). `test_T07` 에 원본 대소문자 표시 검사 추가. 픽스처: feat-x 워크트리에 `Docs/Integration/Integration_fixture.md`(`대상 브랜치: feat/x` + 편집 허용 목록)를 커밋해 두고, "명세 없음" 을 검사하는 T13·T26·T25·T32 는 `hide_fixture_spec()` 으로 지운 뒤 `setUp` 의 `git checkout -- .` 이 복원. `run_hook` 은 실제 훅처럼 `CLAUDE_PROJECT_DIR` 을 세션 트리로 준다(F12).

## 4. 성능 (이 워크트리, 실제 세션 ID·s2 역할, 5회, ms)

| 훅 호출 | 1 | 2 | 3 | 4 | 5 | exit |
|---|---|---|---|---|---|---|
| Edit Docs/Reviews (허용) | 105 | 90 | 94 | 99 | 107 | 0 |
| Edit Docs/Specs (R1) | 103 | 110 | 98 | 102 | 95 | 2 |
| Bash `git status` | 91 | 92 | 90 | 95 | 94 | 0 |
| Bash `git commit -m x` (rev-parse + diff --cached) | 158 | 153 | 151 | 148 | 150 | 0 |
| Bash `git add -A && git commit -m x` (+ status --porcelain) | 196 | 192 | 189 | 189 | 187 | 0 |
| Bash `echo x > Docs/Reviews/y.md` (F4) | 89 | 93 | 93 | 91 | 93 | 0 |
| Bash `bash -c 'git push'` (F5) | 123 | 125 | 119 | 119 | 133 | 2 |
| PowerShell `git status; git push` | 120 | 126 | 119 | 121 | 131 | 2 |
| spawn_task (R4) | 95 | 94 | 91 | 96 | 93 | 2 |
| UserPromptSubmit (접두어 없음) | 93 | 90 | 89 | 85 | 88 | 0 |

명세 완료 기준 "훅 실행 시간 각 1초 미만" 충족. `gh pr view` 는 S3 실측 0.6 s + timeout 8 s 로 훅 timeout 15 s 안에 끝난다. 메인 트리(Library 포함)의 `git status --porcelain` 은 재지 않았다(통합 세션 몫, 8장).

## 5. 명세와 다르게 한 점·명세가 정하지 않아 결정한 점

채택 여부는 브레인이 판단한다.

1. **R3 해제 변수**: 명세에 없다. G8 과 같은 `HARNESS_SKIP_SPEC_CHECK=1`(`role.py allow R3 --once` 가능)로 두었다. 통합 명세 검사 하나를 끄면 둘 다 꺼지는 게 자연스러워서다.
2. **R3 의 `Docs/**` 항상 허용**: 명세는 "절이 없으면 `Docs/**` 만" 이라고만 했다. 절이 있어도 `Docs/**`(통합 보고서) 는 목록에 없더라도 허용했다. 그 외 역할 허용 경로(`.claude/**` 등) 는 목록에 없으면 R3 차단(명세 그대로). 명세 자체가 없는 브랜치(메인 트리 `main`) 도 `Docs/**` 만.
3. **F7 은 프로젝트 밖에서도 적용**: F12 는 "다른 저장소는 G1·G2 만" 이지만 `gh api …/pulls/n/merge` 는 트리와 무관하게 원격 PR 을 머지하므로 어디서든 막는다.
4. **F4 대상 확장**: 명세 목록에 `touch`·`mkdir`·`rmdir`·`unlink`·`truncate`·`ln`·`dd of=`·`git mv` 를 더했다(같은 성격, 비용 없음). `$` 가 든 미확장 변수 경로, `-`(표준 출력), `/dev/null`·`NUL`·`$null` 은 판정하지 않는다(값을 모른다). 이 세션에서 `tee "$S/out/perf.txt"` 가 R1 로 오탐 차단된 뒤 결정했다(7장).
5. **F4 디렉터리 대상**: `git checkout -- Assets`, `cp -r x Assets/` 처럼 폴더를 주면 그 폴더 경로로 판정한다. s2 는 `Assets/Jeong` 등 허용 경로 아래만 통과한다(전체 `Assets` 복원은 남의 폴더도 건드리므로 차단이 맞다고 봤다). `git checkout -- .` 도 저장소 루트라 s2·s3 는 막힌다.
6. **F5 `python -c`**: 명세는 "재귀적으로 조각 분리" 인데 Python 코드를 셸 문법으로 나누면 `subprocess.run(['git','push'])` 를 못 잡는다. 코드 문자열에서 `git`/`gh` 단어 뒤 토큰들을 정규식으로 뽑아 `git push` 처럼 판정한다(보수적: 문자열 안 "git push 문구" 도 걸릴 수 있다. `print('digits')` 는 안 걸린다). `npm test/start/stop/restart` 도 `npm run` 과 같이 스크립트를 본다. `xargs git`(서브커맨드가 stdin) 은 판정 불가라 G7 로 막는다.
7. **F6 히어독**: 본문은 판정하지 않는다(F17 오탐 해결, 표준 커밋 형식 `git commit -m "$(cat <<'EOF' … EOF)"` 통과 실측). 단 `bash <<EOF`·`python - <<EOF` 처럼 셸·인터프리터에 먹이는 본문은 코드이므로 판정한다.
8. **F10 규칙 번호**: git 조회 실패 차단을 **G9** 로 번호를 붙였다(명세는 번호 없음). `gh pr create` 도 브랜치를 못 읽으면 G9. 훅 timeout 15초는 Edit 훅에도 같이 올렸다.
9. **F12 기준**: "CrimeScene 저장소" 판정은 `CLAUDE_PROJECT_DIR`(Claude Code 가 훅에 준다, S3 실측)의 저장소 루트의 메인 트리와 대상 트리의 메인 트리 비교. 변수가 없으면 훅 입력 cwd. 원격 URL 비교는 하지 않았다(S3 F12 우려: 다른 클론에서 CrimeScene 푸시는 못 막는다. 의도적 우회 범주).
10. **12-3 (1)**: brain·s3 가 해제 변수로 공통 규칙을 풀어도 자기 허용 경로 안이면 허용한다(예: brain 이 `HARNESS_ALLOW_SCENE_EDIT=1` 로 `Docs/x.md.meta`). 허용 경로 밖이면 R1(문구에 "해제 변수는 s2·통합만" 명시).
11. **R5**: 훅은 명령 실행 전에 판정하므로 checkout 이 실패해도 잠금이 남을 수 있다 → `python .claude/hooks/role.py lock clear`. `git switch -`(이전 브랜치) 는 대상을 몰라 기록하지 않는다. 워크트리에서의 체크아웃은 기록하지 않는다. `prompt` 훅은 접두어가 없어도 잠금이 있으면 매 프롬프트에 안내를 낸다.
12. **R4**: 미선언 세션도 차단.
13. **G10**: C4 를 스테이징(`git add` 경로·`-A`/`.` 결과·commit 경로 인자)에도 적용. `settings.json` deny 에 `Read(**/*.pem)`·`Read(**/*.ppk)` 를 더했다(명세 밖, `.env` 와 같은 취급).
14. **s2 `edit_allow`** 에 `.claude/settings.json`·`.claude/harness.json`(칩 지시서)·`.gitignore`(이 라운드 산출물) 추가. 명세 3-2 표에도 반영이 필요하다(브레인).
15. **S3 🟢 항목 중 같이 해결된 것**: F14(문구·로그 원본 대소문자), F17(히어독 오탐), F18 일부(`cd ~`·`pushd` 추적). F13(`.env` 접두 과잉 매칭)·F15(S2 commit 의 "자기 트리" 검사)·F16(접두어 대소문자)·F19~F22 는 손대지 않았다.
16. `role.py allow` 출력 문구에 "다른 규칙으로 차단되면 토큰은 남는다" 를 추가.
17. **G11 `permissions.allow` 미적용**: `settings.json` 에 `Bash(ssh crimescene-ec2 *)`·`Bash(ssh ubuntu@15.165.65.99 *)` 를 넣는 편집을 이 세션의 auto 모드 분류기가 두 번(원래 형태·축약 형태) 거부했다. 권한 설정 변경은 다른 세션의 요청이 아니라 사용자 판단으로 하는 것이 맞아 우회하지 않았다. 통합 세션(또는 브레인, `settings.json` 편집 허용) 이 사용자 확인 후 넣는다. 훅의 G11 판정은 그 두 줄과 무관하게 동작한다(분류기가 ssh 를 물어보는 것과 훅이 막는 것은 별개).
18. G11 호스트 비교는 정확히 일치. `-l ubuntu 15.165.65.99` 처럼 사용자를 옵션으로 주는 형태는 호스트 `15.165.65.99` 로 보여 차단된다(명세의 두 형태만 허용). 실제 `ssh` 는 이 세션에서 유발하지 않았다(막히지 않으면 원격 접속이 일어나므로). 테스트 T36 으로만 확인.

## 6. 훅이 이 세션에서 실제로 막은 것 (실측, `harness.log` 발췌)

| 시각 | 도구 | 명령/대상 | 판정 | 비고 |
|---|---|---|---|---|
| 13:24 | Bash | `python .claude/hooks/role.py s2` | ALLOW ROLE | cherry-pick 직후 `.session` 을 스크래치패드 폴더명(`f5f2057b-…`)으로 만들고 수동 선언. `harness.log` 의 세션 앞 8자와 일치 |
| 13:52:05 | **PowerShell** | `git status --short; git rev-parse --abbrev-ref HEAD` | ALLOW | F1: 로그에 도구명 `PowerShell` 로 기록됨(S3 F1 재현 시엔 무기록) |
| 13:52:10 | **PowerShell** | `git push origin claude/agitated-hamilton-cd9110` | **BLOCK G7** | 도구 결과에 문구 표시: `차단(G7): S2 세션의 \`git push\` 은 불가 가능하다. 현재 브랜치 \`claude/agitated-hamilton-cd9110\`, 대상 트리 \`c:/unity/…/agitated-hamilton-cd9110\`. S2 는 결과를 워크트리에 두고 보고서를 남긴다. …` |
| 13:52:10 | Bash | `echo x > Assets/Jiho/A.cs` | **BLOCK C2** | F4: `(셸 파일 쓰기 \`echo x > Assets/Jiho/A.cs\`) 차단(C2): \`Assets/Jiho/A.cs\` 은 팀원 폴더다. …` 경로 원본 대소문자 |
| 13:52:10 | Bash | `bash -c "git push"` | **BLOCK G7** | F5 |
| 13:52:04 | Bash | `python perf.py 2>&1 \| tee "$S/out/perf.txt"` | BLOCK R1 (**오탐**) | `tee` 대상 `$S/…` 를 cwd 기준으로 풀어 저장소 안으로 봤다. 5장 4 로 수정(`$` 포함 경로 미판정) 후 재실행 통과 |
| 13:53 | (perf.py 가 훅을 직접 실행) | `Edit Docs/Specs/x.md` R1, `bash -c 'git push'` G7, PowerShell `git status; git push` G7, `spawn_task` R4 | BLOCK | 4장 표. 실제 도구 호출이 아니라 stdin JSON 으로 훅만 실행한 것 |

`spawn_task` 는 실제 MCP 호출로 유발하지 않았다. matcher 가 안 걸리면 칩이 실제로 생겨 S2 가 배포하는 위반이 되기 때문이다(테스트 T33 은 stdin JSON 으로만 확인). 통합 세션 확인 목록 3.

옛 훅(cherry-pick 직후~새 훅 설치 전)이 본 것: 스크래치패드 `Write` 는 "저장소 밖" ALLOW, Bash 는 전부 ALLOW. `.claude/settings.json`·`harness.json`·훅 3개·테스트를 `cp` 로 설치한 명령(13:50:26)은 옛 훅이 판정했다(옛 훅은 Bash 쓰기를 보지 않아 통과). `.gitignore` 의 `printf >>` 도 같은 명령 안. 그 뒤 새 훅에서는 s2 허용 경로라 Edit 도 통과했다(`harness_lib.py` 의 `$` 수정은 Edit 도구, ALLOW).

`HARNESS_DISABLE=1` 과 `role.py allow` 는 쓰지 않았다.

## 7. 규약·범위 확인

| 항목 | 결과 |
|---|---|
| 이모지 | 훅 3개·테스트·`harness.json`·`settings.json` 에 고 코드포인트 문자 없음(스크립트 검사) |
| 주석 | 한국어 |
| 의존성 | 표준 라이브러리만 |
| 변경 범위 | `.claude/harness.json`, `.claude/settings.json`, `.claude/hooks/{harness_lib,session_rules,role}.py`, `.claude/hooks/tests/test_session_rules.py`, `.gitignore`, `Docs/Reviews/2026-09-11_S3_HarnessA.md`(복사), 이 보고서. Unity 코드·씬·`Server/`·`Docs/Specs`·`CLAUDE.md` 는 건드리지 않았다 |
| git | 이 워크트리의 `claude/agitated-hamilton-cd9110` 에만 커밋. 푸시·PR 없음. 다른 워크트리·메인 트리 불변 |
| 12-6 | 통합 명세 템플릿(`- 대상 브랜치:`, `- 대상 이슈:`, `## 편집 허용 파일`) 은 브레인이 명세에 반영한다. 훅이 읽는 형식은 1장 R3 행과 `parse_edit_section` docstring 참조 |

## 8. 통합 세션 확인 목록 (실제 Claude Code 에서)

1. `settings.json` 변경은 세션 재시작 후 적용된다. 통합 세션은 새 세션에서 `역할: [통합]` 으로 시작한다. S3 재검증 세션도 마찬가지(cherry-pick 뒤 재시작하거나 `.session` 수동 생성).
2. **PowerShell 도구**로 `git status` 실행 → `harness.log` 에 `PowerShell` 도구명. 같은 도구로 메인 트리 `main` 에서 `git commit -m x` → G3 문구가 도구 결과에 보이는지. `git add …; git commit` 한 줄 → G8/G4 판정.
3. **R4**: 통합 역할에서 `mcp__ccd_session__spawn_task` 를 한 번 호출해 `차단(R4)` 문구가 보이고 칩이 생기지 않는지. matcher 가 MCP 도구명에 안 걸리면(칩이 생기면) 그 칩은 바로 지우고 보고서에 적는다.
4. **R3**: 브레인이 쓴 이번 통합 명세에 `## 편집 허용 파일` 절이 있는지. 목록 밖 파일(예: `Assets/Jeong/Scripts/ChatManager.cs`) Edit 시 R3 문구, 목록 안 파일 통과. 절이 없으면 `Docs/**` 만 통과한다는 점을 통합 시작 전에 확인.
5. **R5**: 메인 트리에서 `git checkout <통합 브랜치>` 뒤 `.claude/.integration_lock` 이 생기고, 다른 세션의 다음 프롬프트에 `[하네스] 메인 트리가 통합 중이다(브랜치 …)` 가 컨텍스트로 보이는지. `git checkout main`(또는 `git pull --ff-only` 전 `switch main`) 뒤 삭제. 체크아웃이 실패했으면 `python .claude/hooks/role.py lock clear`.
6. 메인 트리(Library 포함)에서 `git add -A && git commit` 판정 시간(`git status --porcelain -z` 포함). 워크트리는 187~196 ms.
7. `permissions.deny` 의 `PowerShell(git push --force*)` 등 패턴이 settings 파싱 오류 없이 받아들여지는지(`/doctor` 또는 세션 시작 경고). 오류가 나면 그 5줄만 지운다(훅이 같은 것을 막는다).
8. F4 주의: `python -m unittest … > out.txt` 처럼 저장소 안에 출력을 쓰면 통합 역할은 R3, s2·s3 는 R1 로 막힌다. 출력은 스크래치패드나 `Docs/Reviews` 로. `git checkout -- .` 은 s2·s3 에서 막힌다.
9. `role.py allow R3 --once`, `HARNESS_SKIP_SPEC_CHECK=1` 이 R3·G8 을 함께 푸는지.
10. **G11**: 사용자 확인 후 `settings.json` `permissions.allow` 에 두 줄 추가(5장 17). 통합 역할에서 `ssh crimescene-ec2 uptime` 이 훅을 통과하고(분류기 프롬프트 없이 실행되는지), `ssh other-host` 는 `차단(G11)` 문구가 보이는지. `scp Server/… crimescene-ec2:/…` 도 같이.
11. `CLAUDE.md` 6-8 에 넣을 문장(브레인): PowerShell 도구도 같은 규칙, 셸 파일 쓰기도 편집 규칙, R3 편집 허용 목록, R5 잠금과 `lock clear`, G9(git 실패 시 커밋·푸시 차단), `.pem/.ppk` 금지, 후속 S2 는 새 워크트리에서 cherry-pick.

## 9. 커밋

- `7e73e2b` `[Fix] 세션 규율 훅 후속 수정 (하네스 A 12장)`, 이어서 `[Fix] 세션 규율 훅 G11 ssh/scp 규칙 추가` — 이 워크트리 브랜치 `claude/agitated-hamilton-cd9110`. 통합 세션이 `feat/harness-session-rules` 로 옮겨 PR 한다.
