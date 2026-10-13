# S3 검증 보고: 흐름 연결 — 오프닝 출구 · 현장 방별 2분 · 현장 출구 (UNITY-97, PR #418)

- 작성: `[S3]` 세션, 2026-10-13
- 대상: PR #418 `feat/unity-97-field-flow`, **검증한 head `47498e51b61d6064e77a57b4d17cb36fc774c0b1`** (merge-base `f47319d`)
- 기준: 명세 `Docs/Specs/Field_Flow_Timer.md`(origin/main), 참고 `Docs/Specs/Game_Flow_Manager.md`·`Docs/Specs/Field_Structure.md` 4장, S2 보고 `Docs/Reviews/2026-10-13_S2_FieldFlowTimer.md`(PR 브랜치)
- 방법: 워크트리에서 PR head 를 detached 로 체크아웃해 읽고 배치모드로 컴파일했다(메인 트리는 건드리지 않음). Unity 동작 하나는 저장소 밖 임시 프로젝트로 실측했다(2-3)
- 브레인 판단으로 결함에서 뺀 것: 다섯 방 소진 때 "모든 방 조사를 마쳤습니다" 가 페이드 0.4초 동안만 보임(S2 J6, 그대로 둠) · 수첩을 연 채 전환되면 새 플레이어가 막힘(UNITY-252 `Specs/Notebook_Zone_Guard.md` 범위)

## 판정: **통과**

막는 결함 없음. 명세 3·4·5장 항목이 모두 코드에 있고, S2 가 명세와 다르게 한 세 가지는 2장 결정의 의도를 해치지 않는다(4장). 아래 발견은 낮음 1·정보 2 — 지금 통합에는 영향이 없고, 통합에 넘길 배치 주의를 6장에 모았다.

## 1. 근거

| 항목 | 결과 |
|---|---|
| 배치모드 컴파일 (Unity 2022.3.62f3, `Library` 없는 첫 임포트, `Wait-Process` 로 종료까지 대기) | **종료 코드 0**, `Exiting batchmode successfully now!`, **`error CS` 0건**, 새 세 파일의 `warning CS` 0건. `Assembly-CSharp.dll` 실제 컴파일(Bee `Csc`), 세 스크립트가 위 guid 로 임포트. 만들어진 `Library/ScriptAssemblies/Assembly-CSharp.dll` 에 `ScreenFader`·`ZoneDoor`·`FieldRoomTimer`·`RoomEntry` 와 S2 가 마지막에 고친 메서드(`IsFaderBusy`·`TryStartRoomEnd`·`FinishTransition`) 이름이 들어 있다. 에디터가 건드린 `.vscode/settings.json`·`ProjectSettings/ShaderGraphSettings.asset`·seo 머티리얼 4개는 `git restore` 로 되돌림 |
| 변경 범위 `git diff --stat origin/main...` | 7 파일 — `Assets/Jeong/Scripts/ScreenFader.cs`·`ZoneDoor.cs`·`FieldRoomTimer.cs`(+`.meta` 셋), `Docs/Reviews/2026-10-13_S2_FieldFlowTimer.md`. **기존 스크립트·씬·프리팹·팀원 폴더·`Server/` 0** |
| `.meta` guid | `58b22afa…`(ScreenFader)·`4db99f4d…`(ZoneDoor)·`c824404a…`(FieldRoomTimer) — 저장소 `Assets`·`Packages` 에 같은 guid 없음 |
| 기존 코드 사용 | `GameFlowManager` 는 `Instance`·`Current`·`OnZoneChanged`·`RequestZone` 만, `FieldPrompt` 는 `Instance`·`Show(object,string)`·`Hide(object)` 만, `PlayerController` 는 `IsBlocked` 만 읽는다 |
| 병렬 작업과의 접점 | UNITY-250(`origin/feat/unity-250-field-aim` `c5c4b19`)은 `FieldPrompt.Show/Hide` 시그니처를 그대로 두고 키 안내만 문구 뒤(`"{0} [E]"`)로 옮긴다. UNITY-251(`4bbc5ed`)은 `PlayerController.IsBlocked` 를 바꾸지 않는다. UNITY-248 `DemoSkip` F9 는 `GoInterrogation()` → `RequestZone` 이다. **겹치는 파일 없음** |
| 경고 문구 | `ZoneDoor` 의 트리거 없음·관리자 없음 경고가 `ZoneTriggerVolume.cs:26·46` 과 같은 문장 |

