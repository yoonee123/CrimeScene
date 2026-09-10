# S3 검증 보고서: 라운드 2 합본 컴파일·리뷰 (S2-A 애니바인딩 + S2-B UIFocus)

- 세션: `[S3 검증] 라운드 2 합본 컴파일·리뷰`, 2026-09-10
- 입력: `CLAUDE.md` 2장·6-5·6-7, 명세 `Docs/Specs/Round2_SuspectBinding_UIFocus.md` (docs-round2-spec 워크트리), S2 보고서 `2026-09-10_S2_SuspectBinding.md`(fervent-moser-65826a), `2026-09-10_S2_UIFocus.md`(jovial-jennings-a4882d)
- 작업 워크트리: `C:\Unity\Workspace\CrimeScene\.claude\worktrees\sharp-pascal-d7c8a2` (브랜치 `claude/sharp-pascal-d7c8a2`, 기준 `origin/main` = `e982d3a`). **커밋·푸시하지 않음.** 두 S2 워크트리와 메인 작업 트리는 읽기만 했다.
- 범위: 검증·리뷰 전용. 코드를 고치지 않았다. Play Mode 는 워크트리에서 불가하므로 통합 세션 몫이다.

---

## (a) 패치 적용·컴파일 결과

### a-1. 워크트리 상태와 패치 적용

| 단계 | 결과 |
|---|---|
| `git fetch origin` 후 `git diff origin/main --stat -- Assets` | 비어 있음 (병합 불필요) |
| S2-A 패치 `git apply` (`ChatManager.cs`, `SuspectEntrance.cs`) | `Applied patch ... cleanly` 2건, 충돌 없음 |
| S2-B 패치 `git apply` (`Inter_Manager.cs`, `PlayerController.cs`) | `Applied patch ... cleanly` 2건, 충돌 없음 |
| `UIFocus.cs`, `UIFocus.cs.meta` 복사 | guid `d5280d403a912f145a7fab17e011122e`, 프로젝트 내 중복 없음 |
| `git status --short` | `M` 4개 + `??` 2개 (`Assets/Jeong/Scripts` 만). 합본 `git diff --stat`: 4 files changed, 140 insertions(+), 32 deletions(-) |

두 패치는 서로 다른 파일만 건드리므로 합치기에 충돌이 없었다 (명세 8장 예상과 일치).

### a-2. 배치모드 컴파일 (원문)

명령:

```
"C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe" -batchmode -quit -nographics -projectPath "C:\Unity\Workspace\CrimeScene\.claude\worktrees\sharp-pascal-d7c8a2" -logFile "C:\Unity\Workspace\CrimeScene\.claude\worktrees\sharp-pascal-d7c8a2\Logs\s3_compile.log"
```

- 종료 코드 0. 워크트리에 `Library` 가 없어 전체 재구축 (`Rebuilding Library because the asset database could not be found!`, 로그 22,467줄).

| 항목 | 결과 |
|---|---|
| `grep -c "error CS"` | **0** |
| `grep -c "warning CS"` | **0** (기존 0 → 증가 없음, 명세 6장 충족) |
| Assembly-CSharp | `[716/672    1s] Csc Library/Bee/artifacts/1900b0aE.dag/Assembly-CSharp.dll (+2 others)` → `[723/672    0s] CopyFiles Library/ScriptAssemblies/Assembly-CSharp.dll` |
| Bee | `*** Tundra build success (8.38 seconds), 619 items updated, 672 evaluated` |
| 종료 | `Batchmode quit successfully invoked - shutting down!` / `Exiting batchmode successfully now!` |

- C# 외 경고: `File 'indian office woman' has animation import warnings.` (fbx 임포트 경고, S2 UIFocus 보고서와 동일, 이번 변경과 무관), URP Terrain 셰이더 `WARNING: Shader Unsupported` 반복 (배치모드 nographics 환경 노이즈).
- 배치모드가 `.vscode/settings.json`, `ProjectSettings/ShaderGraphSettings.asset` 을 건드려 `git checkout --` 로 되돌렸다. 되돌린 뒤 `git status --short` 는 위 a-1 의 6개뿐이다. `Logs/`, `Library/` 는 gitignore 대상.

