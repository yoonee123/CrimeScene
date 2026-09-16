# 명세: 라운드 3 — 기립 미끄러짐 수정 및 라운드 2 잔여 정리 (Round3_Cleanup)

- 작성: `[브레인] CrimeScene` 세션, 2026-09-10
- 상태: **확정.** 사용자 지시 "다음 라운드를 먼저 정리하고 그 다음 하네스" (2026-09-10). ⚠ 는 없다. 명세 밖의 판단이 필요하면 S2 는 임의로 정하지 말고 보고서에 가정으로 적는다.
- 근거: `Docs/Reviews/2026-09-10_S3_round2_review.md` (b)절 B-2~B-7, `Docs/Reviews/2026-09-10_Integration_round2.md` 4장·7장 (B-8, EmotionIndex 잔존).
- 범위: **`Assets/Jeong/Scripts/` 4개 파일만** — `SuspectEntrance.cs`, `Inter_UI.cs`, `ChatManager.cs`, `Inter_Manager.cs`. 씬·프리팹·애니메이션 컨트롤러·다른 폴더는 수정하지 않는다. 인스펙터 연결 변경은 없다.
- 기준 코드: PR #60 브랜치 `feat/round2-suspect-binding-uifocus` (d4acfa4). S2 워크트리가 이 커밋을 포함하는지 시작 시 확인한다 (`git log --oneline -1` 에 d4acfa4 또는 그 뒤 main 머지 커밋). #60 이 main 에 머지됐다면 origin/main 기준.
- 공통 규칙은 `C:\Unity\Workspace\CrimeScene\CLAUDE.md`.

---

## 1. 현재 상태 (d4acfa4 기준, 사실)

| # | 위치 | 사실 |
|---|---|---|
| B-8 | `SuspectEntrance.cs` `IsInSittingState()` (약 340~349행) | `Sitting Idle`, `Stand to Sit` 두 상태만 "앉은 상태"로 본다. PR #60 이 추가한 `Sit to Stand`(역재생 1.75s) 상태가 빠져 있어 `WaitForStandUp()` 이 전이 직후(0.26s) 반환 → `LeaveChairRoutine` 이 걷기를 시작 → 일어나는 자세로 약 5.3 유닛 미끄러짐 (통합 보고서 4장 로그) |
| B-7 | `SuspectEntrance.cs` 40~41행 주석 | "Main_Scene 의 용의자 오브젝트 이름이 이미 swan/reporter/…" 는 사실과 다름. 실제 호스트는 모델 오브젝트(dancer 등)이며 `suspectId` 를 인스펙터에 입력해 쓴다 |
| B-2 | `Inter_UI.cs` `SetupInterrogationUI` (약 57~58행), `HideUI` (약 83~84행) | `Cursor.lockState/visible` 직접 조작 4줄. `PlayerController.Update` 가 `IsBlocked` 로 매 프레임 덮어쓰므로 1프레임 깜빡임만 남고 기능상 무의미 |
| B-3 | `ChatManager.cs` `ApplySuspectEmotion` | 바인딩된 용의자가 퇴장 중(`IsMoving`, 미착석)이어도 `IsTalking/EmotionIndex` 를 설정. 상체 레이어 가중치 0 이라 보이진 않음 |
| B-4 | `ChatManager.cs` `HandleServerResponse` (약 419~423행) | 심문 종료 후 도착한 응답도 `interrogationUI.UpdateBPM` 을 호출해 BPM 코루틴이 재시작됨 (패널은 숨겨져 있어 보이지 않음, 코루틴만 잔류) |
| B-6 | `Inter_Manager.cs` | `OnEnable` 은 있으나 `OnDisable` 이 없음. 심문 도중 비활성·파괴되면 `UIFocus` 소유가 남아 `PlayerController.IsBlocked` 가 true 로 고정될 수 있음 (현재 흐름엔 그런 경로 없음) |
| B-9 | `ChatManager.cs` `BindSuspect` (약 172~190행) | 바인딩 교체·해제 시 이전 애니메이터의 `IsTalking` 만 false 로 내리고 `EmotionIndex` 는 그대로 남음 (통합 보고서 7장 관찰, 무해) |
| B-5 | `CanvasMouseController` (Sleepyeon) | `InterUI` 가 항상 켜진 루트라 `OnEnable` 이 `isUIActive=true` 를 넣고 `PlayerController.Start` 가 되돌리는 순서 의존. **이번 범위 밖, 팀 전달** (`204_rooms_notebook.md` 4장) |

