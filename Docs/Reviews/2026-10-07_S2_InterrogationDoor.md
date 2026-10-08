# S2 구현 보고 — 심문실 문 열림 (UNITY-243)

- 작성: `[S2]` 세션, 2026-10-07
- 입력: `Docs/Specs/Interrogation_Door.md` (origin/main `d1a43b1`)
- 브랜치: `feat/unity-243-interrogation-door`
- 상태: IMPLEMENTED

## 1. 바꾼 것

| 파일 | 변경 |
|---|---|
| `Assets/Jeong/Scripts/SuspectEntrance.cs` | 정적 이벤트 3개 선언 + 호출 3줄. 그 밖은 그대로 |
| `Assets/Jeong/Scripts/InterrogationDoor.cs` (신규) + `.meta` | 문 열고 닫기 컴포넌트 |

### 1-1. `SuspectEntrance` — 이벤트 위치

| 이벤트 | 호출 위치 | 시점 |
|---|---|---|
| `WalkStarted` | `TriggerWalkToChair` — `walkRoutine = StartCoroutine(...)` 바로 뒤 (174줄) | 거절 경로(이동 중·도착·의자 없음)는 그 위에서 `return` 하므로 보내지 않는다 |
| `LeaveWalkStarted` | `LeaveChairRoutine` — `WaitForStandUp` 뒤 `isWalking=true` 바로 뒤 (386줄) | 착석 상태면 기립이 끝난 뒤, 입장 중 취소면 곧바로 |
| `LeaveFinished` | `LeaveChairRoutine` — 상태 초기화·`SetIdleHidden(true)`(UNITY-241) 바로 뒤 (433줄) | 퇴장 끝 |

모두 `?.Invoke(this)` 라 구독자가 없으면 동작이 같다.

### 1-2. `InterrogationDoor` 인스펙터

명세 3-2 표 그대로이고, **`audioSource` 필드 하나를 더했다**(비면 자기 오브젝트에서 `GetComponent<AudioSource>()`). 명세의 "AudioSource 가 있으면" 을 문 오브젝트가 아닌 곳의 소스도 쓸 수 있게 열어 둔 것이다. 비워 두면 명세와 같다.

## 2. 명세와 다른 판단·구현 세부

1. **통과 판정은 수평으로 본다.** `insideDirection.forward` 의 Y 성분을 빼고 정규화한 뒤 `Dot(pos − pivot, inside)` 를 잰다. 문 Transform 이 조금 기울어 있어도(팩 프리팹 회전) 용의자 높이 차로 판정이 흔들리지 않게 하려는 것이다. forward 가 거의 수직이면(수평 성분 ≈ 0) 그대로 쓴다.
2. **`LeaveFinished` 는 따라가는 용의자일 때만 반응한다.** 다른 용의자를 "들어오는 중" 으로 따라가고 있을 때 앞 용의자의 퇴장 끝 알림이 오면 문을 닫지 않는다(한 명씩이라 지금은 생기지 않지만, 닫혀서 다음 용의자가 문을 뚫는 일을 막는다). 따라가는 용의자가 없거나 같은 용의자면 명세대로 잊고 닫는다.
3. **추적 중인 용의자가 사라지면**(`null`) 추적만 멈춘다. 문은 그대로 두고, 다음 이벤트가 정리한다.
4. **`OnEnable` 의 닫힘 맞추기는 첫 `Update` 에서 한다.** 같은 오브젝트에 애니메이터가 있으면 `OnEnable` 순서상 애니메이터가 아직 켜지지 않았을 수 있다. 그래서 `OnEnable` 은 상태(`isOpen=false`·추적 해제)만 초기화하고 플래그를 세운 뒤, 애니메이터가 `isActiveAndEnabled` 인 첫 `Update` 에서 `Play(Close, 0, 0f)`(닫힌 자세)를 한다. 그 사이에 `Open` 이 오면 플래그를 지우고 연다.
5. **`OnDisable` 은 구독 해제와 추적 해제만** 한다. 다시 켜지면 4번으로 닫힌다.

## 3. `Close` 거꾸로 재생 처리

