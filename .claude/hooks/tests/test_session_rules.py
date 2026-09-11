# -*- coding: utf-8 -*-
"""세션 규율 훅 자동 테스트 (명세 Harness_Session_Rules.md 7장 T1~T24).

임시 폴더에 git 저장소와 워크트리(.claude/worktrees/docs-x, claude-x, feat-x)를 만들고,
훅 스크립트를 subprocess 로 stdin JSON 과 함께 실행해 exit 코드와 stderr 를 검사한다.
T22~T24 는 PATH 앞에 가짜 gh 실행 파일을 두어 `gh pr view` 응답을 흉내낸다.

실행: python -m unittest discover -s .claude/hooks/tests -v
"""
import json
import os
import shutil
import stat
import subprocess
import sys
import tempfile
import unittest

HOOKS_DIR = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
CLAUDE_DIR = os.path.dirname(HOOKS_DIR)
SESSION_RULES = os.path.join(HOOKS_DIR, "session_rules.py")
ROLE_PY = os.path.join(HOOKS_DIR, "role.py")
SID = "test-session-0001-abcdef"

sys.path.insert(0, HOOKS_DIR)
import harness_lib as lib  # noqa: E402

FAKE_GH_PY = r'''# -*- coding: utf-8 -*-
import json, sys
args = sys.argv[1:]
num = next((a for a in args if a.isdigit()), None)
prs = {
    "12": {"headRefName": "feat/x", "baseRefName": "main",
           "files": [{"path": "Assets/Jeong/Scripts/A.cs"}, {"path": "Assets/Jiho/A.cs"}]},
    "13": {"headRefName": "feat/x", "baseRefName": "main",
           "files": [{"path": "Server/index.js"}, {"path": "Docs/Specs/A.md"}]},
    "14": {"headRefName": "docs/x", "baseRefName": "main",
           "files": [{"path": "Docs/Specs/B.md"}, {"path": "CLAUDE.md"}]},
    "15": {"headRefName": "feat/y", "baseRefName": "main",
           "files": [{"path": "Docs/Specs/B.md"}]},
}
if args[:2] == ["pr", "view"] and num in prs:
    sys.stdout.write(json.dumps(prs[num]))
    sys.exit(0)
sys.stderr.write("fake gh: unsupported " + " ".join(args))
sys.exit(1)
'''


def _git(*args, cwd):
    r = subprocess.run(["git"] + list(args), cwd=cwd, capture_output=True, text=True)
    if r.returncode != 0:
        raise RuntimeError("git {0} 실패: {1}".format(" ".join(args), r.stderr))
    return r.stdout


def _touch(path, content="x\n"):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "w", encoding="utf-8") as f:
        f.write(content)


def _rmtree(path):
    def onerror(func, p, _exc):
        try:
            os.chmod(p, stat.S_IWRITE)
            func(p)
        except OSError:
            pass
    shutil.rmtree(path, onerror=onerror)


