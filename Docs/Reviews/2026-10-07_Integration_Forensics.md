# 통합 보고: 국과수 자동 감정 (UNITY-230) + 아이템 조회 열 이름 맞춤 (UNITY-240)

- 작성: `[통합] 국과수 2라운드 UNITY-230` 세션, 2026-10-07
- 입력: `Docs/Integration/Integration_2026-10-07_Forensics.md`, `Docs/Integration/Integration_2026-10-07_InventoryColumns.md`
- 결과: **PR #312·#326 머지, EC2 배포 완료(운영 `/api/inventory` 500 복구), 씬 PR #332 사용자 머지 대기**

## 1. 머지

| PR | 내용 | head (S3 판정) | 머지 커밋 | 승인 |
|---|---|---|---|---|
| #312 | 국과수 자동 감정 (UNITY-230) | `77bde17` | `06c92f3` | 사용자 채팅 "머지" |
| #326 | 서버 아이템 조회를 새 DB 열 이름에 맞춤 (UNITY-240) | `7ef642b` | `675491f` | 사용자 채팅 "머지" |

- 범위: #312 11 files(`Server/`·`Assets/Jeong/Scripts/`·`Docs/Reviews/`), #326 4 files(`Server/`·`Docs/Reviews/`)
- 서버 테스트: #312 브랜치 110/110, #326 브랜치 110/110, 머지 뒤 `main`(675491f) 110/110
  - 메인 트리 `Server/node_modules` 가 낡아(`bcryptjs` 없음) 처음엔 전부 로드 실패 → 로컬 `npm ci` 로 맞춤(코드 변경 없음)
- #312 는 `--delete-branch` 로 원격 브랜치까지 삭제. #326 은 S2 워크트리가 브랜치를 잡고 있어 `--delete-branch` 없이 머지 → 원격 `fix/unity-240-inventory-columns` 는 남아 있다(6장)
- 보드: `UNITY-230 INTEGRATED`, `UNITY-240 INTEGRATED`

## 2. 배포 (EC2)

### 배포 전 DB 확인

내 직접 조회는 분류기 `[Production Reads]` 로 거부 → 사용자가 읽기 전용 스크립트(`SHOW COLUMNS`·`SELECT`)를 실행.

| 항목 | 실측 |
|---|---|
| DB | `unity_crime_db` |
| `items.is_appraisable` | 있음 `tinyint(1)` |
| `items.desc_r2` | **없음** → 1차 배포 중단(지시서 3장 2번) |
| 감정 대상 (`is_appraisable = 1`) | **7행** — credit_card, energy_drink, fire_extinguisher, glass_chop, hong_notebook, insulin, park_sp (`victim_sp` 없음) |
| 감정서 2행 | `autopsy_report`, `phone_forensics` 둘 다 있음 |

원인은 브레인이 판명: 한지호가 열 이름을 `desc_after`→`desc_round1`, (계획의 `desc_r2` 대신) `desc_round2` 로 바꿨다 — 그 순간부터 운영 `/api/inventory` 가 500. 사용자 결정으로 서버가 DB 이름에 맞추는 UNITY-240 을 거쳐 두 PR 을 한 번에 배포했다.

### 배포 절차

1. 백업: `.env`·`Server/data/interrogation_state.json` → `/home/ubuntu/backup-2026-10-07-unity230/`(저장소 밖)
2. `git pull --ff-only` — `fd94d66` → `675491f`. 그 사이 서버 변경은 #312·#326 뿐, `package.json`·lock 불변 → `npm ci` 생략
3. `pm2 restart crime-server` — sparse(`Server`)·`.env`·상태 파일 그대로

### 배포 뒤 확인

