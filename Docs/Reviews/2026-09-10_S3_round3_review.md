# S3 검증 보고서: 라운드 3 정리 (기립 미끄러짐 수정 및 라운드 2 잔여 정리)

- 세션: `[S3 검증] 라운드 3 정리 컴파일·리뷰`, 2026-09-10
- 입력: `CLAUDE.md` (2장 S3, 6-5, 6-7), 명세 `Docs/Specs/Round3_Cleanup.md`, S2 보고서 `keen-franklin-417720/Docs/Reviews/2026-09-10_S2_Round3Cleanup.md`. 참고: `2026-09-10_S3_round2_review.md` (b) B-2~B-7, `2026-09-10_Integration_round2.md` 4장
- 검증 워크트리: `C:\Unity\Workspace\CrimeScene\.claude\worktrees\elegant-wescoff-b0d63e` (브랜치 `claude/elegant-wescoff-b0d63e`, HEAD `f17a2e0` = origin/main, `git merge-base --is-ancestor origin/main HEAD` → 포함)
- 검증 방식: S2 워크트리 diff 를 `git apply` → 배치모드 컴파일 → 합친 코드 기준 정적 리뷰 (명세 2장 항목별 줄 대조, `Suspect.controller` YAML 추적, 씬 파일 grep). Play Mode 는 워크트리에 에디터·MCP 가 없어 통합 세션 몫 ((c)절).
- **기능 구현·결함 수정 없음. 커밋·푸시 없음.** 이 보고서만 워크트리에 남긴다.

> 절차 메모: 지시문은 명세가 main 에 머지됐다고 했으나, `origin/main`(f17a2e0) 에는 `Docs/Specs/Round3_Cleanup.md` 가 없다. PR #59 는 `d11e383` 시점에 머지됐고, 명세 커밋 `759b0f3` 은 그 뒤 `origin/docs/round2-spec` 에만 올라가 있다 (`git branch -r --contains 759b0f3` → `origin/docs/round2-spec` 뿐). 이 세션은 `docs-round2-spec` 워크트리의 파일(759b0f3)을 명세로 썼다. 브레인/통합 세션이 명세 PR 을 별도로 올려야 한다.

---

## (a) 패치 적용·컴파일

### a-1. 패치 적용

```
$ git -C ...\keen-franklin-417720 diff -- Assets/Jeong/Scripts > s2.patch
$ git apply --check s2.patch && git apply s2.patch      # 충돌 없음
$ git status --short
 M Assets/Jeong/Scripts/ChatManager.cs
 M Assets/Jeong/Scripts/Inter_Manager.cs
 M Assets/Jeong/Scripts/Inter_UI.cs
 M Assets/Jeong/Scripts/SuspectEntrance.cs
$ git diff --stat
 Assets/Jeong/Scripts/ChatManager.cs     | 13 +++++++++++--
 Assets/Jeong/Scripts/Inter_Manager.cs   | 11 +++++++++++
 Assets/Jeong/Scripts/Inter_UI.cs        |  8 --------
 Assets/Jeong/Scripts/SuspectEntrance.cs | 15 ++++++++++-----
 4 files changed, 32 insertions(+), 15 deletions(-)
```

S2 보고서 6절의 diffstat 과 동일. `Assets/Jeong/Scripts` 밖의 변경 없음. S2 워크트리·메인 작업 트리는 읽기만 했다.

### a-2. 배치모드 컴파일

- 명령:
  ```
  "C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe" -batchmode -quit -nographics
    -projectPath C:\Unity\Workspace\CrimeScene\.claude\worktrees\elegant-wescoff-b0d63e
    -logFile C:\Unity\Workspace\CrimeScene\.claude\worktrees\elegant-wescoff-b0d63e\Logs\s3_compile.log
  ```
- 결과: 종료 코드 0. 로그 22,467줄.

