# 100 — 전반 기획 (코어)

> 사건·용의자·증거·심문 룰을 정의하는 코어 기획 문서. 우선순위의 기준이다.
> 출처: 서버 `Server/index.js` 의 용의자 프롬프트·판정 로직, 클라이언트 아이템 설명(`RoomInventoryManager`). 코드에 없는 부분은 ⚠ 로 표시.

## 1. 컨셉

**수사관이 되어 미인대회 살인사건의 진범을 찾는다.** 현장에서 증거를 모으고, 용의자를 심문실로 불러 질문과 증거 제시로 긴장도(tension)를 올린다. 긴장도가 한계에 이르면 용의자는 비밀을 털어놓는다. 진범만이 범행을 자백한다.

- 대화는 자유 입력 텍스트. 용의자의 반응은 LLM(Gemini)이 캐릭터 프롬프트로 연기한다
- 게임의 "정답"은 서버에 있다: 누가 진범인지, 어떤 증거가 누구에게 유효한지 (`206_server.md`)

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

## 5. 심문 룰 (긴장도)

| 항목 | 값 | 근거 |
|---|---|---|
| 초기 긴장도 | 10 (용의자별 독립, 서버 인메모리) | `suspectTensions` |
| 일반 질문 | Gemini 압박 점수 0~20. 최소값: `?` 또는 압박 단어(증거·범행·살인·거짓말·알리바이·왜·어디…) 포함 시 15, 아니면 5 | `getMinimumQuestionScore` |
| 유효 증거 제시 | +20 | `attackScore` |
| 무효 증거 제시 | −5 | |
| 범위 | 0~100 클램프 | |
| 81~99 | 70% 확률로 말더듬·횡설수설, emotion 은 panic/angry/nervous 중 | 프롬프트 |
| **100** | `caseResolved = true`. 진범: 범행 수법까지 자백, 구걸. 비범인: 살인은 부인하고 사소한 비리만 인정, 구걸. emotion = panic | 프롬프트 |
| 감정 규칙 | tension ≥70 → angry/panic/nervous, 40~69 → nervous/angry/sad, <40 → smirk/normal | 프롬프트 |
| 대사 길이 | 1~3문장, 최대 90자 | responseSchema |

- 긴장도는 **재시작 전까지 서버에 남는다.** 심문을 다시 시작해도 이어진다. 초기화는 `POST /api/reset-tension` (클라이언트 호출부 없음)
- ⚠ 확인 필요: 심문 횟수(`interrogation_log.chat_count`)는 "심문하기 버튼 클릭 수"이며 게임 룰상 제한이 없다. 횟수 제한·비용을 둘지 결정 필요
- ⚠ 확인 필요: `caseResolved` 이후의 흐름(체포 버튼, `arrest_status` 갱신, 엔딩, 오답 체포 시 처리)은 미기획·미구현

## 6. BPM 표시

긴장도를 심박수로 환산해 심문 UI 에 표시한다. 서버 `tensionToBpm` 과 `Inter_UI.TensionToBPM` 이 같은 식.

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

## 8. 타이머 (⚠ 확인 필요)

`Stopwatch` 가 240초 카운트다운(60초 이하 점멸·경고음)을 구현하지만 Main_Scene 에 없고, 만료 시 아무 일도 일어나지 않는다. 게임 전체 제한 시간을 둘지, 심문 1회 제한인지 미정.

---
**관련 문서**: `SUMMARY.md` · `206_server.md` · `202_interrogation.md` · `204_rooms_notebook.md`
