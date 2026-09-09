# S2-A 심문 종료·복귀 흐름 구현 보고서

- 세션: `[S2 심문흐름]` (워크트리 `claude/intelligent-vaughan-8a37d1`)
- 입력 명세: `Docs/Specs/Interrogation_Flow.md` 2절 (S2-A)
- 작성일: 2026-09-08
- 커밋하지 않음. 컴파일 검증은 브레인 세션이 통합 시 Unity MCP 로 수행한다.

---

## (1) 변경 파일 목록

`git status --short` (워크트리, 보고서 작성 직전):

```
 M Assets/Jeong/Scripts/Inter_Manager.cs
 M Assets/Jeong/Scripts/Inter_Trigger.cs
 M Assets/Jeong/Scripts/Inter_UI.cs
 M Assets/Jeong/Scripts/SuspectEntrance.cs
```

`Assets/Jeong/Scripts` 외 변경 없음. `ChatManager.cs`, `PlayerController.cs`, 씬, 프리팹, 애니메이션 에셋은 손대지 않았다. 새 코드에 이모지 주석·네임스페이스 없음(기존 줄의 이모지는 그대로 둠). 파일 인코딩은 원본과 같은 UTF-8(BOM 없음)·CRLF.

| 파일 | 변경 요약 |
|---|---|
| `Inter_Manager.cs` | `IsInterrogating`, `OnInterrogationStarted`, `OnInterrogationEnded`, `EndInterrogation()` 추가. 종료 코루틴(`EndInterrogationRoutine` → `StandUpRoutine`). ESC 입력 처리(`endWithEscapeKey`, `escapeBlockingPanels`). 코루틴 핸들 보관(`seatRoutine`, `endRoutine`). `SetSuspectArrived` 는 종료 중 무시. `StartInterrogation` 은 착석 플래그를 다시 초기화. |
| `Inter_UI.cs` | `public Inter_Manager interrogationManager` 필드(비면 `FindObjectOfType`), `OnClickClose()` 추가. `HideUI()` 가 BPM 텍스트 코루틴도 멈추고 입력 필드 포커스를 해제하도록 보강(재진입 시 깨끗이 재시작). `OnDisable` 정리 로직을 `StopBpmRoutine()` 으로 묶음. |
| `SuspectEntrance.cs` | `IsSeated`, `TriggerLeaveChair()` 추가. `Start()` 에서 시작 위치·회전 저장. 코루틴 핸들(`walkRoutine`, `leaveRoutine`, `upperBodyRoutine`) 보관. 기립 대기(`WaitForStandUp`)와 Idle 강제 전이 폴백. 명세 외 추가: 읽기 전용 `IsMoving` 프로퍼티, 인스펙터 필드 `standToSitStateName`, `idleStateName`, `standUpTimeout`, `standUpCrossFadeDuration`. |
| `Inter_Trigger.cs` | `OnEnable`/`OnDisable` 에서 안내 UI·`playerInside` 복구(재활성 시 콜라이더 내부 여부를 `Collider.ClosestPoint` 로 직접 판정). `E` 키는 `IsInterrogating` 이면 무시. null 방어. 명세 외 추가: 선택적 `player` 필드(비면 `Inter_Manager.player` → `Player` 태그 순으로 탐색). |

### 종료 흐름 (구현 결과)

```
EndInterrogation()  [닫기 버튼 / ESC / 코드 호출]
  → isEnding = true
  → Inter_UI.HideUI(), suspectSelectUI.SetActive(false)
  → FindObjectsOfType<SuspectEntrance>() 중 IsSeated || IsMoving 인 것만 TriggerLeaveChair()
       (없으면 건너뜀 = 명세 2-1의 5번)
  → 용의자 퇴장 완료 대기 (suspectLeaveTimeout 10s 초과 시 경고 후 진행)
  → StandUpRoutine: 0.5s 대기 → 0.8s 기립(seatPoint→approachPoint, 카메라 sitting→standing)
       → 0.3s 대기 → 1.0s 수직 회전 → 0 → 0.1s 대기
  → 플래그 초기화(isInterrogating/isEnding/isPlayerSeated/isSuspectSeated = false)
  → UpdatePlayerControlState(), playerController.isUIActive = false, SetCursorLock(true)
  → interrogationTrigger.SetActive(true)  → Inter_Trigger.OnEnable 이 안내 UI 복구
  → OnInterrogationEnded 발행
```

---

## (2) 채택한 ⚠ 가정

