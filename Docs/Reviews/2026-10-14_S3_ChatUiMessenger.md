# S3 검증 보고: 심문 대화창 메신저형 — ChatBubble·머리줄·시스템 알림·증거 칩 (UNITY-255)

- 작성: `[S3]` 세션, 2026-10-14
- 대상: PR #449 `feat/unity-255-chat-ui` — **검증 head `70b86484b9f381330b18e19814883a4c6cbe46f7`** (`gh pr view 449 --json headRefOid` 와 같음, S2 보고 head `70b8648`)
- 입력: 명세 `Docs/Specs/Chat_UI_Messenger.md`(origin/main), 기준 그림 `Docs/Specs/images/Chat_UI_Options.svg` B, S2 보고서 `Docs/Reviews/2026-10-14_S2_ChatUiMessenger.md`(PR 브랜치). 참고 `Assets/Jeong/Scripts/DemoSkip.cs`·`Inter_Manager.cs`·`RoundState.cs`, `Assets/Jiho/Scripts/SuspectManager.cs`, `Server/index.js`, TMP 3.0.7 소스(`Library/PackageCache/com.unity.textmeshpro@3.0.7`)
- 방법: 워크트리에서 PR head 를 detached 로 체크아웃해 배치모드 컴파일, base(`e94eeff`) 대비 diff 줄 단위 대조, `Main_Scene.unity` 의 증거 문구 부모 사슬을 YAML 로 펼쳐 확인(씬 직속 오브젝트라 프리팹 함정 없음), TMP 소스로 폭 계산 동작 확인, PNG 바이트 해석. 에디터·프리팹이 없어 런타임 화면은 보지 못했다 — 통합 Play ①~⑨ 로 본다

## 판정: **통과**

명세 3장(`ChatBubble`)·4장(`ChatManager` 1~6)이 모두 구현돼 있다. 컴파일 `error CS` 0·`warning CS` 0. **옛 프리팹(ChatBubble 없음) 경로는 main 과 같은 결과**다 — `CreateMessage`·`UpdateBubbleText`·대화 복원·시스템 알림 모두 옛 분기가 글자 하나 다르지 않게 남아 있고, 새 필드가 비어 있는 지금 씬에서는 머리줄·이름 조회·칩 연결이 아무것도 하지 않는다. 바뀌는 것은 명세가 정한 증거 문구("증거: {이름}" ⚠2) 하나다. 브레인이 받아들인 S2 판단 8건은 명세 2장·4장을 해치지 않는다. 범위는 `Assets/Jeong/` 의 스크립트 둘·그림 하나(+`.meta`)·보고서뿐이다. 발견은 **낮음 1건·정보 4건**이고 고칠 것은 없다.

## 1. 범위 (볼 것 7)

