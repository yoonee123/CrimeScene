---
task: UNITY-223
role: S2
---
# 명세: 처음부터 다시 하기 버튼 (심문·증거 전체 초기화)

- 작성: `[브레인] CrimeScene` 세션, 2026-09-23. **상태: 확정**(⚠ 항목은 제안값). 근거: 2026-09-23 사용자 결정(초기화 버튼을 먼저, 범위는 **전체 다시 하기**)
- Jira **UNITY-223**. 관련: UNITY-207(계획 항목 N "다시 하기" — 이 작업이 그 자리를 채운다), UNITY-221(라운드제), UNITY-42(증거 획득)
- 담당: 정서윤. 범위: **`Assets/Jeong/Scripts/`(신규 1개, 수정 최소)**. 씬 버튼 배치는 통합(4장). **서버 변경·배포 없음**
- 팀원 코드·프리팹 원본은 고치지 않는다

---

## 1. 현재 상태 (2026-09-23 조사)

| 곳 | 사실 |
|---|---|
| `POST /api/reset-tension` | `{suspect_id}` **필수**. 그 용의자를 초기 상태(질문 8·증거 1·긴장도 시작값·대화·비밀 삭제)로 되돌리고, **루트의 지목 기록과 라운드(`round 1 · interrogating`·잠금 해제)도 함께** 지운다(`206_server.md` 1장 R9·3장). 전체를 한 번에 지우는 API 는 없다 — **5명을 각각 부른다** |
| `POST /api/inventory/reset` | 현장에서 획득한 증거 목록(`acquired_item_ids`)만 비운다. 용의자 상태와 무관 |
| `EvidenceState.ResetAll(onDone)` | 위 API 를 부르는 공개 메서드가 이미 있다(`Assets/Jeong/Scripts/EvidenceState.cs:184`) |
| `ChatManager.ResetTension()` | 디버그 전용. **현재 용의자 한 명만** 초기화하고 로컬 말풍선·기록을 지운다 |
| `Inter_UI.resetTensionButton` | 디버그 버튼. 릴리스 빌드에서 `Awake` 가 숨긴다 |
| `GameFlowManager.Restart()` | 지목 결과를 비우고 `startZone` 으로 돌아간다. **서버 상태는 건드리지 않는다** |
| 클라이언트 캐시 | `RoundState`(라운드·질문 수), `EvidenceState`(획득 목록), `ChatManager.historyBySuspect`(말풍선), `SuspectNotebookTab`(용의자 목록), 수첩 탭 상태가 각각 메모리에 남는다 |

## 2. 결정

1. **범위는 "전체 다시 하기"** — 용의자 5명(심문·긴장도·대화·비밀·라운드·지목) + 현장에서 주운 증거까지 처음으로. 서버 호출 6번이다
2. **서버는 바꾸지 않는다.** 통합 초기화 API 를 새로 만들지 않는다 — 배포가 필요 없고, 기존 두 API 로 충분하다
3. **초기화가 끝나면 씬을 다시 불러온다.** 클라이언트 캐시가 여러 곳에 흩어져 있어 하나씩 되돌리는 것보다 확실하다(`SceneManager.LoadScene(활성 씬)`)
4. 버튼 자리는 **쉬는 시간·기록 화면(`RoundBreakPanel`)** 이다. L 키로 언제든 열 수 있어 시연 중에도 닿는다. 심문 중(용의자 착석)에는 그 화면이 열리지 않으므로 초기화도 막힌다 — 의도한 것이다
5. **되돌릴 수 없으므로 확인을 받는다.** 한 번 더 누르게 한다

## 3. `GameRestart.cs` (신규, `Assets/Jeong/Scripts/`)

**공개 API**

```csharp
public void RestartGame();                       // 확인 없이 바로 실행 (UI 가 확인을 맡는다)
public bool IsRunning { get; }
public event System.Action<string> OnProgress;   // "용의자 초기화 2/5" 같은 한 줄
public event System.Action<bool> OnFinished;     // 성공 여부
```

**인스펙터**: `serverBaseUrl`(기본값은 `ChatManager`·`RoundState` 와 같게), `reloadSceneOnSuccess`(기본 true), `suspectIds`(기본 `beautiful, director, reporter, screening, swan`)

**동작**

