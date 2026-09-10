# S2-B 보고서: 채팅 용의자 전환·응답 이벤트 (ChatManager)

- 세션: `[S2 채팅]`, 2026-09-08
- 명세: `Docs/Specs/Interrogation_Flow.md` 3절 (S2-B)
- 워크트리 브랜치: `claude/nostalgic-aryabhata-dc817a`
- 커밋하지 않음. 컴파일 검증은 브레인 세션이 통합 시 Unity MCP 로 수행한다.

---

## (1) 변경 파일 목록

| 파일 | 변경 |
|---|---|
| `Assets/Jeong/Scripts/ChatManager.cs` | 수정 (명세 3-1 ~ 3-3 구현) |
| `Docs/Reviews/2026-09-08_S2_ChatManager.md` | 신규 (이 보고서) |

새 스크립트 파일은 추가하지 않았다 (로컬 기록 자료형은 `ChatManager` 내부 private 중첩 클래스 `ChatHistoryEntry`).

`git status --short` (보고서 작성 직전):

```
 M Assets/Jeong/Scripts/ChatManager.cs
?? Docs/Reviews/2026-09-08_S2_ChatManager.md
```

`Assets/Jeong/Scripts` 외 변경 없음. 씬·프리팹·다른 폴더 미수정. 네임스페이스 추가 없음. 새로 쓴 코드에 이모지 주석 없음 (원본에 있던 이모지 주석은 그대로 두었고, 들여쓰기를 고친 두 줄은 이모지를 제거했다).

### 구현 요약 (명세 3-2 인터페이스 대비)

| 항목 | 상태 |
|---|---|
| `public string currentSuspectId` 필드 | 유지 |
| `SetCurrentSuspect(string)` | 다른 ID 면 `ResetConversation()` 후 새 ID 기록 복원. 같은 ID 면 no-op |
| `SelectItemForAttack`, `ClearSelectedItem`, `OnClickSelectItemByName`, `OnClickSend` | 시그니처 유지 |
| `ResetConversation()` | 신규. `content` 자식 전부 제거 + 첨부 해제 + 대기 말풍선 참조 정리. 기록 유지 |
| `ClearHistory(string)` | 신규. null 이면 전체 삭제 |
| `event Action<string, ServerResponse> OnResponseReceived` | 신규 |
| `event Action<string> OnCaseResolved` | 신규. 용의자별 1회 |
| `event Action<string, string, bool> OnEvidenceJudged` | 신규. `is_item` 요청 응답에서만 |
| `[SerializeField] private string serverBaseUrl = "http://15.165.65.99:3000"` | 신규. `/api/chat` 을 붙여 사용 |
| `StopCoroutine("ResetTalkingState")` | `Coroutine` 핸들 방식으로 교체 |
| `attachedItemText`, `interrogationUI`, `suspectEntrance` null 허용 | 유지. 추가로 `content`, 프리팹, `inputField` null 도 예외 없이 무시 |
| `ItemInventoryManager.PostUseItem` | 호출하지 않음 |

### 동작 상세

- 로컬 기록은 **전송 시점**(플레이어 말풍선)과 **수신 시점**(용의자 답변)에 `Dictionary<string, List<ChatHistoryEntry>>` 에 바로 저장한다. 따라서 전환 시 화면을 스냅샷할 필요가 없고, 응답 대기 중 전환(3-1의 3)도 자연스럽게 "보낸 시점 용의자 기록" 에 저장된다.
- 응답 도착 시 `payload.suspect_id == currentSuspectId` 일 때만 말풍선 갱신·감정 애니메이션·`UpdateBPM` 을 수행한다. 아니면 콘솔에 `[대답 보류]` 를 남기고 기록만 저장한다.
- 대기 말풍선("음. . .")이 전환으로 파괴된 뒤 같은 용의자로 되돌아온 상태에서 응답이 오면, 새 AI 말풍선을 만들어 표시한다 (`ShowOrUpdateAiBubble`).
- 이벤트 구독자의 예외는 `Debug.LogException` 으로 격리해, 한 구독자의 오류가 다른 이벤트 발행이나 `isProcessing` 해제를 막지 않는다. `isProcessing` 해제와 `UnityWebRequest.Dispose()` 는 `finally` 에서 보장한다.
- 말풍선 제거는 `SetActive(false)` 후 `Destroy` 한다. `Destroy` 는 프레임 끝에 실행되므로, 같은 프레임에 복원되는 말풍선과 한 프레임 겹쳐 보이는 것을 막기 위함이다.