### a-3. 명세 인터페이스·호출부 대조 (합본 코드 기준)

| 명세 항목 | 합본 코드 | 일치 |
|---|---|---|
| 2-2 `ChatManager.BindSuspect(SuspectEntrance)` | `ChatManager.cs:172` public void | O |
| 2-2 `ChatManager.BoundSuspect { get; }` | `ChatManager.cs:39` 읽기 전용 | O |
| 2-2 `SuspectEntrance.suspectId` `[SerializeField] private string = ""` | `SuspectEntrance.cs:35` | O |
| 2-2 `SuspectEntrance.SuspectId` (비면 `gameObject.name`) | `SuspectEntrance.cs:43` | O |
| 2-2 `SuspectEntrance.chatManager` `[SerializeField] private`, 비면 `FindObjectOfType` 1회 | `SuspectEntrance.cs:37`, `ResolveChatManager()` `:114` | O |
| 2-2 `TriggerWalkToChair` 성공 경로에서 `BindSuspect(this)` | `SuspectEntrance.cs:103-110` (코루틴 시작 직후, 조기 반환 경로 제외) | O |
| 2-2 `LeaveChairRoutine` 종료 시 `BoundSuspect == this` 면 `BindSuspect(null)` | `SuspectEntrance.cs:296-300` | O |
| 2-2 `ResolveSuspectAnimator` 삭제, `Awake` 는 인스펙터 값 있을 때만 바인딩 | `ChatManager.cs:156-166`, 삭제 확인 (diff `-` 줄) | O |
| 2-2 ID 불일치 시 경고만, 바인딩 유지 | `ChatManager.cs:479-483` | O |
| 3-2 `UIFocus` 정적 클래스 7개 멤버 + `SubsystemRegistration` 초기화 | `UIFocus.cs:18,23,28,33,44,70,93,108` | O |
| 3-2 `PlayerController.isUIActive` 유지, `IsBlocked` 추가, `Update` 가 `IsBlocked` 판정 | `PlayerController.cs:21,27,49` | O |
| 3-2 `Inter_Manager` Start Release / StartInterrogation Acquire / EndInterrogationRoutine Release | `Inter_Manager.cs:73,149,299` | O |
| 3-2 `Update` 의 매 프레임 대입 제거, `isUIActive`·`SetCursorLock` 직접 호출 제거 | grep 결과 `Inter_Manager.cs` 에 두 식별자 없음 | O |
| 3-2 `UpdatePlayerControlState()` public 시그니처 유지, 상태 변화 시점에서만 호출 | `:97`, 호출 `OnEnable:79`, `EndInterrogationRoutine:298`, `SetSuspectArrived:422` | O |

다른 폴더 호출부 (grep 으로 실제 확인):

| 호출부 | 사용 멤버 | 합본 코드 |
|---|---|---|
| `Assets/Jiho/Scripts/SuspectManager.cs:194` | `chatManager.SetCurrentSuspect(string)` | `ChatManager.cs:86` 유지 |
| `Assets/Jiho/Scripts/SuspectManager.cs:208` | `matchingEntrance.TriggerWalkToChair()` | `SuspectEntrance.cs:87` 유지 |
| `Assets/Jiho/Scripts/SuspectManager.cs:52,62` | `List<SuspectEntrance>`, `ChatManager` 필드 타입 | 클래스명 변경 없음 |
| `Assets/Jiho/Scripts/ItemSlot.cs:97,107` | `SelectItemForAttack(string,string)`, `ClearSelectedItem()` | `ChatManager.cs:272,297` 유지 |
| `Assets/Sleepyeon/SourceCode/CanvasMouseController.cs:18,40` | `playerController.isUIActive` 대입 | `PlayerController.cs:21` public 필드 유지 |
| `Main_Scene` UnityEvent (`m_MethodName`) | `OnClickClose`, `OnClickSend` 만 | 둘 다 존재 (`Inter_UI.cs:92`, `ChatManager.cs:208`) |

`UpdatePlayerControlState`, `IsBlocked`, `UIFocus`, `BindSuspect`, `BoundSuspect`, `SuspectId` 를 `Assets/Jeong` 밖에서 쓰는 곳은 없다.

