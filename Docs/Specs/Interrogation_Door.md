---
task: UNITY-243
role: S2
---
# 명세: 심문실 문 열림 — 용의자가 오면 열리고 들어오면 닫힘

- 작성: `[브레인]` 세션, 2026-10-07. **상태: 확정**(⚠ 항목은 제안값)
- **통합 완료(2026-10-08)**: 코드 PR #355 `268cd65`, 프리팹 연결 PR #367 `bc5445d`. ⚠1 `passDistance` 2.0 과 여닫는 속도 0.55배는 사용자 확정(2026-10-08). 보고 `Reviews/2026-10-08_Integration_InterrogationDoor.md`
- Jira **UNITY-243**. 함께 가는 작업: **UNITY-242**(심문실 다시 짓기, `Interrogation_Room_OPS.md`) — 그쪽이 문을 방에 놓고, 이 작업이 문을 움직인다. 서로 기다리지 않고 동시에 진행한다
- 범위: **`Assets/Jeong/Scripts/SuspectEntrance.cs`(이벤트 추가만) + 신규 `Assets/Jeong/Scripts/InterrogationDoor.cs`**. 씬·프리팹·팀원 폴더·서버·seo 팩 원본은 바꾸지 않는다
- **화면이 바뀌는 작업이다** — IMPLEMENTED 뒤 S3 전에 통합이 미리보기로 먼저 띄운다(홈 규약 4장 B). 미리보기는 UNITY-242 의 새 방이 들어간 뒤에 한다

## 1. 왜 하나

사용자가 심문실을 `OfficeAndPoliceStation` 팩의 취조실로 다시 짓기로 했고, **"문 열리고 용의자가 들어왔으면 좋겠다"** 고 했다(2026-10-07). 팩의 문 프리팹 5종(`Door_Bronze_Metal`·`Door_Bronze_Windows`·`Door_Metal_Dark`·`Door_Metal_Gray`·`Door_Wooden_Black`)에는 `Door` 애니메이터가 붙어 있다.

- `Assets/Assets/seo/OfficeAndPoliceStation/Animations/Door.controller` — 상태 `Idle`(동작 없음), `Open`(`Door_open.anim`, 속도 1), `Close`(**같은 `Door_open.anim` 을 속도 −1 로 거꾸로**)
- 이 애니메이터를 부르던 팩 스크립트는 UNITY-233 정리 때 지워져 **지금은 아무도 문을 움직이지 않는다**
- 팩에 `Sounds/Door.wav` 가 있다

## 2. 동작 (사용자 결정 2026-10-07: "용의자가 들어오면 닫힘")

| 때 | 문 |
|---|---|
| 평소·대기 중 | 닫힘 |
| 용의자가 선택되어 **걷기 시작** | **연다** |
| 용의자가 문을 지나 **방 안쪽으로 `passDistance` 만큼** 들어옴 | **닫는다**(앉기 전에 닫혀도 된다) |
| 착석·심문 중 | 닫힌 채 |
| 돌려보내기로 **퇴장 걷기 시작**(기립이 끝나고 걷기 시작할 때) | **연다** |
| 용의자가 문을 지나 **복도 쪽으로 `passDistance`** 나감, 또는 퇴장 끝 | **닫는다** |
| 입장 중 취소(걷다가 돌려보내기) | 열린 채 두었다가 나가면 닫는다(이미 닫혔으면 다시 연다) |

- 한 번에 한 명만 드나든다(지금 흐름이 그렇다). 그래도 열린 상태에서 또 "연다" 가 오면 아무것도 하지 않고, 닫힌 상태에서 "닫는다" 가 오면 아무것도 하지 않는다(**멱등**)

## 3. 구현

### 3-1. `SuspectEntrance` — 알림만 더한다

**흐름을 바꾸지 않는다.** `isArrived`·`isMoving` 대입, `SetSuspectArrived` 호출 위치, UNITY-239·241 동작, 공개 메서드·기존 필드 이름(`TriggerWalkToChair` 는 한지호 `SuspectManager` 가 부른다)은 그대로.

- **정적 이벤트** 셋을 더한다(문은 어느 용의자가 움직이는지 몰라도 된다 — 씬에 용의자 5명이 있다)
  - `public static event System.Action<SuspectEntrance> WalkStarted` — `TriggerWalkToChair` 가 실제로 걷기를 시작할 때(거절 경로에서는 안 보냄)
  - `public static event System.Action<SuspectEntrance> LeaveWalkStarted` — `LeaveChairRoutine` 이 기립 대기를 끝내고 **시작 위치로 걷기 시작할 때**
  - `public static event System.Action<SuspectEntrance> LeaveFinished` — 퇴장 상태 초기화 직후(UNITY-241 숨김과 같은 자리)
- 이벤트 호출은 `?.Invoke(this)`. 구독자가 없어도 동작은 같다

### 3-2. 신규 `InterrogationDoor`

문 오브젝트(또는 그 부모)에 붙인다. 인스펙터:

