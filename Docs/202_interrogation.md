# 202 — 심문 흐름 · 채팅 · 플레이어 (Assets/Jeong)

> 소유: 정서윤. 스크립트 `Assets/Jeong/Scripts/`, 프리팹 `Assets/Jeong/Prefabs/`, 애니메이션 `Assets/Jeong/Animation/`.
> 기획 근거: `100_game_design.md` 5~7장. 서버 계약: `206_server.md` 1장.

## 1. 구성 요소

| 클래스 | 역할 | public API |
|---|---|---|
| `PlayerController` | 1인칭 이동(CharacterController)·마우스 회전·헤드밥·중력. `IsBlocked`(= `isUIActive` ‖ `UIFocus.IsAnyOpen`) 면 조작 차단 + 커서 해제, 아니면 매 프레임 커서 잠금. 커서는 이 클래스만 만진다 | `isUIActive`(호환용), `IsBlocked`, `SetCursorLock(bool)`, `SetVerticalRotation(float)`, `GetVerticalRotation()`, `SetCameraHeight(float)` |
| `UIFocus` (정적) | 조작 차단 참조 카운트. UI·연출이 `Acquire(this)`/`Release(this)` 로 쥐고 놓는다. 씬 오브젝트 없음 (PR #60) | `IsAnyOpen`, `Count`, `Acquire(object)`, `Release(object)`, `IsHeldBy(object)`, `ReleaseAll()`, 이벤트 `OnChanged(bool)` |
| `Inter_Trigger` | 심문석 트리거. Player 태그 진입 시 `interrogationUI`(실제로는 "E" 안내 텍스트) 표시, E 키로 `Inter_Manager.StartInterrogation()` | 인스펙터 필드 2개 |
| `Inter_Manager` | 심문 흐름 FSM 역할. 플레이어 착석 연출 → 용의자 선택 UI → 용의자 착석 신호 → 심문 UI → (닫기) 종료·복귀. `StartInterrogation` 에서 `UIFocus.Acquire(this)`, 복귀 완료 시 `Release(this)`. 매 프레임 `isUIActive` 대입 없음 (PR #60) | `StartInterrogation()`, `EndInterrogation()`, `SetSuspectArrived(bool)`(**착석 시 `BeginInterrogationSession()` 으로 세션 시작, PR #118**), 인스펙터 **`chatManager`**, `UpdatePlayerControlState()`, `IsInterrogating`, 이벤트 `OnInterrogationStarted / OnInterrogationEnded`, 인스펙터 `endWithEscapeKey`(false 고정), `OnSelectSuspect()`(미사용) |
| `SuspectEntrance` | 용의자 모델의 입장·착석·퇴장 애니메이션. 입장 시작 시 `ChatManager.BindSuspect(this)`, 퇴장 완료 시 해제. 의자 앞까지 걷기 → 정면 회전 → `isSitting` → `Sitting Idle` 진입 후 상체 대화 레이어 가중치 1. 퇴장은 `Sit to Stand` 전이(완료 대기) → 원위치로 걷기 | `TriggerWalkToChair()`, `TriggerLeaveChair()`, `SetUpperBodyLayerWeight(float)`, `IsSeated`, `IsMoving`, `SuspectId`(인스펙터 `suspectId`, 비면 오브젝트 이름 — **씬에서는 반드시 입력**) |
| `Inter_UI` | 심문 패널·BPM 패널. 긴장도 → BPM 변환·±3 흔들림·하트 박동. 입력창 포커스. 닫기 버튼 → `Inter_Manager.EndInterrogation()`. **남은 질문·증거 표시와 안내·입력 잠금 (PR #118)** | `SetupInterrogationUI(float)`, `UpdateBPM(int)`, `HideUI()`, `OnClickClose()`, `TensionToBPM(int)`, `CurrentBpm`, **`UpdateSessionInfo(int,int)`, `SetInputLocked(bool,string)`, `ShowNotice(string):bool`, `HasNoticeTarget`, `IsInputLocked`**, 필드 `interrogationManager`, **인스펙터 `sessionInfoText`·`noticeText`·`sendButton`**, 인스펙터 `resetTensionButton`(디버그 버튼, 릴리스 빌드에서 `Awake` 가 숨김, PR #65) |
| `ChatManager` | **착석 시 `/api/interrogation/start` 로 세션을 연다(이미 열려 있으면 서버가 이어 준다). 409 는 응답 본문의 `code` 로 분기해 안내만 띄우고 말풍선을 만들지 않는다. `evidenceRejected` 도 같은 방식. `/api/interrogation/end` 는 호출하지 않는다 — 질문이 남아도 세션 하나가 소비되기 때문 (PR #118, `Specs/Interrogation_Client_v2.md`). 거절 사유 `NOT_ACQUIRED`(얻지 않은 증거)는 안내 "아직 확보하지 못한 증거입니다."(PR #199).** 말풍선 생성, `POST /api/chat`, 응답의 emotion → **바인딩된 용의자**(`BoundSuspect`)의 Animator, tension → `Inter_UI.UpdateBPM`, 증거 첨부 상태. 대화 기록을 용의자별로 보관해 전환 시 말풍선 교체. 바인딩 없음·ID 불일치 시 애니메이션 건너뜀(로그) | `BindSuspect(SuspectEntrance)`, `BoundSuspect`, `SetCurrentSuspect(string)`, `ResetConversation()`, `ClearHistory(string)`, `SelectItemForAttack(name, id)`, `OnClickSelectItemByName(name)`, `ClearSelectedItem()`, `OnClickSend()`, 이벤트 `OnResponseReceived(id, ServerResponse) / OnCaseResolved(id) / OnEvidenceJudged(id, item_id, valid)`, 필드 `currentSuspectId`, `serverBaseUrl`, `ResetTension()`(디버그 전용, `POST /api/reset-tension` → 현재 용의자 기록·말풍선 삭제·BPM 10), 이벤트 `OnTensionReset(id)` (PR #65), **`BeginSession(string)`, `QuestionsLeft`, `EvidenceLeft`, `IsInputLocked` (PR #118)** |
| `GameFlowManager` | **구역 전환 관리자 (UNITY-206, 코드 PR #169, 씬 연결 PR #182 2026-09-18).** `GameManager` 에 1개. `zones[]`(구역별 `roots`·`player`)와 `startZone` 을 인스펙터로 받아 이전 구역을 끄고 다음 구역을 켠다(순서: `UIFocus.ReleaseAll` → 이전 플레이어 `isUIActive=false`·끄기 → 이전 `roots` 중 다음에 없는 것 끄기 → 다음 `roots` 켜기 → 다음 플레이어 켜기). **`roots` 에는 그 구역에 있는 동안 항상 켜져 있는 것만 넣는다** — 평소 꺼 뒀다가 다른 관리자가 켜는 UI(`InterUI`·`SuspectUI`)는 넣지 않는다. 검증용 `[ContextMenu]` `검증: Opening 으로` 등(편집 모드에서는 무동작). 명세 `Specs/Game_Flow_Manager.md` | `Instance`, `Current`, `LastAccuseCorrect`, 이벤트 `OnZoneChanged(GameZone 이전, GameZone 다음)`, `RequestZone(GameZone)`, `RequestEnding(bool)`, `Restart()`, `GoOpening()`/`GoField()`/`GoInterrogation()` |
| `ZoneTriggerVolume` | 트리거 볼륨에 들어온 Player 태그가 있으면 `GameFlowManager.RequestZone(target)`. `once` 옵션. **씬에 아직 배치하지 않았다**(오프닝→현장 전환 방식 미확정 — `205_audio_sequence.md` 2장) | 인스펙터 `target`, `once` |
| `LoginSceneLoader` | **`Login.unity` 전용**(`AuthManager` 오브젝트에 붙어 있다). 로그인 버튼 클릭 때 `PlayerPrefs` 의 `AuthToken` 키를 지우고, 키가 다시 생기면(=이번 로그인 성공) `delayAfterSuccess`(1초) 뒤 `nextSceneName`(`Main_Scene`)을 한 번 로드한다. `timeout`(15초) 안에 안 생기면 감시를 멈춘다. 이 프로젝트의 유일한 씬 로드 | 인스펙터 `loginButton`, `nextSceneName`, `delayAfterSuccess`, `timeout` |
| `EvidenceState` | **증거 획득 상태 창구 (UNITY-42, PR #199, 2026-09-18).** `GameManager` 자식 1개. `Start` 에서 `GET /api/inventory` 를 받아 23종 캐시와 획득 집합을 만든다(실패 시 5초 뒤 1회 재시도). `Acquire` 는 `POST /api/inventory/acquire`, 성공하고 `already=false` 일 때만 `OnAcquired` 발행. 발행 직후 씬에 `RoomInventoryManager`(Sleepyeon) 가 있으면 공개 API `AcquireItem` 을 불러 방별 인벤토리를 갱신한다(호환 브리지). 명세 `Specs/Evidence_Acquisition.md` | `Instance`, `IsReady`, `AcquiredIds`, `IsAcquired(id)`, `TryGetItem(id, out EvidenceItem)`, `Refresh()`, `Acquire(id, onDone)`, `ResetAll(onDone)`, 이벤트 `OnAcquired(string)`, `OnChanged`, DTO `EvidenceItem`(snake_case) |
| `EvidencePickup` | 현장 증거 오브젝트마다 1개. 트리거 콜라이더 안에서 **E 키**(`Inter_Trigger` 패턴 — `Player` 태그 진입/이탈, 재진입 보정, `PlayerController.IsBlocked` 면 무시). 성공 시 안내 숨김·자기 비활성(`hideWhenAcquired`). `OnChanged` 로 획득 상태를 다시 맞춘다. 알려진 낮음 결함: 플레이어가 큐브 A 의 트리거 안에 있을 때 초기화로 `OnChanged` 가 오면 다른 큐브가 공유 안내를 끌 수 있다(S3 D1, 통합 실측 미재현, UNITY-97 라운드에서 수정) | 인스펙터 `itemId`(비면 오브젝트 이름), `promptUI`(공유 가능), `hideWhenAcquired`, `player`; `ItemId`, `IsAcquired`, `HideWhenAcquired` |
| `EvidenceToast` | 씬에 1개. `OnAcquired` → `format`("「{0}」 확보")으로 `seconds`(2) 동안 표시(겹치면 교체). `OnChanged` → `pickupRoot`(비면 씬 전체) 아래 `EvidencePickup` 을 획득 여부에 맞춰 켜고 끈다(다시 하기 복구) | 인스펙터 `label`, `seconds`, `format`, `pickupRoot` |

## 2. 흐름

```
Inter_Trigger [E] → Inter_Manager.StartInterrogation()
  ├ interrogationTrigger.SetActive(false)
  └ MoveToSeatRoutine: approachPoint 로 1.0s 이동 → 회전·pitch 20° 1.0s → 0.3s → seatPoint 로 0.8s 착석(카메라 높이 standing→sitting) → 0.5s
       → isPlayerSeated = true → suspectSelectUI.SetActive(true)
[Jiho] SuspectManager 심문 버튼
  → ChatManager.SetCurrentSuspect(id) → POST /api/suspects/interrogate → 선택 캔버스 off → SuspectEntrance.TriggerWalkToChair()
       → WalkToChairRoutine: moveSpeed 2.0 으로 targetChairTransform 까지 → 회전 1.0s → Y 각도 고정(YAxisFixAngle) → isSitting=true
       → Sitting Idle 진입(최대 3s 대기) + 1s → 상체 레이어 1 → FindObjectOfType<Inter_Manager>().SetSuspectArrived(true)
  → isPlayerSeated && isSuspectSeated → Inter_UI.mainPanel on, SetupInterrogationUI(10)  (초기 긴장도 10 하드코딩 ⚠ 서버값과 다를 수 있음)
ChatManager.OnClickSend
  → 플레이어 말풍선 → 0.5s → "음. . ." 말풍선 → POST /api/chat (4s 넘으면 "그거는요 . . .")
  → 응답: 말풍선 갱신, ApplySuspectEmotion(emotion), Inter_UI.UpdateBPM(tension), 이벤트 발행
     (응답 대기 중 용의자를 바꾸면 그 응답은 보낸 용의자 기록에만 저장, 화면·애니메이션·BPM 은 건드리지 않음 — 콘솔 `[대답 보류]`)
InterPanel/CloseButton → Inter_UI.OnClickClose → Inter_Manager.EndInterrogation
  → Inter_UI.HideUI → SuspectEntrance.TriggerLeaveChair (기립 → 원위치로 걷기) → 플레이어 기립 연출(카메라 높이 복귀)
  → OnInterrogationEnded → 조작 복구·커서 잠금 → interrogationTrigger.SetActive(true) → E 로 재진입 가능
용의자 전환: SetCurrentSuspect(B) → 말풍선 전부 제거 → B 의 기록 복원 (A 로 돌아오면 A 기록 복원). 종료 시 ResetConversation 은 호출하지 않는다 (대화 유지 결정)
```

증거 첨부: `ItemSlot`(Jiho) 클릭 → `SelectItemForAttack` → 전송 시 `is_item=true, item_id`, 표시 문구 `[증거 제시: 이름]\n"질문"`, LLM 에는 `[시스템: 플레이어가 '이름'(ID) 증거를 제시하며…]` 접두. 전송 후 첨부 해제.

## 3. 애니메이션 (`Suspect.controller`)

| 파라미터 | 형 | 설정자 |
|---|---|---|
| `isWalking` | bool | SuspectEntrance |
| `isSitting` | bool | SuspectEntrance |
| `IsTalking` | bool | ChatManager (응답 시 true, 4초 뒤 false) |
| `EmotionIndex` | float 0~5 | ChatManager: normal 0, smirk 1, sad 2, nervous 3, angry 4, panic 5 |

- Base Layer 상태: `Idle`, `Walking`, `Stand to Sit`, `Sitting Idle`, `Sit to Stand`(PR #60: `Stand to Sit` 클립 Speed −1). 전이 `Sitting Idle → Sit to Stand`(isSitting false) → `Idle`(Exit Time 0.9). 코드 폴백(`Idle` 크로스페이드)은 전이가 없을 때만 동작. B-8 해결(PR #62): `WaitForStandUp` 이 `Sit to Stand` 를 앉은 상태로 보고 클립이 끝난 뒤 걷기 시작
- `UpperBodyTalk` 레이어(`UpperBody.mask`): `Talk1` + `EmotionBlendTree`. 앉은 뒤에만 가중치 1
- 클립: `Anim_Normal/Smirk/Sad/Nervous/Angry/Panic`, `Sitting Talking`, `Sitting Laughing`, `Sitting Disbelief`, `Nervously Look Around`, `Praying` (Mixamo 계열 fbx)

## 4. 프리팹

| 프리팹 | 내용 |
|---|---|
| `Player.prefab` | CharacterController + PlayerController + Main Camera |
| `Suspect.prefab` | 용의자 모델 + Animator(Suspect.controller) + SuspectEntrance |
| `Player_Chair.prefab`, `Suspect_Chair.prefab` | 의자 + Inter_Trigger(플레이어 의자) |
| `InterragationRoom.prefab` | 심문실 전체 (용의자 5명 배치, 의자, 책상) — `Assets/Main/Prefabs`, `Assets/Sleepyeon/Prefab` 에 사본 있음 (⚠ 원본 하나로 정리) |
| `Player_Message.prefab`, `AI_Message.prefab` | 말풍선 (TextMeshProUGUI 자식) |
| `Desk.prefab`, `Office Room.prefab` | 환경 |

## 5. 알려진 문제·결정 (2026-09-09)

| # | 내용 | 상태 |
|---|---|---|
| 1 | 심문 종료·재진입 경로 없음 | **해결 — PR #55 머지 (2026-09-09)** (`Specs/Interrogation_Flow.md` 2장, `Reviews/2026-09-08_S2_InterrogationFlow.md`). 닫기 버튼 → 용의자 퇴장 → 플레이어 기립 → 트리거 재활성 |
| 2 | 용의자 전환 시 말풍선 잔존, `caseResolved` 미처리 | **해결 — PR #55 머지** (3장, `Reviews/2026-09-08_S2_ChatManager.md`) — `ResetConversation`, `ClearHistory`, 이벤트 `OnResponseReceived / OnCaseResolved / OnEvidenceJudged`. `caseResolved` 연출(자백 후 흐름)은 아직 없음 (⚠ `100_game_design.md` 5장) |
| 3 | `ChatManager` 가 `FindObjectOfType<SuspectEntrance>()` 로 임의의 용의자 Animator 를 영구 캐시 → 감정이 엉뚱한 모델에 적용 | **해결 — PR #60 (머지됨 2026-09-10)**. `SuspectEntrance` 가 입장 시 `BindSuspect(this)`. 씬의 `suspectId` 5개 입력 필수 (`Integration/Integration_2026-09-10.md` 2-4) |
| 4 | 조작 차단·커서를 3곳이 덮어씀 | **Jeong 쪽 해결 — PR #60 (머지됨 2026-09-10)**. `UIFocus` 도입, `Inter_Manager` 매 프레임 대입 제거. Sleepyeon 이관(`204_rooms_notebook.md` 4장)과 `Inter_UI` 커서 4줄(B-2)은 남음 |
| 5 | `StopCoroutine("ResetTalkingState")` 무효 | 해결 — PR #55 에서 핸들로 교체 |
| 6 | 초기 긴장도 10 하드코딩 (서버 실제값과 불일치 가능) | 미해결. 서버에 조회 API 요청 (`206_server.md` ⚠) |
| 7 | 심문 종료는 닫기 버튼만. ESC 미사용 (`endWithEscapeKey = false`). 종료 시 대화 초기화하지 않음 | 결정 (2026-09-09) |
| 9 | 용의자 선택 UI 만 열린 상태에서는 닫는 경로가 없음 | 미지원. 선택 UI 에도 닫기 버튼을 둘지 ⚠ 확인 필요 |
| 10 | 기립 미끄러짐 (`Sit to Stand` 도중 걷기 시작) | **해결 — PR #62 (머지 대기)**. `IsInSittingState` 가 `Sit to Stand` 포함. 통합 측정: 닫기 후 2.316s 에 걷기 시작, 그 전 이동 0 (`Reviews/2026-09-10_Integration_round3.md`). 같은 PR 에 B-2 커서 4줄 삭제, B-3·B-4 가드, B-6 `OnDisable`, B-7 주석, B-9 `EmotionIndex` 초기화. 남은 🟡: b-2 폴백 오발동 저확률, b-6 비활성 시 플래그 잔존, B-5 간헐(Sleepyeon 이관으로 해소) |
| 11 | 긴장도 초기화 수단 없음 (서버 인메모리 긴장도가 테스트마다 누적) | **해결 — PR #65 (머지 대기)**. `InterPanel/ResetTensionButton`(에디터·개발 빌드 전용) → `ChatManager.ResetTension`. 이월 🟡 r4-1~r4-4 (`Integration/Integration_2026-09-11_round4.md` 4장) |
| 8 | `SuspectEntrance.interrogationUI`, `Inter_Manager.OnSelectSuspect` 미사용 | 정리 예정 |

## 6. 테스트 체크리스트 (Play Mode)

- [ ] E → 착석 → 선택 → 입장 → 심문 패널 → 질문 2회(감정·BPM 갱신) → 닫기 → 원위치·재진입
- [ ] 증거 첨부 후 전송 시 payload `is_item=true` 와 첨부 해제
- [ ] 서버 다운 시 "미안해요…" 말풍선 후 다음 전송 가능
- [ ] 용의자 A→B→A 전환 시 대화 복원

---
**관련 문서**: `100_game_design.md` · `203_suspect_items.md` · `206_server.md` · `Specs/Interrogation_Flow.md`
