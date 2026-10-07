# 통합 지시: 착석·입장 움직임 보강 (UNITY-239)

- 대상 브랜치: **`feat/unity-239-seating`** (PR **#323**). head 는 **S3 판정 해시**를 따른다(미리보기 재작업 뒤 바뀐다 — 0장에 적는다)
- 작성: `[브레인]` 세션, 2026-10-07
- 명세: `Docs/Specs/Interrogation_Seating.md`. 미리보기 결과는 이 지시서 1장에 옮겨 두었다
- Jira **UNITY-239**. 작업 보드: 착수 `set UNITY-239 INTEGRATION_READY --role integration`, 머지 뒤 `set UNITY-239 INTEGRATED --role integration`
- 성격: **코드 PR 머지 + 에디터 값 수정 2건.** **메인 트리로 `cd` 해서 작업한다**
- 착수 조건: 보드 `UNITY-239 VERIFIED` **그리고** 메인 트리를 쓰는 다른 통합(국과수 UNITY-230)이 끝나 `main` 으로 돌아와 있을 것
- **사용자가 메인 트리에서 에디터를 직접 연다.** UnityMCP 가 안 붙으면 Start Session 을 요청한다

## 0. 브레인 채택

- [x] **채택 (2026-10-07).** S3 판정 **통과**(`Reviews/2026-10-07_S3_Seating.md`, PR #330). **head `2b5e9c4`** — 미리보기 값 재작업(approachSpeed 1.5·approachMinDuration 0.8) 포함. 배치모드 `error CS` 0, 흐름(플래그·UIFocus·이벤트·SetSuspectArrived 순서) origin/main 과 동일, 공개 API 불변, 명세 항목·경계 전부 일치
- S3 참고 2건(수정 요구 아님): 기립은 `approachPoint` 의 위치(Y 포함)·회전(X·Z 포함)으로 돌아간다 → UNITY-238 명세 6장에 반영했다

## 1. 미리보기에서 정해진 것 (2026-10-07, `[통합] 착석·입장 움직임 미리보기`)

| 항목 | 결과 | 어디에 반영 |
|---|---|---|
| 의자까지 가는 속도 | 사용자 "처음 시퀀스가 너무 빠르다" → `approachSpeed` **1.5**, `approachMinDuration` **0.8** | S2 재작업(코드 기본값) — PR #323 에 들어 있다 |
| 돌아앉는 속도 `seatTurnSpeed` 180 | 지적 없음 | 유지 |
| 앉는 방향 | `SittingPivot` 월드 Y 0°, 옛 고정값 3° → 3° 달라졌으나 눈으로 차이 없음, 지적 없음 | `alignToChairRotation = true` 유지 |
| **용의자가 의자 가운데에 안 앉는다** | 원인은 기준점: 의자 렌더러 중심 x **−47.849**, `SittingPivot` x **−47.714** → 13.5 cm 어긋남. Play 중 −47.849 로 옮겨 보여 주니 사용자 "괜찮다" | **이 통합에서 프리팹 값 수정**(2-1) |
| **Play 시작 위치** | 심문실 플레이어가 서브룸 (−28.80, 0.49, −16.13)에서 시작해 그 방 문을 못 지나간다(사용자 실측) | **이 통합에서 씬 값 수정**(2-2) |
| 기립 뒤 의자·책상 사이 끼임 | (−47.85, −19.43)에서 `Player_Chair` BoxCollider 와 `Desk` MeshCollider 사이. **main 에서도 같다** — 이번 변경과 무관 | UNITY-238 제작에서 배치로 푼다(그 명세 6장 합격 조건에 넣었다). 여기서는 하지 않는다 |
| 쉬는 시간 화면 "일어나기"·"처음부터 다시" 버튼 겹침 | 원래 있던 것 | UNITY-230 통합이 같은 화면을 만지고 있어 그쪽에 맡겼다 |

## 편집 허용 파일

- `Assets/Jeong/Prefabs/InterragationRoom.prefab` — **에디터로만**, 2-1 의 `SittingPivot` 위치 한 값
- `Assets/Main/Main_Scene.unity` — **에디터로만**, 2-2 의 `Player (Interrogation)` 시작 위치. 그리고 머지된 코드의 새 인스펙터 필드가 씬에 직렬화되며 생기는 줄(값은 코드 기본값 그대로)
- `Docs/Reviews/2026-10-07_Integration_Seating.md` (보고서 — docs PR)

`.cs`·팀원 폴더·`Server/` 는 바꾸지 않는다.

## 2. 값 수정 두 건

### 2-1. `SittingPivot` 를 의자 가운데로

- `InterragationRoom.prefab` 을 프리팹 모드로 열어 `INTERACTION/Suspect_Chair/SittingPivot` 의 위치를 옮긴다. 목표: Main_Scene 인스턴스 기준 **월드 x = 의자 렌더러 bounds 중심 x**(미리보기 실측 −47.849). 프리팹 로컬 값으로 환산해서 넣는다(인스턴스 루트 위치·회전·스케일을 거쳐). z·y·회전은 그대로
- **씬 인스턴스에 `SittingPivot` 위치 오버라이드가 있는지 먼저 본다.** 있으면 그게 이기므로, 오버라이드를 지우고 프리팹 값으로 맞춘다
- 확인: 용의자 둘 이상을 앉혀 골반이 의자 가운데에 오는지(스크린샷)

### 2-2. 심문실 플레이어 시작 위치

- `Player (Interrogation)` 을 **심문실 안**, 트리거(`InterrogationTrigger`)와 문 사이 바닥으로 옮긴다. 플레이어 의자 쪽을 바라보게 한다
- 먼저 `GameFlowManager` 가 심문실 구역으로 들어갈 때 플레이어 위치를 따로 정하는지 에디터로 확인한다. 정한다면 그 값이 실제 게임 흐름의 시작점이고, 씬 배치는 에디터에서 바로 Play 할 때만 쓰인다 — 어느 쪽인지 보고서에 적는다
- 확인: Play → 심문실 구역에서 바로 걸어 트리거까지 갈 수 있다. 막힌 곳이 없다

## 3. 순서

1. `[통합]` 선언 → 메인 트리 `main`·깨끗 확인(`Packages/*` MCP 줄 제외) → `git pull --ff-only origin main` → 보드 `INTEGRATION_READY`
2. `gh pr view 323 --json headRefOid` 가 0장 해시인지, `git diff --stat origin/main...origin/feat/unity-239-seating` 가 `Assets/Jeong/Scripts/` 세 파일 + `Docs/Reviews/` 뿐인지 확인
3. 결과를 채팅에 보고 → **사용자 "머지" 승인 뒤** `gh pr merge 323 --merge --admin`. **`--delete-branch` 는 S2 워크트리가 브랜치를 잡고 있으면 쓰지 않는다**(`git worktree list` 로 확인, 훅 G-wt). 원격 브랜치는 S2 세션 보관 뒤 삭제
4. `git pull --ff-only` → 통합 브랜치 `feat/unity-239-scene` → 2장 → 4장 Play → 커밋 → PR(**`Assets/Main` 포함이라 사용자가 직접 머지**)
5. 보고서·정리

## 4. Play 확인 (명세 6장 + 2장)

| # | 확인 | 기대 |
|---|---|---|
| 1 | 의자까지 걸어가 앉기 | 미리보기에서 고른 속도(1.5)로, 몸을 돌리며 |
| 2 | 용의자 5명 입장 | 꺾임 없이 의자 **가운데에** 앉는다 |
| 3 | 채팅창 열리는 시점 | 앉기 애니메이션이 끝난 뒤 |
| 4 | 일어나기 → 다른 구역에서 걷기 | 눈높이 처음과 같음, 걸을 수 있다 |
| 5 | 입장 중 ESC·자동 돌려보내기·쉬는 시간 | 미리보기와 같다 |
| 6 | Play 시작 위치(2-2) | 심문실 안, 트리거까지 걸어갈 수 있다 |
| 7 | 콘솔 | 에러 0(운영 서버 500 이 남아 있으면 그 줄은 따로 적는다) |
| 8 | 끝난 뒤 `git status` | `Assets/Sleepyeon/Prefab/` 이 없다 |

## 5. 보고서

`Docs/Reviews/2026-10-07_Integration_Seating.md` — 머지 해시, 2-1 전/후 값(로컬·월드)과 씬 오버라이드 유무, 2-2 전/후 위치와 `GameFlowManager` 의 시작점 처리 방식, 4장 표.
`## 문서 영향`: `202_interrogation.md`(SuspectEntrance 새 필드 `alignToChairRotation`·`useChairHeight`·`seatTurnSpeed`·`seatSnapDuration`, 착석 완료 시점, Inter_Manager `approachSpeed`·`approachMinDuration`, `PlayerController.GetCameraHeight`), `Specs/Interrogation_Seating.md` ⚠1·⚠2 해소.

## 6. 정리

- 끝난 칩 세션(UNITY-239 S2·S3, 미리보기 통합)의 보관은 **머지 전에** 브레인에 요청한다
- 워크트리는 지우기 직전에 브랜치·열린 세션·커밋 안 된 파일을 다시 확인한다. 걸리면 지우지 않고 보고
- 메인 트리를 `main` 으로 되돌려 두고 끝낸다 — 다음은 심문실 시안 촬영
- 브레인에 결과 전송