## 2. 명세 대조

### 2-1. `ScreenFader` (명세 3장)

| 명세 | 코드 | 확인 |
|---|---|---|
| 시작 알파 0, 투명할 때 `raycastTarget = false`, 페이드 중 `true` | `ScreenFader.cs:58` `SetAlpha(0)`, `:152` `raycastTarget = IsFading`. 루틴 첫 줄(`:101`)이 `IsFading = true` 상태로 막고, 끝(`:121~122`)에서 `IsFading` 을 먼저 내린 뒤 풀어 준다 | ✅ |
| `Instance`, `RuntimeInitializeOnLoadMethod` 정적 초기화, 둘째 인스턴스 경고 후 비활성 | `:27`, `:35~39`(SubsystemRegistration), `:43~48`, `OnDestroy` `:61~67` — `GameFlowManager` 와 같은 방식 | ✅ |
| `FadeOutIn(atBlack)` — 이미 페이드 중이면 아무것도 안 하고 `false` | `:85` | ✅ |
| 시간은 `Time.unscaledDeltaTime` | `:113`, `:136` | ✅ |
| `Instance` 가 null 이면 부르는 쪽이 `atBlack` 을 바로 부른다 | `ZoneDoor.cs:182~187`, `FieldRoomTimer.cs:297~302` | ✅ |
| `atBlack` 예외에도 검은 채 멈추지 않는다 | `:107` → `:156~168` try/catch + `Debug.LogException` (4장 ②) | ✅ |
| (S2 추가) `fadeImage` 없음·컴포넌트 꺼짐이면 `atBlack` 만 바로 / 페이드 도중 꺼지면 투명으로 되돌림 | `:87~91`, `:69~77` (발견 N2) | ✅ |

### 2-2. `ZoneDoor` (명세 4장)

| 명세 | 코드 | 확인 |
|---|---|---|
| `isTrigger` 콜라이더 없으면 경고 (막는 콜라이더가 함께 붙어도 트리거를 고름) | `ZoneDoor.cs:66~70`, `:298~311` | ✅ |
| `Player` 태그 들어옴·나감 → 안내 표시·숨김, 두 번 누르기 대기 취소 | `:90~104` | ✅ |
| `OnEnable` 에서 이미 트리거 안이면 직접 판정 (`EvidencePickup` 과 같은 `ClosestPoint` 방식) | `:76`, `:313~324` | ✅ |
| 안내: 자기 UI 면 `promptText + " [E]"`, 둘 다 비면 `FieldPrompt.Show(this, promptText)`, 나갈 때·잠김·비활성 때 `Hide(this)` | `:222~259` — 자기 UI 는 `promptFormat` 기본 `"{0} [E]"`(4장 ③), `FieldPrompt` 는 자기가 띄운 것만 `Hide` (`promptShown`) | ✅ |
| `startLocked` 면 `Unlock()` 전까지 안내도 E 도 없음 | `:64`, `:117`, `:212` (발견 N1) | ✅ |
| `Unlock()`·`IsLocked`, 한 번 풀리면 다시 잠그지 않음 | `:47`, `:151~161` — 잠그는 API 가 없다. 풀릴 때 이미 안이면 바로 안내 | ✅ |
| E 조건: 트리거 안 · 안 잠김 · `IsBlocked` 아님(`GetComponentInParent`) · 페이드 중 아님 | `:117`, `:129~130`(`:289~295`), `:133~134` | ✅ |
| `confirmTwice`: 첫 E 에 `confirmText`, `confirmWindow` 안에 한 번 더 | `:136~142`, 대기 만료 `:120~124`(unscaled) | ✅ |
| E → `ScreenFader.FadeOutIn(() => GameFlowManager.Instance?.RequestZone(target))`, 관리자 없으면 경고 한 줄 | `:164~194` (`:178`), `:166~170` | ✅ |
| 에임 대상이 아님 (트리거만) | `IFieldAimTarget` 구현·등록 없음 | ✅ |
| (S2 추가) 요청이 무시되거나 다른 페이드와 겹치면 다시 E 를 받음, 검은 순간이 안 오면 대기를 풂 | `:189~193`, `:197~203`, `:108~115` | ✅ |

