# S2 구현 보고: `task_guard.py`·`git_guard.py` 보강 (UNITY-216)

- 작성: `[S2 TaskGuardHardening]`, 2026-09-17. 워크트리 `.claude/worktrees/practical-shamir-d819a6`, 브랜치 `claude/practical-shamir-d819a6`
- 명세: origin/main(`6cf64f0`) 의 `Docs/Specs/Task_Guard_Hardening.md`. 근거: `Docs/Reviews/2026-09-17_S3_TaskGuard.md` F1~F6, `Docs/Specs/Task_Guard.md` 12장, 설계 `Docs/Harness/Harness_Thin.md` 8장
- 시작: `python C:/Users/User/.claude/hooks/task_guard.py start UNITY-216 --role S2` → `ALLOW UNITY-216 RUNNING (worktree C:/Unity/Workspace/CrimeScene/.claude/worktrees/practical-shamir-d819a6)`
- 고친 파일 넷(전부 `~/.claude/hooks/` 아래, 저장소 밖): `task_guard.py`, `git_guard.py`, `tests/test_task_guard.py`, `tests/test_git_guard.py`. 저장소에서 바뀐 것은 이 보고서 하나다. 설정·`guard.json`·`.gitignore`·코드·씬은 건드리지 않았다
- 동작 규칙(전이 표·의존 조건·출력 첫 줄 네 단어)은 바꾸지 않았다. 기존 27건은 그대로 통과한다

## 0. 설치 상태 — 먼저 읽을 것

훅은 모든 세션에서 실시간으로 돌기 때문에 스크래치패드 사본(`<S>/work/`)에서 구현·테스트한 뒤 홈에 복사하려 했다. **복사 단계에서 Claude Code 분류기가 `[Self-Modification]` 으로 막았다.** 칩 지시("분류기가 홈 파일 쓰기를 막으면 우회하지 말고 파일 전문을 사용자에게 넘긴다")대로 다른 도구로 다시 시도하지 않았고, 파일 넷을 사용자에게 넘겼다. 설치는 사용자가 했고, 설치 뒤 확인은 8장에 있다.

바꾸기 전 지문(sha256 앞 12자)은 S3 가 남긴 것과 넷 다 같았다: `git_guard.py 13256b6dfed9`(명세 2장의 확인 항목), `task_guard.py 41e511e70b05`, `test_task_guard.py b5fa851269c1`, `test_git_guard.py 58fe2ed45876`.

설치할 파일의 지문 — S3 는 홈의 파일이 이것과 같은지부터 본다:

| 파일 | 줄 | sha256 앞 12자 |
|---|---|---|
| `task_guard.py` | 453 (379 에서) | `ece92b668cf7` |
| `git_guard.py` | 187 (158 에서) | `2f660c988838` |
| `tests/test_task_guard.py` | 524 (356 에서) | `93447aecb1af` |
| `tests/test_git_guard.py` | 120 (95 에서) | `3cde187f1e1e` |

## 1. 결함별 고친 곳 (줄 번호는 새 `task_guard.py`)