class HookTestBase(unittest.TestCase):
    """임시 저장소·워크트리·가짜 gh 를 만든다."""

    @classmethod
    def setUpClass(cls):
        cls.tmp = tempfile.mkdtemp(prefix="harness_test_")
        cls.main = os.path.join(cls.tmp, "CrimeScene")
        os.makedirs(cls.main)
        _git("init", "-q", "-b", "main", cwd=cls.main)
        _git("config", "user.email", "test@example.com", cwd=cls.main)
        _git("config", "user.name", "test", cwd=cls.main)
        _git("config", "core.autocrlf", "false", cwd=cls.main)
        for rel in ("Assets/Jeong/Scripts/A.cs", "Assets/Jiho/A.cs", "Assets/Main/Foo.cs",
                    "Server/a.js", "Docs/Specs/A.md", "Docs/Reviews/R.md", "CLAUDE.md",
                    "Packages/manifest.json", "README.md"):
            _touch(os.path.join(cls.main, rel))
        _touch(os.path.join(cls.main, ".gitignore"), ".claude/\n")
        _git("add", "-A", cwd=cls.main)
        _git("commit", "-q", "-m", "init", cwd=cls.main)
        cls.wt_docs = os.path.join(cls.main, ".claude", "worktrees", "docs-x")
        cls.wt_s2 = os.path.join(cls.main, ".claude", "worktrees", "claude-x")
        cls.wt_int = os.path.join(cls.main, ".claude", "worktrees", "feat-x")
        _git("worktree", "add", "-q", "-b", "docs/x", cls.wt_docs, cwd=cls.main)
        _git("worktree", "add", "-q", "-b", "claude/x", cls.wt_s2, cwd=cls.main)
        _git("worktree", "add", "-q", "-b", "feat/x", cls.wt_int, cwd=cls.main)
        # 저장소 기준 설정 로드(harness.json 덮어쓰기)도 거치도록 트리에 복사한다.
        shutil.copy(os.path.join(CLAUDE_DIR, "harness.json"), os.path.join(cls.main, ".claude", "harness.json"))
        cls.outside = os.path.join(cls.tmp, "scratchpad")
        os.makedirs(cls.outside)
        # 가짜 gh
        cls.fake_bin = os.path.join(cls.tmp, "fakebin")
        os.makedirs(cls.fake_bin)
        _touch(os.path.join(cls.fake_bin, "gh.py"), FAKE_GH_PY)
        _touch(os.path.join(cls.fake_bin, "gh.cmd"), '@"{0}" "%~dp0gh.py" %*\r\n'.format(sys.executable))
        sh = os.path.join(cls.fake_bin, "gh")
        _touch(sh, '#!/bin/sh\nexec "{0}" "$(dirname "$0")/gh.py" "$@"\n'.format(sys.executable))
        os.chmod(sh, 0o755)

    @classmethod
    def tearDownClass(cls):
        _rmtree(cls.tmp)

    # ---- 도우미 -----------------------------------------------------------
    def declare(self, tree, role, sid=SID):
        if role is None:
            lib.clear_role(tree)
        else:
            lib.write_role(tree, role, sid)

    def run_hook(self, payload, env=None, script=SESSION_RULES, args=()):
        full_env = dict(os.environ)
        for k in list(full_env):
            if k.startswith("HARNESS_"):
                del full_env[k]
        full_env["PYTHONIOENCODING"] = "utf-8"
        full_env["PYTHONUTF8"] = "1"
        if env:
            full_env.update(env)
        r = subprocess.run([sys.executable, script] + list(args), input=json.dumps(payload).encode("utf-8"),
                           capture_output=True, env=full_env, timeout=30)
        return r.returncode, r.stdout.decode("utf-8", "replace"), r.stderr.decode("utf-8", "replace")

    def edit(self, tree, file_path, role, env=None, tool="Edit", sid=SID):
        self.declare(tree, role, sid)
        if not os.path.isabs(file_path):
            file_path = os.path.join(tree, file_path)
        key = "notebook_path" if tool == "NotebookEdit" else "file_path"
        return self.run_hook({"session_id": SID, "cwd": tree, "hook_event_name": "PreToolUse",
                              "tool_name": tool, "tool_input": {key: file_path}}, env)

    def bash(self, tree, command, role, env=None, sid=SID):
        self.declare(tree, role, sid)
        return self.run_hook({"session_id": SID, "cwd": tree, "hook_event_name": "PreToolUse",
                              "tool_name": "Bash", "tool_input": {"command": command}}, env)

    def assertAllowed(self, result, msg=""):
        code, out, err = result
        self.assertEqual(code, 0, "허용이어야 하는데 exit {0}: {1} {2}".format(code, err, msg))

    def assertBlocked(self, result, *keywords):
        code, out, err = result
        self.assertEqual(code, 2, "차단이어야 하는데 exit {0}: stderr={1}".format(code, err))
        for kw in keywords:
            self.assertIn(kw, err, "stderr 에 '{0}' 가 없다: {1}".format(kw, err))

    def stage(self, tree, rel, content="changed\n"):
        _touch(os.path.join(tree, rel), content)
        _git("add", rel, cwd=tree)

    def unstage_all(self, tree):
        _git("reset", "-q", cwd=tree)
        _git("checkout", "-q", "--", ".", cwd=tree)
        _git("clean", "-q", "-fd", cwd=tree)


