# -*- coding: utf-8 -*-
"""PreToolUse 훅 진입점 (Edit|Write|NotebookEdit, Bash).

stdin 으로 Claude Code 훅 JSON 을 받아 harness_lib.decide 로 판정한다.
exit 0 = 허용(조용히 통과), exit 2 + stderr = 차단(문구가 세션에 보인다).
HARNESS_DISABLE=1 이면 즉시 exit 0.
"""
import json
import os
import sys
import traceback

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import harness_lib as lib  # noqa: E402

EDIT_TOOLS = {"Edit": "file_path", "Write": "file_path", "MultiEdit": "file_path", "NotebookEdit": "notebook_path"}


def _stderr(text):
    try:
        sys.stderr.reconfigure(encoding="utf-8", errors="replace")
    except (AttributeError, ValueError):
        pass
    sys.stderr.write(text.rstrip("\n") + "\n")
    sys.stderr.flush()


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
    cwd = data.get("cwd") or os.getcwd()
    session_id = data.get("session_id") or ""

    if tool in EDIT_TOOLS:
        action = "edit"
        target = tool_input.get(EDIT_TOOLS[tool])
    elif tool == "Bash":
        action = "shell"
        target = tool_input.get("command")
    else:
        return 0
    if not target:
        return 0

    role = lib.read_role(cwd, session_id)
    allow, rule, message = lib.decide(role, action, target, cwd)

    summary = target if action == "shell" else (lib.rel_path(lib.find_repo_root(target) or "", target) if lib.find_repo_root(target) else target)
    lib.log(cwd, session_id, role, tool, summary, "ALLOW" if allow else "BLOCK", rule, message if allow else "")
    if not allow:
        _stderr(message)
        return 2
    return 0


if __name__ == "__main__":
    try:
        sys.exit(main())
    except SystemExit:
        raise
    except Exception:  # 훅 자체 오류는 비차단(exit 1)으로 알리고 진행한다.
        _stderr("하네스 훅 내부 오류(session_rules.py). 판정을 건너뛴다.\n" + traceback.format_exc())
        sys.exit(1)
