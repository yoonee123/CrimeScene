# 브레인 인계 — 하네스 저장소 승격 완료 (2026-09-17)

`Handoff_2026-09-17_HarnessRepo.md` 로 넘겨받은 라운드(UNITY-217)를 끝내고 닫는다. 이 문서는 읽는 세션이 둘이다.

- **CrimeScene 의 다음 브레인**(게임 라운드): 1·2·4장
- **하네스 저장소의 첫 브레인**(`C:/Unity/Workspace/claude-harness` 에서 여는 세션): 1·3·4장. 그 저장소에서 이 문서는 `git -C C:/Unity/Workspace/CrimeScene show origin/main:Docs/Handoff/Handoff_2026-09-17_HarnessRepoDone.md` 로 읽는다. 첫 일로 이 문서의 3장을 그 저장소 `Docs/Handoff/` 에 옮겨 적는 것을 권한다(브레인은 다른 저장소의 파일을 쓸 수 없어서 여기에 남긴다)

## 1. 끝난 것

- **하네스의 정본은 `github.com/yoonee123/claude-harness`(비공개, 로컬 `C:/Unity/Workspace/claude-harness`)다.** 홈 `~/.claude/` 는 설치본이다. `~/.claude` 자체는 저장소가 아니다(자격 증명·대화 기록이 같은 폴더에 있다)
- 저장소 배치: `home/`(`~/.claude/` 와 같은 모양 — `CLAUDE.md`, `hooks/` 두 훅과 테스트, `settings.harness.json` 조각) · `install.ps1`·`verify.ps1` · `Docs/Harness/`(설계 `Harness_Thin.md`, 가이드 `Harness_Guide.md`, PDF 둘과 생성기, 폐기 문서 3건) · `Docs/HISTORY.md` · 루트 `CLAUDE.md`(그 저장소의 바인딩) · `.claude/guard.json`(PR 방식) · `.gitattributes`(`home/** -text` — 지우지 않는다)
- 머지: 하네스 저장소 PR #1 `b9879d3`·#2 `bcc976e`. CrimeScene #152~#154(명세·판정·통합 지시), #155(하네스 문서 9개 삭제·`Docs/Harness/README.md`·참조 수정), #156·#157(통합 보고), 이 인계 PR
- 설치 확인: `verify.ps1` `RESULT: OK`(deny 21/21, 훅 4/4). 홈 지문 — `CLAUDE.md` `97e3de31f5d5`, `task_guard.py` `ece92b668cf7`, `git_guard.py` `2f660c988838`, 테스트 `93447aecb1af`·`3cde187f1e1e`. 홈 경로 테스트 36건 OK
- 작업 보드: UNITY-215·216·217 DONE. Jira UNITY-217 완료
- 기록: 명세 `Docs/Specs/Harness_Repo.md`(9장 S2 판정, 10장 S3 판정, 11장 마감), 통합 지시 `Docs/Integration/Integration_2026-09-17_HarnessRepo.md`, 통합 보고 `Docs/Reviews/2026-09-17_Integration_HarnessRepo.md`. S2·S3 보고는 하네스 저장소 `Docs/Reviews/`

## 2. CrimeScene 의 다음 브레인에게