class TestEditRules(HookTestBase):
    def test_T01_brain_edit_docs_allowed(self):
        self.assertAllowed(self.edit(self.wt_docs, "Docs/Specs/A.md", "brain"))

    def test_T02_brain_edit_code_blocked(self):
        self.assertBlocked(self.edit(self.wt_docs, "Assets/Jeong/Scripts/A.cs", "brain"), "브레인")

    def test_T05_s2_edit_own_paths_allowed(self):
        self.assertAllowed(self.edit(self.wt_s2, "Assets/Jeong/A.cs", "s2"))
        self.assertAllowed(self.edit(self.wt_s2, "Server/a.js", "s2"))
        # Windows 표기(백슬래시·대소문자)도 같은 판정
        self.assertAllowed(self.edit(self.wt_s2, os.path.join(self.wt_s2, "assets\\jeong\\B.cs"), "s2"))

    def test_T06_s2_edit_team_folder_blocked(self):
        self.assertBlocked(self.edit(self.wt_s2, "Assets/Jiho/A.cs", "s2"), "C2", "팀원 폴더")

    def test_T07_s2_edit_spec_and_claude_md_blocked(self):
        self.assertBlocked(self.edit(self.wt_s2, "Docs/Specs/A.md", "s2"), "R1")
        self.assertBlocked(self.edit(self.wt_s2, "CLAUDE.md", "s2"), "R1")

    def test_T09_s3_edit(self):
        self.assertAllowed(self.edit(self.wt_int, "Docs/Reviews/R.md", "s3"))
        self.assertBlocked(self.edit(self.wt_int, "Server/a.js", "s3"), "S3")

    def test_T10_serialized_files_blocked_for_all_roles(self):
        for role in ("brain", "s2", "s3", "integration", None):
            for rel in ("Assets/Main/Main_Scene.unity", "Assets/Jeong/Prefabs/X.prefab", "Assets/Jeong/Scripts/X.cs.meta"):
                self.assertBlocked(self.edit(self.wt_int, rel, role), "C1", "manage_scene", "manage_gameobject", "manage_prefabs")
        # .asset 은 Scripts/Editor/Plugins 아래만 예외
        self.assertBlocked(self.edit(self.wt_int, "Assets/Jeong/Data/X.asset", "integration"), "C1")
        self.assertAllowed(self.edit(self.wt_int, "Assets/Jeong/Scripts/X.asset", "integration"))

    def test_T11_integration_edit(self):
        self.assertAllowed(self.edit(self.wt_int, "Assets/Main/Foo.cs", "integration"))
        self.assertBlocked(self.edit(self.wt_int, "CLAUDE.md", "integration"), "R1", "브레인")

    def test_T16_undeclared_edit_blocked_with_hint(self):
        self.assertBlocked(self.edit(self.wt_int, "Docs/Reviews/R.md", None), "R0", "role.py", "역할: [브레인]")

    def test_T18_session_mismatch_treated_as_undeclared(self):
        lib.write_role(self.wt_int, "integration", "other-session-id")
        r = self.run_hook({"session_id": SID, "cwd": self.wt_int, "tool_name": "Edit",
                           "tool_input": {"file_path": os.path.join(self.wt_int, "Assets/Main/Foo.cs")}})
        self.assertBlocked(r, "R0")

    def test_T19_outside_repo_allowed(self):
        self.assertAllowed(self.edit(self.wt_int, os.path.join(self.outside, "notes.md"), None))
        self.assertAllowed(self.edit(self.wt_int, os.path.join(self.outside, "scene.unity"), "s3"))

    def test_T20_disable_switch(self):
        env = {"HARNESS_DISABLE": "1"}
        self.assertAllowed(self.edit(self.wt_docs, "Assets/Jeong/Scripts/A.cs", "brain", env))
        self.assertAllowed(self.bash(self.main, "git commit -m x", "integration", env))

    def test_common_blocks_C3_C4_and_overrides(self):
        self.assertBlocked(self.edit(self.wt_int, "Packages/manifest.json", "integration"), "C3")
        # 해제 변수로 공통 규칙을 풀면 역할별 경로 검사(R1)도 건너뛴다. 미선언(R0)은 그대로 차단
        self.assertAllowed(self.edit(self.wt_int, "Packages/manifest.json", "integration", {"HARNESS_ALLOW_PROJECT_CONFIG": "1"}))
        self.assertBlocked(self.edit(self.wt_int, "Packages/manifest.json", None, {"HARNESS_ALLOW_PROJECT_CONFIG": "1"}), "R0")
        self.assertBlocked(self.edit(self.wt_int, "Server/.env", "integration"), "C4")
        self.assertAllowed(self.edit(self.wt_s2, "Assets/Jiho/A.cs", "s2", {"HARNESS_ALLOW_TEAM_PATHS": "1"}))
        # 1회용 토큰: 첫 호출 허용, 두 번째 차단
        lib.add_override(self.wt_s2, "HARNESS_ALLOW_TEAM_PATHS")
        self.assertAllowed(self.edit(self.wt_s2, "Assets/Jiho/A.cs", "s2"))
        self.assertBlocked(self.edit(self.wt_s2, "Assets/Jiho/A.cs", "s2"), "C2")

    def test_notebook_and_write_tools(self):
        self.assertBlocked(self.edit(self.wt_docs, "Assets/Jeong/n.ipynb", "brain", tool="NotebookEdit"), "R1")
        self.assertAllowed(self.edit(self.wt_docs, "Docs/Reviews/new.md", "brain", tool="Write"))

    def test_s2_cannot_edit_main_tree_from_worktree(self):
        self.assertBlocked(self.edit(self.wt_s2, os.path.join(self.main, "Assets/Jeong/Scripts/A.cs"), "s2"), "R2")

    def test_unrelated_tool_ignored(self):
        r = self.run_hook({"session_id": SID, "cwd": self.wt_int, "tool_name": "Read",
                           "tool_input": {"file_path": os.path.join(self.wt_int, "CLAUDE.md")}})
        self.assertAllowed(r)


