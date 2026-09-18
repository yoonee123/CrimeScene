# S3 검증: 심문 라운드제 — PR #221 (UNITY-221)

- 세션: `[S3 검증]`, 2026-09-18. 대상 PR #221 `feat/interrogation-rounds`, head `b28910b` (detached 로 받아 검증)
- 입력: 명세 `Docs/Specs/Interrogation_Rounds.md`(origin/main `ee502dd`), S2 보고서 `Docs/Reviews/2026-09-18_S2_InterrogationRounds.md`(PR 브랜치 안)
- 작업 보드: 검증 시작 시 UNITY-221 = **IMPLEMENTED**(S2, 2026-09-18T15:56) 확인
- 파일·줄 번호는 모두 `b28910b` 기준이다

## 판정: **조건부 통과**

서버 R1~R10·API·테스트는 명세대로이고 경합도 막혀 있다. 클라이언트 4-1~4-6 핵심 흐름도 명세대로이며, ESC 를 포함해 정상 운영 중 잠금을 우회하는 경로는 찾지 못했다.

**조건 — F1 수정.** 응답을 기다리는 중 돌려보내기 보류가 탈출구 검사보다 먼저 있다. 채팅 요청에는 타임아웃이 없다. 그래서 서버가 응답 없이 멈추면 심문석에서 나갈 길이 없다. 명세 4-5 5 의 탈출구가 막으려던 "시연 중 서버 장애로 갇힘" 이 바로 이 상황이다.

결함 수: **Medium 1 · Low 8** (F1~F9). 서버 쪽 결함은 모두 Low 이고, 둘(F8·F9)은 명세 밖이거나 기존 동작이다.

작업 상태는 VERIFIED 로 올리지 않았다(조건부이므로). 채택 판단은 브레인이 한다.

---

## 1. 재현 결과

| 항목 | 결과 |
|---|---|
| `cd Server && npm ci && npm test` | **94 / 94 통과**, 실패 0 (S2 보고와 같다) |
| 배치모드 컴파일 `Unity.exe -batchmode -quit -nographics -projectPath <워크트리>` (2022.3.62f3) | 종료 코드 0. 로그에 `error CS` **0**, `warning CS` 0. 전체 임포트 뒤 `Assembly-CSharp.dll` 컴파일 |
| 임포트 부산물 | `.vscode/settings.json`·`ProjectSettings/ShaderGraphSettings.asset` 이 바뀜(S2 보고와 같음). 되돌렸다 |
| 변경 범위 `git diff --stat origin/main...b28910b` | 17개 파일. `Assets/Jeong/Scripts/`(6개 + `.meta` 3개), `Server/`(7개), `Docs/Reviews/`(1개). 팀원 폴더·`Assets/Main`·씬·프리팹·`Packages`·`ProjectSettings` 변경 **없음** |

## 2. 서버 명세 대조 (R1~R10, 3-4, 3-5)

| 항목 | 판정 | 근거 |
|---|---|---|
| R1 phase·질문 검사 | 맞음 | `assertCanAsk`. Gemini 호출 전과 쓰기 큐 안에서 두 번 검사한다. `extra` 에 `round`·`phase` 가 있다 |
| R2 질문 차감·0 이면 비활성 | 맞음 | `index.js` chat `updateGame` |
| R3 라운드 종료 판정 | 맞음 | 같은 `updateGame` 안에서 한 번에 판정하고 저장한다. round≥ROUNDS 이면 final |
| R4 `/api/round/next` | 맞음 | 쓰기 큐 안에서 phase·round 를 다시 검사한다. 충전, `session_start_tension = tension`, 잠금 해제 |
| R5·R6 긴장도 하한·이어짐 | 맞음 | `applyTurn` 은 바뀌지 않았다. 기록·`used_item_ids` 는 유지된다 |
| R7 지목 가능 조건 | 맞음 | `canAccuse`. `remaining` 에는 질문이 남은 용의자만 들어간다. `ALREADY_ACCUSED` 가 먼저 검사된다 |
| R8 `sessions_used` | 맞음 | 이번 round 기록 줄이 없을 때만 +1 하고 `syncChatCount` 를 부른다 |
| R9 초기화 | 맞음 | 루트를 1·interrogating·잠금 null 로 돌린다 |
| R10 잠금 | 맞음 | 첫 질문에서 잠그고 0 이 되면 푼다. 다른 용의자는 chat·start·별칭 모두 409 `SUSPECT_LOCKED`. 증거 거절은 잠그지 않는다 |
| 3-2 환경변수 | 맞음 | `resolveQuestionsPerRound`(1~8 정수만). `main()` 은 `load()` 전에 주입한다 |
| `GET /api/round` | 맞음 | `accusation` 은 `{done, suspect_id}` 만 있고 **`isKiller` 없음**. `questions_per_round` 는 명세 밖 추가 필드다(해는 없다) |
| `GET /api/interrogation/history/:id` | 맞음 | 한 줄의 키는 `round, role, text, item_id` 넷뿐이다. **긴장도·누설·감정은 내보내지 않는다** |

