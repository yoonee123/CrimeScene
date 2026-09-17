# 브레인 인계 — 하네스 작업 종료 (2026-09-17 저녁)

이 브레인 세션(2026-09-17, `Handoff_2026-09-17_HarnessThin.md` 를 이어받은 세션)은 하네스 작업을 끝내고 닫는다. 다음 브레인은 **게임 라운드**부터 시작한다. 새 세션 첫 메시지: `[브레인] Docs/Handoff/Handoff_2026-09-17_HarnessDone.md 를 읽고 이어받아.`

## 1. 확정 — 끝난 것 (되돌리지 말 것)

| 묶음 | 결과 | 근거 |
|---|---|---|
| 얇은 하네스 전환 | S3 조건부 채택, 정리 완료, G-main 실측 충족 | `Harness_Thin.md` 6장, PR #126·#128~#133 |
| Portfolio 이식 | `guard.json` 없이 deny 만(그 저장소는 main 직접 커밋). 실측 통과, main `63b63f6`, 미푸시 | `Integration_2026-09-17_PortfolioHarnessThin.md` |
| 작업 그래프·상태 머신 (UNITY-215) | DONE. 정적 = 명세 front matter, 동적 = `<메인 트리>/.git/task_state.json`, DONE 은 브레인, `integration_group` | `Harness_Thin.md` 8장, `Specs/Task_Guard.md`, PR #136·#139~#144 |
| 두 훅 보강 (UNITY-216) | DONE. 동시 쓰기 손상 0, 파서 경고, 깨진 상태 파일 거부, 두 훅이 `gh.exe`·전체 경로·플래그 선행·번호 생략 머지 명령을 봄 | `Specs/Task_Guard_Hardening.md` 4장, PR #145~#149 |
| 문서 | 개요 PDF, 사용 설명서 PDF, 가이드 9장, 설계 8-8(훅을 고치는 절차), 홈 `CLAUDE.md` 4·7장 | `Docs/Harness/` |

보드: `UNITY-215 DONE`, `UNITY-216 DONE`. Jira 둘 다 완료. 홈 `settings.json` 에 두 훅 등록됨.

## 2. 다음 브레인이 지킬 것 (오늘 정해진 절차)

1. **명세에 front matter 를 붙인다.** `task:`(Jira 키) · `role:` · `depends_on:` · `integration_group:`. 쓴 뒤 `task_guard.py status` 로 의존이 그대로 보이는지 확인한다. front matter 안에 주석 줄을 쓰지 않는다.
2. **칩 첫 줄에 상태 문구를 넣는다.** S2: "시작 전에 `task_guard.py start <id> --role S2`, BLOCKED 면 멈춘다. 보고서를 커밋한 다음 `set <id> IMPLEMENTED`". S3: 통과·조건부일 때만 보고서 뒤 `set <id> VERIFIED`. 통합: `INTEGRATION_READY` → `INTEGRATED`. DONE 은 브레인이 통합 보고를 확인한 뒤.
3. **머지는 숫자를 직접 적은 한 줄로.** `gh pr merge <숫자> --merge --delete-branch --admin`. 셸 변수·`sh -c`·괄호는 훅이 못 본다. PR 제목이나 브랜치에 작업 id 가 있어야 G-task 가 그 작업을 찾는다.
4. **브레인은 문서 워크트리에서 일한다.** 셸 cwd 가 메인 트리(`main`)이면 G-main 이 워크트리 브랜치로의 push 도 막는다. `cd <문서 워크트리>` 를 한 호출로 먼저 하고 다음 호출에서 push 한다. 훅은 명령 문자열을 줄 단위로 읽으므로 `gh pr merge …` 나 `git commit` 으로 시작하는 줄이 든 heredoc 을 쓰지 않는다 — 스크립트는 Write 도구로 파일에 쓴 뒤 실행한다. Git Bash 에서 `MSYS_NO_PATHCONV=1` 을 켠 채 `/c/…` 경로로 python 을 부르면 깨진다(`C:/…` 로 부른다).
5. **등록된 훅 파일은 Claude 가 못 고친다**(분류기 Self-Modification). 한 세션에서 막힌 쓰기를 다른 세션이 대신 하지도 않는다. 훅 수정은 사본 구현 → S3 가 지문으로 검증 → 사용자 설치 → 통합이 지문·실측 확인(`Harness_Thin.md` 8-8).
6. **`gh pr close --delete-branch` 와 `gh pr merge --delete-branch` 는 지운 브랜치가 현재 브랜치면 워크트리를 로컬 `main` 으로 옮긴다.** 닫기·머지 전에 다른 브랜치로 옮겨 둔다.
7. **`git worktree remove` 는 미추적 파일만 있어도 거부한다.** 폐기 판정한 파일을 먼저 지운다. 다른 세션이 cwd 로 잡은 빈 폴더는 그 세션을 보관한 뒤 지운다.
8. 워크트리 칩 세션은 셸 cwd 를 바꿀 수 없다. 메인 트리 cwd 가 필요한 실측은 메인 트리에서 연 세션 몫이다.

## 3. 수용하고 남긴 한계

- 여러 세션이 같은 순간에 상태를 바꾸면 한쪽 기록이 조용히 사라질 수 있다(잠금 없음. 2 동시 0, 16 동시 8%). 다음 전이가 `still READY` 로 거부되면서 드러난다 → `start` 를 다시 한다.
- `sh -c`·괄호·셸 변수로 감춘 머지 명령, 번호 생략 + 띄어 쓴 리다이렉트는 두 훅이 못 본다.
- 역할은 `--role` 자기 선언이다. 거짓 선언은 못 막는다(얇은 하네스 원칙).

## 4. 남은 정리 (다음 게임 라운드의 7단계에서 통합 세션이)

- 워크트리 `goofy-lewin-09e5e5`(detached, 깨끗), 로컬 브랜치 `claude/goofy-lewin-09e5e5`·`docs/task-guard-hardening-integration`(머지됨)
- 브레인 문서 워크트리 `docs-harness-final` 과 그 브랜치 — 다음 브레인이 계속 쓰거나, 새로 만들고 이것은 정리 대상에 넣는다
- 원격 잔여(사용자 판단): `claude/elegant-poitras-04e6f7`, `docs/cleanup-2026-09-16`, `docs/teammate-cli-config`, `refactor/harness-core-portable`
- 메인 트리는 사용자가 `fix/notebook-inventory`(PR #138, 열림)로 옮겨 둔 상태다. 통합 세션은 메인 트리가 `main` 으로 돌아온 뒤에 연다

## 5. 다음 할 일

- 게임 라운드. 범위·일정은 `Docs/Planning/Plan_Presentation_2026-10-27.md`. 첫 명세부터 2장 1·2번을 적용한다 — 새 하네스의 실사용은 거기서 시작된다.
- **추가(같은 날 저녁): 하네스 전용 저장소 승격 라운드**가 게임 라운드보다 먼저 잡혔다. 사용자 결정으로 바로 진행하며 별도 브레인이 맡는다 — `Handoff_2026-09-17_HarnessRepo.md`.
- 팀 공용 하네스(UNITY-198, Gemini CLI 포함)는 계획대로 발표 후.

---

_이 인계는 `~/.claude/CLAUDE.md` 2장 "종료 시 확정된 최종 사안만 요약" 규정에 따른다. 앞 인계서 `Handoff_2026-09-17_HarnessThin.md` 는 시점 기록으로 남긴다._