class TestGitRules(HookTestBase):
    def setUp(self):
        for t in (self.main, self.wt_docs, self.wt_s2, self.wt_int):
            self.unstage_all(t)

    def test_T03_brain_commit_in_docs_worktree_allowed(self):
        self.stage(self.wt_docs, "Docs/Specs/A.md")
        self.assertAllowed(self.bash(self.wt_docs, "git commit -m x", "brain"))

    def test_T04_brain_commit_in_main_tree_blocked(self):
        _git("switch", "-q", "-c", "docs/main-side", cwd=self.main)
        try:
            self.assertBlocked(self.bash(self.main, "git commit -m x", "brain"), "G7", "브레인")
        finally:
            _git("switch", "-q", "main", cwd=self.main)
            _git("branch", "-q", "-D", "docs/main-side", cwd=self.main)

    def test_T08_s2_push_and_pr_blocked_commit_allowed(self):
        self.assertBlocked(self.bash(self.wt_s2, "git push -u origin claude/x", "s2"), "G7", "S2")
        self.assertBlocked(self.bash(self.wt_s2, "gh pr create --base main --title t", "s2"), "G7")
        self.assertBlocked(self.bash(self.wt_s2, "gh pr merge 13 --merge", "s2"), "G7")
        self.stage(self.wt_s2, "Assets/Jeong/Scripts/A.cs")
        self.assertAllowed(self.bash(self.wt_s2, 'git commit -m "[Feat] wip"', "s2"))

    def test_T12_add_project_config_blocked(self):
        self.assertBlocked(self.bash(self.wt_int, "git add Packages/manifest.json", "integration"), "G4", "Packages")
        self.assertBlocked(self.bash(self.wt_int, "git add Assets/Jiho/A.cs", "integration"), "G4", "팀원")
        self.assertAllowed(self.bash(self.wt_int, "git add Assets/Jeong/Scripts/A.cs", "integration"))
        # 스테이징 상태로 커밋 시도해도 G4
        self.stage(self.wt_int, "Packages/manifest.json")
        self.assertBlocked(self.bash(self.wt_int, "git commit -m x", "integration"), "G4")

    def test_T13_integration_spec_check(self):
        self.stage(self.wt_int, "Assets/Jeong/Scripts/A.cs")
        self.assertBlocked(self.bash(self.wt_int, "git commit -m x", "integration"), "G8", "통합 명세")
        spec = os.path.join(self.wt_int, "Docs/Specs/Integration_2026-09-11_Test.md")
        _touch(spec, "# 통합 명세\n\n- 대상 브랜치: feat/y\n- 작성: 브레인\n")
        self.assertBlocked(self.bash(self.wt_int, "git commit -m x", "integration"), "G8", "feat/y")
        _touch(spec, "# 통합 명세\n\n- 대상 브랜치: feat/x\n- 작성: 브레인\n")
        self.assertAllowed(self.bash(self.wt_int, "git commit -m x", "integration"))
        # 해제 변수
        _touch(spec, "# 통합 명세\n\n- 대상 브랜치: feat/y\n")
        self.assertAllowed(self.bash(self.wt_int, "git commit -m x", "integration", {"HARNESS_SKIP_SPEC_CHECK": "1"}))
        # Docs/ 만 스테이징하면 검사하지 않음
        self.unstage_all(self.wt_int)
        self.stage(self.wt_int, "Docs/Reviews/R.md")
        self.assertAllowed(self.bash(self.wt_int, "git commit -m x", "integration"))

    def test_T14_commit_on_main_blocked(self):
        self.stage(self.main, "Docs/Reviews/R.md")
        self.assertBlocked(self.bash(self.main, "git commit -m x", "integration"), "G3")
        self.assertBlocked(self.bash(self.main, "git merge feat/x", "integration"), "G3")
        self.assertBlocked(self.bash(self.wt_int, "git push origin HEAD:main", "integration"), "G3")

    def test_T15_stash_rules(self):
        for role in ("brain", "s2", "s3", "integration", None):
            self.assertBlocked(self.bash(self.wt_int, "git stash", role), "G1")
            self.assertBlocked(self.bash(self.wt_int, "git stash pop", role), "G1")
            self.assertBlocked(self.bash(self.wt_int, "git stash drop stash@{0}", role), "G1")
            self.assertAllowed(self.bash(self.wt_int, "git stash push -u -m tag-1", role))
            self.assertAllowed(self.bash(self.wt_int, "git stash list --format='%H %gs'", role))

    def test_T16_undeclared_commit_blocked(self):
        self.stage(self.wt_int, "Docs/Reviews/R.md")
        self.assertBlocked(self.bash(self.wt_int, "git commit -m x", None), "G7", "role.py")

    def test_T21_compound_command(self):
        self.assertBlocked(self.bash(self.wt_s2, "git status && git push", "s2"), "G7")
        self.assertBlocked(self.bash(self.wt_s2, "git status; git push", "s2"), "G7")
        self.assertBlocked(self.bash(self.wt_s2, "git log | head -3\ngit push origin claude/x", "s2"), "G7")
        self.assertBlocked(self.bash(self.wt_s2, "(cd Assets && git push)", "s2"), "G7")
        # 따옴표 안의 연산자는 분리하지 않는다
        self.stage(self.wt_s2, "Assets/Jeong/Scripts/A.cs")
        self.assertAllowed(self.bash(self.wt_s2, 'git commit -m "a && git push; b"', "s2"))

    def test_git_C_and_cd_target_tree(self):
        # 다른 트리를 -C 로 지정하면 그 트리 기준으로 판정 (s2 가 docs 워크트리에 커밋 -> 브랜치 docs/x 라 차단)
        self.stage(self.wt_docs, "Docs/Specs/A.md")
        self.assertBlocked(self.bash(self.wt_s2, 'git -C "{0}" commit -m x'.format(self.wt_docs), "s2"), "G7")
        self.assertBlocked(self.bash(self.wt_s2, 'cd "{0}" && git commit -m x'.format(self.wt_docs), "s2"), "G7")
        self.assertAllowed(self.bash(self.wt_s2, 'git -C "{0}" commit -m x'.format(self.wt_docs), "brain"))

    def test_read_only_commands_untouched(self):
        for role in ("brain", "s2", "s3", None):
            for cmd in ("git status", "git diff --stat origin/main", "git log --oneline -5", "git branch -a",
                        "git rev-parse --abbrev-ref HEAD", "git fetch origin", "git worktree list", "gh pr view 12",
                        "gh pr list", "npm test", "node --check Server/index.js", "python .claude/hooks/role.py brain",
                        "git stash list", "git worktree add .claude/worktrees/docs-y -b docs/y origin/main"):
                self.assertAllowed(self.bash(self.wt_int, cmd, role), cmd)

    def test_G2_destructive_commands(self):
        for cmd in ("git push --force origin feat/x", "git push -f", "git reset --hard HEAD~1", "git clean -fd",
                    "rm -rf Library", "rm -r -f Temp"):
            self.assertBlocked(self.bash(self.wt_int, cmd, "integration"), "G2")
        self.assertAllowed(self.bash(self.wt_int, "git clean -n", "integration"))
        self.assertAllowed(self.bash(self.wt_int, "rm -f a.txt", "integration"))

    def test_G5_cleanup(self):
        self.assertBlocked(self.bash(self.main, "git worktree remove .claude/worktrees/claude-x", "s2"), "G5")
        self.assertBlocked(self.bash(self.main, "git branch -D claude/x", "brain"), "G5")
        self.assertAllowed(self.bash(self.main, "git worktree remove .claude/worktrees/docs-x", "brain"))
        self.assertAllowed(self.bash(self.main, "git branch -D docs/x", "brain"))
        self.assertAllowed(self.bash(self.main, "git worktree remove .claude/worktrees/claude-x", "integration"))
        self.assertAllowed(self.bash(self.main, "git branch -D claude/x", "s3", {"HARNESS_ALLOW_CLEANUP": "1"}))

    def test_G7_main_tree_branch_ops(self):
        self.assertBlocked(self.bash(self.main, "git checkout feat/x", "brain"), "G7")
        self.assertBlocked(self.bash(self.main, "git switch feat/x", "s2"), "G7")
        self.assertAllowed(self.bash(self.main, "git switch -c feat/z", "integration"))
        self.assertAllowed(self.bash(self.wt_s2, "git checkout -- Assets", "s2"))

    def test_integration_push_and_pr_create(self):
        self.assertAllowed(self.bash(self.wt_int, "git push -u origin feat/x", "integration"))
        self.assertAllowed(self.bash(self.wt_int, "gh pr create --base main --title t --body b", "integration"))
        self.assertAllowed(self.bash(self.wt_docs, "gh pr create --base main --title t", "brain"))
        self.assertBlocked(self.bash(self.wt_int, "gh pr create --base main", "brain"), "G7")
        self.assertBlocked(self.bash(self.wt_int, "gh pr create --base main", "s3"), "G7")


