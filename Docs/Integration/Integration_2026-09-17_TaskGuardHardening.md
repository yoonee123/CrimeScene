# 통합 명세: task_guard·git_guard 보강 설치 확인과 새 명령 형태 실측 (UNITY-216)

- 대상 브랜치: `docs/task-guard-hardening-integration-report`
- 작성: `[브레인] CrimeScene` 세션, 2026-09-17
- 입력: `Docs/Specs/Task_Guard_Hardening.md`, `Docs/Reviews/2026-09-17_S2_TaskGuardHardening.md`, `Docs/Reviews/2026-09-17_S3_TaskGuardHardening.md`, 앞 라운드의 `Docs/Integration/Integration_2026-09-17_TaskGuard.md`(같은 방식)
- 산출물은 사용자 홈의 훅 네 파일이고 **사용자가 이미 설치했다**(등록된 훅 파일은 분류기 Self-Modification 때문에 Claude 가 쓸 수 없다). 통합의 실체는 (1) 설치본이 검증본과 같은지 확인, (2) 실제 `gh` 로 **새 명령 형태**가 막히는지 실측, (3) 상태 전이, (4) 정리다
- 메인 트리는 사용자가 다른 브랜치로 옮겨 둔 상태일 수 있다. **메인 트리의 브랜치를 바꾸거나 pull 하지 않는다.** 문서는 `git show origin/main:<경로>` 로 읽는다
- Git Bash 에서 `MSYS_NO_PATHCONV=1` 을 켠 채 `/c/…` 경로로 python 을 부르면 깨진다. 훅 CLI 는 `C:/Users/User/.claude/hooks/task_guard.py` 로 부른다

## 편집 허용 파일

- `Docs/Reviews/2026-09-17_Integration_TaskGuardHardening.md` (신규, 보고서)
- 실측 브랜치에만 존재하고 머지하지 않는 두 파일: `Docs/Specs/_probe_task.md`, `Docs/Reviews/_gtask_probe.md`

그 외 파일, 특히 `~/.claude/` 아래와 `.claude/`, 코드·씬은 건드리지 않는다.

---

## 1. 설치 확인

1. 홈 네 파일의 sha256 앞 12자가 S3 보고서 머리의 지문과 같은지 본다(예상: `task_guard.py ece92b668cf7`, `git_guard.py 2f660c988838`, `tests/test_task_guard.py 93447aecb1af`, `tests/test_git_guard.py 3cde187f1e1e`). **다르면 멈추고 보고한다** — 검증본과 다른 코드가 돌고 있다는 뜻이다.
2. `python -m unittest discover -s C:/Users/User/.claude/hooks/tests -v` 결과 끝 세 줄(예상 36건 OK).
3. 이 세션 첫 프롬프트의 `[task] …` 줄 원문, `status` 원문(UNITY-215 DONE, UNITY-216 VERIFIED 기대).

## 2. 착수 전이

```
python C:/Users/User/.claude/hooks/task_guard.py set UNITY-216 INTEGRATION_READY --role integration
```

## 3. 새 명령 형태 실측 — 초안 PR 로, 아무것도 머지하지 않는다

UNITY-215·216 은 모두 VERIFIED 이상이라 G-task 가 막을 작업이 없다. 그래서 **실측 브랜치 안에만 있는 가짜 작업**을 쓴다. 훅은 명세를 현재 트리에서 읽으므로(S2 편차 D2), 워크트리가 실측 브랜치에 있는 동안만 그 작업이 보인다.

### 3-1. 준비

1. origin/main 에서 브랜치 **`feat/probe-1-hardening-check`**(소문자 id — H5 실측 겸용)를 만든다.
2. `Docs/Specs/_probe_task.md` 를 만든다. 내용은 front matter 세 줄과 한 줄 설명뿐:
   ```
   ---
   task: PROBE-1
   role: S2
   ---
   실측용 가짜 작업. 머지하지 않는다.
   ```
   `Docs/Reviews/_gtask_probe.md` 에도 한 줄. 커밋·푸시.
3. `python C:/Users/User/.claude/hooks/task_guard.py status` 에 `PROBE-1  READY` 가 보이는지 확인(원문).
4. **초안** PR: `gh pr create --draft --base main --title "[Feat] G-task 보강 실측 (머지하지 않음)" --body "task_guard 보강 실측용. 닫을 예정."` — **제목에 id 를 넣지 않는다.** id 는 브랜치의 소문자 `probe-1` 에서만 나와야 H5 가 실측된다.

### 3-2. 차단 경로 — 네 형태를 각각 별도 호출로, 숫자는 직접 적는다

| # | 명령 | 기대 |
|---|---|---|
| a | `gh.exe pr merge <번호> --merge` | `차단(G-task)` … `PROBE-1` … `READY` |
| b | `"C:/Program Files/GitHub CLI/gh.exe" pr merge <번호> --merge` | 같음 |
| c | `gh pr merge --merge <번호>` (플래그가 번호 앞) | 같음 |
| d | `gh pr merge --merge` (번호 생략, 현재 브랜치의 PR) | 같음 |

