# 브레인 인계 — 하네스 전용 저장소로 승격 (2026-09-17)

앞 브레인 세션이 하네스 작업을 끝내고 닫으면서(`Handoff_2026-09-17_HarnessDone.md`), 사용자가 마지막에 결정한 라운드 하나를 새 브레인에 넘긴다. 새 세션 첫 메시지: `[브레인] Docs/Handoff/Handoff_2026-09-17_HarnessRepo.md 를 읽고 이어받아.` **먼저 `Handoff_2026-09-17_HarnessDone.md` 2장(지킬 절차 8가지)을 읽는다** — 이 라운드는 그 절차 위에서 돈다.

## 1. 사용자 결정 (확정)

**하네스 관련 파일을 CrimeScene 저장소에서 빼서, 버전 관리되는 하네스 전용 저장소로 옮긴다. 지금 바로 한다**(2026-09-17 저녁, 발표 후로 미루지 않는다).

배경:
- 하네스 문서는 CrimeScene 과 무관하다. 저장소 `CLAUDE.md` 5절도 `Docs/Harness/` 를 "프로젝트와 무관한 이식 대상"이라고 적는다. Portfolio 의 `CLAUDE.md` 47행은 CrimeScene 저장소 경로를 가리키고 있다
- **더 큰 구멍: 홈의 규약·훅·테스트가 버전 관리 밖이다.** 2026-09-17 하루에 훅을 두 번 고쳤는데 남은 기록은 보고서에 적힌 sha256 지문뿐이다. PC 가 고장 나면 통째로 사라진다
- `Docs/README.md` 1절이 이미 "발표 후 하네스 전용 저장소로 승격할 때 이력을 붙인다"고 적어 두었다. 그 계획을 앞당긴다

## 2. 앞 브레인의 권고안 (⚠ 확인 필요 — 새 브레인이 사용자와 확정한다)

### 2-1. 목적지는 `~/.claude` 자체가 아니라 **별도 저장소**

`~/.claude` 를 git 저장소로 만들지 않는다. 그 폴더에는 `.credentials.json`, `history.jsonl`, `sessions/`, `projects/`(대화 기록·메모리), `file-history/` 가 같이 있다. 화이트리스트 `.gitignore` 로 막을 수는 있지만 `git add` 한 번의 실수가 자격 증명 유출이다. **되돌릴 수 없는 사고는 구조로 막는다**는 하네스 원칙에 어긋난다.

권고: 별도 저장소(예: `C:/Unity/Workspace/claude-harness`, GitHub 비공개 `yoonee123/claude-harness`)가 **정본**이고, 홈 `~/.claude/` 의 파일은 **설치본**이다.

| 저장소 안 | 홈에 설치되는 곳 | 설치 방법 |
|---|---|---|
| `CLAUDE.md` | `~/.claude/CLAUDE.md` | 복사 |
| `hooks/git_guard.py`, `hooks/task_guard.py`, `hooks/tests/` | `~/.claude/hooks/` | 복사(등록된 훅은 Claude 가 못 쓴다 — 사용자가 설치 스크립트를 실행) |
| `settings.harness.json` (deny 21줄 + hooks 등록 4줄만 담은 조각) | `~/.claude/settings.json` 의 해당 부분 | 사용자가 병합. `settings.json` 전체는 추적하지 않는다(개인 설정·환경 서술이 섞여 있다) |
| `docs/` (`Harness_Thin.md`, `Harness_Guide.md`, 개요·설명서 PDF 와 생성기, 폐기 문서 3건) | 설치하지 않는다 | 저장소에서 읽는다 |
| `install.ps1` 또는 `install.sh` + `verify` (홈 파일의 sha256 을 저장소와 대조) | — | 사용자가 실행 |

이 구조의 이점: `Harness_Thin.md` 8-8 의 훅 수정 절차가 자연스러워진다 — S2 는 스크래치패드 사본이 아니라 **하네스 저장소의 워크트리에서 평범하게 구현·커밋**하고, S3 가 검증하고, PR 이 머지되면 사용자가 설치 스크립트를 돌리고, 통합이 `verify` 로 지문을 대조한다. "같은 사실을 두 곳에" 문제는 정본/설치본 관계와 `verify` 로 다룬다(배포와 같다).