| 확인 | 결과 |
|---|---|
| `git diff --stat origin/main...70b8648` | `Assets/Jeong/Image/Chat.meta`(+8), `Assets/Jeong/Image/Chat/RoundedRect.png`(392 B)·`.png.meta`(+127), `Assets/Jeong/Scripts/ChatBubble.cs`(+112)·`.cs.meta`(+11), `Assets/Jeong/Scripts/ChatManager.cs`(+197 −10), `Docs/Reviews/2026-10-14_S2_ChatUiMessenger.md`(+215). **이것뿐** |
| 씬·프리팹·팀원 폴더·`Assets/Main`·`Server/` | 0 |
| `.meta` | Unity 가 만든 기본값(`textureType: 0`, `spriteBorder` 0). 이 워크트리의 배치모드 임포트 뒤에도 `git status` 에 `.meta` 변경이 없다 — Unity 가 다시 쓰려 하지 않는 값이다. 가져오기 설정은 명세 5장대로 통합 몫 |
| 줄바꿈 | 저장소 기준 `ChatManager.cs`·`ChatBubble.cs` 모두 LF, UTF-8 BOM 없음 — `Assets/Jeong/Scripts/*.cs` 33개와 같다(`git ls-files --eol`) |
| 직렬화 | 기존 필드 이름·타입 변경 없음. 추가만: `systemMessagePrefab`, `headerAvatar`·`headerName`·`headerSub`(모두 `public`, 비어 있으면 기존 씬 값 그대로 null) |
| 최신 main(`f43b406`)과 병합 | `git merge-tree --write-tree origin/main 70b8648` 충돌 없음. base 뒤 main 의 `.cs` 변경 중 `ChatManager` 를 부르는 줄 0, `class ChatBubble` 은 PR 에만 있다 |
| base 뒤 main 의 `Main_Scene.unity`(+219) | FadeCanvas·FadeImage 추가뿐. 증거 문구(`1661870915`)·`NoticeBox`(`1012371342`)·ChatManager 프리팹 인스턴스 덮어쓰기에 닿지 않는다(아래 4장 판독이 main 에서도 같다) |
| 열린 PR 과 파일 겹침 | #440(`Field_room_press02`)과 겹침 0. 진행 중 UNITY-256 은 명세상 새 에디터 스크립트 `Assets/Jeong/Editor/ProjectAudit.cs` 하나라 겹치지 않는다(원격 브랜치 아직 없음) |

## 2. 배치모드 컴파일 (볼 것 1)

- 띄우기 전 `Get-PSDrive C` 여유 **119.35 GB**(기준 10 GB 이상)
- `Unity.exe(2022.3.62f3) -batchmode -quit -nographics -projectPath <워크트리> -logFile <스크래치>/compile_70b8648.log`, `Wait-Process` 로 종료까지
- `[644/652] Csc Library/Bee/artifacts/1900b0aE.dag/Assembly-CSharp.dll (+2 others)` — 캐시 히트가 아닌 실제 컴파일 → `*** Tundra build success (2.66 seconds), 10 items updated` → `Exiting batchmode successfully now!`, return code 0
- **`error CS` 0건, `warning CS` 0건**
- `Library/ScriptAssemblies/Assembly-CSharp.dll`(10:49 갱신)에 `ChatBubble`·`FitWidth`·`FitBodyInsideBubble`·`FetchSuspectNamesRoutine`·`WireAttachedItemChip`·`SetAttachedItemChipVisible`·`RefreshHeader`·`HeaderSubText`·`LoadPortrait`·`systemMessagePrefab`·`headerAvatar`·`headerSub`·`SuspectNameRow` 모두 들어 있다
- 임포트가 바꾼 무관한 `.vscode/settings.json` 은 `git restore` 로 되돌렸다

## 3. 옛 프리팹(ChatBubble 없음) 폴백 — main 과 줄 단위 대조 (볼 것 2)

지금 씬의 `playerMessagePrefab`·`aiMessagePrefab` 은 한지호 `player_Message1`·`Ai_Message1`(`Main_Scene.unity` 덮어쓰기)이고 `ChatBubble` 은 새 스크립트라 이 프리팹들에 없다 → `GetComponent<ChatBubble>()` 는 항상 null.