> 처음 구현은 속도 −1 상태의 `normalizedTime` 을 잘못 해석해 미리보기에서 결함이 나왔다. 아래는 **고친 뒤**의 처리이고, 원인과 바뀐 점은 8장에 있다.

- `Door.controller`: `Open`(속도 1)·`Close`(속도 −1) 가 **같은 `Door_open.anim`**(0.833초, 루프 없음, 문짝 로컬 X 0→90)을 쓴다.
- **열린 정도**(0 = 닫힘, 1 = 열림)를 상태별로 읽는다(`CurrentOpenness`):
  - `Open`: `Clamp01(nt)`
  - `Close`: `1 − Clamp01(nt)` — 속도 −1 이어도 `nt` 는 시간과 함께 0 → 1 로 **늘고**, 자세는 클립의 `1 − nt` 다
  - 그 밖(`Idle`·전환 직후): 호출하는 쪽 기본값
- **닫기**: `Play(Close, 0, 1 − 열린 정도)` — 다 열렸으면 `nt 0`(열린 자세)에서 시작해 닫힌다. 반쯤 열린 채 닫기가 오면 그 자리부터 닫혀 튀지 않는다. 기본값은 1(다 열림).
- **열기**: `Play(Open, 0, 열린 정도)` — 닫히다 다시 열면(입장 중 취소에서 "이미 닫혔으면 다시 연다") 그 자리부터 열린다. 기본값은 0(닫힘).
- **닫힌 자세 맞추기**(`OnEnable` 뒤 첫 `Update`): `Play(Close, 0, 1f)` — 자세 `1 − 1 = 0` 이 닫힌 자세.
- 루프 없는 클립이라 `nt` 가 1 을 넘어도 자세는 끝에 머문다. 그래서 `Clamp01` 로 자르기만 하면 된다.
- 전이(transition)는 쓰지 않는다 — `Play` 로 바로 바꾸고, 이어 붙는 지점을 위처럼 맞춘다.
- **알려진 한계**: `Play` 는 다음 애니메이터 갱신 때 반영되므로, **같은 프레임에** 열기 직후 닫기가 오면 `GetCurrentAnimatorStateInfo` 가 아직 옛 상태를 돌려줘 기본값(다 열림)에서 닫는다(한 프레임 열린 자세가 보일 수 있다). 열기 직후 같은 프레임에 용의자가 이미 `passDistance` 를 넘어 있어야 생기는 일이라 실제 흐름에서는 생기지 않는다고 본다(브레인 채택).

## 4. 시나리오 (명세 2장)

| 때 | 문 | 코드 |
|---|---|---|
| 평소·대기 중 | 닫힘 | 기본 상태 `Idle`(쓰기 기본값 = 프리팹 자세) + `OnEnable`→첫 `Update` 의 `Play(Close,0,1)` (`InterrogationDoor.cs` 61·`Update` 앞부분) |
| 용의자가 선택되어 걷기 시작 | 연다 | `SuspectEntrance.cs:174` `WalkStarted` → `HandleWalkStarted` → `Open()` (108줄) |
| 방 안쪽으로 `passDistance` 들어옴 | 닫는다 | `Update` `Entering && side >= passDistance` → `Close()` (92·95줄) |
| 착석·심문 중 | 닫힌 채 | 추적 `None` 이라 `Update` 가 아무것도 안 함. 그 사이 이벤트 없음 |
| 퇴장 걷기 시작(기립 끝) | 연다 | `SuspectEntrance.cs:386` `LeaveWalkStarted` → `Open()` (115줄) |
| 복도 쪽으로 `passDistance` 나감 | 닫는다 | `Update` `Leaving && side <= -passDistance` → `Close()` (97·100줄) |
| 퇴장 끝 | 닫는다(이미 닫혔으면 그대로) | `SuspectEntrance.cs:433` `LeaveFinished` → `HandleLeaveFinished` → `Close()` (125줄) |
| 입장 중 취소 — 아직 열림 | 열린 채 → 나가면 닫음 | `TriggerLeaveChair`(걷는 중) → `LeaveChairRoutine(wasSeated=false)` 가 곧바로 `LeaveWalkStarted` → `Open()` 은 멱등이라 그대로, 추적이 `Leaving` 으로 바뀜 |
| 입장 중 취소 — 이미 닫힘 | 다시 연다 → 나가면 닫음 | 같은 경로에서 `Open()` 이 닫힘 상태라 실제로 연다(닫히던 중이면 그 자리부터, 3장) |
| 연 상태에서 또 열기 / 닫힌 상태에서 또 닫기 | 아무것도 안 함 | `Open()`·`Close()` 첫 줄 `isOpen` 검사 |
| 애니메이터 없음 | 경고 한 줄, 문 안 움직임, 심문 계속 | `HasAnimator()` (경고는 한 번만) |
| 구역 껐다 켜기 | 닫힌 상태 | `OnDisable` 추적 해제 → `OnEnable` `isOpen=false`·닫힌 자세 |

