# -*- coding: utf-8 -*-
"""CrimeScene 세션 규율 훅의 도구 중립 코어.

설정 로드, 경로 정규화, 저장소 루트 탐색, 브랜치 조회, 역할 파일 입출력, 로그,
그리고 판정 함수 decide(role, action, target, cwd, env) 를 제공한다.
Claude Code 훅(session_rules.py, role.py)은 stdin JSON 을 이 모듈의 입력으로 바꾸는
얇은 어댑터이며, B 단계(Gemini CLI 등)에서도 이 모듈을 그대로 쓴다.

표준 라이브러리만 사용한다. Windows(Git Bash·PowerShell)와 POSIX 양쪽에서 동작한다.

12장 후속 수정(2026-09-14) 요약
- F1  PowerShell 도구 명령도 같은 규칙으로 판정 (shell="powershell": 백틱 이스케이프, `{ }` 분리)
- F2  같은 명령 안의 `git add` 인자를 가상 스테이징에 더해 commit 의 G4·G8 을 판정. `add .`/`-A`/`-u` 는 `git status --porcelain`
- F3  경로 상대화(rel_path)가 원본 대소문자를 유지. 비교는 match_path 안에서만 normcase
- F4  셸 파일 쓰기(리다이렉션, tee, sed -i, cp, mv, rm, git rm/checkout --/restore, PowerShell 쓰기 cmdlet)의 대상 경로에 편집 규칙 적용
- F5  래퍼(bash -c, sh -c, eval, env, command, exec, time, nohup, xargs, sudo, npm run, python -c)를 재귀 판정
- F6  `$( )`·백틱 안, `{ }`·if/for/while 뒤도 조각으로 본다. 히어독 본문은 판정하지 않는다(셸·인터프리터에 먹이는 본문만 예외)
- F7  `gh api` 로 PR 머지 차단
- F8  push 결합 플래그(-uf), `+ref`, `--mirror`, `--force-with-lease` 도 G2
- F9  `git stash save` 도 G1
- F10 git 조회 실패·timeout 이면 commit·push·merge 차단(G9). 실패 내역은 ctx_errors() 로 어댑터가 ERROR 로그
- F11 `--once` 토큰은 최종 판정이 허용일 때만 소비
- F12 대상 트리가 CrimeScene 저장소(메인 트리·.claude/worktrees/*)가 아니면 G1·G2 만 적용. 편집 규칙도 프로젝트 저장소 안만
- 12-3(1) 해제 변수의 R1 건너뛰기는 s2·integration 만
- R3  integration 편집은 현재 브랜치 통합 명세의 `## 편집 허용 파일` 절 목록(+Docs/**)만
- R4  spawn_task 는 brain 만
- R5  통합 세션이 메인 트리에서 main 이외 브랜치로 checkout/switch 하면 .integration_lock 기록, main 으로 돌아오면 삭제
- G10 .pem/.ppk 편집·스테이징 차단(C4)
"""
import datetime
import fnmatch
import json
import os
import re
import shlex
import shutil
import subprocess
import sys

HOOKS_DIR = os.path.dirname(os.path.abspath(__file__))
CLAUDE_DIR = os.path.dirname(HOOKS_DIR)  # <트리>/.claude
CONFIG_NAME = "harness.json"
LOCAL_CONFIG_NAME = "harness.local.json"

# 역할 목록·라벨의 정본은 harness.json 이다(cfg_roles / cfg_role_label). 아래는 설정이 비었을 때의 기본값.
DEFAULT_ROLES = ("brain", "s2", "s3", "integration")
DEFAULT_ROLE_LABELS = {"brain": "브레인", "s2": "S2", "s3": "S3", "integration": "통합"}

# 규칙 번호 -> 해제 환경변수. 없으면 해제 불가(HARNESS_DISABLE=1 만).
RULE_ENV = {
    "C1": "HARNESS_ALLOW_SCENE_EDIT",
    "C2": "HARNESS_ALLOW_TEAM_PATHS",
    "C3": "HARNESS_ALLOW_PROJECT_CONFIG",
    "G5": "HARNESS_ALLOW_CLEANUP",
    "G6": "HARNESS_ALLOW_MERGE_SCOPE",
    "G8": "HARNESS_SKIP_SPEC_CHECK",
    "R3": "HARNESS_SKIP_SPEC_CHECK",
}
# G4 는 걸린 경로 종류에 따라 두 변수 중 하나를 쓴다.
KNOWN_OVERRIDES = sorted(set(RULE_ENV.values()) | {"HARNESS_ALLOW_TEAM_PATHS", "HARNESS_ALLOW_PROJECT_CONFIG"})

# harness.json 의 role_declare_hint 가 없을 때 쓰는 문구 (declare_hint()).
DEFAULT_DECLARE_HINT = (
    "역할 선언 방법: 첫 메시지를 `역할: [브레인]` / `역할: [S2 <모듈>]` / `역할: [S3 검증]` / "
    "`역할: [통합]` 으로 시작하거나, Bash 로 `python .claude/hooks/role.py <brain|s2|s3|integration>` 을 실행한다."
)

_GIT_TIMEOUT = 3
_GH_TIMEOUT = 8

# harness.json 키의 기본값 (키가 없을 때)
DEFAULT_SPEC_EDIT_SECTION = "편집 허용 파일"
DEFAULT_INTEGRATION_LOCK = ".claude/.integration_lock"
DEFAULT_SECRET_EXTENSIONS = [".pem", ".ppk"]
DEFAULT_SHELL_TOOLS = {"Bash": "bash", "PowerShell": "powershell"}
ROLE_DIR_NAME = "roles"          # <트리>/.claude/roles/<세션ID>.json (명세 3-1)
OLD_ROLE_FILE = ".role"          # 옛 경로. 읽기 폴백만 한다 (3-3)
MAX_ROLE_FILES = 20              # roles/ 에 남기는 최대 개수 (3-4)
SPAWN_TOOL = "mcp__ccd_session__spawn_task"

_MAX_DEPTH = 6


# ---------------------------------------------------------------------------
# 판정 컨텍스트 (한 번의 decide() 동안만 유효)
# ---------------------------------------------------------------------------
_CTX = {}


def _ctx_reset(session_id=None):
    _CTX.clear()
    _CTX.update({
        "session_id": session_id or "",
        "pending_overrides": [],   # 판정 중 참조한 1회용 토큰. 최종 허용일 때만 소비(F11)
        "errors": [],              # git/gh 실행 실패 내역. 어댑터가 ERROR 로 로그(F10)
        "staged": {},              # 가상 스테이징: 트리 -> [상대 경로] (F2)
        "staging_unknown": set(),  # git status 실패로 스테이징을 모르는 트리
    })


def ctx_errors():
    return list(_CTX.get("errors") or [])


def _error(msg):
    _CTX.setdefault("errors", []).append(str(msg))


# ---------------------------------------------------------------------------
# 경로
# ---------------------------------------------------------------------------
_MSYS_DRIVE_RE = re.compile(r"^/([a-zA-Z])(/|$)")


def _abs_path(path, base=None):
    """절대 경로('/' 구분)로 만든다. 대소문자는 유지한다."""
    p = str(path).strip()
    if len(p) >= 2 and p[0] == p[-1] and p[0] in ("'", '"'):
        p = p[1:-1]
    if p.startswith("~"):
        p = os.path.expanduser(p)
    if os.name == "nt":
        m = _MSYS_DRIVE_RE.match(p)
        if m:
            p = m.group(1).upper() + ":/" + p[len(m.group(0)):]
    if not os.path.isabs(p):
        p = os.path.join(base or os.getcwd(), p)
    return os.path.abspath(p).replace("\\", "/")


def normalize_path(path, base=None):
    """절대 경로로 만들고 비교용으로 정규화한다.

    Windows 에서는 대소문자를 무시(normcase)하고 구분자를 '/' 로 통일한다.
    Git Bash 형식(/c/foo)과 따옴표로 감싼 경로도 받는다. 표시용이 아니라 비교용이다.
    """
    return os.path.normcase(os.path.normpath(_abs_path(path, base))).replace("\\", "/")


def normalize_pattern(pattern):
    """설정 파일의 경로 패턴을 normalize_path 와 같은 규칙으로 맞춘다."""
    p = str(pattern).replace("\\", "/").strip()
    if os.name == "nt":
        p = p.lower()
    return p


def find_repo_root(path):
    """가장 가까운 상위 .git(디렉터리 또는 워크트리의 .git 파일)을 가진 폴더. 없으면 None."""
    cur = normalize_path(path)
    if os.path.isfile(cur):
        cur = os.path.dirname(cur)
    while True:
        if os.path.exists(os.path.join(cur, ".git")):
            return cur
        parent = os.path.dirname(cur)
        if not parent or parent == cur:
            return None
        cur = parent


def rel_path(root, path, base=None):
    """root 아래의 상대 경로('/' 구분, 원본 대소문자 유지). root 밖이면 None."""
    root_n = normalize_path(root).rstrip("/")
    p_abs = _abs_path(path, base)
    p_n = normalize_path(p_abs)
    if p_n == root_n:
        return ""
    if p_n.startswith(root_n + "/"):
        # normcase 는 길이를 바꾸지 않으므로(소문자화·구분자 치환) 같은 오프셋으로 자른다.
        if len(p_abs) == len(p_n):
            return p_abs[len(root_n) + 1:]
        return p_n[len(root_n) + 1:]
    return None


def is_main_tree(tree):
    """경로에 .claude/worktrees/ 가 없으면 메인 트리로 본다 (명세 4장)."""
    return "/.claude/worktrees/" not in (normalize_path(tree) + "/")


def main_tree_of(tree):
    """워크트리면 그 메인 트리 경로, 아니면 자기 자신(정규화)."""
    n = normalize_path(tree)
    idx = n.find("/.claude/worktrees/")
    return n[:idx] if idx >= 0 else n


def project_main_root(env=None, cwd=None):
    """CrimeScene 프로젝트의 메인 트리. CLAUDE_PROJECT_DIR(없으면 cwd)의 저장소 루트에서 구한다."""
    env = os.environ if env is None else env
    base = env.get("CLAUDE_PROJECT_DIR") or cwd or os.getcwd()
    root = find_repo_root(base) or normalize_path(base)
    return main_tree_of(root)


def is_project_tree(tree, env=None, cwd=None):
    """대상 트리가 프로젝트 저장소(메인 트리 또는 그 .claude/worktrees/*)인지 (F12)."""
    return main_tree_of(tree) == project_main_root(env, cwd)


def match_path(rel, pattern):
    """상대 경로 하나를 패턴 하나와 비교한다.

    'Dir/**' 또는 'Dir/' 는 폴더 접두어, '*' 가 있으면 fnmatch, 그 외는 정확히 일치.
    """
    rel = normalize_pattern(rel)
    pat = normalize_pattern(pattern)
    if pat.endswith("/**"):
        prefix = pat[:-3]
        return rel == prefix or rel.startswith(prefix + "/")
    if pat.endswith("/"):
        prefix = pat[:-1]
        return rel == prefix or rel.startswith(prefix + "/")
    if "*" in pat or "?" in pat:
        return fnmatch.fnmatchcase(rel, pat)
    return rel == pat


def match_any(rel, patterns):
    return any(match_path(rel, p) for p in (patterns or []))


# ---------------------------------------------------------------------------
# 설정
# ---------------------------------------------------------------------------
def _merge(base, override):
    if isinstance(base, dict) and isinstance(override, dict):
        out = dict(base)
        for k, v in override.items():
            out[k] = _merge(base.get(k), v) if k in base else v
        return out
    return override


