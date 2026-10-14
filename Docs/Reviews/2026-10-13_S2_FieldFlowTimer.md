# S2 구현 보고: 흐름 연결 — 오프닝 출구 · 현장 방별 2분 · 현장 출구 (UNITY-97)

- 작성: `[S2]` 세션, 2026-10-13
- 입력: `Docs/Specs/Field_Flow_Timer.md` (origin/main `f47319d`)
- 브랜치: `feat/unity-97-field-flow`
- 바꾼 파일: **신규** `Assets/Jeong/Scripts/ScreenFader.cs`·`ZoneDoor.cs`·`FieldRoomTimer.cs`(+ 에디터가 만든 `.meta` 셋), 이 보고서
- 기존 스크립트·씬·프리팹·팀원 폴더·`Server/`: 바꾸지 않음. `GameFlowManager` 는 공개 API(`Instance`·`Current`·`OnZoneChanged`·`RequestZone`)만 쓴다
- 병렬 작업 파일(`FieldPrompt`·`EvidencePickup`·`FieldInteractable`·`FieldAim`·`PlayerController`·`RoundBreakPanel`·`DemoSkip`·`EndingPlayer`): 건드리지 않음. `FieldPrompt.Show/Hide`·`PlayerController.IsBlocked` 는 호출만 한다

## 1. 만든 것

| 파일 | 한 줄 |
|---|---|
| `ScreenFader.cs` | 화면을 검게 덮었다 걷는 공용 페이드. `Instance`·`IsFading`·`FadeOutIn(atBlack)`. 시간은 `unscaledDeltaTime` |
| `ZoneDoor.cs` | 트리거 안에서 E → 페이드의 검은 순간에 `RequestZone(target)`. 잠금(`startLocked`/`Unlock()`), 두 번 누르기(`confirmTwice`), 자기 안내 UI 또는 `FieldPrompt` |
| `FieldRoomTimer.cs` | 현장 방별 2분. 매 프레임 `area.bounds` 로 지금 방 판정, 방 안에서만 시간 감소, 0 이면 문 앞 복도로 + 문 막기, 다섯 방 소진이면 심문실로. 검증 메뉴 2개 |

## 2. 명세 → 시나리오와 코드 위치

줄 번호는 이 브랜치 기준.

### 2-1. `ScreenFader` (명세 3장)

| # | 때 | 동작 | 코드 위치 |
|---|---|---|---|
| F1 | 씬 시작 | 알파 0, `raycastTarget = false` (검게 저장돼 있어도) | `ScreenFader.cs:41` `Awake` → `SetAlpha(0)` (`:145`, `raycastTarget = IsFading` `:152`) |
| F2 | 둘째 인스턴스 | 경고 후 `enabled = false` | `:41~49` |
| F3 | 도메인 리로드 끔 | `Instance` 를 매 실행 초기화 | `:36` `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]` |
| F4 | `FadeOutIn` 이 페이드 중에 불림 | 아무것도 안 하고 `false` | `:85` |
| F5 | 정상 페이드 | 클릭 막기 → 검게(`outSeconds`) → `atBlack` → 머묾(`holdSeconds`) → 밝게(`inSeconds`) → 클릭 통과 | `:98~` `FadeRoutine`, 시간은 모두 `Time.unscaledDeltaTime` |
| F6 | `atBlack` 이 예외 | 콘솔에 예외를 남기고 밝히기까지 진행 | `:107` → `:156` `InvokeSafely` (try/catch + `Debug.LogException`) |
| F7 | `fadeImage` 가 비었거나 페이드 오브젝트가 꺼져 있음 | `atBlack` 만 바로 부르고 `true` | `:87~91` |
| F8 | 페이드 도중 컴포넌트가 꺼짐 | 투명·클릭 통과로 되돌리고 경고 | `:69~77` `OnDisable` |
| F9 | `Instance` 가 null (연습 씬) | 부르는 쪽이 `atBlack` 을 바로 부른다 | `ZoneDoor.cs:182~187`, `FieldRoomTimer.cs:295~302` |

### 2-2. `ZoneDoor` (명세 4장)