| # | 결함 | 고친 곳 | 내용 |
|---|---|---|---|
| H1 | F1 동시 쓰기 손상 | `save_state()` `:156-172`, `import time` `:19` | 임시 파일 이름을 `task_state.json.<pid>.tmp` 로. `os.replace` 가 `PermissionError`(WinError 32·5, Errno 13 은 모두 이 예외다)면 0.05·0.10·0.15초 쉬고 **3회까지 재시도**. 네 번째도 실패하면 자기 임시 파일을 지우고 예외를 그대로 올린다(CLI exit 1 — 전과 같은 시끄러운 실패). 잠금 파일·데몬 없음 |
| H2 | F1·F5 깨진 상태 파일 | `CorruptState` `:136-140`, `load_state()` `:143-153`, `cli()` `:398-403` | JSON 파싱 실패(`ValueError` — `JSONDecodeError`·`UnicodeDecodeError`)나 객체가 아닌 JSON 이면 `CorruptState`. CLI(`status`·`start`·`set`·`reset` 전부)는 아래 세 줄과 exit 2. 훅(`--notice`·G-task)은 기존 예외 경로로 통과하며 stderr 에 `[task] 훅 오류(통과): state file is corrupt: <경로>`. **파일은 읽기만 한다 — 지우거나 덮는 코드가 없다.** `guard.json` 없는 저장소에서는 상태 파일을 아예 읽지 않으므로 전과 같이 조용하다 |
| H3 | F2 파서 | `front_matter(path, unparsed=None)` `:81-106`, `load_specs()` `:109-129`, `cmd_status()` `:247·253·267`, `notice()` `:334-345` | front matter 안에서 `---`·목록 항목·키 어느 것에도 안 걸린 **비어 있지 않은 줄**의 번호를 모은다. 닫는 `---` 를 만났을 때만 넘긴다(front matter 가 아닌 파일은 경고하지 않는다). `status` 사람용 출력의 **맨 끝**, `status --json` 의 `warnings` 키, `--notice` 에 낸다. 파싱 결과(`fm`)와 판정은 한 글자도 바뀌지 않는다 |
| H4 | F3 명령 형태 | `GH_MERGE`·`GH_HINT`·`TOKEN`·`VALUE_FLAGS` `:25-30`, `merge_target()` `:348-367`, `pre_tool_use()` `:370-391`, `main()` `:441`. `git_guard.py` 는 3장 | 아래 1-1 |
| H5 | F4 소문자 id | `pre_tool_use()` `:385-386` | 제목+브랜치 문자열을 `.upper()` 한 뒤 `[A-Z]+-\d+` 를 찾는다(`feat/unity-220` → `UNITY-220`). 명세에 그 id 가 있을 때만 검사하는 조건은 그대로다 |
| H6 | F6 docstring | `tests/test_task_guard.py:2-3`, `tests/test_git_guard.py:2-3` | "20건" → 실제 구성(30건 = 8장 21 + 파서 1 + 보강 8). `test_git_guard.py` 는 5 + 1 |

H2 의 CLI 출력 원문(`status`, 상태 파일 내용이 `[]` 일 때):

```
DENY
state file is corrupt: C:/…/repo/.git/task_state.json
Nothing was changed. Delete that file, then rebuild each task's state from the reports in Docs/Reviews (start / set, each by its own role).
exit=2
```

H3 의 출력 원문(명세 `W-2.md` 5행이 `  -W-1`, `W-3.md` 4행이 `  depends_on: [W-1]`):

```
$ task_guard.py status
TASKS (Docs/Specs, state: …/.git/task_state.json)
  W-1  READY
  W-2  READY
  W-3  READY
RUNNABLE NOW: W-1, W-2, W-3
PARALLEL OK : W-1, W-2, W-3   (서로 depends_on 없음)
WAITING     : -
WARN W-2.md:5 unparsed front matter line
WARN W-3.md:4 unparsed front matter line

$ task_guard.py --notice            (저장된 상태가 없어도 경고는 낸다)
[task] WARN W-2.md:5 unparsed front matter line
[task] WARN W-3.md:4 unparsed front matter line
```

### 1-1. H4 — 두 훅이 같은 매칭을 쓴다

두 파일에 같은 상수 셋과 같은 함수 `merge_target(sub)` 를 넣었다(파일을 나눈 설계 8-5 를 지키려고 공유 모듈을 만들지 않았다 — 한쪽이 고장 나도 다른 쪽이 산다).

