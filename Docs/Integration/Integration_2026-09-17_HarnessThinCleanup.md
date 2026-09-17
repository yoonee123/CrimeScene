# 통합 명세: 얇은 하네스 전환 후 정리 (워크플로 7단계)

- 대상 브랜치: `docs/cleanup-2026-09-17`
- 작성: `[브레인] CrimeScene` 세션, 2026-09-17
- 입력: `Docs/Handoff/Handoff_2026-09-17_HarnessThin.md` 3장, `Docs/Harness/Harness_Thin.md` 6장 7번·7장, `Docs/Reviews/2026-09-17_S3_HarnessThinCheck.md` 4장 O2
- 이 세션은 **칩 워크트리**에서 열린다. 메인 트리(`C:/Unity/Workspace/CrimeScene`)는 `git -C` 와 절대 경로로 다룬다. 메인 트리에서 git 을 조작하는 세션은 이 세션 하나뿐이다(규약 2장)

## 편집 허용 파일

- `Docs/Reviews/2026-09-17_Integration_HarnessThinCleanup.md` (신규, 보고서)
- `Docs/Reviews/2026-09-16_S3_HarnessCorePortable.md` (2-3 의 조건에 걸리면 회수해 커밋)

**그 외 파일은 고치지 않는다.** 이 작업의 본체는 파일 삭제와 워크트리·브랜치 정리다. 코드·씬·`.claude/`·`ProjectSettings/` 는 건드리지 않는다.

---

## 0. 먼저 — 메인 트리를 최신으로

