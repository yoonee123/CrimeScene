---
task: UNITY-221
role: S2
---
# 명세: 심문 라운드제 — 전원을 8회씩 심문하면 쉬는 시간, 그다음 2라운드

- 작성: `[브레인] CrimeScene` 세션, 2026-09-18. **상태: 확정**(⚠ 항목은 제안값). 근거: 2026-09-18 사용자 결정 넷(아래 2장) + 보강 다섯(2장 5~9, 같은 날 브리핑 뒤)
- Jira **UNITY-221**. 관련: UNITY-71(지목 → 엔딩, 한지호), UNITY-207(다시 하기), UNITY-193(페르소나, 무관)
- 담당: 정서윤. 범위: **`Server/`(상태·API·테스트) + `Assets/Jeong/Scripts/`(수정 1개, 신규 2개)**. 씬 UI 배치는 통합(7장). 팀원 코드는 8장 요청
- 바뀌는 기획 정본: `100_game_design.md` 5장 규칙 1·2·9 (브레인이 이 명세와 함께 고친다)

---

## 1. 현재 상태 (2026-09-18 조사)

| 곳 | 사실 |
|---|---|
| `Server/index.js:124` `createStartHandler` | 세션을 **용의자마다 따로** 센다. 질문이 0 인 용의자를 다시 열면 `sessions_used += 1` 하고 질문 8·증거 1 을 채운다. 용의자당 2회(`SESSIONS_PER_SUSPECT`) |
| 같은 파일 `createChatHandler` | 질문 0 이 되면 그 용의자 `session_active=false` |
| 같은 파일 `createEndHandler` | 남은 질문을 0 으로 만든다. **클라이언트는 호출하지 않는다**(`ChatManager.cs:643` 주석) |
| 같은 파일 `createAccuseHandler` | 다섯 명 모두 `sessions_used == 2` 여야 지목 가능 |
| 결과 | 한 용의자에게 16회를 연달아 쓸 수 있다. "모든 용의자를 번갈아 압박한다"는 의도가 강제되지 않고, 생각할 틈(쉬는 시간)이 없다 |
| 클라이언트 | 대화 기록을 다시 보는 화면이 없다. 서버 `GET /api/interrogation-log/:id` 는 디버그용(긴장도·누설 플래그까지 준다) |
| 지목 UI | 없다. 한지호 UNITY-71 예정. `GameFlowManager.RequestEnding(bool)` 은 있다 |

## 2. 사용자 결정 (2026-09-18, 확정)

1. **라운드는 게임 전체 단위.** 한 라운드 = 다섯 명 각자 **질문 8회**(증거 제출 포함, 증거는 라운드당 1회). 40회 공용 풀이 아니다 — 용의자당 8회 고정
2. **라운드 사이에 쉬는 시간.** 다섯 명의 질문을 다 쓰면 쉬는 시간이 된다. 플레이어가 대화 기록을 다시 읽고 다음 질문과 진범을 생각하는 시간이다. 플레이어가 준비됐다고 할 때 2라운드가 시작된다(자동으로 넘어가지 않는다)
3. **지목은 1라운드가 끝난 뒤 언제든.** 쉬는 시간, 2라운드 도중, 2라운드 뒤 모두 가능
4. **판단은 용의자만 지목.** 지금 `POST /api/accuse` 그대로. 증거 제시·논리 검사 없음. 엔딩 영상 2편 그대로

5. **최소 지목을 이 명세에 넣는다.** 한지호 지목 UI(UNITY-71)가 오기 전에도 게임이 엔딩까지 가야 한다. 쉬는 시간 화면 안에 용의자 5명 버튼 + 확인 → `POST /api/accuse` → 결과 → `GameFlowManager.RequestEnding`. 한지호 UI 가 오면 그쪽으로 바꿔 끼운다(4-4)
6. **라운드당 질문 수를 서버 환경변수로 줄일 수 있게 한다.** 로컬 테스트·영상 촬영용. 기본 8, EC2 는 설정하지 않는다(3-2)
7. **한 용의자를 앉히고 질문을 시작하면 8회를 다 채울 때까지 자리에서 일어날 수 없다.** 실제 심문처럼 한 사람을 끝까지 신문한 뒤 다음 사람을 부른다 — 번갈아 부르지 않는다. 순서(누구부터)는 플레이어가 고른다. 서버가 규칙을 갖고(R10), 클라이언트는 닫기를 막는다(4-5)
8. **8회가 끝나면 용의자만 돌려보내고 플레이어는 앉아 있다.** 용의자가 퇴장하면 기존 용의자 선택 UI 가 다시 열려 바로 다음 용의자를 부를 수 있다. 플레이어가 자리에서 일어나는 것은 **"일어나기" 버튼**으로 직접 한다(강제로 일으키지 않는다)(4-5)
9. **용의자 선택 창에서 이번 라운드 질문을 다 쓴 용의자는 회색으로 가리고 누를 수 없게 한다.** 선택 창은 한지호 코드(`Assets/Jiho`)이므로 그 파일은 고치지 않고 `Assets/Jeong` 의 덧붙이는 컴포넌트로 한다(4-6)