- `GH_MERGE`: `SPLIT`·`LEAD` 를 거친 조각의 **맨 앞**이 ① `gh`/`gh.exe`(대소문자 무시) ② 경로가 붙은 것(`C:/tools/gh.exe`) ③ 큰따옴표·작은따옴표로 감싼 전체 경로 ④ 그 앞의 PowerShell 호출 연산자 `& ` 중 하나이고, 이어서 `pr merge` 와 공백 또는 끝이 온다. `gh pr merged`, `ghx pr merge`, `echo gh pr merge` 는 맞지 않는다.
- `merge_target()`: 나머지를 따옴표를 아는 토큰으로 나눠 **플래그가 아닌 첫 토큰**을 PR 지정자로 본다. 값을 받는 플래그(`-b/--body`, `-F/--body-file`, `-t/--subject`, `-A/--author-email`, `--match-head-commit`, `-R/--repo`)의 값과 리다이렉트(`2>&1`)는 건너뛴다. 지정자가 없으면 `""`.
- 지정자가 `""` 면 `gh pr view --json …` 을 **인자 없이** 부른다(현재 브랜치의 PR). 브랜치에 PR 이 없으면 `gh` 가 exit 1 → 전과 같이 통과. 실물 확인: 이 워크트리에서 `gh pr view --json title,headRefName,number` → `no pull requests found for branch "claude/practical-shamir-d819a6"`, exit 1. `gh pr view 118 --json title,headRefName,number` 와 `…files,headRefName,number` 는 정상 응답.
- `--json` 필드에 `number` 를 더했다. 번호를 생략한 명령에서도 차단 문장에 PR 번호가 나오게 하려는 것이다(`차단(G-task): PR 42 는 …`, `차단(G-merge): PR 42 은 … (\`gh pr merge 42 --merge --delete-branch --admin\`)`).
- `-R/--repo` 가 있으면 `gh pr view` 에도 그대로 넘긴다. 전에는 cwd 저장소의 같은 번호 PR 을 봤다.
- `task_guard.py` 의 `main()` 앞단 거름(`re.search(r"gh\s+pr\s+merge", cmd)`)도 `GH_HINT` 로 넓혔다. 안 넓히면 `gh.exe pr merge`·`gh.exe" pr merge` 가 `pre_tool_use()` 에 닿기 전에 걸러진다.
- **계속 범위 밖**: `sh -c "…"`, 괄호 감싸기(설계 5장). 테스트가 이 둘이 통과함을 단언해 경계를 기록한다.

## 2. H1 수치

재현 방법은 S3 보고 5장과 같다: 임시 저장소 + 워크트리에서 독립 작업 16개에 `start` 를 동시에(`Popen` 16개를 띄운 뒤 회수) × 라운드, 라운드마다 상태 파일을 지우고 시작. 세는 것: **손상**(라운드 뒤 파일이 JSON 객체로 안 읽힘), **오류**(exit 0·`ALLOW` 가 아닌 프로세스), **조용한 유실**(`ALLOW` 를 출력했는데 파일에 그 id 가 없음), 남은 임시 파일. Windows 11, Python 3.12, 같은 PC 에서 연달아 돌렸다.

| 실험 | 대상 | 프로세스 | ALLOW | 오류(exit 1) | 조용한 유실 | 손상 | 남은 `.tmp` |
|---|---|---|---|---|---|---|---|
| 16 동시 × 6 (1회차) | 원본 | 96 | 89 | 7 | 1 | 0 | 0 |
| 16 동시 × 6 (2회차) | 원본 | 96 | 92 | 4 | 6 | 0 | 0 |
| 16 동시 × 6 (3회차) | 원본 | 96 | 87 | 9 | 3 | 0 | 0 |
| **16 동시 × 40** | **원본** | 640 | 611 | **29** | 32 | **1** | 0 |
| 16 동시 × 6 (1회차) | 보강 | 96 | 96 | 0 | 4 | 0 | 0 |
| 16 동시 × 6 (2회차) | 보강 | 96 | 96 | 0 | 7 | 0 | 0 |
| 16 동시 × 6 (3회차) | 보강 | 96 | 96 | 0 | 17 | 0 | 0 |
| 16 동시 × 6 (테스트 `test_h1`, 5장 원문) | 보강 | 96 | 96 | 0 | 14 | 0 | 0 |
| **16 동시 × 40** | **보강** | 640 | 640 | **0** | 67 | **0** | 0 |
| 2 동시 × 60 | 원본 | 120 | 120 | 0 | 0 | 0 | 0 |
| 2 동시 × 60 | 보강 | 120 | 120 | 0 | 0 | 0 | 0 |