| # | 항목 | 채택한 가정 |
|---|---|---|
| 1 | ESC 종료 | 기본 활성(`endWithEscapeKey = true`). 플레이어 착석 완료 이후(용의자 선택 UI, 용의자 이동 중, 심문 UI)에만 동작하고, 착석 연출 중·종료 중에는 무시. `escapeBlockingPanels` 에 등록된 오브젝트가 하나라도 `activeInHierarchy` 면 무시한다(수첩 패널을 여기 연결하면 "수첩 열림 → ESC 는 수첩만 닫음"). 반대 방향 충돌(심문 중 ESC 가 수첩을 동시에 **여는** 문제)은 `NotebookManager` 수정 없이는 막을 수 없어 4절에 적었다. 채팅 입력창에 포커스가 있을 때의 ESC 도 종료로 처리한다(TMP 가 같은 키로 입력을 취소하므로, 별도 예외를 두면 프레임 순서에 따라 동작이 달라져 오히려 예측이 어렵다고 판단). |
| 2 | 기립 연출 길이 | 착석 코루틴의 정확한 역순. 0.5s 대기 → 0.8s 기립 → 0.3s 대기 → 1.0s pitch→0 → 0.1s. 총 약 2.7초. 종료 후 플레이어는 `approachPoint` 위치·회전, 카메라 높이 `standingCameraHeight`, 수직 회전 0. (씬에서는 standing 4 / sitting 3.5 로 오버라이드되어 있으므로 필드값을 그대로 사용) |
| 3 | 용의자 퇴장과 플레이어 기립 순서 | 명세 순서대로 **직렬**. 용의자가 시작 위치로 완전히 돌아간 뒤 플레이어가 일어난다. 데드락 방지용 `suspectLeaveTimeout`(10s)을 두었다. 너무 길다고 판단되면 대기 조건을 `IsSeated` 만 보도록 바꾸면 용의자가 걷는 동안 플레이어가 병렬로 일어난다. |
| 4 | 기립 애니메이션 | `Suspect.controller` Base Layer 의 `Sitting Idle` 에는 **나가는 전이가 없다**(`m_Transitions: []`, AnyState 전이도 없음). 따라서 `isSitting=false` 만으로는 상태가 바뀌지 않는다. 구현: `isSitting=false` 후 두 프레임을 기다려 전이가 시작되지 않으면 `animator.CrossFadeInFixedTime("Idle", 0.25f, 0)` 로 강제 전이. 컨트롤러에 나중에 `Sitting Idle → Idle (isSitting == false)` 전이를 추가하면 코드는 그 전이가 끝날 때까지(최대 `standUpTimeout` 3s) 자동으로 기다린다. 현재는 앉은 자세에서 0.25초에 서 있는 Idle 로 블렌드되므로 다소 어색하다. |
| 5 | 착석 연출 중 종료 | `EndInterrogation()` 을 플레이어 착석 완료 전에 호출하면 경고 로그 후 무시한다(그 시점엔 UI 도 없고 ESC 도 막혀 있음). |
| 6 | 용의자 이동 중 종료 | 허용. `TriggerLeaveChair()` 가 진행 중인 `walkRoutine` 을 멈추고 현재 위치에서 시작 위치로 되돌아간다(기립 단계는 건너뜀). |
| 7 | `IsSeated` 의미 | 의자 도착(`isArrived`)부터 퇴장 루틴 **완료**까지 true. 기립이 끝나고 걷기 시작하는 시점에 `isArrived=false` 가 되지만 `IsMoving` 이 true 로 남아 있어 매니저는 계속 기다린다. |
| 8 | 종료 중 도착 신호 | `SetSuspectArrived()` 는 `isEnding` 이면 무시(어차피 걷기 코루틴이 먼저 정지되므로 방어용). |
| 9 | 퇴장 시 애니메이터 파라미터 | `isSitting=false`, `isWalking` 은 걷는 동안만 true, `IsTalking=false`, 상체 레이어 가중치 0. `EmotionIndex` 는 ChatManager 영역이므로 건드리지 않았다. |
| 10 | 이벤트 발행 시점 | `OnInterrogationStarted` 는 `CheckAndOpenInterrogationUI` 에서 심문 패널이 켜진 직후, `OnInterrogationEnded` 는 트리거 재활성까지 끝난 뒤. |

---

## (3) 인스펙터 연결 메모 (브레인 세션이 통합 시 수행)

