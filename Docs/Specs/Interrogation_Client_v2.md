# 명세: 심문 클라이언트 v2 연동 (409 해결)

- 작성: `[브레인] CrimeScene` 세션, 2026-09-16
- 계획 항목 **E** (`Docs/Planning/Plan_Presentation_2026-10-27.md` 3장 2주차), Jira **UNITY-196**
- 담당: 정서윤
- 범위: **`Assets/Jeong/Scripts/` 만.** 서버와 팀원 폴더는 고치지 않는다

---

## 1. 지금 무슨 일이 일어나고 있나

> **2026-09-16 정정.** 이 절의 초판은 "클라이언트가 세션을 열지 않는다" 고 적었는데 **틀렸다.** `Server/index.js:388` 에 `app.post("/api/suspects/interrogate", startHandler)` 가 있어 **`/api/suspects/interrogate` 는 세션 시작 핸들러의 별칭**이고, `Assets/Jiho/Scripts/SuspectManager.cs:222` 의 `PostInterrogateCount()` 가 심문 버튼에서 이 경로를 부른다. 그리고 `SuspectManager` 는 `Assets/Jiho/SuspectManager.prefab` **인스턴스로 `Main_Scene` 에 올라가 있다**(프리팹 guid `8e82f3b3…` 가 씬 파일에 28회 등장). **세션은 정상적으로 열린다.**
>
> 씬 파일에서 스크립트 guid 를 직접 세면 0 이 나오는데, 프리팹 인스턴스는 프리팹 guid + 덮어쓰기만 저장하기 때문이다. 씬에 무엇이 있는지 볼 때는 **프리팹 인스턴스를 펼쳐서** 봐야 한다.

진짜 문제는 **클라이언트가 409 응답을 전부 통신 에러로 뭉개는 것**이다.

- 질문 8회를 다 쓰면 → 409 `NO_QUESTIONS_LEFT`
- 세션 2회를 다 쓴 용의자를 고르면 → 409 `NO_SESSIONS_LEFT` (`SuspectManager` 는 이 실패를 무시하고 용의자를 입장시킨다)

서버는 세션이 열려 있지 않거나 질문이 없으면 채팅을 거부한다 (`Server/index.js:189`).

```js
if (!state.session_active || state.questions_left <= 0) {
    throw new ApiError(409, "NO_QUESTIONS_LEFT", "활성 세션이 없거나 남은 질문이 없습니다.", summarizeState(state));
}
```

`UnityWebRequest` 는 409 를 `ProtocolError` 로 분류하므로 `ChatManager.SendRequestWithHumanDelay` 의 실패 분기(388행)로 빠지고, 사용자에게는 **"미안해요. 지금은 대답할 수 없을거 같아요."** 가 뜬다. 서버가 이유를 알려 주는데 클라이언트가 버리고 있다.

**따라서 4-5(409 분기)가 이 작업의 본체다.** 4-6(증거 거절)·4-7(잔여 표시)이 거기에 붙는다.

---

## 2. 확정 규칙

1. **세션은 용의자가 심문석에 도착한 시점에 연다.** 질문을 보내기 전에 열려 있어야 한다.
2. **심문 UI 를 닫아도 세션을 끝내지 않는다.** `/api/interrogation/end` 를 호출하지 않는다(4-4 근거).
3. 서버가 내려 주는 `questions_left`·`evidence_left` 를 **그대로 쓴다.** 클라이언트가 따로 세지 않는다.
4. 서버가 거절한 경우(409 또는 `evidenceRejected`) **용의자 대사로 표시하지 않는다.** 안내 문구로 구분해 보여 준다.
5. 지목(`/api/accuse`)은 이 명세 범위 밖이다 (UNITY-71, 한지호).

---

## 3. 변경 대상 파일

| 파일 | 변경 |
|---|---|
| `Assets/Jeong/Scripts/ChatManager.cs` | 세션 시작 호출, DTO 필드 추가, 409·거절 처리 |
| `Assets/Jeong/Scripts/Inter_Manager.cs` | 착석 시점에 세션 시작 요청 |
| `Assets/Jeong/Scripts/Inter_UI.cs` | 남은 질문·증거 표시, 입력 잠금 |

