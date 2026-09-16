# -*- coding: utf-8 -*-
"""하네스 코어 이식 준비 테스트 (명세 Harness_Core_Portable.md 6장 1~8).

변경 A 역할 목록·라벨이 harness.json 에서 온다 / 변경 B 역할 상태가 세션별 파일이다 / 변경 C 설정이 없는 저장소는 통과.

임시 폴더에 두 저장소를 만든다.
  Harnessed : .claude/harness.json 이 있는 저장소 (이 저장소의 설정을 복사하고 테스트마다 덮어쓴다)
  Plain     : .claude/harness.json 이 없는 저장소 (명세 4장)
훅은 실제 스크립트를 subprocess 로 실행하고, CLAUDE_PROJECT_DIR 은 대상 저장소를 가리킨다(F12).

실행: python -m unittest discover -s .claude/hooks/tests
"""
import json
import os
import shutil
import stat
import subprocess
import sys
import tempfile
import time
import unittest

HOOKS_DIR = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
CLAUDE_DIR = os.path.dirname(HOOKS_DIR)
SESSION_RULES = os.path.join(HOOKS_DIR, "session_rules.py")
ROLE_PY = os.path.join(HOOKS_DIR, "role.py")
SID = "core-session-0001"

sys.path.insert(0, HOOKS_DIR)
import harness_lib as lib  # noqa: E402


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


def _init_repo(path):
    os.makedirs(path)
    _git("init", "-q", "-b", "main", cwd=path)
    _git("config", "user.email", "t@e.com", cwd=path)
    _git("config", "user.name", "t", cwd=path)
    for rel in ("Assets/Jeong/A.cs", "Docs/Specs/A.md", "Docs/Reviews/R.md", "Server/a.js"):
        _touch(os.path.join(path, rel))
    _touch(os.path.join(path, ".gitignore"), ".claude/\n")
    _git("add", "-A", cwd=path)
    _git("commit", "-q", "-m", "init", cwd=path)


