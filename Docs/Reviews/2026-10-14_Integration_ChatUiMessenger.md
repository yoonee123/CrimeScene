# 통합 보고: 심문 대화창 메신저형 (UNITY-255)

- 작성: `[통합] 대화창 메신저 (UNITY-255)` 세션, 2026-10-14~15
- 입력: `Docs/Integration/Integration_2026-10-14_ChatUiMessenger.md`(PR #453). 명세 `Specs/Chat_UI_Messenger.md` 6장, 기준 그림 `Specs/images/Chat_UI_Options.svg` 의 **B**, S2 보고서 4장 통합 메모, S3 보고서 10장
- 결과: 코드 PR **#449 머지**(`5e3a352`, 사용자 채팅 승인), 씬·프리팹·글꼴 PR **#486**(`cab298e`, `Assets/Main/` 포함 → **사용자 직접 머지 대기**). 2층 ①~⑨ 확인, 3층 사용자 답 전부 "지금대로", 실서버는 다시 하기로 초기화
- 작업 보드: 착수 때 `INTEGRATION_READY`. `INTEGRATED` 는 #486 머지 뒤

## 0. 진행 메모

- 2026-10-14 착수 → 씬 배치·저장 뒤 커밋 전 씬 diff 분석 중 네트워크 끊김·세션 재시작. 2026-10-15 이어서 진행 — 다시 열린 에디터에 씬이 저장된 그대로 남아 있었다(머리줄·증거 칩·ChatManager 연결 6개 확인)
- 재시작한 세션은 UnityMCP 도구가 붙지 않았다(세션 시작 때 서버가 꺼져 있었음). `http://127.0.0.1:8080/mcp` 에 JSON-RPC 를 직접 보내 진행했다(`execute_code`·`manage_editor`·`read_console`)
- 메인 트리는 #486 커밋·푸시 뒤 `main` 으로 돌려 두었다(로그인 통합 대기). 그 전환의 도메인 리로드 뒤 Unity 쪽 MCP 브리지가 끊겼다(Editor.log `Keep-alive failed` 반복) — 다음 세션은 Window > MCP for Unity 에서 재연결이 필요할 수 있다. 전환 뒤 Editor.log 에 `error CS` 없음

## 1. 머지한 PR

| PR | 내용 | 머지 |
|---|---|---|
| #449 `feat/unity-255-chat-ui` (검증 head `70b8648`) | `ChatBubble.cs` 신규, `ChatManager.cs`, `RoundedRect.png`(+`.meta`), S2 보고서 — 7개 파일 | 사용자 채팅 승인 뒤 `gh pr merge 449 --merge --delete-branch --admin` → **`5e3a352`**. 최신 main(`31b1c65`)과 merge-tree 충돌 없음, 그 브랜치를 잡은 워크트리 없음, 255 S2·S3 세션 보관 확인 뒤 |
| #486 `feat/chat-ui-scene` (`cab298e`) | 새 프리팹 셋, 글꼴, `RoundedRect.png.meta`, `Main_Scene.unity` — 13개 파일 | **사용자 직접 머지 대기**(`Assets/Main/` 포함). main(`39c4889`)과 merge-tree 충돌 없음 |

## 2. 글꼴 — Pretendard Medium

- 사용자 승인(2026-10-14 채팅): `Pretendard-Medium.otf`, **1,584,068 B**, GitHub `orioncactus/pretendard` 릴리스 **v1.3.9** 태그의 낱개 파일 `https://raw.githubusercontent.com/orioncactus/pretendard/v1.3.9/packages/pretendard/dist/public/static/Pretendard-Medium.otf`, 라이선스 **SIL OFL 1.1**. 받은 파일의 git blob 해시가 원본 저장소 값(`0575069…`)과 같음, 형식 `OTTO`
- `Assets/Jeong/Font/Pretendard-Medium SDF.asset` — **Black SDF 와 같은 방식**: Black 의 글자표를 그대로 써서 **11,712자**(한글 11,172 + ASCII 95 + 기호 445), 글리프 11,704, 4096×4096 한 장, 30pt, padding 5, SDFAA, **Static**, 런타임 원본 글꼴 참조 비움(에디터 참조만), 아틀라스 읽기 가능(Black 과 같음). Black 대비 빠진 글자 0
- 쓰는 곳: 말풍선 본문·입력창(안내 문구 포함)뿐. 이름·제목·칩·머리줄 부제는 Black

## 3. 실제 배치

### 3-1. `RoundedRect.png` 가져오기 설정 (Inspector — `.meta` 는 에디터가 씀)

Sprite (2D and UI) · Single · Border 22/22/22/22 · Full Rect · Clamp · 밉맵 끔 · 압축 없음 · Alpha Is Transparency

### 3-2. 말풍선 프리팹 셋 (`Assets/Jeong/Prefabs/Chat/`)

```
ChatBubble_Suspect (ChatBubble, HorizontalLayoutGroup: 왼쪽 위, spacing 8, Control Child Size W/H 켬, Force Expand 끔)
├─ AvatarMask (Image RoundedRect Sliced 원형 28px #2C4F6B, Mask 그래픽 보임, LayoutElement 28×28)
│   └─ Avatar (Image, Preserve Aspect)                    ← ChatBubble.avatar
└─ Bubble (Image RoundedRect Sliced #2E5877 = 테두리색, LayoutElement)   ← bubble / bubbleLayout
    ├─ Fill (Image RoundedRect Sliced #1B3A54, 1.5px 안쪽)
    └─ Body (TMP Pretendard Medium 20 #E7EEF4, 줄바꿈 켬·자동 크기 끔·Margins 0, 왼쪽 위)   ← body
```

- `ChatBubble_Player`: 정렬 오른쪽 위, 초상화 없음, Bubble `#2A7193`, Body 흰색
- `ChatBubble_System`: 정렬 가운데 위, Bubble 투명, Body 16 `#8FA3B5` 가운데, `maxWidth` 480(그 프리팹 값만)
- 공통: `maxWidth` 380·`padding` (20, 14)(⚠1 명세값 그대로), 모서리 반지름 18(`Pixels Per Unit Multiplier` 22/18). Bubble 에 레이아웃 그룹 없음 — Body 는 `ChatBubble` 이 padding 만큼 안쪽에 맞춘다(S3 I1 조건)
- **테두리 방식**: S2 메모의 "Fill Center 끈 9-slice" 는 22px 띠가 되어 가는 선이 나오지 않는다 → Bubble 을 테두리색으로 칠하고 그 위에 1.5px 안쪽 Fill 을 겹쳤다(Fill 은 Body 보다 먼저)
- 원형은 따로 그림을 만들지 않고 RoundedRect 9-slice 에 `Pixels Per Unit Multiplier` = 22 / (지름/2) 로 만들었다

### 3-3. `Main_Scene` 대화창 (`InterUI/InterPanel/Scroll View`, 씬 덮어쓰기만 — 옛 프리팹·`ChatManager.prefab` 무변경)

| 무엇 | 전 | 후 |
|---|---|---|
| 틀 (`Scroll View`) | 그림 `채팅바`(금속 테두리 + "대화창" 제목이 그려짐), 배율 3.49×3.83 | RoundedRect 반지름 10 테두리 `#2A4A66` + 자식 `PanelFill` 2px 안쪽 `#102633`(옛 그림 바탕 남색과 같은 값), 배율 1, 크기 728×964(같은 자리·같은 크기) |
| 머리줄 (신규 `Header`) | 그림 속 "대화창" 제목 | 높이 74: `AvatarRing`(44 원 `#4A7A9C`) → `AvatarMask`(40 원 `#2C4F6B`, Mask) → `Avatar`(`headerAvatar`), `Name`(Black 22 `#E6F0F7`, `headerName`), `Sub`(Black 16 `#8FB3CC`, `headerSub`), `Divider`(2px `#2C5675`) |
| 대화 목록 | Viewport 마스크 = 그림 `채팅 UI`(투명 가장자리가 가장자리를 잘라냄) | Viewport 마스크 그림 비움(전체 사각형), 위 76·아래 82 여백. `Content` VerticalLayoutGroup 패딩 16/16/20/20·간격 16·Control Child Size W/H 켬·Force Expand W 켬/H 끔 |
| 스크롤바 | 흰 세로 스크롤바 상시, 가로 스크롤 켬 | 세로 6px 투명 바탕·손잡이 `#2E5877`·**자동 숨김**, `ScrollRect` 가로 끔, 쓰지 않는 `Scrollbar Horizontal`(ScrollRect 미연결) 끔 |
| 입력줄 (`InputArea`) | 배율 0.25 안에 흩어진 입력칸·전송 그림 버튼 | 아래 16px·높이 50 가로 줄(HorizontalLayoutGroup 간격 10): **증거 칩** → **알약 입력창**(유연 폭) → **전송 버튼** |
| 증거 칩 | 아이템 창 위 `NoticeBox`(사각 반투명) + `Text (TMP)` | `NoticeBox` 를 입력줄 첫 칸으로 옮김: Image RoundedRect `#2E5877` + `Fill` `#183449` + **Button**(OnClick 비움 — 코드가 Awake 에 `ClearSelectedItem` 연결) + HorizontalLayoutGroup(좌우 16) + 높이 44. 자식 `Text (TMP)` Black 16 `#9CC8E0` 가운데 — **`attachedItemText` 는 판의 바로 아래 자식** |
| 입력창 | 그림 `채팅바 UI`, 안내 "Enter text...", Black 25 | RoundedRect 알약(테두리 `#2E5877` + `Fill` `#0C1D2C`), 안내 **"질문을 입력하세요…"** `#6B8AA3`, 글 `#E7EEF4`, 둘 다 Medium 20, 커서색 `#E7EEF4`. 줄 형식(MultiLineSubmit)·Enter 전송 무변경 |
| 전송 버튼 | 그림 `전송버튼`(사각, "전송") | RoundedRect 원 50 `#2A9BC7` + 자식 `Arrow`(TMP "→" Black 28 흰색) |
| `ChatManager` 덮어쓰기 | 옛 말풍선 프리팹(한지호 `player_Message1`·`Ai_Message1`), 새 필드 비어 있음 | `playerMessagePrefab`·`aiMessagePrefab`·`systemMessagePrefab` ← 새 프리팹 셋, `headerAvatar`·`headerName`·`headerSub` ← 머리줄 |

- 기존 오브젝트는 지우지 않고 옮기고 꾸몄다. 직렬화 참조는 그대로 이어져 있다: `ChatManager`(content·inputField·scrollRect·attachedItemText), `Inter_UI`(chatInputField·sendButton·sessionInfoText·noticeText), `InputFieldEnterSubmit`(sendButton), `ItemInventoryManager`(noticeBoxObject·noticeText = `NoticeBox`·그 글), 전송 버튼 OnClick → `ChatManager.OnClickSend`
- 3층 뒤 통합이 입력창 안내 문구의 세로 위치를 4px 내렸다(`Text Area` 여백 위 10·아래 2) — 사용자 확정값이 아니라 배치 보정(Play 캡처에서 알약 가운데보다 4~5px 위에 떠 있었음)

## 4. 2층 확인 (통합)

Main_Scene Play → `GameFlowManager.GoInterrogation` → `Inter_Manager.StartInterrogation`(실제 착석 연출) → 용의자 선택 창의 **한미녀 "심문하기" 버튼 OnClick**(실제 경로: `SetCurrentSuspect` → 입장 → 착석 → 대화창 열림 → `BeginSession`) → 입력칸에 글을 넣고 `ChatManager.OnClickSend`(전송 버튼과 같은 메서드 — 키 입력은 넣을 수 없어 메서드로). 질문은 실서버(EC2)에 2개. 스크린샷은 Game 창을 고정 해상도로 바꿔 `ScreenCapture`(Overlay UI 그대로), 끝나고 16:9 로 되돌림.

| # | 확인 | 결과 | 스크린샷 |
|---|---|---|---|
| 1 | 대화창 전체 | **시안 B 와 같은 모습**. 1920×1080·1280×720 모두 같은 비율(CanvasScaler 1920×1080, match 0.5) | `03_conversation_1920.jpg`, `04_conversation_1280.jpg`, 착석 직후 `01_seated_1920.jpg` |
| 2 | 말풍선 폭 | "알리바이는?" 138×52(짧은 말풍선), 긴 질문 380×100·긴 답 380×148/124 — **최대 폭 380 에서 줄바꿈** | `03_…` |
| 3 | 초상화·머리줄 | 용의자 답마다 한미녀 초상화, 머리줄 초상화·**이름 "한미녀"(서버 이름)**·"1라운드 · 남은 질문 8" → 질문마다 **7 → 6** | `01_…`, `03_…` |
| 4 | 생각 중 | 전송 직후 "음. . ."(초상화 있음, 141×52) → 답 도착 뒤 같은 말풍선이 답으로 바뀌고 폭이 380 으로 다시 맞음 | `02_thinking_1920.jpg` |
| 5 | 대화 복원 | 다른 용의자(director)로 바꿨다 돌아오면 4개 말풍선·초상화 복원. **꺼진 심문창에서 복원한 크기도 새로 만든 것과 같다**(P 138×52, S 380×148, P 380×100, S 380×124 — 켜진 창·꺼진 창 둘 다 동일) → S3 I2 런타임 확인 | `05_restored_1920.jpg` |
| 6 | 시스템 알림 | `ShowSystemNotice("이번 라운드 질문을 모두 사용했습니다.")` → **가운데 회색 말풍선이 아니라 기존 안내 칸 `SessionNoticeText`(노란 글, 화면 가운데)** 에 나온다. `Inter_UI.noticeText` 가 연결돼 있으면 그쪽이 먼저(코드 `ChatManager.cs:945`, 명세가 바꾸지 않은 기존 흐름) → 이 씬에서 `systemMessagePrefab` 은 쓰이지 않는다. 6장 F1 로 브레인에 | `06_system_notice_1920.jpg` |
| 7 | 증거 칩 | 아이템 칸을 누를 때와 같은 두 호출(`ItemInventoryManager.ShowNotice` → `SelectItemForAttack`) → 입력창 왼쪽 알약 **"증거: 소화기"**(109×44). 칩 Button 을 누르면 `ClearSelectedItem` → 첨부 해제·칩 숨김·입력창 폭 636 으로 복귀. 첨부 없을 때는 칩 없이 입력창이 넓다 | `07_chip_attached_1920.jpg`, `08_chip_cleared_1920.jpg` |
| 8 | 녹화 도구 | 발표 모드(`DemoSkip.demoMode`·서버 `DEMO_MODE`)가 꺼져 있어 F8~F11 은 쓰지 않았다(서버 무변경). 코드 경로는 S3 L1 대로 — F8 은 `UpdateSessionInfo(0,0)` 뒤 곧바로 `DismissSuspect` → `HideUI` 로 심문창을 숨기고 다음 착석의 `BeginSession` 이 머리줄을 다시 그린다. F8 없이 보이는 화면은 위 ①~⑦ 과 같다. **F8 직후 머리줄 숫자가 보이는 순간은 녹화 리허설 때 확인** | — |
| 9 | 콘솔 | **이번 작업 에러 0**. 경고는 기존 로그뿐(CanvasMouseController·ItemSlot 아이콘·SuspectManager 바인딩·Inter_Manager 착석). 자동화가 남긴 2건은 작업과 무관: ① 구역 전환과 같은 프레임에 `StartInterrogation` 을 불러 `PlayerController` 초기화 전 NRE(`PlayerController.cs:244`) — 시간 간격을 두고 다시 하니 없음 ② 캡처 도우미의 잘못된 해상도 번호(`Invalid index 1920`) | — |

- 끝나고 **다시 하기**(`GameRestart.RestartGame()`: 용의자 5명 `/api/reset-tension` + `/api/inventory/reset` + 씬 다시 읽기) — 로그 "전체 초기화 완료", `LastError` 비어 있음. 실서버 `/use` 는 부르지 않았다

## 5. 3층 — 사용자 답 (2026-10-15)

| 물은 것 | 답 |
|---|---|
| 대화창 느낌 — 색(시안 B 값)·말풍선 크기(최대 폭 380·여백 20/14 ⚠1)·글꼴(Pretendard Medium 20) | **이대로 좋다** |
| 증거 칩 — 문구 "증거: {이름}"(⚠2), 첨부가 없을 때 칩이 안 보이는 지금 동작(시안 B 는 늘 보임) | **둘 다 지금대로** → 0장 "안 보여도 된다" — 브레인에 넘길 새 작업 없음 |
| (선택) 머리줄 배치 | **괜찮다** |

**사용자 확정값**: 바꾼 값 없음. ⚠1(380·(20, 14))·⚠2("증거: {이름}")·⚠3(시안 B 색)은 명세값 그대로 사용자가 확정했다.

## 6. 브레인에 넘기는 것 (고치지 않음)

| # | 무엇 | 근거 | 제안 |
|---|---|---|---|
| F1 | 시스템 알림이 시스템 말풍선이 아니라 노란 안내 칸으로 나온다 | `ChatManager.ShowSystemNotice` 는 `Inter_UI.ShowNotice` 가 true 면(= `noticeText` 연결) 말풍선을 만들지 않는다. Main_Scene 은 `Inter_UI.noticeText` = `SessionNoticeText`. 그 칸은 입력 잠금 사유(`SetInputLocked`)에도 쓰인다 | 지금대로 두거나(시스템 말풍선 프리팹은 폴백), 대화창 안 회색 말풍선을 원하면 코드·연결 판단(새 작업) |
| F2 | 한글이 낱말 가운데에서 줄바꿈된다("점검/을", "정/신없이") | TMP 3.0.7 의 한글 줄바꿈 규칙은 `TMP Settings`(`Assets/etc/…`) 에 있다 — 이번 범위·편집 허용 밖. 옛 말풍선도 같은 규칙이었다 | 원하면 `TMP Settings` 의 Modern Hangul Line Breaking 을 켜는 작업(전체 TMP 에 영향) |
| F3 | 칩을 눌러 해제해도 아이템 칸은 "선택됨" 으로 남는다 | 칩 → `ChatManager.ClearSelectedItem` 만 부른다. `ItemSlot.currentSelectedSlot`(private static)·`ItemInventoryManager.currentSelectedNotice` 는 그대로 → 다른 아이템을 누르면 "아이템 중복 선택은 불가능합니다" 경고, 5초 뒤 칩 글이 "[소화기](이)가 적용 되었습니다." 로 바뀔 수 있다(코드 판독, 런타임 미확인). **전송 뒤 `ClearSelectedItem` 도 같은 기존 동작**(옛 화면부터) | 같은 아이템 칸을 다시 누르면 풀린다. 고치려면 한지호 `ItemSlot` 쪽(팀원 폴더) 작업 |
| F4 | 남은 질문이 세 곳에 보인다 | 머리줄 부제, 오른쪽 위 `SessionInfoText`("남은 질문 6 · 남은 증거 1"), 왼쪽 위 라운드 UI("1라운드 · 한미녀 심문 중 · 남은 질문 6") | 정리할지 판단(값·숨기기면 다음 통합에서) |

## 7. git — 씬 잡음 분리

- 커밋 `cab298e`(브랜치 `feat/chat-ui-scene`): 13개 파일 — 프리팹 셋(+meta 6, `Chat.meta`), 글꼴(otf·SDF + meta 4), `RoundedRect.png.meta`, `Main_Scene.unity`(+1,455 −261). `Packages/*`·`.vscode/`·`ProjectSettings/`·팀원 폴더·`.cs` 0
- `Main_Scene.unity` 는 `git diff -U0` 105개 hunk 중 85개만 `git apply --cached --unidiff-zero` 로 담았다. 뺀 20개(작업과 무관): URP `UniversalAdditionalLightData` 추가 7개 + `Field.prefab`·`InterragationRoom.prefab` 인스턴스의 `m_AddedComponents` 2개, `SuspectEntrance.hideWhileIdle` 다시 쓰기 5개, TMP 다시 쓰기(`Label`·`Number`) 3개, `BpmPanel` 캔버스 셰이더 채널 1개, 아이템 선택창 가로 스크롤바 오차 2개. 담은 hunk 안의 아이템 창 세로 스크롤바 크기 오차(0.12728427→…29) 한 줄은 원래 값으로 두었다
- 담은 씬은 HEAD 와 같이 **끊긴 로컬 fileID 0개**(HEAD 2,023 → 2,073 오브젝트). 잡음 diff 는 커밋하지 않고 임시 폴더에 백업한 뒤 작업 트리를 되돌렸다
- 미리보기 캡처가 남긴 `InterUI` 캔버스 `planeDistance` 100→10 은 에디터에서 100 으로 되돌려 저장했다(diff 에 없음)

## 8. 정리

| 대상 | 결과 |
|---|---|
| 255 S2·S3 세션 | 머지 전 보관 확인(`[S2] 대화창 메신저형 UNITY-255`·`[S3] UNITY-255 대화창 메신저 검증` 모두 isArchived) |
| 255 S3 워크트리 | 앱이 정리 — `git worktree list` 에 없음 |
| 로컬·원격 `feat/unity-255-chat-ui` | #449 `--delete-branch` 로 삭제됨(로컬·원격 모두 없음) |
| `docs/s3-chat-ui` | 로컬·원격 모두 없음 |
| 원격 `feat/chat-ui-scene` | #486 머지 때 삭제(사용자 머지 대기) — 로컬 브랜치도 그 뒤 정리 |
| 메인 트리 | `main` 으로 되돌림(그 뒤 다음 통합 세션이 사용 중) |

지우지 않은 것: 이 세션의 cwd(`nervous-hofstadter-2dc1dd`), 브레인 워크트리, 열린 다른 세션의 cwd.

## 문서 영향

- `Docs/202_interrogation.md` 1장 `ChatManager` 행 — 말풍선은 프리팹 루트의 `ChatBubble` 로 채운다(없으면 옛 방식), 용의자 말풍선·대화 복원에 `Resources/SuspectPortraits/<id>` 초상화, `ShowSystemNotice` 는 안내 칸이 없을 때만 `systemMessagePrefab`(없으면 `aiMessagePrefab`), 머리줄 `headerAvatar`·`headerName`·`headerSub`(이름은 `GET /api/suspects` 의 `name`, 부제 "{라운드}라운드 · 남은 질문 {n}"), 증거 문구 "증거: {이름}" + 칩(문구 또는 바로 위 부모의 Button)을 누르면 `ClearSelectedItem`. 공개 필드 넷(`systemMessagePrefab`·`headerAvatar`·`headerName`·`headerSub`) 추가
- `Docs/202_interrogation.md` 1장 — **`ChatBubble` 행 신규**: 말풍선 하나, `Set(text, sprite)`·`SetText(text)`, 최대 폭 380·여백 (20, 14), 폭 = 글 폭 + 여백, 초상화 없으면 동그라미(마스크 부모째) 숨김
- `Docs/202_interrogation.md` 프리팹 표(96줄 `Player_Message.prefab`, `AI_Message.prefab`) → **`Assets/Jeong/Prefabs/Chat/ChatBubble_Player`·`ChatBubble_Suspect`·`ChatBubble_System`**(3-2 구조). 대화창은 `InterUI/InterPanel/Scroll View` 의 머리줄·입력줄(증거 칩 = `NoticeBox`) 구조
- `Docs/201_common.md` 클래스 표(206줄 `ChatManager` 근처) — `ChatBubble`(Jeong) 한 줄. 1장 UI 줄(13줄)·폰트 규약(219~) — **`Pretendard-Medium SDF`(Static, 11,712자, 말풍선 본문·입력창 전용) 추가**, 폰트 에셋 Static 규칙이 둘 다에 적용
- `Docs/Planning/남은작업_2026-10-27.md` A-6b — 통합 완료(#449 머지, 씬 #486 사용자 머지 대기), 사용자 3층 확정, 후속 F1~F4 는 브레인 판단

Jira 반영용: **UNITY-255** — 완료 전이는 브레인.