**`Assets/Jiho/SuspectManager.cs` 는 고치지 않는다.** 아래 설계는 지호 코드를 건드리지 않고 되도록 짜여 있다.

---

## 4. 상세 변경

### 4-1. 응답 DTO 확장 (`ChatManager.cs` 151~160행 근처)

기존 `ChatResponse` 에 v2 필드를 추가한다. 필드명은 서버 JSON 키와 동일하게 쓴다(6-5 규약).

```csharp
public int questions_left;
public int evidence_left;
public bool session_active;
public bool evidenceRejected;
public string rejectReason;   // "NO_EVIDENCE_LEFT" | "ITEM_ALREADY_USED"
public int pressure;
public int evidenceDelta;
public bool leaked;
```

세션 API 응답용 DTO 를 새로 만든다. `/api/interrogation/start` 와 `/api/reset-tension` 이 같은 모양(`summarizeState`)을 돌려준다.

```csharp
[System.Serializable]
private class InterrogationStateResponse
{
    public bool success;
    public bool resumed;
    public string message;
    public string suspect_id;
    public int sessions_used;
    public int sessions_left;
    public bool session_active;
    public int questions_left;
    public int evidence_left;
    public int tension;
    public int bpm;
}
```

에러 응답용 DTO 도 필요하다. 전역 에러 핸들러가 `status`·`code` 를 그대로 내려준다.

```csharp
[System.Serializable]
private class ApiErrorResponse
{
    public bool success;
    public string code;      // "NO_QUESTIONS_LEFT" | "NO_SESSIONS_LEFT" | ...
    public string message;
}
```

### 4-2. 세션 시작

`ChatManager` 에 공개 메서드를 추가한다.

```csharp
// 심문 세션을 연다. 이미 활성 세션이 있으면 서버가 resumed:true 로 이어 준다.
public void BeginSession(string suspectId)
```

`POST {serverBaseUrl}/api/interrogation/start` 에 `{"suspect_id": "<id>"}` 를 보낸다. 성공하면 응답의 `questions_left`·`evidence_left`·`tension` 을 보관하고 `Inter_UI` 에 전달한다.

> **중복 호출이 되지만 안전하다 (2026-09-16 확인).** `SuspectManager` 가 이미 `/api/suspects/interrogate`(같은 핸들러)로 세션을 열었으므로 이 호출은 `index.js:126` 의 이어 가기 분기를 타서 `resumed: true` 를 받고 **세션을 추가로 소비하지 않는다.** 그대로 두는 이유는, `SuspectManager` 가 없는 구성(개인 테스트 씬 — 예전 `Seoyoon_Scene`, 2026-10-16 삭제)에서도 심문이 되게 하기 위해서다.
>
> 세션을 소비하지 않고 상태만 읽고 싶다면 `GET /api/interrogation/state/:suspect_id` 가 있다 (`index.js:391`).

`Inter_Manager` 에서 **용의자 착석이 확인된 시점**에 부른다. `SetSuspectArrived(true)` 안에서 `Inter_UI` 를 열기 직전이다.

용의자 ID 는 **`ChatManager.currentSuspectId` 를 쓴다** (2026-09-16 S3 검증 반영). `/api/chat` 이 실제로 보내는 값이 그것이고(`ChatManager.cs:363`), 세션을 연 용의자와 질문을 보내는 용의자가 갈리면 안 된다. `SuspectEntrance.SuspectId` 는 인스펙터가 비면 GameObject 이름을 돌려주므로 "비어 있으면 대체한다" 는 분기가 실제로는 걸리지 않는다.

> **`SetCurrentSuspect` 에 세션 시작을 넣지 말 것.** 93~96행에 `if (suspectId == currentSuspectId) return;` 이 있고 `currentSuspectId` 의 초기값이 `"beautiful"`(52행)이다. 진범을 첫 번째로 고르면 이 메서드가 그냥 반환하므로 세션이 열리지 않는다. 착석 시점 호출은 이 함정을 피한다.

### 4-3. 세션 시작 실패 처리

`sessions_used` 가 2 에 도달하면 서버가 **409 `NO_SESSIONS_LEFT`** 를 준다. 이때는

