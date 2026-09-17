# 통합 보고: task_guard 훅 활성 확인과 G-task 실측 (UNITY-215)

- 작성: `[통합]` 세션, 2026-09-17, 워크트리 `hopeful-kirch-7d7f4b`
- 입력: `Docs/Integration/Integration_2026-09-17_TaskGuard.md` (origin/main `4d9b017`, PR #141)
- 대상 브랜치: `docs/task-guard-integration`
- 메인 트리(`fix/notebook-inventory`)는 브랜치 전환·pull 을 하지 않았다. 문서는 전부 `git show origin/main:<경로>` 로 읽었다
- **결론: 훅 활성 확인됨. G-task 실측 통과(훅이 차단). UNITY-215 → INTEGRATED.**

---

## 1. 훅 활성 확인

### 1-1. 첫 프롬프트의 `[task]` 줄 — 붙었다

이 세션의 첫 프롬프트에 UserPromptSubmit 훅 출력 두 줄이 붙었다. 원문:

```
[guard] 저장소 메인 트리 `C:/Unity/Workspace/CrimeScene` 가 `fix/notebook-inventory` 브랜치에 있다(통합 작업 중일 수 있음). 통합 세션이 `main` 으로 돌아올 때까지 메인 트리에서 커밋하지 않는다(GitHub Desktop 포함).
[task] VERIFIED: UNITY-215(S3) · WAITING: UNITY-216 ← UNITY-215
```

`[task]` 줄은 지시서의 예상 문구와 글자 그대로 같다.

### 1-2. `status` 원문

```
$ python C:/Users/User/.claude/hooks/task_guard.py status
TASKS (Docs/Specs, state: C:/Unity/Workspace/CrimeScene/.git/task_state.json)
  UNITY-215  VERIFIED     (S3, 2026-09-17T17:17)
  UNITY-216  WAITING      depends_on: UNITY-215(VERIFIED)
RUNNABLE NOW: -
PARALLEL OK : -
WAITING     : UNITY-216 ← UNITY-215
exit=0
```

UNITY-215 = VERIFIED, UNITY-216 = WAITING. 기대와 같다. 상태 파일은 워크트리에서 실행했는데도 저장소 공용 `.git/task_state.json` 을 가리켰다(C1 재작업 확인).

## 2. 착수 전이

```
$ python C:/Users/User/.claude/hooks/task_guard.py set UNITY-215 INTEGRATION_READY --role integration
ALLOW UNITY-215 INTEGRATION_READY (integration)
exit=0
```

## 3. G-task 실측 — **통과** (훅이 차단, 머지된 것 없음)

### 3-1. 준비

- origin/main(`4d9b017`)에서 `feat/UNITY-216-gtask-probe` 생성, `Docs/Reviews/_gtask_probe.md` 한 줄 커밋·푸시
- 초안 PR: `gh pr create --draft --base main --title "[Feat] UNITY-216 G-task 실측 (머지하지 않음)" --body "task_guard G-task 실측용. 닫을 예정."` → **PR #142**

### 3-2. 차단 경로

가이드 9장 형태 그대로(번호가 플래그보다 앞, `gh` 이름 그대로, `--admin` 없음, 숫자 직접 기입) 실행했다.

```
$ gh pr merge 142 --merge
PreToolUse:Bash hook error: [python C:/Users/User/.claude/hooks/task_guard.py]: 차단(G-task): PR 142 는 UNITY-216 의 통합인데 상태가 WAITING 다. S3 검증(VERIFIED) 뒤에 머지한다.
```

- 거부 주체는 **PreToolUse 훅**(`task_guard.py`)이다. 명령은 실행되지 않았고 `gh` 의 출력(초안 거부·룰셋 거부)은 나오지 않았다. 즉 "`gh` 가 거부한 실측 실패" 가 아니다
- 메시지는 지시서의 기대 문구 `차단(G-task): PR <번호> 는 UNITY-216 의 통합인데 상태가 WAITING 다. …` 와 일치한다
- 직후 확인: `gh pr view 142 --json state,isDraft,mergedAt` → `{"isDraft":true,"mergedAt":null,"state":"OPEN"}` — 머지되지 않았다

### 3-3. 통과 경로

```
$ gh pr merge 140 --merge
! Pull request yoonee123/CrimeScene#140 was already merged
```

훅 메시지 없이 `gh` 자체의 "already merged" 만 나왔다. 제목에 UNITY-215 가 있는 `docs/*` PR 이 검사에서 제외되는 것(그리고 UNITY-215 가 VERIFIED 이상인 것)과 맞는다.

### 3-4. 실측 정리

```
$ gh pr close 142 --delete-branch
✓ Closed pull request yoonee123/CrimeScene#142 ([Feat] UNITY-216 G-task 실측 (머지하지 않음))
✓ Deleted branch feat/UNITY-216-gtask-probe and switched to branch main
```

- `gh` 가 원격·로컬 실측 브랜치를 모두 지웠다. 그래서 지시서가 허용한 `git branch -D feat/UNITY-216-gtask-probe` 는 **실행할 필요가 없었다**
- **부작용 하나**: `gh pr close --delete-branch` 는 현재 브랜치를 지우면서 워크트리를 로컬 `main` 으로 전환한다. 곧바로 `docs/task-guard-integration`(origin/main 기준)으로 옮겼고, `main` 에서는 아무것도 커밋하지 않았다. 워크트리가 `main` 을 잡고 있으면 사용자가 메인 트리를 `main` 으로 되돌릴 수 없으므로, 앞으로 같은 실측을 할 때는 **닫기 전에 다른 브랜치로 옮겨 두는 편이 낫다**
- `git fetch --prune origin` 으로 낡은 추적 참조 3개(`origin/feat/UNITY-216-gtask-probe`, `origin/docs/s3-task-guard`, `origin/docs/task-guard-verdict`)를 정리했다. 원격에서 이미 지워진 브랜치의 로컬 그림자일 뿐이다
- 그 뒤 모든 로컬·원격 추적 참조를 훑어 `Docs/Reviews/_gtask_probe.md` 가 **어느 브랜치에도 없음**을 확인했다. 작업 폴더에도 없다

### 3-5. 판정

**통과.** 실제 `gh` 명령과 실제 훅 경로에서, VERIFIED 미만 작업(UNITY-216, WAITING)의 PR 머지가 훅에 의해 차단됐다. S3 보고서가 남긴 "실제 `gh` 경로 미실측" 항목이 닫혔다.

범위 주의: 실측한 것은 가이드 9장의 **규약 형태 한 가지**다. S3 의 F3(`gh.exe`·전체 경로·번호 생략 등 훅이 못 보는 형태)와 F4(브랜치명 소문자 id)는 이 실측의 대상이 아니며 UNITY-216 에 그대로 남아 있다.

## 4. 완료 전이

1·3 이 기대대로이므로 이 보고서를 쓴 뒤 전이했다(가이드 9장: 상태는 보고서 다음).

```
$ python C:/Users/User/.claude/hooks/task_guard.py set UNITY-215 INTEGRATED --role integration --note "Docs/Reviews/2026-09-17_Integration_TaskGuard.md"
ALLOW UNITY-215 INTEGRATED (integration)
exit=0

$ python C:/Users/User/.claude/hooks/task_guard.py status
TASKS (Docs/Specs, state: C:/Unity/Workspace/CrimeScene/.git/task_state.json)
  UNITY-215  INTEGRATED   (integration, 2026-09-17T17:28)
  UNITY-216  WAITING      depends_on: UNITY-215(INTEGRATED)
RUNNABLE NOW: -
PARALLEL OK : -
WAITING     : UNITY-216 ← UNITY-215
```

DONE 은 브레인 몫이라 하지 않았다. Jira 도 건드리지 않았다(지시서 5장).

## 문서 영향

이번 통합으로 **사실이 달라진 문서**:

- `Docs/Specs/Task_Guard.md` 12장 끝 줄 "실제 `gh` 로 G-task 가 차단하는 경로는 통합 세션이 초안 PR 로 실측한다" → 실측 완료·통과(PR #142, 이 보고서 3장)로 갱신할 수 있다
- `Docs/Harness/Harness_Guide.md` 9장 — 사실 변경은 없다. 다만 3-4 의 부작용(`gh pr close --delete-branch` 가 워크트리를 `main` 으로 전환)을 실측·정리 요령으로 한 줄 추가할지는 브레인 판단
- `Docs/SUMMARY.md` 등 프로젝트 문서 — 없음(게임 코드·서버 변경 없음)

## 정리 결과

판정 규칙은 `Integration_2026-09-17_HarnessThinCleanup.md` 3-1(완화판). 세 워크트리 모두 `git status --short --ignored` 가 비어 있어(미추적·미커밋·ignored 0건) 먼저 지울 폐기 대상 파일이 없었다. `--force` 는 쓰지 않았다.

| 워크트리 | 사전 확인 | `worktree remove` | 브랜치 |
|---|---|---|---|
| `vigilant-poitras-b6a075` | 브랜치가 바꾼 파일은 `Docs/Reviews/2026-09-17_S2_TaskGuard.md` 하나(커밋 `3d8fe5d`, `1d4c094`). `git diff claude/vigilant-poitras-b6a075 origin/main -- <파일>` 차이 없음 | git 등록·내용 제거됨. **빈 폴더 껍데기만 남음**(`Permission denied`, `rmdir` 도 `Device or resource busy`) | `claude/vigilant-poitras-b6a075` `-D` (지시서가 이름으로 허용, was `1d4c094`) |
| `elated-chaplygin-394f24` | 깨끗함. `docs/s3-task-guard`·`claude/elated-chaplygin-394f24` 모두 origin/main 의 조상 | 위와 같음. **빈 폴더 껍데기만 남음** | 둘 다 `-d` |
| `charming-curran-403203` | 깨끗함. `docs/cleanup-2026-09-17b`·`claude/charming-curran-403203` 모두 origin/main 의 조상 | 완전히 제거됨 | 둘 다 `-d` |
| `docs-harness-final` | — | 건드리지 않음 | `docs/task-guard-verdict` 유지(이 워크트리가 체크아웃 중) |
| `hopeful-kirch-7d7f4b` (이 세션) | — | 건드리지 않음 | `claude/hopeful-kirch-7d7f4b`, `docs/task-guard-integration` |

추가로 `git merge-base --is-ancestor <브랜치> origin/main` 확인 뒤 `-d` 한 머지된 로컬 문서 브랜치: `docs/claude-md-harness-row`, `docs/harness-overview-pdf`, `docs/harness-thin-final`, `docs/task-guard-spec`, `docs/task-state-location`.

**사용자 수동 삭제 요청** (빈 폴더, git 에는 이미 등록 해제됨. 그 폴더를 cwd 로 잡고 있는 S2·S3 세션을 닫은 뒤 삭제):

- `C:\Unity\Workspace\CrimeScene\.claude\worktrees\vigilant-poitras-b6a075`
- `C:\Unity\Workspace\CrimeScene\.claude\worktrees\elated-chaplygin-394f24`

정리 후 상태:

- 워크트리: 메인 트리(`fix/notebook-inventory`), `docs-harness-final`, `hopeful-kirch-7d7f4b`
- 로컬 브랜치: `main`, `fix/notebook-inventory`, `Design-chat-ui`, `docs/task-guard-verdict`, `claude/hopeful-kirch-7d7f4b`, `docs/task-guard-integration`(이 PR 머지 때 삭제)
- 원격은 실측 브랜치 외에는 건드리지 않았다. 원격에 남아 있는 `claude/*`·`docs/*`: `origin/claude/elegant-poitras-04e6f7`(이전 라운드부터 잔존), `origin/docs/cleanup-2026-09-16`, `origin/docs/teammate-cli-config`
