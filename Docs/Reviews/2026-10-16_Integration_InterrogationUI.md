# 통합 보고: 심문실 UI — 안내판 6장·[기록]·[안내] 아이콘·기록 화면·지목 화면 (UNITY-259)

- 작성: `[통합]` 세션, 2026-10-16
- 입력: 통합 지시서 `Docs/Integration/Integration_2026-10-15_InterrogationUI.md`, 명세 `Docs/Specs/Interrogation_Guide_Record.md` 6·7장, 기준 그림 `Docs/Specs/images/Interrogation_UI_Mockup.html` A·B·C·D, S2 보고서 4장, S3 보고서 4장·재확인(F2)
- 머지한 PR
  - 코드 **#491** `feat/unity-259-interrogation-ui`(검증 head `b0f6ad7`) — 사용자 채팅 승인 뒤 머지 `8512954`(원격 브랜치 삭제)
  - 씬 **#508** `feat/interrogation-ui-scene` 커밋 `8dbf78e` — 사용자 직접 머지 `6ae9382`(2026-10-16, yoonee123)
- 작업 상태: 착수 때 `INTEGRATION_READY`, 씬 PR 머지 뒤 `INTEGRATED`

## 1. 결과

지시서 2장 배치를 모두 했고 3장 2층 확인 14항목이 통과했다. 3층에서 사용자가 안내판·기록·지목 화면은 지금대로, 남은 질문 표시는 **안 A** 를 골랐다. 커서와 제목 글꼴 두 가지 추가 요청은 씬 값으로 반영했다(6장). 코드·프리팹·팀원 폴더·`Server/` 는 바꾸지 않았다. 코드가 필요하거나 판단이 필요한 것 넷은 브레인에 넘겼다(9장).

## 2. 놓은 오브젝트·연결한 필드

