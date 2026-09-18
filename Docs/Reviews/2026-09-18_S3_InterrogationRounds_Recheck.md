# S3 재검증: 심문 라운드제 — PR #221 (UNITY-221)

- 세션: `[S3 검증]`, 2026-09-18. 대상 PR #221 `feat/interrogation-rounds`, head `b2bd2e6`. 앞 검증 head `b28910b` 위에 수정 커밋 1개가 있다. 검증은 detached 로 받아 했다
- 입력: 앞 S3 보고서 `Docs/Reviews/2026-09-18_S3_InterrogationRounds.md`, S2 보고서 12장(PR 브랜치 안), 명세 `Docs/Specs/Interrogation_Rounds.md`
- 브레인 채택: 응답 대기 중 돌려보내기 보류와 ESC = 돌려보내기 요청은 채택됐다. F9 는 범위 밖이다
- 파일·줄 번호는 모두 `b2bd2e6` 기준이다

## 판정: **통과**

F1~F8 이 모두 고쳐졌다. F1 조건(응답이 없으면 갇힘)이 풀렸다. 요청 4번의 회귀 세 가지(F5 입력창 포커스, F7 가드와 정상 종료 경로, F2 구독의 화면 겹침)에서는 규칙을 깨는 문제를 찾지 못했다.

새 결함: **Low 1**(N1, 사용성). 그 밖에 참고 1건이 있다. 통합을 막을 사항은 아니다.

작업 상태: UNITY-221 을 **VERIFIED** 로 올렸다.

---

## 1. 재현 결과

| 항목 | 결과 |
|---|---|
| 수정 범위 `git diff --stat b28910b b2bd2e6` | 8개 파일, +219 −21. `Assets/Jeong/Scripts/` 6개, `Server/test/rounds.test.js`, `Docs/Reviews/` S2 보고서. **`Server/index.js` 는 바뀌지 않았다**(서버 코드 변경 없음) |
| PR 전체 범위 `git diff --stat origin/main...b2bd2e6` | 18개 파일. `Assets/Jeong/Scripts/`, `Server/`, `Docs/Reviews/` 뿐이다. 팀원 폴더·`Assets/Main`·씬·프리팹·`Packages`·`ProjectSettings` 변경 없음 |
| `cd Server && npm ci && npm test` | **96 / 96 통과**, 실패 0 |
| `rounds.test.js` 5회 반복 | 5회 모두 18 / 18. 경합 테스트가 흔들리지 않는다 |
| 배치모드 컴파일 (2022.3.62f3, 워크트리) | 종료 코드 0. `error CS` **0**, `warning CS` 0. `Assembly-CSharp.dll` 이 생성됐다 |
| 임포트 부산물 | `.vscode/settings.json` 이 바뀌어 되돌렸다. 작업 트리는 깨끗하다 |

## 2. 결함별 확인 (F1~F8)

