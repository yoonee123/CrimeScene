# 통합 보고: 현장 심사 사무실(room_panel) 꾸미기·증거 3개, 감정서 2종 복도 배치, 조력자 대사 트리거

- 입력: `Docs/Integration/Integration_2026-10-13_FieldPanelReports.md`(4-1 덧붙임 포함), 기준 그림 `Docs/Specs/images/Field_room_panel_Plan.svg`
- 세션: `[통합] 심사 사무실·감정서·조력자 대사 트리거`, 2026-10-14
- 대상 브랜치: `feat/field-room-panel` → **PR #465**(커밋 `3f547fd`). seo 경로가 섞여 **사용자 직접 머지 대상**(바인딩 4절)
- 작업 보드 비대상(코드 없음), Jira 없음
- 후속: 사용자 3층 요청은 `Integration_2026-10-14_FieldPanelProps.md`("현장 후속", 브랜치 `feat/field-followup`, #464·#466)로 따로 한다 — 7장

## 1. 결과 요약

- 기준 그림대로 `Assets/Jeong/Prefabs/Field.prefab` 의 `Room_room_panel` 아래에 지었다(에디터, MCP 스크립트). 증거는 노출 1(약혼 기사)·금고 2(입금증·사진 — 문 하나로 함께)
- 감정서 2종은 새 `Field/ReportTable`(복도 남쪽 벽, 시작 자리 앞)에 노출
- 4-1: 조력자 대사 트리거 5개를 각 방 문 안쪽으로 옮기고, `FieldUI` 아래 새 대사창 `HelperDialogue` 에 연결했다. **경고 6줄이 사라졌고** 다섯 방 모두 처음 들어설 때 대사가 뜬다
- Play 확인(2층) 7항목 통과. 동선 첫 시험에서 응접 탁자 위로 올라서는 문제를 찾아 콜라이더로 막고 다시 통과. 실서버 획득 5개 뒤 `/api/inventory/reset` 으로 0개 복구
- 사용자 3층: 대사창 0.85배(그 자리에서 고침), **소품 추가 요청**(허전해서 찾기 너무 쉬움)과 **방 표지판·현장 진입 안내 한 번·출구 문**은 브레인이 후속 지시서로 묶었다

## 2. 쓴 에셋 (방 로컬, 방 중심 원점, x 동·z 북. 문은 북쪽 벽 가운데)

| 그림 | 오브젝트 | 에셋 | 위치·회전 |
|---|---|---|---|
| 서쪽 책장·서류철 | `Furniture/Bookshelf_W` | OPS `Bookshelf_A`(책 포함) | (−5.86, 1.5) 회전 90, 뒤판이 벽 |
| 응접 낮은 탁자 | `Furniture/CoffeeTable` | OPS `Table_meeting` 축소(0.371, 0.577, 0.5) → 1.3 × 0.45 × 0.75 m | (−3.4~−3.5, 2.4). **탁자 전체 BoxCollider 1.3 × 0.9 × 0.75 m 추가**(올라서기 방지, 6장 4번) |
| 2인 소파 | `Furniture/Couch_2seat` | OPS `Couch_2seat` | (−3.5, 1.15) 회전 0(탁자를 봄) |
| 1인 소파 | `Furniture/Couch_1seat` | OPS `Couch_1seat` | (−1.95, 2.4) 회전 270(탁자를 봄) |
| 동쪽 서류 캐비닛 | `Furniture/FileCabinet_E` | OPS `Cabinet_A` | (5.63, 2.7) 회전 270 |
| 동쪽 심사표 보드 | `Props/ScoreBoard` | 단순 판 + TMP 3D("미인대회 본선 심사표", 번호·외모·워킹·인터뷰·합계 5줄) | (5.85, 1.5, 0) 회전 90, 1.66 × 1.06 m |
| 대표 책상·의자 | `Furniture/Desk`, `Furniture/DeskChair` | OPS `Table_wooden_A`, OPS `Chair_spinning` | 책상 (0, −1.0), 의자 (0, −1.9) 회전 0(문을 봄) |
| 책상 위 | `Props/Desk_Lamp·Desk_Phone·Desk_Papers·Desk_Mug` | OPS `Lamp_desk`·`Phone`·`Papers_pile`·`Mug` | 책상 위 y 0.82 |
| 트로피·상패 진열장 | `Furniture/Display_1~4`, `Props/Trophy_1~5` | OPS `Table_cabinet_A` ×4, 트로피는 단순 메시(금색 컵, 0.9~1.5배) | 진열장 x −1.0~1.0 뒤판 z −3.86, 트로피 y 0.772 z −3.5 |
| 위 벽 리조트 액자·상장 | `Props/ResortPhoto`, `Props/Award_W·E` | OPS `Painting_H`(야자수 해변) ×1.3, Police `FramedAward` ×2 | (0, 1.85, −3.86), 상장 (−1.0 / 1.1, 1.62, −3.85) |
| (그림에 없음) 북쪽 벽 액자 | `Props/ResortPhoto_N` | OPS `Painting_I`(섬 리조트) ×1.1 | (−3.5, 1.75, 3.86) 회전 180 |
| 동남쪽 금고 | `Furniture/Safe` | 단순 도형: 본체 0.7 × 0.8 × 0.7 m + 받침 0.3 m, 가운데 선반, 다이얼·손잡이·금색 명판 | (5.5, 0, −3.5), 문은 북쪽 면·동쪽 경첩 |
| 화분 2 | `Props/Plant_SW·SE` | OPS `Plant_A` | (−5.35, −3.4), (3.9, −3.45) |
| 천장등 | `Lighting/CeilingLamp_Desk·Sofa` | Police `CeilingLampB_On`(메시만, 그림자 끔) | (0, 2.915, −0.6), (−3.5, 2.915, 1.9) |

- **그림에서 바꾼 것**: 1890s 액자·화분은 하나당 텍스처 약 90 MB 라 OPS `Painting`·`Plant` 로 바꿨다. 금고에 0.3 m 받침을 둬 **서서 금고 안이 보이게** 했다(받침 없이는 윗판에 가려 위칸 입금증이 안 보였다). 응접 탁자는 팩에 낮은 탁자가 없어 `Table_meeting` 을 줄였다. 책상 위 `Folder_set` 은 문에서 볼 때 트로피를 가려 뺐다
- 정적 가구·소품은 Batching Static 켬. 금고 `Door`·증거 3개·TMP 글자는 끔
- 재질 13개 새로(`Assets/Jeong/Materials/Field/Field_Gold·BlackGloss·SafeBody·SafeInside·SafeChrome·Newsprint·InkGray·PaperWhite·SlipBand·PhotoA·PhotoB·ReportManila·ReportBlue`)

## 3. 증거 3개 + 감정서 2개

모두 샘플 `deposit` 을 복제(복제 전 회색 상자 자리표시 `Mesh` 를 지움), 루트 = 트리거 중심(BoxCollider 1.5 m), 겉모습은 `Visual` 자식, `promptUI`·`player` 비움, `hideWhenAcquired` 켬, `highlight` 끔.

| # | `itemId` | 루트(트리거 중심) | 겉모습 | 찾는 법 |
|---|---|---|---|---|
| 1 | `engagement` | 방 (−3.5, 0.75, 2.6) | 접힌 신문 0.30 × 0.42 m + TMP 제목 "장심사 대표, 재벌가 딸과 약혼"·부제 + 사진 칸·글줄, 응접 탁자 위 (−3.45, 0.455, 2.4) | 노출 |
| 2 | `deposit` | 방 (5.1, **1.65**, −3.35), 처음 꺼짐 | 입금증 0.20 × 0.10 m + 파란 띠 + TMP "입 금 증"·"₩200,000,000", 금고 위칸 (5.45, 0.712, −3.33) | 금고 문 |
| 3 | `paparazzi` | 방 (5.1, **0.15**, −3.35), 처음 꺼짐 | 사진 3장(흰 테두리 0.10 × 0.15 m), 금고 아래칸 (5.48, 0.342, −3.32) | 같은 금고 문 |
| 4 | `autopsy_report` | 현장 (−14.6, 0.75, −1.4) | 마닐라 봉투 0.25 × 0.34 m + TMP "부검 소견서", 탁자 위 (−14.15, 0.815, −1.45) | 노출 |
| 5 | `phone_forensics` | 현장 (−13.0, 0.75, −1.4) | 파란 서류철 0.24 × 0.32 m + 흰 라벨 + TMP "포렌식 보고서", 탁자 위 (−13.35, 0.815, −1.4) | 노출 |

- **금고 문** `Furniture/Safe/Door`(`FieldInteractable`): 문구 `금고 문 열기`, `promptAfterOpen` 빈 문자열, `revealTargets` = [`deposit`, `paparazzi`], Rotate, `movingPart` = `Door/Hinge`, (0, 90, 0), 0.4초, `openOnce`·`highlight`(반경 4, `FieldOutline.mat`). 트리거는 `Door` 에 있어 **돌지 않는다**(방 x 4.85~5.85, z −2.55~−1.95 — 금고 앞에 서는 자리). 윤곽선은 문짝 메시 5개만 감싼다
- 금고 안 두 증거는 **높이로 띄웠다** — `deposit` y 0.9~2.4, `paparazzi` y −0.6~0.9, x·z 는 같은 4.35~5.85 / −4.1~−2.6. 문을 연 뒤 한 걸음 다가서면 캡슐(높이 1.8 m)이 둘 다에 들어간다(실측)
- **감정서 탁자** `Field/ReportTable`: 현장 (−13.7, 0, −1.43), Police `TableA`(+ BoxCollider 1.66 × 0.8 × 0.88, Batching Static), 복도 남쪽 벽. 남은 통로 2.85 m. 시작 자리 (−16, 0, 0) 에서 동쪽을 볼 때 오른쪽 앞 약 35° 로 바로 보인다. 남쪽은 바깥이라 트리거가 벽 너머로 나가도 옆방이 없다

## 4. 조력자 대사 트리거 (4-1)

| 트리거 | 부모(그대로) | 새 위치(현장 로컬) | `messages` |
|---|---|---|---|
| `room_keep_Trigger` | `Room_room_keep` | (0, 1.25, 3) | "여기는 범인 현장의 짐 보관소입니다." / "피해자 물품을 꼼꼼히 조사하세요" |
| `room_lodging_Trigger` | `Field` 루트 | (12, 1.25, 3) | "여기는 숙소예요. 누군가 머물던 개인 공간이라" / "사적인 물건들이 있어요." |
| `room_stay_Trigger` | `Field` 루트 | (−12, 1.25, 3) | "여기는 대기실이에요. 용의자들이 기다리던 곳이라 흔적이 남아있을 수 있어요." / "물건 가까이 가서 단서를 챙겨보세요" |
| `room_panel_Trigger` | `Room_room_panel` | (−6, 1.25, −3) | "심사위원 장심사의 사무실이에요." / "금고와 책상 위 서류, 기사들을 확인해보세요." |
| `room_press_Trigger` | `Field` 루트 | (6, 1.25, −3) | "여기는 프레스룸이에요. 취재나 보도와 관련된 자료가 남아 있을 수 있어요." / "물건 가까이 가서 단서를 챙겨보세요" |

- **`messages` 가 빈 트리거: 없음**(다섯 모두 2줄)
- 모두 BoxCollider 2 × 2.5 × 1 m(문에서 방 안 0.5~1.5 m), `dialogueText` → `FieldUI/HelperDialogue`, `guideText` → `HelperDialogue/Text`, `nextUI` 비움(`room_stay` 만 `Door_M_open` 에셋을 가리키고 있었다). 셋은 방 루트가 아니라 `Field` 루트 직속이다 — 지시서대로 위치·연결만 바꾸고 부모는 두었다. `HelperDialogueTrigger.cs`(김서연)는 바꾸지 않았다
- 원래 가리키던 `Assets/Sleepyeon/Prefab/InterragationRoom.prefab` 은 대사창이 아니라 **심문실 통째 프리팹**이라 쓰지 않았다. 대신 김서연의 심문실 조력자 UI(`InterUI/Helper_UI`)와 같은 그림으로 `FieldUI/HelperDialogue` 를 만들었다: 아래 가운데(앵커·피벗 (0.5, 0), y 20), 1200 × 400(기준 1920 × 1080) × 0.85배, 배경 `Assets/Sleepyeon/Image/55053f94-…png`, 얼굴 `Assets/Sleepyeon/Image/Helper.png`, 글자 TMP Pretendard Black 34·진한 갈색·왼쪽 가운데, `CanvasGroup` α 0, 시작 꺼짐
- 확인(Play): 다섯 방 모두 처음 들어설 때 대사 1 → 2초 → 대사 2 → 2초 → 사라짐. 대사 중 `timeScale` 0 이라 방 타이머가 `02:00` 그대로였다가 대사 뒤 줄어든다. 심사 사무실에 다시 들어가면 뜨지 않는다. `HelperDialogueTrigger` 경고 0
- **조작을 끄는 방식과의 부딪힘(고치지 않음, 보고)**
  1. **앉은 채 들어가면 대사 뒤 선 자세로 돌아간다.** `FreezePlayer` 가 `PlayerController` 를 껐다 켜고, `PlayerController.OnEnable` 이 구역 재진입용 `StandUpImmediately` 를 부른다(대기실에서 앉기 켜고 들어가 실측: 대사 뒤 `crouchToggled` false)
  2. **대사 중에도 점(`AimDot`)이 보인다.** `FieldAim` 은 `PlayerController.IsBlocked` 만 보는데 `FreezePlayer` 는 컴포넌트만 꺼 `IsBlocked` 가 서지 않는다. 대사 중 트리거 안의 증거는 E 로 주울 수 있는 경로가 열려 있으나, 방 문 안쪽 트리거와 겹치는 증거가 없어 실제로는 생기지 않는다
  3. 대사 끝에 커서를 한 프레임 풀었다가 `PlayerController` 가 다음 프레임에 다시 잠근다 — 문제 없음. 대사가 끝나도 대사창 오브젝트는 켜진 채 α 0 이다(`HideUI` 가 끄지 않음) — `blocksRaycasts` false 라 문제 없음

## 5. 트리거 겹침 검사

`Field.prefab` 의 트리거 26개(`FieldFlow/Area_*` 방 영역 제외) **서로 겹침 0**, 시작 자리 (−16, 0, 0) 를 덮는 트리거 0. 이번에 놓은 것(현장 로컬):

| 트리거 | 범위 x / y / z |
|---|---|
| `room_panel_Trigger` | −7.0~−5.0 / 0~2.5 / −3.5~−2.5 |
| `engagement` | −10.25~−8.75 / 0~1.5 / −4.15~−2.65 |
| `Safe/Door` | −1.15~−0.15 / 0~2.0 / −8.55~−7.95 |
| `deposit` | −1.65~−0.15 / 0.9~2.4 / −10.1~−8.6 |
| `paparazzi` | −1.65~−0.15 / −0.6~0.9 / −10.1~−8.6 |
| `autopsy_report` | −15.35~−13.85 / 0~1.5 / −2.15~−0.65 |
| `phone_forensics` | −13.75~−12.25 / 0~1.5 / −2.15~−0.65 |
| `FieldFlow/FieldExitDoor`(참고) | −17.9~−17.0 / −0.1~2.1 / −1.8~1.8 |

심사 사무실 안 트리거는 방 벽(현장 x −11.87~−0.13, z −9.87~−2.12) 안에 있다 — 옆 프레스룸(x > 0)·복도로 넘지 않는다.

## 6. Play 확인 (2층, 에디터 메인 트리, 인스턴스 CrimeScene)

`GameFlowManager.GoField()` 로 들어갔다. 키를 넣을 수 없어 이동은 `CharacterController.Move`(3 m/s), 가구 조작은 `FieldInteractable.Operate()`, 획득은 `EvidenceState.Acquire()`(E 처리와 같은 획득 경로), 조준은 `PlayerController` 의 yaw·`verticalRotation` 으로 했다.

| # | 확인 | 결과 |
|---|---|---|
| 1 | 문에서 들어설 때 | **통과.** 기준 그림과 같은 배치(`02_top_view.jpg`). 문에서 왼쪽(서쪽)을 보면 약혼 기사가 탁자 위에 보인다 |
| 2 | 증거 3개 | **통과.** 기사를 점으로 가리키면 `수집 [E]`(포커스 `engagement`). 금고 문을 가리키면 윤곽선 + `금고 문 열기 [E]` → 열면 2·3 이 켜지고, 한 걸음 다가서 각각 가리키면 `수집 [E]`(포커스 `deposit`·`paparazzi`). 실서버 획득 3개 성공, 획득한 것은 사라진다 |
| 3 | 감정서 2개 | **통과.** 시작 자리에서 바로 보이고(`06_corridor_reports.jpg`), 가리키면 `수집 [E]`, 실서버 획득 성공. 복도라 방 타이머 UI 가 꺼져 있다 |
| 4 | 동선 | **통과(고친 뒤).** 첫 시험에서 책장–탁자 사이에서 탁자 모서리로 비스듬히 걷다 **응접 탁자 위로 올라섰다**(최고 0.44 m — 축소한 `Table_meeting` 콜라이더가 얇은 상판 + 가는 다리라 `stepOffset` 0.3 캡슐이 올라탐). 탁자 전체 BoxCollider 를 더한 뒤 문 → 탁자 북쪽·금고 앞·캐비닛·보드·책상 뒤·의자 뒤·책장과 소파 사이·책장과 탁자 사이·탁자 동쪽 → 복도 18곳을 걸어 **모두 도착**(오차 ≤ 0.05 m), 높이 변화 0.003 m. 막힘·끼임·낙하 없음 |
| 5 | 방 타이머 | **통과.** 문턱을 넘자 `02:00` + `심사 사무실`. (확인 중 2분이 다 돼 출구 (−6, 0, −0.6)로 내보내지고 문이 막히는 것도 봤다 — 기존 동작) |
| 6 | 콘솔·재질 | **통과.** 에러 0. 경고 4줄은 기존 것(팀원 인벤토리 로그 2줄, `[autopsy_report]`·`[phone_forensics] 아이콘을 찾을 수 없어 기본 상태 유지` — 김서연 감정서 아이콘, 체크리스트 B 표). `HelperDialogueTrigger` 경고 0. `Field` 렌더러 470개 분홍 0·빈 재질 0·Missing 0 |
| 7 | 다른 방 | **통과.** 저장한 프리팹을 HEAD 와 객체(fileID) 단위로 비교 — 바뀐 것은 `Room_room_panel` 아래, 새 `ReportTable`·`FieldUI/HelperDialogue`, 조력자 트리거 5개(Transform·`HelperDialogueTrigger`·BoxCollider), `FieldUI`·`Field` 루트(자식 목록)뿐. 다른 방 내용 변화 0, 지운 것은 샘플 `deposit` 의 자리표시 4개 |
| — | 서버 상태 복구 | 시작 획득 0개 → 5개 획득 → `EvidenceState.ResetAll()`(`/api/inventory/reset`) 성공 → 0개. reset 뒤 노출 3개(기사·감정서 2)만 다시 켜지고 금고 안 둘은 꺼진 채다. `/use` 는 부르지 않았다 |

## 7. 사용자 확인 (3층)

| 질문 | 답 | 처리 |
|---|---|---|
| ① 들어설 때 분위기(고급 사무실·트로피) | "가구·소품 추가 요청" | **브레인에 넘김 → 후속 지시서 `Integration_2026-10-14_FieldPanelProps.md`** |
| ② 찾기 난이도(금고 하나에 둘) | "소품이 없어서 찾기 너무 쉬울거같음" | 같은 후속(방이 허전해 증거가 혼자 눈에 띔) |
| ③ 조력자 대사창 | "크기를 좀만 줄이자" | 그 자리에서 0.85배 |

**사용자 확정값**

| 파일 | 값 | 전 | 후 |
|---|---|---|---|
| `Assets/Jeong/Prefabs/Field.prefab` | `FieldUI/HelperDialogue` RectTransform `localScale` | 1 | **0.85** |

S3 를 거친 값이 아니라 이번 통합에서 새로 만든 배치의 값이라 같은 커밋 `3f547fd` 안에 들어 있다.

**같은 확인 중 사용자 추가 요청 (브레인에 넘김 → 같은 후속 지시서로 묶임, #466)** — 원문: "방마다 어느 방인지 표지판 같은거 문 옆에다가 붙여놓고, 저 UI는 오피스룸에서 현장으로 넘어갈때 띄우고 방마다 2분, 제한 시간 안에 최대한 증거를 찾아야 한다는 식으로 가이드 UI로 띄우자. 방마다 띄울 필요는 없을거같아. 그리고 나가는 문도 하나 만들어서 오피스룸에서 현장 가는 느낌으로 심문실도 넘어갈수 있게 하자"
1. 방 표지판 — 다섯 방 문 옆
2. 조력자 안내를 방마다가 아니라 현장 진입 때 한 번 — 4장의 다섯 트리거는 후속에서 끈다(브레인 판단)
3. 현장 출구 문 — **현장 서쪽 끝 `FieldFlow/FieldExitDoor`(ZoneDoor → Interrogation, "수사 마치고 심문실로", 두 번 눌러 이동)는 이미 있지만 보이는 문 메시가 없어 벽뿐이다**(확인)

## 8. 스크린샷

- 저장소: `Docs/Reviews/images/2026-10-13_FieldPanel/` — `00_check_sheet.jpg`(사용자 확인용 한 장), `01_enter_dialogue.jpg`(들어설 때 + 대사창 0.85배), `02_top_view.jpg`(위에서, 금고 연 상태), `03_safe_prompt.jpg`(금고 윤곽선·안내), `04_safe_open.jpg`(금고 연 뒤), `05_engagement_prompt.jpg`(기사 `수집 [E]`), `06_corridor_reports.jpg`(시작 자리에서 본 복도 탁자)
- 원본(git 밖): 메인 트리 `Temp/Shots/FieldPanel/` — `play_*.png`(Play 중 `ScreenCapture`), `e_*`·`e2_*.png`(에디터 렌더)

## 9. git

- 커밋 `3f547fd` `[Design] 현장 심사 사무실 꾸미기·증거 3개, 감정서 2종 복도 배치`, PR **#465**, 185 files(28,496+ / 3,470−)
  - `Assets/Jeong/Prefabs/Field.prefab`
  - `Assets/Jeong/Materials/Field/` 재질 13개 + `.meta` 13
  - **`git add -f` seo 158개(에셋 77 + `.meta` 81, 새 폴더 `.meta` 4 포함), 약 120.3 MB.** OPS 140·Police 18. 20 MB 초과 없음(가장 큰 것 `Books_MaskMap.tga`·`CouchLeather_MaskMap.tga` 16.8 MB). 폴더 `.meta` 중 `OfficeAndPoliceStation/Sounds.meta` 는 앞 라운드에 `Door.wav` 만 올라가고 빠져 있던 것
  - `Main_Scene`·`Packages/*`·`ProjectSettings/`·`Server/`·팀원 폴더 변경 없음(김서연 대사창 그림·얼굴은 참조만). 에디터가 `Main_Scene` 을 dirty 로 표시했지만 저장하지 않았다 — 씬의 `Field` 인스턴스 덮어쓰기는 루트 위치·이름·활성 12줄뿐(이번 변경과 무관)
  - CSF 재질 버전 표시 잡음은 이번에 생기지 않았다
- 머지: seo 경로가 섞여 **사용자 직접 머지 대기**. 머지되면 메인 트리를 `git switch main` → `git pull --ff-only origin main`

## 10. 발견 (고치지 않음, 참고)

- 4장의 앉기 풀림·대사 중 점 표시(`HelperDialogueTrigger.FreezePlayer` 방식) — 후속에서 트리거를 하나로 줄여도 같은 방식이면 그대로 남는다
- 감정서 2종의 DB `room_id` 는 `room_forensics`(현장 방이 아님) — 복도 탁자라 방 타이머와 무관하고 획득은 정상
- 현장 출구 트리거는 있는데 보이는 문이 없다(7장 3번)

## 11. 정리

| 대상 | 결과 |
|---|---|
| `brain-presentation-1013`(옛 브레인, 보관됨) | **제거.** detached, 커밋 안 된 파일 0, 그 폴더를 cwd 로 쓰는 열린 세션 0 확인 뒤 `git worktree remove` |
| `xenodochial-meitner-e1c2cc`(앞 오프닝 통합 세션 cwd) | **제거.** 그 폴더의 세션 둘(`[통합] 오프닝 전화·수첩 필터·로그인 화면`·`[통합] 녹화 도구·엔딩 영상`) 보관 확인, 커밋 안 된 파일 0. 딸린 로컬 브랜치 `claude/unruffled-chebyshev-19cec1`·`claude/xenodochial-meitner-e1c2cc`(둘 다 main 포함) `git branch -d` |
| 남김 | 이 세션 cwd `xenodochial-cohen-3c92c0`(후속도 이 세션이 함), `brain-presentation-1014`(브레인), `inspiring-elion-07bb17`·`sleepy-euclid-46b775`(로그인 S3·S2), `practical-ramanujan-e8b66a`(정리 조사 S2), `focused-kare-2389c6`(정리 조사 S3, 열린 세션) |
| `feat/field-room-panel` | 사용자 머지 뒤 원격·로컬 삭제 |

칩 세션이 없어 보관 요청은 없다.

## 문서 영향

- `Docs/Specs/Field_Structure.md`
  - 120행 표: `room_panel` 심사 사무실 "미착수" → **완료(2026-10-14, PR #465)·담당 정서윤**(연습 씬 없이 `Field.prefab` 의 `Room_room_panel` 에 바로). 소품·표지판은 후속(`Integration_2026-10-14_FieldPanelProps.md`)
  - 154행 샘플 `deposit`: 방 가운데가 아니라 **금고 위칸**(루트 (5.1, 1.65, −3.35), 처음 꺼짐 — `금고 문 열기` 로 드러남)
  - 6장(198·201행): 감정서 2종 = **복도 입구 탁자 `Field/ReportTable`**(현장 로컬 (−13.7, 0, −1.43), 시작 자리 앞 남쪽 벽), 노출. DB `room_id` 는 `room_forensics`. 201행의 ⚠(어느 방에 둘지) 해소 — 합 25개
  - 285·291·296행 조력자 트리거: 각 방 문 안쪽 1 m(2 × 2.5 × 1 m)로 옮겼고 대사창은 `FieldUI/HelperDialogue`(정서윤 프리팹 안). `room_lodging·stay·press_Trigger` 셋은 방 루트가 아니라 `Field` 루트 직속이다. 후속에서 다섯을 끄고 현장 진입 안내 하나로 바꿀 예정
- `Docs/SUMMARY.md` 현장 행(25행 근처): 심사 사무실 꾸미기·증거 3개(노출 1·금고 2), 감정서 2종 복도 입구 탁자, 방에 처음 들어갈 때 조력자 대사. 63행의 "현장 출구"는 트리거만 있고 보이는 문은 없다(후속에서 단다)
- `Docs/Planning/남은작업_2026-10-27.md` A-2: 29행 심사 사무실 `[~]` → `[x]`(#465, 소품은 후속), 30행 감정서 2종 `[x]`, 32행 조력자 대사 트리거 연결 `[x]`(경고 6줄 해소). 사용자 추가 요청 셋(표지판·진입 안내 한 번·출구 문)은 후속 지시서 줄로