| 확인 | 결과 |
|---|---|
| `localhost:3000` `/api/test-db`·`/api/suspects`·`/api/round`·`/api/inventory` | 전부 **200** |
| 로그인(없는 계정) | **401** "존재하지 않는 유저" — DB 조회까지 정상 |
| `/api/round` | `forensics: {"done":false,"item_ids":[],"new_item_ids":[]}` 포함 |
| 공개 `http://15.165.65.99:3000/api/inventory` | **200**, 25행 (배포 전 500 → 복구) |
| 행 키 | `desc_after, is_acquired, is_forensics_done, is_takeable, is_used_in_int, item_id, item_name, room_id` |
| 응답의 `desc_r2`·`desc_round1`·`desc_round2` 키 | **없음** |
| `desc_after` (감정 전) | 1라운드 설명 — 예: credit_card "한미녀의 지갑, 특별한건 없어보인다." |
| 상태 파일 | 첫 쓰기 뒤 `"version": 4` |
| 기동 로그 | `[round] 라운드당 질문 8`, 에러 없음 |

## 3. 씬 연결 (PR #332, `feat/unity-230-scene`)

`Assets/Main/Main_Scene.unity` 만. 커밋 `c52737e`(연결) · `c675ba8`(일어나기 버튼) · `93d9b4e`(main 병합).

| 오브젝트 (`RoundUI/BreakPanel/…`) | 구성 | 연결 칸 |
|---|---|---|
| `ForensicsNoticeText` | TMP 26, 가운데, 연노랑. 탭과 기록 창 사이 띠 (top 기준 y -230, 1300×44). 처음 꺼 둠 | `RoundBreakPanel.forensicsNoticeText` |
| `ForensicsList` | Image(흰 6%) + ScrollRect(세로). 기록 창 오른쪽 여백 (중앙 기준 805, -10, 290×580) | — |
| `ForensicsList/Viewport/Content` | RectMask2D 안. VerticalLayoutGroup(간격 8) + ContentSizeFitter | `forensicsListRoot` |
| `…/Content/ForensicsEntryTemplate` | Button + Image + LayoutElement(높이 88) + 자식 TMP 18(왼쪽, 말줄임). 꺼 둠 | `forensicsEntryTemplate` |
| `ForensicsReportPanel` | 전체 덮개(검정 75%), 마지막 형제, 처음 꺼 둠. `ForensicsReportPanel` 컴포넌트를 자신에 붙이고 `panel` 은 비움 | `forensicsReportPanel` |
| `…/Box/ReportTitleText` | TMP 36 | `titleText` |
| `…/Box/Divider` | 1100×2 Image(흰 35%) — 문자 구분선 대신 | — |
| `…/Box/ReportScroll` (+ Viewport/Content/`ReportBodyText`) | ScrollRect + TMP 26 | `bodyScrollRect`, `bodyText` |
| `…/Box/ReportCloseButton` | 버튼 "닫기" | `closeButton` |

- 씬을 열 때 바뀐 기존 스크롤바 `m_Value` 2건(0↔1)은 잡음이라 hunk 단위로 빼고 커밋했다
- 버튼 수는 늘지 않았다(목록 줄은 실행 중 생성)

### 일어나기 버튼 이동 (브레인 추가 지시)

- 출처: 착석 미리보기 관찰 `Temp/Shots/SeatingPreview/branch_break_panel.png` — 쉬는 시간 화면에서 "일어나기"가 "처음부터 다시"와 겹침
- `RoundUI/StandUpButton`(`Inter_Manager.standUpButton`) anchoredPosition **(-40, 40) → (-40, 140)**. 앵커·피벗 (1, 0) 그대로
- Play 중 화면 좌표(940×529 게임 뷰)로 겹침 검사: StandUp (803, 69, 117×35) — RestartButton·CloseButton·ForensicsList·StatusText·RestartStatusText·LogScroll 전부 겹침 **없음**
- 버튼 자체는 좌석 대기에서만 보여서(`Inter_Manager` 가 매 프레임 표시를 정함) 사무실 상태의 스크린샷에는 나오지 않는다 — 좌표 검사로 대신했다

## 4. Play 확인