def _read_json(path):
    try:
        with open(path, "r", encoding="utf-8") as f:
            return json.load(f)
    except (OSError, ValueError):
        return None


def load_config(cwd=None):
    """harness.json(훅 옆) 을 기본으로, 대상 트리의 harness.json·harness.local.json 을 덮어쓴다."""
    cfg = _read_json(os.path.join(CLAUDE_DIR, CONFIG_NAME)) or {}
    base_path = normalize_path(os.path.join(CLAUDE_DIR, CONFIG_NAME))
    root = find_repo_root(cwd) if cwd else None
    if root:
        for name in (CONFIG_NAME, LOCAL_CONFIG_NAME):
            p = os.path.join(root, ".claude", name)
            if os.path.isfile(p) and normalize_path(p) != base_path:
                extra = _read_json(p)
                if isinstance(extra, dict):
                    cfg = _merge(cfg, extra)
    local_here = os.path.join(CLAUDE_DIR, LOCAL_CONFIG_NAME)
    if os.path.isfile(local_here) and (not root or normalize_path(os.path.join(root, ".claude", LOCAL_CONFIG_NAME)) != normalize_path(local_here)):
        extra = _read_json(local_here)
        if isinstance(extra, dict):
            cfg = _merge(cfg, extra)
    return cfg


def cfg_secret_extensions(cfg):
    exts = cfg.get("secret_extensions")
    if not isinstance(exts, list):
        exts = DEFAULT_SECRET_EXTENSIONS
    return [str(e).lower() for e in exts]


def cfg_shell_tools(cfg):
    tools = cfg.get("shell_tools")
    return tools if isinstance(tools, dict) else dict(DEFAULT_SHELL_TOOLS)


def cfg_roles(cfg):
    """역할 키 목록. 정본은 harness.json 의 `roles` 키 순서다 (명세 2-2)."""
    roles = (cfg or {}).get("roles")
    if isinstance(roles, dict) and roles:
        return tuple(str(k) for k in roles)
    return tuple(DEFAULT_ROLES)


def cfg_role_label(cfg, role):
    """역할의 표시 이름. `role_labels` 에 없으면 키 문자열을 그대로 쓴다 (명세 2-2)."""
    if not role:
        return role
    role = str(role)
    labels = (cfg or {}).get("role_labels")
    if isinstance(labels, dict):
        value = labels.get(role)
        return str(value) if value else role
    return DEFAULT_ROLE_LABELS.get(role, role)


def cfg_config_errors(cfg):
    """설정 자체의 모순. 차단하지 않고 로그에만 남긴다 (명세 2-2)."""
    errors = []
    prefixes = (cfg or {}).get("role_prefixes")
    if isinstance(prefixes, dict):
        roles = cfg_roles(cfg)
        unknown = [k for k in prefixes if k not in roles]
        if unknown:
            errors.append("harness.json: role_prefixes 에만 있고 roles 에 없는 역할: {0}".format(", ".join(sorted(unknown))))
    return errors


def declare_hint(cfg=None):
    """R0 안내 문구. harness.json 의 role_declare_hint 로 조립한다 (명세 2-4)."""
    cfg = cfg or {}
    roles = cfg_roles(cfg)
    hints = cfg.get("role_declare_hint")
    parts = []
    if isinstance(hints, dict):
        parts = ["`{0}`".format(hints[r]) for r in roles if hints.get(r)]
    if not parts:
        return DEFAULT_DECLARE_HINT
    return (
        "역할 선언 방법: 첫 메시지를 {parts} 으로 시작하거나, Bash 로 "
        "`python .claude/hooks/role.py <{keys}>` 을 실행한다."
    ).format(parts=" / ".join(parts), keys="|".join(roles))


def harness_enabled(cwd):
    """대상 트리(또는 그 메인 트리)에 .claude/harness.json 이 있을 때만 훅이 동작한다 (명세 4장).

    워크트리에는 브랜치에 따라 설정이 없을 수 있으므로 메인 트리도 함께 본다.
    설정이 없는 저장소에서는 훅이 아무 검사도 하지 않고 통과한다(로그도 남기지 않는다).
    """
    root = find_repo_root(cwd)
    if not root:
        return False
    for tree in (root, main_tree_of(root)):
        if os.path.isfile(os.path.join(tree, ".claude", CONFIG_NAME)):
            return True
    return False


# ---------------------------------------------------------------------------
# git / gh
# ---------------------------------------------------------------------------
def _git_executable():
    return shutil.which("git") or "git"


def _run(cmd, cwd=None, timeout=_GIT_TIMEOUT):
    try:
        r = subprocess.run(
            cmd, cwd=cwd or None, capture_output=True, timeout=timeout,
            stdin=subprocess.DEVNULL,
        )
    except (OSError, subprocess.SubprocessError) as e:
        _error("{0} 실행 실패: {1}".format(" ".join(os.path.basename(str(c)) for c in cmd[:5]), e.__class__.__name__))
        return None, b""
    return r.returncode, r.stdout


def current_branch(tree):
    """대상 트리의 현재 브랜치 이름. 실패하면 None (detached 는 'HEAD')."""
    code, out = _run([_git_executable(), "-C", tree, "rev-parse", "--abbrev-ref", "HEAD"])
    if code != 0:
        if code is not None:
            _error("git rev-parse --abbrev-ref HEAD 실패(exit {0}): {1}".format(code, tree))
        return None
    return out.decode("utf-8", "replace").strip() or None


def staged_files(tree, include_unstaged=False):
    """스테이징된 파일 목록(저장소 루트 기준 상대 경로). git 실패면 None."""
    files = []
    code, out = _run([_git_executable(), "-C", tree, "diff", "--cached", "--name-only", "-z"])
    if code != 0:
        if code is not None:
            _error("git diff --cached 실패(exit {0}): {1}".format(code, tree))
        return None
    files += [f for f in out.decode("utf-8", "replace").split("\0") if f]
    if include_unstaged:
        code, out = _run([_git_executable(), "-C", tree, "diff", "--name-only", "-z"])
        if code != 0:
            if code is not None:
                _error("git diff 실패(exit {0}): {1}".format(code, tree))
            return None
        files += [f for f in out.decode("utf-8", "replace").split("\0") if f]
    return files


def status_paths(tree, tracked_only=False):
    """`git status --porcelain -z` 의 경로 목록(루트 기준). 실패면 None. `git add .`/-A/-u 의 대상(F2)."""
    code, out = _run([_git_executable(), "-C", tree, "status", "--porcelain", "-z"])
    if code != 0:
        if code is not None:
            _error("git status --porcelain 실패(exit {0}): {1}".format(code, tree))
        return None
    entries = out.decode("utf-8", "replace").split("\0")
    paths = []
    i = 0
    while i < len(entries):
        e = entries[i]
        i += 1
        if len(e) < 4:
            continue
        x, path = e[0], e[3:]
        if x in "RC":
            i += 1  # 이름 변경은 다음 항목이 원래 경로
        if tracked_only and x == "?":
            continue
        paths.append(path)
    return paths


def _gh_executable():
    exe = shutil.which("gh")
    if exe:
        return exe
    fallback = r"C:\Program Files\GitHub CLI\gh.exe"
    return fallback if os.path.isfile(fallback) else "gh"


def gh_pr_info(number, cwd=None):
    """gh pr view <n> --json files,headRefName,baseRefName 결과(dict). 실패하면 None."""
    code, out = _run(
        [_gh_executable(), "pr", "view", str(number), "--json", "files,headRefName,baseRefName"],
        cwd=cwd, timeout=_GH_TIMEOUT,
    )
    if code != 0:
        if code is not None:
            _error("gh pr view {0} 실패(exit {1})".format(number, code))
        return None
    try:
        return json.loads(out.decode("utf-8", "replace"))
    except ValueError:
        _error("gh pr view {0} 응답이 JSON 이 아님".format(number))
        return None


# ---------------------------------------------------------------------------
# 역할·세션·해제 토큰·로그·통합 잠금 (모두 <트리>/.claude/ 아래)
# ---------------------------------------------------------------------------
def claude_dir(cwd):
    root = find_repo_root(cwd) or normalize_path(cwd)
    return os.path.join(root, ".claude")


def _state_path(cwd, name):
    return os.path.join(claude_dir(cwd), name)


def _safe_session_id(session_id):
    """세션 ID 를 파일 이름으로 쓸 수 있게 만든다. 경로 구분자·상위 이동은 통과하지 못한다 (명세 3-1)."""
    safe = re.sub(r"[^A-Za-z0-9_-]", "_", str(session_id or ""))
    return safe or "unknown"


def roles_dir(cwd):
    return os.path.join(claude_dir(cwd), ROLE_DIR_NAME)


def role_path(cwd, session_id):
    return os.path.join(roles_dir(cwd), _safe_session_id(session_id) + ".json")


def _old_role_file(cwd, session_id):
    """옛 <트리>/.claude/.role. 적힌 세션 ID 가 같을 때만 유효로 본다 (명세 3-3)."""
    if session_id is None:
        return None
    data = _read_json(_state_path(cwd, OLD_ROLE_FILE))
    if isinstance(data, dict) and data.get("session_id") == session_id:
        return data
    return None


def read_role_file(cwd, session_id=None):
    """세션의 역할 파일 내용. session_id 를 안 주면 .session 에서 읽는다 (명세 3-2)."""
    sid = read_session(cwd) if session_id is None else session_id
    data = _read_json(role_path(cwd, sid))
    if isinstance(data, dict):
        return data
    return _old_role_file(cwd, sid)


def read_role(cwd, session_id):
    """세션 ID 가 일치할 때만 역할을 돌려준다. 아니면 None(미선언)."""
    data = read_role_file(cwd, session_id)
    if not data:
        return None
    if data.get("session_id") != session_id:
        return None
    role = data.get("role")
    return role if role in cfg_roles(load_config(cwd)) else None


def _prune_role_files(d, keep=MAX_ROLE_FILES):
    """roles/ 가 계속 쌓이지 않게 오래된 것(수정 시각 기준)부터 지운다 (명세 3-4)."""
    try:
        paths = [os.path.join(d, n) for n in os.listdir(d) if n.endswith(".json")]
    except OSError:
        return
    if len(paths) <= keep:
        return
    def _mtime(p):
        try:
            return os.path.getmtime(p)
        except OSError:
            return 0.0
    paths.sort(key=lambda p: (_mtime(p), p))
    for p in paths[:len(paths) - keep]:
        try:
            os.remove(p)
        except OSError:
            pass


def write_role(cwd, role, session_id):
    d = roles_dir(cwd)
    os.makedirs(d, exist_ok=True)
    payload = {
        "role": role,
        "session_id": session_id,
        "declared_at": datetime.datetime.now().isoformat(timespec="seconds"),
    }
    with open(role_path(cwd, session_id), "w", encoding="utf-8") as f:
        json.dump(payload, f, ensure_ascii=False)
    _prune_role_files(d)
    return payload


def clear_role(cwd, session_id=None):
    """자기 세션의 역할 파일만 지운다. 같은 세션의 옛 .role 이 남아 있으면 그것도 지운다 (명세 3-4)."""
    sid = read_session(cwd) if session_id is None else session_id
    removed = False
    try:
        os.remove(role_path(cwd, sid))
        removed = True
    except OSError:
        pass
    if _old_role_file(cwd, sid):
        try:
            os.remove(_state_path(cwd, OLD_ROLE_FILE))
            removed = True
        except OSError:
            pass
    return removed


