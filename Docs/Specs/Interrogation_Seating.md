---
task: UNITY-239
role: S2
---
# 명세: 심문실 착석·입장 움직임 보강

- 작성: `[브레인]` 세션, 2026-10-07. **상태: 확정**(⚠ 항목은 제안값). 근거: 같은 날 브레인 코드 읽기와 사용자 승인
- Jira **UNITY-239**. **후행: UNITY-238**(심문실 겉모습 교체, `Interrogation_Room_Seo.md`) 2단계 제작보다 먼저 들어가야 한다 — 방 모양이 바뀌면 아래 S1·S3 가 바로 드러난다
- 담당: 정서윤. 범위: **`Assets/Jeong/Scripts/SuspectEntrance.cs`·`Inter_Manager.cs`·`PlayerController.cs`** 셋. 씬·프리팹·팀원 폴더·서버는 바꾸지 않는다
- **화면이 바뀌는 작업이다** — IMPLEMENTED 뒤 S3 전에 통합이 미리보기로 먼저 띄운다(홈 규약 4장 B)

---

## 1. 왜 하나

심문 **흐름**(라운드제·돌려보내기·자동 돌려보내기·일어나기·쉬는 시간)은 2026-09 에 S3 를 여러 번 거쳐 단단하다. 그런데 **움직임**(걸어오고, 돌고, 앉는 것)은 5~7월 초기 코드 그대로다. 지금 방은 이 코드에 맞춰 손으로 각도(월드 3°)와 자리를 맞춰 둔 상태라 버티고 있을 뿐이고, UNITY-238 에서 방 모양을 새로 잡으면 어긋난다.

**흐름은 건드리지 않는다.** 상태 플래그(`isInterrogating`·`isPlayerSeated`·`isSuspectSeated`·`isEnding`·`isDismissing`), `UIFocus` 획득·해제, 이벤트, 공개 메서드의 의미는 그대로다.

## 2. 지금 동작과 고칠 곳

| # | 파일:줄 (origin/main `3042cf1`) | 지금 | 고친 뒤 |
|---|---|---|---|
| S1 | `SuspectEntrance.cs:214` | 앉기 직전 월드 Y 를 `YAxisFixAngle`(씬 값 3°)로 **스냅** | 의자 기준점(`targetChairTransform`)의 **Y 회전**으로 맞춘다 (3-1) |
| S2 | `SuspectEntrance.cs:205-211` | `Slerp(…, rotationSpeed*dt)` 를 1초만 → 다 못 돈다 | 일정 각속도로 **끝까지** 돈다 (3-1) |
| S3 | `SuspectEntrance.cs:184` | 0.1 이내면 멈추고 기준점에 맞추지 않는다 | 도착 후 기준점 XZ 로 짧게 맞춘다 (3-1) |
| S4 | `SuspectEntrance.cs:181` | 높이는 용의자 자신의 Y | 기본 그대로. **기준점 Y 를 쓰는 선택지**를 둔다 (3-2) |
| S6 | `SuspectEntrance.cs:217-228` | `isSitting` 을 켜는 순간 `SetSuspectArrived(true)` → 앉는 중에 채팅이 열린다 | 앉기 애니메이션이 끝난 뒤 알린다 (3-3) |
| S7 | `SuspectEntrance.cs:176` | `animator` null 이면 오류 | null 방어 |
| P1 | `Inter_Manager.cs:347-359` | 거리와 상관없이 1초, 몸을 안 돌린 채 미끄러진다 | 거리 비례 시간, 이동하며 몸을 돌린다 (4-1) |
| P2 | `Inter_Manager.cs:373`·`:380` | 숙임을 **20 하드코딩**으로 Lerp 한 뒤 `verticalRot` 로 스냅 | `verticalRot` 하나로 Lerp (4-2) |
| P4 | `Inter_Manager.cs:397`·`:700`, `PlayerController.cs:38` | 서 있는 높이를 인스펙터 `standingCameraHeight` 로 가정 → 실제와 다르면 튀고, 일어선 뒤 눈높이가 바뀐 채 남는다 | 실제 높이를 기억했다가 되돌린다 (4-3) |
| P6 | `Inter_Manager.cs:357`·`:394`·`:697` | `CharacterController` 가 켜진 채 `transform` 을 직접 옮긴다 | 연출 동안 끈다 (4-4) |

