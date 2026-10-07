# 통합 보고: 착석·입장 움직임 보강 (UNITY-239)

- 작성: `[통합]` 세션, 2026-10-07
- 입력: `Docs/Integration/Integration_2026-10-07_Seating.md`, 명세 `Docs/Specs/Interrogation_Seating.md`
- 작업 보드: `UNITY-239` INTEGRATION_READY → **INTEGRATED**

## 1. 결과

| 항목 | 값 |
|---|---|
| 코드 PR | #323 head `2b5e9c4` (0장 해시와 같음) → **머지 `c7cc13f`**, 사용자 채팅 승인, `--merge --delete-branch --admin` |
| 코드 PR 범위 | `Assets/Jeong/Scripts/` `Inter_Manager.cs`·`PlayerController.cs`·`SuspectEntrance.cs` + `Docs/Reviews/2026-10-07_S2_Seating.md` |
| 씬 PR | **#335** `feat/unity-239-scene` — `InterragationRoom.prefab`·`Main_Scene.unity` 두 파일. `Assets/Main` 포함이라 **사용자 머지 대기** |
| 세션 보관 | 브레인 회신: S2·S3 보관 완료(S3 는 잡음 파일 2개를 사용자 승인으로 되돌린 뒤) |

진행 순서: 씬 작업 브랜치를 PR #323 head 위에 만들어 값 수정·Play 확인 → 보관 요청 → #323 머지 → 씬 브랜치에 `origin/main` 병합 → 씬 PR. 처음 만든 씬 브랜치는 국과수 씬 연결(#332)이 없는 옛 씬이어서(국과수 필드가 `{fileID: 0}` 로 직렬화됨) 변경을 버리고 `origin/main` 을 합친 뒤 다시 넣었다.

## 2. 값 수정

### 2-1. `SittingPivot`

| | 로컬 | 월드 |
|---|---|---|
| 전 | (0.0500, 0, 0.4153) | (−47.714, 0.396, −24.949) |
| 후 | (0.0000, 0, 0.4153) | (−47.849, 0.396, −24.949) |

- 목표: 의자(`Suspect_Chair`) 렌더러 bounds 중심 x −47.849. 부모 `Suspect_Chair` 는 월드 x −47.849·회전 0·스케일 2.7 이라 로컬 x 0 이 곧 목표다
- **씬 인스턴스의 `SittingPivot` 오버라이드: 없음**
- 프리팹 재저장 때 `Inter_Trigger` 의 기존 필드 `player: {fileID: 0}` 가 한 줄 직렬화됐다(이번 PR 과 무관, 기본값)

### 2-2. `Player (Interrogation)` 시작 위치

| | 위치 | 회전 Y |
|---|---|---|
| 전 | (−28.80, 0.00, −16.13) — 서브룸 | 210.7 |
| 후 | (−41.50, 0.41, −18.50) — 심문실 안, 트리거(−47.85, −19.15)와 문(x −37.3) 사이 | 270 (플레이어 의자 쪽) |

- 바닥 `Plane001` y 0.41. 후보 지점의 캡슐 겹침 검사로 막는 것 없음 확인
- **`GameFlowManager` 는 구역 진입 때 플레이어 위치를 정하지 않는다** — 구역의 `roots`·`player` 를 `SetActive` 로 켜고 끌 뿐이다(`GameFlowManager.cs` 195·202·237행). 따라서 씬 배치값이 실제 게임 흐름의 시작점이다. 같은 구역으로 다시 들어오면 마지막 위치가 유지된다

## 3. Play 확인 (지시서 4장)

에디터 Play(Main_Scene), `EditorApplication.update` 로 진행을 자동화해 측정했다.

