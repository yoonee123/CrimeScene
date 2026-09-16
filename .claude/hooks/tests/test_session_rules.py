# -*- coding: utf-8 -*-
"""세션 규율 훅 자동 테스트 (명세 Harness_Session_Rules.md 7장 T1~T24, 12-5장 T25~T35).

임시 폴더에 git 저장소와 워크트리(.claude/worktrees/docs-x, claude-x, feat-x)를 만들고,
훅 스크립트를 subprocess 로 stdin JSON 과 함께 실행해 exit 코드와 stderr 를 검사한다.
T22~T24 는 PATH 앞에 가짜 gh 실행 파일을 두어 `gh pr view` 응답을 흉내낸다. T30 은 가짜 git(항상 실패)을 쓴다.
훅 환경의 CLAUDE_PROJECT_DIR 은 임시 저장소를 가리키게 해 F12(프로젝트 밖 저장소) 판정이 실제와 같게 한다.

feat-x 워크트리에는 `대상 브랜치: feat/x` 통합 명세 픽스처(Integration_fixture.md)가 커밋돼 있다(R3).
"명세 없음" 을 검사하는 테스트는 hide_fixture_spec() 으로 그 파일을 지우고, setUp 의 unstage_all 이 복원한다.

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
FIXTURE_SPEC = "Docs/Specs/Integration_fixture.md"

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

FIXTURE_SPEC_TEXT = """# 통합 명세 (테스트 픽스처)

- 대상 브랜치: feat/x
- 대상 이슈: UNITY-0

## 편집 허용 파일

- `Assets/Main/Foo.cs`
- `Assets/Jeong/Scripts/A.cs`
- `Assets/Jeong/Scripts/X.asset`
- `Server/**`
- `.claude/hooks/**`

## 절차