### 2-1. 테스트가 규칙을 실제로 검사하는가 — 변이 표본 10건

`Server/` 를 세션 스크래치에 복사하고 `index.js` 의 규칙 한 줄씩을 되돌려 `npm test` 를 돌렸다(워크트리는 건드리지 않았다).

| # | 되돌린 규칙 | 결과 |
|---|---|---|
| M2 | `/api/round/next` 의 phase·round 재검사 | **잡힘** (3건 실패: 라운드 5·6·11) |
| M3 | 기록 API 에 `emotion` 추가 | **잡힘** (라운드 9) |
| M4 | 라운드 첫 질문 판정 → 항상 true | **잡힘** (라운드 8, api chat) |
| M5 | `canAccuse` → 항상 true | **잡힘** (3건) |
| M7 | 질문 0 에서 잠금 해제 | **잡힘** (7건) |
| M8 | `GET /api/round` 에 `isKiller` 추가 | **잡힘** (라운드 3) |
| M10 | start 의 잠금 검사 | **잡힘** (라운드 13·16) |
| M9 | chat 의 Gemini 호출 전 잠금 검사 | 안 잡힘 — 큐 안 재검사가 같은 결과를 내므로 이것은 정상 |
| M1 | chat 의 쓰기 큐 **안** 잠금 재검사 | **안 잡힘** → F8 |
| M6 | chat 의 쓰기 큐 **안** 질문 재검사 | **안 잡힘** → F8 |

M1·M6 은 테스트 공백이지, 코드 결함은 아니다. 직접 짠 경합 테스트(스크래치, 커밋하지 않음)로 코드가 맞게 동작함을 확인했다.

| 경합 | 결과 |
|---|---|
| 잠금 없는 상태에서 A·B 첫 질문을 동시에(Gemini 30ms/60ms 지연) | A 200 · B 409 `SUSPECT_LOCKED`. B 의 질문 수·기록은 바뀌지 않음 |
| 같은 용의자에게 마지막 질문 둘을 동시에 | 200 하나, 409 하나. 기록 2줄(한 턴만 반영) |
| `/api/round/next` 를 동시에 두 번 (기존 테스트 라운드 11) | 200 하나, 409 하나. round 2 |
| 마지막 두 용의자의 마지막 질문을 동시에 (라운드 11) | break 로 한 번만 전환된다 |

## 3. 클라이언트 명세 대조 (4-1~4-6)

코드를 읽어서 확인했다. 워크트리에는 에디터가 없어 Play Mode 는 확인하지 않았다(통합 몫).

