# S2 구현 보고: 현장 방 문 — 들어가면 닫히고 2분 뒤 열림·일찍 나가기 (UNITY-258)

- 작성: `[S2]` 세션, 2026-10-14
- 입력: `Docs/Specs/Field_Room_Door.md` (origin/main `25467d9`, PR #474)
- 브랜치: `feat/unity-258-room-door`
- 바꾼 파일: **신규** `Assets/Jeong/Scripts/RoomDoor.cs`(+ 배치모드가 만든 `.meta`), **수정** `FieldRoomTimer.cs`·`FieldAim.cs`, 이 보고서, 재현용 시나리오 사본 `Docs/Reviews/2026-10-14_S2_FieldRoomDoor_Scenario.cs.txt`
- 바꾸지 않은 것: `EvidencePickup`·`FieldInteractable`·`ZoneDoor`·`FieldPrompt`·`ScreenFader`·`PlayerController`, 씬·프리팹·`.meta` 텍스트·팀원 폴더·`Server/`. 바꿀 필요가 있다고 본 곳도 없다

## 1. 만든 것·바꾼 것

| 파일 | 한 줄 |
|---|---|
| `RoomDoor.cs` (신규) | 문 하나. `Open(instant)`·`Close(instant)`·`IsOpen`·`IsMoving`·`SetEarlyExitAllowed(bool)`·`event ExitRequested`. 문짝을 로컬 Y 로 돌리고 막이(`blocker`)를 켜고 끈다. 닫을 때 플레이어가 문간에 걸쳐 있으면 미룬다. 닫힌 문 앞(`exitArea`)에서 E 두 번 → `ExitRequested` |
| `FieldRoomTimer.cs` | `RoomEntry.door` 추가. 방 상태 셋(진행 중 / 끝남 / 닫힘). 문이 있는 방은 시간 0·일찍 나가기에 순간이동 없이 문을 열고(끝남), 걸어 나가면 닫는다(닫힘). `Instance`·`InteractionLocked` 공개. 알림 문구 2개 인스펙터 값. 검증 메뉴 `검증: 지금 방 일찍 나가기`, `방 상태 로그` 에 상태·문 |
| `FieldAim.cs` | `CanAim` 에 "끝난 방 안이면 false"(`FieldRoomTimer.Instance.InteractionLocked`). `public bool HasFocus` 추가(방 문이 에임 안내를 먼저 띄우려고 읽는다) |

## 2. 명세 → 시나리오와 코드 위치

줄 번호는 이 브랜치 기준. **P#** 는 4-2 의 배치모드 Play 시나리오 번호(통과한 확인).

### 2-1. `RoomDoor` (명세 3장)

| # | 때 | 동작 | 코드 위치 | Play |
|---|---|---|---|---|
| R1 | 처음(Awake, 또는 그보다 먼저 `Open`·`Close` 가 불림) | 저장된 문짝 회전을 '닫힘' 으로 기억하고 **열린 채로** 시작(막이 끔, 문짝 `openAngle`) | `RoomDoor.cs:236` `EnsureInitialized` (`:245`) | S0 |
| R2 | 연결 누락 | `blocker` 없음·트리거임·BoxCollider 아님, `exitArea` 없음·트리거 아님을 경고 | `:93~115` | — |
| R3 | `Open()` | 미룬 닫기 취소, 막이 **바로** 끔, 문짝 열기(0.5초 ⚠1) | `:166~179` (`:174`) | S7·S12 |
| R4 | `Close()` — 문간에 아무도 없음 | 막이 **먼저** 켜고 문짝 닫기 시작 | `:184~197` → `:213` `TryBeginPendingClose` (`:219`) | S3·S8 |
| R5 | `Close()` — 플레이어 몸이 문간에 걸침(**끼임 방지**) | 닫기를 미루고(`IsOpen` 은 계속 true), 벗어난 프레임에 닫기 시작 | `:195` → `:369` `IsPlayerInDoorway`, 매 프레임 `:126` | S2→S3, S6 |
| R6 | 문짝 움직임 | `MoveTowards`, `Time.unscaledDeltaTime`(조력자 대사 중에도 움직임). `moveSeconds ≤ 0` 이면 바로 | `:249` `UpdateLeaf` | S3 |
| R7 | `instant` | 문짝을 바로 목표 각도로(`EnterField` 의 `Open(true)`) | `:269` `SnapLeaf` | S0·S12 |
| R8 | 일찍 나가기 안내 조건 | 허용됨 · 다 닫힘(미루는 중·움직이는 중 아님) · 점 에임 포커스 없음 · 페이드 중 아님 · 조작이 막히지 않음 · 플레이어가 `exitArea` 안 | `:285` `CanOfferExit` | S4·S5 |
| R9 | 점 에임이 증거·가구를 가리킴 | 문 안내 숨김, E 를 받지 않음, 두 번 누르기 대기 취소 | `:291` (`FieldAim.HasFocus`) | — |
| R10 | 조작 막힘 — UI(`IsBlocked`) 또는 조력자 대사(플레이어 스크립트 꺼짐) | 안내 숨김·E 무시 | `:301` | — |
| R11 | E 첫 번째 | `exitConfirmText` 로 바꾸고 `confirmWindow`(3초 ⚠2) 대기, `unscaledTime` | `:140~146` | — |
| R12 | 대기 시간 지남 | 원래 문구로 | `:138` | — |
| R13 | E 두 번째 | `ExitRequested` 한 번, 바뀐 상태로 안내를 다시 맞춤(받는 쪽이 문을 열고 허용을 끄므로 숨는다) | `:147~154` (`:150`) | S5(이벤트 경로) |
| R14 | 안내 표시 | `FieldPrompt.Show(this, 문구)` — 서식 `{0} [E]` 는 `FieldPrompt` 몫. 문구가 바뀔 때만 부르고, 숨길 때는 자기가 주인일 때만 숨는다 | `:307` `SetPrompt` | — |
| R15 | `exitArea` 판정 | 트리거 이벤트가 아니라 **매 프레임** 캡슐 가운데 점의 `ClosestPoint`(켜질 때 이미 안인 경우 포함) | `:357` `IsPlayerInExitArea` | S4 |
| R16 | 막이 경계 | 꺼진 콜라이더는 `bounds` 가 비므로 **BoxCollider 모양에서 직접 계산**(8 꼭짓점) | `:383` `TryGetBlockerBounds` (`:388`) | S2·S6 |
| R17 | `SetEarlyExitAllowed(false)` | 대기 취소·안내 숨김 | `:200~210` | S5 |
| R18 | 비활성 | 안내 숨김·대기 취소. 문 상태는 그대로(다음 `EnterField` 가 맞춘다) | `:117~121` | — |

### 2-2. `FieldRoomTimer` (명세 4장)

| # | 때 | 동작 | 코드 위치 | Play |
|---|---|---|---|---|
| T1 | 정적 인스턴스 | `Instance`, 둘째는 경고 후 비활성, 도메인 리로드 끔 대비 정적 초기화 | `FieldRoomTimer.cs:142`, `:147~161`, `:163~169` | S0 |
| T2 | 켜짐/꺼짐 | 문마다 `ExitRequested` 구독/해제(방 번호를 담은 처리기) | `:173`·`:182` → `:420~450` | S5·S14 |
| T3 | 현장 진입(`EnterField`) | 모든 방 진행 중, 모든 문 `Open(true)`, 일찍 나가기 끔, `doorBlocker` 끔(지금과 같다) | `:308~338` `ResetRooms` (`:334~335`) | S0·S12 |
| T4 | "방 안" 판정 | 매 프레임 `area.bounds`, **진행 중·끝남** 방을 넣고 닫힘(다 씀) 방만 뺀다 | `:461~477` (`:472`) | S2·S6·S9 |
| T5 | 진행 중 + 방 안 | 문 `Close()`(끼임이면 문이 미룸), 일찍 나가기 켬, 시간 감소(`Time.deltaTime`) | `:345` `UpdateDoors` `:361~363`, `:221~224` | S2·S3 |
| T6 | 진행 중 + 방 밖(들어오기 전, 또는 닫히기 전에 도로 나감) | 문 `Open()`, 일찍 나가기 끔, 시간 그대로 | `:362~363` | S1 |
| T7 | 시간 0 — 문 있는 방, 마지막 아님 | **끝남**: 남은 0, 문 열기, 알림 `roomEndedDoorFormat` ⚠3, 순간이동 없음 | `:229` → `:388` `EndRoom` `:400~406` | S13 |
| T8 | 일찍 나가기(문 E 두 번) — 마지막 아님 | **끝남**: 같은 처리, 알림 `roomLeftFormat` ⚠3 | `:410~418` `HandleExitRequested` → `EndRoom` | S5 |
| T9 | 일찍 나가기를 받는 조건 | 현장 · 끝냄 대기 아님 · 그 방이 진행 중 · 지금 방 | `:412~413` | S5·S14 |
| T10 | 끝남 + 방 안 | 문 열어 둠, 시간 `00:00` **경고 색 고정**(깜빡임 없음) ⚠3, 시간 안 줄어듦, `InteractionLocked = true` | `:214~219`, `:368~371`, `:591`, `:113` | S5·S7 |
| T11 | 끝남 + 방 밖 | 문 `Close()`. **닫기가 실제로 시작되면** 닫힘(다 씀) — 문간에 걸쳐 미루는 동안은 끝남 그대로라 도로 들어오면 다시 열린다 | `:372~381` (`:378`) | S6·S7·S8 |
| T12 | 닫힘(다 씀) | 문 닫힌 채, 다시 들어가도 방으로 안 봄 | `:472` | S9 |
| T13 | 마지막 남은 방(시간 0 또는 일찍 나가기) | 지금처럼 페이드의 검은 순간에 `RequestZone(Interrogation)` + `allEndedText`. 문은 열지 않는다 | `:394~398` → `:480` `BeginRoomEnd` → `:527` | S11·S14 |
| T14 | "마지막" 판정 | 끝남 이상을 소진으로 센다(진행 중인 다른 방이 없으면 마지막) | `:551` `IsLastRoom` | S11·S14 |
| T15 | **문이 없는 방** | 지금 그대로 — 시간 0 → 페이드 → `exitPoint` 로 옮김 + `doorBlocker` 켬. 일찍 나가기 없음 | `:394` `door == null` → `BeginRoomEnd`(바뀌지 않음) → `:542~543` | S10·S14 |
| T16 | 현장을 떠남 | 지금처럼 멈춤·UI 숨김 + 모든 문의 일찍 나가기 끔(여닫힘은 다음 진입이 맞춘다) | `:285~310` (`:303`) | S11 |
| T17 | 줍기 막힘 공개 읽기 | `InteractionLocked` = 현장 · 끝냄 대기 아님 · 지금 방이 끝남 | `:113` | S5·S6·S7·S11 |
| T18 | 검증 메뉴 | `검증: 지금 방 일찍 나가기`(문의 `ExitRequested` 가 부르는 `HandleExitRequested` 를 그대로 부른다, 문 없는 방·끝난 방이면 로그만), `검증: 지금 방 남은 시간 5초로`(끝난 방이면 바꾸지 않음), `검증: 방 상태 로그`(상태 진행 중/끝남/닫힘, 문 열림/닫힘/움직이는 중/없음, 줍기 막힘) | `:737~763`, `:716~734`, `:765~794` | S14 |

### 2-3. `FieldAim` (명세 4-4)

| # | 때 | 동작 | 코드 위치 | Play |
|---|---|---|---|---|
| A1 | 끝난 방 안 | `CanAim` false → 점 숨김·포커스 없음 → 증거·가구가 E 를 받지 않음(`EvidencePickup`·`FieldInteractable` 은 그대로, 이미 '포커스일 때만 E') | `FieldAim.cs:178~179` | S4(가능)·S5(불가) |
| A2 | 관리자 없음(연습 씬) | `FieldRoomTimer` 가 현장에 들어오지 않아 `InteractionLocked` 가 늘 false — 지금 그대로 | `FieldRoomTimer.cs:113` (`inField`) | — |
| A3 | `HasFocus` | 지금 포커스가 있는지(읽기만) | `FieldAim.cs:146` | — |

### 2-4. 문 없는 방 폴백 — main 과 줄 단위 대조

`git diff origin/main -- Assets/Jeong/Scripts/FieldRoomTimer.cs` 에서 문 없는 방이 지나는 줄만 뽑았다. **동작이 바뀐 줄은 없다.**

| 경로 | main `25467d9` | 이 브랜치 | 차이 |
|---|---|---|---|
| 방 판정 | `:271` `… \|\| exhausted[i]) continue;` | `:472` `… \|\| states[i] == RoomState.Spent) continue;` | 문 없는 방은 끝남을 거치지 않아 `exhausted ⇔ Spent` |
| 시간 0 | `:160` `BeginRoomEnd(currentIndex);` | `:229` `EndRoom(currentIndex, false);` → `:394~397` `door == null` 이면 `BeginRoomEnd(index); return;` | 위임만. 그 앞 `door != null` 줄은 문 없는 방에서 건너뜀 |
| 페이드 걸기 | `:279~305` `BeginRoomEnd`·`TryStartRoomEnd` | `:480~506` | 주석 한 줄 외 같음(diff 에 본문 hunk 없음) |
| 검은 순간 | `:314` `exhausted[index] = true;` | `:515` `states[index] = RoomState.Spent;` | 치환 |
| 옮기기·막기 | `:334~346` | `:535~547` | 같음(hunk 없음) |
| 마지막 판정 | `:356` `if (i == index \|\| exhausted[i]) continue;` | `:557` `… \|\| states[i] != RoomState.Active) continue;` | 문 없는 방만 있으면 `Active ⇔ !exhausted` |
| 진입 초기화 | `:244~250` | `:323~329` | `exhausted[i] = false` → `states[i] = Active`. `door` 줄은 문 없는 방에서 건너뜀 |
| 표시 색 | `:390` | `:591~592` | 끝남(문 있는 방만)일 때만 고정 색 — 문 없는 방은 그대로 깜빡임 |
| 매 프레임 | `:144~163` | `:204~232` | `UpdateDoors()`(문 없는 방 건너뜀)와 끝남 분기(문 없는 방은 해당 없음) 추가 |

Play S10(문 없는 방 C: 시간 0 → `exitPoint` 로 이동 + `doorBlocker` 켬 + 다시 방으로 안 봄)과 S12(재진입 때 `doorBlocker` 꺼짐)로도 확인했다.

## 3. 판단한 것

| # | 내용 | 이유 |
|---|---|---|
| J1 | **두 번 누르기를 공용으로 뽑지 않았다.** `RoomDoor` 안에 `ZoneDoor` 와 같은 투(`confirming`·`confirmUntil`·`unscaledTime`, 첫 E → 확인 문구, 시간이 지나면 원래 문구, 두 번째 E → 실행)로 10줄 남짓 | `ZoneDoor` 는 이번 범위에서 바꾸지 않는다(명세·칩 지시). 공용 클래스를 만들어도 한쪽만 쓰면 공용이 아니고 파일만 는다. 공용화는 `ZoneDoor` 를 고칠 수 있는 후속에서 — 지금 두 곳의 모양·시간 값(3초)은 같다 |
| J2 | **에임 안내 우선**: `FieldAim.HasFocus` 를 공개하고, 포커스가 있으면 `RoomDoor` 가 안내를 숨기고 E 를 받지 않으며 두 번 누르기 대기도 취소한다 | `FieldPrompt` 는 주인을 하나만 기억해 둘이 번갈아 덮는다. 문이 스스로 물러나면 겹치지 않는다. 같은 프레임에 증거·가구도 같은 포커스 값(지난 `LateUpdate`)을 보고 E 를 받으므로 **E 가 한쪽에만 간다**. 에임이 놓으면 다음 프레임에 문 안내가 다시 뜬다(한 프레임 공백). 대기 취소는 증거를 줍다가 이어서 E 를 눌러 실수로 나가는 일을 막는다 |
| J3 | **끼임 방지**: 막이 상자 월드 경계를 `closeClearance`(**S2 제안값 0.1 m**, 인스펙터 값)만큼 넓혀 플레이어 `CharacterController` 경계와 겹치면 닫기를 미룬다. 벗어난 프레임에 막이를 먼저 켜고 문짝을 돌린다 | 명세 3장 그대로. 꺼진 콜라이더의 `bounds` 는 비어 있어 BoxCollider 는 모양에서 직접 계산한다(그래서 막이는 BoxCollider 로 — 아니면 경고). 미루는 동안 `IsOpen` 은 true 라 `FieldRoomTimer` 는 그 사이 '닫힘' 으로 넘기지 않고, 플레이어가 도로 들어오면 끝남 그대로 다시 연다(T11, Play S6·S7) |
| J4 | `exitArea` 는 **매 프레임** `ClosestPoint` 로 판정한다(트리거 이벤트를 쓰지 않음). 점은 캡슐 가운데 | `exitArea` 가 `RoomDoor` 와 다른 오브젝트(자식)여도 되고, 명세의 "OnEnable 에서 이미 안이면 직접 판정" 이 따로 필요 없다(매 프레임 본다 — `FieldRoomTimer` 와 같은 이유). 일찍 나가기가 켜진 문(지금 방 하나)만 계산한다. 발끝(피벗 y 0)은 트리거 아랫면에 걸릴 수 있어 가운데로 본다 |
| J5 | `RoomDoor` 는 **열린 채로 시작**한다. 문짝은 닫힌 모양으로 저장한다 | 연습 씬에는 `FieldRoomTimer` 가 돌지 않는데(관리자 없음) 플레이어가 문 앞 복도에서 시작한다(`Field_Structure.md` 5-0). 닫힌 채면 팀원이 방에 못 들어간다. 메인 씬은 `EnterField` 가 어차피 모두 연다 |
| J6 | 문 있는 방의 시간 끝 알림은 **새 인스펙터 값 `roomEndedDoorFormat`** = `"{0} 조사 시간이 끝났습니다 — 문으로 나가세요"` ⚠3. 기존 `roomEndedFormat` 은 문 없는 방(순간이동)용으로 그대로 | 프리팹에 저장된 `roomEndedFormat` 은 코드 기본값을 바꿔도 안 바뀌고, 순간이동 폴백에 "문으로 나가세요" 는 맞지 않는다. `roomLeftFormat` 은 명세 문구 그대로 |
| J7 | **조력자 대사 중에도 일찍 나가기를 막는다** — `PlayerController` 가 꺼져 있어도 막힌 것으로 본다 | `HelperDialogueTrigger` 는 `IsBlocked` 가 아니라 플레이어의 스크립트를 꺼서 멈춘다(`Assets/Sleepyeon/SourceCode/HelperDialogueTrigger.cs:168~`). 명세 조건 "조작이 막히지 않았고" 의 뜻대로. 지금은 다섯 방 트리거를 껐다고 하나(현장 후속) 다시 켤 때를 대비 |
| J8 | 끝난 방의 `00:00` 은 **경고 색 고정**, 일찍 나가도 남은 시간을 0 으로 | 명세 4-2 표(⚠3). 일찍 나간 방도 "그 방 조사는 끝" 이라 같은 모양 |
| J9 | 마지막 방은 문을 열지 않는다(시간 0·일찍 나가기 모두) | 명세 2장 "걸어 나올 필요 없이 바로 심문실". 페이드 0.4초 동안 문이 닫힌 채다 |
| J10 | 현장을 떠날 때 모든 문의 일찍 나가기를 끈다 | 명세 4-5 "문 상태는 다음 `EnterField`" 와 어긋나지 않는 안전장치(여닫힘은 건드리지 않는다). F9·현장 출구 길도 같다 |
| J11 | 끝냄 대기(마지막 방 페이드) 중에는 `UpdateDoors` 를 돌리지 않는다 | 지금 구조(그동안 시간 판정을 하지 않는다)를 그대로 따른다. 그 사이 상태가 바뀌는 길이 없다(일찍 나가기도 `endingIndex` 로 막음) |
| J12 | 진행 중 방의 "밖" 은 `area` 로만 본다(명세 4-2) | 그래서 **`area` 가 문 바로 안쪽까지 덮어야 한다** — 문 앞에 `area` 밖 빈틈이 있으면 거기 선 플레이어를 방 밖으로 보고 문을 연다(명세 "빠져나왔으면 다시 연다" 규칙). 지금 `area` 가 방 안쪽 12 × 8 전부라면 문제없다(벽 두께 0.08). 통합 메모·Play ② 로 확인 |

## 4. 검증

### 4-1. 배치모드 컴파일

- 시작 전 `Get-PSDrive C` 여유 **106 GB**(10 GB 이상). 끝난 뒤 약 102 GB
- `Unity.exe(2022.3.62f3) -batchmode -quit -nographics -projectPath <워크트리> -logFile <로그>`, 모두 `Wait-Process` 로 종료까지 기다림
  - 1회차(워크트리에 `Library` 가 없어 전체 임포트): 종료 코드 0, `Exiting batchmode successfully`, `Csc … Assembly-CSharp.dll` 실제 컴파일(CacheHit 아님). **`error CS` 0건**
  - 2·3회차: 임시 시나리오를 넣고 Play(4-2) — 그 사이 `RoomDoor.cs` 를 한 줄 고쳐 다시 컴파일됨. `error CS` 0건
  - **최종(임시 파일을 지운 최종 소스)**: 종료 코드 0, `Csc … Assembly-CSharp.dll` 실제 재컴파일, **`error CS` 0건**. 세 파일에 대한 `warning CS` 없음
  - `Library/ScriptAssemblies/Assembly-CSharp.dll` 에 `RoomDoor`·`ExitRequested`·`SetEarlyExitAllowed`·`TryBeginPendingClose`·`IsPlayerInDoorway`·`CanOfferExit`·`closeClearance`·`InteractionLocked`·`HasFocus`·`HandleExitRequested`·`UpdateDoors`·`DebugEarlyExitCurrentRoom`·`roomEndedDoorFormat`·`roomLeftFormat`·`RoomState` 가 있고, 임시 클래스 `RoomDoorScenario` 는 없음을 확인
- 임포트가 바꾼 `.vscode/settings.json`·`ProjectSettings/ShaderGraphSettings.asset` 은 `git restore` 로 되돌렸다(커밋에 없음)

### 4-2. 배치모드 Play 시나리오 (명세 7장 '필수 아님' — 했다)

워크트리에 커밋하지 않는 임시 스크립트 둘(`Assets/_S2Temp/RoomDoorScenario.cs`·`Editor/RoomDoorScenarioLauncher.cs`)을 넣고 `-batchmode -executeMethod RoomDoorScenarioLauncher.Run` 으로 빈 씬에서 Play. 런타임에 실제 `GameFlowManager`(구역 Field·Interrogation)·`FieldRoomTimer`·`FieldAim`·`RoomDoor` 둘(방 A·B)·문 없는 방 C·실척 플레이어 캡슐(r 0.3·h 1.8)을 만들어 플레이어를 옮겨 가며 확인했다. 키 입력은 넣을 수 없어 E 두 번은 `ExitRequested` 를 직접 내서 그 뒤 경로를 봤다.

**결과: 50 / 50 통과, 종료 코드 0.** (첫 실행은 시간을 0.01초로 두어 배치모드의 짧은 프레임에서 0 이 안 돼 S10 이후가 연쇄로 실패했다 — 시나리오 값을 0 으로 고쳐 다시 돌림. 코드 변경 없음)

| P# | 확인 |
|---|---|
| S0 | 현장 진입: 구역 Field, 문 A·B 열림(즉시)·막이 꺼짐·문짝 90°, `FieldRoomTimer.Instance` |
| S1 | 복도: 지금 방 없음, 문 열림, 일찍 나가기 꺼짐 |
| S2 | 문간에 걸친 채 방 안: 지금 방 A, **닫기 미룸**(열림 유지·막이 꺼짐) |
| S3 | 문간을 벗어남: 막이 켬·닫기 시작 → 0.7초 뒤 다 닫힘(0°), 일찍 나가기 켬, 시간 줄어듦 |
| S4 | `exitArea` 밖이면 안내 없음, 안이면 안내 조건 성립. 에임 가능 |
| S5 | `ExitRequested` → 끝남, 문 열림·막이 꺼짐, 일찍 나가기 꺼짐, **줍기 막힘·에임 불가**, 남은 0 |
| S6 | 문간으로 나감(area 밖): 닫기 미룸, 끝남 유지, 줍기 막힘 풀림 |
| S7 | 도로 들어옴: 다시 열림(미룸 취소), 줍기 막힘 |
| S8 | 복도로 나감: **닫힘(다 씀)**, 문 닫힘·막이 켬 |
| S9 | (억지로) 닫힌 방 안에 놓아도 방으로 안 봄 |
| S10 | **문 없는 방 C**: 시간 0 → `exitPoint` 로 이동 + `doorBlocker` 켬 + 소진(지금 동작) |
| S11 | 마지막 방 B 시간 0 → 문 열지 않고 바로 심문실, 현장 떠남, 줍기 막힘 아님 |
| S12 | 다시 현장(다시 하기와 같은 길): 문 모두 열림(즉시)·문짝 90°, 모든 방 진행 중, `doorBlocker` 꺼짐 |
| S13 | 문 있는 방 시간 0(마지막 아님): 끝남·문 열림·**순간이동 없음** → 나가면 닫힘 |
| S14 | 마지막 방에서 `검증: 지금 방 일찍 나가기` → 바로 심문실 |

**못 본 것**: 실제 키 입력(E 두 번·3초 대기), 막이가 실제로 몸을 막는지(이동은 순간 이동으로만), 점 에임과 문 안내가 겹칠 때의 화면 — 통합 Play ②③⑦⑨ 몫. 재현용 사본은 `Docs/Reviews/2026-10-14_S2_FieldRoomDoor_Scenario.cs.txt`(쓰는 법이 머리에 있다).

### 4-3. 남은 임시 파일 (차단 — 사용자 수동 삭제 요청)

임시 `.cs` 둘은 지웠다. `.meta` 를 지우려 하자 권한이 막았다 — 차단 문구:

> `remove-item targeting 'C:/Unity/Workspace/CrimeScene/.claude/worktrees/focused-chaplygin-0e7510/Assets/_S2Temp/Editor/RoomDoorScenarioLauncher.cs.meta' was blocked. For security, Claude Code may only access files in the allowed working directories for this session: 'C:\Unity\Workspace\CrimeScene\.claude\worktrees\focused-chaplygin-0e7510'.`

우회하지 않았다. 최종 컴파일 때 Unity 가 짝 잃은 스크립트 `.meta` 둘을 스스로 정리했고(로그 "A meta data file (.meta) exists but its asset … can't be found"), **남은 것은 빈 폴더와 그 `.meta`** 다. 모두 추적되지 않는 파일이라 커밋·PR 에 없다.
- `Assets/_S2Temp/` (안에 빈 `Editor/` 와 `Editor.meta`)
- `Assets/_S2Temp.meta`

→ **사용자가 이 워크트리에서 `Assets/_S2Temp` 폴더와 `Assets/_S2Temp.meta` 를 지워 주면 된다**(워크트리를 정리할 때 같이 지워도 된다).

## 5. 통합 메모 (명세 6장 + 이 구현에서 필요한 것)

**문간마다** (`Assets/Jeong/Prefabs/Field.prefab`, 에디터로). 문간 자리는 지금 `rooms[i].doorBlocker`(문 통로 0.95 × 2.3 상자)와 같은 곳이다 — 북쪽 세 방(대기실·짐 보관소·숙소)은 방 남쪽 벽(z = +2), 남쪽 두 방(심사 사무실·프레스룸)은 방 북쪽 벽(z = −2)

| 만들 것 | 어디에·어떻게 | `RoomDoor` 필드 |
|---|---|---|
| 문 루트 + `RoomDoor` | 문간 가운데. 이름 예 `Door_room_keep` | — |
| 문틀 + 문짝 | `Door_1.fbx`(사무실 문·현장 출구 문과 같은 것). 문짝은 **경첩 축에 피벗을 둔 부모 Transform** 아래에 두고, 그 부모를 **닫힌 모양으로 저장**한다(코드가 시작 때 그 회전을 '닫힘' 으로 기억하고 엽니다). **문짝에는 콜라이더를 두지 않는다**(막는 것은 막이 하나 — 도는 콜라이더가 플레이어를 밀지 않게. fbx 에 MeshCollider 가 있으면 끈다) | `leaf` ← 그 부모 |
| 여는 쪽 | 문짝이 열린 각도에서 통로·방 안 가구·방 표지판·증거 트리거를 가리지 않게 문간마다 본다. 반대쪽으로 열려면 **`openAngle` 을 음수로**(예 −90) | `openAngle` (⚠1 기본 90) |
| 막이 | 문간을 꽉 막는 **BoxCollider(솔리드, 트리거 아님)** 0.95 × 2.3, 두께 0.2 정도, 렌더러 없음. **BoxCollider 여야 끼임 방지가 동작한다**(아니면 경고). 켜고 끄는 것은 코드 — 꺼 둬도 켜 둬도 된다(시작 때 끈다) | `blocker` |
| 일찍 나가기 자리 | 방 **안쪽** 문 앞 약 1 × 2 × 1 **트리거**(바닥 y 0 부터 2 m), 문 벽에 붙여 방 쪽으로. **방 타이머 `area` 안에 들어가야 한다**. `Ignore Raycast` 레이어 권장 | `exitArea` |
| 플레이어 | 비워 둔다(`Player` 태그로 찾음) | `player` |
| 문구·시간 | 그대로(⚠2 `방에서 나가기`·`한 번 더 누르면 나가기 — 이 방 조사는 끝`·3초) | `exitPromptText`·`exitConfirmText`·`confirmWindow` |
| 끼임 여유 | 그대로 0.1 m. 문간에 서 있는데 문이 닫히면(Play ⑦) 키운다 | `closeClearance` |

**`FieldRoomTimer`** (`Field/FieldUI`)
- `rooms[i].door` ← 그 방 `RoomDoor`. `exitPoint`·`doorBlocker` 는 **그대로 둔다**(폴백 — 문이 연결된 방에서는 쓰이지 않는다)
- **`area` 가 문 바로 안쪽까지 덮는지** 확인(J12). 문 앞에 빈틈이 있으면 그 자리에서 문이 열려 2분 안에 나갈 수 있다 — Play ② 로 본다
- 새 문구 두 개는 코드 기본값 그대로(⚠3): `roomEndedDoorFormat` `{0} 조사 시간이 끝났습니다 — 문으로 나가세요`, `roomLeftFormat` `{0} 조사를 마쳤습니다 — 문으로 나가세요`. 기존 `roomEndedFormat` 은 문 없는 방용이라 손대지 않는다
- 현장 진입 안내(`FieldEntryGuide`) 5줄 — 명세 5장 ⚠4

**Play 확인** — 명세 6장 ①~⑩ 그대로. 메서드 경로: `FieldRoomTimer` 우클릭 `검증: 지금 방 일찍 나가기` · `검증: 지금 방 남은 시간 5초로` · `검증: 방 상태 로그`(상태·문·줍기 막힘). 더 볼 것:
- 문 앞에서 증거·가구를 가리키면 문 안내가 숨고 그 안내가 뜨는지, 시선을 돌리면 `방에서 나가기 [E]` 로 돌아오는지(J2)
- 증거를 가리킨 채 E 를 눌렀을 때 문이 '한 번 더' 로 바뀌지 않는지(E 가 한쪽에만)
- 끝난 방 안: 점이 사라지고 증거·가구에 E 가 안 먹는지, 타이머 `00:00` 빨강 고정

**연습 씬**: 문이 열린 채라 지금처럼 드나들 수 있다(J5). 일찍 나가기 안내는 뜨지 않는다(`FieldRoomTimer` 가 돌지 않는다).

## 문서 영향

- `Docs/Specs/Field_Flow_Timer.md` 5-2 4번 "아니면 → 검은 순간에 플레이어를 `exitPoint` 로 옮기고 `doorBlocker` 를 켠다" — 문이 연결된 방은 순간이동 없이 문이 열린다(끝남 → 나가면 닫힘)로 바뀐다. 문이 없는 방만 그대로(통합 뒤)
- `Docs/Specs/Field_Aim.md` 3장 매 프레임 1번 — 점을 숨기는 조건에 "끝난 방 안(`FieldRoomTimer.InteractionLocked`)" 추가, 공개 읽기 `HasFocus` 추가
- `Docs/Specs/Field_Room_Door.md` 자체 — S2 가 더한 것을 반영할지 브레인 판단: `RoomDoor.closeClearance`(0.1 m 인스펙터 값), 처음 열림으로 시작(J5), `exitArea` 매 프레임 판정(J4), `IsOpen` 은 닫기를 미루는 동안 true, 조력자 대사 중 막힘(J7), 새 인스펙터 값 `roomEndedDoorFormat`(J6), `FieldAim.HasFocus`(J2)
- `Docs/202_interrogation.md` 스크립트 표 — `RoomDoor` 한 줄 추가, `FieldRoomTimer`(공개 `Instance`·`InteractionLocked`, `RoomEntry.door`, 알림 문구 2개, 검증 메뉴), `FieldAim`(`HasFocus`) 갱신
- `Docs/SUMMARY.md` 현장 타이머·흐름 연결 줄 — "0 이면 페이드 뒤 그 방 문 앞 복도로 내보내고 문을 막는다" 가 통합 뒤 "들어가면 문이 닫히고 2분 뒤 열림, 문 앞 E 두 번으로 일찍 나가기" 로
- `Docs/Planning/남은작업_2026-10-27.md` 33줄 현장 방 문 — 통합 뒤 완료
- `Docs/100_game_design.md`·`201_common.md` — 현장 구성 표에 방 문이 들어가는지는 통합 보고서에서
