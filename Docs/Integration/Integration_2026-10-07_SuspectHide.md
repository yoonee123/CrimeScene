# 통합 지시: 대기 용의자 숨김 (UNITY-241)

- 대상 브랜치: **`feat/unity-241-suspect-hide`** (PR **#345**). head 는 **S3 판정 해시**를 따른다(0장)
- 작성: `[브레인]` 세션, 2026-10-07
- 명세: `Docs/Specs/Suspect_Hide_While_Idle.md`. 미리보기 결과는 1장에 옮겨 두었다
- Jira **UNITY-241**. 작업 보드: 착수 `set UNITY-241 INTEGRATION_READY --role integration`, 머지 뒤 `set UNITY-241 INTEGRATED --role integration`
- 성격: **코드 PR 머지 + Play 확인.** 씬·프리팹 변경 없음(새 인스펙터 필드가 씬에 직렬화되는 줄이 생기면 그것만). **메인 트리로 `cd` 해서 작업한다**
- 착수 조건: 보드 `UNITY-241 VERIFIED`
- **사용자가 메인 트리에서 에디터를 직접 연다.** UnityMCP 가 안 붙으면 Start Session 을 요청한다

## 0. 브레인 채택

- [x] **채택 (2026-10-07).** S3 판정 **통과**(`Reviews/2026-10-07_S3_SuspectHide.md`, PR #348). **head `a5b2fdd`**. 배치모드 `error CS` 0, diff 추가만, 흐름·공개 API·UNITY-239 필드 그대로, 명세 2장 7줄 모두 코드로 보장
- S3 기록 3건(결함 아님): 구역 전환으로 루트가 꺼지면 코루틴이 멈춤(기존 성질), 실행 중 `hideWhileIdle` 을 바꾸면 바로 반영 안 됨, Play 중 초상화 촬영 주의

## 1. 미리보기에서 정해진 것 (2026-10-07)

- 혼자 확인 7개 중 6개 통과, 1개(쉬는 시간·2라운드·지목)는 실서버 질문 소진이 필요해 생략 — 같은 퇴장 경로를 쓴다
- 사용자: 들어설 때 "안 보여", 나타나는 순간 "어색하지 않아 괜찮음" → 명세 ⚠1 은 지금 동작 그대로
- 재작업 요청 없음

## 편집 허용 파일

- `Assets/Main/Main_Scene.unity` — **새 인스펙터 필드(`hideWhileIdle`) 직렬화 줄만**, 에디터가 저장하면서 생기는 경우에 한한다. 생기지 않으면 씬 PR 은 없다
- `Docs/Reviews/2026-10-07_Integration_SuspectHide.md` (보고서 — docs PR)

`.cs`·팀원 폴더·`Server/` 는 바꾸지 않는다.

## 2. 순서

1. `[통합]` 선언 → 메인 트리 `main`·깨끗 확인(`Packages/*` MCP 줄 제외) → `git pull --ff-only origin main` → 보드 `INTEGRATION_READY`
2. `gh pr view 345 --json headRefOid` 가 0장 해시인지, `git diff --stat origin/main...origin/feat/unity-241-suspect-hide` 가 `Assets/Jeong/Scripts/SuspectEntrance.cs` + `Docs/Reviews/` 뿐인지
3. **머지 전에** 끝난 칩 세션(UNITY-241 S2·S3) 보관을 브레인에 요청하고 회신을 받는다
4. 채팅에 보고 → **사용자 "머지" 승인 뒤** `gh pr merge 345 --merge --admin`. `--delete-branch` 는 `git worktree list` 로 그 브랜치를 잡은 워크트리가 없을 때만(G-wt)
5. `git pull --ff-only` → 3장 Play → (씬 직렬화 줄이 생겼으면) 통합 브랜치 `feat/unity-241-scene` 커밋·PR(**사용자 직접 머지**) → 보드 `INTEGRATED` → 보고서

## 3. Play 확인

미리보기와 같은 항목을 **머지된 main 에서** 한 번 더 짧게 본다.

| # | 확인 | 기대 |
|---|---|---|
| 1 | 들어설 때 | 복도에 용의자 안 보임 |
| 2 | 용의자 한 명 선택 → 착석 → 돌려보내기 | 나타나 앉고, 퇴장 끝에 사라짐 |
| 3 | 콘솔 | 에러 0 |
| 4 | 끝난 뒤 `git status` | `Assets/Sleepyeon/Prefab/` 없음 |

## 4. 보고서

`Docs/Reviews/2026-10-07_Integration_SuspectHide.md` — 머지 해시, 씬 PR 유무, 3장 표.
`## 문서 영향`: `202_interrogation.md` SuspectEntrance 에 `hideWhileIdle`(기본 true, 렌더러만, 퇴장 끝에 숨김), `Specs/Suspect_Hide_While_Idle.md` ⚠1 해소(지금 동작 유지), `SUMMARY.md` 한 줄.

## 5. 정리

- 메인 트리를 `main` 으로 되돌려 두고 끝낸다
- 브레인에 결과 전송