| # | 때 | 동작 | 코드 위치 |
|---|---|---|---|
| D1 | isTrigger 콜라이더 없음 | `ZoneTriggerVolume` 과 같은 투로 경고 | `ZoneDoor.cs:62~71` (막는 콜라이더가 같이 붙어도 isTrigger 인 것을 고름, `ResolveTriggerCollider`) |
| D2 | `Player` 태그가 들어옴/나감 | 안내 표시/숨김, 두 번 누르기 대기 취소 | `:90~104` |
| D3 | 구역 재진입으로 켜질 때 이미 트리거 안 | 직접 판정해 안내 | `:73~80` → `IsPlayerInsideTrigger`(`ClosestPoint`, `EvidencePickup` 과 같은 방식) |
| D4 | 안내 문구 — 자기 UI | `promptFormat`(`"{0} [E]"` ⚠3) 으로 `현장으로 출발 [E]` | `:222~` `SetPrompt` → `FormatPrompt` (`:269`) |
| D5 | 안내 문구 — 자기 UI 가 둘 다 빔 | `FieldPrompt.Show(this, promptText)` / 자기가 띄운 것만 `Hide(this)` | `SetPrompt` 의 `FieldPrompt` 분기 |
| D6 | 잠김(`startLocked`) | 안내도 E 도 없음 | `:117` `IsLocked` return, `RefreshPrompt`(`:210`) 가 숨김 |
| D7 | `Unlock()` | 풀고, 이미 트리거 안이면 바로 안내. 다시 잠그는 API 없음 | `:151~161` |
| D8 | E — 조작이 막힘(`PlayerController.IsBlocked`, 플레이어에서 `GetComponentInParent`) | 무시 | `:129~130` |
| D9 | E — 페이드 중 | 무시 | `:133~134` |
| D10 | E — `confirmTwice` 첫 번째 | `confirmText` 를 띄우고 `confirmWindow` 동안 대기 | `:136~142` |
| D11 | 대기 시간 지남 | 원래 문구로 | `:120~124` (`unscaledTime`) |
| D12 | E — 갈 차례 | 안내 숨김 → `ScreenFader.FadeOutIn(() => RequestZone(target))` | `:144` → `:164~` `Go` (`:178`, `:189`) |
| D13 | 관리자 없음 | 경고 한 줄, 페이드도 걸지 않음 | `:166~170` |
| D14 | 요청이 무시됨(zones 에 없는 구역)·다른 페이드와 겹침 | 안내를 되살려 다시 E 를 받음 | `:189~` / `:197` `FinishTransition` |
| D15 | 페이드가 도중에 꺼져 검은 순간이 안 옴 | 다음 프레임에 대기 상태를 풀어 문이 멈춘 채 남지 않음 | `:108~115` |
| D16 | 비활성(구역 전환) | 안내 숨김·대기 취소 | `:82~88` |

### 2-3. `FieldRoomTimer` (명세 5장)

