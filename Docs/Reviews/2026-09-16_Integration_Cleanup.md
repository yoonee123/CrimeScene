# 통합: 워크트리·브랜치 정리 + 루트 GEMINI.md 경로 갱신

- 세션: `[통합]`, 2026-09-16
- 입력 명세: `Docs/Integration/Integration_2026-09-16_Cleanup.md` (origin/main `d01fddd`)
- 대상 브랜치: `docs/cleanup-2026-09-16`
- 작업 트리: `.claude/worktrees/eager-burnell-0c3c66`

---

## 요약

| 항목 | 결과 |
|---|---|
| 워크트리 등록 해제 | **3개** (`eloquent-liskov-3ed7f3`, `gifted-noether-b39305`, `sleepy-tesla-c7684b`) |
| 보류한 워크트리 | **5개** + 브레인 워크트리 + 본 세션 워크트리 |
| 로컬 브랜치 삭제 | **19개** (전부 `-d`, 머지 확인 후) |
| 사용자 수동 삭제 필요 | **빈 폴더 3개** (7장) |
| 파일 변경 | `GEMINI.md` 2곳, 본 보고서 신규 |

**이번 정리의 핵심은 지운 것이 아니라 지우지 않은 것이다.** 4~5장이 본문이다.

---

## 1. 착수 조건 확인 (명세 1-1)

| # | 조건 | 결과 | 근거 |
|---|---|---|---|
| 1 | 심문 클라이언트 v2 통합 PR 이 **머지됨** | **미충족** | `gh pr list --state merged` 최신은 #114(Docs). **열린 PR 0건.** `git log origin/main` 에 `[Feat] 심문 클라이언트 v2` 없음 |
| 2 | 그 통합이 **S3 보고서를 회수했음** | **부분 충족 — 그러나 main 에 없음** | 브랜치 `feat/interrogation-client-v2` 의 `a8c2344 [Docs] S3 검증 보고서 회수` 가 `Docs/Reviews/2026-09-16_S3_InterrogationClientV2.md`(342줄)를 담고 `origin` 에 푸시돼 있다. 그러나 **`origin/main` 에는 없다** — `git ls-tree origin/main Docs/Reviews/` 에 미존재 |
| 3 | 하네스 코어 S2 가 **끝났음** | **미충족** | 세션 목록상 `zen-gates-1f61aa` 세션이 **실행 중**(`isRunning: true`, 마지막 활동 03:40). 사용자도 채팅에서 "진행 중 — 보류" 로 확인 |

**세 조건이 모두 미충족이므로, 명세 1-1 에 따라 그와 얽힌 워크트리·브랜치는 전부 보류하고 무관한 것만 정리했다.** 두 항목 모두 사용자에게 확인받았다(채팅, 2026-09-16).

### 1-1. 심문 v2 라운드의 현재 상태 (다음 통합 세션용 인계)

정리 중에 확인된 사실이다. **라운드가 끝나지 않았다.**

- 브랜치 `feat/interrogation-client-v2` = `a8c2344`, 로컬과 `origin` 이 **동일**(푸시 완료)
- `origin/main` 대비 4커밋: `f779a68 [Feat] 심문 클라이언트 v2 세션 연동 (409 해결)` / `d859e44` / `420e821` / `a8c2344`
- **PR 이 만들어지지 않았다.** 통합 세션 `silly-kepler-5e9b6e` 는 중단됨(`isRunning: false`, 마지막 활동 03:29)
- S3 보고서는 `a8c2344` 에 회수돼 있고, `zen-satoshi-3227a2` 워크트리의 미커밋 원본과 **내용이 동일**하다(줄끝 CRLF/LF 차이만). 즉 검증 기록은 이미 브랜치에 안전하게 들어갔다
- S3 판정은 **조건부 채택**이며 조건 C1~C3(인스펙터 `noticeText` 필수 연결, 지호 `NoticeBox` 재사용 금지, Play Mode 시나리오 1·3·5·6)이 남아 있다

