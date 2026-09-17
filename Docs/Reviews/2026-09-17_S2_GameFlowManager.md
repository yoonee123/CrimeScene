# S2 구현 보고: 게임 흐름 관리자와 로그인 씬 로더 (UNITY-206)

- 작성: `[S2 Game_Flow_Manager]`, 2026-09-17. 워크트리 `.claude/worktrees/wizardly-cerf-15d841`, 브랜치 `feat/unity-206-game-flow-manager` (`origin/main` `f5c8711` 에서 분기해 작업, 커밋 뒤 `226a6dc`(PR #167) 위로 리베이스 — 그 사이 명세·`Assets/` 변경 없음)
- 입력: `Docs/Specs/Game_Flow_Manager.md` (origin/main 판, 2026-09-17 확정)
- 상태: **IMPLEMENTED**. 다음은 S3 검증(명세 8장 2·3번) → 통합(8장 4번)
- 기존 스크립트·씬·프리팹·`.meta` 는 고치지 않았다. 새 `.cs` 3개의 `.meta` 는 커밋하지 않았다 — 통합 세션이 메인 트리 에디터에서 생성·커밋한다

## 1. 변경 파일

| 파일 | 줄 수 | 내용 |
|---|---|---|
| `Assets/Jeong/Scripts/GameFlowManager.cs` (신규) | 383 | `GameZone` 열거형(파일 위쪽) + 관리자. 명세 3·4장 |
| `Assets/Jeong/Scripts/ZoneTriggerVolume.cs` (신규) | 58 | 명세 5-1 |
| `Assets/Jeong/Scripts/LoginSceneLoader.cs` (신규) | 110 | 명세 5-2 |
| `Docs/Reviews/2026-09-17_S2_GameFlowManager.md` (신규) | 이 문서 | |

`git diff --stat origin/main` 은 5장에 원문으로 붙였다.

### 1-1. 구현 요약

- **`GameFlowManager`** — 공개 API 는 명세 3장 그대로다(`Instance`, `Current`, `LastAccuseCorrect`, `OnZoneChanged`, `RequestZone`, `RequestEnding`, `Restart`, `GoOpening`/`GoField`/`GoInterrogation`). `ZoneEntry` 는 관리자 안의 중첩 클래스다(전역 이름을 늘리지 않으려고)
  - `RequestZone` 은 4-2 순서대로다: ① 같은 구역·미설정 구역이면 끝 → ② `UIFocus.ReleaseAll()` → ③ 이전 플레이어의 `PlayerController.isUIActive = false` 후 끄기 → ④ 이전 `roots` 중 다음 구역에 없는 것만 끄기 → ⑤ 다음 `roots` 켜기 → 다음 플레이어 켜기 → ⑥ 플레이어 없는 구역이면 커서 해제 → ⑦ `Current` 갱신 → `OnZoneChanged(이전, 다음)`. ⑤~⑦ 은 `Enter()` 하나로 묶어 `Start` 와 같이 쓴다
  - `Start`: `zones` 가 비면 즉시 반환(무동작). 아니면 시작 구역이 아닌 구역의 플레이어·`roots` 를 끄고(시작 구역에도 들어 있는 오브젝트는 남긴다) `Enter(None, startZone)`. 첫 이벤트는 `(None, startZone)` 으로 나간다
  - `Awake`: `Instance` 가 이미 있으면 경고 후 `enabled = false`(컴포넌트만 끈다 — `GameManager` 오브젝트 자체는 끄지 않는다). `OnDestroy` 에서 자기 자신이면 `Instance = null`. `UIFocus` 와 같은 방식으로 `RuntimeInitializeOnLoadMethod(SubsystemRegistration)` 에서 정적 참조를 초기화한다(도메인 리로드를 끈 설정 대비)
  - 검증용 `[ContextMenu]`: `검증: Opening 으로` / `Field 로` / `Interrogation 으로` / `Ending 으로 (지목 결과 그대로)` / `Ending 으로 (정답)` / `Ending 으로 (오답)` / `Restart` / `현재 상태 로그`. 편집 모드에서 누르면 경고만 남기고 아무것도 하지 않는다(씬 오브젝트의 활성 상태가 저장되는 사고 방지)
- **`ZoneTriggerVolume`** — `OnTriggerEnter` 에서 `other.CompareTag("Player")` 면 `GameFlowManager.Instance.RequestZone(target)`. 관리자가 없으면 경고만 남긴다
- **`LoginSceneLoader`** — `Awake` 에서 `loginButton.onClick.AddListener`(비면 경고 후 무동작), 클릭 시 `PlayerPrefs.DeleteKey("AuthToken")` → 감시 코루틴(다시 클릭되면 멈추고 처음부터) → 키가 있고 값이 비어 있지 않으면 `delayAfterSuccess` 뒤 `Application.CanStreamedLevelBeLoaded` 확인 후 `SceneManager.LoadScene` 1회. `timeout` 이 지나면 감시를 멈춘다. 시간은 `Time.unscaledDeltaTime`·`WaitForSecondsRealtime` 으로 센다(`timeScale` 과 무관)

### 1-2. 기존 코드 확인 결과 (읽기만 함)

| 확인한 것 | 결과 |
|---|---|
| `PlayerController.isUIActive` 접근 수준 | `public bool isUIActive = false;` (`Assets/Jeong/Scripts/PlayerController.cs:21`) — 직접 대입 가능. 명세와 일치 |
| `UIFocus.ReleaseAll()` | `public static void ReleaseAll()` 있음 (`Assets/Jeong/Scripts/UIFocus.cs`). 호출 때마다 `[UIFocus] 모든 소유자를 해제합니다` 로그가 한 줄 나온다(소유자 0 이어도) |
| `PlayerController.Start` 의 `Camera.main` | `:37`. 명세 1장 기술과 일치. 끄고 나서 켜는 순서로 대응 |
| `AuthManager` 성공 경로 | `:187-189` 에서 `AuthToken`·`UserNickname` 을 쓰고 `PlayerPrefs.Save()`. 성공했을 때만 쓴다. 명세와 일치 |
| `AuthManager` 의 로그인 버튼 | `[SerializeField] private Button loginButton` (`:19`), `Start` 에서 `onClick.AddListener(OnLoginButtonClicked)` (`:66`). 클릭 핸들러(`:98-108`)는 토큰을 읽지 않고 요청 코루틴만 시작한다 → 같은 버튼에 리스너가 둘이어도 호출 순서와 무관하다 |
| `AuthToken` 을 읽는 다른 코드 | `Assets/` 전체에 **없다**(쓰는 곳은 `AuthManager.cs:187` 하나). 클릭 시 키를 지워도 영향받는 코드가 없다 |
| 플레이어 태그 관례 | `Inter_Trigger.cs:37`, `PhoneTrigger.cs:42` 등이 모두 `CompareTag("Player")` — 같은 관례를 따랐다 |
| 빌드 씬 목록 | `ProjectSettings/EditorBuildSettings.asset` 에 `Main_Scene`·`Login` 이 **둘 다 없다**. 명세대로 UNITY-208 이 선행 조건이며, 그 전에는 로그인에 성공해도 `LogError` 만 남는다 |

**명세와 실제 코드가 어긋난 곳은 없었다.**

## 2. 컴파일 결과

- 명령: `"C:/Program Files/Unity/Hub/Editor/2022.3.62f3/Editor/Unity.exe" -batchmode -quit -nographics -projectPath <워크트리> -logFile <스크래치패드>/compile.log` (워크트리에 `Library` 가 없어 전체 임포트부터 돌았다)
- 결과: **종료 코드 0, `error CS` 0건, `warning CS` 0건.** 로그 끝 `Exiting batchmode successfully now!`
- 새 스크립트 3개 모두 임포트됐고(`Start importing Assets/Jeong/Scripts/GameFlowManager.cs` 등) `Csc Library/Bee/artifacts/.../Assembly-CSharp.dll` → `CopyFiles Library/ScriptAssemblies/Assembly-CSharp.dll` 까지 진행됐다(`CompileScripts: 21632ms`)
- 배치모드 부산물 처리: 새 `.cs` 3개의 `.meta` 가 워크트리에 생겼지만 **커밋하지 않았다**(추적 안 함 상태로 남김 — guid 는 통합 세션이 메인 트리에서 만든 것이 정본이 된다). 배치모드가 건드린 `.vscode/settings.json`·`ProjectSettings/ShaderGraphSettings.asset` 은 `git restore` 로 되돌렸다. `Library/` 등은 `.gitignore` 대상이다
- 런타임(Play Mode) 검증은 하지 않았다 — 워크트리에는 에디터가 없다. 통합 세션 몫이다(명세 8장 4번)

## 3. 인스펙터 연결 메모 (통합 세션용)

사전 작업: 메인 트리 에디터에서 새 `.cs` 3개의 `.meta` 가 생성되면 같이 커밋한다.

### 3-1. 메인 씬 `GameManager` — `GameFlowManager` 추가

**1단계 (기존 동선 확인용, 명세 8장 4번 앞부분)**

| 필드 | 값 |
|---|---|
| `Zones` 크기 | 1 |
| `Zones[0].Zone` | `Interrogation` |
| `Zones[0].Roots` | 심문 구역에서 켜져 있어야 하는 루트들. 현재 씬에서 **활성인 구역 루트**를 넣는다(심문실 환경 루트, 심문 UI 캔버스 등 — 정확한 이름은 에디터에서 확인. 씬 파일 텍스트로 판단하지 않는다) |
| `Zones[0].Player` | `Player (Interrogation)` |
| `Start Zone` | `Interrogation` (코드 기본값 그대로) |

이 상태에서는 끌 다른 구역이 없으므로 시작 때 달라지는 것이 없어야 한다. 기존 심문 동선이 그대로인지 확인한다.

**2단계 (Opening 연결 후 왕복)**

| 필드 | 값 |
|---|---|
| `Zones[1].Zone` | `Opening` |
| `Zones[1].Roots` | `Office Room` (+ 오프닝 연출에 필요한 다른 루트가 있으면 같이) |
| `Zones[1].Player` | `Player (Office)` |
| `Start Zone` | 왕복 확인 뒤 `Opening` 으로 (명세 9장 3번) |

- **증거 인벤토리·수첩 오브젝트는 어느 구역의 `Roots` 에도 넣지 않거나, 두 구역 모두에 넣는다.** 구역 루트의 자식이면 전환 때 꺼진다(명세 4-4). 어느 루트 아래에 있는지 에디터로 확인한다
- 공용 UI 처럼 두 구역에서 다 쓰는 루트는 **양쪽 `Roots` 에 모두** 넣는다 — 그래야 전환 때 꺼지지 않는다
- `Roots` 에 넣은 오브젝트는 관리자가 활성 상태를 덮어쓴다. 씬에 저장된 활성 상태와 무관하게 시작 구역 것만 켜진다
- `Player` 에는 `PlayerController` 가 붙은 오브젝트(또는 그 부모)를 넣는다. 자식까지 찾는다(`GetComponentInChildren(true)`)
- 확인 경로: Play Mode 에서 `GameFlowManager` 컴포넌트 우클릭 → `검증: Opening 으로` ↔ `검증: Interrogation 으로`. 확인할 것: 커서 잠금, 이동·시점 회전, 켜진 플레이어의 카메라가 `Camera.main` 인지(두 플레이어 카메라가 모두 `MainCamera` 태그여도 한쪽만 활성이라 문제없어야 한다), 콘솔의 `[GameFlowManager] 구역 전환: A -> B` 로그, `검증: 현재 상태 로그`
- `DoorController.cs:96-97` 이 `interrogationRoomObject.SetActive(true)` 를 직접 한다. 그 오브젝트가 `Interrogation` 의 `Roots` 에 들어 있다면 문을 여는 순간 심문실이 미리 켜지고, 이후 `ZoneTriggerVolume` 이 전환하면서 오프닝 쪽을 끈다 — 충돌하지는 않지만 Opening 상태에서 심문 구역 루트가 켜져 있는 구간이 생긴다(`SuspectManager.OnEnable` 의 서버 GET 이 이때 나간다). 알려진 동작으로 두고 통합 때 눈으로 확인한다

### 3-2. 오프닝 문 뒤 — `ZoneTriggerVolume`

- 빈 오브젝트를 만들고(`Office Room` 아래여도 된다 — 전환 뒤에는 다시 쓰지 않는다) `BoxCollider`(**Is Trigger 켬**) + `ZoneTriggerVolume` 을 붙인다. 문을 지난 직후 플레이어가 반드시 통과하는 위치·크기로 둔다
- `Target` = `Interrogation` (현장 구역이 생기면 `Field`), `Once` = 켬
- `Player (Office)` 의 태그가 **`Player`** 여야 한다(에디터에서 확인). `CharacterController` 는 트리거 볼륨에 `OnTriggerEnter` 를 일으키므로 별도 Rigidbody 는 필요 없다(`Inter_Trigger` 와 같은 방식)
- 되돌아가는 볼륨은 두지 않는다(명세 5-1)

### 3-3. 로그인 씬 `Login.unity` — `LoginSceneLoader`

- `AuthManager` 가 붙은 오브젝트(또는 빈 오브젝트)에 `LoginSceneLoader` 추가
- `Login Button` = **`AuthManager` 의 `Login Button` 필드에 연결된 것과 같은 버튼**
- `Next Scene Name` = `Main_Scene`, `Delay After Success` = 1, `Timeout` = 15 (기본값)
- 선행 조건: 빌드 씬 목록에 `Assets/Main/Main_Scene.unity` 등록(UNITY-208). 지금은 목록에 없어 로그인에 성공하면 `LogError` 만 남는다
- 이 연결은 `Assets/Jiho/Login.unity` 를 바꾸므로 그 PR 은 사용자가 직접 머지한다(명세 7장)
- 확인: ① 옛 토큰이 `PlayerPrefs` 에 남은 상태에서 Play → 클릭 전에는 로드되지 않는다 ② 틀린 비밀번호로 클릭 → 15초 뒤 `감시를 멈춥니다` 로그, 로드 없음 ③ 맞는 계정 → 환영 문구 1초 뒤 `Main_Scene` 로드 1회

## 4. 명세와 다르게 한 점 · 명세가 정하지 않아 채운 점

명세를 거스른 곳은 없다. 아래는 명세가 말하지 않은 경우를 **안전한 쪽(무동작)으로** 채운 것이다. 채택 여부는 브레인이 판단한다.

| # | 위치 | 내용 | 이유 |
|---|---|---|---|
| D1 | `GameFlowManager.Start` | `zones` 는 찼는데 **`startZone` 이 `zones` 에 없으면** 경고를 남기고 아무것도 끄지 않는다 | 명세 4-3 대로 "시작 구역이 아닌 구역을 끄면" 전부 꺼진 빈 화면이 된다. 원칙 3(연결 전에는 달라지지 않는다)에 맞췄다 |
| D2 | `DeactivatePlayer`·`DeactivateRoots` | "다음 구역에도 들어 있으면 끄지 않는다"를 `roots` 뿐 아니라 **플레이어에도** 적용했다(두 구역이 같은 플레이어를 쓰거나, 한 구역의 플레이어가 다른 구역의 `roots` 에 들어 있는 경우). `isUIActive = false` 는 그 경우에도 되돌린다 | 같은 오브젝트를 한 프레임 안에 껐다 켜는 것을 피한다. 현재 씬은 구역마다 플레이어가 달라 해당 없음 |
| D3 | `Restart` | `Current == startZone` 일 때 `Restart()` 는 `LastAccuseCorrect` 만 비우고 **전환은 일어나지 않는다**(3장 "같은 구역이면 무시") | 명세 그대로의 귀결이다. 시연 동선(Ending → Opening)에는 영향 없다. 시작 구역 안에서 "다시 하기"로 구역을 재초기화해야 한다면 명세 추가가 필요하다 |
| D4 | `RequestEnding` | `Ending` 이 `zones` 에 없어도 `LastAccuseCorrect` 는 기록된다(전환만 경고 후 무시) | 명세 3장의 "적고 → Ending 으로" 순서 그대로 |
| D5 | `ZoneTriggerVolume` | `once` 는 **전환이 실제로 일어났을 때만** 소진한다(요청 뒤 `Current == target` 확인). 관리자가 없거나 구역이 미설정이면 다음 진입 때 다시 시도한다. `Start` 에서 isTrigger Collider 가 없으면 경고 | 미설정 상태에서 한 번 밟았다고 볼륨이 죽는 것을 막는다 |
| D6 | `LoginSceneLoader` | **성공을 알아챈 뒤의 클릭은 무시한다**(`successDetected`). 명세의 "감시 중에 다시 클릭되면 처음부터"는 성공 감지 전까지만 적용 | 환영 문구가 떠 있는 1초 사이에 버튼을 다시 누르면 방금 받은 토큰을 지우고 로그인 요청이 한 번 더 나간다. 로드 1회 보장과 토큰 보존을 위해 막았다 |
| D7 | `LoginSceneLoader` | `CanStreamedLevelBeLoaded` 가 false 면 `LogError` 후 끝. 이후 클릭도 무시된다(D6) — 토큰은 남는다 | 빌드 목록은 실행 중에 바뀌지 않으므로 재시도에 의미가 없다 |
| D8 | `GameFlowManager` | 검증 메뉴에 명세에 없는 `Ending (정답/오답)`·`Restart`·`현재 상태 로그` 를 더했다 | 통합 세션이 `LastAccuseCorrect`·`Restart` 경로를 메서드로 확인할 수 있게 |

## 5. `git diff --stat origin/main`

```
 Assets/Jeong/Scripts/GameFlowManager.cs       | 383 ++++++++++++++++++++++++++
 Assets/Jeong/Scripts/LoginSceneLoader.cs      | 110 ++++++++
 Assets/Jeong/Scripts/ZoneTriggerVolume.cs     |  58 ++++
 Docs/Reviews/2026-09-17_S2_GameFlowManager.md | 147 ++++++++++
 4 files changed, 698 insertions(+)
```

## 6. 팀원 전달 사항 (명세 7장)에 더할 것

| 대상 | 내용 |
|---|---|
| 전원 | `OnZoneChanged` 의 **첫 발행은 `(None, startZone)`** 이며 관리자의 `Start` 에서 나간다. 구독은 `Awake`/`OnEnable` 에서 하고, 늦게 켜지는 오브젝트는 구독 직후 `GameFlowManager.Instance.Current` 를 한 번 읽어 초기 상태를 맞춘다. 구독한 쪽은 `OnDisable`/`OnDestroy` 에서 해지한다 |
| 전원 | 전환 때마다 `UIFocus.ReleaseAll()` 이 불린다. 구역 전환을 넘어 UI 를 열어 둔 채 유지하려는 코드는 전환 뒤(`OnZoneChanged`)에 다시 `Acquire` 해야 한다 |
| 김서연 (I-2 엔딩 화면) | 엔딩 루트가 켜지는 시점(`OnEnable`)에 `LastAccuseCorrect` 는 이미 기록돼 있다(`RequestEnding` 이 먼저 적고 전환한다). 값이 `null` 이면 지목 없이 온 것(검증 메뉴 등)이므로 기본 영상을 고른다. Ending 구역에는 플레이어를 두지 않으면 관리자가 커서를 풀어 준다 |
| 김서연 (`DoorController`) | 문이 `interrogationRoomObject.SetActive(true)` 를 직접 하는 동작은 그대로 둬도 충돌하지 않는다. 다만 구역 전환은 문 뒤 `ZoneTriggerVolume` 이 맡으므로, 나중에 정리할 때는 그 줄을 빼도 된다(3-1 마지막 항목) |
| 한지호 (N 다시 하기) | `Restart()` 는 **현재 구역이 `startZone` 이면 전환하지 않는다**(D3). Ending 에서 부르는 시연 동선에는 영향 없다 |
| 한지호 (`AuthManager`) | 명세 7장 그대로 + 로그인 버튼을 다른 버튼으로 바꾸면 `LoginSceneLoader.loginButton` 도 같이 바꿔야 한다. `LoginSceneLoader` 는 로그인 버튼을 누를 때마다 `AuthToken` 키를 지운다(현재 이 키를 읽는 코드는 없다). **자동 로그인(저장된 토큰으로 건너뛰기)을 만들 계획이면 미리 알려 달라** — 지금 구조와 부딪힌다 |
| 채연주 (L 오디오) | 명세 7장 그대로. 첫 BGM 은 `(None, startZone)` 발행으로 받을 수 있다 |

## 7. 검증 요청 (S3)

명세 8장 2·3번. 특히:

1. `RequestZone` 의 3 → 5 순서(이전 플레이어 끄기가 다음 플레이어 켜기보다 먼저), `Start` 에서도 끄기가 `Enter` 보다 먼저인지
2. 공용 루트(두 구역 `roots` 에 모두 있는 오브젝트)가 전환·시작 때 꺼지지 않는지 — `IsUsedBy`
3. `zones` 가 비었을 때 `Start`·`RequestZone` 이 아무것도 건드리지 않는지(`RequestZone` 은 경고만)
4. `LoginSceneLoader`: 클릭 전의 옛 토큰으로 로드하지 않는지(감시는 클릭 뒤에만 시작), `timeout` 종료, 로드 1회(D6·D7)
5. 4장 D1~D8 의 판단이 명세 취지에 맞는지