### 2-3. `FieldRoomTimer` (명세 5장)

| 명세 | 코드 | 확인 |
|---|---|---|
| 관리자 없으면 아무것도 안 하고 UI 숨김 (팀원 연습 씬) | `Awake` `:108~110` 숨김, `TrySubscribe` `:174~175` 에서 끝, `:132` `inField` false. 매 프레임 지연 구독(`:128`)은 정적 속성 읽기 하나 | ✅ |
| `OnZoneChanged` 구독, `Current == Field` 일 때만 돈다 | `:177`, `:181`, `:191~195` | ✅ |
| 현장 진입(이벤트 다음 = Field, 또는 켜질 때 이미 Field): 방 전부 `roomSeconds`·소진 아님·`doorBlocker` 끔 | `:198~213` → `:230~253` | ✅ |
| `playerSpawn` 으로 이동, `CharacterController` 껐다 옮기고 켬 | `:212` → `:484~502` (방향은 y 회전만 — S2 J10) | ✅ |
| 매 프레임 `area.bounds` 로 지금 방, 소진된 방 제외, 트리거 이벤트 안 씀 | `:144`, `:260~276` (`:271~272`) | ✅ |
| 방 안: 시간 감소 + UI 보임 / 복도: UI 숨김, 시간 그대로 | `:152~155`, `:163` / `:145~150` | ✅ |
| `mm:ss`, 초는 올림 (`02:00` → `01:59`), `roomLabel` = `displayName` | `:388~389` `CeilToInt` (120 → `02:00`, 119.98 → `02:00`, 119.0 → `01:59`), `:393` | ✅ |
| `warnSeconds` 이하 `blinkPeriod` 마다 `warnColor` ↔ `normalColor` | `:390`, `:399~403` (unscaled) | ✅ |
| `pauseWhileBlocked` 켬 + 막힘 → 줄지 않음 (기본 꺼짐) | `:79`, `:152`, `:472~481` | ✅ |
| 0초 → 소진. 마지막 남은 방이면 검은 순간에 `RequestZone(Interrogation)` | `:157~161` → `:279~305` → `:308~329` | ✅ |
| 아니면 검은 순간에 `exitPoint` 로 이동 + `doorBlocker` 켬 + 알림 | `:341~346` (`exitPoint` 가 비면 옮기지도 막지도 않음 — 갇힘 방지, S2 J8) | ✅ |
| 페이드 중 같은 처리를 두 번 하지 않음 | 끝냄 대기(`endingIndex`) 동안 시간 판정 안 함 `:135~142`, `FadeOutIn` 이 `false` 면 다음 프레임 재시도 `:304` | ✅ |
| 현장을 떠날 때(이전 = Field) 멈추고 UI·알림 숨김, 초기화는 다음 진입 때 | `:193`, `OnDisable` `:118~123` → `:216~228` | ✅ |
| 어떤 길로 떠나든 같다 (시간 소진·`ZoneDoor`·F9) | 셋 다 `RequestZone` → `DeactivateRoots` 가 Field 를 끔 → `OnDisable`. 늦게 온 검은 순간 콜백은 방문 번호로 버림 `:311` | ✅ |
| `CurrentRoomId`(복도면 null)·`RemainingInCurrentRoom` | `:82`, `:85` | ✅ |
| 검증 메뉴 두 개, Play 중에만 | `:508~521`, `:523~541`, `:544~550` | ✅ |