### a-4. 코딩 규약 (추가된 320줄 + `UIFocus.cs` 전체 스캔)

- 이모지 0건, `namespace` 0건, 문자열 `StopCoroutine("...")` 0건.
- 새 직렬화 필드는 모두 `[SerializeField] private` (`suspectId`, `chatManager`). 새 public 멤버는 `BoundSuspect`, `BindSuspect`, `IsBlocked`, `SuspectId` 와 `UIFocus` 정적 API 뿐.
- 새 코드의 `FindObjectOfType` 는 `SuspectEntrance.ResolveChatManager` 1곳 (명세가 허용한 인스펙터 보완 관례). 삭제된 `FindObjectOfType<SuspectEntrance>()` 폴백은 diff 에서 `-` 줄로 확인.
- 주석 한국어. 기존 줄의 이모지는 손대지 않았다 (규약상 허용).

---

## (b) 발견 목록

🔴 없음. 🟠 1건(문서), 🟡 6건(코드 정리·통합 확인 항목). 모두 이번 패치를 반려할 사유는 아니다.

### 🟠 B-1. S2-A 보고서 3장의 인스펙터 메모가 명세 정정 전 내용 (문서 불일치)

- 위치: `fervent-moser-65826a/Docs/Reviews/2026-09-10_S2_SuspectBinding.md` 3장 첫 줄 "`suspectId` 는 비워 두어도 된다(오브젝트 이름 사용)". 코드 주석 `SuspectEntrance.cs:40-41` 도 같은 전제("용의자 오브젝트 이름이 이미 swan/reporter/...").
- 사실: `Main_Scene.unity` 파싱 결과 `SuspectEntrance` 5개는 모델 프리팹 인스턴스 `dancer`, `indian office woman`, `Ch31_nonPBR`, `Male Standing Pose`, `Ch22_nonPBR` 에 붙어 있고 `suspectId`·`chatManager` 오버라이드가 없다 (명세 2-4 정정과 일치). 부모는 각각 `beautiful`, `director`, `reporter`, `screening`, `swan`.
- 재현(코드상 경로, 명세 8장 (a)): `suspectId` 를 비운 채 `swan` 심문 → `TriggerWalkToChair` → 콘솔 `용의자 바인딩: 없음 -> Ch22_nonPBR (Ch22_nonPBR)` → 응답 도착 → `ApplySuspectEmotion` `ChatManager.cs:479` 에서 `"Ch22_nonPBR" != "swan"` → 경고 `[ChatManager] 바인딩된 용의자(Ch22_nonPBR)와 현재 심문 ID(swan)가 달라 감정 애니메이션(...)을 건너뜁니다.` 가 매 응답마다 뜨고 감정 애니메이션이 전부 건너뛰어진다. 말풍선·BPM 은 정상.
- 영향: 통합 세션이 S2-A 보고서 메모를 그대로 따르면 라운드 2 의 핵심 기능이 동작하지 않는다. 현재 main 에서는 `FindObjectOfType` 폴백이 잡은 임의의 모델이라도 애니메이션이 재생됐으므로, `suspectId` 를 비운 채 통합하면 사용자 눈에는 **회귀**로 보인다. 다만 로그 문구가 원인(바인딩 ID vs 심문 ID)을 그대로 드러내므로 진단은 즉시 가능하다.
- 수정 제안: 통합 명세는 S2-A 보고서 3장이 아니라 **명세 2-4 정정 표**를 쓴다 ((c) 체크리스트에 옮겨 적음). 코드 주석 `SuspectEntrance.cs:40-41` 은 라운드 3 에서 "Main_Scene 의 호스트는 모델 오브젝트이므로 반드시 입력" 으로 정정. 담당: 브레인(통합 명세), Jeong(주석).

### 🟡 B-2. `Inter_UI` 의 `Cursor` 직접 조작 4줄 — 충돌 없음, 1프레임 깜빡임만 (명세 8장 (b))

