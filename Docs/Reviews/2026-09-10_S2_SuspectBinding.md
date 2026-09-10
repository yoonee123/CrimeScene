# S2 보고서: 감정 애니메이션 용의자 바인딩 (S2-A)

- 세션: `[S2 애니바인딩] 감정 애니메이션 용의자 바인딩`, 2026-09-10
- 입력 명세: `Docs/Specs/Round2_SuspectBinding_UIFocus.md` 1-1절, 2장(S2-A), 6장
- 근거 리뷰: `Docs/Reviews/2026-09-08_S3_main_review.md` (b)절 H1 (수정안 (d)(e)절은 불채택, 참고하지 않음)
- 상태: 구현 완료, 배치모드 컴파일 통과. 커밋·푸시하지 않음 (워크트리에 변경만 남김)

---

## 1. 변경 파일별 요약

### 1-1. `Assets/Jeong/Scripts/ChatManager.cs`

- `ResolveSuspectAnimator()` 삭제. `FindObjectOfType<SuspectEntrance>()` 폴백 제거.
- 새 필드 `private SuspectEntrance boundSuspect` 추가. `suspectAnimator` 캐시는 `BindSuspect` 안에서만 갱신한다.
- 새 public API `BindSuspect(SuspectEntrance)`, `BoundSuspect` 추가 (2장 참고).
- `Awake`: 인스펙터 `suspectEntrance` 가 비어 있지 않을 때만 `BindSuspect(suspectEntrance)` 호출. 비어 있으면 아무것도 하지 않는다.
- `ApplySuspectEmotion(emotion)`:
  - `boundSuspect == null` 이면 로그 1줄(`[ChatManager] 바인딩된 용의자가 없어 ...`) 남기고 건너뜀. 말풍선·BPM 갱신은 호출부(`HandleServerResponse`)에서 그대로 진행된다.
  - `boundSuspect.SuspectId != currentSuspectId` 이면 경고 1줄 남기고 건너뜀. 바인딩은 유지한다 (해제는 퇴장 시에만, 명세 확정값).
  - `suspectAnimator == null` 이면 조용히 건너뜀 (경고는 `BindSuspect` 시점에 1회만).
- `BindSuspect` 교체 시 진행 중인 `talkingResetRoutine` 을 핸들로 멈추고 이전 애니메이터의 `IsTalking` 을 즉시 false 로 내린다.
- 라운드 1 규칙(보낸 용의자 ≠ 현재 용의자 응답은 기록에만 저장, `[대답 보류]` 로그) 은 손대지 않았다.
- 기존 public 시그니처 `SetCurrentSuspect(string)`, `SelectItemForAttack(string,string)`, `ClearSelectedItem()`, `OnClickSelectItemByName(string)`, 이벤트 3종, `suspectEntrance`/`interrogationUI` 필드는 그대로다. `SetCurrentSuspect` 는 바인딩을 바꾸지 않는다.

### 1-2. `Assets/Jeong/Scripts/SuspectEntrance.cs`

- 새 인스펙터 필드 (`[Header("감정 애니메이션 바인딩")]`):
  - `[SerializeField] private string suspectId = ""` (Tooltip 포함)
  - `[SerializeField] private ChatManager chatManager` (Tooltip 포함)
- 새 public 프로퍼티 `SuspectId` : `suspectId` 가 비어 있으면 `gameObject.name` 반환.
- 새 private 헬퍼 `ResolveChatManager()` : `chatManager` 가 비어 있으면 `FindObjectOfType<ChatManager>()` 로 보완해 캐시. 못 찾으면 경고 1줄.
- `TriggerWalkToChair()` 성공 경로: `walkRoutine = StartCoroutine(...)` 직후 `chatManager.BindSuspect(this)` 호출. 도착을 기다리지 않는다. 기존 조기 반환(이동 중/착석 중, 의자 미지정)에서는 바인딩하지 않는다.
- `LeaveChairRoutine` 마지막(상태 초기화 직후, 완료 로그 직전): `chatManager.BoundSuspect == this` 일 때만 `chatManager.BindSuspect(null)`. 다른 용의자가 이미 바인딩돼 있으면 건드리지 않는다.
- `FindObjectOfType<Inter_Manager>()` 도착 통지, `TriggerLeaveChair()`, `WaitForStandUp()` 등 나머지는 손대지 않았다. `TriggerWalkToChair()` 시그니처 유지.