| 무엇 | 경로 | 비고 |
|---|---|---|
| 아이콘 캔버스 | `InterragationRoom/InterrogationTopUI` | 심문실 구역 루트 아래 → 심문실에서만 보임. Canvas Overlay **정렬 25**(대화창·선택 창 0, 수첩 10 위 / 기록 화면 20 위 — 기록 화면이 열린 채 [기록]으로 닫을 수 있게 / 안내판 30 아래), CanvasScaler 1920×1080·0.5 |
| [기록] | `…/InterrogationTopUI/RecordButton` | 100×94, 테두리 `#2E5877`·판 `#16304A`, `Icon_Record` 38px + `기록`. OnClick → `RoundBreakPanel.ToggleFromButton` |
| [안내] | `…/InterrogationTopUI/GuideButton` | 같은 모양, `Icon_Guide` + `안내`. OnClick → `InterrogationGuide.Open`(int 0) |
| 막힘 안내 | `…/InterrogationTopUI/BlockedNoticeText` | 아이콘 아래 오른쪽 정렬 한 줄(`#E9B66F`), 처음엔 꺼짐 → `RoundBreakPanel.blockedNoticeText` |
| 안내판 캔버스 | `GuideUI`(씬 루트, `RoundUI` 다음) | Canvas Overlay **정렬 30**, `InterrogationGuide` 부착(늘 켜짐 — `root` 의 부모) |
| 안내판 | `GuideUI/GuideRoot` → `Card` | 막 검정 a 0.55(raycast 켬), 카드 1075×433(가장 긴 2장 본문 180 + 여백 — 6장 모두 넘침 없음). `root`·`pageLabel`·`titleText`·`bodyText`·`prevButton`·`nextButton`·`closeButton`·`dotsText` 연결, `pages` 는 코드 기본값(사용자 확정 문구) 그대로 |
| ESC 겹침 | `Inter_Manager.escapeBlockingPanels` | `[Noteebook_Canvas/Panel, GuideUI/GuideRoot]` |
| 기록 화면 카드 | `RoundUI/BreakPanel/Card` | 1800×900(위 130 — 아이콘 자리, 아래 50). 막 `#0B1520` a 0.9. 기존 오브젝트를 옮겨 다시 놓음(참조 그대로) |
| 기록 머리 | `Card/TitleText`·`SubtitleText`·`VolumeControl`·`CloseButton`(×) | 부제 `#8FB3CC` → `subtitleText` |
| 용의자 다섯 | `Card/SuspectTab_0~4` | 각 탭 `Portrait`(원형) · `Text (TMP)`(이름, 쓴 질문 칸보다 먼저) · `Count`. Disabled Color 흰색. `suspectPortraits[i]` = `Portrait/AvatarMask/Avatar`, `suspectCountTexts[i]` = `Count`, `applyRowColors` 켬 |
| 이름 | `RoundBreakPanel.suspectNames` | `한미녀, 채원장, 정기자, 장심사, 김백조` — `suspectIds`(`beautiful, director, reporter, screening, swan`)와 순서 대조함 |
| 말풍선 기록 | `Card/LogHeaderText`·`Card/LogScroll/Viewport/Content` | `logHeaderText`, `logContent`(VerticalLayout 16/16/12/20·간격 16·ContentSizeFitter 세로) + `playerBubblePrefab`·`suspectBubblePrefab`·`systemBubblePrefab` ← `Assets/Jeong/Prefabs/Chat/ChatBubble_Player`·`_Suspect`·`_System` |
| 국과수 | `Card/ForensicsHeader`·`ForensicsNoticeText`·`ForensicsList`·`ForensicsHint` | 기존 필드 그대로 옮김, 안내 "감정된 증거는 수첩 설명이 바뀌어요" |
| 아래 줄 | `Card/RestartButton`(작게 왼쪽) · `Card/FooterRight/AccuseButton`(테두리 `#C8893A`)·`NextRoundButton`(`#2A7193`) | 오른쪽 둘은 HorizontalLayout 오른쪽 정렬(하나가 숨으면 자리 당김). `StatusText`·`RestartStatusText` 는 아래 줄 위쪽 |
| 지목 화면 | `RoundUI/BreakPanel/AccusePanel/AccuseCard` | 1344×548. 카드 다섯 `AccuseSuspect_0~4`(테두리 판 + 안쪽 판, 초상화 104px·이름). `accusePortraits[i]`·`accuseNameTexts[i]` 연결, `applyAccuseColors` 켬. [취소]·[지목 확정]은 `AccuseButtons` 오른쪽 정렬 묶음 |
| 다시 하기 확인 창 | `RoundUI/BreakPanel/RestartConfirmPanel/RestartCard` | 같은 카드 모양 |
| [돌려보내기] | `InterUI/InterPanel/Scroll View/Header/CloseButton` | 머리줄 오른쪽 끝 132×42, `Inter_UI.OnClickClose` 연결 그대로. 이름·부제 칸 오른쪽을 146 줄임 |
| 심박수 판 | `InterUI/BpmPanel` | 아이콘 아래로(위 −128) |
| 연동 필드 | `RoundBreakPanel.interManager`·`chatManager`·`notebookToggle` | 씬 오브젝트로 직접 연결 |
| 아이콘 그림 | `Icon_Record.png.meta`·`Icon_Guide.png.meta` | 에디터 Import Settings: Sprite (2D and UI)·Single·Full Rect·Clamp·압축 없음·밉맵 끔 |

- `RoundBreakPanel` 블록에서 `openKey: 108` 줄이 빠졌다 — 필드를 지운 결과(S3 4장 7)
- 테두리는 9-slice Fill Center 끄기 대신 **테두리색 판 + 2px 안쪽 판**으로 했다(Fill Center 끄기는 22px 띠라 가는 테두리가 안 된다). 지목 카드의 버튼 Image(targetGraphic)가 테두리 판이라 `applyAccuseColors` 가 테두리 색만 바꾼다 — 지시서 2-5 "테두리만"과 같은 결과
- 지목 화면 기준 그림 D 의 머리 X 는 넣지 않았다 — 닫기 함수(`OnClickAccuseCancel`)가 private 라 씬에서 연결할 수 없다. [취소]가 같은 일을 한다

## 3. 숨긴 디버깅 버튼

| 경로 | 글자 | 처리 |
|---|---|---|
| `InterUI/InterPanel/ResetTensionButton` | 긴장도 초기화 (디버그) | `SetActive(false)`(지우지 않음, `Inter_UI.resetTensionButton` 참조 그대로) |

