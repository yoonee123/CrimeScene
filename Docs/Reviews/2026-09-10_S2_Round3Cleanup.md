# S2 보고서: 라운드 3 정리 — 기립 미끄러짐 수정 및 잔여 정리 (Round3_Cleanup)

- 세션: `[S2 라운드3 정리] 기립 미끄러짐 수정 및 잔여 정리`, 2026-09-10
- 입력: `CLAUDE.md` (2장 S2 규칙, 6-5 코딩 규약), `Docs/Specs/Round3_Cleanup.md` 전체 (docs-round2-spec 워크트리)
- 기준 코드: 워크트리 HEAD `f17a2e0` (main). `git log --oneline -3` 에 `72bd576 Merge pull request #60 from yoonee123/feat/round2-suspect-binding-uifocus` 가 포함되어 d4acfa4 를 이미 담고 있음. `Assets/Jeong/Scripts/UIFocus.cs` 존재 확인.
- 상태: 구현 완료, 배치모드 컴파일 error 0 / warning CS 0. **커밋·푸시하지 않음** (워크트리에 변경만 남김).
- 변경 파일: `Assets/Jeong/Scripts/SuspectEntrance.cs`, `Inter_UI.cs`, `ChatManager.cs`, `Inter_Manager.cs` 4개뿐. 씬·프리팹·애니메이션 컨트롤러·다른 폴더·`PlayerController.cs`·`UIFocus.cs` 는 손대지 않음. 인스펙터 연결 변경 없음.

---

## 1. 항목별 변경 요약 (줄 번호는 변경 후 기준)

### B-8. 기립 미끄러짐 (`SuspectEntrance.cs`) — 최우선

| 위치 | 변경 |
|---|---|
| `:16` | "기립·퇴장 설정" 헤더 아래에 `public string sitToStandStateName = "Sit to Stand";` 추가 (파일 관례대로 `public string`, `standToSitStateName` 바로 다음 줄) |
| `:308` | `WaitForStandUp()` XML 주석의 앉은 상태 목록에 `Sit to Stand` 추가 (동작 변경 없음, 사실 정정) |
| `:347-353` | `IsInSittingState()` 가 `sitToStandStateName` 도 앉은 상태로 판정. 기존 두 상태와 같은 방식으로 `IsName(name)` 과 `IsName($"Base Layer.{name}")` 두 형태 모두 검사. 한 줄 주석 추가 |

- `WaitForStandUp()` 본문은 바꾸지 않았다. 결과 흐름: `isSitting=false` → 2프레임 뒤 `IsInTransition(0)` 이 true 라 강제 크로스페이드 경로를 타지 않음 → `while (IsInTransition || IsInSittingState())` 가 `Sit to Stand` 재생(약 1.75s) 이 끝나 `Idle` 로 넘어갈 때까지 대기 (`standUpTimeout` 3s 이내) → 그 뒤 `LeaveChairRoutine` 이 `isWalking=true` 로 걷기 시작.
- 컨트롤러에 `Sit to Stand` 가 없는 프로젝트: 2프레임 뒤 `!IsInTransition && IsInSittingState()` 가 그대로 참이므로 기존 폴백(`Idle` 크로스페이드) 이 동작한다. `IsName` 이 존재하지 않는 상태 이름에 대해 false 를 돌려주므로 추가 검사는 무해하다.

### B-7. `SuspectId` 주석 정정 (`SuspectEntrance.cs`)

| 위치 | 변경 |
|---|---|
| `:35` | `[Tooltip]` 에 "Main_Scene 에서는 이 컴포넌트가 모델 오브젝트(dancer 등)에 붙어 있으므로 반드시 입력한다" 추가 |
| `:40-44` | XML 주석에서 "용의자 오브젝트 이름이 이미 swan/reporter/…" 문장을 삭제하고, 모델 오브젝트 호스트이므로 반드시 인스펙터에 suspect_id 를 입력한다는 취지로 정정 |

### B-2. `Inter_UI` 커서 조작 제거 (`Inter_UI.cs`)

| 위치 | 변경 |
|---|---|
| `SetupInterrogationUI` (`:57` 직후) | `Cursor.lockState = None; Cursor.visible = true;` 2줄과 그 주석("🖱️ … 커서를 해제") 삭제. `UpdateBPM` 호출과 입력창 포커스(`:60-63`, `ActivateInputField`) 는 그대로 |
| `HideUI` (`:78` 직후) | `Cursor.lockState = Locked; Cursor.visible = false;` 2줄과 주석("다시 인게임 … 커서 숨김") 삭제. `StopBpmRoutine/StopHeartBeat` 는 그대로 |

- 파일 diff 는 삭제 8줄뿐 (추가 0줄).