---

## 2. 요구 동작과 수정 지침 (확정)

### 2-1. B-8 기립 미끄러짐 (`SuspectEntrance.cs`) — 최우선

- 새 인스펙터 필드를 "기립·퇴장 설정" 헤더 아래에 추가한다. 이 파일의 상태 이름 필드는 모두 `public string` 이므로 파일 관례를 따른다:
  ```csharp
  public string sitToStandStateName = "Sit to Stand";
  ```
- `IsInSittingState()` 가 `sitToStandStateName` 도 앉은 상태로 본다 (`IsName(name)` 과 `IsName($"Base Layer.{name}")` 두 형태 모두, 기존 두 상태와 같은 방식).
- `WaitForStandUp()` 의 흐름은 바꾸지 않는다. 결과적으로: `isSitting=false` → 2프레임 뒤 전이 중(`IsInTransition`)이므로 강제 크로스페이드 경로를 타지 않음 → `Sit to Stand` 재생이 끝나 `Idle` 로 넘어갈 때까지 대기(약 2.0s, `standUpTimeout` 3s 이내) → 그 뒤 걷기 시작.
- 컨트롤러에 `Sit to Stand` 가 없는 프로젝트(개인 테스트 씬 등)에서는 기존 폴백(2프레임 뒤 `Idle` 크로스페이드)이 그대로 동작해야 한다.
- 수락 기준: Play Mode 닫기 시 용의자가 **제자리에서 완전히 일어선 뒤** 걷기 시작. 통합 보고서 4장의 관찰 로그 방식(닫기 직후부터 상태·위치 샘플링)으로 이동 시작 시각이 1.9s 이후인지 확인.

### 2-2. B-7 주석 정정 (`SuspectEntrance.cs`)

- `SuspectId` 의 XML 주석을 사실대로 고친다: "인스펙터 값이 비어 있으면 gameObject.name 을 쓴다. Main_Scene 에서는 이 컴포넌트가 모델 오브젝트(dancer 등)에 붙어 있으므로 반드시 인스펙터에 suspect_id 를 입력한다." 취지. `[Tooltip]` 도 같은 취지로.

### 2-3. B-2 `Inter_UI` 커서 조작 제거 (`Inter_UI.cs`)

- `SetupInterrogationUI` 의 `Cursor.lockState = None; Cursor.visible = true;` 2줄과 `HideUI` 의 `Cursor.lockState = Locked; Cursor.visible = false;` 2줄을 삭제한다. 관련 주석("🖱️ … 커서를 해제", "다시 인게임 … 커서 숨김")도 삭제한다.
- 입력창 포커스(`chatInputField.ActivateInputField()`)와 나머지 로직은 그대로.
- 이로써 Jeong 폴더에서 `Cursor.` 를 만지는 곳은 `PlayerController.SetCursorLock` 하나여야 한다 (grep 으로 확인해 보고서에 적는다).

### 2-4. B-3 퇴장 중 응답 무시 (`ChatManager.cs`)

- `ApplySuspectEmotion` 에서 `boundSuspect != null` 이지만 `!boundSuspect.IsSeated` 이면 애니메이션을 건너뛰고 로그 1줄 (`Debug.Log`, 경고 아님): "용의자가 착석 상태가 아니어서 감정 애니메이션(…)을 건너뜁니다".
- 근거: 걸어오는 중·퇴장 중에는 `UpperBodyTalk` 가중치가 0 이라 어차피 보이지 않는다. 착석 전 응답은 드물고(입장 6초 vs 응답 3~5초, 질문은 착석 후에만 가능) 눈에 띄는 변화는 없다.
- 기존 검사 순서: `boundSuspect == null` → `SuspectId != currentSuspectId` (경고) → **`!IsSeated` (신규)** → `suspectAnimator == null`.

### 2-5. B-4 심문 종료 후 BPM 갱신 생략 (`ChatManager.cs`)

- `HandleServerResponse` 의 `UpdateBPM` 호출을 심문 패널이 보일 때만 하도록 가드한다: `interrogationUI.mainPanel != null && interrogationUI.mainPanel.activeInHierarchy`. 아니면 로그 1줄 없이 조용히 건너뛴다 (말풍선·기록 저장은 그대로).
- `Inter_UI.UpdateBPM` 자체는 바꾸지 않는다 (`SetupInterrogationUI` 가 패널 활성 직후 호출하는 경로 보호).