| # | 확인 | 결과 |
|---|---|---|
| 1 | 의자까지 걸어가 앉기 | 통과 — 착석까지 2.72 s, 카메라 4.00 → 3.50 |
| 2 | 용의자 5명 입장, 가운데 착석 | 통과 — 아래 표. 루트 x −47.849·rotY 0.0, 골반 x −47.839~−47.840(의자 중심과 약 1 cm) |
| 3 | 채팅창 열리는 시점 | 통과 — 5명 모두 창이 열릴 때 `IsInSittingIdle() = true` |
| 4 | 일어나기 → 걷기 | 통과 — 기립 2.76 s, 카메라 4.00(처음과 같음), CharacterController 켜짐, 심문실 안에서 6 m 이동. 다른 구역 전환 뒤 이동은 하지 않았다 |
| 5 | 돌려보내기 | 통과 — 5명 모두 `RequestDismiss`(돌려보내기 버튼·ESC 와 같은 경로)로 퇴장(약 8.4 s). ESC 키 입력·자동 돌려보내기·쉬는 시간은 따로 실행하지 않았다(코드 흐름은 S3 가 origin/main 과 같다고 판정) |
| 6 | Play 시작 위치 | 통과 — (−41.50, 0.49, −18.50)에서 시작, 트리거까지 막힘 없이 걸어가 `playerInside = true` |
| 7 | 콘솔 | 에러 0. 경고 "착석한 용의자와 채팅 대상이 다릅니다" 4건은 테스트가 선택 버튼(SuspectManager)을 거치지 않고 바로 입장시켜 생긴 것 |
| 8 | `git status` | `Assets/Sleepyeon/Prefab/` 변경 없음 |

| 용의자 | 착석까지 | 골반 위치 |
|---|---|---|
| beautiful | 7.63 s | (−47.839, 2.087, −25.287) |
| director | 7.63 s | (−47.840, 1.869, −25.272) |
| reporter | 7.63 s | (−47.840, 1.980, −25.195) |
| screening | 7.72 s | (−47.839, 1.884, −25.254) |
| swan | 7.70 s | (−47.839, 2.067, −25.234) |

스크린샷: 메인 트리 `Temp/Shots/seating_reporter_seated.png` (왼쪽 선택 창은 테스트가 선택 버튼을 거치지 않아 남은 것).

테스트 중 운영 서버에 심문 세션이 몇 번 열렸다(용의자 `beautiful`).

## 4. 남은 것

- 씬 PR #335 사용자 머지
- 기립 뒤 의자·책상 사이 끼임은 지시서대로 UNITY-238 에서 다룬다

## 문서 영향

- `Docs/202_interrogation.md`: `SuspectEntrance` 새 필드 `alignToChairRotation`(기본 true, 의자 방향으로 앉음)·`useChairHeight`(기본 false)·`seatTurnSpeed`(180°/s)·`seatSnapDuration`(0.15 s). 착석 완료 알림은 앉기 애니메이션이 Sitting Idle 에 들어간 뒤 보낸다. `Inter_Manager` `approachSpeed` 1.5·`approachMinDuration` 0.8, 연출 동안 CharacterController 를 끄고 기립 때 켠다. `PlayerController.GetCameraHeight()` 추가. 용의자 착석 기준점 `SittingPivot` 은 의자 가운데(프리팹 로컬 x 0)
- `Docs/202_interrogation.md`(또는 `201_common.md` 통합 씬 구성): 심문실 플레이어 시작 위치는 심문실 안 (−41.50, 0.41, −18.50), `GameFlowManager` 는 위치를 정하지 않는다
- `Docs/Specs/Interrogation_Seating.md`: ⚠1·⚠2 해소(미리보기 확정값 approachSpeed 1.5·approachMinDuration 0.8 반영)

## 5. 정리

- PR #323 원격 브랜치 `feat/unity-239-seating`: 머지 때 삭제됨
- 메인 트리: `main` `c7cc13f` 로 복귀(`Packages/*` MCP 줄만 남음, 커밋하지 않음)
- 로컬 브랜치 `feat/unity-239-scene` 은 씬 PR #335 머지 뒤 정리
- 워크트리 `affectionate-hopper-a6be8c`(S2)·`gifted-davinci-8879c7`(S3): 지우기 직전 재확인(detached HEAD, 열린 세션 없음, 커밋 안 된 파일 0) 뒤 `git worktree remove` — 폴더까지 삭제됨
- 이 통합 세션의 워크트리 `dreamy-montalcini-984d8d` 와 브랜치 `claude/determined-sinoussi-445053` 는 이 라운드에서 지울 수 없다 — 다음 라운드 정리 목록