1. `IsRunning` 이면 무시한다(중복 실행 금지)
2. 용의자 5명에 대해 **순서대로** `POST /api/reset-tension {suspect_id}` — 동시에 보내지 않는다(서버 쓰기 큐와 경합하지 않게). 각 요청 타임아웃 10초
3. 이어서 `POST /api/inventory/reset`
4. 하나라도 실패하면 **거기서 멈추고** `OnFinished(false)` + 실패한 단계를 문구로 남긴다. 이미 초기화된 용의자는 되돌리지 않는다(다시 누르면 된다)
5. 전부 성공하면 `OnFinished(true)` → `reloadSceneOnSuccess` 면 `SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex)`
6. 진행 상황을 `OnProgress` 로 낸다: `용의자 초기화 3/5`, `증거 목록 비우는 중`, `새로 시작하는 중…`

**주의**

- 씬을 다시 부르기 전에 `UIFocus.ReleaseAll()` 을 호출해 커서·조작 잠금이 남지 않게 한다
- `Time.timeScale` 은 건드리지 않는다
- 로그는 `[GameRestart]` 접두어로 단계마다 한 줄

## 4. `RoundBreakPanel.cs` 수정 (버튼과 확인)

기록 화면 아래쪽에 버튼 하나를 더한다. 4-4 의 최소 지목과 같은 방식이다.

| 인스펙터 필드 | 용도 |
|---|---|
| `restartButton` | "처음부터 다시" |
| `restartConfirmPanel` (GameObject, 처음 꺼짐) | 확인 화면 |
| `restartConfirmText` (TMP) | "심문 기록과 주운 증거가 모두 사라집니다. 처음부터 다시 시작할까요?" |
| `restartConfirmButton` · `restartCancelButton` | "다시 시작" · "취소" |
| `restartStatusText` (TMP, 선택) | 진행 문구(`OnProgress`) |
| `gameRestart` (GameRestart) | 비면 씬에서 찾는다 |

1. `restartButton` → 확인 화면을 연다(지목 화면이 열려 있으면 먼저 닫는다)
2. "다시 시작" → `GameRestart.RestartGame()`. 실행 중에는 두 버튼과 화면 닫기·L 키를 막는다(2라운드 시작 요청 중과 같은 방식)
3. `OnProgress` 를 `restartStatusText` 에 그대로 보여 준다
4. 실패하면 **"초기화에 실패했습니다. 서버 연결을 확인하고 다시 시도하세요."** 를 띄우고 잠금을 푼다
5. 성공하면 씬이 다시 불리므로 화면을 따로 정리하지 않는다
6. `restartButton` 은 **라운드·단계와 무관하게 항상 보인다**(지목과 달리 조건이 없다)

## 5. 테스트 (S2, 배치모드 컴파일 + 코드 확인)

에디터가 없으므로 실제 호출은 통합이 확인한다. S2 는 다음을 코드로 보장한다.

1. 중복 실행 방지(`IsRunning`)
2. 순차 호출(코루틴 하나, 앞 요청이 끝난 뒤 다음)
3. 실패 시 즉시 중단·이벤트·문구
4. 성공 시 `UIFocus.ReleaseAll()` → 씬 재로드 순서
5. 화면 잠금과 해제가 성공·실패·취소 모든 경로에서 맞는지

## 6. 통합 메모 (지시서로 옮길 것)

1. 기록 화면(`RoundUI/BreakPanel`)에 `RestartButton`·`RestartConfirmPanel`(처음 꺼짐: 문구·다시 시작·취소)·선택 `RestartStatusText` 를 만들고 `RoundBreakPanel` 필드에 연결
2. `GameRestart` 는 상시 오브젝트(`GameManager` 자식, `RoundState` 옆)에 붙이고 `serverBaseUrl` 확인
3. Play 확인: ① 심문 몇 번 하고 증거 몇 개 줍기 → 기록 화면 → 처음부터 다시 → 확인 → 씬이 다시 뜨고 `GET /api/round` 가 `round 1 · 40` · 선택 창 회색 없음 · 현장 증거 큐브 복구 ② 실행 중 버튼·닫기가 막히는지 ③ 서버를 막고 눌러 실패 문구가 나오고 잠금이 풀리는지 ④ 콘솔 에러 0
4. 초기화 뒤 한지호 선택 창의 "N번 심문한 용의자" 가 0 으로 돌아오는지(서버 `chat_count` 동기화)

## 7. 경계 — 하지 않는 것

- 서버 API 추가·변경, EC2 배포
- 로그인·계정 상태 초기화(별개다)
- 타이틀 화면으로 나가기, 저장 슬롯
- `Inter_UI.resetTensionButton`(용의자 1명 디버그 초기화)은 그대로 둔다
- 한지호 "다시 하기" UI(계획 N)와의 중복 정리 — 이 버튼이 그 자리를 채운다. 한지호가 별도 UI 를 만들면 그때 `GameRestart.RestartGame()` 을 부르게 한다