**후속 통합 세션이 할 일**: 메인 트리에서 씬 연결 + Play Mode 확인 → PR 생성 → 머지. 그 뒤라야 이 라운드의 나머지 워크트리 4개를 지울 수 있다.

---

## 2. 지운 것 — 워크트리 3개

세 워크트리 모두 판정 규칙(명세 2-1) 3개를 **전부** 만족했다.

| 워크트리 | 브랜치 | `status --porcelain` | `origin/main` 머지 | 세션 |
|---|---|---|---|---|
| `eloquent-liskov-3ed7f3` | `docs/teammate-cli-config` | 0줄 | 머지됨 (PR #104) | 정지, 09-15 08:06 |
| `gifted-noether-b39305` | `claude/confident-merkle-dfb005` | 0줄 | 머지됨 | 정지, 09-14 06:01 |
| `sleepy-tesla-c7684b` | `claude/inspiring-lovelace-b77781` | 0줄 | 머지됨 | 정지, 09-15 09:04 |

세 워크트리 모두 `origin/main` 대비 **자기 커밋 0개**였다(`git log origin/main..HEAD` 빈 결과). 즉 유실될 작업이 없었다.

세션 생존 여부는 사람의 기억이 아니라 **세션 목록(`isRunning`)으로 객관 확인**했다. 다음 라운드에도 이 방법을 쓰는 것을 권한다.

---

## 3. 지운 것 — 로컬 브랜치 19개

전부 `git merge-base --is-ancestor <브랜치> origin/main` 으로 머지를 확인한 뒤 **`git branch -d`(소문자)** 로 지웠다. `-D` 는 한 번도 쓰지 않았다. 성공 19건, 실패 0건.

`claude/confident-merkle-dfb005`, `claude/eloquent-liskov-3ed7f3`, `claude/inspiring-lovelace-b77781`,
`docs/briefing-0915`, `docs/claude-md-split`, `docs/harness-user-scope`,
`docs/plan-v2-ending`, `docs/plan-v3-scene`, `docs/plan-v4`, `docs/plan-v5`, `docs/plan-v6`,
`docs/restructure`, `docs/spec-evidence-session`, `docs/spec-harness-core`,
`docs/spec-integration-client-v2`, `docs/spec-interrogation-v2-client`,
`docs/spec-teammate-cli`, `docs/sync-2026-09-16`, `docs/teammate-cli`, `docs/teammate-cli-config`

명세 3장이 예고한 `docs/*` 목록과 일치한다. 워크트리가 잡고 있던 3개(`docs/teammate-cli-config`, `claude/confident-merkle-dfb005`, `claude/inspiring-lovelace-b77781`)는 워크트리를 먼저 해제한 덕에 순서가 꼬이지 않았다.

---

## 4. 지우지 않은 것 — 워크트리 (이유를 자세히)

### 4-1. `zen-gates-1f61aa` — 하네스 코어 S2, **세션이 살아 있고 미커밋 작업이 있다**

판정 규칙 1·3 **둘 다** 위반이다. 어느 하나만으로도 삭제 금지다.

- 세션 `하네스 코어 이식 준비 (역할 데이터화)` 가 **실행 중**(`isRunning: true`)
- 미커밋 변경 **6개 파일**:

```
 .claude/harness.json                      |   7 ++
 .claude/hooks/harness_lib.py              | 200 +++++++++++++++++++++++++-----
 .claude/hooks/role.py                     |  39 +++---
 .claude/hooks/session_rules.py            |   3 +
 .claude/hooks/tests/test_session_rules.py |  16 +--
 .gitignore                                |   1 +
 6 files changed, 210 insertions(+), 56 deletions(-)
```

**지웠으면 하네스 코어 이식 작업 210줄이 통째로 사라졌다.** 워크트리 HEAD 가 `cd51894`(main 의 머지 커밋)라서 브랜치만 보면 "머지됨" 으로 보이는 것이 함정이다 — **HEAD 머지 여부만으로 판단하면 안 되는 사례**다. 사용자에게도 확인받았다.

### 4-2. `zen-satoshi-3227a2` — S3 보고서가 **미커밋 상태로만** 있다

- `A  Docs/Reviews/2026-09-16_S3_InterrogationClientV2.md` (342줄, staged, **커밋 안 됨**)
- 세션은 정지(`isRunning: false`)이나 판정 규칙 1 위반

내용이 `feat/interrogation-client-v2` 의 `a8c2344` 와 동일함을 확인했으므로 **실제 유실 위험은 없다.** 그럼에도 지우지 않았다 — 심문 v2 라운드가 아직 안 끝났고(1-1), 그 브랜치가 `main` 에 들어가기 전에는 회수본이 확정이 아니기 때문이다. **PR 이 머지된 뒤에 지운다.**

> 이것이 명세가 경고한 바로 그 사례다. S3 는 훅 G7 로 git 쓰기가 전부 막혀 커밋을 남길 수 없다. 워크트리를 지우는 쪽이 확인하지 않으면 검증 기록이 사라진다.

### 4-3. `sharp-visvesvaraya-64c8d3` — 미머지 커밋 3개

- 브랜치 `claude/sharp-visvesvaraya-64c8d3` = `ccd791e`, `origin/main` 에 **미머지**
- 미커밋 2개: `.vscode/settings.json`, `ProjectSettings/ShaderGraphSettings.asset`

판정 규칙 1·2 둘 다 위반. 커밋 내용 자체는 `feat/interrogation-client-v2` 에 같은 변경이 담겨 있으나(해시는 다름), 원본 브랜치를 라운드 종료 전에 없앨 이유가 없다.

### 4-4. `s3-verify-64c8d3` — detached `ccd791e`, 미머지

명세 2-2 참고표는 이것을 "정리 대상" 으로 적었지만, **2-1 판정 규칙이 우선한다**(명세가 "목록을 외우지 말고 이 규칙으로 판단한다" 고 지시).

- detached HEAD 커밋 `ccd791e` 가 `origin/main` 에 **미머지** → 규칙 2 위반
- 미커밋 2개(`.vscode/settings.json`, `ProjectSettings/ShaderGraphSettings.asset`) → 규칙 1 위반

두 잔여 파일은 S3 보고서 1장이 "Unity 배치모드가 만드는 부산물이지 편집이 아니다" 라고 밝힌 것이지만, 규칙 1 은 내용을 따지지 않고 비어 있을 것을 요구한다. 어차피 규칙 2 로도 막힌다. **참고표와 규칙이 어긋날 때는 규칙을 따랐다.**

### 4-5. `silly-kepler-5e9b6e` — 심문 v2 통합 세션, 라운드 미완

워크트리 자체는 깨끗하고 브랜치 `claude/silly-kepler-5e9b6e`(`215c085`)는 머지 상태다. 그러나 **착수 조건 1 이 미충족**이다(PR 미생성). 명세 1-1 이 "그 항목과 관련된 것은 건드리지 말라" 고 했고 사용자도 보류를 택했다. 후속 통합 세션이 이 워크트리를 다시 쓸 수 있다.

### 4-6. `docs-plan-v4` — 브레인 세션 사용 중

명세 1-2 의 명시적 금지 대상. `docs/spec-cleanup` 브랜치를 잡고 있고 브레인 세션(`CrimeScene 오케스트레이션 세션`)이 **실행 중**이다.

### 4-7. `eager-burnell-0c3c66` — 본 세션 자신의 워크트리

명세 1-2 의 명시적 금지 대상.

---

## 5. 지우지 않은 것 — 브랜치

| 브랜치 | 이유 |
|---|---|
| `main` | 기본 브랜치 |
| `feat/interrogation-client-v2` | **미머지.** 심문 v2 의 실제 산출물 4커밋이 여기에 있다. PR 이 아직 없으므로 그 라운드의 사실상 유일한 보관처다 |
| `claude/sharp-visvesvaraya-64c8d3` | 미머지 (4-3) |
| `claude/zen-gates-1f61aa` | 살아 있는 워크트리가 잡고 있음 (4-1) |
| `claude/zen-satoshi-3227a2` | 보류한 워크트리가 잡고 있음 (4-2) |
| `claude/silly-kepler-5e9b6e` | 보류한 워크트리가 잡고 있음 (4-5) |
| `docs/spec-cleanup` | 브레인 워크트리가 잡고 있음 (4-6) |
| `claude/eager-burnell-0c3c66` | 본 세션의 원래 칩 브랜치. 머지 상태이고 지금은 워크트리가 잡고 있지 않지만(`docs/cleanup-2026-09-16` 으로 전환했다), **실행 중인 세션에 속한 브랜치라 다음 라운드로 넘긴다** |

---

## 6. 파일 변경 — 루트 `GEMINI.md`

명세 4장대로 두 줄만 고쳤다. `@CLAUDE.md` 줄과 나머지 전부 그대로다.

```diff
-이 프로젝트의 고정 사실(폴더 담당, 핵심 클래스, 서버 API, 코딩 규약)은 CLAUDE.md 와 같다.
+이 프로젝트의 고정 사실(폴더 담당, 통합 씬, 코딩 규약)은 Docs/201_common.md 에,
+서버 API 는 Docs/206_server.md 에 있다. 작업 규칙은 CLAUDE.md 와 같다.

-사용법과 예시는 `Docs/Teammate_CLI_Guide.md` 를 읽는다.
+사용법과 예시는 `Docs/Harness/Teammate_CLI_Guide.md` 를 읽는다.
```

새 경로 `Docs/Harness/Teammate_CLI_Guide.md` 가 `origin/main` 에 실제로 존재함을 `git ls-tree` 로 확인했다.

---

## 7. 사용자 수동 삭제 요청 — 빈 폴더 3개

`git worktree remove` 가 **내용은 지웠으나 폴더 자체를 못 지웠다**(`Permission denied` — Windows 가 핸들을 점유 중). 명세대로 `--force` 는 쓰지 않았다. 이어서 `rmdir` 도 실패했다.

```
C:\Unity\Workspace\CrimeScene\.claude\worktrees\eloquent-liskov-3ed7f3
C:\Unity\Workspace\CrimeScene\.claude\worktrees\gifted-noether-b39305
C:\Unity\Workspace\CrimeScene\.claude\worktrees\sleepy-tesla-c7684b
```

**세 폴더 모두 파일 0개인 빈 폴더다**(`find -type f` 로 확인). `git worktree prune` 으로 **git 등록은 이미 해제**되어 `git worktree list` 에 나오지 않는다. 즉 기능상 문제는 없고 껍데기만 남았다.

탐색기에서 폴더를 삭제하면 끝이다. 점유가 안 풀리면 탐색기·에디터 창을 닫고 다시 시도한다. `git worktree prune` 은 이미 돌았으므로 삭제 후 추가 조치가 필요 없다.

과거 라운드의 실패 원인은 Unity `Library` 장경로였는데(2026-09-14), 이번 3개는 Unity 를 연 적 없는 문서·Jira 세션 워크트리라 원인이 다르다. **장경로가 아니라 핸들 점유**다.

---

## 8. 정리 후 상태

### `git worktree list`

```
C:/Unity/Workspace/CrimeScene                                             d01fddd [main]
C:/Unity/Workspace/CrimeScene/.claude/worktrees/docs-plan-v4              9e275f0 [docs/spec-cleanup]
C:/Unity/Workspace/CrimeScene/.claude/worktrees/eager-burnell-0c3c66      d01fddd [docs/cleanup-2026-09-16]
C:/Unity/Workspace/CrimeScene/.claude/worktrees/s3-verify-64c8d3          ccd791e (detached HEAD)
C:/Unity/Workspace/CrimeScene/.claude/worktrees/sharp-visvesvaraya-64c8d3 ccd791e [claude/sharp-visvesvaraya-64c8d3]
C:/Unity/Workspace/CrimeScene/.claude/worktrees/silly-kepler-5e9b6e       215c085 [claude/silly-kepler-5e9b6e]
C:/Unity/Workspace/CrimeScene/.claude/worktrees/zen-gates-1f61aa          cd51894 [claude/zen-gates-1f61aa]
C:/Unity/Workspace/CrimeScene/.claude/worktrees/zen-satoshi-3227a2        ae4c1fe [claude/zen-satoshi-3227a2]
```

워크트리 **11개 → 8개**(메인 트리 포함). 남은 7개 중 5개는 진행 중인 라운드의 것이고 2개는 살아 있는 세션(브레인·본 세션)의 것이다.

### `git branch`

```
  claude/eager-burnell-0c3c66
+ claude/sharp-visvesvaraya-64c8d3
+ claude/silly-kepler-5e9b6e
+ claude/zen-gates-1f61aa
+ claude/zen-satoshi-3227a2
* docs/cleanup-2026-09-16
+ docs/spec-cleanup
  feat/interrogation-client-v2
+ main
```

로컬 브랜치 **28개 → 9개**(이번 작업 브랜치 `docs/cleanup-2026-09-16` 포함).

---

## 9. 다음 라운드 정리 대상

이번에 보류한 것들이 언제 정리 가능해지는지 적어 둔다.

| 대상 | 해제 조건 |
|---|---|
| `sharp-visvesvaraya-64c8d3` + `claude/sharp-visvesvaraya-64c8d3` | `feat/interrogation-client-v2` PR 머지 후 |
| `s3-verify-64c8d3` (detached) | 같음. 잔여 2파일은 Unity 부산물이므로 규칙 1 판단 시 참고 |
| `zen-satoshi-3227a2` + `claude/zen-satoshi-3227a2` | 같음. 보고서가 `main` 에 들어간 것을 `git ls-tree origin/main Docs/Reviews/` 로 확인한 뒤 |
| `silly-kepler-5e9b6e` + `claude/silly-kepler-5e9b6e` | 같음 |
| `zen-gates-1f61aa` + `claude/zen-gates-1f61aa` | 하네스 코어 S2 가 커밋하고 세션이 끝난 뒤 |
| `claude/eager-burnell-0c3c66` | 본 세션 종료 후 |
| `docs/cleanup-2026-09-16` | 이 PR 머지 후 (`--delete-branch` 로 원격은 자동) |

---

## 문서 영향

**없음.**

이번 작업은 `GEMINI.md` 의 문서 경로 두 줄을 **다른 문서의 현재 사실에 맞춘 것**이지 사실 자체를 바꾼 것이 아니다. `Docs/201_common.md`·`Docs/206_server.md`·`Docs/Harness/Teammate_CLI_Guide.md` 의 내용은 그대로이며 갱신이 필요한 문서가 없다.

한 가지만 브레인에 넘긴다 — **명세 2-2 참고표와 2-1 판정 규칙이 어긋난 사례**(4-4)가 실제로 나왔다. 참고표는 시점 기록이라 고치지 않지만, 다음 정리 명세를 쓸 때도 "목록을 외우지 말고 규칙으로 판단한다" 문구를 반드시 유지하는 것이 좋다.

## Jira 반영 (워크플로 5단계)

이번 변경은 워크트리·브랜치 정리와 문서 경로 수정이며 **기능 티켓에 대응하지 않는다.** 명세에도 대상 이슈 키가 지정되지 않았다. Jira 갱신 대상 없음.