| 경로 | main(`e94eeff`) | PR(`70b8648`) | 결과 |
|---|---|---|---|
| `CreateMessage` | `:1162` Instantiate → 첫 `TextMeshProUGUI` 에 글 → `AutoScrollToBottom` → 반환 | `:1339~1360` `ChatBubble` null 이면 `else` 가 main 본문과 **같은 세 줄**, 그 뒤 `AutoScrollToBottom`·반환 같음. 새 인자 `avatarSprite` 는 이 분기에서 쓰지 않는다 | 같다 |
| `UpdateBubbleText` | `:1135` `bubble != null` → 첫 TMP 에 글 → 스크롤 | `:1302~1321` 앞에 `ChatBubble` 분기만 더함, null 이면 main 본문 그대로 | 같다 |
| 대화 복원 `RestoreConversation` | `:1200` `entry.isPlayer ? player : ai` 로 같은 글 | `:1386~1387` 같은 프리팹 선택·같은 글·같은 순서. 앞에 `LoadPortrait` 한 번(`Resources.Load` 1회, 캐시) — 옛 프리팹에는 영향 없음 | 같다 |
| 시스템 알림 `ShowSystemNotice` | `:876` 안내 영역 우선 → 재사용 조건 → `aiMessagePrefab` | `:942~954` 안내 영역·재사용 조건 무변경, `systemMessagePrefab` 이 null(기존 씬)이면 `aiMessagePrefab` | 같다 |
| "음. . ." 대기 말풍선 | `:469` | `:546` 초상화 인자만 추가(옛 프리팹은 무시) | 같다 |
| `ShowOrUpdateAiBubble` | `:1149` | `:1325~1335` 초상화 인자만 추가 | 같다 |
| 머리줄 | 없음 | `RefreshHeader`(`:993~1004`) 세 필드 null 이면 아무것도 안 함. `FetchSuspectNamesIfNeeded`(`:1027`) `headerName == null` 이면 요청 없음 — **기존 씬에서 새 네트워크 요청 0** | 화면 변화 없음 |
| 증거 칩 | `:438` "[첨부된 물증: X]" | `:491` **"증거: X"**(명세 4-5 ⚠2). 칩 연결·숨김은 4장 — 기존 씬에서는 연결 없음 | 문구만 바뀜(의도) |
| `Awake`·새 `Start`·`OnDisable` | `Awake` 에 바인딩·`ClearSelectedItem`·`Inter_UI` 찾기 | `WireAttachedItemChip` 한 줄 추가(기존 씬 no-op), `Start` 는 위 머리줄 둘(no-op), `OnDisable` 은 핸들 정리만 | 같다 |

초상화 5장(`beautiful`·`director`·`reporter`·`screening`·`swan`)이 `Assets/Resources/SuspectPortraits/` 에 다 있어 옛 프리팹 경로에서 "초상화 없음" 로그도 나오지 않는다.

## 4. 증거 칩 (볼 것 5)

| 확인 | 근거 | 결과 |
|---|---|---|
| 연결 범위 | `WireAttachedItemChip`(`:515~525`) — `attachedItemText` 자신, 없으면 `transform.parent` 하나의 `Button` 만. `GetComponentInParent` 없음 | 바로 위 부모까지만 |
| 연결 대상 | `onClick.AddListener(ClearSelectedItem)` — 이미 있던 `ClearSelectedItem`(`:499`) 그대로, 다른 동작 없음 | 명세 4-5 |
| 연결 횟수 | `Awake` 한 번, `attachedItemChip != null` 이면 다시 안 붙임 | 중복 없음 |
| **옛 씬 `Main_Scene`** | ChatManager 덮어쓰기 `attachedItemText → {fileID: 1661870915}` = 씬 직속 GameObject `Text (TMP)`(`1661870912`, `m_PrefabInstance: 0`, 컴포넌트 RectTransform·CanvasRenderer·TMP). 부모 RectTransform `1012371343` → GameObject **`NoticeBox`**(`1012371342`, 씬 직속) 컴포넌트 RectTransform·CanvasRenderer·`Image`(guid `fe87c0e1…`) — **Button 없음** | 연결 0, `SetAttachedItemChipVisible` no-op → 문구만 바뀐다(S2 판단 2와 같음) |
| 옛 씬 `Seoyoon_Scene`(Jeong 연습 씬) | ChatManager 컴포넌트에 `attachedItemText` 직렬화 줄이 없다(null) | `WireAttachedItemChip` 첫 줄에서 돌아감 |
| 칩 숨김(판단 2) | `SetAttachedItemChipVisible`(`:529~533`) — 칩 버튼이 문구와 다른 오브젝트일 때만, 첨부(`:493`)에 켜고 해제(`:510`)에 끔. 해제 경로: 칩·같은 아이템 재클릭(`:478`)·전송 뒤(`:461`)·용의자 전환(`ResetConversation` `:197`)·증거 거절(`:671`)·`Awake` | 첨부 없을 때 칩 안 보임 — 브레인 판단대로 통합 3층에서 사용자가 고른다(결함 아님) |
| 문구 | `"증거: {itemName}"`(`:491`). 플레이어 말풍선의 `"[증거 제시: …]"`(`:425`)·서버로 가는 문구는 그대로 | 명세 4-5 ⚠2 |