- 심문 UI 는 열되 입력창과 전송 버튼을 잠근다
- 안내 문구: "이 용의자는 더 이상 심문할 수 없습니다."
- 용의자 대사 말풍선을 만들지 않는다

### 4-4. 세션 종료를 호출하지 않는 이유

`/api/interrogation/end` 는 **부르지 않는다.** 서버는 질문을 다 쓰면 스스로 세션을 닫는다 (`index.js:270`, `if (s.questions_left === 0) s.session_active = false;`). 그리고 `start` 는 활성 세션이 남아 있으면 새 세션을 소비하지 않고 이어 간다 (`index.js:126`).

닫기 버튼에서 `end` 를 부르면 **질문이 남아 있어도 세션 하나가 통째로 소비된다.** 용의자당 세션은 2회뿐이라, 두 번 물어보고 창을 닫은 플레이어가 곧바로 기회를 잃는다. 그래서 부르지 않는다.

`Inter_Manager.EndInterrogation()` 은 지금처럼 UI 정리·용의자 퇴장만 한다.

### 4-5. `/api/chat` 409 처리 (`SendRequestWithHumanDelay` 388행 분기)

현재는 `request.result != Success` 를 전부 "통신 에러"로 묶는다. 아래처럼 나눈다.

```
if (request.responseCode == 409)
    → downloadHandler.text 를 ApiErrorResponse 로 파싱
    → code == "NO_QUESTIONS_LEFT"  →  안내 문구 + 입력 잠금
    → 그 외 코드                    →  안내 문구(서버 message 사용)
else
    → 기존 통신 에러 문구 유지
```

**`request.downloadHandler.text` 는 4xx 에서도 본문을 담고 있다.** 파싱 실패에 대비해 `try/catch` 로 감싸고, 실패하면 기존 문구로 떨어진다.

안내 문구는 용의자 대사가 아니므로 **로컬 대화 기록에 남기지 않는다**(기존 통신 에러 처리와 동일한 취급).

### 4-6. 증거 거절 처리 (200 응답)

`evidenceRejected: true` 로 오면 서버가 Gemini 를 부르지 않았고 질문도 소비하지 않았다. 이때는

- 용의자 대사 말풍선을 만들지 않는다 (대기 말풍선은 제거)
- `rejectReason` 으로 문구를 구분한다
  - `NO_EVIDENCE_LEFT` → "지금은 증거를 더 제시할 수 없습니다."
  - `ITEM_ALREADY_USED` → "이미 제시한 증거입니다."
- 첨부를 해제한다 (`ClearSelectedItem()`)
- `questions_left` 는 줄지 않았으므로 표시를 그대로 둔다

> 증거 제출 제한이 용의자당 2회인지 세션당 1회인지는 **서버가 정한다**(UNITY-211). 클라이언트는 `evidence_left` 를 읽기만 하므로 서버가 바뀌어도 이 코드는 그대로다.

### 4-7. `Inter_UI` 표시

`Inter_UI` 에 메서드를 추가한다.

```csharp
public void UpdateSessionInfo(int questionsLeft, int evidenceLeft);
public void SetInputLocked(bool locked, string reason);
```

- 남은 질문 수를 심문 패널에 표시한다 (기존 BPM 표시와 같은 영역, 인스펙터로 연결할 `TMP_Text` 를 `[SerializeField]` 로 추가)
- 남은 증거 제출 수도 함께 표시한다
- `SetInputLocked(true, ...)` 면 입력창과 전송 버튼을 비활성화하고 사유를 띄운다
- 심문을 새로 열 때 잠금을 해제한다

> **안내 문구용 `TMP_Text` 는 필수 연결이다** (2026-09-16 S3 검증). 미연결이면 안내가 용의자 말풍선 자리에 떠 2장 규칙 4(거절을 대사로 표시하지 않는다)를 위반하고, 8번째 응답 직후 잠금에서는 **안내 없이 입력만 잠긴다.**
>
> **기존 `InterUI/InterPanel/NoticeBox` 를 재사용하지 않는다.** 그 오브젝트는 지호의 `ItemInventoryManager` 가 이미 소유하고 있다(`noticeBoxObject`·`noticeText`). 겹쳐 연결하면 서로 덮어쓰고 `HideNotice()` 가 잠금 사유까지 지운다. **새 오브젝트를 만든다.**

