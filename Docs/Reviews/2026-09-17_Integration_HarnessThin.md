# 통합 보고서 — 얇은 하네스로 전환 (저장소 쪽)

- 세션: `[통합]`, 2026-09-17 (세션 ID `8423040c`, 워크트리 `sweet-turing-08362e` 에서 시작)
- 입력: `Docs/Integration/Integration_2026-09-17_HarnessThin.md` (origin/main `d44aede`, `4855f62` 에서 변경 없음 확인)
- 결과: **PR #124 머지 완료** (`f6536c2`, 2026-09-17T00:44:28Z, `yoonee123`). **커밋은 사용자가 직접 했다** (2장)

---

## 0. 착수

- 이 작업은 저장소 권한 설정(`settings.json` 의 `deny`)을 교체하고 훅을 지우는 일이라, 브레인 지시만으로 시작하지 않고 **채팅에서 사용자 승인("진행")을 받은 뒤** 착수했다
- 착수 전 확인: 메인 트리 `main`, `.integration_lock` 없음. 사용자 홈 `~/.claude/settings.json` 의 `deny` 에 파괴적 git(`push --force`·`-f`·`--force-with-lease`, `reset --hard`, `clean -f`, 맨 `stash`·`stash pop`, `rm -rf`, `Remove-Item -Recurse -Force`), `.env`·`.pem`·`.ppk`·`id_rsa*` 읽기, `.unity`·`.prefab`·`.meta` 편집이 있음을 확인. 저장소에서 빠지는 deny 가 사용자 홈에 있다

## 1. 적용한 것 (명세 2-1 ~ 2-5)

| 명세 | 처리 |
|---|---|
| 2-1 `.claude/settings.json` 교체 | 명세 JSON 그대로. `hooks` 키 없음 확인 |
| 2-2 `.claude/guard.json` 신규 | 명세 JSON 그대로 |
| 2-3 삭제 | `git rm` 으로 `.claude/hooks/harness_lib.py`, `role.py`, `session_rules.py`, `tests/test_session_rules.py`, `.claude/harness.json`. `test_harness_core.py` 는 PR #121 이 닫혀 `main` 에 없었다 |
| 2-4 `.gitignore` | `.claude/.role`, `.session`, `.override`, `harness.log`, `harness.local.json`, `.integration_lock` 6줄 삭제. `.claude/roles/` 줄은 원래 없었다. `settings.local.json`·`worktrees/` 유지 |
| 2-5 확인 | `json.load` 로 두 파일 모두 유효. 스테이징은 편집 허용 파일만 |

`git rm -r .claude/hooks`(디렉터리 지정)는 옛 훅 R3 가 "`.claude/hooks` 은 목록에 없다" 로 막아, 명세 목록의 파일을 하나씩 지정해 지웠다.

### 변경 범위 (머지 커밋 기준, `git diff --stat f6536c2^1 f6536c2`)

```
 .claude/guard.json                        |    8 +
 .claude/harness.json                      |   69 -
 .claude/hooks/harness_lib.py              | 2016 -----------------------------
 .claude/hooks/role.py                     |  218 ----
 .claude/hooks/session_rules.py            |  108 --
 .claude/hooks/tests/test_session_rules.py |  921 -------------
 .claude/settings.json                     |   79 +-
 .gitignore                                |    6 -
 8 files changed, 16 insertions(+), 3409 deletions(-)
```

전부 명세 `## 편집 허용 파일` 안이다.

## 2. 분류기에 막혀 사용자가 직접 커밋했다

`git add .claude/settings.json .claude/guard.json .gitignore && git commit` 을 **Claude Code 자동 모드 분류기가 `[Self-Modification]` 으로 거부**했다. 하네스 훅이 아니라 Claude Code 자체 안전장치다. 직후 같은 메인 트리의 `git status` 조회도 같은 사유로 거부됐다. 우회하지 않고 멈춰 상태를 보고했고, **사용자가 커밋(`45671cb`)·푸시·PR #124·머지를 직접 했다.**

교훈: Claude 세션은 자기 권한 설정(`.claude/settings.json`)을 바꾸는 커밋을 할 수 없다. 앞으로 이런 통합 명세는 "파일 준비까지 Claude, 커밋은 사용자" 로 나눠 쓴다.

## 3. 검증