- 위치: `Inter_UI.cs:60-61` (`SetupInterrogationUI`, None/visible), `Inter_UI.cs:85-86` (`HideUI`, Locked/hidden).
- 추적:
  - `SetupInterrogationUI` 는 `Inter_Manager.CheckAndOpenInterrogationUI` (`:439`) 에서 호출되며 그 시점 `UIFocus.Count == 1` → `IsBlocked == true` → `PlayerController.Update` 도 매 프레임 None 으로 맞춘다. 같은 값이라 충돌 없음.
  - `HideUI` 는 `EndInterrogationRoutine` 첫 줄 (`:254`) 과 `Inter_UI.Start` (`:48`) 에서 호출된다. `EndInterrogationRoutine` 시점에는 아직 `Release` 전이라 `IsBlocked == true` → 코루틴이 커서를 Locked 로 바꾼 뒤 다음 프레임 `PlayerController.Update` (`:51`) 가 다시 None 으로 되돌린다. 결과: 용의자 퇴장·플레이어 기립 연출 동안 커서가 보이고(라운드 1 과 동일 동작), 그 사이 1프레임 Locked 깜빡임. `Release` 이후에야 Locked 가 유지된다. `Inter_UI.Start` 의 Locked 는 `PlayerController.Start` 와 같은 값.
- 영향: 사용자에게 보이는 차이는 종료 첫 프레임 커서 깜빡임뿐. 명세 3-3 이 허용한 수준.
- 수정 제안: 라운드 3 에서 4줄 삭제 (커서는 `PlayerController` 단일 소유). 담당: Jeong. 이번 라운드 범위 밖(명세 8장 이월 항목과 동일).

### 🟡 B-3. 퇴장 도중 도착한 응답이 퇴장 중인 모델에 `IsTalking/EmotionIndex` 를 설정

- 위치: `ChatManager.cs:502-509`, `SuspectEntrance.cs:229-300`.
- 재현: 질문 전송 → 응답 대기 중 닫기 → `LeaveChairRoutine` 진행 중 응답 도착 → `boundSuspect` 는 아직 `this` (해제는 루틴 마지막 `:296`) 이고 `SuspectId == currentSuspectId` 이므로 `IsTalking = true`, `EmotionIndex` 설정, 4초 리셋 코루틴 시작.
- 영향: `IsTalking` 전이는 `Suspect.controller` 의 `UpperBodyTalk` 레이어에만 있고 Base Layer 는 `isWalking/isSitting` 만 쓴다 (보조 리뷰 에이전트가 컨트롤러 YAML 로 확인, 본 세션이 재확인). `LeaveChairRoutine` 첫 줄이 그 레이어 가중치를 0 으로 내리므로(`:232`) 화면상 변화는 없다. 퇴장 완료 시 `BindSuspect(null)` 이 리셋 코루틴을 멈추고 `IsTalking=false` 를 즉시 적용한다 (`ChatManager.cs:177-185`). 퇴장 완료 뒤에 응답이 오면 `boundSuspect == null` 로그 후 건너뜀. 실질 무해.
- 수정 제안: 없음(기록용). 원하면 라운드 3 에서 `IsMoving` 인 바인딩에는 적용하지 않도록 가드 추가 검토. 담당: Jeong.

### 🟡 B-4. 심문 종료 후 도착한 응답이 `UpdateBPM` 을 호출해 BPM 코루틴을 재시작 (라운드 1 잔여, 이번 패치 무관)

- 위치: `ChatManager.cs:419-423` → `Inter_UI.cs:125-136`.
- 재현: 질문 전송 → 응답 대기 중 닫기 → 종료 완료 후 응답 도착 → `requestSuspectId == currentSuspectId` 이므로 `UpdateBPM` → `bpmPanel.SetActive(true)` + `UpdateDisplayedBPM`/`AnimateHeartBeat` 코루틴 시작.
- 영향: `BpmPanel` 은 `InterPanel`(mainPanel) 의 자식이라 부모가 꺼져 있어 보이지 않는다. 코루틴 2개가 다음 `HideUI` 까지 돌고, 다음 심문의 `UpdateBPM` 은 핸들이 있어 재시작하지 않으므로 값은 정상 갱신된다. 가시 영향 없음.
- 수정 제안: 라운드 3 에서 `Inter_Manager.IsInterrogating` 이 아닐 때 BPM 갱신 생략. 담당: Jeong. 이번 패치의 채택 여부와 무관.