| # | 때 | 동작 | 코드 위치 |
|---|---|---|---|
| T1 | 관리자 없음(연습 씬) | 구독 안 함, UI 숨김, 시간 안 감 | `FieldRoomTimer.cs:106~111` `Awake` 에서 숨김, `:170~175` `TrySubscribe` 가 null 이면 끝, `:132` `inField` 가 false |
| T2 | 관리자가 늦게 깨어남 | `Update` 에서 지연 구독, 그때 이미 Field 면 바로 시작 | `:128`, `:180~181` |
| T3 | 현장에 들어옴(`OnZoneChanged` 다음 = Field, 또는 켜질 때 이미 Field) | 방 모두 `roomSeconds`·소진 아님·`doorBlocker` 끔, `playerSpawn` 으로 이동 | `:191~195` → `:198~213` `EnterField` → `:230~253` `ResetRooms`, `:212` `MovePlayer` |
| T4 | 플레이어 이동 | `CharacterController` 를 껐다 옮기고 원래대로. 방향은 수평(y 회전)만 | `:484~` `MovePlayer` |
| T5 | 매 프레임 지금 방 | 소진되지 않은 방 중 `area.bounds.Contains(플레이어)` 인 첫 방. 트리거 이벤트 안 씀 | `:144` → `:260~276` `FindCurrentRoom` (`:272`) |
| T6 | 방 안 | 그 방 시간 감소(`Time.deltaTime`) + UI 보임 | `:152~155`, `:163` `ShowRoom` |
| T7 | 복도 | UI 숨김, 시간 그대로 | `:145~150` |
| T8 | 표시 | `mm:ss`, 초는 올림(`02:00` → `01:59`), `roomLabel` = `displayName` | `:379~` `ShowRoom` (`:388` `CeilToInt`) |
| T9 | `warnSeconds` 이하 | `blinkPeriod` 마다 `warnColor` ↔ `normalColor` | `:390` + `IsBlinkOn`(`unscaledTime`) |
| T10 | `pauseWhileBlocked` 켬 + 막힘 | 줄지 않음 (기본 꺼짐 ⚠5) | `:152` |
| T11 | 방 시간 0 | 그 방을 끝냄 대기로 두고 알림, 페이드를 건다. 검은 순간까지 `00:00` 을 보임 | `:157~161` → `:279` `BeginRoomEnd` → `:288` `TryStartRoomEnd` |
| T12 | 검은 순간 — 마지막 남은 방 | 소진 표시, 알림 "모든 방 조사를 마쳤습니다" ⚠4, `RequestZone(Interrogation)` | `:308~` `ApplyRoomEnd`, `:326` |
| T13 | 검은 순간 — 아니면 | 소진 표시, `exitPoint` 로 이동, `doorBlocker` 켬, 알림 "<방 이름> 조사 시간이 끝났습니다" ⚠4 | `:314`, `:341~342` |
| T14 | 페이드 중 같은 처리 두 번 | 끝냄 대기(`endingIndex`) 동안은 시간 판정을 하지 않고, 다른 페이드와 겹쳐 `FadeOutIn` 이 `false` 면 다음 프레임에 다시 건다 | `:135~142`, `:304` |
| T15 | 소진된 방 | 다시 들어가도 지금 방으로 안 봄(시간·UI 없음) + 문이 막힘 | `:271` `exhausted[i]` 건너뜀, `:342` |
| T16 | 현장을 떠남(`OnZoneChanged` 이전 = Field, 또는 Field 가 꺼짐) | 멈추고 UI·알림 숨김. 초기화는 다음 진입 때 | `:118~123` `OnDisable`, `:193`, `:216~228` `LeaveField` |
| T17 | 떠나는 길이 무엇이든(시간 소진·`ZoneDoor`·F9) | 같은 처리. 늦게 온 페이드 콜백은 방문 번호로 버림 | `:311` `startedVisit != visit` |
| T18 | 공개 읽기 | `CurrentRoomId`(복도면 null) · `RemainingInCurrentRoom`(복도면 0) | `:82`, `:85` |
| T19 | 검증 메뉴 | `검증: 지금 방 남은 시간 5초로` · `검증: 방 상태 로그`, Play 중에만 | `:508~`, `:523~` |

**호출 경로 확인(읽기만)**
- 구역 전환 순서(`GameFlowManager.cs:186~215` `Enter`): roots 를 켜고 → 플레이어를 켜고 → `Current` 갱신 → `OnZoneChanged`. 그래서 `FieldRoomTimer.OnEnable` 의 구독이 이벤트보다 먼저고, `EnterField` 때 Field 플레이어는 이미 켜져 있어 `Player` 태그로 찾힌다(T3)
- 떠날 때는 `DeactivateRoots`(`:244~260`) 가 Field 를 먼저 끄므로 `FieldRoomTimer` 는 이벤트를 받지 못하고 `OnDisable` 로 떠남을 처리한다(T16)
- F9(UNITY-248)는 `GoInterrogation()` → `RequestZone` 이라 같은 길이다(T17)

## 3. 판단한 것