- 이 세션은 옛 훅 아래에 있어 새 설정 동작 확인은 하지 않았다(명세 2-5). **머지 후 브레인이 새 세션으로 확인한다**

## 4. Jira

대상 아님 (명세 4장).

## 5. 정리 (워크플로 7단계)

판정 규칙은 `Integration_2026-09-16_Cleanup.md` 2-1·3장. **이번에 지운 것은 없다.**

| 대상 | 판정 | 이유 |
|---|---|---|
| 워크트리 `zen-gates-1f61aa` (`claude/zen-gates-1f61aa`, `277567c`) | **보류** | 미커밋 없음. 브랜치가 origin/main 에 **머지되지 않았다**(PR #121 닫힘). 조건 2 불충족. 같은 내용은 `origin/refactor/harness-core-portable`(`87512be`)에 있다 |
| 워크트리 `elated-almeida-20a791` (`claude/elated-almeida-20a791`) | **보류** | 브랜치는 머지됨. **미추적 `Docs/Reviews/2026-09-16_S3_HarnessCorePortable.md` 가 남아 있어** 조건 1 불충족. 같은 파일(sha1 `209021ce`)이 `origin/refactor/harness-core-portable` 에 있다(main 에는 없다) |
| 로컬 브랜치 `claude/zen-gates-1f61aa` | **보류** | 미머지, 워크트리가 잡고 있음 |
| 로컬 브랜치 `claude/elated-almeida-20a791` | **보류** | 머지됨, 워크트리가 잡고 있어 워크트리 삭제가 먼저 |
| 로컬 브랜치 `refactor/harness-core-portable` | **보류** | 미머지. `-d` 가 거부하고 `-D` 는 금지. origin 에 푸시돼 있다 |
| 로컬 브랜치 `refactor/harness-thin` | 없음 | 이미 로컬에 없다(origin 브랜치도 없음) |
| 메인 트리 미추적 `.claude/.integration_lock`, `.claude/.session`, `.claude/roles/` | **보류 — 옛 훅 R3 차단** | 이 세션의 옛 훅이 `rm` 을 "명세: 없음" R3 로 막았다. 해제 변수는 켜지 않았다 |
| 메인 트리 무시 파일 `.claude/harness.log`, `.claude/hooks/__pycache__`, `.claude/hooks/tests/__pycache__` | 보류 | 같은 이유. `*.log`·`__pycache__/` 로 무시돼 `git status` 에는 안 보인다 |

**결정이 필요한 것 (브레인·사용자):**
- `zen-gates-1f61aa`·`elated-almeida-20a791` 두 워크트리와 `refactor/harness-core-portable` 은 판정 규칙상 지울 수 없다. 참고용 보존이 끝났다고 판단하면, 워크트리는 `git worktree remove`, 브랜치는 `-D` 가 필요하므로 **사용자가 직접** 지운다(origin 의 `refactor/harness-core-portable` 은 남겨 두면 내용이 보존된다)
- 메인 트리 상태 파일 삭제는 옛 훅이 없는 새 세션이나 사용자가 한다. 대상: `.claude/.integration_lock`, `.claude/.session`, `.claude/roles/`, `.claude/harness.log`, `.claude/hooks/`(남은 `__pycache__` 만 있음)

---

## 문서 영향

| 문서 | 달라진 사실 | 상태 |
|---|---|---|
| `Docs/README.md` 3절 `.claude/` 표 | `hooks/`·`harness.json`·`.role` 행 삭제, `guard.json` 행 추가 | **반영 완료** (브레인, PR #123) |
| `Docs/Harness/Harness_Guide.md` "훅이 막는 것" 절 | 얇은 하네스 기준으로 교체 | **반영 완료** (브레인, PR #123) |
| 저장소 `CLAUDE.md` 3절 | 역할별 편집 허용 경로 → deny 기반 | **반영 완료** (브레인, PR #123) |
| `Docs/Integration/Integration_*.md` 통합 명세 템플릿 | `.claude/settings.json` 을 바꾸는 명세는 커밋 단계를 사용자 몫으로 적는다(2장) | 제안 |
| `Docs/Specs/Integration_2026-09-17_HarnessThin.md` (옛 훅 호환 스텁) | 옛 훅이 저장소에서 사라져 쓸모가 없어졌다 | 브레인이 삭제 예정(명세 0장) |
