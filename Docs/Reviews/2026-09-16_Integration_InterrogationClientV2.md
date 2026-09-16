# 통합 보고: 심문 클라이언트 v2 연동 (409 해결)

- 세션: `[통합]`, 2026-09-16
- 입력 명세: `Docs/Specs/Integration_2026-09-16_InterrogationClientV2.md`
- 대상 브랜치: `feat/interrogation-client-v2`
- Jira: **UNITY-196**
- 판정: **채택 조건 3건(C1·C2·C3) 전부 충족.** Play Mode 시나리오 1·3·5·6 통과, 콘솔 에러 0

---

## 0. 재개 지점

앞선 통합 세션이 1장(코드·보고서 회수, 원격 푸시)까지 마치고 멈춰 있었다. 명세 0장대로 **1장을 건너뛰고 4장 C1 부터** 진행했다.

재개 시 커밋 4건이 명세와 일치함을 확인했다 — `a8c2344` `420e821` `d859e44` `f779a68`. 코드는 다시 cherry-pick 하지 않았다.

---

## 1. 씬 작업 — C1·C2

`Assets/Main/Main_Scene.unity` 를 **에디터로만** 편집했다(텍스트 편집 없음). Unity MCP `CrimeScene@8d79f934fce3cecd`.

### 1-1. C1 — 안내 문구 `TMP_Text` 필수 연결 → **충족**

`InterUI/InterPanel` 아래에 **새 오브젝트 2개**를 만들었다.

| 새 오브젝트 | 연결된 `Inter_UI` 필드 | 화면 위치 (1920×1080 기준) | 스타일 |
|---|---|---|---|
| `SessionInfoText` | `sessionInfoText` | x 1090..1450, y 640..700 (BpmPanel 바로 아래) | 흰색 30pt, 좌측 정렬 |
| `SessionNoticeText` | `noticeText` | x 800..1450, y 560..636 (그 아래) | 노란색(1, 0.85, 0.3) 30pt, 기본 비활성 |

- 폰트는 둘 다 `Assets/Jeong/Font/PRETENDARD-BLACK SDF`(한글 포함). 머티리얼은 기존 TMP 와 같은 것을 공유
- `raycastTarget = false`, `enableWordWrapping = true`
- **배경 `Image` 는 의도적으로 두지 않았다.** `Inter_UI.ClearNotice()` 는 `noticeText.gameObject` 를 `SetActive(false)` 하므로, 배경을 별도 오브젝트로 두면 텍스트만 사라지고 배경이 빈 채로 남는다(S3 6-1). 한 오브젝트에 `Image` 와 `TextMeshProUGUI` 를 함께 붙일 수도 없다(둘 다 `Graphic`)

함께 연결한 것:

| 컴포넌트 | 필드 | 연결 대상 |
|---|---|---|
| `Inter_UI` | `sendButton` | 기존 `InterUI/InterPanel/Scroll View/InputArea/SendButton` (신설 아님) |
| `Inter_Manager` | `chatManager` | `ChatManager` 컴포넌트 (명시 연결) |

`noticeDuration` 은 기본값 `4` 를 유지했다.

### 1-2. C2 — 기존 `NoticeBox` 재사용 금지 → **충족**

기존 `InterUI/InterPanel/NoticeBox` 와 그 자식 `Text (TMP)` 는 **건드리지 않았다.** 에디터에서 소유 관계를 재확인했다.

```
ItemInventoryManager.noticeBoxObject : NoticeBox   (GameObject 30756)
ItemInventoryManager.noticeText      : Text (TMP)  (Component 31552)
Inter_UI.noticeText                  : SessionNoticeText   (신설)
```

겹치는 참조가 없으므로 `ItemInventoryManager.HideNotice()` 가 심문 잠금 사유를 지우는 일은 없다.

### 1-3. 부수 확인 (S3 6-4)

씬의 `SuspectEntrance` 5개 `suspectId` 가 전부 서버 ID 로 채워져 있다 — `director`(indian office woman), `reporter`(Ch31_nonPBR), `beautiful`(dancer07), `swan`(Ch22_nonPBR), `screening`(Male Standing Pose).

---

## 2. 통합 중 발견해 되돌린 것 — 플레이어 활성 상태

메인 작업 트리에 **2026-09-15 17:50 부터 커밋되지 않은 변경 4줄**이 남아 있었다. 이번 라운드와 무관한 진행 중 상태다.

| 오브젝트 | 남아 있던 값 | 기준 상태 |
|---|---|---|
| `Player (Interrogation)` | 비활성 | **활성** |
| `Player (Office)` | 활성 | **비활성** |
| `Office Room ` | 활성 | **비활성** |
| `Office Room /INTERACTION` | 활성 | **비활성** |