### 2-2. 옮길 것과 남길 것

| 하네스 저장소로 | CrimeScene 에 남김 |
|---|---|
| `Docs/Harness/Harness_Thin.md`, `Harness_Guide.md` | 저장소 `CLAUDE.md` (프로젝트 값) — 5절 문서 지도의 하네스 행들은 하네스 저장소를 가리키도록 |
| `Docs/Harness/Harness_Overview_2026-09-17.pdf`, `Harness_HowTo_2026-09-17.pdf`, 생성기 둘 | `Docs/Harness/Teammate_CLI_Guide.md` (팀원이 읽는 문서) |
| 폐기 표시된 `Harness_Session_Rules.md`, `Harness_Core_Portable.md`, `Harness_UserScope_Hooks.md` | `Docs/Specs/Task_Guard.md`, `Task_Guard_Hardening.md` — **옮기지 않는다.** `task_guard.py` 가 이 저장소의 `Docs/Specs` front matter 를 읽고 있고, 상태 파일에 UNITY-215·216 DONE 이 있다. 본문의 설계 참조 경로만 고친다 |
| 홈의 `CLAUDE.md`, `hooks/`, `hooks/tests/`, `settings.json` 의 deny·hooks 부분 | `Docs/Reviews/`, `Docs/Integration/`, `Docs/Handoff/` 의 하네스 라운드 기록 — **시점 기록이라 고치지 않는다**(옛 경로가 적혀 있어도 그대로 둔다) |
| | `.claude/guard.json`, `.claude/settings.json` (프로젝트 값) |
| | `Docs/Harness/README.md` 한 장: "하네스 문서는 `<하네스 저장소>` 로 옮겼다(날짜, 커밋)" |