| 항목 | 결과 |
|---|---|
| `grep -c "error CS"` | **0** |
| `grep -c "warning CS"` | **0** (라운드 2 S3 a-2 기준 0 → 증가 없음, S2 보고서 3절과 동일) |
| 컴파일 원문 | `1872: [716/672    1s] Csc Library/Bee/artifacts/1900b0aE.dag/Assembly-CSharp.dll (+2 others)` → `1890: *** Tundra build success (8.79 seconds), 619 items updated, 672 evaluated` → `1891: AssetDatabase: script compilation time: 10.002617s` |
| 종료 | `22191: Batchmode quit successfully invoked - shutting down!` → `22467: Exiting batchmode successfully now!` |

  - C# 외 로그는 라운드 2 S3·S2 보고서와 같은 노이즈 40건(모델 임포트 경고 `animation import warnings`/`invalid Avatar Rig`/`Can't import normals`, nographics 환경의 URP `FallbackError`/`Shader Unsupported`). 변경과 무관.
  - 배치모드가 `.vscode/settings.json`, `ProjectSettings/ShaderGraphSettings.asset` 을 수정했으므로 `git checkout --` 로 되돌렸다. 되돌린 뒤 `git status --short` 는 Jeong 스크립트 M 4 + 이 보고서(??) 뿐.

---

## (b) 발견 목록

심각도: 🔴 채택 불가 / 🟠 채택 전 수정 권고 / 🟡 기록·다음 라운드. **🔴·🟠 없음.**

### b-0. 명세 2장 항목별 대조 (합친 코드 기준, 줄 번호는 적용 후)

| 항목 | 명세 지침 | 구현 위치 | 판정 |
|---|---|---|---|
| B-8 | "기립·퇴장 설정" 헤더 아래 `public string sitToStandStateName = "Sit to Stand";` | `SuspectEntrance.cs:16` (`standToSitStateName` 다음 줄, 파일 관례 `public string`) | 일치 |
| B-8 | `IsInSittingState()` 가 `IsName(name)`·`IsName("Base Layer.name")` 두 형태로 추가 검사 | `SuspectEntrance.cs:347-353` | 일치 |
| B-8 | `WaitForStandUp()` 흐름 불변 | `SuspectEntrance.cs:310-339` 본문 diff 없음 (XML 주석 1줄만, S2 가정 1) | 일치 |
| B-7 | `SuspectId` XML 주석·Tooltip 을 "모델 오브젝트에 붙어 있으므로 반드시 입력" 취지로 | `SuspectEntrance.cs:35`, `:40-44` | 일치 |
| B-2 | `SetupInterrogationUI`·`HideUI` 의 `Cursor.` 4줄 + 주석 삭제, `ActivateInputField` 유지 | `Inter_UI.cs` 삭제 8줄/추가 0줄. `:60-63` `ActivateInputField` 유지, `:77-78` `StopBpmRoutine/StopHeartBeat` 유지 | 일치 |
| B-3 | `ApplySuspectEmotion` 검사 순서 `null → Id 불일치(경고) → !IsSeated(신규, Debug.Log) → animator null` | `ChatManager.cs:472-519`. 신규 가드 `:487-492`, 로그 문구 "용의자가 착석 상태가 아니어서 감정 애니메이션({emotion})을 건너뜁니다" | 일치 |
| B-4 | `UpdateBPM` 호출을 `mainPanel != null && mainPanel.activeInHierarchy` 로 가드, 로그 없음, `Inter_UI.UpdateBPM` 불변 | `ChatManager.cs:420-425`. `Inter_UI.UpdateBPM` (`:112-128`) diff 없음 | 일치 |
| B-6 | `OnDisable` 에서 `UIFocus.Release(this)`, 플래그 불변, 심문 중이면 경고 1줄 | `Inter_Manager.cs:82-91` | 일치 |
| B-9 | `BindSuspect` 의 이전 애니메이터 `IsTalking=false` 자리에 `SetFloat("EmotionIndex", 0f)` | `ChatManager.cs:185` | 일치 |

- **항목 밖 변경**: (1) `SuspectEntrance.cs:308` `WaitForStandUp` XML 주석에 `Sit to Stand` 추가 (S2 가정 1). (2) `ChatManager.cs:170` `BindSuspect` 설명 주석에 EmotionIndex 초기화 언급 추가. 둘 다 주석뿐이며 각각 B-8·B-9 로 인해 주석이 사실과 어긋나는 것을 바로잡은 것이다. **의견: 그대로 채택.** 명세 3장의 "김에 하는 수정" 금지는 리팩터링·이모지 정리를 겨냥한 것이고, 바뀐 동작을 설명하는 주석을 안 고치면 오히려 다음 라운드 B-7 류 항목이 된다.
- S2 보고서 1절의 줄 번호(`:16`, `:35`, `:40-44`, `:308`, `:347-353`, `:185`, `:420-425`, `:487-492`, `:82-91`)를 적용 후 파일에서 모두 확인했다. 정확하다.