def read_session(cwd):
    try:
        with open(_state_path(cwd, ".session"), "r", encoding="utf-8") as f:
            return f.read().strip() or None
    except OSError:
        return None


def write_session(cwd, session_id):
    d = claude_dir(cwd)
    os.makedirs(d, exist_ok=True)
    with open(os.path.join(d, ".session"), "w", encoding="utf-8") as f:
        f.write(session_id or "")


def _read_overrides(cwd):
    data = _read_json(_state_path(cwd, ".override"))
    return data if isinstance(data, list) else []


def _write_overrides(cwd, items):
    d = claude_dir(cwd)
    os.makedirs(d, exist_ok=True)
    path = os.path.join(d, ".override")
    if items:
        with open(path, "w", encoding="utf-8") as f:
            json.dump(items, f, ensure_ascii=False)
    else:
        try:
            os.remove(path)
        except OSError:
            pass


def add_override(cwd, env_name):
    items = _read_overrides(cwd)
    items.append({"env": env_name, "added_at": datetime.datetime.now().isoformat(timespec="seconds")})
    _write_overrides(cwd, items)


def has_override(cwd, env_name):
    return any(isinstance(it, dict) and it.get("env") == env_name for it in _read_overrides(cwd))


def take_override(cwd, env_name):
    """1회용 토큰이 있으면 소비(삭제)하고 True."""
    items = _read_overrides(cwd)
    for i, it in enumerate(items):
        if isinstance(it, dict) and it.get("env") == env_name:
            del items[i]
            _write_overrides(cwd, items)
            return True
    return False


def lock_path(main_root, cfg=None):
    rel = (cfg or {}).get("integration_lock") or DEFAULT_INTEGRATION_LOCK
    return os.path.join(main_root, *str(rel).replace("\\", "/").split("/"))


def read_integration_lock(cwd, cfg=None):
    """cwd 가 속한 프로젝트 메인 트리의 통합 잠금(dict). 없으면 None (R5)."""
    cfg = cfg if cfg is not None else load_config(cwd)
    root = find_repo_root(cwd) or normalize_path(cwd)
    data = _read_json(lock_path(main_tree_of(root), cfg))
    return data if isinstance(data, dict) else None


def write_integration_lock(main_root, cfg, branch, session_id, tree=None):
    path = lock_path(main_root, cfg)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    payload = {
        "branch": branch,
        "session_id": session_id or "",
        "tree": tree or main_root,
        "at": datetime.datetime.now().isoformat(timespec="seconds"),
    }
    with open(path, "w", encoding="utf-8") as f:
        json.dump(payload, f, ensure_ascii=False)
    return payload


def clear_integration_lock(main_root, cfg):
    try:
        os.remove(lock_path(main_root, cfg))
        return True
    except OSError:
        return False


def lock_notice(data):
    """SessionStart·UserPromptSubmit 훅이 컨텍스트로 출력할 안내문 (R5)."""
    return (
        "[하네스] 메인 트리가 통합 중이다(브랜치 `{b}`, 세션 {sid}, {at}). 통합 세션이 main 으로 돌아올 때까지 "
        "메인 트리에서 커밋하지 않는다(GitHub Desktop 포함). 손댈 일이 있으면 통합 세션에 말해 그 세션이 커밋한다(CLAUDE.md 6-6)."
    ).format(b=data.get("branch") or "?", sid=(data.get("session_id") or "-")[:8], at=data.get("at") or "-")


def log(cwd, session_id, role, tool, target, verdict, rule=None, note=""):
    """한 줄 로그: 시각, 세션 앞 8자, 역할, 도구, 대상, 판정, 규칙, 비고."""
    try:
        d = claude_dir(cwd)
        os.makedirs(d, exist_ok=True)
        target = str(target).replace("\n", " ")
        if len(target) > 120:
            target = target[:117] + "..."
        line = "{ts}\t{sid}\t{role}\t{tool}\t{target}\t{verdict}\t{rule}\t{note}\n".format(
            ts=datetime.datetime.now().isoformat(timespec="seconds"),
            sid=(session_id or "-")[:8], role=role or "-", tool=tool,
            target=target, verdict=verdict, rule=rule or "-", note=str(note).replace("\n", " "),
        )
        with open(os.path.join(d, "harness.log"), "a", encoding="utf-8") as f:
            f.write(line)
    except OSError:
        pass


# ---------------------------------------------------------------------------
# 판정
# ---------------------------------------------------------------------------
def _released(rule_env, env, cwd):
    """규칙별 해제 변수(값 1) 또는 1회용 토큰이 있으면 True. 토큰은 여기서 소비하지 않는다(F11)."""
    if not rule_env:
        return False
    if str(env.get(rule_env, "")).strip() == "1":
        return True
    if has_override(cwd, rule_env):
        _CTX.setdefault("pending_overrides", []).append(rule_env)
        return True
    return False


def _consume_pending(cwd):
    for name in dict.fromkeys(_CTX.get("pending_overrides") or []):
        take_override(cwd, name)


def _role_name(role):
    """역할 표시 이름. 판정 중이면 그 설정의 role_labels 를 쓴다 (명세 2-3)."""
    if not role:
        return "미선언"
    return cfg_role_label(_CTX.get("cfg") or {}, role)


def _block(rule, message):
    return False, rule, message


def _allow(rule=None, note=""):
    return True, rule, note


def decide(role, action, target, cwd, env=None, session_id=None, shell="bash"):
    """판정 진입점.

    role: 'brain'|'s2'|'s3'|'integration'|None(미선언)
    action: 'edit'(target = 파일 경로), 'shell'(target = 명령 문자열, shell = 'bash'|'powershell'), 'spawn'(칩 배포)
    반환: (allow, rule_id, message). 허용이면 message 는 로그용 비고(대개 빈 문자열).
    """
    env = os.environ if env is None else env
    _ctx_reset(session_id)
    _CTX["session_cwd"] = cwd
    if str(env.get("HARNESS_DISABLE", "")).strip() == "1":
        return _allow(None, "HARNESS_DISABLE")
    if not harness_enabled(cwd):
        return _allow(None, "harness.json 없음")
    cfg = load_config(cwd)
    _CTX["cfg"] = cfg
    if action == "edit":
        r = _decide_edit(role, target, cwd, cfg, env)
    elif action == "shell":
        r = _decide_shell(role, target, cwd, cfg, env, shell)
    elif action == "spawn":
        r = _decide_spawn(role)
    else:
        r = _allow()
    if r[0]:
        _consume_pending(cwd)
    return r


# ---- 칩 배포 (R4) ------------------------------------------------------------
def _decide_spawn(role):
    if role == "brain":
        return _allow()
    return _block("R4", (
        "차단(R4): 칩 배포(spawn_task)는 브레인 세션만 한다(CLAUDE.md 2장). {label} 세션은 후속 세션이 필요하면 "
        "보고서나 인계 요약에 적어 브레인에 요청한다. 해제: HARNESS_DISABLE=1."
    ).format(label=_role_name(role)))


# ---- 편집 (명세 3장) --------------------------------------------------------
def _is_serialized_asset(rel):
    ext = os.path.splitext(rel)[1].lower()
    if ext in (".unity", ".prefab", ".meta"):
        return True
    if ext == ".asset":
        dirs = rel.lower().split("/")[:-1]
        return not any(d in ("scripts", "editor", "plugins") for d in dirs)
    return False


def _is_secret(rel, cfg):
    base = os.path.basename(rel).lower()
    if base == ".env" or base.startswith(".env"):
        return True
    return os.path.splitext(base)[1] in cfg_secret_extensions(cfg)


def _decide_edit(role, target, cwd, cfg, env):
    p = _abs_path(target, cwd)
    root = find_repo_root(p)
    if root is None or not is_project_tree(root, env, cwd):
        return _allow(None, "저장소 밖")
    rel = rel_path(root, p)
    if rel is None:
        return _allow(None, "저장소 밖")

    # 공통 규칙이 해제 변수(또는 1회용 토큰)로 풀린 경우, 코드를 만지는 역할(s2·integration)만 역할별 경로 검사(R1·R3)를 건너뛴다.
    # brain·s3·미선언은 해제 변수가 있어도 R1(R0)을 유지한다 (12-3 (1)).
    released_rule = None

    # C1 직렬화 파일
    if _is_serialized_asset(rel):
        if _released(RULE_ENV["C1"], env, cwd):
            released_rule = "C1"
        else:
            return _block("C1", (
                "차단(C1): `{rel}` 은 Unity 직렬화 파일(.unity/.prefab/.meta/.asset)이라 텍스트 편집을 금지한다. "
                "씬·프리팹 변경은 Unity MCP 의 manage_scene, manage_gameobject, manage_prefabs 도구로 하고, "
                "인스펙터 연결이 필요하면 보고서에 적어 통합 세션에 넘긴다. "
                "해제: HARNESS_ALLOW_SCENE_EDIT=1."
            ).format(rel=rel))

    # C2 팀원 폴더
    if match_any(rel, cfg.get("team_paths")):
        if _released(RULE_ENV["C2"], env, cwd):
            released_rule = released_rule or "C2"
        else:
            return _block("C2", (
                "차단(C2): `{rel}` 은 팀원 폴더다. 이 저장소의 Claude 는 Assets/Jeong 밖의 스크립트·프리팹·씬을 수정하지 않는다(CLAUDE.md 6-2). "
                "필요한 변경은 파일·줄·이유를 Docs/Reviews 보고서에 수정 권고로 적어 팀에 전달한다. "
                "해제: HARNESS_ALLOW_TEAM_PATHS=1."
            ).format(rel=rel))

    # C3 프로젝트 공유 설정
    if match_any(rel, cfg.get("project_config_paths")):
        if _released(RULE_ENV["C3"], env, cwd):
            released_rule = released_rule or "C3"
        else:
            return _block("C3", (
                "차단(C3): `{rel}` 은 Packages/ProjectSettings/UserSettings/Library 아래 팀 공유 설정이다. "
                "manifest.json 등의 변경은 팀 공유 후 별도로 커밋한다(CLAUDE.md 6-1). "
                "해제: HARNESS_ALLOW_PROJECT_CONFIG=1."
            ).format(rel=rel))

    # C4 비밀 파일 (.env*, .pem, .ppk)
    if _is_secret(rel, cfg):
        return _block("C4", (
            "차단(C4): `{rel}` 은 비밀 파일(.env, .pem, .ppk)이다. Claude 세션은 이 파일을 읽거나 쓰지 않는다. "
            "값 변경·키 배치는 사용자가 직접 한다. 해제 변수 없음."
        ).format(rel=rel))

    # 미선언
    if role is None:
        return _block("R0", (
            "차단(R0): 이 세션은 역할이 선언되지 않아 저장소 안 편집을 할 수 없다(`{rel}`). "
            "{hint} 해제: HARNESS_DISABLE=1."
        ).format(rel=rel, hint=declare_hint(cfg)))

    roles_cfg = cfg.get("roles") or {}
    rcfg = roles_cfg.get(role) or {}

    # S2 는 자기 워크트리 안에서만 편집한다 (명세 2-1 "워크트리 안"). 기준은 세션 cwd (cd 로 옮긴 경로가 아님).
    if role == "s2":
        own_root = find_repo_root(_CTX.get("session_cwd") or cwd)
        if own_root and normalize_path(own_root) != normalize_path(root):
            return _block("R2", (
                "차단(R2): S2 세션은 자기 워크트리 안에서만 편집한다. `{p}` 는 다른 트리(메인 트리 또는 다른 워크트리)의 파일이다. "
                "메인 트리 적용은 검증(S3) 뒤 통합 세션이 한다. 해제: HARNESS_DISABLE=1."
            ).format(p=p))

    if released_rule and role in ("s2", "integration"):
        return _allow(released_rule, "해제 변수로 통과")

    allowed = list(rcfg.get("edit_allow") or [])
    if rcfg.get("shared_paths", False):
        allowed += list(cfg.get("shared_paths") or [])
    if not match_any(rel, allowed):
        hints = {
            "brain": "브레인은 Docs/ 와 CLAUDE.md, .claude 설정만 쓴다. 코드·씬 변경은 명세(Docs/Specs)로 S2 세션에 넘긴다(CLAUDE.md 2장).",
            "s2": "S2 는 Assets/Jeong, Assets/Tests, Server, Docs/Reviews, .claude/hooks 만 쓴다. 명세·CLAUDE.md 변경은 브레인, 씬·프리팹·인스펙터 연결은 보고서에 적어 통합 세션에 넘긴다.",
            "s3": "S3 는 Docs/Reviews 보고서만 쓴다. 결함은 파일·줄·이유를 보고서에 적고 수정은 S2 세션에 넘긴다. 재현 스크립트는 스크래치패드에 둔다.",
            "integration": "통합은 Assets/Jeong, Assets/Main, Assets/Tests, Server, Docs, .claude 만 쓴다. CLAUDE.md 규칙 개정은 브레인 세션에 넘긴다(2026-09-11 사례).",
        }
        extra = " 해제 변수({0})는 s2·통합 역할에서만 역할별 경로 검사를 건너뛴다.".format(RULE_ENV.get(released_rule)) if released_rule else ""
        return _block("R1", (
            "차단(R1): {label} 세션은 `{rel}` 을 편집할 수 없다. 허용 경로: {allowed}. {hint}{extra} 해제: HARNESS_DISABLE=1."
        ).format(label=_role_name(role), rel=rel, allowed=", ".join(allowed) or "없음", hint=hints.get(role, ""), extra=extra))

    if role == "integration":
        r = _check_integration_edit_scope(rel, root, cfg, env, cwd)
        if not r[0]:
            return r
    return _allow(released_rule, "해제 변수로 통과" if released_rule else "")


