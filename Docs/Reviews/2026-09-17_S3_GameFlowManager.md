# S3 검증: 게임 흐름 관리자와 로그인 씬 로더

- 작성: `[S3 검증]` 세션, 2026-09-17. 워크트리 `.claude/worktrees/wizardly-sanderson-909f7f`
- 대상: PR #169, 브랜치 `feat/unity-206-game-flow-manager`
- **검증한 head: `2ae9a7f696100bd6fa5af1cc1e2e40c3e8be16a2`** (검증 시작·컴파일 뒤·보고서 작성 직전 세 번 `gh pr view 169 --json headRefOid` 로 확인, 변동 없음)
- 입력: 명세 `Docs/Specs/Game_Flow_Manager.md`(origin/main 판), S2 보고 `Docs/Reviews/2026-09-17_S2_GameFlowManager.md`(PR 브랜치 판). 브레인 판정: S2 보고 4장 D1~D8 전부 채택
- 방법: 범위 diff, 배치모드 컴파일 독립 재현, 코드 읽기(신규 3개 + 기존 `PlayerController`·`UIFocus`·`CanvasMouseController`·`SuspectManager`·`RoomInventoryManager`·`Inter_Manager`·`NotebookToggle`·`DoorController`·`AuthManager`). **런타임(Play Mode) 확인은 하지 않았다 — 워크트리에는 에디터가 없다. 아래 "추론"으로 표시한 항목은 통합 세션이 메인 트리에서 확인한다**
- 코드·씬·프리팹은 고치지 않았고 PR #169 브랜치에 커밋하지 않았다

## 1. 판정

**조건부 통과.**

- 명세 위반 없음. 3장 공개 API, 4-1 필드·기본값, 4-2 전환 순서, 4-3 시작, 5-1, 5-2 가 명세·S2 보고의 설명과 일치한다. D1~D8 은 설명대로 구현돼 있다
- 컴파일 `error CS` 0, `warning CS` 0
- 조건은 둘이다. 둘 다 **명세가 다루지 않은 경우**이고, 코드 수정 없이 인스펙터·씬 설정으로 피할 수 있어 불통과로 보지 않았다. 코드로 닫을지는 브레인이 판단한다
  - **F1** (중): 씬 로드 시점에는 "끄기가 켜기보다 먼저"가 보장되지 않는다 — `GameFlowManager.Start` 와 `PlayerController.Start` 의 실행 순서가 정해져 있지 않다. 통합 때 **시작 구역이 아닌 플레이어를 씬에 비활성으로 저장**하거나 Play Mode 로 확인해야 한다
  - **F2** (중): `ZoneTriggerVolume` 의 `fired` 가 되돌아오지 않아 **`Restart()` 뒤 두 번째 회차에서 오프닝 → 다음 구역 전환이 일어나지 않는다.** 통합 때 `Once` 를 끄면 피할 수 있다

## 2. 범위