| 항목 | 판정 |
|---|---|
| 4-1 `RoundState` | 맞음. 싱글턴·URL 기본값이 `EvidenceState`·`ChatManager` 와 같다. 첫 조회에서는 `OnPhaseChanged` 를 내지 않는다(의도) |
| 4-2 `ChatManager` | 맞음. phase 별 문구 셋이 명세 원문과 같다. `NO_SESSIONS_LEFT` 는 삭제됐고, 플레이어에게 "세션" 문구가 보이지 않는다. 채팅·시작의 `SUSPECT_LOCKED` 를 처리한다 |
| 4-3 `RoundBreakPanel` | 맞음(F2·F4 제외). 자동 열림은 앉은 용의자가 퇴장한 뒤, 서 있으면 즉시. L 키는 착석·입장·퇴장 중과 수첩·타이핑 중에 무시된다. `UIFocus` 는 `Close`·`OnDisable`·`OnDestroy`·`StandUp` 모두에서 해제된다. 기록 화면에 수치가 나오지 않는다. HUD 문구가 명세와 같다 |
| 4-4 최소 지목 | 맞음. 요청 중 버튼을 잠근다. 200·409 `ALREADY_ACCUSED` 에서 `isKiller` 를 쓴다. 두 에러 문구가 맞고, 진범 ID 는 클라이언트에 없다 |
| 4-5 돌려보내기·일어나기 | 맞음(F1·F3·F5·F7 제외). `DismissSuspect`·`StandUp` 이 나뉘었다. 좌석 대기에서 interrogating 이면 선택 UI, break·final 이면 쉬는 시간 화면을 연다. `OnInterrogationEnded` 는 일어날 때만, `OnSuspectDismissed` 는 따로 낸다. 자동 돌려보내기는 4초이고 그 사이 닫기를 누르면 즉시 돌려보낸다. 두 번 돌려보내는 일은 없다(`isDismissing`·`StopAutoDismiss`) |
| 4-6 `SuspectSelectRoundGate` | 맞음(F6 제외). `SuspectManager.cs` 는 `/api/suspects` 응답 i 번째를 필터·정렬 없이 `prePlacedSlots[i]` 에 넣는다 → 게이트 매핑과 같다. `SuspectManager` 는 `interactable`·`CanvasGroup` 을 건드리지 않는다(덮어쓰기 없음). 구독은 `OnDisable` 에서 해제한다. 실패하면 아무것도 가리지 않는다 |

## 4. 결함

### F1 [Medium] 응답이 오지 않으면 심문석에서 나갈 길이 없다 — **통합 전 수정 조건**

- 위치: `Assets/Jeong/Scripts/Inter_Manager.cs:362`(`RequestDismiss` 의 `IsProcessing` 보류가 탈출구 판단 `IsDismissBlocked` 보다 먼저), `Assets/Jeong/Scripts/ChatManager.cs:476-497`(채팅 `UnityWebRequest` 에 `timeout` 없음. 시작·상태 요청 `:715`·`:992` 는 10초)
- 원인 1: 채팅 요청에 타임아웃이 없는 것은 origin/main 부터였다. 예전에는 닫기·ESC 가 `EndInterrogation` 을 바로 불렀으므로 응답을 기다리는 중에도 일어날 수 있었다
- 원인 2: 이번 PR 에서 두 가지가 바뀌었다. (a) 응답 대기 중 닫기 보류(보고서 10장 2), (b) ESC 가 돌려보내기 요청으로 바뀜. 게다가 "일어나기" 버튼은 좌석 대기에서만 보인다
- 결과: 대기가 길어지면 나갈 길이 전혀 없다. 서버 Gemini 호출에도 타임아웃이 없다
- 재현(코드 경로): 질문 전송 → 서버나 Gemini 가 응답하지 않거나 연결이 반쯤 끊김 → 닫기·ESC 를 눌러도 "답을 기다리는 중입니다." 만 나온다. 요청이 끝나기 전까지 탈출구(4-5 5)는 판단 기회조차 없다
- 권고(구현은 S2): 채팅 요청에 타임아웃(예: 30~60초)을 둔다. 타임아웃은 통신 실패로 처리해 `LastRequestFailed` → 탈출구가 동작하게 한다. 또는 보류가 N초를 넘으면 보류를 풀고 탈출구 판단으로 넘긴다

### F2 [Low] "2라운드 시작" 요청 중에 창을 닫으면 선택 UI 가 다시 열리지 않는다

- 위치: `RoundBreakPanel.cs:524-545`·`276-286`, `Inter_Manager.cs:490-499`
- 재현: 쉬는 시간 좌석 대기 → "2라운드 시작" → 응답 전에 닫기나 L → `NotifyBreakPanelClosed` 시점의 phase 가 아직 Break 라 아무것도 하지 않는다. 성공 콜백의 `Close()` 는 이미 닫힌 창이라 곧바로 반환된다 → 화면에 "일어나기" 버튼만 남는다. L 로 다시 열었다 닫으면 복구된다
- 권고: 요청 중에는 닫기를 막는다. 또는 `Inter_Manager` 가 `OnPhaseChanged(Interrogating)` 를 받았을 때 좌석 대기이면 선택 UI 를 연다

