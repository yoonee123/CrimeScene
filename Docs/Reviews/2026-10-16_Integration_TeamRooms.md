# 통합 보고: 팀원 방 셋(프레스룸·숙소·대기실)을 현장에 합치기

- 입력: `Docs/Integration/Integration_2026-10-16_TeamRoomsIntoField.md`(#523)
- 세션: `[통합] 팀원 방 셋 현장 합치기`, 2026-10-16, 메인 트리 `C:/Unity/Workspace/CrimeScene` + 에디터(UnityMCP 인스턴스 **CrimeScene**)
- 작업 보드 대상 아님(통합 전용). 코드(`.cs`) 변경 없음
- 사용자 결정(브레인 전달, 2026-10-16): 팀원에게 알리지 않고 우리가 고친다(바인딩 3-1 의 알림 생략). 머지는 세 방 모두 사용자 직접

## 0. 요약

| 방 | PR | 머지 | 방 프리팹 | 증거 (노출/숨김) | 미끼 | seo 추가 |
|---|---|---|---|---|---|---|
| 프레스룸 `room_press` | [#527](https://github.com/yoonee123/CrimeScene/pull/527) — `002cc78`·`276d441` | 사용자 `15d91c4` | `Assets/Sleepyeon/Prefabs/Field/Room_room_press.prefab` | 3 (1/2) | 5 | NewsRoom 170 + `.meta`, 187 MB |
| 숙소 `room_lodging` | [#536](https://github.com/yoonee123/CrimeScene/pull/536) — `0104508`·`cc2ec3b`·`74df8ca` | 사용자 `c0f6598` | `Assets/Jiho/Prefabs/Field/Room_room_lodging.prefab` | 6 (0/6) | 5 | 169 + `.meta`, 254 MB(텍스처 1024 로 줄임) |
| 대기실 `room_stay` | [#545](https://github.com/yoonee123/CrimeScene/pull/545) — `ef42c03`·`2246d21` | 사용자 `324e707` | `Assets/Yeonju/Prefabs/Field/Room_room_stay.prefab` | 5 (1/4) | 5 | 19 + `.meta`, 13 MB |

공통 방식(세 방 같음):

- 연습 씬 최상위에 흩어져 있던 가구를 방 루트 `Room_<room_id>` 안으로 옮기고(월드 위치 유지), 연습용 `Player_Field` 는 방 밖에 둠
- `Room_<room_id>` 를 팀원 폴더 `Prefabs/Field/` 에 **연결된 프리팹**으로 저장(연습 씬은 이 인스턴스를 쓴다), 에셋 루트는 원점·회전 0·스케일 1
- `Field.prefab` 의 `Room_<room_id>` **자리 표시 루트는 그대로 두고** 샘플 상자만 지운 뒤 방 프리팹 인스턴스를 자식으로 넣었다 — 연습 씬 6개가 자리 표시를 '끔' 으로 덮어써 두었으므로 루트를 바꾸면 연습 씬에서 방이 둘로 겹친다. 문(`RoomDoor`)·표지판·`area`·타이머 연결은 손대지 않음
- 조작 가구는 모두 `highlight` false, `openOnce` true, 움직이는 부품은 `Batching Static` 끔
- 증거는 부모 = `itemId` 이름, `EvidencePickup`(`hideWhenAcquired` true), 겉모습은 자식 `Visual`

## 1. 프레스룸 (김서연 #440)

### 1-1. 고친 것

| 항목 | 전 | 후 |
|---|---|---|
| `endorphin` 오브젝트 `itemId` | `hong_notebook` | `endorphin` |
| `stocking` 오브젝트 `itemId` | `hong_notebook` | `stocking` |
| 여분 줍기 `item`(`hong_notebook`, 방 가운데 회색 상자) | 있음 | 삭제 |
| 최상위 소품 25개 | 방 루트 밖 | 방 루트 안 |
| `stocking` 겉모습 | 트리거(칸막이 옆)와 상자(핸드백 위)가 3 m 떨어짐 | 핸드백 앞, 임시 검은 캡슐 + `Assets/Sleepyeon/Prefabs/Field/M_Stocking.mat` |
| `hong_notebook`·`endorphin` 겉모습 | 회색 상자 | 김서연이 준비해 둔 `Assets/Sleepyeon/Assets/hong_notebook.fbx`(노트북)·`endorphin.fbx`(서류철, 0.01배) — 씬에 아직 안 붙어 있던 것 |
| `SM_Desk_A_Body`(서북쪽 책상) | LOD0 만 0.9 m 옮겨져 콜라이더·LOD1 이 통로에 남음(빈 바닥에서 0.7 m 올라탐, 멀리서 책상이 튐) | 루트를 LOD0 자리로, LOD0 되돌림 |

**재질 대체**

| 누락 guid / 원인 | 쓰던 곳 | 대체 |
|---|---|---|
| `cd0828b76120942f19d69264c4d2effb` | 펼친 `SM_Paper_Stack (14)~(16)`, `(9)/SM_Paper_Stack (1)` | `NewsRoom/Art/Materials/M_PaperStack.mat` |
| `04b6f0144005247dd88f0432253c88c7` | `SM_Handbag/SM_Handbag_LOD0 (1)~(3)` | `M_Handbag.mat` |
| `acbc4870d7a4446ccba6d4263d272bdc` | 펼친 `SM_Desk_Divider` | `M_Divider.mat` |
| FBX 원본을 직접 놓은 소품 16종(이 PC 에서 FBX 재질이 비어 분홍 — Legacy 가져오기) | 서랍장·정수기·TV·전화기·종이 더미·키보드 등 66 렌더러 | 같은 이름 팩 프리팹(`Art/Prefabs/SM_*.prefab`) 렌더러의 재질을 덮어씀 |
| FBX 의 충돌용 `_ConvexHulls` 렌더러 | 38개 | 꺼짐(팩 프리팹에는 없는 부품) |

**콜라이더 (3층에서 사용자가 네 곳에서 낌 — 1-5)**: 원인은 모두 NewsRoom 팩의 '충돌용 껍데기' 메시 콜라이더

- `sm_railing6`(곡선 난간) 끔 — LOD0 이 비어 어디서도 그려지지 않는데 콜라이더(높이 1.1 m)만 방을 가로질렀다
- `SM_Snake_Plant`(서랍장 위) 메시 콜라이더 끔, `SM_Flower_Pot` 은 화분 몸통 상자(0.5 × 0.6 × 0.5)
- 의자 6 — 상자(0.6 × 0.9 × 0.6), 책상 6(`SM_Desk_B` 5·`SM_Desk_A_Body`) — 책상 크기 상자(북·동쪽에서 밀면 책상 위 0.9~1.1 m 로 올라탔다)
- 콜라이더가 없어 몸이 통과하던 북쪽 서랍장 5칸·정수기에 상자, 책상 위 작은 소품 8개 콜라이더 끔

### 1-2. 증거·미끼 (방 로컬)

| | 무엇 | 자리 | 조작 |
|---|---|---|---|
| 증거 | `hong_notebook` 노트북 | 서남쪽 책상 위 (−4.35, 1.00, −1.20) | 노출 |
| 증거 | `endorphin` 서류철 | 서류 더미 앞 바닥 (−2.80, 0.01, −2.10) | `PaperPile_W` `서류 더미 뒤지기`(None) |
| 증거 | `stocking` | 북쪽 서랍장 위 첫 번째 핸드백 앞 (0.80, 0.75, 3.16) | `SM_Handbag/SM_Handbag_LOD0` `가방 열기`(None) |
| 미끼 | 세 번째 핸드백 | `SM_Handbag/SM_Handbag_LOD0 (3)` | `가방 열기` |
| 미끼 | 다른 서류 더미 | `PaperPile_N` | `서류 더미 뒤지기` |
| 미끼 | 액자 | `SM_PhotoFrameA` | `액자 뒤를 본다`(Rotate +70°) |
| 미끼 (3층 +2) | 남쪽 정수기 옆 쓰레기통 | `SM_Trashcan (1)` | `쓰레기통 뒤지기` |
| 미끼 (3층 +2) | 동쪽 책상 밑 서랍장 | `SM_Desk_A_Drawer (5)` | `서랍장 꺼내기`(Move 0.35 m) |

그림: `images/2026-10-16_TeamRooms/01_press_top.jpg`(위에서), `02_press_bags_stocking.jpg`(핸드백·스타킹)

### 1-3. 2층 (통합 혼자)

| # | 확인 | 결과 |
|---|---|---|
| 1 | 복도 → 문으로 진입 | 문 닫힘·막 켜짐·`프레스룸` 2분, 분홍·Missing 0 |
| 2 | 증거 셋 | 점 에임 `수집 [E]` → 획득, 서버 3개, 수첩 관리자 `acquiredItemIds` 3 |
| 3 | 숨김 2 | `서류 더미 뒤지기`·`가방 열기` → `드러낸 것 1개` → 줍기 |
| 4 | 미끼 5 | `드러낸 것 0개`, 윤곽선 없음 |
| 5 | 일찍 나가기 | 복도로 나온 뒤 문 다시 닫힘 |
| 6 | 연습 씬 | `Assets/Sleepyeon/Field_room_press.unity/…`·`Assets/Jeong/Scenes/FieldPractice/Field_room_press.unity` 분홍·Missing 0, 방 겹침 없음 |
| 7 | 콘솔 | 에러 0 |
| + | 부딪치기 시험(장애물마다 8방향 밀고 되돌아오기) | 119회 끼임·올라탐 0, 걸은 중 최고 높이 0.16 m(단상) |

### 1-4. 3층 사용자 답

- 가방 속 스타킹·책상 밑 서류철은 좋다. 노트북은 이미 주워서 안 보였던 것(콘솔 `획득 hong_notebook` 확인)
- 정수기 옆 → 천장, 액자 앞, 의자에서 낌 → 1-1 콜라이더 정리(커밋 `276d441`)
- "미끼 좀만 더" → 쓰레기통·동쪽 서랍장 +2(방당 5, 짐 보관소·심사 사무실과 같은 수)

### 1-5. 손대지 않은 팀원 배치

- 타원 단상 `SM_Floor_Raised_1` 이 동·남쪽 벽 밖(건물 밖)으로 나감, TV·화분이 남쪽 벽에 0.1 m 박힘 — 방 안에서 안 보임
- 정수기 둘이 같은 자리에 겹침(`SM_WaterCooler`·`(1)`), 북쪽 서랍장 두 칸 사이 틈으로 뒤가 비침
- `stocking` 겉모습은 임시(팩에 맞는 메시 없음)

## 2. 숙소 (한지호 #496)

### 2-1. 고친 것

- 최상위 가구 28개(1890s 침실 팩) → 방 루트 안. 방 루트 높이 −0.03 → 0
- **가구에 콜라이더가 하나도 없어 침대·옷장·책상을 통과** → 큰 가구 14개에 상자(침대 2·옷장 3·책상 2·의자 2·협탁·둥근 탁자·책장·병풍·큰 거울)
- 증거: 샘플 `insulin` 하나뿐 → 다섯을 새로 놓음(사용자 배치안 확인 `images/…/03_lodging_plan_first.jpg` — 첫 안, 3층에서 바뀜)
- 겉모습: 1890s `Book_1`×1.3(졸업앨범)·`Book_2`(다이어리)·`Bottle_4`×1.2(인슐린), Crime Scene Forensics `phone_01 (off)`×0.4(휴대폰)·×0.65(태블릿), `wallet_01.card 01 (1)`×0.55(지갑)

### 2-2. 증거·미끼 (최종, 방 로컬)

| | 무엇 | 자리 | 조작 |
|---|---|---|---|
| 증거 | `yearbook` 졸업앨범 | 동쪽 책상 서랍 안(서랍 자식, 함께 나옴) | `Desk/Desk/Desk_drawer` `서랍 열기`(Move) |
| 증거 | `park_sp` 한미녀 휴대폰 | 책장 맨 위 칸 (−1.40, 1.20, 3.70) | `Bookcse_2` `책장 뒤지기`(None) |
| 증거 | `insulin` 인슐린 병 | 협탁 맨 위 서랍 안(서랍 자식) | `Bedside/Bedside_f_drawer_1` `서랍 열기`(Move) |
| 증거 | `credit_card` 지갑+카드 | 문 옆 작은 옷장 안 여행 가방 위 | `Wardrobe_small/Wardrobe_small_door` `옷장 문 열기`(Rotate −100°) |
| 증거 | `park_diary` 다이어리 | 서쪽 침대 동쪽 옆 바닥에 반쯤 빠져나옴 (−3.05, 0, 2.05) | `Bed_double_1 (1)`(침대 전체) `침대 밑을 본다`(None) |
| 증거 | `park_tb` 박혜리 태블릿 | 서쪽 큰 옷장 선반 위(높이 0.86 m) | `Wardrobe_wide  (1)/Wardrobe_wide_door_1` `옷장 문 열기`(Rotate +100°) |
| 미끼 | 동쪽 큰 옷장 왼쪽 문 | `Wardrobe_wide /Wardrobe_wide _door_2` | `옷장 문 열기` |
| 미끼 | 서쪽 큰 옷장 왼쪽 문 | `Wardrobe_wide  (1)/Wardrobe_wide _door_2` | `옷장 문 열기` |
| 미끼 | 협탁 맨 아래 서랍 | `Bedside/Bedside_f_drawer_3` | `서랍 열기` |
| 미끼 | 동쪽 침대 | `Bed_double_1` | `침대 밑을 본다` |
| 미끼 | 서쪽 책상 서랍 | `Desk (1)/Desk/Desk_drawer` | `서랍 열기` |

한미녀 결정적 증거 넷(`yearbook`·`credit_card`·`insulin`·`park_sp`)은 모두 열기 쉬운 가구 안이다(서랍·옷장·책장).

### 2-3. seo 용량 — 사용자 결정 "1024 로 줄여 올리기"

- 방이 쓰는 seo 에셋 중 git 에 없던 것 169개, 그중 1890s 텍스처 111장이 **2048 무압축 TGA(장당 16 MB) 1,208 MB** 였다. 소품 하나마다 44 MB(연필·머그도)
- 선택지(그대로 1.2 GB / 1024 로 줄임 / 작은 소품 빼기)를 물었고 사용자가 **1024** 를 골랐다 → **같은 이름·guid 그대로 1024 RLE TGA** 로 바꿔 올림: 텍스처 244 MB, 커밋 전체 254 MB
- 무손실 PNG 로 바꾸면 더 작아지지만 확장자가 바뀌어 팀원 PC 의 원본 TGA 와 guid 가 겹치므로 쓰지 않았다
- **이 PC 의 해당 팩 파일도 1024 판으로 바뀌었다**(원본 백업: 앞 세션 스크래치 `…/98d1b981-…/scratchpad/lodging_tex_backup/`, 팩에서 다시 받을 수도 있음). 이 브랜치를 받은 팀원 PC 의 같은 파일도 1024 판으로 덮인다(무시 목록 파일이라 git 이 덮어씀)

### 2-4. 2층

| # | 확인 | 결과 |
|---|---|---|
| 1 | 문으로 진입 | 문 닫힘·2분, 분홍·Missing 0, 가구 통과 없음 |
| 2 | 증거 여섯 | 획득, 서버 6개 |
| 3 | 숨김 | 각 가구 `드러낸 것 1개` → 줍기(서랍과 함께 움직이는 앨범·약병 포함) |
| 4 | 미끼 5 | `드러낸 것 0개` |
| 5 | 일찍 나가기 | 문 다시 닫힘 |
| 6 | 연습 씬 `Assets/Jeong/Scenes/FieldPractice/Field_room_lodging.unity` | 분홍·Missing 0, 겹침 없음 |
| 7 | 콘솔 | 새 에러 0 |
| + | 부딪치기 | 55회 끼임·올라탐 0 |

### 2-5. 3층 사용자 답 (커밋 `cc2ec3b`·`74df8ca`)

- **"증거 찾기가 너무 쉽다"** → 노출 둘도 숨김: 졸업앨범은 책상 위 → 동쪽 책상 서랍, 휴대폰은 둥근 탁자 위 → 책장(미끼였던 책장을 진짜로). 미끼 5 유지를 위해 서쪽 책상 서랍을 미끼로
- **"침대 밑 증거는 닿을 수가 없다"** → 처음엔 베개만 안내 대상(`베개 밑을 본다`, 범위도 침대 옆 좁은 곳)이라 이불·침대 몸통·침대 밑을 겨누면 아무것도 안 떴다. 대상을 **침대 전체**로 바꾸고 문구 `침대 밑을 본다`, 범위 침대 둘레 4.4 × 4.0 m, 다이어리는 침대 옆 바닥에 반쯤 빠져나오게(`04_lodging_bed_diary.jpg`)
- 숨김 증거 트리거를 가구 앞에 선 자리·발 높이까지 넓힘(4장 발견 1)
- **"한 번 연 것은 다시 닫히게(다섯 방 모두)"** → 코드 변경이라 브레인에 넘김 → UNITY-265(`Specs/Field_Furniture_Close.md`, 데이터는 사운드 통합)

## 3. 대기실 (채연주 #481 → 슬림 #525)

### 3-1. 고친 것

| 항목 | 전 | 후 |
|---|---|---|
| `alimony`·`loan_contract`·`energy_drink`·`training` `itemId` | 모두 `makeup_bag` | 오브젝트 이름대로 |
| 증거 겉모습 | 팀원이 책상 묶음 안에 따로 둔 메시(`3-김백조…/makeup_bag` 상자, `1-피해자 책상/energy_drink` 병, `Snack Table/handbag_01/alimony`, `Rack 2/loan_contract`, `4-한미녀 책상/training`) + 증거 쪽은 회색 상자 | 각 증거 아래 `Visual` 로 옮기고 회색 상자 삭제 — 전에는 주워도 겉모습이 남았다 |
| 최상위 묶음 9개 | 방 루트 밖 | 방 루트 안 |
| 콜라이더 | 가구에 없음 | 분장대 4의 책상·의자·화분, 옷걸이 5, 랙 2, 간식 테이블, 선반(`Table1/police (1)`) 상자. 산세베리아는 잎 메시 콜라이더 끄고 화분 상자(문간 통로 확보) |

**재질 대체** (#525 본문 표의 6개, 9 렌더러)

| guid | 쓰던 곳 | 대체 |
|---|---|---|
| `aa1bf76d5ceba0b4fa99f2c3792ca4c4` | `Item/TrashCan` | `seo/Police Department/Material/TrashCan.mat` |
| `8f5c6e6fa793e8d4a847cb29ce85526c` | `Item/Extinguisher` | `seo/Police Department/Material/Extinguisher.mat` |
| `d718baca…`·`6b3cad62…`·`933b1096…`·`73abc1aa…` | `Rack 2/carton (1)~(7)` | `Assets/Yeonju/Assets/carton/Materials/carton.mat` |

### 3-2. 증거·미끼 (사용자 배치안 확인 `05_stay_plan.jpg`, 방 로컬)

| | 무엇 | 자리 | 조작 |
|---|---|---|---|
| 증거 | `energy_drink` | 피해자 분장대(북동) 위 화장품 사이 (4.72, 1.08, 3.06) | 노출 |
| 증거 | `makeup_bag` 메이크업 상자(약품·병 든 상자) | 김백조 담당 분장대(3번) 책상 밑 | `…/makeup booth/sto i stolice/Table1` `책상 밑을 본다`(`06_stay_kim_desk_box.jpg`) |
| 증거 | `alimony` 위자료 문서 | 간식 테이블 위 핸드백 옆 | `Snack Table/handbag_01` `가방 뒤지기` |
| 증거 | `loan_contract` 대출 계약서 | 랙 2 가운데 칸 상자 자리 (−5.46, 0.99, 1.85) | `Rack 2/carton (5)` `상자 치우기` |
| 증거 | `training` 트레이닝 계획표 | 한미녀 분장대(남동) 책상 밑 바닥 | `…/Table1` `책상 밑을 본다` |
| 미끼 | 피해자·참가자 분장대 책상 밑 | `…/Table1` ×2 | `책상 밑을 본다` |
| 미끼 | 랙 2 다른 칸 상자 | `Rack 2/carton (3)` | `상자 치우기` |
| 미끼 | 랙 1 수납함 | `Rack 1/Single-Transflex (1)` | `수납함 치우기` |
| 미끼 | 문 옆 쓰레기통 | `Item/TrashCan` | `쓰레기통 뒤지기` |

### 3-3. 2층

| # | 확인 | 결과 |
|---|---|---|
| 1 | 문으로 진입 | 문 닫힘·2분, 분홍·Missing 0 |
| 2 | 증거 다섯 | 획득, 서버 5개 |
| 3 | 숨김 4 | 각 `드러낸 것 1개` → 줍기 |
| 4 | 미끼 5 | 열림, `0개` |
| 5 | 일찍 나가기 | 문 다시 닫힘 |
| 6 | 연습 씬 | 분홍·Missing 0, 겹침 없음 |
| 7 | 콘솔 | 새 에러 0(팀원 쪽 기존 경고 `[autopsy_report] 아이콘을 찾을 수 없어` 2줄만) |
| + | 부딪치기 | 70회 끼임·올라탐 0 |

### 3-4. 3층 사용자 답 (커밋 `2246d21`)

- **"선반은 왜 이딴식이야? 차라리 오브젝트 없애버려"** — 랙 상자·수납함이 옆으로 밀려 나오며 기둥을 뚫었다 → `상자 치우기`·`수납함 치우기`, 조작하면 **0초에 바닥 아래 20 m 로 옮겨 사라지게**(`07_stay_rack_cleared.jpg`). `FieldInteractable` 에 숨기기 동작이 없어 Move 목표로 대신했다 — 4장 발견 4

## 4. 공통 발견

1. **숨긴 증거가 켜질 때 '안에 있음' 판정은 플레이어 발 위치(점)다**(`EvidencePickup.IsPlayerInsideTrigger` — `Player` 루트 위치가 트리거 상자 안인지). 그래서 (a) 트리거가 1.5 m 정육면체면 가구 앞에서 한 걸음 떨어져 서도 안내가 늦고, (b) **서랍과 함께 움직이는 증거**는 서랍이 닫힌 자리 기준으로 판정되고 움직이는 트리거에는 들어옴 신호가 생기지 않아 안 잡혔다. 숙소·대기실의 숨김 증거 트리거를 가구 앞에 선 자리·바닥 아래까지 덮게 넓혔다(점 에임이 가리킨 하나만 고르므로 겹쳐도 됨). 짐 보관소·심사 사무실·프레스룸은 같은 문제를 다시 보지 않았다
2. **팩의 '충돌용 껍데기' 메시 콜라이더(`*_ConvexHulls`)는 캡슐이 올라타고 낀다**(프레스룸 3층 네 곳). 의자·책상·화분은 단순 상자가 안전하다. 장애물마다 8방향 부딪치기 시험(`EditorApplication.update` 실행기)으로 세 방 모두 0
3. **FBX 원본을 직접 놓으면**(팩 프리팹 대신) 재질이 PC 마다 다를 수 있다(Legacy 가져오기). 같은 이름 팩 프리팹의 재질로 덮어써 고정했다
4. **'치우면 사라짐'은 Move 목표 −20 m 로 대신했다**(대기실 랙 셋). UNITY-265(가구 다시 닫기)의 `closable` 이 기본 켜짐이면 닫기 경로가 생기지만, 사라진 물체는 점 에임에 안 잡혀 닫을 수 없다 — 동작상 문제는 없다. 사운드 통합이 이 셋에 '닫기' 문구·소리를 넣지 않게 알릴 것
5. URP 가 `Crime Scene Forensics/Models/Materials/wallet_01.mat` 에 버전 표시를 계속 붙인다(잡음) — 커밋하지 않고 되돌림
6. 실서버 획득: 시험 전 상태(프레스룸·숙소 때 0개, 대기실 때 앞 EC2 세션이 주운 `autopsy_report`·`phone_forensics`)로 매번 되돌렸다. `/api/inventory/reset` 은 감정 상태도 비운다

## 5. 정리 (지시서 7장)

이 보고서 PR 뒤에 한다 — 결과는 브레인 보고에 적는다.

## 문서 영향

**정본 반영은 이 보고서 PR(#548)에 함께 넣었다**(새 운영 규칙, 2026-10-16 #547) — 아래에서 `Planning/남은작업_2026-10-27.md` 만 브레인 몫으로 남긴다.

- `Specs/Field_Structure.md` 5-0 방별 상태 표: 프레스룸·숙소·대기실 **완료** — 프리팹 경로·PR(#527·#536·#545)·증거 노출/숨김(1/2·0/6·1/4)·미끼 5. 5-0 첫 표의 "통합이 프리팹으로 만든다" 아래에 `Field.prefab` 은 **자리 표시 루트를 두고 그 자식으로** 넣는다(연습 씬의 '자리 표시 끔' 덮어쓰기 유지)를 한 줄
- `Specs/Field_Structure.md` 5-1 팀원이 하는 일: 숨긴 증거 트리거는 가구 앞에 선 자리·발 높이까지 덮는다(4장 발견 1), 의자·책상·화분 콜라이더는 단순 상자(발견 2), FBX 원본 대신 팩 프리팹(발견 3)
- `Specs/Field_Structure.md` 6-1 난이도: 팀원 방 셋의 노출 수(프레스룸 1/3·숙소 0/6·대기실 1/5) — 사용자 "숙소 너무 쉽다" 로 숙소는 모두 숨김. 한미녀 결정적 증거 넷은 숙소의 열기 쉬운 가구(서랍·옷장·책장)
- `Specs/Field_Interaction.md` 5-2(110줄): 조작 가구 수 16 → **43**(프레스룸 7 = 증거 2 + 미끼 5, 숙소 11 = 6 + 5, 대기실 9 = 4 + 5), 모두 `highlight` false. 대기실 '치우기' 셋은 Move −20 m(발견 4)
- `Specs/Field_Furniture_Close.md`(UNITY-265): 대기실 랙 '치우기' 셋은 닫기 문구·소리 넣지 않기
- `201_common.md` 외부 에셋 팩 절: 올라간 것에 NewsRoom 170(187 MB, #527)·1890s 침실 팩 등 169(254 MB, #536 — **1890s 텍스처는 1024 판**)·대기실 19(13 MB, #545). 1890s 텍스처가 git 에서는 1024 라 이 브랜치를 받은 PC 의 같은 파일이 1024 로 덮인다
- `Teammate_Field_Assets.md`: 위 1890s 1024 판 한 줄
- `SUMMARY.md` 현장 줄: 다섯 방 꾸밈 완료(팀원 방 셋은 2026-10-16 통합이 합침), 미끼 방마다 5
- `Planning/남은작업_2026-10-27.md` A-2 "팀원 방을 현장 프리팹으로 옮기기" 완료 체크, B 표 채연주·김서연·한지호 줄 — 통합이 고쳐 합침(#545·#527·#536)
- `204_rooms_notebook.md`: 없음
