# S2 구현 보고: 심문실 UI — 안내판 6장·기록 화면·지목 화면·위쪽 아이콘 (UNITY-259)

- 작성: `[S2]` 세션, 2026-10-15
- 입력: `Docs/Specs/Interrogation_Guide_Record.md` — 처음 origin/main `91da424`(PR #487, 이 브랜치의 분기점), 이어 브레인 지시로 **#488(4-1 기록 화면은 심문실에서 언제든 — 심문 중에는 보기 전용)·#490(안내판 문구 최종본)·#493(L 키 경로 없앰, 안내판 5·6장)·#494(안내판 문구 사용자 확정)** 을 반영했다(origin/main `c21ab5e` 의 명세 기준). 기준 그림 `Docs/Specs/images/Interrogation_UI_Mockup.html` 의 A·B·C(+ D)
- 브랜치: `feat/unity-259-interrogation-ui` (커밋 넷: 첫 구현 `fe19adc` + 재작업 `789feee`(#488·#490) + 재작업 2 `8299408`(#493·#494) + 재작업 3(S3 F2, 3-2))
- 바꾼 파일
  - `Assets/Jeong/Scripts/InterrogationGuide.cs` (신규) + Unity 가 만든 `InterrogationGuide.cs.meta`
  - `Assets/Jeong/Scripts/RoundBreakPanel.cs` (수정)
  - `Assets/Jeong/Image/UI/Icon_Record.png`·`Icon_Guide.png` (신규) + Unity 가 만든 `.png.meta` 둘·`Assets/Jeong/Image/UI.meta` — 가져오기 설정은 기본값 그대로(텍스트 편집 안 함, 명세 5장)
  - 이 보고서
- 씬·프리팹·`.meta` 텍스트·팀원 폴더·`Server/`: 바꾸지 않음. `ChatManager`·`ChatBubble`·`Inter_Manager`·`Inter_UI`: 바꾸지 않음(읽기만 — `ChatManager` 의 공개 필드 `inputField`·`currentSuspectId`, `Inter_Manager` 의 공개 속성만 쓴다)
- ⚠ 값·문구는 명세 제안값 그대로, 모두 인스펙터 값으로 뺐다

## 0. 재작업 (2026-10-15 브레인 지시 — 명세 #488·#490·#493·#494, 지시별 반영 여부는 3-1)

| 지시 | 반영 | 코드 위치 |
|---|---|---|
| 1. [기록] 버튼은 심문실 구역이면 언제든 연다(용의자가 앉아 있거나 드나드는 중에도). 막힘 안내는 구역 밖·요청 진행 중만 | 반영. 수첩이 열려 있으면 닫고 연다(3장 판단 4) | `RoundBreakPanel.cs:466~488` |
| 2. 용의자가 앉아 있는 동안(드나드는 중 포함)은 보기 전용 — [지목하기]·[2라운드 시작] 숨김, 부제 `심문 중에는 기록만 볼 수 있습니다` ⚠3 | 반영. [처음부터 다시]도 숨겼다(3장 판단 5). 앉고 일어나는 연출 중도 보기 전용(판단 4) | `:223`, `:613~651`, `:347` |
| 3. 열 때 앉아 있는 용의자가 있으면 그 탭부터, 그 탭 기록을 다시 받는다 | 반영(`ShowTab` 이 늘 새로 받는다) | `:431~434` |
| 4. 열 때 대화 입력창 포커스를 뺀다. 닫을 때 다시 줄지는 S2 판단 | 반영 — 열 때 빼고, 닫을 때 대화창이 보이면 돌려준다(판단 6). `ChatManager`·`Inter_UI` 는 바꾸지 않음 | `:425`, `:452`, `:491~530` |
| 5. L 키(#488 에서는 "조건 그대로" → **#493 에서 여닫는 경로를 없앤다**). 쉬는 시간 자동 열림은 그대로 | 반영 — `openKey` 필드·`Update` 의 L 키 블록·`CanOpenByKey`·`IsTypingInInputField` 를 지웠다. 필드째 지웠으므로 씬에 남은 `openKey: 108` 은 Unity 가 읽지 않는다(판단 18). 자동 열림(`CanAutoOpen`) 그대로 | `:70~71`(설명 주석), `:556~562` |
| 6. 열린 채 실시간 갱신은 필수 아님 | 했다 — 지금 탭 용의자의 답이 오면 조용히 다시 받아 맨 아래로(판단 7) | `:590~598`, `:853~855` |
| 안내판 문구(#488 5장 끝줄 → #490 최종본 → #493 5·6장 → **#494 사용자 확정**) | 명세 7장 확정본과 **글자 그대로** — 제목 6 + 줄 27(1장 4·2장 5·3장 4·4장 5·5장 5·6장 4). 스크립트로 양방향 대조: 명세 줄 중 코드에 없는 것 0, 코드 줄 중 명세에 없는 것 0. 5장 옛 끝줄 "대화 기록은 심문 중에도…" 는 없다. 툴팁·주석의 ⚠ 표시를 "2026-10-15 사용자 확정" 으로(마지막 장 `닫기` 글자만 ⚠) | `InterrogationGuide.cs:267~` |

## 1. 바꾼 것

### 1-1. `InterrogationGuide.cs` (신규, 명세 3장)

- 필드(명세 3장 그대로, `[SerializeField] private` + `[Tooltip]`): `root`, `pageLabel` + `pageLabelFormat = "심문 안내 · {0} / {1}"` ⚠, `titleText`·`bodyText`, `prevButton`·`nextButton`·`closeButton`, `nextLabel = "다음"`·`lastLabel = "닫기"` ⚠1, `dotsText`(선택) + `filledDot "●"`·`emptyDot "○"`, `Page[] pages`(기본값 = 명세 7장 최종본, #490), `showOnFirstEntry = true`, `closeKey = Escape`
- `Page { string title; [TextArea] string body; }` — 본문은 줄마다 `· ` 를 붙인 여러 줄(기준 그림 C 모양)
- 공개: `Open(int page = 0)`, `Close()`, `IsOpen`
- 버튼 OnClick 은 `Awake` 에서 코드가 붙인다(이전·다음·닫기). 인스펙터 OnClick 은 [안내] 아이콘 → `Open` 하나뿐
- 처음 도착 때 한 번: `GameFlowManager.Instance.OnZoneChanged` 구독, 다음 구역이 `Interrogation` 이면 연다. 구독할 때 이미 `Interrogation` 이면 같은 처리. 페이드 중이면 다 밝아진 뒤에 연다. "띄운 적"(`shownOnce`)은 인스턴스 값
- 열린 동안 `UIFocus.Acquire(this)`, 닫거나 꺼지면 `Release(this)`. ESC 는 `LateUpdate` 에서 닫는다(3장 판단 2)
- 찾는 것은 `GameFlowManager.Instance`·`ScreenFader.Instance` 뿐(`Find*` 없음)

### 1-2. `RoundBreakPanel.cs` (명세 4장)

- **4-1** `public void ToggleFromButton()` 신규 — **심문실 구역이면 언제든 연다**(용의자가 앉아 있거나 드나드는 중에도). 진행 중 요청이 있으면 닫지 않는다. 그래도 못 여닫는 경우만 짧은 안내 — 선택 필드 `blockedNoticeText` + `blockedNoticeSeconds = 2f`, 문구 둘(구역 밖·요청 진행 중, ⚠3). 필드가 비면 `Debug.Log` 한 줄
  - **보기 전용**(`IsViewOnly` = `Inter_Manager` 가 심문 중인데 좌석 대기가 아님): [지목하기]·[2라운드 시작]·[처음부터 다시] 숨김, 부제 `viewOnlySubtitle = "심문 중에는 기록만 볼 수 있습니다"` ⚠3. 열린 동안 보기 전용이 풀리면(용의자가 나감) 다시 그린다
  - 열 때: 앉아 있는 용의자 탭부터(`ChatManager.currentSuspectId`), 입력창에 남은 키보드 포커스를 뺀다. 닫을 때: 아래에 대화창이 보이면 입력창에 포커스를 돌려준다
  - 지금 탭 용의자의 답이 오면 열린 채로 그 탭을 조용히 다시 받는다(맨 아래로)
  - **L 키로 여닫는 경로는 없앴다**(#493 — `openKey` 필드째 삭제). 기록 화면은 [기록] 아이콘과 쉬는 시간·종료 자동 열림(그대로)으로만 열린다
- **4-2** 상시 표시 쉬는 시간·종료 문구를 인스펙터 값 `hudBreakText`·`hudFinalText` 로(⚠2). 그 밖의 줄은 그대로
- **4-3** 종료 제목 → 인스펙터 값 `finalTitle = "심문 종료 — 범인을 지목하세요"`(⚠2). 선택 필드 `subtitleText` + 문구 넷(쉬는 시간·종료·그 밖 ⚠2, 보기 전용 ⚠3). 다른 제목은 그대로
- **4-4** 선택 필드 `suspectPortraits`(5)·`suspectCountTexts`(5)·`questionCountFormat = "질문 {0}/{1}"`(⚠2), 행 색 `applyRowColors`(기본 꺼짐, 3장 판단 9)·`selectedRowColor`·`normalRowColor`
- **4-5** 선택 필드 `logContent`·`playerBubblePrefab`·`suspectBubblePrefab`·`systemBubblePrefab`. 셋(`logContent`·플레이어·용의자)이 다 연결되면 말풍선, 하나라도 비면 지금 `logText` 경로 그대로. 대화 머리글 선택 필드 `logHeaderText` + `logHeaderFormat = "{0}{1}의 대화"`(기준 그림 B 의 "한미녀와의 대화", 3장 판단 11)
- **4-6** 선택 필드 `accusePortraits`(5)·`accuseNameTexts`(5), 고른 카드 강조 `applyAccuseColors`(기본 꺼짐)·`accuseSelectedColor #C8893A`·`accuseNormalColor #2E5877`
- **4-7** 서버 호출·규칙·국과수 목록·자동 열림·`useExternalAccuseUI` 경로: 바꾸지 않음

### 1-3. 아이콘 그림 (명세 5장)

- `Icon_Record.png`(수첩: 책 테두리 + 책등 + 글줄 둘), `Icon_Guide.png`(동그라미 안 물음표) — 64 × 64, 흰색 + 투명, 가장자리 안티앨리어싱. 물음표까지 그렸다(통합이 TMP `?` 를 얹을 필요 없음). 만든 방법은 5장

## 2. 명세 → 시나리오와 코드 위치

줄 번호는 이 브랜치(재작업 커밋) 기준.

### 2-1. `InterrogationGuide` (명세 3장) — `InterrogationGuide.cs`

| # | 때 | 동작 | 코드 위치 |
|---|---|---|---|
| 1 | 씬 시작·처음 켜짐 | 버튼 연결, `root` 를 끈다. `root` 가 자기 자신이면 경고(닫힌 동안 도착 처리가 돌지 않음) | `:69~85` |
| 2 | 켜짐(`OnEnable`) | 관리자가 있으면 `OnZoneChanged` 구독. 이미 `Interrogation` 이면 처음 도착 처리 | `:87~90`, `:206~217` |
| 3 | 현장 → 심문실 도착(`OnZoneChanged(_, Interrogation)`) | 아직 띄운 적이 없으면 연다(`showOnFirstEntry` 켜짐일 때) | `:225~231`, `:238~243` |
| 4 | 도착이 페이드의 검은 순간(문·방 시간 끝) | `ScreenFader.Instance.IsFading` 이 내릴 때까지 기다렸다가 연다 — `Update` 에서 다시 확인 | `:107~111`, `:246~261` |
| 5 | 두 번째 도착(같은 씬) | 열지 않는다(`shownOnce`) | `:240` |
| 6 | 다시 하기(`GameRestart` → `SceneManager.LoadScene`) | 새 인스턴스라 `shownOnce = false` → 처음 도착 때 다시 한 번 | `:58~59` (필드), `:139` |
| 7 | 관리자 없는 씬(팀원 연습 씬) | 구독하지 않고 스스로 열지 않는다. `Update` 에서 늦게 깨어난 관리자만 다시 찾는다. [안내]로 연 것은 열린다 | `:107~110`, `:206~209`, `:248~252` |
| 8 | 관리자는 있으나 구역 설정이 비어 `Current == None` | 열지 않는다(다음 구역이 `Interrogation` 일 때만) | `:216`, `:227`, `:249` |
| 9 | 페이드를 기다리는 동안 심문실을 떠남 | 기다림을 버린다 | `:234`, `:249~253` |
| 10 | `Open(page)` | `root` 켜기, `UIFocus.Acquire`, 그 쪽 그리기. `root`·`pages` 가 비면 경고만 | `:126~144` |
| 11 | 쪽 그리기 | 제목·본문, `심문 안내 · n / 6`, `●●○○○○`(지금 쪽까지 채움), 첫 장 `이전` 안 눌림, 마지막 장 `다음` 글자 → `닫기` | `:165~176` |
| 12 | 이전·다음 | 앞뒤 쪽. 마지막 장의 다음 = 닫기 | `:153~163` |
| 13 | 닫기 버튼·`Close()` | `root` 끄기, `UIFocus.Release` | `:147~151` |
| 14 | ESC | `LateUpdate` 에서 닫는다(3장 판단 2) | `:116~119` |
| 15 | 심문실을 떠남(다른 구역으로) | 열려 있으면 닫는다(조작 차단은 `RequestZone` 이 이미 모두 풀었다) | `:233~235` |
| 16 | 꺼짐·파괴 | 기다림 취소, 구독 해제, `root` 끄기, `UIFocus.Release` | `:92~105` |
| 17 | 서식 오류(인스펙터 오타) | 예외 대신 `n / 6` | `:183~193` |
| 18 | 기본 문구 | 명세 7장 최종본(#490) 6장 — 1장 4줄, 5장 마지막 두 줄(#488) | `:267~` |
| 19 | 다른 컴포넌트·씬 탐색 | 없음(`Find*` 없음). 보는 것은 관리자·페이드 정적 인스턴스뿐 | 파일 전체 |

### 2-2. `RoundBreakPanel` (명세 4장) — `RoundBreakPanel.cs`

| # | 명세 | 때 | 동작 | 코드 위치 |
|---|---|---|---|---|
| 1 | 4-1 | [기록] 아이콘(`ToggleFromButton`), 열려 있음 | 진행 중 요청(지목·2라운드 시작·초기화)이 없으면 닫는다. 있으면 `요청을 처리하는 중입니다…` 안내 | `:466~477` |
| 2 | 4-1 | 아이콘, 닫혀 있음, 심문실 구역 | **연다 — 용의자가 앉아 있거나 드나드는 중에도**. 수첩이 열려 있으면 닫고 연다 | `:485~487` |
| 3 | 4-1 | 아이콘, 심문실 밖 | `심문실에서만 열 수 있습니다` 안내 | `:479~483` |
| 4 | 4-1 | 안내 표시·숨김 | `blockedNoticeSeconds` 동안. 비어 있으면 로그. 시간이 지남 / 화면이 열림 / 꺼짐 때 숨김(`Time.unscaledTime`) | `:532~554`, `:362`, `:424`, `:320` |
| 5 | 4-1 | 보기 전용 판정 | `Inter_Manager.IsInterrogating && !IsSeatWaiting` — 용의자가 앉아 있음·드나드는 중·앉고 일어나는 연출 중. 자동 열림은 이때 열지 않으므로 이 상태의 화면은 아이콘으로 연 것뿐 | `:223` |
| 6 | 4-1 | 보기 전용으로 그림 | [지목하기]·[2라운드 시작] 숨김, [처음부터 다시] 숨김(이 스크립트가 숨긴 것만 나중에 다시 보임), 부제 `viewOnlySubtitle` 이 다른 부제보다 먼저 | `:613~651` |
| 7 | 4-1 | 열린 동안 보기 전용이 풀림(용의자가 나감 — 자동 돌려보내기 포함) | 다시 그려 버튼·부제가 돌아온다. 쉬는 시간이면 `Inter_Manager.EnterSeatWaiting` 의 `Open()` 은 이미 열려 있어 그냥 돌아간다 | `:347` |
| 8 | 4-1 | 열 때 앉아 있는 용의자가 있음 | 그 용의자(`ChatManager.currentSuspectId`) 탭부터, 그 탭 기록을 새로 받는다. 없으면 지금처럼 마지막 심문 용의자 → 첫 탭 | `:431~434`, `:828` |
| 9 | 4-1 | 열 때 키보드 포커스 | 선택된 오브젝트가 입력칸(`TMP_InputField`/`InputField`)이면 선택을 비운다 | `:425`, `:491~502` |
| 10 | 4-1 | 닫을 때 | 아래에 대화창이 보이면(용의자가 앉아 있음) 대화 입력창을 다시 선택·활성. 잠긴 입력창(`interactable` 꺼짐)·숨은 대화창이면 건드리지 않음 | `:452`, `:521~530` |
| 11 | 4-1 | 열린 채 지금 탭 용의자의 답이 옴 | 그 탭을 조용히 다시 받아(불러오는 중 문구 없음) 맨 아래로. 실패하면 보이던 기록을 그대로 둔다(첫 조회를 밀어내 아직 "불러오는 중" 이면 실패 문구) | `:590~598`, `:853~855`, `:861`, `:870` |
| 12 | 4-1 | L 키 | **없음**(#493) — `openKey` 필드·L 키 블록·`CanOpenByKey`·`IsTypingInInputField` 삭제. 씬의 `openKey: 108` 은 받을 필드가 없어 무시된다 | `:70~71` |
| 13 | 4-2 | 상시 표시 쉬는 시간·종료 | `hudBreakText`·`hudFinalText`. 심문 중·좌석 대기 줄은 그대로 | `:783~790` |
| 14 | 4-3 | 제목 종료 | `finalTitle`. 나머지 제목 그대로 | `:605~611` |
| 15 | 4-3 | 부제(`subtitleText` 있음) | 보기 전용 → 쉬는 시간 → 종료 → 그 밖 순서 | `:617~624` |
| 16 | 4-4 | 탭 초상화 | `Resources.Load<Sprite>("SuspectPortraits/" + id)`, 용의자별 한 번(없는 것도 캐시). 없으면 그 `Image` 숨김 | `:1039~1040`, `:1089~1107` |
| 17 | 4-4 | 쓴 질문 | `라운드당 질문 − 이번 라운드 남은 질문`(`RoundState.QuestionsLeft(id)`·`QuestionsPerRound`). 모르면(-1) 칸 숨김. 화면이 열린 동안 `RoundState.OnChanged` 마다 다시 | `:1042~1048`, `:574~577` |
| 18 | 4-4 | 고른 탭 색 | `applyRowColors` 가 켜져 있으면 고른 탭 `selectedRowColor`, 나머지 `normalRowColor`(탭 버튼 `image`) | `:1054~1062`, `:822` |
| 19 | 4-4 | 이름 | `NameOf` 그대로(`suspectNames` → 탭 글자 → id). 탭 안에 쓴 질문 칸이 있으면 그것은 이름에서 건너뛴다 | `:1147~1171` |
| 20 | 4-5 | 말풍선 셋 연결, 탭 누름 | 비우고 "기록을 불러오는 중입니다..." 한 줄 → 응답 오면 다시 그림 → 맨 위로 | `:826`, `:857~863`, `:1007~1012` |
| 21 | 4-5 | 말풍선 그리기 | 라운드가 바뀌는 곳에 `— 1라운드 —`(시스템 말풍선, 없으면 용의자 말풍선 초상화 없이), 플레이어 줄 = 플레이어 말풍선, 용의자 줄 = 용의자 말풍선 + 그 용의자 초상화(`ChatBubble.Set`) | `:934~954`, `:973~992` |
| 22 | 4-5 | 플레이어 증거 줄 | `[증거 제시: 이름]` + 다음 줄 `"질문"` — 대화창에서 보낸 모양 그대로 | `:957~964` |
| 23 | 4-5 | 기록 없음 / 실패 | `아직 나눈 대화가 없습니다.` / 실패 문구 한 줄 | `:953`, `:860` |
| 24 | 4-5 | 프리팹 루트에 `ChatBubble` 없음 | 첫 글자칸에(대화창 `CreateMessage` 와 같은 폴백) | `:986~990` |
| 25 | 4-5 | 지우기 | 이 스크립트가 만든 말풍선만(`logContent` 의 다른 자식은 그대로), 끈 뒤 `Destroy` | `:995~1004` |
| 26 | 4-5 | 말풍선 모드에서 `logText` | 씬에 남은 글이 보이지 않게 `Awake` 에서 숨긴다(`logContent` 를 품은 오브젝트면 그대로) | `:298~299` |
| 27 | 4-5 | 대화 머리글(`logHeaderText` 있음) | 탭마다 `한미녀와의 대화`(받침이면 `과`) | `:823`, `:1015~1027` |
| 28 | 4-6 | 지목 화면 열기 | 카드 초상화(없으면 숨김)·이름(`NameOf`) 채움, 강조 초기화 | `:1229`, `:1065~1076` |
| 29 | 4-6 | 용의자 고름 | `applyAccuseColors` 가 켜져 있으면 고른 카드 `accuseSelectedColor`, 나머지 `accuseNormalColor`. 확인 문구·결과·엔딩 그대로 | `:1242`, `:1078~1086` |
| 30 | 4-7 | 서버 호출·규칙·국과수·자동 열림·외부 지목 UI | diff 없음 | diff 전체 |
| 31 | 4-1 (S3 F2) | 열린 동안 대화 입력창이 다시 선택·활성됨(입장 중에 열고 착석) | 대화 입력창만 `DeactivateInputField` + 선택 비움. `Update`·`LateUpdate` 둘 다에서 확인(3-2) | `:349`, `:366~372`, `:503~518` |

### 2-3. 새 필드가 비어 있는 지금 씬 = main 과 같은가 (폴백, main `91da424` 와 줄 단위 대조)

지금 `Main_Scene` 의 `RoundBreakPanel` 에는 새 필드가 없으므로 배열 필드는 초기값(null 다섯 개), 불 필드는 `false`, 참조는 null 이다. `suspectNames` 는 씬에서 빈 문자열 다섯 개다(탭 글자를 이름으로 쓴다). 지금 씬에는 [기록] 아이콘이 없어 `ToggleFromButton` 을 부르는 곳이 없고, L 키도 없앴다(#493) — 열리는 길은 자동 열림(쉬는 시간·종료, 좌석 대기 포함)뿐이고, 자동 열림은 보기 전용 조건에서 열지 않으므로 **열린 화면은 늘 `IsViewOnly == false`** 다(일어나기는 `EndInterrogationRoutine` 첫 줄에서 같은 프레임에 화면을 닫는다, `Inter_Manager.cs:645`).

| 자리 | main | 이 브랜치(새 필드 빈 상태) | 같은가 |
|---|---|---|---|
| `Awake` 끝 | — | `blockedNoticeText` null → 건너뜀, `UseBubbles` 거짓 → 건너뜀 | 같다 |
| `OnDisable` | — | `HideBlockedNotice()` → 값만 -1, 글자칸 null | 같다 |
| L 키(main `:253~263`) | 열림 → 진행 중 요청 없으면 닫기 / 닫힘 → `CanOpenByKey` 면 열기 | 없음(필드·블록 삭제) | **명세 4-1 의 의도된 변경(#493)** — 통합이 아이콘을 붙이기 전까지 지금 씬에서는 1라운드 중에 기록 화면을 열 길이 없다(쉬는 시간·종료 자동 열림은 그대로) |
| `Update` 보기 전용 확인(`:347`) | — | 열린 화면은 늘 보기 전용 아님 = `shownViewOnly`(거짓) → 다시 그리지 않음 | 같다 |
| `Update`·`LateUpdate` 의 `KeepChatInputReleased`(재작업 3) | — | 열린 화면은 대화창이 꺼진 뒤(자동 열림)라 대화 입력창이 선택·포커스되지 않는다 → 첫 줄 검사에서 돌아감 | 같다 |
| `Update` 끝 | `UpdateHud()` | `UpdateBlockedNotice()`(값 -1 → 아무것도 안 함) + `UpdateHud()` | 같다 |
| `Open` | — | `HideBlockedNotice()` 무동작. `ReleaseInputFocus()` — 자동 열림은 대화창이 닫힌 뒤라 입력칸이 선택돼 있지 않다 → 무동작. 탭: 보기 전용 거짓 → main 과 같은 `IndexOf(lastInterrogatedId)` | 같다 |
| `Close` | — | `RestoreChatInputFocus()` — 용의자가 없으면(좌석 대기·서 있음) 바로 돌아간다 | 같다 |
| 제목(main `:417~423`) | 종료 `심문 종료` | 종료 `finalTitle`(`심문 종료 — 범인을 지목하세요`) | **명세 4-3 의 의도된 변경** |
| 부제·탭 초상화·쓴 질문·행 색 | — | `subtitleText` null, 배열 원소 null, `applyRowColors` 거짓 → 모두 건너뜀 | 같다 |
| [2라운드 시작]·[지목하기]·[처음부터 다시](main `:425~433`) | 단계로만 보임 | `&& !viewOnly`(거짓 → 참) — 같은 값. [처음부터 다시]는 이 스크립트가 숨긴 적이 없으면(`restartHiddenForViewOnly` 거짓) 활성 상태를 건드리지 않는다 | 같다 |
| 상시 표시(main `:564~573`) | `쉬는 시간 · L 기록`·`심문 종료 · L 지목` | `hudBreakText`·`hudFinalText` | **명세 4-2 의 의도된 변경** |
| `HandleChatResponse` | `lastInterrogatedId` 만 | + 열린 채 지금 탭의 답이 오면 조용히 다시 받기. 열린 화면은 좌석 대기·서 있음이라 답이 올 일이 없다(돌려보내기는 답을 기다린 뒤 한다, `Inter_Manager.cs:447~452`) | 같다(사실상 실행 안 됨) |
| `ShowTab`(main `:596~608`) | `logText.text = 불러오는 중` → 요청 | `ApplyRowColors`(꺼짐)·`SetLogHeader`(null) 무동작, `historyDrawn` 값만, `UseBubbles` 거짓 → `logText` 줄 그대로 | 같다 |
| 응답 처리(main `:631~637`) | `logText` 에 `FormatHistory`, 맨 위로 | `scrollToEnd` 기본 거짓 → 조용한 재조회 분기 건너뜀, `UseBubbles` 거짓 → main 과 같은 줄, 스크롤 `1f` | 같다 |
| `FormatHistory` 머리글(main `:656`) | `turn.round > 0 ? $"— {turn.round}라운드 —" : "— 이전 기록 —"` | 같은 식을 `RoundDivider` 로 뺐다(`:924~927`) | 같다(같은 문자열) |
| `NameOf`(main `:714~718`) | 탭 버튼 `GetComponentInChildren<TMP_Text>(true)` | `TabNameLabel` — 쓴 질문 칸이 null 이면 같은 호출(`:1163~1164`) | 같다 |
| 지목 화면 열기·고름(main `:775~792`) | — | `RefreshAccuseCards`·`ApplyAccuseColors` — 배열 원소 null, `applyAccuseColors` 거짓 → 무동작 | 같다 |

→ 기록 화면 동작(탭·기록 글·지목·다시 하기·국과수·자동 열림)은 main 과 같다. 바뀌는 것은 명세가 정한 것 셋 — 문구 둘(상시 표시 쉬는 시간·종료, 종료 제목)과 L 키 없앰(#493)이다. 상시 표시가 "위 [기록]" 을 가리키므로 통합이 아이콘을 붙이기 전까지는 버튼 없는 문구가 보인다(통합 전 잠깐).

## 3. 판단한 것

1. **조작 막기 = `UIFocus.Acquire(this)`/`Release(this)`.** 기록 화면(`RoundBreakPanel`)·수첩(`NotebookToggle`)·감정서(`ForensicsReportPanel`)와 같은 방식이다. `PlayerController.IsBlocked` 가 `UIFocus.IsAnyOpen` 을 보고 이동·시점·커서를 막고, `Inter_Trigger` 가 `UIFocus.IsAnyOpen` 이면 E 를 무시한다. 구역 전환 `RequestZone` 이 `UIFocus.ReleaseAll()` 을 먼저 부른 뒤 `OnZoneChanged` 를 발행하므로, 도착 때 안내판이 쥔 차단은 지워지지 않는다
2. **ESC = 안내판이 맨 위이므로 안내판이 닫힌다. 단 `LateUpdate` 에서.** 심문 중(용의자가 앉아 있음) [안내]를 열고 ESC 를 누르면 `Inter_Manager.Update` 도 같은 프레임에 ESC 를 돌려보내기로 쓴다. `Inter_Manager` 는 `escapeBlockingPanels` 중 켜진 것이 있으면 ESC 를 무시하므로, **통합이 안내판 `root` 를 `Inter_Manager.escapeBlockingPanels` 에 넣고**(4장), 안내판은 모든 `Update` 가 끝난 `LateUpdate` 에서 닫는다 — `Update` 에서 닫으면 실행 순서에 따라 `Inter_Manager` 가 안내판이 이미 닫힌 것으로 볼 수 있다. `Inter_Manager` 는 바꾸지 않았다
   - 알려진 겹침(바꾸지 않음): 감정서(`ForensicsReportPanel`)가 안내판 아래 열려 있으면 ESC 한 번에 둘 다 닫힌다(감정서도 ESC 를 `Update` 에서 받는다). 안내판이 열린 동안 Tab(수첩)·L(기록)은 막지 않는다 — 명세 3장 "막을 필요 없음" 의 반대 방향이고, 위에 겹쳐 열릴 뿐 해가 없다
3. **쓴 질문 수 출처 = `RoundState`(이미 있는 것).** `RoundState.QuestionsLeft(suspectId)` 는 `GET /api/round` 의 `suspects[].questions_left`(서버 `summarizeRound`, `Server/index.js:60~83` — 그 용의자의 **이번 라운드** 남은 질문)이고 채팅 응답마다 `ApplyChatResponse` 로 갱신된다. 라운드당 질문은 같은 응답의 `questions_per_round`(`RoundState.QuestionsPerRound`, 기본 8). 쓴 수 = 라운드당 − 남은. 쉬는 시간·종료에는 다섯 명 모두 남은 0 이라 `질문 8/8`(기준 그림 B 와 같다), 2라운드가 시작되면 서버가 다시 채워 `질문 0/8` 부터. 새 서버 호출은 없다. 모르면(-1, 첫 조회 전) 칸을 숨긴다
4. **[기록] 버튼 = 심문실이면 언제든(#488). 막힘 안내는 둘만**(⚠3, 인스펙터 값): 심문실 밖 `심문실에서만 열 수 있습니다`, 요청 진행 중에 닫으려 할 때 `요청을 처리하는 중입니다. 잠시 뒤에 다시 눌러 주세요`. 첫 구현의 상황별 넷(용의자 있음·연출 중·수첩·구역)은 지웠다
   - **수첩이 열려 있으면 수첩을 닫고 연다**(`NotebookToggle.Close()` — 공개 API, 닫힘 소리·메모 저장은 수첩의 평소 닫기와 같다). 조작 차단을 쥔 화면 둘이 겹치지 않게. "언제든" 을 지키면서 막힘 안내를 쓰지 않는 쪽이다
   - **보기 전용 범위 = `Inter_Manager.IsInterrogating && !IsSeatWaiting`.** 지시는 "용의자가 앉아 있는 동안(또는 드나드는 중)" 이고, 여기에 **용의자 없이 앉거나 일어나는 연출 중**도 넣었다 — 그 사이 [지목하기]로 엔딩 구역이 켜지면 착석 코루틴 중간에 심문실이 꺼진다. 이 조건은 옛 L 키가 열지 않던 조건(지운 `CanOpenByKey` 의 `Inter_Manager` 줄)과 같고, 자동 열림(`CanAutoOpen`)이 열지 않는 조건과도 같다 — 그래서 보기 전용 화면은 아이콘으로 연 것뿐이다. 브레인이 받아들였다(2026-10-15)
   - 지목은 지금처럼 용의자를 돌려보낸 뒤 — 돌려보내면 보기 전용이 풀려 열린 채로 버튼이 돌아온다(2-2 #7)
5. **보기 전용일 때 [처음부터 다시]도 숨겼다.** `GameRestart` 는 진행 중인 채팅 요청을 기다리지 않고 `/api/reset-tension` 을 보낸 뒤 씬을 다시 부른다(`GameRestart.cs:82~106`). 질문을 보내 답을 기다리는 중에 초기화하면 늦게 끝난 `/api/chat` 이 초기화된 서버 상태(질문 수·긴장도·잠금)를 다시 쓸 수 있다. 첫 구현까지는 심문 중에 기록 화면이 열리지 않아 없던 길이라, 새로 생기는 길을 막는 쪽을 골랐다. 숨긴 것은 이 스크립트가 기억했다가 보기 전용이 풀리면 다시 보인다(씬에서 꺼 둔 버튼은 건드리지 않는다). 부제 `심문 중에는 기록만 볼 수 있습니다` 와도 맞는다
6. **입력창 포커스: 열 때 빼고, 닫을 때 돌려준다.** 열 때는 선택된 오브젝트가 입력칸일 때만 `EventSystem.SetSelectedGameObject(null)`(다른 선택은 건드리지 않는다 — 버튼 Navigation 이 None 이면 아이콘을 눌러도 입력창 선택이 남아 타이핑이 그리로 간다). 닫을 때는 아래에 대화창이 보이면(`Inter_Manager.IsSuspectPresent`) `ChatManager.inputField`(공개 필드)를 `Select()` + `ActivateInputField()` — 바로 이어서 물을 수 있게. 입력이 잠겨 있으면(`Inter_UI.SetInputLocked` 가 `interactable` 을 끈다, `Inter_UI.cs:195`) 건드리지 않는다. `ChatManager`·`Inter_UI` 는 바꾸지 않았다
7. **열린 채 갱신을 했다(지시 6, 선택).** `ChatManager.OnResponseReceived`(이미 구독 중)에서 지금 탭 용의자의 답이면 그 탭을 다시 받는다. 탭을 바꿀 때와 달리 "불러오는 중" 문구 없이, 그린 뒤 **맨 아래로**(새 답이 보이게). 다시 받다가 실패하면 보이던 기록을 그대로 둔다 — 단 화면을 연 직후 첫 조회가 끝나기 전에 답이 와서 첫 조회를 밀어낸 경우(`historyDrawn` 거짓)는 실패 문구를 보인다("불러오는 중" 에 멈추지 않게). 증거 거절 응답(`evidenceRejected`)은 기록이 늘지 않아 다시 받지 않는다
8. **Inter_Manager 와 부딪히지 않는 것을 확인했다(바꾸지 않음).** 용의자가 앉아 있을 때 `NotifyBreakPanelOpened/Closed` 는 `IsSeatWaiting` 거짓이라 아무것도 안 한다(`Inter_Manager.cs:573~591`) — 닫으면 대화가 그대로 이어진다. 기록 화면이 열려 있으면 ESC 돌려보내기가 막힌다(`:277`). 열린 동안 8번째 답으로 자동 돌려보내기가 오면 `EnterSeatWaiting` 이 선택 창을 숨기고(`:558~562`) 쉬는 시간이면 `Open()` 이 이미 열려 있어 그냥 돌아간다 — 닫으면 `NotifyBreakPanelClosed` 가 선택 창을 연다
9. **행 색·지목 강조는 켜는 스위치(`applyRowColors`·`applyAccuseColors`, 기본 꺼짐)를 더했다.** `Color` 필드는 "비어 있음" 이 없어서, 스위치 없이 색을 칠하면 지금 씬의 탭 버튼·지목 버튼 색이 바로 바뀐다(연결 전 씬 보호 원칙에 어긋남). 통합이 꾸밀 때 켠다. 지목 강조는 기준 그림 D(고른 카드 테두리 `#C8893A`, 나머지 `#2E5877`)에 맞춰 따로 두 색을 두었다 — `selectedRowColor` 재사용보다 그림에 가깝다
10. **고른 탭이 눌리지 않는 것(`interactable = false`)은 그대로 두었다**(지금 동작). 그래서 Button 의 Color Tint 가 고른 탭을 흐리게 칠한다 — 통합이 탭 버튼의 **Disabled Color 를 흰색(1,1,1,1)** 으로 두면 `selectedRowColor` 가 그대로 보인다(4장)
11. **대화 머리글(`logHeaderText`)을 선택 필드로 더했다.** 기준 그림 B 가운데 위의 "한미녀와의 대화" 는 탭마다 바뀌어 씬만으로는 못 만든다. 이름 끝 글자 받침에 따라 `와`/`과`(채원장 → 채원장과). 비워 두면 아무것도 안 한다
12. **증거 줄 말풍선 = 대화창에서 보낸 모양 그대로**(`[증거 제시: 이름]` 줄바꿈 `"질문"` — `ChatManager.OnClickSend` 의 `displayMessage`). 명세 4-5 가 적은 `[증거 제시: 이름]` + 질문과 같고, 심문 때 본 말풍선과 같아 보인다. 텍스트 폴백의 `나: [증거] 이름` 은 그대로다
13. **말풍선 모드에서는 `logText` 를 `Awake` 에서 숨긴다.** 씬에 남은 "기록 본문" 글이 말풍선 위에 겹쳐 보이지 않게. `logContent` 가 `logText` 아래에 있으면(같은 오브젝트 포함) 숨기지 않는다
14. **시스템 말풍선이 없으면 용의자 말풍선을 초상화 없이 쓴다** — 대화창 `ShowSystemNotice` 의 폴백(`systemMessagePrefab` 없으면 `aiMessagePrefab`)과 같다. 불러오는 중·기록 없음·실패 안내 한 줄도 이 말풍선이다
15. **이름에서 쓴 질문 칸을 건너뛴다.** 씬의 `suspectNames` 가 비어 있어 이름은 탭 버튼의 첫 글자칸에서 온다. 탭에 `질문 8/8` 칸을 넣으면 그 칸이 첫 글자칸이 될 수 있어(`HUD`·지목 확인 문구에 "질문 8/8을(를) 진범으로…" 가 뜨는 사고) `suspectCountTexts[i]` 는 건너뛴다. 그래도 통합이 `suspectNames` 를 채우는 것을 권한다(4장)
16. **아이콘은 선 그림을 부호 거리로 그렸다**(5장). 24 단위 격자(Tabler 아이콘과 같은 비율), 선 굵기 2 단위 = 5.3 px, 둥근 끝. 물음표(원호 갈고리 + 짧은 기둥 + 점)까지 그렸다
17. **글리프 확인.** 씬 글꼴 `Assets/Jeong/Font/PRETENDARD-BLACK SDF.asset`(정적 아틀라스, 11,712자)에 `· — ● ○ → › ?` 가 모두 있다(`m_Unicode` 183·8212·9679·9675·8594·8250·63). 안내판 문구·쪽 점을 그대로 쓸 수 있다
18. **L 키는 필드째 지웠다**(#493 — `KeyCode.None` 으로 막는 대신). `openKey` 를 남겨 두면 씬에 직렬화된 `openKey: 108`(L)이 그대로 읽혀 다시 살아난다. 필드를 지우면 Unity 는 씬의 그 값을 받을 곳이 없어 버린다(오류·경고 없음) — 씬을 고치지 않아도 L 이 동작하지 않는다. L 키만 쓰던 `CanOpenByKey`·`IsTypingInInputField` 도 함께 지웠다(남겨 두면 아무도 안 부르는 코드). 상시 표시 문구(4-2)·안내판 문구에는 원래 L 이 없다(`grep` 확인 — `L` 이 남은 곳은 "없앴다" 를 설명하는 주석 둘뿐)

### 3-1. 브레인 지시별 반영 여부 (2026-10-15, 받은 순서)

| 지시(명세 PR) | 내용 | 반영 |
|---|---|---|
| 1차 메시지 → #488 | [기록] 버튼은 심문실이면 언제든·심문 중 보기 전용·앉은 용의자 탭부터·열 때 입력창 포커스 빼기·L 키 조건 그대로·열린 채 갱신(선택) | **반영**(L 키 항목은 아래 #493 으로 바뀜). S2 판단 셋(보기 전용에 착석 연출 포함, [처음부터 다시]도 숨김, 수첩 닫고 열기)은 브레인이 받아들였다 |
| 2차 메시지 → #488 덧붙임 | 안내판 5장 끝줄을 두 줄로 | 반영했다가 #493·#494 에서 다시 바뀌어 **확정본으로 대체** |
| 3차 메시지 → #490 | 안내판 6장 문구 최종본 | 반영했다가 #493·#494 에서 5·6장이 바뀌어 **확정본으로 대체** |
| 4차 메시지 → #493 | L 키로 여닫는 경로 없앰(씬의 L=108 이 남아도 동작 안 하게), 5·6장 문구 | **반영** — 판단 18, 2-2 #12 |
| 5차 메시지 → #494 | 안내판 문구 사용자 확정(5장 두 줄 더) | **반영** — 7장과 글자 그대로, 양방향 대조(0장) |
| 브레인 회신 | 기록 화면 ESC 로 닫기는 새 브레인이 정한다 | 지금은 그대로(7장 열린 것). 새 브레인 결정: **지금대로**(X·[기록]으로만), `Inter_Manager.cs:580` 주석 그대로 |
| 새 브레인 → S3 F2 (VERIFIED 뒤 작은 재작업) | 열린 동안 대화 입력창이 다시 선택되면 뺀다 — `RoundBreakPanel.cs` 안에서, 대화 입력창으로만 한정 | **반영** — 3-2 |
| 새 브레인 → S3 F1 | 안내판 4장 `"증거: 이름"` 따옴표 — 명세 백틱은 마크다운 표기 | **코드대로 둔다**(브레인 결정, 고치지 않음) |

### 3-2. 재작업 3 — S3 F2 (2026-10-15, VERIFIED 뒤 작은 재작업 · 작업 상태 그대로)

- **문제**(S3 `Docs/Reviews/2026-10-15_S3_InterrogationUI.md` 3장 F2): 용의자가 **들어오는 중**에 [기록]을 열면(보기 전용) 착석 순간 `Inter_Manager.CheckAndOpenInterrogationUI` → `Inter_UI.SetupInterrogationUI`(`Inter_UI.cs:119~122`)·`SetInputLocked(false)`(`:200~203`)가 `ActivateInputField()` 를 부르고, TMP 입력창이 다음 `LateUpdate` 에서 스스로 선택·포커스를 잡는다. 기록 화면이 열린 채 타이핑·Enter(한지호 `InputFieldEnterSubmit` 의 `onSubmit` → [보내기])가 뒤의 대화창으로 나간다. 열 때 빼는 것(`ReleaseInputFocus`)만으로는 열린 **뒤** 다시 잡는 것을 못 막았다
- **고침**(`RoundBreakPanel.cs` 만): `KeepChatInputReleased()`(`:503~518`) — 대화 입력창(`chatManager.inputField`, 공개 필드)이 선택돼 있거나 포커스가 있으면 `DeactivateInputField()` 하고, 선택돼 있으면 `EventSystem.SetSelectedGameObject(null)`. 열린 동안 `Update`(`:349`)와 **`LateUpdate`(`:366~372`, 새로 둠)** 에서 부른다
  - `LateUpdate` 를 더한 까닭: TMP 는 `ActivateInputField` 를 받은 뒤 **자기 `LateUpdate`** 에서 선택·포커스를 잡는다. 우리 `LateUpdate` 가 그 뒤에 돌면 같은 프레임에 바로 빼고, 앞에 돌면 다음 프레임 `Update` 가 뺀다 — 입력이 새어 들어갈 틈이 길어야 한 프레임이다(`Update` 만 쓰면 다음 프레임 `EventSystem.Update` 가 먼저 돌 때 그 프레임의 키 하나가 들어갈 수 있다). 실행 순서를 고정하지는 않았다(`[DefaultExecutionOrder]` 는 다른 동작까지 바꾼다)
  - **대화 입력창만** 본다 — `ReleaseInputFocus()`(모든 입력칸)를 매 프레임 부르면 기록 화면 위에 연 수첩의 메모 입력칸까지 빼앗는다. 수첩 입력칸·다른 입력칸은 건드리지 않는다
  - 닫을 때 입력창 포커스를 돌려주는 것(`RestoreChatInputFocus`, 판단 6)은 그대로 — `Close()` 가 `panel` 을 먼저 끄므로 `IsOpen` 이 거짓이 된 뒤에 돌려주고, 같은 프레임의 `LateUpdate` 도 `IsOpen` 거짓이라 다시 빼지 않는다
  - `ChatManager`·`Inter_UI`·`Inter_Manager`·한지호 `InputFieldEnterSubmit` 은 바꾸지 않았다
- **폴백 영향 없음**: 새 필드가 빈 지금 씬에서 기록 화면이 열리는 길은 쉬는 시간·종료 자동 열림(좌석 대기 포함)뿐이고(2-3), 그때 대화창은 `Inter_UI.HideUI` 로 꺼져 입력창이 비활성·`DeactivateInputField` 상태다. 열 때 `ReleaseInputFocus` 가 이미 입력칸 선택을 비우므로(재작업 1부터) 열린 동안 대화 입력창이 다시 선택될 일이 없다 → `KeepChatInputReleased` 는 첫 줄 검사에서 돌아간다(무동작). 서버 호출·라운드 규칙·자동 열림 조건은 diff 없음
- 바뀐 줄: `RoundBreakPanel.cs` `+25` — `:349~350`(Update 의 호출 + 빈 줄), `:366~372`(LateUpdate), `:503~518`(`KeepChatInputReleased`). 다른 파일 0
- 확인: 런타임 미확인(에디터 없음) — 통합 Play ④ 에 "입장 중 [기록] → 착석 뒤 타이핑·Enter 가 대화창으로 안 감" 을 넣었다(4-7)

## 4. 통합 메모 (명세 6장 — 통합 몫)

### 4-1. 아이콘 가져오기 설정 (에디터에서)

- `Icon_Record.png`·`Icon_Guide.png`: **Texture Type = Sprite (2D and UI)**, Sprite Mode = Single, Mesh Type = Full Rect, Wrap = Clamp, 압축 None 또는 High Quality(64×64). 지금은 기본값(Default)이다
- 아이콘 칸(기준 그림 A: 66×62 둥근 판 `#16304A`·테두리 `#2E5877`, 위 아이콘 약 22 px + 아래 글자 `기록`/`안내`). 아이콘 Image 는 Preserve Aspect

### 4-2. 위 오른쪽 아이콘 둘

- [기록] Button OnClick → `RoundBreakPanel.ToggleFromButton`
- [안내] Button OnClick → `InterrogationGuide.Open`(int 인자 0)
- 둘 다 심문실 구역 루트 아래(심문실에서만 보임). 심박수 판은 그 아래(기준 그림 A)
- **[기록]은 심문 중에도 눌려야 한다**(#488) — 대화창·용의자 선택 창보다 정렬 순서가 위인 캔버스에 둔다(대화창이 아이콘을 덮으면 심문 중에 못 연다)
- `blockedNoticeText`: **panel 밖**, 늘 보이는 캔버스의 아이콘 근처(예: 아이콘 아래 한 줄). 처음엔 코드가 끈다. 이제는 심문실 밖·요청 진행 중에만 뜬다

### 4-3. 안내판(기준 그림 C)

- `InterrogationGuide` 는 **`root` 의 부모 쪽**에 붙인다 — `RoundBreakPanel` 과 같은 오브젝트(심문실 구역 Canvas 아래 늘 켜진 오브젝트)면 된다. 구역이 꺼졌다 켜질 때 `OnEnable` 에서 다시 구독하고, `GameFlowManager` 가 구역 루트를 켠 **뒤에** 이벤트를 내므로 도착을 놓치지 않는다(2-1 #2·#3). 늘 켜진 GameManager 쪽 캔버스에 둬도 된다
- 구조(권장)

```
GuideRoot (= root, 화면 전체 반투명 막: Image 검정 a≈0.55, raycastTarget 켬 — 뒤 클릭 막기)
└─ Card (Image RoundedRect Sliced #122536 + 테두리 #2E5877, 폭 ≈ 화면 56%)
    ├─ Top (HorizontalLayout): PageLabel (TMP 작은 글 #8FB3CC) ← pageLabel · CloseButton(X) ← closeButton
    ├─ Title (TMP 18 #E8EEF3) ← titleText
    ├─ Body (TMP #C9D6E0, 줄 간격 넉넉히, Wrapping 켬) ← bodyText
    └─ Bottom (HorizontalLayout)
        ├─ PrevButton (테두리 버튼, 자식 TMP "이전") ← prevButton
        ├─ Dots (TMP 가운데 #2A7193, 자간 넓게) ← dotsText
        └─ NextButton (청록 #2A7193, 자식 TMP "다음") ← nextButton (글자는 코드가 다음/닫기로 바꾼다)
```

- **`Inter_Manager.escapeBlockingPanels` 에 `GuideRoot` 를 넣는다**(3장 판단 2). 빠뜨리면 용의자가 앉아 있을 때 ESC 로 안내판을 닫으면서 돌려보내기도 요청된다. 기록 화면은 넣지 않아도 된다 — `Inter_Manager` 가 `roundBreakPanel.IsOpen` 을 직접 본다
- 정렬 순서: 기록 화면·수첩·감정서보다 위(명세 3장 "안내판이 위에 뜬다")
- 버튼 OnClick 은 코드가 붙인다 — 인스펙터 OnClick 은 비워 둔다
- 본문 6장이 카드에 들어가는지(가장 긴 2·4·5장) 1280×720 에서 확인. 넘치면 글자 크기나 카드 높이로(문구는 ⚠1 — 3층)

### 4-4. 기록 화면(기준 그림 B)

- 정렬 순서: **대화창(심문 UI)보다 위** — 심문 중에도 열린다(#488). 대화창 위에 겹쳐 뜨고, 닫으면 대화가 그대로 보인다
- 머리: `titleText` + 그 아래 `subtitleText`(작은 글 `#8FB3CC` — 심문 중에는 `심문 중에는 기록만 볼 수 있습니다`), 오른쪽 소리·X(`closeButton`)
- 왼쪽 용의자 다섯(폭 ≈ 22%): 지금 `suspectButtons` 각 버튼 안에 `초상화(원형 마스크 아래 Image) ← suspectPortraits[i]` · `이름 TMP` · `쓴 질문 TMP(#8FB3CC) ← suspectCountTexts[i]`. **이름 TMP 를 쓴 질문 TMP 보다 위(먼저)에** 두고, `suspectNames` 를 `한미녀, 채원장, 정기자, 장심사, 김백조`(서버 이름, `suspectIds` 순서 `beautiful, director, reporter, screening, swan`)로 채우기를 권한다
  - 행 색: `applyRowColors` 켬, `selectedRowColor #1B3A54`(기본값), `normalRowColor` 투명(기본값). 탭 버튼 Image 는 RoundedRect Sliced. **탭 버튼 Color Tint 의 Disabled Color = 흰색**(3장 판단 10)
- 가운데: `logHeaderText`(작은 글 `#8FB3CC`, "한미녀와의 대화") + ScrollRect(`logScrollRect`) — 그 content 를 `logContent` 로(VerticalLayoutGroup: Control Child Size W/H 켬, Child Force Expand Width 켬·Height 끔, 간격 8~16 — 대화창 content 와 같게, ContentSizeFitter 세로 Preferred)
  - `playerBubblePrefab ← ChatBubble_Player`, `suspectBubblePrefab ← ChatBubble_Suspect`, `systemBubblePrefab ← ChatBubble_System`(대화창 255 통합이 만든 프리팹)
  - 셋 중 하나라도 비우면 지금 `logText` 로 돌아간다. 말풍선을 쓰면 `logText` 는 코드가 숨기므로 지워도 되고 남겨도 된다
- 오른쪽(폭 ≈ 28%): 지금 국과수 목록(`forensicsNoticeText`·`forensicsListRoot`·`forensicsListBox`·`forensicsEntryTemplate`)을 옮겨 "국과수 감정" 머리(아이콘 + 글)와 아래 안내 "감정된 증거는 수첩 설명이 바뀌어요"(정적 글)
- 아래 줄: `restartButton`(작게, 왼쪽, `#8FB3CC`) · 빈칸 · `accuseButton`(테두리 `#C8893A`, 글 `#E9B66F`) · `nextRoundButton`(청록 `#2A7193`)
- `statusText`·`restartStatusText` 자리는 아래 줄 위쪽 한 줄

### 4-5. 지목 화면(D — 그림 없이 2장 결정대로, 같은 카드 모양)

- 카드 판(`#122536` + 테두리) 위 "범인을 지목하세요"(정적 글) + X(`accuseCancelButton` 이나 별도 닫기)
- 용의자 다섯 카드: 지금 `accuseSuspectButtons[i]` 를 카드로 — 버튼 Image(targetGraphic)를 **RoundedRect Sliced, Fill Center 끔(테두리만)** 으로 하고 `applyAccuseColors` 켬(고른 카드 `#C8893A`, 나머지 `#2E5877`), 바탕은 그 아래 다른 Image. 안에 `초상화(원형 56px) ← accusePortraits[i]`, `이름 TMP ← accuseNameTexts[i]`
- 아래 `accuseConfirmText`(#C9D6E0) · `accuseResultText` · 오른쪽 `accuseCancelButton`(테두리)·`accuseConfirmButton`(`#C8893A` 바탕, 글 `#1E1408` "지목 확정")
- 확인 문구·결과·엔딩 흐름은 그대로다(코드 바꾸지 않음)

### 4-6. 상시 표시

- `hudText` 의 쉬는 시간·종료 문구가 `… 위 [기록]에서 …` 로 바뀌었다. 위치는 기준 그림 A 왼쪽 위 그대로

### 4-7. Play 확인 때 참고

- ① 안내판은 현장 → 심문실 페이드가 **다 밝아진 뒤** 뜬다. ③ 다시 하기(기록 화면 [처음부터 다시] → 확인) 뒤 처음 도착 때 다시 뜬다. 같은 씬에서 두 번째 도착에는 안 뜬다
- ④ 용의자가 앉아 있을 때 [기록] → 그 용의자 탭·지금 대화까지, 부제 `심문 중에는 기록만 볼 수 있습니다`, [지목하기]·[2라운드 시작]·[처음부터 다시] 안 보임, 입력창에 글자가 안 들어감 → 닫으면 입력창에 커서가 돌아와 바로 질문. 질문을 보내자마자 [기록]을 열면 답이 올 때 기록 아래에 새 답이 붙는다. 8번째 답 뒤 자동 돌려보내기가 열린 채 일어나면 버튼들이 돌아온다. **L 키를 눌러도 기록 화면이 열리지 않는다**(#493). **용의자가 걸어 들어오는 중에 [기록] → 착석한 뒤 타이핑·Enter 가 뒤의 대화창으로 가지 않는다**(재작업 3, S3 F2) → 닫으면 입력창에 커서가 돌아온다
- 수첩(Tab)을 연 채 [기록]을 누를 수 있으면 수첩이 닫히고 기록이 열린다
- ⑤ 쓴 질문은 쉬는 시간에 다섯 명 모두 `질문 8/8`, 2라운드 중 [기록]으로 열면 그 라운드에 쓴 수
- ESC 겹침: 용의자가 앉은 채 [안내] → ESC 로 안내판만 닫히는지(`escapeBlockingPanels` 연결 확인)

## 5. 그림 만든 방법

`Icon_Record.png`·`Icon_Guide.png` — 64 × 64, 흰색(RGB 255) + 알파 = 픽셀 덮임 비율(8 × 8 슈퍼샘플링 안티앨리어싱), 8비트 RGBA, 각각 384·915 바이트. 표준 라이브러리만 쓰는 스크립트로 만들었다(`python -I make_icons.py Assets/Jeong/Image/UI/Icon_Record.png Assets/Jeong/Image/UI/Icon_Guide.png`). 확인(바이트 해석): 둘 다 64×64·8비트·컬러 타입 6, RGB 는 (255,255,255) 하나뿐, 모서리 (0,0) 알파 0, 가장자리 반투명 픽셀 332·457개(안티앨리어싱). 남색 바탕(`#122536`)에 4배로 키워 눈으로도 확인했다(미리보기는 커밋하지 않음).

```python
"""심문실 위쪽 아이콘 두 장 (UNITY-259, Docs/Specs/Interrogation_Guide_Record.md 5장).

64 x 64, 흰색(RGB 255) + 알파. 선 그림(24 단위 격자, 선 굵기 2 단위 = 5.33 px, 둥근 끝)을
부호 거리로 그리고, 알파 = 픽셀 덮임 비율(8 x 8 슈퍼샘플링 안티앨리어싱).
표준 라이브러리(math, struct, zlib)만 쓴다.

사용: python make_icons.py <Icon_Record.png 경로> <Icon_Guide.png 경로> [미리보기 폴더]
"""
import math
import struct
import sys
import zlib

SIZE = 64
UNIT = SIZE / 24.0          # 24 단위 격자 -> 64 px
HALF_STROKE = 1.0           # 선 굵기 2 단위의 절반
SAMPLES = 8                 # 한 변당 표본 수 (픽셀당 64 표본)


def seg_dist(px, py, ax, ay, bx, by):
    dx, dy = bx - ax, by - ay
    length2 = dx * dx + dy * dy
    t = 0.0 if length2 == 0 else max(0.0, min(1.0, ((px - ax) * dx + (py - ay) * dy) / length2))
    return math.hypot(px - (ax + t * dx), py - (ay + t * dy))


def round_rect_dist(px, py, x0, y0, x1, y1, r):
    cx, cy = (x0 + x1) / 2.0, (y0 + y1) / 2.0
    hx, hy = (x1 - x0) / 2.0 - r, (y1 - y0) / 2.0 - r
    qx, qy = abs(px - cx) - hx, abs(py - cy) - hy
    outside = math.hypot(max(qx, 0.0), max(qy, 0.0))
    return abs(outside + min(max(qx, qy), 0.0) - r)


def arc_points(cx, cy, r, start_deg, end_deg, steps):
    points = []
    for i in range(steps + 1):
        a = math.radians(start_deg + (end_deg - start_deg) * i / steps)
        points.append((cx + r * math.cos(a), cy - r * math.sin(a)))
    return points


def polyline_dist(px, py, points):
    return min(seg_dist(px, py, *points[i], *points[i + 1]) for i in range(len(points) - 1))


# Icon_Record: 책 테두리(x 5.5~18.5, y 3.5~20.5, 반지름 2) + 책등(x=9) + 글줄 둘
def record_dist(x, y):
    d = round_rect_dist(x, y, 5.5, 3.5, 18.5, 20.5, 2.0)
    d = min(d, seg_dist(x, y, 9.0, 3.5, 9.0, 20.5))
    d = min(d, seg_dist(x, y, 12.5, 8.5, 15.5, 8.5))
    d = min(d, seg_dist(x, y, 12.5, 12.0, 15.5, 12.0))
    return d


# Icon_Guide: 동그라미(중심 12,12 반지름 9) + 물음표(갈고리 원호 + 짧은 기둥 + 점)
QUESTION_HOOK = arc_points(12.0, 9.6, 2.6, 155.0, -50.0, 48) + [(12.0, 12.4), (12.0, 13.4)]


def guide_dist(x, y):
    d = abs(math.hypot(x - 12.0, y - 12.0) - 9.0)
    d = min(d, polyline_dist(x, y, QUESTION_HOOK))
    d = min(d, math.hypot(x - 12.0, y - 16.6) - 0.25)
    return d


def rasterize(dist):
    alpha = []
    for py in range(SIZE):
        row = []
        for px in range(SIZE):
            hits = 0
            for sy in range(SAMPLES):
                for sx in range(SAMPLES):
                    if dist((px + (sx + 0.5) / SAMPLES) / UNIT, (py + (sy + 0.5) / SAMPLES) / UNIT) <= HALF_STROKE:
                        hits += 1
            row.append(int(round(hits * 255.0 / (SAMPLES * SAMPLES))))
        alpha.append(row)
    return alpha


def png_chunk(kind, data):
    body = kind + data
    return struct.pack(">I", len(data)) + body + struct.pack(">I", zlib.crc32(body) & 0xFFFFFFFF)


def write_png(path, width, height, pixel):
    rows = bytearray()
    for y in range(height):
        rows.append(0)  # 필터 없음
        for x in range(width):
            rows += bytes(pixel(x, y))
    ihdr = struct.pack(">IIBBBBB", width, height, 8, 6, 0, 0, 0)  # 8비트 RGBA
    data = b"\x89PNG\r\n\x1a\n" + png_chunk(b"IHDR", ihdr) + png_chunk(b"IDAT", zlib.compress(bytes(rows), 9)) + png_chunk(b"IEND", b"")
    with open(path, "wb") as f:
        f.write(data)


def main(record_path, guide_path):
    for path, dist in ((record_path, record_dist), (guide_path, guide_dist)):
        alpha = rasterize(dist)
        write_png(path, SIZE, SIZE, lambda x, y: (255, 255, 255, alpha[y][x]))


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2])
```

(위는 커밋한 그림을 만든 스크립트에서 확인용 미리보기 함수만 뺀 것이다. 그림 계산은 같다.)

## 6. 검증

- 디스크: 배치모드 전 `Get-PSDrive C` 여유 **88.14 GB**(기준 10 GB 이상), 끝난 뒤 84.26 GB
- 배치모드 컴파일: `Unity.exe(2022.3.62f3) -batchmode -quit -nographics -projectPath <워크트리> -logFile <스크래치>/compile.log`, `Start-Process` + `Wait-Process` 로 종료까지 기다림 → **`error CS` 0**, `*** Tundra build success (10.54 seconds), 601 items updated, 652 evaluated`, `Exiting batchmode successfully now!`, return code 0
  - **실제 컴파일**: 워크트리에 `Library` 가 없던 상태(첫 임포트)라 캐시가 없다. 로그에 `Csc Library/Bee/artifacts/…/Assembly-CSharp.dll` 실행, `InterrogationGuide.cs`·`RoundBreakPanel.cs` 임포트 줄이 있다
- 새 멤버가 `Library/ScriptAssemblies/Assembly-CSharp.dll`(284,160 B, 09:56 생성)에 들어 있음: `InterrogationGuide`, `ToggleFromButton`, `ShowBlockedNotice`, `DrawHistoryBubbles`, `AddLogBubble`, `RefreshSuspectRows`, `RefreshAccuseCards`, `ApplyAccuseColors`, `TabNameLabel`, `SetLogHeader`, `HasFinalConsonant`, `hudBreakText`, `finalTitle`, `subtitleText`, `suspectCountTexts`, `logContent`, `systemBubblePrefab`, `applyRowColors`, `accusePortraits`, `TryOpenPending`, `RequestFirstOpen`, `DefaultPages`, `showOnFirstEntry`, `pageLabelFormat` 등 25개 모두
- **재작업 뒤 재컴파일**(디스크 여유 84.23 GB): 같은 명령(`compile2.log`) → **`error CS` 0**, `Csc …/Assembly-CSharp.dll` 다시 실행, `*** Tundra build success (2.05 seconds), 9 items updated`, return code 0. DLL(285,184 B, 10:07)에 `ReleaseInputFocus`·`RestoreChatInputFocus`·`get_IsViewOnly`·`viewOnlySubtitle`·`blockedByRequestMessage`·`restartHiddenForViewOnly`·`historyDrawn`·`shownViewOnly`·`ScrollLog` 있음, 지운 `blockedBySuspectMessage`·`ScrollLogToTop` 없음
- **재작업 2 뒤 재컴파일**(디스크 여유 80.85 GB): 같은 명령(`compile3.log`) → **`error CS` 0**, 두 파일의 `warning CS` 0, `Csc …/Assembly-CSharp.dll` 다시 실행, `*** Tundra build success (2.14 seconds), 9 items updated`, return code 0. DLL 에 `ToggleFromButton`·`CanAutoOpen`·`ReleaseInputFocus` 있음, 지운 `openKey`·`CanOpenByKey` 없음(`IsTypingInInputField` 문자열은 `NotebookToggle` 의 같은 이름 메서드)
- **재작업 3 뒤 재컴파일**(디스크 여유 76.44 GB): 같은 명령(`compile4.log`) → **`error CS` 0**, 두 파일의 `warning CS` 0, `Csc …/Assembly-CSharp.dll` 다시 실행, `*** Tundra build success (2.11 seconds), 9 items updated`, return code 0. DLL 에 `KeepChatInputReleased` 있음. `git diff --stat`: `RoundBreakPanel.cs` 1개 `+25` 뿐
- 안내판 문구: `git show origin/main:Docs/Specs/Interrogation_Guide_Record.md`(`c21ab5e`, #494 확정본) 7장의 제목 6 + 줄 27 을 스크립트로 `DefaultPages` 와 양방향 대조 — 명세 줄 중 코드에 없는 것 0, 코드 줄 중 명세에 없는 것 0
- 임포트가 바꾼 무관한 파일 `.vscode/settings.json`(`dotnet.defaultSolution` 이 워크트리 이름으로, 두 번 다)·`ProjectSettings/ShaderGraphSettings.asset`(줄바꿈만)은 `git restore` 로 되돌렸다
- `.meta` 셋(`InterrogationGuide.cs.meta`, `Icon_Record.png.meta`·`Icon_Guide.png.meta`, `Image/UI.meta`)은 Unity 가 만든 기본값 그대로(텍스트 편집 안 함)
- 줄바꿈: 새 파일 LF·BOM 없음, `RoundBreakPanel.cs` 는 저장소 기준 LF(`git ls-files --eol` 의 `i/lf`, 작업 트리는 autocrlf 로 CRLF) — `Assets/Jeong/Scripts/*.cs` 와 같다
- 폴백 대조: `git diff 91da424 -- Assets/Jeong/Scripts/RoundBreakPanel.cs` 의 바뀐 줄을 하나씩 2-3 표와 대조했다
- 런타임 동작(안내판 넘기기·도착 때 열림·말풍선·초상화·지목 카드)은 워크트리에 에디터·씬 연결이 없어 확인하지 못했다. 스크래치 PlayMode(명세 8장 "필수 아님")는 하지 않았다 — `GameFlowManager`→`PlayerController` 의존을 떼어 낸 별도 프로젝트가 필요해 통합 Play 확인 ①~③으로 넘긴다

## 7. 열린 것

- 안내판이 열린 동안 Tab(수첩)·L(기록)을 막지 않는다 — 열리면 안내판 아래(정렬 순서대로)에 겹친다. 막으려면 `NotebookToggle`·`RoundBreakPanel` 이 안내판 상태를 봐야 해 명세 범위 밖으로 두었다
- 감정서가 안내판 아래 열려 있을 때 ESC 한 번에 둘 다 닫힌다(3장 판단 2)
- 기록 화면은 ESC 로 닫히지 않는다(지금도 그렇다 — X·[기록]으로 닫는다). 심문 중에 연 기록 화면에서 ESC 를 누르면 `Inter_Manager` 가 돌려보내기를 막아 아무 일도 없다. ESC 로 닫기는 새 브레인이 정한다(2026-10-15 브레인 회신 — 지금은 그대로)
- `Inter_Manager.cs:580` 주석에 "1라운드 중 L 로 연 기록 화면" 이 남아 있다 — 이 파일은 바꾸지 않는 범위라 그대로 두었다(동작과 무관, 다음에 그 파일을 고칠 때 "[기록]으로 연" 으로)
- 보기 전용 판정·열린 채 갱신·입력창 포커스 반환은 런타임으로 확인하지 못했다(코드 경로와 `Inter_Manager` 대조만, 3장 판단 8)
- 런타임 동작(안내판 넘기기·말풍선·초상화·지목 카드)은 워크트리에 에디터·씬 연결이 없어 확인하지 못했다 — 통합 Play 확인 ①~⑨(명세 6장)로 본다

## 문서 영향

- `Docs/202_interrogation.md` 1장 — **`InterrogationGuide` 행 신규**: 심문실 안내판 6장(넘기기·쪽 표시·쪽 점), 처음 도착 때 한 번(관리자 `OnZoneChanged`, 페이드 끝난 뒤, 관리자 없는 씬은 스스로 안 엶, 다시 하기 뒤 다시 한 번), [안내] 아이콘 → `Open(int)`, 열린 동안 `UIFocus`, ESC 는 `LateUpdate`, `root` 는 `Inter_Manager.escapeBlockingPanels` 에 넣는다
- `Docs/202_interrogation.md` 1장 `RoundBreakPanel` 행 — `ToggleFromButton()`(위 [기록] 아이콘 — **심문실에서는 언제든, 심문 중에는 보기 전용**: [지목하기]·[2라운드 시작]·[처음부터 다시] 숨김, 부제 `심문 중에는 기록만 볼 수 있습니다`, 앉은 용의자 탭부터, 열 때 입력창 포커스 빼고 닫을 때 돌려줌, 열린 채 답이 오면 그 탭 다시 받음. 수첩이 열려 있으면 닫고 연다. **L 키 없음** — 기록 화면은 [기록] 아이콘·자동 열림으로만), 막힘 안내 `blockedNoticeText`(심문실 밖·요청 진행 중), 상시 표시 쉬는 시간·종료 문구 `… 위 [기록]에서 …`(인스펙터 값), 종료 제목 `심문 종료 — 범인을 지목하세요`, 부제 `subtitleText`, 탭 초상화·쓴 질문(`RoundState.QuestionsLeft` 기준 `질문 n/8`)·행 색 스위치, 말풍선 기록(`logContent` + 대화창 말풍선 프리팹 셋, 없으면 `logText`), 대화 머리글 `logHeaderText`, 지목 카드 초상화·이름·강조 스위치. "L 기록·L 지목" 을 적은 곳이 있으면 버튼 기준으로
- `Docs/201_common.md` 클래스 표 — `InterrogationGuide`(Jeong) 한 줄 추가
- `Docs/202_interrogation.md`(또는 그림 목록이 있는 곳) — 그림 `Assets/Jeong/Image/UI/Icon_Record.png`·`Icon_Guide.png`(64×64 흰색, Sprite 설정은 통합)