라운드 수는 **2**(지금 세션 수와 같다). 용의자당 총 질문 16·증거 2 는 바뀌지 않으므로 긴장도·누설 수치 검토(`Reviews/2026-09-18_Design_EvidenceTiming.md`, `207_suspect_prompt_rules.md` 압박 밴드)는 그대로 유효하다. 바뀌는 것은 **순서의 강제**와 **쉬는 시간**뿐이다.

## 3. 게임 상태 (서버)

```
round 1 · interrogating ──(다섯 명 질문 0)──▶ round 1 · break ──(POST /api/round/next)──▶ round 2 · interrogating ──(다섯 명 질문 0)──▶ round 2 · final
                                                  │ 지목 가능                                    │ 지목 가능                                   │ 지목 가능
```

### 3-1. 상태 파일 (`Server/lib/state.js`)

루트에 추가:

```json
"round": 1,
"phase": "interrogating"
```

- `phase` ∈ `interrogating` | `break` | `final`
- `STATE_VERSION` 3. 옛 파일(`round` 없음)을 읽으면 `round:1, phase:"interrogating"` 으로 채운다. 용의자 필드는 그대로 두되, 배포 뒤 5명 초기화를 한다(7장) — 옛 세션 수치와 섞인 상태를 고치려 애쓰지 않는다
- 용의자 초기 상태(`createInitialSuspectState`): `questions_left = QUESTIONS_PER_ROUND(8)`, `evidence_left = EVIDENCE_PER_ROUND(1)`, `session_active = true`, `sessions_used = 0`. **게임 시작부터 1라운드가 열려 있다**(심문 시작 API 가 채우지 않는다)
- 용의자 기록 한 줄(`history`)에 `round` 필드를 더한다(`{ role, text, round, ... }`). 옛 기록은 `round` 없음 → 기록 API 에서 `null`
- 루트를 바꾸는 저장소 함수를 둔다(예: `setRound({round, phase}, refill)`). **같은 쓰기 큐(`commit`)** 에 태운다 — 라운드 전환과 다섯 명 충전이 한 번의 원자적 쓰기여야 한다

### 3-2. 상수 (`Server/lib/tension.js`)

| 새 이름 | 값 | 옛 이름 |
|---|---|---|
| `QUESTIONS_PER_ROUND` | 8 | `QUESTIONS_PER_SESSION` |
| `ROUNDS` | 2 | `SESSIONS_PER_SUSPECT` |
| `EVIDENCE_PER_ROUND` | 1 | `EVIDENCE_PER_SESSION` |

옛 이름은 새 값을 가리키는 별칭으로 남겨도 되고 지워도 된다(S2 재량, 테스트가 통과하면 된다).

**환경변수 `QUESTIONS_PER_ROUND`** (2장 6): `createApp` 이 이미 받는 `env` 에서 읽는다. 1~8 정수만 받고, 그 밖·숫자 아님이면 8 로 두고 경고 한 줄. 기동 로그에 실제 값을 한 줄 찍는다(`[round] 라운드당 질문 N`). **이 값 하나를 초기 충전·`/api/round/next`·초기화·응답 전부가 같이 쓴다** — 상태 저장소(`createInitialSuspectState`)에도 주입한다(연결 방식은 S2 재량). 증거 수·라운드 수는 환경변수로 바꾸지 않는다. EC2 `.env` 에는 넣지 않는다(기본 8)

### 3-3. 규칙