씬 전체 버튼을 글자·이름(디버그·test·검증·skip·reset·cheat)으로 찾았고 이것 하나였다. 녹화 도구 `DemoSkip`(키)는 버튼이 아니라 그대로.

## 4. 남은 질문 표시 — 안 A·B 와 사용자 선택

지금 남은 질문은 세 곳에 나온다: 대화창 머리줄 부제 `1라운드 · 남은 질문 n`(ChatManager), 오른쪽 위 `SessionInfoText` `남은 질문 n · 남은 증거 m`(Inter_UI), 왼쪽 위 상시 표시(RoundBreakPanel).

- `SessionInfoText` 문구는 코드(`Inter_UI.cs:183`)에 고정이라 지시서 0장의 "증거만"은 씬 값으로 안 된다 → 씬 값으로 되는 안은 칸 전체 숨김뿐
- **안 A**: 오른쪽 위 `SessionInfoText` 숨김 — 질문 수는 머리줄·왼쪽 위에 남고, 남은 증거 수는 화면에서 사라진다(그림 12)
- **안 B**: 지금대로 세 곳(그림 11)
- **사용자 선택: 안 A**(3층). `SessionInfoText` 를 `InterUI/BpmPanel` 아래로 옮긴 뒤 `SetActive(false)` — `Inter_UI` 는 글자만 바꾸고 켜고 끄지 않는다

## 5. 2층 확인 (통합 혼자, Play)

키 입력은 넣을 수 없어 버튼 `onClick.Invoke()`·공개 메서드·판정 메서드 리플렉션으로 했다. 실서버(EC2)를 썼고 끝에 되돌렸다(8장).