- 없음
"""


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


def _write_fake_exe(dirpath, name, py_source):
    _touch(os.path.join(dirpath, name + ".py"), py_source)
    _touch(os.path.join(dirpath, name + ".cmd"), '@"{0}" "%~dp0{1}.py" %*\r\n'.format(sys.executable, name))
    sh = os.path.join(dirpath, name)
    _touch(sh, '#!/bin/sh\nexec "{0}" "$(dirname "$0")/{1}.py" "$@"\n'.format(sys.executable, name))
    os.chmod(sh, 0o755)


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
        _touch(os.path.join(cls.main, FIXTURE_SPEC), FIXTURE_SPEC_TEXT)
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
        # 가짜 gh / 항상 실패하는 가짜 git
        cls.fake_bin = os.path.join(cls.tmp, "fakebin")
        os.makedirs(cls.fake_bin)
        _write_fake_exe(cls.fake_bin, "gh", FAKE_GH_PY)
        cls.broken_git_bin = os.path.join(cls.tmp, "brokengit")
        os.makedirs(cls.broken_git_bin)
        _write_fake_exe(cls.broken_git_bin, "git", "import sys\nsys.stderr.write('fake git: broken')\nsys.exit(1)\n")

    @classmethod
    def tearDownClass(cls):
        _rmtree(cls.tmp)

    # ---- 도우미 -----------------------------------------------------------
    def declare(self, tree, role, sid=SID):
        if role is None:
            lib.clear_role(tree, sid)
        else:
            lib.write_role(tree, role, sid)

    def run_hook(self, payload, env=None, script=SESSION_RULES, args=()):
        full_env = dict(os.environ)
        for k in list(full_env):
            if k.startswith("HARNESS_"):
                del full_env[k]
        full_env["PYTHONIOENCODING"] = "utf-8"
        full_env["PYTHONUTF8"] = "1"
        # 실제 훅처럼 CLAUDE_PROJECT_DIR 이 세션 트리를 가리키게 한다 (F12 프로젝트 저장소 판정).
        full_env["CLAUDE_PROJECT_DIR"] = payload.get("cwd") or self.main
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

    def bash(self, tree, command, role, env=None, sid=SID, tool="Bash"):
        self.declare(tree, role, sid)
        return self.run_hook({"session_id": SID, "cwd": tree, "hook_event_name": "PreToolUse",
                              "tool_name": tool, "tool_input": {"command": command}}, env)

    def ps(self, tree, command, role, env=None):
        return self.bash(tree, command, role, env, tool="PowerShell")

    def spawn(self, tree, role):
        self.declare(tree, role)
        return self.run_hook({"session_id": SID, "cwd": tree, "hook_event_name": "PreToolUse",
                              "tool_name": lib.SPAWN_TOOL, "tool_input": {"title": "S3 검증 배포", "prompt": "역할: [S3 검증] ..."}})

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

    def modify(self, tree, rel, content="changed\n"):
        _touch(os.path.join(tree, rel), content)

    def unstage_all(self, tree):
        _git("reset", "-q", cwd=tree)
        _git("checkout", "-q", "--", ".", cwd=tree)
        _git("clean", "-q", "-fd", cwd=tree)

    def hide_fixture_spec(self, tree):
        try:
            os.remove(os.path.join(tree, FIXTURE_SPEC))
        except OSError:
            pass

    def log_lines(self, tree):
        try:
            with open(os.path.join(tree, ".claude", "harness.log"), "r", encoding="utf-8") as f:
                return f.read().splitlines()
        except OSError:
            return []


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
        self.assertBlocked(self.edit(self.wt_s2, "Docs/Specs/A.md", "s2"), "R1", "Docs/Specs/A.md")  # F14: 원본 대소문자 표시
        self.assertBlocked(self.edit(self.wt_s2, "CLAUDE.md", "s2"), "R1")

    def test_T09_s3_edit(self):
        self.assertAllowed(self.edit(self.wt_int, "Docs/Reviews/R.md", "s3"))
        self.assertBlocked(self.edit(self.wt_int, "Server/a.js", "s3"), "S3")

    def test_T10_serialized_files_blocked_for_all_roles(self):
        for role in ("brain", "s2", "s3", "integration", None):
            for rel in ("Assets/Main/Main_Scene.unity", "Assets/Jeong/Prefabs/X.prefab", "Assets/Jeong/Scripts/X.cs.meta"):
                self.assertBlocked(self.edit(self.wt_int, rel, role), "C1", "manage_scene", "manage_gameobject", "manage_prefabs")
        # .asset 은 Scripts/Editor/Plugins 아래만 예외 (integration 은 픽스처 명세에 X.asset 이 있어 R3 통과)
        self.assertBlocked(self.edit(self.wt_int, "Assets/Jeong/Data/X.asset", "integration"), "C1")
        self.assertAllowed(self.edit(self.wt_int, "Assets/Jeong/Scripts/X.asset", "integration"))

    def test_T11_integration_edit(self):
        self.assertAllowed(self.edit(self.wt_int, "Assets/Main/Foo.cs", "integration"))
        self.assertBlocked(self.edit(self.wt_int, "CLAUDE.md", "integration"), "R1", "브레인")

    def test_T16_undeclared_edit_blocked_with_hint(self):
        self.assertBlocked(self.edit(self.wt_int, "Docs/Reviews/R.md", None), "R0", "role.py", "역할: [브레인]")

    def test_T18_session_mismatch_treated_as_undeclared(self):
        lib.clear_role(self.wt_int, SID)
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
        # 해제 변수로 공통 규칙을 풀면 s2·integration 은 역할별 경로 검사(R1·R3)도 건너뛴다. 미선언(R0)은 그대로 차단
        self.assertAllowed(self.edit(self.wt_int, "Packages/manifest.json", "integration", {"HARNESS_ALLOW_PROJECT_CONFIG": "1"}))
        self.assertBlocked(self.edit(self.wt_int, "Packages/manifest.json", None, {"HARNESS_ALLOW_PROJECT_CONFIG": "1"}), "R0")
        self.assertBlocked(self.edit(self.wt_int, "Server/.env", "integration"), "C4")
        self.assertAllowed(self.edit(self.wt_s2, "Assets/Jiho/A.cs", "s2", {"HARNESS_ALLOW_TEAM_PATHS": "1"}))
        # 1회용 토큰: 첫 호출 허용, 두 번째 차단
        lib.add_override(self.wt_s2, "HARNESS_ALLOW_TEAM_PATHS")
        self.assertAllowed(self.edit(self.wt_s2, "Assets/Jiho/A.cs", "s2"))
        self.assertBlocked(self.edit(self.wt_s2, "Assets/Jiho/A.cs", "s2"), "C2")

    def test_release_skips_R1_only_for_s2_and_integration(self):
        # 12-3 (1): brain·s3 는 해제 변수가 있어도 R1 유지
        self.assertBlocked(self.edit(self.wt_docs, "Assets/Jiho/A.cs", "brain", {"HARNESS_ALLOW_TEAM_PATHS": "1"}), "R1", "브레인")
        self.assertBlocked(self.edit(self.wt_int, "Assets/Main/Main_Scene.unity", "s3", {"HARNESS_ALLOW_SCENE_EDIT": "1"}), "R1", "S3")
        self.assertAllowed(self.edit(self.wt_int, "Assets/Main/Main_Scene.unity", "integration", {"HARNESS_ALLOW_SCENE_EDIT": "1"}))
        self.assertAllowed(self.edit(self.wt_s2, "Assets/Jeong/Prefabs/X.prefab", "s2", {"HARNESS_ALLOW_SCENE_EDIT": "1"}))
        # brain 이 해제 변수로 자기 허용 경로의 .meta 를 편집하는 것은 허용
        self.assertAllowed(self.edit(self.wt_docs, "Docs/Specs/A.md.meta", "brain", {"HARNESS_ALLOW_SCENE_EDIT": "1"}))

    def test_F11_once_token_kept_when_blocked_by_other_rule(self):
        lib.clear_role(self.wt_int, SID)
        lib._write_overrides(self.wt_int, [])
        lib.add_override(self.wt_int, "HARNESS_ALLOW_SCENE_EDIT")
        self.assertBlocked(self.edit(self.wt_int, "Assets/Main/Main_Scene.unity", None), "R0")
        self.assertTrue(lib.has_override(self.wt_int, "HARNESS_ALLOW_SCENE_EDIT"), "다른 규칙(R0)으로 막혔으면 토큰이 남아야 한다")
        self.assertBlocked(self.edit(self.wt_int, "Assets/Main/Main_Scene.unity", "s3"), "R1")
        self.assertTrue(lib.has_override(self.wt_int, "HARNESS_ALLOW_SCENE_EDIT"))
        self.assertAllowed(self.edit(self.wt_int, "Assets/Main/Main_Scene.unity", "integration"))
        self.assertFalse(lib.has_override(self.wt_int, "HARNESS_ALLOW_SCENE_EDIT"), "허용으로 끝났으면 토큰을 소비한다")
        self.assertBlocked(self.edit(self.wt_int, "Assets/Main/Main_Scene.unity", "integration"), "C1")

    def test_T35_secret_files_blocked(self):
        for rel in ("Server/key.pem", "Server/deploy.ppk", "Server/.env.local", "key.PEM"):
            for role in ("integration", "s2", "brain"):
                self.assertBlocked(self.edit(self.wt_int, rel, role, tool="Write"), "C4")
        self.assertBlocked(self.bash(self.wt_int, "echo x > Server/key.pem", "integration"), "C4")

    def test_notebook_and_write_tools(self):
        self.assertBlocked(self.edit(self.wt_docs, "Assets/Jeong/n.ipynb", "brain", tool="NotebookEdit"), "R1")
        self.assertAllowed(self.edit(self.wt_docs, "Docs/Reviews/new.md", "brain", tool="Write"))

    def test_s2_cannot_edit_main_tree_from_worktree(self):
        self.assertBlocked(self.edit(self.wt_s2, os.path.join(self.main, "Assets/Jeong/Scripts/A.cs"), "s2"), "R2")

    def test_unrelated_tool_ignored(self):
        r = self.run_hook({"session_id": SID, "cwd": self.wt_int, "tool_name": "Read",
                           "tool_input": {"file_path": os.path.join(self.wt_int, "CLAUDE.md")}})
        self.assertAllowed(r)

    def test_T32_R3_integration_spec_edit_scope(self):
        # 픽스처 명세(feat/x)에 있는 파일만 허용. Docs/** 는 항상 허용
        self.assertBlocked(self.edit(self.wt_int, "Assets/Jeong/ChatManager.cs", "integration"), "R3", "편집 허용 파일", "Integration_fixture.md")
        self.assertAllowed(self.edit(self.wt_int, "Assets/Jeong/Scripts/A.cs", "integration"))
        self.assertAllowed(self.edit(self.wt_int, "Server/new.js", "integration"))
        self.assertAllowed(self.edit(self.wt_int, ".claude/hooks/x.py", "integration"))
        self.assertAllowed(self.edit(self.wt_int, "Docs/Reviews/new.md", "integration"))
        self.assertBlocked(self.edit(self.wt_int, ".claude/settings.json", "integration"), "R3")
        # Bash 쓰기도 같은 판정 (F4 + R3)
        self.assertBlocked(self.bash(self.wt_int, "echo x > Assets/Jeong/ChatManager.cs", "integration"), "R3")
        self.assertAllowed(self.bash(self.wt_int, "echo x > Assets/Main/Foo.cs", "integration"))
        # 절이 없는 명세: Docs/** 만
        self.hide_fixture_spec(self.wt_int)
        spec = os.path.join(self.wt_int, "Docs/Specs/Integration_nosection.md")
        try:
            _touch(spec, "# 통합 명세\n\n- 대상 브랜치: feat/x\n")
            self.assertBlocked(self.edit(self.wt_int, "Assets/Main/Foo.cs", "integration"), "R3", "절 없음")
            self.assertAllowed(self.edit(self.wt_int, "Docs/Reviews/R.md", "integration"))
            self.assertAllowed(self.edit(self.wt_int, "Assets/Main/Foo.cs", "integration", {"HARNESS_SKIP_SPEC_CHECK": "1"}))
            # 명세 자체가 없는 브랜치(main 트리)
            self.assertBlocked(self.edit(self.main, "Assets/Main/Foo.cs", "integration"), "R3", "없음")
        finally:
            os.remove(spec)
            self.unstage_all(self.wt_int)

    def test_T33_R4_spawn_task_brain_only(self):
        self.assertBlocked(self.spawn(self.wt_s2, "s2"), "R4", "브레인")
        self.assertBlocked(self.spawn(self.wt_int, "integration"), "R4")
        self.assertBlocked(self.spawn(self.wt_int, "s3"), "R4")
        self.assertBlocked(self.spawn(self.wt_int, None), "R4")
        self.assertAllowed(self.spawn(self.wt_docs, "brain"))
        self.assertIn(lib.SPAWN_TOOL, self.log_lines(self.wt_docs)[-1])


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
        self.hide_fixture_spec(self.wt_int)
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
        self.hide_fixture_spec(self.wt_int)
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
            self.assertBlocked(self.bash(self.wt_int, "git stash save wip", role), "G1")  # F9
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
                        "git stash list", "git worktree add .claude/worktrees/docs-y -b docs/y origin/main",
                        "gh api repos/x/y/pulls/1", "git restore --staged Server/a.js", "echo x > /dev/null",
                        "cat Server/a.js | head -3", "ls -la 2>&1", "python -c \"print('digits')\""):
                self.assertAllowed(self.bash(self.wt_int, cmd, role), cmd)

    def test_G2_destructive_commands(self):
        for cmd in ("git push --force origin feat/x", "git push -f", "git reset --hard HEAD~1", "git clean -fd",
                    "rm -rf Library", "rm -r -f Temp",
                    "git push -uf origin feat/x", "git push origin +main", "git push --mirror origin",  # F8
                    "git push --force-with-lease origin feat/x"):
            self.assertBlocked(self.bash(self.wt_int, cmd, "integration"), "G2")
        self.assertAllowed(self.bash(self.wt_int, "git clean -n", "integration"))
        self.assertAllowed(self.bash(self.wt_int, "rm -f Docs/Reviews/tmp.md", "integration"))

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
        lib.clear_integration_lock(self.main, {})
        # `git checkout -- <경로>` 는 브랜치 조작이 아니라 파일 쓰기(F4)로 본다
        self.assertAllowed(self.bash(self.wt_s2, "git checkout -- Assets/Jeong", "s2"))
        self.assertBlocked(self.bash(self.wt_s2, "git checkout -- Assets/Jiho/A.cs", "s2"), "C2")

    def test_integration_push_and_pr_create(self):
        self.assertAllowed(self.bash(self.wt_int, "git push -u origin feat/x", "integration"))
        self.assertAllowed(self.bash(self.wt_int, "gh pr create --base main --title t --body b", "integration"))
        self.assertAllowed(self.bash(self.wt_docs, "gh pr create --base main --title t", "brain"))
        self.assertBlocked(self.bash(self.wt_int, "gh pr create --base main", "brain"), "G7")
        self.assertBlocked(self.bash(self.wt_int, "gh pr create --base main", "s3"), "G7")

    def test_T26_virtual_staging_add_then_commit(self):
        self.hide_fixture_spec(self.wt_int)
        self.modify(self.wt_int, "Assets/Jeong/Scripts/A.cs")
        # F2: 같은 명령의 git add 인자를 commit 판정에 합친다
        self.assertBlocked(self.bash(self.wt_int, "git add Assets/Jeong/Scripts/A.cs && git commit -m x", "integration"), "G8")
        self.assertBlocked(self.bash(self.wt_int, "git add . && git commit -m x", "integration"), "G8")
        self.assertBlocked(self.bash(self.wt_int, "git add -A && git commit -m x", "integration"), "G8")
        self.assertBlocked(self.bash(self.wt_int, "git add -u; git commit -m x", "integration"), "G8")
        self.assertBlocked(self.bash(self.wt_int, "git add Assets/Jiho/A.cs && git commit -m x", "integration"), "G4")
        # F3: 커밋 경로 인자(대소문자 유지)
        self.assertBlocked(self.bash(self.wt_int, "git commit -m x -- Assets/Jeong/Scripts/A.cs", "integration"), "G8")
        self.assertBlocked(self.bash(self.wt_int, "git commit -m x Assets/Jeong/Scripts/A.cs", "integration"), "G8")
        self.assertBlocked(self.bash(self.wt_int, "git commit --only -m x assets/jeong/scripts/a.cs", "integration"), "G8")
        # Docs 만이면 통과. 하위 폴더에서 `git add .` 는 그 폴더 아래만
        self.assertAllowed(self.bash(self.wt_int, "git add Docs/Reviews/R.md && git commit -m x", "integration"))
        self.modify(self.wt_int, "Docs/Reviews/R.md")
        self.assertAllowed(self.bash(self.wt_int, "cd Docs && git add . && git commit -m x", "integration"))
        self.assertBlocked(self.bash(self.wt_int, "cd Assets && git add . && git commit -m x", "integration"), "G8")
        # 명세가 있으면 통과
        _touch(os.path.join(self.wt_int, FIXTURE_SPEC), FIXTURE_SPEC_TEXT)
        self.assertAllowed(self.bash(self.wt_int, "git add Assets/Jeong/Scripts/A.cs && git commit -m x", "integration"))
        self.assertAllowed(self.bash(self.wt_int, "git add -A && git commit -m x", "integration"))

    def test_T27_bash_file_writes(self):
        # F4: 리다이렉션·tee·sed -i·cp·mv·rm·git rm/checkout --/restore 의 대상 경로에 편집 규칙
        self.assertBlocked(self.bash(self.wt_s2, "echo x > Assets/Jiho/A.cs", "s2"), "C2", "셸 파일 쓰기")
        self.assertBlocked(self.bash(self.wt_s2, "echo x >> Assets/Jiho/A.cs", "s2"), "C2")
        self.assertBlocked(self.bash(self.wt_s2, "cat > Assets/Jiho/A.cs <<'EOF'\nclass A {}\nEOF", "s2"), "C2")
        self.assertBlocked(self.bash(self.wt_s2, "printf 'x' > Assets/Main/Main_Scene.unity", "s2"), "C1")
        self.assertAllowed(self.bash(self.wt_docs, "cat <<'EOF' > Docs/Specs/A.md\n# 명세\ngit push 는 통합이 한다\nEOF", "brain"))
        self.assertAllowed(self.bash(self.wt_docs, "cat > Docs/Specs/B.md <<EOF\n- git push origin main 금지\nEOF", "brain"))
        for cmd in ("sed -i 's/a/b/' Server/a.js", "sed -i.bak -e 's/a/b/' Server/a.js", "echo x | tee Server/a.js",
                    "echo x | tee -a Server/a.js", "cp Docs/Reviews/R.md Server/a.js", "mv Server/a.js Server/b.js",
                    "rm Server/a.js", "rm -f Server/a.js", "git rm Server/a.js", "git checkout -- Server/a.js",
                    "git restore Server/a.js", "git restore --staged --worktree Server/a.js", "touch Server/new.js",
                    "mkdir -p Server/lib", "git mv Server/a.js Server/c.js", "cp -r Docs Assets/Jeong/"):
            self.assertBlocked(self.bash(self.wt_int, cmd, "s3"), "R1")
        self.assertAllowed(self.bash(self.wt_int, "echo x > Docs/Reviews/R.md", "s3"))
        self.assertAllowed(self.bash(self.wt_int, "sed -n '1,5p' Server/a.js", "s3"))
        self.assertAllowed(self.bash(self.wt_int, "cp Server/a.js {0}".format(os.path.join(self.outside, "a.js").replace("\\", "/")), "s3"))
        self.assertAllowed(self.bash(self.wt_int, "cat Server/a.js > {0}".format(os.path.join(self.outside, "out.txt").replace("\\", "/")), "s3"))
        # F17: 히어독 본문의 git push 는 오탐 차단하지 않는다. 표준 커밋 형식도 통과
        self.stage(self.wt_s2, "Assets/Jeong/Scripts/A.cs")
        self.assertAllowed(self.bash(self.wt_s2, 'git commit -m "$(cat <<\'EOF\'\n[Feat] x\n\ngit push 대신 PR 로 올린다\nEOF\n)"', "s2"))
        # 셸·인터프리터에 먹이는 히어독 본문은 코드이므로 본다
        self.assertBlocked(self.bash(self.wt_s2, "bash <<'EOF'\ngit push\nEOF", "s2"), "G7")

    def test_T28_wrappers_and_substitutions(self):
        # F5·F6
        for cmd in ('bash -c "git push"', "sh -c 'git push origin claude/x'", 'eval "git push"', "env git push",
                    "env FOO=1 git push", "command git push", "exec git push", "time git push", "nohup git push &",
                    "echo push | xargs git", "echo origin | xargs git push", "sudo -u me git push", "timeout 10 git push",
                    "echo $(git push)", "echo `git push`", 'echo "$(git push)"', "{ git push; }", "if true; then git push; fi",
                    "for b in a; do git push origin $b; done", "while true; do git push; done", "! git push",
                    "python -c \"import subprocess; subprocess.run(['git','push'])\"",
                    "python3 -c 'import os; os.system(\"git push origin claude/x\")'",
                    "node -e \"require('child_process').execSync('git push')\"",
                    'bash -c "git status && git push"', 'bash -lc "cd Assets; git push"', "bash -c 'eval \"git push\"'",
                    "python - <<'EOF'\nimport subprocess\nsubprocess.run(['git', 'push'])\nEOF"):
            self.assertBlocked(self.bash(self.wt_s2, cmd, "s2"), "G7")
        # npm run: package.json 스크립트 판정
        _touch(os.path.join(self.wt_s2, "package.json"), json.dumps({"scripts": {"push": "git push origin claude/x", "lint": "eslint .",
                                                                                 "deploy": "npm run lint && git push"}}))
        try:
            self.assertBlocked(self.bash(self.wt_s2, "npm run push", "s2"), "G7")
            self.assertBlocked(self.bash(self.wt_s2, "npm run deploy", "s2"), "G7")
            self.assertBlocked(self.bash(self.wt_s2, "cd Assets && npm run --prefix .. push", "s2"), "G7")
            self.assertAllowed(self.bash(self.wt_s2, "npm run lint", "s2"))
            self.assertAllowed(self.bash(self.wt_s2, "npm run nothing", "s2"))
            self.assertAllowed(self.bash(self.wt_s2, "npm test", "s2"))
        finally:
            os.remove(os.path.join(self.wt_s2, "package.json"))
        self.assertAllowed(self.bash(self.wt_s2, "npm run push", "s2"))
        # cd 는 bash -c 안에서 바깥 셸에 영향을 주지 않는다
        self.stage(self.wt_s2, "Assets/Jeong/Scripts/A.cs")
        self.assertAllowed(self.bash(self.wt_s2, 'bash -c "cd {0}" && git commit -m x'.format(self.wt_docs.replace("\\", "/")), "s2"))

    def test_T29_gh_api_merge_blocked(self):
        for role in ("brain", "s2", "s3", "integration", None):
            self.assertBlocked(self.bash(self.wt_int, "gh api repos/yoonee123/CrimeScene/pulls/1/merge -X PUT", role), "G6", "gh pr merge")
            self.assertBlocked(self.bash(self.wt_int, "gh api -X PUT /repos/x/y/pulls/12/merge -f merge_method=merge", role), "G6")
            self.assertBlocked(self.bash(self.wt_int, "gh api graphql -f query='mutation { mergePullRequest(input: {pullRequestId: \"x\"}) { clientMutationId } }'", role), "G6")
        self.assertAllowed(self.bash(self.wt_int, "gh api repos/x/y/pulls/1/files", "integration"))

    def test_T30_git_failure_blocks_and_logs_error(self):
        env = {"PATH": self.broken_git_bin + os.pathsep + os.environ.get("PATH", "")}
        before = len(self.log_lines(self.wt_int))
        self.assertBlocked(self.bash(self.wt_int, "git commit -m x", "integration", env), "G9", "브랜치")
        new = self.log_lines(self.wt_int)[before:]
        self.assertTrue(any("\tERROR\t" in l for l in new), "harness.log 에 ERROR 줄이 있어야 한다: {0}".format(new))
        self.assertTrue(any("\tBLOCK\tG9" in l for l in new), new)
        self.assertBlocked(self.bash(self.wt_int, "git push origin feat/x", "integration", env), "G9")
        self.assertBlocked(self.bash(self.wt_int, "git merge feat/y", "integration", env), "G9")
        self.assertBlocked(self.bash(self.wt_int, "gh pr create --base main", "integration", env), "G9")
        self.assertBlocked(self.bash(self.wt_s2, "git commit -m x", "s2", env), "G9")
        self.assertBlocked(self.bash(self.wt_int, "git add -A && git commit -m x", "integration", env), "G9")
        # 읽기 명령과 G1·G2 는 git 없이도 그대로
        self.assertAllowed(self.bash(self.wt_int, "git status", "integration", env))
        self.assertBlocked(self.bash(self.wt_int, "git stash", "integration", env), "G1")
        # 훅 내부 예외도 ERROR 로그 (tool_input 이 dict 가 아님)
        before = len(self.log_lines(self.wt_int))
        code, out, err = self.run_hook({"session_id": SID, "cwd": self.wt_int, "tool_name": "Bash", "tool_input": "notadict"})
        self.assertEqual(code, 0)

    def test_T31_outside_project_repo_only_G1_G2(self):
        repo = os.path.join(self.outside, "tmprepo")
        os.makedirs(repo)
        _git("init", "-q", "-b", "main", cwd=repo)
        _git("config", "user.email", "t@e.com", cwd=repo)
        _git("config", "user.name", "t", cwd=repo)
        _touch(os.path.join(repo, "Server/a.js"))
        _git("add", "-A", cwd=repo)
        _git("commit", "-q", "-m", "init", cwd=repo)
        q = repo.replace("\\", "/")
        for role in ("s3", "brain", None):
            self.assertAllowed(self.bash(self.wt_int, 'git -C "{0}" commit -m x'.format(q), role))
            self.assertAllowed(self.bash(self.wt_int, 'cd "{0}" && git add -A && git commit -m x'.format(q), role))
            self.assertAllowed(self.bash(self.wt_int, 'git -C "{0}" checkout -b feat/t'.format(q), role))
            self.assertAllowed(self.bash(self.wt_int, 'echo x > "{0}/Server/a.js"'.format(q), role))
            self.assertAllowed(self.edit(self.wt_int, os.path.join(repo, "Server/a.js"), role))
            self.assertBlocked(self.bash(self.wt_int, 'git -C "{0}" stash'.format(q), role), "G1")
            self.assertBlocked(self.bash(self.wt_int, 'git -C "{0}" push --force'.format(q), role), "G2")
            self.assertBlocked(self.bash(self.wt_int, 'git -C "{0}" reset --hard'.format(q), role), "G2")
        # 프로젝트 워크트리는 여전히 프로젝트 규칙
        self.assertBlocked(self.bash(self.wt_int, "git commit -m x", "s3"), "G7")

    def test_T34_R5_integration_lock(self):
        cfg = lib.load_config(self.main)
        lib.clear_integration_lock(self.main, cfg)
        self.assertAllowed(self.bash(self.main, "git checkout feat/x", "integration"))
        lock = lib.read_integration_lock(self.wt_s2, cfg)
        self.assertIsNotNone(lock, "메인 트리 .integration_lock 이 생겨야 한다")
        self.assertEqual(lock["branch"], "feat/x")
        self.assertEqual(lock["session_id"], SID)
        # prompt / session-start 훅이 안내를 출력한다 (어느 워크트리에서든 메인 트리의 잠금을 본다)
        code, out, err = self.run_hook({"session_id": "other", "cwd": self.wt_s2, "hook_event_name": "UserPromptSubmit", "prompt": "안녕"},
                                       script=ROLE_PY, args=("prompt",))
        self.assertEqual(code, 0, err)
        self.assertIn("feat/x", out)
        self.assertIn("통합 중", out)
        code, out, err = self.run_hook({"session_id": "other", "cwd": self.main, "source": "startup"}, script=ROLE_PY, args=("session-start",))
        self.assertIn("feat/x", out)
        # main 으로 돌아오면 삭제
        self.assertAllowed(self.bash(self.main, "git switch main", "integration"))
        self.assertIsNone(lib.read_integration_lock(self.main, cfg))
        code, out, err = self.run_hook({"session_id": "other", "cwd": self.main, "prompt": "안녕"}, script=ROLE_PY, args=("prompt",))
        self.assertNotIn("통합 중", out)
        # -b / -c 도 기록. 워크트리 체크아웃은 기록하지 않음. 다른 역할은 G7 이라 기록 없음
        self.assertAllowed(self.bash(self.main, "git checkout -b feat/z", "integration"))
        self.assertEqual(lib.read_integration_lock(self.main, cfg)["branch"], "feat/z")
        self.assertAllowed(self.bash(self.main, "git switch -c feat/w origin/main", "integration"))
        self.assertEqual(lib.read_integration_lock(self.main, cfg)["branch"], "feat/w")
        self.assertAllowed(self.bash(self.main, "git checkout main", "integration"))
        self.assertIsNone(lib.read_integration_lock(self.main, cfg))
        self.assertAllowed(self.bash(self.wt_int, "git checkout -b feat/wt", "integration"))
        self.assertIsNone(lib.read_integration_lock(self.main, cfg))
        self.assertBlocked(self.bash(self.main, "git checkout feat/x", "s2"), "G7")
        self.assertIsNone(lib.read_integration_lock(self.main, cfg))
        # role.py lock / lock clear
        lib.write_integration_lock(self.main, cfg, "feat/manual", SID)
        r = subprocess.run([sys.executable, ROLE_PY, "lock"], cwd=self.wt_s2, capture_output=True, env=dict(os.environ, PYTHONIOENCODING="utf-8"))
        self.assertIn("feat/manual", r.stdout.decode("utf-8", "replace"))
        r = subprocess.run([sys.executable, ROLE_PY, "lock", "clear"], cwd=self.wt_s2, capture_output=True, env=dict(os.environ, PYTHONIOENCODING="utf-8"))
        self.assertEqual(r.returncode, 0)
        self.assertIsNone(lib.read_integration_lock(self.main, cfg))

    def test_T36_G11_ssh_scp_integration_only_and_hosts(self):
        self.assertAllowed(self.bash(self.wt_int, 'ssh crimescene-ec2 "pm2 restart crimescene"', "integration"))
        self.assertAllowed(self.bash(self.wt_int, "ssh -i ~/.ssh/key.pem -p 22 ubuntu@15.165.65.99 'cd app && git pull'", "integration"))
        self.assertAllowed(self.bash(self.wt_int, "ssh -o StrictHostKeyChecking=no crimescene-ec2 uptime", "integration"))
        self.assertAllowed(self.bash(self.wt_int, "scp Server/index.js crimescene-ec2:/home/ubuntu/app/", "integration"))
        self.assertAllowed(self.bash(self.wt_int, "scp -r ubuntu@15.165.65.99:/home/ubuntu/logs Docs/Reviews/", "integration"))
        self.assertAllowed(self.bash(self.wt_int, "scp Server/a.js Docs/Reviews/a.js", "integration"))  # 로컬 복사
        for role in ("s2", "s3", "brain", None):
            self.assertBlocked(self.bash(self.wt_int, 'ssh crimescene-ec2 "pm2 restart crimescene"', role), "G11", "통합")
            self.assertBlocked(self.bash(self.wt_int, "scp Server/index.js crimescene-ec2:/home/ubuntu/app/", role), "G11")
        self.assertBlocked(self.bash(self.wt_int, "ssh other-host uptime", "integration"), "G11", "other-host")
        self.assertBlocked(self.bash(self.wt_int, "ssh root@15.165.65.99 uptime", "integration"), "G11")
        self.assertBlocked(self.bash(self.wt_int, "ssh -p 2222 ubuntu@10.0.0.5", "integration"), "G11")
        self.assertBlocked(self.bash(self.wt_int, "scp Server/index.js ubuntu@other:/tmp/", "integration"), "G11", "other")
        self.assertBlocked(self.bash(self.wt_int, "ssh", "integration"), "G11")
        # 래퍼·PowerShell 도구 경유도 동일
        self.assertBlocked(self.bash(self.wt_s2, "time ssh crimescene-ec2 uptime", "s2"), "G11")
        self.assertBlocked(self.ps(self.wt_s2, "ssh crimescene-ec2 uptime", "s2"), "G11")
        self.assertAllowed(self.ps(self.wt_int, "ssh crimescene-ec2 uptime", "integration"))

    def test_T35_secret_staging_blocked(self):
        for cmd in ("git add Server/key.pem", "git add Server/id.ppk", "git add Server/.env"):
            self.assertBlocked(self.bash(self.wt_int, cmd, "integration"), "C4")
        self.modify(self.wt_int, "Server/key.pem", "secret\n")
        self.assertBlocked(self.bash(self.wt_int, "git add -A && git commit -m x", "integration"), "C4", "key.pem")
        self.assertBlocked(self.bash(self.wt_int, "git add . && git commit -m x", "integration"), "C4")
        self.assertBlocked(self.bash(self.wt_int, "git commit -m x -- Server/key.pem", "integration"), "C4")


class TestPowerShellTool(HookTestBase):
    def setUp(self):
        for t in (self.main, self.wt_s2, self.wt_int):
            self.unstage_all(t)

    def test_T25_powershell_git_rules(self):
        self.assertBlocked(self.ps(self.wt_s2, "git push", "s2"), "G7", "S2")
        self.assertBlocked(self.ps(self.wt_s2, "git status; git push origin claude/x", "s2"), "G7")
        self.assertBlocked(self.ps(self.wt_s2, "git status\ngit push", "s2"), "G7")
        self.assertBlocked(self.ps(self.wt_s2, "git log | Select-Object -First 3; if ($?) { git push }", "s2"), "G7")
        self.assertBlocked(self.ps(self.wt_s2, '& "C:\\Program Files\\Git\\bin\\git.exe" push', "s2"), "G7")
        self.assertBlocked(self.ps(self.wt_s2, "Write-Output $(git push)", "s2"), "G7")
        self.assertBlocked(self.ps(self.wt_s2, 'gh api repos/x/y/pulls/1/merge -X PUT', "s2"), "G6")
        self.assertBlocked(self.ps(self.main, "git commit -m x", "integration"), "G3")
        self.assertBlocked(self.ps(self.wt_int, "git stash", "integration"), "G1")
        self.assertBlocked(self.ps(self.wt_int, "git push --force origin feat/x", "integration"), "G2")
        self.assertBlocked(self.ps(self.wt_int, "bash -c 'git push'", "s3"), "G7")
        self.assertBlocked(self.bash(self.wt_s2, 'powershell -Command "git push"', "s2"), "G7")
        self.assertBlocked(self.bash(self.wt_s2, 'pwsh -c "git status; git push"', "s2"), "G7")
        # 가상 스테이징도 동일 (PowerShell 은 && 가 없으니 ; 로)
        self.hide_fixture_spec(self.wt_int)
        self.modify(self.wt_int, "Assets/Jeong/Scripts/A.cs")
        self.assertBlocked(self.ps(self.wt_int, "git add Assets/Jeong/Scripts/A.cs; git commit -m x", "integration"), "G8")
        # 읽기 명령 통과 + 로그에 도구명 PowerShell
        self.assertAllowed(self.ps(self.wt_int, "git status --short; git rev-parse --abbrev-ref HEAD", "s3"))
        self.assertIn("\tPowerShell\t", self.log_lines(self.wt_int)[-1])
        self.stage(self.wt_s2, "Assets/Jeong/Scripts/A.cs")
        self.assertAllowed(self.ps(self.wt_s2, "git commit -m 'wip; git push'", "s2"))
        self.assertAllowed(self.ps(self.wt_s2, 'git commit -m "wip `; git push"', "s2"))

    def test_T25_powershell_file_writes_and_G2(self):
        self.assertBlocked(self.ps(self.wt_int, "Remove-Item -Recurse -Force Library", "integration"), "G2", "Remove-Item")
        self.assertBlocked(self.ps(self.wt_int, "Remove-Item Library -Recurse -Force", "integration"), "G2")
        self.assertBlocked(self.ps(self.wt_int, "rm -r -fo Library", "integration"), "G2")
        self.assertAllowed(self.ps(self.wt_int, "Remove-Item -Recurse Docs/Reviews/tmp", "integration"))
        for cmd in ("Set-Content -Path Assets/Jiho/A.cs -Value x", "Set-Content Assets/Jiho/A.cs 'x'", "'x' | Out-File Assets/Jiho/A.cs",
                    "'x' | Out-File -FilePath Assets/Jiho/A.cs -Encoding utf8", "Add-Content -Path:Assets/Jiho/A.cs -Value y",
                    "'x' > Assets/Jiho/A.cs", "'x' >> Assets/Jiho/A.cs", "Copy-Item Docs/Reviews/R.md Assets/Jiho/A.cs",
                    "Copy-Item -Path Docs/Reviews/R.md -Destination Assets/Jiho/", "Move-Item Server/a.js Assets/Jiho/b.js",
                    "Remove-Item Assets/Jiho/A.cs", "rm Assets/Jiho/A.cs", "del Assets/Jiho/A.cs", "New-Item -ItemType File Assets/Jiho/N.cs",
                    "Set-Content -Path .\\Assets\\Jiho\\A.cs -Value x"):
            self.assertBlocked(self.ps(self.wt_int, cmd, "integration"), "C2")
        self.assertBlocked(self.ps(self.wt_int, "Set-Content -Path Assets/Main/Main_Scene.unity -Value x", "integration"), "C1")
        self.assertAllowed(self.ps(self.wt_int, "Set-Content -Path Docs/Reviews/R.md -Value x", "integration"))
        self.assertAllowed(self.ps(self.wt_int, "Get-Content Assets/Jiho/A.cs", "integration"))
        self.assertAllowed(self.ps(self.wt_int, "git status > $null", "integration"))
        self.assertAllowed(self.ps(self.wt_int, "'x' > {0}".format(os.path.join(self.outside, "o.txt")), "integration"))


class TestMergeScope(HookTestBase):
    def env(self):
        return {"PATH": self.fake_bin + os.pathsep + os.environ.get("PATH", "")}

    def test_T22_merge_with_team_file_blocked(self):
        self.assertBlocked(self.bash(self.wt_int, "gh pr merge 12 --merge --delete-branch", "integration", self.env()),
                           "G6", "직접 머지", "Assets/Jiho/A.cs")

    def test_T23_merge_in_scope_allowed_and_logged(self):
        before = len(self.log_lines(self.wt_int))
        self.assertAllowed(self.bash(self.wt_int, "gh pr merge 13 --merge --delete-branch", "integration", self.env()))
        lines = self.log_lines(self.wt_int)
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
        lib.clear_role(self.wt_s2, SID)
        lib.clear_role(self.wt_s2, "second-session")
        code, out, err = self.prompt(self.wt_s2, "역할: [S2 하네스A] 명세대로 구현한다.")
        self.assertEqual(code, 0, err)
        self.assertIn("역할 선언: s2", out)
        data = lib.read_role_file(self.wt_s2, SID)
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
        # 다른 세션 ID 는 자기 역할 파일을 따로 갖는다(명세 3-1). 이 세션의 역할은 그대로다
        code, out, err = self.prompt(self.wt_s2, "역할: [통합] 적용", sid="second-session")
        self.assertEqual(code, 0)
        self.assertEqual(lib.read_role(self.wt_s2, "second-session"), "integration")
        self.assertEqual(lib.read_role(self.wt_s2, SID), "s2")

    def test_prefix_variants(self):
        for text, role in (("역할:[브레인] x", "brain"), ("역할: [S3 검증] x", "s3"), ("역할: [통합 라운드6] x", "integration"),
                           ("  역할: [S2 채팅] x", "s2")):
            lib.clear_role(self.wt_docs, SID)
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
        # R3 도 allow 대상
        r = subprocess.run([sys.executable, ROLE_PY, "allow", "R3", "--once"], cwd=self.wt_int, capture_output=True,
                           env=dict(os.environ, PYTHONIOENCODING="utf-8"))
        self.assertEqual(r.returncode, 0, r.stderr)
        self.assertAllowed(self.edit(self.wt_int, "Assets/Jeong/ChatManager.cs", "integration"))
        self.assertBlocked(self.edit(self.wt_int, "Assets/Jeong/ChatManager.cs", "integration"), "R3")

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
        self.assertEqual(lib.split_command("nohup git push &"), ["nohup git push"])
        self.assertEqual(lib.split_command("cmd 2>&1 &>log"), ["cmd 2>&1 &>log"])
        self.assertEqual(lib.split_command("git status; git push", "powershell"), ["git status", "git push"])
        self.assertEqual(lib.split_command("if ($x) { git push }", "powershell"), ["if ($x)", "git push"])
        self.assertEqual(lib.split_command('git commit -m "a`; b"; git push', "powershell"), ['git commit -m "a`; b"', "git push"])

    def test_expand_segments_and_substitutions(self):
        self.assertEqual(lib.expand_segments("echo $(git push)"), ["echo $(git push)", "git push"])
        self.assertEqual(lib.expand_segments("echo `git push`"), ["echo `git push`", "git push"])
        self.assertEqual(lib.expand_segments("{ git push; }"), ["git push"])
        self.assertEqual(lib.expand_segments("if true; then git push; fi"), ["true", "git push", "fi"])
        self.assertEqual(lib.extract_substitutions("echo '$(git push)'"), [])
        self.assertEqual(lib.extract_substitutions('echo "$(git push)"'), ["git push"])
        self.assertEqual(lib.extract_substitutions("Write-Output $(git push)", "powershell"), ["git push"])

    def test_strip_heredocs(self):
        text, bodies = lib.strip_heredocs("cat <<EOF > x.md\ngit push\nEOF\necho done")
        self.assertEqual(text, "cat <<EOF > x.md\necho done")
        self.assertEqual(bodies, [("cat <<EOF > x.md", "git push")])
        text, bodies = lib.strip_heredocs("echo \"a << b\" && git push")
        self.assertEqual(text, "echo \"a << b\" && git push")
        text, bodies = lib.strip_heredocs("bash <<-'EOF'\n\tgit push\n\tEOF\ngit status")
        self.assertEqual(text, "bash <<-'EOF'\ngit status")
        self.assertEqual(bodies[0][1], "\tgit push")

    def test_parse_edit_section(self):
        lines = ["# 통합 명세", "- 대상 브랜치: feat/x", "", "## 편집 허용 파일 (R3)", "- `Assets/Main/Foo.cs` 인스펙터 연결",
                 "- Server/**", "| `Docs/a.md` | 이유 |", "|---|---|", "| Assets/x.cs | y |", "1. `.claude/hooks/*.py`", "", "## 절차", "- Assets/no.cs"]
        self.assertEqual(lib.parse_edit_section(lines), ["Assets/Main/Foo.cs", "Server/**", "Docs/a.md", "Assets/x.cs", ".claude/hooks/*.py"])
        self.assertIsNone(lib.parse_edit_section(["# t", "- 대상 브랜치: feat/x"]))
        self.assertEqual(lib.parse_edit_section(["## 편집 허용 파일", "- 없음"]), [])

    def test_match_path(self):
        self.assertTrue(lib.match_path("Docs/Specs/A.md", "Docs/**"))
        self.assertTrue(lib.match_path("Assets/Jiho/A.cs", "Assets/Jiho/"))
        self.assertFalse(lib.match_path("Assets/JihoX/A.cs", "Assets/Jiho/"))
        self.assertTrue(lib.match_path(".claude/harness.local.json", ".claude/harness*.json"))
        self.assertTrue(lib.match_path("CLAUDE.md", "CLAUDE.md"))
        self.assertFalse(lib.match_path("Docs/CLAUDE.md", "CLAUDE.md"))
        self.assertTrue(lib.match_path("Assets/Jeong/Scripts/Chat.cs", "Assets/Jeong/Scripts/*.cs"))

    def test_normalize_path_windows_forms(self):
        if os.name != "nt":
            self.skipTest("Windows 전용")
        self.assertEqual(lib.normalize_path("C:\\Foo\\Bar.cs"), "c:/foo/bar.cs")
        self.assertEqual(lib.normalize_path("/c/Foo/Bar.cs"), "c:/foo/bar.cs")
        self.assertEqual(lib.normalize_path('"C:/Foo/Bar.cs"'), "c:/foo/bar.cs")
        # rel_path 는 원본 대소문자 유지 (F3·F14)
        self.assertEqual(lib.rel_path("C:/Foo/Repo", "c:/foo/repo/Assets/Jeong/A.cs"), "Assets/Jeong/A.cs")
        self.assertEqual(lib.rel_path("C:/Foo/Repo", "Assets\\Jeong\\A.cs", base="C:/Foo/Repo"), "Assets/Jeong/A.cs")
        self.assertIsNone(lib.rel_path("C:/Foo/Repo", "C:/Foo/Other/x"))

    def test_parse_git(self):
        self.assertEqual(lib._parse_git(["-C", "x", "commit", "-m", "y"]), ("x", "commit", ["-m", "y"]))
        self.assertEqual(lib._parse_git(["-c", "core.autocrlf=false", "--no-pager", "log"]), (None, "log", []))
        self.assertEqual(lib._parse_git(["-Cx", "status"]), ("x", "status", []))

    def test_main_tree_of(self):
        self.assertEqual(lib.main_tree_of("C:/x/CrimeScene/.claude/worktrees/foo/Assets"), lib.normalize_path("C:/x/CrimeScene"))
        self.assertEqual(lib.main_tree_of("C:/x/CrimeScene"), lib.normalize_path("C:/x/CrimeScene"))

    def test_ps_tokenize_and_parse(self):
        self.assertEqual(lib.tokenize("Set-Content -Path 'a b.cs' -Value \"x`\"y\"", "powershell"), ["Set-Content", "-Path", "a b.cs", "-Value", 'x"y'])
        named, pos, sw = lib._ps_parse(["-Path", "a,b", "-Recurse", "-Force", "c"])
        self.assertEqual((named, pos, sw), ({"path": ["a", "b"]}, ["c"], {"recurse", "force"}))


if __name__ == "__main__":
    unittest.main(verbosity=2)
