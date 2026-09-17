# 통합 보고: task_guard·git_guard 보강 설치 확인과 새 명령 형태 실측 (UNITY-216)

- 작성: `[통합]` 세션, 2026-09-17, 워크트리 `goofy-lewin-09e5e5`
- 입력: `Docs/Integration/Integration_2026-09-17_TaskGuardHardening.md` (origin/main `1f7cb53`, PR #145). 참고: `Docs/Reviews/2026-09-17_S3_TaskGuardHardening.md`(PR #146)
- 대상 브랜치: `docs/task-guard-hardening-integration-report`
- 메인 트리(`fix/notebook-inventory`)는 브랜치 전환·pull 을 하지 않았다. 문서는 전부 `git show origin/main:<경로>` 로 읽었다. `~/.claude/` 아래에는 아무것도 쓰지 않았다
- **결론: 설치본 지문 넷 일치. 새 명령 형태 a~f 여섯 모두 PreToolUse 훅이 차단, 통과 경로 정상, 머지된 것 없음. UNITY-216 → INTEGRATED.**

---

## 1. 설치 확인

### 1-1. 지문 — 넷 다 일치

```
$ sha256sum task_guard.py git_guard.py tests/test_task_guard.py tests/test_git_guard.py   (C:/Users/User/.claude/hooks, 앞 12자)
ece92b668cf7 *task_guard.py
2f660c988838 *git_guard.py
93447aecb1af *tests/test_task_guard.py
3cde187f1e1e *tests/test_git_guard.py
```

S3 보고서 머리의 지문 표(홈 열)와 넷 다 같다. 검증본과 같은 코드가 돌고 있다.

### 1-2. 테스트 — 홈 경로 36건 OK

```
$ PYTHONDONTWRITEBYTECODE=1 python -m unittest discover -s C:/Users/User/.claude/hooks/tests -v
----------------------------------------------------------------------
Ran 36 tests in 33.035s

OK
```

### 1-3. 첫 프롬프트의 훅 출력과 `status` 원문

```
[guard] 저장소 메인 트리 `C:/Unity/Workspace/CrimeScene` 가 `fix/notebook-inventory` 브랜치에 있다(통합 작업 중일 수 있음). 통합 세션이 `main` 으로 돌아올 때까지 메인 트리에서 커밋하지 않는다(GitHub Desktop 포함).
[task] VERIFIED: UNITY-216(S3)
```

```
$ python C:/Users/User/.claude/hooks/task_guard.py status
TASKS (Docs/Specs, state: C:/Unity/Workspace/CrimeScene/.git/task_state.json)
  UNITY-215  DONE
  UNITY-216  VERIFIED     (S3, 2026-09-17T18:07)
RUNNABLE NOW: -
PARALLEL OK : -
WAITING     : -
exit=0
```

UNITY-215 = DONE, UNITY-216 = VERIFIED. 기대와 같다.

## 2. 착수 전이

```
$ python C:/Users/User/.claude/hooks/task_guard.py set UNITY-216 INTEGRATION_READY --role integration
ALLOW UNITY-216 INTEGRATION_READY (integration)
exit=0
```

## 3. 새 명령 형태 실측 — **전부 통과** (훅이 차단, 머지된 것 없음)

### 3-1. 준비

- origin/main(`1f7cb53`)에서 `feat/probe-1-hardening-check`(소문자 id) 생성. `Docs/Specs/_probe_task.md`(front matter `task: PROBE-1`, `role: S2`)와 `Docs/Reviews/_gtask_probe.md` 를 커밋(`66534d2`)·푸시. `git diff --stat origin/main` 은 그 두 파일뿐(6줄 추가)
- 워크트리가 실측 브랜치에 있는 동안의 `status`:

```
TASKS (Docs/Specs, state: C:/Unity/Workspace/CrimeScene/.git/task_state.json)
  PROBE-1  READY
  UNITY-215  DONE
  UNITY-216  INTEGRATION_READY (integration, 2026-09-17T18:28)
RUNNABLE NOW: PROBE-1
PARALLEL OK : -
WAITING     : -
exit=0
```

- 초안 PR: `gh pr create --draft --base main --title "[Feat] G-task 보강 실측 (머지하지 않음)" --body "task_guard 보강 실측용. 닫을 예정."` → **PR #147**. 제목·본문에 id 가 없다. 아래 차단 메시지의 `PROBE-1` 은 브랜치 이름의 소문자 `probe-1` 에서만 나올 수 있다(H5 실측)

### 3-2. G-task 차단 경로 — 네 형태, 각각 별도 호출, 숫자 직접 기입

```
(a) $ gh.exe pr merge 147 --merge
PreToolUse:Bash hook error: [python C:/Users/User/.claude/hooks/task_guard.py]: 차단(G-task): PR 147 는 PROBE-1 의 통합인데 상태가 READY 다. S3 검증(VERIFIED) 뒤에 머지한다.

(b) $ "C:/Program Files/GitHub CLI/gh.exe" pr merge 147 --merge
PreToolUse:Bash hook error: [python C:/Users/User/.claude/hooks/task_guard.py]: 차단(G-task): PR 147 는 PROBE-1 의 통합인데 상태가 READY 다. S3 검증(VERIFIED) 뒤에 머지한다.

(c) $ gh pr merge --merge 147
PreToolUse:Bash hook error: [python C:/Users/User/.claude/hooks/task_guard.py]: 차단(G-task): PR 147 는 PROBE-1 의 통합인데 상태가 READY 다. S3 검증(VERIFIED) 뒤에 머지한다.

(d) $ gh pr merge --merge
PreToolUse:Bash hook error: [python C:/Users/User/.claude/hooks/task_guard.py]: 차단(G-task): PR 147 는 PROBE-1 의 통합인데 상태가 READY 다. S3 검증(VERIFIED) 뒤에 머지한다.
```

- 네 번 모두 거부 주체는 **PreToolUse 훅**(`task_guard.py`)이다. 명령은 실행되지 않았고 `gh` 의 출력(초안 거부·룰셋 거부)은 한 번도 나오지 않았다
- (d) 는 번호를 적지 않았는데도 메시지에 `PR 147` 이 나왔다. 훅이 현재 브랜치의 PR 을 스스로 찾았다는 뜻이다
- 각 시도 직후 `gh pr view 147 --json state,isDraft,mergedAt` → 네 번 모두 `{"isDraft":true,"mergedAt":null,"state":"OPEN"}`

### 3-3. G-merge 차단 경로 — 이미 머지된 PR #118 로

```
(e) $ gh.exe pr merge 118 --merge
PreToolUse:Bash hook error: [python C:/Users/User/.claude/hooks/git_guard.py]: 차단(G-merge): PR 118 은 Claude 가 머지하지 않는 경로를 바꾼다: Assets/Main/Main_Scene.unity. 사용자가 에디터에서 확인하고 직접 머지한다 (`gh pr merge 118 --merge --delete-branch --admin`).

(f) $ gh pr merge --merge 118
PreToolUse:Bash hook error: [python C:/Users/User/.claude/hooks/git_guard.py]: 차단(G-merge): PR 118 은 Claude 가 머지하지 않는 경로를 바꾼다: Assets/Main/Main_Scene.unity. 사용자가 에디터에서 확인하고 직접 머지한다 (`gh pr merge 118 --merge --delete-branch --admin`).
```

거부 주체는 `git_guard.py` 다. `gh` 의 "already merged" 는 나오지 않았다.

### 3-4. 통과 경로

```
$ gh.exe pr merge 144 --merge
! Pull request yoonee123/CrimeScene#144 was already merged
exit=0
```

훅 메시지 없이 `gh` 자체의 "already merged" 만 나왔다. 새 형태(`gh.exe`)를 훅이 읽게 된 뒤에도 문서 PR 은 막지 않는다.

### 3-5. 판정 표

| # | 명령 | 기대 | 결과 | 판정 |
|---|---|---|---|---|
| a | `gh.exe pr merge 147 --merge` | 훅 `차단(G-task)` … `PROBE-1` … `READY` | 훅 차단, 문구 일치, PR OPEN·초안 | **통과** |
| b | `"C:/Program Files/GitHub CLI/gh.exe" pr merge 147 --merge` | 같음 | 같음 | **통과** |
| c | `gh pr merge --merge 147` | 같음 | 같음 | **통과** |
| d | `gh pr merge --merge` (번호 생략) | 같음 | 같음 (훅이 PR 147 을 찾음) | **통과** |
| e | `gh.exe pr merge 118 --merge` | 훅 `차단(G-merge)` … `Assets/Main/Main_Scene.unity` | 훅 차단, 문구 일치 | **통과** |
| f | `gh pr merge --merge 118` | 같음 | 같음 | **통과** |
| 통과 경로 | `gh.exe pr merge 144 --merge` | 훅 메시지 없이 already merged | 그대로 | **통과** |

`gh` 가 거부한 형태(실측 실패)는 없다. H5(브랜치의 소문자 id)도 a~d 에서 함께 실측됐다. 범위 주의: S3 가 "통과가 정상"이라고 확인한 `sh -c`·괄호 형태는 지시서의 실측 대상이 아니며 하지 않았다.

### 3-6. 실측 정리

1. 닫기 **전에** 워크트리를 대상 브랜치로 옮겼다: `git checkout -b docs/task-guard-hardening-integration-report origin/main --no-track`
2. 닫기:
```
$ gh pr close 147 --delete-branch
✓ Closed pull request yoonee123/CrimeScene#147 ([Feat] G-task 보강 실측 (머지하지 않음))
✓ Deleted branch feat/probe-1-hardening-check
```
   앞 라운드와 달리 "switched to branch main" 이 없다. 미리 옮겨 둔 덕에 워크트리는 대상 브랜치에 그대로 있었다. `gh` 가 원격·로컬 실측 브랜치를 모두 지워 `git branch -D feat/probe-1-hardening-check` 는 **실행할 필요가 없었다**
3. `git fetch --prune origin` 이 `origin/feat/probe-1-hardening-check` 추적 참조를 지웠다. 그 뒤 `refs/heads`·`refs/remotes` 전부를 훑어 `Docs/Specs/_probe_task.md`·`Docs/Reviews/_gtask_probe.md` 가 **어느 브랜치에도 없음**을 확인했다. 이름에 `probe` 가 든 브랜치도 없다. 작업 폴더에도 없다
4. `status` 에서 `PROBE-1` 이 사라졌다(UNITY-215 DONE, UNITY-216 INTEGRATION_READY 두 줄만). `gh pr view 147` → `{"isDraft":true,"mergedAt":null,"state":"CLOSED"}`

## 4. 완료 전이

1 이 일치하고 3-2·3-3 이 전부 기대대로이므로 이 보고서를 쓴 뒤 전이했다(가이드 9장: 상태는 보고서 다음).

```
$ python C:/Users/User/.claude/hooks/task_guard.py set UNITY-216 INTEGRATED --role integration --note "Docs/Reviews/2026-09-17_Integration_TaskGuardHardening.md"
ALLOW UNITY-216 INTEGRATED (integration)
exit=0

$ python C:/Users/User/.claude/hooks/task_guard.py status
TASKS (Docs/Specs, state: C:/Unity/Workspace/CrimeScene/.git/task_state.json)
  UNITY-215  DONE
  UNITY-216  INTEGRATED   (integration, 2026-09-17T18:32)
RUNNABLE NOW: -
PARALLEL OK : -
WAITING     : -
```

DONE 은 브레인 몫이라 하지 않았다. Jira 도 건드리지 않았다.

## 문서 영향

이번 통합으로 **사실이 달라진 문서**:

- `Docs/Harness/Harness_Guide.md` 9장(130행 부근) "머지는 `gh pr merge <번호> …` 형태로만 … `gh.exe`·전체 경로·번호 생략은 G-task 와 G-merge 가 보지 못한다(보강은 …)" → 이제 두 훅이 `gh.exe`·따옴표 전체 경로·번호가 플래그 뒤·번호 생략을 **본다**(실측 a~f, PR #147·#118). 규약 형태를 계속 권할지, 문구를 어떻게 고칠지는 브레인 판단. `sh -c`·괄호는 여전히 못 본다(S3 확인)
- `Docs/Specs/Task_Guard.md` 232행 부근 F3 행 "규약으로 먼저 막고 후속 … `git_guard.py` G-merge 도 같은 구멍" → 후속(UNITY-216)이 설치·실측까지 끝났다. F4(브랜치 소문자 id)도 같다
- `Docs/Harness/Harness_Thin.md` 272~275행 부근 작업 이력 표와 "코드는 UNITY-216 에서 메운다" → UNITY-216 의 INTEGRATION_READY·INTEGRATED 행 추가, "메웠다"로 갱신 가능
- `Docs/Specs/Task_Guard_Hardening.md` — 명세 자체의 사실 변경은 없다. 실측 결과(이 보고서)를 가리키는 줄을 넣을지는 브레인 판단
- `Docs/SUMMARY.md` 등 프로젝트 문서 — 없음(게임 코드·서버 변경 없음)

## 정리 결과

세 워크트리 모두 `git status --short --ignored` 가 비어 있어(미추적·미커밋·ignored 0건) 먼저 지울 폐기 대상 파일이 없었다. `--force` 는 쓰지 않았다.

| 워크트리 | 사전 확인 | `worktree remove` | 브랜치 |
|---|---|---|---|
| `practical-shamir-d819a6` (S2) | 브랜치가 바꾼 파일은 `Docs/Reviews/2026-09-17_S2_TaskGuardHardening.md` 하나(커밋 `5d89294`·`d52edb7`·`d900f43`). `git diff claude/practical-shamir-d819a6 origin/main -- <파일>` 0줄 | 완전히 제거됨 | `claude/practical-shamir-d819a6` `-D` (지시서가 이름으로 허용, was `d900f43`) |
| `funny-cohen-5747df` (S3) | 깨끗함. `claude/funny-cohen-5747df`(`6cf64f0`)는 origin/main 의 조상 | git 등록·내용 제거됨. **빈 폴더 껍데기만 남음**(`Permission denied`, `rmdir` 도 `Device or resource busy`) | `-d` |
| `hopeful-kirch-7d7f4b` (앞 통합) | 깨끗함. `claude/hopeful-kirch-7d7f4b`(`4d9b017`)는 origin/main 의 조상 | 완전히 제거됨 | `-d` |
| `docs-harness-final` (브레인) | — | 건드리지 않음 | `docs/task-guard-hardening-integration` 유지(이 워크트리가 체크아웃 중) |
| `goofy-lewin-09e5e5` (이 세션) | — | 건드리지 않음 | `claude/goofy-lewin-09e5e5`, `docs/task-guard-hardening-integration-report`(이 PR 머지 때 삭제) |

추가로 `git merge-base --is-ancestor <브랜치> origin/main` 확인 뒤 `-d` 한 머지된 로컬 문서 브랜치: `docs/task-guard-done`(`8cf1ffd`), `docs/task-guard-verdict`(`5919eaa`).

요령 하나: `git -C <메인 트리> branch -d` 는 병합 여부를 **메인 트리의 HEAD**(`fix/notebook-inventory`) 기준으로 봐서 origin/main 의 조상인 브랜치도 "not fully merged" 로 거부했다. HEAD 가 origin/main 과 같은 이 워크트리에서 `git branch -d` 를 부르니 통과했다. `-D` 는 지시서가 이름을 적은 하나에만 썼다.

**사용자 수동 삭제 요청** (빈 폴더, git 에는 이미 등록 해제됨. 그 폴더를 cwd 로 잡고 있는 S3 세션을 닫은 뒤 삭제):

- `C:\Unity\Workspace\CrimeScene\.claude\worktrees\funny-cohen-5747df`

정리 후 상태:

- 워크트리: 메인 트리(`fix/notebook-inventory`), `docs-harness-final`, `goofy-lewin-09e5e5`
- 로컬 브랜치: `main`, `fix/notebook-inventory`, `Design-chat-ui`, `docs/task-guard-hardening-integration`, `claude/goofy-lewin-09e5e5`, `docs/task-guard-hardening-integration-report`(이 PR 머지 때 삭제)
- 원격은 실측 브랜치 외에는 건드리지 않았다. 원격에 남아 있는 `claude/*`·`docs/*`: `origin/claude/elegant-poitras-04e6f7`(이전 라운드부터 잔존), `origin/docs/cleanup-2026-09-16`, `origin/docs/teammate-cli-config`