| # | 확인 | 결과 | 근거 |
|---|---|---|---|
| 1 | 현장 → 심문실 도착 | **통과** | `ScreenFader.FadeOutIn` 안에서 구역 전환(현장 방 문·시간 끝과 같은 경로) — `fading=True` 동안 안 뜨고 다 밝아진 다음 읽기에서 1/6. 이전·다음·닫기·쪽 표시 `심문 안내 · n / 6`·쪽 점 `●○○○○○`, 첫 장 [이전] 안 눌림, 마지막 장 `닫기`, 열린 동안 `UIFocus` 잡힘·커서 풀림 |
| 2 | [안내] | **통과** | 닫은 뒤 [안내] → 1/6 부터 |
| 3 | 다시 하기 → 도착 | **통과** | 같은 씬 두 번째 도착(페이드 경로) 안 뜸. `GameRestart.RestartGame()`(씬 다시 불러오기) 뒤 첫 도착에 다시 뜸 |
| 4 | 앉은 채 [기록] | **통과** | 그 용의자 탭(한미녀)·지금 대화까지, 부제 `심문 중에는 기록만 볼 수 있습니다`, [지목하기]·[2라운드 시작]·[처음부터 다시] 숨김, 입력창 선택·포커스 없음 → 닫으면 `UserInputField` 선택·`isFocused` 참 |
| 5 | 질문 보내자마자 [기록] | **통과(일부)** | 열린 채 답이 오며 말풍선 3 → 5(질문·답) — 통과. **8번째 답 뒤 열린 채 자동 돌려보내기의 버튼 복원은 Play 로 보지 못했다**(진행기는 기록 화면을 닫은 채 질문했다) — S3 시뮬레이션 R5(열린 채 용의자가 나감 → `Update` 가 다시 그려 버튼 복원)로 대신. 닫힌 상태에서 자동 돌려보내기 뒤 좌석 대기의 [지목하기] 표시는 #10 에서 확인 |
| 5b | 입장 중 [기록] → 착석 (S3 F2) | **통과** | 고른 직후 [기록] → 착석·세션 시작(`qleft` −1 → 7) 뒤에도 선택된 오브젝트 `null`, 입력창 `isFocused` 거짓 — 키·Enter 가 입력창에 닿지 않는다. 닫으면 커서 복원 |
| 6 | L 키 | **통과** | 키 입력 불가 → `RoundBreakPanel` 에 `openKey` 필드 없음(리플렉션), 씬 저장 뒤 `openKey: 108` 줄 사라짐 |
| 7 | 수첩 연 채 [기록] | **통과** | `NotebookToggle.Open()` → 아이콘이 수첩 위에 보임 → [기록] → 수첩 닫힘·기록 열림 |
| 8 | 앉은 채 [안내] → ESC | **통과(판정)** | `Inter_Manager.CanDismissByInput()`: 안내판 열림 `False`, 닫힘 `True`. 참고: 씬의 `endWithEscapeKey` 가 `false` 라 ESC 돌려보내기 자체가 꺼져 있다(기존 값) |
| 9 | 탭·초상화·쓴 질문·말풍선·국과수 | **통과** | 쉬는 시간 자동 열림 — 다섯 명 `질문 8/8`·초상화, 제목 `1라운드 종료 — 쉬는 시간`, 2라운드 중 [기록] → 한미녀 `질문 1/8`·나머지 `0/8`, 구분선 `— 1라운드 —`·`— 2라운드 —`. 국과수: 이번 Play 는 서버에 주운 증거가 없어 `국과수에 보낼 만한 증거를 확보하지 못했습니다.` 한 줄(목록 칸 숨김) |
| 10 | [2라운드 시작] / [지목하기] → 엔딩 | **통과** | [2라운드 시작] → 2라운드. 2라운드 좌석 대기에서 [지목하기] → 카드 초상화 다섯 → 채원장 고름(테두리 `#C8893A`) → 확인 문구 `채원장을(를) 진범으로 지목합니까? 되돌릴 수 없습니다.` → [지목 확정] → `오인 체포` → Ending 구역. 지목은 1라운드 뒤에만(1라운드 중 버튼 없음) |
| 11 | 위쪽 | **통과** | 디버깅 버튼 안 보임, 머리줄 [돌려보내기] → 질문 전 용의자가 돌아가고 좌석 대기로 |
| 12 | 심문실 밖 | **통과** | 현장: `InterrogationTopUI.activeInHierarchy` 거짓, 심문실: 참 |
| 13 | 1280×720·1920×1080 | **통과** | 안내판 6장 본문 높이 ≤ 197(2장 180), 기록·지목 화면 글자 넘침 없음 — 그림 1~12 |
| 14 | 콘솔 | **통과** | 에러 0 — Play 다섯 번 중 넷. 남은 한 번(두 번째 Play)은 시작 때 서버 요청 3건이 `Curl error 56: Recv failure: Connection was reset` 로 실패하고 실패 로그 3줄(`[아이템 목록 가져오기 실패]`·`[용의자 목록 가져오기 실패]`·`[아이템 서버 연결 실패]`)이 남았으며 선택 창 이름이 `Name` 으로 남았다 — 서버 일시 끊김(곧바로 `GET /api/round`·`/api/suspects` 200), 다시 Play 하니 0(9장 4) |

## 6. 3층 — 사용자 답과 사용자 확정값

사용자 답: "안내판·기록·지목 화면은 지금대로", 남은 질문 표시는 처음 "안 B" → 다시 "**안 A** 로", 그리고 "커서가 테두리 없이 검은색이라 잘 안 보여", "안내창 소제목(심문을 시작하며) 폰트가 뿌얘서 별로 — 직관적으로 잘 보이게 깔끔하게".

| 무엇 | 파일 · 경로 | 전 | 후 |
|---|---|---|---|
| 남은 질문 표시 | `Main_Scene` `InterUI/BpmPanel/SessionInfoText` | 켜짐 | **꺼짐**(안 A) |
| 커서 | `Main_Scene` `InterUI`·`SuspectUI` 의 `CanvasMouseController.cursorTexture` | `Assets/Sleepyeon/Image/cursor.png`(투명 바탕 검은 테두리 화살표 32×32 — 어두운 심문실에서 안 보임) | **비움** → 기본 커서(흰 화살표·검은 테두리). 그림 파일은 그대로 |
| 제목 글꼴 | `Main_Scene` `GuideUI/GuideRoot/Card/Title`·`RoundUI/BreakPanel/Card/TitleText`·`Card/ForensicsHeader`·`AccuseCard/AccuseTitleText`·`AccuseCard/ResultText`·`AccuseButtons/ConfirmButton/Text (TMP)` | `PRETENDARD-BLACK SDF`(재질 `_FaceDilate −0.1`·`_OutlineWidth 0.2` — 글자가 가늘어지고 어두운 외곽선이 번져 흐림) | **`Pretendard-Medium SDF` 굵게**, 안내판 소제목은 흰색 32 |