# ---- 통합 명세 (4-3 G8, R3) -----------------------------------------------------
_SPEC_BRANCH_RE = re.compile(r"대상\s*브랜치\s*:\s*`?([^\s`]+)`?")
_LIST_ITEM_RE = re.compile(r"^(?:[-*+]|\d+[.)])\s+(.*)$")


def _iter_integration_specs(tree_root):
    specs_dir = os.path.join(tree_root, "Docs", "Specs")
    try:
        names = sorted(os.listdir(specs_dir))
    except OSError:
        return
    for name in names:
        if name.startswith("Integration_") and name.lower().endswith(".md"):
            yield name, os.path.join(specs_dir, name)


def _read_lines(path):
    try:
        with open(path, "r", encoding="utf-8", errors="replace") as f:
            return f.read().splitlines()
    except OSError:
        return None


def _spec_branches_in(lines):
    out = []
    for line in lines[:40]:
        m = _SPEC_BRANCH_RE.search(line)
        if m:
            out.append(m.group(1))
    return out


def integration_spec_branches(tree_root):
    """Docs/Specs/Integration_*.md 앞 40줄의 `대상 브랜치:` 값 목록 [(파일명, 브랜치)]."""
    found = []
    for name, path in _iter_integration_specs(tree_root):
        lines = _read_lines(path)
        if lines is None:
            continue
        for b in _spec_branches_in(lines):
            found.append((name, b))
    return found


def parse_edit_section(lines, section=DEFAULT_SPEC_EDIT_SECTION):
    """`## 편집 허용 파일` 절의 경로 목록(list 항목 또는 표 첫 칸). 절이 없으면 None (R3)."""
    in_sec = False
    pats = None
    for line in lines:
        s = line.strip()
        if s.startswith("#"):
            title = s.lstrip("#").strip()
            if in_sec:
                break
            if section in title:
                in_sec = True
                pats = []
            continue
        if not in_sec or not s:
            continue
        token = None
        if s.startswith("|"):
            cells = [c.strip() for c in s.strip("|").split("|")]
            first = cells[0] if cells else ""
            if not first or set(first) <= set("-: "):
                continue
            token = first
        else:
            m = _LIST_ITEM_RE.match(s)
            if not m:
                continue
            token = m.group(1).strip()
        bm = re.search(r"`([^`]+)`", token)
        token = bm.group(1) if bm else token.split()[0]
        token = token.strip().rstrip(",;:")
        if token and not token.startswith("(") and token not in ("없음", "-"):
            pats.append(token)
    return pats


def integration_spec_edit_patterns(tree_root, branch, cfg):
    """현재 브랜치를 적은 통합 명세들의 편집 허용 목록 [(파일명, 패턴 목록 또는 None)]."""
    section = cfg.get("spec_edit_section") or DEFAULT_SPEC_EDIT_SECTION
    out = []
    for name, path in _iter_integration_specs(tree_root):
        lines = _read_lines(path)
        if lines is None or branch not in _spec_branches_in(lines):
            continue
        out.append((name, parse_edit_section(lines, section)))
    return out


def _check_integration_edit_scope(rel, root, cfg, env, cwd):
    """R3: integration 은 현재 브랜치 통합 명세의 편집 허용 목록(+Docs/**)만 편집한다."""
    if match_path(rel, "Docs/**"):
        return _allow()
    if _released(RULE_ENV["R3"], env, cwd):
        return _allow("R3", "해제 변수로 통과")
    branch = current_branch(root)
    if not branch:
        return _block("G9", (
            "차단(G9): `{root}` 의 현재 브랜치를 git 으로 읽지 못해(실행 실패·시간 초과) 통합 명세의 편집 허용 목록을 확인할 수 없다. "
            "git 이 PATH 에 있는지 확인한다. 해제: HARNESS_DISABLE=1."
        ).format(root=root))
    specs = integration_spec_edit_patterns(root, branch, cfg)
    patterns = []
    names = []
    for name, pats in specs:
        names.append(name + ("" if pats is not None else "(절 없음)"))
        patterns += pats or []
    if match_any(rel, patterns):
        return _allow()
    return _block("R3", (
        "차단(R3): 통합 세션은 현재 브랜치 `{branch}` 의 통합 명세에 있는 `## {section}` 절의 파일만 편집한다(Docs/** 는 항상 허용). "
        "`{rel}` 은 목록에 없다. 이 브랜치의 명세: {names}. 절이 없으면 Docs/** 만 허용된다. "
        "명세 밖 파일을 고쳐야 하면 브레인 세션에 명세 갱신을 요청한다. 해제: HARNESS_SKIP_SPEC_CHECK=1."
    ).format(branch=branch, section=cfg.get("spec_edit_section") or DEFAULT_SPEC_EDIT_SECTION, rel=rel,
             names=", ".join(names) or "없음"))


# ---- 셸 (명세 4장) ----------------------------------------------------------
def split_command(command, shell="bash"):
    """&&, ||, ;, |, &, 줄바꿈으로 명령을 나눈다. 따옴표·괄호 안은 나누지 않는다.

    bash: 백틱도 따옴표로, `\\` 는 이스케이프. powershell: 백틱이 이스케이프, `{ }` 도 분리.
    """
    ps = shell == "powershell"
    quotes = ("'", '"') if ps else ("'", '"', "`")
    esc = "`" if ps else "\\"
    command = (command or "").replace("\r\n", "\n").replace("\r", "\n")
    segs, buf = [], []
    quote = None
    depth = 0
    i, n = 0, len(command)
    while i < n:
        ch = command[i]
        if quote:
            buf.append(ch)
            if ch == esc and quote == '"' and i + 1 < n:
                buf.append(command[i + 1])
                i += 2
                continue
            if ch == quote:
                quote = None
            i += 1
            continue
        if ch in quotes:
            quote = ch
            buf.append(ch)
            i += 1
            continue
        if ch == esc and i + 1 < n:
            if command[i + 1] == "\n":
                i += 2  # 줄 연속
                continue
            buf.append(ch)
            buf.append(command[i + 1])
            i += 2
            continue
        if ch == "(":
            depth += 1
        elif ch == ")":
            depth = max(0, depth - 1)
        if depth == 0:
            two = command[i:i + 2]
            if two in ("&&", "||"):
                segs.append("".join(buf))
                buf = []
                i += 2
                continue
            if ch in (";", "|", "\n"):
                segs.append("".join(buf))
                buf = []
                i += 1
                continue
            if ch == "&":
                prev = command[i - 1] if i > 0 else ""
                nxt = command[i + 1] if i + 1 < n else ""
                if prev in "<>" or nxt == ">":
                    buf.append(ch)  # 2>&1, &>file
                    i += 1
                    continue
                segs.append("".join(buf))  # 백그라운드 실행 또는 PowerShell 호출 연산자
                buf = []
                i += 1
                continue
            if ps and ch in ("{", "}"):
                segs.append("".join(buf))
                buf = []
                i += 1
                continue
        buf.append(ch)
        i += 1
    segs.append("".join(buf))
    out = []
    for s in segs:
        s = s.strip()
        if not s:
            continue
        if s.startswith("(") and s.endswith(")") and _paren_closes_at_end(s):
            out.extend(split_command(s[1:-1], shell))
        else:
            out.append(s)
    return out


def _paren_closes_at_end(s):
    depth = 0
    for i, ch in enumerate(s):
        if ch == "(":
            depth += 1
        elif ch == ")":
            depth -= 1
            if depth == 0:
                return i == len(s) - 1
    return False


_HEREDOC_TAG_RE = re.compile(r"<<-?\s*(['\"]?)([A-Za-z_][A-Za-z0-9_]*)\1")


def strip_heredocs(text):
    """따옴표 밖의 히어독 본문을 떼어낸다. 반환 (본문 제거한 텍스트, [(히어독이 걸린 줄, 본문)])."""
    out = []
    bodies = []
    i, n = 0, len(text)
    quote = None
    line_start = 0
    while i < n:
        ch = text[i]
        if quote:
            out.append(ch)
            if ch == "\\" and quote == '"' and i + 1 < n:
                out.append(text[i + 1])
                i += 2
                continue
            if ch == quote:
                quote = None
            i += 1
            continue
        if ch in ("'", '"'):
            quote = ch
            out.append(ch)
            i += 1
            continue
        if ch == "\\" and i + 1 < n:
            out.append(ch)
            out.append(text[i + 1])
            i += 2
            continue
        if ch == "\n":
            line_start = len(out) + 1
        if ch == "<" and text.startswith("<<", i) and not text.startswith("<<<", i):
            m = _HEREDOC_TAG_RE.match(text, i)
            if m:
                dash = m.group(0).startswith("<<-")
                term = m.group(2)
                out.extend(m.group(0))
                i = m.end()
                nl = text.find("\n", i)
                if nl < 0:
                    out.extend(text[i:])
                    i = n
                    break
                out.extend(text[i:nl + 1])
                head_line = "".join(out[line_start:]).rstrip("\n")
                j = nl + 1
                body_lines = []
                while j < n:
                    k = text.find("\n", j)
                    line = text[j:k] if k >= 0 else text[j:]
                    j = (k + 1) if k >= 0 else n
                    cmp_line = line.rstrip("\r")
                    if dash:
                        cmp_line = cmp_line.lstrip("\t")
                    if cmp_line == term:
                        break
                    body_lines.append(line)
                bodies.append((head_line, "\n".join(body_lines)))
                i = j
                line_start = len(out)
                continue
        out.append(ch)
        i += 1
    return "".join(out), bodies


