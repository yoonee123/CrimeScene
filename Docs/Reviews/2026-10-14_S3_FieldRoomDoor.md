# S3 검증 보고: 현장 방 문 — 들어가면 닫히고 2분 뒤 열림·일찍 나가기 (UNITY-258)

- 작성: `[S3]` 세션, 2026-10-14 (검증은 10-15 새벽까지 이어짐)
- 대상: PR #479 `feat/unity-258-room-door` — **검증 head `6c0e1a183efee8e2e2c4b0e8aee11dbe9c847e02`** (`gh pr view 479 --json headRefOid` 와 같음, S2 보고 head 와 같음. 보고 직전에 다시 확인해도 같음)
- 입력: 명세 `Docs/Specs/Field_Room_Door.md`(origin/main), S2 보고서 `Docs/Reviews/2026-10-14_S2_FieldRoomDoor.md`(PR 브랜치, J1~J12), 지금 동작의 명세 `Docs/Specs/Field_Flow_Timer.md`·`Docs/Specs/Field_Aim.md`. 참고 `ZoneDoor.cs`·`EvidencePickup.cs`·`FieldInteractable.cs`·`FieldPrompt.cs`·`ScreenFader.cs`·`GameFlowManager.cs`·`PlayerController.cs`, origin/main 의 `Field.prefab`·`Main_Scene.unity`·연습 씬 YAML
- 방법: ① 워크트리에서 PR head 를 detached 로 체크아웃해 배치모드 컴파일 ② base(`c8868ef`) 대비 diff 를 줄 단위로 읽고 명세 표와 대조 ③ origin/main `Field.prefab` 을 YAML 로 펼쳐 방 `area`·`doorBlocker` 의 월드 좌표 계산 ④ **스크래치 Unity 프로젝트 PlayMode 테스트로 독립 재현**(2장) — S2 시나리오 사본은 쓰지 않았다

## 판정: **통과**

명세 2장 표·3장(`RoomDoor`)·4장(`FieldRoomTimer`·`FieldAim`)이 모두 구현돼 있다. 컴파일 `error CS` 0·세 파일 `warning CS` 0. **문이 없는 방(지금 `Main_Scene`·`Field.prefab` 의 다섯 방 모두)은 main 과 같은 결과**다 — 코드 줄 대조에 더해, 같은 시나리오를 main 판과 head 판 스크립트로 돌린 동작 기록 20줄이 **한 글자도 다르지 않다**(2-3). 스크래치 PlayMode 에서 플레이어를 `CharacterController.Move` 로 실제로 걸려 끼임 방지·막이·다시 못 들어감·마지막 방·재진입을 확인했다(**67 / 67 통과**). S2 판단 J1~J12 는 명세를 해치지 않는다. 범위는 `Assets/Jeong/Scripts/` 의 세 파일(+`RoomDoor.cs.meta`)·보고서·시나리오 사본뿐이다.

발견은 **낮음 1건·참고 2건**이고 코드에서 고칠 것은 없다. 낮음 1건(F1)은 J12 를 실측한 것으로, **문간마다 막이를 어디에 두는지에 대한 통합 조건**이다(4장).

## 1. 확인 표 (볼 것 1~9)

