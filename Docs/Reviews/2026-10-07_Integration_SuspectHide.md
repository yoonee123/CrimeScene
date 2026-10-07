# 통합 보고: 대기 용의자 숨김 (UNITY-241)

- 작성: `[통합]` 세션, 2026-10-07
- 입력: `Docs/Integration/Integration_2026-10-07_SuspectHide.md` (origin/main `dcf9994`), 명세 `Docs/Specs/Suspect_Hide_While_Idle.md`
- 작업 보드: `INTEGRATION_READY` → `INTEGRATED`

## 1. 머지

- PR #345 (`feat/unity-241-suspect-hide`) head `a5b2fdd` — 지시서 0장 해시와 같음
- 범위 `git diff --stat origin/main...`: `Assets/Jeong/Scripts/SuspectEntrance.cs` +48, `Docs/Reviews/2026-10-07_S2_SuspectHide.md` +91 (추가만)
- 머지 전 브레인이 S2·S3 칩 세션 보관(회신 확인). 보관으로 `dreamy-montalcini-984d8d` 는 detached HEAD 가 되어 브랜치를 놓음
- **머지 커밋 `5b8f18c`** — 사용자(yoonee123)가 GitHub 에서 직접 머지(2026-10-07 05:58 UTC). 원격 브랜치는 머지와 함께 삭제됨. 이 세션은 머지 명령을 실행하지 않았다

## 2. 씬 PR

**없음.** 머지 뒤 에디터 리프레시·Play 를 거쳐도 `Main_Scene` 이 dirty 가 되지 않았고 `git status` 에 씬 변경이 없다(`hideWhileIdle` 은 컴포넌트 기본값 true 로 동작).

## 3. Play 확인 (머지된 main `5b8f18c`, 메인 트리 에디터)

컴파일: 스크립트 강제 리프레시 뒤 콘솔 에러 0.

| # | 확인 | 결과 |
|---|---|---|
| 1 | 들어설 때 | **통과** — `SuspectEntrance` 5개 모두 `hideWhileIdle=true`, 켜진 렌더러 0개(GameObject 는 활성) |
| 2 | 한 명 선택 → 착석 → 돌려보내기 | **통과** — `Ch31_nonPBR` 에 `TriggerWalkToChair()`: 즉시 렌더러 7/7 켜짐, 착석(`IsSeated=true`), 다른 4명은 계속 0. `TriggerLeaveChair()` 뒤 퇴장 끝에 렌더러 0/7 |
| 3 | 콘솔 | **통과** — 에러 0 |
| 4 | 끝난 뒤 `git status` | **통과** — `Assets/Sleepyeon/Prefab/` 없음. 남은 것은 `Packages/*` MCP 줄(로컬, 커밋 안 함) |

2번은 선택 UI 대신 같은 진입·퇴장 메서드를 직접 불렀다(미리보기에서 UI 경로는 사용자가 확인함). 쉬는 시간·2라운드·지목 경로는 미리보기와 같은 이유(실서버 질문 소진)로 생략 — 같은 퇴장 경로를 쓴다.

## 4. 정리

- 메인 트리: `main` (`5b8f18c`)
- 지우기 직전 재확인(커밋 안 된 파일 0, 그 폴더를 cwd 로 쓰는 열린 세션 없음) 뒤 `git worktree remove`: S2 `dreamy-montalcini-984d8d`, S3 `compassionate-matsumoto-0759de` — 둘 다 폴더까지 지워짐, 수동 삭제 요청 없음
- 로컬 브랜치 삭제(`-d`, 둘 다 main 조상): `claude/focused-wescoff-89571f`, `claude/xenodochial-driscoll-62c1b0`. 원격 `feat/unity-241-suspect-hide` 는 머지 때 이미 삭제됨
- 다음 라운드 정리 목록(이 라운드에 못 지움): 이 통합 세션 워크트리 `objective-shtern-e92bed` 와 브랜치 `claude/objective-shtern-e92bed`, 이 보고서 브랜치 `docs/suspect-hide-integration-report`(머지 시 원격 삭제)

## 문서 영향

- `Docs/202_interrogation.md` — SuspectEntrance 에 `hideWhileIdle`(기본 true): 대기 중 자기·자식 `Renderer.enabled` 만 끔(GameObject 는 켜 둠), 걷기 시작 때 보이고 퇴장 끝에 다시 숨김
- `Docs/Specs/Suspect_Hide_While_Idle.md` — ⚠1 해소: 나타나는 순간은 지금 동작 그대로 유지(사용자 "어색하지 않아 괜찮음")
- `Docs/SUMMARY.md` — 구현 상태에 "대기 용의자 숨김(UNITY-241)" 한 줄