### 🟡 B-5. `InterUI` 의 `CanvasMouseController` 는 항상 켜진 루트 오브젝트에 있어 3-4 재연결 후 로드 순서에 의존

- 위치: `Main_Scene` `InterUI`(root, `m_IsActive: 1`, 절대 토글되지 않음. `Inter_Manager`/`Inter_UI` 는 자식 `InterPanel` 만 켜고 끈다) 의 `CanvasMouseController` (`Sleepyeon/SourceCode/CanvasMouseController.cs:13-32`). `SuspectUI` 의 것도 씬 저장 상태가 `m_IsActive: 1`.
- 추적: 3-4 대로 `playerController` 를 `Player (Interrogation)` 으로 재연결하면 씬 로드 시 두 `OnEnable` 이 `isUIActive = true` 를 대입한다. 이후 `PlayerController.Start` (`:42`) 가 `false` 로 초기화하고, `Inter_Manager.Start` 가 `SuspectUI` 를 꺼서 `OnDisable` 이 `false` 를 다시 대입하므로 게임 시작 시 조작은 정상이다. `InterUI` 쪽은 이후 한 번도 `OnDisable` 이 오지 않으므로 런타임 중 실효 없음.
- 영향: 현재 흐름에서는 문제 없음. `OnEnable` 이 `Start` 보다 먼저라는 순서에만 기대고 있으므로, 누군가 `InterUI` 오브젝트 자체를 켜고 끄기 시작하면 `isUIActive` 가 `UIFocus` 를 거치지 않고 켜진다.
- 수정 제안: 통합 세션은 재연결 후 Play 진입 직후 플레이어가 움직이는지 확인 ((c) 체크리스트). 근본 정리는 명세 3-4 Sleepyeon 전달 항목(`CanvasMouseController` 는 커서 텍스처만) 그대로. 담당: 통합(확인), Sleepyeon(정리).

### 🟡 B-6. `Inter_Manager` 가 심문 도중 비활성·파괴되면 `UIFocus` 소유가 남는다 (S2-B 가정 4 와 동일, 현재 흐름 없음)

- 위치: `Inter_Manager.cs` 에 `OnDisable/OnDestroy` Release 없음. `UIFocus.PruneDeadOwners` (`UIFocus.cs:145`) 는 파괴된 소유자만 다음 `Acquire/Release/IsHeldBy` 호출 시 정리하며, 비활성(파괴 아님) 소유자는 정리하지 않는다.
- 재현: 심문 중 `InterrogationManager` 오브젝트를 비활성화 → `IsBlocked` 가 계속 true. 현재 씬·코드에 그런 경로는 없다.
- 수정 제안: 라운드 3 에서 `OnDisable` 에 `UIFocus.Release(this)` 추가 검토 (단, 상태 초기화와 함께). 담당: Jeong.

### 🟡 B-7. `SuspectEntrance.cs:40-41` 주석이 씬 사실과 다름

- B-1 과 같은 원인. 코드 동작에는 영향 없음. 라운드 3 에서 문구 정정. 담당: Jeong.

### 확인했으나 문제 없음 (기록)