- 방법: 판 준비(새 판·줍기·1라운드 완주)는 실서버 HTTP 로 했다 — `POST /api/reset-tension`×5, `/api/inventory/reset`, `/api/inventory/acquire`, `/api/interrogation/start`·`/api/chat`×40. **`/api/inventory/use` 는 부르지 않았다.** 그 뒤 에디터 Play 에서 클라이언트가 같은 서버 상태를 읽어 화면을 확인. 쉬는 시간 화면은 `RoundBreakPanel.Open()` 을 리플렉션으로 열었다
- 1판의 플레이어 질문이 서버 기록에 깨진 글자로 남았다 — 테스트 스크립트(.ps1, BOM 없는 UTF-8)를 Windows PowerShell 5.1 이 ANSI 로 읽은 탓. 클라이언트·서버 결함이 아니고 "처음부터 다시"로 지워졌다. 2판은 BOM 을 붙여 정상
- 스크린샷: `Temp/Shots/Forensics/` — `break_panel_forensics.png`(1판), `report_insulin.png`(보고서), `break_panel_nothing.png`(2판)

| # | 확인 | 결과 |
|---|---|---|
| 1 | 감정 대상 3개(credit_card·insulin·fire_extinguisher) + 감정서 autopsy_report 줍고 완주 | **통과.** 서버 `forensics.new_item_ids` = 그 3개. 알림 "수상한 아이템들을 국과수 검증에 맡겼습니다.", 목록 4줄(감정서 + 3개), 줍지 않은 감정 대상(energy_drink 등)은 목록에 없음 |
| 2 | 아무것도 안 줍고 완주 | **통과.** 알림 "국과수에 보낼 만한 증거를 확보하지 못했습니다.", 목록 0줄, 콘솔 에러 0 |
| 3 | 감정된 아이템 설명·이름 | **통과.** `EvidenceState` 기준 설명이 `desc_round2` 문구(예: insulin "내용물이 인슐린이 아닌 에스트라디올데포(여성호르몬제)로 확인됨. 현장 유리 파편과 유사."), 이름은 그대로("한미녀의 인슐린 주사기 병"). 감정 안 된 energy_drink 는 1라운드 설명 |
| 4 | 보고서 전문 | **통과.** 목록 줄 클릭 → 보고서(제목·본문). 본문·목록 글자 폰트 누락 0(`HasCharacter` 검사), 화면에 □ 없음. 목록 줄의 `—`·`…` 정상 |
| 5 | 보고서 열린 채 ESC | **통과(메서드 경로).** 키 주입 불가 → `ForensicsReportPanel.Close()` 호출: 보고서만 닫히고 쉬는 시간 화면 유지. 코드상 ESC 를 받는 다른 곳은 `Inter_Manager`(쉬는 시간 화면이 열려 있으면 무시)·`NotebookManager`(수첩이 열려 있을 때만)뿐. **사용자 실키 확인 1회 필요** |
| 6 | "처음부터 다시" | **통과.** 실제 버튼 경로(RestartButton → RestartConfirmButton). 서버 `phase=interrogating`·`forensics.done=false`·획득 0, 클라이언트 알림 꺼짐·목록 0줄, 설명 전부 1라운드 값 |
| 7 | 콘솔 | 2판 Play 전체 **에러 0**. 1판에서 `PlayerLoop internal function has been called recursively` 5건 — MCP 스크린샷·코드 실행이 Play 중 끼어들 때 나는 에디터 메시지로 보며 게임 코드 에러 아님. 경고는 1판 LogText 의 깨진 글자 □ 대체(위 스크립트 원인)뿐 |
| 8 | 끝난 뒤 `git status` | **통과.** `Assets/Sleepyeon/Prefab/` 안 뜸. 남은 것은 `Packages/` MCP 줄뿐 |

### 기록만 (한지호 대기, UNITY-240 지시서 2장)