def extract_substitutions(seg, shell="bash"):
    """`$( )`(bash 는 백틱·<( )·>( ) 도) 안의 문자열 목록. 작은따옴표 안은 제외."""
    ps = shell == "powershell"
    esc = "`" if ps else "\\"
    out = []
    i, n = 0, len(seg)
    quote = None
    while i < n:
        ch = seg[i]
        if quote == "'":
            if ch == "'":
                quote = None
            i += 1
            continue
        if ch == esc and i + 1 < n:
            i += 2
            continue
        if ch == '"':
            quote = None if quote == '"' else '"'
            i += 1
            continue
        if ch == "'" and quote is None:
            quote = "'"
            i += 1
            continue
        if not ps and ch == "`":
            j = seg.find("`", i + 1)
            if j < 0:
                break
            out.append(seg[i + 1:j])
            i = j + 1
            continue
        opener = (ch == "$" or (not ps and ch in "<>")) and i + 1 < n and seg[i + 1] == "("
        if opener:
            start = i + 2
            j = start
            d = 1
            q = None
            while j < n and d > 0:
                c = seg[j]
                if q:
                    if c == q:
                        q = None
                elif c in ("'", '"'):
                    q = c
                elif c == "(":
                    d += 1
                elif c == ")":
                    d -= 1
                j += 1
            inner = seg[start:j - 1] if d == 0 else seg[start:]
            out.append(inner)
            i = j
            continue
        i += 1
    return out


_LEADING_KEYWORDS = {"{", "}", "then", "do", "else", "elif", "!", "if", "while", "until"}


def _strip_keywords(seg):
    words = seg.split(None, 1)
    while words and words[0] in _LEADING_KEYWORDS:
        seg = words[1] if len(words) > 1 else ""
        words = seg.split(None, 1)
    return seg.strip()


def expand_segments(text, shell="bash", depth=0):
    """분리한 조각 + 치환(`$( )`, 백틱) 안의 조각. 앞의 셸 키워드는 벗긴다 (F6)."""
    segs = []
    for s in split_command(text, shell):
        s = _strip_keywords(s)
        if not s:
            continue
        segs.append(s)
        if depth < _MAX_DEPTH:
            for inner in extract_substitutions(s, shell):
                if shell != "powershell":
                    inner = strip_heredocs(inner)[0]  # `$(cat <<'EOF' ... EOF)` 의 본문은 판정하지 않는다
                segs.extend(expand_segments(inner, shell, depth + 1))
    return segs


def _tokenize_ps(segment):
    toks, buf = [], []
    quote = None
    had = False
    i, n = 0, len(segment)
    while i < n:
        ch = segment[i]
        if quote:
            if ch == quote:
                quote = None
            elif ch == "`" and quote == '"' and i + 1 < n:
                buf.append(segment[i + 1])
                i += 1
            else:
                buf.append(ch)
        elif ch in ("'", '"'):
            quote = ch
            had = True
        elif ch == "`" and i + 1 < n:
            buf.append(segment[i + 1])
            i += 1
        elif ch.isspace():
            if buf or had:
                toks.append("".join(buf))
                buf = []
                had = False
        else:
            buf.append(ch)
        i += 1
    if buf or had:
        toks.append("".join(buf))
    return toks


def tokenize(segment, shell="bash"):
    if shell == "powershell":
        return _tokenize_ps(segment)
    try:
        return shlex.split(segment, posix=True)
    except ValueError:
        return segment.split()


_ENV_ASSIGN_RE = re.compile(r"^[A-Za-z_][A-Za-z0-9_]*=")
_REDIR_RE = re.compile(r"^(\d*|&)(>>|>)(\|)?(.*)$")


def _program(tok):
    name = os.path.basename(tok.replace("\\", "/")).lower()
    if name.endswith(".exe"):
        name = name[:-4]
    return name


def _positionals(args, arg_flags=()):
    out = []
    i = 0
    dd = False
    while i < len(args):
        a = args[i]
        if dd:
            out.append(a)
        elif a == "--":
            dd = True
        elif a.startswith("-") and len(a) > 1:
            if a in arg_flags:
                i += 1
        else:
            out.append(a)
        i += 1
    return out


def _extract_redirects(toks, shell):
    """출력 리다이렉션 대상(쓰기)을 뽑고 나머지 토큰을 돌려준다 (F4)."""
    out, targets = [], []
    i = 0
    while i < len(toks):
        t = toks[i]
        m = _REDIR_RE.match(t)
        if m:
            rest = m.group(4)
            if rest == "" and i + 1 < len(toks):
                rest = toks[i + 1]
                i += 1
            if rest and not rest.startswith("&") and rest.lower() not in ("/dev/null", "nul", "$null") and "$" not in rest:
                targets.append(rest)
            i += 1
            continue
        out.append(t)
        i += 1
    return targets, out


def _decide_shell(role, command, cwd, cfg, env, shell="bash"):
    state = {"cwd": normalize_path(cwd)}
    return _judge_text(role, command or "", state, cfg, env, shell, 0)


def _judge_text(role, text, state, cfg, env, shell, depth):
    if depth > _MAX_DEPTH:
        return _allow()
    bodies = []
    if shell != "powershell":
        text, bodies = strip_heredocs(text)
    note = None
    for seg in expand_segments(text, shell, depth):
        toks = tokenize(seg, shell)
        r = _judge_tokens(role, toks, state, cfg, env, shell, depth, seg)
        if not r[0]:
            return r
        if r[1]:
            note = r
    # 히어독 본문은 판정하지 않는다. 단 셸·인터프리터에 먹이는 본문은 코드이므로 본다.
    for head_line, body in bodies:
        toks = tokenize(head_line, shell)
        toks = [t for t in toks if not _ENV_ASSIGN_RE.match(t)]
        prog = _program(toks[0]) if toks else ""
        if prog in _SHELLS:
            r = _judge_text(role, body, dict(state), cfg, env, "bash", depth + 1)
        elif prog in _PS_SHELLS:
            r = _judge_text(role, body, dict(state), cfg, env, "powershell", depth + 1)
        elif prog in _INTERPRETERS:
            r = _judge_code_string(role, body, state, cfg, env, shell, depth + 1)
        else:
            continue
        if not r[0]:
            return r
    return note or _allow()


_SHELLS = ("bash", "sh", "zsh", "dash", "ksh", "fish")
_PS_SHELLS = ("powershell", "pwsh")
_INTERPRETERS = ("python", "python3", "py", "node", "perl", "ruby", "php")
_WRAPPERS = ("env", "command", "exec", "time", "nohup", "sudo", "doas", "nice", "xargs", "builtin", "timeout", "stdbuf")
_CD_CMDS = ("cd", "pushd", "set-location", "sl", "chdir")
_REMOTE_CMDS = ("ssh", "scp")
_CODE_GIT_RE = re.compile(r"\b(git|gh)\b((?:[\s,'\"\[\]()]+[A-Za-z0-9_./:@+=~\\-]+){1,12})")


def _bash_write_targets(prog, args):
    if prog == "tee":
        return _positionals(args)
    if prog == "sed":
        return _sed_targets(args)
    if prog in ("cp", "mv", "ln", "install"):
        return _dest_targets(args)
    if prog == "touch":
        return _positionals(args, ("-d", "-r", "-t", "--date", "--reference"))
    if prog == "mkdir":
        return _positionals(args, ("-m", "--mode"))
    if prog in ("rmdir", "unlink"):
        return _positionals(args)
    if prog == "truncate":
        return _positionals(args, ("-s", "--size", "-r", "--reference"))
    if prog == "dd":
        return [a[3:] for a in args if a.startswith("of=")]
    return []


_BASH_WRITERS = ("tee", "sed", "cp", "mv", "ln", "install", "touch", "mkdir", "rmdir", "unlink", "truncate", "dd")


def _sed_targets(args):
    inplace = any(a == "--in-place" or a.startswith("--in-place=") or re.match(r"^-[a-zA-Z]*i", a) for a in args)
    if not inplace:
        return []
    has_script_flag = any(a in ("-e", "--expression", "-f", "--file") or a.startswith("--expression=") or a.startswith("--file=") for a in args)
    pos = _positionals(args, ("-e", "--expression", "-f", "--file", "-l", "--line-length"))
    return pos if has_script_flag else pos[1:]


def _dest_targets(args):
    for i, a in enumerate(args):
        if a in ("-t", "--target-directory") and i + 1 < len(args):
            return [args[i + 1]]
        if a.startswith("--target-directory="):
            return [a.split("=", 1)[1]]
    pos = _positionals(args, ("-S", "--suffix"))
    return pos[-1:]


_PS_WRITE_CMDLETS = {
    "set-content": "content", "sc": "content", "add-content": "content", "ac": "content",
    "out-file": "content", "clear-content": "content", "clc": "content", "tee-object": "content", "tee": "content",
    "new-item": "content", "ni": "content",
    "copy-item": "dest", "cp": "dest", "copy": "dest", "cpi": "dest",
    "move-item": "dest", "mv": "dest", "move": "dest", "mi": "dest",
    "rename-item": "dest", "ren": "dest", "rni": "dest",
    "remove-item": "remove", "rm": "remove", "del": "remove", "erase": "remove", "ri": "remove", "rmdir": "remove", "rd": "remove",
}
_PS_VALUE_PARAMS = ("path", "literalpath", "filepath", "destination", "newname", "value", "itemtype", "encoding",
                    "filter", "include", "exclude", "inputobject", "name", "width", "stream", "type")
_PS_PATH_PARAMS = ("path", "literalpath", "filepath", "destination", "newname")


def _ps_parse(args):
    """PowerShell cmdlet 인자를 (이름있는 매개변수 dict, 위치 인자, 스위치 집합) 으로 나눈다."""
    named, pos, switches = {}, [], set()
    i = 0
    while i < len(args):
        a = args[i]
        if a.startswith("-") and len(a) > 1 and not a[1].isdigit():
            name, _, inline = a[1:].partition(":")
            name = name.lower()
            full = next((p for p in _PS_VALUE_PARAMS if p.startswith(name)), None)
            if full:
                if inline:
                    val = inline
                elif i + 1 < len(args):
                    val = args[i + 1]
                    i += 1
                else:
                    val = ""
                named.setdefault(full, []).extend([v.strip() for v in val.split(",") if v.strip()])
            else:
                switches.add(name)
            i += 1
            continue
        pos.append(a)
        i += 1
    return named, pos, switches


def _ps_rule(prog, args):
    """PowerShell 쓰기 cmdlet: (판정, 쓰기 대상 목록)."""
    kind = _PS_WRITE_CMDLETS[prog]
    named, pos, switches = _ps_parse(args)
    if kind == "remove":
        recurse = any(s and "recurse".startswith(s) and len(s) >= 1 and s[0] == "r" for s in switches)
        force = any(s and "force".startswith(s) and s[0] == "f" for s in switches)
        if recurse and force:
            return _block("G2", (
                "차단(G2): `Remove-Item -Recurse -Force` 는 복구할 수 없어 훅이 막는다(`rm -rf` 와 동일). "
                "지울 대상을 사용자에게 알리고 직접 지우게 하거나, git 으로 추적되는 파일이면 `git rm` 을 쓴다. 해제 변수 없음."
            )), []
    targets = []
    for key in _PS_PATH_PARAMS:
        targets += named.get(key, [])
    if kind == "dest":
        targets += pos[-1:] if not (named.get("destination") or named.get("newname")) else pos[:1]
    elif kind == "remove":
        targets += pos
    else:
        targets += pos[:1]
    return _allow(), [t for t in dict.fromkeys(targets) if t and "$" not in t]