S5(직선 경로가 책상·벽을 뚫는 문제)와 P3(앉은 눈높이)·P5(앉아서 둘러보기)는 **이 작업 밖**이다 — S5 는 UNITY-238 의 배치로, P3 는 UNITY-238 시안 촬영의 비교로 정한다.

## 3. 용의자 — `SuspectEntrance.cs`

**공개 API 를 바꾸지 않는다.** `TriggerWalkToChair()`(한지호 `Assets/Jiho/Scripts/SuspectManager.cs:208` 가 부른다)·`TriggerLeaveChair()`·`IsSeated`·`IsMoving`·`SuspectId`·`SetUpperBodyLayerWeight` 와 기존 public 필드 이름(`targetChairTransform`·`moveSpeed`·`rotationSpeed`·`stopDistance`·`YAxisFixAngle` 등)은 그대로 둔다 — 씬에 직렬화된 값이 살아 있어야 한다.

### 3-1. 정렬 (S1·S2·S3)

새 인스펙터 필드:

| 필드 | 기본 | 뜻 |
|---|---|---|
| `alignToChairRotation` | `true` | 참이면 앉기 직전 방향 = `targetChairTransform` 의 **Y 회전**(X·Z 회전은 쓰지 않는다). 거짓이면 옛 동작(월드 `YAxisFixAngle`) |
| `seatTurnSpeed` | `180` (도/초) | 도착 뒤 의자 방향으로 도는 각속도 ⚠1 |
| `seatSnapDuration` | `0.15` (초) | 도착 뒤 기준점 XZ 로 맞추는 시간 ⚠1 |

순서:

1. 걷기 루프는 지금과 같다(XZ 이동, `stopDistance` 도착)
2. `isWalking=false` 뒤 **`seatSnapDuration` 동안 기준점 XZ 로 보간**한다(Y 는 3-2 규칙). 순간이동으로 튀지 않게 보간이다
3. **목표 Y 각도까지 `seatTurnSpeed` 로 `RotateTowards`** — 남은 각도가 0.5° 이하가 되면 정확히 맞춘다. 무한 대기를 막도록 최대 시간(예: 180° / 속도 + 0.5초)을 둔다
4. 목표 Y 각도: `alignToChairRotation` 이면 기준점의 Y, 아니면 `YAxisFixAngle`
5. 그다음 `isSitting=true`

**`YAxisFixAngle` 필드는 지우지 않는다**(토글을 끄면 쓴다). 툴팁에 "`alignToChairRotation` 이 거짓일 때만" 이라고 적는다.

