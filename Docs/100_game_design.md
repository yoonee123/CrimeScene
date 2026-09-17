# 100 — 전반 기획 (코어)

> 사건·용의자·증거·심문 룰을 정의하는 코어 기획 문서. 우선순위의 기준이다.
> 출처: 서버 `Server/index.js` 의 용의자 프롬프트·판정 로직, 클라이언트 아이템 설명(`RoomInventoryManager`). 코드에 없는 부분은 ⚠ 로 표시.

## 1. 컨셉

**수사관이 되어 미인대회 살인사건의 진범을 찾는다.** 현장에서 증거를 모으고, 용의자를 심문실로 불러 질문과 증거 제시로 긴장도(tension)를 올린다. 긴장도가 한계에 이르면 용의자는 비밀을 털어놓는다. 진범만이 범행을 자백한다.

- 대화는 자유 입력 텍스트. 용의자의 반응은 LLM(Gemini)이 캐릭터 프롬프트로 연기한다
- 게임의 "정답"은 서버에 있다: 누가 진범인지, 어떤 증거가 누구에게 유효한지 (`206_server.md`)

### 1.1 게임 진행 구조 (2026-09-17 확정)

**현장에서 타임어택으로 증거를 찾고, 심문실에서 그 증거를 쓴다. 진행은 한 방향이다.**

```
타이틀·로그인 (Login 씬) → 오프닝 (사무실, 전화) → 현장 조사 (제한 시간) → 심문실 → 지목 → 엔딩 영상 → 다시 하기
```

- **심문실에서 현장으로 돌아가는 동선은 없다.** 현장에서 놓친 증거는 그 판에서 다시 얻을 수 없다. 제한 시간 안에 무엇을 챙기느냐가 심문의 선택지를 정한다
- 현장은 제한 시간이 끝나면 심문실로 강제 전환된다(8장). 시간 안에 스스로 넘어갈 수 있는지는 현장 설계서(UNITY-203)에서 정한다 ⚠ 미정
- 현장에서는 증거를 개수 제한 없이 줍고, 심문에서는 세션 1회당 1번만 낸다(5장 5번)
- 오프닝은 발표 시연에 포함한다. 다시 하기는 오프닝부터 다시 시작한다
- 구역 전환은 `Main_Scene` 안에서 오브젝트를 켜고 끄는 방식이다. 구현 규격은 `Specs/Game_Flow_Manager.md`

## 2. 사건 개요 (서버 프롬프트 기준)

| 항목 | 내용 |
|---|---|
| 피해자 | 박혜리 (미인대회 참가자) |
| 범행 | 짐 보관소에서 소화기로 가격 후 미인대회 어깨띠로 교살. 바닥의 피는 캐리어로 가림. 깨진 호르몬제 앰플 조각을 감추려 꽃병을 깨트려 섞음 |
| 시간대 | 18:00~19:10 사이. 19:10 정기자가 시신 발견·신고 |
| 진범 | 한미녀 — 실제 정체는 남동생 한강남(26). 미국에 있는 누나의 신분을 도용해 출전 |

⚠ 확인 필요: 위 설정은 서버 프롬프트에만 있다. 플레이어에게 어디까지 공개되는지(오프닝 독백, 조력자 대사, 수첩 초기 내용)는 정해진 문서가 없다.

## 3. 용의자 5명

| suspect_id | 이름 | 신분 | 비밀 (긴장도 81~100 에서 토로) | 진범 |
|---|---|---|---|---|
| `beautiful` | 한미녀 (본명 한강남, 26) | 미인대회 참가자 | 신분 도용·성전환. **범행은 절대 자백하지 않음**(100 도달 시만 자백) | **O** |
| `director` | 채원장 (50대) | '일인자 미용실' 원장 | 전 남편 장심사의 불륜 조작으로 파산 위기. 18:40 짐 보관소에서 박혜리 가방을 뒤짐(그때 이미 꽃병 깨져 있었음) | X |
| `reporter` | 정기자 (33) | '비스패치' 기자 | 스타킹·다리 사진 수집 성향. 18:15 박혜리 전화 후 특종 기사를 미리 송고 | X |
| `screening` | 장심사 (45) | '뽀얀트리' 리조트 대표, 심사위원 | 박혜리와 내연 관계. 한강남에게 2억 주고 채원장 외도 조작 | X |
| `swan` | 김백조 (20대) | 작년 '진' 출신 스태프 | 박혜리 드레스·수영복 훼손. 분조장 치료제 복용 | X |

