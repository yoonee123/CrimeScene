# 통합 지시: 심문 대화창 메신저형(255)

- 대상 브랜치:
  - **`feat/unity-255-chat-ui`** PR **#449** (검증 head `70b86484b9f381330b18e19814883a4c6cbe46f7`) — `Assets/Jeong/` 스크립트 둘·그림 하나 + S2 보고서(Claude 머지 — 사용자 채팅 승인)
  - → 머지 뒤 프리팹·씬·글꼴은 **`feat/chat-ui-scene`**(이 세션이 `origin/main` 에서 만든다)
- 작성: `[브레인] 발표 마감 (10-14 인계)`, 2026-10-14
- 명세: `Specs/Chat_UI_Messenger.md` 6장. **기준 그림 `Specs/images/Chat_UI_Options.svg` 의 B — 이 그림과 같게**(사용자 확정 2026-10-14)
- S2 보고서(PR 브랜치) `Reviews/2026-10-14_S2_ChatUiMessenger.md` **4장 통합 메모**(가져오기 설정·프리팹 구조·연결) — 이 지시서의 2장은 그것을 그대로 따른다. S3 보고서(main) `Reviews/2026-10-14_S3_ChatUiMessenger.md` 10장
- Jira **UNITY-255**. 작업 보드: 착수 때 `INTEGRATION_READY`, 씬 PR 머지 뒤 `INTEGRATED`
- 성격: 코드 PR 머지 + 새 말풍선 프리팹 셋·글꼴·`Main_Scene` 대화창 꾸미기(에디터) + Play 확인 + 사용자 확인. 메인 트리에서, UnityMCP 인스턴스가 **CrimeScene** 인지 매번 확인
- **착수 조건**: ① 255 **VERIFIED** ② 원격 head 가 위 값 ③ **메인 트리가 비어 있다** — 앞 통합(오프닝·수첩, 그다음 심사 사무실)이 머지돼 main 으로 돌아온 뒤. 브레인이 알린다

## 0. 브레인 판단

- **미리보기 생략** — 사용자 확인은 4장 3층에서 한 번에
- **증거 칩 숨김**(S2 판단 2): 지금 코드는 첨부가 없으면 칩이 안 보인다. 시안 B 는 늘 보인다. **3층에서 사용자가 고른다** — "안 보여도 된다" 면 그대로, "늘 보여야 한다" 면 코드 변경이라 이 세션에서 고치지 않고 브레인에 넘긴다(새 작업)
- 옛 말풍선 프리팹(한지호 `player_Message1`·`Ai_Message1`)·대화창 프리팹 `ChatManager.prefab` 은 **바꾸지 않는다** — 씬 덮어쓰기로만. 그래서 팀원 폴더 3-1 절차가 필요 없다

## 편집 허용 파일

- `Assets/Jeong/Prefabs/Chat/ChatBubble_Player.prefab`·`ChatBubble_Suspect.prefab`·`ChatBubble_System.prefab` — 새로, 에디터로만
- `Assets/Jeong/Image/Chat/RoundedRect.png` 의 가져오기 설정 — 에디터 Inspector 로만(`.meta` 텍스트 편집 금지)
- `Assets/Jeong/Font/Pretendard-Medium.otf` + 그 SDF 글꼴 애셋 — **받기 전 사용자 승인**(2-1)
- `Assets/Main/Main_Scene.unity` — 에디터로만. `ChatManager` 프리팹 인스턴스 덮어쓰기(대화창 꾸미기·필드 연결)
- `Docs/Reviews/2026-10-14_Integration_ChatUiMessenger.md` (보고서 — docs PR)

`.cs`·`Server/`·팀원 폴더는 바꾸지 않는다. 씬 잡음은 hunk 단위로 뺀다.

## 1. 순서

1. `[통합]` 선언 → 착수 조건 셋 → `task_guard.py set UNITY-255 INTEGRATION_READY --role integration`
2. 메인 트리 `main`·깨끗(MCP 줄 제외) → `git pull --ff-only origin main`
3. 범위 확인: `git diff --stat origin/main...origin/feat/unity-255-chat-ui` 가 S3 보고서 1장의 7개 파일뿐인지
4. **보관 확인 — 머지 전에**: 255 S2 는 이미 보관됐다. S3 세션 `[S3] UNITY-255 대화창 메신저 검증` 은 브레인이 미리 보관해 둔다 — `list_sessions` 로 보관된 것을 확인하면 회신을 기다리지 않는다(안 돼 있으면 브레인에 요청). `git worktree list` 로 `feat/unity-255-chat-ui` 를 잡은 워크트리가 없는지
5. 채팅에 검증 결과 보고 → **사용자 채팅 승인 뒤** `gh pr merge 449 --merge --delete-branch --admin` → `git pull --ff-only origin main`
6. `git switch -c feat/chat-ui-scene` → 에디터 컴파일 에러 0 → 2장 → 3장 → 4장 → 5장

