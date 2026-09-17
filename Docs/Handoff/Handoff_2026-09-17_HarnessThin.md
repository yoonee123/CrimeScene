# 브레인 인계 — 얇은 하네스 전환 (2026-09-17)

이 세션(`docs-plan-v4` 워크트리)은 **옛 역할 훅을 단 마지막 브레인 세션**이라 교체한다. 새 브레인 세션은 전환 후에 열려 옛 훅이 없다 — 파괴적 git 만 사용자 홈 deny 로 막히고 브랜치·워크트리 정리는 자유롭다. 아래를 그대로 이어받으면 된다.

## 1. 확정 — 끝난 것 (되돌리지 말 것)

얇은 하네스 전환의 **설정·문서**는 origin/main 에 전부 반영됐다.

| PR | 내용 | 상태 |
|---|---|---|
| #122 | `Docs/Harness/Harness_Thin.md` (정본 명세) + 통합 지시 | 머지 |
| #123 | 가이드·README·CLAUDE.md 3절 반영, 옛 하네스 문서 3건 폐기 표시 | 머지 |
| #124 | 저장소 `.claude/settings.json`(deny) + `.claude/guard.json`, 옛 훅·harness.json 제거 | 머지 |
| #125 | 통합 보고서 `Docs/Reviews/2026-09-17_Integration_HarnessThin.md` | 머지 |

- 사용자 홈 `~/.claude/settings.json`: deny 21개 + `git_guard.py` 훅 등록. 적용·동작 확인됨. 백업 `~/.claude/harness-backup-20260917-092904/`.
- `~/.claude/hooks/git_guard.py`: 상태 없는 단일 훅, 11/11 테스트 통과. G-main·G-merge·N-tree.
- `~/.claude/CLAUDE.md` §7 얇은 하네스로 재작성, §4 워크플로 7단계.

## 2. 진행 중 — 검증

- **S3 차단 확인 칩** `task_b01b6744` ("얇은 하네스 차단 확인") 이 별도 세션에서 도는 중. 7개 차단 시나리오가 실제로 막히는지 검증.
- **규칙: 하나라도 통과(=막혀야 하는데 안 막힘)하면 전환을 되돌린다.** 이 보고를 받기 전에는 Portfolio 전환·Jira 로 넘어가지 않는다.
- 보고는 PR 로 오고 브레인이 머지한다.

## 3. 정리 — 남은 것 (새 세션이 처리)

> **2026-09-17 후속 (새 브레인).** 2장 S3 는 조건부 채택(`Harness_Thin.md` 6장 5번), 4장 1·2번은 완료(Portfolio main `63b63f6`, UNITY-196 완료 전이). 아래 3장 목록은 통합 세션이 PR #129 로 처리했다(`Reviews/2026-09-17_Integration_HarnessThinCleanup.md`). **아직 남은 것:** PR #126 머지 뒤 `silly-kepler-5e9b6e` 워크트리·`claude/elegant-poitras-04e6f7`, 정리 세션 자신의 `eager-burnell-0c3c66`·`docs/cleanup-2026-09-17`·`claude/trusting-bouman-6ec657`, 빈 폴더 `elated-almeida-20a791`·`sweet-turing-08362e`(다른 프로세스가 cwd 로 잡아 사용자 수동), 원격 잔여 `docs/cleanup-2026-09-16`·`refactor/harness-core-portable`(사용자 판단), G-main 실측(메인 트리 통합 세션 첫 작업). 5장 판정 완화는 정리 명세 3-1 에 반영했고, 추가 교훈: `git worktree remove` 는 미추적 파일만 있어도 거부하므로 폐기 판정 파일을 먼저 지운다. 훅 G-main 은 세션 cwd 가 메인 트리(`main`)면 워크트리 브랜치로의 push 도 막으므로, 브레인은 문서 워크트리로 `cd` 한 다음 호출에서 push 한다.

옛 훅이 없는 새 세션에서 평범한 git 으로 치운다.

**메인 트리 상태 파일** (옛 훅 잔재, origin/main 엔 없음):
- `.claude/.session`, `.claude/roles/`, `.claude/harness.log`, `.claude/hooks/__pycache__`
- 이 세션에서는 옛 훅이 R3 로 삭제를 막았다. 새 세션은 자유롭게 지운다.

**미머지 브랜치·워크트리** (판정 규칙 2-1 에 걸려 통합 세션이 못 지움):
- 워크트리: `zen-gates-1f61aa`(미머지 브랜치), `elated-almeida-20a791`(미추적 S3 보고서 잔존), 그 외 `eager-burnell`·`exciting-babbage`·`silly-kepler`·`sweet-turing`
- 브랜치: `claude/zen-gates-1f61aa`, `claude/elated-almeida-20a791`, `refactor/harness-core-portable`, `refactor/harness-thin`
- 머지된 로컬 `docs/*` 브랜치 8개
- 이 브레인 워크트리 `docs-plan-v4` 자체(옛 훅 포함) — 인계 후 제거 대상

정리 전에 각 미추적 파일이 **버려도 되는 산출물인지** 확인할 것(다른 세션 결과일 수 있음 — 규약 7단계).

## 4. 다음 라운드 (S3 통과 후)

1. **Portfolio 저장소 얇은 하네스 이식** — CrimeScene 과 같은 6단계 전환 절차(`Harness_Thin.md` 6장). 훅은 이미 모든 프로젝트 공통(사용자 홈)이라, Portfolio 에 `.claude/settings.json`(deny)·`.claude/guard.json` 만 추가하고 옛 훅 제거하면 된다.
2. **Jira UNITY-196 완료 처리** — 하네스 작업 끝나고 한꺼번에 처리하기로 미뤄 둠. 스프린트 336 으로 이동 + 완료. 통합/Jira 세션 경유.

## 5. 열려 있던 후속 이슈

- **7단계 판정 규칙이 너무 엄격하다.** 워크트리에 배치모드 컴파일 산출물·체리픽 "unmerged" 상태가 남으면 통합 세션의 2-1 판정이 정상 워크트리도 못 지운다고 판단해 정리가 멈춘다. 다음 라운드에서 판정 완화(예: 산출물 화이트리스트, 또는 "머지된 브랜치의 워크트리는 미추적 파일이 있어도 보고 후 제거") 검토.

---

_이 인계는 `~/.claude/CLAUDE.md` 2장 "대화가 오염됐다고 판단되면 요약 파일을 남기고 새 브레인 세션으로 교체" 규정에 따른다. 새 세션 첫 메시지: `[브레인]`._
