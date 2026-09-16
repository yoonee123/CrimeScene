# -*- coding: utf-8 -*-
"""역할 선언 훅·CLI.

서브커맨드
  session-start          SessionStart 훅. .session 기록, source 가 startup/clear 면 자기 세션 역할 파일 삭제, 안내 출력. 통합 잠금 안내(R5)
  prompt                 UserPromptSubmit 훅. 접두어(역할: [브레인] 등)로 자동 선언. 다른 역할 재선언은 exit 2. 통합 잠금 안내(R5)
  <역할>                 수동 선언 (.session 의 세션 ID 에 바인딩). 역할 목록은 harness.json 의 roles 키
  allow <규칙|환경변수> --once   1회용 해제 토큰을 .override 에 남긴다
  status                 현재 역할·통합 잠금 표시
  lock [clear]           메인 트리의 통합 잠금(.integration_lock) 표시 또는 삭제
"""
import json
import os
import re
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import harness_lib as lib  # noqa: E402


def _out(text):
    try:
        sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    except (AttributeError, ValueError):
        pass
    sys.stdout.write(text.rstrip("\n") + "\n")
    sys.stdout.flush()


def _err(text):
    try:
        sys.stderr.reconfigure(encoding="utf-8", errors="replace")
    except (AttributeError, ValueError):
        pass
    sys.stderr.write(text.rstrip("\n") + "\n")
    sys.stderr.flush()


def _read_stdin_json():
    try:
        raw = sys.stdin.buffer.read()
        data = json.loads(raw.decode("utf-8", "replace") or "{}")
        return data if isinstance(data, dict) else {}
    except (OSError, ValueError):
        return {}


def _cli_cwd():
    """CLI 로 실행됐을 때의 대상 트리: 현재 폴더의 저장소 루트, 없으면 CLAUDE_PROJECT_DIR."""
    here = os.getcwd()
    root = lib.find_repo_root(here)
    if root:
        return root
    proj = os.environ.get("CLAUDE_PROJECT_DIR")
    return proj or here


def detect_role(prompt, cfg):
    prefixes = cfg.get("role_prefixes") or {}
    text = (prompt or "").lstrip()
    for role in lib.cfg_roles(cfg):
        pat = prefixes.get(role)
        if pat and re.match(pat, text):
            return role
    return None


def _print_lock_notice(cwd, cfg):
    data = lib.read_integration_lock(cwd, cfg)
    if data:
        _out(lib.lock_notice(data))
    return data


def cmd_session_start():
    data = _read_stdin_json()
    cwd = data.get("cwd") or os.getcwd()
    if not lib.harness_enabled(cwd):
        return 0
    session_id = data.get("session_id") or ""
    source = data.get("source") or "startup"
    cfg = lib.load_config(cwd)
    for err in lib.cfg_config_errors(cfg):
        lib.log(cwd, session_id, None, "role.py", "config", "ERROR", "CFG", err)
    lib.write_session(cwd, session_id)
    if source in ("startup", "clear"):
        lib.clear_role(cwd, session_id)
        _out("[하네스] 역할 미선언 상태로 시작한다. " + lib.declare_hint(cfg) +
             " 미선언 세션은 저장소 안 편집과 git 쓰기가 모두 차단된다. 한 세션 = 한 역할이며 역할을 바꾸려면 새 세션을 연다.")
    else:
        role = lib.read_role(cwd, session_id)
        if role:
            _out("[하네스] 현재 역할: {0} ({1}).".format(role, lib.cfg_role_label(cfg, role)))
        else:
            _out("[하네스] 역할 미선언 상태다. " + lib.declare_hint(cfg))
    _print_lock_notice(cwd, cfg)
    return 0


def cmd_prompt():
    data = _read_stdin_json()
    cwd = data.get("cwd") or os.getcwd()
    if not lib.harness_enabled(cwd):
        return 0
    session_id = data.get("session_id") or ""
    prompt = data.get("prompt") or ""
    cfg = lib.load_config(cwd)
    _print_lock_notice(cwd, cfg)
    role = detect_role(prompt, cfg)
    if role is None:
        return 0
    current = lib.read_role(cwd, session_id)
    if current is None:
        lib.write_role(cwd, role, session_id)
        lib.log(cwd, session_id, role, "UserPromptSubmit", "declare", "ALLOW", "ROLE", "역할 선언")
        _out("[하네스] 역할 선언: {0} ({1}). 이 세션은 {1} 역할의 허용 범위 안에서만 편집·git 쓰기를 할 수 있다.".format(
            role, lib.cfg_role_label(cfg, role)))
        return 0
    if current == role:
        return 0
    lib.log(cwd, session_id, current, "UserPromptSubmit", "redeclare " + role, "BLOCK", "ROLE", "역할 변경 시도")
    _err("차단(ROLE): 이 세션은 이미 `{0}` 역할로 선언돼 있어 `{1}` 로 바꿀 수 없다. 한 세션 = 한 역할이다. "
         "역할을 바꾸려면 새 세션을 열어 첫 메시지를 `역할: [...]` 으로 시작한다. 해제: HARNESS_DISABLE=1.".format(current, role))
    return 2


