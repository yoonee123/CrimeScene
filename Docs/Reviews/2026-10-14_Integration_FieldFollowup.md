# 통합 보고: 현장 후속 — 심사 사무실 소품·방 표지판·현장 진입 안내 한 번·현장 출구 문

- 입력: `Docs/Integration/Integration_2026-10-14_FieldPanelProps.md`("현장 후속", #464·#466). 앞 보고서 `Reviews/2026-10-14_Integration_FieldPanelReports.md` 의 후속
- 세션: `[통합] 심사 사무실·감정서·조력자 대사 트리거`(같은 세션이 이어서), 2026-10-14. 착수: #465 사용자 머지(`0eecb07`) 뒤 사용자가 이 세션에 직접 "후속 시작해" — 브레인에 알리고 시작
- 대상 브랜치: `feat/field-followup` → **PR #470**(커밋 `c1c0949`) → **사용자 채팅 승인("머지") 뒤 머지 `6676c34`**. 바뀐 파일은 `Assets/Jeong/Prefabs/Field.prefab` 하나라 바인딩 4절의 Claude 머지 범위
- 작업 보드 비대상(코드 없음), Jira 없음
- 도중에 이 세션의 UnityMCP 도구 연결이 끊겨(에디터 14:06 재시작) MCP 서버(`127.0.0.1:8080/mcp`)에 JSON-RPC 를 직접 보내 진행했다. 결과에는 차이 없음

## 1. 결과 요약

- 심사 사무실에 소품 32개(모두 git 에 이미 있는 OPS·Police 에셋 — **새 seo 에셋 0**)
- 다섯 방 조력자 트리거 **끔**(지우지 않음), 현장 시작 자리 바로 앞 `FieldEntryGuide` 가 첫 걸음에 안내 4줄
- 다섯 방 문 옆 표지판, 현장 서쪽 끝 출구에 사무실과 같은 문 + `심문실` 표지
- Play 확인(2층) 9항목 통과. 첫 시험에서 안내 트리거(0.24 m)를 첫 걸음에 건너뛰는 일이 있어 상자를 하나 더해 고쳤다(4장)
- 사용자 3층: "좋아 다 괜찮아" + 값 2건(금고 윤곽선 끔, 표지판 색). 새 요청 1건("들어가면 2분간 못 나오는 방 문")은 코드 변경이라 브레인에 넘김(7장)

## 2. 심사 사무실 소품 (`Room_room_panel/Clutter`, 방 로컬 — 방 중심 원점, x 동·z 북)

| 자리 | 오브젝트 | 에셋 | 위치 |
|---|---|---|---|
| 응접 탁자 위(윗면 0.45) | `Table_Documents`·`Table_Paper`·`Table_Cup` | Police `Documents`, OPS `Paper_C`, Police `CupA` | (−3.95, 2.45)·(−3.05, 2.22)·(−3.02, 2.62) — 약혼 기사(−3.45, 2.4)는 덮지 않음 |
| 대표 책상 위(0.82) | `Desk_FoldersPile`·`Desk_Documents`·`Desk_Paper` | OPS `Folders_pile`, Police `Documents`, OPS `Paper_A` | (−0.62, −0.78)·(0.28, −0.82)·(−0.2, −0.74) |
| 책상 옆 바닥 | `Floor_Paperbag` | OPS `Storage_paperbag` | (1.15, −0.9) |
| 북쪽 벽 문 동쪽 | `North_Dresser`(+ `_Folders`·`_Papers`), `North_Clock`, `North_Chair_1·2` | OPS `Dresser_B`·`Folder_set`·`Papers_pile`, Police `Clock`, OPS `Chair_wooden` ×2 | 서랍장 (2.6, 3.7) 회전 180, 시계 (2.6, 1.95, 3.87), 의자 (4.1 / 4.72, 3.5) |
| 동쪽 캐비닛 위(2.39) | `Cabinet_Box_1·2` | OPS `Storage_cardboard_box_C·D` | (5.6, 2.45)·(5.62, 2.98) |
| 심사표 보드 아래 | `Board_Cabinet_N·S`(+ `_Folders`·`_Folder`) | OPS `Table_cabinet_A` ×2, `Folders_pile`, `Folder_A` | 동쪽 벽 z 0.34 / −0.33 회전 270(윗면 0.77 < 보드 아래 0.97) |
| 책장 위(2.35) | `Shelf_Box_1·2` | OPS `Storage_cardboard_box_E·D` | (−5.6, 1.0)·(−5.62, 2.05) |
| 서쪽 벽 남쪽 | `West_Table`(+ `_Folders`·`_Papers`·`_Cup`), `West_Chair` | OPS `Table_office`·`Folder_set`·`Papers_pile`, Police `CupA`, OPS `Chair_wooden` | 탁자 (−5.86, −1.6) 회전 90, 의자 (−4.85, −1.6) |
| 서남쪽 구석·남쪽 벽 | `SW_Box_1·2·3`, `South_Chair` | OPS `Storage_cardboard_box_A·C`·`Storage_cardboardbox`, `Chair_wooden` | (−4.4, −3.45)(2단)·(−3.7, −3.6), 의자 (−2.2, −3.5) |
| 금고 서쪽(문 앞 아님) | `Safe_MetalBox`(+ `_Folder`) | OPS `Storage_metal_box_A`, `Folder_A` | (4.7, −3.55) — 금고 문 앞(z ≥ −2.55)은 비움 |

- 모두 Batching Static, 프리팹 콜라이더 그대로(82개, 트리거 0). 소품에 `FieldInteractable`·`EvidencePickup` 없음
- 증거·금고·가구 상호작용·증거 트리거·복도 감정서 탁자는 바꾸지 않았다

## 3. 방 표지판·현장 출구 문

| 오브젝트 | 내용 |
|---|---|
| `Field/RoomSigns/Sign_room_*` ×5 | 문 동쪽 옆(문 중심 x + 0.85), 높이 2.05, 복도 쪽 벽에서 0.58 m 튀어나온 **양면 판**(복도 양 끝에서 읽히게). 0.58 × 0.29 m 금색 테두리(`Field_Gold`) + 흰 판(`Field_PaperWhite`) + TMP 3D 검은 글자(Pretendard Black, 자동 크기) 앞뒤 둘. 방 이름은 타이머와 같은 DB 기준: 대기실·짐 보관소·숙소·심사 사무실·프레스룸. 콜라이더 없음 |
| `Field/FieldExitDoorVisual/Door` | 사무실 출구와 같은 모델 `Assets/Assets/Office Room Furniture/OfficeRoom/Door_1.fbx`(문틀 + 문짝 메시, 재질 `Door_1_1.mat` — 이미 git 에 있음). 사무실은 2.6배 크기라 실척 1.09 × 2.30 m 로 줄여(배율 0.722) 서쪽 벽(x −17.89)에 붙임, z 0. 콜라이더 없음 |
| `Field/FieldExitDoorVisual/Sign_Interrogation` | 문 위(높이 2.58) `심문실` 표지 0.84 × 0.29 m, 방 표지판과 같은 색 |

- `FieldFlow/FieldExitDoor`(ZoneDoor, "수사 마치고 심문실로", E 두 번)는 그대로. 점 에임 대상 아님

## 4. 현장 진입 안내 한 번

- **끈 트리거 5개**(GameObject 비활성, 문구 그대로 남음): `Room_room_keep/room_keep_Trigger`, `room_lodging_Trigger`, `room_stay_Trigger`, `Room_room_panel/room_panel_Trigger`, `room_press_Trigger`
- **`Field/FieldEntryGuide`**(새, 현장 로컬 (−15.5, 1.25, 0)): `HelperDialogueTrigger`(김서연 스크립트 그대로) — `dialogueText` = `FieldUI/HelperDialogue`, `guideText` = `HelperDialogue/Text`, `nextUI` 비움, `messageTime` 2(다섯 트리거와 같음). 트리거 상자 둘:
  - 상자 1: x −15.66 ~ −15.38, 복도 전체 폭 z −1.85 ~ 1.85 — 시작 자리 캡슐(x ≤ −15.7)에 닿지 않는 바로 앞
  - 상자 2: x −15.38 ~ −14.40, z −0.6 ~ 1.85 — 가운데·북쪽 통로를 1 m 더 덮는다. 감정서 `autopsy_report` 트리거(z ≤ −0.65)와 안 겹치게 남쪽은 비움
  - **왜 둘인가**: 처음 상자 1 하나(0.24 m)로 시험했을 때 백그라운드 에디터의 낮은 프레임에서 첫 걸음이 상자를 한 프레임에 건너뛰어 안내가 뜨지 않았다(다섯 방을 돌고 돌아올 때에야 뜸). 두 상자로 고친 뒤 두 번 시험에서 모두 첫 걸음(0.17 m 움직임)에 떴다
- **안내 4줄(사용자 확정 — "다 괜찮아")**:
  1. `현장에 도착했다. 조사할 방은 다섯 곳.`
  2. `방마다 머물 수 있는 시간은 2분. 복도에서는 시간이 멈춘다.`
  3. `제한 시간 안에 최대한 많은 증거를 찾아라.`
  4. `수사를 마치면 복도 서쪽 끝 문으로 심문실에 간다.`
- 한 번 뜬 뒤 다시 안 뜨는 것은 스크립트 그대로(`hasTriggered`). "처음부터 다시 하기"(`GameRestart` → 씬 재로드)면 다시 뜬다. `GameFlowManager.Restart()`(씬 재로드 없이 시작 구역으로)만 부르는 경로에서는 다시 안 뜬다 — 지금 게임의 다시 하기 버튼은 `GameRestart` 를 쓴다
- 트리거 겹침: 켜진 트리거 23개(`FieldFlow/Area_*` 제외) **서로 겹침 0**, 시작 자리 캡슐에 닿는 트리거 0

## 5. Play 확인 (2층, 에디터 메인 트리, 인스턴스 CrimeScene)

사무실(오프닝)에서 사무실 문 `ZoneDoor` 의 잠금을 풀고 E 처리의 `Go()` 를 불러 페이드 → 현장으로 들어갔다. 이동은 `CharacterController.Move`(3 m/s), 가구 조작은 `FieldInteractable.Operate()`, 획득은 `EvidenceState.Acquire()`, 출구는 `ZoneDoor` 의 첫 E(`confirming`) → `Go()`.

| # | 확인 | 결과 |
|---|---|---|
| 1 | 현장에 들어온 직후 첫 걸음 | **통과(고친 뒤).** 시작 자리에 서 있는 동안 안 뜨고, 첫 걸음에 4줄이 2초 간격 → 끝나면 `timeScale` 1·조작 복귀 |
| 2 | 방에 처음 들어갈 때 | **통과.** 다섯 방 모두 방 타이머는 시작되고 조력자 대사는 안 뜬다 |
| 3 | 시작 자리 앞을 다시 지날 때 | **통과.** 서쪽으로 지났다 다시 동쪽으로 와도 안 뜬다 |
| 4 | 다시 하기 → 현장 | **통과.** 씬 재로드(`GameRestart` 와 같은 `SceneManager.LoadScene`) → 사무실 문 → 현장 → 첫 걸음에 다시 한 번 뜬다. 서버 초기화는 부르지 않았다 |
| 5 | 방 표지판 | **통과.** 다섯 방 모두 문 옆에 보이고 복도에서 읽힌다(`02_corridor_signs.jpg`·`03_sign_close.jpg`) |
| 6 | 현장 출구 | **통과.** 서쪽 끝에 문이 보이고, 문 앞(x −17.52 까지 걸어감 — 트리거 안)에서 `수사 마치고 심문실로 [E]` → `한 번 더 누르면 이동 [E]` → 심문실 |
| 7 | 심사 사무실 | **통과.** 소품 사이에서 약혼 기사 `수집 [E]`(포커스 `engagement`), 금고 문 `금고 문 열기 [E]` → 열고 다가서 입금증·사진 `수집 [E]`, 실서버 획득 3개 성공 |
| 8 | 동선 | **통과.** 심사 사무실 23곳(새 소품 앞·사이 포함) + 복도·출구 문 앞·감정서 탁자 앞·동쪽 끝 5곳, 28곳 모두 도착(오차 ≤ 0.05 m), 높이 변화 0.003 m. 막힘·끼임·낙하 없음 |
| 9 | 콘솔·재질 | **통과.** 에러 0, 경고는 기존 4줄(팀원 인벤토리 로그 2, 감정서 아이콘 없음 2). `Field` 렌더러 544개 분홍·빈 재질·Missing 0 |
| — | 서버 상태 | 2층 획득 3개 → `ResetAll` 0개. 사용자 3층 Play 중 획득 5개 → `ResetAll` 0개. `/use` 안 부름. 사용자가 심문실에서 진행한 기록은 증거 reset 대상이 아니라 그대로 |

## 6. 사용자 확인 (3층)

| 질문 | 답 |
|---|---|
| 현장 진입 안내 — 문구 4줄·한 번만 | **"다 괜찮아"** — 4줄 확정 |
| 심사 사무실 — 허전하지 않은가, 찾기 난이도 | **괜찮음** |
| 표지판·출구 문 — 모양·자리 | **괜찮음** + 색 변경(아래) |

**사용자 확정값** (같은 커밋 `c1c0949` 안 — 이번 통합에서 새로 만든 배치의 값)

| 파일 | 값 | 전 | 후 |
|---|---|---|---|
| `Field.prefab` | `Room_room_panel/Furniture/Safe/Door` `FieldInteractable.highlight` | true | **false**(금고 윤곽선 없음) |
| `Field.prefab` | 표지판 6개(`RoomSigns/*`, `Sign_Interrogation`) 안쪽 판 재질 | `Field_BlackGloss` | **`Field_PaperWhite`** |
| `Field.prefab` | 같은 표지판 글자 색 | 연금색 (1, 0.9, 0.62) | **검은색 (0.05, 0.05, 0.05)** |

(테두리는 처음부터 금색 `Field_Gold`)

## 7. 브레인에 넘긴 것 (새 동작 — 이 PR 범위 밖)

- 원문: "방마다 들어갔을때 2분 지나고 나올수 있도록 문을 만들어야해". 뜻을 물어 사용자가 고른 것: **"들어가면 2분간 못 나옴"** — 방에 들어가면 문이 닫히고 2분이 지나야 문이 열려 직접 걸어 나온다
- 지금 동작: `FieldRoomTimer` 가 시간 소진 때 플레이어를 `exitPoint`(복도)로 옮기고 보이지 않는 `doorBlocker` 를 켠다. 방 문간에는 문이 없다 → 코드 변경 필요(들어설 때 닫기·소진 때 열기·순간이동 제거·나온 뒤 재진입 처리). 문 메시는 이번 출구 문과 같은 `Door_1.fbx` 를 쓸 수 있다
- 안내 둘째 줄 "복도에서는 시간이 멈춘다" 도 그 결정에 맞춰야 할 수 있다

## 8. 스크린샷

- 저장소 `Docs/Reviews/images/2026-10-14_FieldFollowup/`: `00_check_sheet.jpg`(사용자 확인용 한 장 — 표지판 색 바꾸기 전), `01_guide_first_step.jpg`, `02_corridor_signs.jpg`·`03_sign_close.jpg`·`04_exit_door.jpg`(색 바꾼 뒤), `05_exit_prompt.jpg`(`한 번 더 누르면 이동 [E]`), `06_panel_enter.jpg`, `07_panel_table.jpg`, `08_panel_top.jpg`, `09_safe_open_with_props.jpg`
- 원본(git 밖): 메인 트리 `Temp/Shots/FieldFollowup/` — `play_*.png`, `e_*`·`e2_*.png`

## 9. git

- 커밋 `c1c0949` `[Design] 현장 후속 — 심사 사무실 소품·방 표지판·진입 안내·출구 문`, PR **#470**, 1 file(`Assets/Jeong/Prefabs/Field.prefab`, +14,335 / −7,967)
- **`git add -f` 0개** — `GetDependencies` 570개 모두 git 에 있음
- 프리팹 HEAD 객체 비교: 추가 209(소품 프리팹 인스턴스 32 + 표지판·출구 문·안내 트리거), 바뀜 8(다섯 트리거 `m_IsActive`, 금고 문 `FieldInteractable`, `Field`·`Room_room_panel` 자식 목록), 지움 0
- `Main_Scene` 은 디스크에서 바뀌지 않았다. 에디터 메모리상 dirty(현장 Play 때 URP 조명 컴포넌트 잡음)는 저장하지 않고 머지 뒤 씬을 디스크 상태로 다시 열어 지웠다
- 머지: 사용자 채팅 승인 → 메인 트리 `git switch main`(브랜치 놓기) → `gh pr merge 470 --merge --delete-branch --admin` → `6676c34`, `git pull --ff-only`. 원격·로컬 브랜치 삭제 확인

## 10. 정리

- 이번 라운드에 칩 세션 없음, 지울 워크트리 없음. 이 세션 cwd `xenodochial-cohen-3c92c0` 는 남김(브레인 지시 — 이 세션은 보관하지 않음)
- 메인 트리 `main` `6676c34`, 변경은 `Packages/*` MCP 줄뿐

## 문서 영향

- `Docs/204_rooms_notebook.md` — 조력자(`HelperDialogueTrigger`)가 **현장에서는 방마다가 아니라 현장 진입 때 한 번**: 다섯 방 트리거(`room_*_Trigger`)는 꺼 둠(문구 남음), `Field/FieldEntryGuide` 가 시작 자리 앞에서 안내 4줄(4장), 대사창은 `FieldUI/HelperDialogue`(정서윤 프리팹 안). 김서연에게 알리는 것은 사용자 몫
- `Docs/Specs/Field_Structure.md` — 현장 루트에 `FieldEntryGuide`·`RoomSigns`(방 표지판 5)·`FieldExitDoorVisual`(출구 문 + `심문실` 표지) 추가, 다섯 조력자 트리거 꺼짐(285·291·296행 근처), 심사 사무실 소품 완료(120행)
- `Docs/Specs/Field_Flow_Timer.md` — 현장 출구에 보이는 문(사무실과 같은 `Door_1.fbx`) + `심문실` 표지, 동작은 그대로(86행 "에임 대상 아님" 유지). 현장 진입 안내 한 번(위)
- `Docs/Planning/남은작업_2026-10-27.md` — 30행 "현장 후속" `[~]` → `[x]`(#470), 33행 조력자 대사 → 현장 진입 한 번으로 바뀜 반영. 새 줄: "방 문 — 들어가면 2분간 못 나옴"(사용자 요청, 브레인 판단 대기, 7장)
