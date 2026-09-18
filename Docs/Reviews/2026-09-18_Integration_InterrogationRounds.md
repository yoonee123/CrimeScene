# 통합 보고: 심문 라운드제 — PR #221 머지·EC2 배포·씬 연결 (UNITY-221)

- 작성: `[통합]` 세션, 2026-09-18
- 입력: `Docs/Integration/Integration_2026-09-18_InterrogationRounds.md`
- 작업 보드: `UNITY-221 INTEGRATION_READY` (씬 PR #225 사용자 머지 뒤 `INTEGRATED`)

## 1. 머지

| PR | 내용 | 머지 | 해시 |
|---|---|---|---|
| #221 | 라운드제 코드·서버 (head `b2bd2e6`, S3 재검증 해시 그대로) | Claude (`--merge --admin`, `--delete-branch` 없이), 사용자 채팅 승인 | `fd94d66` |
| #225 | 씬 연결 `Assets/Main/Main_Scene.unity` | **사용자 직접 머지 대기** | — |

- #221 범위 `git diff --stat origin/main...origin/feat/interrogation-rounds`: `Assets/Jeong/Scripts/` 10 · `Server/` 7 · `Docs/Reviews/` 1, 18 files +3018/−306
- #225 범위: `Assets/Main/Main_Scene.unity` 1개. histogram diff +5708/−3 (기존 줄 변경은 닫기 버튼 글자·자동 크기 3줄뿐, 나머지는 새 오브젝트와 연결 필드 추가)

## 2. 서버 배포·초기화 (5장)

- 배포 전: `df -h /` 6.8G 중 4.7G 사용, 여유 2.1G(70%). 작업 트리 깨끗, `4393e4a`
- 배포 전 심문 상태 조회(`session_active`)는 출력이 없었다. 사용자가 "플레이 중인 사람 없음" 을 확인해 진행
- 백업 `~/backup-2026-09-18-rounds` (`.env`, `data/interrogation_state.json`, `data/suspects.js`)
- `git pull --ff-only` → `fd94d66`. `Server/` 변경 7 files +946/−247 (PR 과 일치). `Server/.env`·상태 파일 유지 확인
- `npm ci` → `npm test`: **96/96 통과** (fail 0)
- 사용자 "재시작" 승인 → `pm2 restart crime-server` → online. 기동 로그 `[round] 라운드당 질문 8` 확인
- 5명 초기화: `questions_left` 8 ×5. `/api/round` = round 1 · interrogating · round_questions_left 40 · can_accuse false · locked_suspect_id null. `/api/suspects` 200
- Play 확인에 EC2 를 썼으므로 끝난 뒤 5명을 다시 초기화했다(같은 값 확인). EC2 `.env` 에 `QUESTIONS_PER_ROUND` 를 넣지 않았다

## 3. 씬 배치 (Main_Scene)

| 오브젝트 | 부모 | 연결 |
|---|---|---|
| `RoundState` | `GameManager` (EvidenceState 다음) | `serverBaseUrl` 기본값 |
| `RoundUI` | 씬 루트. Screen Space Overlay, **sortingOrder 20** (InterUI·SuspectUI 0, 수첩 10), CanvasScaler 1920×1080 match 0.5 | `RoundBreakPanel` 부착. GameFlowManager roots 에 넣지 않음 |
| `RoundUI/HudText` | RoundUI 좌상단 | `hudText` |
| `RoundUI/BreakPanel` (처음 꺼짐) | RoundUI 전체 화면 | `panel`. 자식 `TitleText`→`titleText`, `SuspectTab_0~4`(한미녀·채원장·정기자·장심사·김백조)→`suspectButtons`, `LogScroll`(ScrollRect, Viewport RectMask2D, Content VLG+CSF)→`logScrollRect`, `LogScroll/Viewport/Content/LogText`→`logText`, `NextRoundButton`("2라운드 시작"), `AccuseButton`("지목하기"), `CloseButton`("닫기"), `StatusText` |
| `RoundUI/BreakPanel/AccusePanel` (처음 꺼짐) | BreakPanel 전체 화면 | `accusePanel`. `AccuseSuspect_0~4`→`accuseSuspectButtons`, `ConfirmText`, `ConfirmButton`("지목"), `CancelButton`("취소"), `ResultText`. `useExternalAccuseUI` 끔 |
| `RoundUI/StandUpButton` ("일어나기", 처음 꺼짐) | **RoundUI** 우하단 (BreakPanel 뒤 형제) | OnClick → `Inter_Manager.StandUp`, `Inter_Manager.standUpButton` |
| — | — | `RoundBreakPanel.interManager`·`chatManager`·`notebookToggle`(NotebookManager) 명시 연결, `suspectIds`·`suspectNames` 기본값 |
| — | — | `Inter_Manager.roundBreakPanel` ← RoundUI |
| `SuspectSelectRoundGate` | `SuspectUI` (캔버스 루트) | `suspectManager` ← SuspectManager, `dimAlpha` 0.35, `doneLabelName` 비움 |
| `InterUI/InterPanel/CloseButton` | 기존 | OnClick `Inter_UI.OnClickClose` 확인, 글자 "닫기" → **"돌려보내기"** (자동 크기 18~32, 버튼 폭 140 에 맞춤) |

**지시와 다르게 둔 것 — `StandUpButton` 위치 (사용자 승인).** 지시서 3장 4는 "SuspectUI 캔버스 안, 선택 패널의 자식이 아니게" 였다. 그런데 이 씬에서 선택 창으로 끄고 켜는 오브젝트는 패널이 아니라 **SuspectUI 캔버스 자체**다(`Inter_Manager.suspectSelectUI` = `SuspectManager.suspectSelectionCanvas` = SuspectUI). 캔버스 안에 두면, 앉은 채 쉬는 시간이 된 뒤 쉬는 시간 화면을 "닫기" 로 닫았을 때 문제가 생긴다. `NotifyBreakPanelClosed` 는 Break 단계에서 선택 창을 열지 않으므로 선택 창이 꺼진 채로 남고, 버튼도 함께 꺼진다. 그러면 일어날 수단이 없다. S2 보고서 7장 8의 의도(쉬는 시간 좌석 대기에서도 보여야 한다)에 맞춰 RoundUI 에 두었다. Play 에서 이 경로를 확인했다: 닫은 뒤 선택 창 꺼짐·버튼 보임(4장 5-b).

게이트를 SuspectUI 루트에 붙인 근거: SuspectUI 가 켜질 때마다 `OnEnable` 이 불린다(Inter_Manager·SuspectManager 둘 다 이 오브젝트를 켜고 끈다). 프리팹 원본(`Assets/Jiho`)은 건드리지 않았다.

**3장 7·8 확인.**
- 7: `SuspectManager.suspectEntrances` = dancer07(beautiful) · indian office woman(director) · Ch31_nonPBR(reporter) · Male Standing Pose(screening) · Ch22_nonPBR(swan). `/api/suspects` 순서와 **같다**. 슬롯 글자 순서도 한미녀·채원장·정기자·장심사·김백조
- 8: `Inter_Manager.escapeBlockingPanels` = `[Noteebook_Canvas/Panel]` (수첩 패널) ✓. `SessionNoticeText` 는 **`ChatManager` 가 아니라 `Inter_UI.noticeText`** 에 연결돼 있다(ChatManager 에는 그 필드가 없다). 지시서 표기 차이일 뿐 동작은 정상(자동 돌려보내기·타임아웃 문구가 이 텍스트로 표시됨)

## 4. Play Mode 확인

로컬 `Server/.env` 가 없어 지시서대로 **EC2(질문 8회)** 로 했다. 백그라운드 에디터라 키 입력(E·L·ESC)은 주입할 수 없어 같은 코드 경로를 메서드로 호출했다: E → `Inter_Manager.StartInterrogation`, L → `RoundBreakPanel.Open`, 버튼은 `onClick.Invoke`, 질문은 `ChatManager.OnClickSend`. 40문항 소진은 에디터 update 루프로 자동 진행했다.

| # | 확인 | 결과 |
|---|---|---|
| 1 | 착석 | ✓ 선택 창 + 일어나기 보임, HUD `1라운드 · 남은 질문 40 · 다음 용의자를 고르세요` (N=8) |
| 2 | 선택 → 질문 없이 돌려보내기 | ✓ 퇴장 → 앉은 채 선택 창, 일어나기 다시 보임 |
| 3 | 8회 질문 | ✓ 8번째 답 → "심문을 마쳤습니다. 용의자를 돌려보냅니다." → 퇴장 → 선택 창에서 그 슬롯 CanvasGroup 0.35·버튼 비활성. 소진한 슬롯이 차례로 누적 회색 |
| 4 | 1회 질문 뒤 돌려보내기 | ✓ "아직 질문이 7개 남았습니다. 심문을 끝까지 마쳐야 합니다." 막힘, HUD `1라운드 · 한미녀 심문 중 · 남은 질문 7`. **ESC 두 번(N1)은 키 주입 불가로 미확인** |
| 5 | 5명 소진 | ✓ 마지막 퇴장 뒤 좌석에서 쉬는 시간 화면 자동 열림, 제목 "1라운드 종료 — 쉬는 시간", 탭 5개·기록(수치 없음), "2라운드 시작"·"지목하기"·"닫기" 보임, HUD `쉬는 시간 · L 기록` |
| 5-b | (추가) 쉬는 시간 좌석에서 "닫기" | ✓ 선택 창 꺼진 채, **일어나기 보임** → 갇히지 않음 (위치 변경의 근거) |
| 6 | "2라운드 시작" | ✓ 요청 중 닫기 `interactable=false` → 화면 닫힘 → 선택 창 **1회** 열림(켜짐 전이 횟수 계측 1) → 회색 전부 해제, HUD `2라운드 · 남은 질문 40 · …`, 서버 round 2 |
| 7 | 일어나기 → 선 채로 기록 화면 | ✓ 기립·일어나기 숨김, 기록 화면 열림, 그때 `UIFocus.IsAnyOpen=true`(= `Inter_Trigger` 의 E 무시 조건). **실제 E 키는 미확인** |
| 8 | 2라운드 1명 소진 → 일어나 지목 | ✓ can_accuse true, 제목 "2라운드 진행 중", 지목하기 보임·2라운드 시작 숨김 → 한미녀 선택 → "한미녀을(를) 진범으로 지목합니까? 되돌릴 수 없습니다." → 지목 → "체포 성공" → `RequestEnding` (경고 `구역 Ending 이 zones 에 없어 전환 요청을 무시합니다`) |
| 9 | 타임아웃 | ✓ EC2 를 멈출 수 없어 Play 중 `ChatManager.serverBaseUrl` 만 도달 불가 주소로 바꿈(씬 저장 안 함). 질문 직후 돌려보내기 누름 → 요청 실패 → "서버 응답이 없습니다. 다시 질문하거나 돌려보낼 수 있습니다." → 자동 돌려보내짐 → 선택 창. 타임아웃 값을 3으로 바꾸려던 시도는 필드가 `int` 라 적용되지 않아 45초 기본값으로 동작 |
| 10 | 콘솔 | 에러 **0** (시험이 일부러 낸 2줄 제외: #9 의 `[통신 에러] 채팅 응답 타임아웃(45초)`, 시험 코드의 `type is not a supported float value`). 경고는 Ending 구역 없음 1줄. 한지호 `SuspectManager` 409 로그는 이번엔 나오지 않음 |

레이아웃 스크린샷(쉬는 시간 화면)으로 겹침 없음을 확인했다. Play 로 바뀐 값은 씬에 저장되지 않았다(Play 전후 diff 동일).

**사용자에게 권하는 수동 확인 (PR #225 머지 전, 1분).** E 로 착석, 선 채로 L, 기록 화면이 열린 채 E(앉지 않아야 함), 심문 중 ESC 두 번(N1 막힘 문구).

## 5. 정리

- 원격 `feat/interrogation-rounds` 삭제 ✓ (통합 브랜치로 옮긴 뒤)
- 워크트리 `ecstatic-lalande-5d7bc7`·`amazing-einstein-1ac566`: 둘 다 커밋 안 된 파일 없음 확인 → `git worktree remove` 는 긴 경로로 폴더 삭제 실패(등록만 해제) → `\\?\` 접두어로 폴더 삭제 ✓
- 남은 것: 통합 브랜치 `feat/unity-221-round-ui` (PR #225 사용자 머지 뒤 `main` 복귀·`pull --ff-only`·로컬 삭제), 이 보고서의 `docs/integration-rounds-report` 워크트리. 기존 `docs-game-round` 워크트리(브레인)는 손대지 않음

## 6. 브레인 판단 필요

1. `StandUpButton` 을 RoundUI 에 둔 것(사용자 승인) 사후 채택
2. N1(ESC 두 번)·E 무시는 키 주입 불가로 미확인. 4장 수동 확인으로 대체할지

## 문서 영향

- `Docs/206_server.md`: 세션 규칙 → 라운드 규칙(R1~R10), 새 API 3개(`GET /api/round`·`POST /api/round/next`·`GET /api/interrogation/history/:id`), start·end 동작 변경, 에러 코드 `NO_SESSIONS_LEFT`·`INTERROGATIONS_REMAINING` 삭제·`ROUND_NOT_FINISHED`·`ROUND_NOT_BREAK`·`SUSPECT_LOCKED` 추가, 환경변수 `QUESTIONS_PER_ROUND`, 상태 파일 v3(`round`·`phase`·`locked_suspect_id`, 기록 줄 `round`), `GET /api/round` 의 `questions_per_round` 필드, 배포 기록(2026-09-18 `fd94d66`, 백업 `~/backup-2026-09-18-rounds`)
- `Docs/202_interrogation.md`: 닫기 = 돌려보내기(버튼 글자 "돌려보내기"), 일어나기 버튼(`RoundUI/StandUpButton`), 좌석 대기, ESC 동작, 자동 돌려보내기, 새 스크립트 3개(`RoundState`·`RoundBreakPanel`·`SuspectSelectRoundGate`)
- `Docs/203_suspect_items.md`: "N번 심문" = 심문한 라운드 수, 선택 창 회색 처리(`SuspectSelectRoundGate` 가 SuspectUI 루트에서 슬롯 CanvasGroup 0.35), 슬롯 순서 = `/api/suspects` 순서 가정(현재 일치)
- `Docs/201_common.md` 3장 통합 씬 표: `GameManager/RoundState`, 루트 `RoundUI`(sort 20, roots 밖), `RoundUI/StandUpButton`, `SuspectUI` 의 게이트, 심문 닫기 글자 "돌려보내기"