### F3 [Low] 탈출구 플래그 `RoundState.LastRequestFailed` 가 낡은 채로 남는다

- 위치: `RoundState.cs:254`, `192-204`
- 이 플래그는 조회가 성공해야만 풀리고, `ApplyChatResponse` 는 풀지 않는다
- 재현: 착석 때의 `Refresh` 가 일시 실패 → 뒤이은 채팅은 정상 → 잠긴 용의자를 클라이언트가 막지 않고 돌려보낸다
- 영향: 서버 R10 이 다음 용의자를 409 로 막으므로 규칙은 깨지지 않는다. 안내만 어긋난다
- 참고: `ChatManager.LastRequestFailed` 는 HTTP 500(Gemini 오류)에서도 true 가 된다. 명세의 "통신 실패" 보다 넓지만 갇히지 않는 쪽이라 괜찮다

### F4 [Low] 선 채로 기록 창을 연 상태에서 E 로 앉으면 선택 UI 와 겹친다

- 위치: `Inter_Manager.cs:459-476`(`EnterSeatWaiting`). `Inter_Trigger.cs:53-67` 은 `UIFocus` 를 보지 않는다(Jeong 폴더라 수정 가능)
- 재현: 1라운드 중 선 채로 L → 트리거 안에서 E → 착석 뒤 선택 UI 가 열리고 기록 창도 열린 채 남는다
- 권고: `roundBreakPanel.IsOpen` 이면 선택 UI 를 열지 않는다. 또는 트리거가 UI 가 열려 있을 때 E 를 무시한다

### F5 [Low] ESC 가 수첩·입력창 상태를 직접 보지 않는다

- 위치: `Inter_Manager.cs:201-219`
- 수첩은 `escapeBlockingPanels` 연결에만 기댄다. 통합 때 이 연결이 빠지면, 심문 중 Tab 으로 수첩을 연 채 ESC 를 누를 때 뒤의 (잠기지 않은) 용의자가 돌려보내진다. 입력 중 ESC 도 같다
- 잠금 규칙은 지켜지므로 우회 경로는 아니다
- 권고: `NotebookToggle.IsOpen`·입력창 포커스 가드를 둔다. 적어도 통합 지시서에 `escapeBlockingPanels` 연결 확인을 넣는다

### F6 [Low] 선택 창이 열린 직후 잠깐 동안 다 쓴 용의자를 누를 수 있다

- 위치: `SuspectSelectRoundGate.cs:59-60`
- `OnEnable` 의 `RestoreAll()` 이 서버 응답이 올 때까지 모두 누를 수 있게 둔다. 2차 방어(질문 0 문구 → 돌려보내기)는 있다
- 권고: 이전에 적용한 값을 유지하고 응답이 오면 다시 적용한다

### F7 [Low] 공개 `EndInterrogation()` 에 잠금 가드가 없다

- 위치: `Inter_Manager.cs:254`
- 지금은 닫기 버튼이 `Inter_UI.OnClickClose` 에 연결돼 있어 문제가 없다
- 씬에서 누군가 버튼을 이 메서드에 직접 연결하면 잠금을 우회한다. S2 보고서 7장 10 도 "직접 연결돼 있다면 바꾼다" 고 적었다 → 통합이 확인할 항목
- 권고: 좌석 대기가 아닐 때는 무시하는 가드를 둔다

### F8 [Low, 테스트 공백] 쓰기 큐 안 재검사(R1·R10)를 검사하는 테스트가 없다

- 위치: `Server/index.js` chat `updateGame` 안의 `assertCanAsk(g, s)`·`assertNotLocked(g, id, draft.suspects)`
- 현상: 둘 중 하나를 지워도 94건이 모두 통과한다(변이 M1·M6). 코드는 맞게 동작한다(2-1 경합 테스트)
- S2 보고서 2장이 내세운 "LLM 대기 중 경합" 보장이 회귀 테스트로 고정돼 있지 않다
- 권고: 2-1 의 경합 두 건(A·B 첫 질문 동시, 같은 용의자 마지막 질문 둘 동시)을 `rounds.test.js` 에 넣는다