| # | 규칙 |
|---|---|
| R1 | 질문·증거 제출은 `phase == interrogating` 이고 그 용의자 `questions_left > 0` 일 때만. 아니면 `/api/chat` 409 `NO_QUESTIONS_LEFT`(지금 코드와 같은 코드). `extra` 에 `round`, `phase` 를 넣는다 |
| R2 | 질문 한 번에 그 용의자 `questions_left -1`. 0 이 되면 그 용의자 `session_active=false`, `evidence_left=0` (지금과 같다) |
| R3 | **라운드 종료 판정:** R2 직후 다섯 명 모두 `questions_left == 0` 이면 `round 1 → phase break`, `round 2 → phase final`. 같은 요청 안에서 판정·저장한다 |
| R4 | `POST /api/round/next`: `phase == break` 일 때만. `round += 1`, `phase = interrogating`, 다섯 명 모두 `questions_left=8`, `evidence_left=1`, `session_active=true`, `session_start_tension = 현재 tension`. 다른 phase 면 409 `ROUND_NOT_BREAK` |
| R5 | 긴장도 하한(`session_start_tension`)은 **라운드 시작 긴장도**다. 1라운드는 캐릭터 시작값, 2라운드는 R4 시점 값. 공식(`applyTurn`)은 그대로 |
| R6 | 긴장도·누설 사다리·`used_item_ids`·대화 기록은 라운드를 넘어 이어진다(지금 세션 간 규칙과 같다). 같은 증거 재제출 불가도 그대로 |
| R7 | **지목 가능 = `round >= 2` 또는 `phase == break`.** 아니면 `/api/accuse` 409 `ROUND_NOT_FINISHED`, `extra.remaining = [{suspect_id, questions_left}]`(질문이 남은 용의자만). `ALREADY_ACCUSED` 는 그대로 |
| R8 | `sessions_used` 는 "이 용의자를 심문한 라운드 수"로 뜻을 바꾼다: 그 라운드에서 **그 용의자의 첫 질문**이 처리될 때 `+1`, 그때 `interrogation_log.chat_count` 동기화(`syncChatCount`, 실패는 경고만 — 지금과 같다). 한지호 선택 UI 의 "N번 심문" 표시가 계속 맞게 된다. `sessions_left = ROUNDS - round` (break 이면 `ROUNDS - round` 그대로) |
| R9 | 초기화 `POST /api/reset-tension`(용의자별): 그 용의자를 초기 상태(질문 8·증거 1)로, **루트를 `round:1, phase:"interrogating"` 으로**, 지목 기록 삭제(지금과 같다). 다섯 명을 모두 돌려야 일관된 1라운드가 된다 — 다시 하기(UNITY-207)는 원래 다섯 명을 다 돌린다 |
| R10 | **심문 중 잠금(2장 7):** 루트에 `locked_suspect_id`(없으면 null). `interrogating` 에서 어떤 용의자의 질문이 처리될 때 잠금이 null 이면 그 용의자로 잠근다. 그 용의자 `questions_left` 가 0 이 되면 null 로 푼다. 잠금이 있는 동안 **다른 용의자**에 대한 `/api/chat` 은 409 `SUSPECT_LOCKED`(`extra.locked_suspect_id`, `extra.questions_left`), `/api/interrogation/start` 도 같은 409. 잠긴 용의자 본인의 start 는 200. 잠금은 첫 **질문**에서 걸린다 — 앉기만 하고 묻지 않았으면 걸리지 않는다(잘못 고른 용의자는 바로 돌려보낼 수 있다). 증거 거절(질문을 소비하지 않는 응답)은 잠그지 않는다. 라운드 전환·초기화 때 null |

### 3-4. API

| API | 변경 |
|---|---|
| `POST /api/interrogation/start` (및 별칭 `/api/suspects/interrogate`) | **더 이상 아무것도 소비·충전하지 않는다.** 그 용의자 상태를 그대로 돌려준다(`resumed: true` 고정). `NO_SESSIONS_LEFT` 는 없어진다. 응답에 `round`, `phase` 추가 |
| `POST /api/interrogation/end` | 남은 질문을 지우지 **않는다.** 상태만 돌려준다(`ended: false`). 심문창을 닫아도 라운드의 질문은 남는다 |
| `POST /api/chat` | R1~R3. 성공 응답에 `round`, `phase`, `round_questions_left`(다섯 명 합), `round_ended`(이 요청으로 R3 가 일어났으면 true) 추가. 기존 필드 그대로 |
| `GET /api/interrogation/state/:id` | `round`, `phase` 추가 |
| **`GET /api/round`** (신규) | `{ success, round, rounds: 2, phase, round_questions_left, can_accuse, locked_suspect_id, accusation: {done, suspect_id}, suspects: [{suspect_id, questions_left, evidence_left}] }` — `suspects` 는 `SUSPECT_IDS` 순서. `accusation.isKiller` 는 넣지 않는다(엔딩 전 정답 노출 금지) |
| **`POST /api/round/next`** (신규) | R4. 성공 시 `GET /api/round` 와 같은 모양 |
| **`GET /api/interrogation/history/:id`** (신규) | 쉬는 시간 기록 화면용. `{ success, suspect_id, turns: [{round, role, text, item_id}] }` — `role` 은 `player`/`suspect`, `item_id` 는 플레이어 줄만(없으면 null). **긴장도·누설·감정은 넣지 않는다**(5장 규칙 8, 수치 비노출). 옛 `/api/interrogation-log/:id` 는 디버그용으로 그대로 둔다 |
| `POST /api/accuse` | R7 |
| `POST /api/reset-tension` | R9 |