def cmd_declare(role):
    cwd = _cli_cwd()
    cfg = lib.load_config(cwd)
    session_id = lib.read_session(cwd)
    if not session_id:
        _err("세션 ID 파일(.claude/.session)이 없다. SessionStart 훅이 실행된 세션에서만 수동 선언이 가능하다. "
             "settings.json 의 hooks 설정을 확인하거나 세션을 다시 시작한다.")
        return 1
    existing = lib.read_role_file(cwd, session_id)
    if existing and existing.get("session_id") == session_id and existing.get("role") not in (None, role):
        _err("차단(ROLE): 이 세션은 이미 `{0}` 역할이다. 역할 변경은 새 세션에서 한다.".format(existing.get("role")))
        return 2
    lib.write_role(cwd, role, session_id)
    lib.log(cwd, session_id, role, "role.py", "declare", "ALLOW", "ROLE", "수동 선언")
    _out("[하네스] 역할 선언: {0} ({1}). 트리: {2}".format(role, lib.cfg_role_label(cfg, role), cwd))
    return 0


def cmd_allow(args):
    if not args:
        _err("사용법: role.py allow <규칙번호|환경변수> --once  (예: role.py allow C1 --once, role.py allow HARNESS_ALLOW_TEAM_PATHS --once)")
        return 1
    if "--once" not in args:
        _err("현재는 1회용(--once)만 지원한다. 지속 해제는 Claude Code 를 실행하는 셸이나 settings.local.json 의 env 에 변수를 둔다.")
        return 1
    name = args[0].upper()
    env_name = lib.RULE_ENV.get(name, name)
    if env_name not in lib.KNOWN_OVERRIDES:
        _err("알 수 없는 규칙: {0}. 가능한 값: {1}, {2}".format(args[0], ", ".join(sorted(lib.RULE_ENV)), ", ".join(lib.KNOWN_OVERRIDES)))
        return 1
    cwd = _cli_cwd()
    lib.add_override(cwd, env_name)
    lib.log(cwd, lib.read_session(cwd), None, "role.py", "allow " + env_name, "ALLOW", "OVERRIDE", "1회용 토큰")
    _out("[하네스] 1회용 해제 토큰 기록: {0}. 다음에 이 규칙에 걸리는 도구 호출 한 번이 통과된다(다른 규칙으로 차단되면 토큰은 남는다).".format(env_name))
    return 0


def cmd_status():
    cwd = _cli_cwd()
    session_id = lib.read_session(cwd)
    data = lib.read_role_file(cwd, session_id) or {}
    lock = lib.read_integration_lock(cwd)
    _out("트리: {0}\n세션: {1}\n역할 파일: {2}\n바인딩 일치: {3}\n통합 잠금: {4}\n역할 파일 경로: {5}".format(
        cwd, session_id or "-", json.dumps(data, ensure_ascii=False) if data else "-",
        "예" if data and session_id and data.get("session_id") == session_id else "아니오",
        json.dumps(lock, ensure_ascii=False) if lock else "없음", lib.role_path(cwd, session_id)))
    return 0


def cmd_lock(args):
    cwd = _cli_cwd()
    cfg = lib.load_config(cwd)
    main_root = lib.main_tree_of(lib.find_repo_root(cwd) or cwd)
    if args and args[0] == "clear":
        removed = lib.clear_integration_lock(main_root, cfg)
        lib.log(cwd, lib.read_session(cwd), None, "role.py", "lock clear", "ALLOW", "R5", "수동 삭제" if removed else "잠금 없음")
        _out("[하네스] 통합 잠금 {0}: {1}".format("삭제" if removed else "없음", lib.lock_path(main_root, cfg)))
        return 0
    lock = lib.read_integration_lock(cwd, cfg)
    if lock:
        _out(lib.lock_notice(lock) + "\n파일: " + lib.lock_path(main_root, cfg))
    else:
        _out("[하네스] 통합 잠금 없음: " + lib.lock_path(main_root, cfg))
    return 0


def main(argv):
    if not argv:
        _err(__doc__)
        return 1
    cmd = argv[0]
    if str(os.environ.get("HARNESS_DISABLE", "")).strip() == "1" and cmd in ("session-start", "prompt"):
        return 0
    if cmd == "session-start":
        return cmd_session_start()
    if cmd == "prompt":
        return cmd_prompt()
    if cmd in lib.cfg_roles(lib.load_config(_cli_cwd())):
        return cmd_declare(cmd)
    if cmd == "allow":
        return cmd_allow(argv[1:])
    if cmd == "status":
        return cmd_status()
    if cmd == "lock":
        return cmd_lock(argv[1:])
    _err("알 수 없는 서브커맨드: {0}\n{1}".format(cmd, __doc__))
    return 1


if __name__ == "__main__":
    try:
        sys.exit(main(sys.argv[1:]))
    except SystemExit:
        raise
    except Exception as e:  # 훅 자체 오류는 비차단. 로그에는 ERROR 로 남긴다.
        try:
            lib.log(os.getcwd(), None, None, "role.py", " ".join(sys.argv[1:2]), "ERROR", "EXC", repr(e))
        except Exception:
            pass
        _err("하네스 훅 내부 오류(role.py): {0!r}".format(e))
        sys.exit(1)