## 5. 흐름 불변 (명세 4-3)

`git diff origin/main -- Assets/Jeong/Scripts/SuspectEntrance.cs` 는 **추가 11줄, 삭제 0줄**이다: 이벤트 선언 3줄 + 주석·문서 주석 4줄 + 빈 줄 1줄, 호출 3줄. `isArrived`·`isMoving` 대입, `SetSuspectArrived` 위치, `SetIdleHidden`(UNITY-241), 착석 정렬(UNITY-239), 공개 메서드·필드 이름은 바뀌지 않았다.

```diff
@@ -93,2 +93,10 @@
+    // 심문실 문 알림 (Docs/Specs/Interrogation_Door.md 3-1). 흐름에는 관여하지 않는다
+    /// <summary>TriggerWalkToChair 가 실제로 걷기를 시작할 때(거절 경로에서는 보내지 않는다)</summary>
+    public static event System.Action<SuspectEntrance> WalkStarted;
+    /// <summary>LeaveChairRoutine 이 기립 대기를 끝내고 시작 위치로 걷기 시작할 때</summary>
+    public static event System.Action<SuspectEntrance> LeaveWalkStarted;
+    /// <summary>퇴장 상태 초기화 직후</summary>
+    public static event System.Action<SuspectEntrance> LeaveFinished;
+
@@ -165,2 +173,3 @@
         walkRoutine = StartCoroutine(WalkToChairRoutine());
+        WalkStarted?.Invoke(this);
@@ -376,2 +385,3 @@
         if (animator != null) animator.SetBool("isWalking", true);
+        LeaveWalkStarted?.Invoke(this);
@@ -422,2 +432,3 @@
         SetIdleHidden(true);
+        LeaveFinished?.Invoke(this);
```

## 6. 검증

- 워크트리 배치모드 컴파일(Unity 2022.3.62f3, `Wait-Process` 로 종료까지 대기): **`error CS` 0**, `Exiting batchmode successfully now!`, 종료 코드 0. `Library/ScriptAssemblies/Assembly-CSharp.dll` 에 `InterrogationDoor`·`LeaveWalkStarted` 가 들어 있음을 확인했다.
- `InterrogationDoor.cs.meta`(guid `c574cf27ae9dde74a8de0681c2087a98`)는 배치모드 임포트가 만든 것을 그대로 커밋했다 — 통합이 씬에 붙일 때 guid 가 고정되도록.
- 컴파일 부산물(`.vscode/settings.json`, `ProjectSettings/ShaderGraphSettings.asset`)은 커밋하지 않았다.
- `Assets/Jeong` 에 EditMode 테스트 어셈블리가 없어 테스트는 더하지 않았다(명세 4장).
- 런타임 확인은 워크트리에 에디터가 없어 하지 않았다 — 미리보기·통합 확인(명세 5장) 몫이다.

## 7. 통합 메모