### B-3. 퇴장 중 응답 무시 (`ChatManager.cs`)

| 위치 | 변경 |
|---|---|
| `ApplySuspectEmotion` `:487-492` | `boundSuspect.SuspectId != currentSuspectId` 경고 검사 다음, `suspectAnimator == null` 검사 앞에 `if (!boundSuspect.IsSeated)` 가드 추가. `Debug.Log` (경고 아님) 1줄: `용의자가 착석 상태가 아니어서 감정 애니메이션({emotion})을 건너뜁니다` 후 return |

- 검사 순서는 명세대로 `boundSuspect == null` → `SuspectId != currentSuspectId` → `!IsSeated` (신규) → `suspectAnimator == null`.
- `IsSeated` 는 `SuspectEntrance.isArrived` 를 그대로 노출하므로 걸어오는 중(미착석)과 퇴장 중(`LeaveChairRoutine` 이 `isArrived=false` 로 내린 뒤) 모두 건너뛴다. 퇴장 루틴에서 `isArrived=false` 는 `WaitForStandUp` 이 끝난 직후(`SuspectEntrance.cs:249`) 에 내려가므로, 기립 애니메이션 재생 중에 도착한 응답은 여전히 적용될 수 있다. 이때는 루틴 첫 줄이 상체 레이어 가중치를 0 으로 내린 상태라 화면에는 보이지 않는다 (S3 B-3 분석과 동일). 명세가 `IsSeated` 를 지정했으므로 그대로 따랐다.

### B-4. 심문 종료 후 BPM 갱신 생략 (`ChatManager.cs`)

| 위치 | 변경 |
|---|---|
| `HandleServerResponse` `:420-425` | `UpdateBPM` 호출 조건을 `interrogationUI != null && interrogationUI.mainPanel != null && interrogationUI.mainPanel.activeInHierarchy` 로 확장. 조건 불충족 시 로그 없이 조용히 건너뜀. 설명 주석 1줄 추가 |

- 말풍선 표시(`ShowOrUpdateAiBubble`), 기록 저장, 이벤트 발행은 그대로. `Inter_UI.UpdateBPM` 자체는 바꾸지 않았다.

### B-6. `Inter_Manager.OnDisable` (`Inter_Manager.cs`)

| 위치 | 변경 |
|---|---|
| `:82-91` | `OnEnable` 바로 뒤에 `OnDisable()` 추가. `isInterrogating` 이면 `Debug.LogWarning("[Inter_Manager] 심문 진행 중 비활성화되어 조작 차단을 해제합니다.")` 후 `UIFocus.Release(this)`. 상태 플래그는 건드리지 않음 |

- `UIFocus.Release` 는 쥐고 있지 않은 소유자에 대해 무해(참조 카운트 방식)하므로 심문 중이 아닐 때도 무조건 호출한다.

### B-9. 바인딩 교체 시 `EmotionIndex` 초기화 (`ChatManager.cs`)

| 위치 | 변경 |
|---|---|
| `BindSuspect` `:185` | 이전 애니메이터의 `SetBool("IsTalking", false)` 바로 아래에 `SetFloat("EmotionIndex", 0f)` 추가 |
| `:170` | 메서드 설명 주석에 EmotionIndex 초기화 언급 추가 |

---

## 2. `Cursor.` grep 결과

```
$ grep -n "Cursor\." Assets/Jeong/Scripts/*.cs
Assets/Jeong/Scripts/PlayerController.cs:68:            Cursor.lockState = CursorLockMode.Locked;
Assets/Jeong/Scripts/PlayerController.cs:69:            Cursor.visible = false;
Assets/Jeong/Scripts/PlayerController.cs:73:            Cursor.lockState = CursorLockMode.None;
Assets/Jeong/Scripts/PlayerController.cs:74:            Cursor.visible = true;
```

4줄 모두 `PlayerController.SetCursorLock(bool)` (`:64-76`) 본문 안이다. Jeong 폴더에서 커서를 만지는 곳은 이 메서드 하나뿐이다 (명세 2-3 충족).

---

## 3. 배치모드 컴파일 결과 (원문 요약)

- 명령:
  ```
  "C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe" -batchmode -quit -nographics
    -projectPath C:\Unity\Workspace\CrimeScene\.claude\worktrees\keen-franklin-417720
    -logFile C:\Unity\Workspace\CrimeScene\.claude\worktrees\keen-franklin-417720\Logs\s2_compile.log
  ```
- 종료 코드 0. 로그 22,467줄.

