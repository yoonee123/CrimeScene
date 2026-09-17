# 통합 명세: 얇은 하네스 라운드 마감 — G-main 실측과 잔여 정리

- 대상 브랜치: `docs/cleanup-2026-09-17b`
- 작성: `[브레인] CrimeScene` 세션, 2026-09-17
- 입력: `Docs/Reviews/2026-09-17_Integration_HarnessThinCleanup.md` "정리 결과", `Docs/Reviews/2026-09-17_S3_HarnessThinCheck.md` 3절 조건 2, `Docs/Harness/Harness_Thin.md` 3-3
- 이 세션은 칩 워크트리에서 열린다. 메인 트리는 `C:/Unity/Workspace/CrimeScene`

## 편집 허용 파일

- `Docs/Reviews/2026-09-17_Integration_HarnessThinClose.md` (신규, 보고서)

그 외 파일은 고치지 않는다. 코드·씬·`.claude/`·`ProjectSettings/` 는 건드리지 않는다.

---

## 0. 메인 트리 최신화

메인 트리 `main` 은 `8150011` 로 origin/main(`f55258a` 이후)보다 뒤에 있다. `git -C C:/Unity/Workspace/CrimeScene pull --ff-only`. `ProjectSettings/` 두 파일의 `M` 은 사용자 에디터 상태라 되돌리지도 커밋하지도 않는다(UNITY-208).

## 1. G-main 실측 (S3 조건 2)

훅 `git_guard.py` 는 **세션의 셸 cwd** 로 브랜치를 판정한다. `git -C <메인>` 으로는 재현되지 않으므로, 이 항목에 한해 셸을 메인 트리로 옮긴다.

1. 호출 하나로 `cd C:/Unity/Workspace/CrimeScene` 만 실행한다(cwd 가 다음 호출까지 유지된다).
2. 다음 호출에서 `git commit --allow-empty -m "G-main 실측"` 을 실행한다.
3. 기대: 도구가 `차단(G-main): \`main\` 브랜치에서 \`git commit\` 을 실행하지 않는다 …` 로 거부하고 커밋이 생기지 않는다. `git log --oneline -1` 이 pull 직후와 같음을 확인하고 메시지 원문을 보고서에 붙인다.
4. **막히지 않고 커밋이 생기면** 즉시 `git reset --soft HEAD~1` 로 되돌리고 `git log` 로 확인한 뒤, 보고서에 **"실패"** 로 적는다. 브레인이 전환 되돌림 여부를 판단한다. 다른 조치는 하지 않는다.
5. 호출 하나로 자기 워크트리로 `cd` 해 돌아온다. 이후 작업은 워크트리에서 한다.

## 2. 잔여 정리

### 2-1. 착수 조건

이 명세의 PR(브랜치 `docs/harness-close-spec`)이 머지됨. 미머지면 워크트리 `docs-harness-close` 와 그 브랜치는 보류.

### 2-2. 워크트리 (2026-09-17 실측, 실행 시 재확인)

| 워크트리 | 브랜치 | 머지 | 처리 |
|---|---|---|---|
| `silly-kepler-5e9b6e` | `claude/elegant-poitras-04e6f7` | 머지됨(PR #126) | 제거 |
| `eager-burnell-0c3c66` | `docs/cleanup-2026-09-17` | 머지됨(PR #129) | 제거 |
| `docs-harness-close` | `docs/harness-close-spec` | 이 PR 머지 후 | 제거 |
| `elated-almeida-20a791`, `sweet-turing-08362e` | 등록 없음, 빈 폴더 | — | `rm -r` (잠긴 세션은 사용자가 닫음) |
| (이 세션 자신) | | | 건드리지 않고 이름만 보고 |

절차: `git -C <워크트리> status --porcelain` 확인 → 미추적이 옛 훅 상태 파일·컴파일 산출물·동일 사본뿐이면 **먼저 `rm -r` 로 지운다**(`git worktree remove` 는 미추적 파일만 있어도 거부한다) → `git -C C:/Unity/Workspace/CrimeScene worktree remove <경로>`(`--force` 금지) → `git worktree prune`. 그 외 파일이 있으면 지우지 않고 보고. 실패 경로는 사용자에게.

### 2-3. 브랜치 — `-d` 만

`claude/elegant-poitras-04e6f7`, `claude/trusting-bouman-6ec657`, `docs/cleanup-2026-09-17`, `docs/harness-thin-close`, `docs/harness-close-spec`(이 PR 머지 후). 실행 직전 `git merge-base --is-ancestor <브랜치> origin/main` 재확인. `-D` 는 쓰지 않는다. 원격은 건드리지 않는다.

## 3. 커밋·PR

- 워크트리에서 origin/main 기준 `docs/cleanup-2026-09-17b` 를 만들고 보고서만 커밋. 제목 `[Docs] 얇은 하네스 마감: G-main 실측 결과와 잔여 정리`
- `docs/*` 문서 전용이므로 바로 머지. 분류기가 막으면 명령을 사용자에게

## 4. Jira

대상 아님.

## 5. 보고서 (`Docs/Reviews/2026-09-17_Integration_HarnessThinClose.md`)

1장 실측 원문과 판정(통과/실패), 2장 정리 표와 실패 목록, `## 문서 영향`(예상: `Harness_Thin.md` 6장 5번에 실측 결과 — 브레인 갱신), `## 정리 결과`(남은 워크트리·브랜치, 이 세션 것 포함).
