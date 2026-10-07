# S3 검증: 대기 중인 용의자를 부를 때만 보이게 (UNITY-241)

- 작성: `[S3]` 세션, 2026-10-07
- 대상: PR #345, 브랜치 `feat/unity-241-suspect-hide`, head **`a5b2fdd`** (원격 head 와 일치 확인)
- 기준 명세: origin/main `Docs/Specs/Suspect_Hide_While_Idle.md`
- S2 보고서: 같은 브랜치 `Docs/Reviews/2026-10-07_S2_SuspectHide.md`
- **판정: 통과 (VERIFIED)** — 결함 0건, 기록 사항 3건(아래 5장)

## 1. 컴파일

| 항목 | 결과 |
|---|---|
| 방법 | 이 워크트리를 `a5b2fdd` 로 detach 한 뒤 `Unity.exe 2022.3.62f3 -batchmode -quit -nographics`, `Wait-Process` 로 종료까지 대기 |
| 종료 코드 | 0 (`Exiting batchmode successfully now!`) |
| `error CS` | **0** |
| 비고 | `Assembly-CSharp.dll` Csc 단계 성공, `Tundra build success` |

## 2. diff 범위와 흐름 회귀

`git diff --stat origin/main...a5b2fdd`:

```
 Assets/Jeong/Scripts/SuspectEntrance.cs   | 48 ++++++++++++++++
 Docs/Reviews/2026-10-07_S2_SuspectHide.md | 91 +++++++++++++++++++++++++++++++
 2 files changed, 139 insertions(+)
```

- **추가만**이다(삭제 0줄). 범위는 `SuspectEntrance.cs` + `Docs/Reviews/` 뿐 — 명세 범위 안
- 브랜치 기준(merge-base `58a749c`)이 현재 origin/main(`395813e`)보다 뒤지만, 그 사이 `Assets/` 변경은 없다(`git diff 395813e a5b2fdd --stat -- Assets/` 가 이 파일 48줄 추가뿐)
- `isArrived`·`isMoving` 대입 줄, `SetSuspectArrived(true)` 호출(`NotifyArrivedAfterSittingIdle`), `Inter_Manager` 는 **바뀌지 않았다** — 추가된 줄은 모두 새 필드·새 메서드·`SetIdleHidden` 호출 3곳이다

## 3. 공개 API·필드

| 대상 | 결과 |
|---|---|
| `TriggerWalkToChair()`(한지호 `SuspectManager` 가 호출)·`TriggerLeaveChair()`·`IsSeated`·`IsMoving`·`SuspectId`·`SetUpperBodyLayerWeight` | 시그니처·이름 불변 |
| 기존 public 필드 | 불변 |
| UNITY-239 필드(`alignToChairRotation`·`seatTurnSpeed`·`seatSnapDuration`·`useChairHeight`, 31–39행) | 그대로 있고 새 코드와 충돌 없음 |
| 새 public 필드 | `hideWhileIdle`(기본 true) — 명세 3장대로 |

**S2 보고서 정정**: S2 보고서 27행의 "UNITY-239 의 새 필드는 이 브랜치 기준 `SuspectEntrance.cs` 에 없다" 는 **오보**다. origin/main 의 `SuspectEntrance.cs` 33·35행 등에 있고 `a5b2fdd` 에도 그대로 있다. 결함으로 치지 않는다(브레인 확인 사항).

## 4. 명세 2장 표 — 코드 대응

| 때 | 기대 | 코드 | 판정 |
|---|---|---|---|
| 게임 시작·심문실 진입·대기 | 안 보인다 | `Start()` 101–105행: `!isArrived && !isMoving` 이면 `SetIdleHidden(true)`. 심문실 루트가 처음에 꺼져 있으면(GameFlowManager `roots`) 처음 켜질 때 `Start` 가 돌아 숨긴다 | ✅ |
| `TriggerWalkToChair` 로 걷기 시작 | 그 순간부터 보인다 | 164행 `SetIdleHidden(false)` — 두 거절 가드(149·155행) **뒤**, `StartCoroutine` 바로 앞 | ✅ |
| 거절 경로(이미 이동·도착, 의자 미지정) | 표시를 바꾸지 않는다 | 152·158행에서 `return` — `SetIdleHidden` 앞이라 손대지 않음 | ✅ |
| 착석·채팅 중 | 보인다 | 걷기 루틴·착석 경로에 숨김 호출 없음 | ✅ |
| 퇴장 중(돌아가는 동안) | 보인다 | `TriggerLeaveChair`·`LeaveChairRoutine` 이동 구간에 숨김 호출 없음 | ✅ |
| 퇴장 끝(스냅 뒤) | 안 보인다 | 412–419행 스냅·상태 초기화 직후 422행 `SetIdleHidden(true)` — **숨김 호출은 이곳 하나뿐**(퇴장 끝에서만) | ✅ |
| 입장 중 취소 | 돌아가는 동안 보이고 끝나면 안 보인다 | `wasWalking` 경로도 같은 `LeaveChairRoutine` 으로 가서 422행에서 숨김. 앉지도 걷지도 않은 퇴장 요청(205행)·중복 퇴장(196행)은 `return` 이라 바꾸지 않음 | ✅ |