### b-1. B-8 흐름 추적 (`Suspect.controller` YAML + `WaitForStandUp`)

`Assets/Jeong/Animation/Suspect.controller` 를 grep 으로 직접 확인했다 (S2 는 통합 보고서 기술을 믿고 열지 않았다고 했으므로 여기서 대신 확인).

| 확인 항목 | YAML 근거 | 결과 |
|---|---|---|
| `Sit to Stand` 가 Base Layer 상태 | `m_Name: Base Layer` 상태머신의 `m_ChildStates` 에 `{fileID: -413217888775547318}` 포함 (`:433-457`); 그 fileID 의 `m_Name: Sit to Stand` (`:353`) | **있음.** Base Layer 상태 5개 = Idle, Walking, Stand to Sit, Sitting Idle, Sit to Stand |
| `Sit to Stand` 모션·속도 | `:354` `m_Speed: -1`, `:367` motion guid `c0cb4b19…` = `Stand to Sit.fbx.meta` guid | 통합 보고서 4장과 일치 (역재생) |
| `Sitting Idle → Sit to Stand` | 전이 `&-4392139373165639776` (`:246-267`): `m_ConditionMode: 2`(IfNot) `isSitting`, `m_DstState: -413217888775547318`, `m_HasExitTime: 0`, `m_TransitionDuration: 0.25`, fixed | 조건 isSitting false, 즉시, 0.25s |
| `Sit to Stand → Idle` | 전이 `&7535325501001501440` (`:651-669`): `m_DstState: 8066011549120804875`(Idle), `m_HasExitTime: 1`, `m_ExitTime: 0.9`, `m_TransitionDuration: 0.25`, 조건 없음 | exit time 0.9, 0.25s |
| `Sit to Stand` 에서 다른 출구 | `:356-357` transitions 1개뿐 | Idle 로만 나감 |

`WaitForStandUp` (`SuspectEntrance.cs:310-339`) 과 맞춰 본 시간축 (닫기 = 0s. 클립 길이는 통합 보고서 4장 로그 `0.26s normTime 0.11`, `2.02s normTime 0.90` 에서 역산한 약 2.24s. 60fps 가정):

| 시각 | 애니메이터 | `WaitForStandUp` |
|---|---|---|
| 0.00 | `LeaveChairRoutine` 이 `isSitting=false` (`:244`). 같은 프레임 애니메이션 갱신에서 `Sitting Idle → Sit to Stand` 전이 시작 | 진입, `yield return null` ×2 |
| ≈0.03 | 전이 진행 중 (0.25s 중 2프레임) → `IsInTransition(0) == true` | **(a)** `:321` 폴백 조건 `!IsInTransition && IsInSittingState()` 거짓 → 강제 크로스페이드 안 탐 |
| 0.25 | `Sit to Stand` 로 전이 완료, 역재생 진행 | **(b)** `:330` 루프: `IsInTransition` 거짓이지만 `IsInSittingState()` 가 이제 `Sit to Stand` 를 참으로 봐 계속 대기 (패치 전에는 여기서 즉시 반환 → 미끄러짐) |
| ≈2.02 | exit time 0.9 → `Sit to Stand → Idle` 전이 시작 | 현재 상태는 아직 `Sit to Stand` 이고 `IsInTransition` 참 → 대기 |
| ≈2.27 | 전이 완료, 현재 상태 `Idle` | 두 조건 모두 거짓 → 루프 탈출. `waited ≈ 2.24s` |
| ≈2.27 | `LeaveChairRoutine` `:249` `isArrived=false` → `:252` `isWalking=true` → 이동 루프 시작 | **(c)** `standUpTimeout` 3s 안에 종료 (여유 약 0.7s). 이동 시작 ≈2.27s ≥ 명세 기준 1.9s |