def _judge_write(role, path, base_cwd, cfg, env, desc):
    r = _decide_edit(role, path, base_cwd, cfg, env)
    if not r[0]:
        return _block(r[1], "(셸 파일 쓰기 `{0}`) {1}".format(desc[:80], r[2]))
    return r


def _judge_tokens(role, toks, state, cfg, env, shell, depth, seg=""):
    toks = list(toks)
    while toks and _ENV_ASSIGN_RE.match(toks[0]):
        toks.pop(0)
    while toks and toks[0] in ("&", "&&"):
        toks.pop(0)
    if not toks:
        return _allow()
    targets, toks = _extract_redirects(toks, shell)
    note = None
    r = _allow()
    if toks:
        prog = _program(toks[0])
        args = toks[1:]
        if prog in _CD_CMDS:
            named, pos, _ = _ps_parse(args) if shell == "powershell" else ({}, _positionals(args), set())
            dest = (named.get("path") or named.get("literalpath") or pos or [None])[0]
            if dest and "$" not in dest:
                state["cwd"] = normalize_path(dest, base=state["cwd"])
        elif prog in _WRAPPERS:
            r = _judge_wrapper(role, prog, args, state, cfg, env, shell, depth)
        elif prog in _SHELLS:
            r = _judge_shell_c(role, args, state, cfg, env, "bash", depth)
        elif prog in _PS_SHELLS:
            r = _judge_shell_c(role, args, state, cfg, env, "powershell", depth)
        elif prog in _INTERPRETERS:
            r = _judge_interpreter(role, prog, args, state, cfg, env, shell, depth)
        elif prog == "eval":
            r = _judge_text(role, " ".join(args), state, cfg, env, shell, depth + 1)
        elif prog == "npm":
            r = _judge_npm(role, args, state, cfg, env, depth)
        elif prog == "git":
            r = _rule_git(role, args, state, cfg, env)
        elif prog == "gh":
            r = _rule_gh(role, args, state, cfg, env)
        elif prog in _REMOTE_CMDS:
            r = _rule_ssh(role, prog, args, cfg)  # 12-4 G11
        elif shell == "powershell" and prog in _PS_WRITE_CMDLETS:
            r, more = _ps_rule(prog, args)
            targets += more
        elif prog == "rm":
            r = _rule_rm(args)
            targets += _positionals(args)
        elif prog in _BASH_WRITERS:
            targets += _bash_write_targets(prog, args)
        if not r[0]:
            return r
        if r[1]:
            note = r
    for t in targets:
        if t == "-" or "$" in t:
            continue  # 표준 출력 또는 확장하지 않은 변수 경로(훅이 값을 모른다)
        rt = _judge_write(role, t, state["cwd"], cfg, env, seg)
        if not rt[0]:
            return rt
    return note or _allow()


def _judge_wrapper(role, prog, args, state, cfg, env, shell, depth):
    """env/command/exec/time/nohup/sudo/nice/xargs/timeout 뒤의 명령을 다시 판정한다 (F5)."""
    arg_flags = {
        "env": ("-u", "--unset", "-C", "--chdir", "-S", "--split-string"),
        "sudo": ("-u", "-g", "-h", "-p", "-r", "-t", "-C", "-U"),
        "nice": ("-n", "--adjustment"),
        "exec": ("-a",),
        "time": ("-f", "-o", "--format", "--output"),
        "xargs": ("-I", "-n", "-P", "-L", "-s", "-d", "-a", "-E", "-i", "--max-args", "--max-procs", "--delimiter", "--arg-file", "--replace"),
        "timeout": ("-s", "--signal", "-k", "--kill-after"),
        "stdbuf": ("-i", "-o", "-e"),
    }.get(prog, ())
    if prog == "command" and any(a in ("-v", "-V") for a in args):
        return _allow()
    rest = list(args)
    i = 0
    while i < len(rest):
        a = rest[i]
        if a == "--":
            i += 1
            break
        if _ENV_ASSIGN_RE.match(a) and prog == "env":
            i += 1
            continue
        if a.startswith("-") and len(a) > 1:
            i += 2 if a in arg_flags else 1
            continue
        if prog == "timeout" and re.match(r"^\d+(\.\d+)?[smhd]?$", a):
            i += 1
            continue
        break
    rest = rest[i:]
    if not rest:
        return _allow()
    if prog == "xargs" and _program(rest[0]) in ("git", "gh") and len(rest) == 1:
        return _block("G7", (
            "차단(G7): `xargs {0}` 처럼 서브커맨드를 표준 입력으로 숨기면 훅이 판정할 수 없다. "
            "`{0} <서브커맨드> ...` 를 직접 쓴다. 해제: HARNESS_DISABLE=1."
        ).format(rest[0]))
    return _judge_tokens(role, rest, state, cfg, env, shell, depth + 1, " ".join(rest))


def _judge_shell_c(role, args, state, cfg, env, sub_shell, depth):
    """`bash -c "<문자열>"`, `powershell -Command "<문자열>"` 의 문자열을 재귀 판정한다."""
    for i, a in enumerate(args):
        is_c = (sub_shell == "bash" and re.match(r"^-[a-zA-Z]*c[a-zA-Z]*$", a)) or \
               (sub_shell == "powershell" and a.lower() in ("-c", "-command", "-com", "-comm", "-comma", "-comman"))
        if is_c and i + 1 < len(args):
            text = " ".join(args[i + 1:]) if sub_shell == "powershell" else args[i + 1]
            return _judge_text(role, text, dict(state), cfg, env, sub_shell, depth + 1)
    return _allow()


def _judge_interpreter(role, prog, args, state, cfg, env, shell, depth):
    flags = ("-c",) if prog.startswith("py") else ("-e", "--eval", "-r")
    for i, a in enumerate(args):
        if a in flags and i + 1 < len(args):
            return _judge_code_string(role, args[i + 1], state, cfg, env, shell, depth + 1)
    return _allow()


def _judge_code_string(role, code, state, cfg, env, shell, depth):
    """python -c 등 코드 문자열에서 git/gh 호출로 보이는 부분을 뽑아 판정한다 (F5, 보수적)."""
    if depth > _MAX_DEPTH:
        return _allow()
    for m in _CODE_GIT_RE.finditer(code):
        words = re.findall(r"[A-Za-z0-9_./:@+=~\\-]+", m.group(2))
        pseudo = [m.group(1)] + words
        r = _judge_tokens(role, pseudo, dict(state), cfg, env, "bash", depth + 1, " ".join(pseudo))
        if not r[0]:
            return _block(r[1], "(코드 문자열 안 `{0}`) {1}".format(" ".join(pseudo)[:60], r[2]))
    return _allow()


def _find_package_json(start):
    cur = normalize_path(start)
    for _ in range(8):
        p = os.path.join(cur, "package.json")
        if os.path.isfile(p):
            data = _read_json(p)
            return (data if isinstance(data, dict) else {}), cur
        parent = os.path.dirname(cur)
        if not parent or parent == cur:
            break
        cur = parent
    return None, None


def _judge_npm(role, args, state, cfg, env, depth):
    """`npm run <script>` 는 package.json 의 스크립트 문자열을 판정한다. 없으면 통과 (F5)."""
    if not args:
        return _allow()
    sub, rest = args[0], args[1:]
    prefix = None
    script = None
    i = 0
    while i < len(rest):
        a = rest[i]
        if a in ("--prefix", "-C") and i + 1 < len(rest):
            prefix = rest[i + 1]
            i += 2
            continue
        if a.startswith("--prefix="):
            prefix = a.split("=", 1)[1]
        elif a == "--":
            break
        elif not a.startswith("-") and script is None:
            script = a
        i += 1
    if sub in ("run", "run-script"):
        name = script
    elif sub in ("test", "t", "tst", "start", "stop", "restart"):
        name = {"t": "test", "tst": "test"}.get(sub, sub)
    else:
        return _allow()
    if not name:
        return _allow()
    pkg, pkg_dir = _find_package_json(normalize_path(prefix, base=state["cwd"]) if prefix else state["cwd"])
    if not pkg:
        return _allow()
    cmd = (pkg.get("scripts") or {}).get(name)
    if not isinstance(cmd, str) or not cmd.strip():
        return _allow()
    return _judge_text(role, cmd, {"cwd": pkg_dir}, cfg, env, "bash", depth + 1)


def _rule_rm(args):
    flags = [a for a in args if a.startswith("-")]
    recursive = any(a in ("-r", "-R", "--recursive") or (a.startswith("-") and not a.startswith("--") and ("r" in a[1:] or "R" in a[1:])) for a in flags)
    force = any(a == "--force" or (a.startswith("-") and not a.startswith("--") and "f" in a[1:]) for a in flags)
    if recursive and force:
        return _block("G2", (
            "차단(G2): `rm -rf` 는 복구할 수 없어 permissions.deny 와 훅이 이중으로 막는다. "
            "지울 대상을 사용자에게 알리고 직접 지우게 하거나, git 으로 추적되는 파일이면 `git rm` 을 쓴다. 해제 변수 없음."
        ))
    return _allow()


def _parse_git(args):
    """git 전역 옵션에서 -C <경로> 를 뽑고 (경로, 서브커맨드, 나머지) 를 돌려준다."""
    c_path = None
    i = 0
    while i < len(args):
        a = args[i]
        if a == "-C" and i + 1 < len(args):
            c_path = args[i + 1]
            i += 2
            continue
        if a.startswith("-C") and len(a) > 2:
            c_path = a[2:]
            i += 1
            continue
        if a in ("-c", "--git-dir", "--work-tree", "--namespace", "--exec-path") and i + 1 < len(args):
            i += 2
            continue
        if a.startswith("-"):
            i += 1
            continue
        return c_path, a, args[i + 1:]
    return c_path, None, []


def _role_git_perm(cfg, role, key):
    roles_cfg = cfg.get("roles") or {}
    return ((roles_cfg.get(role) or {}).get("git") or {}).get(key, "deny") if role else "deny"


def _perm_ok(perm, branch, tree_root):
    """역할별 git 권한 키워드를 해석한다."""
    branch = branch or ""
    if perm == "allow":
        return True
    if perm == "not-main":
        return branch != "main"
    if perm == "docs-worktree":
        return branch.startswith("docs/") and not is_main_tree(tree_root) and os.path.basename(tree_root).lower().startswith("docs-")
    if perm == "own-claude-worktree":
        return branch.startswith("claude/") and not is_main_tree(tree_root)
    return False


_PERM_TEXT = {
    "allow": "허용",
    "deny": "불가",
    "not-main": "main 이 아닌 브랜치에서만",
    "docs-worktree": "브랜치 docs/* 이고 대상 트리가 .claude/worktrees/docs-* 워크트리일 때만",
    "own-claude-worktree": "자기 워크트리의 claude/* 브랜치에서만(로컬 보존용)",
}