**구역 전환 순서와 맞물림(읽기만).** `GameFlowManager.RequestZone` 은 이전 플레이어를 끄고(`:150`) 이전 roots 를 끈 뒤(`:153`) 다음 roots → 다음 플레이어를 켜고 `Current` 를 바꾼 다음 이벤트를 낸다(`:186~214`).
- 들어올 때: `FieldRoomTimer.OnEnable` 은 roots 를 켤 때 불려 `Current` 가 아직 이전 구역이므로 구독만 하고, 이벤트(`:214`)에서 `EnterField` 한 번. 그때 Field 플레이어는 이미 켜져 있어 `Player` 태그로 찾힌다. 이전 플레이어는 이미 꺼져 있어 잘못 잡지 않는다
- 떠날 때: Field 가 이벤트보다 먼저 꺼지므로 `OnDisable` 이 떠남을 처리하고 구독을 푼다
- `startZone = Field` 로 시작하고 `FieldRoomTimer.OnEnable` 이 `GameFlowManager.Awake` 보다 먼저 불린 경우: 첫 이벤트를 놓쳐도 `Update` 의 지연 구독(`:128` → `:181`)이 `Current == Field` 를 보고 시작한다

## 3. 구독 해제·씬 재로드

| 항목 | 확인 |
|---|---|
| `OnZoneChanged` 구독 누수 | `OnEnable`·`Update` 의 `TrySubscribe` 는 `subscribedManager` 가 있으면 돌아간다(`:172`) — 중복 구독 없음. `OnDisable` 에서 해제(`:187`). Field 를 드나들 때마다 1회 구독·1회 해제 |
| `ZoneDoor` | 이벤트 구독 없음. 비활성 때 `FieldPrompt` 는 자기가 주인일 때만 숨김 |
| 정적 상태 | 세 파일의 정적 멤버는 `ScreenFader.Instance` 하나. `ResetStatics`(SubsystemRegistration) + `OnDestroy` 해제. 다시 하기(`GameRestart.cs:239·245` 동기 `SceneManager.LoadScene`)는 이미 통합·확인된 `GameFlowManager`(UNITY-223)와 같은 방식이라 새 씬의 페이드가 `Instance` 를 다시 잡는다 |
| 다시 하기 뒤 방 시간 | 씬을 다시 부르므로 새 객체, 그리고 현장 진입마다 `ResetRooms` — 모두 `02:00`, `doorBlocker` 꺼짐 |

**실측 — 꺼지는 도중 자손 끄기.** `FieldRoomTimer.OnDisable → LeaveField` 는 Field 가 꺼지는 도중 `timerRoot`·`noticeLabel` 을 `SetActive(false)` 한다(F9 로 방 안에서 떠날 때, 마지막 방 알림이 떠 있을 때). Unity 의 "GameObject is already being activated or deactivated." 가 나는지 저장소 밖 임시 프로젝트(2022.3.62f3, `[ExecuteAlways]` 컴포넌트, `-executeMethod`)에서 확인했다.

| 경우 | 결과 |
|---|---|
| 루트를 끔 → 자식 컴포넌트의 `OnDisable` 에서 그 자손 둘(자식·손자)을 끔 | 에러 0, 둘 다 꺼짐 |
| 컴포넌트가 붙은 오브젝트 자체를 끔 → 그 자식을 끔 | 에러 0 |
| 같은 루트의 **다른 가지**(앞 형제·뒤 형제 아래)를 끔 — 오프닝 문의 자기 안내 UI 모양 | 에러 0 |
| 대조군: `OnDisable` 에서 꺼지는 중인 조상을 다시 켬 | 그 에러 1건 — 탐지 수단이 동작함 |

## 4. S2 가 명세와 다르게 한 것 — 2장 결정의 의도를 해치는가