- **두 패치의 상호작용 순서** (`EndInterrogationRoutine` 기준): `HideUI` (`:254`) → 앉아 있거나 이동 중인 `SuspectEntrance` 에 `TriggerLeaveChair` (`:265`) → `IsAnySuspectBusy` 대기 (`:273`) → `LeaveChairRoutine` 마지막에 `isMoving=false`·`leaveRoutine=null` 직후 `BindSuspect(null)` (`SuspectEntrance.cs:291-300`) → 대기 루프 탈출 → `StandUpRoutine` → 상태 초기화 → `UpdatePlayerControlState()`(UI 모두 닫힘 + `isInterrogating == false` → Release) → `UIFocus.Release(this)`(이미 해제돼 무시) → 트리거 재활성 → `OnInterrogationEnded`. 순서 "퇴장 → 바인딩 해제 → UIFocus 해제" 가 성립한다. `suspectLeaveTimeout`(10s) 초과 시 퇴장·해제는 뒤늦게 끝나지만 바인딩과 UIFocus 는 독립이라 충돌 없음.
- **이동 중 종료**: `TriggerLeaveChair` 가 `walkRoutine` 을 핸들로 멈추고(`:151`) `LeaveChairRoutine(false)` 로 되돌린다. `upperBodyRoutine` 은 아직 시작 전이라 null. 퇴장 완료 시 해제. `Inter_Manager.EndInterrogation` 은 `isPlayerSeated` 만 요구하므로 이 경로가 열려 있다.
- **바인딩 시점**: `TriggerWalkToChair` 에서 `StartCoroutine` 직후 `BindSuspect(this)`. `WalkToChairRoutine` 은 최소 한 번은 yield 하므로(도착 판정 후에도 회전 루프가 yield) 바인딩 전에 코루틴이 끝나는 경우가 없다.
- **`BindSuspect` 교체 시 코루틴 중지**: `talkingResetRoutine` 핸들 중지 + 이전 애니메이터 `IsTalking=false` (`ChatManager.cs:177-185`). 같은 인스턴스 재바인딩은 `:174` 에서 무시. 파괴된 `boundSuspect` 에 `BindSuspect(null)` 이 오면 Unity `==` 가 같다고 보아 조기 반환하지만, `ApplySuspectEmotion` 의 `boundSuspect == null` 도 같은 판정이라 애니메이션은 건너뛴다 (S2-A 가정 4, 실사용 경로 아님).
- **`UIFocus` 와 `HashSet<object>`**: 키가 `UnityEngine.Object` 여도 `Equals`/`GetHashCode` 는 인스턴스 ID 기반이라 같은 참조의 Remove 가 파괴 뒤에도 동작한다. `IsDead` 는 `Object` 로 캐스팅해 Unity 오버로드로 null 판정 (`UIFocus.cs:133`). `PruneDeadOwners` 는 반복을 끝낸 뒤 `OnChanged` 를 발행하므로 구독자가 Acquire/Release 를 호출해도 열거 중 수정이 없다. `ResetStatics` 는 `OnChanged` 도 비우므로 구독자는 `Awake` 이후에 등록하면 된다.
- **로드 순서**: `Inter_Manager.OnEnable → UpdatePlayerControlState` 가 씬 저장 상태(`SuspectUI`·`InterPanel` 모두 active) 를 보고 Acquire, 이어 `Start` 가 UI 를 끄고 Release. `OnChanged` 가 true→false 로 두 번 발행되지만 구독자가 없다. Play 진입 후 `Count == 0`.
- **`SuspectManager` 인덱스 매칭**: `Main_Scene` 의 `suspectEntrances` 오버라이드가 `[0]=dancer, [1]=indian office woman, [2]=Ch31_nonPBR, [3]=Male Standing Pose, [4]=Ch22_nonPBR` 로, 명세 2-4 표의 인덱스와 같다. `ChatManager.suspectEntrance` 오버라이드는 `{fileID: 0}` (비어 있음, 명세대로).
- **라운드 1 규칙 유지**: `[대답 보류]` 경로 (`ChatManager.cs:425-428`) 변경 없음. `OnInterrogationStarted/Ended` 발행 시점 변경 없음 (`Inter_Manager.cs:442,306`). `endWithEscapeKey` 는 씬 값 0 (ESC 종료 비활성 유지).

### 보조 리뷰 에이전트 교차 검증

Agent 도구(general-purpose)로 합본 diff 의 2차 리뷰를 병행했고, 결과를 본 세션이 직접 재확인했다.

