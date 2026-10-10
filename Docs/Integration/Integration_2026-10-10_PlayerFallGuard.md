# 통합 지시: 플레이어 낙하 방어 (UNITY-245)

- 대상 브랜치: **`fix/unity-245-player-fall-guard`** (PR **#375**, 검증 대상 head **`5b12045`**)
- 작성: `[브레인]` 세션 `[브레인] 심문실 라운드 이어서`, 2026-10-10
- 명세: `Docs/Specs/Player_Fall_Guard.md`(**5장 확인표**). S2 보고서: PR 브랜치 `Docs/Reviews/2026-10-08_S2_PlayerFallGuard.md`. S3 보고서: `Docs/Reviews/2026-10-10_S3_PlayerFallGuard.md`(S3 docs PR)
- Jira **UNITY-245**. 작업 보드: 착수 `INTEGRATION_READY`, 머지 뒤 `INTEGRATED`
- 성격: **코드 PR 머지 + Play 확인.** 씬·프리팹 연결 없음(인스펙터 값은 코드 기본값). 화면 변화 없음 → 사용자 3층 부탁 없음. 메인 트리로 `cd` 해서 작업한다. 사용자가 메인 트리에서 에디터를 연다. UnityMCP 가 세션에 안 붙으면 8080/mcp 직접 호출, **인스턴스가 CrimeScene 인지 매번 확인**
- **착수 조건**: ① UNITY-245 **VERIFIED** ② 원격 head 가 S3 가 검증한 해시 ③ 메인 트리 `main`·깨끗(MCP 줄 제외)

## 편집 허용 파일

- **없음**(코드 PR 머지만). 확인은 Play 중 런타임 조작으로만 하고 씬·프리팹을 저장하지 않는다
- `Docs/Reviews/2026-10-10_Integration_PlayerFallGuard.md` (보고서 — docs PR)

## 1. 순서

1. `[통합]` 선언 → 착수 조건 셋 → `python "$env:USERPROFILE\.claude\hooks\task_guard.py" set UNITY-245 INTEGRATION_READY --role integration`
2. `git pull --ff-only origin main` → `git switch --detach origin/fix/unity-245-player-fall-guard` → 에디터 컴파일 에러 0
3. 2장 확인 → `git switch main`
4. **보관 요청 — 머지 전에**: 브레인에 "UNITY-245 S2·S3 세션 보관 요청" → 회신 받고 진행. `git worktree list` 로 브랜치 점유 없음 확인
5. 채팅에 검증 결과(S3 판정·해시, diff 범위, 2장 표) 보고 → **사용자가 이 세션 채팅에서 직접 승인** → `gh pr merge 375 --merge --delete-branch --admin` → `git pull --ff-only origin main` → `task_guard.py set UNITY-245 INTEGRATED --role integration`
6. 3장 보고서 → 4장 정리

## 2. 확인 (명세 5장, Play — 메서드 직접 호출·런타임 조작 가능. 실서버 `/use` 금지)

| # | 확인 | 기대 |
|---|---|---|
| 1 | 심문실 플레이어(`Player (Interrogation)`)를 서 있는 자리에서 y −30 으로(CC 끄고 옮긴 뒤 켬) | 1~2초 안에 마지막 접지 위치로 돌아온다, 경고 로그 한 줄 |
| 2 | 걷기(`cc.Move` 흉내)·벽에 막히기 | 위치 튐 없음 |
| 3 | 착석 → 심문 → 기립(`StartInterrogation`·`StandUp`) | 착석 연출 중 되돌림 없음, 기립 뒤 정상 접지 |
| 4 | 구역 전환(심문실 ↔ 현장, `GameFlowManager`) 뒤 각 구역에서 1번 | 각 구역 자기 자리로 돌아온다 |
| 5 | 콘솔 | 에러 0, 1·4번 외에 낙하 경고 없음 |
| 6 | (참고) 아무 입력 없이 120초 | 위치 고정 — 앞서 본 낙하가 다시 나오면 조건을 적는다 |

⚠ 값(`maxFallSpeed` 20·`fallResetDepth` 10)은 1번에서 1~2초 안에 돌아오면 그대로 둔다. 너무 늦으면 바꾸지 말고 보고(브레인 판단).

## 3. 보고서

`Docs/Reviews/2026-10-10_Integration_PlayerFallGuard.md` — 머지 PR·해시, 2장 표.

`## 문서 영향`:
- `Docs/202_interrogation.md` — `PlayerController` 기술에 낙하 안전망 한 줄(속도 상한 20·마지막 접지 위치 10 아래면 되돌림)
- `Docs/201_common.md` 8장 `PlayerController` 행 — 같은 한 줄
- `Docs/Specs/Player_Fall_Guard.md` — 통합 완료, ⚠ 값 확정 여부

Jira 반영용: **UNITY-245** — 완료 전이는 브레인.

## 4. 정리 (지우기 직전에 `git worktree list` 브랜치·`list_sessions` 열린 세션·커밋 안 된 파일 재확인. 어긋나면 지우지 않고 보고. 손으로 지우지 않는다. 삭제 실패 시 `~/.claude/tools/find_worktree_procs.ps1 -Path <폴더>` 결과를 붙여 사용자에게 수동 삭제 요청)

| 대상 | 조건 |
|---|---|
| UNITY-245 S2·S3 워크트리·`claude/*` 로컬 브랜치 | 보관 뒤. 이름은 브레인 회신에 |
| 로컬 브랜치 `fix/unity-245-player-fall-guard` | 원격은 머지 때 삭제 |
| 워크트리 `.claude/worktrees/objective-shtern-e92bed` + 로컬 브랜치 `claude/lucid-jepsen-714671` | UNITY-243 통합 세션 cwd 였다 — 그 세션은 보관됨(2026-10-08). 열린 세션 없음 확인 뒤 |

**지우지 않는 것**: 이 세션의 cwd, `docs-interrogation-room`(브레인).

**차단을 만났을 때**: 분류기가 "명령이 복잡해 워크트리 안에 머무는지 확인할 수 없다" 며 묶은 명령을 막으면 하나씩 나눠 실행은 된다. 그 밖의 차단은 우회하지 말고 멈춰서 정확한 문구를 보고한다. **`Server/` 는 건드리지 않는다**(한지호 작업 중).
