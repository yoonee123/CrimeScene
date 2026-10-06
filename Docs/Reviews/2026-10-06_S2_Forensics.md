# S2 구현 보고: 국과수 자동 감정 — 쉬는 시간에 열리는 2라운드 단서

- 작업 **UNITY-230**. 입력 명세: `Docs/Specs/Forensics_Round2.md` (origin/main `f8a0df3`, PR #309 로 2026-10-06 갱신된 판. **3장 머리의 2026-10-06 갱신 메모를 우선했다**)
- 세션: `[S2 Forensics]`, 2026-10-06. 워크트리 `.claude/worktrees/loving-solomon-6c26ba`, 브랜치 `feat/unity-230-forensics` (기준 `origin/main` = `f8a0df3`)
- **구현 중 받은 명세 변경 (2026-10-06, `[브레인] 현장 라운드 이어서` 세션 메시지)**: F6(감정서 2종 자동 지급) **삭제**. `autopsy_report`·`phone_forensics` 는 현장에서 줍는 일반 아이템(`/api/inventory/acquire` 경로)이고 감정 대상이 아니다. 이미 짠 F6 은 되돌렸고, 테스트 7·8 을 "감정서는 주워도 감정 목록에 들지 않는다"·"안 주우면 자동으로 들어오지 않는다" 로 바꿨다. 나머지(`desc_r2`·`is_appraisable`·7종·F4 폴백)는 그대로
- 범위: `Server/`(상태·응답·테스트) + `Assets/Jeong/Scripts/`(수정 3개, 신규 1개). 씬·프리팹·팀원 폴더·DB·EC2 는 손대지 않았다. 실서버 `/use` 는 부르지 않았다

---

## 1. 무엇을 바꿨나

| 파일 | 상태 | 내용 |
|---|---|---|
| `Server/lib/state.js` | 수정 | 상태 v4, 감정 적용 함수, 초기화에서 감정도 비움 |
| `Server/index.js` | 수정 | 쉬는 시간 전환 안에서 감정(F1), `/api/round` 의 `forensics`(F7), `/api/inventory` 의 2라운드 설명(F4) |
| `Server/test/forensics.test.js` | 신규 | 명세 4-4 의 1~13 + 실패 경로 1개 = 14개 |
| `Server/test/helpers.js` | 수정 | 가짜 DB 풀이 `WHERE is_appraisable = 1` 조회에 답한다 |
| `Server/test/state.test.js` | 수정 | 기록되는 버전 단언 3 → 4 (한 줄) |
| `Assets/Jeong/Scripts/RoundState.cs` | 수정 | `forensics` 보관·공개, 감정이 바뀌면 `EvidenceState.Refresh()` 한 번 (5-1) |
| `Assets/Jeong/Scripts/RoundBreakPanel.cs` | 수정 | 알림 한 줄 + 단서 목록 (5-2) |
| `Assets/Jeong/Scripts/ForensicsReportPanel.cs` | 신규 | 보고서 전문 보기 (5-3) |
| `Assets/Jeong/Scripts/EvidenceState.cs` | 수정 | `EvidenceItem.is_forensics_done` 필드 한 줄 (응답 필드를 받기만 한다) |

### 서버

**상태 v4 (`lib/state.js`)**
- `STATE_VERSION = 4`. 루트에 `forensics_item_ids`(명세 4-1) 외에 **`forensics_done`·`forensics_new_item_ids`** 두 칸을 더 둔다 — F7 의 `done`·`new_item_ids` 를 쉬는 시간 내내(서버 재시작 뒤에도) 같은 값으로 돌려주려면 저장해야 한다. 명세 4-1 의 예시 JSON 에는 없는 칸이라 적어 둔다(2절 1번)
- v3 이하 파일은 `normalizeRoot` 에서 세 칸을 빈 값으로 채운다(12번 테스트). 문자열이 아닌 값·중복은 버린다(`acquired_item_ids` 와 같은 정리 함수 `cleanIdList` 로 묶었다)
- `applyForensicsToRoot(draft, appraisableIds)` — 쓰기 큐 안에서 draft 를 고친다
  - 획득 목록은 바꾸지 않는다(옛 F6 삭제 — 감정서도 줍는 아이템이다)
  - F2: 감정 대상 = `appraisableIds`(DB) ∩ `acquired_item_ids`. 대소문자를 무시하고, 표기는 획득 목록의 것(= DB 표기, acquire 가 정본 표기로 저장)을 쓴다
  - F3: 이미 감정한 것은 건너뛴다. 다시 태우면 `new_item_ids` 를 지우지 않고 이어 붙인다 — 재실행 때 알림이 "확보하지 못했습니다" 로 뒤바뀌지 않게
- `getForensics()` → `{ done, item_ids, new_item_ids }`, `applyForensics(ids)` — 감정만 따로 한 번의 쓰기로(멱등). 아래 경합 대비용
- F8: `reset(id)`(= `reset-tension`)과 `resetAcquired()`(= `inventory/reset`)이 감정 세 칸을 비운다
- F9: `setRound`(`round/next`)는 감정 칸을 건드리지 않는다

**감정 시점 (`index.js` 의 `/api/chat`)**
- F1: 라운드 종료 판정(R3)과 **같은 `updateGame` 쓰기 안에서** `phase` 가 `break` 가 될 때만 감정한다. `final`(2라운드 끝)에서는 감정하지 않는다(13번 테스트 뒤쪽)
- 쓰기 큐 안에서는 DB 를 기다릴 수 없으므로, **이 턴이 1라운드 마지막 질문일 수 있으면**(전원 남은 질문 합 ≤ 1, `round < ROUNDS`) 감정 대상 목록(`SELECT item_id FROM items WHERE is_appraisable = 1`)을 LLM 호출과 **동시에** 읽어 둔다. 평소 질문에는 DB 조회가 늘지 않는다
- 그 조회가 실패하면 LLM 실패와 똑같이 500 이고 **상태는 그대로**다(질문 소비·전환·감정 모두 없음). 같은 질문을 다시 보내면 정상 전환한다(14번 테스트). 전환만 되고 감정이 빠진 반쪽 상태를 만들지 않으려고 이쪽을 골랐다
- 경합 대비: 미리 읽을 때는 합이 2 이상이었는데 LLM 을 기다리는 사이 다른 요청이 질문을 써서 이 턴이 라운드를 끝내면, 전환 쓰기 바로 뒤에 `applyForensics` 로 한 번 더 쓴다(멱등). 이 경우만 전환과 감정 사이에 아주 짧은 틈이 있다. 실패는 경고 로그만 남긴다
- 감정 결과 로그: `[forensics] 감정 N건 (id, …)`

**응답**
- `GET /api/round`(와 `POST /api/round/next`, 같은 `summarizeRound`)에 `forensics: { done, item_ids, new_item_ids }` (F7). 기존 필드는 그대로
- `GET /api/inventory`: SELECT 에 `desc_r2` 를 더하고, 감정 완료 행만 `desc_after` 를 `desc_r2` 로 바꾼다. `desc_r2` 가 NULL·빈 문자열이면 원래 값(F4). 행마다 `is_forensics_done`(0/1). **`desc_r2` 자체는 응답에서 뺀다** — 감정 전 아이템의 답이 응답에 실리면 안 된다. `item_name` 은 바꾸지 않는다
- F5: 행을 거르거나 정렬하지 않는다. SELECT 는 열만 늘었고 `ORDER BY` 도 그대로 없다(6번 테스트가 행 수·순서·필드 순서를 본다)
- 감정서 2종은 `is_appraisable` 거짓이므로 주워도 `forensics_item_ids`·`new_item_ids` 에 들지 않는다(7번 테스트). 감정 대상을 하나도 줍지 않으면 `new_item_ids` 가 비어 5-2 의 "확보하지 못했습니다" 가 뜬다(8번 테스트)

### 클라이언트

**`RoundState` (5-1)**
- `ForensicsDone`, `ForensicsItemIds`, `NewForensicsItemIds` 공개. `forensics` 가 없는 옛 서버 응답이면 `false`·빈 목록
- 채팅 응답으로 **쉬는 시간에 들어간 것을 감지하면 `/api/round` 를 다시 조회**한다(채팅 응답에는 `forensics` 가 없다)
- 조회 결과의 감정 상태(`done` + `item_ids`)가 직전과 다르면 **`EvidenceState.Refresh()` 를 한 번** 부른다. 첫 조회 때는 부르지 않는다(EvidenceState 가 Start 에서 스스로 받는다). "처음부터 다시" 로 감정이 비워질 때도 한 번 불려 1라운드 설명으로 돌아간다

**`RoundBreakPanel` (5-2)**
- 새 인스펙터: `forensicsNoticeText`, `forensicsListRoot`, `forensicsEntryTemplate`(Button), `forensicsReportPanel`(비면 씬에서 찾음), `forensicsReportItemIds`(기본 `autopsy_report`·`phone_forensics`), `forensicsSummaryLength`(기본 32)
- 감정이 끝났으면(`ForensicsDone`) 알림 한 줄: `new_item_ids` 가 있으면 "수상한 아이템들을 국과수 검증에 맡겼습니다.", 없으면 "국과수에 보낼 만한 증거를 확보하지 못했습니다." 감정 전에는 알림·목록을 숨긴다
- 목록 = **주운** 감정서 2종(`forensicsReportItemIds`, 전문을 쉬는 시간에 다시 읽게) + `new_item_ids`. 한 줄은 `이름 — 요약`(본문의 글자 있는 첫 줄을 32자로 자름. 기호만 반복되는 구분선 줄은 건너뜀). 줄을 누르면 `ForensicsReportPanel.Show(item_id)`
- 템플릿 버튼을 복제해 만들고, 화면이 열려 있을 때 라운드·증거 갱신마다 다시 그린다. 화면을 닫으면 보고서도 닫는다
- 기존 기록 화면·"2라운드 시작"·"처음부터 다시"·지목은 그대로. 버튼은 늘리지 않았다
- 감정이 끝난 뒤에는 2라운드·종료 화면에서도 알림·목록이 남는다(다시 읽을 수 있게). 명세는 "쉬는 시간 화면" 이라고만 했다 — 2절 3번

**`ForensicsReportPanel` (5-3, 신규)**
- 인스펙터: `panel`(비면 자기 오브젝트), `titleText`, `bodyText`, `bodyScrollRect`(선택), `closeButton`, `closeKey`(기본 Escape)
- `Show(itemId)`: 제목 = `item_name`, 본문 = EvidenceState 캐시의 `desc_after` 그대로. 클라이언트에 문구를 두지 않았다. 캐시에 없으면 안내 한 줄 + 경고 로그
- 열 때 `UIFocus.Acquire`, 닫을 때·꺼질 때 `Release`. ESC·닫기 버튼으로 닫는다. 쉬는 시간 화면이 열려 있는 동안에는 `Inter_Manager` 의 ESC(심문 종료)가 이미 막혀 있어서 겹치지 않는다
- 구분선은 코드가 긋지 않는다 — 씬의 얇은 `Image` 로(통합, 3절)

## 2. 명세와 다르거나 명세에 없던 판단

1. **상태 칸 둘 추가** (`forensics_done`, `forensics_new_item_ids`). F7 응답을 만들려면 필요하다. 명세 4-1 의 JSON 은 "한 칸 더한다" 고 했다
2. **명세 4-3 표와 F4 가 어긋난다.** 4-3 표는 "감정 완료 행은 `item_name`·`desc_after` 가 2라운드 값" 이라고 적었지만, F4·3장 갱신 메모는 "`item_name` 은 바꾸지 않는다(`item_name_round2` 없음)" 다. **갱신 메모를 따라 이름은 바꾸지 않았다.** 4-3 표 한 줄은 브레인이 정리할 것
3. 알림·목록을 쉬는 시간 뒤(2라운드·종료)에도 보여 준다. 숨기려면 `RefreshForensicsView` 의 `done` 조건에 `round.Phase == RoundPhase.Break` 를 더하면 된다 — 브레인 판단
4. 감정 대상 조회 실패를 "500 + 상태 불변" 으로 처리했다(1절). "감정 없이 전환" 은 고르지 않았다
5. ⚠3(`room_id`)·⚠4(심문 제출)·⚠5·⚠6 은 건드리지 않았다. 감정서 2종은 주우면 획득 목록에 들어가므로 **지금 서버 규칙으로는 심문에 제출할 수 있다**. 등급표(`EVIDENCE_TIERS`)에 없으니 `irrelevant` 로 처리된다. ⚠4 가 정해지기 전까지의 현재 동작으로 적어 둔다
6. 쉬는 시간 목록에 **주운 감정서**를 같이 띄운다(전문 보기 진입로). 명세 5-2 는 "새로 열린 단서" 만 말한다 — 빼려면 `forensicsReportItemIds` 를 비우면 된다

## 3. 검증

- `cd Server && npm test` — **110개 전부 통과** (기존 96 + 신규 14). 새 테스트 `test/forensics.test.js`:
  1 전원 소진 → break·목록 채움 / 2 안 주운 대상 제외 / 3 비대상(`yearbook`·`makeup_bag`) 제외 / 4 그 행만 2라운드 텍스트·`desc_r2` 미노출 / 5 `desc_r2` NULL 은 그대로·이름 불변 / 6 행 수·순서·필드 순서 불변(F5) / 7 감정서 2종은 주워도 감정 목록에 없고 설명 그대로 / 8 아무것도 안 주우면 감정서도 자동으로 안 들어옴·`done` 참·빈 목록 / 9 멱등(F3, 대소문자 포함) / 10 `inventory/reset` 뒤 1라운드 / 11 `reset-tension` 5회 뒤 1라운드 / 12 v3 파일 → 빈 배열, 저장은 v4 / 13 2라운드 유지(F9)·`final` 에서 재감정 없음 / 14 감정 대상 조회 실패 → 500·상태 불변 → 재시도로 정상 전환
- 1라운드 전환은 테스트 도우미로 건너뛰지 않고 **실제 `/api/chat` 10회**(`QUESTIONS_PER_ROUND=2`)로 태웠다
- 클라이언트: 배치모드 컴파일(Unity 2022.3.62f3, 프로세스 종료까지 대기) **`error CS` 0**. 에디터·Play 확인은 워크트리라 못 했다 — 통합 몫

## 4. 통합 메모

### 배포 (EC2)
1. 서버 배포 뒤 **상태 파일이 v3 → v4** 로 올라간다(첫 쓰기 때). 기존 판은 감정 없이 이어진다 — 이미 쉬는 시간인 판은 감정이 없으므로 "처음부터 다시" 로 새 판을 열어 확인한다
2. 배포 직후 `curl localhost:3000/api/round` 에 `forensics` 가 오는지, `curl localhost:3000/api/inventory` 가 200 인지 확인. **`/api/inventory` 는 이제 `desc_r2` 열을 SELECT 한다** — 실서버에 열이 없으면 500 이다(UNITY-231 로 적용됐다고 들었다)
3. 감정서 2행(`autopsy_report`·`phone_forensics`)은 이제 현장에서 줍는 아이템이다 — DB 행(`is_takeable = 1`)과 현장 배치는 이 PR 밖(한지호·현장 작업)

### 씬 (RoundUI/BreakPanel)
1. `RoundBreakPanel` 인스펙터에 새 칸 연결
   - `forensicsNoticeText` — 알림 한 줄 TMP_Text
   - `forensicsListRoot` — 목록 부모(ScrollRect Content + VerticalLayoutGroup 권장)
   - `forensicsEntryTemplate` — 한 줄 버튼(자식 TMP_Text 1개). **꺼 둔 채로** 목록 부모 아래에 둔다(코드가 Awake 에서도 끈다)
   - `forensicsReportPanel` — 아래 패널(비면 씬에서 찾는다)
2. `ForensicsReportPanel` — BreakPanel 위에 겹치는 패널. **처음 꺼 둔다.** 컴포넌트를 패널 자신에 붙이고 `panel` 은 비워 두거나, 항상 켜진 부모에 붙이고 `panel` 에 자식을 넣는다. `titleText`·`bodyText`(ScrollRect 안, 긴 전문)·`closeButton` 연결
3. 구분선은 얇은 `Image` 로 긋는다. 본문 문자에 `─`·`〜`·`－` 를 쓰지 않는다(명세 5-3, 폰트에 없음)
4. 폰트 작업 없음

### Play 확인 (명세 7장)
- 감정 대상 3개만 줍고 1라운드 완주 → 쉬는 시간에 그 3개(+ 주운 감정서)만 목록에 뜬다
- 아무것도 안 줍고 완주 → "확보하지 못했습니다", 콘솔 에러 0
- 아이템 창·수첩에서 감정된 아이템의 설명이 바뀌어 있다(EvidenceState 를 거치는 화면만. 팀원 매니저가 따로 받는 화면은 다음 조회 때)
- 보고서 전문에 네모(□)가 없다
- "처음부터 다시" → 전부 1라운드 텍스트

## 5. 문서 영향

- `Docs/206_server.md` — 상태 v4(감정 세 칸), `/api/round` 의 `forensics`, `/api/inventory` 의 `is_forensics_done`·감정 행 설명 교체, 초기화 두 경로가 감정을 비운다, `is_appraisable`·`desc_r2` 를 읽는다
- `Docs/202_interrogation.md` — `RoundState` 감정 필드, `RoundBreakPanel` 감정 알림·목록, 신규 `ForensicsReportPanel`
- `Docs/Specs/Forensics_Round2.md` — F6 삭제·테스트 7·8 교체(브레인이 갱신 PR 예정), 4-3 표의 "`item_name` 도 2라운드 값" 한 줄(2절 2번)
- `Docs/100_game_design.md` 4.2·5장 — 명세 머리말대로 DB 확정 뒤