`summarizeState` 에 `round`, `phase`, `locked_suspect_id` 를 더해 start·end·state·reset 응답이 같이 갖게 한다.

### 3-5. 테스트 (`Server/test/`)

기존 세션 테스트는 라운드 규칙에 맞게 고친다(`NO_SESSIONS_LEFT` 기대는 제거). 추가:

1. 새 상태에서 start 없이 바로 `/api/chat` 가능, `round 1 · interrogating`
2. 한 용의자 8회 → 그 용의자 409 `NO_QUESTIONS_LEFT`(`extra.phase == "interrogating"`), 다른 용의자는 가능
3. 다섯 명 8회씩(40회) → 마지막 응답 `round_ended: true`, `GET /api/round` 가 `phase break`, `can_accuse true`
4. break 에서 `/api/chat` 409, `/api/round/next` → `round 2 · interrogating`, 다섯 명 질문 8·증거 1, `session_start_tension == 전환 시점 tension`
5. interrogating(1라운드)에서 `/api/round/next` 409 `ROUND_NOT_BREAK`, `/api/accuse` 409 `ROUND_NOT_FINISHED`(remaining 에 질문 남은 용의자)
6. 2라운드 도중 `/api/accuse` 성공. 2라운드 40회 → `phase final`
7. `/api/interrogation/end` 뒤에도 `questions_left` 유지. start 가 질문을 충전하지 않는다
8. `sessions_used` 는 라운드의 첫 질문에서만 오른다(같은 라운드 두 번째 질문에서는 그대로)
9. 기록 API: `round` 포함, `tension_after`·`leaked`·`emotion` 키가 **없다**
10. 옛 상태 파일(round 없음) 로드 → `round 1 · interrogating`
11. 라운드 전환 동시성: 마지막 두 용의자의 마지막 질문을 동시에 보내도 phase 가 한 번만 break 가 된다(쓰기 큐)
12. `QUESTIONS_PER_ROUND=2` 로 만든 앱: 초기 충전·`/api/round/next`·초기화가 모두 2, 다섯 명 2회씩(10회)에 break. `0`·`9`·`abc` 는 8 로 떨어진다
13. 잠금: A 에 1회 질문 → B 에 질문·start 모두 409 `SUSPECT_LOCKED`(`locked_suspect_id == A`), A start 는 200. A 8회째에 잠금 해제 → B 가능
14. 앉기만(start) 하고 질문 없이 → 다른 용의자 start 200 (잠금 없음)
15. 증거 거절(미획득·재제출) 응답은 잠금을 걸지 않는다
16. 잠금은 상태 파일에 남는다(앱을 다시 만들어도 유지), 초기화·라운드 전환에서 null

테스트 수 전/후를 보고서에 적는다.

## 4. 클라이언트 (`Assets/Jeong/Scripts/`)

### 4-1. `RoundState.cs` (신규, `EvidenceState` 와 같은 싱글턴 패턴)

- 시작 시 `GET /api/round`. 공개: `Round`, `Phase`(enum `Interrogating/Break/Final`), `RoundQuestionsLeft`, `CanAccuse`, `QuestionsLeft(suspectId)`, `IsReady`
- `Refresh()` 공개 메서드(다시 조회). `ApplyChatResponse(round, phase, roundQuestionsLeft)` 로 채팅 응답을 바로 반영(요청 없이)
- 이벤트: `OnChanged`, `OnPhaseChanged(Phase)`
- `RequestNextRound()` → `POST /api/round/next` → 성공 시 갱신·이벤트
- 서버 URL 은 `ChatManager`·`EvidenceState` 와 같은 방식으로 받는다(인스펙터 필드 + 같은 기본값)

### 4-2. `ChatManager.cs` 수정

1. 채팅·시작 응답 클래스에 `round`, `phase`, `round_questions_left`, `round_ended` 필드. 채팅 성공 때 `RoundState.Instance?.ApplyChatResponse(...)`
2. 입력 잠금 문구를 phase 로 나눈다(용의자 질문이 0 일 때):
   - interrogating: **"이번 라운드에 이 용의자에게 할 질문을 모두 썼습니다. 다른 용의자를 심문하세요."**
   - break: **"쉬는 시간입니다. 심문을 닫고 대화 기록을 정리하세요."**
   - final: **"심문이 모두 끝났습니다. 진범을 지목하세요."**
3. `round_ended == true` 인 응답을 받으면 용의자 답은 평소대로 보여 주고, 그 뒤 위 break/final 문구로 잠근다. **쉬는 시간 화면을 심문창 위에 띄우지 않는다** — 마지막 답을 읽을 수 있어야 한다(4-3)
4. `NO_SESSIONS_LEFT` 분기와 `NoSessionsMessage` 는 서버에서 사라지므로 지운다. `BeginSession` 은 그대로 부른다(상태 조회 겸 BPM 표시)
5. `SessionEndedMessage` 등 "세션" 이라는 말은 플레이어에게 보이는 문구에서 "라운드" 로 바꾼다

