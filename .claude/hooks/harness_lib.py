# -*- coding: utf-8 -*-
"""CrimeScene 세션 규율 훅의 도구 중립 코어.

설정 로드, 경로 정규화, 저장소 루트 탐색, 브랜치 조회, 역할 파일 입출력, 로그,
그리고 판정 함수 decide(role, action, target, cwd, env) 를 제공한다.
Claude Code 훅(session_rules.py, role.py)은 stdin JSON 을 이 모듈의 입력으로 바꾸는
얇은 어댑터이며, B 단계(Gemini CLI 등)에서도 이 모듈을 그대로 쓴다.

표준 라이브러리만 사용한다. Windows(Git Bash·PowerShell)와 POSIX 양쪽에서 동작한다.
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

ROLES = ("brain", "s2", "s3", "integration")
ROLE_LABEL = {"brain": "브레인", "s2": "S2", "s3": "S3", "integration": "통합"}

# 규칙 번호 -> 해제 환경변수. 없으면 해제 불가(HARNESS_DISABLE=1 만).
RULE_ENV = {
    "C1": "HARNESS_ALLOW_SCENE_EDIT",
    "C2": "HARNESS_ALLOW_TEAM_PATHS",
    "C3": "HARNESS_ALLOW_PROJECT_CONFIG",
    "G5": "HARNESS_ALLOW_CLEANUP",
    "G6": "HARNESS_ALLOW_MERGE_SCOPE",
    "G8": "HARNESS_SKIP_SPEC_CHECK",
}
# G4 는 걸린 경로 종류에 따라 두 변수 중 하나를 쓴다.
KNOWN_OVERRIDES = sorted(set(RULE_ENV.values()) | {"HARNESS_ALLOW_TEAM_PATHS", "HARNESS_ALLOW_PROJECT_CONFIG"})

DECLARE_HINT = (
    "역할 선언 방법: 첫 메시지를 `역할: [브레인]` / `역할: [S2 <모듈>]` / `역할: [S3 검증]` / "
    "`역할: [통합]` 으로 시작하거나, Bash 로 `python .claude/hooks/role.py <brain|s2|s3|integration>` 을 실행한다."
)

_GIT_TIMEOUT = 3
_GH_TIMEOUT = 10


# ---------------------------------------------------------------------------
# 경로
# ---------------------------------------------------------------------------
_MSYS_DRIVE_RE = re.compile(r"^/([a-zA-Z])(/|$)")


def normalize_path(path, base=None):
    """절대 경로로 만들고 비교용으로 정규화한다.

    Windows 에서는 대소문자를 무시(normcase)하고 구분자를 '/' 로 통일한다.
    Git Bash 형식(/c/foo)과 따옴표로 감싼 경로도 받는다.
    """
    p = str(path).strip()
    if len(p) >= 2 and p[0] == p[-1] and p[0] in ("'", '"'):
        p = p[1:-1]
    if os.name == "nt":
        m = _MSYS_DRIVE_RE.match(p)
        if m:
            p = m.group(1).upper() + ":/" + p[len(m.group(0)):]
    if not os.path.isabs(p):
        p = os.path.join(base or os.getcwd(), p)
    p = os.path.abspath(p)
    return os.path.normcase(os.path.normpath(p)).replace("\\", "/")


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


def rel_path(root, path):
    """root 아래의 상대 경로('/' 구분). root 밖이면 None."""
    root = normalize_path(root).rstrip("/")
    p = normalize_path(path)
    if p == root:
        return ""
    if p.startswith(root + "/"):
        return p[len(root) + 1:]
    return None


def is_main_tree(tree):
    """경로에 .claude/worktrees/ 가 없으면 메인 트리로 본다 (명세 4장)."""
    return "/.claude/worktrees/" not in (normalize_path(tree) + "/")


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


# ---------------------------------------------------------------------------
# git / gh
# ---------------------------------------------------------------------------
def _run(cmd, cwd=None, timeout=_GIT_TIMEOUT):
    try:
        r = subprocess.run(
            cmd, cwd=cwd or None, capture_output=True, timeout=timeout,
            stdin=subprocess.DEVNULL,
        )
    except (OSError, subprocess.SubprocessError):
        return None, b""
    return r.returncode, r.stdout


def current_branch(tree):
    """대상 트리의 현재 브랜치 이름. 실패하면 None (detached 는 'HEAD')."""
    code, out = _run(["git", "-C", tree, "rev-parse", "--abbrev-ref", "HEAD"])
    if code != 0:
        return None
    return out.decode("utf-8", "replace").strip() or None


def staged_files(tree, include_unstaged=False):
    """스테이징된 파일 목록(저장소 루트 기준 상대 경로)."""
    files = []
    code, out = _run(["git", "-C", tree, "diff", "--cached", "--name-only", "-z"])
    if code == 0:
        files += [f for f in out.decode("utf-8", "replace").split("\0") if f]
    if include_unstaged:
        code, out = _run(["git", "-C", tree, "diff", "--name-only", "-z"])
        if code == 0:
            files += [f for f in out.decode("utf-8", "replace").split("\0") if f]
    return files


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
        return None
    try:
        return json.loads(out.decode("utf-8", "replace"))
    except ValueError:
        return None


# ---------------------------------------------------------------------------
# 역할·세션·해제 토큰·로그 (모두 <트리>/.claude/ 아래)
# ---------------------------------------------------------------------------
def claude_dir(cwd):
    root = find_repo_root(cwd) or normalize_path(cwd)
    return os.path.join(root, ".claude")


def _state_path(cwd, name):
    return os.path.join(claude_dir(cwd), name)


def read_role_file(cwd):
    data = _read_json(_state_path(cwd, ".role"))
    return data if isinstance(data, dict) else None


def read_role(cwd, session_id):
    """세션 ID 가 일치할 때만 역할을 돌려준다. 아니면 None(미선언)."""
    data = read_role_file(cwd)
    if not data:
        return None
    if data.get("session_id") != session_id:
        return None
    role = data.get("role")
    return role if role in ROLES else None


def write_role(cwd, role, session_id):
    d = claude_dir(cwd)
    os.makedirs(d, exist_ok=True)
    payload = {
        "role": role,
        "session_id": session_id,
        "declared_at": datetime.datetime.now().isoformat(timespec="seconds"),
    }
    with open(os.path.join(d, ".role"), "w", encoding="utf-8") as f:
        json.dump(payload, f, ensure_ascii=False)
    return payload


def clear_role(cwd):
    try:
        os.remove(_state_path(cwd, ".role"))
        return True
    except OSError:
        return False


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


def take_override(cwd, env_name):
    """1회용 토큰이 있으면 소비(삭제)하고 True."""
    items = _read_overrides(cwd)
    for i, it in enumerate(items):
        if isinstance(it, dict) and it.get("env") == env_name:
            del items[i]
            _write_overrides(cwd, items)
            return True
    return False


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
            target=target, verdict=verdict, rule=rule or "-", note=note.replace("\n", " "),
        )
        with open(os.path.join(d, "harness.log"), "a", encoding="utf-8") as f:
            f.write(line)
    except OSError:
        pass


# ---------------------------------------------------------------------------
# 판정
# ---------------------------------------------------------------------------
def _released(rule_env, env, cwd):
    """규칙별 해제 변수(값 1) 또는 1회용 토큰이 있으면 True."""
    if not rule_env:
        return False
    if str(env.get(rule_env, "")).strip() == "1":
        return True
    return take_override(cwd, rule_env)


def _role_name(role):
    return ROLE_LABEL.get(role, "미선언")


def _block(rule, message):
    return False, rule, message


def _allow(rule=None, note=""):
    return True, rule, note


def decide(role, action, target, cwd, env=None):
    """판정 진입점.

    role: 'brain'|'s2'|'s3'|'integration'|None(미선언)
    action: 'edit'(target = 파일 경로) 또는 'shell'(target = 명령 문자열)
    반환: (allow, rule_id, message). 허용이면 message 는 로그용 비고(대개 빈 문자열).
    """
    env = os.environ if env is None else env
    if str(env.get("HARNESS_DISABLE", "")).strip() == "1":
        return _allow(None, "HARNESS_DISABLE")
    cfg = load_config(cwd)
    if action == "edit":
        return _decide_edit(role, target, cwd, cfg, env)
    if action == "shell":
        return _decide_shell(role, target, cwd, cfg, env)
    return _allow()


# ---- 편집 (명세 3장) --------------------------------------------------------
def _is_serialized_asset(rel):
    ext = os.path.splitext(rel)[1].lower()
    if ext in (".unity", ".prefab", ".meta"):
        return True
    if ext == ".asset":
        dirs = rel.lower().split("/")[:-1]
        return not any(d in ("scripts", "editor", "plugins") for d in dirs)
    return False


def _decide_edit(role, target, cwd, cfg, env):
    p = normalize_path(target, base=cwd)
    root = find_repo_root(p)
    if root is None:
        return _allow(None, "저장소 밖")
    rel = rel_path(root, p)
    if rel is None:
        return _allow(None, "저장소 밖")

    # 공통 규칙이 해제 변수(또는 1회용 토큰)로 풀린 경우, 사용자가 그 경로 종류를 명시적으로 허용한 것이므로
    # 역할별 경로 검사(R1)는 건너뛴다. 역할 미선언(R0)은 그래도 막는다. (명세와 다른 점: 보고서 참고)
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

    # C4 비밀 파일
    base = os.path.basename(rel)
    if base == ".env" or base.startswith(".env"):
        return _block("C4", (
            "차단(C4): `{rel}` 은 비밀 파일(.env)이다. Claude 세션은 이 파일을 읽거나 쓰지 않는다. "
            "값 변경은 사용자가 직접 한다. 해제 변수 없음."
        ).format(rel=rel))

    # 미선언
    if role is None:
        return _block("R0", (
            "차단(R0): 이 세션은 역할이 선언되지 않아 저장소 안 편집을 할 수 없다(`{rel}`). "
            "{hint} 해제: HARNESS_DISABLE=1."
        ).format(rel=rel, hint=DECLARE_HINT))

    roles_cfg = cfg.get("roles") or {}
    rcfg = roles_cfg.get(role) or {}

    # S2 는 자기 워크트리 안에서만 편집한다 (명세 2-1 "워크트리 안").
    if role == "s2":
        own_root = find_repo_root(cwd)
        if own_root and normalize_path(own_root) != normalize_path(root):
            return _block("R2", (
                "차단(R2): S2 세션은 자기 워크트리 안에서만 편집한다. `{p}` 는 다른 트리(메인 트리 또는 다른 워크트리)의 파일이다. "
                "메인 트리 적용은 검증(S3) 뒤 통합 세션이 한다. 해제: HARNESS_DISABLE=1."
            ).format(p=p))

    if released_rule:
        return _allow(released_rule, "해제 변수로 통과")

    allowed = list(rcfg.get("edit_allow") or [])
    if rcfg.get("shared_paths", False):
        allowed += list(cfg.get("shared_paths") or [])
    if match_any(rel, allowed):
        return _allow()

    hints = {
        "brain": "브레인은 Docs/ 와 CLAUDE.md, .claude 설정만 쓴다. 코드·씬 변경은 명세(Docs/Specs)로 S2 세션에 넘긴다(CLAUDE.md 2장).",
        "s2": "S2 는 Assets/Jeong, Assets/Tests, Server, Docs/Reviews, .claude/hooks 만 쓴다. 명세·CLAUDE.md 변경은 브레인, 씬·프리팹·인스펙터 연결은 보고서에 적어 통합 세션에 넘긴다.",
        "s3": "S3 는 Docs/Reviews 보고서만 쓴다. 결함은 파일·줄·이유를 보고서에 적고 수정은 S2 세션에 넘긴다. 재현 스크립트는 스크래치패드에 둔다.",
        "integration": "통합은 Assets/Jeong, Assets/Main, Assets/Tests, Server, Docs, .claude 만 쓴다. CLAUDE.md 규칙 개정은 브레인 세션에 넘긴다(2026-09-11 사례).",
    }
    return _block("R1", (
        "차단(R1): {label} 세션은 `{rel}` 을 편집할 수 없다. 허용 경로: {allowed}. {hint} 해제: HARNESS_DISABLE=1."
    ).format(label=_role_name(role), rel=rel, allowed=", ".join(allowed) or "없음", hint=hints.get(role, "")))


# ---- 셸 (명세 4장) ----------------------------------------------------------
def split_command(command):
    """&&, ||, ;, |, 줄바꿈으로 명령을 나눈다. 따옴표·괄호·백틱 안은 나누지 않는다."""
    segs, buf = [], []
    quote = None
    depth = 0
    i, n = 0, len(command)
    while i < n:
        ch = command[i]
        if quote:
            buf.append(ch)
            if ch == "\\" and quote == '"' and i + 1 < n:
                buf.append(command[i + 1])
                i += 2
                continue
            if ch == quote:
                quote = None
            i += 1
            continue
        if ch in ("'", '"', "`"):
            quote = ch
            buf.append(ch)
            i += 1
            continue
        if ch == "\\" and i + 1 < n:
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
        buf.append(ch)
        i += 1
    segs.append("".join(buf))
    out = []
    for s in segs:
        s = s.strip()
        if not s:
            continue
        if s.startswith("(") and s.endswith(")"):
            out.extend(split_command(s[1:-1]))
        else:
            out.append(s)
    return out


def tokenize(segment):
    try:
        return shlex.split(segment, posix=True)
    except ValueError:
        return segment.split()


_ENV_ASSIGN_RE = re.compile(r"^[A-Za-z_][A-Za-z0-9_]*=")


def _program(tok):
    name = os.path.basename(tok.replace("\\", "/")).lower()
    if name.endswith(".exe"):
        name = name[:-4]
    return name


def _decide_shell(role, command, cwd, cfg, env):
    eff_cwd = normalize_path(cwd)
    for seg in split_command(command or ""):
        toks = tokenize(seg)
        while toks and _ENV_ASSIGN_RE.match(toks[0]):
            toks = toks[1:]
        if not toks:
            continue
        prog = _program(toks[0])
        if prog == "cd":
            if len(toks) > 1:
                eff_cwd = normalize_path(toks[1], base=eff_cwd)
            continue
        if prog == "rm":
            r = _rule_rm(toks[1:])
        elif prog == "git":
            r = _rule_git(role, toks[1:], eff_cwd, cfg, env)
        elif prog == "gh":
            r = _rule_gh(role, toks[1:], eff_cwd, cfg, env)
        else:
            continue
        if not r[0]:
            return r
        if r[1]:
            return r  # 허용이지만 기록할 비고가 있는 경우(G6 통과)
    return _allow()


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


def _perm_block(rule, label, op, perm, branch, tree_root):
    return _block(rule, (
        "차단({rule}): {label} 세션의 `{op}` 은 {perm} 가능하다. 현재 브랜치 `{branch}`, 대상 트리 `{tree}`. "
        "{advice} 해제: HARNESS_DISABLE=1."
    ).format(rule=rule, label=label, op=op, perm=_PERM_TEXT.get(perm, perm), branch=branch or "?",
             tree=tree_root, advice=_perm_advice(label, op)))


def _perm_advice(label, op):
    if label == "미선언":
        return DECLARE_HINT
    if label == "브레인":
        return "브레인은 Docs/·CLAUDE.md 만 자기 docs 워크트리에서 커밋·PR 하고, 코드 브랜치의 커밋·병합·PR 은 통합 세션에 넘긴다(CLAUDE.md 6-6)."
    if label == "S2":
        return "S2 는 결과를 워크트리에 두고 보고서를 남긴다. 푸시·PR·머지는 검증(S3) 뒤 통합 세션이 한다."
    if label == "S3":
        return "S3 는 검증 전용이다. 결과는 Docs/Reviews 보고서로 남기고 git 쓰기는 통합 세션에 넘긴다."
    return "통합은 main 이 아닌 브랜치에서만 커밋·푸시하고 PR 로 올린다(CLAUDE.md 6-6)."


def _tree_of(c_path, cwd):
    tree = normalize_path(c_path, base=cwd) if c_path else cwd
    return find_repo_root(tree) or tree


def _rule_git(role, args, cwd, cfg, env):
    c_path, sub, rest = _parse_git(args)
    if not sub:
        return _allow()
    label = _role_name(role)
    tree_root = _tree_of(c_path, cwd)
    main_tree = is_main_tree(tree_root)

    if sub == "stash":
        first = rest[0] if rest and not rest[0].startswith("-") else None
        if first is None or first in ("pop", "drop", "clear"):
            return _block("G1", (
                "차단(G1): 맨 `git stash`, `git stash pop`, `git stash drop` 은 금지다. stash 스택은 메인 트리와 모든 워크트리가 공유하므로 "
                "다른 세션의 변경을 꺼내거나 지울 수 있다. 대신 임시 WIP 커밋을 쓰거나, 꼭 필요하면 `git stash push -u -m <고유태그>` 로 넣고 "
                "`git stash list --format='%H %gs'` 로 SHA 를 받아 `git stash apply <sha>` 로 복원한다. 해제 변수 없음."
            ))
        return _allow()

    if sub == "reset" and any(a == "--hard" for a in rest):
        return _block("G2", "차단(G2): `git reset --hard` 는 작업 내용을 복구 불가능하게 지운다. `git stash push -m` 이나 WIP 커밋으로 보존한 뒤 `git checkout -- <파일>` 처럼 범위를 좁혀 되돌린다. 해제 변수 없음.")

    if sub == "clean" and any(a == "--force" or (a.startswith("-") and not a.startswith("--") and "f" in a[1:]) for a in rest):
        return _block("G2", "차단(G2): `git clean -f` 는 추적되지 않는 파일을 복구 불가능하게 지운다. `git clean -n` 으로 목록만 보고 사용자가 직접 지운다. 해제 변수 없음.")

    if sub == "push":
        if any(a == "-f" or a.startswith("--force") for a in rest):
            return _block("G2", "차단(G2): `git push --force` 는 원격 이력을 덮어쓴다. 새 커밋으로 고쳐 일반 푸시한다. 해제 변수 없음.")
        branch = current_branch(tree_root)
        if branch == "main" or _push_targets_main(rest):
            return _block("G3", "차단(G3): main 에 직접 푸시하지 않는다(CLAUDE.md 6-6). 작업 브랜치(feat/*, fix/*, docs/*)로 푸시하고 PR 을 올린다. 해제 변수 없음.")
        perm = _role_git_perm(cfg, role, "push")
        if not _perm_ok(perm, branch, tree_root):
            return _perm_block("G7", label, "git push", perm, branch, tree_root)
        return _allow()

    if sub == "commit":
        branch = current_branch(tree_root)
        if branch == "main":
            return _block("G3", "차단(G3): main 에 직접 커밋하지 않는다(CLAUDE.md 6-6). `git switch -c feat/<주제>` 로 브랜치를 만든 뒤 커밋한다. 해제 변수 없음.")
        include_all = any(a in ("-a", "--all") or (a.startswith("-") and not a.startswith("--") and "a" in a[1:] and a not in ("-m",)) for a in rest)
        staged = staged_files(tree_root, include_unstaged=include_all) + _commit_path_args(rest, tree_root, cwd)
        r = _check_staged_scope(staged, cfg, env, cwd, "git commit")
        if not r[0]:
            return r
        perm = _role_git_perm(cfg, role, "commit")
        if not _perm_ok(perm, branch, tree_root):
            return _perm_block("G7", label, "git commit", perm, branch, tree_root)
        if role == "integration":
            return _check_integration_spec(staged, branch, tree_root, env, cwd)
        return _allow()

    if sub == "add":
        paths = []
        for a in rest:
            if a.startswith("-") or a in (".", "./"):
                continue
            rel = rel_path(tree_root, normalize_path(a, base=cwd if not c_path else tree_root))
            if rel is not None:
                paths.append(rel)
        return _check_staged_scope(paths, cfg, env, cwd, "git add")

    if sub in ("merge", "rebase"):
        branch = current_branch(tree_root)
        if branch == "main":
            return _block("G3", "차단(G3): main 브랜치에서 `git {0}` 을 실행하지 않는다. main 갱신은 PR 머지 뒤 `git pull --ff-only` 로만 한다(CLAUDE.md 6-6). 해제 변수 없음.".format(sub))
        if main_tree and _role_git_perm(cfg, role, "main_tree_branch_ops") != "allow":
            return _perm_block("G7", label, "git " + sub + " (메인 트리)", "deny", branch, tree_root)
        return _allow()

    if sub in ("checkout", "switch"):
        if main_tree and _role_git_perm(cfg, role, "main_tree_branch_ops") != "allow":
            return _perm_block("G7", label, "git " + sub + " (메인 트리)", "deny", current_branch(tree_root), tree_root)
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


def _push_targets_main(rest):
    positional = [a for a in rest if not a.startswith("-")]
    # git push <remote> <refspec>... 형식에서 refspec 의 목적지가 main 인지 본다.
    for spec in positional[1:]:
        dst = spec.split(":")[-1]
        if dst in ("main", "refs/heads/main"):
            return True
    return False


def _commit_path_args(rest, tree_root, cwd):
    """`git commit -m x <경로>` 처럼 경로를 직접 준 경우 그 경로들(상대)."""
    skip_next = {"-m", "--message", "-F", "--file", "--author", "--date", "-C", "-c", "--reuse-message",
                 "--reedit-message", "-t", "--template", "--fixup", "--squash", "--trailer", "--cleanup"}
    out = []
    i = 0
    seen_dashdash = False
    while i < len(rest):
        a = rest[i]
        if seen_dashdash:
            rel = rel_path(tree_root, normalize_path(a, base=cwd))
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
        rel = rel_path(tree_root, normalize_path(a, base=cwd))
        if rel is not None:
            out.append(rel)
        i += 1
    return out


def _check_staged_scope(paths, cfg, env, cwd, op):
    """G4: Packages/ProjectSettings/팀원 폴더가 스테이징·추가되면 차단."""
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


_SPEC_BRANCH_RE = re.compile(r"대상\s*브랜치\s*:\s*`?([^\s`]+)`?")


def integration_spec_branches(tree_root):
    """Docs/Specs/Integration_*.md 앞 40줄의 `대상 브랜치:` 값 목록."""
    specs_dir = os.path.join(tree_root, "Docs", "Specs")
    found = []
    try:
        names = sorted(os.listdir(specs_dir))
    except OSError:
        return found
    for name in names:
        if not (name.startswith("Integration_") and name.lower().endswith(".md")):
            continue
        try:
            with open(os.path.join(specs_dir, name), "r", encoding="utf-8", errors="replace") as f:
                for _ in range(40):
                    line = f.readline()
                    if not line:
                        break
                    m = _SPEC_BRANCH_RE.search(line)
                    if m:
                        found.append((name, m.group(1)))
        except OSError:
            continue
    return found


def _check_integration_spec(staged, branch, tree_root, env, cwd):
    """4-3: Assets/·Server/ 커밋에는 현재 브랜치를 적은 통합 명세가 있어야 한다."""
    if not any(p.startswith("Assets/") or p.startswith("Server/") for p in staged):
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


def _rule_gh(role, args, cwd, cfg, env):
    if len(args) < 2 or args[0] != "pr":
        return _allow()
    op = args[1]
    rest = args[2:]
    label = _role_name(role)
    tree_root = find_repo_root(cwd) or cwd

    if op == "create":
        branch = current_branch(tree_root)
        perm = _role_git_perm(cfg, role, "pr_create")
        if not _perm_ok(perm, branch, tree_root):
            return _perm_block("G7", label, "gh pr create", perm, branch, tree_root)
        return _allow()

    if op == "merge":
        perm = _role_git_perm(cfg, role, "pr_merge")
        if perm == "deny":
            return _perm_block("G7", label, "gh pr merge", perm, current_branch(tree_root), tree_root)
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
