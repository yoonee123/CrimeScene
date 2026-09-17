---
task: UNITY-216
role: S2
depends_on: [UNITY-215]
---
# 명세: `task_guard.py`·`git_guard.py` 보강 (Task_Guard_Hardening)

- 작성: `[브레인] CrimeScene`, 2026-09-17. 상태: **완료 (2026-09-17, 작업 상태 DONE)**. Jira UNITY-216. 보고: `Reviews/2026-09-17_S2_TaskGuardHardening.md`·`_S3_TaskGuardHardening.md`·`_Integration_TaskGuardHardening.md`
- 근거: `Docs/Reviews/2026-09-17_S3_TaskGuard.md` 결함 F1~F6, 판정 `Docs/Specs/Task_Guard.md` 12장
- 설계 정본은 그대로 하네스 저장소(`github.com/yoonee123/claude-harness`, 로컬 `C:/Unity/Workspace/claude-harness`)의 `Docs/Harness/Harness_Thin.md` 8장. 이 작업은 동작 규칙을 바꾸지 않고 구멍만 메운다

## 편집 허용 파일

- `~/.claude/hooks/task_guard.py`, `~/.claude/hooks/git_guard.py`
- `~/.claude/hooks/tests/test_task_guard.py`, `~/.claude/hooks/tests/test_git_guard.py`
- `Docs/Reviews/<날짜>_S2_TaskGuardHardening.md` (신규, 구현 보고)

`git_guard.py` 는 이 작업에서만 예외로 편집 범위에 든다(F3 가 두 훅의 같은 정규식이라). 설정·`guard.json`·`.gitignore` 는 범위 밖.

---

## 1. 할 일

| # | 결함 | 고칠 것 | 확인 |
|---|---|---|---|
| H1 | F1 동시 쓰기 손상 | `save_state()` 임시 파일 이름에 pid 를 붙인다. `os.replace` 가 `PermissionError`(WinError 32·Errno 13)면 짧게 3회까지 재시도. 잠금 파일·데몬은 만들지 않는다 | S3 의 16개 동시 `start` × 6 라운드 재현에서 **손상 0**. 덮어쓰기로 인한 조용한 유실은 남는다(설계가 받아들인 한계) — 보고서에 수치로 적는다 |
| H2 | F1·F5 깨진 상태 파일 | JSON 파싱 실패나 객체가 아닌 JSON 이면 CLI 는 첫 줄 `DENY` + `state file is corrupt: <경로>` + 복구 안내(파일을 지우고 보고서로 다시 세운다), exit 2. 훅은 지금처럼 통과하되 stderr 에 같은 경로를 낸다. **자동으로 지우거나 덮지 않는다** | 깨진 파일·`[]` 두 경우 테스트 |
| H3 | F2 파서 | front matter 안에서 비어 있지 않은데 어느 규칙(키·목록 항목·`---`)에도 안 걸린 줄이 있으면 `status` 끝과 `--notice` 에 `WARN <파일>:<줄> unparsed front matter line` 을 낸다. 판정은 바꾸지 않는다(경고만) | `-ID`, 들여쓴 키 두 경우 테스트 |
| H4 | F3 명령 형태 | 두 훅의 `gh pr merge` 매칭을 다음까지 넓힌다: `gh.exe`, 따옴표로 감싼 전체 경로(`"C:\…\gh.exe"`, `& "…"`), 번호가 플래그 뒤(`gh pr merge --merge --admin 42`), 번호 생략(현재 브랜치의 PR — `gh pr view` 에 인자 없이 물어본다). `sh -c`·괄호 감싸기는 계속 범위 밖(설계 5장) | S3 보고서 4-2 표의 아홉 형태 중 앞의 일곱이 차단. `git_guard.py` G-merge 도 같은 일곱 형태에서 동작 |
| H5 | F4 소문자 id | PR 제목·브랜치에서 id 를 찾을 때 대소문자를 무시하고 대문자로 맞춘다(`feat/unity-220` → `UNITY-220`) | 테스트 1건 |
| H6 | F6 | `test_task_guard.py` docstring 의 건수 정정 | — |

## 2. 하지 않는 것

- 동작 규칙 변경(전이 표, 의존 조건, 출력 첫 줄 네 단어). 기존 27건은 그대로 통과해야 한다.
- 파일 잠금, 세션 id, 자동 복구.
- `git_guard.py` 의 G-main·N-tree 변경. H4 의 매칭 부분만 손댄다. 바꾸기 전 `git_guard.py` 의 sha256 앞 12자가 `13256b6dfed9` 인지 확인한다(S3 가 남긴 지문).

## 3. 시작과 끝

```
python ~/.claude/hooks/task_guard.py start UNITY-216 --role S2      # UNITY-215 가 DONE 이 아니면 BLOCKED — 그때는 멈추고 브레인에 보고
…
python ~/.claude/hooks/task_guard.py set UNITY-216 IMPLEMENTED --role S2 --note "Docs/Reviews/<날짜>_S2_TaskGuardHardening.md"
```

보고서: 결함별 고친 줄, 테스트 결과 원문, H1 재현 수치(손상·유실·오류 건수), `git_guard.py` 변경 diff 전문, 설계와 다르게 한 곳.

## 4. 브레인 판정 (2026-09-17)

- **S2 편차 8건 채택.** `--json` 의 오류 감싸기, `--notice` 경고 줄의 `[task] ` 접두어, 순환·중복 뒤에도 경고 출력, `warnings` 키, `-R/--repo` 전달과 `number` 필드 — 모두 명세의 빈칸을 선례에 맞춰 채운 것이다. 줄 수는 453줄(`task_guard.py`)·187줄(`git_guard.py`).
- **S3 통과 권고 채택**(결함 없음). 낮은 관찰 셋은 수용하고 가이드 9장에 적었다: N1 번호 생략 + 띄어 쓴 리다이렉트는 열림, N2 읽기 쪽 `PermissionError` 는 재시도하지 않음(16 동시에서 3/2,848, 시끄러운 실패), N3 front matter 의 주석 줄도 WARN.
- **H1 의 한계는 남는다.** 파일 손상은 0 이 됐지만 조용한 유실은 잠금 없이는 없앨 수 없다(2 동시 0, 4 동시 3%, 16 동시 8%). 세션들은 분·시간 간격으로 전이하므로 수용한다.
- **설치 순서가 어긋났다.** 등록된 훅 파일은 분류기(Self-Modification)가 Claude 의 쓰기를 막아 S2 가 설치하지 못했고, 브레인이 "S3 검증 뒤 설치"로 순서를 바꾸는 사이 사용자가 먼저 설치했다. 브레인이 지문 일치·36건 통과를 확인해 되돌리지 않았고 S3 는 설치본을 검증했다. 앞으로의 절차는 `Harness_Thin.md` 8-8.
- 통합 실측(초안 PR #147, 실측 브랜치 안의 가짜 작업 PROBE-1): G-task 네 형태(`gh.exe`, 전체 경로, 플래그 선행, 번호 생략)와 소문자 id, G-merge 두 형태(PR #118) 모두 PreToolUse 훅이 차단. 머지된 것 없음.