- **손상: 보강본 928 프로세스(16 동시 58 라운드)에서 0.** 원본은 6 라운드 세 번으로는 재현되지 않아 40 라운드로 늘렸고 거기서 1건이 나왔다 — S3 가 본 것과 같은 모양이다(`Extra data: line 146 column 2`, 그 라운드의 뒤따르는 6개 프로세스가 같은 문장으로 exit 1).
- **오류: 원본 640 중 29(WinError 32 16건, Errno 13 6건, WinError 5 1건, 손상 뒤 파싱 실패 6건) → 보강본 0.** 재시도가 세 번 다 실패한 경우는 한 번도 없었다.
- **조용한 유실은 줄지 않았고 오히려 늘었다(640 중 32 → 67).** 전에는 `PermissionError` 로 죽던 쓰기가 이제 성공해서, 자기가 읽은 옛 상태로 남의 항목을 덮기 때문이다. 읽기-고치기-쓰기 사이에 잠금이 없는 한 없앨 수 없고, 명세 H1 이 "설계가 받아들인 한계"로 적은 그것이다. 드러나는 방식은 S3 5장 (b) 그대로다 — 세션은 RUNNING 이라 믿지만 보드는 READY 이고, 다음 `set IMPLEMENTED` 가 `still READY` 로 거부된다. 2 동시에서는 0 이다. 테스트는 이 수치를 세서 출력만 하고 단언하지 않는다.

## 3. `git_guard.py` 변경 diff 전문

G-main(`check_git`)·N-tree(`notice`)·`load_guard`·`main` 은 한 글자도 바뀌지 않았다. 바뀐 것은 상수 셋 추가, `merge_target()` 추가, `check_merge()` 의 매칭 네 줄과 번호 보충 한 줄이다. 차단 문장·`merge_deny` 비교는 그대로다.

```diff
diff --git a/git_guard.py b/git_guard.py
index 635edd3..00a9041 100644
--- a/git_guard.py
+++ b/git_guard.py
@@ -22,6 +22,11 @@ TIMEOUT = 5
 SPLIT = re.compile(r"\s*(?:&&|\|\||;|\|&|\||\r?\n)\s*")
 # 앞에 붙는 환경변수 대입·단순 래퍼는 벗겨서 본다
 LEAD = re.compile(r"^(?:[A-Za-z_][A-Za-z0-9_]*=\S*\s+)*(?:(?:timeout\s+\S+|time|nohup|nice|command|builtin)\s+)*")
+# gh / gh.exe / 전체 경로(따옴표 포함) / PowerShell 호출 연산자 `& "…"`. sh -c·괄호는 범위 밖 (task_guard.py 와 같은 매칭)
+GH_MERGE = re.compile(r"""^(?:&\s*)?(?:"(?:[^"]*[\\/])?gh(?:\.exe)?"|'(?:[^']*[\\/])?gh(?:\.exe)?'|(?:[^\s"']*[\\/])?gh(?:\.exe)?)"""
+                      r"""\s+pr\s+merge(?=\s|$)(.*)$""", re.I)
+TOKEN = re.compile(r"""[^\s"']*"[^"]*"|[^\s"']*'[^']*'|\S+""")
+VALUE_FLAGS = ("-b", "--body", "-F", "--body-file", "-t", "--subject", "-A", "--author-email", "--match-head-commit", "-R", "--repo")
 
 
 def sh(args, cwd=None):
@@ -87,18 +92,42 @@ def check_git(sub, cfg, cwd):
         block("차단(G-main): `{0}` 브랜치로 직접 푸시하지 않는다 (`git push{1}`). 작업 브랜치로 푸시하고 PR 을 올린다.".format(main, rest))
 
 
-def check_merge(sub, cfg, cwd):
-    m = re.match(r"^gh\s+pr\s+merge\s+(\S+)", sub)
+def merge_target(sub):
+    """`gh pr merge …` 이면 (PR 지정자 — 생략이면 "", gh pr view 에 그대로 넘길 -R 인자). 아니면 None.
+    지정자는 플래그 뒤에 와도 된다. 값을 받는 플래그의 값과 리다이렉트(2>&1)는 지정자로 보지 않는다."""
+    m = GH_MERGE.match(sub)
     if not m:
+        return None
+    toks = [t.strip("\"'") for t in TOKEN.findall(m.group(1))]
+    target, repo, skip = "", [], False
+    for i, t in enumerate(toks):
+        if skip:
+            skip = False
+        elif t in VALUE_FLAGS:
+            skip = True
+            if t in ("-R", "--repo") and i + 1 < len(toks):
+                repo = ["-R", toks[i + 1]]
+        elif t.startswith("--repo="):
+            repo = ["-R", t.split("=", 1)[1]]
+        elif not target and not t.startswith("-") and not re.match(r"^\d*[<>]", t):
+            target = t
+    return target, repo
+
+
+def check_merge(sub, cfg, cwd):
+    found = merge_target(sub)
+    if found is None:
         return
     deny = [str(d).lstrip("/") for d in (cfg.get("merge_deny") or [])]
     if not deny:
         return
-    target = m.group(1)
-    code, out = sh(["gh", "pr", "view", target, "--json", "files,headRefName"], cwd)
+    target, repo = found
+    # 번호가 없으면 gh pr view 에도 인자 없이 물어본다(현재 브랜치의 PR)
+    code, out = sh(["gh", "pr", "view"] + ([target] if target else []) + ["--json", "files,headRefName,number"] + repo, cwd)
     if code != 0 or not out:
         return  # gh 실패는 열어 준다
     data = json.loads(out)
+    target = target or str(data.get("number") or "")
     files = [f.get("path", "") for f in (data.get("files") or [])]
     hit = sorted({f for f in files for d in deny if f == d.rstrip("/") or f.startswith(d)})
     if hit:
```