- 서버는 별칭 `hanminyeo / chaewonjang / jeonggija / jangsimsa / gimbaekjo` 도 같은 용의자로 받는다
- DB `suspects` 테이블에 `name, profile, relations, arrest_status` 가 있고 용의자 선택 UI 가 이를 표시한다 (`203_suspect_items.md`)
- ⚠ 확인 필요: 클라이언트 아이템 설명(`RoomInventoryManager`)에는 **박미녀·홍기자·오원장·하백조** 로 적혀 있어 서버 이름(한미녀·정기자·채원장·김백조)과 다르다. 한쪽으로 통일 필요

## 4. 장소와 증거

### 4.1 장소 4곳 (`room_id`)

| room_id | 장소 | 비고 |
|---|---|---|
| `room_waiting` | 대기실 (참가자 분장 공간) | |
| `room_keep` | 짐 보관소 | **범행 현장** |
| `room_room` | 숙소 | |
| `room_press` | 프레스룸 | |

⚠ 확인 필요: 장소의 한국어 표시명과 3D 공간 매핑. 현재 Main_Scene 에는 사무실(Office Room)과 심문실(InterragationRoom)만 있다.

### 4.2 증거 23종 (`item_id` = 아이콘 파일명)

| room | item_id | 내용 요약 (클라이언트 설명 기준) |
|---|---|---|
| waiting | `energy_drink` | 하백조(김백조)의 메이크업 박스 속 에너지 드링크 |
| waiting | `makeup_bag` | 박혜리 분장 책상 아래 화장 가방 |
| waiting | `park_diary` | 박혜리의 일기 |
| waiting | `park_sp` | 박혜리 휴대폰 저장 목록 |
| waiting | `yearbook` | 한미녀가 소지한 졸업앨범 |
| keep | `dress` | 찢긴 드레스 |
| keep | `fire_extinguisher` | 범행 현장의 소화기 (흉기) |
| keep | `glass_chop` | 짐 보관소 바닥의 깨진 유리(꽃병) |
| keep | `name_card` | 현장 바닥의 명함 |
| keep | `shoulder_girdle` | 피해자 목에 걸린 어깨띠 (흉기) |
| keep | `victim_sp` | 배터리 분리된 피해자 휴대폰 |
| room | `credit_card` | 한미녀 지갑 속 동생 명의 카드 |
| room | `deposit` | 장심사 사무실 금고의 예금 서류 |
| room | `insulin` | 한미녀 숙소 서랍의 인슐린 병 (실제로는 호르몬제) |
| room | `loan_contract` | 채원장의 대출 계약서 |
| room | `training` | 오원장(채원장) 차량 다이어리 |
| press | `alimony` | 채원장의 위자료 문서 |
| press | `endorphin` | 노트북 비밀 폴더 |
| press | `engagement` | 재벌가 결혼 발표 기사 |
| press | `hong_notebook` | 홍기자(정기자)의 노트북 |
| press | `paparazzi` | 장심사 금고의 파파라치 사진 |
| press | `park_tb` | 피해자가 카페에 올린 글 |
| press | `stocking` | 홍기자(정기자) 장비 가방의 스타킹 |

- 아이콘: `Assets/Resources/ItemIcons/<item_id>.png` (`Item Image02.png`, `ltem lmage 01.png` 는 미사용 잔여 파일)
- DB `items` 컬럼: `item_id, room_id, item_name, desc_after, is_takeable, is_used_in_int` (`206_server.md`)
- ⚠ 확인 필요: 위 방 배치는 `RoomInventoryManager.GetRoomIdFromItemId` 의 switch 를 옮긴 것. DB `room_id` 와 일치하는지 검증 필요. 코드는 `"fire extinguisher"`(공백) 로 적혀 있어 아이콘 파일명 `fire_extinguisher` 와 다르다