- 명세·S2 보고서의 "약 2.0s" 는 `Sit to Stand` 재생 종료 시각이고, 실제 걷기 시작은 `→ Idle` 전이 0.25s 가 끝난 ≈2.27s 다. 명세 수락 기준(1.9s 이후)은 충족한다. 통합 보고서 4장 방식으로 측정하면 `isWalking=True` 가 처음 찍히는 샘플이 2.27s 부근이어야 한다.
- **폴백 경로(컨트롤러에 `Sit to Stand` 없음)**: `Sitting Idle` 에 `isSitting false` 전이가 없으면 2프레임 뒤 `!IsInTransition && IsInSittingState()`(Sitting Idle) 가 참 → 기존대로 `Idle` 크로스페이드 + 0.25s 대기 후 반환. `IsName("Sit to Stand")` 는 없는 상태 이름에 false 를 돌려주므로 추가 검사가 이 경로를 바꾸지 않는다. **동작 유지.**
- `IsInSittingState()` 호출처는 `WaitForStandUp` 의 두 곳(`:321`, `:330`)뿐이다. 착석 대기(`:400-410`)는 `sittingIdleStateName` 만 직접 검사하므로 영향 없음.

### 🟡 b-2. B-8: 닫기 직후 큰 프레임 히치가 있으면 새 폴백 경로로 기립 애니메이션이 잘릴 수 있음 (신규 경로, 저확률)

- 위치: `SuspectEntrance.cs:317-327` (폴백 조건) + `:344-353`.
- 재현: `isSitting=false` 뒤 두 프레임의 `deltaTime` 합이 0.25s 이상(평균 8fps 이하, 또는 한 프레임이 `Time.maximumDeltaTime` 0.333s 에 걸리는 히치)이면 2프레임 뒤 이미 `Sitting Idle → Sit to Stand` 전이가 끝나 있다. 그러면 `!IsInTransition` 참 + 현재 상태 `Sit to Stand` 가 이제 "앉은 상태" 로 판정돼 폴백이 발동: "컨트롤러에 기립 전이가 없어 Idle 상태로 강제 전이합니다" 로그와 함께 `Idle` 로 0.25s 크로스페이드 → 기립 동작이 생략되고 자세가 튄다.
- 영향: 패치 전 같은 상황은 즉시 반환(미끄러짐)이었으므로 심각도가 올라간 것은 아니고 실패 양상만 바뀐다. 정상 프레임률에서는 발생하지 않는다. 씬 전환·GC 스파이크가 닫기 버튼 직후 겹칠 때만.
- 제안 (다음 라운드, Jeong): 폴백 조건에서 `Sit to Stand` 를 제외한다. 예: `:321` 을 `!animator.IsInTransition(0) && IsInSittingState() && !IsInState(sitToStandStateName)` 로 하거나, 폴백 판정 전용으로 `Sitting Idle / Stand to Sit` 만 보는 헬퍼를 분리. 이번 라운드 채택을 막지 않는다.

### b-3. B-3/B-4 상호작용: "질문 직후 닫기 → 응답 도착" 경로별 추적

닫기(`Inter_UI.OnClickClose → Inter_Manager.EndInterrogation → EndInterrogationRoutine`) 순서: `:265` `HideUI()` (mainPanel·bpmPanel 비활성, BPM 코루틴 정지) → `:276` `TriggerLeaveChair()` → `LeaveChairRoutine` 첫 줄에서 상체 레이어 가중치 0 (`SuspectEntrance.cs:234`) → `WaitForStandUp` ≈2.27s → `:249` `isArrived=false` → 복귀 이동(통합 로그 기준 약 3.1s) → `:298-302` `BindSuspect(null)`.

| 응답 도착 시각 (닫기 기준) | `boundSuspect` | `IsSeated` | `ApplySuspectEmotion` 결과·로그 | `UpdateBPM` |
|---|---|---|---|---|
| 0 ~ ≈2.27s (기립 중) | this | **true** (`isArrived` 는 `WaitForStandUp` 뒤에 내려감) | 가드 통과 → `IsTalking=true`·`EmotionIndex` 설정·4s 리셋 코루틴. 명세의 두 로그 **모두 안 나옴**. 상체 레이어 가중치 0 이라 화면 변화 없음. 퇴장 완료 시 `BindSuspect(null)` 이 코루틴 정지 + `IsTalking=false` + `EmotionIndex=0` (B-9) | `mainPanel.activeInHierarchy` 거짓 → 생략 (`HideUI` 가 0s 에 이미 껐음) |
| ≈2.27s ~ 퇴장 완료 (복귀 이동 중) | this | false | "용의자가 착석 상태가 아니어서 감정 애니메이션(…)을 건너뜁니다" (Debug.Log) | 생략 |
| 퇴장 완료 이후 | null | - | "바인딩된 용의자가 없어 감정 애니메이션(…)을 건너뜁니다" | 생략 |