### 4-3. `RoundBreakPanel.cs` (신규) — 쉬는 시간·기록 화면

**화면 구성**(오브젝트는 통합이 만든다. 스크립트는 참조만 받는다):

| 인스펙터 필드 | 용도 |
|---|---|
| `panel` (GameObject) | 화면 루트. 처음엔 꺼져 있다 |
| `titleText` (TMP) | "1라운드 종료 — 쉬는 시간" / "2라운드 진행 중" / "심문 종료" |
| `suspectButtons` (Button[5]) + `suspectIds` (string[5]) | 용의자 탭. 누르면 그 용의자 기록 표시 |
| `logText` (TMP, ScrollRect 안) | 기록. 라운드별 머리글 `— 1라운드 —`, 줄마다 `나: …` / `<용의자 이름>: …`, 증거 제출 줄은 `나: [증거] <item_name>`(이름은 `EvidenceState` 에서, 없으면 item_id) |
| `nextRoundButton` | "2라운드 시작". `Phase == Break` 일 때만 보인다 → `RoundState.RequestNextRound()` → 성공하면 화면 닫기 |
| `accuseButton` | "지목하기". `CanAccuse` 일 때만 보인다 → 4-4 의 최소 지목 화면을 연다(`useExternalAccuseUI` 가 켜져 있으면 대신 `onAccuseRequested` 호출) |
| `closeButton` | 닫기 |
| `hudText` (TMP, **필수**) | 화면 밖 상시 표시. 심문 중 `1라운드 · 남은 질문 32`, 쉬는 시간 `쉬는 시간 · L 기록`, 종료 `심문 종료 · L 지목`. `RoundState.OnChanged` 마다 갱신. 심문실 구역 밖(오프닝·현장)에서는 숨긴다(`GameFlowManager` 구역 이벤트). 연결이 비어 있으면 경고 한 줄 |

**동작:**

1. **자동 열림:** `OnPhaseChanged` 가 `Break`·`Final` 이 되면 "열 차례" 로 표시해 두고, **앉아 있던 용의자가 퇴장한 뒤**(4-5 좌석 대기) 연다. 이미 서 있으면 바로 연다
2. **수동 열림:** ⚠ 확인 필요(제안: **L** 키 "기록"). 라운드와 무관하게 언제든 열 수 있다(1라운드 중에도 기록 열람 가능. 이때 두 버튼은 조건대로 숨는다). **용의자가 앉아 있는 동안**·수첩이 열려 있는 동안은 키를 무시한다. 좌석 대기(용의자 없음)와 서 있을 때는 연다(좌석 대기 중 닫으면 선택 UI 로 돌아간다). `UIFocus` 는 `Inter_Manager` 가 심문 내내 들고 있으므로 `IsAnyOpen` 만으로 판단하지 말고 `Inter_Manager` 상태를 함께 본다
3. 열릴 때 `UIFocus.Acquire(this)`, 닫힐 때 `Release`(커서·이동 잠금은 기존 패턴 그대로). 첫 탭은 마지막으로 심문한 용의자, 없으면 첫 번째
4. 기록은 탭을 누를 때마다 `GET /api/interrogation/history/:id` 로 받는다(캐시는 S2 재량. 라운드 전환 뒤엔 새로 받는다)
5. 긴장도·심박수·누설 여부는 이 화면에 **표시하지 않는다**
6. 타이머 없음. 쉬는 시간의 길이는 플레이어가 정한다

**Final 에서 닫기:** 닫을 수 있다(심문실을 돌아다니며 생각해도 된다). L 로 다시 연다.

### 4-4. 최소 지목 (`RoundBreakPanel` 안, 2장 5)

한지호 UNITY-71 이 오기 전까지 쓰는 최소 화면이다. 별도 스크립트로 나눌지는 S2 재량(나누면 `AccusePanel.cs`).

| 인스펙터 필드 | 용도 |
|---|---|
| `accusePanel` (GameObject) | 지목 화면. 쉬는 시간 화면 위에 겹쳐 연다 |
| `accuseSuspectButtons` (Button[5]) | 용의자 5명. `suspectIds` 와 같은 순서 |
| `accuseConfirmText` (TMP) + `accuseConfirmButton` + `accuseCancelButton` | "<이름>을(를) 진범으로 지목합니까? 되돌릴 수 없습니다." |
| `accuseResultText` (TMP) | 결과 문구 |
| `useExternalAccuseUI` (bool, 기본 false) + `onAccuseRequested` (UnityEvent) | 한지호 UI 로 바꿔 끼울 때 켠다 |