| 필드 | 기본 | 뜻 |
|---|---|---|
| `doorAnimator` | (비면 자기·자식에서 찾음) | 팩의 `Door` 애니메이터 |
| `openState` / `closeState` | `"Open"` / `"Close"` | 상태 이름 |
| `doorPivot` | (비면 자기 transform) | 통과 판정 기준점 |
| `insideDirection` | (비면 `doorPivot.forward`) | **방 안쪽을 가리키는 방향**을 정하는 Transform. 통합이 문 위치에 맞게 놓는다 |
| `animationSpeed` | `0.55`(확정 2026-10-08) | 문 애니메이터 재생 속도 배율. 미리보기에서 사용자가 정한 값 |
| `passDistance` | `2.0`(⚠1 확정 2026-10-08) | 문 평면에서 이만큼 넘어가면 "지나갔다" |
| `openSound` / `closeSound` | 없음 | `AudioSource` 가 있고 클립이 있으면 재생(팩 `Door.wav`) |

- `OnEnable` 에서 세 이벤트를 구독, `OnDisable` 에서 해제
- `WalkStarted` → 그 용의자를 "들어오는 중" 으로 기억하고 **연다**. 매 프레임 그 용의자의 위치를 문 평면에 투영해(`Vector3.Dot(pos − pivot, inside)`) **`+passDistance` 이상이면 닫는다**
- `LeaveWalkStarted` → "나가는 중" 으로 기억하고 **연다**. **`−passDistance` 이하**가 되면 닫는다
- `LeaveFinished` → 그 용의자를 잊고, 열려 있으면 **닫는다**(복도 쪽 판정을 놓쳐도 닫히게)
- 연다·닫는다는 **멱등**(현재 상태를 기억). 애니메이터가 없으면 경고 한 줄 남기고 아무것도 안 한다(심문은 멈추지 않는다)
- **`Close` 는 거꾸로 재생하는 상태다.** 속도 −1 상태를 `Play(closeState, 0, 0f)` 로 시작하면 바로 끝나 버릴 수 있다 — **`normalizedTime` 1 에서 시작**하게 한다(`Play(closeState, 0, 1f)`). 반쯤 열린 상태에서 닫을 때 튀지 않게 하는 방법은 구현자가 정하고 보고서에 적는다. 확실하지 않으면 미리보기에서 통합이 보고 재작업으로 돌린다
- 구역이 꺼졌다 켜질 때(`GameFlowManager` 가 심문실 루트를 끔) 상태가 어긋나지 않게: `OnEnable` 에서 **닫힌 상태로 맞춘다**

### 3-3. 하지 않는 것

- 용의자 걷기 속도·경로 바꾸기, 문이 다 열릴 때까지 용의자를 기다리게 하기(⚠2)
- 플레이어가 문으로 드나드는 기능(플레이어는 심문실 안에서 시작한다)
- 문 콜라이더 처리 — 용의자는 트랜스폼 이동이라 콜라이더와 무관하다. 문 콜라이더는 통합이 정한다

## 4. 테스트

`Assets/Jeong` 에 EditMode 테스트 어셈블리가 없다. 새로 만들지 않는다.

1. 배치모드 컴파일 `error CS` 0(프로세스 종료까지 기다린다)
2. S2 보고서에 2장 표를 시나리오로 옮겨 적고, 각 줄이 코드의 어디에서 되는지 표시한다
3. 흐름 회귀: `SuspectEntrance` diff 가 이벤트 선언·호출 추가뿐임을 보인다
4. 통합 메모: 문 오브젝트에 붙일 위치, `insideDirection` 놓는 법, `AudioSource` 설정

## 5. 미리보기·통합 확인 (통합 세션 몫 — UNITY-242 새 방이 들어간 뒤)

| # | 확인 | 기대 |
|---|---|---|
| 1 | 5명 각각 선택 | 문이 열리고, 용의자가 지나 들어오면 닫힌다. **문이 열리기 전에 용의자가 문을 뚫고 지나가지 않는다** |
| 2 | 돌려보내기·자동 돌려보내기 | 문이 열리고 나간 뒤 닫힌다 |
| 3 | 입장 중 ESC | 돌아 나가고 닫힌다 |
| 4 | 다른 구역 갔다 오기 | 문이 닫힌 상태 |
| 5 | 문 소리 | (연결했으면) 열고 닫을 때 한 번씩 |
| 6 | 콘솔 | 에러 0 |

사용자 3층: **문이 열리고 용의자가 들어오는 타이밍이 자연스러운가.**

## 6. ⚠ 확인 필요

- **⚠1 `passDistance` 2.0 — 확정(사용자 2026-10-08).** 심문실 스케일(배율 2.6)에서 실척 약 0.8 m. 여닫는 속도는 `animationSpeed` 0.55 로 함께 확정
- **⚠2 문보다 용의자가 빠를 때** — 용의자 시작 위치에서 문까지 거리가 짧으면 문이 다 열리기 전에 닿을 수 있다. 제안: **시작 위치·문 위치로 거리를 확보한다**(통합, 값). 그래도 안 되면 다음 후속으로 "문이 열릴 때까지 걷기 대기" 를 검토. **→ 해소(2026-10-08)**: 시작 위치에서 문까지 7.57, 0.55배 속도(1.42초)에서도 문이 다 열린 뒤 도착(여유 약 0.5). 이보다 문을 느리게 하면 다시 생길 수 있다