- 세 경로 모두 `UpdateBPM` 이 호출되지 않으므로 종료 후 `bpmText` 는 `HideUI` 직전 값에서 멈춘다 (명세 4-3 확인 방법 충족). `UpdateBPM` 호출처는 `ChatManager.cs:424` 와 `Inter_UI.cs:57` 두 곳뿐(grep)이며, 후자는 `Inter_Manager.cs:449` 에서 `mainPanel.SetActive(true)` 직후 호출되므로 **B-4 가드는 초기 BPM 표시를 막지 않는다** (가드는 ChatManager 쪽에만 있고 `Inter_UI.UpdateBPM` 자체는 불변).
- 첫 행(기립 중 도착)은 S2 가정 2 가 이미 적은 대로 명세가 `IsSeated` 를 지정한 결과다. 명세 4장 3항 "두 로그 중 하나" 는 응답이 닫기 후 약 2.3s 이후에 도착할 때만 성립한다. 통합 라운드 2 에서 응답이 2회 모두 퇴장 완료 전에 도착했으므로, 이번에도 첫 행에 걸릴 수 있다. (c)절 체크리스트에 도착 시각을 같이 적도록 했다. 결함 아님.

### b-4. B-2 커서 단일 소유 확인

```
$ grep -n "Cursor\." Assets/Jeong/Scripts/*.cs
Assets/Jeong/Scripts/PlayerController.cs:68:            Cursor.lockState = CursorLockMode.Locked;
Assets/Jeong/Scripts/PlayerController.cs:69:            Cursor.visible = false;
Assets/Jeong/Scripts/PlayerController.cs:73:            Cursor.lockState = CursorLockMode.None;
Assets/Jeong/Scripts/PlayerController.cs:74:            Cursor.visible = true;
```

4줄 모두 `PlayerController.SetCursorLock(bool)` (`:64-76`) 본문. S2 보고서 2절과 동일.

- **개인 테스트 씬 의존성**: `Assets/Jeong/Seoyoon_Scene.unity` 에 `Inter_Manager`(guid 41d9e75a…)·`Inter_UI`(e93796…)·`PlayerController`(1ded57…)·`SuspectEntrance`(ebbb8d…) 참조가 **0건**이다. `Inter_UI` 스크립트를 참조하는 씬·프리팹은 프로젝트 전체에서 `Assets/Main/Main_Scene.unity` 하나뿐(grep). 즉 `Inter_UI` 가 커서를 만지던 동작에 의존하던 씬은 없고, `Main_Scene` 에서는 `PlayerController.Update` 가 `IsBlocked` 로 매 프레임 덮어쓰고 있었으므로(라운드 2 S3 B-2) 삭제로 바뀌는 것은 종료 첫 프레임의 Locked 깜빡임이 사라지는 것뿐이다. **의견: 회귀 없음.**

### b-5. 외부 호출부·씬 이벤트·코딩 규약

| 확인 | 결과 |
|---|---|
| `Assets/Jiho` `ItemSlot.cs:97,107` → `ChatManager.SelectItemForAttack`, `ClearSelectedItem` | 시그니처 불변 (diff 에 없음) |
| `Assets/Jiho` `SuspectManager.cs:52,58,194,208` → `List<SuspectEntrance>`, `Inter_Manager`, `ChatManager.SetCurrentSuspect`, `SuspectEntrance.TriggerWalkToChair` | 불변 |
| `Assets/Sleepyeon` `CanvasMouseController.cs:18,40` → `PlayerController.isUIActive` | `PlayerController.cs` 미변경 |
| `Main_Scene` UnityEvent `m_MethodName` | `OnClickSend` 1건, `OnClickClose` 1건. 두 메서드 모두 diff 에 없음 (`Inter_UI.OnClickClose` `:84-96` 불변) |
| `UpdatePlayerControlState` public | 불변 (`Inter_Manager.cs:108`) |
| 새 public 직렬화 필드 `sitToStandStateName` | 씬·프리팹에 값이 없어도 스크립트 기본값 "Sit to Stand" 가 적용되므로 인스펙터 연결 변경 불필요. 단, 통합 세션이 `Main_Scene` 이나 `Suspect.prefab` 을 저장하면 `sitToStandStateName: Sit to Stand` 줄이 6곳(씬 5 + 프리팹 1)에 추가되는 diff 노이즈가 생긴다 → (c) 참고 |
| 이모지 주석 | 추가된 32줄에 이모지 0건 (유니코드 범위 스크립트 검사) |
| 네임스페이스 | `Assets/Jeong/Scripts/*.cs` 에 `namespace` 0건 |
| 문자열 `StopCoroutine("…")` | 0건 |
| 주석 언어 | 추가 주석 전부 한국어 |