| 결함 | 판정 | 확인 내용 |
|---|---|---|
| **F1** 응답 없으면 갇힘 | **고쳐짐** | 아래 2-1 |
| F2 "2라운드 시작" 중 닫기 | 고쳐짐 | 요청 중에는 닫기 버튼(`OnClickClose` 가드 + `interactable=false`, `RoundBreakPanel.cs:288-293`·`:537`)과 L(`:202`)을 막는다. 콜백에서 되살린다(`:543`). 내부 `Close()` 는 막지 않으므로 요청 중에 "일어나기" 를 눌러도 정상으로 닫힌다. 2차 방어 `HandleRoundPhaseChanged`(`Inter_Manager.cs:195-203`)도 있다 |
| F3 낡은 `LastRequestFailed` | 고쳐짐 | `RoundState.ApplyChatResponse` 첫 줄에서 푼다(`RoundState.cs:176`). 여섯 인자 오버로드도 이 메서드를 거친다 |
| F4 기록 창 위로 착석 | 고쳐짐 | `Inter_Trigger.cs:68` 은 `UIFocus.IsAnyOpen` 이면 E 를 무시한다. 기록 화면은 열릴 때 `UIFocus.Acquire` 를 한다(`RoundBreakPanel.cs:264`). `EnterSeatWaiting` 에도 2차 가드가 있다(`Inter_Manager.cs:546-550`) |
| F5 ESC 가 수첩·입력창을 안 봄 | 고쳐짐 | `CanDismissByInput` 이 `NotebookToggle.IsOpen` 과 입력창 포커스를 직접 본다(`Inter_Manager.cs:264-267`). 직전 프레임 값(`LateUpdate`, `:173-176`)도 보므로, TMP 가 같은 프레임에 ESC 로 포커스를 먼저 풀어도 놓치지 않는다. 부작용은 N1 에 적었다 |
| F6 선택 창 열린 직후 공백 | 고쳐짐 | `OnEnable` 이 지우지 않고 곧바로 `Apply()` 를 한다(`SuspectSelectRoundGate.cs:59-66`). 데이터가 없으면 마지막 값을 유지한다. 2라운드에서 캐시가 낡지 않는지도 확인했다: `RequestNextRound` → `ApplyRoundResponse` 가 `questionsLeftById` 를 서버 값으로 새로 채운다(`RoundState.cs:340-347`). 그래서 다시 열었을 때 1라운드의 0 이 남지 않는다. 처음 여는 순간의 공백은 S2 12-2 1 대로 남지만, 1라운드 첫 선택이라 해가 없다 |
| F7 공개 `EndInterrogation` 가드 | 고쳐짐 | 아래 3-2 |
| **F8** 큐 안 재검사 테스트 공백 | **고쳐짐** | 아래 2-2 |

### 2-1. F1 — 타임아웃에서 탈출구까지 실제로 열리는가

`ChatManager` 와 `Inter_Manager` 의 코드 경로를 따라갔다.

1. 채팅 요청에 `request.timeout = 45`(`chatRequestTimeoutSeconds`, `ChatManager.cs:485`)가 걸린다. 서버 Gemini 재시도(`Server/index.js:127-154`)는 최대 3회, 대기 1.5초+3초다. 따라서 45초는 정상 응답을 잘못 끊을 만큼 짧지 않다
2. 타임아웃이 나면 `request.result = ConnectionError` 가 된다. 그러면 `LastRequestFailed = true`(`:508`)가 되고, 타임아웃 분기(`:522-529`)를 탄다. 이어서 `finally` 가 `isProcessing = false` 로 만든다(`:545`)
3. 대기 중에 닫기나 ESC 를 눌렀다면 `dismissPendingOnReply = true` 다(`Inter_Manager.cs:437`). 다음 `Update` 에서 `ResolvePendingDismiss`(`:208-214`)가 `IsProcessing == false` 와 `LastRequestFailed == true` 를 보고 `RequestDismiss` 를 부른다
4. `IsDismissBlocked`(`:469-483`)는 `chatManager.LastRequestFailed` 가 true 이므로 false 를 돌려준다. 그 결과 `DismissSuspect` 로 **돌려보내진다**
5. 누르지 않았다면 타임아웃 안내("서버 응답이 없습니다. 다시 질문하거나 돌려보낼 수 있습니다.")가 나온다. 이때 닫기를 누르면 4 와 같은 경로로 돌려보내진다

HTTP 500(Gemini 오류)도 `LastRequestFailed = true` 이므로 같은 경로를 탄다.

**보류를 푼 뒤 이중 돌려보내기·잠금 우회**

| 경우 | 결과 |
|---|---|
| 보류 중 정상 답 도착(질문 남음) | 보류만 풀린다(`LastRequestFailed = false`). 돌려보내지 않는다. 잠금이 걸린 용의자는 `IsDismissBlocked` 가 계속 막는다 → **우회 없음** |
| 보류 중 409 거절 | `LastRequestFailed = false`(`responseCode != 409` 조건). 보류만 풀린다 |
| 보류 중 마지막 질문의 답 도착(질문 0) | `HandleChatResponse` 가 자동 돌려보내기를 시작하고, 보류는 돌려보내지 않고 풀린다 → 한 번만 돌려보낸다 |
| 보류 해제와 자동 돌려보내기·닫기가 겹침 | `RequestDismiss` 는 `autoDismissRoutine` 이 있으면 `DismissSuspect` 로 넘긴다. `DismissSuspect` 는 `isDismissing` 이 true 면 되돌아간다. 또 `dismissPendingOnReply` 를 내린다(`:460`) → **이중 돌려보내기 없음** |
| 탈출구가 열리는 조건 | 채팅 요청 자체의 통신 실패뿐이다. 명세 4-5 5 와 같다 |

