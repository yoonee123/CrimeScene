# 201 — 공통 기술 규약 (폴더 소유권 · 통합 씬 · 데이터 계약 · 협업 규칙)

> 4명이 한 Unity 프로젝트에서 동시 작업하기 위한 규약. 충돌 방지가 이 문서의 최대 목적.
> 세션 운영 규칙(브레인/S2/S3)은 루트 `CLAUDE.md`.

## 1. 프로젝트 설정

| 항목 | 값 |
|---|---|
| Unity | 2022.3.62f3 LTS (전원 동일 버전) |
| 렌더 | URP 14.0.12 |
| 입력 | 레거시 `UnityEngine.Input` (`activeInputHandler: 0`). Input System 패키지 사용하지 않음 |
| UI | uGUI + TextMeshPro 3.0.7. 폰트 `Assets/Resources/Font`, `Assets/Jeong/Font` |
| 기타 패키지 | Timeline, Visual Scripting, Test Framework, glTFast, Unity MCP(로컬 개발용, 7장) |
| 어셈블리 | asmdef 없음 — 전부 Assembly-CSharp. 네임스페이스 없음(전역) |
| 테스트 | 없음. 추가 시 `Assets/Tests/EditMode`, `Assets/Tests/PlayMode` |
| 빌드 씬 | `Assets/Jiho/Login.unity`(0) · `Assets/Main/Main_Scene.unity`(1). 존재하지 않던 `SampleScene` 항목은 제거됨 (UNITY-208, PR #182, 2026-09-18). 바꿀 일이 있으면 통합 세션이 커밋한다 |
| 씬 개수 | **두 개로 고정**(2026-09-15 확정) — `Assets/Jiho/Login.unity`, `Assets/Main/Main_Scene.unity`. 오프닝·현장·심문·엔딩은 `Main_Scene` 안에서 오브젝트를 켜고 끈다. **씬 전환을 새로 만들지 않는다** (`Planning/Plan_Presentation_2026-10-27.md` 1-1) |

### 1-1. 발표 빌드 만드는 법 (2026-10-22, PR #603)

발표(10/27)는 빌드로 직접 플레이한다(`Planning/발표_라이브시연_5분.md`). 빌드는 통합 세션이 메인 트리에서 에디터로 만든다. **지금 빌드: 2026-10-22 12:01**(방 시간 4분, main `7521101` = PR #609 — 빌드 확인 `Reviews/2026-10-22_Integration_RoomTime4min.md`). 그 전 빌드(방 2분, 09:45)는 `C:/Unity/Builds/CrimeScene_Presentation_1027_2min/` 에 대체용으로 남겼다.

| 항목 | 값 |
|---|---|
| 발표 모드 | `Main_Scene` `GameManager` 의 `DemoSkip.demoMode` **켬**(main 에 그대로 둔다), `showHint` 끔 — `Specs/Demo_Skip.md` |
| 해상도 | Fullscreen Mode **Fullscreen Window**, Default Is Native Resolution **끔**, 기본 **1920×1080**(16:9 고정). 16:10 모니터에서는 위아래 검은 띠. Unity 2022.3 Standalone 의 Supported Aspect Ratios 는 직렬화되지 않는 항목이라 쓰지 않는다 |
| HTTP | Allow downloads over HTTP **Always allowed** — 서버가 `http://15.165.65.99:3000` 이다 |
| 빌드 | 씬 0 Login · 1 Main_Scene, Windows x86_64, Development Build 끔. 결과물은 **저장소 밖** `C:/Unity/Builds/CrimeScene_Presentation_1027/CrimeScene.exe`(약 1.76 GB) — 커밋하지 않는다 |
| 실행 로그 | `%USERPROFILE%/AppData/LocalLow/DefaultCompany/My project/Player.log` |
| 빌드 뒤 잡음 | 빌드가 `Assets/etc/Settings/URP-*.asset` 셋(셰이더 사전 필터 값)·`ProjectSettings/*BurstAotSettings*.json` 둘을 바꾼다 — 커밋하지 않고 `git restore` |
| 서버 쪽 키 | 심문실 F8·F9·F10·F11 은 실서버 `DEMO_MODE=1` 일 때만 동작(`206_server.md` 6장). 오프닝·현장 F9 는 서버 없이 된다 |

## 2. 폴더 소유권 (1인 1폴더)

| 폴더 | 담당 | 내용 | 문서 |
|---|---|---|---|
| `Assets/Jeong/` | 정서윤 | 심문 흐름, 채팅, 플레이어, 용의자 애니메이션·프리팹 | `202` |
| `Assets/Jiho/` | 지호 | 용의자 선택 UI, 아이템 인벤토리 슬롯, `SuspectSelect_Scene` | `203` |
| `Assets/Sleepyeon/` | 슬립연 | 방별 증거 인벤토리, 수첩, 조력자 대사, 문, 스톱워치, 커서, `Sleep_yeon_Scene` | `204` |
| `Assets/Yeonju/` | 연주 | 오디오 매니저, 오프닝·전화 연출, 타자기, 발소리, `Interrogation Room`·`YJ_Test_Scene` | `205` |
| `Assets/Main/` | 통합 (정서윤) | `Main_Scene.unity`, 통합용 프리팹 사본 | 3장 |
| `Assets/Resources/` | 공용 | `ItemIcons/`, `Font/`, `Prefabs/` — 추가는 자유, 삭제·개명은 전원 공유 |
| `Assets/etc/` | — | Unity 샘플 Readme. 수정·참조 금지 |
| `Server/` | 서버 담당 (⚠ 확인 필요: 누구) | Node 서버 | `206` |
| `Docs/` | 전원 | 문서. 자기 담당 문서는 자기가 갱신 |

### 소유권 규칙

1. **남의 폴더의 스크립트·프리팹·씬을 수정하지 않는다.** 필요한 변경은 소유자에게 요청하거나, 발견 내용을 `Docs/Reviews/` 보고서에 파일·줄·이유로 남긴다
2. 남의 클래스는 **public API 호출만** 한다 (예: `SuspectManager` → `ChatManager.SetCurrentSuspect`). 호출되는 public 시그니처를 바꿀 때는 호출자에게 먼저 알린다 (4장의 접점 표)
3. 공용으로 필요한 기능은 **프리팹 + public API** 로 납품하고, 씬 배치는 통합 담당이 한다
4. `Main_Scene.unity` 와 인스펙터 연결은 통합 담당만 수정한다. 팀원은 자기 테스트 씬에서 검증한 뒤 "인스펙터 연결 메모"를 함께 넘긴다
5. `ProjectSettings/` 변경(태그·레이어·빌드 씬·입력)은 전원 공유 후 통합 담당만 커밋

## 3. 통합 씬 (`Assets/Main/Main_Scene.unity`) 구성 — 2026-09-16 기준

> **씬에 무엇이 있는지 확인할 때 주의.** 프리팹 인스턴스는 씬 파일에 **프리팹 guid + 덮어쓰기**만 저장한다. 그래서 `Main_Scene.unity` 에서 스크립트 `.cs.meta` 의 guid 를 세면 프리팹 안에 든 컴포넌트가 **0 개로 나온다.** 예: `SuspectManager` 스크립트 guid 는 씬에 0 회 등장하지만 `Assets/Jiho/SuspectManager.prefab` 인스턴스로 실제로 올라가 있다. 프리팹을 펼쳐서 확인해야 한다. 2026-09-15·16 에 이 함정으로 두 번 잘못 판단했다.

| 오브젝트 | 스크립트 | 비고 |
|---|---|---|
| `GameManager/InterrogationManager` | `Inter_Manager` | 카메라 높이 4 / 3.5 / 수직 20 으로 오버라이드. `endWithEscapeKey = false`. `escapeBlockingPanels` = [`Noteebook_Canvas/Panel`, `GuideUI/GuideRoot`](2026-10-16 UNITY-259) |
| `GameManager/ChatManager` | `ChatManager` | Jiho/Prefabs/ChatManager.prefab 인스턴스 |
| `GameManager/SuspectManager` | `SuspectManager` | 상시 활성 → 용의자 목록은 씬 로드 시 1회 조회 |
| `GameManager/ItemInventoryManager` | `ItemInventoryManager` | |
| `InterUI` | `Inter_UI`, `CanvasMouseController` | 자식 `InterPanel`(`CloseButton` → `Inter_UI.OnClickClose` — **2026-10-16 UNITY-259 부터 대화창 머리줄 `InterPanel/Scroll View/Header/CloseButton`**("돌려보내기"), `UserInputField`, `SendButton`, 디버깅 버튼 `ResetTensionButton` 은 **꺼 둠**(2026-10-16)), `BpmPanel`, `InteractText`(비활성), `NoticeBox`. **`CanvasMouseController.cursorTexture` 는 비움**(2026-10-16 사용자 확정 — 기본 커서. `SuspectUI` 도 같다). `Inter_UI.interrogationManager` ← `InterrogationManager`. **`InterPanel` 은 화면보다 크고 중심이 −129 어긋나 있어 그 오른쪽 위 앵커가 화면 밖이다** — 화면 오른쪽 위 구석에 붙일 UI 는 `InterPanel` 이 아니라 `InterUI` 캔버스 루트에 붙인다(2026-10-08 UNITY-244 심박수 판) |
| `InterUI/BpmPanel` | (`Inter_UI.bpmPanel`) | **2026-10-08 교체 (UNITY-244, 씬 PR #371).** 심전도 판. `InterUI` 루트 마지막 자식, 앵커·피벗 (1,1), (−20, −90) → **2026-10-16 (−20, −128)**(위 오른쪽 아이콘 둘 아래로, UNITY-259), 260×100, 하위 `Canvas`(overrideSorting 끔, `GraphicRaycaster` 없음). 자식 `Ecg`(`EcgGraph` → `ecgGraph`)·`Number`(→ `bpmText`)·`Label`("BPM" → `bpmLabelText`). 옛 하트 상자는 `BpmPanel_Old`(안의 `Panel` 꺼 둠, 참조 없음). 상세 `202_interrogation.md` 4장 |
| `ItemSlotPrefab` ×25(2026-10-20 #574 로 23 → 25) | `ItemSlot` (프리팹 인스턴스) | `ItemInventoryManager.prePlacedSlots` 에 순서대로 연결된 고정 슬롯 (증거 23종) |
| `SuspectUI` | `CanvasMouseController` | 용의자 선택 캔버스. `cursorTexture` 비움(2026-10-16 — 기본 커서) |
| `Player (Interrogation)` (활성) | `PlayerController`, `PlayerFootsteps` | 자식 `Main Camera`(**Post Processing 켬** — 심문실 `Volume` 용, 2026-10-10 UNITY-246. 다른 구역 플레이어 카메라는 꺼져 있고 URP 에셋은 그대로). Interrogation 구역의 플레이어. 활성으로 저장돼 있지만 **2026-10-14 부터 `startZone = Opening`** 이라 Play 시작 때 `GameFlowManager` 가 끈다 |
| `Player (Office)` (**비활성**) | `PlayerController`, `PlayerFootsteps` | Opening 구역의 플레이어 — `GameFlowManager` 가 켠다. `CanvasMouseController` 2개가 이쪽을 가리킴 (⚠ 재연결 필요, S3 H2) |
| `InterragationRoom` 프리팹 | `Inter_Trigger`, `SuspectEntrance` ×5, 의자 | Jeong/Prefabs. **조명은 프리팹 안(`Lights_OPS`, 실시간 6개)이다**(2026-10-07, UNITY-238 PR #340 → UNITY-242 PR #357 에서 이름·값 변경). 씬에서 덧붙였던 `Plane001 (1)`·`Point Light`·`Spot Light`·`Spot Light (1)` 과 두 스폿의 자식 `Global Volume`×2 는 지웠다. 씬 덧붙임으로 남은 것은 `INTERACTION` 아래 용의자 5명과 삭제 1건뿐. **용의자 5명 시작 위치는 인스턴스 로컬 z 0.151**(x −22.52·y 0, 월드 (−63.16, −24.95)) — 시작점 → `SittingPivot` 직선이 서쪽 문 가운데를 지나게 −1.67 에서 옮겼다(UNITY-242 PR #357). 구조는 `202_interrogation.md` 4장 |
| `Office Room` 프리팹 (**루트만 비활성**) | `OpeningSequence`, `PhoneTrigger`, `ShowTextOnInput` | 정본 `Assets/Main/Office Room.prefab`(2026-09-17 PR #168, 끝 공백 제거·guid 유지). 자식 `INTERACTION` 은 활성으로 저장. 루트와 `Player (Office)` 를 켜면 오프닝이 돈다. `OpeningSequence.playerObject`·`playerCamera` 는 씬에서 `Player (Office)` 로 덮어써 연결돼 있다. 음원 3종은 재연결됨(UNITY-218, PR #174). 남은 문제는 `205_audio_sequence.md` 2장. **2026-10-14 오프닝 출구 (UNITY-97, 씬 PR #445)**: `INTERACTION/FieldExitDoor` — 사무실 문(로컬 z −4.4) 앞 바닥 트리거 상자(중심 (0, 1.0, −3.2), 2.8 × 2.2 × 2.0) + `ZoneDoor`(target Field, `현장으로 출발`, **`startLocked = true`** — 2026-10-14 오프닝 전화 통합(UNITY-253, 씬 PR #456)에서 켰다. `INTERACTION/Phone_System` 의 `PhoneTrigger.onCallFinished` → 이 문의 `ZoneDoor.Unlock`(인자 없음)으로 반장 대사가 끝나면 열린다. `PhoneTrigger.acceptAudioSource` ← `Phone_System/Accept_Audio`. 문 오브젝트는 `INTERACTION` 아래 처음부터 켜져 있어야 한다), 안내 `Opening_Canvas/FieldExitPrompt`(TMP Pretendard Black 40 흰색, 화면 가운데 (0, −80), 꺼 둠 — 독백·전화 안내 패널과 겹치지 않음) |
| `'@AudioSystem'` | `AudioManager` | ~~`ambienceSource` 미연결~~ **2026-10-16 연결 (UNITY-261, 씬 PR #557)**: `ambienceSource` ← 자식 `Ambience_Source`(전에는 비어 있어 `PlayAmbience` 가 예외를 냈다), `Ambience_Source` playOnAwake 끔(전에는 사무실 환경음이 구역과 무관하게 게임 내내 났다), `bgmVolume` **0.35**·`ambienceVolume` **0.4**. 구역 소리는 `GameAudio` 가 바꾼다(아래 행). 상세 `205_audio_sequence.md` 1장 |
| `GameManager` · 캔버스들 (소리) | `GameAudio`·`UiClickSound`(Jeong) | **2026-10-16 통합 (UNITY-261·262, 씬 PR #557).** `GameManager` 에 `GameAudio`(구역별 BGM·환경음 — 칸 값은 `202_interrogation.md` 1장). `UiClickSound`(`clickClip` `4_UI/버튼 누르는 소리_677861`)는 `InterUI`·`RoundUI`·`RoundUI/BreakPanel/Card/ForensicsList`·`GuideUI`·`Ending/EndingCanvas`·`Noteebook_Canvas`·`InterragationRoom/InterrogationTopUI` 에 하나씩. 누설 소리 전용 `InterUI/LeakAudio`(`AudioSource` 볼륨 0.5, clip 없음 → `Inter_UI.leakAudioSource`) |
| `InterUI/BpmPanel/SessionInfoText` (**비활성**) | (`Inter_UI.sessionInfoText`) | **2026-09-16 신설 (PR #118).** 남은 질문·증거 수 표시. 2026-10-08(UNITY-244) `InterPanel` 에 둔 채 심박수 판 바로 아래(8px)로 옮겼다 — 피벗 (1,1), (1069, 342), 360×40, 위·오른쪽 정렬. **2026-10-16(UNITY-259 씬 PR #508)**: 아이콘 아래로 내린 심박수 판 뒤에 가려져 `InterUI/BpmPanel` 의 자식(판 바로 아래 오른쪽 정렬)으로 옮긴 뒤 **꺼 뒀다**(안 A, 사용자 선택 — 남은 질문은 대화창 머리줄·왼쪽 위 `RoundUI/HudText` 만). `Inter_UI` 는 글자만 바꾸고 켜고 끄지 않는다 |
| `InterUI/InterPanel/SessionNoticeText` | (`Inter_UI.noticeText`) | **2026-09-16 신설.** 질문 소진·세션 소진·증거 거절 안내. 기본 비활성. **`InterPanel/NoticeBox` 와 다른 오브젝트다** — `NoticeBox` 는 `ItemInventoryManager` 전용이라 재사용하면 `HideNotice()` 가 잠금 사유까지 지운다(2026-10-15 UNITY-255: `NoticeBox` 는 대화창 입력줄 `InterPanel/Scroll View/InputArea/NoticeBox` 로 옮겨 증거 칩이 됐다) |
| **수첩** | `NotebookManager`, `NotebookToggle` | **2026-09-14 통합 (PR #87·#88). Tab 키로 열고 닫는다.** 심문 중에도 열린다. **2026-10-14 (UNITY-252, 코드 PR #427)**: 허용 구역(`allowedZones`, 기본 Field·Interrogation)에서만 Tab 으로 열리고(열린 수첩을 닫는 Tab 은 언제나 받는다), **구역이 바뀌면 소리 없이 닫힌다** — 오프닝·엔딩에서는 열리지 않는다. 관리자가 없는 씬(연습 씬)은 어디서나 Tab. 씬 연결 없음(필드 기본값) |
| `GameManager` | `GameFlowManager` | **2026-09-18 통합 (PR #182, UNITY-206).** `zones` **4항목**(Field 는 PR #202, Ending 은 씬 PR #437) — Interrogation = `roots` [`InterragationRoom`] + `Player (Interrogation)`, Opening = `roots` [`Office Room`] + `Player (Office)`, **Field = `roots` [`Field`] + `Player (Field)`**, **Ending = `roots` [`Ending`] + 플레이어 없음**. `startZone` 은 **2026-10-14 부터 `Opening`**(씬 PR #445 — 오프닝 출구가 붙어 보류 해제, 그전엔 Interrogation). `InterUI`·`SuspectUI` 는 어느 구역의 `roots` 에도 넣지 않는다(넣으면 재진입 때 선택 창이 열린 채 시작 — `Specs/Game_Flow_Manager.md` 4-1). **Ending 구역 있음**(2026-10-14, UNITY-249, 씬 PR #437 사용자 머지): 씬 루트 `Ending` 은 **꺼서 저장**, `EndingPlayer`·`VideoPlayer`·`AudioSource`, 자식 `EndingCamera`(검정 Solid Color, Culling Mask 없음) + `AudioListener`, `EndingCanvas`(Screen Space Overlay, **정렬 100** — 엔딩 중에도 켜져 있는 `RoundUI` 20·수첩 10 위) 아래 전체 화면 `Screen`(RawImage)·`AfterPanel`("다시 하기", 꺼 둠). 상세 `Reviews/2026-10-13_Integration_DemoEnding.md` 4장. `ZoneTriggerVolume` 은 쓰지 않은 채 2026-10-16 지웠다(#511, UNITY-256) — 구역 사이는 `ZoneDoor`(오프닝 출구·현장 출구)·`FieldRoomTimer`(다섯 방 소진)·지목(`RequestEnding`)으로 이어진다(2026-10-14). Play 중 컴포넌트 우클릭 `검증: … 으로` 메뉴도 그대로 있다 |
| `GameManager/FadeCanvas` | `ScreenFader`(Jeong) | **2026-10-14 통합 (UNITY-97, 씬 PR #445).** Screen Space Overlay, **정렬 1000**(엔딩 `EndingCanvas` 100 보다 위 — 가장 위), `CanvasScaler` 1920×1080·0.5, `GraphicRaycaster`. 자식 `FadeImage`: 전체 화면 검정 알파 0, Raycast 꺼 둠(페이드 중에만 코드가 켬). 페이드 0.4/0.1/0.4 초. 상시 켜진 `GameManager` 아래라 구역과 무관하게 남는다 |
| `GameManager/RoundState` | `RoundState` | **2026-09-18 통합 (UNITY-221, 씬 PR #225).** 라운드 상태 싱글턴. `EvidenceState` 옆 |
| `RoundUI` (씬 루트) | `RoundBreakPanel` | **2026-09-18 통합.** Screen Space Overlay, **sortingOrder 20**(InterUI·SuspectUI 0, 수첩 10). **`GameFlowManager` roots 밖**(HUD 는 스크립트가 구역을 보고 숨긴다). 자식 `HudText`, `BreakPanel`(처음 꺼짐: 탭 5·`LogScroll`·2라운드 시작·지목하기·닫기), `BreakPanel/AccusePanel`(처음 꺼짐, 최소 지목), **`StandUpButton`**("일어나기", `Inter_Manager.StandUp`) — 선택 창으로 끄고 켜는 것이 `SuspectUI` 캔버스 전체라 그 안에 두면 쉬는 시간 좌석에서 갇히므로 `RoundUI` 에 둔다(통합 판단, 브레인 채택). **2026-10-16 다시 꾸밈(UNITY-259 씬 PR #508)**: 기록 화면은 `BreakPanel/Card`(1800×900 — 탭 `SuspectTab_0~4`·말풍선 `LogScroll/Viewport/Content`·국과수·아래 줄), 지목 화면은 `AccusePanel/AccuseCard`(카드 다섯), `RestartConfirmPanel/RestartCard`. `StandUpButton` 은 형제 순서를 `BreakPanel` 앞으로(기록 화면 막 뒤). `RoundBreakPanel.interManager`·`chatManager`·`notebookToggle` 은 씬 오브젝트로 직접 연결. 열기는 위 [기록] 아이콘(아래 `InterrogationTopUI`) — L 키 없음. 구성 상세 `202_interrogation.md` 4장 |
| `InterragationRoom/InterrogationTopUI` | (`RoundBreakPanel`·`InterrogationGuide` 버튼) | **2026-10-16 통합 (UNITY-259, 씬 PR #508).** 위 오른쪽 아이콘 캔버스 — 심문실 구역 루트 아래라 **심문실에서만 보인다**. Screen Space Overlay **정렬 25**, `CanvasScaler` 1920×1080·0.5. 자식 `RecordButton`([기록] → `RoundBreakPanel.ToggleFromButton`)·`GuideButton`([안내] → `InterrogationGuide.Open`(0))·`BlockedNoticeText`(처음 꺼짐 → `RoundBreakPanel.blockedNoticeText`). 아이콘 그림 `Assets/Jeong/Image/UI/Icon_Record.png`·`Icon_Guide.png`(64×64 흰색, Sprite) |
| `GuideUI` (씬 루트, `RoundUI` 다음) | `InterrogationGuide`(Jeong) | **2026-10-16 통합 (UNITY-259, 씬 PR #508).** 심문실 안내판 6장. Screen Space Overlay **정렬 30**, `CanvasScaler` 1920×1080·0.5. 캔버스 오브젝트가 늘 켜져 있어 구역 전환(`OnZoneChanged`)을 받는다 — 자식 `GuideRoot`(처음 꺼짐, `root`)가 안내판이고 `Inter_Manager.escapeBlockingPanels` 에 들어 있다. `GameFlowManager` roots 밖. 동작 `202_interrogation.md` 1장 |
| `InterUI/InterPanel/Itemch` + `ItemSlotAcquiredFilter` | (한지호 아이템 창에 덧붙임) | **2026-09-23 통합 (UNITY-226, PR #267).** 현장에서 얻지 않은 증거 슬롯을 숨긴다. 심문을 시작할 때마다 켜지는 오브젝트라야 해서 `Itemch` 에 붙였다(`ItemInventoryManager` 는 상시 활성인 `GameManager` 에 있다) |
| `SuspectUI` + `SuspectSelectRoundGate` | (한지호 프리팹 인스턴스에 덧붙임) | **2026-09-18.** 라운드를 마친 용의자 슬롯 회색(0.35)·버튼 비활성. 심문 UI 닫기 버튼 글자는 **"돌려보내기"**. **2026-09-23(UNITY-222)**: 같은 컴포넌트가 슬롯 자식 `Image` 에 초상화(`Resources/SuspectPortraits/<id>`)도 넣는다. 슬롯 `Image` 는 179.78 정사각·`preserveAspect`·스프라이트 비움(런타임 주입). 슬롯 인스턴스 5개의 **`leave_Button` 은 꺼져 있다**(프리팹 원본 무수정) |
| `GameManager/GameRestart` | `GameRestart`(Jeong) | **2026-09-23 통합 (UNITY-223, PR #255).** 용의자 5명 `reset-tension` + `inventory/reset` 을 순서대로 부르고 씬을 다시 불러온다. `suspectIds` 5칸이 다 차 있어야 시작한다(빈 칸이면 시작 자체를 거부) |
| `RoundUI/BreakPanel/RestartButton`·`RestartConfirmPanel`·`RestartStatusText` | (`RoundBreakPanel` 필드) | **2026-09-23.** "처음부터 다시" + 확인 화면(처음 꺼짐). 초기화 중에는 확인·취소·닫기·[기록]이 모두 잠긴다(진행 중 요청이면 [기록]이 닫지 않고 안내 — 2026-10-16 L 키 대신). 심문 중에 연 기록 화면(보기 전용)에서는 버튼이 숨는다 |
| `RoundUI/BreakPanel/VolumeControl` | `VolumeSlider`(Jeong) | **2026-10-14 통합 (UNITY-254, 씬 PR #456).** 쉬는 시간 화면 오른쪽 위 앵커, 480×240(그래픽 없음). 자식 `SoundButton`(원 68×68, 스피커 아이콘)·`VolumePopup`(판 폭 380, 배경 `Image` Raycast Target 켬, 처음 꺼 둠 — `Label` "소리"·`Slider`·`Percent`). 형제 순서는 늘 보이는 쉬는 시간 UI 뒤, `AccusePanel`·`RestartConfirmPanel`·`ForensicsReportPanel`(전체 화면 모달) 앞. 인스펙터 `OnClick`·`OnValueChanged` 비움(코드가 붙인다). 상세 `Reviews/2026-10-14_Integration_OpeningNotebookLogin.md` 2-4 |
| `Noteebook_Canvas/Panel/Suspects_Page` | `SuspectNotebookTab`(Jeong) | **2026-09-23 통합 (UNITY-222 PR #238, UNITY-224 PR #255 로 재배치).** 왼쪽 = 상단 초상화 + 하단 설명 카드(방 탭 상세보기 복제), 오른쪽 = 스크롤 목록(썸네일·이름·요약). 탭 버튼 배경은 수첩 스프라이트를 마스크로 잘라 만든 `TabBg`(배경 그림에 탭 모양이 5개뿐이라 6번째는 그렇게 만들었다). 옛 기술: 수첩의 **마지막 탭**(`Tabs_/Suspects` 버튼). `NotebookManager.tabPages`·`tabButtons` 에 6번째로 등록(`memoInputs` 는 원래 0개라 무관). 서버 `GET /api/suspects` 의 이름·`profile`·`relations` + 초상화. `tabIndex` −1(자동 탐색), `profileText` Auto Size |
| `Assets/Resources/SuspectPortraits/` | (PNG 5장) | **2026-09-23.** 512×512 `Sprite`. 에디터 메뉴 `CrimeScene/용의자 초상화 찍기 (보조 조명 강제)` 로 재생성한다 — 기본 메뉴는 어둡다. 도구는 `Assets/Jeong/Editor/SuspectPortraitCapture.cs`, 규칙은 `Specs/Suspect_Portraits_Notebook.md` 3-1·3-2. 지금 저장소 사진은 도구 출력과 바이트 단위로 같다 |
| `GameManager/EvidenceState`, `GameManager/EvidenceToast` | `EvidenceState`, `EvidenceToast` | **2026-09-18 통합 (PR #202, UNITY-42).** 획득 상태 창구와 획득 안내. `EvidenceToast.label` ← `Field/FieldUI/EvidenceToastText`, `pickupRoot` ← `Field` (`202_interrogation.md` 1장) |
| **`Field`** 프리팹 인스턴스 (**비활성**, 월드 (200,0,0)) | 틀 + `EvidencePickup` 샘플 ×5 | **2026-10-06 현장 틀 2단계 (UNITY-235, PR #316).** 정본은 **`Assets/Jeong/Prefabs/Field.prefab`** 이다(김서연 `Assets/Sleepyeon/Prefab/Field.prefab` 인스턴스에서 교체). 복도 36 × 4 + 방 5개 12 × 8 × 3(`OfficeAndPoliceStation` 모듈), 방마다 `Room_room_*` 자리 표시와 증거 샘플 1개(스케일 1, 트리거 월드 1.5 m). 조력자 트리거 5개는 로컬 (−20,0,0) 에 그대로 있다(건물 밖, 김서연 몫). `FieldUI` 캔버스(sortingOrder 5): `EvidencePrompt`(문구 비움)·`EvidenceToastText`. 구조는 `Specs/Field_Structure.md`. **2026-10-14 현장 묶음 (UNITY-97·250, 씬 PR #445 — 모두 `Field.prefab` 안)**: `FieldUI` 에 `FieldRoomTimer`·`FieldAim` 을 붙이고 자식 `RoomTimer`(위 가운데 −14, **240 × 104 반투명 둥근 판** — `TimeLabel` LiberationSans 56·`RoomLabel` Pretendard 24, 사용자 확정 모양), `RoomNotice`(위 −220, 1100 × 60, Pretendard 36, 알림), `AimDot`(가운데 흰 점 **9.6 px**, 꺼 둠 — `FieldAim` 이 켬)을 더했다. `EvidencePrompt` 는 가운데 앵커 (0, −50) — 점 바로 아래. 새 자식 `FieldFlow`: 방마다 `area`(트리거, Ignore Raycast)·`exitPoint`(문 앞 복도)·`doorBlocker`(문 통로 막이, 솔리드·꺼 둠) 5벌, `PlayerSpawn`(−16, 0, 0) 동쪽, 현장 출구 `FieldExitDoor`(복도 서쪽 끝 트리거 + `ZoneDoor` target Interrogation, `수사 마치고 심문실로`, 두 번 누르기). 값은 `Reviews/2026-10-13_Integration_FieldBundle.md` 3장. 연습 씬 6개도 `Field.prefab` 을 품어 점 에임으로 동작한다(타이머는 관리자가 없어 숨는다). **2026-10-15 방 문 (UNITY-258, 씬 PR #505)**: 루트 직속 `RoomDoors` 아래 `Door_<room_id>` 다섯(`RoomDoor` — `Visual`(문틀·문짝 `Door_1.fbx`)·`Blocker`·`ExitArea`), `FieldRoomTimer.rooms[i].door` 다섯 모두 연결. 연습 씬에서는 문이 열린 채라 지금처럼 드나든다. 값은 `Reviews/2026-10-15_Integration_FieldRoomDoor.md` 2장
| `Field/FieldUI` + `FieldPrompt` | `FieldPrompt`(Jeong) | **2026-10-06 통합 (UNITY-236, 씬 PR #292 `1b7627b`).** 현장 안내 문구 하나를 주인(owner) 단위로 관리한다. `root` ← `EvidencePrompt`, `label` ← 그 안의 `TMP_Text`. **`label` 고정 문구에서 `[E] ` 를 지웠다** — `keyHint + text` 를 쓰므로 두면 "[E] [E] 조사하기" 가 된다. **2026-10-06 (UNITY-235)**: 씬 오버라이드가 아니라 **`Field.prefab` 안에** 들어갔다. **2026-10-14 (UNITY-250)**: `keyHint` 가 `format`(`{0} [E]`)·`evidenceText`(`수집`)로 바뀌어 안내는 `수집 [E]`·`<문구> [E]`(키가 뒤)이고, 띄우는 것은 `FieldAim` 이 가리킨 대상 하나뿐이다 |
| `Player (Field)` (**비활성**, (184,0,0) 동쪽을 봄) | `PlayerController`, `PlayerFootsteps` | Field 구역의 플레이어. **2026-10-06 부터 `Assets/Jeong/Prefabs/Player_Field.prefab` 인스턴스**(실척 r 0.3 · h 1.8 · 눈높이 1.6, `Specs/Field_Structure.md` 7-2). 다른 구역은 여전히 `Player.prefab`. **2026-10-14 `PlayerController.allowCrouch` 켬**(프리팹 인스턴스 덮어쓰기, UNITY-251 — 앉기는 현장 플레이어만, C 토글·왼쪽 Ctrl, 시선 1.6 → 0.9 m). 현장에 들어올 때 `FieldRoomTimer` 가 `FieldFlow/PlayerSpawn` 으로 옮긴다 |
| `Noteebook_Canvas` | `RoomInventoryManager`(Sleepyeon) | PR #88 때부터 씬에 있다(이전 문서의 "미포함" 은 오기). `inventoryPanel` 이 캔버스 자신을 가리켜 **매 프레임 커서를 풀어 `PlayerController` 와 충돌**했다(커서 깜빡임, 2026-09-18 사용자 실측). **씬에서 `inventoryPanel` 을 None 으로 비웠다**(PR #206) — `Panel` 로 바꾸면 `Start()` 의 `SetActive(true)` 가 수첩을 열린 채 시작시킨다(통합 실측). 그 필드는 `Start` 의 켜기와 `Update` 의 커서 쓰기에만 쓰이고, 수첩 열고 닫기·커서·방 탭은 `NotebookToggle`·`UIFocus`·`PlayerController` 경로가 맡는다. 근본 조치는 김서연(`204_rooms_notebook.md` H2) |
| 미포함 | `Stopwatch`, `DoorController`, `HelperDialogueTrigger` | Sleep_yeon_Scene / Sleepyeon 프리팹에만 존재 |

- 카메라: 두 플레이어 모두 자식 카메라가 `MainCamera` 태그지만 **시작 구역의 플레이어만 활성**이고, 전환 때 `GameFlowManager` 가 이전 플레이어를 끈 뒤 다음을 켜므로 활성 카메라·`AudioListener` 는 항상 1개다(2026-09-18 실측). 플레이어를 손으로 둘 다 켜지 않는다
- 씬 하나에 모든 것을 넣는 구조이므로, 팀원 씬은 **개인 테스트 전용**이고 빌드에 넣지 않는다
- **캔버스 정렬 순서**(Screen Space Overlay, 2026-10-16 UNITY-259 기준): 대화창 `InterUI`·선택 창 `SuspectUI` **0** < 수첩 `Noteebook_Canvas` **10** < 기록 화면 `RoundUI` **20** < 위 아이콘 `InterrogationTopUI` **25** < 안내판 `GuideUI` **30** < 엔딩 `EndingCanvas` **100** < 페이드 `FadeCanvas` **1000**(현장 `FieldUI` 는 5). 새 캔버스를 놓을 때 이 순서에 끼운다 — 아이콘이 기록 화면 위라 기록 화면이 열린 채 [기록]으로 닫을 수 있고, 안내판은 아이콘까지 덮는다

## 4. 공유 데이터 계약 (변경 시 전원 공유)

### 4.1 서버 DTO (클라이언트, `[System.Serializable]` + `JsonUtility`)

필드명은 서버 JSON 키와 **동일한 snake_case**. 상세 응답 형식은 `206_server.md`.

```csharp
// ChatManager (Jeong)
class ChatRequestPayload { string message; bool is_item; string item_id; string suspect_id; }
class ServerResponse { string suspect_id; string response; string emotion; int tension; int tensionDelta;
                       int bpm; bool evidenceValid; bool deceptive; bool caseResolved; bool isRetried; }

// SuspectManager (Jiho) — 최상위 클래스
class StaticSuspectData { string suspect_id; string name; string profile; string relations; int arrest_status; int chat_count; }
class StaticSuspectResponse { bool success; List<StaticSuspectData> suspects; }
class InterrogateCountData { string suspect_id; int chat_count; }
class InterrogateCountResponse { bool success; List<InterrogateCountData> interrogations; }

// 아이템 — 현재 두 벌이 공존 (⚠ 통합 예정, S3 M6)
class ItemSlot.ItemData { string item_id; string item_name; int is_takeable; int is_used_in_int; }          // Jiho, 중첩
class ItemData { string item_id; string room_id; string item_name; string desc_after; string item_icon; int is_used_in_int; } // Sleepyeon, 최상위
```

- 새 DTO 는 `Assets/Main/Scripts/Dto/` 에 두고 공유하는 방향 (⚠ 확인 필요: 폴더 생성 담당 = 통합)

### 4.2 폴더 간 호출 접점 (public API)

| 호출자 (폴더) | 피호출 API (폴더) | 용도 |
|---|---|---|
| `SuspectManager` (Jiho) | `ChatManager.SetCurrentSuspect(string)` (Jeong) | 심문 대상 지정 |
| `SuspectManager` (Jiho) | `SuspectEntrance.TriggerWalkToChair()` (Jeong) | 용의자 입장 |
| `SuspectManager` (Jiho) | `Inter_Manager` 필드 참조 (Jeong) | 현재 미사용 |
| `ItemSlot` (Jiho) | `ChatManager.SelectItemForAttack(name, id)`, `ClearSelectedItem()` (Jeong) | 증거 첨부·해제 |
| `CanvasMouseController` (Sleepyeon) | `PlayerController.isUIActive` (Jeong) | UI 열림 시 조작 차단 |
| `HelperDialogueTrigger`, `OpeningSequence` (Sleepyeon, Yeonju) | 플레이어의 모든 MonoBehaviour `enabled` 토글 | 연출 중 조작 차단 (⚠ 서로 다른 방식 3종이 공존 — S3 H2) |
| `GameAudio`·`Sfx` (Jeong) | `AudioManager.Instance` 의 `PlayBGM`·`StopBGM`·`PlayAmbience`·`StopAmbience`·`PlaySFX`·`PlayUISound` (Yeonju) | 구역별 BGM·환경음, 효과음·UI 소리 (2026-10-16 UNITY-261 — `AudioManager` 를 부르는 코드는 이 둘뿐) |
| (예정) `ItemInventoryManager` (Jiho) | `ChatManager.OnEvidenceJudged(suspect_id, item_id, evidenceValid)` 이벤트 (Jeong, PR #55 에 포함) | 증거 사용 처리 `PostUseItem` + 슬롯 선택 해제. 구독 코드는 아직 없음 (S3 M3) |

**⚠ 확인 필요**: 플레이어 조작 차단·커서 잠금을 세 곳(`PlayerController.Update`, `Inter_Manager.Update`, `CanvasMouseController`)이 서로 덮어쓴다. 단일 소유 구조(참조 카운트 `UIFocus` 류)를 다음 라운드에 도입한다.

### 4.3 서버 주소

`http://15.165.65.99:3000` — 현재 4개 스크립트에 문자열로 들어 있다 (`ChatManager`, `ItemInventoryManager`, `SuspectManager`, `RoomInventoryManager`). 로컬 서버 테스트 시 각자 바꾸되 **커밋하지 않는다.** 공용 `ServerConfig` 도입 예정 (S3 M7).

## 5. 코딩 규약

- 클래스 `PascalCase`, 파일명 = 클래스명 (⚠ `MouseInteractor1.cs` 의 클래스 `MouseInteractor` 가 위반 — 컴포넌트가 로드되지 않음)
- 매니저 참조는 `public` 필드 인스펙터 연결, 비면 `FindObjectOfType` 폴백. 새 코드는 `[SerializeField] private` 우선
- 코루틴 중지는 핸들(`Coroutine`)로. 문자열 `StopCoroutine("...")` 금지
- 주석 한국어. 새 코드에 이모지 주석 금지. 파일 인코딩 **UTF-8** (⚠ Yeonju 5개 + `InputFieldEnterSubmit.cs` 가 CP949 로 저장돼 한글이 깨져 있음 — 재저장 필요)
- `Debug.Log` 는 `[클래스명]` 접두어. `ConsoleToUI` 가 콘솔 로그를 화면 자막으로 띄우므로 연출 텍스트를 로그로 대신하지 않는다 (⚠ 확인 필요: 현재 `PhoneSequence` 등이 안내문을 `Debug.Log` 로 출력)

## 6. Git 규칙 (상세는 `CLAUDE.md` 6장·8-4)

- 저장소: `github.com/yoonee123/CrimeScene`. 기본 브랜치 `main`
- **`main` 은 Ruleset 으로 보호** (2026-09-09): 소유자(yoonee123)만 갱신 가능. 나머지는 브랜치 → PR → 소유자가 테스트 후 머지. 머지 시 "bypass rules" 체크가 필요한 것은 Restrict updates 규칙 때문이며 정상
- 브랜치 이름: `feat/<주제>`, `fix/<주제>`, `refactor/<주제>`, `docs/<주제>` (기존 이력은 자유 형식)
- 커밋 메시지: 첫 줄 `[Feat] 한글 요약` (`[Fix]`, `[Refactor]`, `[Docs]`, `[Design]`). 본문에 변경 파일별 요약과 검증 방법. 한 글자 커밋(`d`) 금지
- PR: 제목은 커밋 첫 줄과 동일. 본문은 `.github/pull_request_template.md` 형식 — `_YYYY-MM-DD_` → `## 주요 변경 사항` → `## 테스트 방법` → `## 주의 사항 및 참고`. 남의 폴더 파일이 섞이면 안 되며, `git diff --stat origin/main` 으로 변경 범위를 본문에 적는다
- 씬·프리팹은 **소유자만 커밋**. `Main_Scene.unity` 는 통합 담당만
- `.meta` 파일은 반드시 함께 커밋. Force Text 직렬화 유지

### Claude Code 세션과 브랜치의 관계

팀 흐름(브랜치 → PR → 소유자 테스트·머지)은 그대로다. Claude 세션은 그 안에서 **한 사람의 로컬 작업**을 나눠 맡을 뿐이다. 세션 유형 정의는 `CLAUDE.md` 2장.

| 세션 | 작업 위치 | 커밋 | 푸시·PR |
|---|---|---|---|
| `[브레인]` 기획 세션 | 코드·씬은 읽기만. 문서(`Docs/`, `CLAUDE.md`)만 자기 워크트리(`.claude/worktrees/docs-<주제>`, 브랜치 `docs/<주제>`)에서 수정 | 문서만 | 문서 PR 만 |
| `[S2 …]` 구현 세션 | 자동 생성 워크트리 (`.claude/worktrees/*`, 브랜치 `claude/*`) | **하지 않음** (변경만 남김) | 하지 않음 |
| `[S3 …]` 검증 세션 | 워크트리 | 하지 않음 | 하지 않음 |
| `[통합]` 세션 | **메인 작업 트리**, 기능 브랜치 (`feat/<주제>`). Unity 에디터·MCP 연결 상태 | 검증 후 1회 (Co-Authored-By 포함) | 푸시 후 PR 생성. 머지는 하지 않음 |
| 사람 | GitHub | — | PR 리뷰·테스트 후 머지 |

- **메인 작업 트리에서 git 을 조작하는 세션은 통합 세션 하나뿐이다.** 같은 트리를 두 세션(또는 GitHub Desktop)이 동시에 만지면 서로의 변경을 지운다 (2026-09-09 실제 발생)
- `claude/*` 브랜치는 임시다. 통합이 끝나면 `git worktree remove` 로 지우고 **절대 푸시하지 않는다**
- 통합 세션도 `main` 에 직접 커밋하지 않는다. 자기 작업이라도 PR 을 거쳐야 팀원이 변경을 볼 수 있다
- Claude 는 `gh pr merge` 를 실행하지 않는다. 머지는 사람이 한다

## 7. Unity MCP (개발 도구)

- CoplayDev MCP for Unity 패키지가 `Packages/manifest.json` 에 **커밋되어 있다** (2026-09-08). 팀원은 pull 후 첫 실행 시 패키지를 받는다. 개발에 영향 없음. ⚠ 확인 필요: 유지할지, 로컬 전용으로 되돌릴지
- Claude Code 연결: user 범위 `UnityMCP` (`http://127.0.0.1:8080/mcp`). 여러 Unity 인스턴스가 붙으므로 `mcpforunity://instances` 를 읽고 `set_active_instance` 로 CrimeScene 지정
- 연결이 안 되면 세션 시작 시 도구가 아예 로드되지 않는다. 그 세션에서는 재연결되지 않으므로 **에디터를 켜고 새 세션을 연다.** 살아 있는지만 보려면 `curl` 로 `http://127.0.0.1:8080/mcp` 에 JSON-RPC `initialize` 를 보내 200 인지 확인한다

### 검증 절차

| 확인할 것 | 방법 |
|---|---|
| 컴파일 | `refresh_unity` 후 `read_console` 로 에러 유무 |
| 런타임 | `manage_editor` 로 Play Mode 진입 후 `read_console` |
| 씬에 무엇이 있는지 | `find_gameobjects`. **씬 파일을 텍스트로 세지 않는다** (3장 프리팹 인스턴스 함정) |
| 워크트리(에디터 없음) | 배치모드 컴파일 `Unity.exe -batchmode -quit -nographics -projectPath <워크트리> -logFile <로그>` 후 로그에서 `error CS` 검색 |

리뷰 세션은 코드 읽기만으로 끝내지 말고 위 중 하나 이상을 실제로 실행해 결과를 보고한다.

**Play Mode 검증 전에 `Run In Background` 를 켠다** (Edit → Project Settings → Player). 꺼져 있으면 Play Mode 중 에디터 창이 포커스를 잃는 순간 에디터가 완전히 멈추고(`Time.timeSinceLevelLoad` 정지) MCP 브리지도 끊긴다. 2026-09-16 통합에서 이 때문에 에디터가 종료됐다. **이 설정은 커밋하지 않고 각자 로컬에서 켠다.**

**메인 트리 주의.** 에디터가 열고 있는 것은 메인 작업 트리이고 보통 `main` 브랜치다. 다른 브랜치의 코드를 Play Mode 로 검증하려면 메인 트리를 그 브랜치로 바꿔야 하는데, 그것은 **통합 세션의 일**이다(`CLAUDE.md` 6장). 브랜치를 바꾼 뒤에는 씬을 다시 열어야 한다.

### `Packages/manifest.json` 의 MCP 줄은 커밋하지 않는다 (2026-10-06)

`com.coplaydev.unity-mcp` 줄은 **사람마다 자기 PC 에서 로컬로 넣는다.** 저장소에 커밋하면 MCP 를 쓰지 않는 팀원의 프로젝트가 패키지를 받으러 가고, 그 팀원이 `manifest.json` 을 커밋하면 다시 빠진다 — 실제로 그렇게 됐다.

- 2026-10-06 실측: 커밋 `f7b74b7`(김서연 UNITY-227)에서 이 줄이 빠졌고 현재 `main` 에 없다. 그전에 `4649652` 가 넣었다
- **없는 것이 맞는 상태다.** 되돌려 커밋하지 말고, MCP 를 쓰는 사람이 자기 로컬에만 넣는다
- 브랜치를 옮기면 그 줄이 사라져 에디터의 MCP 패널이 없어진다. 그때마다 다시 넣으면 된다

## 8. 핵심 클래스 인덱스

폴더별 상세는 각 문서에 있다. 여기서는 세션이 접점을 찾을 때 쓰는 목록만 둔다.

| 클래스 | 폴더 | 역할 | 상세 |
|---|---|---|---|
| `PlayerController` | Jeong | 1인칭 이동·회전·헤드밥. `IsBlocked` 면 조작 차단 + 커서 해제. **커서는 이 클래스만 만진다**(로그인 씬에서는 `LoginInputFeedback` 이 커서를 푼다 — 2026-10-16 UNITY-266). 바닥 아래로 빠지면 마지막 접지 위치로 되돌린다(UNITY-245). `allowCrouch` 켠 플레이어만 앉기(UNITY-251) | `202` |
| `UIFocus` | Jeong | 정적 참조 카운트. UI·연출은 `isUIActive` 를 직접 쓰지 말고 `Acquire(this)`/`Release(this)` | `202` |
| `Inter_Trigger` | Jeong | 심문석 트리거. `E` 키로 `Inter_Manager.StartInterrogation()` | `202` |
| `Inter_Manager` | Jeong | 심문 흐름(착석 → 용의자 선택 → `SetSuspectArrived` → UI 오픈 → 종료·퇴장). 이벤트 `OnInterrogationStarted/Ended` | `202` |
| `SuspectEntrance` | Jeong | 용의자 이동·착석·퇴장 애니메이션. `TriggerWalkToChair()` / `TriggerLeaveChair()`, `SuspectId`. 정적 이벤트 `WalkStarted`·`LeaveWalkStarted`·`LeaveFinished` | `202` |
| `InterrogationDoor` | Jeong | 심문실 문. `SuspectEntrance` 이벤트를 받아 입장·퇴장 때 열고 지나가면 닫는다 | `202` |
| `Inter_UI` | Jeong | 심문 패널·BPM 표시(심전도 판) | `202` |
| `EcgGraph` | Jeong | 심박수 판의 심전도 선(UI `MaskableGraphic`). `Beat()`·`Clear()` | `202` |
| `ChatManager` | Jeong | 채팅 말풍선, `POST /api/chat`, emotion → Animator, tension → BPM. 용의자별 대화 기록 | `202`·`206` |
| `ChatBubble` | Jeong | 말풍선 하나(말풍선 프리팹 루트). 글 폭에 맞춰 폭을 정하고 최대 폭에서 줄바꿈, 초상화 동그라미. `Set(text, sprite)`·`SetText(text)` (UNITY-255) | `202` |
| `NotebookToggle` | Jeong | **Tab 키로 수첩 열기/닫기.** 허용 구역에서만 열리고 구역 전환 때 닫힌다(UNITY-252) | `204` |
| `GameAudio` | Jeong | 구역별 BGM·환경음. `GameManager` 에 1개, `GameFlowManager.OnZoneChanged`·`RoundState` 단계를 보고 `AudioManager` 를 부른다(UNITY-261) | `202`·`205` |
| `Sfx` | Jeong | 정적 효과음 도우미. `Play(clip)`·`PlayUI(clip)` — `AudioManager` 로, 없으면 카메라 위치. 문·용의자·증거·가구 소리 칸이 쓴다(UNITY-261) | `202` |
| `UiClickSound` | Jeong | 캔버스마다 하나. 아래 모든 `Button` 에 클릭 소리(UNITY-261) | `202` |
| `ServerGameReset` | Jeong | 새 게임 시작(로그인·GUEST) 때 서버 게임 상태를 비우는 도우미 — 씬에 붙이지 않는다. `TryStart`·`IsRunning`·`Started`(UNITY-263) | `202`·`206` |
| `LoginInputFeedback` | Jeong | 로그인 씬 입력 보조 — 시작 때 커서를 풀고, 포커스된 입력칸 배경을 은은하게 칠한다(UNITY-266) | `202` |
| `SuspectManager` | Jiho | 용의자 슬롯 채우기, 심문 버튼 → 세션 시작 + `TriggerWalkToChair` | `203`·`206` |
| `ItemInventoryManager`, `ItemSlot` | Jiho | 심문용 아이템 슬롯 | `203` |
| `AuthManager` | Jiho | 회원가입·로그인 화면 | `206` |
| `RoomInventoryManager` | Sleepyeon | 방별 아이템 탭·상세 팝업 | `204` |
| `NotebookManager` | Sleepyeon | 수첩 탭·메모(PlayerPrefs) | `204` |
| `AudioManager`, `AudioSystem` | Yeonju | 싱글톤 `Instance`. BGM/앰비언스/SFX. `AudioManager` 는 `GameAudio`·`Sfx`(Jeong)가 부른다(2026-10-16) | `205` |
| `OpeningSequence`, `PhoneTrigger`, `TypewriterEffect` | Yeonju | 오프닝·전화 연출 | `205` |

---
**관련 문서**: `SUMMARY.md` · `100_game_design.md` · `202`~`207` · `CLAUDE.md`(세션 하네스)

## 폰트 규약 (2026-09-23, UNITY-225)

- **TMP 폰트 에셋은 Static 이다.** `PRETENDARD-BLACK SDF`(본문)와 `LiberationSans SDF - Fallback` 둘 다(2026-10-15 부터 `Pretendard-Medium SDF` 도 — 아래). Dynamic 이던 동안에는 플레이만 해도 아틀라스에 글자가 쌓여 `.asset` 이 바뀌었고, 매 PR·머지에 섞여 매번 되돌려야 했다
- 지금 Pretendard 에는 **한글 11,172자 전체**가 4096 한 장(30pt)에 들어 있다. 한글은 더 넣을 것이 없다
- 새 글자(특수 기호 등)가 필요하면: 같은 에셋에 글자를 더한 뒤 **다시 Static 으로 되돌리고, 폰트 에셋만 단독 커밋**한다. 다른 변경과 섞지 않는다
- 그래도 폰트 에셋이 `git status` 에 뜨면 **커밋하지 말고 되돌린다**(누군가 Dynamic 으로 바꿔 놓았는지 확인)
- **한글 줄바꿈은 띄어쓰기 단위다 (2026-10-15, UNITY-257 씬 PR #500).** `Assets/etc/TextMesh Pro/Resources/TMP Settings.asset` 의 **`Use Modern Hangul Line Breaking Rules`**(`m_UseModernHangulLineBreakingRules: 1`)를 켰다 — **전역**이라 모든 씬·프리팹의 TMP 글자에 적용된다. **끄면 한글을 글자 단위로 끊어 낱말 가운데서 줄이 바뀐다**(측정: 끄면 줄바꿈 627번 중 351번이 낱말 가운데 "점/검을"·"하/지만", 켜면 661번 중 0번 — 폭 하나만 재면 우연히 띄어쓰기에 걸려 차이가 안 보인다). 이 칸은 끄지 않는다. 같은 파일의 기본 폰트·폴백 목록(`Specs/Font_Atlas_Static.md`)과는 다른 칸이다. `Assets/etc/` 는 텍스트 편집이 막혀 있으니 에디터로 바꾸고, 저장 때 Unity 가 붙이는 `m_IsTextObjectScaleStatic: 0` 줄은 커밋에 담지 않는다. 상세 `Reviews/2026-10-14_Integration_LoginReference.md` 5장

**무엇이 들어 있나 (2026-09-28 실측, `m_Unicode` 표 직접 대조)**

- `PRETENDARD-BLACK SDF` 글리프 **11,712개**, `m_AtlasPopulationMode: 0`(Static). 한글 11,172자 + 영숫자·문장부호 + 기호.
- **`Pretendard-Medium SDF`**(`Assets/Jeong/Font/`, 2026-10-15 UNITY-255 씬 PR #486): Black 과 같은 방식 — Black 의 글자표를 그대로 써서 **11,712자**(글리프 11,704), 4096 한 장·30pt, **Static**. Black 대비 빠진 글자 0 이라 아래 기호·없는 문자도 같다. **말풍선 본문·입력창 전용**(이름·제목·칩·머리줄은 Black). 원본 `Pretendard-Medium.otf` v1.3.9, SIL OFL 1.1
- 쓸 수 있는 기호(확인됨): `■ • ▶ ① ② ③ ④ → ↓ ※ · … “ ” ‘ ’ 「 」 ~`
- **없는 문자(쓰면 네모 □): `─`(U+2500 괘선) · `〜`(U+301C 전각 물결) · `－`(U+FF0D 전각 하이픈).** 표나 구분선을 box-drawing 문자로 그리지 말고, **얇은 `Image`** 로 긋는다
- **폴백은 구멍을 막아 주지 않는다.** `LiberationSans SDF - Fallback` 에는 글리프가 **1개**뿐이고 `TMP Settings` 의 전역 폴백 목록도 비어 있다. Pretendard 에 없는 문자는 그대로 네모로 나온다
- Pretendard 는 **비례폭**이다. `=` 와 `-` 의 글자 폭이 달라 같은 개수를 찍어도 줄 길이가 어긋난다. 아스키 아트로 표를 맞추려 하지 말 것

## 외부 에셋 팩 (2026-10-05, UNITY-233)

**자리는 `Assets/Assets/` 다.** 기존 팩(`Chair`·`Decorate`·`Desk`·`Furniture_ges1`·`Interiors_A`·`Office Room Furniture`·`Resources`)은 git 이 추적하고, 2026-10-05 에 들어온 실습재료지원 팩 6종은 `Assets/Assets/seo/` 에 있다.

- **`seo/` 는 git 에 올리지 않는다.** `.gitignore` 에 `/Assets/Assets/seo/` 와 `/Assets/Assets/seo.meta` 두 줄이 있다(폴더 `.meta` 가 따로 남아 두 줄이다). 정리 뒤에도 8.8 GB 라, 그대로 올리면 팀원 전원이 그만큼 클론한다
- **배치가 끝난 뒤 쓰는 것만 올린다.** 에디터에서 배치한 오브젝트를 모두 선택 → `Edit > Select Dependencies` → 그 파일과 **각 `.meta` 를** `git add -f`. `.meta` 를 빠뜨리면 팀원 쪽에서 guid 가 새로 생겨 참조가 끊긴다. 프리팹만 올리면 빈 껍데기가 되므로 메시·재질·텍스처가 같이 가야 한다
- **올라간 것 (2026-10-07, UNITY-238 PR #340)**: 심문실이 쓰는 `seo/Police Department/` 의존 **164개**(프리팹 21·모델 18·재질 21·텍스처 104) + 각 `.meta` 164 + 새 폴더 `.meta` 34 = **362개**를 `git add -f` 로 올렸다. 약 290 MB(최대 단일 파일 33 MB), LFS 없음. 큰 푸시가 `RPC failed; curl 65` 로 끊기면 그 명령에만 `-c http.postBuffer=524288000` 을 붙인다
- **올라간 것 (2026-10-07, UNITY-242 PR #357)**: 심문실을 `OfficeAndPoliceStation` 팩으로 다시 지으면서 `seo/OfficeAndPoliceStation/` 의존 중 git 에 없던 것 + 각 `.meta` + 새 폴더 `.meta` = **168개**를 `git add -f` 로 올렸다(텍스처 32·FBX 18·프리팹 18·재질 11·애니메이터 1·애니메이션 1). 약 354 MB(최대 단일 파일 16.8 MB)
- **올라간 것 (2026-10-10, UNITY-247 PR #386)**: 심문실 바닥에 쓴 `seo/OfficeAndPoliceStation/Materials/Floor_PaintedGrey` 재질 + 텍스처 3 + 각 `.meta` = **8개**(약 12 MB)
- **올라간 것 (2026-10-16, 팀원 방 셋 통합)**: 프레스룸 PR #527 — `seo/LeartesStudios/NewsRoom/` 170개 + `.meta`(약 187 MB). 숙소 PR #536 — `seo/1890s Bedroom Pack/` 160·`seo/Crime Scene Forensics/` 9 + `.meta`(약 254 MB). 대기실 PR #545 — `Police Department` 8·`OfficeAndPoliceStation` 7·`Crime Scene Forensics` 2·`LeartesStudios` 2 + `.meta`(약 13 MB)
- **`seo/1890s Bedroom Pack/` 텍스처는 git 에 1024 판이 있다** (2026-10-16 사용자 결정, PR #536). 원본은 2048 무압축 TGA 111장 1,208 MB 라 **같은 이름·guid 그대로 1024 RLE TGA** 로 줄여 올렸다(244 MB). 무시 목록 파일이라 이 커밋을 받은 PC 의 같은 파일도 1024 판으로 덮인다. 원본이 필요하면 팩에서 다시 받는다
- **`seo/Police Department/` 362개는 추적을 유지한다** — 심문실은 2026-10-10(UNITY-247)부터 그 가운데 천장 재질 `Material/Modules/Ceiling.mat` 하나를 다시 참조한다. 추적 해제(`git rm --cached`)를 하면 팀원이 pull 할 때 그들 PC 의 팩 파일이 지워진다
- **팩 재질을 바꾸고 싶으면 원본을 고치지 않는다** — `Assets/Jeong/` 아래에 복사본을 만들어 그 렌더러에만 연결한다(사례: 심문실 벽 `Assets/Jeong/Materials/InterrogationRoom/Wall_Brick_Green_Interrogation_G2.mat`, UNITY-247). 같은 팩을 다른 구역이 함께 쓰기 때문이다
- 팩 6종은 **전부 URP 로 전환됐다**(프리팹 817개, 깨진 재질 0). 어떤 팩이 어떤 방에 쓸만한지는 `100_game_design.md` 4.1
- `*.unitypackage` 는 이미 `.gitignore` 에 있다(75~76행). 압축파일은 애초에 커밋되지 않는다

**교훈 둘 (2026-10-05 실측, `Reviews/2026-10-05_Integration_SeoAssetPacks.md`)**

- **`.unitypackage` 는 guid 가 같으면 새 폴더에 풀지 않고 기존 경로를 덮어쓴다.** NewsRoom 의 URP 패키지는 `HDRP/Art/` 안의 재질·셰이더그래프를 제자리에서 URP 로 바꿨다. **폴더 이름으로 어느 판인지 판단하지 말 것** — 그걸 믿고 `HDRP/` 를 지우면 팩이 통째로 사라진다(명세가 실제로 그렇게 적혀 있었고 실행 전에 잡았다). 그래서 `HDRP/Art` 를 `Art` 로 옮겨 두었다
- **재질 변환은 프로젝트 전체 `Render Pipeline Converter` 로 하지 않는다.** 전체 변환기는 추적 중인 재질 3개(`Furniture_ges1/Sky/sky.mat`, `Interiors_A/materials/sky 1.mat`·`sky 2.mat`)까지 바꿔 담당 밖 파일이 PR 에 섞인다. 재질을 골라 `Edit > Rendering > Materials > Convert Selected Built-in Materials to URP` 를 쓴다