### 4.3 용의자별 유효 증거 (서버 `keyItems`)

서버는 제시한 `item_id` 문자열에 아래 키워드가 **포함**되면 유효 증거로 본다.

| 용의자 | keyItems |
|---|---|
| beautiful | album, card, insulin, phone, vase, extinguisher, ribbon, carrier |
| director | vase, bag, money_doc, divorce_doc, plan |
| reporter | article, card, laptop, stocking, photo, phone |
| screening | phone, bank_doc, resort_doc, agreement |
| swan | dress, medicine, tablet, video, box |

**⚠ 확인 필요 (치명적)**: 이 키워드는 4.2 의 실제 `item_id` 와 거의 매칭되지 않는다(예: 졸업앨범 `yearbook` ≠ `album`, 어깨띠 `shoulder_girdle` ≠ `ribbon`). 현재 상태로는 핵심 증거를 제시해도 −5 로 처리된다 (`Reviews/2026-09-08_S3_main_review.md` H3). **용의자별 유효 증거 표를 이 문서에서 확정한 뒤 서버 상수를 `item_id` 정확 일치로 교체**해야 한다. 제안:

| 용의자 | 제안 유효 증거 (item_id) |
|---|---|
| beautiful | yearbook, credit_card, insulin, park_sp, glass_chop, fire_extinguisher, shoulder_girdle |
| director | glass_chop, makeup_bag, loan_contract, alimony, training |
| reporter | engagement, credit_card, hong_notebook, stocking, paparazzi, park_sp |
| screening | victim_sp, deposit, paparazzi, endorphin |
| swan | dress, energy_drink, park_tb |

## 5. 심문 룰 (긴장도) — v2 확정 (2026-09-11)

사용자가 정리한 심문 규칙 9개를 확정한 것이다. 구현 명세는 `Specs/Interrogation_Engine_v2.md`. **v2 서버는 2026-09-11 에 배포됐고 아래 규칙대로 동작한다** (`206_server.md`). 클라이언트 연동은 UNITY-196 에서 진행 중이다.