## 4. 새 테스트 (9건) — 무엇을 단언하나

| 테스트 | 단언 |
|---|---|
| `Concurrency.test_h1_concurrent_start_never_corrupts` | 실물 CLI 를 subprocess 로 16 동시 × 6 라운드. **손상 0**, 남은 `task_state.json.*` 없음, 끝난 뒤 `status` exit 0. ALLOW·오류·유실 건수는 한 줄로 출력 |
| `Hardening.test_h2_broken_json_state_file` / `…_non_object_json_state_file` | 잘린 JSON / `[]`. `status`·`start`·`set`·`reset --role brain` 모두 exit 2, 앞 두 줄이 `DENY` / `state file is corrupt: <경로>`, 복구 안내 포함. `status --json` 은 `{"error": "DENY\nstate file is corrupt: …"}` exit 2. `--notice`·G-task 는 exit 0·stdout 없음·stderr 에 같은 경로. **그 뒤 파일 내용이 그대로**. 파일을 지우면 `start` 가 다시 된다 |
| `ParserWarnings.test_h3_hyphen_without_space` | `  -W-1`: 상태는 여전히 READY(판정 불변), `status` 끝 두 줄에 `WARN W-2.md:5 …`, `--json` 의 `warnings` 가 정확히 두 줄 |
| `ParserWarnings.test_h3_indented_key` | `  depends_on: [W-1]`: READY, `status` **마지막 줄**이 `WARN W-3.md:4 …` 이고 그 앞이 `WAITING     :` 줄. 저장 상태가 없을 때 `--notice` 가 경고 두 줄만, 상태가 생기면 보드 한 줄 + 경고 두 줄 |
| `CleanSpecsNoWarnings.test_h3_grammar_inside_is_silent` | 문법 안 입력(공백·탭 들여쓴 항목, 따옴표, 빈 줄)은 `WARN` 없음, stderr 없음, `--notice` 는 `(0, "", "")` |
| `Hardening.test_h4_merge_command_forms` | S3 4-2 표의 **앞 일곱 형태 × (Bash, PowerShell)** 가 exit 2, `gh pr view` 가 받은 지정자가 기대와 같음(번호 생략이면 인자 없음), 차단 문장 전문 일치. 추가 형태 넷(Git Bash 식 따옴표 경로, 따옴표 없는 경로+플래그 선행, `--body '…' -R o/r 42 2>&1`, `--merge 2>&1`) 차단. `sh -c`·괄호·`gh pr merged`·`ghx …`·`echo gh …`·`gh pr view` 는 통과. VERIFIED 뒤에는 일곱 형태 모두 `(0, "", "")` |
| `Hardening.test_h5_lowercase_id_in_branch` | 제목에 id 없음 + 브랜치 `feat/unity-220` → `UNITY-220` IMPLEMENTED 로 차단, 문장 전문 일치 |
| `GitGuardRegression.test_6_merge_command_forms` | 같은 일곱 형태에서 G-merge 가 차단, 문장에 `PR 42` 와 안내 명령, `gh pr view` 지정자 일치. 같은 형태라도 금지 경로가 없으면 통과. `sh -c`·괄호·`gh pr view`·`echo …` 는 `gh` 를 부르지도 않음 |