1. 용의자 버튼 → 확인 문구 → 확인 → `POST /api/accuse {suspect_id}`. 요청 중에는 버튼을 잠근다(두 번 보내지 않게)
2. 200: 결과 문구 **"체포 성공"** / **"오인 체포"** 를 2초 보인 뒤 `GameFlowManager.RequestEnding(isKiller)`. `GameFlowManager` 가 없으면 문구만 남긴다
3. 409 `ALREADY_ACCUSED`: 응답 `extra` 의 `isKiller` 로 2 와 같이 처리(이미 지목한 판을 다시 열었을 때)
4. 409 `ROUND_NOT_FINISHED`: "1라운드를 마친 뒤 지목할 수 있습니다." (버튼이 숨겨져 있으므로 보통 오지 않는다)
5. 통신 실패: "서버에 연결하지 못했습니다. 다시 시도하세요." 잠금 해제
6. **정답 여부는 응답을 받기 전에 클라이언트가 알지 못한다.** 진범 ID 를 클라이언트에 두지 않는다

`Ending` 구역은 아직 씬에 없다(엔딩 영상 채연주). 없으면 `RequestZone` 이 경고만 하고 결과 문구가 남는다 — 이번 범위에서는 그걸로 충분하다.

### 4-5. 심문석 흐름 — 잠금·돌려보내기·일어나기 (`Inter_Manager.cs`·`Inter_UI.cs`·`ChatManager.cs`, 2장 7·8)

지금 흐름은 "앉기 → 선택 UI → 용의자 입장 → 심문 → 닫기 = 용의자 퇴장 + 플레이어 기립" 한 덩어리다(`Inter_Manager.EndInterrogationRoutine`). 이것을 **둘로 나눈다**:

| 동작 | 하는 일 | 불리는 곳 |
|---|---|---|
| `DismissSuspect()` (신규) | 심문 UI 숨김 → 앉은 용의자 퇴장(`SuspectEntrance.TriggerLeaveChair`, 지금 종료 루틴의 2-2 를 떼어 쓴다) → 퇴장 끝나면 **플레이어는 앉은 채** "좌석 대기" 상태로 | 8회 소진 자동, 심문창 닫기 버튼 |
| `StandUp()` = 기존 `EndInterrogation()` | 선택 UI 숨김 → (남은 용의자 있으면 퇴장) → 플레이어 기립 → 조작 복구 → 트리거 재활성 | 새 "일어나기" 버튼만 |

**좌석 대기 상태**(플레이어 착석, 용의자 없음):
- `phase == interrogating` → **기존 용의자 선택 UI(`suspectSelectUI`)를 다시 연다** + **"일어나기" 버튼**(`standUpButton`, 신규 인스펙터 필드, GameObject)을 보인다. 용의자를 고르면 지금처럼 입장 → 착석 → 심문 UI. "일어나기" 버튼은 선택 UI 가 보일 때만 보인다
- `phase == break`·`final` → 선택 UI 대신 **쉬는 시간 화면(4-3)을 앉은 자리에서 연다.** "일어나기" 버튼은 보인다. 쉬는 시간 화면에서 "2라운드 시작"에 성공하면 화면을 닫고 선택 UI 를 연다