## 5. ChatBubble 경로 (볼 것 3)

| 확인 | 근거 | 결과 |
|---|---|---|
| 필드 | `body`·`avatar`·`bubble`·`bubbleLayout`·`maxWidth = 380`·`padding = (20, 14)`(`ChatBubble.cs:15~26`) | 명세 3장 표와 같다(`[SerializeField] private` — 인스펙터 연결은 같다) |
| `Set(text, sprite)` | `:31~35` 초상화 먼저 → 본문·폭 | 명세 |
| 초상화 없을 때 숨김 | `SetAvatar`(`:46~56`) — null 이면 동그라미를 끈다. 부모가 `Mask`/`RectMask2D` 이고 루트·`bubble` 이 아니면 **부모째**(`:59~68`) | 빈 회색 동그라미가 남지 않는다(명세 3장). `avatar` 가 비어 있으면(내 질문·시스템) 건너뜀 |
| `SetText`("음. . ." → 답) | `:38~44` 본문만 바꾸고 폭 다시. `ChatManager.UpdateBubbleText`(`:1306~1312`)가 `ChatBubble` 이 있으면 이것을 부른다 — 4초 뒤 "그거는요 . . ."(`:577`), 답(`:697` → `:1329`), 시스템 알림 재사용(`:950`) | 초상화는 그대로, 글·폭만 |
| 폭 계산 | `:77~85` `innerMax = maxWidth − padding.x×2`, `GetPreferredValues(text, innerMax, 0)` 의 x 를 올림+1, **`Mathf.Min(innerMax, …)`** 로 상한, 그 폭에서 다시 잰 높이 + `padding.y×2` | 짧은 글은 짧게, 긴 글은 380 에서 줄바꿈 — 아래 정보 I1 |
| 크기 반영 | `bubbleLayout.preferredWidth/Height` + `bubble.SetSizeWithCurrentAnchors` 둘 다(`:87~95`) | 레이아웃 그룹 유무와 무관하게 맞는다 |
| 대화 복원 초상화 | `RestoreConversation`(`:1382`) `LoadPortrait(suspectId)` — 복원하는 **그 용의자**의 것(전환 직후라 `currentSuspectId` 와 같다), 내 질문은 초상화 없음(`:1386`) | 명세 4-2 |
| 초상화 캐시 | `LoadPortrait`(`:1064~1073`) `Resources.Load<Sprite>("SuspectPortraits/" + id)`, 없는 것도 null 로 저장 | 수첩 `SuspectNotebookTab`·`SuspectSelectRoundGate` 와 같은 폴더 |
| 시스템 알림 프리팹 폴백 | `:953` `systemMessagePrefab != null ? systemMessagePrefab : aiMessagePrefab`(Unity null 비교), 초상화 인자 없음 → 새 용의자 프리팹이면 동그라미 숨김 | 명세 4-3 |
| 다른 컴포넌트·씬 탐색 | `Find*`·`GetComponentInParent` 없음. 보는 것은 자기 필드와 `avatar` 의 부모(`Mask` 여부)·`bubble` 의 `LayoutGroup` 여부뿐 — 프리팹 안 | 명세 3장 |
| 그림 | `RoundedRect.png` 64×64, 8비트 RGBA, 392 B, RGB 전부 255, 모서리 (0,0) 알파 0·중심·변 가운데 255, 첫 줄 x=15 부터 차서 x=21 에 255, 대각선 6 px 째 150, 상하좌우 대칭(바이트 해석) | 명세 5장(반지름 22, 안티앨리어싱) |