class CoreTestBase(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.tmp = tempfile.mkdtemp(prefix="harness_core_")
        cls.harnessed = os.path.join(cls.tmp, "Harnessed")
        cls.plain = os.path.join(cls.tmp, "Plain")
        _init_repo(cls.harnessed)
        _init_repo(cls.plain)
        with open(os.path.join(CLAUDE_DIR, "harness.json"), encoding="utf-8") as f:
            cls.base_cfg = json.load(f)
        cls.write_cfg(cls.base_cfg)

    @classmethod
    def tearDownClass(cls):
        _rmtree(cls.tmp)

    @classmethod
    def write_cfg(cls, cfg):
        d = os.path.join(cls.harnessed, ".claude")
        os.makedirs(d, exist_ok=True)
        with open(os.path.join(d, "harness.json"), "w", encoding="utf-8") as f:
            json.dump(cfg, f, ensure_ascii=False)

    def setUp(self):
        self.write_cfg(self.base_cfg)
        roles = lib.roles_dir(self.harnessed)
        if os.path.isdir(roles):
            _rmtree(roles)
        for name in (".role", ".session"):
            try:
                os.remove(os.path.join(self.harnessed, ".claude", name))
            except OSError:
                pass

    def run_hook(self, payload, script=SESSION_RULES, args=(), env=None):
        full_env = dict(os.environ)
        for k in list(full_env):
            if k.startswith("HARNESS_"):
                del full_env[k]
        full_env["PYTHONIOENCODING"] = "utf-8"
        full_env["PYTHONUTF8"] = "1"
        full_env["CLAUDE_PROJECT_DIR"] = payload.get("cwd") or self.harnessed
        if env:
            full_env.update(env)
        r = subprocess.run([sys.executable, script] + list(args), input=json.dumps(payload).encode("utf-8"),
                           capture_output=True, env=full_env, timeout=30)
        return r.returncode, r.stdout.decode("utf-8", "replace"), r.stderr.decode("utf-8", "replace")

    def edit(self, tree, rel, sid=SID):
        return self.run_hook({"session_id": sid, "cwd": tree, "hook_event_name": "PreToolUse", "tool_name": "Edit",
                              "tool_input": {"file_path": os.path.join(tree, rel)}})

    def bash(self, tree, command, sid=SID):
        return self.run_hook({"session_id": sid, "cwd": tree, "hook_event_name": "PreToolUse", "tool_name": "Bash",
                              "tool_input": {"command": command}})


class TestRoleConfig(CoreTestBase):
    """명세 6장 1~3: 역할 목록·라벨·선언 문구가 설정에서 온다."""

    def test_01_cfg_roles_follows_config_key_order(self):
        cfg = {"roles": {"doc": {}, "build": {}, "verify": {}}}
        self.assertEqual(lib.cfg_roles(cfg), ("doc", "build", "verify"))
        # 설정이 비었으면 기본값 (하위 호환)
        self.assertEqual(lib.cfg_roles({}), lib.DEFAULT_ROLES)
        self.assertEqual(lib.cfg_roles(None), lib.DEFAULT_ROLES)
        # 이 저장소의 설정
        self.assertEqual(lib.cfg_roles(lib.load_config(self.harnessed)), ("brain", "s2", "s3", "integration"))

    def test_02_label_falls_back_to_role_key(self):
        cfg = {"roles": {"brain": {}, "review": {}}, "role_labels": {"brain": "브레인"}}
        self.assertEqual(lib.cfg_role_label(cfg, "brain"), "브레인")
        self.assertEqual(lib.cfg_role_label(cfg, "review"), "review")   # role_labels 에 없으면 키 그대로
        self.assertEqual(lib.cfg_role_label({}, "s3"), "S3")            # 설정이 없으면 기본 라벨
        self.assertEqual(lib.cfg_role_label({}, "review"), "review")

    def test_02b_declare_hint_is_built_from_config(self):
        cfg = {"roles": {"doc": {}, "build": {}},
               "role_declare_hint": {"doc": "역할: [문서]", "build": "역할: [빌드]"}}
        hint = lib.declare_hint(cfg)
        self.assertIn("`역할: [문서]` / `역할: [빌드]`", hint)
        self.assertIn("role.py <doc|build>", hint)
        # role_declare_hint 가 없으면 기존 문구 그대로
        self.assertEqual(lib.declare_hint({"roles": {"doc": {}}}), lib.DEFAULT_DECLARE_HINT)
        self.assertEqual(lib.declare_hint(None), lib.DEFAULT_DECLARE_HINT)

    def test_02c_role_prefix_without_roles_entry_is_reported(self):
        cfg = {"roles": {"brain": {}}, "role_prefixes": {"brain": "x", "ghost": "y"}}
        errors = lib.cfg_config_errors(cfg)
        self.assertEqual(len(errors), 1)
        self.assertIn("ghost", errors[0])
        self.assertEqual(lib.cfg_config_errors({"roles": {"brain": {}}, "role_prefixes": {"brain": "x"}}), [])
        self.assertEqual(lib.cfg_config_errors(lib.load_config(self.harnessed)), [])

    def test_03_new_role_works_without_code_change(self):
        cfg = json.loads(json.dumps(self.base_cfg))
        cfg["roles"]["review"] = {
            "edit_allow": ["Docs/Reviews/**"],
            "shared_paths": False,
            "git": {"commit": "deny", "push": "deny", "pr_create": "deny",
                    "pr_merge": "deny", "main_tree_branch_ops": "deny", "cleanup": "deny"},
        }
        cfg["role_prefixes"]["review"] = r"^역할:\s*\[리뷰[^\]]*\]"
        cfg["role_labels"]["review"] = "리뷰"
        cfg["role_declare_hint"]["review"] = "역할: [리뷰]"
        self.write_cfg(cfg)

        code, out, err = self.run_hook({"session_id": SID, "cwd": self.harnessed, "prompt": "역할: [리뷰 1라운드] 시작"},
                                       script=ROLE_PY, args=("prompt",))
        self.assertEqual(code, 0, err)
        self.assertIn("역할 선언: review (리뷰)", out)
        self.assertEqual(lib.read_role(self.harnessed, SID), "review")
        # 그 역할의 edit_allow 가 그대로 적용된다
        self.assertEqual(self.edit(self.harnessed, "Docs/Reviews/R.md")[0], 0)
        code, out, err = self.edit(self.harnessed, "Server/a.js")
        self.assertEqual(code, 2, out)
        self.assertIn("차단(R1): 리뷰 세션", err)
        # 미선언 안내 문구에도 새 역할이 들어간다
        lib.clear_role(self.harnessed, SID)
        code, out, err = self.edit(self.harnessed, "Docs/Reviews/R.md")
        self.assertEqual(code, 2, out)
        self.assertIn("역할: [리뷰]", err)
        self.assertIn("role.py <brain|s2|s3|integration|review>", err)


class TestRoleState(CoreTestBase):
    """명세 6장 4~7: 역할 상태가 세션별 파일이다."""

    def test_04_two_sessions_hold_roles_independently(self):
        lib.write_role(self.harnessed, "s2", "sess-a")
        lib.write_role(self.harnessed, "brain", "sess-b")
        self.assertEqual(lib.read_role(self.harnessed, "sess-a"), "s2")
        self.assertEqual(lib.read_role(self.harnessed, "sess-b"), "brain")
        # 판정도 세션별로 갈린다 (Assets/Jeong 은 s2 만, Docs/Specs 는 브레인만)
        self.assertEqual(self.edit(self.harnessed, "Assets/Jeong/A.cs", sid="sess-a")[0], 0)
        self.assertEqual(self.edit(self.harnessed, "Assets/Jeong/A.cs", sid="sess-b")[0], 2)
        self.assertEqual(self.edit(self.harnessed, "Docs/Specs/A.md", sid="sess-b")[0], 0)
        self.assertEqual(self.edit(self.harnessed, "Docs/Specs/A.md", sid="sess-a")[0], 2)
        # 한쪽 해제가 다른 쪽에 영향을 주지 않는다
        self.assertTrue(lib.clear_role(self.harnessed, "sess-a"))
        self.assertIsNone(lib.read_role(self.harnessed, "sess-a"))
        self.assertEqual(lib.read_role(self.harnessed, "sess-b"), "brain")
        self.assertEqual(self.edit(self.harnessed, "Docs/Specs/A.md", sid="sess-b")[0], 0)
        self.assertIn("R0", self.edit(self.harnessed, "Assets/Jeong/A.cs", sid="sess-a")[2])
        # session_id 를 안 주면 .session 을 본다 (기존 호출 호환)
        lib.write_session(self.harnessed, "sess-b")
        self.assertEqual((lib.read_role_file(self.harnessed) or {}).get("role"), "brain")

    def test_05_session_id_cannot_escape_roles_dir(self):
        d = lib.roles_dir(self.harnessed)
        for sid in ("../../evil", "a/b", "..\\..\\evil", "", "  "):
            lib.write_role(self.harnessed, "s2", sid)
            self.assertEqual(lib.read_role(self.harnessed, sid), "s2")
            parent = os.path.dirname(lib.role_path(self.harnessed, sid))
            self.assertEqual(lib.normalize_path(parent), lib.normalize_path(d), sid)
        for name in os.listdir(d):
            self.assertNotIn("/", name)
            self.assertNotIn("\\", name)
            self.assertNotIn("..", name)
        # roles/ 바깥에 새 파일이 생기지 않았다
        self.assertFalse(os.path.exists(os.path.join(self.harnessed, ".claude", "evil")))
        self.assertFalse(os.path.exists(os.path.join(self.harnessed, "evil")))
        self.assertFalse(os.path.exists(os.path.join(self.tmp, "evil")))

    def test_06_old_role_file_read_only_when_session_matches(self):
        old = os.path.join(self.harnessed, ".claude", ".role")
        _touch(old, json.dumps({"role": "integration", "session_id": "old-sess"}))
        self.assertEqual(lib.read_role(self.harnessed, "old-sess"), "integration")
        self.assertIsNone(lib.read_role(self.harnessed, SID))
        self.assertIsNone(lib.read_role(self.harnessed, None))
        # 새로 쓸 때는 항상 새 경로에 쓴다
        lib.write_role(self.harnessed, "s2", SID)
        self.assertTrue(os.path.isfile(lib.role_path(self.harnessed, SID)))
        self.assertTrue(os.path.isfile(old))
        # 자기 세션의 옛 파일은 해제할 때 같이 지운다
        self.assertTrue(lib.clear_role(self.harnessed, "old-sess"))
        self.assertFalse(os.path.exists(old))

    def test_07_roles_dir_is_pruned_to_20(self):
        d = lib.roles_dir(self.harnessed)
        os.makedirs(d, exist_ok=True)
        now = time.time()
        for i in range(25):
            p = os.path.join(d, "old-{0:02d}.json".format(i))
            _touch(p, json.dumps({"role": "s2", "session_id": "old-{0:02d}".format(i)}))
            os.utime(p, (now - (25 - i) * 60, now - (25 - i) * 60))
        lib.write_role(self.harnessed, "s2", SID)
        names = sorted(n for n in os.listdir(d) if n.endswith(".json"))
        self.assertEqual(len(names), lib.MAX_ROLE_FILES, names)
        self.assertIn(os.path.basename(lib.role_path(self.harnessed, SID)), names)
        self.assertNotIn("old-00.json", names)   # 가장 오래된 것부터 지운다
        self.assertIn("old-24.json", names)


class TestNoConfigPasses(CoreTestBase):
    """명세 6장 8 / 4장: harness.json 이 없는 저장소에서는 훅이 아무 검사도 하지 않는다."""

    def test_08_plain_repo_is_not_blocked(self):
        self.assertFalse(lib.harness_enabled(self.plain))
        self.assertTrue(lib.harness_enabled(self.harnessed))
        # 미선언인데도 편집·Bash 가 통과한다 (하네스가 있는 저장소라면 R0·C1·C4·G1·G2 로 막힐 것들)
        for rel in ("Assets/Jeong/A.cs", "Docs/Specs/A.md", "Assets/Main/Main_Scene.unity", "Server/.env"):
            self.assertEqual(self.edit(self.plain, rel), (0, "", ""), rel)
        for cmd in ("git commit -m x", "git stash", "git reset --hard", "git push --force"):
            self.assertEqual(self.bash(self.plain, cmd), (0, "", ""), cmd)
        # 로그도 남기지 않는다
        self.assertFalse(os.path.exists(os.path.join(self.plain, ".claude", "harness.log")))
        # 역할 훅도 조용히 통과한다 (.claude 상태 파일을 만들지 않는다)
        self.assertEqual(self.run_hook({"session_id": SID, "cwd": self.plain, "source": "startup"},
                                       script=ROLE_PY, args=("session-start",)), (0, "", ""))
        self.assertEqual(self.run_hook({"session_id": SID, "cwd": self.plain, "prompt": "역할: [브레인] x"},
                                       script=ROLE_PY, args=("prompt",)), (0, "", ""))
        self.assertFalse(os.path.exists(os.path.join(self.plain, ".claude")))
        # 대조군: 같은 편집이 하네스 저장소에서는 그대로 막힌다
        self.assertEqual(self.edit(self.harnessed, "Assets/Jeong/A.cs")[0], 2)

    def test_08b_worktree_of_harnessed_repo_stays_enabled(self):
        """워크트리 브랜치에 harness.json 이 없어도 메인 트리의 설정으로 동작한다."""
        wt = os.path.join(self.harnessed, ".claude", "worktrees", "claude-x")
        _git("worktree", "add", "-q", "-b", "claude/x", wt, cwd=self.harnessed)
        try:
            self.assertFalse(os.path.isfile(os.path.join(wt, ".claude", "harness.json")))
            self.assertTrue(lib.harness_enabled(wt))
            code, out, err = self.edit(wt, "Docs/Specs/A.md")
            self.assertEqual(code, 2, out)
            self.assertIn("R0", err)
        finally:
            _git("worktree", "remove", "--force", wt, cwd=self.harnessed)


if __name__ == "__main__":
    unittest.main()
