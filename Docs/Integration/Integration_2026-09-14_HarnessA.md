# 통합 명세: 하네스 A 세션 규율 훅 (Integration_2026-09-14_HarnessA)

- 대상 브랜치: feat/harness-session-rules
- 대상 이슈: UNITY-198 (도구 중립 AI 하네스 명세 — A 단계 완료로 갱신, B 단계는 남김)
- 작성: `[브레인] CrimeScene`, 2026-09-14. 채택 판단: S2 후속 커밋 4개 + S3 재검증 **채택**(🔴 0, 🟡 2건은 12-7 이월).
- 근거: `Harness/Harness_Session_Rules.md`(12장까지), S2 보고서 `Reviews/2026-09-14_S2_HarnessA_Fix.md`(워크트리 `agitated-hamilton-cd9110`, 브랜치 `claude/agitated-hamilton-cd9110`, 커밋 `5857703`·`7448700`·`7e73e2b`·`65bd1c2`), S3 보고서 `Reviews/2026-09-14_S3_HarnessA_Fix.md`(워크트리 `angry-bouman-25dcc4`, 브랜치 `claude/jovial-lichterman-9ce65e`, **미커밋 파일**).

## 편집 허용 파일

- `.claude/**` (cherry-pick 으로 들어오는 훅·설정·테스트. `.claude/settings.json` 의 `permissions.allow` 두 줄 추가는 4장 참조)
- `.gitignore` (cherry-pick)
- `Docs/**`
- `CLAUDE.md` 는 **편집 불가**(6-8 은 브레인이 이미 반영, PR #90)

---

## 1. 무엇이 들어가나

| 파일 | 내용 |
|---|---|
| `.claude/settings.json` | 훅 등록(SessionStart, UserPromptSubmit, PreToolUse: Edit\|Write\|NotebookEdit / Bash\|PowerShell / `mcp__ccd_session__spawn_task`), `permissions.deny` |
| `.claude/harness.json` | 경로·역할·git 권한 표, 새 키 6개(`shell_tools`, `spec_edit_section`, `integration_lock`, `secret_extensions`, `ssh_roles`, `ssh_allowed_hosts`) |
| `.claude/hooks/harness_lib.py`, `session_rules.py`, `role.py` | 판정 코어·PreToolUse 진입점·역할 선언 |
| `.claude/hooks/tests/test_session_rules.py` | 65개 |
| `.gitignore` | `.claude/.role`·`.session`·`.override`·`harness.log`·`harness.local.json`·`settings.local.json`·`worktrees/`, `__pycache__/`, `*.pem`·`*.ppk` |
| `Docs/Reviews/2026-09-11_S3_HarnessA.md`, `2026-09-14_S2_HarnessA_Fix.md`, `2026-09-14_S3_HarnessA_Fix.md` | 보고서 3건 |

---

## 2. 절차

### 2-1. 브랜치

```bash
git fetch origin
git checkout -b feat/harness-session-rules origin/main
git cherry-pick 5857703 7448700 7e73e2b 65bd1c2      # 로컬 브랜치 claude/agitated-hamilton-cd9110 의 커밋
cp "C:/Unity/Workspace/CrimeScene/.claude/worktrees/angry-bouman-25dcc4/Docs/Reviews/2026-09-14_S3_HarnessA_Fix.md" Docs/Reviews/
git add Docs/Reviews/2026-09-14_S3_HarnessA_Fix.md && git commit -m "[Docs] S3 재검증 보고서: 하네스 A 후속"
git status --short && git diff --stat origin/main            # .claude/**, .gitignore, Docs/Reviews/* 3개뿐
```

### 2-2. 훅이 이 세션에 즉시 적용된다

cherry-pick 직후 `.claude/settings.json` 이 생기면 이 세션에 훅이 붙는다. `.claude/.session` 이 없으므로(SessionStart 미실행) 세션 ID 를 `.claude/harness.log` 의 앞 8자 또는 스크래치패드 폴더명에서 읽어 **`python -c` 로** `.claude/.session` 에 쓴다(리다이렉션 `>` 는 R0 로 막힌다, S3 실측). 그다음 `python .claude/hooks/role.py integration`. 이후 이 명세의 `## 편집 허용 파일` 이 R3 로 적용된다.

### 2-3. 검증

1. `python -m unittest discover -s .claude/hooks/tests -v` → 65/65.
2. `python -c "import json;json.load(open('.claude/settings.json'))"` 유효성.
3. S3 통합 확인 목록 8건(S3 보고서 8장) 중 이 세션에서 가능한 것: R3 가 이 명세 절을 읽어 `Docs/**`·`.claude/**` 편집 허용·그 외 차단, 커밋 메시지 형식 통과, 시작 경고 문구. R5 는 2-5 에서.
4. `Bash(ssh crimescene-ec2 *)`·`Bash(ssh ubuntu@15.165.65.99 *)` 두 줄을 `.claude/settings.json` `permissions.allow` 에 추가한다. **이 편집은 권한 설정이라 사용자 승인 프롬프트가 뜨면 사용자가 직접 허용한다.** 세션이 거부당하면 우회하지 말고 그 사실을 PR 본문에 적고 사용자가 머지 후 직접 추가하게 한다(브레인이 대신 넣지 않는다).

### 2-4. PR

- 커밋은 cherry-pick 4개 + 보고서 1개 (+ allow 두 줄 커밋). `git diff --stat origin/main` 범위를 PR 본문에.
- `gh pr create --base main`, 제목 `[Feat] 세션 규율 훅 (하네스 A): 역할 선언·편집/git 경계·통합 명세 검사·머지 범위 검사`. 본문에 S2·S3 보고서 경로, 테스트 65, 사용자 확인 필요 항목(allow 두 줄, 세션 재시작).
- 검증 결과를 채팅에 보고 → 사용자 "머지" → `gh pr merge <n> --merge --delete-branch --admin` → 메인 트리 `git pull --ff-only`.

### 2-5. 머지 후 (메인 트리에 훅이 생긴다)

1. 메인 트리 `.claude/settings.json` 이 생기므로 **열려 있는 모든 세션(브레인 포함)에 훅이 즉시 붙는다.** 사용자에게 알린다: 기존 세션은 재시작하거나 `.claude/.session` 수동 생성 + `role.py <역할>` 로 선언해야 파일을 고칠 수 있다.
2. R5 실측: 메인 트리에서 `git checkout -b tmp/r5 && git checkout main` 으로 `.claude/.integration_lock` 생성·삭제 확인(브랜치는 삭제).
3. G11 실측: allow 두 줄이 들어갔으면 `ssh crimescene-ec2 hostname` 이 통합 역할에서 통과하는지 1회.
4. 통합 보고서 `Docs/Reviews/2026-09-14_Integration_HarnessA.md`: 검증 결과, 확인 목록 8건 결과, 사용자 안내(재시작·역할 선언·해제 변수·로그 위치). docs PR 로 머지.
5. 5단계: Jira 세션에 "UNITY-198 A 단계 완료(PR #번호), B 단계 남음" 전달.
6. 워크트리·브랜치 정리: `gifted-noether`(1차 S2), `lucid-lumiere`(1차 S3), `agitated-hamilton`(S2 후속), `angry-bouman`(S3 재검증). 수첩 라운드 워크트리 3개는 그 통합 세션이 이미 정리했다(빈 폴더만 남음, 세션 종료 후 삭제) — 각 브랜치가 main 에 반영됐는지 `git log origin/main --oneline | grep` 또는 파일 비교로 확인한 뒤 사용자 확인 후 제거. 미커밋 파일이 있는 워크트리(`lucid-lumiere` 의 1차 S3 보고서는 이 PR 에 포함됨)는 포함 여부를 확인하고 제거.

---

## 3. 하지 말 것

- 훅·테스트 코드 수정(결함이면 브레인에 보고). `CLAUDE.md` 수정. `HARNESS_DISABLE`·`HARNESS_ALLOW_*` 로 우회. 승인 전 머지. `Assets/**`·`Server/**` 변경.
- 사용자 승인 없이 `permissions.allow`·`deny` 를 명세에 없는 내용으로 바꾸기.