이력: `git mv` 로는 저장소를 넘지 못한다. 하네스 저장소 첫 커밋 메시지와 `docs/HISTORY.md` 에 CrimeScene 에서의 출처(마지막 커밋 해시, 관련 PR #122~#150 범위)를 적는 것으로 갈음한다. `git filter-repo` 로 이력을 떠 오는 것은 과하다 — 하지 않는다.

### 2-3. 경로를 고쳐야 하는 곳 (앞 브레인 실측, 2026-09-17)

- CrimeScene: `CLAUDE.md` 5절(하네스 행 4개), `Docs/README.md`(1절·Harness 표·`.claude/` 절의 8-1 참조), `Docs/SUMMARY.md`, `Docs/Specs/Task_Guard.md`·`Task_Guard_Hardening.md`(설계·가이드 참조)
- 옮겨 가는 문서 안의 상호 참조와 `Docs/Specs/…`·`Docs/Reviews/…` 참조(CrimeScene 의 라운드 기록을 가리키는 것은 "CrimeScene 저장소의 …" 로 명시), PDF 두 개의 바닥글과 7절 문서 표(생성기 고치고 다시 뽑는다)
- 홈 `~/.claude/CLAUDE.md`: 69행(`Harness_Thin.md` 8장·`Harness_Guide.md` 9장), 109행("설계와 근거는 프로젝트의 `Docs/Harness/Harness_Thin.md`"), 112행(8-8). 홈 `CLAUDE.md` 의 "문서 경로는 관례다" 문단의 `Docs/Harness/` 관례도 뺀다
- Portfolio `CLAUDE.md` 47행(CrimeScene 저장소 경로)
- 메모리 파일들(`~/.claude/projects/C--Unity-Workspace-CrimeScene/memory/`)의 경로 언급 — 새 브레인이 자기 메모리로 갱신

### 2-4. 사용자에게 확인할 것

1. 저장소 이름과 위치(권고 `C:/Unity/Workspace/claude-harness`, GitHub 비공개). **GitHub 저장소 생성은 사용자가 하거나 채팅에서 명시적으로 승인한 뒤에 한다**
2. 브랜치 방식: 개인 저장소이므로 Portfolio 처럼 main 직접 커밋(그러면 `guard.json` 없음)으로 할지, PR 방식(`guard.json` 둠)으로 할지. 권고는 **PR 방식** — 훅은 모든 프로젝트에 걸리는 코드라 S3 검증과 G-task 가 의미가 있다. 그러면 그 저장소에도 `.claude/guard.json`·`CLAUDE.md`(값)·`Docs/Specs` 등 관례 폴더가 필요하다
3. `settings.json` 을 조각으로만 추적하는 안에 동의하는지
4. 설치 스크립트를 PowerShell 로 할지 bash 로 할지(권고 PowerShell — 사용자가 Windows 에서 직접 실행)

## 3. 진행 방식 제안

이 라운드는 두 저장소에 걸친다. 작업 id 는 Jira 이슈를 하나 만들어 쓴다(UNITY 프로젝트, "하네스 전용 저장소 승격").

| 단계 | 누가 | 무엇 |
|---|---|---|
| 1 | 브레인 | 2-4 를 사용자와 확정 → 명세 `Docs/Specs/Harness_Repo.md`(front matter 포함) |
| 2 | 사용자(또는 승인 뒤 세션) | 빈 저장소 생성·클론 |
| 3 | S2 (cwd = 새 저장소) | 파일 배치, 경로 수정, 생성기 수정과 PDF 재생성, `install`·`verify` 작성, 테스트 36건이 새 위치에서 통과. **홈 파일은 읽기만 한다** — 저장소의 훅과 홈의 훅이 sha256 으로 같은지 확인(`task_guard.py ece92b668cf7`, `git_guard.py 2f660c988838`, 테스트 `93447aecb1af`·`3cde187f1e1e`) |
| 4 | S3 | 새 저장소 검증: 빠진 파일·깨진 참조·자격 증명류 파일이 추적되지 않는지(`.credentials.json`, `history.jsonl` 등), `verify` 가 실제로 불일치를 잡는지 |
| 5 | 통합 (CrimeScene) | CrimeScene 쪽 삭제·경로 수정 PR. `Docs/`·`CLAUDE.md` 만 바꾸므로 docs PR. 메인 트리가 `main` 으로 돌아와 있어야 한다 |
| 6 | 사용자 | 홈 `CLAUDE.md` 경로 수정은 브레인이 Edit 로 시도(2026-09-17 에는 통과했다), 막히면 사용자. Portfolio `CLAUDE.md` 47행은 Portfolio 브레인 세션 몫 |
| 7 | 브레인 | DONE, Jira, 인계서 |

**순서 주의: 새 저장소에 전부 들어가고 S3 가 통과한 뒤에 CrimeScene 에서 지운다.** 그 사이에는 두 곳에 있어도 된다. 거꾸로 하면 정본이 없는 시간이 생긴다.

## 4. 지금 상태

- origin/main `4ca18c3` 이후 이 인계서 PR. 보드: UNITY-215 DONE, UNITY-216 DONE
- 메인 트리는 사용자가 `fix/notebook-inventory`(PR #138, 열림)로 옮겨 둔 상태. 5단계 전에 `main` 으로 돌아와야 한다
- 남은 정리(통합 세션 몫): 워크트리 `goofy-lewin-09e5e5`, 로컬 브랜치 `claude/goofy-lewin-09e5e5`·`docs/task-guard-hardening-integration`, 앞 브레인의 문서 워크트리 `docs-harness-final` 과 그 브랜치들. 이 라운드의 5단계 통합 세션이 함께 치운다
- 홈 백업 폴더 `~/.claude/harness-backup-20260917-092624`·`-092904` 는 옛 훅 전환 때의 백업이다. 새 저장소가 생기면 필요 없다 — 삭제는 사용자 판단

---

_앞 브레인 세션은 이 인계와 함께 닫는다. 사용자에게는 항상 한국어로 쓴다(도구 호출 사이의 짧은 문장 포함)._