## 2. 배치

### 2-1. 글꼴 — Pretendard Medium
- **받기 전에 사용자에게** 파일 이름(`Pretendard-Medium.otf`)·출처(GitHub `orioncactus/pretendard` 릴리스 — 받을 정확한 URL)·크기·라이선스(SIL OFL)를 말하고 승인받는다
- `Assets/Jeong/Font/` 에 넣고 Black 과 같은 방식으로 **Static SDF**(한글 11,172자 + ASCII + 문장부호) — `Specs/Font_Atlas_Static.md`. 동적 아틀라스로 두지 않는다
- 쓰는 곳은 **말풍선 본문·입력창**뿐. 이름·제목은 Black 그대로

### 2-2. `RoundedRect.png` 가져오기 설정 — S2 보고서 4-1
- Sprite (2D and UI), Single, Border 22/22/22/22, Full Rect, Clamp. 쓰는 곳은 Image Type **Sliced**

### 2-3. 새 프리팹 셋 — S2 보고서 4-2 구조 그대로 (`Assets/Jeong/Prefabs/Chat/`)
- `ChatBubble_Player`: 오른쪽 정렬, 청록 `#2A7193`, 흰 글자
- `ChatBubble_Suspect`: 왼쪽, 초상화 동그라미(Knob + Mask → Avatar) + 말풍선 `#1B3A54` · 테두리 `#2E5877`
- `ChatBubble_System`: 가운데, 작은 회색 글(`maxWidth` 넓게 가능 — 그 프리팹 값만)
- **Body 조건**(S3 I1): Wrapping 켬·Auto Size 끔·Margins 0, Body 는 Bubble 바로 아래 자식, Bubble 에 레이아웃 그룹 없음(두면 Padding 을 (20, 14)로). 테두리 오브젝트는 Body 보다 먼저
- 색은 시안 B 값(명세 ⚠3 — 3층에서 조정 가능)

### 2-4. `Main_Scene` 대화창 — S2 보고서 4-3, 명세 6장
- `ChatManager`: `playerMessagePrefab`·`aiMessagePrefab`·`systemMessagePrefab` ← 새 프리팹 셋, 머리줄 `headerAvatar`·`headerName`·`headerSub`
- 위쪽 "대화창" 제목 판 → 머리줄(원형 초상화·이름·"{라운드}라운드 · 남은 질문 {n}"). 머리줄 초상화를 원형 마스크 아래 두면 초상화가 없을 때 빈 동그라미가 남을 수 있다(S3 I3 — 지금은 5명 다 있어 생기지 않는다. 그대로 두어도 된다)
- 굵은 금속 테두리 → 얇은 테두리, 말풍선 목록 간격·여백(시안 B — 말풍선 사이 약 16 px, 좌우 16 px). `content` VerticalLayoutGroup: Control Child Size W/H 켬, Force Expand Width 켬·Height 끔
- **입력창**: 알약 모양(`RoundedRect`), 안내 문구 **"질문을 입력하세요…"**, 전송 버튼 → 둥근 버튼(화살표)
- **증거 칩**: `attachedItemText` 를 입력창 왼쪽으로, **"알약 판(Image RoundedRect + Button) → 자식 `attachedItemText`"** 구조. 코드가 Awake 에서 판의 Button 에 `ClearSelectedItem` 을 붙이므로 **인스펙터 OnClick 은 걸지 않는다**
- 바탕 남색은 그대로. 기존 오브젝트를 지우지 말고 옮기고 꾸민다 — `ChatManager`·`Inter_UI` 의 직렬화 참조(입력칸·전송 버튼·스크롤 `content`·`attachedItemText`·남은 질문 칸)가 그대로 이어져 있어야 한다

## 3. 2층 확인 (통합 혼자)

키를 넣을 수 없으면 메서드로 하고 그렇게 적는다. 심문은 실서버(EC2)에 질문을 쓰므로 끝나면 **다시 하기**로 되돌린다. 실서버 `/use` 금지. 녹화 도구 F8~F11 은 발표 모드(`DemoSkip.demoMode`·서버 `DEMO_MODE`)가 꺼져 있으면 안 된다 — ⑧ 은 서버를 바꾸지 말고 코드 경로(S3 L1)와 F8 없이 보이는 화면으로 확인하고 그렇게 적는다.