- B-6 보강: `UIFocus.Release` (`UIFocus.cs:70-88`) 는 미소유 owner 에 대해 `owners.Remove` 가 false 면 조용히 반환한다. 따라서 `OnDisable` 의 무조건 `Release(this)` 가 씬 언로드·Play 종료·에디터 정지 때마다 경고를 찍지 않는다 (S2 가정 3 근거 확인). Play Mode 를 **심문 도중 정지**하면 `isInterrogating` 이 참이라 "심문 진행 중 비활성화되어 조작 차단을 해제합니다" 경고가 1회 찍히는데 이는 명세 2-6 이 요구한 동작이다.
- B-9 보강: `EmotionIndex` 는 `UpperBodyTalk` 레이어의 블렌드 트리에서만 쓰이고(`Suspect.controller` `:395`, `:472`), 바인딩 해제 시점에는 `LeaveChairRoutine` 이 그 레이어 가중치를 0 으로 내린 뒤이므로 값이 0 으로 바뀌어도 화면 변화 없음. `Main_Scene` 의 5개 모델 모두 `Suspect.controller`(guid 3c32af94…, 씬 내 5건) 를 쓰므로 `SetFloat("EmotionIndex")` 가 "파라미터 없음" 경고를 내는 모델은 없다.

### 🟡 b-6. (기록) B-6 의 `OnDisable` 은 GameObject 비활성화 시 코루틴 핸들을 정리하지 않는다 (명세 범위 밖, 패치 전과 동일)

- `InterrogationManager` **오브젝트**가 심문 도중 꺼지면 Unity 가 `seatRoutine/endRoutine` 코루틴을 멈추지만 핸들과 `isInterrogating/isEnding` 은 남는다. 재활성 후 `StartInterrogation` 은 `isInterrogating || seatRoutine != null` 로 막힌다. 명세 2-6 이 "상태 플래그는 건드리지 않는다" 고 못박았고 현재 씬에 그런 경로가 없으므로(라운드 2 S3 B-6) 결함으로 잡지 않는다. 담당: Jeong, 필요해지면 별도 항목.

### 확인했으나 문제 없음 (기록)

- B-4 가드 `interrogationUI.mainPanel` 은 `InterPanel`(토글되는 자식) 을 가리키고 `InterUI` 루트는 항상 켜져 있으므로 `activeInHierarchy` 가 "심문 패널이 보이는가" 와 일치한다 (라운드 2 S3 B-4·B-5 의 씬 사실).
- B-3 가드가 정상 흐름을 막지 않는가: 질문은 `mainPanel` 이 열린 뒤에만 보낼 수 있고 그 시점은 `SetSuspectArrived(true)` 이후 = `isArrived == true` 이므로, 착석 중 도착한 응답은 전부 가드를 통과한다.
- `Inter_UI.OnDisable` (`:97-101`) 도 BPM 코루틴을 멈추므로 B-4 와 겹치는 경로 없음.

---

## (c) 통합 세션 체크리스트

### c-1. 적용

- [ ] `origin/main`(f17a2e0 이상) 에서 통합 브랜치 생성 → S2 워크트리의 `git diff -- Assets/Jeong/Scripts` 를 `git apply` (이 세션에서 충돌 없음 확인). `git status --short` 가 `Assets/Jeong/Scripts` M 4 뿐인지.
- [ ] **씬·프리팹·인스펙터 변경 없음** 확인: `git diff --stat origin/main` 에 `.unity`·`.prefab`·`.controller` 가 없어야 한다. Play Mode 테스트 뒤 `Main_Scene` 을 저장하지 않는다 (`sitToStandStateName` 기본값 직렬화 줄이 6곳에 생김). 저장됐다면 `git checkout -- Assets/Main/Main_Scene.unity Assets/Jeong/Prefabs/Suspect.prefab`.
- [ ] 명세 `Docs/Specs/Round3_Cleanup.md` 가 main 에 없다 (본문 상단 절차 메모). 통합 명세 또는 별도 docs PR 로 올린다.
- [ ] 메인 트리에서 Unity MCP `set_active_instance`(CrimeScene) → `refresh_unity` → `read_console` 에러 0.

