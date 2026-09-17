# 명세(초안): 게임 흐름 관리자 — 구역 전환

- 작성: `[브레인] CrimeScene` 세션, 2026-09-17. **상태: 초안 — 사용자 확정 전.** front matter 를 일부러 붙이지 않았다(붙이는 순간 작업 보드에 READY 로 올라간다). 9장의 ⚠ 가 정해지면 `task: UNITY-206` · `role: S2` 를 붙여 배포한다
- 계획 항목 **Q** (`Docs/Planning/Plan_Presentation_2026-10-27.md` 1-1, 2-1, 3장 2주차). Jira **UNITY-206**. UNITY-70(구역 전환 시 상태 유지 확인)을 흡수한다
- 담당: 정서윤. 범위: **`Assets/Jeong/Scripts/` 신규 스크립트만.** 씬 연결은 통합 세션, 팀원 코드 변경은 요청으로 전달(7장)
- 이 명세가 먼저 확정돼야 하는 이유: 현장 타이머(C, 김서연)·체포 판정(H, 한지호)·엔딩 화면(I-2, 김서연)·타이틀(O, 김서연)이 **전부 이 관리자에게 전환을 요청**한다. 접점(3장)이 정해지면 넷이 병렬로 움직일 수 있다

---

## 1. 현재 상태 (2026-09-17 조사, `origin/main` `153ed9c`)

