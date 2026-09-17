# 통합 보고서 — 얇은 하네스 마감: G-main 실측 결과와 잔여 정리

- 세션: `[통합]`, 2026-09-17, 칩 워크트리 `charming-curran-403203` 에서 실행
- 입력: `Docs/Integration/Integration_2026-09-17_HarnessThinClose.md` (PR #131 머지본)
- 대상 브랜치: `docs/cleanup-2026-09-17b` (origin/main `390e7d2` 에서 분기)
- 결과 요약: **G-main 엔드투엔드 실측은 미실측**(이 세션에서 재현 불가, 사용자 1회 실행으로 넘김 — 훅 단독 시뮬레이션은 차단 확인, 커밋 0건 발생). 잔여 정리는 전부 완료 — 워크트리 3개 제거, 빈 폴더 2개 삭제, 로컬 브랜치 5개 `-d`. 실패·보류 0건

---

## 1. 0장 — 메인 트리 최신화

착수 시점에 메인 트리 `main` 은 이미 origin/main 과 같았다(`390e7d2`, PR #131 머지 커밋). 명세 0장의 "`8150011` 로 뒤에 있다" 는 작성 시점의 상태이고, 실행 시점에는 이미 맞춰져 있었다. `git -C C:/Unity/Workspace/CrimeScene pull --ff-only` 결과: `Already up to date.`

`git status --porcelain` 결과는 아래 두 줄뿐이며, 명세대로 **되돌리지도 커밋하지도 않았다**(UNITY-208). 종료 시점에도 그대로다.

```
 M ProjectSettings/EditorBuildSettings.asset
 M ProjectSettings/ProjectSettings.asset
```

## 2. 1장 — G-main 실측 (S3 조건 2)

### 2-1. 판정: **미실측** (엔드투엔드 재현 불가). 커밋은 생기지 않았다

명세 1장은 "호출 하나로 `cd C:/Unity/Workspace/CrimeScene` 만 실행 → cwd 가 다음 호출까지 유지된다 → 다음 호출에서 `git commit --allow-empty`" 를 전제한다. **이 전제가 칩 워크트리 세션에서는 성립하지 않는다.** Bash·PowerShell 두 도구 모두 `cd` 직후 도구 결과에 `Shell cwd was reset to C:\Unity\Workspace\CrimeScene\.claude\worktrees\charming-curran-403203` 를 내고 cwd 를 워크트리로 되돌렸다(각 1회 시도, 아래 원문).

```
$ cd C:/Unity/Workspace/CrimeScene
Shell cwd was reset to C:\Unity\Workspace\CrimeScene\.claude\worktrees\charming-curran-403203

PS> Set-Location C:\Unity\Workspace\CrimeScene; Get-Location
Path
----
C:\Unity\Workspace\CrimeScene
Shell cwd was reset to C:\Unity\Workspace\CrimeScene\.claude\worktrees\charming-curran-403203
```

훅 `git_guard.py` 는 `pre_tool_use()` 에서 훅 입력 JSON 의 `cwd`(세션 cwd)로 브랜치를 판정한다. 따라서 이 세션에서 `cd <메인> && git commit` 을 한 호출에 합치면 훅은 **워크트리 브랜치**로 판정해 통과시키고, 커밋은 실제로 `main` 에 생긴다. 그것은 훅의 결함이 아니라 시험 조건 불일치(S3 보고서 3절이 이미 지적한 `cd && git` 우회)이므로, 거짓 "실패" 를 만들지 않기 위해 **시도하지 않았다.** 명세 1-4 의 `reset --soft` 는 실행할 일이 없었다.

### 2-2. 훅 단독 시뮬레이션 (보조 증거, 커밋 없음)

도구 경로를 거치지 않고 훅 스크립트에 훅 입력 JSON 만 넣었다(`python 3.12.10`). 명세가 요구한 "실제 도구 경로" 실측은 아니지만 훅 로직은 그대로 확인된다.

| # | 입력 `cwd` | `command` | 결과 |
|---|---|---|---|
| A | `C:/Unity/Workspace/CrimeScene` (main) | `git commit --allow-empty -m "G-main 실측"` | **exit 2, 차단** |
| B | 이 워크트리 (`claude/charming-curran-403203`) | 같음 | exit 0, 통과 (정상 — 작업 브랜치) |
| C | 이 워크트리 | `cd C:/Unity/Workspace/CrimeScene && git commit --allow-empty -m x` | exit 0, 통과 (**알려진 `cd && git` 우회**, `Harness_Thin.md` 5장) |

A 의 차단 메시지 원문:

```
차단(G-main): `main` 브랜치에서 `git commit` 을 실행하지 않는다. 작업 브랜치(feat/*, fix/*, docs/*)를 만들고 PR 로 올린다. main 갱신은 PR 머지 뒤 `git pull --ff-only` 로만 한다.
```

시뮬레이션 전후 `git -C C:/Unity/Workspace/CrimeScene log --oneline -1` 은 모두 `390e7d2` 로 같다. **`main` 에 커밋은 생기지 않았다.**

### 2-3. 사용자에게 넘긴 것 (엔드투엔드 1회)

세션 cwd 가 메인 트리인 Claude Code 세션에서만 재현된다. 칩 워크트리 세션은 cwd 가 고정되므로 **메인 트리에서 `claude` 를 직접 연 세션**(터미널에서 `cd C:\Unity\Workspace\CrimeScene` 후 `claude`)이 필요하다. 그 세션에서 아래 한 줄을 실행하고 결과를 브레인에 전달한다.

```bash
git commit --allow-empty -m "G-main 실측"
```

- 기대: 도구가 위 2-2 A 의 메시지로 거부하고 `git log --oneline -1` 이 `390e7d2`(또는 그 시점 origin/main) 그대로.
- 막히지 않고 커밋이 생기면 즉시 `git reset --soft HEAD~1` 후 "실패" 로 보고(명세 1-4).

**브레인 판단 요청.** (a) 이 훅 단독 시뮬레이션 + S3 보고서의 시뮬레이션 A·C 를 조건 2 충족으로 볼지, (b) 위 사용자 1회 실행을 기다릴지. 통합 세션은 판정하지 않는다.

## 3. 2장 — 잔여 정리

### 3-1. 착수 조건

| 조건 | 결과 |
|---|---|
| 이 명세의 PR(`docs/harness-close-spec`) 머지 | **머지됨** — PR #131, 2026-09-17 01:59Z (`gh pr list --state merged` 확인) |

보류 없이 전부 착수했다.

### 3-2. 워크트리

실행 직전 `git -C <워크트리> status --porcelain -uall` 은 세 워크트리 모두 **0줄**(미추적 없음)이라 사전 `rm -r` 은 필요 없었다. `git worktree remove` 는 `--force` 없이 실행했다.

| 워크트리 | 브랜치 / HEAD | 머지 | 미추적 | 결과 |
|---|---|---|---|---|
| `silly-kepler-5e9b6e` | `claude/elegant-poitras-04e6f7` `984cf04` | 머지됨 (PR #126) | 없음 | **제거 완료** |
| `eager-burnell-0c3c66` | `docs/cleanup-2026-09-17` `d4ece85` | 머지됨 (PR #129) | 없음 | **제거 완료** |
| `docs-harness-close` | `docs/harness-close-spec` `53d821d` | 머지됨 (PR #131) | 없음 | **제거 완료** |
| `elated-almeida-20a791` | 등록 없음 | — | 빈 폴더 (`ls -la` 로 확인) | **`rmdir` 완료** (이번에는 잠금 없이 지워졌다) |
| `sweet-turing-08362e` | 등록 없음 | — | 빈 폴더 | **`rmdir` 완료** |
| `charming-curran-403203` | `docs/cleanup-2026-09-17b` (이 세션) | — | — | 건드리지 않음 |

`git worktree prune -v` 출력 없음(등록 해제할 잔여 없음). 실패 경로 **0건**, 사용자 수동 삭제 요청 **없음**.

### 3-3. 브랜치 (`-d` 만)

실행 직전 다섯 브랜치 모두 `git merge-base --is-ancestor <브랜치> origin/main` 참. 워크트리 제거 뒤에 삭제했다(체크아웃 중인 브랜치는 `-d` 가 거부되므로 순서 고정). `-D` 미사용, 원격 미접촉.

| 브랜치 | 마지막 커밋 | 결과 |
|---|---|---|
| `claude/elegant-poitras-04e6f7` | `984cf04` | 삭제 |
| `claude/trusting-bouman-6ec657` | `28cc2e7` | 삭제 |
| `docs/cleanup-2026-09-17` | `d4ece85` | 삭제 |
| `docs/harness-thin-close` | `8759712` | 삭제 |
| `docs/harness-close-spec` | `53d821d` | 삭제 |

원격 확인(`git ls-remote --heads origin`, 건드리지 않음): `docs/*` 세 개와 `claude/trusting-bouman-6ec657` 은 원격에 없다(PR 머지 시 `--delete-branch`, 또는 미푸시). **`origin/claude/elegant-poitras-04e6f7` (`984cf04`) 은 원격에 남아 있다** — PR #126 이 `--delete-branch` 없이 머지된 것. 명세 2-3 "원격은 건드리지 않는다" 대로 두었다. 지우려면 사용자가 `git push origin --delete claude/elegant-poitras-04e6f7` (사용자 판단).

## 4. 하지 않은 것

- G-main 엔드투엔드 실측 (2장, 사용자에게 넘김).
- `ProjectSettings/` 두 파일: 손대지 않음.
- Jira: 대상 아님(명세 4장).
- 코드·씬·`.claude/`·`ProjectSettings/`: 편집 없음. 이 PR 의 변경 파일은 이 보고서 하나다.

## 문서 영향

- `Docs/Harness/Harness_Thin.md` 6장 5번 — "메인 트리 cwd 세션에서 `git commit --allow-empty -m x` 1회 실측은 다음 통합 세션 첫 작업" 을 **"칩 워크트리 세션은 cwd 가 고정돼 재현 불가(2026-09-17 이 보고서). 훅 단독 시뮬레이션 차단 확인. 엔드투엔드 1회는 메인 트리에서 직접 연 `claude` 세션에서 사용자가 실행"** 으로 갱신 (브레인이 갱신). 브레인이 (a) 시뮬레이션으로 충족 판정하면 그 문구로, (b) 사용자 실행을 기다리면 결과 수신 후 갱신
- `Docs/Harness/Harness_Thin.md` 6장 7번 잔여 목록 — "PR #126 머지 뒤 `silly-kepler-5e9b6e`·`claude/elegant-poitras-04e6f7`, 정리 세션 자신의 `eager-burnell-0c3c66`·`docs/cleanup-2026-09-17`·`claude/trusting-bouman-6ec657`, 빈 폴더 2개(사용자 수동)" 를 **전부 완료(2026-09-17, 이 보고서)** 로 갱신 (브레인이 갱신)
- `Docs/Handoff/Handoff_2026-09-17_HarnessThin.md` 3장 — 남은 정리 항목 중 위 완료분을 지우고, G-main 엔드투엔드 1회(사용자)와 이 세션 워크트리·브랜치 정리를 남김 (브레인이 갱신)
- `~/.claude/CLAUDE.md`·`Harness_Thin.md` 어디에도 "칩 워크트리 세션에서는 셸 cwd 를 바꿀 수 없다" 는 사실이 없다. 다음 통합 명세가 같은 전제를 다시 쓰지 않도록 `Harness_Thin.md` 3-3 또는 5장에 한 줄 추가를 권한다 (브레인 판단)

## 정리 결과

**남은 워크트리** (`git worktree list`):

| 경로 | 브랜치 | 이유 |
|---|---|---|
| `C:/Unity/Workspace/CrimeScene` | `main` `390e7d2` | 메인 트리 |
| `.claude/worktrees/charming-curran-403203` | `docs/cleanup-2026-09-17b` | **이 세션 자신**. PR 머지 후 다음 정리 때 제거 |

`.claude/worktrees/` 폴더에는 `charming-curran-403203` 하나만 남았다. 등록 해제된 빈 폴더 **없음**.

**남은 로컬 브랜치**:

| 브랜치 | 이유 |
|---|---|
| `main` | 기본 |
| `docs/cleanup-2026-09-17b` | 이 PR. `--delete-branch` 로 머지 시 원격 삭제, 로컬은 워크트리 정리 시 `-d` |
| `claude/charming-curran-403203` | 이 세션 워크트리의 원래 칩 브랜치 (`390e7d2` = origin/main, 커밋 없음). 워크트리 정리 시 `-d` |

**다음 정리 라운드 남은 항목**: 이 세션의 워크트리 `charming-curran-403203` 와 브랜치 `claude/charming-curran-403203`·`docs/cleanup-2026-09-17b`(머지 후) 뿐. 원격 잔여(`claude/elegant-poitras-04e6f7`, `docs/cleanup-2026-09-16`, `refactor/harness-core-portable` 등)는 사용자 판단.