남은 한계는 S2 12-2 2 와 같다. 타임아웃이 난 질문을 서버가 뒤늦게 처리하면 그 용의자로 잠긴다. 이때 다음 용의자는 409 `SUSPECT_LOCKED` 로 막히고, 잠긴 용의자는 선택 창에서 계속 고를 수 있다(게이트는 질문 0 인 용의자만 가린다). 따라서 갇히지 않고 규칙도 깨지지 않는다.

### 2-2. F8 — 변이 재확인

`Server/` 를 세션 스크래치에 복사해 두 줄을 각각 주석 처리한 뒤 `npm test` 를 돌렸다. 워크트리는 건드리지 않았고, 원본과 diff 가 없음을 확인했다.

| # | 되돌린 규칙 (`Server/index.js`) | 결과 |
|---|---|---|
| M1 | `:318` 큐 안 `assertNotLocked(g, id, draft.suspects)` | **잡힘** — 라운드 17 만 실패 (95 통과 · 1 실패) |
| M6 | `:317` 큐 안 `assertCanAsk(g, s)` | **잡힘** — 라운드 18 만 실패 (95 통과 · 1 실패) |

두 테스트는 먼저 `generate` 가 2회 불렸는지 확인한다. 즉 두 요청이 모두 Gemini 호출 전 검사를 통과했는지를 본다. 그래서 앞 검사(M9)만으로 통과하는 가짜 경합이 아니다.

## 3. 회귀 확인

### 3-1. F5 입력창 포커스 판정

- 잠금 우회: 없다. 가드는 ESC 를 **막는 쪽으로만** 더한다. 돌려보내기는 여전히 `RequestDismiss` → `IsDismissBlocked` 를 거친다
- 갇힘: 없다. 포커스가 풀린 다음 ESC, 또는 닫기 버튼으로 돌려보낼 수 있다
- 부작용: N1 참조

### 3-2. F7 가드가 정상 종료 경로를 막는가

- `EndInterrogation` 을 부르는 코드는 없다(`Assets` 전체 `.cs` grep). 씬·프리팹에도 `m_MethodName: EndInterrogation` 이 없다
- 닫기 버튼 연결은 `Main_Scene.unity` 의 `Inter_UI.OnClickClose` 하나뿐이다. 앞 보고서 6장의 통합 확인 항목은 코드로 미리 확인된 셈이지만, 통합이 에디터에서 한 번 더 본다
- "일어나기" 는 `StandUp` → 가드 없는 `BeginStandUp` 이다(`Inter_Manager.cs:306-309`). 전과 같은 조건(`!isInterrogating || isEnding || isDismissing || endRoutine != null`, 착석 전 무시)으로 동작한다
- 구역 전환(`GameFlowManager`)은 `Inter_Manager` 의 종료 메서드를 부르지 않는다. 앞 보고서 때와 같다
- 가드 조건 `isInterrogating && isPlayerSeated && !isEnding && IsSuspectPresent` 는 좌석 대기나 착석 연출 중에는 `BeginStandUp` 으로 넘긴다. 동작은 예전과 같다
- 결론: **막히는 정상 경로 없음**

### 3-3. F2 `OnPhaseChanged` 구독이 화면을 겹쳐 여는가