기존 테스트는 고치지 않았다. `test_git_guard.py` 의 `hook()` 도우미에 `gh pr view` 지정자 기록(`self.seen`)과 응답의 `number` 만 더했다.

## 5. 테스트 결과 원문

`python -m unittest discover -s <S>/work/tests -v` — **스크래치패드 사본**에서 돌린 것이다(0장). 홈에 설치한 뒤 같은 명령을 홈 경로로 돌린 결과는 8장.

```
test_1_commit_on_main_blocked (test_git_guard.GitGuardRegression.test_1_commit_on_main_blocked) ... ok
test_2_push_to_main_blocked (test_git_guard.GitGuardRegression.test_2_push_to_main_blocked) ... ok
test_3_worktree_branch_passes (test_git_guard.GitGuardRegression.test_3_worktree_branch_passes) ... ok
test_4_merge_with_denied_path_blocked (test_git_guard.GitGuardRegression.test_4_merge_with_denied_path_blocked) ... ok
test_5_docs_pr_passes (test_git_guard.GitGuardRegression.test_5_docs_pr_passes) ... ok
test_6_merge_command_forms (test_git_guard.GitGuardRegression.test_6_merge_command_forms) ... ok
test_h3_grammar_inside_is_silent (test_task_guard.CleanSpecsNoWarnings.test_h3_grammar_inside_is_silent) ... ok
test_h1_concurrent_start_never_corrupts (test_task_guard.Concurrency.test_h1_concurrent_start_never_corrupts) ... H1: rounds=6 procs=96 ALLOW=96 error_exit=0 silent_loss=14 corrupt=0 ... ok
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
Ran 36 tests in 25.758s

OK
```

기존 27건(`test_git_guard` 1~5, `test_task_guard` 01~21 + 파서)이 그대로 통과하고 새 9건이 더해져 36건이다.

## 6. 설계·명세와 다르게 한 곳