---

## 2. 새 public API

| 클래스 | 멤버 | 설명 |
|---|---|---|
| `ChatManager` | `public void BindSuspect(SuspectEntrance entrance)` | 감정 애니메이션 대상 지정. `null` 이면 해제. 같은 인스턴스를 다시 넘기면 무시. 교체 시 이전 애니메이터 `IsTalking=false` + `ResetTalkingState` 코루틴 중지. 바인딩/해제마다 로그 1줄 |
| `ChatManager` | `public SuspectEntrance BoundSuspect { get; }` | 현재 바인딩된 용의자 (없으면 `null`) |
| `SuspectEntrance` | `public string SuspectId { get; }` | 인스펙터 `suspectId`, 비어 있으면 `gameObject.name` |

인스펙터 전용(직렬화) 신규 필드: `SuspectEntrance.suspectId`, `SuspectEntrance.chatManager` (둘 다 `[SerializeField] private`).

---

## 3. 인스펙터 연결 메모 (명세 2-4 그대로)

- `Main_Scene` 의 `SuspectEntrance` 5개: `suspectId` 는 비워 두어도 된다(오브젝트 이름 사용). `chatManager` 는 `GameManager/ChatManager` 연결 권장(비어 있으면 자동 탐색).
- `ChatManager.suspectEntrance` 는 비워 둔다(초기 바인딩 불필요).
- Jiho 전달(선택): `SuspectManager` 심문 버튼에서 `chatManager.BindSuspect(matchingEntrance)` 를 명시 호출해도 되지만, 이 명세대로면 **호출하지 않아도 동작**한다. 호출부 변경은 요구하지 않는다.

---

## 4. 택한 가정 (명세 밖 판단)

1. **바인딩 호출 위치**: `TriggerWalkToChair()` 에서 `StartCoroutine(WalkToChairRoutine())` 을 호출한 **직후** 에 `BindSuspect(this)` 를 호출했다. 명세는 "이동 코루틴을 시작하는 시점" 이라고만 했으므로, 코루틴이 실제로 시작된 뒤에 바인딩되도록 순서를 정했다. 두 호출 사이에 프레임이 지나지 않으므로 동작 차이는 없다.
2. **`ResolveChatManager` 의 "1회 보완"**: 인스펙터가 비어 있으면 처음 필요한 시점(입장 또는 퇴장)에 `FindObjectOfType<ChatManager>()` 로 찾아 캐시한다. 못 찾으면 경고를 남기고 다음 호출에서 다시 시도한다 (호출 지점이 입장·퇴장 두 곳뿐이라 비용 무시). `Start` 에서 미리 찾지는 않았다.
3. **`FindObjectOfType` 은 비활성 오브젝트를 찾지 못한다.** `ChatManager` 가 붙은 오브젝트가 비활성이면 자동 탐색이 실패한다. 3장 메모대로 `chatManager` 를 인스펙터로 연결하는 것을 권장한다.
4. **`BindSuspect` 의 동일성 비교**는 Unity `==` 를 쓴다. 바인딩된 용의자가 파괴된 뒤 `BindSuspect(null)` 이 오면 "같다"로 판정해 조기 반환하지만, 이 경우 `ApplySuspectEmotion` 의 `boundSuspect == null` 검사도 파괴된 참조를 null 로 보므로 애니메이션은 건너뛴다. 실사용 흐름(퇴장 완료 후 해제)에서는 발생하지 않는다.
5. **로그 색상 태그**: 기존 파일 관례(`<color=cyan>[ChatManager]</color>`)를 따랐다. 경고는 색상 없이 `Debug.LogWarning`.
6. `suspectId` 가 인스펙터에 들어 있어도 `gameObject.name` 과 다를 수 있다. 이 경우 `SuspectId` 는 인스펙터 값을 우선한다 (명세 그대로).

---

## 5. 컴파일 결과 (배치모드)