**이 상태로는 심문이 열리지 않는다.** `Inter_Manager.player`·`playerController` 가 `Player (Interrogation)` 을 참조하는데 그것이 비활성이면 `MoveToSeatRoutine` 이 아래 예외에서 멈추고 `isPlayerSeated` 가 계속 `false` 라 심문 UI 가 열리지 않는다.

```
UnassignedReferenceException:
The variable cameraTransform of PlayerController has not been assigned.
```

경과:

1. 처음에는 사용자 승인을 받아 그대로 안고 커밋했다 (`eda615f`)
2. 브레인 판단으로 **되돌려서 커밋**했다 (`f4c78c8`). 되돌리기도 에디터로 했다
3. 원래 토글 상태가 필요하면 `eda615f` 에 보존돼 있다 (원격에도 푸시됨)

> **브레인에 넘김.** 오프닝 구조 정리(항목 V)에서 `Player (Office)` 를 켜는 방향으로 간다면 `Inter_Manager` 의 플레이어 참조를 함께 손봐야 한다. 그대로 켜면 위 예외가 모두에게 재현된다.

---

## 3. Play Mode 검증 — C3

- 서버 초기화: `POST /api/reset-tension` 을 `beautiful`·`director`·`reporter`·`screening`·`swan` 5명에게 각각 전송, 전부 200
- 대상 용의자: **`director`** (기본값 `beautiful` 이 아닌 쪽을 골라 ID 선택 경로도 함께 확인)
- 구동 방식: Play Mode 에서 실제 메서드 경로로 진행 — `ChatManager.SetCurrentSuspect` → `Inter_Manager.StartInterrogation` → `SuspectEntrance.TriggerWalkToChair` → (착석) → `ChatManager.OnClickSend` / `SelectItemForAttack`. 배경 에디터에는 키 입력을 주입할 수 없어 UI 클릭 대신 같은 메서드를 직접 호출했다

### 3-1. 시나리오 1 — **통과**

| 확인 | 결과 |
|---|---|
| 착석 후 세션 자동 개설 | `심문 세션 시작: director / 이어받기=False / 사용한 세션 1 (남은 세션 1) / 남은 질문 8 / 남은 증거 2` |
| 초기 표시 | `SessionInfoText` = **`남은 질문 8 · 남은 증거 2`** |
| 질문 1회 후 | `QuestionsLeft` 8 → **7**, 표시 **`남은 질문 7 · 남은 증거 2`**, 입력 잠기지 않음 |

### 3-2. 시나리오 3 — **통과** (이 라운드의 핵심)

질문 8회를 순서대로 보냈고, **8번째 답변 직후** 아래 상태가 됐다. 9번째를 시도할 필요가 없었다.

```
Q=0  E=2  IsInputLocked=True
inputLockReason          = '이 세션의 질문을 모두 사용했습니다.'
SessionInfoText          = '남은 질문 0 · 남은 증거 2'
SessionNoticeText (활성) = '이 세션의 질문을 모두 사용했습니다.'
UserInputField.interactable = False
SendButton.interactable     = False
```

- **통신 에러 문구가 아니다.** 명세 8장 시나리오 3 의 판정 기준(브레인 정정판)을 충족한다
- 잠금 사유가 용의자 말풍선이 아니라 **안내 영역**에 떴다 — 명세 2장 규칙 4 충족. C1 연결이 실제로 동작한다
- 전송 버튼까지 비활성이 됐다 — `sendButton` 연결이 동작한다

### 3-3. 시나리오 6 — **통과**

세션 2를 새로 연 상태(Q=8, E=2)에서 증거 `loan_contract` 를 제출했다.

| 회차 | 결과 | Q | E |
|---|---|---|---|
| 1차 | `[증거 판정] evidenceValid=True` | 8 → **7** | 2 → **1** |
| 2차 (같은 증거) | `[증거 거절] reason=ITEM_ALREADY_USED` | **7 유지** | **1 유지** |

**질문 수가 줄지 않는다.** 안내 문구는 `noticeDuration = 4` 초 뒤 자동으로 지워져 폴링 시점에 이미 사라져 있었다. 표시 자체를 확인하려고 3차 제출에서 **런타임 인스턴스의** `noticeDuration` 만 일시적으로 `0` 으로 두었다(씬 값은 `4` 그대로, 확인 후 복원).

```
SessionNoticeText (활성) = '이미 제시한 증거입니다.'
Q=7  E=1  IsInputLocked=False
```

### 3-4. 시나리오 5 — **통과**