- 이 세 값은 씬 PR #508 의 한 커밋에 함께 들어 있다(씬 전체가 통합이 처음 놓은 것이라 따로 나누지 않았다)
- 안내 문구는 바꾸지 않았다. 4장 증거 줄은 코드대로 `"증거: 이름"`(S3 F1, 브레인 결정)

## 7. 2층에서 씬 값으로 고친 것

| 무엇 | 문제 | 고침 |
|---|---|---|
| `SessionInfoText` | 아이콘 아래로 내린 심박수 판 뒤에 가려짐 | `InterUI/BpmPanel` 자식으로 옮겨 판 바로 아래 오른쪽 정렬 22 → 이후 안 A 로 숨김 |
| `RoundUI/StandUpButton`([일어나기]) | 좌석 대기에서 기록 카드 오른쪽 아래를 덮음 | 형제 순서를 `BreakPanel` 앞으로(막 뒤), 테두리 판 모양 170×56 |
| 지목 화면 버튼 | 고르기 전 [지목 확정]이 숨으면 [취소]가 혼자 가운데 떠 있음 | `AccuseButtons` 오른쪽 정렬 묶음 |

## 8. 씬 잡음·실서버

- **씬 잡음은 빼고 담았다**(fileID 블록 단위로 HEAD 와 비교해 정리본을 만들고 `git apply --cached`): URP 가 방 프리팹(`InterragationRoom`) 조명 셋에 자동으로 붙인 `UniversalAdditionalLightData` 3개와 그 stripped GameObject 3개, `SuspectEntrance` 다섯의 새 필드 `hideWhileIdle: 1` 기본값 5줄, 아이템 창 스크롤바 `m_Size` 2개. 담은 씬에 끊긴 로컬 fileID 0. 색인 = 정리본(바이트 비교)
- **실서버**: 시작 때 1라운드·한미녀 잠금(질문 1 사용 — 이전 시험 흔적). 2층에서 1라운드 39문 + 2라운드 8문(실제 질문), 2라운드 시작, 지목(채원장, 오인)까지 진행 → `GameRestart.RestartGame()` 으로 초기화. 지금 `GET /api/round`: 1라운드·interrogating·모두 8문·잠금 없음·지목 안 함·감정 전. `/use` 는 부르지 않았다. 녹화 도구 서버 경로(`/api/demo/*`)는 꺼져 있었다(404)

## 9. 브레인에 넘긴 것 (코드 또는 판단 필요 — 고치지 않음)과 브레인 판단 (2026-10-16 회신)

| # | 넘긴 것 | 브레인 판단 |
|---|---|---|
| 1 | **서 있을 때 [기록]을 바로 누를 수 없다** — 심문실에서 서 있으면 커서가 잠겨 있다. 앉거나 Tab 으로 수첩을 열면 누를 수 있다(L 키를 없앤 뒤 생긴 길) | **그대로**(앉은 상태·쉬는 시간에 열림, L 키 없앰은 사용자 결정). 관통 QA 에서 다시 본다 |
| 2 | **ESC 돌려보내기가 씬에서 꺼져 있다** — `Inter_Manager.endWithEscapeKey = false`(기존 값). `escapeBlockingPanels` 연결은 판정 메서드로 확인 | **그대로**(돌려보내기는 머리줄 버튼) |
| 3 | **커서 그림 연결을 비운 것** — 김서연 담당 `CanvasMouseController` 의 씬 값(파일은 안 건드림) | 김서연 알림은 브레인·사용자 몫. 전·후 값은 6장 표 |
| 4 | **선택 창 목록 받기 실패** — 아래 재현 조건 | 관통 QA 에서 볼 것, 한지호 알림은 브레인 몫 |