**잠금(R10)과 버튼:**
1. 용의자가 앉아 있고 그 용의자가 잠긴 용의자이며 `questions_left > 0` 이면 **심문창 닫기 버튼(= 돌려보내기)을 막는다.** 누르면 채팅창에 시스템 문구 한 줄 **"아직 질문이 N개 남았습니다. 심문을 끝까지 마쳐야 합니다."**(연속으로 쌓이지 않게). 판단은 `RoundState`(서버 값)
2. 잠기지 않은 용의자(앉히기만 하고 아직 안 물음, 또는 이번 라운드 질문 0 인 용의자를 부른 경우)는 닫기로 **돌려보낼 수 있다** — 잘못 부른 용의자를 되돌리는 길
3. **8회째 답을 받으면 자동으로 돌려보낸다:** 답을 표시하고 채팅창에 **"심문을 마쳤습니다. 용의자를 돌려보냅니다."**, 입력 잠금 → ⚠ 확인 필요(제안 **4초**, 인스펙터 `autoDismissDelay`) 뒤 `DismissSuspect()`. 그 사이 닫기 버튼을 누르면 바로 돌려보낸다(마지막 답을 다 읽은 플레이어용). 라운드가 이 답으로 끝났으면 문구 뒤에 4-2 의 break/final 문구를 잇고, 퇴장 뒤 좌석 대기에서 쉬는 시간 화면이 열린다
4. 심문 UI 의 닫기 버튼 표시 문구는 "돌려보내기" 가 맞다(글자는 통합이 바꾼다. 버튼 연결은 `Inter_UI.OnClickClose` → 이제 `DismissSuspect` 쪽으로)
5. **탈출구:** 서버와 통신이 안 되는 상태(마지막 요청이 통신 실패, 또는 `RoundState` 가 한 번도 조회되지 않음)면 1 의 막기를 하지 않는다 — 시연 중 서버 장애로 갇히지 않게. 서버 잠금은 남으므로 다른 용의자를 부르면 5 의 409 로 안내된다
6. `BeginSession` 이 409 `SUSPECT_LOCKED` 를 받으면 입력을 잠그고 **"<잠긴 용의자 이름>의 심문을 먼저 마쳐야 합니다."** 이 용의자는 잠긴 사람이 아니므로 돌려보낼 수 있다
7. 상시 표시(`hudText`): 잠금 중 `1라운드 · <이름> 심문 중 · 남은 질문 5`, 좌석 대기 중 `1라운드 · 남은 질문 32 · 다음 용의자를 고르세요`
8. `OnInterrogationEnded` 는 **일어났을 때만** 발행한다(지금 뜻 유지). 돌려보내기용 이벤트가 필요하면 `OnSuspectDismissed` 를 새로 둔다
9. `SuspectEntrance` 가 퇴장 뒤 다시 입장할 수 있는지(같은 용의자 재호출, 다른 용의자 연속 호출) 확인하고, 안 되면 `Assets/Jeong` 안에서 고친다. 선택 UI 버튼이 어떤 `SuspectEntrance` 를 부르는지는 씬 연결이라 S2 는 코드 경로만 확인하고 보고서에 적는다

### 4-6. `SuspectSelectRoundGate.cs` (신규) — 선택 창 회색 처리 (2장 9)

**한지호의 `SuspectManager.cs` 는 고치지 않는다**(담당 밖, 편집도 막혀 있다). 선택 창 오브젝트에 이 컴포넌트를 통합이 붙인다.

조사한 사실(2026-09-18, `Assets/Jiho/Scripts/SuspectManager.cs`):
- `OnEnable` 마다 `GET /api/suspects`(`ORDER BY suspect_id`) → 응답 i 번째 용의자를 `prePlacedSlots[i]`(public) 에 채운다. 슬롯 안 버튼은 `interrogate_Button`, 이름 `Name_Text(TMP)`, 횟수 `Seate_Text(TMP)`
- 버튼의 `interactable`·슬롯의 투명도는 건드리지 않는다 → 이 컴포넌트가 바꾼 값을 덮어쓰지 않는다
- 버튼 클릭 때 `POST /api/suspects/interrogate`(= start 별칭)를 부른다 — 라운드제 뒤 start 는 아무것도 소비하지 않으므로 무해하다

동작:
1. 인스펙터: `suspectManager`(SuspectManager, 비면 같은 오브젝트·부모에서 찾기), `dimAlpha`(기본 0.35), `doneLabelName`(선택, 슬롯 안에 통합이 만든 "심문 완료" 오브젝트 이름 — 있으면 켜고 끈다)
2. `OnEnable`(선택 창이 열릴 때마다): `RoundState.Refresh()` 와 **`GET /api/suspects` 를 직접 한 번**(슬롯 i ↔ suspect_id 매핑을 `SuspectManager` 와 같은 출처·같은 순서로 얻는다). 둘 다 오면 적용
3. 적용: 슬롯 i 의 용의자가 `phase == interrogating` 에서 `questions_left == 0` 이면 → 슬롯에 `CanvasGroup`(없으면 추가) `alpha = dimAlpha`, `interrogate_Button.interactable = false`, 완료 표시 켬. 아니면 원래대로(alpha 1, interactable true, 표시 끔). 2라운드가 시작되면 전부 원래대로 돌아간다
4. `RoundState.OnChanged` 에도 다시 적용(창이 열려 있는 동안 상태가 바뀐 경우)
5. 실패(서버 무응답) 시 아무것도 가리지 않는다. 이 경우에도 다 쓴 용의자를 부르면 start 가 `questions_left 0` 을 주고 4-2 문구가 나와 돌려보낼 수 있다(2차 방어)
6. **매핑 가정은 "슬롯 순서 = `/api/suspects` 순서"** 다(`SuspectManager` 의 현재 동작). 한지호가 이 순서를 바꾸면 틀어진다 → 8장 요청에 적는다. 한지호가 선택 창을 직접 회색 처리하게 되면 이 컴포넌트를 떼면 된다

## 5. 경계 — 하지 않는 것

