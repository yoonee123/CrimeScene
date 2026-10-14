---
task: UNITY-251
role: S2
---
# 명세: 플레이어 앉기 + 쉬는 시간 감정 목록 빈 칸 숨김

- 작성: `[브레인]` 세션, 2026-10-13. **상태: 확정**(⚠1·⚠2 는 2026-10-14 사용자 확정 — 5장). **2026-10-14 통합 완료** — 코드 PR #417, 씬 PR #445(사용자 머지, `Player (Field)` `allowCrouch` 켬·`forensicsListBox` 연결), 보고 `Reviews/2026-10-13_Integration_FieldBundle.md`(PR #448)
- Jira **UNITY-251**
- 범위: 기존 **`Assets/Jeong/Scripts/PlayerController.cs`**(1장) · **`RoundBreakPanel.cs`**(2장) 수정. 씬·프리팹·팀원 폴더는 건드리지 않는다(값 켜기·연결은 통합 몫)
- 병렬: UNITY-97·248·249·250 과 **파일이 겹치지 않는다**
- 작은 것 둘을 한 작업으로 묶었다(발표까지 시간이 없어 칩 수를 줄임). 서로 관계는 없다

## 1. 앉기 (`PlayerController`)

### 1-1. 왜

현장에서 **선반 밑·침대 밑**처럼 낮은 곳을 보려면 앉아야 한다(사용자 요청 2026-10-13). 짐 보관소에는 선반 밑 휴대폰이 있다(시연 대본 2장).

### 1-2. 결정

- **시선만 낮춘다.** `CharacterController` 의 높이·중심은 바꾸지 않는다 — 낮은 틈으로 기어 들어가는 기능이 아니라 낮은 곳을 들여다보는 기능이다. 그래서 일어설 때 머리 위 검사도 필요 없고, 낙하 방어(UNITY-245)·착석 연출과 부딪히지 않는다
- **키: `C` 를 누르면 토글, 왼쪽 `Ctrl` 은 누르는 동안** ⚠1 — 둘 다 받는다(앉음 = 토글 상태 OR Ctrl 누름)
- **켜는 플레이어만**: `allowCrouch` 가 켜진 플레이어만 앉는다. 통합이 현장 플레이어(`Player_Field`)에만 켠다. 심문실 플레이어는 착석 연출이 카메라 높이를 직접 다루므로 끈 채로 둔다

### 1-3. 필드 (`[Header("앉기")]`)

| 필드 | 뜻 |
|---|---|
| `bool allowCrouch = false` | 꺼져 있으면 앉기 입력을 무시한다(기본 꺼짐 — 기존 플레이어 동작 그대로) |
| `KeyCode crouchToggleKey = KeyCode.C` ⚠1 | |
| `KeyCode crouchHoldKey = KeyCode.LeftControl` ⚠1 | |
| `float crouchCameraDrop = 0.7f` ⚠2 | 앉으면 카메라가 이만큼 내려간다(m, 카메라 로컬 y 기준). 실척 현장 플레이어 눈높이 약 1.6 → 0.9 |
| `float crouchSpeedMultiplier = 0.5f` ⚠2 | 앉은 동안 이동 속도 배율 |
| `float crouchTransitionSpeed = 10f` ⚠2 | 앉고 일어서는 부드러움(클수록 빠름) |

### 1-4. 동작

- 카메라 기준 높이 = `currentDefaultCameraY − (앉은 정도 × crouchCameraDrop)`. 앉은 정도는 0(섬)~1(앉음)로 부드럽게 따라간다. **머리 흔들림(`HandleHeadBobbing`)은 이 기준 높이를 중심으로** 흔든다(지금은 `currentDefaultCameraY` 를 직접 씀)
- `SetCameraHeight` / `GetCameraHeight` 는 **서 있을 때의 기준 높이**를 그대로 다룬다(뜻을 바꾸지 않는다 — 착석 연출이 일어선 뒤 되돌릴 값으로 쓴다)
- 조작이 막힌 동안(`IsBlocked`)은 앉기 입력을 받지 않는다. 앉은 상태는 그대로 둔다
- `OnEnable`(구역 재진입)에서 선 상태로 즉시 되돌린다(앉은 정도 0, 토글 꺼짐)
- `allowCrouch` 가 꺼져 있으면 앉은 정도는 항상 0 — 기존 플레이어와 한 프레임도 다르게 움직이지 않는다
- 낙하 방어·`maxFallSpeed`·커서 처리는 바꾸지 않는다

## 2. 쉬는 시간 감정 목록 빈 칸 (`RoundBreakPanel`)

### 2-1. 왜

쉬는 시간 화면 오른쪽 감정 목록 칸(`ForensicsList`)이 **감정 전·감정 0건일 때도 빈 회색 칸으로 남는다**. 코드가 알림만 끄고 줄만 비우기 때문이다(`Reviews/2026-10-07_Integration_Forensics.md` 관찰).

### 2-2. 동작

- `[SerializeField] GameObject forensicsListBox` 추가 — 회색 배경을 가진 목록 칸(보통 `forensicsListRoot` 의 부모 쪽). **비어 있으면 `forensicsListRoot.gameObject` 를 쓴다**
- `RefreshForensicsView()` 끝에서 **그린 줄이 0 이면 숨기고, 1 이상이면 보인다**(감정 전에도 숨김)
- 다른 동작(알림 문구·줄 그리기·보고서 열기)은 바꾸지 않는다

## 3. 통합 몫

- `Player_Field` 의 `PlayerController.allowCrouch` 켜기
- `RoundBreakPanel.forensicsListBox` 에 회색 배경 칸 연결(어느 오브젝트가 회색 칸인지는 에디터로 확인)
- **Play 확인**: ① 현장에서 C → 앉음(시선 낮아짐·느려짐), C → 일어섬, Ctrl 누르는 동안만 앉음 ② 앉은 채 걸을 때 머리 흔들림이 낮은 높이에서 ③ 짐 보관소 선반 밑이 앉아서 보이는가 ④ 심문실에서 C·Ctrl 무반응, 착석·일어서기 높이 그대로 ⑤ 쉬는 시간: 감정 0건이면 회색 칸 없음, 감정이 있으면 목록 보임 ⑥ 콘솔 에러 0

## 4. 테스트

- `Assets/Jeong` 에는 테스트 어셈블리가 없다 — 배치모드 컴파일 `error CS` 0, 1-4·2-2 를 시나리오 표로 옮겨 코드 위치를 적는다(보고서)

## 5. ⚠ 확인 필요

- ~~**⚠1 키 C 토글 + 왼쪽 Ctrl 누르는 동안**~~ — **2026-10-14 사용자 확정, 그대로**(통합 3층 "앉기는 괜찮아"). 인스펙터 값이라 바꿀 때는 값만 고친다
- ~~**⚠2 0.7 m · 속도 0.5배 · 전환 10**~~ — **2026-10-14 사용자 확정, 그대로**(같은 확인). 통합 실측: 현장 플레이어 시선 1.60 → 0.90 m, 짐 보관소 선반 밑 휴대폰이 보인다