4번 재현 조건(실측 1회, 2026-10-16): 메인 트리 에디터에서 `Main_Scene` Play 를 시작한 직후 서버(`http://15.165.65.99:3000`) 요청 3건이 `Curl error 56: Recv failure: Connection was reset` 로 실패 → 콘솔 `[아이템 목록 가져오기 실패]: Failed to receive data`·`[용의자 목록 가져오기 실패]: Failed to receive data`·`[아이템 서버 연결 실패]: Failed to receive data` → 심문실 용의자 선택 창 다섯 칸의 이름이 `Name`, 부제가 `* n번 심문한 용의자` 로 남고 [심문하기]를 눌러도 용의자가 들어오지 않는다(좌석 대기 그대로). 같은 때 PowerShell 에서 `GET /api/round`·`/api/suspects` 는 200. 그 Play 를 끝낼 때까지 돌아오지 않았고, Play 를 다시 시작하니 정상(이름 채워짐·고르기 됨). 그 Play 안에서 다시 받는 길이 있는지는 코드를 보지 않아 확인하지 않았다 — 한지호 `SuspectUI` 쪽

## 10. 정리

지우기 직전에 `git worktree list`(브랜치)·`list_sessions`(열린 세션 cwd)·`git status --untracked-files=all`(커밋 안 된 파일)을 다시 확인했다.

| 대상 | 결과 |
|---|---|
| 259 S2 워크트리 `peaceful-morse-2f5db1`(세션 보관됨, detached `b0f6ad7`, 깨끗, 열린 세션 cwd 아님) | `git worktree remove` 로 **제거**(폴더도 사라짐) |
| 259 S3 워크트리 `nervous-hofstadter-2dc1dd`(세션 보관됨, detached `9ada973`, 열린 세션 cwd 아님) | **지우지 않음** — 추적 안 되는 S3 임시 파일 넷이 남아 있다: `Assets/S3Tmp.meta`, `Assets/S3Tmp/Editor.meta`, `Assets/S3Tmp/Editor/S3Sim259.cs`, `Assets/S3Tmp/Editor/S3Sim259.cs.meta`(`.meta` 삭제는 deny). **사용자 수동 삭제 요청** — 폴더 `Assets/S3Tmp` 와 `Assets/S3Tmp.meta` 를 지운 뒤 워크트리 제거(다음 정리) |
| 로컬 브랜치 `feat/unity-259-interrogation-ui`(머지됨)·`feat/interrogation-ui-scene`(머지됨) | `git branch -d` 로 **삭제** |
| 259 S2·S3 세션 브랜치 `claude/peaceful-morse-2f5db1`·`claude/vigilant-blackburn-00641c`(main 의 머지 커밋을 가리킴) | **삭제** |
| `docs/s3-interrogation-ui` | 로컬·원격 모두 없음 |
| 원격 `feat/interrogation-ui-scene` | 머지 때 지워지지 않아 `git push origin --delete` 로 **삭제** |
| 원격 `feat/unity-259-interrogation-ui` | #491 머지 때 삭제됨 |
| 로그인 통합 워크트리 `xenodochial-cohen-3c92c0` | **지우지 않음** — 지금 이 통합 세션의 cwd 로 다시 배정됐다. 다음 라운드 정리 목록(브레인 확인) |
| 방 문 통합 세션 cwd `blissful-meninsky-a9d032` | **지우지 않음** — 그 세션(`[통합] 현장 방 문 (UNITY-258)`)이 아직 보관되지 않았다 |
| 지우지 않는 것(지시) | 브레인 워크트리 `brain-presentation-1015`·`brain-presentation-1014`, 256 S2·S3 cwd `practical-ramanujan-e8b66a`·`focused-kare-2389c6` |
| 남은 것(범위 밖, 참고) | 로컬 브랜치 `claude/nervous-hofstadter-2dc1dd`(대화창 통합 세션 것, main 에 들어간 커밋) — S3 워크트리 폴더를 지울 때 함께 |

메인 트리: `main` `6ae9382`, `Packages/manifest.json`·`packages-lock.json` 의 로컬 MCP 줄만 남음(커밋하지 않음). 저장 때 생긴 씬 잡음은 `git restore` 로 되돌렸다(에디터 활성 씬을 먼저 Login 으로 돌려 외부 변경 창이 뜨지 않게).

## 스크린샷

`Docs/Reviews/images/2026-10-16_InterrogationUI/`