| 항목 | 결과 |
|---|---|
| `grep -c "error CS"` | **0** |
| `grep -c "warning CS"` | **0** (기준: 라운드 2 S3 리뷰 a-2 의 0 → 증가 없음) |
| 컴파일 | `[716/672] Csc Library/Bee/artifacts/1900b0aE.dag/Assembly-CSharp.dll (+2 others)` → `*** Tundra build success (8.19 seconds), 619 items updated, 672 evaluated` → `AssetDatabase: script compilation time: 9.327464s` |

- C# 외 로그 (변경과 무관, 라운드 2 S3 보고서와 동일 노이즈): `File 'indian office woman' has animation import warnings.`, `File 'dancer07' has an invalid Avatar Rig Configuration` (Jeong/Model 의 obj), `ImportFBX Warnings: Can't import normals …`, URP 셰이더 `fallback shader 'Hidden/Universal Render Pipeline/FallbackError' not found` 및 `WARNING: Shader Unsupported` 반복 (nographics 환경).
- 배치모드가 `.vscode/settings.json`, `ProjectSettings/ShaderGraphSettings.asset` 을 수정했으므로 `git checkout --` 로 되돌렸다. 되돌린 뒤 `git status --short` 는 Jeong 스크립트 4개뿐.

---

## 4. 택한 가정

1. B-8 의 `WaitForStandUp()` XML 주석(`:308`) 에 `Sit to Stand` 를 추가한 것은 명세가 명시하지 않았으나 `IsInSittingState()` 변경으로 주석이 사실과 어긋나게 되어 함께 고쳤다. 동작 변경 없음. 불필요하면 통합 시 제외해도 된다.
2. B-3 가드는 명세대로 `IsSeated` 만 본다 (`IsMoving` 은 보지 않음). 착석 후 `IsMoving` 은 항상 false 이고, 퇴장 루틴에서는 `isArrived=false` 시점부터 건너뛰므로 실질 차이는 기립 애니메이션 재생 중(약 2s) 뿐이며 그동안은 상체 레이어 가중치가 0 이다.
3. B-6 의 `UIFocus.Release(this)` 는 `isInterrogating` 여부와 무관하게 호출한다. `UIFocus.Release` 가 미소유 상태에서 안전하다는 것은 라운드 2 의 `Inter_Manager.Start` 가 이미 같은 방식으로 호출하고 있음을 근거로 했다.
4. B-4 의 가드는 `Inter_Manager.IsInterrogating` 이 아니라 명세 2-5 가 지정한 `mainPanel.activeInHierarchy` 를 썼다 (S3 B-4 제안과 다르지만 명세가 우선).
5. 기준 코드 확인: `git log --oneline -3` 에 d4acfa4 자체는 없지만 PR #60 머지 커밋 `72bd576` 이 포함되어 있어 `git merge` 를 실행하지 않았다 (명세 "#60 이 main 에 머지됐다면 origin/main 기준").

---

## 5. 확인하지 못한 것 (S3 / 통합 몫)

- Play Mode 전체 (워크트리에는 Unity 에디터·MCP 가 없음). 명세 4장 항목:
  1. 닫기 → 용의자가 완전히 일어선 뒤 걷기 시작 (이동 시작 시각 1.9s 이후), "컨트롤러에 기립 전이가 없어 Idle 상태로 강제 전이" 로그 없음.
  2. 심문 중 커서 표시·종료 후 잠김이 라운드 2 와 동일, 패널 표시 직후 입력창 포커스 유지 (B-2 회귀 없음).
  3. 질문 직후 닫기 → 응답 도착 시 "착석 상태가 아니어서" 또는 "바인딩된 용의자가 없어" 로그, 종료 후 `bpmText` 값 불변 (BPM 코루틴 재시작 없음).
  4. 종료 후 `UIFocus.Count == 0`.
- `Suspect.controller` 에 `Sit to Stand` 상태가 실제로 `Base Layer` 에 그 이름으로 존재하는지는 통합 보고서 4장 기술을 믿었고 컨트롤러 YAML 을 열어 재확인하지 않았다. 이름이 다르면 인스펙터 `sitToStandStateName` 으로 맞추면 된다 (씬·프리팹 변경 없이 기본값이 통용되는 것이 전제).

---

## 6. 워크트리와 diff

- 워크트리 절대 경로: `C:\Unity\Workspace\CrimeScene\.claude\worktrees\keen-franklin-417720` (브랜치 `claude/keen-franklin-417720`, HEAD `f17a2e0`)
- `git diff --stat`:
  ```
   Assets/Jeong/Scripts/ChatManager.cs     | 13 +++++++++++--
   Assets/Jeong/Scripts/Inter_Manager.cs   | 11 +++++++++++
   Assets/Jeong/Scripts/Inter_UI.cs        |  8 --------
   Assets/Jeong/Scripts/SuspectEntrance.cs | 15 ++++++++++-----
   4 files changed, 32 insertions(+), 15 deletions(-)
  ```