명령:

```
"C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe" -batchmode -quit -nographics -projectPath "C:\Unity\Workspace\CrimeScene\.claude\worktrees\fervent-moser-65826a" -logFile "C:\Unity\Workspace\CrimeScene\.claude\worktrees\fervent-moser-65826a\Logs\s2_compile.log"
```

- 종료 코드 0. 워크트리에 `Library` 가 없어 처음부터 재구축됐다 (`Rebuilding Library because the asset database could not be found!`).
- 로그 원문 요약 (`Logs/s2_compile.log`, 22,465줄):

| 항목 | 결과 |
|---|---|
| `grep -c "error CS"` | 0 |
| `grep -c "warning CS"` | 0 |
| Assembly-CSharp | `Csc Library/Bee/artifacts/1900b0aE.dag/Assembly-CSharp.dll (+2 others)` → `ILPostProcess` → `CopyFiles Library/ScriptAssemblies/Assembly-CSharp.dll` |
| Bee | `*** Tundra build success (12.99 seconds), 619 items updated, 672 evaluated` |

- 기존 warning 이 0이므로 증가 없음 (완료 기준 6장 충족).
- Unity 가 프로젝트를 열면서 `.vscode/settings.json`(`dotnet.defaultSolution` 을 워크트리 이름으로 변경) 과 `ProjectSettings/ShaderGraphSettings.asset`(줄바꿈만) 을 건드렸다. 내 변경이 아니므로 `git checkout --` 으로 되돌렸다. `Logs/` 는 gitignore 대상.

---

## 6. 확인하지 못한 것

- **Play Mode 검증 전부** (명세 6장 시나리오 1·2·4). 워크트리에는 Unity MCP 가 없어 S3 또는 통합 세션이 메인 트리에서 확인해야 한다. 특히:
  - 시나리오 1: `swan` 선택 → 질문 → swan 모델만 말하기·감정 재생, 콘솔에 `용의자 바인딩: 없음 -> swan (swan)` 1줄.
  - 시나리오 2: 닫기 → 퇴장 → `director` 선택 → 콘솔에 `용의자 바인딩 해제: swan` 과 `용의자 바인딩: 없음 -> director (director)`. (퇴장이 끝나기 전에 다음 용의자가 입장하면 `swan -> director` 1줄로 합쳐지고, 이후 swan 의 퇴장 완료는 `BoundSuspect != swan` 이라 해제하지 않는다.)
  - 시나리오 4: 응답 대기 중 전환 시 `[대답 보류]` 로그, 애니메이션 미적용 (라운드 1 회귀).
- `Main_Scene` 의 용의자 오브젝트 이름이 실제로 `swan/reporter/screening/director/beautiful` 인지는 명세 1-1·S3 리뷰 H5 의 기술을 믿었고 씬 파일을 열어 확인하지 않았다. 다르면 `suspectId` 인스펙터 값으로 맞춰야 하며, 다를 경우 `ApplySuspectEmotion` 이 "바인딩된 용의자와 현재 심문 ID 가 달라" 경고를 내고 애니메이션을 건너뛴다.
- `SuspectManager` 가 여전히 인덱스 매칭(`suspectEntrances[i]`)을 쓴다 (H5, Jiho 담당). 이 세션 범위 밖이며, 잘못 매칭되면 위와 같은 경고로 드러난다.
- 프리팹(`Assets/Jeong/Prefabs/Suspect*`)에 새 직렬화 필드가 기본값(빈 문자열, null)으로 들어가는 것 외의 에셋 변경은 없다. 프리팹 파일 자체는 수정하지 않았다.

---

- 워크트리: `C:\Unity\Workspace\CrimeScene\.claude\worktrees\fervent-moser-65826a` (브랜치 `claude/fervent-moser-65826a`, origin/main `e982d3a` 기준)
- `git diff --stat`:

```
 Assets/Jeong/Scripts/ChatManager.cs     | 70 +++++++++++++++++++++++++++------
 Assets/Jeong/Scripts/SuspectEntrance.cs | 40 +++++++++++++++++++
 2 files changed, 99 insertions(+), 11 deletions(-)
```
