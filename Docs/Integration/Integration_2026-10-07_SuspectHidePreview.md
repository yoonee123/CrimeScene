# 통합 지시: 대기 용의자 숨김 미리보기 (UNITY-241)

- 대상 브랜치: **`feat/unity-241-suspect-hide`** (PR **#345**, head **`a5b2fdd`**) — **머지하지 않는다.** 미리보기다(홈 규약 4장 B)
- 작성: `[브레인]` 세션, 2026-10-07
- 명세: `Docs/Specs/Suspect_Hide_While_Idle.md` (**5장 표가 확인 목록**). S2 보고서: 같은 브랜치 `Docs/Reviews/2026-10-07_S2_SuspectHide.md`
- Jira **UNITY-241**. 작업 보드: **전이 없음**(IMPLEMENTED 그대로). 이 뒤에 S3 가 돈다
- 성격: **에디터 Play 확인 + 사용자 시연.** 아무것도 커밋하지 않는다. **메인 트리로 `cd` 해서 작업한다**
- **사용자가 메인 트리에서 에디터를 직접 연다.** UnityMCP 가 안 붙으면 Start Session 을 요청한다

## 0. 브레인 채택 — S2 판단

- 재시작은 씬 재로드라 `Start` 가 다시 숨긴다 → `ResetVisibility` 를 더하지 않음: **채택**
- 렌더러 캐시를 처음 쓸 때 만든다: **채택**
- `SuspectPortraitCapture` 를 Play 중에 돌리면 대기 용의자가 숨겨져 빈 그림이 될 수 있다(에디트 모드는 무관): **기록만** — 초상화 촬영은 에디트 모드에서 한다
- S2 가 "UNITY-239 새 필드가 기준에 없다" 고 적었으나 **오보다** — `origin/main` 의 `SuspectEntrance.cs` 에 `alignToChairRotation`·`seatTurnSpeed` 가 있고 이 브랜치도 그 위다

## 편집 허용 파일

- **없음.** 인스펙터 값을 Play 중에 만져 보는 것은 되지만 저장하지 않는다. 보고는 브레인에 메시지로

## 1. 순서

1. `[통합]` 선언 → 메인 트리 `main`·깨끗 확인(`Packages/*` MCP 줄 제외) → `git fetch` → `git switch --detach origin/feat/unity-241-suspect-hide`(S2 워크트리가 브랜치를 잡고 있다)
2. 에디터 컴파일 → 콘솔 에러 0
3. 2장 혼자 확인 → 3장 사용자 시연
4. `git switch main` → `git status` 깨끗 확인(`Assets/Main/`·`Assets/Jeong/Prefabs/`·`Assets/Sleepyeon/Prefab/` 이 뜨지 않는지. 뜨면 되돌리지 말고 보고)
5. 브레인에 보고(4장)

## 2. 혼자 확인 (명세 5장)

키 입력 자동화가 안 되면 `Inter_Manager.StartInterrogation()`·`SuspectEntrance.TriggerWalkToChair()`·`RequestDismiss()` 등을 직접 부르고 그렇게 했다고 적는다. 실서버 채팅은 꼭 필요할 때만, `/use` 는 부르지 않는다.

| # | 확인 | 기대 |
|---|---|---|
| 1 | 심문실 시작 위치 시점(들어설 때) | 문 구멍 너머 복도에 용의자 **안 보임**(UNITY-238 보고서의 `play_enter.png` 와 같은 시점으로 비교 스크린샷) |
| 2 | 5명 각각 선택 | 복도에서 나타나 걸어 들어와 앉는다 |
| 3 | 돌려보내기·자동 돌려보내기 | 복도로 걸어 나가 시작 위치에서 사라진다 |
| 4 | 입장 중 ESC(취소) | 돌아가서 사라진다 |
| 5 | "처음부터 다시" 뒤 | 다시 아무도 안 보인다 |
| 6 | 쉬는 시간·2라운드·지목 | 그대로(실서버 질문 소진이 필요하면 생략하고 생략했다고 적는다) |
| 7 | 콘솔 | 에러 0 |

스크린샷은 `Temp/Shots/SuspectHidePreview/`.

## 3. 사용자 시연 — "이것만 봐 주세요"

1. **들어설 때 복도에 아무도 안 보이는지**
2. **용의자가 나타나는 순간이 어색하지 않은지**(복도에서 갑자기 생기는 것 — 명세 ⚠1)

조정 요청은 저장하지 않고 적어서 브레인에 한 번에 넘긴다.

## 4. 보고 (브레인에 메시지)

2장 표 결과, 3장 사용자 답, 그 밖의 요청(모아서), 메인 트리가 `main` 으로 돌아와 깨끗한지.

## 5. 하지 않는 것

- PR #345 머지, 작업 보드 전이, 코드·씬 수정, 값 저장