| # | 내용 | 이유 |
|---|---|---|
| J1 | 방 시간은 `Time.deltaTime`(배율 적용)으로 줄인다. 페이드·깜빡임·알림·두 번 누르기 대기는 `unscaledTime` | 김서연 `HelperDialogueTrigger` 가 방 입구에서 조력자 대사 동안 `Time.timeScale = 0` 으로 멈춘다(`Assets/Sleepyeon/SourceCode/HelperDialogueTrigger.cs:61`). 그 동안 방 시간이 줄면 대사를 듣는 사이 시간을 잃는다. ⚠5(UI 가 열린 동안)는 별개로 기본 '멈추지 않음' 그대로 |
| J2 | `atBlack` 예외는 try/**catch** + `Debug.LogException` | 코루틴 안에서는 try/finally 만으로는 예외가 코루틴을 끝내 버려 밝히기가 안 된다. catch 로 잡아 콘솔에 남기고 페이드는 끝까지 간다(명세 "검은 채 멈추지 않게"의 뜻대로) |
| J3 | 자기 안내 UI 문구 모양을 인스펙터 값 `promptFormat = "{0} [E]"` 로 뺐다 (⚠3 제안값 그대로) | 키나 모양을 바꿀 때 코드가 아니라 값만 고치면 된다(즉석 조정 D 대상이 될 수 있게). 에임 명세 `FieldPrompt.format` 과 같은 꼴. 두 번 누르기 문구도 같은 모양(`한 번 더 누르면 이동 [E]`) |
| J4 | 알림 문구 둘을 인스펙터 값으로 뺐다(`roomEndedFormat` `"{0} 조사 시간이 끝났습니다"`, `allEndedText` `"모든 방 조사를 마쳤습니다"`, ⚠4 제안 문구 그대로) | ⚠4 가 문구까지 확인 대상이라 코드 수정 없이 바꿀 수 있게 |
| J5 | 방 끝 알림은 **시간 0 순간에 띄우고 검은 순간에 다시 띄워** 표시 시간을 검은 순간부터 다시 잰다 | 화면이 어두워지는 이유가 바로 보이고, 밝아진 뒤에도 `noticeSeconds − (hold + in)` ≈ 2초 읽힌다 |
| J6 | **마지막 방의 알림은 거의 보이지 않는다** — 검게 되는 0.4초 동안만 보이고, 심문실로 넘어가며 Field 가 꺼질 때 같이 숨는다 | 명세 5-2 의 "검은 순간에 RequestZone" 과 "떠날 때 알림 숨김" 을 그대로 따랐다. 보이게 하려면 전환 전에 기다리거나 알림을 상시 캔버스에 두는 후속이 필요하다 — **브레인 판단** |
| J7 | 시간 0 → 검은 순간까지(약 0.4초) 타이머는 `00:00` 빨강으로 남긴다 | 끝나는 순간을 보여 주고, 그 사이 같은 방 처리가 두 번 일어나지 않게 '끝냄 대기' 하나로 묶었다(T14) |
| J8 | `exitPoint` 가 비었으면 옮기지 않고 **문도 막지 않는다**(경고) | 옮기지 않은 채 문을 막으면 플레이어가 방 안에 갇힌다. 그 방은 소진 처리돼 다시 시간이 돌지는 않는다 |
| J9 | "마지막 남은 방"은 `area` 가 있는 방 중 소진되지 않은 것이 이 방 하나뿐인 경우 | `area` 가 빈 항목은 들어갈 수 없어 영원히 소진되지 않으므로, 그것 때문에 심문실로 못 가는 일을 막는다(빈 `area` 는 진입 때 경고) |
| J10 | 플레이어는 `Player` 태그(또는 `player` 필드)에서 `GetComponentInParent<CharacterController>()` 가 붙은 오브젝트를 옮기고 판정한다 | 태그가 자식에 있어도 이동의 주인을 옮긴다. 이동은 수평 방향만 맞추고 카메라 위아래(pitch)는 그대로 둔다 — `PlayerController.SetVerticalRotation` 은 `Start` 전(구역 진입 직후)에 부르면 `cameraTransform` 이 null 이라 쓰지 않았다 |
| J11 | `ZoneDoor` 는 관리자가 없으면 페이드도 걸지 않는다 | 검게 됐다 아무 일 없이 밝아지는 것보다 경고 한 줄만 남기는 편이 덜 헷갈린다 |
| J12 | 페이드가 도중에 꺼져 검은 순간 콜백이 오지 않으면, `ZoneDoor` 는 대기를 풀고 `FieldRoomTimer` 는 페이드를 다시 건다 | 상시 캔버스라 드문 일이지만, 일어나면 문이 영영 E 를 안 받거나 타이머가 `00:00` 에 멈춘다 |
| J13 | `FieldAim`(UNITY-250)과의 관계: `ZoneDoor` 는 에임 대상으로 등록하지 않는다 | 명세 4장 "현장 출구는 에임 대상이 아니다". `FieldPrompt` 는 주인 하나만 기억하므로, 출구 트리거 안에서 에임이 다른 대상을 잡았다 놓으면 출구 안내가 사라질 수 있다 — 출구를 증거·가구에서 떨어진 복도 끝에 두면 생기지 않는다(통합 메모) |

## 4. 검증

### 4-1. 배치모드 컴파일

- `Unity.exe(2022.3.62f3) -batchmode -quit -nographics -projectPath <워크트리> -logFile <로그>`, 두 번 실행하고 각각 `Wait-Process` 로 종료까지 기다림
  - 1회차(워크트리에 `Library` 가 없어 전체 임포트): 종료 코드 0, `Exiting batchmode successfully`. 세 스크립트 임포트(`Start importing Assets/Jeong/Scripts/ScreenFader.cs` 등)와 `Csc ... Assembly-CSharp.dll` 재컴파일 확인. **`error CS` 0건**
  - 2회차(최종 소스 그대로): 종료 코드 0, `Exiting batchmode successfully`, Bee 가 `ScriptAssemblies` 를 최신으로 판단(Csc 없음) — 1회차 어셈블리가 최종 소스로 만들어졌다는 뜻. **`error CS` 0건**
  - `Library/ScriptAssemblies/Assembly-CSharp.dll` 에 `ScreenFader`·`ZoneDoor`·`FieldRoomTimer`·`RoomEntry` 와 마지막에 고친 메서드(`IsFaderBusy`·`TryStartRoomEnd`·`FinishTransition`) 이름이 들어 있음을 확인
- 에디터가 건드린 `.vscode/settings.json`·`ProjectSettings/ShaderGraphSettings.asset`·seo 머티리얼 4개(`crime_tape_01`·`handbag_01`·`phone_01`·`phone_02.mat`)는 `git restore` 로 되돌렸다(커밋에 없음). 새 `.meta` 셋은 에디터가 만든 것 그대로 커밋한다

### 4-2. 하지 않은 것

- EditMode 테스트 — 명세 8장대로 `Assets/Jeong` 에 테스트 어셈블리를 새로 만들지 않았다
- Play Mode — 워크트리에 에디터가 없다. 명세 7장 Play 확인은 통합 몫

## 5. 통합 메모 (명세 7장 + 이 구현에서 필요한 것)

**페이드**
- `GameManager` 아래 상시 켜진 Screen Space Overlay 캔버스(정렬 순서를 다른 캔버스보다 높게) + 전체 화면 검은 `Image`(알파 0) + `ScreenFader`. `ScreenFader.fadeImage` ← 그 `Image`
- 캔버스에 `GraphicRaycaster` 가 있어야 페이드 중 클릭 막기가 먹는다

**오프닝 출구** (`Assets/Main/Office Room.prefab`)
- 사무실 문 앞 바닥에 트리거 상자(`BoxCollider` isTrigger) + `ZoneDoor`: `target = Field`, `promptText = 현장으로 출발`, `startLocked = false`(명세 4장 — 전화 신호 연결 전까지)
- 상자 높이는 플레이어 피벗이 들어갈 만큼(바닥부터 2 m 정도). 재진입 판정(`ClosestPoint`)이 플레이어 **피벗 위치**로 보기 때문이다
- 사무실 캔버스에 작은 안내 UI(전화 안내 패널과 겹치지 않게) → `promptRoot`(켜고 끌 오브젝트)·`promptLabel`(TMP_Text). 처음엔 꺼 둬도 된다(코드가 켠다)

**현장** (`Assets/Jeong/Prefabs/Field.prefab`, 에디터로)
- `Field/FieldUI` 에 `FieldRoomTimer`
  - 타이머 UI(명세 2장 그림): 화면 위 가운데 `timerRoot` 아래 `timeLabel`(크게)·`roomLabel`(둘째 줄). 처음엔 꺼 둬도 된다
  - 알림 라벨 `noticeLabel`(선택). 코드가 그 오브젝트를 켜고 끈다
  - `rooms` 5개: `roomId`·`displayName`·`area`·`exitPoint`·`doorBlocker`
    - `area`: 방 안쪽 12 × 8 × 3 트리거 상자(`Field_Structure.md` 4장 중심 좌표), **벽·문틀 안쪽으로, 복도에 삐져나오지 않게**. 판정은 플레이어 피벗 위치가 `bounds` 안인가이므로 높이는 바닥(y 0)부터 덮는다. `Ignore Raycast` 레이어를 권한다(물리 광선이 큰 트리거에 맞지 않게)
    - `exitPoint`: 문 앞 복도, 복도 쪽을 봄. **문 벽에서 0.8 m 이상** 떨어뜨린다 — 옮긴 직후 켜지는 `doorBlocker` 와 플레이어 캡슐이 겹치지 않게
    - `doorBlocker`: 문 통로 0.95 × 2.3 을 막는 솔리드 상자(렌더러 없어도 됨), **꺼 둔다**
  - `playerSpawn`: 지금 플레이어 시작 자리 `(−16, 0, 0)`(Field 로컬), 동쪽을 봄
  - `player` 는 비워 둔다(`Player` 태그로 찾는다)
- **현장 출구**: 복도 서쪽 끝에 트리거 상자 + `ZoneDoor`: `target = Interrogation`, `promptText = 수사 마치고 심문실로`, `confirmTwice = true` ⚠2. `promptRoot`·`promptLabel` 은 **비워 둔다**(`FieldPrompt` 를 쓴다)
  - 트리거가 `playerSpawn` 을 **덮지 않게**(시작하자마자 출구 안내가 뜨지 않게) — 예: 시작 자리보다 서쪽, 복도 끝 벽 앞
- `GameFlowManager.zones` 에 Field 구역이 있는지 확인(없으면 등록), `startZone = Opening`(명세 6장, 인스펙터 값)
- 조력자 대사 트리거(`room_*_Trigger`)는 건드리지 않는다

**Play 확인** — 명세 7장 1~7 그대로. 메서드 경로: `FieldRoomTimer` 우클릭 `검증: 지금 방 남은 시간 5초로` · `검증: 방 상태 로그`

**함께 볼 것 (이 작업이 만든 문제는 아니지만 새로 드러나는 길)**
- `pauseWhileBlocked` 기본이 꺼짐(⚠5)이라 **수첩을 연 채 마지막 방 시간이 0** 이 되면 수첩이 열린 채 심문실로 넘어간다. `Game_Flow_Manager.md` 9장 5번의 미결("구역 전환 때 열린 수첩을 닫을지 — `UIFocus.ReleaseAll` 뒤 다음 프레임에 `NotebookToggle.SyncFocus` 가 다시 잡아 새 플레이어가 막힌다")이 이 길로 실제로 일어날 수 있다. Play 확인 때 한 번 보고, 막히면 브레인에 넘긴다. `ZoneDoor` 는 막혀 있으면 E 를 받지 않으므로 이 길이 없다

## 문서 영향

- `Docs/Specs/Game_Flow_Manager.md` 9장 5번 — "오프닝 → 현장 출구가 붙은 뒤 `startZone` 을 Opening 으로" 의 보류가 통합에서 풀린다(통합 뒤 갱신)
- `Docs/205_audio_sequence.md` 2장 — "⚠ 오프닝 → 현장 출구가 없다" 가 `ZoneDoor`(사무실 문 앞 `현장으로 출발 [E]`)로 해소된다(통합 뒤 갱신). 전화 수신 신호 → `ZoneDoor.Unlock()` 연결은 여전히 연주 몫으로 남는다
- `Docs/202_interrogation.md` 스크립트 표(`ZoneTriggerVolume`·`FieldPrompt` 가 있는 표) — `ScreenFader`·`ZoneDoor`·`FieldRoomTimer` 세 줄 추가(공개 API·인스펙터 필드)
- `Docs/201_common.md` 3장 통합 씬 구성 표 — 페이드 캔버스, 오프닝·현장 출구, `Field/FieldUI` 의 `FieldRoomTimer` 가 통합 뒤 들어간다(통합 보고서에서)
- `Docs/SUMMARY.md` 게임 흐름 관리자 줄 — "전환 경로는 Play 중 검증 메뉴뿐", `startZone = Interrogation` 이 통합 뒤 바뀐다
- `Docs/Planning/남은작업_2026-10-27.md` — "오프닝 → (끊김) → 현장 → (끊김) → 심문실" 항목이 통합 뒤 완료
- 명세 `Field_Flow_Timer.md` 자체 — 3장 "try/finally" 를 J2(try/catch) 로, 4장 안내 모양·5장 알림 문구가 인스펙터 값이 된 것(J3·J4), 마지막 방 알림이 거의 안 보이는 것(J6)을 반영할지 브레인 판단
