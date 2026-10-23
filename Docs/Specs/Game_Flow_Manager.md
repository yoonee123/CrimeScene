---
task: UNITY-206
role: S2
---
# 명세: 게임 흐름 관리자 — 구역 전환

- 작성: `[브레인] CrimeScene` 세션, 2026-09-17. **상태: 확정 (2026-09-17 사용자 결정 4건 반영 — 9장).** 초안은 PR #163
- 계획 항목 **Q** (`Docs/Planning/Plan_Presentation_2026-10-27.md` 1-1, 2-1, 3장 2주차). Jira **UNITY-206**. UNITY-70(구역 전환 시 상태 유지 확인)을 흡수한다
- 담당: 정서윤. 범위: **`Assets/Jeong/Scripts/` 신규 스크립트 3개.** 씬 연결은 통합 세션, 팀원 코드 변경은 요청으로 전달(7장)
- 이 명세가 먼저 확정돼야 하는 이유: 현장 타이머(C, 김서연)·체포 판정(H, 한지호)·엔딩 화면(I-2, 김서연)·다시 하기(N, 한지호)가 **전부 이 관리자에게 전환을 요청**한다. 접점(3장)이 정해지면 병렬로 움직일 수 있다

---

## 1. 현재 상태 (2026-09-17 조사, `origin/main` `153ed9c`)