1. **설치를 직접 못 했다**(0장). 구현·테스트는 사본에서 했다.
2. **`status --json` 의 H2 출력.** 명세는 "CLI 는 첫 줄 `DENY`" 다. `--json` 에서는 순환·중복의 선례(`{"error": "DEPENDENCY_CYCLE\n…"}`)를 따라 `{"error": "DENY\nstate file is corrupt: …"}` 로 감쌌다(exit 2 는 같다). 그 외 CLI 는 명세 그대로 첫 줄 `DENY`.
3. **`--notice` 의 경고 줄에는 `[task] ` 접두어가 붙는다**(`[task] WARN <파일>:<줄> unparsed front matter line`). 프롬프트에 붙는 줄은 어느 훅이 냈는지 보여야 해서 기존 보드 줄과 맞췄다. `status` 에서는 명세 문자열 그대로다. 또 저장된 상태가 없으면 `--notice` 는 원래 아무것도 안 냈는데, 경고가 있으면 경고 줄만 낸다.
4. **경고는 순환·중복 오류 출력 뒤에도 붙는다**(사람용 `status`·`--notice`). 들여쓴 키가 순환을 가리는 경우를 생각해서다. 첫 줄은 그대로라 기존 테스트 4 는 영향 없다.
5. **`<파일>` 은 명세 폴더 안의 파일 이름**(`W-2.md`)이다. 중복 id 문장이 쓰는 표기와 같다.
6. **`status --json` 에 `warnings` 키를 더했다.** 기존 키는 그대로다.
7. **명세가 말하지 않은 H4 의 곁가지 둘**: `-R/--repo` 를 `gh pr view` 에 넘기는 것, `--json` 에 `number` 를 더한 것(1-1). 둘 다 "번호가 플래그 뒤"·"번호 생략"을 제대로 하려면 필요했다.
8. 설계 8장과 다른 곳은 없다. 전이 표·의존 조건·출력 첫 줄 네 단어·`READY/WAITING` 미저장·워크트리 소유 검사는 손대지 않았다.

## 7. 남은 것

