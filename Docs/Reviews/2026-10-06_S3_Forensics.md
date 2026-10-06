# S3 검증: 국과수 자동 감정 (UNITY-230, PR #312)

- 세션: `[S3 검증]`, 2026-10-06. 워크트리 `.claude/worktrees/dreamy-montalcini-984d8d`
- 대상: PR #312, 브랜치 `feat/unity-230-forensics`, head **`77bde17`** (기준 `f8a0df3`, 커밋 1개)
- 기준 명세: origin/main 의 `Docs/Specs/Forensics_Round2.md` **최종본**(PR #309·#310 반영 — `desc_r2`·`is_appraisable`, `item_name_round2` 없음, 감정 대상 7종, F6 삭제, 테스트 7·8 갱신)
- 코드는 고치지 않았다. 실서버·DB·EC2 는 부르지 않았다

## 판정: **통과**

| 등급 | 건수 |
|---|---|
| 차단 | 0 |
| 높음 | 0 |
| 낮음 | 2 |
| 정보 | 5 |

## 1. 확인 결과

### 1-1. 서버 테스트

`cd Server && npm ci && npm test` (head `77bde17`) — **110개 전부 통과**(fail 0). 이 중 `test/forensics.test.js` 14개.

명세 4-4 테스트 목록과 1:1 대응:

| 명세 | 테스트 | 판정 |
|---|---|---|
| 1 전원 소진 → break·목록 채움 | 감정 1 | ✔ (실제 `/api/chat` 10회로 전환) |
| 2 안 주운 대상 제외 | 감정 2 | ✔ |
| 3 비대상(`yearbook`·`makeup_bag`) 제외 | 감정 3 | ✔ (`makeup_bag` 에 `desc_r2` 를 넣어 둔 채 비대상으로 — 플래그가 정본임을 확인) |
| 4 그 행만 2라운드 텍스트 | 감정 4 | ✔ (`desc_r2` 미노출까지) |
| 5 `desc_r2` NULL → 그대로, 이름 불변 | 감정 5 | ✔ (빈 문자열은 테스트 없음 — 낮음 L1) |
| 6 행 수·순서 불변(F5) | 감정 6 | ✔ (필드 순서까지) |
| 7 감정서 2종은 주워도 목록에 없음 | 감정 7 | ✔ |
| 8 (삭제) | 감정 8 | 대신 "안 주우면 자동으로 들어오지 않는다" — F6 부재 확인용, 문제없음 |
| 9 멱등(F3) | 감정 9 | ✔ (`applyForensics` 재실행, 대소문자) |
| 10 `inventory/reset` 뒤 1라운드 | 감정 10 | ✔ |
| 11 `reset-tension` 5회 뒤 | 감정 11 | ✔ |
| 12 v3 → 빈 배열 | 감정 12 | ✔ (저장 시 v4) |
| 13 2라운드 유지(F9) | 감정 13 | ✔ (`final` 에서 재감정 없음) |
| — | 감정 14 | 추가: 감정 대상 조회 실패 → 500·상태 불변 → 재시도 정상 전환 |

### 1-2. 규칙 F1~F9 (F6 제외)

| # | 코드 위치 | 판정 |
|---|---|---|
| F1 | `index.js` `/api/chat` — R3 판정과 같은 `updateGame` 안에서 `phase === "break"` 일 때만 `applyForensicsToRoot`. 별도 엔드포인트 없음 | ✔ |
| F2 | `fetchAppraisableIds` = `SELECT item_id FROM items WHERE is_appraisable = 1`. 감정 대상 = 그 목록 ∩ `acquired_item_ids` | ✔ |
| F3 | `applyForensicsToRoot` 가 이미 있는 id 를 건너뜀(대소문자 무시) | ✔ |
| F4 | `/api/inventory` — `done && desc_r2.trim() !== ""` 일 때만 `desc_after` 교체, `item_name` 손대지 않음, `is_forensics_done` 0/1, `desc_r2` 는 구조분해로 응답에서 제외 | ✔ |
| F5 | `rows.map` 만 — filter·sort·ORDER BY 없음 | ✔ |
| F7 | `summarizeRound` 에 `forensics: store.getForensics()` → `{ done, item_ids, new_item_ids }` | ✔ |
| F8 | `reset(id)`(reset-tension)·`resetAcquired()`(inventory/reset) 둘 다 `...emptyForensics()` | ✔ |
| F9 | `setRound` 는 감정 칸을 건드리지 않음 | ✔ |

### 1-3. F6 흔적

- 브랜치는 커밋 1개(`77bde17`)라 되돌린 이력이 남아 있지 않다. 코드에서 `autopsy_report`·`phone_forensics` 가 나오는 곳은 `state.js` 주석 1줄(옛 F6 삭제 설명), 테스트 픽스처·테스트 7·8, 클라이언트 `RoundBreakPanel.forensicsReportItemIds` 기본값뿐이다
- `applyForensicsToRoot` 는 `acquired_item_ids` 를 쓰지 않는다(읽기만). `acquire` 외에 획득 목록을 바꾸는 코드는 추가되지 않았다
- 클라이언트도 감정서를 `evidence.IsAcquired(id)` 일 때만 목록에 올린다 — 자동 지급을 전제로 한 코드 없음 ✔

### 1-4. 정본·폴백

- 감정 대상 7종 id 가 서버·클라이언트 코드(테스트 제외)에 한 번도 나오지 않는다 — 하드코딩 목록 없음 ✔
- `desc_r2` NULL·빈 문자열·공백만 → 원래 `desc_after` ✔ (`typeof === "string" && trim() !== ""`)

### 1-5. 상태 파일

- `STATE_VERSION = 4`. `normalizeRoot` 가 `forensics_item_ids`·`forensics_new_item_ids` 를 `cleanIdList` 로, `forensics_done` 을 `Boolean(...) || item_ids.length > 0` 로 채운다 — v3 파일은 빈 값 ✔
- 명세 4-1 JSON 에 없는 칸 둘(`forensics_done`·`forensics_new_item_ids`)이 더 있다. F7 응답을 재시작 뒤에도 같게 주려면 필요하다 — 정보 I1

### 1-6. 클라이언트

- **배치모드 컴파일**: Unity 2022.3.62f3, `-batchmode -quit -nographics`, 프로세스 종료까지 대기. Library 새로 구성(약 21,000줄 로그), `Assembly-CSharp.dll` Csc 단계 통과, **`error CS` 0**, 종료 코드 0 (`Exiting batchmode successfully now!`). `ForensicsReportPanel.cs` 정상 임포트
- 5장 문구: `"수상한 아이템들을 국과수 검증에 맡겼습니다."`·`"국과수에 보낼 만한 증거를 확보하지 못했습니다."` 명세와 글자 그대로 ✔. 분기는 `NewForensicsItemIds.Count > 0` ✔
- 5-1: `ApplyChatResponse` 에서 Break 진입을 감지하면 `/api/round` 재조회 → 감정 서명(`done|item_ids`)이 바뀌면 `EvidenceState.Refresh()` 한 번 ✔. 첫 조회는 부르지 않음(EvidenceState 가 Start 에서 받음)
- 5-2: 버튼 추가 없음(목록 줄은 템플릿 복제). 기존 기록·"2라운드 시작"·"처음부터 다시" 그대로 ✔
- 5-3: 본문은 `EvidenceState` 캐시 `desc_after` 그대로, 클라이언트 문구 하드코딩 없음 ✔. ESC·닫기 버튼, `UIFocus` Acquire/Release(OnDisable·OnDestroy 포함) ✔
- **감정서는 주웠을 때만**: `forensicsReportItemIds` 를 돌며 `evidence.IsAcquired(id)` 인 것만 목록에 ✔
- **폰트**: 화면에 나가는 문자열에 `─`·`〜`·`－` 없음. 코드에서 `─` 가 나오는 곳은 `ForensicsReportPanel.cs` 의 XML 주석 한 줄("구분선은 문자(─)가 아니라 …")뿐이다 — 표시되지 않는다. 목록 줄이 쓰는 `—`(U+2014)·`…`(U+2026)는 `PRETENDARD-BLACK SDF.asset` 문자 표에 있다(`m_Unicode: 8212`·`8230` 각 1건, `9472`·`12316`·`65293` 은 0건)
- **ESC 겹침**: 보고서는 쉬는 시간 화면에서만 열리고, `Inter_Manager.CanDismissByInput` 이 `roundBreakPanel.IsOpen` 일 때 ESC 심문 종료를 막는다. 수첩(`NotebookManager.OnGUI`)은 수첩이 열려 있을 때만 닫기 동작이다. 같은 프레임 이중 처리 없음 ✔

### 1-7. diff 범위

`git diff --stat origin/main...77bde17` — 11파일, 전부 `Server/`·`Assets/Jeong/Scripts/`·`Docs/Reviews/` ✔. 씬·프리팹·팀원 폴더·`Packages/`·`ProjectSettings/` 없음.

### 1-8. DB·실서버

- 추가된 SQL 은 `SELECT` 두 개(`is_appraisable = 1` 조회, inventory SELECT 에 `desc_r2` 열 추가)뿐. `ALTER`·`INSERT`·`UPDATE items` 없음 ✔
- 테스트는 전부 `fakePool`. diff 에 실서버 주소·`/use` 호출 추가 없음 ✔. 이 검증에서도 실서버를 부르지 않았다

## 2. 지적

### 낮음

- **L1. `desc_r2` 빈 문자열 폴백 테스트가 없다.** 명세 F4 는 "NULL·빈 문자열" 둘 다를 말하는데 감정 5 는 NULL 만 본다. 코드(`trim() !== ""`)는 맞다 — 회귀 방지선이 하나 비어 있을 뿐이다
- **L2. 경합 경로에서 감정 조회가 실패하면 감정 없이 쉬는 시간이 된다.** `index.js` `forensicsPending` 분기: 미리 읽을 때 남은 질문 합이 2 이상이었는데 LLM 을 기다리는 사이 다른 요청이 질문을 써서 이 턴이 라운드를 끝내면, 전환 뒤 `applyForensics` 를 따로 부른다. 이때 DB 조회가 실패하면 경고 로그만 남고 `forensics.done = false` 로 쉬는 시간이 계속된다 — 쉬는 시간에는 채팅이 막히므로 다시 감정할 기회가 없고 알림·목록이 뜨지 않는다. 동시 두 요청 + 그 순간 DB 실패가 겹쳐야 하므로 드물다. 테스트도 없다. 고친다면 `/api/round` 조회나 `round/next` 에서 `phase === "break" && !forensics_done` 이면 한 번 더 태우는 식(멱등이라 안전) — 브레인 판단

### 정보

- **I1. 상태 칸 둘 추가**(`forensics_done`·`forensics_new_item_ids`). 명세 4-1 은 한 칸이라고 적었다. F7 을 만들려면 필요하고 S2 보고서 2절 1번에 적혀 있다. 206_server.md 갱신 때 반영
- **I2. 마지막 질문이 DB 에 의존하게 됐다.** 1라운드 마지막 질문일 수 있는 턴(남은 합 ≤ 1)은 `is_appraisable` 조회가 실패하면 500(상태 불변, 재시도로 회복 — 감정 14). 평소 질문에는 DB 조회가 늘지 않는다
- **I3. 명세 4-3 표의 "`item_name`·`desc_after` 가 2라운드 값"** 은 F4·3장 갱신 메모("이름은 그대로")와 어긋난다. 코드는 갱신 메모를 따랐다(맞다). 명세 한 줄 정리는 브레인 몫(S2 보고서 2절 2번)
- **I4. 알림·목록이 2라운드·종료 화면에도 남는다**(`ForensicsDone` 만 본다). 명세는 "쉬는 시간 화면" 이라고만 했다. S2 보고서 2절 3번에 숨기는 방법이 적혀 있다 — 브레인 판단
- **I5. `/api/inventory` 가 `desc_r2` 열을 SELECT 한다.** 실서버에 열이 없으면 이 엔드포인트가 500 이 된다. UNITY-231 로 적용됐다고 명세에 적혀 있으나 배포 직후 확인 필요(3장)

## 3. 통합이 할 확인

### 배포 (EC2)

1. 배포 전 실 DB 에 `desc_r2`·`is_appraisable` 열이 있는지(없으면 `/api/inventory` 500, I5). `SELECT item_id FROM items WHERE is_appraisable = 1` 이 7행(`victim_sp` 제외)인지
2. 배포 직후 `curl localhost:3000/api/round` 에 `forensics` 가 오고, `curl localhost:3000/api/inventory` 가 200·행마다 `is_forensics_done` 인지
3. 상태 파일은 첫 쓰기 때 v4 로 오른다. 이미 쉬는 시간인 판은 감정이 없으니 "처음부터 다시" 로 새 판에서 확인
4. 신규 2행(`autopsy_report`·`phone_forensics`) 존재 여부는 명세 6장 미확인 ① — 행이 없으면 감정서 줄이 안 뜰 뿐 오류는 없다

### 씬·Play (명세 7장)

1. `RoundBreakPanel` 새 칸 연결(`forensicsNoticeText`·`forensicsListRoot`·`forensicsEntryTemplate`(꺼 둔 채)·`forensicsReportPanel`), `ForensicsReportPanel` 처음 꺼 둠, 구분선은 `Image`
2. 감정 대상 3개만 줍고 1라운드 완주 → 쉬는 시간에 그 3개(+주운 감정서)만, 알림 "맡겼습니다"
3. 아무것도 안 줍고 완주 → "확보하지 못했습니다", 콘솔 에러 0
4. 아이템 창·수첩에서 감정된 아이템 설명이 2라운드 값으로 바뀜, 이름은 그대로
5. 보고서 전문에 네모(□) 없음, 목록 줄의 `—`·`…` 정상 표시
6. 보고서 열린 채 ESC → 보고서만 닫히고 쉬는 시간 화면은 남음
7. "처음부터 다시" → 전부 1라운드 텍스트, 알림·목록 사라짐
8. 실서버 `/use` 는 부르지 않는다

## 4. 문서 영향

없음(검증 보고서). S2 보고서 5절의 문서 영향은 그대로 유효하고, I1·I3 을 함께 반영하면 된다.