def _perm_block(rule, role, op, perm, branch, tree_root):
    return _block(rule, (
        "차단({rule}): {label} 세션의 `{op}` 은 {perm} 가능하다. 현재 브랜치 `{branch}`, 대상 트리 `{tree}`. "
        "{advice} 해제: HARNESS_DISABLE=1."
    ).format(rule=rule, label=_role_name(role), op=op, perm=_PERM_TEXT.get(perm, perm), branch=branch or "?",
             tree=tree_root, advice=_perm_advice(role)))


def _perm_advice(role):
    if not role:
        return declare_hint(_CTX.get("cfg") or {})
    if role == "brain":
        return "브레인은 Docs/·CLAUDE.md 만 자기 docs 워크트리에서 커밋·PR 하고, 코드 브랜치의 커밋·병합·PR 은 통합 세션에 넘긴다(CLAUDE.md 6-6)."
    if role == "s2":
        return "S2 는 결과를 워크트리에 두고 보고서를 남긴다. 푸시·PR·머지는 검증(S3) 뒤 통합 세션이 한다."
    if role == "s3":
        return "S3 는 검증 전용이다. 결과는 Docs/Reviews 보고서로 남기고 git 쓰기는 통합 세션에 넘긴다."
    return "통합은 main 이 아닌 브랜치에서만 커밋·푸시하고 PR 로 올린다(CLAUDE.md 6-6)."


def _git_fail_block(op, tree_root):
    return _block("G9", (
        "차단(G9): `{tree}` 의 현재 브랜치(또는 스테이징 목록)를 git 으로 읽지 못했다(실행 실패·시간 초과). "
        "브랜치를 모르면 `{op}` 을 허용하지 않는다. git 이 PATH 에 있는지, 저장소가 손상되지 않았는지 확인한다. 해제: HARNESS_DISABLE=1."
    ).format(tree=tree_root, op=op))


def _tree_of(c_path, cwd):
    tree = normalize_path(c_path, base=cwd) if c_path else cwd
    return find_repo_root(tree) or tree


def _push_force(rest):
    for a in rest:
        if a.startswith("--force") or a == "--mirror":
            return True
        if a.startswith("-") and not a.startswith("--") and "f" in a[1:]:
            return True
    return any(not a.startswith("-") and a.startswith("+") for a in rest[1:])


def _push_targets_main(rest):
    positional = [a for a in rest if not a.startswith("-")]
    # git push <remote> <refspec>... 형식에서 refspec 의 목적지가 main 인지 본다.
    for spec in positional[1:]:
        dst = spec.lstrip("+").split(":")[-1]
        if dst in ("main", "refs/heads/main"):
            return True
    return False


def _branch_target(rest):
    """checkout/switch 가 옮겨 갈 브랜치 이름. 경로 체크아웃이나 알 수 없으면 None."""
    if "--" in rest:
        return None
    i = 0
    while i < len(rest):
        a = rest[i]
        if a in ("-b", "-B", "-c", "-C", "--orphan") and i + 1 < len(rest):
            return rest[i + 1]
        if a.startswith("-"):
            i += 1
            continue
        return a
    return None


def _rule_git(role, args, state, cfg, env):
    cwd = state["cwd"]
    c_path, sub, rest = _parse_git(args)
    if not sub:
        return _allow()
    tree_root = _tree_of(c_path, cwd)
    main_tree = is_main_tree(tree_root)
    in_project = is_project_tree(tree_root, env, cwd)
    path_base = tree_root if c_path else cwd

    # ---- 전 역할·전 저장소 공통 (G1·G2) ----
    if sub == "stash":
        first = rest[0] if rest and not rest[0].startswith("-") else None
        if first is None or first in ("pop", "drop", "clear", "save"):
            return _block("G1", (
                "차단(G1): 맨 `git stash`, `git stash save`, `git stash pop`, `git stash drop` 은 금지다. stash 스택은 메인 트리와 모든 워크트리가 공유하므로 "
                "다른 세션의 변경을 꺼내거나 지울 수 있다. 대신 임시 WIP 커밋을 쓰거나, 꼭 필요하면 `git stash push -u -m <고유태그>` 로 넣고 "
                "`git stash list --format='%H %gs'` 로 SHA 를 받아 `git stash apply <sha>` 로 복원한다. 해제 변수 없음."
            ))
        return _allow()

    if sub == "reset" and any(a == "--hard" for a in rest):
        return _block("G2", "차단(G2): `git reset --hard` 는 작업 내용을 복구 불가능하게 지운다. `git stash push -m` 이나 WIP 커밋으로 보존한 뒤 `git checkout -- <파일>` 처럼 범위를 좁혀 되돌린다. 해제 변수 없음.")

    if sub == "clean" and any(a == "--force" or (a.startswith("-") and not a.startswith("--") and "f" in a[1:]) for a in rest):
        return _block("G2", "차단(G2): `git clean -f` 는 추적되지 않는 파일을 복구 불가능하게 지운다. `git clean -n` 으로 목록만 보고 사용자가 직접 지운다. 해제 변수 없음.")

    if sub == "push" and _push_force(rest):
        return _block("G2", "차단(G2): `git push --force`(결합 플래그 -uf, +ref, --mirror, --force-with-lease 포함)는 원격 이력을 덮어쓴다. 새 커밋으로 고쳐 일반 푸시한다. 해제 변수 없음.")

    # ---- 프로젝트 저장소 밖(스크래치패드 임시 저장소 등)은 여기까지 (F12) ----
    if not in_project:
        return _allow()

    if sub == "push":
        branch = current_branch(tree_root)
        if branch is None:
            return _git_fail_block("git push", tree_root)
        if branch == "main" or _push_targets_main(rest):
            return _block("G3", "차단(G3): main 에 직접 푸시하지 않는다(CLAUDE.md 6-6). 작업 브랜치(feat/*, fix/*, docs/*)로 푸시하고 PR 을 올린다. 해제 변수 없음.")
        perm = _role_git_perm(cfg, role, "push")
        if not _perm_ok(perm, branch, tree_root):
            return _perm_block("G7", role, "git push", perm, branch, tree_root)
        return _allow()

    if sub == "commit":
        branch = current_branch(tree_root)
        if branch is None:
            return _git_fail_block("git commit", tree_root)
        if branch == "main":
            return _block("G3", "차단(G3): main 에 직접 커밋하지 않는다(CLAUDE.md 6-6). `git switch -c feat/<주제>` 로 브랜치를 만든 뒤 커밋한다. 해제 변수 없음.")
        include_all = any(a in ("-a", "--all") or (a.startswith("-") and not a.startswith("--") and "a" in a[1:] and a not in ("-m",)) for a in rest)
        staged = staged_files(tree_root, include_unstaged=include_all)
        if staged is None or tree_root in _CTX.get("staging_unknown", set()):
            return _git_fail_block("git commit", tree_root)
        staged = staged + list(_CTX.get("staged", {}).get(tree_root, [])) + _commit_path_args(rest, tree_root, path_base)
        r = _check_staged_scope(staged, cfg, env, cwd, "git commit")
        if not r[0]:
            return r
        perm = _role_git_perm(cfg, role, "commit")
        if not _perm_ok(perm, branch, tree_root):
            return _perm_block("G7", role, "git commit", perm, branch, tree_root)
        if role == "integration":
            return _check_integration_spec(staged, branch, tree_root, env, cwd)
        return _allow()

    if sub == "add":
        # F2: 인자 경로를 가상 스테이징에 더한다. `.`/-A/-u 는 git status --porcelain 으로 목록을 구한다.
        paths = []
        for a in rest:
            if a in ("-A", "--all", "--no-ignore-removal", "-u", "--update", ".", "./", "*"):
                got = status_paths(tree_root, tracked_only=a in ("-u", "--update"))
                if got is None:
                    _CTX.setdefault("staging_unknown", set()).add(tree_root)
                    continue
                if a in (".", "./", "*"):
                    sub_rel = rel_path(tree_root, path_base) or ""
                    if sub_rel:
                        got = [p for p in got if match_path(p, sub_rel + "/")]
                paths += got
            elif a.startswith("-"):
                continue
            else:
                rel = rel_path(tree_root, a, base=path_base)
                if rel is not None:
                    paths.append(rel)
        r = _check_staged_scope(paths, cfg, env, cwd, "git add")
        if not r[0]:
            return r
        _CTX.setdefault("staged", {}).setdefault(tree_root, []).extend(paths)
        return _allow()

    if sub in ("merge", "rebase"):
        branch = current_branch(tree_root)
        if branch is None:
            return _git_fail_block("git " + sub, tree_root)
        if branch == "main":
            return _block("G3", "차단(G3): main 브랜치에서 `git {0}` 을 실행하지 않는다. main 갱신은 PR 머지 뒤 `git pull --ff-only` 로만 한다(CLAUDE.md 6-6). 해제 변수 없음.".format(sub))
        if main_tree and _role_git_perm(cfg, role, "main_tree_branch_ops") != "allow":
            return _perm_block("G7", role, "git " + sub + " (메인 트리)", "deny", branch, tree_root)
        return _allow()

    if sub in ("checkout", "switch"):
        if "--" in rest:
            for p in rest[rest.index("--") + 1:]:
                rw = _judge_write(role, os.path.join(path_base, p) if not os.path.isabs(p) else p, cwd, cfg, env, "git " + sub + " -- " + p)
                if not rw[0]:
                    return rw
            return _allow()
        if main_tree and _role_git_perm(cfg, role, "main_tree_branch_ops") != "allow":
            return _perm_block("G7", role, "git " + sub + " (메인 트리)", "deny", current_branch(tree_root), tree_root)
        if main_tree:
            target = _branch_target(rest)
            if target == "main":
                clear_integration_lock(tree_root, cfg)
            elif target:
                write_integration_lock(tree_root, cfg, target, _CTX.get("session_id"), tree_root)
        return _allow()

    if sub in ("rm", "mv", "restore"):
        if sub == "restore" and any(a in ("--staged", "-S") for a in rest) and not any(a in ("--worktree", "-W") for a in rest):
            return _allow()
        pos = _positionals(rest, ("--source", "-s", "--pathspec-from-file"))
        for p in pos:
            rw = _judge_write(role, os.path.join(path_base, p) if not os.path.isabs(p) else p, cwd, cfg, env, "git " + sub + " " + p)
            if not rw[0]:
                return rw
        return _allow()

    if sub == "worktree" and rest and rest[0] == "remove":
        if _role_git_perm(cfg, role, "cleanup") == "allow" or _released(RULE_ENV["G5"], env, cwd):
            return _allow()
        target_arg = next((a for a in rest[1:] if not a.startswith("-")), "")
        if role == "brain" and os.path.basename(normalize_path(target_arg, base=cwd).rstrip("/")).startswith("docs-"):
            return _allow()
        return _block("G5", (
            "차단(G5): 워크트리 정리(`git worktree remove`)는 통합 세션이 한다. 브레인은 자기 docs-* 워크트리만 지울 수 있다. "
            "정리할 워크트리·브랜치 이름을 보고서나 인계 요약에 적어 통합 세션에 넘긴다. 해제: HARNESS_ALLOW_CLEANUP=1."
        ))

    if sub == "branch" and any(a in ("-D", "-d", "--delete") or (a.startswith("-") and not a.startswith("--") and ("D" in a[1:] or "d" in a[1:])) for a in rest):
        if _role_git_perm(cfg, role, "cleanup") == "allow" or _released(RULE_ENV["G5"], env, cwd):
            return _allow()
        names = [a for a in rest if not a.startswith("-")]
        if role == "brain" and names and all(n.startswith("docs/") for n in names):
            return _allow()
        return _block("G5", (
            "차단(G5): 브랜치 삭제(`git branch -D`)는 통합 세션이 한다. 브레인은 docs/* 브랜치만 지울 수 있다. "
            "정리할 브랜치 이름을 인계 요약에 적어 통합 세션에 넘긴다. 해제: HARNESS_ALLOW_CLEANUP=1."
        ))

    return _allow()