class TestMergeScope(HookTestBase):
    def env(self):
        return {"PATH": self.fake_bin + os.pathsep + os.environ.get("PATH", "")}

    def _log_lines(self, tree):
        try:
            with open(os.path.join(tree, ".claude", "harness.log"), "r", encoding="utf-8") as f:
                return f.read().splitlines()
        except OSError:
            return []

    def test_T22_merge_with_team_file_blocked(self):
        self.assertBlocked(self.bash(self.wt_int, "gh pr merge 12 --merge --delete-branch", "integration", self.env()),
                           "G6", "직접 머지", "Assets/Jiho/A.cs")

    def test_T23_merge_in_scope_allowed_and_logged(self):
        before = len(self._log_lines(self.wt_int))
        self.assertAllowed(self.bash(self.wt_int, "gh pr merge 13 --merge --delete-branch", "integration", self.env()))
        lines = self._log_lines(self.wt_int)
        new = [l for l in lines[before:] if "G6" in l and "PR #13" in l and "ALLOW" in l]
        self.assertEqual(len(new), 1, "harness.log 에 G6 통과 기록 1줄이 있어야 한다: {0}".format(lines[before:]))
        self.assertIn("files=2", new[0])
        # 브레인: docs/* headRef 이고 Docs/ 만이면 허용, 코드 PR 은 차단
        self.assertAllowed(self.bash(self.wt_docs, "gh pr merge 14 --merge --delete-branch", "brain", self.env()))
        self.assertBlocked(self.bash(self.wt_docs, "gh pr merge 15 --merge", "brain", self.env()), "G7", "docs/")

    def test_T24_merge_without_number_blocked(self):
        self.assertBlocked(self.bash(self.wt_int, "gh pr merge --merge", "integration", self.env()), "G6", "번호")
        self.assertBlocked(self.bash(self.wt_int, "gh pr merge", "integration", self.env()), "G6")

    def test_merge_gh_failure_blocked_and_override(self):
        self.assertBlocked(self.bash(self.wt_int, "gh pr merge 99 --merge", "integration", self.env()), "G6")
        env = self.env()
        env["HARNESS_ALLOW_MERGE_SCOPE"] = "1"
        self.assertAllowed(self.bash(self.wt_int, "gh pr merge 99 --merge", "integration", env))