## 6. 머리줄 (볼 것 4)

| 확인 | 근거 | 결과 |
|---|---|---|
| 이름 출처 | `GET /api/suspects`(`:1031~1061`) — 서버 `Server/index.js:729~734` 가 `{success, total_suspects, suspects:[{suspect_id, name, …}]}` 를 준다. DTO `SuspectNamesResponse{success, suspects}`·`SuspectNameRow{suspect_id, name}` 이 그 모양과 맞다. 용의자 선택 창(`SuspectManager.cs:172` `suspect.name`)과 같은 출처 | 명세 4-4 "이미 있는 표시 이름 출처" |
| `headerName` 비면 요청 안 함 | `FetchSuspectNamesIfNeeded`(`:1027`) 첫 조건 | 맞다 |
| 실패 시 id | 통신 실패·해석 실패·`success:false`·목록에 없음 → `DisplayNameOf`(`:1018~1022`)가 `suspect_id`. 실패하면 다음 용의자 전환 때 다시(`:188`) | 명세 4-4 |
| 갱신 시점 | `Start`(`:350`), 용의자 전환(`SetCurrentSuspect` `:187`), 남은 질문이 바뀔 때마다(`ApplySessionCounters` `:984` — 착석 `BeginSession` 응답 `:844`, 채팅 답 `:713`, 증거 거절 `:669`, 409 `NO_QUESTIONS_LEFT` `:911`), 이름을 받은 뒤(`:1060`) | 명세 4-4 "용의자를 바꿀 때·`ApplySessionCounters` 와 같은 자리" |
| 부제 | `HeaderSubText`(`:1007~1015`) `"{RoundState.Instance.Round}라운드 · 남은 질문 {questionsLeft}"`, 모르는 쪽(RoundState 없음 / -1)은 뺀다 | 명세 형식 |
| 라운드 값 시점 | 채팅 답에서 `ApplySessionCounters`(`:713`)가 `RoundState.ApplyChatResponse`(`:716`)보다 먼저 돈다. 하지만 라운드 번호는 채팅 답으로 바뀌지 않고 `RoundState.RequestNextRound`(쉬는 시간 → 다음 라운드)에서만 바뀐다 — 다음 착석의 `BeginSession` 응답이 새 라운드로 다시 그린다 | 어긋남 없음 |
| 용의자 전환 | 처음 고른 용의자가 기본값 `beautiful` 과 같아 `SetCurrentSuspect` 가 일찍 돌아와도 착석 `BeginSession` → `ApplySessionCounters` 에서 초상화·이름·부제가 채워진다(S2 판단 6) | 맞다 |
| 초상화 없음 | `headerAvatar.enabled = false`(`:999`) | 아래 정보 I3 |

## 7. 전송·잠금·라운드·타임아웃·기록·녹화 도구 불변 (볼 것 6)

- diff 의 `-` 10줄은 모두 3장 표의 자리(`attachedItemText` 주석, 문구 1줄, 대기 말풍선·시스템 알림·복원·`ShowOrUpdateAiBubble` 의 `CreateMessage` 호출, `CreateMessage` 선언 1줄, `CreateMessage` 본문의 TMP 3줄 → `else` 로 이동)뿐이다
- `OnClickSend`·`SendRequestWithHumanDelay`(타임아웃 `:562`·`IsTimedOut`)·`HandleServerResponse`·`HandleChatRejected`·`BeginSession`·`ApplyInputLock`·`ShowGuidance`·`AppendHistory`·`ClearHistory`·`ResetTension`·이벤트 4종: 본문 무변경(`ApplySessionCounters` 끝에 `RefreshHeader()` 한 줄만)
- 공개 API: 추가만(필드 4). 다른 스크립트가 쓰는 `currentSuspectId`·`IsProcessing`·`IsInputLocked`·`BoundSuspect`·`LastRequestFailed`·`QuestionsLeft`·`interrogationUI`·`inputField`·`SelectItemForAttack`·`ClearSelectedItem`·`ShowSystemNotice`·`BeginSession`·`SetCurrentSuspect`·`BindSuspect`·`OnResponseReceived` 무변경
- **녹화 도구 `DemoSkip`**: 읽는 것은 `currentSuspectId`(`:236`, `:292`, `:314`)·`IsProcessing`(`:274`)·`BoundSuspect`(`:290`)·`interrogationUI`(`:343`)뿐이고 모두 그대로 — F8~F11 판단·요청은 바뀌지 않는다. 머리줄과의 관계는 발견 L1
- `ChatManager` 컴포넌트를 `enabled = false` 로 끄는 코드는 없다(이름 조회 코루틴 핸들은 `OnDisable` 에서 지우고, GameObject 가 꺼지면 코루틴도 멈춘다)