세션 2의 남은 질문 7개를 서버 API(`POST /api/chat`, 클라이언트와 같은 엔드포인트)로 소진시켜 `sessions_used=2 / sessions_left=0` 을 만든 뒤, 에디터에서 심문을 닫고 **같은 용의자를 다시 선택**했다.

```
[ChatManager] 심문 세션 시작 거절 (NO_SESSIONS_LEFT):
  {"code":"NO_SESSIONS_LEFT","sessions_used":2,"sessions_left":0, ...}

IsInputLocked=True
inputLockReason          = '이 용의자는 더 이상 심문할 수 없습니다.'
SessionNoticeText (활성) = '이 용의자는 더 이상 심문할 수 없습니다.'
UserInputField.interactable = False
SendButton.interactable     = False
```

### 3-5. 시나리오 4 — **부수 통과** (요구 범위 밖)

시나리오 6 준비 중 심문을 닫고 다시 여는 경로를 탔다. 세션 1 소진 후 재선택 시 **2회차 세션이 정상 시작**됐다 — `사용한 세션 2 (남은 세션 0) / 남은 질문 8 / 남은 증거 2`. `/api/interrogation/end` 는 호출되지 않는다.

---

## 4. 콘솔 — 시나리오 7

Play Mode 시작 직전 콘솔을 비우고, 시나리오를 모두 돌린 뒤 측정했다.

| 구분 | 수 |
|---|---|
| **에러** | **0** |
| 경고 | 14 |

에러 0 은 베이스라인(`main`, 에러 0)과 같다.

**경고 14건은 베이스라인과 직접 비교할 수 없다.** S3 가 잰 `main` 기준 0/0 은 **Play Mode 에 진입하지 않은 상태**의 값이다(S3 5-3). 14건 전부 `Debug.LogWarning` 으로 찍은 **정보성 로그**이고 출처는 아래와 같다.

| 출처 | 건수 | 이번 변경과의 관계 |
|---|---|---|
| `Assets/Sleepyeon/SourceCode/CanvasMouseController.cs` (`[UI 수사 모드]`·`[인게임 모드]`) | 8 | 기존 코드 |
| `Assets/Jeong/Scripts/Inter_Manager.cs` (`… 심문 UI를 오픈합니다`) | 3 | 기존 코드 |
| `Assets/Jiho/Scripts/ItemSlot.cs` (`[fire extinguisher] 아이콘을 찾을 수 없어…`) | 1 | 기존 코드. 알려진 문제 D (UNITY-195) |
| `Assets/Jiho/Scripts/SuspectManager.cs` (`[배치 완료] 5개의 프리팹…`) | 1 | 기존 코드 |
| **`Assets/Jeong/Scripts/ChatManager.cs` (`심문 세션 시작 거절 (NO_SESSIONS_LEFT)`)** | **1** | **이번 변경. 시나리오 5 의 의도된 동작** |

**이번 변경이 새로 만든 경고는 1건이고 의도된 거절 로그다.** 나머지 13건은 `main` 에서도 Play Mode 에 들어가면 뜬다. 정확한 Play Mode 베이스라인이 필요하면 `main` 에서 같은 절차를 한 번 더 돌려야 한다 — 이번에는 출처 분류로 대신했다.

---

## 5. 이월 — 이번에 고치지 않은 것

### 5-1. 명세 5장의 S3 관찰 3건

- **D1**: `BeginSession` 중복 가드가 대상 ID 를 보지 않아, 요청 처리 중 다른 용의자가 착석하면 그 세션이 안 열린다. 심문을 다시 열면 복구된다. 이번 Play Mode 에서는 한 번에 한 용의자만 착석시켜 재현되지 않았다
- **D2**: 재오픈 시 서버 응답 전까지 입력이 잠깐 열려 있다. 전송해도 `/api/chat` 409 로 수습된다
- **D3**: 증거 거절 시 `ClearSelectedItem()` 이 대기 중 새로 첨부한 증거를 지운다. 명세 4-6 이 요구한 동작이다

### 5-2. 이번에 새로 관찰한 것