| # | 확인 | 기대 |
|---|---|---|
| 1 | 대화창 전체 | 시안 B 와 같은 모습 — 1920×1080·1280×720 두 크기 스크린샷 |
| 2 | 말풍선 폭 | 짧은 질문은 짧은 말풍선, 긴 답은 최대 폭에서 줄바꿈 |
| 3 | 초상화·머리줄 | 용의자 답에 그 용의자 초상화, 머리줄 초상화·이름(서버 이름)·라운드·남은 질문, 질문할 때마다 남은 질문 줄어듦 |
| 4 | 생각 중 | "음. . ." → 답으로 바뀜(초상화 그대로, 폭 다시 맞음) |
| 5 | 대화 복원 | 다른 용의자로 바꿨다 돌아오면 대화 복원(초상화 포함). **꺼진 심문창에서 복원된 말풍선 크기가 새로 만든 것과 같은가**(S3 I2) |
| 6 | 시스템 알림 | 질문 다 씀 등 — 가운데 회색 |
| 7 | 증거 칩 | 증거 첨부 → 칩 "증거: …", 칩 누르면 해제(칩 숨김), 첨부 없을 때 모습 |
| 8 | 녹화 도구 | 위 머리말대로. F8 직후 머리줄 숫자가 보이는 순간이 있는지(S3 L1) — 확인 못 하면 "녹화 리허설 때" 로 적는다 |
| 9 | 콘솔 | 이번 작업 에러 0 |

스크린샷은 `Docs/Reviews/images/2026-10-14_ChatUiMessenger/` 에.

## 4. 3층 — 사용자에게 "이것만 봐 주세요"

1. **대화창 느낌** — 색·말풍선 크기(최대 폭 380·여백 ⚠1)·글꼴(Pretendard Medium)이 괜찮은가
2. **증거 칩** — 문구 "증거: {이름}"(⚠2), 그리고 **첨부가 없을 때 칩이 안 보여도 되는가**(0장 — 늘 보여야 하면 브레인에)
3. (선택) 머리줄 — 초상화·이름·남은 질문 배치

색·크기·여백·문구는 그 자리에서 인스펙터로 고치고 "사용자 확정값" 표에 적는다.

## 5. git

- 범위: 새 프리팹 셋, `RoundedRect.png.meta`(에디터가 쓴 가져오기 설정), 글꼴 파일·SDF 애셋(+`.meta`), `Main_Scene.unity`(잡음 hunk 제외). `Packages/*`·`.vscode/`·`ProjectSettings/` 는 담지 않는다
- 커밋 `[Design] 심문 대화창 메신저형 — 말풍선 프리팹·머리줄·입력창·증거 칩`, PR `--base main`. **PR 제목·브랜치에 작업 id 를 넣지 않는다**
- `Assets/Main/` 이 섞이므로 **사용자 직접 머지**
- 머지 뒤 `git switch main` → `git pull --ff-only origin main` → `task_guard.py set UNITY-255 INTEGRATED --role integration`

**차단**: 우회하지 말고 멈춰서 정확한 문구를 보고한다.

## 6. 보고서

`Docs/Reviews/2026-10-14_Integration_ChatUiMessenger.md` — 머지한 PR 번호·해시, 글꼴 출처·크기, 2장 실제 배치(프리팹 구조·색), 3장 표, 사용자 답·확정값, 스크린샷 경로.

`## 문서 영향`(S2 보고서 끝 절 4줄을 확인해 적는다):
- `202_interrogation.md` 1장 `ChatManager` 행(말풍선·초상화·시스템 알림·머리줄·증거 칩, 공개 필드 넷), `ChatBubble` 행 신규, 프리팹 표(`Player_Message`·`AI_Message` → 새 프리팹 이름)
- `201_common.md` 클래스 표 `ChatBubble` 한 줄, 글꼴(Pretendard Medium 추가)
- `Planning/남은작업_2026-10-27.md` A-6b

Jira 반영용: **UNITY-255** — 완료 전이는 브레인.

## 7. 정리 (지우기 직전에 `git worktree list` 브랜치·`list_sessions` 열린 세션·커밋 안 된 파일 재확인. 어긋나면 지우지 않고 보고. 손으로 지우지 않는다 — 실패하면 `~/.claude/tools/find_worktree_procs.ps1 -Path <폴더>` 목록을 붙여 사용자에게 수동 삭제 요청)

| 대상 | 조건 |
|---|---|
| 255 S3 의 워크트리(보관 때 앱이 정리 — 남았으면 이름은 그때 `list_sessions`·`git worktree list` 로), 로컬 브랜치 `feat/unity-255-chat-ui`·`docs/s3-chat-ui` | 세션 보관 뒤 |
| 원격 `feat/chat-ui-scene` | 머지 때 삭제 |

**지우지 않는 것**: 이 세션의 cwd, `brain-presentation-1013`·`brain-presentation-1014`(브레인), 아직 열린 다른 세션의 cwd — 앱이 보관된 폴더를 새 세션에 다시 배정하므로 이름이 아니라 그때의 `list_sessions` cwd 로 판단한다.