## 8. S2 판단 8건 × 명세 2장·4장

| # | S2 판단 | 명세와의 관계 |
|---|---|---|
| 1 | 이름 = `/api/suspects` 의 `name`, `ChatManager` 가 직접 받음 | 4-4 가 S2 에게 출처를 찾게 했다. 기존 씬에서는 `headerName` null 이라 요청 0 — 4장 폴백 해치지 않음 |
| 2 | 칩 연결 = 코드(바로 위 부모까지) + 칩 숨김 | 4-5 가 S2 선택에 맡겼다. 옛 씬 연결 0(4장 판독). 칩 숨김은 3층 선택(브레인) |
| 3 | 높이도 계산 | 3장 폭 계산에 더한 것. 폭 결과는 명세 식 그대로 |
| 4 | 여백을 `ChatBubble` 한 곳에서(body 앵커) | `bubble` 에 레이아웃 그룹이 없을 때만, 처음 한 번. 옛 프리팹과 무관 |
| 5 | 마스크 부모째 숨김 | 3장 "빈 회색 동그라미가 남지 않게" 를 지키는 방법 |
| 6 | 머리줄을 `ApplySessionCounters` 에서 통째로 | 4-4 자리와 같고, 첫 용의자 조기 반환 구멍을 막는다 |
| 7 | 안내 말풍선(`ShowGuidance` 대체 경로)은 용의자 말풍선 | 4-3 은 `ShowSystemNotice` 만 옮기라 했다. 안내 영역이 연결된 지금 씬에서는 이 경로가 쓰이지 않는다 |
| 8 | `.meta` 는 Unity 생성본 그대로 커밋 | 임포트 뒤 변경 없음(1장). 5장 "`.meta` 텍스트 편집 금지" 를 어기지 않음 |

**2장 결정**(B 메신저형, 초상화 = `Resources/SuspectPortraits/<id>`, 본문 Pretendard Medium 은 통합)과 **4장**(특히 4-1 옛 프리팹 폴백)을 해치는 판단은 없다.

## 9. 발견