- 2라운드 시작 성공 순서: `NextRoundRoutine` → `ApplyRoundResponse` 가 `OnPhaseChanged(Interrogating)` 을 먼저 낸다(`RoundState.cs:352`). 이때는 기록 화면이 아직 열려 있으므로 핸들러가 `roundBreakPanel.IsOpen` 을 보고 곧바로 돌아간다(`Inter_Manager.cs:199`). 그다음 `onDone(true)` → `Close()` → `NotifyBreakPanelClosed` 가 선택 UI 를 연다 → **한 번만 열린다**
- 핸들러는 좌석 대기가 아니면(착석·기립 연출 중, 용의자 착석·입장·퇴장 중) 아무것도 하지 않는다. 선택 UI 가 이미 열려 있어도 마찬가지다. 그래서 심문 UI·기록 화면과 겹치지 않는다
- Break·Final 로 바뀔 때는 핸들러가 무시한다. 기록 화면 자동 열기(`RoundBreakPanel.HandlePhaseChanged`)만 동작한다
- 구독은 `OnDestroy` 에서 해제한다. `Update` 에서 늦게 구독하는 방식은 `RoundBreakPanel.EnsureSubscribed` 와 같다
- 결론: **겹침 없음**

## 4. 새 결함

### N1 [Low, 사용성] 심문 중 ESC 를 두 번 눌러야 돌려보내진다

- 위치: `Inter_Manager.cs:267`(F5 가드), `Inter_UI.cs:100-103`·`:181-184`(심문 UI 를 열 때와 입력 잠금을 풀 때 `ActivateInputField`)
- 원인: 심문 UI 는 입력창에 자동으로 포커스를 준다. 그래서 타이핑하지 않을 때도 입력창에 포커스가 있다. 첫 ESC 는 TMP 가 포커스를 푸는 데 쓰이고 F5 가드가 이를 막는다. 두 번째 ESC 에서야 돌려보내기 요청이 나간다
- 영향: 규칙·잠금에는 영향이 없다. "ESC = 돌려보내기" 가 한 번에 동작하지 않는다. 또 TMP 의 기본값(`Restore On ESC Key`)이 켜져 있으면 첫 ESC 에서 입력 중이던 글이 지워진다. 이것은 TMP 동작이고 이번 수정 전에도 같았다
- 판단은 브레인 몫: 입력 중 ESC 를 입력창의 닫기로 보는 것은 F5 권고 그대로다. 이 동작을 받아들일지, 입력창에 **글자가 있을 때만** 막을지를 정하면 된다. 받아들인다면 통합 Play 확인 항목에 "ESC 두 번" 을 적어 둔다

### 참고 (결함 아님)

- 대기 중에 닫기를 눌러 보류한 상태에서 타임아웃이 나면 이렇게 된다. 타임아웃 안내("…다시 질문하거나 돌려보낼 수 있습니다.")가 뜬 바로 다음 프레임에 자동으로 돌려보내져 심문 UI 가 닫힌다. 안내 문구와 동작이 잠깐 어긋나지만 플레이어가 원한 결과다
- S2 12-2 3(요청 중 `RoundState` 가 꺼지면 닫기 버튼이 막힌 채 남음)은 앞 보고서의 "코루틴이 죽어 플래그 고정" 과 같은 부류다. 가능성이 낮아 그대로 둔다

## 5. 통합 확인 항목 (앞 보고서 6장에 더할 것)

- 채팅 요청 중에 서버를 멈추거나 `ChatManager.chatRequestTimeoutSeconds` 를 작게(예: 3) 한다. 그 상태에서 닫기를 눌러 두면, 타임아웃 뒤 용의자가 돌려보내지는지 본다. 끝나면 45 로 되돌린다
- 쉬는 시간 좌석 대기에서 "2라운드 시작" 을 누른 동안 닫기 버튼이 흐려지는지, 성공 뒤 선택 UI 가 한 번만 열리는지 본다
- 선 채로 L 로 기록 화면을 연 상태에서 트리거 안 E 를 누르면 앉지 않는지 본다
- 심문 중 ESC 가 두 번에 돌려보내지는지 본다(N1 판단에 따라)

## 6. 문서 영향

없음(검증 보고). 문서 영향은 S2 보고서 11장과 같다.