- `GameManager`·`GameFlow`·구역 상태 열거형은 `Assets/` 어디에도 **없다.** 메인 씬의 `GameManager` 는 컴포넌트 없는 빈 오브젝트다
- **`SceneManager.LoadScene` 호출이 프로젝트에 하나도 없다.** 로그인 성공(`Assets/Jiho/Scripts/AuthManager.cs:183-192`)은 `PlayerPrefs` 에 토큰을 쓰고 문구만 바꾼다 — 로그인에서 게임으로 넘어가는 경로가 없다
- 지금 "구역을 켜는" 코드는 하나뿐이다: `Assets/Sleepyeon/.../DoorController.cs:96-97` 의 `interrogationRoomObject.SetActive(true)`
- **끝났다는 신호를 내는 곳이 없다.** `OpeningSequence`(`Assets/Yeonju`)는 끝에서 전화벨만 울리고, `PhoneTrigger` 의 `M` 수신도 아무에게 알리지 않으며, 타이머 `Stopwatch`(`Assets/Sleepyeon/SourceCode/Stopwatch.cs`)는 0 이 되면 글자를 붉게 바꿀 뿐 이벤트·공개 API 가 없다 (2026-10-14 해소: 전화는 E 수신 뒤 `PhoneTrigger.onCallFinished` 가 알린다 — UNITY-253, PR #433)
- 커서 잠금을 만지는 곳이 5군데다. `PlayerController.cs:64-76` 이 매 프레임 덮어쓰는 최종 권한자이고(`UIFocus.IsAnyOpen` 과 `isUIActive` 를 본다), `SuspectManager.OnEnable`(:76-77)·`RoomInventoryManager.OnEnable`(:154-155)·`CanvasMouseController`·`OpeningSequence` 가 각자 푼다
- `CanvasMouseController` 는 `UIFocus` 를 거치지 않고 `playerController.isUIActive = true` 를 직접 쓴다. 그 캔버스가 켜진 채 플레이어 오브젝트가 꺼지면 `isUIActive` 가 true 로 남는다
- `SuspectManager.OnEnable` 은 켜질 때마다 서버 GET 을 보낸다. 심문 구역 루트를 켜고 끄면 그때마다 다시 받아 온다(해롭지 않다. 알려진 동작으로 둔다)
- `PlayerController.Start`(:37)는 `Camera.main` 을 한 번 잡는다. 플레이어가 둘 다 켜진 순간에 Start 가 돌면 다른 쪽 카메라를 잡을 수 있다 → **이전 플레이어를 끈 뒤에 다음 플레이어를 켠다**(4장 순서)

## 2. 설계 원칙

1. **관리자는 루트 오브젝트와 플레이어 오브젝트를 켜고 끄기만 한다.** 구역 안에서 무슨 일이 일어나는지는 모른다. 구역 쪽이 "나 끝났다"를 관리자에게 요청한다
2. **씬을 로드하지 않는다.** `DontDestroyOnLoad` 도 쓰지 않는다
3. **기본값은 지금 동작 그대로다.** `startZone` 의 기본은 `Interrogation` 이고 그 구역 설정은 현재 씬의 활성 상태와 같다. 이 스크립트가 머지·연결돼도 다른 구역을 연결하기 전까지는 아무것도 달라지지 않는다 — 팀원 작업을 막지 않는다
4. 팀원 폴더의 코드를 고치지 않는다. 팀원이 호출할 **공개 API 한 벌**과, 코드 수정 없이 쓸 수 있는 **트리거 볼륨**을 제공한다

## 3. 접점 (팀에 공유할 부분 — 확정 대상)

```csharp
public enum GameZone { None, Title, Opening, Field, Interrogation, Ending }   // Title 은 예약값. 타이틀은 Login 씬에 있어 메인 씬에는 Title 구역을 만들지 않는다

public class GameFlowManager : MonoBehaviour
{
    public static GameFlowManager Instance { get; }          // 씬에 하나. 없으면 null
    public GameZone Current { get; }
    public bool? LastAccuseCorrect { get; }                  // 엔딩 화면이 읽는다. 지목 전에는 null

    public event System.Action<GameZone, GameZone> OnZoneChanged;   // (이전, 다음). 전환이 끝난 뒤 한 번

    public void RequestZone(GameZone next);                  // 같은 구역이면 무시
    public void RequestEnding(bool accuseCorrect);           // LastAccuseCorrect 를 적고 Ending 으로
    public void Restart();                                   // LastAccuseCorrect 를 비우고 startZone 으로

    // 버튼·UnityEvent 연결용 (인자 없는 래퍼)
    public void GoOpening(); public void GoField(); public void GoInterrogation();
}
```

| 누가 | 언제 | 무엇을 부르나 |
|---|---|---|
| 로그인 씬 → 메인 씬 | 로그인 성공 | `LoginSceneLoader`(5-2)가 `Main_Scene` 을 로드한다. 메인 씬은 `startZone`(오프닝)에서 시작한다 |
| 오프닝 → 현장 | 문을 지나갈 때 | 코드 수정 없이 `ZoneTriggerVolume`(5-1)을 문 뒤에 둔다. 현장 구역이 생기기 전까지는 대상을 `Interrogation` 으로 둔다. **→ 2026-10-14 실제로는 사무실 문 앞 `ZoneDoor`(E, 페이드)로 했다**(UNITY-97, `Specs/Field_Flow_Timer.md` 4장). `ZoneTriggerVolume` 은 배치되지 않은 채 2026-10-16 지웠다(#511) |
| 현장 타이머 (C, 김서연) | 0 이 됐을 때 | `GameFlowManager.Instance?.RequestZone(GameZone.Interrogation)`. **→ 2026-10-14 정서윤 `FieldRoomTimer`(방마다 4분 — 2026-10-22 2분에서 늘림, 다섯 방 소진 때)와 현장 출구 `ZoneDoor` 가 부른다**(UNITY-97) |
| 체포 판정 (H, 한지호) | `/api/accuse` 응답을 받은 뒤 | `RequestEnding(isCorrect)` |
| 엔딩 화면 (I-2, 김서연) | 켜질 때 | `LastAccuseCorrect` 를 읽어 영상 선택 |
| 다시 하기 (N, 한지호) | 서버 초기화 5건이 끝난 뒤 | `Restart()` — `startZone`(오프닝)으로 돌아간다. 로그인 씬으로는 가지 않는다 |
| 오디오 (L, 채연주) | — | `OnZoneChanged` 를 구독해 `AudioManager.PlayBGM` |

`Instance` 가 null 일 수 있다(팀원 개인 테스트 씬에는 관리자가 없다). 호출하는 쪽은 `?.` 로 부른다.

## 4. 동작

### 4-1. 인스펙터

```csharp
[System.Serializable]
public class ZoneEntry {
    public GameZone zone;
    public GameObject[] roots;      // 이 구역에서 켜질 루트들
    public GameObject player;       // 이 구역의 플레이어. 없으면 null (타이틀·엔딩)
}
[SerializeField] private ZoneEntry[] zones;
[SerializeField] private GameZone startZone = GameZone.Interrogation;
```

- **코드의 기본값은 `Interrogation` 으로 둔다**(원칙 3). 발표용 값은 `Opening` 이며, 통합 세션이 오프닝 구역을 연결하고 왕복을 확인한 뒤 인스펙터에서 바꾼다(9장 3번). **2026-10-14 씬 값을 `Opening` 으로 바꿨다**(씬 PR #445, 9장 5번)
- 같은 오브젝트가 여러 구역의 `roots` 에 들어가도 된다(공용 UI 등). 전환 때 **다음 구역에도 들어 있는 오브젝트는 끄지 않는다**
- **`roots` 에는 "그 구역에 있는 동안 항상 켜져 있는 것"만 넣는다 (2026-09-18 확정, 통합 실측).** 관리자는 `roots` 를 무조건 켜므로, 평소 꺼 둔 채 다른 스크립트가 필요할 때 켜는 UI(`InterUI`·`SuspectUI`)를 넣으면 구역에 다시 들어올 때 선택 창이 열린 채 시작하고 플레이어가 막힌다. 그런 UI 는 `roots` 에서 빼고 자기 관리자(`Inter_Manager`·`SuspectManager`)가 켜고 끈다. 통합 지시서 2-2 의 "`InterUI`·`SuspectUI` 를 넣는다"는 이 이유로 폐기했다. 현재 연결: Interrogation = [`InterragationRoom`] + `Player (Interrogation)`, Opening = [`Office Room`] + `Player (Office)`
- `zones` 에 없는 구역을 요청하면 `Debug.LogWarning` 을 남기고 무시한다(예외를 던지지 않는다)

### 4-2. 전환 순서 (`RequestZone`)

1. 다음 구역이 현재와 같거나 설정에 없으면 끝
2. `UIFocus.ReleaseAll()`
3. 이전 구역의 플레이어에 `PlayerController` 가 있으면 `isUIActive = false` 로 되돌린 뒤 **플레이어를 끈다**
4. 이전 구역의 `roots` 중 다음 구역에 없는 것을 끈다
5. 다음 구역의 `roots` 를 켠다 → **그다음에** 플레이어를 켠다
6. 다음 구역에 플레이어가 없으면 `Cursor.lockState = None`, `Cursor.visible = true`. 플레이어가 있으면 커서는 건드리지 않는다(`PlayerController` 가 매 프레임 정한다)
7. `Current` 갱신 → `OnZoneChanged(이전, 다음)`

### 4-3. 시작 (`Start`)

- `Awake` 에서 `Instance` 를 잡는다. 이미 있으면 자신을 비활성화하고 경고를 남긴다
- `Start` 에서 **`startZone` 이 아닌 구역의 `roots`·플레이어를 끄고** `startZone` 을 4-2 의 5~7 로 켠다. `zones` 가 비어 있으면 아무것도 하지 않는다(원칙 3)
- 전환은 한 프레임 안에 끝난다. 페이드는 이 명세 범위 밖이다(UNITY-35, 채연주 — `OnZoneChanged` 에 붙이면 된다)

### 4-4. 상태 유지 (UNITY-70 흡수)

증거 인벤토리·수첩은 구역 루트 **밖**의 오브젝트에 있어야 전환해도 남는다. 관리자는 아무것도 저장하지 않는다. 통합 단계에서 "현장에서 주운 증거가 심문실 아이템 창에 있는가"(계획서 9/28 체크)를 확인 항목으로 둔다 — 인벤토리 오브젝트가 어느 루트 아래에 있는지는 통합 세션이 에디터로 확인한다.

## 5. 보조 스크립트

### 5-1. `ZoneTriggerVolume`

> **2026-10-16 삭제(#511, UNITY-256)** — 한 번도 씬에 배치되지 않았다. 구역 사이 전환은 `ZoneDoor`(오프닝·현장 출구)·`FieldRoomTimer`(다섯 방 소진)·지목(`RequestEnding`)이 맡는다. 아래는 당시 설계 기록이다.

```csharp
public class ZoneTriggerVolume : MonoBehaviour {
    [SerializeField] private GameZone target;
    [SerializeField] private bool once = true;
    // OnTriggerEnter: other.CompareTag("Player") 이면 GameFlowManager.Instance?.RequestZone(target)
}
```

팀원 코드를 고치지 않고 "문을 지나면 다음 구역"을 만들기 위한 것이다. 오프닝의 `DoorController` 는 그대로 두고 문 뒤에 이 볼륨을 둔다. **되돌아가는 볼륨은 두지 않는다** — 진행은 한 방향이다(`100_game_design.md` 1.1).

### 5-2. `LoginSceneLoader` (로그인 씬 → 메인 씬)

`AuthManager`(`Assets/Jiho`)는 로그인에 성공하면 `PlayerPrefs` 의 `AuthToken`·`UserNickname` 을 쓰고 문구만 바꾼다(:183-192). 성공 이벤트가 없으므로 **`AuthManager` 를 고치지 않고 `AuthToken` 키로 성공을 알아챈다.**

```csharp
public class LoginSceneLoader : MonoBehaviour {
    [SerializeField] private Button loginButton;                 // AuthManager 의 로그인 버튼과 같은 버튼
    [SerializeField] private string nextSceneName = "Main_Scene";
    [SerializeField] private float delayAfterSuccess = 1.0f;     // 환영 문구를 읽을 시간
    [SerializeField] private float timeout = 15f;                // 이 시간 안에 토큰이 안 생기면 감시를 멈춘다
}
```

- `Awake`: `loginButton.onClick.AddListener(OnLoginClicked)`. `loginButton` 이 비어 있으면 경고를 남기고 아무것도 하지 않는다
- `OnLoginClicked`: `PlayerPrefs.DeleteKey("AuthToken")` → 감시 시작. 로그인을 시도하는 순간 옛 토큰을 지우므로, 그 뒤에 키가 생기면 **이번 시도가 성공한 것**이다(지난 실행의 토큰이나 같은 값의 토큰에 속지 않는다). 요청 응답은 몇 프레임 뒤에 오므로 클릭 시점에 지워도 `AuthManager` 와 순서가 엉키지 않는다
- 감시(코루틴): `PlayerPrefs.HasKey("AuthToken")` 이고 값이 비어 있지 않으면 `delayAfterSuccess` 뒤 `SceneManager.LoadScene(nextSceneName)`. `timeout` 이 지나면 멈춘다(실패한 로그인). 감시 중에 다시 클릭되면 처음부터 다시 센다. 로드는 한 번만 한다
- `Application.CanStreamedLevelBeLoaded(nextSceneName)` 이 false 면 로드하지 않고 `Debug.LogError` 로 "빌드 씬 목록에 없음"을 남긴다 — **빌드 씬 목록(UNITY-208)이 선행 조건이다**
- 이 프로젝트의 유일한 씬 로드다. 메인 씬에서 로그인 씬으로 돌아가는 경로는 만들지 않는다

## 6. 파일

| 파일 | 내용 |
|---|---|
| `Assets/Jeong/Scripts/GameFlowManager.cs` (신규) | 3·4장. `GameZone` 열거형을 같은 파일 위쪽에 둔다 |
| `Assets/Jeong/Scripts/ZoneTriggerVolume.cs` (신규 → 2026-10-16 삭제, #511) | 5-1 |
| `Assets/Jeong/Scripts/LoginSceneLoader.cs` (신규) | 5-2 |
| `Docs/Reviews/<작업한 날짜>_S2_GameFlowManager.md` | 보고서. 인스펙터 연결 메모 포함 |

- 기존 파일은 고치지 않는다. `.meta` 는 에디터가 만든다 — 워크트리에는 에디터가 없으므로 **`.meta` 없이 커밋하고 통합 세션이 메인 트리에서 생성·커밋**한다
- 검증용으로 구역마다 `[ContextMenu]` 메서드를 둔다(백그라운드 에디터에 키 입력을 넣을 수 없어 통합 세션이 메서드 경로로 확인한다)
- 코딩 규약은 `Docs/201_common.md` (네임스페이스·asmdef 없음, 인스펙터 연결 + `FindObjectOfType` 폴백)

## 7. 팀원에게 전달할 것 (이 명세로 고치지 않는다)

| 대상 | 내용 |
|---|---|
| 김서연 `Stopwatch.cs` | 0 이 된 순간 한 번 `GameFlowManager.Instance?.RequestZone(GameZone.Interrogation)` 호출. 시작·정지 공개 메서드가 없어 구역 진입 때 다시 세려면 `OnEnable` 에서 초기화가 필요하다 |
| 김서연 `CanvasMouseController.cs` | `isUIActive` 직접 쓰기 → `UIFocus.Acquire/Release` 로 바꾸기를 권한다(4-2 의 3번은 그때까지의 방어) |
| 한지호 `AuthManager.cs` | 고치지 않는다. 다만 `LoginSceneLoader` 가 `PlayerPrefs` 의 `AuthToken` 키에 기대므로 **그 키 이름과 "성공했을 때만 쓴다"는 동작을 바꾸면 알려 달라**고 전달한다. `Login.unity` 에 컴포넌트를 붙이는 일은 통합 세션이 하며, 그 PR 은 `Assets/Jiho/` 가 바뀌므로 사용자가 직접 머지한다 |
| 한지호 (H·N) | 3장 표의 `RequestEnding`·`Restart` |
| 채연주 | `OnZoneChanged` 로 BGM 전환. `AudioManager` 와 `AudioSystem` 이 둘 다 `DontDestroyOnLoad` 싱글톤이다 — 충돌 여부 확인 요청 |

## 8. 검증

1. 워크트리 배치모드 컴파일 — `error CS` 0
2. S3: 4-2 순서(특히 3 → 5 의 끄고 켜는 순서), 공용 루트를 끄지 않는지, `zones` 가 비었을 때 무동작인지
3. `LoginSceneLoader`: 클릭 전에 있던 옛 토큰으로는 로드하지 않는지, 실패한 로그인 뒤 `timeout` 으로 멈추는지, 로드가 한 번만 일어나는지(S3 는 코드로, 통합은 로그인 씬 Play Mode 로)
4. 통합(메인 트리, 에디터): `GameManager` 에 컴포넌트 추가, `Interrogation` 구역 하나만 채운 상태에서 **기존 심문 동선이 그대로인지** → `Opening` 구역을 채우고 `[ContextMenu]` 로 Opening ↔ Interrogation 왕복, 커서·이동·`Camera.main` 확인

## 9. 확정 사항 (2026-09-17 사용자 결정)

1. **타이틀·로그인은 `Login.unity` 에 둔다.** 메인 씬에 타이틀 구역을 만들지 않는다. `GameZone.Title` 은 예약값으로만 남긴다
2. **로그인 성공 → `Main_Scene` 로드는 정서윤이 만든다**(5-2 `LoginSceneLoader`). `AuthManager` 는 고치지 않는다
3. **오프닝을 시연에 넣는다.** 발표용 `startZone` 은 `Opening` 이고 `Restart()` 도 오프닝으로 돌아간다. 코드 기본값은 `Interrogation` 으로 두고 통합 세션이 인스펙터에서 바꾼다(4-1)
4. **심문실에서 현장으로 돌아가는 동선은 없다.** 현장에서 타임어택으로 증거를 찾고 심문실에서 쓰는 한 방향 구조다(`100_game_design.md` 1.1). `RequestZone` 자체는 방향을 막지 않는다 — 되돌아가는 호출부를 만들지 않는 것으로 지킨다
5. **(2026-09-18 통합 결과)** 씬에는 Interrogation·Opening 두 구역만 연결했고 `startZone` 은 **`Interrogation` 으로 저장**했다(9-3 의 "통합 세션이 Opening 으로 바꾼다"는 보류). 이유: 오프닝 → 현장 출구가 아직 없어(`205_audio_sequence.md` 2장) Opening 에서 시작하면 검증 메뉴 없이는 빠져나올 수 없고, 팀원 전원이 Play 마다 오프닝 40초를 봐야 한다. Opening 으로 바꾸는 시점은 오프닝 → 현장 전환이 붙은 뒤다. 미결(브레인): 구역 전환 때 열린 수첩을 닫을지(권고: 닫는다 — `UIFocus.ReleaseAll` 뒤 다음 프레임에 `NotebookToggle.SyncFocus` 가 다시 잡아 새 플레이어가 막힌다)
   - **→ 2026-10-14 둘 다 해소** (현장 묶음 통합 — 코드 PR #418·#427, 씬 PR #445, `Reviews/2026-10-13_Integration_FieldBundle.md`)
     - **`startZone = Opening`** 으로 저장했다(9-3 보류 해제, 코드 기본값은 그대로 `Interrogation`). 오프닝 → 현장 출구가 붙었기 때문이다 — 사무실 문 앞 `ZoneDoor`(`현장으로 출발 [E]` → 페이드 → Field, `Specs/Field_Flow_Timer.md`). 현장 → 심문실은 방 시간 소진·현장 출구 `ZoneDoor` 로 간다. `ZoneTriggerVolume` 은 여전히 씬에 두지 않는다(2026-10-16 파일 삭제, #511)
     - **수첩은 닫는다** — `NotebookToggle` 이 `OnZoneChanged` 를 받아 열린 수첩을 소리 없이 닫고 자기 차단을 푼다. Tab 은 허용 구역(기본 Field·Interrogation)에서만 열린다(UNITY-252, `Specs/Notebook_Zone_Guard.md`)
