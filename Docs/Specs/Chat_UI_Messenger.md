---
task: UNITY-255
role: S2
---
# 명세: 심문 대화창 새 디자인 — 메신저형 말풍선·입력창

- 작성: `[브레인]` 세션, 2026-10-14. **상태: 확정**(⚠ 항목은 제안값)
- Jira **UNITY-255**
- **2026-10-15 통합 완료(#449·#486, 보고 #489).** ⚠1~3 은 통합 3층에서 명세값 그대로 사용자가 확정했다(바꾼 값 없음)
- 범위: **S2 는 `Assets/Jeong/` 만** — 신규 `Assets/Jeong/Scripts/ChatBubble.cs`, `ChatManager.cs` 수정, 말풍선용 둥근 사각형 그림(PNG) 생성. 새 말풍선 프리팹·대화창 꾸미기·글꼴은 **통합 몫**(5장)
- **바꾸지 않는 것**: 한지호 폴더의 옛 말풍선 프리팹 `Assets/Jiho/Prefabs/player_Message1.prefab`·`Ai_Message1.prefab`, 대화창 프리팹 `Assets/Jiho/Prefabs/ChatManager.prefab` — 새 프리팹은 `Assets/Jeong/` 에 만들고 씬에서 참조만 바꾼다(3-1 절차가 필요 없게)
- 병렬: 열린 작업(97·250·251·252·253·46·254)과 파일이 겹치지 않는다(`ChatManager.cs` 를 바꾸는 작업은 없다)
- **기준 그림: `Docs/Specs/images/Chat_UI_Options.svg` 의 B — 이 그림과 같게**(사용자 확정 2026-10-14)

## 1. 왜 하나

지금 심문 대화창(브로셔 사진 `Docs/Brochure/shot_01_interrogation_beautiful.png`):
- 말풍선이 빛나는 굵은 사각 테두리라 무겁고, 글보다 테두리가 먼저 보인다
- **누가 한 말인지 표시가 없다.** 내 질문이 왼쪽, 용의자 답이 오른쪽이라 보통 메신저와 반대다
- 입력창 안내 문구가 영어("Enter text...")다

사용자: "배경의 약간 푸르스름한 건 괜찮은데 텍스트창하고 심문 입력창이 맘에 안 든다" → 시안 A·B·C 중 **B 메신저형**(2026-10-14).

## 2. 확정 결정 (2026-10-14 사용자)

- **B 메신저형**: 바탕 남색은 그대로. 둥근 말풍선 — 내 질문은 **오른쪽 청록**, 용의자 답은 **왼쪽 어두운 남색 + 테두리 + 초상화 동그라미**. 머리줄에 초상화·이름·"1라운드 · 남은 질문 6". 입력창은 알약 모양 + 둥근 전송 버튼 + 입력창 왼쪽 **증거 칩**
- **얼굴 자리는 초상화**: 수첩과 같은 `Assets/Resources/SuspectPortraits/<suspect_id>.png`
- **본문 글꼴은 Pretendard Medium 추가**(사용자 승인 2026-10-14) — 말풍선 본문·입력창. 이름·제목은 지금 Black 그대로

## 3. `ChatBubble` (신규, 말풍선 프리팹 루트에 붙음)

| 필드 | 뜻 |
|---|---|
| `TMP_Text body` | 본문 |
| `Image avatar` (선택) | 초상화 동그라미(용의자 말풍선만) |
| `RectTransform bubble` | 배경 판(폭을 맞출 대상) |
| `LayoutElement bubbleLayout` | 폭 제한용 |
| `float maxWidth = 380f` ⚠1 | 말풍선 최대 폭(px, 1920×1080 기준) |
| `Vector2 padding = (20, 14)` ⚠1 | 글과 테두리 사이 |

- `public void Set(string text, Sprite avatarSprite)` — 본문을 넣고, 초상화가 있으면 보이고 없으면 동그라미를 숨긴다(빈 회색 동그라미가 남지 않게)
- `public void SetText(string text)` — 본문만 바꾼다("음. . ." 생각 중 → 답으로 바뀔 때)
- **폭 맞추기**: 짧은 글은 짧은 말풍선, 긴 글은 `maxWidth` 에서 줄바꿈. `body.GetPreferredValues(text, maxWidth - padding.x*2, 0)` 로 폭을 구해 `bubbleLayout.preferredWidth` 를 정한다. 글이 바뀔 때마다 다시 계산
- 다른 컴포넌트·씬을 찾지 않는다(받은 값만 그린다)

## 4. `ChatManager` 수정

1. **말풍선 생성**(`CreateMessage`·`UpdateBubbleText`·대화 복원): 프리팹에 `ChatBubble` 이 있으면 **그것으로** 글을 넣는다(지금처럼 `GetComponentInChildren<TextMeshProUGUI>()` 로 첫 글자칸을 잡으면 이름·다른 글자칸이 생긴 프리팹에서 엉뚱한 곳에 들어간다). 없으면 지금 동작 그대로(옛 프리팹 폴백)
2. **용의자 말풍선 초상화**: `Resources.Load<Sprite>("SuspectPortraits/" + suspectId)`(수첩 `SuspectNotebookTab` 과 같은 경로) — 용의자별로 한 번 읽어 캐시. 대화 복원 때도 그 용의자 초상화
3. **시스템 알림 말풍선**: `public GameObject systemMessagePrefab`(선택) 추가 — "심문을 마쳤습니다" 같은 알림(`ShowSystemNotice`, 지금 `:876` 은 `aiMessagePrefab` 을 씀)은 이것으로(가운데·작은 회색 글, 초상화 없음). 비어 있으면 지금처럼 `aiMessagePrefab`(2026-10-15 통합: `Inter_UI` 안내 칸이 연결돼 있으면 그쪽이 먼저인 기존 흐름이라 Main_Scene 에서는 노란 `SessionNoticeText` 에 나오고 이 프리팹은 쓰이지 않는다 — 보고 F1)
4. **머리줄**: 선택 필드 `Image headerAvatar`·`TMP_Text headerName`·`TMP_Text headerSub` 추가. 용의자를 바꿀 때 초상화·이름, 남은 질문이 바뀔 때(`ApplySessionCounters` 와 같은 자리) `"{라운드}라운드 · 남은 질문 {n}"`. 이름은 **이미 있는 표시 이름 출처**를 찾아 쓴다(용의자 선택 창·수첩 용의자 탭 등 — 찾은 곳을 보고서에. 없으면 `suspect_id` 대신 빈칸이 아니라 보고서에 적고 id 를 임시로). 라운드는 `RoundState.Instance`. 필드가 비어 있으면 아무것도 안 한다(2026-10-15: 이름은 `GET /api/suspects` 의 `name`, 못 받으면 `suspect_id`)
5. **증거 칩 문구**: `attachedItemText` 의 문구 `"[첨부된 물증: {itemName}]"`(`:438`) → **`"증거: {itemName}"`** ⚠2. 칩 모양·자리는 통합이 씬에서 옮긴다. 칩을 누르면 **이미 있는 `ClearSelectedItem()`(`:445`)** 으로 첨부를 푼다 — 버튼 연결은 통합(인스펙터 OnClick) 또는 코드에서 `attachedItemText` 의 부모 `Button` 을 찾아 붙이기 중 S2 가 고르고 보고서에(다른 동작은 만들지 않는다)(2026-10-15: 코드 쪽 — `Awake` 에서 문구 자신이나 바로 위 부모의 `Button` 에 붙인다. 첨부가 없으면 칩째 숨김 — 사용자 확정)
6. 그 밖(전송·잠금·라운드·생각 중 말풍선·타임아웃·기록)은 바꾸지 않는다

## 5. 그림 (S2)

- 둥근 사각형 흰색 PNG 하나 `Assets/Jeong/Image/Chat/RoundedRect.png`(예: 64 × 64, 반지름 22 px, 가장자리 안티앨리어싱) — 9-slice 로 늘려 말풍선·입력창·칩에 같이 쓴다. 만든 방법(스크립트)을 보고서에. 동그라미는 Unity 기본 `Knob` 이나 `UISprite` 마스크로 충분하면 새로 만들지 않는다
- 가져오기 설정(Sprite, 테두리 22)은 **통합이 에디터에서**(`.meta` 텍스트 편집 금지)

## 6. 통합 몫 (`Main_Scene` — 대화창은 `ChatManager.prefab`(한지호) 인스턴스라 **씬 덮어쓰기로만** 바꾼다)

- **글꼴**: Pretendard Medium(`Pretendard-Medium.otf`, 공식 배포처 GitHub `orioncactus/pretendard`, SIL OFL)을 **받기 전에 사용자에게 파일·출처·크기를 말하고 승인받는다** → `Assets/Jeong/Font/` 에 넣고, Black 과 같은 방식으로 Static SDF(한글 11,172자 + ASCII + 문장부호, `Specs/Font_Atlas_Static.md`). 말풍선 본문·입력창에만 쓴다
- **새 프리팹** `Assets/Jeong/Prefabs/Chat/`: `ChatBubble_Player`(오른쪽 정렬, 청록 `#2A7193`, 흰 글자), `ChatBubble_Suspect`(왼쪽, 초상화 동그라미 + 말풍선 `#1B3A54` · 테두리 `#2E5877`), `ChatBubble_System`(가운데 작은 회색 글). `RoundedRect` 9-slice. 색은 시안 B 값(⚠3 — 그 자리에서 조정 가능)
- `ChatManager` 연결: `playerMessagePrefab`·`aiMessagePrefab`·`systemMessagePrefab` ← 새 프리팹, 머리줄 세 필드
- **대화창 꾸미기**: 바탕 남색 유지. 위쪽 "대화창" 제목 판 → 머리줄(초상화·이름·라운드·남은 질문). 굵은 금속 테두리 → 얇은 테두리(시안). 말풍선 목록 간격·여백(시안). **입력창**: 알약 모양(`RoundedRect`), 안내 문구 **"질문을 입력하세요…"**, 전송 버튼 → 둥근 버튼(화살표), 입력창 왼쪽 증거 칩(`attachedItemText` 를 옮겨 칩 모양으로)
- 옛 말풍선 프리팹(한지호)은 지우지 않는다(참조만 끊긴다)
- **Play 확인**: ① 시안 B 와 같은 모습(스크린샷) ② 짧은 질문은 짧은 말풍선, 긴 답은 최대 폭에서 줄바꿈 ③ 용의자 답에 그 용의자 초상화, 머리줄 초상화·이름·라운드·남은 질문 ④ 생각 중 "음. . ." → 답으로 바뀜 ⑤ 다른 용의자로 바꿨다 돌아오면 대화 복원(초상화 포함) ⑥ 시스템 알림(질문 다 씀 등) 가운데 회색 ⑦ 증거 첨부 → 칩 "증거: …", 칩 누르면 해제 ⑧ 녹화 도구 F8~F11 쓰는 장면에서도 정상 ⑨ 콘솔 에러 0
- **3층**: 대화창 느낌(색·크기·글꼴)
- 머지: `Assets/Main/` 이 섞이므로 사용자 직접 머지

## 7. 테스트

- 배치모드 컴파일 `error CS` 0, 3·4장을 시나리오 표로 옮겨 코드 위치를 적는다(보고서). **컴파일 전에 C 드라이브 여유를 확인**(배치모드 첫 임포트가 약 3.5 GB 를 쓴다 — 2026-10-14 디스크 사고)

## 8. ⚠ 확인 필요

- **⚠1 최대 폭 380 px · 여백 (20, 14)** (2026-10-15 확정 — 그대로)
- **⚠2 증거 칩 문구 "증거: {이름}"** (2026-10-15 확정 — 그대로)
- **⚠3 색 값** — 시안 B 그대로, 통합 3층에서 조정 (2026-10-15 확정 — 그대로)
