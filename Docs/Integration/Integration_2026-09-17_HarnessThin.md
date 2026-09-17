# 통합 명세: 얇은 하네스로 전환 (저장소 쪽)

- 대상 브랜치: `refactor/harness-thin`
- 작성: `[브레인] CrimeScene` 세션, 2026-09-17
- 입력: `Docs/Harness/Harness_Thin.md` (설계 정본, 3-2·3-3 절)
- 사용자 홈 쪽(`~/.claude/settings.json`·`hooks/git_guard.py`·`CLAUDE.md` 7장)은 **브레인이 이미 적용했다.** 이 명세는 저장소 쪽만이다

## 편집 허용 파일

- `.claude/settings.json` (교체)
- `.claude/guard.json` (신규)
- `.claude/hooks/harness_lib.py`, `.claude/hooks/role.py`, `.claude/hooks/session_rules.py`, `.claude/hooks/tests/test_session_rules.py`, `.claude/hooks/tests/test_harness_core.py` (삭제)
- `.claude/harness.json` (삭제)
- `.gitignore` (하네스 줄 삭제)
- `Docs/Reviews/2026-09-17_Integration_HarnessThin.md` (신규, 보고서)

---

## 0. 이 세션에서 옛 훅이 아직 돈다

이 세션의 워크트리에는 **옛 하네스 훅**이 있고 `CLAUDE_PROJECT_DIR` 기준으로 실행된다. 그 훅은 통합 명세를 `Docs/Specs/Integration_*.md` 에서 찾으므로, **같은 내용의 스텁을 `Docs/Specs/Integration_2026-09-17_HarnessThin.md` 에 두었다.** 편집 허용 목록은 그 스텁이 제공한다. 스텁은 지우지 않는다(브레인이 나중에 정리).

막히면 **해제 변수를 스스로 켜지 말고** 멈추고 무엇에 막혔는지 보고한다.

## 1. 착수 조건

메인 트리가 `main` 이고 `.claude/.integration_lock` 이 없다 (2026-09-17 확인됨). `origin/main` 기준으로 `refactor/harness-thin` 을 만든다.

## 2. 할 일

### 2-1. `.claude/settings.json` 을 아래로 **통째로 교체**

```json
{
  "permissions": {
    "allow": [
      "Bash(gh pr merge:*)",
      "Bash(ssh crimescene-ec2 *)",
      "Bash(ssh ubuntu@15.165.65.99 *)"
    ],
    "deny": [
      "Edit(/Assets/Jiho/**)",
      "Edit(/Assets/Sleepyeon/**)",
      "Edit(/Assets/Yeonju/**)",
      "Edit(/Assets/etc/**)",
      "Edit(/Assets/Main/**)",
      "Edit(/Packages/**)",
      "Edit(/ProjectSettings/**)",
      "Edit(/UserSettings/**)"
    ]
  }
}
```

`hooks` 키가 **없어야 한다.** 파괴적 git·`.env` deny 는 사용자 홈으로 올라갔으므로 여기서 뺀다(합쳐지므로 중복이 해롭진 않지만 한 곳에만 둔다).

### 2-2. `.claude/guard.json` 신규

```json
{
  "main": "main",
  "merge_deny": [
    "Assets/Jiho/", "Assets/Sleepyeon/", "Assets/Yeonju/", "Assets/Main/",
    "Packages/", "ProjectSettings/",
    ".claude/", ".gitignore", "GEMINI.md", ".geminiignore"
  ]
}
```

### 2-3. 삭제

`git rm -r .claude/hooks` 와 `git rm .claude/harness.json`. 미추적 상태 파일(`.claude/harness.log`, `.claude/.role`, `.claude/.session`, `.claude/roles/`)은 **메인 트리에서** 지운다 — 워크트리에는 없을 수 있다. 지우기 전에 `git status --porcelain` 로 추적 여부를 확인한다.

### 2-4. `.gitignore`

아래 줄을 지운다: `.claude/.role`, `.claude/.session`, `.claude/.override`, `.claude/harness.log`, `.claude/harness.local.json`, `.claude/.integration_lock`, `.claude/roles/`(있다면). **`.claude/settings.local.json` 과 `.claude/worktrees/` 는 남긴다.**

### 2-5. 확인 (커밋 전)

1. `python -c "import json;json.load(open('.claude/settings.json'));json.load(open('.claude/guard.json'))"` — 둘 다 유효한 JSON
2. `git status --porcelain` 에 위 편집 허용 파일만 있다
3. `git diff --stat origin/main...HEAD` 를 보고서에 붙인다

**동작 확인은 이 세션에서 하지 않는다.** 이 세션은 옛 훅 아래에 있고 새 설정은 새 세션부터 적용된다. 머지 후 브레인이 새 세션으로 확인한다(설계 6장 5번).

## 3. 커밋·PR

- 커밋 제목 `[Refactor] 얇은 하네스로 전환: 역할 훅 제거, permissions.deny 와 guard.json`
- PR 본문에 "이 PR 머지 후 열려 있는 세션은 새로 연다" 를 적는다
- **`.claude/`·`.gitignore` 포함이라 Claude 머지 범위 밖이다.** PR 을 만들고 **사용자가 직접 머지**한다

## 4. Jira

대상 아님 (팀 운영 설정).

## 5. 문서 영향 (워크플로 6단계)

보고서 끝에 `## 문서 영향` 을 쓴다. 예상: `Docs/README.md` 3절 `.claude/` 표(`hooks/`·`harness.json`·`.role` 행 삭제, `guard.json` 행 추가), `Docs/Harness/Harness_Guide.md` 의 "훅이 막는 것" 절, 저장소 `CLAUDE.md` 3절. 갱신은 브레인이 한다.

## 6. 정리 (워크플로 7단계) — 머지 후

워크트리 `zen-gates-1f61aa`·`elated-almeida-20a791`, 로컬 브랜치 `claude/zen-gates-1f61aa`·`claude/elated-almeida-20a791`·`refactor/harness-core-portable`·`refactor/harness-thin`. 판정 규칙은 `Integration_2026-09-16_Cleanup.md` 2-1, `-D`·`--force` 금지. 삭제가 실패하면 경로를 모아 사용자에게 수동 삭제를 요청한다.
