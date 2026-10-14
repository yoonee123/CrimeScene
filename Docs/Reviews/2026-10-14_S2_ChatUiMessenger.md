# S2 구현 보고: 심문 대화창 메신저형 — ChatBubble·머리줄·시스템 알림·증거 칩 (UNITY-255)

- 작성: `[S2]` 세션, 2026-10-14
- 입력: `Docs/Specs/Chat_UI_Messenger.md` (origin/main `e94eeff`, PR #444 — 이 브랜치의 분기점), 기준 그림 `Docs/Specs/images/Chat_UI_Options.svg` 의 **B**
- 브랜치: `feat/unity-255-chat-ui`
- 바꾼 파일
  - `Assets/Jeong/Scripts/ChatBubble.cs` (신규) + Unity 가 만든 `ChatBubble.cs.meta`
  - `Assets/Jeong/Scripts/ChatManager.cs` (수정)
  - `Assets/Jeong/Image/Chat/RoundedRect.png` (신규) + Unity 가 만든 `RoundedRect.png.meta`·`Assets/Jeong/Image/Chat.meta` — 가져오기 설정은 기본값 그대로(텍스트 편집 안 함, 5장)
  - 이 보고서
- 씬·프리팹·`.meta` 텍스트·한지호 폴더(옛 말풍선·대화창 프리팹)·다른 팀원 폴더·`Server/`: 바꾸지 않음
- ⚠ 값(최대 폭 380·여백 (20, 14)·칩 문구 "증거: {이름}")은 명세 제안값 그대로. 색은 S2 범위 밖(프리팹 = 통합)

## 1. 바꾼 것

### 1-1. `ChatBubble.cs` (신규, 말풍선 프리팹 루트에 붙음)

- 필드(명세 3장 그대로, `[SerializeField] private` + `[Tooltip]`): `TMP_Text body`, `Image avatar`(선택), `RectTransform bubble`, `LayoutElement bubbleLayout`, `float maxWidth = 380f` ⚠1, `Vector2 padding = (20, 14)` ⚠1
- `Set(string text, Sprite avatarSprite)` — 초상화를 먼저 정하고 본문을 넣는다. 초상화가 없으면 동그라미를 숨긴다
- `SetText(string text)` — 본문만 바꾸고 폭을 다시 맞춘다
- 폭 맞추기 `FitWidth` — `body.GetPreferredValues(text, maxWidth − padding.x×2, 0)` 로 글 폭을 재서 `bubbleLayout.preferredWidth` 를 정한다(높이도 같이, 2장 판단 3)
- 다른 컴포넌트·씬을 찾지 않는다. 자기 필드(`body`·`avatar`·`bubble`·`bubbleLayout`)만 만진다

### 1-2. `ChatManager.cs`

- 필드 넷(모두 선택, `public` — 기존 UI 필드 꼴): `systemMessagePrefab`, `[Header("머리줄")] headerAvatar`·`headerName`·`headerSub`
- 상수 둘: `SuspectsEndpoint = "/api/suspects"`, `PortraitResourceFolder = "SuspectPortraits"`
- 상태: 초상화 캐시, 표시 이름 사전, 이름 조회 코루틴 핸들, 증거 칩 버튼
- `Start`(신규) — 머리줄 한 번 그리기 + 이름 조회. `OnDisable`(신규) — 이름 조회 핸들만 지운다(꺼지면 코루틴이 멈추므로 다음에 다시 받게)
- `CreateMessage` — 세 번째 인자 `Sprite avatarSprite = null` 추가. 루트에 `ChatBubble` 이 있으면 `Set`, 없으면 지금처럼 첫 `TextMeshProUGUI`
- `UpdateBubbleText` — `ChatBubble` 이 있으면 `SetText`, 없으면 지금처럼
- 용의자 말풍선을 만드는 세 곳에 초상화: "음. . ." 대기 말풍선, `ShowOrUpdateAiBubble` 의 새로 만들기, `RestoreConversation`
- `ShowSystemNotice` — `systemMessagePrefab` 이 있으면 그것, 없으면 지금처럼 `aiMessagePrefab`(초상화 없음)
- 머리줄 `RefreshHeader` / `HeaderSubText` / `DisplayNameOf` / `FetchSuspectNamesIfNeeded` / `FetchSuspectNamesRoutine` / `LoadPortrait` 신규
- 증거 칩: 문구 `"[첨부된 물증: {itemName}]"` → **`"증거: {itemName}"`** ⚠2. `WireAttachedItemChip`·`SetAttachedItemChipVisible` 신규
- 전송·잠금·라운드·생각 중 말풍선 흐름·타임아웃·기록: 바꾸지 않음(호출 자리에 인자만 더함)

## 2. 명세 → 시나리오와 코드 위치

줄 번호는 이 브랜치 기준.

### 2-1. `ChatBubble` (명세 3장) — `ChatBubble.cs`

| # | 때 | 동작 | 코드 위치 |
|---|---|---|---|
| 1 | `Set(text, 초상화 있음)` | 초상화를 넣고 동그라미를 보인 뒤 본문·폭 | `:31~35`, `:46~56` |
| 2 | `Set(text, null)` | 동그라미를 숨긴다. 초상화 Image 의 부모가 원형 마스크(`Mask`/`RectMask2D`)이고 루트·배경 판이 아니면 **그 부모째** 숨긴다 — 빈 회색 동그라미가 남지 않게 | `:54~55`, `:59~68` |
| 3 | `avatar` 비어 있음(내 질문·시스템 말풍선) | 초상화 처리를 건너뛴다 | `:48` |
| 4 | `SetText(text)` ("음. . ." → 답) | 본문만 바꾸고 폭을 다시 맞춘다(초상화는 그대로) | `:38~44` |
| 5 | 짧은 글 | 말풍선 폭 = 글 폭(올림 + 1px) + 좌우 여백 → 짧은 말풍선 | `:77~85` |
| 6 | 긴 글 | 글 폭이 `maxWidth − 여백×2` 에 막혀 그 폭에서 줄바꿈, 말풍선 폭 = `maxWidth` | `:77~81` |
| 7 | 높이 | 정한 폭에서 다시 잰 글 높이 + 위아래 여백 | `:82`, `:86` |
| 8 | 크기 반영 | `bubbleLayout.preferredWidth/Height`(있으면) + `bubble` 크기 직접. 부모 레이아웃 그룹이 있으면 같은 값으로 다시 덮는다 | `:87~95` |
| 9 | `body` 가 `bubble` 바로 아래 자식이고 `bubble` 에 레이아웃 그룹이 없음 | 처음 한 번 `body` 를 늘림 앵커 + 안쪽 여백 = `padding` 으로 맞춘다(여백 값이 이 컴포넌트 한 곳에만 있게). 레이아웃 그룹이 있으면 건드리지 않는다 | `:98~111` |
| 10 | `body` 비어 있음 | 아무것도 안 한다 | `:40` |
| 11 | 다른 컴포넌트·씬 탐색 | 없음(`Find*`·`GetComponentInParent` 없음) | 파일 전체 |

### 2-2. `ChatManager` (명세 4장) — `ChatManager.cs`

| # | 명세 | 때 | 동작 | 코드 위치 |
|---|---|---|---|---|
| 1 | 4-1 | 말풍선 생성, 프리팹 루트에 `ChatBubble` 있음 | `ChatBubble.Set(글, 초상화)` | `:1339~1357` |
| 2 | 4-1 | 말풍선 생성, 옛 프리팹(`ChatBubble` 없음) | 지금처럼 첫 `TextMeshProUGUI` 에 글(폴백) | `:1349~1356` |
| 3 | 4-1 | 글 바꾸기("음. . ." → "그거는요 . . ." → 답, 시스템 알림 재사용) | `ChatBubble` 있으면 `SetText`, 없으면 지금처럼 | `:1302~1322` (부르는 곳 `:577`, `:697`, `:950`) |
| 4 | 4-1·4-2 | 대화 복원(용의자 전환 `:179`) | 용의자 말풍선에 **그 용의자** 초상화, 내 질문은 초상화 없음 | `:1377~1389` |
| 5 | 4-2 | "음. . ." 대기 말풍선 | 보낸 용의자 초상화 | `:546` |
| 6 | 4-2 | 대기 말풍선이 없거나 파괴돼 답 말풍선을 새로 만듦 | 지금 용의자 초상화(부르는 곳은 모두 지금 용의자일 때만 부른다) | `:1325~1335` |
| 7 | 4-2 | 초상화 읽기 | `Resources.Load<Sprite>("SuspectPortraits/" + id)`, 용의자별 한 번(없는 것도 null 로 캐시 — 수첩과 같은 방식) | `:1064~1073` |
| 8 | 4-3 | 시스템 알림(`ShowSystemNotice`), `systemMessagePrefab` 있음 | 그 프리팹으로(초상화 없음). 안내 영역이 있으면 지금처럼 안내 영역 먼저 | `:942~954` |
| 9 | 4-3 | `systemMessagePrefab` 비어 있음 | 지금처럼 `aiMessagePrefab` — `ChatBubble` 이 있는 새 용의자 프리팹이면 초상화 null 이라 동그라미 숨김 | `:953` |
| 10 | 4-4 | 용의자 전환 | 머리줄 초상화·이름·부제 다시 그림 + 이름 미수신이면 조회 | `:187~188` |
| 11 | 4-4 | 남은 질문이 바뀔 때(`ApplySessionCounters`, 지금 용의자만) | 머리줄 다시 그림. 처음 고른 용의자가 기본값(`beautiful`)과 같아 `SetCurrentSuspect` 가 일찍 돌아오는 경우도 여기서 채워진다 | `:975~985` |
| 12 | 4-4 | 부제 | `"{RoundState.Instance.Round}라운드 · 남은 질문 {questionsLeft}"`. `RoundState` 가 없으면 라운드 부분, 남은 질문을 아직 모르면(-1) 질문 부분을 뺀다 | `:1007~1015` |
| 13 | 4-4 | 이름 | `GET /api/suspects` 의 `name`(2장 판단 1). 아직 못 받았거나 목록에 없으면 `suspect_id` 를 임시로 | `:1018~1022`, `:1031~1061` |
| 14 | 4-4 | 이름 조회 실패 | 경고 한 줄, 머리줄은 id. 다음 용의자 전환 때 다시 시도 | `:1025~1029`, `:1053~1056` |
| 15 | 4-4 | 머리줄 필드가 비어 있음(옛 프리팹) | 그 칸은 건너뛴다. `headerName` 이 비어 있으면 이름 조회 요청도 보내지 않는다 | `:993~1004`, `:1027` |
| 16 | 4-4 | 머리줄 초상화 없음 | `headerAvatar.enabled = false`(수첩 상세 초상화와 같은 처리) | `:995~1000` |
| 17 | 4-5 | 증거 첨부 | 칩 문구 `"증거: {itemName}"` ⚠2, 칩 보임 | `:491`, `:493` |
| 18 | 4-5 | 칩 누름 | **`ClearSelectedItem()`** — `attachedItemText` 자신이나 **바로 위 부모**의 `Button` 에 `Awake` 에서 붙인다(2장 판단 2) | `:343`, `:515~525` |
| 19 | 4-5 | 첨부 해제(칩·같은 아이템 다시 누름·전송 뒤·용의자 전환) | 문구를 비우고 숨김 + 칩 버튼이 부모이면 칩도 숨김(2장 판단 2) | `:499~511`, `:529~533` |
| 20 | 4-5 | 옛 화면(문구의 부모 `NoticeBox` 에 Button 없음) | 칩 버튼 null → 클릭 연결·칩 숨김 둘 다 없음. 문구만 바뀐다 | `:518~524` |
| 21 | 4-6 | 전송·잠금·라운드·생각 중 말풍선·타임아웃·기록 | 그대로. diff 는 위 자리의 인자 추가·분기·새 메서드뿐 | diff 전체 |

## 3. 판단한 것

1. **표시 이름 출처 = 서버 `GET /api/suspects` 의 `name`.** 용의자 선택 창(한지호 `SuspectManager.cs:172` `nameTxt.text = suspect.name`)과 수첩 용의자 탭(`SuspectNotebookTab.cs:235` `row.name`)이 둘 다 이 응답의 `name` 을 보여 준다 — 이미 있는 출처는 이것 하나다(`RoundBreakPanel` 의 `suspectNames` 는 인스펙터 배열, 비어 있으면 탭 글자를 쓰는 지역 대체). 두 곳 모두 public API 로 이름을 내주지 않으므로(한지호 폴더는 고치지 않는다) `ChatManager` 가 같은 주소(자기 `serverBaseUrl`)로 한 번 받아 사전에 둔다 — `SuspectSelectRoundGate`·`SuspectNotebookTab` 이 각자 받는 것과 같은 방식. 받기 전·실패 때는 명세대로 `suspect_id` 를 임시로 쓴다. `headerName` 이 비어 있으면 요청도 보내지 않는다
2. **칩 클릭 연결 = 코드에서 바로 위 부모까지만 찾아 붙인다.** 인스펙터 OnClick 은 통합이 프리팹 덮어쓰기로 다시 걸어야 하고 빠뜨리기 쉽다. 반대로 `GetComponentInParent` 로 끝까지 올라가면 옛 화면에서 상관없는 버튼에 붙을 수 있어, **문구 자신 또는 바로 위 부모**만 본다. 옛 씬(`Main_Scene`)의 문구 부모는 Button 이 없는 `NoticeBox`(Image 만)라 옛 화면에서는 아무 연결도 생기지 않는다. 다른 동작(아이템 창 열기 등)은 만들지 않았다
   - **칩 숨김을 더했다**: 칩 버튼이 문구의 부모(알약 판 + 글자 자식 구조 — Image 와 TMP 는 한 오브젝트에 같이 둘 수 없어 이 구조가 된다)이면 첨부 해제 때 칩도 함께 숨기고 첨부 때 보인다. 지금처럼 문구만 숨기면 빈 알약이 남기 때문이다. 시안 B 의 그림 설명("칩을 누르면 아이템 선택창")과 달리 명세 4-5 는 칩 = 첨부 표시·누르면 해제이므로 **첨부가 없을 때 칩은 보이지 않는다.** 통합 3층에서 "첨부 없을 때도 '증거' 자리를 보이게" 를 원하면 브레인 판단으로 넘긴다
3. **말풍선 높이도 계산한다.** 명세는 폭만 적었지만, 폭을 정한 뒤 그 폭에서 다시 잰 글 높이 + 위아래 여백을 `preferredHeight` 로 함께 넣는다. 레이아웃 그룹 구성에 따라 높이가 0 이나 옛 값으로 남는 일을 막는다. 폭은 잰 값을 올림 + 1px — 잰 폭 그대로면 소수점 차이로 마지막 낱말이 다음 줄로 넘어갈 수 있다
4. **여백은 `ChatBubble` 한 곳에서.** `body` 가 `bubble` 바로 아래 자식이고 `bubble` 에 레이아웃 그룹이 없으면 `body` 를 늘림 앵커 + `padding` 으로 맞춘다. 폭 계산의 여백과 실제 여백이 어긋나지 않게 하려는 것이다. 통합이 `bubble` 에 레이아웃 그룹을 두면 손대지 않는다(그때는 그 그룹의 여백을 `padding` 과 같게 맞춰야 한다 — 4장)
5. **동그라미 숨김 규칙.** 동그라미는 보통 "원형 마스크(Knob + Mask) → 초상화 Image" 구조라 초상화 Image 만 끄면 회색 원이 남는다. 그래서 부모가 마스크이면 부모째 숨긴다. 필드를 새로 늘리지 않았다
6. **머리줄은 `ApplySessionCounters` 에서 통째로 다시 그린다.** 명세는 부제만 그 자리에서 바꾸라 했지만, 처음 고른 용의자가 기본값 `currentSuspectId`("beautiful")와 같으면 `SetCurrentSuspect` 가 일찍 돌아와 이름·초상화가 채워질 기회가 없다. 착석 뒤 `BeginSession` 응답이 `ApplySessionCounters` 를 부르므로 거기서 셋 다 채운다. `RoundState.OnChanged` 구독은 하지 않았다 — 라운드는 쉬는 시간에만 바뀌고 다음 착석 때 다시 그려진다
7. **안내 말풍선(`ShowGuidance` 의 대체 경로)은 지금처럼 용의자 말풍선.** 명세 4-3 은 `ShowSystemNotice` 만 시스템 프리팹으로 옮기라 했다. 안내 영역(`Inter_UI.noticeText`)이 연결돼 있으면 이 경로는 쓰이지 않는다. 대기 말풍선을 안내로 바꾸는 경우 그 말풍선에 이미 초상화가 있다
8. `.meta` 는 Unity 가 배치모드 임포트로 만든 것을 그대로 커밋한다(GUID 고정 — 통합이 가져오기 설정만 바꾸면 된다). 텍스트로 편집하지 않았다

## 4. 통합 메모 (명세 6장 — 통합 몫)

### 4-1. `RoundedRect.png` 가져오기 설정 (에디터에서)

- 지금은 기본값(`textureType: 0` Default, 테두리 0). **Texture Type = Sprite (2D and UI), Sprite Mode = Single, Border = 22 / 22 / 22 / 22**, Mesh Type = Full Rect, Wrap = Clamp. 압축은 None 이나 High Quality 권장(64×64 라 작다)
- 말풍선·입력창·칩에 같은 그림: Image Type = **Sliced**, Fill Center 켬. 말풍선 높이가 44 px 보다 작아지는 칩·한 줄 말풍선은 `Pixels Per Unit Multiplier` 로 모서리 반지름을 맞춘다(시안: 말풍선 18, 입력창·칩 22~24 — 22 px 그림이므로 18 이면 약 1.22)

### 4-2. 말풍선 프리팹 구조 (권장 — `Assets/Jeong/Prefabs/Chat/`)

```
ChatBubble_Suspect (RectTransform, ChatBubble, HorizontalLayoutGroup: 왼쪽 위 정렬, spacing 8, Control Child Size W/H 켬, Force Expand 끔)
├─ AvatarMask (Image: Knob 또는 원형, Mask, LayoutElement 28×28)   ← 동그라미
│   └─ Avatar (Image: 초상화, Preserve Aspect)                      ← ChatBubble.avatar
└─ Bubble (Image: RoundedRect Sliced #1B3A54, LayoutElement)        ← ChatBubble.bubble / bubbleLayout
    ├─ Border (선택: Image RoundedRect Sliced #2E5877, 테두리만 — Fill Center 끔)
    └─ Body (TextMeshProUGUI)                                        ← ChatBubble.body
```

- `ChatBubble_Player`: 위에서 Avatar 쪽을 빼고, HorizontalLayoutGroup 정렬 = **오른쪽 위**, Bubble 색 `#2A7193`, 글 흰색
- `ChatBubble_System`: HorizontalLayoutGroup 정렬 = **가운데 위**, Bubble 은 투명 또는 아주 옅게, Body 작은 회색 글·가운데 정렬. `maxWidth` 는 넓게(예: 480) 해도 된다 — 그 프리팹의 인스펙터 값만 바꾼다
- **Body 조건**: 줄바꿈(Wrapping) 켬, Auto Size 끔, Extra Settings 의 Margins 0. `Body` 를 **Bubble 의 바로 아래 자식**으로 두고 **Bubble 에는 레이아웃 그룹을 두지 않는다** — `ChatBubble` 이 Body 를 `padding` 만큼 안쪽에 맞춘다(3장 판단 4). Bubble 에 레이아웃 그룹을 둘 거면 그 Padding 을 `padding` 과 같은 (좌우 20, 위아래 14)로 맞춘다
- 테두리(`#2E5877`)는 같은 RoundedRect 를 Fill Center 끈 Sliced 로 Bubble 자식(Body 앞)에 늘려 두거나, Bubble 에 `Outline` 컴포넌트(1.5 px)를 붙인다. Border 오브젝트를 둘 때는 Body 보다 **위(먼저)** 에 두어야 글 뒤에 깔린다
- 대화 목록 `content` 의 VerticalLayoutGroup: Control Child Size W/H 켬, Child Force Expand Width 켬·Height 끔(줄은 전체 폭, 말풍선은 줄 안에서 정렬). 간격·여백은 시안 B(말풍선 사이 약 16 px, 좌우 16 px)
- 옛 프리팹(한지호 `player_Message1`·`Ai_Message1`)은 지우지 않는다 — 씬 덮어쓰기에서 참조만 새 프리팹으로

### 4-3. `ChatManager` 연결 (씬 덮어쓰기)

- `playerMessagePrefab` ← `ChatBubble_Player`, `aiMessagePrefab` ← `ChatBubble_Suspect`, `systemMessagePrefab` ← `ChatBubble_System`
- 머리줄: 위쪽 "대화창" 제목 판 자리에 원형 초상화(`headerAvatar` — 원형 마스크 아래 Image), 이름(`headerName`, 기존 Black 글꼴 20), 부제(`headerSub`, 작은 글 `#8FB3CC`). 비워 두면 아무것도 안 한다
- **증거 칩**: `attachedItemText` 를 입력창 왼쪽으로 옮기되 **"알약 판(Image RoundedRect Sliced #183449 + Button) → 그 아래 자식 `attachedItemText`"** 구조로. 판에 Button 이 있으면 코드가 Awake 에서 `ClearSelectedItem` 을 붙이고, 첨부가 없을 때 판째 숨긴다(3장 판단 2) — **인스펙터 OnClick 은 걸지 않는다**(두 번 불러도 해가 없지만 불필요). 판에 ContentSizeFitter(가로 Preferred) + HorizontalLayoutGroup(좌우 여백 14)을 두면 글 길이에 맞는다
- 입력창 안내 문구 "질문을 입력하세요…", 전송 버튼 원형(화살표) — 코드와 무관, 씬에서
- Play 확인 ③·⑤: 용의자 5명 초상화가 `Assets/Resources/SuspectPortraits/` 에 있다(수첩과 같은 파일). 머리줄 이름은 서버 이름(예: 한미녀)이고, 서버가 안 되면 `beautiful` 같은 id 가 보인다(의도된 임시)
- Play 확인 ⑦: 문구가 "증거: {이름}" 으로 바뀌었다. 플레이어 말풍선의 `"[증거 제시: …]"` 문구는 그대로다(명세 범위 밖)

### 4-4. 글꼴

- Pretendard Medium 은 명세 6장대로 통합이 사용자 승인 뒤 받는다. 코드와 무관 — 프리팹의 Body·입력창 글꼴만

## 5. 그림 만든 방법

`RoundedRect.png` — 64 × 64, 흰색(RGB 255) + 알파 = 픽셀 덮임 비율(16 × 16 슈퍼샘플링 안티앨리어싱), 모서리 반지름 22 px, 8비트 RGBA, 392 바이트. 표준 라이브러리만 쓰는 스크립트로 만들었다(`python -I make_rounded_rect.py Assets/Jeong/Image/Chat/RoundedRect.png`). 확인: 모서리 (0,0) 알파 0, 변 가운데·중심 255, 첫 줄은 x = 15 에서 차오르기 시작해 x = 21 에서 255, 대각선은 6 px 째가 150(원호 45° 지점 22 − 22/√2 ≈ 6.4 와 맞음).

```python
"""둥근 사각형 흰색 PNG (UNITY-255, Docs/Specs/Chat_UI_Messenger.md 5장).

64 x 64, 모서리 반지름 22 px, 흰색(RGB 255) + 알파 = 픽셀 덮임 비율(16 x 16 슈퍼샘플링 안티앨리어싱).
표준 라이브러리(zlib, struct)만 쓴다. 사용: python make_rounded_rect.py <출력 경로>
"""
import math
import struct
import sys
import zlib

SIZE = 64
RADIUS = 22.0
SAMPLES = 16  # 한 변당 표본 수 (픽셀당 256 표본)


def inside(x, y):
    """(x, y) 가 [0, SIZE] 정사각형 안의 반지름 RADIUS 둥근 사각형 안인가 (부호 거리 <= 0)"""
    half = SIZE / 2.0
    qx = abs(x - half) - (half - RADIUS)
    qy = abs(y - half) - (half - RADIUS)
    outside = math.hypot(max(qx, 0.0), max(qy, 0.0))
    return outside + min(max(qx, qy), 0.0) - RADIUS <= 0.0


def coverage(px, py):
    hits = 0
    for sy in range(SAMPLES):
        for sx in range(SAMPLES):
            if inside(px + (sx + 0.5) / SAMPLES, py + (sy + 0.5) / SAMPLES):
                hits += 1
    return hits / float(SAMPLES * SAMPLES)


def png_chunk(kind, data):
    body = kind + data
    return struct.pack(">I", len(data)) + body + struct.pack(">I", zlib.crc32(body) & 0xFFFFFFFF)


def main(path):
    rows = bytearray()
    for py in range(SIZE):
        rows.append(0)  # 필터 없음
        for px in range(SIZE):
            alpha = int(round(coverage(px, py) * 255))
            rows += bytes((255, 255, 255, alpha))

    ihdr = struct.pack(">IIBBBBB", SIZE, SIZE, 8, 6, 0, 0, 0)  # 8비트 RGBA
    png = b"\x89PNG\r\n\x1a\n" + png_chunk(b"IHDR", ihdr) + png_chunk(b"IDAT", zlib.compress(bytes(rows), 9)) + png_chunk(b"IEND", b"")
    with open(path, "wb") as f:
        f.write(png)


if __name__ == "__main__":
    main(sys.argv[1])
```

동그라미(초상화)는 새로 만들지 않았다 — Unity 기본 `Knob` + `Mask` 로 충분하다.

## 6. 검증

- 디스크: 배치모드 전 `Get-PSDrive C` 여유 **119.40 GB**(기준 10 GB 이상)
- 배치모드 컴파일: `Unity.exe(2022.3.62f3) -batchmode -quit -nographics -projectPath <워크트리> -logFile <스크래치>/compile.log`, `Wait-Process` 로 종료까지 기다림 → **`error CS` 0**, `*** Tundra build success (3.83 seconds), 10 items updated`, `Exiting batchmode successfully now!`, return code 0
- 새 멤버가 `Library/ScriptAssemblies/Assembly-CSharp.dll` 에 들어 있음: `ChatBubble`, `FetchSuspectNamesRoutine`, `WireAttachedItemChip`, `SetAttachedItemChipVisible`, `RefreshHeader`, `systemMessagePrefab`, `headerSub` 모두 확인
- 임포트가 바꾼 무관한 파일 `.vscode/settings.json`(`dotnet.defaultSolution` 이 워크트리 이름으로 바뀜)은 `git restore` 로 되돌렸다
- 런타임 동작(말풍선 폭·초상화·머리줄·칩)은 워크트리에 에디터·프리팹이 없어 확인하지 못했다 — 통합 Play 확인 ①~⑨(명세 6장)로 본다. 옛 프리팹 폴백은 코드 경로로 확인(2-2 #2·#3·#9·#15·#20)

## 7. 열린 것

- 칩이 첨부 없을 때 보이지 않는 것(3장 판단 2)이 시안 B 그림과 다르다 — 3층에서 사용자가 원하면 브레인 판단
- 머리줄 이름은 서버 이름을 받기 전 아주 잠깐 id 일 수 있다(`Start` 에서 바로 요청하므로 보통 선택 창을 고르기 전에 끝난다)

## 문서 영향

- `Docs/202_interrogation.md` 1장 `ChatManager` 행 — 말풍선은 프리팹 루트의 `ChatBubble` 로 채운다(없으면 옛 방식), 용의자 말풍선·대화 복원에 `Resources/SuspectPortraits/<id>` 초상화, `ShowSystemNotice` 는 `systemMessagePrefab`(없으면 `aiMessagePrefab`), 머리줄 `headerAvatar`·`headerName`·`headerSub`(이름은 `GET /api/suspects` 의 `name`, 부제 "{라운드}라운드 · 남은 질문 {n}"), 증거 문구 "증거: {이름}" + 칩(문구나 바로 위 부모의 Button)을 누르면 `ClearSelectedItem`. 공개 필드 넷 추가
- `Docs/202_interrogation.md` 1장 — **`ChatBubble` 행 신규**: 말풍선 하나, `Set(text, sprite)`·`SetText(text)`, 최대 폭 380·여백 (20, 14) ⚠, 폭 = 글 폭 + 여백, 초상화 없으면 동그라미(마스크 부모째) 숨김
- `Docs/202_interrogation.md` 프리팹 표(`Player_Message.prefab`, `AI_Message.prefab` 줄) — 통합이 새 프리팹 `Assets/Jeong/Prefabs/Chat/ChatBubble_Player`·`_Suspect`·`_System` 을 만든 뒤 그 이름으로(통합 보고서에서 확정)
- `Docs/201_common.md` 클래스 표(`ChatManager` 줄 근처) — `ChatBubble`(Jeong) 한 줄 추가