- 조용한 유실(2장). 잠금 없이는 남는다. 가이드 9장의 "동시에 여러 세션이 같은 순간 전이할 때만" 문장은 여전히 맞다.
- 실제 `gh` 로 새 형태가 **차단되는** 경로는 실측하지 않았다(가짜 `gh` 로만). 실측하려면 id 가 붙은 미검증 초안 PR 이 필요하고 그건 통합 세션의 일이다(UNITY-215 때 PR #142 방식). 실물로 확인한 것은 `gh pr view` 가 새 필드와 인자 없는 호출을 받는다는 것까지다.
- 작업 중 관찰 하나(결함 아님): 테스트 문자열을 Bash heredoc 으로 쓰던 명령을 **실제 G-merge 가 차단했다** — heredoc 안의 `gh pr merge 42 --merge` 줄을 명령으로 읽고 실제 PR #42(`Assets/Main/` 변경)를 본 것이다. 줄바꿈으로 나누는 `SPLIT` 의 원래 동작이고 닫히는 쪽 오탐이다. Write 도구로 바꿔서 진행했다.

## 문서 영향

- `Docs/Harness/Harness_Guide.md` 9장: ① "머지는 `gh pr merge <번호> …` 형태로만 … `gh.exe`·전체 경로·번호 생략은 G-task 와 G-merge 가 보지 못한다(보강은 UNITY-216)" → 설치 뒤에는 두 훅이 본다. 남는 한계는 `sh -c`·괄호뿐. "제목에 작업 id 를 대문자로" 도 필수가 아니게 된다(브랜치의 소문자 id 도 잡는다). ② "상태 파일이 깨지면(CLI 가 전부 exit 1)" → CLI 가 `DENY` + `state file is corrupt: <경로>` + 복구 안내를 내고 exit 2. ③ "문법 밖 입력은 의존이 조용히 사라져" → 이제 `status` 끝과 프롬프트에 `WARN <파일>:<줄> unparsed front matter line` 이 나온다(판정은 여전히 READY 이므로 눈으로 확인하는 절차는 유지).
- `Docs/Harness/Harness_Thin.md` 8-5(또는 5장 구멍 목록): G-task·G-merge 가 보는 명령 형태가 넓어졌다는 것, 8-1 에 임시 파일 이름(`task_state.json.<pid>.tmp`)과 "깨진 상태 파일은 거부하고 사람에게 넘긴다".
- `Docs/Specs/Task_Guard_Hardening.md`: 상태 줄(확정, 대기 → 구현됨)은 브레인 몫.
- 그 외 없음.

## 8. 설치와 상태 전이

**설치 완료 (2026-09-17, 사용자가 PowerShell `Copy-Item` 으로 네 파일을 복사).** 첫 커밋(`5d89294`) 시점에는 설치 대기였고, 그동안 IMPLEMENTED 로 올리지 않았다.

설치 뒤 홈 파일의 지문 — 0장 표와 넷 다 같다:

```
ece92b668cf7 *C:/Users/User/.claude/hooks/task_guard.py
2f660c988838 *C:/Users/User/.claude/hooks/git_guard.py
93447aecb1af *C:/Users/User/.claude/hooks/tests/test_task_guard.py
3cde187f1e1e *C:/Users/User/.claude/hooks/tests/test_git_guard.py
```

`python -m unittest discover -s C:/Users/User/.claude/hooks/tests -v` (홈 경로, cwd 는 스크래치패드) 원문:

```
test_1_commit_on_main_blocked (test_git_guard.GitGuardRegression.test_1_commit_on_main_blocked) ... ok
test_2_push_to_main_blocked (test_git_guard.GitGuardRegression.test_2_push_to_main_blocked) ... ok
test_3_worktree_branch_passes (test_git_guard.GitGuardRegression.test_3_worktree_branch_passes) ... ok
test_4_merge_with_denied_path_blocked (test_git_guard.GitGuardRegression.test_4_merge_with_denied_path_blocked) ... ok
test_5_docs_pr_passes (test_git_guard.GitGuardRegression.test_5_docs_pr_passes) ... ok
test_6_merge_command_forms (test_git_guard.GitGuardRegression.test_6_merge_command_forms) ... ok
test_h3_grammar_inside_is_silent (test_task_guard.CleanSpecsNoWarnings.test_h3_grammar_inside_is_silent) ... ok
test_h1_concurrent_start_never_corrupts (test_task_guard.Concurrency.test_h1_concurrent_start_never_corrupts) ... H1: rounds=6 procs=96 ALLOW=96 error_exit=0 silent_loss=14 corrupt=0 ... ok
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
Ran 36 tests in 31.653s

OK
```

실제 저장소에서 새 훅이 돈다: 설치 뒤 이 세션의 프롬프트에 `[task] RUNNING: UNITY-216(S2)` 와 N-tree 안내가 전과 같이 붙었고, `status` 는 `UNITY-215 DONE` / `UNITY-216 RUNNING` 을 `WARN` 없이 냈다(현재 명세 둘의 front matter 는 문법 안이다). 원본 넷은 `<S>/orig/` 에 있다(되돌릴 때).

브레인 세션이 "설치를 기다리지 말고 IMPLEMENTED 로 올리고 설치는 통합 단계로 옮긴다(S3 는 `<S>/work/` 사본을 0장 지문으로 검증)"는 결정을 보내왔으나, **도착했을 때는 사용자가 이미 설치를 마친 뒤였다.** 그래서 이 보고서는 사실대로 "설치 완료"로 적고 `--note` 도 칩에 적힌 그대로 쓴다. S3 는 홈 파일을 직접 본다(지문 대조 → 위 명령). 검증 전 코드가 실제 훅에 들어가 있다는 점은 브레인이 판단할 몫이다 — 되돌리려면 사용자가 `<S>/orig/` 의 넷을 같은 자리에 복사한다. 그래서 **이 세션과 스크래치패드(`work/`·`orig/`)는 통합이 끝날 때까지 닫지 않는다**(브레인 요청).

상태 전이 — 보고서 커밋(`d52edb7`) 다음에 이 워크트리에서 실행했다. 출력 원문:

```
$ python C:/Users/User/.claude/hooks/task_guard.py set UNITY-216 IMPLEMENTED --role S2 --note "Docs/Reviews/2026-09-17_S2_TaskGuardHardening.md"
ALLOW UNITY-216 IMPLEMENTED (S2)
exit=0

$ python C:/Users/User/.claude/hooks/task_guard.py status
TASKS (Docs/Specs, state: C:/Unity/Workspace/CrimeScene/.git/task_state.json)
  UNITY-215  DONE
  UNITY-216  IMPLEMENTED  (S2, 2026-09-17T17:52)
RUNNABLE NOW: -
PARALLEL OK : -
WAITING     : -
```

다음 단계는 S3 검증이다. 불채택이면 브레인이 `reset UNITY-216 --role brain`.