추가 확인:

- **원래 꺼진 렌더러를 켜지 않는다**: `CacheRenderers` 가 첫 호출 때 렌더러별 `enabled` 를 기억하고(116행), `SetIdleHidden` 은 원래 꺼져 있던 것을 건너뛴다(132행) ✅
- **`SetActive` 를 쓰지 않는다**: 새 코드는 `Renderer.enabled` 만 바꾼다. 콜라이더 손대지 않음 ✅
- **런타임 파괴(null)**: 132행 `renderer == null` 은 Unity 의 파괴 검사(`==` 오버로드)라 파괴된 렌더러를 건너뛴다 ✅
- **런타임 추가**: 캐시 뒤 추가된 렌더러는 관리하지 않는다(늘 보인다). 지금 용의자 프리팹에 렌더러를 런타임에 붙이는 코드는 없다(4-5 grep) — 기록만
- **`Start` 전에 `TriggerWalkToChair` 가 불리는 경우**: `StartCoroutine` 이 첫 구간을 즉시 돌려 `isMoving=true` 가 되므로 뒤이은 `Start` 는 숨기지 않는다 ✅
- **`hideWhileIdle=false`**: 첫 줄에서 돌아가 캐시도 만들지 않는다 — 지금처럼 늘 보인다 ✅
- **재시작**: `GameRestart` 는 성공 시 `SceneManager.LoadScene` 으로 씬을 다시 불러(236–245행) 새 인스턴스의 `Start` 가 다시 숨긴다. `ResetVisibility` 를 더하지 않은 것은 브레인 채택 사항이다 ✅

## 4-5. 다른 곳의 용의자 렌더러·오브젝트 토글 (`Assets/` 전체 grep, 읽기만)

`\.enabled\s*=|SetActive\(` 와 `SuspectEntrance|Renderer` 로 `Assets/**/*.cs` 를 찾았다.

| 위치 | 하는 일 | 겹침 |
|---|---|---|
| `Assets/Jeong/Editor/SuspectPortraitCapture.cs` 260–291행 | 촬영 중 다른 용의자 렌더러를 끄고 `finally` 에서 끈 것만 되돌림 | 런타임과 겹치지 않음. Play 중 촬영 주의는 기록만(브레인 채택) |
| `Assets/Jiho/Scripts/SuspectManager.cs` 145·157·203행 | 선택 UI 슬롯·캔버스 `SetActive` | 용의자 모델 아님 — 겹침 없음 |
| `Assets/Jeong/Scripts/Inter_Manager.cs` | UI 패널·트리거·플레이어 컨트롤러 토글. 용의자는 `FindObjectsOfType<SuspectEntrance>()`(600행)로만 찾음 | 겹침 없음. `SetActive` 를 쓰지 않으므로 이 탐색이 계속 5명을 찾는다 |
| `Assets/Jeong/Scripts/GameFlowManager.cs` 195·257행 | 구역 `roots` 통째로 `SetActive` | 렌더러가 아니라 상위 오브젝트 — 겹침 없음(5장 기록 1) |
| `Assets/Jeong/Scripts/FieldInteractable.cs` | 현장 증거 윤곽선 `MeshRenderer` 생성 | 용의자와 무관 |
| 팀원 폴더(`Jiho`·`Sleepyeon`·`Yeonju`) 그 밖 | UI·문·오프닝 토글 | 용의자 렌더러 없음 |

## 5. 기록 사항 (결함 아님)

1. **구역 전환으로 루트가 꺼지면 코루틴이 멈춘다.** `GameFlowManager` 가 심문실 루트를 걷기·퇴장 중에 끄면 코루틴이 멈춰 `isMoving` 이 남는다 — 이 PR 이전부터 있던 성질이고, 표시도 상태와 같이 "보인다" 로 남아 어긋나지 않는다. 지금 흐름은 심문 중 구역을 바꾸지 않는다
2. **런타임 `hideWhileIdle` 토글**: 숨긴 상태에서 true→false 로 바꾸면 다시 켜지지 않는다(즉시 반영 아님). 인스펙터 설정값이라 실사용 영향 없음
3. **`SuspectPortraitCapture` Play 중 촬영**: 대기 중 용의자는 렌더러가 꺼져 있어 빈 그림이 나올 수 있다 — 브레인 채택대로 기록만

## 6. 미리보기

2026-10-07 미리보기 통과(브레인 전달): 들어설 때 안 보임, 5명 선택 시 보이고 퇴장 끝에 숨김, 입장 중 ESC, 씬 재로드 뒤 숨김, 사용자 "안 보여·어색하지 않아". 이 검증은 그것을 다시 하지 않고 코드로만 봤다.

## 7. 결론

명세 2장 표 7줄 모두 코드로 보장되고, 흐름(`isArrived`·`isMoving`·`SetSuspectArrived`)·공개 API·UNITY-239 필드가 그대로이며, 범위는 명세 안이다. **통과 — UNITY-241 VERIFIED.** 통합은 `a5b2fdd` 를 머지한다.