필수:

1. `InterUI` 오브젝트 → `Inter_UI.interrogationManager` ← `InterrogationManager` (비어 있어도 `FindObjectOfType` 으로 보완되지만 명시 연결 권장)
2. 심문 패널(`InterPanel`)에 닫기 `Button` 추가 → OnClick → `InterUI` 의 `Inter_UI.OnClickClose`

선택:

3. `InterrogationManager` → `Inter_Manager.escapeBlockingPanels` ← 수첩 패널 오브젝트(`NotebookManager.notebookPanel` 에 연결된 것과 같은 오브젝트). 연결하면 수첩이 열려 있는 동안 ESC 로 심문이 끝나지 않는다.
4. `Inter_Manager.endWithEscapeKey`(기본 true), `suspectLeaveTimeout`(기본 10) 는 기본값 그대로 두면 된다.
5. `SuspectEntrance` (5개 용의자) 신규 필드 `standToSitStateName="Stand to Sit"`, `idleStateName="Idle"`, `standUpTimeout=3`, `standUpCrossFadeDuration=0.25` 는 기본값이 컨트롤러 상태명과 일치하므로 손댈 필요 없다.
6. `Inter_Trigger.player` 는 비워 둔다(`Inter_Manager.player` 로 자동 해결). `Inter_Trigger` 는 `Assets/Main/Prefabs/Player_Chair.prefab` 및 `InterragationRoom.prefab`(Jeong/, Sleepyeon/ 두 벌) 안에 있다.

권고(에셋, 이 세션 범위 밖):

7. `Assets/Jeong/Animation/Suspect.controller` Base Layer 에 `Sitting Idle → Idle` 전이(조건 `isSitting == false`, Has Exit Time 해제, duration 0.25 안팎) 추가. 추가하면 코드의 CrossFade 폴백 대신 컨트롤러 전이를 사용한다. 기립 클립을 넣는다면 `Sitting Idle → Sit to Stand → Idle` 로 확장하고 `standToSitStateName` 처럼 상태명을 `IsInSittingState()` 판정에 포함시키면 된다.

---

## (4) 남의 폴더에서 발견한 문제 (수정하지 않음)

| 파일·줄 | 내용 | 권고 |
|---|---|---|
| `Assets/Sleepyeon/SourceCode/NotebookManager.cs:152-168` | `OnGUI` 가 ESC 를 받으면 수첩이 닫혀 있을 때 **무조건 연다**. `e.Use()` 는 IMGUI 이벤트만 소비하고 `Input.GetKeyDown` 은 막지 못하므로, 심문 중 ESC 를 누르면 심문 종료와 수첩 열림이 동시에 일어난다. | `OpenNotebook()` 분기 앞에 `Inter_Manager` 의 `IsInterrogating` 이 true 면 return 하는 가드 추가를 팀에 제안. (`FindObjectOfType<Inter_Manager>()` 를 캐시해 두면 됨) |
| `Assets/Sleepyeon/SourceCode/CanvasMouseController.cs:35-51` | 용의자 선택 캔버스가 꺼질 때 `playerController.isUIActive = false` 와 커서 잠금을 수행한다. 심문 중에는 `Inter_Manager.Update` 가 매 프레임 다시 true 로 덮어쓰므로 기능상 문제는 없지만, 한 프레임 동안 조작 플래그가 흔들리고 커서 잠금/해제가 교차한다. | 동작 변경 없음. 필요하면 `isUIActive` 를 직접 쓰지 말고 `Inter_Manager` 상태를 보도록 정리 권고. |
| `Assets/Jiho/Scripts/SuspectManager.cs:186-210` | 심문 버튼 리스너가 `TriggerWalkToChair()` 를 호출하기 전 심문 상태를 확인하지 않는다. 종료 흐름에서는 `Inter_Manager` 가 선택 캔버스를 먼저 끄므로 실제 충돌은 없으나, 종료 중 다른 경로로 캔버스가 켜지면 용의자가 걸어올 수 있다. | 리스너 첫 줄에 `interManager != null && interManager.IsInterrogating` 검사 추가 권고(선택). |
| `Assets/Jeong/Animation/Suspect.controller` (Base Layer) | `Sitting Idle` 상태에서 나가는 전이가 없고 AnyState 전이도 없다(사실). 기립이 애니메이션으로 표현되지 않는다. | (3)-7 참조. 이 세션은 애니메이션 에셋 수정 금지라 코드 폴백으로 처리. |
| `Assets/Main/Main_Scene.unity` (Inter_Manager 인스턴스) | `standingCameraHeight=4`, `sittingCameraHeight=3.5`, `verticalRot=20` 으로 스크립트 기본값(1.6/1.2/10)과 다르다. | 문제는 아님. 기립 연출도 같은 필드를 쓰므로 씬 값이 그대로 반영된다는 점만 기록. |