| # | 심각도 | 파일:줄 | 내용 | 재현·근거 |
|---|---|---|---|---|
| L1 | 낮음(통합 Play ⑧ 에서 확인) | `Assets/Jeong/Scripts/DemoSkip.cs:313~318` ↔ `ChatManager.cs:984` | F8(지금 용의자 끝내기)은 `Inter_UI.UpdateSessionInfo(0, 0)` 를 직접 부르고 `ChatManager.ApplySessionCounters`(private)를 거치지 않는다 → 새 머리줄의 "남은 질문 n" 은 그 순간 갱신되지 않는다. 다만 F8 은 이어서 `Inter_Manager.DismissSuspect` → `DismissSuspectRoutine` 첫 줄 `interrogationUI.HideUI()` 로 심문 UI 를 바로 숨기고, 다음 착석의 `BeginSession` 응답이 다시 그리므로 **화면에 남는 순간은 없을 것으로 본다**. `DemoSkip` 은 명세 범위 밖이고 머리줄은 명세가 정한 자리에서 갱신된다 — 고칠 것 없음 | 녹화 모드에서 앉은 용의자에게 F8 → 심문창이 닫히기 전 머리줄 숫자 |
| I1 | 정보 | `ChatBubble.cs:78~81` | TMP 3.0.7 의 `GetPreferredValues(text, w, h)` 는 **폭을 줄바꿈 없이**(한 줄로) 잰다(`TMP_Text.cs:3773` `GetPreferredWidth(margin)` → `CalculatePreferredValues(…, false, false)`), 높이는 `m_enableWordWrapping` 대로 잰다(`:3842`). 그래서 긴 글의 x 는 `innerMax` 를 넘고, **`Mathf.Min(innerMax, …)` 상한이 있어야** 380 에서 줄바꿈된다 — 지금 코드에 있다. 이 상한을 빼면 안 된다. 높이가 맞으려면 Body 의 Wrapping 이 켜져 있어야 한다(S2 통합 메모 4-2 와 같음) | 소스 판독 |
| I2 | 정보 | `ChatManager.cs:1382~1387`, `ChatBubble.cs:78` | 대화 복원이 심문창이 꺼진 동안(용의자 선택 버튼 → `SetCurrentSuspect`) 돌면 말풍선이 꺼진 부모 아래 생겨 TMP `Awake` 전에 `GetPreferredValues` 가 불린다. TMP 3.0.7 소스상 `SetArraySizes` 가 `m_textInfo` 가 비어 있으면 새로 만들고 글꼴은 직렬화 값이라 계산은 된다 — 그러나 런타임 미확인 | 통합 Play ⑤(다른 용의자로 갔다 돌아오기)에서 복원된 말풍선 크기가 새로 만든 말풍선과 같은지 |
| I3 | 정보 | `ChatManager.cs:995~1000` | 머리줄 초상화가 없을 때 `headerAvatar.enabled = false` 만 한다 — 원형 마스크 부모 아래 두면(`Mask` 의 Show Mask Graphic 켬) 빈 동그라미가 남는다(`ChatBubble` 은 부모째 숨김). 초상화 5장이 모두 있어 지금은 생기지 않는다 | 초상화 파일이 없는 id 로 머리줄을 그릴 때 |
| I4 | 정보 | `Assets/Jeong/Scripts/ChatBubble.cs` | 통합 전까지 `ChatBubble` 은 어느 씬·프리팹에도 붙지 않는다 → 진행 중인 UNITY-256(안 쓰는 스크립트 조사)이 후보로 잡을 수 있다 | UNITY-256 보고서를 읽을 때 |

## 10. 통합에 넘길 것

- **명세 6장 Play ①~⑨ + S2 보고서 4장 프리팹 구조** 그대로. 특히 Body: Wrapping 켬·Auto Size 끔·Margins 0, `Body` 는 `Bubble` 바로 아래 자식이고 `Bubble` 에 레이아웃 그룹을 두지 않는다(두면 그 Padding 을 (20, 14)로)
- ⑤ 대화 복원은 **꺼진 심문창에서 복원된 말풍선의 크기**까지 본다(I2)
- ⑧ 녹화 도구: F8 직후 머리줄이 보이는 순간이 있는지(L1)
- 증거 칩: 판(Image + Button) → 자식 `attachedItemText` 구조면 OnClick 을 따로 걸지 않는다. 첨부가 없을 때 칩이 안 보이는 것은 3층 선택 항목
- 머리줄 초상화: 원형 마스크를 쓰면 마스크 그래픽이 보이지 않게 하거나 그대로 두어도 된다(I3 — 지금은 생기지 않음)
- `RoundedRect.png` 가져오기 설정(Sprite, Border 22)은 에디터에서. 머지는 `Assets/Main/` 이 섞이므로 사용자 직접(명세 6장)

## 문서 영향

- 없음(검증 보고만 추가). S2 보고서 `## 문서 영향` 4줄은 통합 뒤 브레인이 반영할 내용이고 이 검증에서 틀린 곳을 찾지 못했다