### 2-6. B-6 `Inter_Manager.OnDisable` (`Inter_Manager.cs`)

- `OnDisable()` 을 추가해 `UIFocus.Release(this)` 를 호출한다. `isInterrogating` 등 상태 플래그는 건드리지 않는다 (재활성 시 `OnEnable → UpdatePlayerControlState` 가 UI 상태로 다시 동기화).
- 심문 도중 비활성화되는 경우 경고 로그 1줄: "심문 진행 중 비활성화되어 조작 차단을 해제합니다".

### 2-7. B-9 바인딩 교체 시 `EmotionIndex` 초기화 (`ChatManager.cs`)

- `BindSuspect` 에서 이전 애니메이터의 `IsTalking=false` 를 내리는 자리에서 `SetFloat("EmotionIndex", 0f)` 도 함께 한다. 다른 동작 변화 없음.

---

## 3. 구현 지침 (공통)

- 파일별 변경은 위 항목으로 한정한다. 리팩터링·정리·주석 이모지 제거 등 "김에 하는" 수정을 하지 않는다.
- 새 코드에 이모지 주석 금지, 한국어 주석, 네임스페이스 없음. 코루틴 중지는 핸들.
- 다른 폴더가 쓰는 public 시그니처는 그대로: `SetCurrentSuspect`, `SelectItemForAttack`, `ClearSelectedItem`, `TriggerWalkToChair`, `UpdatePlayerControlState`, `OnClickClose`, `OnClickSend`, `isUIActive`.
- 배치모드 컴파일 error 0 / warning 증가 없음.

---

## 4. 완료 기준

- 변경 파일: `Assets/Jeong/Scripts/SuspectEntrance.cs`, `Inter_UI.cs`, `ChatManager.cs`, `Inter_Manager.cs` 만. 각 파일 diff 가 2장의 해당 항목으로 설명된다.
- 보고서 `Docs/Reviews/<날짜>_S2_Round3Cleanup.md`: 항목별(B-8, B-7, B-2, B-3, B-4, B-6, B-9) 변경 요약과 줄 번호, `grep -n "Cursor\." Assets/Jeong/Scripts` 결과, 컴파일 원문 요약, 택한 가정.
- Play Mode (S3 또는 통합 세션, MCP):
  1. 닫기 → 용의자가 완전히 일어선 뒤 걷기 시작 (B-8). 강제 전이 로그 없음.
  2. 심문 중 커서 표시·종료 후 잠김이 라운드 2 와 동일 (B-2 회귀 없음). 심문 패널이 뜬 직후 입력창 포커스 유지.
  3. 질문 직후 닫기 → 응답 도착 시 "착석 상태가 아니어서" 또는 "바인딩된 용의자가 없어" 로그 중 하나, BPM 코루틴 재시작 없음 (B-3, B-4). 확인 방법: 종료 후 `Inter_UI` 의 BPM 코루틴이 돌지 않는지 (`bpmText` 값이 변하지 않음).
  4. `UIFocus.Count` 종료 후 0.

---

## 5. 팀 전달 (수정하지 않음)

- B-5 (Sleepyeon): `CanvasMouseController` 를 `UIFocus.Acquire/Release` 로 이관하면 로드 순서 의존이 사라진다. `204_rooms_notebook.md` 4장.
- Jiho: `[fire extinguisher]` 아이콘 누락 경고 (통합 보고서 7장). `item_id` 공백 표기 vs `fire_extinguisher` 파일명 (`100_game_design.md` 4.2 ⚠).

---

## 6. 세션 배포 (브레인 메모)

| 세션 | 입력 | 파일 |
|---|---|---|
| `[S2 라운드3 정리]` 1개 | 이 문서 전체 | 4개 파일 |
| `[S3 검증]` | S2 보고서 + 이 문서 4장 | 배치모드 컴파일, 리뷰 |
| `[통합]` | `Integration/Integration_<날짜>.md` (S3 후 브레인 작성). PR #60 머지 후 origin/main 기준으로 진행. 씬·인스펙터 변경 없음 | 패치 적용, MCP Play Mode 4장, PR |

이번 라운드가 끝나면 다음 주제는 하네스 구성(`Docs/Specs/Harness.md`, 사용자 확정 2026-09-10).