### c-2. Play Mode (명세 4장, MCP `manage_editor` + `read_console` + `execute_code`)

1. [ ] **B-8 기립**: E → 착석 → 용의자 선택 → 닫기. 통합 보고서 4장과 같은 방식으로 닫기 직후부터 `[상태 normTime isSitting isWalking pos moved]` 를 0.25s 간격 샘플링. 기대: `Sit to Stand` 동안 `moved=0.000` 유지, `isWalking=True` 첫 샘플 시각 **≥ 1.9s** (계산상 ≈2.27s, 이전 라운드 2.02s 샘플에서 `moved=5.275` 였던 것이 0 이어야 함). 콘솔에 "컨트롤러에 기립 전이가 없어 Idle 상태로 강제 전이" 없음, "기립 전이 대기 시간을 초과" 없음. 4회 이상(모델 2종 이상) 반복.
2. [ ] **B-2 커서**: 심문 중 커서 None/visible, 종료 후 Locked/hidden (라운드 2 시나리오 3 표와 동일). 심문 패널이 뜬 직후 입력창에 포커스가 있어 바로 타이핑되는지. 종료 첫 프레임 깜빡임은 이제 없어야 함(있어도 결함 아님).
3. [ ] **B-3/B-4**: 질문 전송 직후 닫기. 응답 도착 로그 시각을 닫기 시각과 함께 적는다. 닫기 후 ≈2.3s 이전 도착이면 두 로그 모두 없음(정상, b-3 첫 행), 이후면 "착석 상태가 아니어서" 또는 "바인딩된 용의자가 없어" 중 하나. 종료 후 `execute_code` 로 `FindObjectOfType<Inter_UI>().bpmText.text` 를 1s 간격 3회 읽어 값 불변 확인 (BPM 코루틴 미재시작). 응답 도착 후 퇴장 완료 시점에 해당 모델의 `IsTalking=0, EmotionIndex=0` (B-9).
4. [ ] **UIFocus**: 종료 후 `UIFocus.Count == 0`, `PlayerController.IsBlocked == false`. Play 진입 직후에도 0.
5. [ ] (B-6) Play Mode 를 심문 도중 정지하면 "심문 진행 중 비활성화되어 조작 차단을 해제합니다" 경고 1회가 정상. 심문 밖에서 정지하면 없어야 함.

### c-3. PR

- [ ] 브랜치 `fix/round3-cleanup`(예), 커밋 `[Fix] 기립 미끄러짐 수정 및 라운드 2 잔여 정리`. PR 본문에 `git diff --stat origin/main` (Jeong 4개 파일만) 과 c-2 측정값(이동 시작 시각) 기재.

---

## (d) 채택 권고

**그대로 채택 (코드 재작업 없음).**

근거:
1. 명세 2장 7개 항목이 지침의 위치·형태·검사 순서·로그 문구까지 줄 단위로 일치하고, 항목 밖 변경은 사실 정정 주석 2줄뿐이다 (b-0).
2. B-8 은 컨트롤러 YAML 로 `Sit to Stand`(Base Layer, speed −1)·두 전이(isSitting IfNot 0.25s / exit 0.9 + 0.25s)를 확인했고, `WaitForStandUp` 이 (a) 폴백을 타지 않고 (b) `Idle` 도달까지 대기하며 (c) ≈2.27s 로 `standUpTimeout` 3s 안에 끝난다. 폴백 경로도 유지된다 (b-1).
3. 배치모드 컴파일 error CS 0 / warning CS 0, `Tundra build success` (a-2).
4. 외부 호출부·씬 UnityEvent·코딩 규약 위반 없음, `Cursor.` 는 `PlayerController.SetCursorLock` 단일 소유 (b-4, b-5).
5. 🟡 2건(b-2 히치 시 폴백 오발동, b-6 코루틴 핸들)은 저확률·명세 밖이며 다음 라운드 항목으로 이월.