| # | 다른 점 | 판단 |
|---|---|---|
| ① | 방 시간을 `Time.deltaTime` 으로 줄여, 조력자 대사(`HelperDialogueTrigger.cs:61` `timeScale = 0`) 동안 방 시간이 멈춘다 (`FieldRoomTimer.cs:154`) | **해치지 않음.** 2장의 결정(방 안에서만 2분, 복도에서 안 줄음, 0 이면 복도로·재입장 불가, 다섯 방 또는 수사 종료 → 심문실)은 하나도 바뀌지 않는다. 멈추는 동안은 게임 전체가 정지하고 플레이어도 묶여(`FreezePlayer`) 조사할 수 없다 — "조사할 수 있는 2분" 으로 읽으면 오히려 맞다. 대사는 트리거마다 처음 한 번(`hasTriggered`), 길이는 `messageTime`(기본 2초) × 대사 줄 수(`HelperDialogueTrigger.cs:83~89`). ⚠5(UI 가 열려도 기본은 멈추지 않음)와도 부딪치지 않는다 — 저장소 전체에서 `timeScale` 을 바꾸는 곳은 이 조력자 대사 하나뿐이라 수첩 등은 계속 시간이 준다. 사용자에게 보이는 차이라 발견 N3 으로 브레인에 남긴다 |
| ② | `atBlack` 예외 처리를 try/finally 가 아니라 try/catch + `Debug.LogException` 으로 (`ScreenFader.cs:156~168`) | **해치지 않음 — 명세 목적을 실제로 이루는 방법.** 코루틴에서 `finally` 안에는 `yield` 를 쓸 수 없어(C# CS1625) 밝히기를 finally 로 할 수 없고, finally 만 두면 예외가 코루틴을 끝내 화면이 검은 채 남는다. catch 로 잡아도 예외는 콘솔에 에러로 그대로 남는다(숨기지 않음). 페이드가 없을 때 부르는 쪽이 바로 부르는 경로(`ZoneDoor.cs:185`, `FieldRoomTimer.cs:300`)는 감싸지 않는데, 그때는 검은 화면이 없으니 명세 3장의 걱정이 해당하지 않는다 |
| ③ | 문구 형식을 인스펙터 값으로 (`ZoneDoor.promptFormat` `"{0} [E]"`, `FieldRoomTimer.roomEndedFormat` `"{0} 조사 시간이 끝났습니다"`·`allEndedText` `"모든 방 조사를 마쳤습니다"`) | **해치지 않음.** 기본값이 명세 ⚠3·⚠4 제안값과 글자까지 같다. 형식이 잘못되면 문구만 띄우고 경고(`ZoneDoor.cs:267~275`, `FieldRoomTimer.cs:415~422`). 문구가 값으로 남아 통합 즉석 조정(D) 대상에 그대로 들어간다. UNITY-250 의 `FieldPrompt.format` 과 같은 꼴이라 두 안내가 같은 모양이 된다 |

## 5. 발견

| # | 심각도 | 파일:줄 | 내용 | 재현 | 권고 |
|---|---|---|---|---|---|
| N1 | 낮음 (이번 통합엔 영향 없음) | `ZoneDoor.cs:64`, `:151~153` | `Unlock()` 이 문의 `Awake` **전에** 불리면 `IsLocked` 가 아직 기본값 `false` 라 그냥 돌아가고, 뒤이어 `Awake` 가 `startLocked`(true)로 잠가 다시는 안 풀린다 | `startLocked = true` 인 문을 한 번도 켜지 않은 상태에서 다른 스크립트가 `Unlock()` → 문을 켬 → 안내·E 없음 | 이번 통합은 명세 4장대로 `startLocked = false` 라 해당 없다. 전화 신호 → `Unlock()` 을 잇는 오프닝 연출 작업(채연주 폴더, 별도 명세)에 "문이 한 번 켜진 뒤 부른다"를 적거나, 그 작업에서 `Awake` 전 `Unlock` 을 기억하게 고친다 — 브레인이 그 명세에 넣을지 판단. 오프닝은 시작 구역이라 보통은 문이 씬 시작 때 깨어나므로 실제로 걸릴 가능성은 낮다 |
| N2 | 정보 | `ScreenFader.cs:69~77`, `FieldRoomTimer.cs:138` | `OnDisable` 주석의 "꺼지면 코루틴이 멈춘다" 는 GameObject 가 꺼질 때만 맞다. **컴포넌트만** `enabled = false` 가 되면 코루틴은 계속 돌아 검은 순간 콜백이 뒤늦게 온다. 그 사이 `FieldRoomTimer` 는 페이드가 끝난 것으로 보고 다시 걸어(컴포넌트가 꺼져 있어 즉시 처리) 같은 방 끝 처리가 두 번 된다 — 소진 표시·문 앞 이동·문 막기·알림을 한 번 더 할 뿐 사실상 멱등 | 방 끝 페이드 도중 `ScreenFader.enabled = false` | 런타임에 페이드 컴포넌트만 끄는 코드가 없다(둘째 인스턴스는 페이드 전 `Awake` 에서 꺼짐). 조치 불필요 — 기록만 |
| N3 | 정보 (브레인 확인) | `FieldRoomTimer.cs:154` | 조력자 대사 동안 방 시간이 멈춘다(4장 ①). 명세에 없던, 사용자에게 보이는 동작 | 방에 처음 들어가 조력자 대사가 뜨는 동안 타이머가 `02:00` 에 멈춰 있음 | ⚠5 와 함께 사용자 확인에 한 줄로 얹을지 브레인 판단. 바꾸려면 `unscaledDeltaTime` 한 곳 |

## 6. 통합에 넘길 것

명세 7장과 S2 보고 5장 통합 메모를 그대로 따르고, 아래를 덧붙인다.

**배치**
1. `area` 는 **켜진** `isTrigger` 콜라이더여야 한다 — 꺼진 콜라이더의 `bounds` 는 크기 0 이라 그 방이 영영 판정되지 않는다(경고도 없다). 바닥(y 0)보다 조금 아래부터 덮으면 플레이어 피벗이 경계에 걸리는 일이 없다. 판정은 월드 축 정렬 상자(AABB)이므로 `Field` 가 90° 배수가 아닌 회전이면 상자가 커져 복도까지 덮는다
2. `area` 를 `Ignore Raycast` 레이어에 두는 것은 권장 정도다 — 팀 코드에 물리 광선(`Physics.Raycast` 등)이 없고, 에임(UNITY-250)은 등록 대상의 `bounds.IntersectRay` 라 큰 트리거에 막히지 않는다
3. `exitPoint` 는 문 벽에서 0.8 m 이상(S2) + **조력자 대사 트리거(`room_*_Trigger`) 안에 두지 않는다**
4. 현장 출구 `ZoneDoor` 트리거는 `playerSpawn` 을 덮지 않고, 증거·조사 대상의 트리거와 겹치지 않게(E 키와 `FieldPrompt` 주인 하나를 함께 쓴다 — S2 J13)
5. 페이드 캔버스: `GraphicRaycaster`, 정렬 순서 최상위, `fadeImage` 알파 0 (S2)
6. 연습 씬(`FieldPractice/Field_room_keep.unity`)에서는 타이머가 안 뜨는 것이 맞고, 현장 출구 근처에 가면 안내가 뜨며 E 두 번에 경고 한 줄(관리자 없음)이 남는 것도 명세대로다

**Play 확인 때 더 볼 것 (명세 7장 1~7 에 더해)**
- 방 안에서(타이머가 보이는 채) F9 → 심문실: 콘솔 에러 0, 타이머·알림 사라짐 (3장 실측으로는 에러가 나지 않는다)
- `검증: 지금 방 남은 시간 5초로` 를 다섯 방에 차례로 → 다섯째에서 심문실로 (마지막 방 경로)
- 심문실 → `GameFlowManager` 검증 메뉴 `검증: Field 로` → 방 시간 모두 `02:00`, 막았던 문이 다시 열림 (재진입 초기화)
- 조력자 대사가 뜨는 방에 처음 들어갈 때 타이머가 멈췄다 대사 뒤에 줄기 시작 (N3)

**3층(느낌)으로 부탁할 것** — 페이드 0.4 / 0.1 / 0.4 초(⚠1), 30초 경고 깜빡임(⚠4), 알림 2.5초(⚠4)

**UNITY-250 과 함께 머지될 때** — 파일이 겹치지 않는다. 250 이 들어가면 `FieldPrompt` 로 띄우는 현장 출구 안내가 `[E] 수사 마치고 심문실로` → `수사 마치고 심문실로 [E]` 로 바뀌어 오프닝 문의 자기 안내(`현장으로 출발 [E]`)와 모양이 같아진다

## 문서 영향

- 없음(검증 보고). S2 보고서 `## 문서 영향` 의 목록은 통합 뒤 그대로 유효하다. 명세 3장 "try/finally" 문장은 4장 ② 대로 "try/catch" 로 고치는 것이 맞다 — 브레인 판단