- `GameManager`·`GameFlow`·구역 상태 열거형은 `Assets/` 어디에도 **없다.** 메인 씬의 `GameManager` 는 컴포넌트 없는 빈 오브젝트다
- **`SceneManager.LoadScene` 호출이 프로젝트에 하나도 없다.** 로그인 성공(`Assets/Jiho/Scripts/AuthManager.cs:183-192`)은 `PlayerPrefs` 에 토큰을 쓰고 문구만 바꾼다 — 로그인에서 게임으로 넘어가는 경로가 없다
- 지금 "구역을 켜는" 코드는 하나뿐이다: `Assets/Sleepyeon/.../DoorController.cs:96-97` 의 `interrogationRoomObject.SetActive(true)`
- **끝났다는 신호를 내는 곳이 없다.** `OpeningSequence`(`Assets/Yeonju`)는 끝에서 전화벨만 울리고, `PhoneTrigger` 의 `M` 수신도 아무에게 알리지 않으며, 타이머 `Stopwatch`(`Assets/Sleepyeon/SourceCode/Stopwatch.cs`)는 0 이 되면 글자를 붉게 바꿀 뿐 이벤트·공개 API 가 없다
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
public enum GameZone { None, Title, Opening, Field, Interrogation, Ending }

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
    public void GoTitle(); public void GoOpening(); public void GoField(); public void GoInterrogation();
}
```

| 누가 | 언제 | 무엇을 부르나 |
|---|---|---|
| 타이틀 화면 (O, 김서연) | 시작 버튼 | `GoOpening()` 또는 `GoField()` (9장 ⚠1) |
| 오프닝 → 다음 구역 | 문을 지나갈 때 | 코드 수정 없이 `ZoneTriggerVolume`(5장)을 문 뒤에 둔다 |
| 현장 타이머 (C, 김서연) | 0 이 됐을 때 | `GameFlowManager.Instance?.RequestZone(GameZone.Interrogation)` |
| 체포 판정 (H, 한지호) | `/api/accuse` 응답을 받은 뒤 | `RequestEnding(isCorrect)` |
| 엔딩 화면 (I-2, 김서연) | 켜질 때 | `LastAccuseCorrect` 를 읽어 영상 선택 |
| 다시 하기 (N, 한지호) | 서버 초기화 5건이 끝난 뒤 | `Restart()` |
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

- 같은 오브젝트가 여러 구역의 `roots` 에 들어가도 된다(공용 UI 등). 전환 때 **다음 구역에도 들어 있는 오브젝트는 끄지 않는다**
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

## 5. `ZoneTriggerVolume` (보조 스크립트)

```csharp
public class ZoneTriggerVolume : MonoBehaviour {
    [SerializeField] private GameZone target;
    [SerializeField] private bool once = true;
    // OnTriggerEnter: other.CompareTag("Player") 이면 GameFlowManager.Instance?.RequestZone(target)
}
```

팀원 코드를 고치지 않고 "문을 지나면 다음 구역"을 만들기 위한 것이다. 오프닝의 `DoorController` 는 그대로 두고 문 뒤에 이 볼륨을 둔다.

## 6. 파일

| 파일 | 내용 |
|---|---|
| `Assets/Jeong/Scripts/GameFlowManager.cs` (신규) | 3·4장. `GameZone` 열거형을 같은 파일 위쪽에 둔다 |
| `Assets/Jeong/Scripts/ZoneTriggerVolume.cs` (신규) | 5장 |
| `Docs/Reviews/<작업한 날짜>_S2_GameFlowManager.md` | 보고서. 인스펙터 연결 메모 포함 |

- 기존 파일은 고치지 않는다. `.meta` 는 에디터가 만든다 — 워크트리에는 에디터가 없으므로 **`.meta` 없이 커밋하고 통합 세션이 메인 트리에서 생성·커밋**한다
- 검증용으로 구역마다 `[ContextMenu]` 메서드를 둔다(백그라운드 에디터에 키 입력을 넣을 수 없어 통합 세션이 메서드 경로로 확인한다)
- 코딩 규약은 `Docs/201_common.md` (네임스페이스·asmdef 없음, 인스펙터 연결 + `FindObjectOfType` 폴백)

## 7. 팀원에게 전달할 것 (이 명세로 고치지 않는다)

| 대상 | 내용 |
|---|---|
| 김서연 `Stopwatch.cs` | 0 이 된 순간 한 번 `GameFlowManager.Instance?.RequestZone(GameZone.Interrogation)` 호출. 시작·정지 공개 메서드가 없어 구역 진입 때 다시 세려면 `OnEnable` 에서 초기화가 필요하다 |
| 김서연 `CanvasMouseController.cs` | `isUIActive` 직접 쓰기 → `UIFocus.Acquire/Release` 로 바꾸기를 권한다(4-2 의 3번은 그때까지의 방어) |
| 한지호 `AuthManager.cs` | **로그인 성공 뒤 메인 씬으로 가는 코드가 없다.** `Login.unity` → `Main_Scene` 은 이 프로젝트의 유일한 씬 로드가 된다(9장 ⚠2) |
| 한지호 (H·N) | 3장 표의 `RequestEnding`·`Restart` |
| 채연주 | `OnZoneChanged` 로 BGM 전환. `AudioManager` 와 `AudioSystem` 이 둘 다 `DontDestroyOnLoad` 싱글톤이다 — 충돌 여부 확인 요청 |

## 8. 검증

1. 워크트리 배치모드 컴파일 — `error CS` 0
2. S3: 4-2 순서(특히 3 → 5 의 끄고 켜는 순서), 공용 루트를 끄지 않는지, `zones` 가 비었을 때 무동작인지
3. 통합(메인 트리, 에디터): `GameManager` 에 컴포넌트 추가, `Interrogation` 구역 하나만 채운 상태에서 **기존 심문 동선이 그대로인지** → `Opening` 구역을 채우고 `[ContextMenu]` 로 Opening ↔ Interrogation 왕복, 커서·이동·`Camera.main` 확인

## 9. ⚠ 확인 필요 (사용자 결정)

1. **타이틀 구역의 위치.** 계획서 1-1 은 "타이틀도 `Main_Scene` 안"이라 하고 `SUMMARY.md` 는 `Login.unity` 를 "타이틀·로그인"이라 한다. 브레인 제안: **타이틀·로그인은 `Login.unity` 에 두고** `GameZone.Title` 은 열거형에만 남긴다(메인 씬은 Opening 또는 Field 부터). 다시 하기는 `startZone` 으로 돌아간다
2. **`Login.unity` → `Main_Scene` 로드를 누가 넣나.** `AuthManager` 는 한지호 코드다. 한지호에게 요청할지, 정서윤 폴더의 작은 스크립트(`Assets/Jeong`)를 로그인 씬에 붙일지
3. **발표용 `startZone`.** 오프닝을 시연에 넣을지(계획서 6-1 의 1번 미결)에 따라 `Opening` 또는 `Field`
4. **현장 → 심문실 전환을 되돌릴 수 있나.** 타이머가 끝나 심문실로 간 뒤 현장으로 돌아가는 동선은 없다고 가정했다(`RequestZone` 은 막지 않는다. 막는 것은 UI 쪽 몫)