- **N1. 세션 소진 잠금 뒤 `QuestionsLeft`·`EvidenceLeft` 가 직전 세션 값으로 남는다.** 시나리오 5 에서 잠긴 직후 프로퍼티는 `Q=7 E=1`(직전 세션 잔값)이었다. 화면의 `SessionInfoText` 는 `UpdateSessionInfo(-1, -1)` 로 **빈 문자열**이라 잘못된 수치가 보이지 않고, 입력도 잠겨 있어 오동작으로 이어지지 않는다. 내부 상태만 낡는다
- **N2. `Run In Background` 가 꺼져 있으면 MCP 로 Play Mode 검증을 할 수 없다.** 에디터 창 포커스가 빠지면 에디터가 멈추고(`Time.timeSinceLevelLoad` 가 진행하지 않는다) MCP 브리지도 끊긴다. 이번에 이 문제로 에디터가 한 번 종료됐다. 사용자가 로컬에서 켜서 해결했다. `ProjectSettings` 는 편집 금지 경로이므로 **커밋하지 않고** 검증하는 사람이 각자 켠다
- **N3. Play Mode 후 `Assets/Jeong/Font/PRETENDARD-BLACK SDF.asset` 이 더러워진다 (+28/−5).** 폰트 아틀라스가 동적(Dynamic)이라 `SessionInfoText` 의 가운뎃점 `·`(U+00B7)을 런타임에 추가하고 에셋에 저장했다. 명세 `## 편집 허용 파일` 이 아니어서 **커밋하지 않았다.** 동적 아틀라스라 커밋하지 않아도 동작에는 영향이 없지만, 누구든 Play Mode 로 이 표시를 띄우면 같은 변경이 다시 생긴다. 브레인 판단 사항: (a) 다음 라운드에 이 글리프를 넣어 커밋, (b) 표시 문구의 `·` 를 `/` 등 아틀라스에 이미 있는 문자로 교체, (c) 그대로 둠

### 5-3. S2 보고서의 사실 오류 (S3 5장)

S2 보고서 5-1 마지막 문단과 5-2 절이 틀렸다(씬 텍스트에서 스크립트 guid 를 세어 프리팹 안 컴포넌트를 0 으로 오판). **보고서 파일은 시점 기록이라 고치지 않았다.** 같은 브랜치의 S3 보고서가 정확히 지목·정정하고 있고, 이번 Play Mode 가 S3 쪽이 맞음을 다시 확인했다(선택·착석·심문 경로가 전부 씬에서 동작했다).

---

## 6. 커밋·PR

### 6-1. 커밋

| 커밋 | 내용 |
|---|---|
| `f779a68` | `[Feat]` 심문 클라이언트 v2 세션 연동 (409 해결) — S2 |
| `d859e44` | `[Docs]` S2 보고서에 인계 정보 추가 |
| `420e821` | `[Docs]` 보고서 5-1 정정: chat_count 이중 기록 아님 |
| `a8c2344` | `[Docs]` S3 검증 보고서 회수 |
| `eda615f` | `[Feat]` 심문 UI 에 세션 안내·남은 횟수 표시 연결 — 씬 |
| `f4c78c8` | `[Fix]` 플레이어·오피스룸 활성 상태를 기준 상태로 되돌림 — 씬 |
| (이 보고서) | `[Docs]` 통합 보고서 |

### 6-2. PR 변경 범위 — 실측값

