# -*- coding: utf-8 -*-
"""PreToolUse 훅 진입점 (Edit|Write|NotebookEdit, Bash|PowerShell, mcp__ccd_session__spawn_task).

stdin 으로 Claude Code 훅 JSON 을 받아 harness_lib.decide 로 판정한다.
exit 0 = 허용(조용히 통과), exit 2 + stderr = 차단(문구가 세션에 보인다).
훅 내부 예외는 exit 1(비차단)로 알리되 harness.log 에 ERROR 로 남긴다 (12-2 F10).
HARNESS_DISABLE=1 이면 즉시 exit 0.
"""
import json
import os
import sys
import traceback

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import harness_lib as lib  # noqa: E402

EDIT_TOOLS = {"Edit": "file_path", "Write": "file_path", "MultiEdit": "file_path", "NotebookEdit": "notebook_path"}

# 예외 로그용으로 마지막 입력을 기억한다.
_LAST = {"cwd": None, "session_id": "", "role": None, "tool": "?", "target": ""}


def _stderr(text):
    try:
        sys.stderr.reconfigure(encoding="utf-8", errors="replace")
    except (AttributeError, ValueError):
        pass
    sys.stderr.write(text.rstrip("\n") + "\n")
    sys.stderr.flush()


def _summary(action, target):
    if action != "edit":
        return target
    root = lib.find_repo_root(target)
    if root:
        rel = lib.rel_path(root, target)
        if rel is not None:
            return rel
    return target


def main():
    if str(os.environ.get("HARNESS_DISABLE", "")).strip() == "1":
        return 0
    raw = sys.stdin.buffer.read()
    try:
        data = json.loads(raw.decode("utf-8", "replace") or "{}")
    except ValueError:
        return 0
    if not isinstance(data, dict):
        return 0

    tool = data.get("tool_name") or ""
    tool_input = data.get("tool_input") or {}
    if not isinstance(tool_input, dict):
        tool_input = {}
    cwd = data.get("cwd") or os.getcwd()
    # 대상 트리에 harness.json 이 없으면 아무 검사도 하지 않고 통과한다(로그도 남기지 않는다, 명세 4장).
    if not lib.harness_enabled(cwd):
        return 0
    session_id = data.get("session_id") or ""
    _LAST.update({"cwd": cwd, "session_id": session_id, "tool": tool})

    cfg = lib.load_config(cwd)
    shell_tools = lib.cfg_shell_tools(cfg)
    shell = "bash"
    if tool in EDIT_TOOLS:
        action = "edit"
        target = tool_input.get(EDIT_TOOLS[tool])
    elif tool in shell_tools:
        action = "shell"
        shell = shell_tools[tool] or "bash"
        target = tool_input.get("command")
    elif tool == lib.SPAWN_TOOL:
        action = "spawn"
        target = "spawn_task " + str(tool_input.get("title") or "")
    else:
        return 0
    if not target:
        return 0
    _LAST["target"] = target

    role = lib.read_role(cwd, session_id)
    _LAST["role"] = role
    allow, rule, message = lib.decide(role, action, target, cwd, session_id=session_id, shell=shell)

    summary = _summary(action, target)
    lib.log(cwd, session_id, role, tool, summary, "ALLOW" if allow else "BLOCK", rule, message if allow else "")
    for err in lib.ctx_errors():
        lib.log(cwd, session_id, role, tool, summary, "ERROR", rule, err)
    if not allow:
        _stderr(message)
        return 2
    return 0


if __name__ == "__main__":
    try:
        sys.exit(main())
    except SystemExit:
        raise
    except Exception:  # 훅 자체 오류는 비차단(exit 1)으로 알리고 진행한다. 로그에는 ERROR 로 남긴다.
        tb = traceback.format_exc()
        try:
            lib.log(_LAST["cwd"] or os.getcwd(), _LAST["session_id"], _LAST["role"], _LAST["tool"], _LAST["target"],
                    "ERROR", "EXC", tb.strip().splitlines()[-1] if tb.strip() else "exception")
        except Exception:
            pass
        _stderr("하네스 훅 내부 오류(session_rules.py). 판정을 건너뛴다.\n" + tb)
        sys.exit(1)