- **하네스 문서는 이 저장소에 없다.** `Docs/Harness/` 에는 `README.md`(안내)와 `Teammate_CLI_Guide.md` 만 있다. 설계·가이드·8-8 을 읽으려면 `C:/Unity/Workspace/claude-harness/Docs/Harness/` 를 읽는다. `Docs/Reviews`·`Integration`·`Handoff` 와 앞 인계서들에 적힌 `Docs/Harness/Harness_*` 는 시점 기록이라 고치지 않았다 — 하네스 저장소의 같은 상대 경로로 읽으면 된다
- 이 저장소에 남은 하네스 값: `CLAUDE.md`(바인딩), `.claude/guard.json`, `.claude/settings.json`, 그리고 `task_guard.py` 가 읽는 `Docs/Specs/*.md` front matter 와 `.git/task_state.json`
- **하네스를 고치는 일은 이 저장소의 브레인 몫이 아니다.** 훅·규약·설치 스크립트를 고쳐야 하면 하네스 저장소에서 브레인 세션을 열어 그쪽 `Docs/Specs` 에 명세를 쓰고 그쪽 보드로 돌린다. 이번 라운드가 두 저장소에 걸쳐 CrimeScene 보드를 쓴 것은 이전 작업이라 생긴 일회성이다(상태 명령을 `cd <CrimeScene 워크트리> &&` 로 실행해야 했다)
- 다음은 게임 라운드다. 절차는 `Handoff_2026-09-17_HarnessDone.md` 2장의 8가지 그대로이고, 이번에 더해진 것:
  1. **명세·판정·인계 같은 브레인의 docs PR 은 브랜치·제목·커밋 첫 줄에 작업 id 를 넣지 않는다.** 넣으면 G-task 가 그 작업의 READY 를 보고 머지를 막는다(소문자 브랜치명도 잡힌다). 작업 PR(S2·통합)은 반대로 id 를 넣는다
  2. 칩 워크트리에서 연 세션은 **다른 워크트리의 파일을 쓸 수 없다.** 브레인 문서 작업은 자기 워크트리에서 `git switch -c docs/<주제> origin/main` 으로 브랜치를 바꿔 가며 한다. 머지 전에 다른 브랜치로 옮기고, 머지 뒤 `git merge --ff-only origin/main` 으로 맞춘다
  3. 끝난 S2 세션에 재작업을 시킬 때는 새 칩 대신 **그 세션에 메시지**를 보내는 편이 빠르다(맥락·환경이 남아 있다). 상태는 S2 가 `set <id> RUNNING` → `IMPLEMENTED`
  4. **검증 뒤에는 같은 브랜치에 커밋을 더하지 않는다.** S3 가 본 커밋 그대로 머지하고(통합이 head 해시를 확인), 문서 결함은 별도 docs PR 로 쌓는다
  5. 통합 지시서의 "머지 뒤 범위 재확인"은 `gh pr view --json files` 가 아니라 `git diff --stat origin/main...<브랜치>` 로 적는다(앞 PR 머지 직후 gh 가 옛 목록을 돌려줬다)
  6. Git Bash 에서 `origin/main:.claude/…` 처럼 `:.` 이 든 인자는 경로 변환으로 깨진다. Jira UNITY 의 이슈 유형 이름은 `작업` 이다(`Task` 는 거부된다)
  7. 사용자에게 셸 명령을 줄 때는 **폴더 이동을 포함**한다(`gh pr merge` 를 저장소 밖에서 실행해 `failed to run git` 이 났다)