1. **붙이는 위치**: 심문실에 놓은 팩 문 프리팹 인스턴스(`Door_*`)의 **루트**에 `InterrogationDoor` 를 붙인다. `doorAnimator` 는 비워 두면 자기·자식에서 `Door` 애니메이터를 찾는다(팩 프리팹에 붙어 있다). 문이 여러 개면 용의자가 드나드는 문 **하나에만** 붙인다 — 붙은 문은 모두 같은 이벤트에 반응한다.
2. **`doorPivot`**: 비우면 붙인 오브젝트 위치. 프리팹 피벗이 경첩 쪽 끝이면 판정 기준이 문 폭의 절반만큼 옆으로 밀리지만, 판정은 문 평면에 수직인 거리만 보므로 결과는 같다. 문틀 두께 가운데로 맞추고 싶으면 빈 자식을 만들어 넣는다.
3. **`insideDirection` 놓는 법**: **새 문 `Door_Wooden_Black` 은 루트 forward 가 복도 쪽(−x)이라 비워 두면 판정이 거꾸로 된다 — 반드시 방 안쪽을 보는 빈 자식을 만들어 `insideDirection` 에 연결한다.** 문 아래에 빈 자식(예: `InsideDir`)을 만들고 **파란 화살표(Z, forward)가 심문실 안쪽(의자 쪽)을 가리키게** Y 만 돌린다. 프리팹 forward 가 이미 방 안쪽을 가리키면 비워 둬도 된다. 반대면 용의자가 들어오는데 닫히지 않고 나갈 때 바로 닫힌다 — 그러면 Y 를 180° 돌린다. 확인법: Play 중 용의자 위치에서 `Dot(용의자 − 피벗, forward)` 가 의자 쪽에서 + 여야 한다.
4. **`passDistance`**(⚠1, 2.0): 배율 2.6 기준 실척 약 0.8 m. 미리보기에서 너무 빨리·늦게 닫히면 값만 조정한다(즉석 조정 대상).
5. **`AudioSource`**: 문 루트에 `AudioSource` 를 더하고 `Play On Awake` 끔, `Loop` 끔, `Spatial Blend` 1(3D, 문 위치에서 들리게), 최소·최대 거리는 방 크기에 맞춘다. `openSound`·`closeSound` 둘 다 팩 `Sounds/Door.wav` 를 넣는다. 다른 오브젝트의 소스를 쓰려면 `audioSource` 에 끌어 넣는다. 비워 두면 소리 없이 동작한다.
6. **애니메이터 설정**: 문 애니메이터의 `Culling Mode` 가 `Cull Completely` 면 화면 밖일 때 자세가 갱신되지 않아 다시 보일 때 튈 수 있다 — 기본(`Always Animate`)이면 그대로 둔다.
7. ⚠2(용의자가 문보다 빠를 때): 이 작업은 걷기를 기다리게 하지 않는다. 용의자 시작 위치를 문에서 충분히 떨어뜨려 놓는다(문 클립 0.83초 × `moveSpeed` 2.0 = 약 1.7 이상 거리면 다 열린 뒤 닿는다).

## 8. 미리보기 반영 (2026-10-08)

미리보기(통합, UNITY-242 새 방 위)에서 결함 1건이 나왔고, 나머지(5명 열림·닫힘 판정, 돌려보내기·ESC, 구역 전환 뒤 닫힌 자세, 문 소리, 콘솔 에러 0, 문짝 겹침 없음)는 통과했다.

**결함**: 문이 애니메이션 없이 한 프레임에 열리고 닫혔다(0.83초 클립이 한 번도 재생되지 않음, 첫 열림 포함 모든 주기).

**원인**: 처음 구현은 속도 −1 인 `Close` 상태의 `normalizedTime` 이 1 → 0 으로 **줄어든다**고 보고 그 값을 그대로 "열린 정도" 로 읽었다. 실제로는 **시간과 함께 늘고**(통합 실측 1.10 → 4.36, 대기 중 35.87·123.5) 자세는 클립의 `1 − nt` 다. 그래서
- 대기 닫힌 자세 `Play(Close, 0, 0f)` 는 실은 "열린 자세에서 닫히기 시작" 이었고, 곧바로 `nt` 가 1 을 넘어 닫힌 채로 머물렀다
- 열 때 `Close` 의 `nt`(1 을 훌쩍 넘음)를 `Clamp01` 해 1 → `Play(Open, 0, 1)` = 다 열린 자세로 바로 시작
- 닫을 때 `Play(Close, 0, 1)` = 자세 `1 − 1 = 0` = 닫힌 자세로 바로 시작