---

## (5) 통합 후 Play Mode 확인 시나리오

1. **전체 왕복 재진입.** 트리거에서 `E` → 착석 → 용의자 선택 → 용의자 도착·착석 → 심문 패널 열림(`OnInterrogationStarted` 로그) → 닫기 버튼 클릭 → 패널·BPM 패널 꺼짐 → 용의자가 Idle 로 전환 후 시작 위치로 걸어가 원래 회전으로 정렬 → 플레이어 기립(카메라 높이·수직 회전 복구) → 커서 잠김, WASD 이동 가능 → 트리거 안에 있으므로 안내 UI 가 다시 보임 → `E` 로 처음부터 같은 흐름 재진입. 두 번째 `TriggerWalkToChair` 에서 "이미 이동 중이거나 도착" 경고가 **뜨지 않아야** 한다. 콘솔에 "심문 종료 및 복귀 완료" 가 1회.
2. **용의자 미선택 상태에서 ESC.** 용의자 선택 UI 가 열린 채 ESC → 선택 UI 닫힘, 어떤 용의자도 움직이지 않음, 플레이어 기립, 트리거 재활성. NullReference 없음.
3. **용의자 이동 중 ESC.** 심문 버튼 클릭 후 용의자가 걷는 도중 ESC → 용의자가 그 자리에서 돌아서 시작 위치로 복귀 → 플레이어 기립. 이후 같은 용의자를 다시 선택하면 시작 위치에서 정상적으로 다시 걸어온다.
4. **중복 입력.** 종료 연출 중 닫기 버튼·ESC 를 여러 번 눌러도 종료 루틴이 한 번만 돈다(완료 로그 1회). 종료 연출 중 `E` 를 눌러도 무시된다(트리거가 꺼져 있고 `IsInterrogating` 가드도 있음). 종료 완료 전에는 이동·회전 입력이 먹지 않아야 한다.
5. **수첩과 ESC.** `escapeBlockingPanels` 에 수첩 패널을 연결한 상태에서, 심문 패널이 열린 채 수첩을 열고 ESC → 수첩만 닫히고 심문은 유지. 수첩이 닫힌 상태에서 ESC → 심문이 종료되지만 **수첩이 동시에 열린다**(4절의 `NotebookManager` 건, 알려진 충돌). `NotebookManager` 수정 후에는 열리지 않아야 한다.
6. **트리거 이탈·재진입.** 종료 후 트리거 밖으로 나가면 안내 UI 가 꺼지고, 다시 들어오면 켜진다. 종료 시 플레이어가 트리거 밖에 있었다면(approachPoint 가 콜라이더 밖인 경우) 재활성 직후 안내 UI 가 켜지지 않아야 한다.
7. **다른 용의자로 재진입.** 용의자 A 로 심문 후 종료 → 재진입 후 용의자 B 선택 → B 만 걸어오고 A 는 시작 위치에 그대로. 각 `SuspectEntrance` 의 상체 레이어 가중치는 도착 후 다시 1 로 올라와야 한다(대화 시 상체 애니메이션 동작 확인).
8. **BPM 재시작.** 재진입해서 심문 패널이 다시 열리면 BPM 텍스트가 `10 → 65~75 bpm` 부근에서 갱신을 재개하고 하트 아이콘 애니메이션이 돈다.

---

## 통합 시 참고

- S2-B(`ChatManager`) 신규 API 는 이 세션에서 호출하지 않았다. 통합 시 `Inter_Manager.OnInterrogationEnded` 에서 `ChatManager.ResetConversation()` 을 부를지는 브레인 세션이 결정한다.
- `Inter_Manager` 가 퇴장시킬 용의자를 `FindObjectsOfType<SuspectEntrance>()` 로 찾는다. 비활성 용의자 오브젝트는 검색되지 않는다.
- `Inter_Trigger.IsPlayerInsideTrigger()` 는 `Collider.ClosestPoint` 를 쓰므로 트리거 콜라이더가 Box/Sphere/Capsule 또는 convex Mesh 여야 한다.