| # | 볼 것 | 결과 | 근거 |
|---|---|---|---|
| 1 | 범위 | **통과** | `git diff --stat c8868ef 6c0e1a1`: `FieldAim.cs`(+8 −1), `FieldRoomTimer.cs`(+277 −24), `RoomDoor.cs`(+410)·`.cs.meta`(+11, Unity 기본값), S2 보고서(+196), 시나리오 사본 `.cs.txt`(+362) — **이것뿐**. 씬·프리팹·팀원 폴더·`EvidencePickup`·`FieldInteractable`·`ZoneDoor`·`Server/` 0. 세 `.cs` 는 저장소 기준 LF·BOM 없음(기존 `Assets/Jeong/Scripts/*.cs` 34개와 같다). 최신 main `5e3a352`(#449 머지 뒤)와 `git merge-tree --write-tree` 충돌 없음 — base 뒤 main 의 변경(`ChatManager`·`ChatBubble`·`Field.prefab`·문서)은 세 파일에 닿지 않는다. 열린 PR #455(`Editor/ProjectAudit.cs`)·#454(로그인 그림·`GuestLogin`·`PasswordRevealToggle`)·#440(`Sleepyeon/Field_room_press`)과 파일 겹침 0 |
| 2 | 컴파일 | **통과** | 띄우기 전 `Get-PSDrive C` 여유 **97.5 GB**. `Unity.exe(2022.3.62f3) -batchmode -quit -nographics`, `Wait-Process` 로 종료까지. 워크트리에 `Library` 가 없어 전체 임포트 → `Csc Library/Bee/artifacts/1900b0aE.dag/Assembly-CSharp.dll (+2 others)`(캐시 히트 아님) → `*** Tundra build success` → `Exiting batchmode successfully now!`, return code 0. **`error CS` 0, `Assets/Jeong` 의 `warning CS` 0**. 결과 `Assembly-CSharp.dll` 에 `RoomDoor`·`ExitRequested`·`SetEarlyExitAllowed`·`TryBeginPendingClose`·`IsPlayerInDoorway`·`CanOfferExit`·`closeClearance`·`InteractionLocked`·`HasFocus`·`HandleExitRequested`·`UpdateDoors`·`EndRoom`·`SubscribeDoors`·`DebugEarlyExitCurrentRoom`·`roomEndedDoorFormat`·`roomLeftFormat`·`RoomState` 가 있다. 임포트가 바꾼 무관한 `.vscode/settings.json`·`ProjectSettings/ShaderGraphSettings.asset` 은 `git restore` |
| 3 | 문 없는 방 폴백 | **통과 — main 과 같은 결과** | 줄 대조(2-3 위 표)와 main·head 동작 기록 일치(2-3). origin/main `Field.prefab` 의 `FieldRoomTimer.rooms` 다섯 개에 `door:` 키가 없어 null 로 읽히고, `Main_Scene.unity`·연습 씬 6개 모두 `rooms` 덮어쓰기 0 — **지금 씬은 다섯 방 모두 폴백 경로**다 |
| 4 | 상태 전이 | **통과** | 2장 표 D0~D12. 진행 중/끝남/닫힘 × 방 안/밖, 시간 0·일찍 나가기 → 끝남, 끝난 방 밖으로 → 닫힘, 마지막 방 → 문 안 열고 페이드 → 심문실, `IsLastRoom` 이 끝남 이상을 소진으로 셈(`FieldRoomTimer.cs:557`), `EnterField` 초기화(문 즉시 열림·일찍 나가기 끔·`doorBlocker` 끔), 현장 떠날 때(F9 와 같은 길) 일찍 나가기 끔, `timeScale` 0 동안 시간 멈춤·문짝은 움직임 |
| 5 | `RoomDoor` | **통과** | 닫기 미룸(끼임 0 프레임, 닫기 시작은 몸이 막이+0.1 m 를 벗어난 z 2.55), 막이는 닫기 시작 때 켬(`RoomDoor.cs:219`), 일찍 나가기 조건 다섯(허용·다 닫힘·`exitArea` 안·`IsBlocked`/조력자 대사·페이드)과 에임 포커스 우선을 하나씩 켜고 꺼 봄(D3), 두 번 누르기 문구·3초 unscaled 대기·포커스가 잡히면 대기 취소, 꺼졌다 켜질 때 이미 문 앞이면 바로 안내. 다른 컴포넌트·씬 탐색은 `Player` 태그와 `FieldPrompt`·`ScreenFader`·`FieldAim` 정적 인스턴스뿐 |
| 6 | `FieldAim` 수정 | **통과** | `CanAim` 에 `FieldRoomTimer.Instance != null && InteractionLocked` 일 때만 false(`FieldAim.cs:178~179`). 끝난 방 안 1.3초 동안 점 숨김·포커스 없음(D4). 관리자 없는 연습 씬 대역에서 에임 그대로(P1). `HasFocus` 는 `focused != null` 읽기 전용 — 포커스 선택·안내 경로는 한 줄도 바뀌지 않았다 |
| 7 | 정적 인스턴스 | **통과** | `FieldAim` 과 같은 모양: `RuntimeInitializeOnLoadMethod(SubsystemRegistration)` 정적 초기화(`FieldRoomTimer.cs:141`), 둘째는 경고 후 `enabled = false`(`:153~158`), `OnDestroy` 에서 비움. 둘째 인스턴스가 꺼지고 `Instance` 가 유지되는 것을 확인(P3). origin/main 씬마다 `Field.prefab` 인스턴스는 1개(`Main_Scene`, `Jeong/Scenes/FieldPractice/*` 5개, `Yeonju/Scenes/fieldpractice-room_stay`) — 연습 씬에서 경고는 나지 않는다. `GameFlowManager` 는 `Main_Scene` 에만 있어 연습 씬에서는 `InteractionLocked` 가 늘 false |
| 8 | S2 판단 J1~J12 | **통과** | 5장. J12 는 실측해 통합 조건으로 정리(F1, 4장) |
| 9 | 독립 재현 | **했다 — 4 테스트·67 검사 통과 + main/head 기록 일치** | 2장 |

## 2. 독립 재현 — 스크래치 Unity 프로젝트 PlayMode

### 2-1. 어떻게

- 저장소 밖 스크래치 프로젝트(Unity 2022.3.62f3, TMP 3.0.7·Test Framework 1.1.33). **실제 스크립트 8개를 PR head 에서 그대로 복사**: `RoomDoor`·`FieldRoomTimer`·`FieldAim`·`FieldPrompt`·`ScreenFader`·`GameFlowManager`·`PlayerController`·`UIFocus`(뒤의 다섯은 base·head·main 이 같다). 대역은 `FieldAim` 이 부르는 `FieldOutlineSet.IsOutline` 한 줄(늘 false)뿐
- `-batchmode -runTests -testPlatform PlayMode`(`-nographics` 없이, `Application.runInBackground = true`)
- **S2 와 다른 길**: S2 는 플레이어를 순간이동시켰다. 여기서는 플레이어(`CharacterController` r 0.3·h 1.8 + 실제 `PlayerController`)를 **프레임당 5 cm 씩 `Move` 로 걸려** 실제 콜라이더(문간 벽 두께 0.08·통로 0.95 × 2.3, 막이 0.95 × 2.3 × 0.2 솔리드)에 부딪히게 했다. 방 `area` 는 origin/main `Field.prefab` 의 실제 값(북쪽 방 z 2.15~9.85, 남쪽 방 −9.85~−2.15, 문간 z = ±2)을 본떴다. 구역 전환은 실제 `GameFlowManager.RequestZone`(현장 루트를 꺼서 `OnDisable` 이 도는 길), 페이드는 실제 `ScreenFader`, 안내는 실제 `FieldPrompt`, 에임은 실제 `FieldAim` + 가짜 대상 하나(`IFieldAimTarget`, 렌더러 큐브)
- 방 넷: A(북, 문)·B(남, 문, 마지막)·C(북, 문 없음)·D(남, 문)
- **못 본 것**: 실제 키 입력(E 두 번은 `ExitRequested` 이벤트 대리자를 직접 불렀고, 첫 E 뒤 상태는 `confirming` 필드를 켜서 봤다), 실제 `Door_1.fbx`·`Field.prefab` 배치, 앉기, 조력자 대사 트리거 자체(플레이어 스크립트를 끄는 효과만 재현) — 통합 Play ②③⑦⑨ 몫

### 2-2. 문 있는 방 (`DoorScenario` 등 3 테스트)

| # | 확인 | 결과 |
|---|---|---|
| D0 | 현장 진입: 문 셋 열림·정지·90°, 막이 꺼짐, 일찍 나가기 꺼짐, `Instance`, 잠금 아님 | 통과 |
| D1 | 복도 → A 로 걸어 들어감: **끼임 0 프레임**, 문간에 걸친 동안 닫기 미룸을 봄, 닫기 시작 z **2.55**(막이 방 쪽 면 2.1 + 여유 0.1 + 반지름 0.3 = 2.5 이상), 다 닫힘 0°·막이 켬, 일찍 나가기 켬, 시간 줄어듦 | 통과 |
| D2 | 닫힌 문으로 1.5초 뒷걸음: 문 계속 닫힘·방 안 유지, **가장 가까이 간 몸 가운데 z 2.480 > area 경계 2.15** (J12 — 지금 area 와 벽선 위 막이면 빈틈 없음), 끼임 0 | 통과 |
| D3 | 문 앞 안내 `방에서 나가기 [E]` · 에임이 대상을 잡으면 문 안내가 숨고 `수집 [E]`(주인 = 대상) · 놓으면 문 안내로 · `IsBlocked` · 플레이어 스크립트 꺼짐 · 페이드 중 · 허용 꺼짐이면 없음 · 첫 E 뒤 `한 번 더 누르면 나가기 — 이 방 조사는 끝 [E]` → 3.2초 뒤 원래 문구 · 대기 중 포커스가 잡히면 대기 취소 · 컴포넌트를 껐다 켜면 바로 안내 · `exitArea` 밖(z 3.53)이면 없음 | 통과 |
| D4 | E 두 번 → 끝남: 문 열림·막이 끔·허용 끔·남은 0, 줍기 잠금, 알림 `방A 조사를 마쳤습니다 — 문으로 나가세요`, 순간이동·페이드 없음. 1.3초 동안 `00:00` 빨강 고정(깜빡임 없음)·점 숨김·포커스 없음(대상이 가리킬 수 있는 상태인데도). 검증 메뉴 `5초로`·`일찍 나가기` 는 끝난 방을 바꾸지 않음 | 통과 |
| D5 | 끝난 방에서 걸어 나감: 끼임 0, 방 안에 있는 동안 문이 닫힌 프레임 없음, **몸이 문간을 벗어난 뒤(z 1.43) 닫힘**, 닫힘(다 씀)·막이 켬·타이머 숨김·잠금 풂 | 통과 |
| D6 | 다시 들어가려 걸어 봄: 몸 가운데 최대 z 1.520 에서 막힘. 억지로 방 안에 옮겨 놓아도 방으로 보지 않음 | 통과 |
| D7 | D(남쪽): 닫히기 시작한 순간 `timeScale = 0` → 문짝은 0° 까지 닫힘, 시간은 119.9981 그대로. 시간 0 → 끝남·문 열림·알림 `방D 조사 시간이 끝났습니다 — 문으로 나가세요`, 순간이동·페이드 없음·잠금. 걸어 나가면 닫힘 | 통과 |
| D8 | C(문 없음, 마지막 아님) 시간 0 → 페이드 → `exitPoint`(−12, 0.6) 로 옮김·`doorBlocker` 켬·다 씀, 알림 `방C 조사 시간이 끝났습니다`. 다른 방 상태 그대로 | 통과 |
| D9 | B(문, 마지막) E 두 번 → **문을 열지 않고** 끝냄 대기·알림 `모든 방 조사를 마쳤습니다` → 심문실, 그동안 문 한 번도 안 열림, 현장 떠남·일찍 나가기 꺼짐 | 통과 |
| D10 | 다시 현장(다시 하기와 같은 길): 같은 프레임에 문 셋 열림·90°·막이 끔·허용 끔, 모든 방 진행 중·120초, `doorBlocker` 꺼짐, 시작 자리 | 통과 |
| D11 | 방 안(문 닫힘)에서 현장을 떠남(F9 와 같은 길): 일찍 나가기 꺼짐·문은 그대로 → 돌아오면 바로 열림·진행 중 | 통과 |
| D12 | 꺼졌다 켜진 뒤에도 `ExitRequested` 가 `FieldRoomTimer` 에 닿음(구독 다시 걸림) | 통과 |
| P0~P3 | 관리자 없는 연습 씬 대역: 현장 아님·잠금 아님, 문은 열린 채 시작(J5), 문간을 지나 방 안·복도로 자유롭게, 에임 그대로, 둘째 `FieldRoomTimer` 는 꺼지고 `Instance` 유지 | 통과 |
| G0~G1 | **J12 오배치 재현**: 막이를 복도 쪽으로 0.4 m 밀어(방 쪽 면 z 1.7) 두면, 닫힌 문에 등을 대고 뒤로 걸을 때 몸 가운데가 z 2.05(area 밖)에 닿아 문이 다시 열리고 2분 안에 복도로 나간다 | 재현됨(F1) |

### 2-3. 문 없는 방 — main 판과 head 판 동작 기록 비교 (`DoorlessTrace`)

같은 테스트를 ① main 판 `FieldRoomTimer.cs`·`FieldAim.cs`(`RoomDoor` 없음) ② head 판으로 한 번씩 돌려, 시점 20곳마다 구역·`inField`·끝냄 대기·지금 방·타이머 표시·`mm:ss`·방 이름·알림 문구·플레이어 위치·방향·방마다 남은 시간(올림)·소진·`doorBlocker` 를 한 줄로 남겼다. 시나리오: 진입 → C 시간 0(페이드 → `exitPoint`·막이) → 다 쓴 C 에 다시 놓기 → A 시간 0 페이드 도중 현장 떠남(F9 와 같은 길 — 검은 순간 처리가 버려짐) → 재진입(초기화) → A·C 시간 0 → B(마지막) 시간 0 → 심문실 → 재진입 → 검증 메뉴 `5초로` → `IsBlocked` 1.2초(기본 `pauseWhileBlocked` 끔이라 계속 준다).

**결과: 두 기록 20줄이 완전히 같다**(`diff` 출력 없음).

줄 대조도 S2 보고서 2-4 표와 같다 — 문 없는 방이 지나는 줄은 `exhausted[i]` ↔ `states[i] == Spent`/`!= Active` 치환, `BeginRoomEnd` 를 `EndRoom` 이 `door == null` 이면 그대로 넘기는 위임(`FieldRoomTimer.cs:394~397`), 매 프레임 `UpdateDoors()`(문 없는 방은 첫 줄 `continue`)와 끝남 분기(문 없는 방은 끝남이 되지 않음)뿐이다. `ApplyRoomEnd`·`TryStartRoomEnd`·`MovePlayer` 본문은 바뀌지 않았다.

## 3. 발견

| # | 심각도 | 파일:줄 | 내용 | 재현 |
|---|---|---|---|---|
| F1 | **낮음 (통합 조건)** | `FieldRoomTimer.cs:359~363` (진행 중 + 방 밖 → `Open()`), `:461~477` (`area.bounds` 판정) | S2 J12 그대로다. 진행 중인 방의 "밖" 을 `area` 로만 보므로, 닫힌 문에 붙은 플레이어의 몸 가운데가 `area` 밖에 설 수 있으면 그 자리에서 문이 다시 열린다. 몸 가운데는 막이 방 쪽 면 + **약 0.38 m**(반지름 0.3 + `skinWidth` 0.08)까지 다가간다. 그래서 **막이 방 쪽 면이 `area` 경계 − 0.38 보다 방 쪽**(북쪽 방 z ≥ 1.77, 남쪽 방 z ≤ −1.77)이어야 한다. 지금 `area`(±2.15) 와 벽선 위 막이(두께 0.2 → 면 2.1, 0.4 → 면 2.2)면 여유 0.25~0.35 m 로 충족한다(D2 실측 2.480). 코드는 명세 4-2 대로라 고칠 것이 아니다 | 2-2 G1: 막이를 복도 쪽으로 0.4 m(면 1.7) → z 2.05 에서 다시 열려 복도로 나감 |
| F2 | 참고 | `FieldRoomTimer.cs:113` (`endingIndex < 0`) | 마지막 방은 끝남 상태를 거치지 않고 바로 페이드로 가므로, 페이드(0.4초 + 머묾 0.1초) 동안 `InteractionLocked` 가 false — 그 사이 점 에임·E 가 살아 있다. 명세 2장 "마지막 방 → 바로 심문실" 과 4-4 "끝남 상태인 방 안" 정의에 맞고, main 의 문 없는 방 페이드도 같다(회귀 아님). 막고 싶으면 후속 | 코드 읽기 |
| F3 | 참고 | `RoomDoor.cs:307~317` (`SetPrompt` — 문구가 바뀔 때만 띄움), `FieldPrompt.cs:64` (나중에 부른 쪽이 주인) | 에임이 관리하지 않는 다른 `FieldPrompt` 사용자(지금은 `ZoneDoor` 의 `FieldPrompt` 경로뿐)가 `exitArea` 와 겹친 자리에서 안내를 띄우면, 그 안내가 내려간 뒤 문 안내가 다시 뜨지 않는다(E 두 번은 그대로 동작). 지금 현장의 `ZoneDoor` 는 복도 서쪽 끝 출구라 방 안과 겹치지 않는다 — 통합 조건으로만 남긴다 | 코드 읽기 |

참고로 두 번 누르기의 작은 차이 하나: `RoomDoor` 는 조작이 막히면(UI·조력자 대사) 확인 대기를 푼다(`RoomDoor.cs:131~134`), `ZoneDoor` 는 막힌 동안 E 만 무시하고 대기는 둔다(`ZoneDoor.cs:126~130`). 막힌 동안 문 안내도 숨으므로 자연스럽고, 명세의 "모양·시간 같게"(문구·3초·unscaled)는 지킨다 — 결함 아님.

## 4. 통합에 넘길 것 — 문간마다

S2 보고서 5장 통합 메모에 더해, 이 검증에서 확인한 조건이다. 문간 자리는 지금 `doorBlocker` 와 같다(북쪽 세 방 z = +2, 남쪽 두 방 z = −2).

| 필드 | 조건 | 왜 |
|---|---|---|
| `leaf` | 경첩 축에 피벗을 둔 **부모 Transform** 을 **닫힌 모양으로 저장**한다(첫 초기화 때 그 회전을 닫힘으로 기억한다 — `RoomDoor.cs:241`). 문짝·문틀(`Door_1.fbx`)의 콜라이더는 끈다. **`blocker`·`exitArea` 를 `leaf` 아래에 두지 않는다**(문짝과 함께 돈다). 여는 쪽은 `openAngle` 부호로 | 막는 것은 막이 하나여야 도는 콜라이더가 플레이어를 밀지 않는다 |
| `blocker` | **BoxCollider**, 솔리드(트리거 아님), 렌더러 없음. 통로 0.95 × 2.3 을 꽉 덮고 **중심을 벽선(z = ±2)에**, 두께 0.2~0.4. 방 쪽 면이 **북쪽 방 z ≥ 1.77 / 남쪽 방 z ≤ −1.77**(F1). 기존 `doorBlocker` 와 같은 자리·크기(z 1.8~2.2)면 충족 | BoxCollider 가 아니면 꺼진 동안 경계를 몰라 끼임 방지가 꺼진다(`RoomDoor.cs:104`·`:388`). 복도 쪽으로 밀리면 2분 안에 나갈 수 있다(G1) |
| `exitArea` | 트리거, `Ignore Raycast` 레이어, **`area` 안**, 방 안쪽 문 앞. 닫힌 문에 붙은 몸 가운데가 막이 방 쪽 면 + 0.38(면 2.1 이면 z 2.48)에 서므로 **그 자리를 넉넉히 덮게** — 권장 1 × 2 × 1 을 벽에 붙여 방 쪽으로(z 2.15~3.15). `ZoneDoor` 트리거와 겹치지 않게(F3) | 판정점이 몸 가운데(`CharacterController.bounds.center`)다(`RoomDoor.cs:361`) |
| `area` | 지금 값(북 z 2.15~9.85 / 남 −9.85~−2.15)이면 충족. **바꾸면 F1 조건을 다시 본다** | J12 |
| `RoomDoor` 오브젝트 | `Field` 아래 **켜진 채**. `player` 는 비운다 | 꺼져 있으면 `Update` 가 돌지 않아 미룬 닫기·문짝 움직임·안내가 멈춘다 |
| `FieldRoomTimer.rooms[i].door` | 그 방 `RoomDoor` 연결. `exitPoint`·`doorBlocker` 는 그대로(폴백, 문 있는 방에서는 쓰이지 않는다 — 마지막 방 경로도 `doorBlocker` 를 켜지 않는다) | 명세 4-5 |

**Play 확인에 더할 것**: 명세 6장 ② 를 **문간마다** — 닫힌 문에 등을 대고 뒤로 계속 걸어도(앉은 채 포함) 문이 다시 열리지 않는지(F1). ⑦ 닫히는 순간 문간에 서 있어도 끼지 않는지. 문 앞에서 증거·가구를 가리킨 채 E 를 눌렀을 때 문 안내가 `한 번 더…` 로 바뀌지 않는지(E 가 한쪽에만 — 스크래치에서는 키 입력 없이 포커스 값으로만 봤다).

## 5. S2 판단 J1~J12 × 명세

| # | 판단 | 평가 |
|---|---|---|
| J1 | 두 번 누르기를 공용으로 뽑지 않음 | 명세가 S2 판단으로 열어 둔 것. 문구·3초·unscaled 는 같다(차이 하나는 3장 끝 참고) |
| J2 | `FieldAim.HasFocus` 공개, 포커스면 문이 물러남 | 명세 3장 "에임 안내 우선 — 방법은 S2 판단". `FieldAim` 은 `LateUpdate` 에서 포커스를 정하고 문·증거·가구는 다음 프레임 `Update` 에서 같은 값을 읽으므로 E 는 한쪽에만 간다. 읽기 전용이라 `FieldAim` 동작은 그대로(D3) |
| J3 | 끼임 여유 `closeClearance` 0.1 m(인스펙터 값) | 명세 "조금 넓혀서" 의 값. 끼임 0(D1·D5) |
| J4 | `exitArea` 를 매 프레임 `ClosestPoint` 로 판정 | 명세 "OnEnable 에서 직접 판정" 의 목적을 더 넓게 만족(D3 껐다 켜기) |
| J5 | 문은 열린 채로 시작 | 연습 씬에서 드나들 수 있어야 한다(P1). 메인은 `EnterField` 가 어차피 연다 |
| J6 | 문 있는 방 시간 끝 알림을 새 값 `roomEndedDoorFormat` 으로 | 명세 4-3 은 "`roomEndedFormat` 에 붙일지 S2 가 인스펙터 값으로" 였다. 기존 값은 프리팹에 저장돼 코드 기본값으로 못 바꾸고, 문 없는 방(순간이동)에 "문으로 나가세요" 는 맞지 않아 따로 둔 것이 타당. ⚠3 문구 확정은 브레인·3층 |
| J7 | 조력자 대사(플레이어 스크립트 꺼짐)도 막힌 것으로 | 명세 "조작이 막히지 않았고" 의 뜻대로(D3) |
| J8 | 끝난 방 `00:00` 경고 색 고정, 일찍 나가도 남은 0 | 명세 4-2 ⚠3(D4·D7) |
| J9 | 마지막 방은 문을 열지 않음 | 명세 2장(D9) |
| J10 | 현장을 떠날 때 일찍 나가기 끔 | 명세 4-5 와 어긋나지 않는 안전장치(D11) |
| J11 | 끝냄 대기 중 `UpdateDoors` 안 돌림 | 그동안 상태가 바뀌는 길이 없다(D9 — 문이 한 번도 안 열림) |
| J12 | 진행 중 방의 "밖" 은 `area` 로만 | 명세 4-2 그대로. 실측 결과 지금 `area` 와 벽선 위 막이면 빈틈 없음(D2), 막이가 복도 쪽으로 밀리면 빈틈(G1) → **F1·4장 통합 조건** |

## 문서 영향

- S2 보고서 `## 문서 영향` 목록(`Field_Flow_Timer.md` 5-2 4번, `Field_Aim.md` 3장 1번·`HasFocus`, `Field_Room_Door.md` 에 S2 가 더한 값들, `202_interrogation.md` 스크립트 표, `SUMMARY.md` 현장 타이머 줄, `남은작업_2026-10-27.md` 33줄)에 동의한다 — 모두 **통합 뒤** 사실이 바뀐다
- 더할 것: `Docs/Specs/Field_Flow_Timer.md` 5-1 의 `RoomEntry` 필드 목록에 `RoomDoor door`(비면 지금 동작) — 통합 뒤
- 더할 것(브레인 판단): `Docs/Specs/Field_Room_Door.md` 6장 통합 몫에 4장의 배치 조건 — 막이 중심은 벽선, 방 쪽 면 한계(±1.77), `exitArea` 가 덮어야 할 자리, `blocker`·`exitArea` 를 `leaf` 아래에 두지 않기
- 이 보고서는 시점 기록이라 고치지 않는다