- `fire_extinguisher` 2라운드 설명에 **'오원장'** 이 아직 나온다: "오원장의 지문외 1명의 흔적이 검출됨. …"
- 감정서 `autopsy_report` 본문은 한 줄짜리("국과수에서 전달된 피해자의 1차 시신 부검 소견서입니다.")

### 관찰 (브레인 판단용)

- 감정 목록 칸(`ForensicsList`)은 감정 전·감정 0건일 때도 빈 회색 칸으로 남는다(코드는 알림만 끄고 줄만 비운다). 숨기려면 배경 투명도 값 또는 코드 한 줄
- 1판 아이콘 경고: `[autopsy_report]`·`[phone_forensics] 아이콘을 찾을 수 없어 기본 상태 유지` — 감정서 아이템 창 슬롯(한지호 범위)

## 5. 3층 — 사용자에게 볼 것

1. 보고서가 열린 채 **ESC** → 보고서만 닫히고 쉬는 시간 화면은 남는가
2. 오른쪽 감정 목록 칸의 폭(290)·글자 크기(18)가 읽기 괜찮은가
3. 심문실 의자에 앉은 채 쉬는 시간 화면을 열었을 때 "일어나기" 버튼 자리가 괜찮은가

## 6. 정리

- 국과수 S2·S3 세션: 머지 전 `list_sessions` 로 보관된 것 확인
- 워크트리 — **지운 것 없음**
  - `affectionate-hopper-a6be8c`: 지금 `feat/unity-239-seating` 을 잡고 있음(재배정) → 남김
  - `nervous-curie-4aa5a0`: 커밋 안 된 `.vscode/settings.json`·`ProjectSettings/ShaderGraphSettings.asset` → 남김
  - `dreamy-montalcini-984d8d`: 이 통합 세션의 cwd → 다음 라운드 정리 목록
- 원격 브랜치: `feat/unity-230-forensics` 삭제됨. `fix/unity-240-inventory-columns` 는 S2 세션 보관 뒤 삭제(남음)
- 통합 브랜치 `feat/unity-230-scene` 은 PR #332 사용자 머지 뒤 로컬 삭제
- EC2 백업 `/home/ubuntu/backup-2026-10-07-unity230/` 은 남겨 둠

## 문서 영향

- `Docs/206_server.md`
  - 상태 파일 v4 — 감정 세 칸(`forensics` 의 `done`·`item_ids`·`new_item_ids`)
  - `GET /api/round` 에 `forensics` 추가
  - `GET /api/inventory` — 행마다 `is_forensics_done`(0/1), 감정 완료 행은 `desc_after` 를 2라운드 설명으로 교체, 2라운드 열 자체는 응답에 싣지 않음
  - 초기화 두 경로(`/api/reset-tension`·`/api/inventory/reset`)가 감정을 비운다
  - `items` 열 이름: `desc_round1`·`desc_round2`·`is_appraisable`(`item_name_round2` 는 있으나 서버 미사용). `/api/inventory` 는 별칭으로 응답 필드 `desc_after` 를 유지
- `Docs/202_interrogation.md` — `RoundState` 감정 필드(`ForensicsDone`·`NewForensicsItemIds` 등), `RoundBreakPanel` 알림·목록, 신규 `ForensicsReportPanel`, 씬 위치(3장 표), `StandUpButton` 위치 (-40, 140)
- `Docs/Specs/Forensics_Round2.md` — 4-3 표 "이름도 2라운드 값" 한 줄(I3, 코드가 맞다), 3장 머리 "`desc_r2`… 실서버 적용 완료" 문구는 틀림 → 실제는 `desc_round2`
- `Docs/SUMMARY.md` — 국과수 자동 감정(쉬는 시간 알림·목록·보고서) 구현·배포 한 줄

## Jira 반영용

- **UNITY-230** — 통합 완료(서버 배포 `675491f`, 씬 PR #332 사용자 머지 대기). 상태 전이는 브레인 판단
- **UNITY-240** — 통합 완료(PR #326 `675491f`, EC2 배포, 운영 `/api/inventory` 복구)