**`git diff --stat origin/main`(2-dot)은 쓰지 않는다.** `origin/main` 이 그 사이 `1ea6a82`(문서 정리 #116)까지 나가, 2-dot 으로 재면 문서 개편이 되돌리는 diff 로 잡혀 50 files 가 된다. 실제 PR 범위는 **3-dot** 이다. 아래는 이 보고서 커밋 전 값이다.

```
$ git diff --stat origin/main...feat/interrogation-client-v2
 Assets/Jeong/Scripts/ChatManager.cs                 | 363 ++++++++++++++++++++-
 Assets/Jeong/Scripts/Inter_Manager.cs               |  46 +++
 Assets/Jeong/Scripts/Inter_UI.cs                    | 131 ++++++++
 Assets/Main/Main_Scene.unity                        | 277 ++++++++++++++++
 Docs/Reviews/2026-09-16_S2_InterrogationClientV2.md | 230 +++++++++++++
 Docs/Reviews/2026-09-16_S3_InterrogationClientV2.md | 342 +++++++++++++++++++
 6 files changed, 1386 insertions(+), 3 deletions(-)
```

명세 6장의 `4 files/+767/−3` 과 S2 보고서 1장의 `3 files/+537` 은 낡은 값이다. 씬은 순수 추가(+277/−0)다 — 2장의 되돌리기로 기존 줄 수정이 0 이 됐다.

### 6-3. 머지

이 PR 은 `Assets/Main/Main_Scene.unity` 를 포함하므로 **Claude 머지 범위 밖**이다(`CLAUDE.md` 8-4). **사용자가 직접 머지**한다. 이 세션은 머지하지 않았다.

### 6-4. 커밋하지 않은 것

메인 작업 트리에 미커밋으로 남긴 파일 3건. 전부 `## 편집 허용 파일` 에 없다.

- `ProjectSettings/EditorBuildSettings.asset` — `Main_Scene`·`Jiho/Login` 빌드 씬 등록. 브레인 지시로 손대지 않았다 (UNITY-208, 별도 라운드)
- `ProjectSettings/ProjectSettings.asset` — 사용자가 검증용으로 켠 `Run In Background`. 로컬 전용 (N2)
- `Assets/Jeong/Font/PRETENDARD-BLACK SDF.asset` — Play Mode 중 동적 아틀라스에 `·` 글리프 추가 (N3)

---

## 7. Jira (워크플로 5단계)

| 이슈 | 처리 | 근거 |
|---|---|---|
| **UNITY-196** | **완료** 로 변경 | 이 보고서 `Docs/Reviews/2026-09-16_Integration_InterrogationClientV2.md` |

- 상태 변경은 **머지 후** 적용한다. 사용자가 직접 머지하므로 머지 확인 뒤 Jira 세션에 전달한다
- UNITY-196 은 계획 v6 에서 2주차 항목이었으나 앞당겨 처리됐다. **스프린트 336 으로 옮길지는 사용자 확인 후 결정한다**(브레인이 묻는다)

---

## 8. 문서 영향 (워크플로 6단계)

이번 변경으로 **사실이 달라진 문서**다. 갱신은 브레인이 한다.

| 문서 | 달라진 사실 |
|---|---|
| `Docs/206_server.md` 7장 알려진 문제 **B** | "클라이언트가 409 를 통신 에러로 표시" → **해결.** 8번째 답변 직후 `이 세션의 질문을 모두 사용했습니다.`, 세션 소진 시 `이 용의자는 더 이상 심문할 수 없습니다.` 를 안내 영역에 표시하고 입력을 잠근다 (3-2·3-4) |
| `Docs/201_common.md` 3장 통합 씬 구성 | `InterUI/InterPanel` 아래 `TMP_Text` 2개 신설 — `SessionInfoText`(남은 질문·증거), `SessionNoticeText`(안내·잠금 사유). `Inter_UI.sessionInfoText`·`noticeText`·`sendButton`, `Inter_Manager.chatManager` 연결 추가. `InterPanel/NoticeBox` 는 계속 `ItemInventoryManager` 전용 |
| `Docs/201_common.md` 7장 MCP 절차 | **추가.** Play Mode 검증 전 `Run In Background` 를 켠다. 꺼져 있으면 에디터 포커스가 빠질 때 에디터가 멈추고 MCP 가 끊긴다. `ProjectSettings` 는 커밋하지 않고 각자 로컬에서 켠다 (N2) |
| `Docs/202_interrogation.md` | `ChatManager` 공개 API 추가 — `BeginSession(string)`, `QuestionsLeft`, `EvidenceLeft`, `IsInputLocked`. `Inter_UI` 추가 — `UpdateSessionInfo(int,int)`, `SetInputLocked(bool,string)`, `ShowNotice(string):bool`, `HasNoticeTarget`, `IsInputLocked`. `Inter_Manager` 추가 — `chatManager` 필드, 착석 시 `BeginInterrogationSession()`. `/api/interrogation/end` 는 호출하지 않는다 |
| `Docs/SUMMARY.md` 구현 현황 | "심문 클라이언트 v2 연동 진행 중" → **완료** (Play Mode 시나리오 1·3·4·5·6 통과, 콘솔 에러 0) |

---

## 9. 정리

명세 9장의 정리 대상. **머지 전이라 아직 지우지 않았다.** 머지 확인 후 처리한다.

| 대상 | 처리 |
|---|---|
| 워크트리 `.claude/worktrees/sharp-visvesvaraya-64c8d3` | 머지 후 제거 |
| 워크트리 `.claude/worktrees/zen-satoshi-3227a2` | S3 보고서 회수 완료(`a8c2344`). 머지 후 제거 |
| 워크트리 `.claude/worktrees/s3-verify-64c8d3` | 머지 후 제거 |
| 로컬 브랜치 `claude/sharp-visvesvaraya-64c8d3` | 머지 후 제거 |
| 머지된 `docs/*` 브랜치 | 머지 후 제거 |

Unity `Library` 장경로로 `git worktree remove` 가 실패하면 경로를 모아 사용자에게 수동 삭제를 요청한다.

메인 작업 트리는 현재 `feat/interrogation-client-v2` 에 있다. 머지 후 `main` 으로 돌려 `git pull --ff-only` 로 맞춘다. **그때까지 사용자는 메인 트리에서 커밋하지 않는다**(GitHub Desktop 포함).