- 팀원 PR(#137·#138)은 사용자가 직접 머지했다. 팀원이 올렸거나 팀원 폴더가 섞인 PR 은 Claude 가 머지하지 않는다(바인딩 4절, `merge_deny`)

## 3. 하네스 저장소의 첫 브레인에게

- 먼저 읽을 것: 그 저장소의 `README.md`, 루트 `CLAUDE.md`(역할별 편집 경로·머지 범위 — 룰셋이 없어 `--admin` 을 붙이지 않는다), `Docs/Harness/Harness_Thin.md` 8-8(저장소 기반 훅 수정 절차), `Docs/Reviews/2026-09-17_S3_HarnessRepo.md`(관찰 O1~O5)
- 그 저장소의 보드는 비어 있다. 첫 명세부터 그 저장소 `Docs/Specs/` 에 front matter 와 함께 쓴다. 작업 id 를 어디서 딸지(Jira UNITY 를 계속 쓸지, 다른 키를 쓸지)는 **사용자에게 확인한다** — `task_guard.py` 는 `^[A-Z]+-\d+$` 형식이면 받는다
- **`home/` 을 고친 PR 이 머지돼도 사용자가 `install.ps1` 을 돌리기 전에는 아무 세션에도 적용되지 않는다.** 설치는 항상 사용자가 한다(등록된 훅은 Claude 가 못 쓴다). 설치 뒤 통합이 `verify.ps1` 로 확인한다
- **사용자가 보류한 후속**(2026-09-17 "나중에 하자" — 사용자가 꺼낼 때 시작한다):
  1. **저장소 공개 전환.** 목적은 시스템 기획 취업 포트폴리오의 증거 링크다. 공개 전 점검(팀원 이름, 서버 주소·EC2, Jira 키, 내부 URL, CrimeScene 사고 사례 서술에서 팀원이 특정되는 곳, PDF 메타데이터 Author — S3 O2) + 외부 독자용 README(어떤 문제 → 어떤 원칙 → 무엇을 포기했나 → 결과) → S3 → 공개 전환은 사용자가 하거나 채팅에서 승인한 뒤. **git 이력은 공개되면 되돌릴 수 없다** — 이력에 남은 것까지 본다. CrimeScene·Portfolio 저장소는 비공개 유지가 권고였다
  2. **세션 종료 알림 훅을 정본에 포함.** 사용자가 홈에 직접 설치한 `~/.claude/hooks/notify_done.ps1`(항상-위 팝업. Windows 토스트는 전체 화면·방해 금지에서 안 떠서 폐기)과 `settings.json` 의 `hooks.Stop`·`hooks.Notification` 등록 → `home/hooks/notify_done.ps1` + 조각에 추가. `install.ps1` 의 파일 목록, `verify.ps1`, README 가 함께 바뀐다. 새 절차(저장소에서 고치고 사용자가 설치)의 첫 실전으로 알맞다
- 그 밖의 후속 후보(브레인 판단): S3 관찰 O1(`verify.ps1` 이 hooks 의 `matcher` 를 보지 않는다)·O5(`install.ps1` 이 소스 트리의 브랜치·깨끗함·줄 끝을 확인하지 않는다)·O3·O4(가이드·개요 본문이 CrimeScene 기준으로 읽힌다 — 공개 전 점검과 겹친다) / 분류기가 저장소 사본 `home/hooks/*.py` 의 편집도 막는지 **미확인**(막히면 8-8 을 다시 고쳐야 한다)
- **규약 개정 후보 — 7단계 정리의 순서**(통합 세션 제안, 2026-09-17): Windows 는 프로세스가 cwd 로 잡은 폴더를 지우지 못해서, 끝난 칩 세션이 보관되지 않은 채 `git worktree remove` 를 하면 git 등록은 해제되고 빈 폴더만 남아 매 라운드 사용자에게 수동 삭제를 요청하게 된다(이번에도 3개). `home/CLAUDE.md` 4장 7단계를 "끝난 칩 세션 보관 → 워크트리 제거" 순서로 적는 안. 세션 보관은 사용자 결정이므로 통합이 임의로 하지 않고 **사용자에게 보관을 먼저 요청**하는 형태가 맞다. 규칙 변경이라 하네스 저장소에서 명세 → PR → 사용자 설치로 한다
- **Portfolio 는 하네스 적용 대상이 아니다**(사용자 결정 2026-09-17: 별개의 폴더, 자체 규약으로만 돌린다). `Harness_Thin.md` 6장 표의 Portfolio 행은 시점 기록이다. Portfolio 쪽에 무엇을 전달하거나 그 저장소를 고치지 않는다

## 4. 남은 정리 (사용자 몫)

- 빈 폴더 수동 삭제(git 등록은 해제됨, 세션이 cwd 로 잡고 있어 Permission denied 였다 — 해당 세션을 보관한 뒤): CrimeScene `.claude/worktrees/relaxed-pike-f4555e`, claude-harness `.claude/worktrees/upbeat-poitras-e18d93`·`epic-herschel-ef9815`
- 이 브레인 세션의 워크트리 `goofy-lewin-09e5e5`(브랜치 `claude/silly-bose-816365`)와 통합 세션의 `upbeat-shtern-0ba786`: 세션을 보관한 뒤 지운다. 다음 통합 세션의 정리 목록에 넣어도 된다
- 홈 백업 폴더 `~/.claude/harness-backup-20260917-092624`·`-092904`·`-204712`: 정본이 저장소에 있으니 필요 없다. 삭제는 사용자 판단
- 홈 `CLAUDE.md` 가 바뀌었다 — 열려 있던 세션은 옛 본문을 읽은 상태다. 새 세션부터 반영된다

---

_이 브레인 세션은 이 인계와 함께 닫는다. 사용자에게는 항상 한국어로 쓴다(도구 호출 사이의 짧은 문장 포함)._
