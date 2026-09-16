# 통합 명세: 워크트리·브랜치 정리 + 루트 문서 경로 갱신

- 대상 브랜치: `docs/cleanup-2026-09-16`
- 작성: `[브레인] CrimeScene` 세션, 2026-09-16
- 하네스 개편 **2단계** (D4·D5). 명세 배경은 이 문서 5장

## 편집 허용 파일

- `GEMINI.md` (저장소 루트)
- `Docs/Reviews/2026-09-16_Integration_Cleanup.md` (신규, 보고서)

**그 외 파일은 고치지 않는다.** 이 작업의 본체는 파일 편집이 아니라 워크트리·브랜치 정리다.

---

## 1. 먼저 — 순서를 지킨다

**다른 세션이 쓰고 있는 워크트리를 지우면 그 세션의 작업이 날아간다.** 아래를 확인하기 전에는 아무것도 지우지 않는다.

### 1-1. 착수 조건

| 조건 | 확인 방법 |
|---|---|
| 심문 클라이언트 v2 통합 PR 이 **머지됨** | `gh pr list --state merged --limit 10` 또는 `git log origin/main --oneline` 에 `[Feat] 심문 클라이언트 v2` 존재 |
| 그 통합이 **S3 보고서를 회수했음** | `git show origin/main --stat` 에 `Docs/Reviews/2026-09-16_S3_InterrogationClientV2.md` 가 포함 |
| 하네스 코어 S2 가 **끝났음** | 사용자에게 확인. 워크트리 `zen-gates-1f61aa` 가 그 세션이다 |

**하나라도 미충족이면 그 항목과 관련된 워크트리·브랜치는 건드리지 말고, 나머지만 정리한 뒤 보고서에 "보류" 로 적는다.** 사용자에게 물어도 된다.

### 1-2. 절대 지우지 않는 것

- **현재 이 세션 자신의 워크트리**
- 브레인 세션이 쓰는 `.claude/worktrees/docs-plan-v4`
- 살아 있는 세션의 워크트리. 판단이 안 서면 지우지 않고 보고서에 적는다

---

## 2. 워크트리 정리

### 2-1. 판정 규칙 (목록을 외우지 말고 이 규칙으로 판단한다)

워크트리 하나를 지워도 되는 조건은 **전부** 만족할 때다.

1. `git -C <워크트리> status --porcelain` 이 **비어 있다** (커밋되지 않은 변경 없음)
2. 그 워크트리의 브랜치가 `origin/main` 에 **머지됐다** (`git merge-base --is-ancestor <브랜치> origin/main`), 또는 detached HEAD 이고 그 커밋이 머지됐다
3. 그 워크트리를 쓰는 세션이 **살아 있지 않다**

1번이 비어 있지 않으면 **무엇이 남아 있는지 보고서에 적고 지우지 않는다.** 남의 세션 산출물일 수 있다 — 이번 라운드에 S3 보고서가 실제로 그런 경우였다.

### 2-2. 2026-09-16 기준 상태 (참고용, 실행 시 다시 확인할 것)

| 워크트리 | 브랜치 | 판단 |
|---|---|---|
| `eloquent-liskov-3ed7f3` | `docs/teammate-cli-config` (머지됨) | 정리 대상 |
| `gifted-noether-b39305` | `claude/confident-merkle-dfb005` (머지됨) | 정리 대상 |
| `sleepy-tesla-c7684b` | `claude/inspiring-lovelace-b77781` (머지됨) | 정리 대상 |
| `s3-verify-64c8d3` | detached `ccd791e` | 정리 대상 (S3 의 컴파일 확인용) |
| `sharp-visvesvaraya-64c8d3` | `claude/sharp-visvesvaraya-64c8d3` (미머지) | **통합 PR 머지 후** |
| `zen-satoshi-3227a2` | `claude/zen-satoshi-3227a2` | **S3 보고서 회수 확인 후** |
| `silly-kepler-5e9b6e` | `claude/silly-kepler-5e9b6e` | 심문 v2 통합 세션. **끝난 뒤** |
| `zen-gates-1f61aa` | `claude/zen-gates-1f61aa` | 하네스 코어 S2. **진행 중이면 보류** |
| `docs-plan-v4` | (브레인) | **건드리지 않는다** |

### 2-3. 삭제 절차

```
git worktree remove <경로>
```

**Unity `Library` 의 긴 경로 때문에 실패할 수 있다.** 이때 `--force` 를 쓰지 말고, 실패한 경로를 보고서에 모아 **사용자에게 수동 삭제를 요청**한다(탐색기에서 폴더 삭제 후 `git worktree prune`). 과거 라운드에서도 같은 실패가 있었다.