---

## (2) 채택한 ⚠ 가정 및 명세에 없는 판단

| # | 항목 | 채택한 가정 |
|---|---|---|
| A1 | ⚠ 씬 재시작 시 기록 유지 여부 | **유지하지 않음** (명세 초안대로). 기록은 인스턴스 필드에만 있으므로 씬 리로드 시 사라진다. 유지하려면 static 또는 `DontDestroyOnLoad` 로 바꾸면 된다. |
| A2 | 응답 대기 중 전환 후 새 용의자에게 전송 가능 여부 | **불가** (`isProcessing` 이 전역 플래그로 유지됨). 이전 용의자의 응답이 도착해야 다음 전송이 가능하다. 서버가 용의자별 상태를 독립적으로 가지므로 동시 전송을 허용해도 되지만, 이번 명세 범위에서는 기존의 1건 처리 정책을 유지했다. |
| A3 | 통신 실패 안내 문구("미안해요. 지금은...") | 용의자 대사가 아니므로 **로컬 기록에 저장하지 않는다.** 현재 용의자일 때만 화면에 표시하고, 전환 후 복귀하면 사라진다. |
| A4 | 이벤트의 `suspect_id` 인자 | **요청 시점의 `payload.suspect_id`** 를 쓴다 (`ServerResponse.suspect_id` 가 아님). 서버가 별칭(`hanminyeo` 등)을 정규화해 다른 문자열을 돌려줄 수 있어, 로컬 기록 키와 일치시키기 위해서다. 응답 원문의 값은 `OnResponseReceived` 의 `ServerResponse` 에서 읽을 수 있다. |
| A5 | `ClearHistory` 와 `OnCaseResolved` 1회 플래그 | `ClearHistory(id)` 는 해당 용의자의 **1회 발행 플래그도 함께 초기화**한다 (`/api/reset-tension` 뒤 다시 심문하는 경우 다시 발행되도록). `ClearHistory(null)` 은 전체 초기화. |
| A6 | 같은 ID 로 `SetCurrentSuspect` 재호출 | 명세대로 **no-op**. S2-A 통합 후 심문 종료 → 같은 용의자로 재진입하면 이전 말풍선이 그대로 남는다. 재진입 시 비우고 싶다면 브레인 세션이 `Inter_Manager.OnInterrogationEnded` 에서 `ResetConversation()` 또는 `ClearHistory(id)` 를 호출하는 식으로 연결하면 된다. |
| A7 | 0.5초 "사람 딜레이" 중 전환 | 딜레이가 끝났을 때 이미 용의자가 바뀌어 있으면 대기 말풍선을 **만들지 않는다.** |
| A8 | `content` 의 자식 | 말풍선 외의 자식이 있어도 **전부 제거**한다 (명세 3-3). `content` 밑에는 말풍선만 두어야 한다. |
| A9 | `deceptive` | 별도 이벤트 없이 `OnResponseReceived` 의 `ServerResponse.deceptive` 로 노출하고 `[용의자 상태]` 로그에 포함했다 (명세 3-2 에 전용 이벤트가 없음). |
| A10 | 입력창 텍스트 | 전환 시 `inputField.text` 는 **비우지 않는다** (명세에 없음). |

---

## (3) 인스펙터 연결 메모

