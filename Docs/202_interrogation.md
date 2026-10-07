# 202 — 심문 흐름 · 채팅 · 플레이어 (Assets/Jeong)

> 소유: 정서윤. 스크립트 `Assets/Jeong/Scripts/`, 프리팹 `Assets/Jeong/Prefabs/`, 애니메이션 `Assets/Jeong/Animation/`.
> 기획 근거: `100_game_design.md` 5~7장. 서버 계약: `206_server.md` 1장.

## 1. 구성 요소

| 클래스 | 역할 | public API |
|---|---|---|
| `PlayerController` | 1인칭 이동(CharacterController)·마우스 회전·헤드밥·중력. `IsBlocked`(= `isUIActive` ‖ `UIFocus.IsAnyOpen`) 면 조작 차단 + 커서 해제, 아니면 매 프레임 커서 잠금. 커서는 이 클래스만 만진다 | `isUIActive`(호환용), `IsBlocked`, `SetCursorLock(bool)`, `SetVerticalRotation(float)`, `GetVerticalRotation()`, `SetCameraHeight(float)`, **`GetCameraHeight()`**(지금 기본 카메라 높이, 2026-10-07 UNITY-239) |
| `UIFocus` (정적) | 조작 차단 참조 카운트. UI·연출이 `Acquire(this)`/`Release(this)` 로 쥐고 놓는다. 씬 오브젝트 없음 (PR #60) | `IsAnyOpen`, `Count`, `Acquire(object)`, `Release(object)`, `IsHeldBy(object)`, `ReleaseAll()`, 이벤트 `OnChanged(bool)` |
| `Inter_Trigger` | 심문석 트리거. Player 태그 진입 시 `interrogationUI`(실제로는 "E" 안내 텍스트) 표시, E 키로 `Inter_Manager.StartInterrogation()` | 인스펙터 필드 2개 |
| `Inter_Manager` | 심문 흐름 FSM 역할. 플레이어 착석 연출 → 용의자 선택 UI → 용의자 착석 신호 → 심문 UI → **(닫기 = 돌려보내기) 용의자만 퇴장 → 앉은 채 좌석 대기(선택 UI 또는 쉬는 시간 화면) → ("일어나기" 버튼) 기립·복귀.** 2026-09-18 UNITY-221: `DismissSuspect`·`RequestDismiss`(잠긴 용의자이고 질문이 남았으면 "아직 질문이 N개 남았습니다…" 로 막음, 응답 대기 중이면 보류, 통신 실패면 막지 않음)·`StandUp`·8회째 답 뒤 `autoDismissDelay`(4초) 자동 돌려보내기·이벤트 `OnSuspectDismissed`. `EndInterrogation()` 은 좌석 대기에서만 동작(가드). **ESC = 돌려보내기 요청**(수첩·입력창 포커스 중엔 무시 — 입력창이 자동 포커스라 심문 중 ESC 는 두 번째에 동작), 좌석 대기에서 ESC 는 무시. `StartInterrogation` 에서 `UIFocus.Acquire(this)`, 복귀 완료 시 `Release(this)`. 매 프레임 `isUIActive` 대입 없음 (PR #60). **2026-10-07 착석 움직임(UNITY-239, PR #323)**: 의자 앞(`approachPoint`)까지는 시간 = `max(XZ 거리 / approachSpeed, approachMinDuration)`(기본 **1.5 m/s·0.8초**, 사용자 확정)로 **XZ 만** 이동하며(Y 는 플레이어 현재 높이) 몸(`approachPoint` 의 Y 회전)과 숙임(`verticalRot` 하나로 보간, 하드코딩 20 없음)을 함께 맞춘다. 착석 시작 때 **실제 카메라 높이(`PlayerController.GetCameraHeight()`)를 기억**해 착석은 그 값 → `sittingCameraHeight`, 기립은 그 값으로 되돌린다(`standingCameraHeight` 는 기억한 값이 없을 때의 대체값, 0.05 이상 다르면 경고 한 줄). 착석~기립 연출 동안 플레이어 `CharacterController` 를 끄고, 기립 끝·기립 건너뜀·비활성화 경로에서 한 곳(`RestorePlayerCollision`)으로 다시 켠다 | `StartInterrogation()`, `EndInterrogation()`, `SetSuspectArrived(bool)`(**착석 시 `BeginInterrogationSession()` 으로 세션 시작, PR #118**), 인스펙터 **`chatManager`**, `UpdatePlayerControlState()`, `IsInterrogating`, 이벤트 `OnInterrogationStarted / OnInterrogationEnded`, 인스펙터 `endWithEscapeKey`(false 고정), `OnSelectSuspect()`(미사용) |
| `SuspectEntrance` | 용의자 모델의 입장·착석·퇴장 애니메이션. 입장 시작 시 `ChatManager.BindSuspect(this)`, 퇴장 완료 시 해제. 의자 앞까지 걷기 → **기준점 XZ 로 `seatSnapDuration`(0.15초) 보간 → 목표 Y 각도까지 `seatTurnSpeed`(180°/s)로 끝까지 회전**(0.5° 이하 또는 최대 `180/속도 + 0.5`초면 정확히 맞춤) → `isSitting` → `Sitting Idle` 진입 후 상체 대화 레이어 가중치 1. 목표 Y 각도는 `alignToChairRotation`(기본 true)이면 **의자 기준점 `targetChairTransform` 의 Y 회전**(X·Z 는 쓰지 않음), false 면 옛 월드 `YAxisFixAngle`. `useChairHeight`(기본 false)가 true 면 보간 때 Y 도 기준점 높이로 맞춘다. **착석 완료 알림(`Inter_Manager.SetSuspectArrived(true)`)은 `Sitting Idle` 진입 뒤**(최대 3초, 넘으면 경고 한 줄 뒤 알림) — 대기 중 퇴장하면 알리지 않는다. `animator` 가 없으면 애니메이션 없이 이동·회전·알림만 (2026-10-07 UNITY-239, PR #323). 퇴장은 `Sit to Stand` 전이(완료 대기) → 원위치로 걷기. **대기 중 숨김**: `hideWhileIdle`(기본 true)이면 시작 위치에 서 있는 동안 자기·자식 `Renderer.enabled` 를 끈다(`SetActive` 는 쓰지 않음 — 애니메이터·참조 유지, 원래 꺼져 있던 렌더러는 켜지 않음). 걷기를 시작할 때 보이고, 퇴장해 시작 포즈로 돌아온 뒤 다시 숨긴다. 재시작은 씬 재로드라 `Start` 가 다시 숨긴다(2026-10-07 UNITY-241, PR #345 — 새 심문실 문 구멍 너머로 대기 용의자가 보이던 문제) | `TriggerWalkToChair()`, `TriggerLeaveChair()`, `SetUpperBodyLayerWeight(float)`, `IsSeated`, `IsMoving`, `SuspectId`(인스펙터 `suspectId`, 비면 오브젝트 이름 — **씬에서는 반드시 입력**) |
| `Inter_UI` | 심문 패널·BPM 패널. 긴장도 → BPM 변환·±3 흔들림·하트 박동. 입력창 포커스. 닫기 버튼(글자 "돌려보내기") → `Inter_Manager.RequestDismiss()`(2026-09-18). **남은 질문·증거 표시와 안내·입력 잠금 (PR #118)** | `SetupInterrogationUI(float)`, `UpdateBPM(int)`, `HideUI()`, `OnClickClose()`, `TensionToBPM(int)`, `CurrentBpm`, **`UpdateSessionInfo(int,int)`, `SetInputLocked(bool,string)`, `ShowNotice(string):bool`, `HasNoticeTarget`, `IsInputLocked`**, 필드 `interrogationManager`, **인스펙터 `sessionInfoText`·`noticeText`·`sendButton`**, 인스펙터 `resetTensionButton`(디버그 버튼, 릴리스 빌드에서 `Awake` 가 숨김, PR #65) |
| `ChatManager` | **2026-09-18 라운드제(UNITY-221): 착석 시 `/api/interrogation/start` 는 상태 조회만 한다(소비 없음). 질문 0 이면 phase 별 문구("이번 라운드에 이 용의자에게 할 질문을 모두 썼습니다…" / "쉬는 시간입니다…" / "심문이 모두 끝났습니다. 진범을 지목하세요."), 409 `SUSPECT_LOCKED` 는 "<이름>의 심문을 먼저 마쳐야 합니다.". 채팅 요청 타임아웃 `chatRequestTimeoutSeconds` 45초 → "서버 응답이 없습니다…"·`LastRequestFailed`. 응답을 `RoundState.ApplyChatResponse` 로 넘긴다.** 이하 이전 기술: 착석 시 `/api/interrogation/start` 로 세션을 연다(이미 열려 있으면 서버가 이어 준다). 409 는 응답 본문의 `code` 로 분기해 안내만 띄우고 말풍선을 만들지 않는다. `evidenceRejected` 도 같은 방식. `/api/interrogation/end` 는 호출하지 않는다 — 질문이 남아도 세션 하나가 소비되기 때문 (PR #118, `Specs/Interrogation_Client_v2.md`). 거절 사유 `NOT_ACQUIRED`(얻지 않은 증거)는 안내 "아직 확보하지 못한 증거입니다."(PR #199).** 말풍선 생성, `POST /api/chat`, 응답의 emotion → **바인딩된 용의자**(`BoundSuspect`)의 Animator, tension → `Inter_UI.UpdateBPM`, 증거 첨부 상태. 대화 기록을 용의자별로 보관해 전환 시 말풍선 교체. 바인딩 없음·ID 불일치 시 애니메이션 건너뜀(로그) | `BindSuspect(SuspectEntrance)`, `BoundSuspect`, `SetCurrentSuspect(string)`, `ResetConversation()`, `ClearHistory(string)`, `SelectItemForAttack(name, id)`, `OnClickSelectItemByName(name)`, `ClearSelectedItem()`, `OnClickSend()`, 이벤트 `OnResponseReceived(id, ServerResponse) / OnCaseResolved(id) / OnEvidenceJudged(id, item_id, valid)`, 필드 `currentSuspectId`, `serverBaseUrl`, `ResetTension()`(디버그 전용, `POST /api/reset-tension` → 현재 용의자 기록·말풍선 삭제·BPM 10), 이벤트 `OnTensionReset(id)` (PR #65), **`BeginSession(string)`, `QuestionsLeft`, `EvidenceLeft`, `IsInputLocked` (PR #118)** |
| `RoundState` | **2026-09-18 신규(UNITY-221).** 라운드 상태 싱글턴(`GameManager` 자식). `GET /api/round`, 채팅 응답 반영, `POST /api/round/next`. **2026-10-07 국과수 감정(UNITY-230)**: 응답의 `forensics` 를 보관한다(없는 옛 서버면 `false`·빈 목록). 채팅 응답에는 `forensics` 가 없으므로 **채팅 응답으로 쉬는 시간에 들어간 것을 감지하면 `/api/round` 를 다시 조회**하고, 감정 상태(`done` + `item_ids`)가 직전과 다르면 **`EvidenceState.Refresh()` 를 한 번** 부른다(첫 조회 때는 부르지 않음 — "처음부터 다시" 로 감정이 비워질 때도 한 번 불려 1라운드 설명으로 돌아간다) | `Instance`, `Round`, `Phase`(`RoundPhase`), `QuestionsLeft(id)`, `RoundQuestionsLeft`, `CanAccuse`, `LockedSuspectId`, `LastRequestFailed`, **`ForensicsDone`, `ForensicsItemIds`, `NewForensicsItemIds`**, `Refresh()`, `ApplyChatResponse(...)`, `RequestNextRound(onDone)`, 이벤트 `OnChanged`·`OnPhaseChanged` |
| `RoundBreakPanel` | **2026-09-18 신규.** 쉬는 시간·기록 화면(씬 루트 `RoundUI`, sort 20). 용의자 탭 5개 기록(`/api/interrogation/history`, 수치 없음), "2라운드 시작"·"지목하기"·닫기, **최소 지목**(용의자 선택 → 확인 → `/api/accuse` → "체포 성공"/"오인 체포" → `GameFlowManager.RequestEnding`), 상시 HUD(`1라운드 · 남은 질문 32` 등, 심문실 구역 밖에서 숨김). 좌석 대기에서 Break·Final 이면 자동으로 열림, **L 키**로 언제든(용의자 착석 중 제외). **2026-10-07 국과수 감정(UNITY-230)**: 감정이 끝났으면(`ForensicsDone`) 알림 한 줄 — 새로 열린 것이 있으면 "수상한 아이템들을 국과수 검증에 맡겼습니다.", 없으면 "국과수에 보낼 만한 증거를 확보하지 못했습니다." 그리고 단서 목록 = **주운** 감정서(`forensicsReportItemIds`) + `NewForensicsItemIds`. 한 줄은 `이름 — 요약`(설명의 글자 있는 첫 줄을 32자로 자름), 누르면 `ForensicsReportPanel.Show(item_id)`. 감정 전에는 알림·목록을 숨기고(목록 칸 배경은 남는다), 감정 뒤에는 2라운드·종료 화면에서도 남는다. 화면을 닫으면 보고서도 닫는다. 버튼 수는 늘지 않는다(목록 줄은 실행 중 템플릿 복제). 씬: `RoundUI/BreakPanel/ForensicsNoticeText`(탭과 기록 창 사이 띠)·`ForensicsList`(기록 창 오른쪽, ScrollRect)·`ForensicsReportPanel`(마지막 형제) — `Reviews/2026-10-07_Integration_Forensics.md` 3장 | `panel`, `hudText`, `suspectButtons`, `suspectIds`, `logText`, `nextRoundButton`, `accuseButton`, `accusePanel` 등, `useExternalAccuseUI`·`onAccuseRequested`(한지호 지목 UI 교체용), `openKey`, **`forensicsNoticeText`, `forensicsListRoot`, `forensicsEntryTemplate`(Button, 꺼 둔 채), `forensicsReportPanel`(비면 씬에서 찾음), `forensicsReportItemIds`(기본 `autopsy_report`·`phone_forensics`), `forensicsSummaryLength`(기본 32)** |
| `ForensicsReportPanel` | **2026-10-07 신규(UNITY-230).** 감정 결과·감정서 전문 보기. 쉬는 시간 화면의 단서 목록에서 줄을 누르면 열린다. 제목 = `item_name`, 본문 = `EvidenceState` 캐시의 `desc_after` 그대로(감정 완료 행은 서버가 2라운드 값으로 준다 — 클라이언트에 문구 없음). 캐시에 없으면 안내 한 줄 + 경고 로그. 열 때 `UIFocus.Acquire`, 닫을 때·꺼질 때 `Release`. **ESC·닫기 버튼**으로 보고서만 닫힌다(쉬는 시간 화면은 남음). 구분선은 문자(`─` 등, 폰트에 없음)가 아니라 씬의 얇은 `Image` | `Show(string)`, `Close()`, `IsOpen`, `CurrentItemId`; 인스펙터 `panel`(비면 자기 오브젝트), `titleText`, `bodyText`, `bodyScrollRect`(선택), `closeButton`, `closeKey`(기본 Escape) |
| `SuspectSelectRoundGate` | **2026-09-18 신규.** 한지호 선택 창(`SuspectUI` 루트)에 덧붙여, 이번 라운드 질문을 다 쓴 용의자 슬롯을 `CanvasGroup` 0.35·버튼 비활성으로 가린다. 슬롯 i = `/api/suspects` i번째 가정. **2026-09-23(UNITY-222)**: 같은 매핑으로 슬롯 자식 `Image` 에 초상화도 넣는다(스프라이트 캐시, 없으면 `Image` 끔) | `suspectManager`, `dimAlpha`, `doneLabelName`, `portraitImageName`, `portraitResourceFolder`, `hidePortraitWhenMissing` |
| `GameRestart` | **2026-09-23 신규(UNITY-223).** "처음부터 다시" — 용의자 5명 `POST /api/reset-tension` + `POST /api/inventory/reset` 을 **순서대로** 부르고 성공하면 `UIFocus.ReleaseAll()` 뒤 씬 재로드. 대상 5명이 다 차 있지 않으면 시작하지 않는다(부분 초기화 방지). 실패하면 그 자리에서 멈추고 다시 누르면 된다(초기화는 멱등) | `RestartGame()`, `IsRunning`, `OnProgress`, `OnFinished`, 인스펙터 `suspectIds`·`serverBaseUrl`·`reloadSceneOnSuccess` |
| `ItemSlotAcquiredFilter` | **2026-09-23 신규(UNITY-226).** 심문 아이템 창에서 **현장에서 얻지 않은 증거 슬롯을 숨긴다.** 한지호 `ItemInventoryManager`·`ItemSlot` 무수정 — 덧붙이는 컴포넌트. 슬롯↔증거 매핑은 자기가 `GET /api/inventory` 를 받아 만들고(씬의 `ItemSlot.itemId` 는 옛 값이라 믿지 않는다), 획득 여부 판정은 `EvidenceState` 하나로 한다. 매핑이나 `EvidenceState` 가 없으면 **아무것도 숨기지 않는다** | `hideUnacquired`, `serverBaseUrl`, `inventoryManager` |
| `SuspectNotebookTab` | **2026-09-23 신규(UNITY-222), 2026-09-24 목록 보강(UNITY-224).** 목록 줄에 썸네일(`suspectButtonIcons`)과 한 줄 요약(`subtitleTexts` — `profile` 의 첫 마침표 뒤 나머지, 24자 초과면 자름). 수첩 마지막 탭에서 용의자 5명의 초상화·이름·`profile`·`relations` 를 보여 준다(서버 값 그대로, 가공 없음). `NotebookManager` 무수정 — 공개 `tabPages`·`SwitchTab`·`OpenNotebook` 만 쓴다 | `OpenFor(string)`(밖에서 특정 용의자로 열기 — 호출처 없음, UNITY-71 때 연결), `Refresh()`, 인스펙터 `suspectButtons`·`portraitImage`·`nameText`·`profileText`·`relationsText`·`emptyText`·`tabIndex` |
| `Editor/SuspectPortraitCapture` | **2026-09-23 신규(에디터 전용).** 메뉴 `CrimeScene/용의자 초상화 찍기`·`… (보조 조명 강제)`. 모델 크기에 맞춰 배율(`bounds.size.y / 1.7`)로 거리·near·far 를 늘리고, 조준 높이는 **모델 top − 0.12 × 배율**(리그별 Head 본 높이 차이를 피한다), 찍는 동안 다른 용의자 `Renderer` 를 꺼 격리한다. 결과는 `Assets/Resources/SuspectPortraits/<id>.png` | 플레이어 빌드에 들어가지 않는다(`Editor` 폴더). **보조 조명 강제 메뉴를 쓴다** |
| `GameFlowManager` | **구역 전환 관리자 (UNITY-206, 코드 PR #169, 씬 연결 PR #182 2026-09-18).** `GameManager` 에 1개. `zones[]`(구역별 `roots`·`player`)와 `startZone` 을 인스펙터로 받아 이전 구역을 끄고 다음 구역을 켠다(순서: `UIFocus.ReleaseAll` → 이전 플레이어 `isUIActive=false`·끄기 → 이전 `roots` 중 다음에 없는 것 끄기 → 다음 `roots` 켜기 → 다음 플레이어 켜기). **`roots` 에는 그 구역에 있는 동안 항상 켜져 있는 것만 넣는다** — 평소 꺼 뒀다가 다른 관리자가 켜는 UI(`InterUI`·`SuspectUI`)는 넣지 않는다. 검증용 `[ContextMenu]` `검증: Opening 으로` 등(편집 모드에서는 무동작). 명세 `Specs/Game_Flow_Manager.md` | `Instance`, `Current`, `LastAccuseCorrect`, 이벤트 `OnZoneChanged(GameZone 이전, GameZone 다음)`, `RequestZone(GameZone)`, `RequestEnding(bool)`, `Restart()`, `GoOpening()`/`GoField()`/`GoInterrogation()` |
| `ZoneTriggerVolume` | 트리거 볼륨에 들어온 Player 태그가 있으면 `GameFlowManager.RequestZone(target)`. `once` 옵션. **씬에 아직 배치하지 않았다**(오프닝→현장 전환 방식 미확정 — `205_audio_sequence.md` 2장) | 인스펙터 `target`, `once` |
| `LoginSceneLoader` | **`Login.unity` 전용**(`AuthManager` 오브젝트에 붙어 있다). 로그인 버튼 클릭 때 `PlayerPrefs` 의 `AuthToken` 키를 지우고, 키가 다시 생기면(=이번 로그인 성공) `delayAfterSuccess`(1초) 뒤 `nextSceneName`(`Main_Scene`)을 한 번 로드한다. `timeout`(15초) 안에 안 생기면 감시를 멈춘다. 이 프로젝트의 유일한 씬 로드 | 인스펙터 `loginButton`, `nextSceneName`, `delayAfterSuccess`, `timeout` |
| `EvidenceState` | **증거 획득 상태 창구 (UNITY-42, PR #199, 2026-09-18).** `GameManager` 자식 1개. `Start` 에서 `GET /api/inventory` 를 받아 23종 캐시와 획득 집합을 만든다(실패 시 5초 뒤 1회 재시도). `Acquire` 는 `POST /api/inventory/acquire`, 성공하고 `already=false` 일 때만 `OnAcquired` 발행. 발행 직후 씬에 `RoomInventoryManager`(Sleepyeon) 가 있으면 공개 API `AcquireItem` 을 불러 방별 인벤토리를 갱신한다(호환 브리지). 명세 `Specs/Evidence_Acquisition.md` | `Instance`, `IsReady`, `AcquiredIds`, `IsAcquired(id)`, `TryGetItem(id, out EvidenceItem)`, `Refresh()`, `Acquire(id, onDone)`, `ResetAll(onDone)`, 이벤트 `OnAcquired(string)`, `OnChanged`, DTO `EvidenceItem`(snake_case) |
| `FieldPrompt` | **2026-10-06 신규(UNITY-236).** 현장 안내 문구 하나를 **주인(owner) 단위로** 관리한다. `Show(owner, text)`·`Hide(owner)` — 자기가 주인일 때만 숨기므로 트리거가 겹칠 때 남의 안내를 지우지 않는다. 씬 `Field/FieldUI` 에 1개. 없으면 호출하는 쪽이 조용히 넘어간다(심문·오프닝 구역에는 없다). **알려진 낮음 결함**: A 진입 → B 진입 → B 만 이탈이면 안내가 사라지고 A 가 다시 띄우지 않는다(S3·통합 실측, 그대로 두기로 판정) | `Instance`, `Show`, `Hide`; 인스펙터 `root`, `label`, `keyHint` |
| `FieldInteractable` | **2026-10-06 신규(UNITY-236).** 서랍·액자·침대 밑처럼 **조작해야 드러나는 것**에 붙인다. `E` 로 `revealTargets` 를 켜고 `movingPart` 를 목표값으로 보간한다(애니메이터 없음). 윤곽선을 `Awake` 에서 자동 생성(`hideFlags = DontSave`), `highlightRadius` 안에서 켠다 — 트리거보다 넓어 **방에 들어서면 보이고 다가가면 안내가 뜬다.** 조작을 마치면 윤곽선을 끈다. `PlayerController.IsBlocked` 를 지킨다 | 인스펙터 `promptText`, `revealTargets`, `motion`(None/Move/Rotate), `movingPart`, `duration`, `openOnce`, `promptAfterOpen`, `sfx`, `highlight`, `highlightRadius`, `outlineMaterial` |
| `Shaders/FieldOutline.shader` | **2026-10-06 신규(UNITY-236).** 인버티드 헐 윤곽선(`Cull Front`, 버텍스를 노멀 방향으로 밀기). URP 렌더러 기능을 쓰지 않는다 — 파이프라인 에셋 `Assets/etc/Settings/URP-HighFidelity.asset` 이 팀 공용이고 편집 금지라서다. 머티리얼은 `Assets/Jeong/Resources/FieldOutline.mat`(`Resources.Load` 폴백) | `_Color`, `_Width` |
| `EvidencePickup` | 현장 증거 오브젝트마다 1개. 트리거 콜라이더 안에서 **E 키**(`Inter_Trigger` 패턴 — `Player` 태그 진입/이탈, 재진입 보정, `PlayerController.IsBlocked` 면 무시). 성공 시 안내 숨김·자기 비활성(`hideWhenAcquired`). `OnChanged` 로 획득 상태를 다시 맞춘다. 알려진 낮음 결함: 플레이어가 큐브 A 의 트리거 안에 있을 때 초기화로 `OnChanged` 가 오면 다른 큐브가 공유 안내를 끌 수 있다(S3 D1, 통합 실측 미재현, UNITY-97 라운드에서 수정) | 인스펙터 `itemId`(비면 오브젝트 이름), `promptUI`(공유 가능), `hideWhenAcquired`, `player`; `ItemId`, `IsAcquired`, `HideWhenAcquired` |
| `EvidenceToast` | 씬에 1개. `OnAcquired` → `format`("「{0}」 확보")으로 `seconds`(2) 동안 표시(겹치면 교체). `OnChanged` → `pickupRoot`(비면 씬 전체) 아래 `EvidencePickup` 을 획득 여부에 맞춰 켜고 끈다(다시 하기 복구) | 인스펙터 `label`, `seconds`, `format`, `pickupRoot` |

## 2. 흐름

```
Inter_Trigger [E] → Inter_Manager.StartInterrogation()
  ├ interrogationTrigger.SetActive(false)
  └ MoveToSeatRoutine: CharacterController 끔·실제 카메라 높이 기억 → approachPoint 로 XZ 이동(max(거리/1.5, 0.8)s, 몸 회전·pitch verticalRot 함께) → 0.3s → seatPoint 로 0.8s 착석(카메라 높이 기억값→sitting) → 0.5s
       → isPlayerSeated = true → suspectSelectUI.SetActive(true)
[Jiho] SuspectManager 심문 버튼
  → ChatManager.SetCurrentSuspect(id) → POST /api/suspects/interrogate → 선택 캔버스 off → SuspectEntrance.TriggerWalkToChair()
       → WalkToChairRoutine: moveSpeed 2.0 으로 targetChairTransform 까지 → 기준점 XZ 로 0.15s 보간 → 의자 Y 회전까지 180°/s 회전 → isSitting=true
       → Sitting Idle 진입(최대 3s 대기) → FindObjectOfType<Inter_Manager>().SetSuspectArrived(true)   (상체 레이어 1 은 그와 따로 Sitting Idle + 1s)
  → isPlayerSeated && isSuspectSeated → Inter_UI.mainPanel on, SetupInterrogationUI(10)  (초기 긴장도 10 하드코딩 ⚠ 서버값과 다를 수 있음)
ChatManager.OnClickSend
  → 플레이어 말풍선 → 0.5s → "음. . ." 말풍선 → POST /api/chat (4s 넘으면 "그거는요 . . .")
  → 응답: 말풍선 갱신, ApplySuspectEmotion(emotion), Inter_UI.UpdateBPM(tension), 이벤트 발행
     (응답 대기 중 용의자를 바꾸면 그 응답은 보낸 용의자 기록에만 저장, 화면·애니메이션·BPM 은 건드리지 않음 — 콘솔 `[대답 보류]`)
InterPanel/CloseButton("돌려보내기") → Inter_UI.OnClickClose → Inter_Manager.RequestDismiss → DismissSuspect → 좌석 대기
RoundUI/StandUpButton("일어나기", 좌석 대기에서만 보임. 앵커·피벗 (1, 0), anchoredPosition (-40, 140) — 2026-10-07 쉬는 시간 화면의 "처음부터 다시"와 겹쳐 (-40, 40) 에서 올림) → Inter_Manager.StandUp → 기립·복귀
  → Inter_UI.HideUI → SuspectEntrance.TriggerLeaveChair (기립 → 원위치로 걷기) → 플레이어 기립 연출(카메라 높이를 착석 때 기억한 값으로 복귀) → CharacterController 켬
  → OnInterrogationEnded → 조작 복구·커서 잠금 → interrogationTrigger.SetActive(true) → E 로 재진입 가능
용의자 전환: SetCurrentSuspect(B) → 말풍선 전부 제거 → B 의 기록 복원 (A 로 돌아오면 A 기록 복원). 종료 시 ResetConversation 은 호출하지 않는다 (대화 유지 결정)
```

심문실 플레이어 시작 위치: 씬의 `Player (Interrogation)` 은 심문실 안 **(−41.50, 0.41, −18.50), 회전 Y 270**(플레이어 의자 쪽, 2026-10-07 UNITY-239 통합). `GameFlowManager` 는 구역 진입 때 플레이어 위치를 정하지 않으므로(켜고 끌 뿐) **씬 배치값이 시작점**이고, 같은 구역으로 다시 들어오면 마지막 위치가 유지된다 (`Reviews/2026-10-07_Integration_Seating.md` 2-2).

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
| `InterragationRoom.prefab` | 심문실 전체 (용의자 5명 배치, 의자, 책상). 용의자 착석 기준점 `SittingPivot`(`Suspect_Chair` 자식)은 **의자 가운데**(로컬 x 0, 2026-10-07 UNITY-239), Y 회전 0° — `alignToChairRotation` 으로 용의자가 이 방향으로 앉는다 — `Assets/Main/Prefabs`, `Assets/Sleepyeon/Prefab` 에 사본 있음 (⚠ 원본 하나로 정리) |
| ↳ 구조 (2026-10-07, UNITY-242 PR #357 — UNITY-238 시안 A 를 교체) | 루트 직속은 셋: **`INTERACTION`**(의자·기준점·용의자 5명, 그대로), **`Room_OPS`**(로컬 (−7.21, 0.40, 2.80), 스케일 **2.6** — `OfficeAndPoliceStation` 팩 프리팹 인스턴스로 지은 취조실, 스토어 사진 기준), **`Lights_OPS`**(실시간 조명 6개 — 책상 위 키 스폿·필·복도 점광, 용의자 얼굴용 `Face_Key`·`Face_Fill`·`Face_Rim`. 위치는 시안 A 와 같고 세기·색만 더 어둡고 차갑게. 값은 `Reviews/2026-10-07_Integration_InterrogationRoomOPS.md` 4장). 시안 A 의 `Room_Seo`(시각물·`Colliders`)·`Lights_Seo` 는 없다. 배율은 `Room_OPS` 한 곳에만 건다. 방은 팩 6 × 6 m(벽 위 흰·아래 짙은 녹청 벽돌 `Wall_Brick_Green`), 북쪽 벽에 큰 관찰창과 그 너머 어두운 관찰실, 매단 형광등·서랍장·초록 비상구 표지. **책상 2개**(`Table_office (Suspect)`·`(Player)`, 플레이어 쪽을 맞붙여 추가) 위에 물잔 둘과 서류(플레이어 쪽). 콜라이더는 팩 벽·바닥·책상·서랍장·문에 붙은 박스를 그대로 쓰고, 의자 시각물·소품은 콜라이더를 껐다. **`Suspect_Chair`·`Player_Chair` 는 `MeshRenderer` 만 끄고 박스 콜라이더·기준점은 남긴다** — 의자 시각물(`Chair_wooden`)은 `Room_OPS` 아래에 있고, 기준점 위치는 바뀌지 않았다. **서쪽 벽에 용의자용 문 `Door_Wooden_Black`**(닫힘, 경첩 팩 (−3, 0, −0.5) Y −90, 월드 문 가운데 z −24.90)이 있다 — 애니메이터는 자식 `Door_Metal_Gray_mesh` 에 있고(컨트롤러 `Door`) 열리면 복도 쪽(−X)으로 돈다. 문 밖 **복도가 용의자 대기 위치**(시작 로컬 (−22.52, 0.151), 문까지 7.57). 문 열림 코드(`InterrogationDoor`)는 UNITY-243 진행 중이라 아직 없어, 지금은 용의자가 닫힌 문짝을 관통해 드나든다 |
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
| 7 | ~~심문 종료는 닫기 버튼만. ESC 미사용~~ → **2026-09-18 라운드제로 바뀜:** 닫기·ESC = 용의자 돌려보내기, 기립은 "일어나기" 버튼만. 대화는 초기화하지 않음 | 결정 (2026-09-09 → 2026-09-18) |
| 9 | ~~용의자 선택 UI 만 열린 상태에서는 닫는 경로가 없음~~ | **해결 (2026-09-18, UNITY-221)** — 좌석 대기에서 `RoundUI/StandUpButton`("일어나기") |
| 10 | 기립 미끄러짐 (`Sit to Stand` 도중 걷기 시작) | **해결 — PR #62 (머지 대기)**. `IsInSittingState` 가 `Sit to Stand` 포함. 통합 측정: 닫기 후 2.316s 에 걷기 시작, 그 전 이동 0 (`Reviews/2026-09-10_Integration_round3.md`). 같은 PR 에 B-2 커서 4줄 삭제, B-3·B-4 가드, B-6 `OnDisable`, B-7 주석, B-9 `EmotionIndex` 초기화. 남은 🟡: b-2 폴백 오발동 저확률, b-6 비활성 시 플래그 잔존, B-5 간헐(Sleepyeon 이관으로 해소) |
| 11 | 긴장도 초기화 수단 없음 (서버 인메모리 긴장도가 테스트마다 누적) | **해결 — PR #65 (머지 대기)**. `InterPanel/ResetTensionButton`(에디터·개발 빌드 전용) → `ChatManager.ResetTension`. 이월 🟡 r4-1~r4-4 (`Integration/Integration_2026-09-11_round4.md` 4장) |
| 8 | `SuspectEntrance.interrogationUI`, `Inter_Manager.OnSelectSuspect` 미사용 | 정리 예정 |

## 6. 테스트 체크리스트 (Play Mode)

- [ ] E → 착석 → 선택 → 입장 → 심문 패널 → 질문 2회(감정·BPM 갱신) → 닫기 → 원위치·재진입
- [ ] 증거 첨부 후 전송 시 payload `is_item=true` 와 첨부 해제
- [ ] 서버 다운 시 "미안해요…" 말풍선 후 다음 전송 가능
- [ ] 용의자 A→B→A 전환 시 대화 복원

---
**관련 문서**: `100_game_design.md` · `203_suspect_items.md` · `206_server.md` · `Specs/Interrogation_Flow.md` · `Specs/Forensics_Round2.md`