| 에이전트 발견 | 본 세션 판정 |
|---|---|
| HIGH: `suspectId` 비면 `SuspectId == gameObject.name`(`dancer` 등) 이라 `Main_Scene` 에서 감정 애니메이션이 전부 건너뛰어진다. main 의 `FindObjectOfType` 폴백은 (임의 모델이라도) 재생했으므로 회귀로 보인다 | B-1 과 동일. 코드는 명세대로이고 통합의 인스펙터 입력이 필수라는 뜻이므로 🟠(문서·절차) 유지, 회귀 문구를 B-1 에 반영 |
| `IsTalking` 전이는 `UpperBodyTalk` 레이어에만 존재 | `Suspect.controller` 파싱으로 재확인: `IsTalking` 조건 전이 2개(`Sitting Idle ⇄ EmotionBlendTree`) 모두 `UpperBodyTalk`, Base Layer 는 `isWalking/isSitting` 만. B-3 근거 보강 |
| LOW: `Inter_Manager` 비활성·파괴 시 `UIFocus` 소유가 남음 | B-6 과 동일 |
| 부모 `swan` 등은 `Suspect.prefab` 인스턴스이며 프리팹 내장 `SuspectEntrance` 가 별도로 존재 | 프리팹 파싱으로 재확인 (`Suspect.prefab` 내부 `character` 에 `SuspectEntrance`+Animator, `beautiful` 은 `InterragationRoom.prefab` 인스턴스). 본 세션 초안의 "내장 인스턴스 없음" 을 정정해 c-4 항목 5 에 반영 |
| 코루틴·UIFocus·순서·커서·시그니처 범주에서 결함 없음 | 본 세션 추적과 일치 |

---

## (c) 통합 세션 체크리스트

### c-1. 패치 적용

- [ ] 통합 브랜치에서 두 S2 워크트리의 `git diff -- Assets/Jeong/Scripts` 를 순서 무관하게 `git apply` + `UIFocus.cs`/`.meta` 복사 (이 세션과 동일 절차, 충돌 없음 확인됨). `git status --short` 가 `Assets/Jeong/Scripts` M 4 + ?? 2 인지 확인.
- [ ] 메인 트리에서 Unity MCP `refresh_unity` → `read_console` 에러 0.

### c-2. 인스펙터 연결 — `SuspectEntrance.suspectId` 5개 (명세 2-4 정정 표. **S2-A 보고서 3장의 "비워도 됨" 은 따르지 않는다**, B-1)

| 모델 오브젝트 (`SuspectEntrance` 호스트) | 부모 | 입력할 `suspectId` | `SuspectManager.suspectEntrances` 인덱스 (씬 확인) |
|---|---|---|---|
| `dancer` | `beautiful` | `beautiful` | 0 |
| `indian office woman` | `director` | `director` | 1 |
| `Ch31_nonPBR` | `reporter` | `reporter` | 2 |
| `Male Standing Pose` | `screening` | `screening` | 3 |
| `Ch22_nonPBR` | `swan` | `swan` | 4 |

- [ ] 5개 모두 `chatManager` 에 `GameManager/ChatManager` (프리팹 인스턴스, 원본 `Assets/Jiho/Prefabs/ChatManager.prefab`) 연결 권장. 비워도 `FindObjectOfType` 로 보완되지만 `GameManager` 가 비활성이면 실패한다.
- [ ] `ChatManager.suspectEntrance` 는 비운 채 유지 (현재 `{fileID: 0}`).
- [ ] 오버라이드는 `Main_Scene.unity` 에만 생긴다 (모델 fbx 프리팹 자체는 수정하지 않음).

### c-3. 인스펙터 연결 — `CanvasMouseController` (명세 3-4)

- [ ] `SuspectUI`(컴포넌트 fileID 540049526) 와 `InterUI`(컴포넌트 fileID 1817276935) 의 `CanvasMouseController.playerController` 를 `Player (Office)`(비활성) → `Player (Interrogation)`(활성, PlayerController fileID 1919491113) 으로 재연결.
- [ ] 재연결 후 Play 진입 직후 플레이어가 이동·회전되는지 확인 (B-5. `OnEnable` 이 `isUIActive=true` 를 넣지만 `PlayerController.Start` 가 되돌리는 순서 확인).

### c-4. Play Mode 시나리오 (명세 6장 1~4, MCP `manage_editor` + `read_console`)