삭제 후 `git worktree prune` 으로 등록 정보를 정리한다.

---

## 3. 브랜치 정리

`origin/main` 에 머지된 로컬 브랜치를 지운다. **머지 여부를 확인하고 `-d`(소문자)로 지운다.** `-D` 는 쓰지 않는다 — 미머지 브랜치를 실수로 지우는 것을 막기 위해서다.

```
git merge-base --is-ancestor <브랜치> origin/main && git branch -d <브랜치>
```

2026-09-16 기준 머지된 것: `docs/*` 15개(`briefing-0915`, `claude-md-split`, `harness-user-scope`, `plan-v2-ending`, `plan-v3-scene`, `plan-v4`, `plan-v5`, `plan-v6`, `restructure`, `spec-evidence-session`, `spec-harness-core`, `spec-integration-client-v2`, `spec-interrogation-v2-client`, `spec-teammate-cli`, `sync-2026-09-16`, `teammate-cli`, `teammate-cli-config`)과 `claude/*` 중 머지된 것.

**지우지 않는다**: `main`, `claude/sharp-visvesvaraya-64c8d3`(미머지), `feat/interrogation-client-v2`(통합 작업 브랜치), 살아 있는 워크트리가 잡고 있는 브랜치.

워크트리가 잡고 있는 브랜치는 워크트리를 먼저 지워야 삭제된다. 순서가 꼬이면 그 브랜치는 다음 라운드로 넘긴다.

---

## 4. 루트 `GEMINI.md` 경로 갱신

`Docs/` 재편(PR #113)과 `CLAUDE.md` 분리(PR #109·#111)가 반영되지 않았다. 아래 두 줄을 고친다.

**현재**

```
이 프로젝트의 고정 사실(폴더 담당, 핵심 클래스, 서버 API, 코딩 규약)은 CLAUDE.md 와 같다.
...
사용법과 예시는 `Docs/Teammate_CLI_Guide.md` 를 읽는다.
```

**바꿀 내용**

```
이 프로젝트의 고정 사실(폴더 담당, 통합 씬, 코딩 규약)은 Docs/201_common.md 에,
서버 API 는 Docs/206_server.md 에 있다. 작업 규칙은 CLAUDE.md 와 같다.
...
사용법과 예시는 `Docs/Harness/Teammate_CLI_Guide.md` 를 읽는다.
```

나머지 줄은 그대로 둔다. `@CLAUDE.md` 줄도 유지한다.

---

## 5. 배경 — 왜 이 작업이 필요한가

워크트리가 **9개까지 쌓였고 그중 절반이 역할이 끝난 것**이었다. 원인은 위치가 아니라 **정리 절차가 없다는 것**이다.

- 세션이 끝나도 워크트리·브랜치가 남는다. 누구도 치우는 단계를 맡지 않았다
- 브레인은 훅 G5 로 브랜치 삭제가 막혀 있다(설계대로다 — 파괴적 git 은 통합 몫)
- Unity `Library` 장경로 때문에 삭제가 실패하면 그대로 방치됐다

**워크트리 위치를 저장소 밖으로 옮기는 안은 채택하지 않았다.** 칩으로 배포된 세션의 워크트리는 Claude Code 가 `.claude/worktrees/` 아래에 자동으로 만들기 때문에 위치를 바꿀 수 없다. 옮길 수 있는 것은 브레인의 수동 워크트리뿐이라 효과가 절반이고, 경로만 흩어진다. **위치는 그대로 두고 정리 절차로 푼다.**

정리를 워크플로에 넣는 규칙 변경은 브레인이 `~/.claude/CLAUDE.md` 에 따로 반영한다. 이 명세의 범위가 아니다.

---

## 6. 보고

`Docs/Reviews/2026-09-16_Integration_Cleanup.md`

- 착수 조건 3가지의 확인 결과
- 지운 워크트리·브랜치 목록
- **지우지 않은 것과 그 이유** (이쪽이 더 중요하다)
- `git worktree remove` 가 실패한 경로 — 사용자 수동 삭제 요청 목록
- 정리 후 `git worktree list` 와 `git branch` 결과
- `## 문서 영향` 절 (워크플로 6단계). 이번 작업은 `Docs/` 를 거의 안 건드리므로 "없음" 일 가능성이 높다

## 7. 커밋·PR

- 브랜치 `docs/cleanup-2026-09-16`
- 변경 파일은 `GEMINI.md` 와 보고서 둘뿐이다
- `GEMINI.md` 는 저장소 루트라 **Claude 머지 범위 밖**이다(`CLAUDE.md` 4절). PR 을 만들고 **사용자가 직접 머지**한다