**지금 방에서의 결과가 달라질 수 있다.** 기준점 `SittingPivot` 의 Y 회전이 3° 가 아니면 용의자가 앉는 방향이 바뀐다. 텍스트로 판단하지 않는다 — 통합 미리보기에서 보고(6장 #2), 어긋나면 **기준점 회전을 값으로 고치거나**(`Assets/Jeong/Prefabs/InterragationRoom.prefab`, 에디터) 토글을 끈다. 판단은 통합이 보고하고 브레인이 정한다.

### 3-2. 높이 (S4)

| 필드 | 기본 | 뜻 |
|---|---|---|
| `useChairHeight` | `false` | 참이면 2번 보간에서 Y 도 기준점 Y 로 맞춘다. 거짓이면 지금처럼 자기 Y 유지 |

기본값 `false` 라 지금 방은 그대로다. UNITY-238 제작에서 seo 의자 좌판 높이에 맞출 때 쓰는 손잡이다.

### 3-3. 착석 완료 시점 (S6)

- `SetSuspectArrived(true)` 를 **`isSitting=true` 직후가 아니라** 앉기 애니메이션이 `Sitting Idle` 에 들어간 뒤 부른다. 판정은 지금 `EnableUpperBodyLayerAfterSittingIdle` 과 같은 조건(전이 중 아님 + `sittingIdleStateName`)
- 최대 대기 **3초**(지금 상체 레이어 대기와 같은 값). 넘으면 경고 한 줄 남기고 알린다 — 애니메이터 구성이 달라도 심문이 막히지 않게
- 상체 레이어 1초 지연은 지금처럼 그 뒤에 따로 돈다
- **대기 도중 퇴장(`TriggerLeaveChair`)이 오면** 알리지 않는다. `isArrived` 는 지금처럼 걷기 끝에서 참이 된다(`Inter_Manager.IsSuspectPresent` 가 그 값을 쓴다 — 바꾸지 않는다)
- 그 대기 코루틴 핸들을 `TriggerLeaveChair` 가 멈춘다(지금 `upperBodyRoutine` 을 멈추는 것과 같은 자리)

### 3-4. null 방어 (S7)

`WalkToChairRoutine` 의 `animator` 사용을 퇴장 쪽처럼 null 검사로 감싼다. 없으면 애니메이션 없이 이동·회전·알림만 한다.

## 4. 플레이어 — `Inter_Manager.cs`·`PlayerController.cs`

**인스펙터 필드 이름을 바꾸지 않는다**(`standingCameraHeight`·`sittingCameraHeight`·`verticalRot` 는 씬 값 4·3.5·20 이 들어 있다).

### 4-1. 의자 앞까지 (P1)

| 필드 | 기본 | 뜻 |
|---|---|---|
| `approachSpeed` | `3` (m/s, 플레이어 `moveSpeed` 와 같은 값) ⚠1 | 의자 앞까지 이동 속도 |
| `approachMinDuration` | `0.3` (초) | 아주 가까울 때도 최소 이 시간 |

- 시간 = `max(거리 / approachSpeed, approachMinDuration)`. 거리는 **XZ** 기준
- 이동하는 동안 몸(Y 회전)을 **`approachPoint` 의 Y 회전 쪽으로 함께** 돌린다. 지금처럼 이동이 끝난 뒤 따로 1초 도는 단계는 없앤다 — 대신 숙임(4-2)만 이동과 같은 시간에 맞춘다
- 이동은 **XZ 만**. Y 는 플레이어의 현재 Y 를 유지한다(지금은 `approachPoint` Y 로 위아래로 미끄러질 수 있다). 착석(`seatPoint`)으로 가는 단계는 지금처럼 위치 전체를 보간한다
- 그 뒤 0.3초 멈춤 → 착석 0.8초 → 0.5초 대기는 그대로

### 4-2. 숙임 (P2)

- 하드코딩 `20f` 를 없애고 `verticalRot` 으로 보간한다. 끝에서 스냅할 차이가 없어진다
- 기립 쪽(숙임 → 0)은 지금 그대로

### 4-3. 카메라 높이 (P4)

- `PlayerController` 에 **읽기 메서드 `GetCameraHeight()`** 를 더한다(`currentDefaultCameraY` 를 돌려준다). 다른 동작은 바꾸지 않는다
- 착석 시작 때 `GetCameraHeight()` 를 기억한다 → 착석 보간은 **그 값 → `sittingCameraHeight`**, 기립 보간은 **`sittingCameraHeight` → 그 값**, 기립 끝 스냅도 그 값
- 기억한 값이 없으면(예외 경로) 지금처럼 `standingCameraHeight` 를 쓴다. 필드 툴팁에 "기억한 실제 높이가 없을 때의 대체값" 이라고 적는다
- 실제 높이와 `standingCameraHeight` 가 0.05 이상 다르면 착석 시작 때 **경고 한 줄**(씬 값 점검용)

### 4-4. CharacterController (P6)

- 착석 루틴 시작에서 `player` 의 `CharacterController` 를 끄고, **기립 루틴이 끝난 뒤** 켠다. 앉아 있는 동안은 꺼진 채다(조작 차단 중이라 `Move` 를 부르지 않는다)
- 착석 루틴 도중 비활성화(`OnDisable`)·종료로 끊기는 경로에서도 반드시 다시 켠다 — 꺼진 채 남으면 현장·사무실에서 못 걷는다. 켜는 자리를 한 곳(헬퍼)에 모은다
- `CharacterController` 가 없으면 아무것도 안 한다

## 5. 테스트

이 저장소의 `Assets/Jeong` 에는 EditMode 테스트 어셈블리가 없다. 새로 만들지 않는다(범위가 커진다). 대신:

1. 배치모드 컴파일 `error CS` 0 (`CLAUDE.md` 6절, 프로세스 종료까지 기다린다)
2. S2 보고서에 **바뀐 동작을 시나리오 표로** 적는다 — 통합 미리보기와 S3 가 그 표로 본다
3. 흐름 회귀 확인용으로 `Inter_Manager` 의 상태 플래그·`UIFocus`·이벤트 호출 위치가 바뀌지 않았음을 diff 로 보인다

## 6. 미리보기·통합 확인 (통합 세션 몫, S2 는 하지 않는다)

| # | 확인 | 기대 |
|---|---|---|
| 1 | 트리거 가장 먼 가장자리와 의자 바로 앞에서 각각 `[E]` | 속도가 같다. 옆걸음 없이 의자 쪽으로 돌며 간다 |
| 2 | 용의자 5명 각각 입장 | 마지막에 툭 꺾임 없이 의자 방향으로 앉는다. **지금 방에서 방향이 달라졌는지**(3-1) |
| 3 | 앉는 중 | 채팅창이 앉기 애니메이션이 끝난 뒤 열린다 |
| 4 | 같은 용의자를 두 번 불러 앉는 자리 비교 | 같은 자리 |
| 5 | 일어나기 → 눈높이 | 처음 들어왔을 때와 같다. 그 뒤 현장·사무실로 가서 걸을 수 있다 |
| 6 | 입장 중 돌려보내기(ESC)·자동 돌려보내기·쉬는 시간·2라운드 | 지금과 같다 |
| 7 | 콘솔 | 에러 0. 4-3 경고가 뜨면 값을 보고한다 |
| 8 | 끝난 뒤 `git status` | `Assets/Sleepyeon/Prefab/` 이 없다 |

## 7. 하지 않는 것

- 용의자 경로 찾기(NavMesh·경유점) — S5, UNITY-238 배치로 푼다
- 앉은 눈높이 값·앉아서 둘러보기 — P3·P5, UNITY-238 시안 비교 뒤
- 걷기 애니메이션 보폭과 `moveSpeed` 맞추기(발 미끄러짐) — 값 조정이라 통합 확인에서 사용자가 정한다
- 한지호 `SuspectManager`, 씬·프리팹 수정
- 심문 흐름·라운드제·채팅 로직

## 8. ⚠ 확인 필요

- **⚠1 속도·시간 기본값 — 해소(2026-10-07 미리보기)** — ~~`seatTurnSpeed` 180°/s, `seatSnapDuration` 0.15초, `approachSpeed` 3, `approachMinDuration` 0.3초. 미리보기에서 사용자가 느낌으로 조정할 수 있다(값)~~ → `approachSpeed` **1.5**·`approachMinDuration` **0.8** 은 사용자 확정값(코드 기본값으로 반영, PR #323). `seatTurnSpeed` 180·`seatSnapDuration` 0.15 는 미리보기에서 사용자 지적이 없어 그대로 유지(브레인 판정). 근거 `Reviews/2026-10-07_S2_Seating.md`·`Reviews/2026-10-07_S3_Seating.md`
- **⚠2 지금 방의 `SittingPivot` Y 회전 — 해소(2026-10-07 미리보기)** — ~~3° 가 아니면 3-1 로 앉는 방향이 바뀐다. 미리보기 #2 에서 보고, 브레인이 "기준점 값을 고친다 / 토글을 끈다" 를 정한다~~ → `SittingPivot` 의 Y 회전은 0° 라 옛 3° 와 3° 차이가 나지만 눈으로 차이가 없고 사용자 지적도 없어 **`alignToChairRotation` true 유지**, 기준점 회전도 그대로. 별개로 용의자가 의자 가운데에 앉지 않던 것은 통합에서 `SittingPivot` 위치를 의자 가운데(프리팹 로컬 x 0.05 → 0)로 고쳤다(`Reviews/2026-10-07_Integration_Seating.md` 2-1)