1. [ ] E → 착석 → `swan` 선택 → 질문 → **`Ch22_nonPBR` 모델만** 말하기·감정 재생, 다른 4명 정지. 콘솔: `용의자 바인딩: 없음 -> swan (Ch22_nonPBR)` 1줄. `바인딩된 용의자(...)와 현재 심문 ID(...)가 달라` 경고가 **없어야** 한다 (있으면 c-2 누락).
2. [ ] 닫기 → 퇴장 → `director` 선택 → 질문 → `indian office woman` 에만 적용. 콘솔: `용의자 바인딩 해제: swan`, `용의자 바인딩: 없음 -> director (indian office woman)` 2줄. 퇴장이 끝나기 전에 다음 입장이 시작되면 `swan -> director` 1줄로 합쳐질 수 있음 (선택 UI 는 종료 후에만 열리므로 정상 흐름에서는 2줄).
3. [ ] 심문 중 WASD·마우스 회전 불가, 커서 표시. 종료 후 조작 가능·커서 잠김. `UIFocus.Count` 가 종료 후 0 (MCP `execute_code` 로 `UIFocus.Count` 읽기). 종료 첫 프레임의 커서 깜빡임(B-2)은 허용.
4. [ ] 질문 전송 직후 (응답 전) 다른 용의자로 전환하는 경로는 현재 UI 흐름에 없다 (선택 UI 는 종료 후 열림). 대신 "질문 전송 → 응답 전 닫기" 로 대체: `[대답 보류]` 대신 `바인딩된 용의자가 없어 감정 애니메이션(...)을 건너뜁니다` 로그, 애니메이션 미적용, 에러 없음 (B-3·B-4).
5. [ ] 명세 8장 마지막 메모: `FindObjectsOfType<SuspectEntrance>().Length` 를 콘솔로 확인해 보고서에 적는다. **5개가 아닐 수 있다**: 씬 파일에 직접 저장된 컴포넌트는 모델 5개뿐이지만, 부모 `swan`·`reporter`·`screening`·`director` 는 `Assets/Jeong/Prefabs/Suspect.prefab` 인스턴스이고 이 프리팹은 내부에 `character` 모델 프리팹(자체 `SuspectEntrance`+Animator, enabled) 을 품고 있다. `beautiful` 은 `InterragationRoom.prefab` 인스턴스이고 그 안에 다시 `Suspect` 가 중첩돼 있다. 활성 상태에 따라 최대 10개. 내장분은 `SuspectManager.suspectEntrances` 가 참조하지 않아 `TriggerWalkToChair` 가 오지 않으므로 바인딩·`UIFocus` 에는 영향이 없고, `EndInterrogationRoutine` 도 `IsSeated/IsMoving` 이 아니면 건너뛴다. 중복 모델이 화면에 보이는지는 별도 씬 문제(라운드 2 범위 밖)이니 관찰 결과만 적는다.

### c-5. 통합 세션 별도 작업 (코드 아님)

- [ ] 명세 4장 `Suspect.controller` 기립 전이 (a) 안 적용 후 `기립 전이가 없어 Idle 상태로 강제 전이` 로그가 사라지는지 확인.

---

## (d) 채택 권고

**그대로 채택 (코드 재작업 없음).**

근거:
- 합본 컴파일 error 0 / warning 0, 두 패치 충돌 없음, 변경 범위 `Assets/Jeong/Scripts` 6개 파일뿐 (명세 6장 완료 기준 충족).
- 명세 2-2·3-2 인터페이스와 시그니처가 모두 일치하고, 다른 폴더 호출부(`SuspectManager`, `ItemSlot`, `CanvasMouseController`) 와 씬 UnityEvent 가 쓰는 public 멤버가 그대로 있다.
- 입장 바인딩 → 퇴장 해제 → `UIFocus.Release` 순서, 코루틴 핸들 중지, null 가드가 흐름 추적상 성립한다. 🔴 없음.
- 유일한 🟠(B-1) 은 코드가 아니라 S2-A 보고서의 인스펙터 메모가 명세 정정 전 내용이라는 문서 불일치이며, 통합 명세가 (c-2) 표를 쓰면 해소된다. 나머지 🟡 는 라운드 3 정리 항목이거나 통합 세션의 Play Mode 확인 항목이다.

조건: 통합 명세에 (c-2) `suspectId` 5개 입력을 **필수** 로 명시할 것. 이를 빠뜨리면 컴파일·흐름은 정상이지만 감정 애니메이션이 전부 건너뛰어진다.