| 그림 | 내용 |
|---|---|
| `01_guide_p1_1920.png` | 안내판 1/6, 위 오른쪽 아이콘 둘 (1920) |
| `02_guide_p2_1280.png`·`03_guide_p4_1280.png`·`04_guide_p5_1280.png` | 가장 긴 2·4·5장 (1280) — 4장 증거 줄 따옴표 |
| `05_record_1920.png`·`06_record_1280.png` | 기록 화면(서 있음, 대화 없음) |
| `07_record_viewonly_1920.png` | 앉은 채 [기록] — 보기 전용 (제목 글꼴 수정 전) |
| `08_record_break_1920.png` | 쉬는 시간 자동 열림 — `질문 8/8` (제목 글꼴·[일어나기] 수정 전) |
| `09_accuse_selected_1280.png` | 지목 화면, 채원장 고름 (제목 글꼴·[일어나기]·버튼 묶음 수정 전) |
| `10_restart_confirm_1280.png` | 처음부터 다시 확인 창 |
| `11_remaining_B_1920.png`·`12_remaining_A_1920.png` | 남은 질문 표시 안 B·안 A (심박수 판 아래로 옮긴 뒤) |

## 문서 영향

S2·S3 보고서 끝 절과 지시서 6장을 확인해 적는다.

- `Docs/202_interrogation.md` 1장 — **`InterrogationGuide` 행 신규**: 심문실 안내판 6장(넘기기·쪽 표시·쪽 점), 처음 도착 때 한 번(페이드 끝난 뒤, 다시 하기 뒤 다시 한 번), [안내] 아이콘 → `Open(0)`, 열린 동안 `UIFocus`, ESC 는 `LateUpdate`, 씬에서는 루트 캔버스 `GuideUI`(정렬 30)에 붙고 `GuideRoot` 가 `Inter_Manager.escapeBlockingPanels` 에 있다
- `Docs/202_interrogation.md:21` `RoundBreakPanel` 행 — "L 키로 언제든" → **위 [기록] 아이콘(심문실 구역 캔버스 `InterrogationTopUI`, 정렬 25) — 심문실에서는 언제든, 심문 중에는 보기 전용**([지목하기]·[2라운드 시작]·[처음부터 다시] 숨김, 부제), 앉은 용의자 탭부터, 열린 동안 대화 입력창 포커스를 빼고 닫으면 돌려줌, 수첩이 열려 있으면 닫고 연다, 필드 목록에서 `openKey` 삭제, 새 필드(부제·막힘 안내·탭 초상화·쓴 질문·말풍선 셋·대화 머리글·지목 카드·색 스위치)
- `Docs/202_interrogation.md`(또는 그림 목록) — 그림 `Assets/Jeong/Image/UI/Icon_Record.png`·`Icon_Guide.png`(64×64 흰색, Sprite)
- `Docs/201_common.md` 클래스 표 — `InterrogationGuide`(Jeong) 한 줄. **`:71`** "…닫기·L 키가 모두 잠긴다" → "…닫기·[기록]이 모두 잠긴다"(진행 중 요청이면 [기록]이 닫지 않고 안내). 통합 씬 구성에 새 캔버스 둘(`InterragationRoom/InterrogationTopUI` 정렬 25, `GuideUI` 정렬 30)과 정렬 순서(대화창·선택 창 0 < 수첩 10 < 기록 화면 20 < 아이콘 25 < 안내판 30 < 엔딩 100)
- `Docs/100_game_design.md` 조작 표 — 기록·안내는 위 오른쪽 아이콘, L 키 없음
- `Docs/SUMMARY.md` — 심문실 UI(안내판·[기록]·[안내]·기록·지목 화면) 구현 상태
- `Docs/Planning/남은작업_2026-10-27.md` A-5 — 완료 표시
- **이번 통합에서 바뀐 사실(더함)**: 오른쪽 위 "남은 질문 · 남은 증거"(`SessionInfoText`)는 숨김(안 A — 질문 수는 머리줄·왼쪽 위만), 심문 화면 커서는 기본 커서(씬의 `CanvasMouseController.cursorTexture` 비움), 디버깅 버튼 `ResetTensionButton` 숨김, [돌려보내기]는 대화창 머리줄 — 202·201 의 심문 화면 구성 설명이 있으면 맞춘다

Jira 반영용: **UNITY-259** — 완료 전이는 브레인.
