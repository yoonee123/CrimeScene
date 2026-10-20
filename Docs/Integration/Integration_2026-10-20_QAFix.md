# 통합 지시: 관통 QA 수정 (1단계 씬·프리팹 값 / 2단계 UNITY-269·270·271 머지·연결)

- 대상 브랜치:
  - **1단계 `feat/qa-fix-values`** — 이 세션이 `origin/main` 에서 만든다. 코드 없이 씬·프리팹 값만(2장)
  - **2단계 `feat/qa-fix-hookup`** — 1단계 PR 머지 뒤 `origin/main` 에서. 코드 PR 셋 머지 뒤 연결(3장). **브레인이 "2단계 시작" 메시지를 보낼 때만** 시작한다(세 작업 VERIFIED 뒤)
- 작성: `[브레인] 발표 마감 (10-20 인계)`, 2026-10-20
- 근거: 관통 QA 보고 `Reviews/2026-10-21_FullQA.md`(#571) 4장 발견 표·5장 사용자 말. 사용자 결정은 체크리스트 `Planning/남은작업_2026-10-27.md` C "QA 수정"(2026-10-20)
- 성격: 메인 트리에서, UnityMCP 인스턴스가 **CrimeScene** 인지 매번 확인(세션에 Unity 도구가 안 붙었으면 `http://127.0.0.1:8080/mcp` 에 JSON-RPC 직접 — 메모리 `unity-mcp-curl-fallback`). Unity 에디터는 사용자가 켜 둔다. **빌드 프리즈** — 적힌 값만 바꾼다
- Jira 는 갱신하지 않는다(사용자 요청 때만)

## 0. 묶음 표

| 작업 id | PR | 브랜치 | 검증 head | 상태 | S3 보고 | 합류 |
|---|---|---|---|---|---|---|
| (값) F1·F2·F4·F5·F6·F8·F15 | 1단계 PR | `feat/qa-fix-values` | — | 이 통합 | — (코드 없음) | 1단계 |
| UNITY-269 부드러운 착석 소리 | #570 | `feat/sit-sfx-soft` | (S3 뒤 브레인이 알림) | IMPLEMENTED | (S3 묶음 보고) | 2단계 |
| UNITY-270 QA 수정 가(엔딩·지목·R·선택·F9·서버 정렬) | (S2 뒤) | `fix/qa-flow-ending` | (S3 뒤) | READY | (S3 묶음 보고) | 2단계 |
| UNITY-271 QA 수정 나(페이드 이동·진입 안내·수첩 탭·보고서 아이콘) | (S2 뒤) | `fix/qa-field-notebook-report` | (S3 뒤) | READY | (S3 묶음 보고) | 2단계 |
| UNITY-272 가구 조작 소리(F4 3층 뒤, 2026-10-20 추가) | (S2 뒤) | `feat/furniture-sfx` | (S3 뒤) | READY | (S3 묶음 보고) | 2단계 |
| UNITY-273 한지호 서버 PR #561(DB 연동·save_id 격리) + 배포 전 수정(2026-10-20 추가 — 사용자 결정) | #561 | `Server-DB-Session` | `a9aaef03d1b9540827c2669214e5c33b877b0d3b` | VERIFIED | `Reviews/2026-10-20_S3_PR561_ServerDb.md`(#583·#587 재확인) | 2단계(서버) |

- 1단계는 코드가 없어 S3 를 거치지 않는다(값만 — 씬·프리팹 배치·연결). 바뀐 값은 보고서에 전·후 표로 남긴다

## 1. 브레인 판단

- **F2 이름표는 DB `room_id` 뜻을 따른다**(`100_game_design.md` 59~66): `room_stay` 대기실 · `room_keep` 짐 보관소 · `room_lodging` 숙소 · `room_panel` 심사 사무실 · `room_press` 프레스룸
- **F4 가구 '드르륵'은 `Sfx_Door_Short` 로 바꾼다** — 사용자 "옷장 열 때 딸깍 소리하고 비슷한 소리". 앞 지시서·`Specs/Sit_Sfx_Soft.md` 4장의 "현장 캐리어·상자의 의자 끄는 소리는 그대로" 는 이것으로 바뀐다. 3층에서 어색하면 그 칸만 비운다(값)
- **F13 일찍 나가기(E 두 번)는 그대로**(271 명세 1장) — 시간 끝만 페이드 이동
- F17·F18·F20·F21 은 고치지 않는다(체크리스트 C). F17·F18 은 대본에서
- 팀원 폴더 결함은 발표 전까지 요청·알림 없이 우리가 고친다(`CLAUDE.md` 3-1). 팀원 프리팹이 섞인 PR 은 **사용자 직접 머지**

## 편집 허용 파일

- `Assets/Main/Main_Scene.unity` — 에디터로만
- `Assets/Jeong/Prefabs/Field.prefab` — 에디터로만(팀원 방은 중첩 인스턴스 덮어쓰기)
- `Assets/Yeonju/Prefabs/Field/Room_room_stay.prefab` — 에디터로만, F15 만
- `Docs/Reviews/2026-10-20_Integration_QAFix.md`(1단계·2단계를 한 보고서에 — 1단계 뒤 먼저 PR, 2단계 뒤 덧붙임) + 정본 문서 반영(`## 문서 영향` 의 파일 — 예상: `Specs/Field_Room_Door.md`·`Specs/Ending_Video.md`·`Specs/Demo_Skip.md`·`Specs/Sound_Hookup.md`·`Specs/Forensics_Round2.md`(슬롯 수)·`202_interrogation.md`·`204_rooms_notebook.md`·`206_server.md`). **`Planning/남은작업_2026-10-27.md` 는 고치지 않는다**(브레인 몫)
- 2단계의 EC2 서버 배포(`206_server.md` 6장)

`.cs`·음원·영상·`Server/` 코드는 바꾸지 않는다(코드는 S2 PR 로만).

## 2. 1단계 — 씬·프리팹 값 (지금 바로)

| # | 무엇 | 어디 | 바꿀 값 |
|---|---|---|---|
| F1 **막힘** | 아이템 칸 23 → 25 | `Main_Scene` 아이템 `contentTransform`(:63597) 아래 | `ItemSlot` 프리팹 인스턴스 2개를 끝에 추가(같은 배치·크기). `prePlacedSlots` 는 비어 있어 자동 수집 — 그대로 둔다. 짐 보관소 휴대폰(`victim_sp`)·숙소 졸업앨범(`yearbook`)을 주우면 칸에 보이는지 |
| F2 | 수첩 방 탭 이름표 엇갈림 | `Main_Scene` 수첩 탭 버튼(:16152·:23844·:24202·:51556 등) | 탭 버튼 i 의 **이름표 = `RoomInventoryManager.roomContentMappings[i]` 의 방 표시명**, OnClick `OnClickTab(그 roomId)`. `NotebookManager.tabPages[i]` 와 같은 순서가 되게(271 F3 이 이 순서를 쓴다). 여섯째 버튼(`tabPages[5]`, 용의자 탭으로 추정)도 `OnClickTab(room_keep)` 을 부르는 것으로 보인다 — 확인해 용의자 탭이면 그 호출을 뺀다 |
| F4 | 가구 '드르륵' | `Field.prefab` `FieldInteractable.sfx` 가 `의자 끄는 소리_649068.wav` 인 칸: Carrier_Big(:3914)·ShelfN_Box_2(:22997)·Carrier_Small(:40065)·대기실 carton (3)·(5)·Single-Transflex (1)(:38403·:38413·:38443) | `Sfx_Door_Short`. 다 넣은 뒤 `Field.prefab` 에 의자 끄는 소리 참조 0 확인 |
| F5 | 폴리스 라인 | `Field.prefab` `Room_room_keep/Props` PoliceTape_TornR·TornL·Top(:24414·:26475·:36627) | 공중에 뜨지 않게 문틀(벽)에 붙인다 — 문짝이 열려도 남는 자리. **다른 네 방 문에도** 같은 원본(`seo/.../crime_tape_short_01.prefab`)으로 같은 모양을 붙인다(`Field.prefab` 의 방 인스턴스 덮어쓰기). 대기실 `police (1)/polica3` 가 폴리스 라인이면 겹치지 않게 |
| F6 | 심문실 문(현장 출구) | `Field.prefab` 현장 출구 `ZoneDoor`/`InterrogationDoor` | **복도 반대 끝**으로 옮긴다. 시작 자리(`PlayerSpawn`)·진입 안내 트리거와 겹치지 않게, 상호작용 거리 안에서 E 가 뜨는지 |
| F8 | 심문 입력칸 커서·글자 위치 | `Main_Scene` 채팅 `TMP_InputField`(`ChatManager.inputField`·`Inter_UI.chatInputField`)의 Text Area·Placeholder·Text | 깜빡이는 커서와 첫 글자가 **'질'(Placeholder 첫 글자) 앞에서** 시작하게 — 셋의 왼쪽 여백·정렬을 맞춘다(사진은 QA 보고서 5장 사용자 말). 고친 값 전·후를 보고서에 |
| F15 | 대기실 메이크업 상자 | `Yeonju/Prefabs/Field/Room_room_stay.prefab` Table1 → `makeup_bag` | 처음부터 '밑을 본다'로 생기지 않게 — **옆의 닫힌 상자를 열면 나오는** 구성으로(기존 `FieldInteractable` 열기 + 그 안에 증거). 증거 `makeup_bag` 의 `EvidencePickup` 값(item_id)은 그대로 |

순서:
1. `[통합]` 선언 → 메인 트리 `main`·깨끗(MCP 두 줄·`wallet_01.mat` 잡음 제외) → `git pull --ff-only origin main` → `git switch -c feat/qa-fix-values`
2. 에디터 컴파일 에러 0 → 위 표 → 2층 확인(5장 1단계 칸)
3. 커밋 `[Design] 관통 QA 수정 — 아이템 칸·수첩 탭·가구 소리·폴리스 라인·심문실 문·입력칸·메이크업 상자`(잡음은 걸러 `git apply --cached`), PR `--base main`(제목·브랜치에 작업 id 없음) — `Assets/Main`·`Assets/Yeonju` 라 **사용자 직접 머지**
4. 사용자 머지 뒤 `git switch main` → pull → 보고서 1단계 부분 docs PR(정본 문서 반영 포함 — F1 슬롯 수 `Specs/Forensics_Round2.md:154` 등, 바로 머지) → 브레인에 한 줄. **2단계는 브레인 메시지를 기다린다**

## 3. 2단계 — 코드 PR 셋 머지·연결 (브레인이 "2단계 시작" 을 보낼 때)

1. 착수 조건: 269·270·271·272·273 **VERIFIED**, 원격 head 가 브레인이 알린 검증 해시 → `python ~/.claude/hooks/task_guard.py set UNITY-269 INTEGRATION_READY --role integration`(270·271·272·273 도)
2. 머지: #570 은 `Assets/Jeong` 만이라 채팅 보고 → **사용자 채팅 승인** → `gh pr merge 570 --merge --admin`. 270(`Assets/Jiho` 섞임)·271(`Assets/Sleepyeon` 섞임)은 **사용자 직접 머지**를 부탁한다. 브랜치를 잡은 워크트리가 있으면 `--delete-branch` 없이. 머지 직전 브레인에 그 S2 보관을 요청하고 회신을 받는다(홈 규약 4장 7단계) **#561 은 #579 뒤에**(S3 권장 — 둘 다 `Server/index.js`, 합친 트리 131/131) — 팀원이 올린 PR 이라 **사용자 직접 머지**.
3. `git pull` → `git switch -c feat/qa-fix-hookup` → 에디터 컴파일 에러 0 → 연결:

| 작업 | 연결 |
|---|---|
| 269 | `Inter_Manager.playerSitClip`, `SuspectEntrance` 다섯 `sitClip`·`standClip` ← `Assets/Jeong/Audio/Sfx/Sfx_Sit_Soft.wav`(`Main_Scene` 의 `InterragationRoom` 인스턴스 덮어쓰기). `Specs/Sit_Sfx_Soft.md` 4장 |
| 272 | F4 9칸의 `FieldInteractable.openClip`·`closeClip`(`sfx` 가 아니다 — 1단계 보고서, 지금 `Sfx_Door_Short`) + F15 대기실 `MakeupChest` 의 `openClip`·`closeClip` ← 새 가구 음원(`Field.prefab`·`Room_room_stay.prefab`). `Specs/Furniture_Sfx.md` 4장, 칸 배분은 S2 보고서(브레인 판단 2026-10-20: 상자라 MakeupChest 도 포함) |
| 270 F9 | `EndingCanvas` Screen 뒤 검은 전체 화면 Image, `startTimeSuccess`·`startTimeFail`(S2 보고서 값), **성공 영상 `skipFromSuccess` 3.8·`skipToSuccess` 6.2**(미리보기 사용자 결정 2026-10-20 — 명세 1-1). 실패 영상도 보고 깜빡임이 있으면 사용자와 구간을 정해 `skipFromFail`·`skipToFail`(값 — 이 자리에서) |
| F15 덧 | 대기실 `MakeupChest` 의 `FieldInteractable.highlight` 끄기(다른 현장 가구는 모두 꺼짐 — 미리보기 사용자 "하이라이팅 꺼", 1단계 누락. `Room_room_stay.prefab` 값) |
| 270 F14 | 상단 [기록] 아이콘(`InterragationRoom/InterrogationTopUI`)에 `[R]` 표시 |
| 270 F1 + 273 | **EC2 서버 배포 한 번**(#579 `ORDER BY item_id` + #561 DB 연동, 둘 다 머지 뒤) — `206_server.md` 6장. 배포 전 `.env` `JWT_SECRET` 줄 확인(값 미출력). 배포 직후 실측: `GET /api/inventory` 순서, 실서버에서 결정적 증거 하나 제출 → `evidenceValid: true`·`evidenceDelta > 0`, 무관 증거 → `false`, pm2 로그에 `[getEvidenceTier Error]` 없음, 시험 계정 로그인 200·`save_id`(사용자가 로그인). 실패면 이전 배포 커밋으로 되돌리고 `pm2 restart crime-server`(S3 보고 '배포 때 확인할 것'). 실서버 쓰기는 끝나면 새 게임 초기화 |
| 271 F12 | 진입 안내 참조(`FieldEntryGuide` 의 `HelperDialogueTrigger`) 연결, 진입 안내 2번째 줄 문구 ← S2 제안(⚠ 3층에서 사용자 확인). **같은 판 `messages[4]` 의 `복도 서쪽 끝 문으로` → `복도 동쪽 끝 문으로`**(F6 로 출구가 옮겨졌다 — 브레인 판단 2026-10-20, 문구 값) |
| 271 F7 | `RoundUI/BreakPanel/ForensicsReportPanel/Box` 를 **사용자 확정 초안 D "2단 가운데형"**(2026-10-20 미리보기, 기준 그림 공유 노트 폴더 `forensics_report_draftD_2026-10-20.png` — **이 그림과 같게**가 합격 기준)으로. 1920×1080 기준: 카드 1440×820, 안내판 카드와 같은 RoundedRect Sliced 테두리 `#2E5877`·안 `#122536` / 왼쪽 위 라벨 "국과수 감정 결과"(22, `#8FB3CC`), 오른쪽 위 ×(44) / 왼쪽 이미지 틀 460×460(왼쪽 60, 세로 가운데, 안쪽 여백 10, preserveAspect) = `iconImage` / 오른쪽 글 칸(이미지 오른쪽 56 띄움·오른쪽 60) 세로 가운데: 제목 44 Bold 흰색 가운데 → 구분선(2, `#2E5877`) → 본문 28 `#C9D6E0` 가운데(줄 간격 24) / 아래 가운데 닫기 버튼 240×64 `#2A7193` 흰 글자 24. 만든 뒤 기준 그림·안내판 카드와 나란히 캡처를 보고서에 |

4. 커밋 `[Design] 관통 QA 수정 연결 — 착석 소리·엔딩·[R]·진입 안내·감정 보고서`, PR `--base main` — **사용자 직접 머지**
5. 머지 뒤 `git switch main` → pull → `task_guard.py set UNITY-269 INTEGRATED --role integration`(270·271 도) → 보고서 2단계 덧붙여 docs PR(정본 문서 반영, 바로 머지) → 6장 정리

## 4. 2단계 S2 보고서 확인

- 270·271 S2 보고서의 `## 인스펙터 연결` 이 3장 표와 다르면 보고서 쪽을 따르되, 다른 점을 보고서에 적는다. 표에 없는 연결이 필요하면 하지 말고 브레인에

## 5. 확인

**2층(통합 혼자)** — 실서버 획득은 끝나면 `/api/inventory/reset`, `/use` 금지. 발표 모드는 켜지 않는다(필요하면 사용자 승인)

| 단계 | # | 확인 | 기대 |
|---|---|---|---|
| 1 | F1 | 휴대폰·졸업앨범 획득 → 심문 아이템 칸 | 보임(보임 수가 획득 수와 같다) |
| 1 | F2 | 방마다 증거 하나 → 수첩 탭 | 그 방 이름 탭에 보인다 |
| 1 | F4 | 캐리어·선반 상자·대기실 상자 | 딸깍(문 소리), 드르륵 없음 |
| 1 | F5 | 다섯 방 문 | 폴리스 라인이 문틀에 붙어 있고 문이 열려도 떠 보이지 않음 |
| 1 | F6 | 복도 반대 끝 문 | E 로 심문실 |
| 1 | F8 | 입력칸 클릭·타이핑 | 커서·글자가 '질' 자리에서 시작 |
| 1 | F15 | 대기실 닫힌 상자 열기 | 메이크업 상자 나옴, 처음부터 생기지 않음 |
| 2 | 269 | 앉기·일어나기 | 부드러운 '털썩' |
| 2 | F9·F10·F11 | 지목 → 엔딩 | 문구 없이 바로 영상, 시작 깜빡임 없음, 끝나면 로그인 화면 |
| 2 | F14 | 서 있을 때 R / 채팅 입력 중 R | 기록 열림·닫힘 / 글자로 들어감 |
| 2 | F16 | 아이템 선택 → 돌려보내기 → 다른 아이템 선택 | 선택이 풀려 있고 "중복 선택" 안 뜸 |
| 2 | F19 | 발표 모드에서 오프닝 F9 | 현장으로, 플레이어 조작 정상 |
| 2 | F13 | 방 2분 끝(발표 모드면 짧게) | 검은 화면 → 문 앞, 문 닫힘, 다시 못 들어감 / 마지막 방 → 심문실 / 일찍 나가기는 지금처럼 |
| 2 | F12 | 현장 진입 | 바로 안내, 그동안 이동 안 됨, 두 번 안 뜸 |
| 2 | F3 | 방에서 Tab | 그 방 탭 |
| 2 | F7 | 감정 → 보고서 | 안내판 모양 + 아이템 이미지 |

- 콘솔 에러 0, 테스트 전체(에디터 테스트·`Server` `npm test`)
- **3층(사용자, 3개 안팎)** — 1단계: 폴리스 라인·심문실 문 위치·가구 소리. 2단계: 엔딩 흐름, 페이드 이동 느낌, 감정 보고서 모양. 즉석 값 조정은 홈 규약 4장 D 대로

## 6. 정리

- 머지된 브랜치·이 라운드 칩의 로컬 브랜치 삭제. **칩 워크트리는 지우지 않는다**(앱 몫). 브레인 `EnterWorktree` 워크트리 `brain-presentation-1016` 은 지운다(지우기 직전 `git worktree list`·열린 세션 확인, 커밋 안 된 파일 있으면 보고)

## 7. 문서 영향 (보고서 끝 `## 문서 영향` 에 — 고친 정본 문서를 한 줄씩)