인스펙터 연결이 새로 필요하므로 **어떤 오브젝트에 무엇을 연결해야 하는지 보고서에 적는다.** 씬·프리팹은 건드리지 않는다.

---

## 5. 하지 않는 것

- 서버(`Server/`) 수정. `/api/interrogation/*` 는 이미 동작한다
- `Assets/Jiho/`, `Assets/Sleepyeon/`, `Assets/Yeonju/` 수정
- `.unity`·`.prefab` 편집. 인스펙터 연결은 보고서로 넘긴다
- `/api/accuse` 연동 (UNITY-71, 한지호)
- 증거 제출 제한 값 변경 (UNITY-211, 별도 명세)
- `serverBaseUrl` 을 다른 스크립트에서 바꾸는 일

---

## 6. 철회된 항목

초판의 "`chat_count` 이중 기록" 지적은 **철회한다.** `/api/suspects/interrogate` 와 `/api/interrogation/start` 는 `index.js:387~388` 에서 **같은 핸들러**에 등록돼 있다. 중복 기록이 아니다. 보고서에 적지 않는다.

---

## 7. 검증

워크트리에는 Unity 에디터가 없다. 아래 순서로 한다.

1. **S2(이 세션)**: 배치모드 컴파일로 문법 확인
   `Unity.exe -batchmode -quit -nographics -projectPath <워크트리> -logFile <로그>` 후 로그에서 `error CS` 검색. 0 건이어야 한다
2. **S3 또는 통합 세션**: 메인 트리에서 Unity 에디터로 Play Mode 확인. 시나리오는 아래 8장

Unity MCP 서버가 현재 끊겨 있다. 검증 단계에서 에디터를 먼저 띄워야 한다 (`/unity-mcp` 스킬).

---

## 8. 수동 확인 시나리오 (S3·통합용)

서버를 먼저 초기화한다. **`suspect_id` 가 필수이고 전체 초기화 API 는 없으므로** 5명에게 각각 보낸다 — `beautiful`, `director`, `reporter`, `screening`, `swan`. 빈 본문은 400 이다 (`index.js:357`).

1. 심문석 진입 → 용의자 선택 → 착석 → **질문 1회** → 정상 응답이 오고 남은 질문이 7 로 표시된다
2. **진범(beautiful)을 첫 번째로 선택**해도 1번이 동작한다 (`SetCurrentSuspect` 의 동일 ID 조기 반환 회귀 확인)
3. **질문 8회를 모두 쓴다 → 8번째 답변이 온 직후 "더 물어볼 수 없습니다" 안내가 뜨고 입력이 잠긴다. 통신 에러 문구가 아니어야 한다. ← 이 작업의 핵심 확인 항목**
   *(9번째 시도에서 잠기는 것이 아니라 **8번째 답변 직후**다. 2026-09-16 정정. 9번째 409 경로는 안전망으로 남아 있다)*
4. 심문을 닫고 같은 용의자를 다시 고른다 → 세션이 이어지거나(질문이 남아 있던 경우) 두 번째 세션이 시작된다
5. 같은 용의자로 세션 2회를 다 쓰고 다시 고른다 → "더 이상 심문할 수 없습니다" 안내, 입력 잠금
6. 증거를 제시한다 → 정상 반영. 같은 증거를 다시 제시 → "이미 제시한 증거입니다" 안내가 뜨고 **질문 수가 줄지 않는다**
7. 콘솔에 에러 0 건

---

## 9. 보고

`Docs/Reviews/2026-09-16_S2_InterrogationClientV2.md` 로 남긴다. 포함할 것:

- 변경 파일 목록과 `git diff --stat origin/main`
- 배치모드 컴파일 결과 (`error CS` 건수)
- **인스펙터 연결 목록** — 어떤 오브젝트의 어떤 필드에 무엇을 넣어야 하는지. 통합 세션이 이걸 보고 씬을 연결한다
- 6장 상호작용 보고 (`chat_count` 이중 기록)
- 8장 시나리오 중 워크트리에서 확인 불가능한 항목 표시