### F9 [Low, 기존 동작·참고] 같은 용의자 동시 질문 시 긴장도가 한 번만 반영된다

- 위치: `Server/index.js` chat. `turn.next` 를 Gemini 호출 전 스냅샷으로 계산하고 큐 안에서 그대로 대입한다
- 재현: 질문이 충분히 남은 같은 용의자에게 질문 둘을 동시에 보냄 → 둘 다 200. 질문은 2 줄고 기록은 4줄인데, 긴장도는 25 → 30(+5 한 번분, 기대 35)
- origin/main 의 `store.update` 도 같은 구조였으므로 **이번 PR 이 만든 것이 아니다**. 클라이언트는 `IsProcessing` 으로 요청을 직렬화하므로 실제 플레이에서는 생기지 않는다. 범위 밖, 참고

### 참고 (결함 아님)

- 지목(쉬는 시간) 뒤에도 `/api/round/next` 가 200 이다. 명세가 금지하지 않고 지목 뒤에는 엔딩으로 가므로 해는 없다
- `normalizeRoot` 는 round·phase 조합을 검사하지 않는다. 손상된 파일의 `round 2 · break` 에서 round/next 를 부르면 round 3 이 된다. 정상 경로로는 생기지 않는다
- 코루틴이 죽어 플래그가 고정될 수 있다(추정): 요청 중에 오브젝트가 꺼지면 `accuseInFlight`·`isDismissing`·`refreshRoutine` 이 true 로 남는다. 요청 중 구역 전환이 있어야 하므로 가능성은 낮다
- 앉은 채 지목해 `RequestEnding` 이 불리면 `Inter_Manager` 의 착석 상태가 그대로 남는다. 다시 하기(UNITY-207)에서 확인할 항목이다
- `ShowSystemNotice` 는 안내 영역(`noticeText`)이 없으면 용의자 말풍선 프리팹을 쓴다(`ChatManager.cs:853`). 통합은 안내 영역 연결을 확인한다

## 5. 명세 밖 동작 두 가지 (S2 보고서 10장 2·3)에 대한 의견

1. **응답 대기 중 돌려보내기 보류 — 채택 권고, 단 F1 과 함께.** 이미 보낸 질문은 서버에서 잠금을 건다. 보류하지 않으면 클라이언트는 용의자를 돌려보냈는데 서버는 그 용의자로 잠겨, 다음 용의자가 곧바로 409 를 받는다. 보류 자체는 맞다. 다만 타임아웃이 없으면 F1 처럼 갇힌다
2. **ESC = 돌려보내기 요청 — 채택 권고.** 예전 ESC(= `EndInterrogation`)는 잠금 검사가 없어 그대로 두면 잠금 우회로가 된다. 대신 키보드로 일어나는 방법은 없어진다. 이는 명세 2장 8("일어나기는 버튼으로") 과 맞다. F5 의 가드를 함께 넣으면 좋다

## 6. 통합 확인 항목 (통합 지시서에 옮길 것)

- 심문 UI 닫기 버튼의 OnClick 이 `Inter_UI.OnClickClose` 인지 확인한다(`EndInterrogation` 에 직접 연결돼 있지 않은지, F7)
- `Inter_Manager.escapeBlockingPanels` 에 수첩 패널이 들어 있는지 확인한다(F5)
- `ChatManager.noticeText`(안내 영역)가 연결돼 있는지 확인한다
- 선택 창 `suspectEntrances` 순서가 `/api/suspects`(`ORDER BY suspect_id`) 순서와 맞는지 확인한다(S2 보고서 9장)
- Play: 쉬는 시간 좌석 대기에서 "2라운드 시작" 을 누른 뒤 곧바로 닫기 → 선택 UI 가 열리는지(F2)

## 7. 문서 영향

없음(검증 보고). 문서 영향은 S2 보고서 11장과 같다.