| # | 규칙 |
|---|---|
| 1 | 용의자당 **심문 세션 2회.** 세션 = 심문 버튼 → 닫기(또는 질문 소진). 세션 간 긴장도·대화·비밀 상태는 이어진다 |
| 2 | 세션마다 **질문 8회** (확정). 질문·증거 제출 모두 1회로 센다 |
| 3 | 긴장도 0~100, 용의자별 독립, 시작값은 캐릭터별 (⚠ 제안: 한미녀 10 · 채원장 15 · 정기자 20 · 장심사 5 · 김백조 25). 서버가 영속화 |
| 4 | 질문은 용의자별 **압박 포인트**와 대조해 −10~+20. 예리하면 크게 오르고 무관하면 내려간다. 한 세션 안에서는 세션 시작 긴장도 아래로 내려가지 않는다 |
| 5 | **현장에서 증거를 줍는 데는 개수 제한이 없다**(2026-09-15 확정). 심문에서는 **채팅 세션 1회당 제출 1번**으로 제한한다(같은 확정. **서버 반영·배포 완료 2026-09-17**, PR #162 · UNITY-211 · `Specs/Evidence_Per_Session.md`). 같은 아이템 재제출 불가. 연관도 등급(결정적 1.0 / 관련 0.5 / 무관 −0.5) × 15 × (0.5 + 현재 긴장도/100) 을 질문 점수에 더한다. 긴장이 높을 때 결정타가 더 크고, 무관한 물건은 여유를 되찾게 한다 |
| 6 | 긴장도가 높을수록 실수·**비밀 누설** 확률이 오른다(40 부터, 100 에서 80%). 용의자마다 비밀 사다리가 있고 서버가 주사위를 굴려 다음 단계를 질문 맥락에 맞게 흘리게 한다. 진범은 자백하지 않고 "범인만 아는 디테일"을 흘린다 |
| 7 | 긴장도 100 에 특별 이벤트 없음. 어떤 긴장도에서도 대화는 논리적으로 이어진다 |
| 8 | 긴장도는 **심박수**로만 드러난다 (안정 62 ~ 공황 145, 누설 턴 스파이크). 수치는 JSON 으로만 오가고 채팅창에 출력하지 않는다. 개발 빌드 전용 디버그 표시는 허용 |
| 9 | **지목 1회.** 모든 용의자의 세션 2회를 다 쓴 뒤에만 가능 (⚠ 완화 여부). 진범 여부로 엔딩이 갈린다 — **체포 성공 / 오인체포 영상 2편**(2026-09-15 확정, 채연주 제작). 지목은 서버 상태 파일에 영구 기록되므로 **다시 하기**가 없으면 두 번째 플레이가 막힌다(`206_server.md` 2-3·3장) |
| 10 | 서버는 용의자별 전체 대화 기록을 보관하고, 분석·대사는 LLM 1회 호출로 받는다 |

- 초기화는 `POST /api/reset-tension`(용의자별 호출, 5명 전부 돌리면 지목 기록도 지워진다). **플레이어용 "다시 하기" 를 추가한다**(2026-09-15 확정, UNITY-207). 반복 시연에 필요하다.
- ⚠ 확인 필요: 심문 횟수 표시("N번 심문한 용의자")는 세션 수와 같은 값을 유지한다. 세션 타이머(`Stopwatch`) 사용 여부는 선택.

## 6. BPM 표시

긴장도를 심박수로 환산해 심문 UI 에 표시한다. 서버 `tensionToBpm` 과 `Inter_UI.TensionToBPM` 이 같은 식. **v2 에서는 곡선을 62~145 로 바꾸고 서버 `bpm` 을 정본으로 한다** (`Specs/Interrogation_Engine_v2.md` 2-5). 아래 표는 v1.

| tension | bpm |
|---|---|
| 0~20 | 65~75 |
| 21~50 | 76~95 |
| 51~80 | 96~125 |
| 81~100 | 126~160 |

표시값은 ±3 무작위 흔들림, 하트 아이콘 박동 간격은 1.5s(평온)~0.4s(공황).

## 7. 조작

| 키 | 동작 | 위치 |
|---|---|---|
| WASD / 화살표 | 이동 | `PlayerController` |
| 마우스 | 시점 회전 (UI 열리면 커서 해제) | |
| E | 심문석에서 심문 시작 | `Inter_Trigger` |
| M | 전화 받기, 문 열기 | `PhoneTrigger`, `DoorController` |
| ESC | 수첩 열기/닫기 | `NotebookManager` (Main 미포함) |
| Enter | 채팅 전송 | `InputFieldEnterSubmit` |

심문 종료는 심문 패널의 **닫기 버튼**만 쓴다 (2026-09-09 확정). ESC 는 채팅 입력창·수첩과 겹쳐 쓰지 않는다 (`Inter_Manager.endWithEscapeKey = false`). 종료해도 대화는 초기화하지 않으며 같은 용의자로 재진입하면 이어진다.

## 8. 타이머 — 현장 조사 전용 (2026-09-15 확정)

**타이머는 현장 조사에서만 쓴다. 심문에는 타이머가 없다**(심문은 질문 8회·세션 2회로 제한한다).

- 제한 시간이 끝나면 심문실 구역으로 강제 전환한다 (UNITY-97). **전환 뒤 현장으로 돌아갈 수 없다**(1.1)
- 제한 시간 값은 현장 설계서(UNITY-203)에서 확정한다. ⚠ 미정
- `Stopwatch` 가 240초 카운트다운(60초 이하 점멸·경고음)을 구현해 두었으나 **`Main_Scene` 에는 아직 없다.** 현장 구역에서 실제로 표시·동작하는지 2주차 착수 전에 확인한다

---
**관련 문서**: `SUMMARY.md` · `206_server.md` · `202_interrogation.md` · `204_rooms_notebook.md`
