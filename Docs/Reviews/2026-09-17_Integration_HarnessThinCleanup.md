# 통합 보고서 — 얇은 하네스 전환 후 정리 (워크플로 7단계)

- 세션: `[통합]`, 2026-09-17, 칩 워크트리 `eager-burnell-0c3c66` 에서 실행
- 입력: `Docs/Integration/Integration_2026-09-17_HarnessThinCleanup.md`
- 대상 브랜치: `docs/cleanup-2026-09-17` (origin/main `28cc2e7` 에서 분기)
- 결과 요약: 상태 파일 4건 삭제, 워크트리 6개 제거(폴더 2개는 사용자 수동 삭제 필요), 로컬 브랜치 16개 삭제(`-d` 14, `-D` 2), S3 보고서 1건 회수 커밋. 보류 2건(PR #126 미머지)

---

## 1. 0장 — 메인 트리 상태

착수 시점에 메인 트리는 이미 origin/main 과 같았다(`main` = `28cc2e7`, ahead/behind 0·0). `pull --ff-only` 는 할 것이 없어 생략했다.

`git status --porcelain` 결과:

```
 M ProjectSettings/EditorBuildSettings.asset
 M ProjectSettings/ProjectSettings.asset
?? .claude/.session
?? .claude/roles/
```

`ProjectSettings/` 두 파일은 명세 0장대로 **되돌리지도 커밋하지도 않았다**(UNITY-208 별도 라운드). 정리 종료 시점에도 그대로 남아 있다.

## 2. 1장 — 착수 조건

| 조건 | 결과 | 처리 |
|---|---|---|
| PR #126 (`claude/elegant-poitras-04e6f7`) 머지 | **미머지** (`state: OPEN`) | 워크트리 `silly-kepler-5e9b6e` 와 브랜치 `claude/elegant-poitras-04e6f7` **보류** |
| 브레인 문서 PR (`docs/harness-thin-verdict`) 머지 | 머지됨 (PR #128, 2026-09-17 01:17Z) | 워크트리 `docs-harness-verdict` 와 브랜치 정리 대상에 포함 |

## 3. 2장 — 메인 트리 옛 훅 상태 파일 삭제

사전 확인: `git ls-files .claude` → `.claude/guard.json`, `.claude/settings.json` 뿐. `git ls-files .claude/hooks` → 비어 있음.

| 경로 | 내용 | 처리 |
|---|---|---|
| `.claude/.session` | 36 B | 삭제 |
| `.claude/harness.log` | 21,847 B | 삭제 |
| `.claude/roles/` | 폴더 | 삭제 (`rm -r`) |
| `.claude/hooks/` | `__pycache__/harness_lib.cpython-312.pyc`, `tests/__pycache__/*.pyc` 잔재만 | 폴더째 삭제 (`rm -r`) |

삭제 후 `.claude/` 에는 `guard.json`, `settings.json`, `worktrees/` 만 남았다. `git status` 에서 미추적 항목은 사라졌고 `ProjectSettings/` 두 파일만 `M` 으로 남는다.

## 4. 3장 — 워크트리 정리

판정 규칙: `Integration_2026-09-16_Cleanup.md` 2-1 + 2026-09-17 완화판(3-1). 브레인 실측표(3-2)와 다른 점 하나: **`eager-burnell-0c3c66` 은 이 세션 자신의 워크트리**로 재사용되고 있었다(브레인 실측 당시 detached `4238166`, 실행 시점에는 `claude/trusting-bouman-6ec657` 체크아웃). 규약대로 건드리지 않았다.

| 워크트리 | 브랜치 / HEAD | 머지 | 미추적 | 판정 | 결과 |
|---|---|---|---|---|---|
| `docs-harness-verdict` | `docs/harness-thin-verdict` `dd17da9` | 머지됨 (#128) | 없음 | 제거 | **제거 완료** |
| `docs-plan-v4` | `docs/harness-thin-docs` `e15dbe6` | 머지됨 | `.claude/.role`, `.claude/.session` (예외 a) | 예외 파일 삭제 후 제거 | **제거 완료** |
| `elated-almeida-20a791` | `claude/elated-almeida-20a791` `1ea6a82` | 머지됨 | `Docs/Reviews/2026-09-16_S3_HarnessCorePortable.md` (2-3) | 회수 커밋 후 제거 | 등록 해제 완료, **빈 폴더 잔존** (아래 수동 삭제 목록) |
| `exciting-babbage-a543dc` | detached `a8c2344` | 머지됨 | 없음 | 제거 | **제거 완료** |
| `sweet-turing-08362e` | `claude/sweet-turing-08362e` `0f48ca9` | 머지됨 | 없음 | 제거 | 등록 해제 완료, **빈 폴더 잔존** (아래 수동 삭제 목록) |
| `zen-gates-1f61aa` | `claude/zen-gates-1f61aa` `277567c` | 미머지 (폐기, 4-2) | 없음 | 제거 | **제거 완료** |
| `silly-kepler-5e9b6e` | `claude/elegant-poitras-04e6f7` `984cf04` | 미머지 (PR #126 OPEN) | 없음 | **보류** | 유지 |
| `eager-burnell-0c3c66` | `docs/cleanup-2026-09-17` (이 세션) | — | — | 건드리지 않음 | 유지 |

**2-3 회수.** `Docs/Reviews/2026-09-16_S3_HarnessCorePortable.md` 는 origin/main 에 없음을 `git cat-file -e` 로 확인한 뒤, 대상 브랜치에 그대로 복사하고 첫 줄 위에 회수 주석 한 줄(+빈 줄)을 붙여 커밋했다(`3cc35e9`). 주석 두 줄을 제외하면 원본과 `diff` 없음.

**제거 실패 원인.** `git worktree remove` 가 파일은 모두 지우고 등록도 해제했으나 최상위 폴더 삭제에서 `Permission denied`, 재시도 `rm -r` 에서 `Device or resource busy`. Unity `Library` 긴 경로가 아니라 **다른 프로세스가 그 폴더를 cwd 로 잡고 있는 경우**다(끝난 세션의 셸로 추정). 폴더는 비어 있다.

### 사용자 수동 삭제 요청

탐색기에서 아래 빈 폴더 두 개를 삭제한 뒤 `git -C C:/Unity/Workspace/CrimeScene worktree prune` 을 한 번 실행하면 된다(등록은 이미 해제돼 있어 prune 은 확인용). 삭제가 막히면 해당 폴더를 열고 있는 터미널·세션을 닫고 다시 시도한다.

- `C:\Unity\Workspace\CrimeScene\.claude\worktrees\elated-almeida-20a791`
- `C:\Unity\Workspace\CrimeScene\.claude\worktrees\sweet-turing-08362e`

## 5. 4장 — 브랜치 정리

### 4-1. 머지된 로컬 브랜치 (`git branch -d`, 실행 직전 `merge-base --is-ancestor origin/main` 재확인)

| 브랜치 | 마지막 커밋 |
|---|---|
| `claude/eager-burnell-0c3c66` | `d01fddd` |
| `claude/elated-almeida-20a791` | `1ea6a82` |
| `claude/exciting-babbage-a543dc` | `8cd8cc2` |
| `claude/silly-kepler-5e9b6e` | `215c085` |
| `claude/sweet-turing-08362e` | `0f48ca9` |
| `docs/cleanup-2026-09-16` | `4238166` |
| `docs/folder-structure` | `43856b5` |
| `docs/harness-thin` | `aee1b16` |
| `docs/harness-thin-docs` | `e15dbe6` |
| `docs/spec-cleanup` | `9e275f0` |
| `docs/spec-client-v2-resume` | `3c08b99` |
| `docs/spec-harness-userscope` | `553d071` |
| `docs/sync-client-v2` | `4aaad06` |
| `docs/harness-thin-verdict` | `dd17da9` |

`claude/elegant-poitras-04e6f7` 는 PR #126 미머지로 **보류** (origin/main 조상 아님, `-d` 대상 아님).

### 4-2. 폐기된 미머지 브랜치 (`git branch -D`, 브레인 결정 2026-09-17)

`Harness_Thin.md` 7장 "7번 정리까지 보존" 의 그 7번. 삭제 전 마지막 기록:

```
--- claude/zen-gates-1f61aa
277567c [Refactor] 하네스 코어 이식 준비: 역할 데이터화 + 세션별 역할 파일
cd51894 Merge pull request #112 from yoonee123/docs/spec-harness-core
6b22d6d [Docs] 명세: 하네스 코어 이식 준비 (역할 데이터화 + 세션별 역할 파일)

--- refactor/harness-core-portable
e812949 [Docs] 통합 보고서: 하네스 코어 이식 준비
3d6c694 [Docs] S3 채택 조건 반영: S2 보고서 명세 경로 정정 + 하네스 활성 조건
31aa808 [Docs] S3 검증 보고서 회수: 하네스 코어 이식 준비
```

둘 다 삭제 완료. `refactor/harness-core-portable` 은 **원격 `origin/refactor/harness-core-portable` (`e812949`) 에 그대로 남아 있다** — 로컬만 지웠으므로 필요하면 복구 가능하다. `claude/zen-gates-1f61aa` 는 미푸시였으므로 로컬 삭제로 사라졌다(reflog 만료 전까지는 `277567c` 로 복구 가능).

### 4-3. 원격 브랜치 (건드리지 않음, 목록만)

`git ls-remote --heads origin` 결과 54개. 이 중 정리 라운드와 관련된 것:

| 원격 브랜치 | 상태 | 비고 |
|---|---|---|
| `claude/elegant-poitras-04e6f7` | PR #126 OPEN | 머지 후 `--delete-branch` 로 정리됨 |
| `docs/cleanup-2026-09-16` | 머지됨 (PR #116) | 원격 잔여 — 사용자 판단 |
| `refactor/harness-core-portable` | 폐기 (PR #121 닫음) | 원격 잔여 — 사용자 판단 |
| `docs/teammate-cli-config` | 미확인 | 사용자 판단 |
| `cleanup-tmp` | 미확인 | 사용자 판단 |

나머지 49개는 팀원 기능 브랜치(`AI_Chat_UI_Develop`, `Audio-manager`, `BpmUpdate`, `Detailed-notebook-features`, `Interrogation-Nearby-Helper`, `InterrogationHelper`, `Jeong-Suspect-TalkAnimation`, `Jeong-Suspect_Sequenece`, `Notebook-upgrade`, `Player-Chat`, `Player-id-detect`, `PlayerMove`, `PlayerSeat`, `PreInterrogationHelper`, `Prompt-test,Font-Create`, `Refator/inventory-item-slot`, `Seoyeon`, `SequenceFix`, `Server-Test`, `Server_EC2`, `Sleepyeon_edit`, `Suspect-dummy`, `Suspect-scrollview-bind`, `Suspect_Anim`, `Suspect_layout`, `Switch-notebook-tabs-`, `audio-system`, `db_roomitem`, `design/suspect-ui`, `develop_obj`, `feat/db-api-test`, `feat]-chat-evidence-inventory-ui`, `interior_A`, `main`, `main_officeroom_fix`, `mouse-cursor`, `notebook-tabs`, `opening-ui`, `phone`, `phone-model`, `phone_subtitle_fix2`, `player_footstep`, `refactor-Item-slot-fix`, `refactor/suspect-interrogate-count`, `seoyeon_new`, `suspect-another`, `typewriter_sound`, `typewriter_sound2`)로 이 라운드 범위 밖이다.

## 6. 5장 — 하지 않은 것

- **G-main 실측** (S3 조건 2): 이 세션은 워크트리 cwd 라 재현 불가. **다음 통합 세션(메인 트리에서 여는 것)의 첫 작업으로 이월.**
- `ProjectSettings/` 두 파일: 손대지 않음.
- Jira: 대상 아님.

## 문서 영향

- `Docs/Harness/Harness_Thin.md` 6장 7번 행 — "정리" 항목을 **완료(2026-09-17, 이 보고서)** 로 표기. 7장의 "`claude/zen-gates-1f61aa`·`refactor/harness-core-portable` 은 7번 정리까지 보존" 도 **삭제 완료(로컬), 원격 `refactor/harness-core-portable` 잔존** 으로 갱신 (브레인이 갱신)
- `Docs/Handoff/Handoff_2026-09-17_HarnessThin.md` 3장 — 남은 정리 항목 중 이 보고서로 끝난 것을 지우고, 보류 2건(`silly-kepler-5e9b6e`·`claude/elegant-poitras-04e6f7`, PR #126 머지 후)과 수동 삭제 2건, G-main 실측 이월을 남김 (브레인이 갱신)

## 정리 결과

**남은 워크트리** (`git worktree list`):

| 경로 | 브랜치 | 이유 |
|---|---|---|
| `C:/Unity/Workspace/CrimeScene` | `main` | 메인 트리 |
| `.claude/worktrees/eager-burnell-0c3c66` | `docs/cleanup-2026-09-17` | **이 세션 자신**. PR 머지 후 다음 정리 때 제거 |
| `.claude/worktrees/silly-kepler-5e9b6e` | `claude/elegant-poitras-04e6f7` | PR #126 미머지 보류 |

**등록은 해제됐으나 빈 폴더가 남은 것** (사용자 수동 삭제): `elated-almeida-20a791`, `sweet-turing-08362e`.

**남은 로컬 브랜치**:

| 브랜치 | 이유 |
|---|---|
| `main` | 기본 |
| `docs/cleanup-2026-09-17` | 이 PR. `--delete-branch` 로 머지 시 원격 삭제, 로컬은 워크트리 정리 시 |
| `claude/trusting-bouman-6ec657` | 이 세션 워크트리의 원래 칩 브랜치 (`28cc2e7` = origin/main, 커밋 없음). 워크트리 정리 시 `-d` |
| `claude/elegant-poitras-04e6f7` | PR #126 미머지 보류 |

**다음 정리 라운드 남은 항목**: PR #126 머지 후 `silly-kepler-5e9b6e` 워크트리와 `claude/elegant-poitras-04e6f7` 로컬 브랜치, 이 세션의 워크트리 `eager-burnell-0c3c66` 와 브랜치 `claude/trusting-bouman-6ec657`·`docs/cleanup-2026-09-17`(머지 후), 원격 잔여 `docs/cleanup-2026-09-16`·`refactor/harness-core-portable` 은 사용자 판단.