**고친 방법**(통합 제안과 같다): 3장대로 `CurrentOpenness` 하나로 상태별 열린 정도를 읽는다(`Close` 는 `1 − Clamp01(nt)`). 열기 `Play(Open, 0, 열린 정도)`, 닫기 `Play(Close, 0, 1 − 열린 정도)`, 닫힌 자세 맞추기 `Play(Close, 0, 1f)`. 바뀐 파일은 `InterrogationDoor.cs` 하나이고 `SuspectEntrance.cs` 는 그대로다.

**검증**: 워크트리 배치모드 컴파일 **`error CS` 0**, 종료 코드 0, `Assembly-CSharp.dll` 에 `CurrentOpenness` 반영 확인. 애니메이션이 실제로 재생되는지는 같은 미리보기 세션이 다시 본다.

**통합 메모 보강**: 7장 3번에 `Door_Wooden_Black` 루트 forward 가 복도 쪽이라 `insideDirection` 빈 자식을 반드시 연결해야 한다는 것을 적었다.

## 9. 문 속도 0.55배 (2026-10-08, 사용자 확정값)

미리보기 재작업(`bce2762`)은 통과했다(애니메이션 실제 재생, 6항목 정상). 타이밍·`passDistance` 2.0·문 방향은 사용자가 그대로 확정했고, **문 여닫는 속도를 0.55배**(열림·닫힘 각 약 1.43초)로 하라는 요청 하나가 더해졌다.

- `InterrogationDoor` 에 `public float animationSpeed = 0.55f` 를 더했다(툴팁에 확정일과 "더 느리면 문이 다 열리기 전에 용의자가 닿을 수 있다"). 기존 필드가 모두 `public` 이라 그 꼴을 따랐다.
- `Awake` 에서 애니메이터를 잡은 직후 `doorAnimator.speed = animationSpeed`. 애니메이터가 없으면 건너뛰고, 기존대로 `Open`·`Close` 의 `HasAnimator()` 가 경고 한 줄을 남긴다.
- `Open()`·`Close()` 에서도 `Play` 직전에 같은 값을 다시 넣는다 — 구역이 꺼졌다 켜질 때 애니메이터가 상태를 다시 만들거나 인스펙터에서 값을 바꿔도 다음 여닫이부터 맞게 하려는 것이다.
- `animator.speed` 는 상태 속도(`Open` 1·`Close` −1)에 곱해지므로 방향은 그대로이고 빠르기만 바뀐다. seo 팩 `Door.controller` 는 건드리지 않았다.
- **영향 확인**: 열린 정도(`CurrentOpenness`)는 `normalizedTime` 기준이라 속도와 무관하다. `passDistance` 판정은 용의자 위치만 보므로 무관하다. 시간(초)을 가정한 계산은 없다. `Assets/Jeong` 에 테스트 어셈블리가 없어 테스트는 더하지 않았다(명세 4장).
- 통합 메모 7장 7번(⚠2)의 "다 열린 뒤 닿는 거리" 는 이제 1.43초 × `moveSpeed` 2.0 ≈ 2.9 이상이다. 1배속 미리보기에서는 문짝 겹침이 없었지만(경로에서 1.35), 느려진 문이 다 열리기 전에 용의자가 닿는지는 다음 확인에서 본다.
- 검증: 워크트리 배치모드 컴파일 **`error CS` 0**, 종료 코드 0, 어셈블리에 `animationSpeed` 반영 확인.

## 문서 영향

- `Docs/202_interrogation.md`(심문 흐름·`Assets/Jeong`): `SuspectEntrance` 에 정적 이벤트 `WalkStarted`·`LeaveWalkStarted`·`LeaveFinished` 가 생겼고, 신규 `InterrogationDoor` 가 그것을 구독해 심문실 문을 연다·닫는다 — 클래스·이벤트 목록에 한 줄씩 추가.
- `Docs/SUMMARY.md`: 구현 상태에 "심문실 문 열림(UNITY-243)" 추가(통합 뒤).