- **새로 연결할 참조 없음.** `ChatManager` 의 기존 필드(`playerMessagePrefab`, `aiMessagePrefab`, `content`, `inputField`, `scrollRect`, `attachedItemText`, `suspectEntrance`, `interrogationUI`)는 그대로다.
- `serverBaseUrl` 이 인스펙터 `서버` 헤더 밑에 새로 보인다. 새 직렬화 필드이므로 씬의 기존 `ChatManager` 인스턴스에는 기본값 `http://15.165.65.99:3000` 이 자동으로 들어간다. 확인만 하면 된다.
- 이벤트(`OnResponseReceived`, `OnCaseResolved`, `OnEvidenceJudged`)는 C# `event` 이므로 인스펙터가 아니라 코드에서 구독한다. 사용 예:

```csharp
// 구독 측 (예: Jiho 의 ItemInventoryManager, 또는 브레인 세션이 만들 연출 스크립트)
ChatManager chat = FindObjectOfType<ChatManager>();

chat.OnEvidenceJudged += (suspectId, itemId, valid) =>
{
    // 증거가 유효하다고 판정된 경우에만 DB 에 사용 처리 (정책은 팀 확인)
    if (valid) PostUseItem(itemId);
};

chat.OnCaseResolved += suspectId =>
{
    Debug.Log($"사건 해결: {suspectId}");   // 엔딩 연출 진입 지점
};

chat.OnResponseReceived += (suspectId, res) =>
{
    if (res.deceptive) Debug.Log($"{suspectId} 거짓말 감지");
};
```

- 구독 해제는 `OnDestroy` 에서 `-=` 로 한다. `ChatManager` 는 씬 오브젝트이므로 씬 리로드 시 함께 파괴된다.

---

## (4) 남의 폴더에서 발견한 문제 (수정하지 않음)

| # | 파일·줄 | 문제 | 제안 |
|---|---|---|---|
| J1 | `Assets/Jiho/Scripts/ItemSlot.cs:31, 92, 102` | `static currentSelectedSlot` 과 `isSelected` 가 `ChatManager` 의 첨부 상태와 동기화되지 않는다. `ChatManager.OnClickSend()` 가 전송 후 `ClearSelectedItem()` 을 호출하는 것은 **기존 동작**이고, 이번 변경으로 `SetCurrentSuspect`/`ResetConversation` 에서도 해제된다. 두 경우 모두 슬롯은 선택 상태로 남아, 다른 슬롯을 누르면 `아이템 중복 선택은 불가능합니다` 토스트가 뜨고 새 첨부가 막힌다. | `ItemSlot` 에 선택 해제 public 메서드(예: `ResetSelection()`, static 으로 `currentSelectedSlot = null`)를 두고, `ChatManager.OnResponseReceived` 또는 `OnEvidenceJudged` 구독 시 호출. 또는 `ItemSlot.OnSlotClicked` 에서 `chatManager` 쪽 첨부 상태를 먼저 조회. |
| J2 | `Assets/Jiho/Scripts/ItemInventoryManager.cs:123` | `PostUseItem(itemId)` 를 **호출하는 곳이 없다** (`grep` 결과 0건). 증거를 제시해도 `is_used_in_int` 가 갱신되지 않는다. | `ChatManager.OnEvidenceJudged` 를 구독해 `PostUseItem(itemId)` 호출 (위 (3) 예시). `evidenceValid` 가 false 여도 "사용됨" 처리할지는 팀 확인 필요. 명세 3-3 에 따라 `ChatManager` 는 직접 호출하지 않는다. |
| J3 | `Assets/Jiho/Scripts/ItemInventoryManager.cs:121` | 주석이 `POST /api/items/use` 라고 적혀 있으나 실제 URL 은 `/api/inventory/use` 다 (서버 라우트와 코드는 일치, 주석만 오기). | 주석 수정. |
| J4 | `Assets/Jiho/Scripts/SuspectManager.cs:194` | `SetCurrentSuspect` 를 호출한 뒤 `matchingEntrance.TriggerWalkToChair()` 로 **어느 `SuspectEntrance` 가 착석하는지 알고 있지만 `ChatManager` 에는 전달하지 않는다.** `ChatManager` 는 `suspectEntrance` 필드(인스펙터) 또는 `FindObjectOfType<SuspectEntrance>()` 로 애니메이터를 1개만 잡으므로, `Main_Scene` 의 `SuspectEntrance` 5개 중 엉뚱한 용의자에게 감정 애니메이션이 갈 수 있다. | 후속 명세에서 `ChatManager` 에 `SetSuspectEntrance(SuspectEntrance)` 같은 API 를 추가하고 `SuspectManager` 가 심문 버튼에서 함께 호출. 이번 명세 3-2 인터페이스에 없어 추가하지 않았다. |