`git diff --stat origin/main...2ae9a7f` (검증 시작 시 origin/main `81763b2`, 보고서 작성 시 `58882b2` — 그 사이 머지된 PR #168 은 `.cs` 를 바꾸지 않았고 세 점 diff 결과는 같다. `git merge-tree` 로 본 origin/main 과의 병합도 충돌 없음)

```
 Assets/Jeong/Scripts/GameFlowManager.cs       | 383 ++++++++++++++++++++++++++
 Assets/Jeong/Scripts/LoginSceneLoader.cs      | 110 ++++++++
 Assets/Jeong/Scripts/ZoneTriggerVolume.cs     |  58 ++++
 Docs/Reviews/2026-09-17_S2_GameFlowManager.md | 147 ++++++++++
 4 files changed, 698 insertions(+)
```

신규 `.cs` 3개 + 보고서 1건, 전부 `A`(추가). `.meta`·씬·프리팹·`ProjectSettings`·`Packages`·팀원 폴더 변경 0건. 커밋 1개(`2ae9a7f`). **통과.**

## 3. 컴파일 (독립 재현)

- PR head 를 detached 로 체크아웃하고 `Unity.exe(2022.3.62f3) -batchmode -quit -nographics -projectPath <워크트리> -logFile <스크래치>/compile.log` (`Library` 없는 상태에서 전체 임포트)
- **종료 코드 0, `error CS` 0건, `warning CS` 0건, `Scripts have compiler errors` 0건.** 로그 끝 `Exiting batchmode successfully now!`
- 새 스크립트 3개 임포트 확인(`Start importing Assets/Jeong/Scripts/GameFlowManager.cs` 등), `CopyFiles Library/ScriptAssemblies/Assembly-CSharp.dll`, `CompileScripts: 16152ms`. S2 보고 2장과 같은 결과다
- 부산물: `.vscode/settings.json`·`ProjectSettings/ShaderGraphSettings.asset` 은 `git restore` 로 되돌렸다. 새 `.cs` 3개의 `.meta` 는 삭제가 deny 규칙에 막혀 **워크트리에 추적 안 함 상태로 남아 있다**(커밋에 넣지 않았다. 7단계 정리 때 워크트리와 함께 없어진다)

## 4. 명세 대조

### 4-1. `GameFlowManager` (명세 3·4장)

| 항목 | 결과 | 근거 |
|---|---|---|
| 3장 공개 API 시그니처 | 일치 | `GameZone` 열거형 값·순서(`GameFlowManager.cs:6`), `Instance`(:40)·`Current`(:45)·`LastAccuseCorrect`(:50, `bool?`)·`OnZoneChanged`(:55)·`RequestZone`(:124)·`RequestEnding`(:163)·`Restart`(:172)·`GoOpening/GoField/GoInterrogation`(:179-181). setter 는 전부 `private` |
| 4-1 필드, 기본 `startZone = Interrogation` | 일치 | :32, :35. `ZoneEntry` 는 중첩 클래스(`[System.Serializable]`, :18) — 인스펙터 직렬화에 문제없다 |
| 4-2 ① 같은 구역·미설정이면 끝 | 일치 | :127, :134-138 (`LogWarning` 후 반환, 예외 없음). `zones` 가 비면 `FindEntry` 가 null 을 돌려 같은 경로로 끝난다 |
| 4-2 ② `UIFocus.ReleaseAll()` | 일치 | :144 — ①을 통과한 뒤에만 불린다(무시되는 요청은 UI 차단을 풀지 않는다) |
| 4-2 ③ `isUIActive=false` → 플레이어 끄기 | 일치 | :150 → `DeactivatePlayer` :228-238. 플래그 대입(:232)이 `SetActive(false)`(:237)보다 먼저다. `GetComponentInChildren<PlayerController>(true)` 라 비활성 자식도 찾는다 |
| 4-2 ④ 이전 roots 중 다음 구역에 없는 것만 끄기 | 일치 | :153 → `DeactivateRoots` :255 `!IsUsedBy(keep, root)` |
| 4-2 ⑤ 다음 roots 켜기 → 플레이어 켜기 | 일치 | `Enter` :189-198 → :200-203 |
| **끄기가 켜기보다 먼저** | **일치** | `RequestZone` 에서 :150·:153(끄기)이 :157 `Enter`(켜기)보다 앞이고 그 사이에 분기가 없다. `Start` 도 :104-115(끄기) → :118 `Enter`. 전환 경로에서 두 플레이어가 동시에 켜진 구간은 없다. **씬 로드 시점은 별개다 — F1** |
| 4-2 ⑥ 플레이어 없는 구역이면 커서 해제 | 일치 | :204-209. 플레이어가 있으면 커서를 건드리지 않는다 |
| 4-2 ⑦ `Current` 갱신 → 이벤트 | 일치 | :212 → :214. 구독자는 갱신된 `Current` 를 본다 |
| 4-3 `zones` 비면 무동작 | 일치 | :89-92 (`null` 과 길이 0 둘 다). `Current` 는 `None` 으로 남는다 |
| 4-3 중복 `Instance` | 일치 | :68-73 경고 후 `enabled = false` → 그 컴포넌트의 `Start` 는 돌지 않는다. `OnDestroy` 는 자기 자신일 때만 비운다(:80). 정적 초기화 :60-64 |
| 공용 루트를 끄지 않는가 | 일치 | `IsUsedBy`(:265-291)가 `roots` 와 `player` 를 모두 본다. 전환(:153)·시작(:113-114) 양쪽에 적용. D2 설명대로 플레이어에도 적용되고 그 경우에도 플래그는 되돌린다(:232 가 :235 검사보다 앞) |
| 예외 경로 | 없음 | `roots == null`(:189, :246, :277), `roots[i] == null`(:193, :255 — Unity `==` 라 파괴된 오브젝트도 걸린다), `player == null`(:200, :223), `zones[i] == null`(:108, :305), `keep == null`(:267) 전부 방어돼 있다. 중복 구역 항목은 예외 없이 첫 항목만 쓴다(부작용은 F6). `SetActive` 가 부르는 다른 컴포넌트의 `OnEnable`·`Awake` 예외는 엔진이 잡아 로그로 남기므로 전환이 중간에 끊기지 않는다. `OnZoneChanged` 구독자의 예외는 호출자로 올라가지만 그때는 `Current` 갱신까지 끝난 뒤라 상태는 일관된다 |
| D1 (시작 구역이 zones 에 없음) | 설명대로 | :95-101 — 아무것도 끄지 않는다 |
| D3 (`Restart` 가 시작 구역에서는 전환 없음) | 설명대로 | :174-175 → :127 |
| D4 (`Ending` 미설정이어도 기록) | 설명대로 | :165 가 :166 보다 앞 |
| D8 (검증 메뉴) | 설명대로 | :315-368. 편집 모드에서는 `IsPlayingForDebug` 가 막는다(:373-382) — 씬 활성 상태가 저장되는 사고 없음 |

### 4-2. `LoginSceneLoader` (명세 5-2)

| 항목 | 결과 | 근거 |
|---|---|---|
| 클릭 전의 옛 토큰으로 로드하지 않는가 | 통과 | 감시 코루틴은 `OnLoginClicked` 에서만 시작하고(`LoginSceneLoader.cs:73`), 시작 직전에 키를 지운다(:65). `Awake`·`Start`·`Update` 에 토큰을 읽는 코드가 없다 |
| 클릭 시 키 삭제 → 감시 | 통과 | :65 → :68-73 |
| `timeout` 종료 | 통과 | :80 `while (elapsed < timeout)`, :92 `Time.unscaledDeltaTime`, 끝나면 로그 후 `watchRoutine = null`(:95-96). `timeScale = 0` 이어도 센다 |
| 재클릭 시 재시작 | 통과 | :68-71 `StopCoroutine` 후 새로 시작, `elapsed` 는 지역 변수라 0 부터 |
| 로드 1회 | 통과 | :84 `successDetected = true` 뒤에는 클릭을 무시(:59-62)하므로 코루틴이 하나만 살아 있고 그 코루틴은 `LoadNextScene` 을 한 번만 부른다(D6) |
| `CanStreamedLevelBeLoaded` false | 통과 | :101-105 `LogError` 후 반환(D7). `successDetected` 가 true 로 남아 이후 클릭은 무시된다 — 브레인이 채택한 동작 |
| 파괴 시 정리 | 통과 | `OnDestroy` :49-55 리스너 해지. 코루틴은 오브젝트와 함께 없어진다 |
| 비활성 시 정리 | **부분** — F4 | 리스너는 `Awake` 에 달고 `OnDestroy` 에서만 뗀다(`OnDisable` 없음). 오브젝트가 비활성화되면 Unity 가 코루틴을 멈추는데 `watchRoutine`·`successDetected` 는 그대로 남는다 |
| `AuthManager` 와 같은 버튼, 순서 의존 | 없음 | `AuthManager.OnLoginButtonClicked`(`AuthManager.cs:98-107`)는 토큰을 읽지 않고 요청 코루틴만 시작한다. 코루틴은 `yield return www.SendWebRequest()`(:179)에서 반드시 한 프레임 이상 멈추므로 토큰 쓰기(:187)는 클릭 프레임에 일어날 수 없다 → 두 리스너 중 어느 쪽이 먼저 불려도 "삭제 → (나중에) 쓰기" 순서가 유지된다. 실제 등록 순서는 로더가 `Awake`, `AuthManager` 가 `Start`(:66)라 로더가 먼저다 |
| `AuthToken` 을 읽는 다른 코드 | 없음 | `Assets/**/*.cs` 전체 grep — 쓰는 곳은 `AuthManager.cs:187` 하나, 읽는·지우는 곳은 로더뿐. 회원가입·아이디 찾기·비밀번호 재설정 경로는 이 키를 쓰지 않는다 |

### 4-3. `ZoneTriggerVolume` (명세 5-1)

| 항목 | 결과 | 근거 |
|---|---|---|
| 태그 검사 | 통과 | `ZoneTriggerVolume.cs:37` `other.CompareTag("Player")`. 프로젝트 관례(`Inter_Trigger`, `PhoneTrigger`)와 같다 |
| `once` 는 전환 성공 때만 소진(D5) | 통과 | :50 요청 → :53 `manager.Current == target` 일 때만 `fired = true`. 관리자가 없으면(:44-48) 소진하지 않는다. 이미 `target` 구역에 있을 때 밟으면 전환 없이 소진되지만 해가 없다 |
| 되돌아가는 동선을 만들지 않는가 | 통과 | 볼륨 자체는 방향을 모른다(`target` 은 인스펙터 값). 되돌아가는 호출부·프리팹은 이 PR 에 없다. 명세 9장 4번대로 "두지 않는 것"으로 지킨다 |
| 회차 재시작 | **F2** | `fired` 를 되돌리는 코드가 없다 |

## 5. 발견 사항

심각도: **중** = 통합·시연에서 실제로 걸릴 수 있음, **하** = 드문 조건, **참고** = 알아 둘 것.

### F1 (중, 추론) 씬 로드 시점에는 "끄기 먼저"가 보장되지 않는다

- 위치: `GameFlowManager.cs:86-119` (`Start`), `PlayerController.cs:35-44`, `DoorController.cs:22-31, 63-74`
- 근거: 두 플레이어가 **씬에 활성으로 저장돼 있으면** 씬 로드 직후 `PlayerController.Start` 두 개와 `GameFlowManager.Start` 가 같은 프레임에 돈다. 프로젝트에 `DefaultExecutionOrder` 도 Script Execution Order 설정도 없어(grep 0건, `.meta` 의 `executionOrder` 도 0) 셋의 순서는 정해져 있지 않다. 플레이어 쪽 `Start` 가 먼저 돌면 `Camera.main`(:37)이 **다른 플레이어의 카메라**를 잡을 수 있고, 그 뒤 관리자가 그 플레이어를 끄면 시작 구역 플레이어는 꺼진 카메라의 Transform 을 회전시키게 된다(상하 시점·헤드 보빙 불능). `DoorController.FindPlayer` 의 `FindWithTag("Player")` 도 같은 이유로 다른 구역의 플레이어를 잡을 수 있다. 명세 1장이 적어 둔 위험이 전환 경로에서는 닫혔지만 시작 경로에는 남아 있다
- 1단계 연결(`Interrogation` 구역 하나)에서는 관리자가 아무것도 끄지 않으므로 지금과 같다. **2단계(Opening 연결)부터 해당된다**
- 코드 수정 없는 회피: 시작 구역이 아닌 플레이어(와 가능하면 그 구역 루트)를 **씬에 비활성으로 저장**한다. 그러면 그 `Start` 는 관리자가 켤 때까지 미뤄지고, 그때는 이전 플레이어가 이미 꺼져 있다. `startZone` 을 `Opening` 으로 바꿀 때 저장된 활성 상태도 같이 뒤집어야 한다
- 코드로 닫는 방법(권고, 채택은 브레인): `GameFlowManager` 에 `[DefaultExecutionOrder(-100)]` 을 붙이거나 시작 구역 외 끄기를 `Awake` 로 옮긴다. 어느 쪽이든 씬의 저장 상태에 기대지 않게 된다

### F2 (중, 추론) `Restart()` 뒤 `ZoneTriggerVolume` 이 다시 동작하지 않는다

- 위치: `ZoneTriggerVolume.cs:18, 32-35, 53-56`
- 근거: `fired` 는 한 번 true 가 되면 되돌리는 곳이 없다(`OnEnable`·`OnDisable` 없음, 구역 루트를 껐다 켜도 필드는 남는다). 명세 3장의 시연 동선은 Ending → `Restart()` → Opening 이고, 오프닝에서 다음 구역으로 가는 수단이 이 볼륨이다(`Once` 기본값 true, S2 메모 3-2 도 "켬"). 두 번째 회차에 문을 지나도 :32 에서 반환돼 **오프닝에 갇힌다**
- 코드 수정 없는 회피: 통합 때 `Once` 를 **끈다.** 끈 상태의 부작용은 없다 — 같은 구역 요청은 `RequestZone` 이 무시하고(:127), 전환 뒤에는 볼륨이 든 오프닝 루트가 꺼진다
- 코드로 닫는 방법(권고): `OnEnable` 에서 `fired = false`
- 같은 뿌리의 범위 밖 관찰: `Restart()` 는 구역 **안쪽 상태를 초기화하지 않는다**(명세 원칙 1 대로다). `DoorController.isOpen`, `OpeningSequence` 진행도, `Inter_Manager.isInterrogating`·착석 플래그(`Start` 에서만 초기화, `Inter_Manager.cs:64-78`)는 두 번째 회차에 앞 회차 값으로 남는다. "다시 하기"(N) 명세를 쓸 때 구역별 재초기화(`OnEnable` 또는 `OnZoneChanged` 구독)를 접점으로 정해야 한다 — 브레인에 전달

### F3 (하, 추론) 전환 도중의 재진입 요청에 방어가 없다

- 위치: `GameFlowManager.cs:186-215`
- 근거: `Current` 는 ⑦에서야 바뀐다. 다음 구역 `roots` 를 켜는 도중(:195) 어떤 컴포넌트의 `OnEnable` 이 `RequestZone(다른 구역)` 을 부르면 안쪽 전환이 끝까지 돈 뒤 바깥 `Enter` 가 남은 `roots` 와 플레이어를 마저 켠다 → 두 구역(플레이어 둘 포함)이 함께 켜진 채 `Current` 는 바깥 값이 된다. `OnZoneChanged` 구독자 안에서의 재요청은 ⑦ 뒤라 상태는 일관되지만 남은 구독자가 낡은 `(이전, 다음)` 을 나중에 받는다
- 지금 그런 호출부는 없다(`GameFlowManager` 를 참조하는 코드는 이 PR 의 세 파일뿐). 팀원 전달 사항에 "**`OnEnable`·`OnZoneChanged` 핸들러 안에서 `RequestZone` 을 부르지 않는다(필요하면 한 프레임 미룬다)**"를 더하기를 권한다. 코드로 닫으려면 전환 중 플래그로 경고 후 무시

### F4 (하, 추론) 성공 감지 뒤 1초 사이에 로더 오브젝트가 꺼지면 영구히 멈춘다

- 위치: `LoginSceneLoader.cs:84-86, 59-62`
- 근거: `successDetected = true`(:84) 뒤 `WaitForSecondsRealtime` 중에 로더가 붙은 GameObject 가 비활성화되면 코루틴이 멈춰 로드가 일어나지 않고, 다시 켜도 클릭이 전부 무시된다(:59). 또 오브젝트가 꺼진 상태에서 버튼이 눌리면 키만 지우고 `StartCoroutine` 은 Unity 오류 로그("game object is inactive")만 남긴다(예외는 아니다)
- 회피: 로더를 **패널 전환으로 꺼지지 않는 오브젝트**에 붙인다. S2 메모 3-3 의 "`AuthManager` 가 붙은 오브젝트"면 충분한데, 그 오브젝트가 `loginPanel` 아래가 아닌지 통합 때 에디터로 확인한다

### F5 (하, 추론) 응답이 `timeout` 보다 늦으면 성공해도 로드하지 않는다

- 위치: `LoginSceneLoader.cs:80, 95`, `AuthManager.cs:172-179`
- 근거: `AuthManager` 의 `UnityWebRequest` 에는 `timeout` 설정이 없다(무제한). 응답이 15초를 넘겨 오면 환영 문구는 뜨는데 감시는 이미 끝나 있다. 다시 누르면 정상 동작한다(키 삭제 → 새 요청). 명세 5-2 가 정한 동작 그대로이며 발표장 네트워크가 느릴 때만 해당 — 필요하면 인스펙터에서 `Timeout` 을 늘린다

### F6 (참고) 같은 구역이 `zones` 에 두 번 들어가면 둘째 항목이 조용히 꺼진다

- 위치: `GameFlowManager.cs:108, 296-312`
- `FindEntry` 는 첫 항목만 돌려주고 `Start` 는 참조 비교(`entry == start`)라, 시작 구역과 같은 `zone` 의 둘째 항목은 "다른 구역"으로 취급돼 꺼진다. 예외는 없다. 설정 실수이므로 통합 때 항목이 구역당 하나인지 본다(경고 로그를 넣으면 더 안전하다)

### F7 (참고) 토큰 도착과 재클릭이 한 프레임 안에 겹치면 방금 받은 토큰을 지운다

- 위치: `LoginSceneLoader.cs:59-65, 82`
- 토큰을 쓴 프레임과 감시 코루틴이 그것을 보는 프레임 사이(최대 1프레임)에 버튼이 다시 눌리면 `successDetected` 가 아직 false 라 키를 지우고 감시를 다시 시작한다. 같은 계정이면 두 번째 응답으로 정상 로드된다(1회). 사람 손으로 재현하기 어려운 창이다

### F8 (참고) 비활성화된 중복 관리자의 공개 메서드는 여전히 호출된다

- 위치: `GameFlowManager.cs:68-73`
- `enabled = false` 는 `Start` 만 막는다. 버튼 `UnityEvent` 가 중복 쪽 컴포넌트에 연결돼 있으면 그쪽의 `zones` 로 전환이 돈다. `GoXxx` 래퍼를 버튼에 걸 때는 **`Instance` 가 되는 컴포넌트**에 건다

## 6. 기존 코드와의 상호작용 (전부 추론 — 런타임 확인은 통합 몫)

| 상황 | 추론 | 결론 |
|---|---|---|
| 플레이어 있는 구역 → 플레이어 있는 구역 | 다음 `roots` 가 켜지며 `SuspectManager.OnEnable`(:76-77)·`RoomInventoryManager.OnEnable`(:154-155)이 커서를 푼다 → 이어서 플레이어가 켜진다. 첫 활성화면 `PlayerController.Start` 가 잠그고(:43), 아니면 다음 `Update`(:56)가 잠근다 | 커서가 풀린 상태는 **길어야 1프레임**. `IsBlocked` 가 false 이므로 입력 차단이 남지 않는다 |
| 이전 구역에 `CanvasMouseController` 캔버스가 열려 있었음 | ③에서 `isUIActive=false` → 플레이어 꺼짐 → ④에서 캔버스가 꺼지며 `OnDisable`(:35-51)이 플래그를 다시 false 로, **커서를 잠근다** | 다음 구역에 플레이어가 있으면 그 `PlayerController` 가 덮어쓴다. 플레이어가 없는 구역(Ending)이면 ⑥이 ④ **뒤에** 돌아 커서를 푼다 — 순서가 맞다. 단 그 캔버스가 어느 구역 `roots` 에도 안 들어 있으면 켜진 채 남고 플래그만 false 가 된다 → 통합 때 그 캔버스가 구역 루트 아래인지 확인 |
| 다음 구역의 `CanvasMouseController` 캔버스가 `activeSelf=true` 로 저장돼 있음 | `roots` 켜기에서 `OnEnable` 이 `isUIActive=true` 를 쓰고, 이어 **첫 활성화되는** 플레이어의 `Start`(:42)가 false 로 되돌린다 → 캔버스는 떠 있는데 커서가 잠긴다 | 관리자가 만든 문제가 아니다 — 지금도 씬 로드 때 같은 순서다(`OnEnable` 이 `Start` 보다 먼저). 그 캔버스가 비활성으로 저장돼 있는지만 확인 |
| 수첩을 연 채 전환(타이머 0 등) | ②가 `NotebookToggle` 의 소유를 지운다. 수첩이 구역 루트 밖이면 패널은 남고, `NotebookToggle.Update` 의 `SyncFocus`(:93, :178-191)가 다음 프레임에 다시 `Acquire` 한다 | 1프레임 동안 조작이 풀렸다가 다시 막힌다. 스스로 복구되지만, **수첩·인벤토리를 연 채 구역이 바뀌는 모습**이 시연에 맞는지는 기획 판단(전환 때 닫을지) — 브레인에 전달 |
| 심문 도중 전환(`RequestEnding`) | ② → ④에서 `Inter_Manager.OnDisable`(:86-95)이 `Release`. 착석·심문 코루틴은 꺼지며 멈춘다 | 조작 차단은 남지 않는다. 내부 플래그는 남는다(F2 의 범위 밖 관찰) |
| 오프닝에서 `DoorController.OpenDoor` 가 심문실 루트를 직접 켬(:96-97) | 관리자가 `Start` 에서 심문 플레이어를 **따로** `SetActive(false)` 했으므로 플레이어가 그 루트의 자식이어도 켜지지 않는다. `SuspectManager.OnEnable` 이 커서를 풀지만 오피스 플레이어의 `Update` 가 다음 프레임에 잠근다 | 플레이어·카메라 중복은 생기지 않는다. 다만 심문실 루트에 **플레이어 것이 아닌** `MainCamera`·`AudioListener` 가 있으면 이 구간에 2개가 된다 → 통합 확인 |
| `UIFocus.ReleaseAll` 로그 | 전환마다 `[UIFocus] 모든 소유자를 해제합니다` 한 줄 | 무해 |

## 7. 통합 세션이 Play Mode 에서 꼭 볼 것

1. **(F1)** 2단계 연결 뒤 Play 직후: 활성 `MainCamera` 1대·`AudioListener` 1개, 시작 구역 플레이어의 **상하 시점 회전과 헤드 보빙**이 되는지. 시작 구역이 아닌 플레이어를 씬에 비활성으로 저장했는지. `startZone` 을 `Opening` 으로 바꾼 뒤 한 번 더
2. **(F2)** `검증: Restart` 뒤 두 번째 회차에 문 뒤 볼륨이 다시 전환을 일으키는지 (`Once` 를 끄고 확인)
3. 1단계(`Interrogation` 하나)에서 기존 심문 동선이 그대로인지 — 콘솔에 `[GameFlowManager] 구역 전환: None -> Interrogation` 한 줄
4. Opening ↔ Interrogation 왕복 각각: 전환 직후 커서 잠김, 이동·시점, `Camera.main` 이 켜진 플레이어의 카메라인지, **두 번째 진입**(플레이어 `Start` 가 다시 돌지 않는 경우)에서도 같은지
5. 용의자 선택 UI·아이템 창(`CanvasMouseController`)을 연 채 `검증: Ending 으로 (정답)` → 커서가 **풀려** 있는지, `검증: 현재 상태 로그` 의 `LastAccuseCorrect=True`. 이어 `Restart` → 플레이어 조작이 막혀 있지 않은지(`isUIActive` 잔존 없음)
6. 수첩(Tab)을 연 채 전환 → 수첩이 남는지·조작 차단이 맞는지(6장 넷째 줄)
7. 문을 열어 심문실 루트가 미리 켜진 구간에 카메라·리스너 수, 커서 상태
8. 증거 인벤토리·수첩 오브젝트가 구역 루트 밖인지(명세 4-4), `zones` 에 구역당 항목 하나인지(F6)
9. `Login.unity`: ① 옛 토큰이 남은 상태로 Play → 클릭 전에는 로드 없음 ② 틀린 비밀번호 → 15초 뒤 `감시를 멈춥니다`, 로드 없음 ③ 맞는 계정 → 1초 뒤 `Main_Scene` 로드 1회 ④ 로더가 붙은 오브젝트가 회원가입·계정 찾기 패널 전환으로 꺼지지 않는지(F4) ⑤ 빌드 씬 목록 등록 전이면 `LogError` 만 남는지

## 8. 브레인에 넘기는 것 (S3 는 권고만 한다)

- F1·F2 를 코드로 닫을지(각 한두 줄), 통합 지시의 인스펙터 설정으로 둘지
- 팀원 전달 사항 추가: F3 의 재진입 금지, F8 의 버튼 연결 대상
- "다시 하기"(N) 명세의 구역 내부 재초기화 접점(F2 끝 관찰), 전환 때 열린 수첩·인벤토리를 닫을지(6장)