- 지목 UI 의 디자인·연출(UNITY-71, 한지호). 이 명세는 기능만 되는 최소 화면(4-4)과 바꿔 끼울 연결점을 둔다
- 엔딩 영상 재생(채연주)
- 쉬는 시간의 추가 연출(음악·컷신), 라운드 사이 새 단서 공개
- 라운드 수·질문 수 변경(상수만 바꾸면 되게 해 둔다)
- 한지호 선택 UI 의 "질문 0 인 용의자 흐리게"(8장 요청)
- 증거 연관도·압박 수치(그대로)

## 6. S2 산출물

- 코드: `Server/index.js`, `Server/lib/state.js`, `Server/lib/tension.js`, `Server/test/*`, `Assets/Jeong/Scripts/ChatManager.cs`, `Inter_Manager.cs`, `Inter_UI.cs`(필요하면), 신규 `RoundState.cs`·`RoundBreakPanel.cs`·`SuspectSelectRoundGate.cs`(4-4 를 나누면 `AccusePanel.cs`)(+ `.meta` 는 유니티가 만든다 — 배치모드 컴파일로 생성·확인)
- 보고서 `Docs/Reviews/2026-09-18_S2_InterrogationRounds.md`: 테스트 수 전/후, 배치모드 컴파일 결과(`error CS` 0), **통합이 만들 UI 목록**(오브젝트 이름·부모·연결할 필드), 옛 상태 파일 처리 결과
- 작업 보드: 착수 `start UNITY-221 --role S2`, 끝 `set UNITY-221 IMPLEMENTED --role S2`

## 7. 통합 메모 (통합 지시서에 옮길 것)

1. 서버 먼저: 머지 → EC2 배포(`206_server.md` 6장 절차) → **5명 `POST /api/reset-tension`** 으로 새 상태 → `GET /api/round` 가 `round 1 · interrogating`
2. 씬(Main_Scene, 심문실 구역): `RoundState` 오브젝트(상시), `RoundBreakPanel` UI(Canvas 아래, 처음 꺼짐). `GameFlowManager` roots 규칙상 **상시 UI 에 넣지 않는다** — 심문실 구역에 둔다
3. 최소 지목 화면(4-4)을 쉬는 시간 화면 아래에 만든다. `useExternalAccuseUI` 는 끈다
4. 용의자 선택 창(`SuspectManager` 가 붙은 오브젝트)에 `SuspectSelectRoundGate` 를 붙인다. 슬롯마다 "심문 완료" 글자 오브젝트를 둘지는 선택(`doneLabelName`). **`Assets/Jiho` 프리팹 원본은 고치지 않고 씬 인스턴스에만** 붙인다
4-1. "일어나기" 버튼(`standUpButton`)을 선택 UI 옆에 만들고 `Inter_Manager.StandUp` 에 연결. 심문 UI 닫기 버튼 글자를 "돌려보내기" 로
5. Play 확인: 앉기 → 선택 → 1회 질문 → 돌려보내기 막힘 문구 → 8회 → 자동 퇴장 → 앉은 채 선택 UI → 다른 용의자 → … 다섯 명 전부 소진(**로컬 서버를 `QUESTIONS_PER_ROUND=1` 로 띄워** 5회로 줄인다. EC2 는 건드리지 않는다) → 마지막 퇴장 뒤 앉은 자리에서 쉬는 시간 화면 → 기록 탭 → 2라운드 시작 → 선택 UI → (지목은 쉬는 시간 화면에서) → 결과 문구. "일어나기" 로 서서 L 키로 기록 열기도 확인

## 8. 팀원 요청 (사용자가 전달)

- **한지호:** ① 지목 UI(UNITY-71): 최소 지목 화면(4-4)이 먼저 들어간다. 한지호 UI 는 그걸 대체한다 — 쉬는 시간 화면의 `useExternalAccuseUI` 를 켜고 `onAccuseRequested` 에 연결, `GET /api/round` 의 `can_accuse` 로 버튼을 열고, `POST /api/accuse` 결과로 `GameFlowManager.RequestEnding(isKiller)` 를 부른다(409 `ROUND_NOT_FINISHED`·`ALREADY_ACCUSED` 처리). ② 용의자 선택 창 회색 처리는 우리 쪽 `SuspectSelectRoundGate`(4-6)가 덧붙여 한다. **슬롯 순서를 `/api/suspects` 응답 순서와 다르게 바꾸지 말 것**(바꾸면 알려 달라). 직접 처리하고 싶으면 `GET /api/round` 의 `suspects[].questions_left == 0` 을 쓰고 알려 주면 이쪽 컴포넌트를 뗀다. `locked_suspect_id` 가 있으면 그 용의자만 고를 수 있게(선택 — 없어도 서버가 409 로 막는다). ③ "N번 심문" 은 이제 "심문한 라운드 수" 다(값 출처 `chat_count` 그대로)
- **채연주:** 쉬는 시간 BGM 이 있으면 좋다(선택, 범위 밖)