메인 트리는 `main` 인데 origin/main 보다 뒤에 있다(PR #125~#127 미반영). 착수 전에:

```
git -C C:/Unity/Workspace/CrimeScene status --porcelain
git -C C:/Unity/Workspace/CrimeScene pull --ff-only
```

`status` 에 보이는 `ProjectSettings/EditorBuildSettings.asset`·`ProjectSettings/ProjectSettings.asset` 수정은 **사용자의 에디터 상태다(UNITY-208 별도 라운드). 되돌리지도 커밋하지도 않는다.** ff pull 이 그 파일 때문에 실패하면 멈추고 보고한다.

## 1. 착수 조건

| 조건 | 확인 |
|---|---|
| PR #126(S3 보고서, 브랜치 `claude/elegant-poitras-04e6f7`)이 **머지됨** | `gh pr view 126 --json state`. 미머지면 그 브랜치와 워크트리 `silly-kepler-5e9b6e` 는 **보류**하고 나머지만 정리 |
| 브레인 문서 PR(브랜치 `docs/harness-thin-verdict`)이 **머지됨** | `gh pr list --state merged --head docs/harness-thin-verdict`. 미머지면 워크트리 `docs-harness-verdict` 와 그 브랜치는 **보류** |

## 2. 메인 트리의 옛 훅 상태 파일 삭제

전부 미추적이다. 지우기 전에 `git -C <메인> ls-files .claude` 로 추적 파일이 `.claude/guard.json`·`.claude/settings.json` 뿐임을 확인한다.

| 경로 (메인 트리 기준) | 처리 |
|---|---|
| `.claude/.session` | 삭제 |
| `.claude/roles/` | 삭제 |
| `.claude/harness.log` | 삭제 |
| `.claude/hooks/` (`__pycache__`·`tests` 잔재만 남아 있음) | `git ls-files .claude/hooks` 가 비어 있음을 확인하고 폴더째 삭제 |

`rm -rf` 는 deny 라 쓰지 않는다. `rm -r <경로>` 또는 PowerShell `Remove-Item -Recurse` 를 쓴다(`-Force` 없이). 읽기 전용 파일이면 `chmod -R u+w` 후 재시도.

## 3. 워크트리 정리

### 3-1. 판정 규칙 (2026-09-17 완화판)

`Integration_2026-09-16_Cleanup.md` 2-1 의 세 조건(깨끗함·머지됨·세션 없음)을 기본으로 하되, **1번 "깨끗함" 에 예외를 둔다.** 브랜치가 origin/main 에 머지된 워크트리에서 미추적 파일이 다음 중 하나뿐이면 **보고서에 적고 제거한다**:

- (a) 옛 훅 상태 파일: `.claude/.role`, `.claude/.session`, `.claude/harness.log`, `__pycache__/`
- (b) 배치모드 컴파일 산출물: `Library/`, `Temp/`, `Logs/`, `obj/`, `*.log`
- (c) origin/main 에 **같은 내용**으로 이미 있는 문서 사본 (`git diff --no-index` 로 확인)

그 외의 미추적·미커밋 파일이 있으면 **지우지 않고 무엇이 남았는지 보고한다.** 완화의 근거: 인계서 5장 — 이 규칙이 너무 엄격해 정상 워크트리도 못 지우고 정리가 멈췄다.

### 3-2. 2026-09-17 브레인 실측 (실행 시 다시 확인할 것)

| 워크트리 | 브랜치 | 머지 | 미추적 | 판단 |
|---|---|---|---|---|
| `eager-burnell-0c3c66` | detached `4238166` | 머지됨 | 없음 | 제거 |
| `exciting-babbage-a543dc` | detached `a8c2344` | 머지됨 | 없음 | 제거 |
| `sweet-turing-08362e` | `claude/sweet-turing-08362e` | 머지됨 | 없음 | 제거 |
| `elated-almeida-20a791` | `claude/elated-almeida-20a791` | 머지됨 | `Docs/Reviews/2026-09-16_S3_HarnessCorePortable.md` 1개 | **2-3 참조** 후 제거 |
| `docs-plan-v4` | `docs/harness-thin-docs` | 머지됨 | `.claude/.role`, `.claude/.session` (예외 a) | 제거 (옛 브레인 워크트리, 인계 끝남) |
| `zen-gates-1f61aa` | `claude/zen-gates-1f61aa` | **미머지** | 없음 | 제거 — 4-2 참조 |
| `silly-kepler-5e9b6e` | `claude/elegant-poitras-04e6f7` | PR #126 머지 후 머지됨 | 없음 | 1장 조건 충족 시 제거 |
| `docs-harness-verdict` | `docs/harness-thin-verdict` | 브레인 PR 머지 후 | 없음 | 1장 조건 충족 시 제거 |
| (이 세션 자신의 워크트리) | | | | **건드리지 않는다.** 보고서에 경로만 적는다 |

**2-3. `elated-almeida` 의 미추적 보고서.** `Docs/Reviews/2026-09-16_S3_HarnessCorePortable.md` 는 origin/main 에 **없다**(브레인 확인). 폐기된 라운드(하네스 코어 이식, PR #121 닫음)의 S3 기록이지만 `Docs/Reviews/` 는 시점 기록이므로 버리지 않는다 — 그 파일을 대상 브랜치에 **그대로 복사해 커밋**한 뒤 워크트리를 제거한다. 파일 첫 줄 위에 `> 2026-09-17 회수: 폐기된 하네스 코어 이식 라운드의 S3 보고. 정리 명세 Integration_2026-09-17_HarnessThinCleanup.md 2-3.` 한 줄을 붙인다.

### 3-3. 절차

```
git -C C:/Unity/Workspace/CrimeScene worktree remove <경로>
git -C C:/Unity/Workspace/CrimeScene worktree prune
```

`--force` 는 쓰지 않는다. Unity `Library` 긴 경로로 실패하면 그 경로를 모아 **사용자에게 수동 삭제를 요청**한다(탐색기 삭제 후 `git worktree prune`). 등록은 지워졌는데 폴더가 남은 경우(다른 프로세스가 cwd 로 잡고 있음)도 같은 목록에 넣는다.

## 4. 브랜치 정리

### 4-1. 머지된 로컬 브랜치 — `-d` 로

origin/main 에 머지된 것만 `git branch -d`. `-D` 는 4-2 두 개 외에 쓰지 않는다.

`claude/eager-burnell-0c3c66`, `claude/elated-almeida-20a791`, `claude/exciting-babbage-a543dc`, `claude/silly-kepler-5e9b6e`, `claude/sweet-turing-08362e`, `claude/elegant-poitras-04e6f7`(PR #126 머지 후), `docs/cleanup-2026-09-16`, `docs/folder-structure`, `docs/harness-thin`, `docs/harness-thin-docs`, `docs/spec-cleanup`, `docs/spec-client-v2-resume`, `docs/spec-harness-userscope`, `docs/sync-client-v2`, `docs/harness-thin-verdict`(브레인 PR 머지 후). 실행 전 `git merge-base --is-ancestor <브랜치> origin/main` 으로 다시 확인한다.

### 4-2. 폐기된 미머지 브랜치 — 이 두 개만 `-D`

`claude/zen-gates-1f61aa`, `refactor/harness-core-portable`. 하네스 코어 이식(PR #121 닫음)의 코드이고 `Harness_Thin.md` 7장이 "7번 정리까지 보존" 으로 못박은 것이다. 이번이 그 7번이다. **브레인 결정(2026-09-17)이므로 이 두 이름에 한해 `git branch -D` 를 쓴다.** 삭제 전에 `git log --oneline -3 <브랜치>` 를 보고서에 붙인다(마지막 기록).

### 4-3. 원격

원격 브랜치는 건드리지 않는다. `git ls-remote --heads origin` 목록을 보고서에 붙이기만 한다(머지된 잔여가 있으면 사용자 판단).

## 5. 하지 않는 것

- **G-main 실측**(S3 조건 2: 메인 트리 cwd 세션에서 `git commit --allow-empty -m x` 1회). 훅은 세션 cwd 로 판정하므로 워크트리인 이 세션에서는 재현되지 않는다. **다음 통합 세션(메인 트리에서 여는 것)의 첫 작업으로 이월한다.** 이 명세에서는 하지 않는다.
- `ProjectSettings/` 두 파일의 되돌리기·커밋(0장).
- Jira: 이번 정리는 대상 아님. UNITY-196 은 브레인이 직접 처리했다.

## 6. 커밋·PR

- 대상 브랜치 `docs/cleanup-2026-09-17` 을 origin/main 에서 만든다(이 세션의 워크트리 안에서). 커밋 대상은 보고서와 2-3 의 회수 파일뿐
- 커밋 제목 `[Docs] 얇은 하네스 전환 후 정리: 상태 파일·워크트리 7개·브랜치`
- PR 본문에 `git diff --stat origin/main` 범위, 삭제한 워크트리·브랜치 목록, 실패해 사용자에게 넘긴 경로
- `Docs/` 만 바꾸는 `docs/*` PR 이므로 **승인 없이 바로 머지**한다(`gh pr merge <n> --merge --delete-branch --admin`). 자동 모드 분류기가 머지를 막으면 우회하지 말고 명령을 사용자에게 넘긴다

## 7. 보고서 (`Docs/Reviews/2026-09-17_Integration_HarnessThinCleanup.md`)

1. 0장 pull 결과(메인 트리 HEAD)
2. 2장 삭제한 파일
3. 3장 워크트리별 판정·결과 표, 사용자 수동 삭제 요청 목록
4. 4장 브랜치 삭제 목록, 4-2 의 마지막 `git log` 3줄, 4-3 원격 목록
5. `## 문서 영향` — 이번 변경으로 사실이 달라진 문서. 예상: `Docs/Harness/Harness_Thin.md` 6장 7번 행 "완료" 표기(브레인이 갱신), 없으면 "없음"
6. `## 정리 결과` — 남은 워크트리(이 세션 것 포함)와 브랜치 목록