class TestRoleDeclaration(HookTestBase):
    def prompt(self, tree, text, sid=SID, env=None):
        return self.run_hook({"session_id": sid, "cwd": tree, "hook_event_name": "UserPromptSubmit", "prompt": text},
                             env=env, script=ROLE_PY, args=("prompt",))

    def test_T17_prompt_declaration_flow(self):
        lib.clear_role(self.wt_s2)
        code, out, err = self.prompt(self.wt_s2, "역할: [S2 하네스A] 명세대로 구현한다.")
        self.assertEqual(code, 0, err)
        self.assertIn("역할 선언: s2", out)
        data = lib.read_role_file(self.wt_s2)
        self.assertEqual(data["role"], "s2")
        self.assertEqual(data["session_id"], SID)
        self.assertEqual(lib.read_role(self.wt_s2, SID), "s2")
        # 같은 역할 재선언은 통과, 다른 역할은 exit 2
        self.assertEqual(self.prompt(self.wt_s2, "역할: [S2 하네스A] 계속")[0], 0)
        code, out, err = self.prompt(self.wt_s2, "역할: [브레인] 이제 기획을 하자")
        self.assertEqual(code, 2)
        self.assertIn("새 세션", err)
        self.assertEqual(lib.read_role(self.wt_s2, SID), "s2")
        # 접두어 없는 프롬프트는 아무것도 하지 않는다
        code, out, err = self.prompt(self.wt_s2, "그냥 질문입니다")
        self.assertEqual((code, out.strip()), (0, ""))
        # 다른 세션 ID 가 오면 덮어쓴다(의도된 동작)
        code, out, err = self.prompt(self.wt_s2, "역할: [통합] 적용", sid="second-session")
        self.assertEqual(code, 0)
        self.assertEqual(lib.read_role(self.wt_s2, "second-session"), "integration")
        self.assertIsNone(lib.read_role(self.wt_s2, SID))

    def test_prefix_variants(self):
        for text, role in (("역할:[브레인] x", "brain"), ("역할: [S3 검증] x", "s3"), ("역할: [통합 라운드6] x", "integration"),
                           ("  역할: [S2 채팅] x", "s2")):
            lib.clear_role(self.wt_docs)
            code, out, err = self.prompt(self.wt_docs, text)
            self.assertEqual(code, 0, err)
            self.assertEqual(lib.read_role(self.wt_docs, SID), role, text)

    def test_session_start_clears_role_and_writes_session(self):
        lib.write_role(self.wt_int, "integration", SID)
        code, out, err = self.run_hook({"session_id": SID, "cwd": self.wt_int, "source": "startup"},
                                       script=ROLE_PY, args=("session-start",))
        self.assertEqual(code, 0, err)
        self.assertIn("역할 미선언", out)
        self.assertIsNone(lib.read_role_file(self.wt_int))
        self.assertEqual(lib.read_session(self.wt_int), SID)
        # resume/compact 는 지우지 않는다
        lib.write_role(self.wt_int, "integration", SID)
        code, out, err = self.run_hook({"session_id": SID, "cwd": self.wt_int, "source": "resume"},
                                       script=ROLE_PY, args=("session-start",))
        self.assertEqual(code, 0)
        self.assertIn("integration", out)
        self.assertEqual(lib.read_role(self.wt_int, SID), "integration")

    def test_manual_declare_and_allow_once(self):
        lib.clear_role(self.wt_int)
        lib.write_session(self.wt_int, SID)
        r = subprocess.run([sys.executable, ROLE_PY, "integration"], cwd=self.wt_int, capture_output=True,
                           env=dict(os.environ, PYTHONIOENCODING="utf-8"))
        self.assertEqual(r.returncode, 0, r.stderr)
        self.assertEqual(lib.read_role(self.wt_int, SID), "integration")
        r = subprocess.run([sys.executable, ROLE_PY, "brain"], cwd=self.wt_int, capture_output=True,
                           env=dict(os.environ, PYTHONIOENCODING="utf-8"))
        self.assertEqual(r.returncode, 2)
        r = subprocess.run([sys.executable, ROLE_PY, "allow", "C1", "--once"], cwd=self.wt_int, capture_output=True,
                           env=dict(os.environ, PYTHONIOENCODING="utf-8"))
        self.assertEqual(r.returncode, 0, r.stderr)
        self.assertAllowed(self.edit(self.wt_int, "Assets/Main/Main_Scene.unity", "integration"))
        self.assertBlocked(self.edit(self.wt_int, "Assets/Main/Main_Scene.unity", "integration"), "C1")

    def test_disable_switch_for_prompt_hook(self):
        lib.write_role(self.wt_docs, "brain", SID)
        code, out, err = self.prompt(self.wt_docs, "역할: [통합] x", env={"HARNESS_DISABLE": "1"})
        self.assertEqual(code, 0)