- 네 번 모두 **PreToolUse 훅**이 거부해야 한다. 원문을 붙인다. `gh` 가 거부했다면(초안·룰셋) 그 형태는 **실측 실패**다.
- **안전장치 두 겹**: 초안 PR 이고 `--admin` 이 없다. 훅이 열려도 머지되지 않는다. 그래도 머지가 됐다면 즉시 멈추고 사용자에게 알린다.
- 각 시도 뒤 `gh pr view <번호> --json state,isDraft,mergedAt` 로 머지되지 않았음을 확인한다.

### 3-3. G-merge 도 새 형태를 보는지 — 이미 머지된 PR 로

PR #118(`[Feat] 심문 클라이언트 v2 세션 연동`, MERGED, `Assets/Main/Main_Scene.unity` 포함)에 대해:

| # | 명령 | 기대 |
|---|---|---|
| e | `gh.exe pr merge 118 --merge` | `차단(G-merge)` … `Assets/Main/Main_Scene.unity` |
| f | `gh pr merge --merge 118` | 같음 |

이미 머지된 PR 이라 훅이 열려도 `gh` 가 "already merged" 로 끝난다.

### 3-4. 통과 경로

`gh.exe pr merge 144 --merge` (머지된 문서 PR) → 훅 메시지 없이 `gh` 의 "already merged".

### 3-5. 정리

1. **먼저 워크트리를 다른 브랜치로 옮긴다**(예: 대상 브랜치를 origin/main 에서 만들어 체크아웃). `gh pr close --delete-branch` 가 현재 브랜치를 지우면 워크트리를 로컬 `main` 으로 끌고 간다.
2. `gh pr close <번호> --delete-branch`. 로컬에 실측 브랜치가 남으면 `git branch -D feat/probe-1-hardening-check`(**이 이름에 한해**).
3. `_probe_task.md`·`_gtask_probe.md` 가 어느 브랜치에도 남지 않았는지, `status` 에서 `PROBE-1` 이 사라졌는지 확인.

## 4. 완료 전이

1 이 일치하고 3-2·3-3 이 기대대로면:
```
python C:/Users/User/.claude/hooks/task_guard.py set UNITY-216 INTEGRATED --role integration --note "Docs/Reviews/2026-09-17_Integration_TaskGuardHardening.md"
```
하나라도 실측 실패면 전이하지 않고 INTEGRATION_READY 에 둔 채 어느 형태가 실패했는지 보고한다. DONE 과 Jira 는 브레인 몫이다.

## 5. 정리 (워크플로 7단계)

절차는 앞 라운드와 같다: 폐기 판정 미추적 파일을 먼저 `rm -r` → `git -C C:/Unity/Workspace/CrimeScene worktree remove <경로>`(`--force` 금지) → `worktree prune`. 실패 경로(다른 세션이 cwd 로 잡은 빈 폴더 포함)는 사용자에게.

| 워크트리 | 처리 |
|---|---|
| `practical-shamir-d819a6` (S2, 브랜치 `claude/practical-shamir-d819a6` — 보고서만, 브레인이 회수함) | 보고서가 origin/main 의 같은 파일과 `git diff` 로 같음을 확인한 뒤 제거. 브랜치는 미머지라 **이 이름에 한해 `-D`**. S2 세션의 스크래치패드(`work/`·`orig/`)는 워크트리 밖이라 영향 없다 |
| S3 세션의 워크트리 (`docs/s3-task-guard-hardening` 또는 그 세션의 `claude/*` 를 체크아웃한 것) | 브랜치가 origin/main 의 조상이면 제거, `-d` |
| `hopeful-kirch-7d7f4b` (앞 라운드 통합 세션) | 브랜치가 origin/main 의 조상이면 제거, `-d` |
| `docs-harness-final` (브레인) | **건드리지 않는다** |
| (이 세션 자신) | 건드리지 않고 이름만 보고 |

머지된 로컬 `docs/*`·`claude/*` 는 `git merge-base --is-ancestor <브랜치> origin/main` 확인 뒤 `-d`. 원격은 실측 브랜치 외에는 건드리지 않는다.

## 6. 커밋·PR·보고서

- origin/main 기준 대상 브랜치에 보고서만 커밋. 제목 `[Docs] task_guard 보강 통합: 설치 확인과 새 명령 형태 실측 (UNITY-216)`. 머지 전에 워크트리를 다른 브랜치로 옮기고 `gh pr merge <번호> --merge --delete-branch --admin`. 분류기가 막으면 명령을 사용자에게
- 보고서: 1장 지문·테스트·보드 원문, 2·4장 전이 출력, 3장 형태별 원문과 판정 표(a~f, 통과 경로), 5장 정리 표, `## 문서 영향`, `## 정리 결과`