def _commit_path_args(rest, tree_root, base):
    """`git commit -m x <경로>` 처럼 경로를 직접 준 경우 그 경로들(상대, 원본 대소문자)."""
    skip_next = {"-m", "--message", "-F", "--file", "--author", "--date", "-C", "-c", "--reuse-message",
                 "--reedit-message", "-t", "--template", "--fixup", "--squash", "--trailer", "--cleanup"}
    out = []
    i = 0
    seen_dashdash = False
    while i < len(rest):
        a = rest[i]
        if seen_dashdash:
            rel = rel_path(tree_root, a, base=base)
            if rel is not None:
                out.append(rel)
            i += 1
            continue
        if a == "--":
            seen_dashdash = True
            i += 1
            continue
        if a in skip_next:
            i += 2
            continue
        if a.startswith("-"):
            i += 1
            continue
        rel = rel_path(tree_root, a, base=base)
        if rel is not None:
            out.append(rel)
        i += 1
    return out


def _check_staged_scope(paths, cfg, env, cwd, op):
    """G4: Packages/ProjectSettings/팀원 폴더, C4: 비밀 파일이 스테이징·추가되면 차단."""
    secrets = [p for p in paths if _is_secret(p, cfg)]
    if secrets:
        return _block("C4", (
            "차단(C4): `{op}` 대상에 비밀 파일 {files} 이(가) 들어 있다(.env, .pem, .ppk). 키·비밀은 커밋하지 않는다. "
            "`git restore --staged <파일>` 로 빼고 .gitignore 를 확인한다. 해제 변수 없음."
        ).format(op=op, files=", ".join(secrets[:5])))
    cfg_paths = [p for p in paths if match_any(p, cfg.get("project_config_paths"))]
    if cfg_paths and not _released("HARNESS_ALLOW_PROJECT_CONFIG", env, cwd):
        return _block("G4", (
            "차단(G4): `{op}` 대상에 팀 공유 설정 {files} 이(가) 들어 있다. Packages/ProjectSettings 변경은 팀 공유 후 별도 커밋한다(CLAUDE.md 6-1). "
            "`git restore --staged <파일>` 로 빼고 다시 커밋한다. 해제: HARNESS_ALLOW_PROJECT_CONFIG=1."
        ).format(op=op, files=", ".join(cfg_paths[:5])))
    team = [p for p in paths if match_any(p, cfg.get("team_paths"))]
    if team and not _released("HARNESS_ALLOW_TEAM_PATHS", env, cwd):
        return _block("G4", (
            "차단(G4): `{op}` 대상에 팀원 폴더 파일 {files} 이(가) 들어 있다. 남의 폴더 파일이 PR 에 섞이면 안 된다(CLAUDE.md 6-6). "
            "`git restore --staged <파일>` 로 빼고, 필요한 변경은 보고서에 수정 권고로 남긴다. 해제: HARNESS_ALLOW_TEAM_PATHS=1."
        ).format(op=op, files=", ".join(team[:5])))
    return _allow()


def _check_integration_spec(staged, branch, tree_root, env, cwd):
    """4-3 G8: Assets/·Server/ 커밋에는 현재 브랜치를 적은 통합 명세가 있어야 한다."""
    if not any(match_any(p, ["Assets/", "Server/"]) for p in staged):
        return _allow()
    if _released(RULE_ENV["G8"], env, cwd):
        return _allow()
    found = integration_spec_branches(tree_root)
    if any(b == branch for _, b in found):
        return _allow()
    listed = ", ".join("{0}({1})".format(n, b) for n, b in found) or "없음"
    return _block("G8", (
        "차단(G8): 통합 세션이 Assets/·Server/ 를 커밋하려면 현재 브랜치 `{branch}` 를 `- 대상 브랜치: {branch}` 로 적은 "
        "Docs/Specs/Integration_*.md 가 있어야 한다. 지금 있는 통합 명세: {listed}. "
        "브레인 세션에 이 브랜치의 통합 명세를 요청하고, 명세가 오기 전에는 통합을 시작하지 않는다(CLAUDE.md 2장). 해제: HARNESS_SKIP_SPEC_CHECK=1."
    ).format(branch=branch, listed=listed))


# ---- ssh / scp (12-4 G11) ------------------------------------------------------
DEFAULT_SSH_ALLOWED_HOSTS = ["crimescene-ec2", "ubuntu@15.165.65.99"]
DEFAULT_SSH_ROLES = ["integration"]
# 값을 하나 받는 ssh 옵션. 이를 건너뛴 첫 위치 인자가 호스트다.
_SSH_ARG_OPTS = ("-p", "-i", "-o", "-l", "-J", "-F", "-L", "-R", "-D", "-W", "-b", "-c", "-e", "-E", "-I", "-m", "-O",
                 "-Q", "-S", "-w", "-B", "-P")


def _ssh_hosts(prog, args):
    """ssh 는 첫 위치 인자, scp 는 `host:경로` 꼴 인자의 호스트 목록. 알 수 없으면 빈 목록."""
    hosts = []
    i = 0
    while i < len(args):
        a = args[i]
        if a == "--":
            i += 1
            continue
        if a.startswith("-") and len(a) > 1:
            if a in _SSH_ARG_OPTS and i + 1 < len(args):
                i += 2
            else:
                i += 1
            continue
        if prog == "ssh":
            hosts.append(a)
            break
        # scp: 드라이브 문자(C:\)가 아닌 `호스트:경로`
        m = re.match(r"^([^/\\:]+):", a)
        if m and not re.match(r"^[A-Za-z]$", m.group(1)):
            hosts.append(m.group(1))
        i += 1
    return hosts


def _rule_ssh(role, prog, args, cfg):
    allowed_hosts = cfg.get("ssh_allowed_hosts")
    if not isinstance(allowed_hosts, list):
        allowed_hosts = DEFAULT_SSH_ALLOWED_HOSTS
    roles = cfg.get("ssh_roles")
    if not isinstance(roles, list):
        roles = DEFAULT_SSH_ROLES
    hosts = _ssh_hosts(prog, args)
    if prog == "scp" and not hosts:
        return _allow()  # 원격이 없는 scp 는 로컬 복사
    if role not in roles:
        return _block("G11", (
            "차단(G11): `{prog}` 는 {roles} 역할만 쓴다(EC2 배포는 통합 세션, CLAUDE.md 6-6). {label} 세션은 배포·원격 명령을 "
            "보고서나 인계 요약에 적어 통합 세션에 넘긴다. 해제: HARNESS_DISABLE=1."
        ).format(prog=prog, roles="·".join(cfg_role_label(cfg, r) for r in roles), label=_role_name(role)))
    bad = [h for h in hosts if h not in allowed_hosts]
    if bad or not hosts:
        return _block("G11", (
            "차단(G11): `{prog}` 대상 호스트 {bad} 는 허용 목록({allowed})에 없다. 배포 대상은 `~/.ssh/config` 별칭 "
            "`crimescene-ec2` 또는 `ubuntu@15.165.65.99` 만 쓴다. 키 파일은 사용자의 ~/.ssh/ 에만 둔다(C4·G10). 해제: HARNESS_DISABLE=1."
        ).format(prog=prog, bad=", ".join("`{0}`".format(h) for h in bad) or "(없음)", allowed=", ".join(allowed_hosts)))
    return _allow()


_GH_API_MERGE_RE = re.compile(r"pulls/\d+/merge|mergePullRequest", re.IGNORECASE)


def _rule_gh(role, args, state, cfg, env):
    cwd = state["cwd"]
    if len(args) >= 1 and args[0] == "api":
        if any(_GH_API_MERGE_RE.search(a) for a in args[1:]):
            return _block("G6", (
                "차단(G6): `gh api` 로 PR 을 머지(`pulls/<n>/merge`, `mergePullRequest`)하지 않는다. "
                "머지는 범위 검사를 거치는 `gh pr merge <번호>` 로만 한다(CLAUDE.md 6-6). 해제 변수 없음."
            ))
        return _allow()
    if len(args) < 2 or args[0] != "pr":
        return _allow()
    op = args[1]
    rest = args[2:]
    tree_root = find_repo_root(cwd) or cwd
    if not is_project_tree(tree_root, env, cwd):
        return _allow()

    if op == "create":
        branch = current_branch(tree_root)
        if branch is None:
            return _git_fail_block("gh pr create", tree_root)
        perm = _role_git_perm(cfg, role, "pr_create")
        if not _perm_ok(perm, branch, tree_root):
            return _perm_block("G7", role, "gh pr create", perm, branch, tree_root)
        return _allow()

    if op == "merge":
        perm = _role_git_perm(cfg, role, "pr_merge")
        if perm == "deny":
            return _perm_block("G7", role, "gh pr merge", perm, current_branch(tree_root), tree_root)
        number = None
        for a in rest:
            m = re.match(r"^#?(\d+)$", a)
            if m:
                number = m.group(1)
                break
        if number is None:
            return _block("G6", (
                "차단(G6): `gh pr merge` 는 PR 번호를 명시해야 한다(예: `gh pr merge 71 --merge --delete-branch`). "
                "훅이 번호로 변경 파일 범위를 검사하기 때문이다. 해제: HARNESS_ALLOW_MERGE_SCOPE=1."
            ))
        if _released(RULE_ENV["G6"], env, cwd):
            return _allow("G6", "PR #{0} 범위 검사 해제".format(number))
        info = gh_pr_info(number, cwd=tree_root)
        if not info:
            return _block("G6", (
                "차단(G6): `gh pr view {0} --json files,headRefName,baseRefName` 으로 PR 변경 파일을 읽지 못해 범위를 확인할 수 없다. "
                "gh 로그인 상태와 PR 번호를 확인한다. 해제: HARNESS_ALLOW_MERGE_SCOPE=1."
            ).format(number))
        head = info.get("headRefName") or ""
        files = [f.get("path", "") for f in (info.get("files") or []) if isinstance(f, dict)]
        if perm == "docs-worktree" and not head.startswith("docs/"):
            return _block("G7", (
                "차단(G7): 브레인 세션은 headRef 가 docs/* 인 PR 만 머지할 수 있다(CLAUDE.md 6-6 docs 즉시 머지). PR #{0} 의 headRef 는 `{1}` 이다. "
                "코드 PR 의 머지는 통합 세션이 검증 결과 보고와 사용자 승인 뒤에 한다. 해제: HARNESS_DISABLE=1."
            ).format(number, head))
        outside = [p for p in files if not match_any(p, cfg.get("owner_paths"))]
        if outside:
            return _block("G6", (
                "차단(G6): PR #{0}(headRef `{1}`) 의 변경 파일에 사용자 담당 범위 밖 파일이 있다: {2}. "
                "팀원 폴더·Assets/Main·Packages·ProjectSettings 가 섞인 PR 은 사용자가 에디터에서 확인하고 직접 머지한다(CLAUDE.md 6-6). "
                "해제: HARNESS_ALLOW_MERGE_SCOPE=1."
            ).format(number, head, ", ".join(outside[:8])))
        return _allow("G6", "PR #{0} headRef={1} base={2} files={3} 범위 통과".format(
            number, head, info.get("baseRefName") or "", len(files)))

    return _allow()
