# S3 검증 보고: 심문실 UI — 안내판 6장·기록 화면·지목 화면·위쪽 아이콘 (UNITY-259)

- 작성: `[S3]` 세션, 2026-10-15
- 대상: PR #491 `feat/unity-259-interrogation-ui` — **검증 head `82994083677e0b38749f75257095a45fae39135f`**(`gh pr view 491 --json headRefOid` 와 같음, 보고 직전에 다시 확인해도 같음). 분기점 `91da424`
- 입력: 명세 `Docs/Specs/Interrogation_Guide_Record.md`(origin/main `6ca84aa` — #487 + #488·#490·#493·#494 반영본), 기준 그림 `Docs/Specs/images/Interrogation_UI_Mockup.html`, S2 보고서 `Docs/Reviews/2026-10-15_S2_InterrogationUI.md`(PR 브랜치). 참고 `Inter_Manager`·`Inter_UI`·`ChatManager`·`GameFlowManager`·`ScreenFader`·`UIFocus`·`RoundState`·`GameRestart`·`InputFieldEnterSubmit`(한지호)
- 방법: ① 워크트리에서 head 를 detached 로 체크아웃해 배치모드 컴파일 ② 분기점 대비 diff 를 줄 단위로 읽고 S2 2-3 폴백 표·명세와 대조 ③ 안내 문구를 스크립트로 명세 7장과 양방향 대조 ④ **에디터 배치모드 시뮬레이션**(실제 스크립트에 리플렉션으로 수명 메서드·이벤트를 불러 상태 전이 확인, 2장) ⑤ `Main_Scene` 을 에디터로 열어 `SerializedObject` 로 직렬화 상태 확인
- 브레인이 이미 정한 것(결함으로 잡지 않음): S2 판단 셋(보기 전용에 착석·일어나기 연출 포함 / 보기 전용일 때 [처음부터 다시]도 숨김 / [기록]을 누를 때 수첩이 열려 있으면 닫고 연다), 기록 화면은 ESC 로 닫지 않음, 씬 연결은 통합 몫

## 판정: **통과**

명세 3장(`InterrogationGuide`)·4장(`RoundBreakPanel`)·5장(아이콘)이 모두 구현돼 있다. 컴파일 `error CS` 0·`warning CS` 0. **새 필드가 빈 지금 `Main_Scene` 에서 기록 화면 동작은 main 과 같고, 바뀌는 것은 명세가 정한 셋(L 키 없앰·상시 표시 쉬는 시간/종료 문구·종료 제목)뿐**이다(1장 #2). 보기 전용 중에 지목·2라운드 시작·초기화 요청이 나갈 길은 없다. L 키로 기록 화면·지목을 여는 길은 저장소 전체에 없고, 씬에 남은 `openKey: 108` 은 받을 필드가 없어 버려진다(에디터로 확인). 지목 규칙·서버 호출·국과수·자동 열림·`useExternalAccuseUI` 경로는 diff 가 없다. 범위는 `Assets/Jeong/` 의 스크립트 둘·아이콘 둘(+Unity 기본 `.meta` 넷)·S2 보고서뿐이고, 최신 main 과 충돌하지 않는다. 시뮬레이션 **78 / 78 통과**.

발견은 **낮음 2건**(F1 안내 문구 한 줄의 따옴표 표기, F2 용의자 입장 중에 연 기록 화면 위로 입력창 포커스가 돌아옴)이다. 둘 다 통합을 막지 않는다 — 고칠지·언제 고칠지는 브레인 판단(3장).

## 1. 확인 표 (꼭 볼 것 1~10)

| # | 볼 것 | 결과 | 근거 |
|---|---|---|---|
| 1 | 컴파일 | **통과** | 띄우기 전 `Get-PSDrive C` 여유 **86.5 GB**(끝난 뒤 82.2 GB). `Unity.exe(2022.3.62f3) -batchmode -quit -nographics -projectPath <워크트리> -logFile <스크래치>/compile.log` 를 `Start-Process` + `Wait-Process` 로 끝까지 → 워크트리에 `Library` 가 없어 전체 임포트(캐시 아님): `Csc Library/Bee/artifacts/1900b0aE.dag/Assembly-CSharp.dll (+2 others)`, `InterrogationGuide.cs`·`RoundBreakPanel.cs` 임포트 줄 있음 → `*** Tundra build success (11.29 seconds), 601 items updated, 652 evaluated` → `Exiting batchmode successfully now!`, return code 0. **`error CS` 0, `warning CS` 0**(로그 전체). 결과 DLL 메타데이터에 `InterrogationGuide`·`ToggleFromButton`·`ReleaseInputFocus`·`RestoreChatInputFocus`·`get_IsViewOnly`·`hudBreakText`·`hudFinalText`·`finalTitle`·`viewOnlySubtitle`·`blockedNoticeText`·`DefaultPages`·`TryOpenPending`·`RequestFirstOpen`·`showOnFirstEntry`·`restartHiddenForViewOnly`·`RefreshAccuseCards` 있음, **`openKey`·`CanOpenByKey` 없음**. 임포트가 바꾼 무관한 `.vscode/settings.json`·`ProjectSettings/ShaderGraphSettings.asset` 은 `git restore` |
| 2 | 폴백(새 필드 빈 지금 씬 = main) | **통과 — 의도된 변경 셋뿐** | `git diff 91da424 8299408 -- Assets/Jeong/Scripts/RoundBreakPanel.cs` 의 바뀐 덩어리를 S2 2-3 표와 하나씩 대조했다(아래 2-3 표). 바뀐 것: ① L 키 블록 삭제(main `:253~263`) ② 상시 표시 `쉬는 시간 · {key} 기록`·`심문 종료 · {key} 지목`(main `:568`·`:572`) → `hudBreakText`·`hudFinalText`(head `:760`·`:764`) ③ 종료 제목 `"심문 종료"`(main `:421`) → `finalTitle`(head `:584`). 나머지 새 줄은 빈 필드에서 모두 무동작이거나 `IsViewOnly == false` 일 때 main 과 같은 값이다 — 지금 씬에서 열리는 길은 자동 열림(좌석 대기·서 있음)뿐이라 `IsViewOnly` 는 늘 거짓이다(자동 열림 조건 `CanAutoOpen` head `:531~537` 은 diff 없음, 일어나기는 `Inter_Manager.cs:645` 에서 같은 호출 안에 화면을 닫는다). `Main_Scene` 을 에디터로 열어 `RoundBreakPanel` 1개의 새 필드가 기본값(말풍선 셋 null·`applyRowColors`/`applyAccuseColors` 거짓·`subtitleText`/`blockedNoticeText` null·`suspectPortraits` 5칸 모두 null)임을 `SerializedObject` 로 확인(S1). 열 때 `ReleaseInputFocus()` 는 선택된 것이 입력칸일 때만 선택을 비우므로 지금 자동 열림(대화창이 닫힌 뒤)에서 관찰 가능한 차이가 없다. main 의 `Main_Scene` 은 분기점 뒤 #486 에서 바뀌었지만 `RoundBreakPanel` 직렬화 블록은 분기점과 바이트 단위로 같다(md5 일치) |
| 3 | 언제든·보기 전용 | **통과**(F2 참고) | `ToggleFromButton`(head `:457~479`): 열림 → 진행 중 요청(지목·2라운드·초기화)이면 안내만, 아니면 닫음 / 닫힘 → 심문실 구역 아니면 안내 / 수첩 열렸으면 닫고 `Open()`. **용의자 착석·입장·퇴장·착석 연출 중에도 연다**(막는 조건 없음). 보기 전용 `IsViewOnly = IsInterrogating && !IsSeatWaiting`(`:223`) → `RefreshView` 에서 `nextRoundButton`·`accuseButton` 에 `&& !viewOnly`(`:605`·`:608`), [처음부터 다시]는 이 스크립트가 숨긴 것만 기억했다가 되살림(`:612~626`), 부제 `viewOnlySubtitle` 이 맨 먼저(`:594`). 열린 동안 보기 전용이 바뀌면 `Update` 가 다시 그림(`:347`). 열 때 앉은 용의자(`ChatManager.currentSuspectId`) 탭부터(`:423~425`), `ShowTab` 이 기록을 새로 받음. 열 때 입력칸 선택을 빼고(`:416`, `:482~492`), 닫을 때 용의자가 있고 입력창이 켜져 있고 잠겨 있지 않으면 `Select()`+`ActivateInputField()`(`:443`, `:496~505`). **보기 전용 중 요청 경로**: 서버 상태를 바꾸는 진입점은 `OnClickNextRound`(버튼 숨김)·`OnClickAccuse`→지목 화면(버튼 숨김, `Open()` 이 `accusePanel` 을 닫음 `:411`)·`OnClickRestart`(버튼 숨김, `Open()` 이 확인 화면을 닫음 `:412`)뿐이다. 열린 채 보기 전용으로 **넘어가는** 길도 없다 — 서서 연 화면은 `UIFocus` 때문에 E 로 못 앉고(`Inter_Trigger`), 좌석 대기에서 연 화면은 `NotifyBreakPanelOpened` 가 선택 창을 가려 용의자를 못 부른다(`Inter_Manager.cs:573~576`). 시뮬레이션 R1~R11 로 버튼·부제·탭·복원 확인(2장). 단 입장 중에 연 경우 착석 순간 `Inter_UI` 가 입력창을 다시 활성화한다(F2) |
| 4 | L 키 경로 없음 | **통과** | `grep -rnE "KeyCode\.L\b|openKey|\b108\b|\"L\"" --include=*.cs Assets/` → `RoundBreakPanel.cs:70~71`(없앴다는 주석)뿐. `RoundBreakPanel.cs` 에 `KeyCode`·`Input.`·`FormerlySerializedAs` 0. 다른 스크립트가 `RoundBreakPanel.Open()` 을 부르는 곳은 `Inter_Manager.cs:556`(쉬는 시간 좌석 대기 자동 열림)뿐. 씬 `Assets/Main/Main_Scene.unity:814`(main 에서는 `:904`)의 `openKey: 108` 은 남아 있으나, 에디터로 연 `SerializedObject.FindProperty("openKey") == null` — 받을 필드가 없어 버려진다(S1). 리플렉션으로 `RoundBreakPanel` 에 `KeyCode` 형 필드·`openKey` 멤버 0(S0) |
| 5 | 안내 문구 글자 그대로 | **통과(낮음 1건, F1)** | 스크립트(`cmp_pages.py`)로 origin/main 명세 7장의 `N. **제목**` + `   - 줄` 과 `DefaultPages()`(`InterrogationGuide.cs:267~323`)의 C# 문자열을 이어 붙이고 이스케이프를 풀어 양방향 대조. **제목 6/6 일치, 줄 수 27 = 27(장별 4·5·4·5·5·4 일치), 모든 코드 줄 머리 `· `.** 다른 곳 **1줄**: 4장 2줄 — 명세 `` `증거: 이름` ``(마크다운 코드 표기) / 코드 `"증거: 이름"`(곧은 큰따옴표). 그 밖 26줄·6제목은 글자 하나까지 같다. S2 보고서 0장·6장의 "양방향 대조 0" 은 이 한 줄을 정규화한 결과로 보인다. 쪽 표시 `심문 안내 · {0} / {1}`, 쪽 점 `●`/`○`(지금 쪽까지 채움), `다음`/`닫기` — 기준 그림 C(`심문 안내 · 2 / 6`, `●●○○○○`, `이전`·`다음`)와 같고 시뮬레이션 G3~G5 로 실제 표시 확인 |
| 6 | 지목 조건 불변 | **통과** | diff 덩어리 머리를 모두 확인: `Awake`·`OnDisable`·`Update`·`Open`·`Close`·`ToggleFromButton`(옛 `CanOpenByKey` 자리)·`HandleChatResponse`·`RefreshView`·`UpdateHud`·`ShowTab`·`FetchHistoryRoutine`·`FormatHistory`·새 도우미·`NameOf`·`OpenAccusePanel`(+`RefreshAccuseCards()` 한 줄)·`OnClickAccuseSuspect`(+`ApplyAccuseColors()` 한 줄)·주석 하나·`IsTypingInInputField` 삭제. **`AccuseRoutine`(`/api/accuse`)·`OnClickAccuseConfirm`·`OnClickNextRound`(`RoundState.RequestNextRound`)·`CanAutoOpen`·`HandlePhaseChanged`·국과수(`RefreshForensicsView`)·`OnClickAccuse` 의 `useExternalAccuseUI` 분기·`RoundState.cs` 는 diff 없음.** `accuseButton` 조건은 `ready && round.CanAccuse` 그대로에 `&& !viewOnly` 만 더했다. 새 요청은 `HandleChatResponse` 의 기록 다시 받기(기존 `GET /api/interrogation/history`, 읽기 전용, 명세 4-1 "열린 채 갱신" 선택 항목)뿐 |
| 7 | 안내판 | **통과** | 처음 도착 한 번: `OnZoneChanged(_, Interrogation)` → `RequestFirstOpen`(`:225~243`), `ScreenFader.IsFading` 이면 `Update` 에서 기다렸다가(`:246~261`) — `IsFading` 은 검게 되기 시작부터 다 밝아질 때까지 참이고 구역 전환은 그 사이 검은 순간에 일어나므로(`ScreenFader.cs:110~123`) **다 밝아진 뒤** 열린다. `GameFlowManager.Enter` 가 구역 루트를 켠 **뒤에** `Current` 를 바꾸고 이벤트를 내므로(`GameFlowManager.cs:189~214`) 구역 루트 아래에 붙여도 도착을 놓치지 않는다. 두 번째 도착 안 뜸(`shownOnce`, `:240`). 다시 하기는 `GameRestart` 가 `SceneManager.LoadScene`(`GameRestart.cs:239·245`) → 새 인스턴스라 다시 한 번(`GameFlowManager.Restart()` 는 씬·코드에서 부르는 곳 없음). 관리자 없으면 구독도 열기도 안 함(`:206~209`). `Find*` 없음(`GetComponentInChildren` 은 인스펙터로 받은 `nextButton` 의 자식 글자칸 하나, `:80`). `UIFocus.Acquire`(`:142`)·`Release`(`:150`·`:98`·`:104`) — 닫기·꺼짐·파괴 모두. ESC 는 `LateUpdate`(`:116~119`). 시뮬레이션 G0~G14 로 확인(2장) |
| 8 | 범위 | **통과** | `git diff --name-status 91da424 8299408`: `A Assets/Jeong/Image/UI.meta`, `A …/Icon_Guide.png(.meta)`, `A …/Icon_Record.png(.meta)`, `A Assets/Jeong/Scripts/InterrogationGuide.cs(.meta)`, `M Assets/Jeong/Scripts/RoundBreakPanel.cs`, `A Docs/Reviews/2026-10-15_S2_InterrogationUI.md` — **이것뿐**. `.unity`·`.prefab`·팀원 폴더·`Assets/Main`·`Server/`·`ChatManager`·`ChatBubble`·`Inter_Manager`·`Inter_UI`·`Packages`·`ProjectSettings` 0. `.meta`: 폴더 `DefaultImporter`·스크립트 `MonoImporter` 기본값, PNG 둘은 guid 만 다르고 서로 같으며 대화창의 `RoundedRect.png.meta`(Unity 기본값)와도 guid 외 같음(`textureType: 0` Default — Sprite 설정은 통합 몫, 명세 5장). PNG 바이트 해석: 둘 다 64×64·8비트·컬러 타입 6(RGBA), 알파 > 0 인 픽셀 색은 `(255,255,255)` 하나뿐, 모서리 알파 0, 반투명 가장자리 332·457 픽셀(안티앨리어싱), 384·915 바이트. 두 `.cs` 는 저장소 기준 LF(`i/lf`)·BOM 없음 |
| 9 | main 과 충돌 | **통과** | `git merge-tree --write-tree origin/main 8299408` → 트리 `8ad4090…`, 충돌 0. 분기점 뒤 main 의 `.cs` 변경은 `GuestLogin.cs`·`PasswordRevealToggle.cs`(로그인 #454)뿐이라 이 PR 이 쓰는 API(`ChatManager`·`ChatBubble`·`Inter_Manager`·`RoundState`·`GameFlowManager`·`ScreenFader`·`UIFocus`·`NotebookToggle`)는 그대로 — head 컴파일 결과가 머지 뒤에도 같다. 대화창 #449·#486 은 분기점 이전/씬만이다 |
| 10 | 스크래치 PlayMode(선택) | **대신 에디터 배치모드 시뮬레이션 — 78 / 78 통과** | 2장 |

### 2-3 대조 (S2 폴백 표 ↔ 실제 diff)

| 자리 | S2 표 | 실제 diff | 같은가 |
|---|---|---|---|
| `Awake` 끝 | 빈 필드면 건너뜀 | `blockedNoticeText` null 확인, `UseBubbles`(셋 다 있어야 참) 거짓 | 같다 |
| `OnDisable` | `HideBlockedNotice()` 무동작 | 값만 −1, 글자칸 null | 같다 |
| L 키 | 삭제 | `Update` 의 `Input.GetKeyDown(openKey)` 블록·`CanOpenByKey`·`IsTypingInInputField`·`openKey` 필드 삭제 | **의도된 변경**(#493) |
| `Update` 보기 전용 다시 그리기 | 늘 거짓 → 무동작 | `IsOpen && IsViewOnly != shownViewOnly` | 같다 |
| `Open`/`Close` | 무동작 추가 | `HideBlockedNotice`·`ReleaseInputFocus`·첫 탭(`IsViewOnly` 거짓이면 main 식)·`RestoreChatInputFocus`(용의자 없으면 바로 반환) | 같다 |
| 제목 | 종료만 `finalTitle` | `:584` | **의도된 변경**(4-3) |
| 부제·탭 초상화·쓴 질문·행 색 | 빈 필드 → 건너뜀 | `subtitleText` null, `ElementAt` null, `applyRowColors` 거짓 | 같다 |
| 버튼 셋 | `&& !viewOnly` 만 | `:605`·`:608`, 재시작은 `restartHiddenForViewOnly` 거짓이면 `interactable` 만(main 과 같음) | 같다 |
| 상시 표시 | 쉬는 시간·종료 문구 | `:760`·`:764` | **의도된 변경**(4-2) |
| `HandleChatResponse` | 사실상 실행 안 됨 | 열린 화면이 없을 때 반환 | 같다 |
| `ShowTab`·응답 처리·`FormatHistory`·`NameOf`·지목 카드 | 무동작/같은 문자열 | 확인 — 스크롤 `scrollToEnd` 기본 거짓이면 `1f`, `RoundDivider` 같은 식, `TabNameLabel` 은 쓴 질문 칸이 null 이면 main 과 같은 호출 | 같다 |

## 2. 에디터 배치모드 시뮬레이션 (선택 항목 10 대신)

### 2-1. 어떻게

- 워크트리(head `8299408`)에 **임시** 에디터 스크립트 `Assets/S3Tmp/Editor/S3Sim259.cs` 를 두고 `Unity.exe -batchmode -quit -nographics -executeMethod S3Sim259.Run` 으로 실행(컴파일 `error CS` 0·Tundra success). 빈 씬에서 실제 `InterrogationGuide`·`RoundBreakPanel`·`Inter_Manager`·`ChatManager`·`RoundState`·`GameFlowManager`·`ScreenFader` 컴포넌트를 만들고, 직렬화 필드를 리플렉션으로 연결한 뒤 `Awake`·`OnEnable`·`Update`·`OnDisable`·`OnDestroy` 를 직접 부르고, `GameFlowManager.OnZoneChanged` 를 그 구역 값과 함께 발행했다. `Inter_Manager` 상태(`isInterrogating`·`isPlayerSeated`·`isSuspectSeated`)·`RoundState`(`IsReady`·`Round`·`Phase`·`CanAccuse`)·`ScreenFader.IsFading` 은 리플렉션으로 바꿨다. 버튼은 `onClick.Invoke()` 로 눌렀다. 끝에 `Assets/Main/Main_Scene.unity` 를 열어(저장 안 함) `SerializedObject` 로 확인
- **못 본 것**: 실제 키 입력(ESC 를 `LateUpdate` 에서 닫는 것, Enter·타이핑 — 코드 읽기만), 코루틴·웹 요청(에디트 모드에서 돌지 않음 — 기록 받기·말풍선 그리기·초상화는 통합 Play ⑤), `EventSystem` 포커스, 정렬 순서·레이아웃
- 임시 스크립트는 커밋하지 않았다. **지우려다 `.meta` 삭제가 deny 규칙에 막혀**(`rm to '…\Assets\S3Tmp\Editor\S3Sim259.cs.meta' was blocked by a deny rule.`) 워크트리에 추적 안 되는 파일 넷이 남아 있다 — 5장

### 2-2. 결과 (78 / 78 통과)

| # | 확인 | 결과 |
|---|---|---|
| G0 | `Awake` 가 켜진 채 저장된 `root` 를 끈다, 기본 `pages` 6장 | 통과 |
| G1 | 관리자 없는 씬: `OnEnable`·`Update` 뒤에도 안 열림·`UIFocus` 없음 | 통과 |
| G2 | 늦게 깨어난 관리자를 `Update` 가 구독, 현장(`Field`)에서는 안 열림 | 통과 |
| G3 | 심문실 도착이 페이드 중 → 보류, 페이드 중 `Update` 에도 안 열림 → 페이드 끝 `Update` 에서 열림·`UIFocus` 획득·`심문 안내 · 1 / 6`·`●○○○○○`·제목 `심문을 시작하며`·이전 안 눌림·`다음` | 통과 |
| G4 | 첫 장 이전 무동작, 다음 5번 → `6 / 6`·`●●●●●●`·`닫기`·제목 `범인 지목`, 이전 → `5 / 6`·`다음` | 통과 |
| G5 | 마지막 장 다음 = 닫기, `UIFocus` 해제 | 통과 |
| G6 | 같은 인스턴스 두 번째 도착 → 안 열림 | 통과 |
| G7 | [안내] `Open()` → 1장, 닫기 버튼 → 닫힘·해제 | 통과 |
| G8 | `Open(2)` → `3 / 6`, 열린 채 심문실을 떠나면(→ Ending) 닫힘·해제 | 통과 |
| G9 | `OnDisable` → root 끔·해제·구독 해제, `OnDestroy` → 해제 | 통과 |
| G10 | 새 인스턴스(다시 하기): 현장에서는 안 열림 → 첫 도착 때 다시 열림 | 통과 |
| G11 | 켜질 때 이미 심문실 → 열림 | 통과 |
| G12 | 페이드를 기다리는 동안 심문실을 떠남 → 보류 버림, 페이드 끝나도 안 열림 | 통과 |
| G13 | `showOnFirstEntry` 꺼짐 → 도착해도 안 열림 | 통과 |
| G14 | 쪽 표시 서식 오류(`{5}`) → 예외 없이 `1 / 6` | 통과 |
| R0 | `Awake`: panel·막힘 안내 꺼짐 | 통과 |
| R1~R2 | 서 있음·쉬는 시간: [기록] → 열림·`UIFocus`, [2라운드 시작]·[지목하기]·[처음부터 다시] 보임, 제목 `1라운드 종료 — 쉬는 시간`, 부제 `기록을 읽고 국과수 감정 결과를 확인하세요`, 첫 탭 0 → [기록] 다시 → 닫힘·해제 | 통과 |
| R3 | 종료: 제목 `심문 종료 — 범인을 지목하세요`, 부제 `더 질문할 수 없습니다. 기록을 보고 범인을 지목하세요`, [2라운드 시작] 숨김·[지목하기] 보임 | 통과 |
| R4 | 2라운드 용의자 착석 중: **열림**(안내 없음), [지목하기]·[2라운드 시작]·[처음부터 다시] 숨김, 부제 `심문 중에는 기록만 볼 수 있습니다`, 앉은 용의자 `reporter` 탭(2)부터, 제목 `2라운드 진행 중` | 통과 |
| R5 | 열린 채 용의자가 나감 → `Update` 가 다시 그려 [지목하기]·[처음부터 다시] 돌아옴, 부제 `용의자와 나눈 대화`, 숨김 기억 지움 | 통과 |
| R6 | 착석 연출 중(용의자 없음) → 보기 전용(S2 판단), 보기 전용으로 닫은 뒤 서서 다시 열면 버튼 복원 | 통과 |
| R7 | 심문실 밖 → 안 열림, 안내 `심문실에서만 열 수 있습니다` | 통과 |
| R8 | 열면 안내 숨김, 지목 요청 중·2라운드 요청 중 [기록] → 안 닫힘·안내 `요청을 처리하는 중입니다. 잠시 뒤에 다시 눌러 주세요`, 요청 끝 → 닫힘 | 통과 |
| R9 | 상시 표시 쉬는 시간 `쉬는 시간 · 위 [기록]에서 2라운드 시작`, 종료 `심문 종료 · 위 [기록]에서 범인 지목` | 통과 |
| R10 | 씬에서 꺼 둔 [처음부터 다시]: 서서 열어도·보기 전용이 됐다 풀려도 계속 꺼짐(숨김 기억 안 함) | 통과 |
| R11 | `CanAutoOpen`: 용의자 앉음 거짓, 좌석 대기 참(자동 열림 조건 그대로) | 통과 |
| S0 | `RoundBreakPanel` 에 `KeyCode` 필드·`openKey` 멤버 없음 | 통과 |
| S1 | `Main_Scene`: `RoundBreakPanel` 1개, `FindProperty("openKey") == null`, 새 필드 기본값·말풍선 필드 null·색 스위치 꺼짐·부제/안내 null·초상화 연결 0, `InterrogationGuide` 0개(통합 전 정상) | 통과 |

## 3. 발견

### F1 (낮음) — 안내판 4장 2줄의 따옴표가 명세와 한 글자 다르다

- 명세 7장 4번 2줄: ``입력창 왼쪽에 `증거: 이름` 이 붙는다`` — 백틱은 마크다운 코드 표기
- 코드 `InterrogationGuide.cs:300`: `입력창 왼쪽에 \"증거: 이름\" 이 붙는다` → 화면에는 `"증거: 이름"`(곧은 큰따옴표)
- 실제 증거 칩은 따옴표 없이 `증거: 소화기`(`ChatManager.cs:491`). 백틱을 그대로 보이면 게임 글자로 어색하므로 따옴표로 옮긴 것은 합리적이지만, "글자 하나까지" 기준으로는 다르고 S2 보고서는 다른 곳 0 으로 적었다
- 영향: 표기만. 고칠 곳(브레인이 정하면): 명세 7장을 따옴표로 바꾸거나, 코드 문구를 명세 뜻대로(예: 따옴표 없이 `증거: 이름`) — 또는 통합 3층에서 사용자가 보고 인스펙터 `pages` 로 고침(코드 줄을 바꾸지 않는 값이므로 즉석 조정 대상이면 통합이 할 수 있다)

### F2 (낮음) — 용의자 **입장 중**에 연 기록 화면 위로 대화 입력창 포커스가 돌아온다

- 재현(코드 경로): 좌석 대기에서 용의자를 고름 → 걸어 들어오는 동안 [기록](보기 전용으로 열림, 입력칸 선택 없음) → 용의자가 앉으면 `Inter_Manager.SetSuspectArrived` → `CheckAndOpenInterrogationUI`(`Inter_Manager.cs:849~868`)가 대화창을 켜고 `Inter_UI.SetupInterrogationUI` → `chatInputField.ActivateInputField()`(`Inter_UI.cs:117~122`), 이어 `ChatManager.BeginSession` → `ApplyInputLock(false)` → `Inter_UI.SetInputLocked(false)` 도 `ActivateInputField()`(`Inter_UI.cs:200~203`). TMP 입력창은 다음 `LateUpdate` 에서 스스로 선택된다. **기록 화면이 열린 채로 키보드 입력이 (기록 화면 뒤의) 대화 입력창으로 가고, Enter 면 한지호 `InputFieldEnterSubmit` 이 [보내기]를 눌러 질문이 나간다**(첫 질문이면 그 용의자로 잠긴다)
- 명세 4-1 "열 때 대화 입력창 포커스를 뺀다(타이핑이 입력창으로 가지 않게)" 의 **열 때**는 지켰다(`:416`). 열린 **뒤** 다른 스크립트가 다시 활성화하는 경우를 막지 않았을 뿐이다. 이미 앉아 있는 용의자 앞에서 연 경우(가장 흔한 길)는 해당 없다 — 보통 질문 흐름은 입력 잠금을 걸고 풀지 않으므로(`isProcessing` 만) 답이 와도 `ActivateInputField` 를 부르지 않는다
- 영향: 몇 초 창에서 기록을 연 채 타이핑할 때만. 보기 전용 화면 뒤에서 질문이 나갈 수 있다는 점이 명세 뜻과 어긋난다. 지목·라운드 진행 요청은 아니다
- 고칠 곳(`Assets/Jeong/Scripts/RoundBreakPanel.cs` 안에서 됨, `ChatManager`·`Inter_UI` 무변경): 열린 동안 매 프레임(예: `Update` 의 `IsOpen` 블록) 선택된 것이 **`chatManager.inputField`** 이면 선택을 비운다. `ReleaseInputFocus()` 를 그대로 매 프레임 부르면 기록 화면 위에 연 수첩의 메모 입력칸까지 빼앗으므로 대화 입력창으로 한정해야 한다. 고치지 않는다면 통합 Play ④ 에 "입장 중 [기록] → 착석 뒤 타이핑" 을 넣어 사용자 판단으로

### 참고 (결함 아님)

- R1. 안내판이 열린 동안 Tab(수첩)·[기록]은 막지 않는다(S2 7장) — 통합이 안내판 `root` 를 전체 화면 막(raycastTarget)으로 만들면 [기록] 클릭은 막힌다. 감정서가 안내판 아래 열려 있으면 ESC 한 번에 둘 다 닫힌다(S2 판단 2)
- R2. `Inter_Manager.cs:580` 주석의 "1라운드 중 L 로 연 기록 화면" 은 남아 있다(동작 무관, 범위 밖 — S2 7장)
- R3. 데모 도구 `DemoSkip` F9(`GoInterrogation`)로 심문실에 가도 그 씬의 첫 도착이면 안내판이 뜬다(의도대로). 녹화 때는 닫고 시작한다

## 4. 통합 주의

1. **`Inter_Manager.escapeBlockingPanels` 에 안내판 `root` 를 넣는다.** 빠뜨리면 용의자가 앉은 채 [안내]를 열고 ESC 로 닫을 때 같은 프레임에 돌려보내기도 요청된다(`Inter_Manager.cs:284~293`, 안내판은 `LateUpdate` 에서 닫음). 기록 화면은 넣지 않아도 된다(`:277` 이 직접 본다)
2. **[기록] 아이콘은 대화창·용의자 선택 창보다 정렬 순서가 위인 캔버스에** — 심문 중에도 눌려야 한다. 기록 화면도 대화창 위
3. `InterrogationGuide` 는 `root` 의 **부모 쪽**(심문실 구역 아래 늘 켜진 오브젝트 또는 GameManager 쪽 캔버스)에. `root` 에 붙이면 경고가 뜨고 도착 처리가 돌지 않는다. 버튼 OnClick 은 코드가 붙이므로 인스펙터 OnClick 은 [안내] 아이콘 → `Open(0)` 하나뿐
4. **말풍선은 `logContent`·`playerBubblePrefab`·`suspectBubblePrefab` 셋 다 연결해야** 켜진다 — 하나라도 빠지면 경고 없이 `logText` 로 돌아간다. Play ⑤ 에서 말풍선이 보이는지로 확인
5. 행 색·지목 강조는 스위치 `applyRowColors`·`applyAccuseColors` 를 **켜야** 칠해진다(기본 꺼짐, S2 판단 9). 고른 탭은 `interactable = false` 라 Button Disabled Color 를 흰색으로(S2 판단 10)
6. `suspectNames` 를 `한미녀, 채원장, 정기자, 장심사, 김백조` 로 채우기를 권한다(탭 안 첫 글자칸이 이름이 되는 의존을 없앰)
7. 이 컴포넌트를 연결하며 씬을 저장하면 `RoundBreakPanel` 블록에서 `openKey: 108` 줄이 빠지고 새 필드 줄이 생긴다 — 필드를 지운 결과라 잡음이 아니다
8. 아이콘 둘은 지금 Texture Type Default — 에디터에서 Sprite (2D and UI) 로(`.meta` 변경은 통합 몫, 명세 5장)
9. Play ④ 에 F2 재현 한 줄을 넣는다: 용의자 **입장 중** [기록] → 착석 뒤 키를 눌러 입력창에 글자가 들어가는지(F2 를 고치지 않고 통합할 때)
10. 안내판 4장 증거 줄의 따옴표(F1)는 3층 문구 확인 때 사용자에게 보인다

## 5. 남긴 것 (사용자 수동 삭제 요청)

검증 워크트리 `C:/Unity/Workspace/CrimeScene/.claude/worktrees/nervous-hofstadter-2dc1dd` 에 **추적 안 되는 임시 파일 넷**이 남아 있다. `.meta` 삭제가 deny 규칙(`rm to '…\Assets\S3Tmp\Editor\S3Sim259.cs.meta' was blocked by a deny rule.`)에 막혀 우회하지 않고 그대로 두었다. 커밋에는 들어가지 않았다.

- `Assets/S3Tmp.meta`
- `Assets/S3Tmp/Editor.meta`
- `Assets/S3Tmp/Editor/S3Sim259.cs`
- `Assets/S3Tmp/Editor/S3Sim259.cs.meta`

→ 폴더 `Assets/S3Tmp` 와 `Assets/S3Tmp.meta` 를 손으로 지워 주세요(이 워크트리를 정리할 때 함께 지워도 된다). 시뮬레이션 스크립트 사본·결과·로그는 세션 스크래치에 있다.

## 문서 영향

S2 보고서의 문서 영향(`202_interrogation.md` `InterrogationGuide` 행 신규·`RoundBreakPanel` 행 갱신, `201_common.md` 클래스 표, 아이콘 그림)에 더해, 검증 중 찾은 **L 키를 적은 정본 문서**:

- `Docs/202_interrogation.md:21` `RoundBreakPanel` 행 — "**L 키**로 언제든(용의자 착석 중 제외)" → "위 [기록] 아이콘으로 — 심문실에서는 언제든, 심문 중에는 보기 전용", 필드 목록의 `openKey` 삭제
- `Docs/201_common.md:71` — "초기화 중에는 확인·취소·닫기·L 키가 모두 잠긴다" → "…닫기·[기록]이 모두 잠긴다"(진행 중 요청이면 [기록]이 닫지 않고 안내)
- `Docs/100_game_design.md` 조작 표 — `남은작업_2026-10-27.md:54` 에 이미 적힌 대로 L 기록·지목 빠짐
- F1 을 명세 쪽으로 정하면 `Docs/Specs/Interrogation_Guide_Record.md` 7장 4번 2줄의 표기

## 재확인 (F2, `b0f6ad7`) — 2026-10-15

- 요청: 브레인 — F2 를 고친 작은 재작업만 다시 본다. F1 은 브레인이 **코드대로(큰따옴표) 두기로** 정했다(결함 아님). 작업 상태는 VERIFIED 그대로(규약 4장 C — `task_guard` 를 부르지 않았다)
- 대상: PR #491 새 head **`b0f6ad79e86221e2f1606336bf6c20305eb18d5c`**(`gh pr view 491 --json headRefOid` 와 같음, 보고 직전에 다시 확인해도 같음) — 앞 head `8299408` 위 커밋 `b0f6ad7` 하나

### 재확인 판정: **통과 — F2 닫힘**

| # | 볼 것 | 결과 | 근거 |
|---|---|---|---|
| 1 | 범위 | **통과** | `git diff --stat 8299408 b0f6ad7`: `Assets/Jeong/Scripts/RoundBreakPanel.cs`(+25)·`Docs/Reviews/2026-10-15_S2_InterrogationUI.md`(S2 보고서 3-2 "재작업 3")뿐. 최신 main `266e7fe` 와 `git merge-tree --write-tree` 충돌 없음(분기점 뒤 main 의 `.cs` 변경은 여전히 `GuestLogin.cs`·`PasswordRevealToggle.cs` 뿐) |
| 2 | 재컴파일 | **통과** | 띄우기 전 C 여유 **76.5 GB**. 같은 명령(`-batchmode -quit -nographics`, `Wait-Process`) → `Csc Library/Bee/artifacts/1900b0aE.dag/Assembly-CSharp.dll (+2 others)` 다시 실행, `*** Tundra build success (2.30 seconds), 9 items updated`, return code 0, **`error CS` 0·`warning CS` 0**. 임포트가 바꾼 `.vscode/settings.json` 은 `git restore` |
| 3 | F2 경로 닫힘 | **통과** | 바뀐 코드: `Update` 에서 `if (IsOpen) KeepChatInputReleased();`(`RoundBreakPanel.cs:349`), 새 `LateUpdate` 에서 같은 호출(`:368~371`), `KeepChatInputReleased()`(`:506~517`) — `chatManager.inputField` 가 **선택돼 있거나 포커스(`isFocused`)면** `DeactivateInputField()` + 선택돼 있으면 `SetSelectedGameObject(null)`. TMP 3.0.7 소스로 확인한 순서: `ActivateInputField()` 는 예약만 걸고(`TMP_InputField.cs:4051~4066`) 실제 선택·포커스는 입력창 자기 `LateUpdate` 에서 잡는다(`:1434~1447` → `ActivateInputFieldInternal` `:4068~`). 키는 선택된 오브젝트에 `EventSystem.Update` 가 보내는 `OnUpdateSelected`(`isFocused` 가 거짓이면 바로 반환, `:2122~2125`)로, Enter 의 Submit 은 선택된 오브젝트의 `OnSubmit` 으로만 들어간다 — 선택도 포커스도 없으면 키·Enter 가 대화 입력창에 닿지 않는다. 시뮬레이션(아래)으로 옛 head 재현 → 새 head 통과 |
| 4 | 닫을 때 돌려주기·수첩 메모·폴백 | **통과** | 닫은 뒤에는 `IsOpen` 이 거짓이라 두 호출이 돌지 않아 `RestoreChatInputFocus`(판단 6)가 준 포커스를 빼앗지 않는다(F2-E1). 대화 입력창 **하나만** 보므로 기록 화면 위에 연 수첩 메모 입력칸은 그대로(F2-D1). 지금 씬은 자동 열림(대화창이 꺼진 뒤)만 있어 대화 입력창이 선택·포커스될 일이 없다 → 첫 검사에서 돌아감(폴백 무동작, S2 2-3 새 줄과 같음) |
| 5 | 새 위험 | **없음(참고 1)** | 매 프레임 비용: 열린 동안에만, 참조 둘·비교 하나·`isFocused` 읽기 — 무시할 만함. 다른 입력칸 빼앗기: 대화 입력창만 대상. `DeactivateInputField` 는 `ReleaseSelection` → `SendOnEndEdit` 을 부를 수 있으나 main `Main_Scene` 의 대화 입력창(`UserInputField`)은 `m_OnEndEdit`·`m_OnSubmit`·`m_OnDeselect` 영구 연결이 모두 비어 있고(`m_Calls: []`), 코드에서 `onEndEdit`·`onDeselect` 를 구독하는 곳도 없다(엔터 전송 `InputFieldEnterSubmit` 은 `onSubmit` 만) — 빼는 동작이 질문을 보내지 않는다. 같은 비활성화·선택 해제는 이전부터 `Inter_UI.SetInputLocked(true)`·열 때 `ReleaseInputFocus` 도 하던 것이다 |

### 시뮬레이션 (2장 스크립트에 F2 절을 더함)

- 같은 임시 에디터 스크립트(`Assets/S3Tmp/Editor/S3Sim259.cs`)에 `F2()` 를 더했다. 실제 `EventSystem`(리플렉션 `OnEnable` 로 `current` 등록)과 실제 `TMP_InputField` 둘(대화 입력창·수첩 메모 대역, 글꼴 `PRETENDARD-BLACK SDF`)을 만들고, 착석 순간 `Inter_UI.SetupInterrogationUI`·`SetInputLocked(false)` 가 부르는 것과 같은 **`chatInput.ActivateInputField()`** 를 부른 뒤 TMP `LateUpdate`(리플렉션)와 `RoundBreakPanel.LateUpdate`/`Update` 를 두 순서로 불렀다. 에디트 모드에서도 `isActiveAndEnabled` 가 참이라 실제 API 경로가 그대로 돌았다(예약값을 손으로 켠 곳 없음)
- **같은 스크립트를 옛 head `8299408` 과 새 head `b0f6ad7` 에서 한 번씩** 돌렸다(둘 다 컴파일 `error CS` 0)

| # | 확인 | 옛 head `8299408` | 새 head `b0f6ad7` |
|---|---|---|---|
| F2-1 | 용의자 있음(보기 전용)에서 [기록] 으로 열림 | 통과 | 통과 |
| F2-A0 | 전제: `ActivateInputField` 뒤 TMP `LateUpdate` 가 스스로 선택·포커스를 잡음 | 통과 | 통과 |
| F2-A1 | 순서 A(TMP `LateUpdate` → 패널 `LateUpdate`): 같은 프레임 안에 선택·포커스 없음 | **실패 — 재현**(`selected=ChatInput focused=True`) | 통과(`selected=null focused=False`) |
| F2-A2 | 다음 프레임 패널 `Update` 뒤에도 없음 | **실패 — 재현** | 통과 |
| F2-B1 | 순서 B(패널 `LateUpdate` → TMP `LateUpdate` → 다음 프레임 패널 `Update`): `Update` 뒤 없음 | **실패 — 재현** | 통과 |
| F2-C1·C2 | 선택만 남음 → 선택 비움 / 포커스만 남음 → 포커스 풂 | **실패** | 통과 |
| F2-D1 | 수첩 메모 입력칸의 선택·포커스는 그대로 | 통과 | 통과 |
| F2-E0·E1 | 닫힘 → `RestoreChatInputFocus` 가 대화 입력창을 선택, 닫힌 뒤 `Update`·`LateUpdate` 가 빼앗지 않음 | 통과 | 통과 |
| F2-F1 | 열린 채 `chatManager` 없음 → 예외 없음 | 통과 | 통과 |
| 합계 | 기존 78 + F2 12 | **85 / 90**(F2 5 실패 = 재현) | **90 / 90** |

### 참고 (결함 아님)

- R4. **남은 틈 한 프레임.** `EventSystem`·`TMP_InputField`·`RoundBreakPanel` 모두 실행 순서 지정이 없다(`DefaultExecutionOrder` 없음 — ugui 1.0.0·TMP 3.0.7·`Assets/Jeong` 확인). 순서 B 로 돌면 TMP 가 포커스를 잡은 프레임 다음 프레임에 `EventSystem.Update` 가 패널 `Update` 보다 먼저 돌 경우, **그 한 프레임(약 16 ms)에 눌린 키**는 입력창에 들어갈 수 있다(시뮬레이션의 "순서 B: TMP LateUpdate 직후 포커스 있음=True"). 용의자가 앉는 바로 그 프레임에 키를 누르는 경우뿐이라 실사용 영향은 없다고 본다. 완전히 닫으려면 `RoundBreakPanel` 에 실행 순서를 주는 방법이 있으나 지금 필요하다고 보지 않는다(S2 주석 `:366~367` 도 "한 프레임 안으로 줄인다" 고 적었다)

### 통합 주의 (바뀐 것)

- 4장 9번(F2 재현 한 줄)은 이제 **확인 항목**이다: Play ④ 에서 용의자 **입장 중** [기록] → 착석 뒤 키를 눌러도 입력창에 글자가 안 들어가고 Enter 로 질문이 안 나가는지, 닫으면 입력창에 커서가 돌아오는지
- 4장 10번(F1 따옴표)은 브레인 결정으로 코드대로 둔다 — 3층에서 따로 묻지 않아도 된다

### 남긴 것

- 5장의 임시 파일 넷(`Assets/S3Tmp.meta`, `Assets/S3Tmp/Editor.meta`, `Assets/S3Tmp/Editor/S3Sim259.cs`(F2 절을 더한 판), `Assets/S3Tmp/Editor/S3Sim259.cs.meta`)이 검증 워크트리 `nervous-hofstadter-2dc1dd` 에 그대로 남아 있다(추적 안 됨, 커밋 안 함). **사용자 수동 삭제 요청** 그대로

### 문서 영향 (더함)

- `Docs/202_interrogation.md` `RoundBreakPanel` 행에 한 구절: 기록 화면이 열린 동안 대화 입력창이 다시 선택·활성되면 뺀다(용의자 입장 중에 연 경우 착석 순간)