class TestLibUnits(unittest.TestCase):
    def test_split_command(self):
        self.assertEqual(lib.split_command("a && b || c; d | e\nf"), ["a", "b", "c", "d", "e", "f"])
        self.assertEqual(lib.split_command('git commit -m "x && y"'), ['git commit -m "x && y"'])
        self.assertEqual(lib.split_command("(cd x && git push)"), ["cd x", "git push"])
        self.assertEqual(lib.split_command("echo $(git status; git log)"), ["echo $(git status; git log)"])

    def test_match_path(self):
        self.assertTrue(lib.match_path("Docs/Specs/A.md", "Docs/**"))
        self.assertTrue(lib.match_path("Assets/Jiho/A.cs", "Assets/Jiho/"))
        self.assertFalse(lib.match_path("Assets/JihoX/A.cs", "Assets/Jiho/"))
        self.assertTrue(lib.match_path(".claude/harness.local.json", ".claude/harness*.json"))
        self.assertTrue(lib.match_path("CLAUDE.md", "CLAUDE.md"))
        self.assertFalse(lib.match_path("Docs/CLAUDE.md", "CLAUDE.md"))

    def test_normalize_path_windows_forms(self):
        if os.name != "nt":
            self.skipTest("Windows 전용")
        self.assertEqual(lib.normalize_path("C:\\Foo\\Bar.cs"), "c:/foo/bar.cs")
        self.assertEqual(lib.normalize_path("/c/Foo/Bar.cs"), "c:/foo/bar.cs")
        self.assertEqual(lib.normalize_path('"C:/Foo/Bar.cs"'), "c:/foo/bar.cs")

    def test_parse_git(self):
        self.assertEqual(lib._parse_git(["-C", "x", "commit", "-m", "y"]), ("x", "commit", ["-m", "y"]))
        self.assertEqual(lib._parse_git(["-c", "core.autocrlf=false", "--no-pager", "log"]), (None, "log", []))
        self.assertEqual(lib._parse_git(["-Cx", "status"]), ("x", "status", []))


if __name__ == "__main__":
    unittest.main(verbosity=2)