### 내 폴더 후속 과제 (이번 범위 밖)

- J4 의 수신 측 API (`ChatManager` 에 활성 `SuspectEntrance` 지정). 브레인 세션에서 인터페이스 확정 후 진행.
- A2 의 동시 전송 허용 여부 결정.

---

## (5) 통합 후 Play Mode 확인 시나리오

전제: 서버(`http://15.165.65.99:3000`) 기동, `Main_Scene` 에서 심문 진입, 용의자 선택 UI 로 용의자를 바꿀 수 있는 상태.

1. **전환·복원 기본.** 용의자 A 에게 2회 질문(말풍선 4개) → 선택 UI 에서 B 선택 → 말풍선이 모두 사라지고 `[ChatManager] 용의자 전환: A -> B (복원된 기록 0건)` 로그 → B 에게 1회 질문 → A 재선택 → A 의 말풍선 4개가 순서·프리팹(수사관/용의자) 그대로 복원되고 스크롤이 최하단.
2. **대기 중 전환.** A 에게 질문 직후(응답 전) B 로 전환 → B 화면에 "음. . ." 없음 → A 응답 도착 시 B 화면·BPM·용의자 애니메이션에 변화 없고 콘솔에 `[대답 보류]` → A 로 되돌아가면 질문과 답변이 모두 복원됨.
3. **대기 중 왕복(A→B→A).** A 에게 질문 → B 전환 → 응답 전 A 로 복귀 → 응답 도착 시 새 AI 말풍선이 생성되어 표시되고 BPM·애니메이션 갱신됨 (파괴된 대기 말풍선 때문에 표시가 누락되지 않는지).
4. **첨부 해제.** 인벤토리 슬롯으로 아이템 첨부(`[첨부된 물증: ...]` 표시) → 용의자 전환 → 표시 문구가 사라지고 이후 전송 payload 의 `is_item=false`. (J1 때문에 슬롯 UI 는 선택 상태로 남을 수 있음. 이는 Jiho 쪽 과제.)
5. **증거 판정 이벤트.** 아이템 첨부 후 전송 → 콘솔 `[증거 판정] item_id=... | evidenceValid=...` → 임시 구독 스크립트로 `OnEvidenceJudged` 인자(`suspect_id`, `item_id`, `evidenceValid`)가 요청과 일치하는지 확인. 일반 텍스트 전송에서는 발행되지 않아야 한다.
6. **사건 해결 1회.** tension 을 100 까지 올림 → `[사건 해결] suspect_id=...` 가 **한 번만** 찍히고 이후 같은 용의자 응답에서 재발행되지 않음 → `ClearHistory(id)` 호출 후 다시 100 이면 재발행.
7. **통신 실패 복구.** 서버를 끄고 전송 → 에러 말풍선 표시, 콘솔 `[통신 에러]` → 서버를 켜고 다시 전송이 가능(`isProcessing` 해제 확인) → 전환 후 복귀 시 에러 말풍선은 복원되지 않고 질문만 남음.
8. **말하기 애니메이션 타이머.** 응답 2건을 4초 이내에 연속 수신 → `IsTalking` 이 첫 응답 기준 4초에 꺼지지 않고 마지막 응답 기준 4초 뒤에 꺼짐 (핸들 방식 `StopCoroutine` 동작 확인).
9. **null 허용.** `attachedItemText`, `interrogationUI`, `suspectEntrance` 가 비어 있는 테스트 씬(`Seoyoon_Scene`)에서 전송·전환 시 예외 없음.
