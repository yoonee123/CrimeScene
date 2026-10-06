# S2 구현 보고: 숨겨진 증거 — 서랍·액자·침대 밑 상호작용 + 윤곽선 힌트

- 작업 **UNITY-236**. 입력 명세: `Docs/Specs/Field_Interaction.md` (확정. 5-2 윤곽선 설계가 PR #283 `895248b` 로 추가됐고 그 최신본으로 구현했다)
- 세션: `[S2 현장 상호작용]`, 2026-10-06. 워크트리 `.claude/worktrees/docs-forensics`, 브랜치 `feat/field-interaction` (기준 `origin/main` = `895248b`)
- 범위: `Assets/Jeong/Scripts/` 신규 2개 + **수정 2개**, `Assets/Jeong/Shaders/` 신규 1개. 씬·프리팹·머티리얼·서버·DB 는 손대지 않았다
- `EvidenceToast.cs` 수정은 **구현 중 찾은 결함**(3절) 때문에 브레인이 이번 PR 범위에 넣은 것이다. 원래 명세 산출물 목록에는 없었다

---

## 1. 무엇을 만들었나

| 파일 | 상태 | 내용 |
|---|---|---|
| `Assets/Jeong/Scripts/FieldPrompt.cs` | 신규 | 현장 안내 문구의 공용 창구 (명세 4장) |
| `Assets/Jeong/Scripts/FieldInteractable.cs` | 신규 | 조작해야 드러나는 가구 (명세 5장) + 윤곽선 (5-2). `FieldMotion` enum 과 `FieldOutlineSet` 보조 클래스를 같은 파일에 둔다 |
| `Assets/Jeong/Shaders/FieldOutline.shader` | 신규 | 인버티드 헐 윤곽선 셰이더 (명세 5-2) |
| `Assets/Jeong/Scripts/EvidencePickup.cs` | 수정 | 안내 경로를 `FieldPrompt` 경유로 + 윤곽선 옵션(기본 꺼짐). **획득 로직은 한 줄도 바꾸지 않았다** |
| `Assets/Jeong/Scripts/EvidenceToast.cs` | 수정 | 초기 활성 상태를 기록해 **숨긴 증거를 강제로 켜지 않게** 했다 (3절, 브레인 C 안) |

`Assets/Jeong/Materials/FieldOutline.mat` 은 **만들지 않았다.** 에디터 작업이라 통합 몫이다 (4-2 절에 만드는 법을 적었다).

### `FieldPrompt.cs`

- `public static FieldPrompt Instance` — `Awake` 등록, `OnDestroy` 해제. 중복 인스턴스는 경고 후 `enabled = false` (`EvidenceState` 와 같은 투)
- `Show(object owner, string text)` — `root` 를 켜고 `label.text = keyHint + text`. **마지막으로 부른 쪽이 주인**
- `Hide(object owner)` — `ReferenceEquals` 로 **자기가 주인일 때만** 숨긴다. 다른 주인의 안내는 건드리지 않는다 (명세 4장 핵심, 수동 확인 9번)
- `Awake` 에서 `root`·`label` 미연결 경고를 각각 한 줄
- `Awake` 에서 안내를 한 번 내린다 — 2절 1번 참고 (명세에 없는 동작)

### `FieldInteractable.cs`

- 인스펙터는 명세 5장·5-2 표 그대로. 기본값도 그대로 — `duration 0.35`, `openOnce true`, `promptAfterOpen ""`, `motion None`, `highlight true`, `highlightRadius 4`
- `Awake`: 콜라이더 없음 → `LogError`, `isTrigger` 아님 → `LogWarning` (`EvidencePickup` 과 같은 문구 틀). `AudioSource` 캐시. `highlight` 면 윤곽선 자식 생성
- 트리거 진입/이탈 → `RefreshPrompt()`. 열렸고 `openOnce` 면 `promptAfterOpen`, 아니면 `promptText`. 문구가 비면 숨긴다
- `Update`: `UpdateHighlight()` → `playerInside` → `openOnce` 잠금 → `E` → **`PlayerController.IsBlocked`** 순서 (수동 확인 8번)
- `Operate()`: `revealTargets` 모두 `SetActive(true)` → `sfx` 1회 → `StartMotion()` → `RefreshPrompt()` → 로그 한 줄 `[FieldInteractable] <이름> 조작, 드러낸 것 N개`
- 움직임은 코루틴 보간만. `Move` 는 `Vector3.Lerp`, `Rotate` 는 `Quaternion.Slerp`, 가감속은 `Mathf.SmoothStep`. **애니메이터·Rigidbody 를 쓰지 않는다.** `duration <= 0` 이면 즉시
- 코루틴은 핸들(`Coroutine motionRoutine`)로만 중지 (`Docs/201_common.md` 5장)
- `OnDisable`: 코루틴 중지 → **열린 적이 있을 때만** 목표값으로 즉시 맞춤 → 안내 내림 → 윤곽선 끔. `opened` 가드가 없으면 한 번도 열지 않은 서랍이 열린 위치로 튄다 (수동 확인 10번)
- 숨긴 증거를 켤 때 추가 코드가 없다. `EvidencePickup.OnEnable` 이 플레이어 위치를 다시 판정하므로 명세 2장 마지막 줄대로 **같은 판정을 새로 만들지 않았다**

### 윤곽선 (명세 5-2)

**`FieldOutline.shader`** — `Shader "CrimeScene/FieldOutline"`

- URP 서브셰이더 태그(`"RenderPipeline" = "UniversalPipeline"`), `"LightMode" = "UniversalForward"`
- `Cull Front` + `ZWrite On` + `ZTest LEqual`, `"Queue" = "Geometry+1"` — 본체가 먼저 그려져 깊이가 채워진 뒤 그려야 실루엣 바깥만 남는다
- 버텍스를 `normalize(normalOS) * _Width` 만큼 밀고 `_Color.rgb` 로 칠한다. 조명 계산 없음(Unlit)
- 프로퍼티는 `UnityPerMaterial` cbuffer 에 모아 SRP 배처와 맞췄다
- 기본값은 ⚠5 제안값 그대로 — `_Color = (1.0, 0.8235, 0.2902)` = `#FFD24A`, `_Width = 0.02`
- **URP 렌더러 기능(Render Objects·풀스크린 패스)을 쓰지 않았다.** `Assets/etc/Settings/URP-HighFidelity.asset` 은 deny 경로이고 팀 공용이라 건드리지 않았다

**`FieldOutlineSet`** (`FieldInteractable.cs` 안의 일반 클래스, MonoBehaviour 아님)

- `Build(Transform root, Material material)` — `root` 아래 `MeshRenderer` 마다 윤곽선 자식을 만든다. 같은 `sharedMesh`, `FieldOutline` 머티리얼, 로컬 변환은 항등(두께는 셰이더가 처리)
- 만든 오브젝트에 **`hideFlags = HideFlags.DontSave`** (수동 확인 17번). 그림자는 끈다(`ShadowCastingMode.Off`, `receiveShadows = false`)
- `MeshFilter` 가 없거나 `sharedMesh` 가 비면 **건너뛴다. 경고도 내지 않는다**
- `SkinnedMeshRenderer` 는 `MeshRenderer` 를 상속하지 않으므로 `GetComponentsInChildren<MeshRenderer>` 에 애초에 걸리지 않는다 — 명세 요구가 자동으로 지켜진다
- `material` 이 null 이면 아무 것도 만들지 않고 조용히 돌아간다 → 윤곽선만 없고 나머지는 정상 (수동 확인 18번)
- `SetVisible(bool)` 은 값이 같으면 아무 일도 하지 않는다 (매 프레임 `SetActive` 호출을 피한다)

**켜지는 조건** (`UpdateHighlight`, 두 컴포넌트 공통)

- `highlight` 가 꺼져 있거나 윤곽선이 0개면 **즉시 반환한다** — 기본 상태에서 매 프레임 비용이 0 이다
- `opened && openOnce` 면 끈다 (수동 확인 15번). `EvidencePickup` 쪽은 `IsAcquired` 면 끈다
- 플레이어와의 **제곱 거리**를 `highlightRadius * highlightRadius` 와 비교한다. 플레이어 Transform 은 캐시한다(`FieldInteractable`) — 매 프레임 `FindWithTag` 를 피한다
- `OnDisable` 에서 끈다

### `EvidencePickup.cs` (수정 4곳, 모두 추가 성격)

1. `promptText` 필드 추가 (기본 `"조사하기"`)
2. `SetPromptVisible` 이 `FieldPrompt.Instance` 가 있으면 `Show(this, promptText)` / `Hide(this)`, 없으면 **지금까지처럼 `promptUI.SetActive`**
3. 윤곽선 필드 3개 추가 — `highlight` **기본 `false`**, `highlightRadius 4`, `outlineMaterial`. 명세 5-2 마지막 절대로 증거는 기본 꺼짐이다
4. `Awake` 에 윤곽선 생성 한 줄, `Update` 에 `UpdateHighlight()` 한 줄, `OnDisable` 에 끄기 한 줄

`promptUI` 필드는 지우지 않았다. `Field_Mock.prefab` 이 아직 그 연결을 들고 있다. 툴팁만 "FieldPrompt 가 없는 씬의 폴백" 으로 고쳤다.
`OnEnable`·`ApplyAcquiredState`·`TrySubscribe`·획득 요청 경로는 손대지 않았다.

---

## 2. 명세와 다르게 한 것 (4건, 모두 작다)

| # | 무엇 | 왜 |
|---|---|---|
| 1 | `FieldPrompt.Awake` 가 안내를 한 번 내린다 | 씬의 `EvidencePrompt` 가 켜진 채 저장돼 있으면 주인 없는 "[E] 조사하기" 가 계속 보인다. **부작용**: `FieldPrompt.Awake` 보다 먼저 `OnEnable` 이 돈 `EvidencePickup` 이 폴백으로 띄운 안내가 지워질 수 있다. `EvidenceState` 첫 `Refresh` 뒤 `ApplyAcquiredState` 가 다시 띄워 스스로 복구되지만, "시작부터 트리거 안에 서 있는" 경우를 한 번 봐 주면 좋다 |
| 2 | `FieldInteractable.OnEnable` 이 플레이어 위치를 다시 판정한다 | 명세 5장에 없다. `EvidencePickup` 과 같은 패턴이고, 없으면 가구 오브젝트가 꺼졌다 켜질 때 플레이어가 안에 있어도 안내가 돌아오지 않는다 |
| 3 | `promptText` 기본값을 `"조사하기"` 로 뒀다 | 명세 5장 표에 `promptText` 기본값이 없다. 비워 두면 안내가 아예 안 뜨는 쪽이라 `EvidencePickup` 과 같은 값으로 맞췄다 |
| 4 | 윤곽선 생성 코드를 `FieldOutlineSet` 보조 클래스로 빼 `FieldInteractable.cs` 안에 뒀다 | 같은 로직이 `FieldInteractable` 과 `EvidencePickup` 양쪽에 필요한데(명세 5-2 마지막 절) 신규 파일 목록에 보조 파일이 없었다. `FieldMotion` enum·`EvidenceState.cs` 의 `EvidenceItem` 과 같은 선례를 따랐다. 파일을 하나 더 만드는 쪽이 좋다면 옮기겠다 |

`outlineMaterial` 이 비었을 때 `Resources.Load<Material>("FieldOutline")` 를 한 번 시도한다 — 명세 5-2 표의 "비면 `Resources` 또는 인스펙터 연결" 을 둘 다 되게 읽었다. 둘 다 없으면 null 이고 조용히 넘어간다.

명세의 ⚠ 제안값(`duration 0.35`, 서랍 0.4, 액자 70도, 색 `#FFD24A`, 두께 0.02, 반경 4)은 **전부 그대로 뒀다.** 임의로 확정하지 않았다.

**브레인 판단 (2026-10-06): 위 4건 모두 승인.** 4번(`FieldOutlineSet` 을 `FieldInteractable.cs` 안에 두는 것)은 "파일을 쪼갤 이유가 없다" 로 그대로 두기로 했다. 3-4 의 서브메시 문제도 "실제 가구 메시를 봐야 아는 일"이라 지금 넣지 않는다.

---

## 3. 구현 중 찾은 결함과 그 수정 — **브레인 판단: C 안 채택**

### 3-1. 무엇이 문제였나

**`EvidenceToast.SyncPickups()` 가 숨긴 증거를 강제로 켰다.** 명세 3-1("숨김은 `SetActive` 로 한다")과 정면으로 부딪쳤다.

- `Assets/Jeong/Scripts/EvidenceToast.cs` 의 `SyncPickups()` 는 `pickupRoot` 아래 `EvidencePickup` 을 **비활성 포함**으로 모아(`GetComponentsInChildren<EvidencePickup>(true)`) 이렇게 판정한다:

  ```csharp
  bool shouldBeActive = !(acquired && pickup.HideWhenAcquired);
  ```

  즉 **아직 안 주운 증거는 무조건 `SetActive(true)`** 다.
- `SyncPickups` 는 `EvidenceState.OnChanged` 에 걸려 있고 `OnChanged` 는 **첫 `Refresh` 성공 때부터** 발행된다. `TrySubscribe` 도 `IsReady` 면 바로 한 번 부른다.
- `EvidenceToast` 는 `Assets/Main/Main_Scene.unity` 에 있고 `pickupRoot` 가 연결돼 있다(`fileID: 6173201056306373946`).

**결과**: 서랍 안에 꺼 둔 증거가 게임 시작 몇 프레임 뒤에 저절로 켜졌다. 수동 확인 **1번("안내가 안 뜬다")이 실패하고 3번("서랍을 열면 증거가 켜진다")이 무의미해진다.** 숨겨진 증거라는 기능 자체가 서지 않는다.

S2 가 멈춰 브레인에 물었다. 세 안(A: `startsHidden` 인스펙터 플래그 / B: `SyncPickups` 가 켜지 않음 / C: 초기 활성 상태를 스스로 기록)을 올렸고, S2 는 A 를 권했다.

### 3-2. 브레인 판단 — **C 안 채택** (2026-10-06)

A 안은 **팀원이 숨긴 증거마다 플래그를 체크해야 하고, 하나 빠뜨리면 에러 없이 조용히 스포일러가 되며 알아차릴 방법이 없다.** 팀원이 손댈 것을 늘리지 않는 쪽이 낫다 — 그래서 C 안이다. S2 의 A 권고보다 이쪽이 맞다.

### 3-3. 무엇을 고쳤나 (`Assets/Jeong/Scripts/EvidenceToast.cs`, 이번 PR 범위에 포함)

`EvidenceToast` 가 **초기 활성 상태를 스스로 기록한다.** 팀원이 할 일은 **0 개**다 — 증거 오브젝트를 꺼 두는 것만으로 숨겨진다.

1. `private readonly HashSet<EvidencePickup> startedHidden` 추가
2. **`Awake` 신설** → `CaptureInitialActiveState()`: `pickupRoot` 아래 `EvidencePickup` 을 **비활성 포함**으로 모아, `gameObject.activeSelf` 가 `false` 인 것을 `startedHidden` 에 넣는다
3. `SyncPickups()` 에 한 줄: `if (shouldBeActive && startedHidden.Contains(pickup)) continue;`
4. 모으는 코드를 `CollectPickups()` 헬퍼로 빼 `Awake` 와 `SyncPickups` 가 같이 쓴다
5. `using System.Collections.Generic;` 추가, 클래스 주석에 이 동작을 한 줄 적었다

**왜 `Awake` 인가.** `EvidenceToast` 는 상시 활성인 `GameManager` 에 있어 씬 로드 때 바로 돌고, 그 시점에는 플레이어가 아직 어떤 가구도 조작하지 못했다. 그러므로 **그때 꺼져 있는 것은 모두 "숨긴 것"** 이다. 반면 숨긴 증거 본인은 비활성이라 자기 `Awake` 가 돌지 않아 스스로 기록할 수 없다 — `EvidenceToast` 가 대신 해야 한다.

**왜 `activeSelf` 인가** (`activeInHierarchy` 가 아니라). `Field` 루트가 비활성인 상태로 씬이 시작될 수 있다. 그때 루트 아래 증거는 `activeInHierarchy == false` 지만 `activeSelf == true` 다 — `activeSelf` 를 봐야 "숨긴 것" 과 "부모가 꺼져 있을 뿐인 것" 이 구분된다.

**무엇이 그대로인가.**

- 처음에 **켜져 있던** 증거는 지금과 똑같다 — 획득하면 숨고, `/api/inventory/reset` 뒤 다시 보인다 (명세 4-3 의도 유지)
- **숨기는 쪽은 그대로 뒀다.** `continue` 는 `shouldBeActive` 가 true 일 때만이라, 드러난 뒤 획득한 증거는 여기서 정상적으로 꺼진다
- 이미 드러난 증거는 `continue` 로 현 상태가 유지된다 → 수동 확인 10번("이미 드러난 증거는 그대로 보인다")이 지켜진다
- 기록에 없는 `EvidencePickup`(씬 로드 후 새로 생긴 것)은 **"처음에 켜져 있었다" 로 취급**해 기존 동작을 유지한다. 지금 구조에서는 생기지 않는다

**남는 작은 behavior.** 드러난 뒤 획득한 증거를 씬 리로드 없이 초기화하면, 그 증거는 (이미 열린) 가구 안에서 다시 켜지지 않는다. 명세 3-5 가 재시작을 씬 리로드로 두므로 실제로는 보이지 않을 가능성이 크다. 통합 Play 11번에서 같이 확인된다.

### 3-4. 작은 것 하나 더

`FieldOutlineSet` 은 윤곽선 `MeshRenderer` 에 머티리얼을 **하나만** 꽂는다. 서브메시가 여러 개인 가구(머티리얼 2개 이상)는 **첫 서브메시만 윤곽선이 생긴다.** 가구 메시가 실제로 그런 모양인지는 UNITY-235 배치가 끝나야 알 수 있다. 문제가 되면 서브메시 수만큼 머티리얼 배열을 채우는 한 줄로 해결된다 — 지금은 명세에 없어 넣지 않았다.

---

## 4. 통합이 해야 할 인스펙터·에셋 작업

### 4-1. `FieldPrompt` (필수, 이것부터)

`Assets/Main/Main_Scene.unity` 의 **`Field/FieldUI`** 오브젝트에 `FieldPrompt` 컴포넌트를 붙인다.

| 필드 | 연결할 것 |
|---|---|
| `root` | `Field/FieldUI/EvidencePrompt` (지금 `EvidencePickup.promptUI` 에 꽂혀 있는 바로 그 오브젝트) |
| `label` | `EvidencePrompt` 안의 `TMP_Text` (지금 "[E] 조사하기" 를 들고 있는 것) |
| `keyHint` | 기본값 `"[E] "` 그대로. **`label` 의 고정 문구에서 "[E] " 를 지운다** — 안 지우면 "[E] [E] 조사하기" 가 된다 |

`label` 의 기존 텍스트는 `FieldPrompt` 가 매번 덮어쓰므로 내용은 아무 것이나 괜찮다.

### 4-2. `FieldOutline.mat` 만들기 (필수, 윤곽선을 보려면)

S2 는 `.mat` 을 만들 수 없다(에디터 작업). 통합이 한다.

1. Project 창에서 `Assets/Jeong/Materials/` 에 머티리얼 하나를 만들고 이름을 **`FieldOutline`** 으로
2. Shader 를 **`CrimeScene/FieldOutline`** 으로 바꾼다
3. 값은 **셰이더 기본값 그대로 둔다** — `윤곽선 색` `#FFD24A`, `윤곽선 두께` `0.02` (⚠5 제안값)
4. 두 방법 중 하나로 연결한다
   - **(권장)** `Assets/Jeong/Resources/` 폴더에 두고 이름을 `FieldOutline` 으로 — 그러면 `outlineMaterial` 을 비워 둬도 코드가 `Resources.Load` 로 찾는다. **가구마다 꽂을 필요가 없다**
   - 또는 가구마다 `outlineMaterial` 에 직접 꽂는다
5. 연결하지 않아도 **에러 없이 윤곽선만 없다**(수동 확인 18번). 급하면 나중에 해도 된다

### 4-3. 기존 `EvidencePickup` 들

- **연결을 지울 필요는 없다.** `FieldPrompt` 가 씬에 있으면 `promptUI` 는 쓰이지 않는다. 앞으로 만드는 증거는 명세 7장대로 `promptUI`·`player` 를 **비워 둔다**
- `promptText` 는 기본 `"조사하기"` 라 안 건드려도 지금과 같은 문구다
- **`highlight` 는 켜지 말아 둔다**(기본 꺼짐). 증거가 빛나면 숨겨진 증거의 의미가 사라진다 — 명세 5-2 마지막 절

### 4-4. `FieldInteractable` (가구는 팀원·UNITY-235 몫, 통합은 틀만 확인)

붙일 가구에 **`isTrigger` 콜라이더**가 필요하다. 설정 보기:

| 가구 | `motion` | 목표값 | `promptText` | `revealTargets` |
|---|---|---|---|---|
| 서랍 | `Move` | `targetLocalPosition` 로컬 z 로 0.4 쯤 (⚠4) | `"서랍 열기"` | 서랍 안의 증거 (꺼 둔 채로) |
| 액자 | `Rotate` | `targetLocalEuler` 로컬 y 로 70도쯤 (⚠4) | `"액자 뒤를 본다"` | 액자 뒤의 증거 |
| 침대 밑 | `None` | — | `"침대 밑을 본다"` | 침대 밑의 증거 |

- `movingPart` 는 비우면 자기 자신. 서랍은 보통 **서랍통 Transform** 을 따로 꽂는다(트리거는 가구 전체, 움직이는 건 서랍만)
- `revealTargets` 는 **같은 프리팹 안의 오브젝트만**. 씬 오브젝트를 꽂으면 프리팹에 저장되지 않는다
- 가구 트리거와 증거 트리거가 **겹치지 않게** 크기를 잡는다
- `sfx` 는 비워 둬도 된다 (채연주 범위, 명세 9장)
- `highlight`·`highlightRadius` 는 기본값(true / 4) 그대로. **비균일 스케일 가구**에서 두께가 고르지 않으면 그 가구만 `highlight` 를 끈다
- **증거를 숨기는 것은 증거 오브젝트의 체크를 끄는 것만으로 끝난다.** 3절(C 안) 덕에 플래그를 따로 켤 필요가 없다 — 빠뜨려서 조용히 스포일러가 되는 일이 없다

---

## 5. 검증

### 컴파일 (S2 가 한 것)

워크트리에 에디터가 없어 배치모드로 확인했다.

```
Unity.exe -batchmode -quit -nographics \
  -projectPath C:/Unity/Workspace/CrimeScene/.claude/worktrees/docs-forensics \
  -logFile <로그>
```

- Unity **2022.3.62f3** (`ProjectSettings/ProjectVersion.txt` 와 같은 버전)
- `Library` 가 없어 1차는 전체 재임포트부터 돌았다. 윤곽선 추가 뒤 2차를 다시 돌렸다
- 프로세스가 끝날 때까지 `Wait-Process` 로 기다린 뒤 로그를 봤다 (배치모드가 완료를 일찍 보고하는 함정)
- **`error CS` 0건**, 종료 코드 0
- **셰이더 오류 0건** — 로그에 `Shader error`·`Shader warning` 이 없다. `FieldOutline.shader` 가 `Guid(a357648a933f7bd488208171613357da)` 로 정상 임포트됐다
- 로그의 `[Licensing::Module] Error: Access token is unavailable` · `Curl error 42` 는 배치모드 라이선스·네트워크 잡음이고 이 변경과 무관하다
- 네 파일 모두 **UTF-8, BOM 없음**. 한글 주석 깨짐 없음

### 수동 확인 — S2 가 확인할 수 없는 것

명세 8장 **18개 중 컴파일 말고는 하나도 S2 가 못 본다.** 워크트리에 에디터가 없고, 가구가 아직 씬에 없다(UNITY-235·팀원 몫). 통합 Play 에서 봐야 한다.

| # | 왜 S2 가 못 보나 |
|---|---|
| 1·2·3·5·6·7 | 가구(`FieldInteractable` 붙은 오브젝트)가 씬에 없다. **1·3 은 3절 수정이 실제로 먹는지 보는 자리이기도 하다 — 꼭 봐 달라** |
| 4 | 실서버 획득이 필요하다. `/use` 금지 규칙도 걸린다 |
| 8 | 수첩·심문 UI 를 띄운 Play 가 필요하다 |
| 9 | 트리거 둘이 겹친 자리를 씬에서 만들어야 한다. **4장 주인 추적의 핵심 확인이라 꼭 봐 달라** |
| 10 | 구역 전환 Play 가 필요하다 |
| 11 | "처음부터 다시" 가 씬 리로드인지 실측이 필요하다. 리로드면 자동으로 통과한다. **3-3 끝의 "남는 작은 behavior" 도 여기서 같이 확인된다** |
| 12 | `FieldPrompt` 없는 씬 = `Field_Mock.prefab` 만 띄운 상태. 폴백 경로(6-3)를 거기서 본다 |
| 13·14·15 | 가구 + `FieldOutline.mat`(4-2) 이 둘 다 있어야 한다 |
| **16** | **셰이더가 맞는지는 화면으로만 안다.** 가구가 통째로 노란색으로 칠해지면 `Cull Front`/`Queue` 가 이 프로젝트의 URP 설정과 안 맞는 것이다. **가장 먼저 봐 달라** |
| 17 | 씬·프리팹 저장 뒤 `git status` — `DontSave` 가 먹는지. 통합이 어차피 씬을 저장하므로 그때 같이 본다 |
| 18 | `outlineMaterial` 을 비운 채 Play. 4-2 를 안 한 상태가 곧 18번이라 **통합 초반에 공짜로 확인된다** |

여기에 **2절 1번의 부작용**(시작부터 트리거 안에 서 있을 때 폴백 안내가 한 번 지워지는지)과 **3절 끝의 서브메시 문제**를 봐 주면 좋겠다.

---

## 6. ⚠ 항목 의견 (확정하지 않았다)

| 항목 | S2 의견 |
|---|---|
| **⚠1 난이도가 게임을 막을 수 있다** | 코드로 막을 게 없다 — 숨길지 말지는 전부 인스펙터 선택이라 배치 단계의 몫이다. 명세의 권고(한 방에 하나는 안 숨김, 진범 쪽 증거는 쉬운 자리)를 팀원 계약 문서에 한 줄로 적어 두면 충분하다. 사용자 결정. **윤곽선이 들어와서 ⚠1 이 조금 누그러졌다** — 가구를 못 찾아 헤매는 쪽은 해결됐고, 남은 건 "서랍을 다 열어 볼 시간이 있나" 뿐이다 |
| **⚠3 단계 더 쌓기 (잠긴 서랍·열쇠)** | `Update` 가 `playerInside → openOnce → E → IsBlocked` 순서로 걸러내므로 조건 하나를 `IsBlocked` 앞에 끼우면 끝난다. 확장은 열려 있다. 이번 범위 밖인 데 동의 |
| **⚠4 `duration` 0.35 · 서랍 0.4 · 액자 70도** | 제안값 그대로. `duration` 은 코드 기본값이고 나머지 둘은 인스펙터 값이라 **코드를 다시 고치지 않고** 첫 방에서 재 볼 수 있다. `duration` 만 기본값이니 많이 달라지면 알려 달라 |
| **⚠5 윤곽선 색 `#FFD24A` · 두께 0.02 · 반경 4** | 제안값 그대로 넣었다. **셋 다 코드를 다시 안 고치고 조율된다** — 색·두께는 `FieldOutline.mat` 인스펙터, 반경은 가구별 `highlightRadius` 다. 한 가지만: 두께 `0.02` 는 **오브젝트 공간** 값이라 스케일이 큰 가구는 얇게, 작은 가구는 굵게 보인다. 가구 크기가 제각각이면 머티리얼을 2~3개로 나누는 쪽이 가구마다 값을 맞추는 것보다 편하다. `Range(0, 0.2)` 로 잡아 뒀다. **브레인이 이 안을 명세 ⚠5 에 반영하기로 했다 (2026-10-06)** |

⚠2 는 이번 5-2 로 해소됐다.

---

## 7. 팀원 계약에 더할 것 (명세 7장 — 브레인이 `Field_Structure.md` 5장으로 옮긴다)

- 증거를 숨기려면 **증거 오브젝트를 꺼 두고**(인스펙터 체크 해제) 가구에 `FieldInteractable` 을 붙여 `revealTargets` 에 그 증거를 넣는다. **그게 전부다** — 따로 켜야 하는 플래그는 없다(3절 C 안)
- 가구 트리거와 증거 트리거가 **겹치지 않게** 크기를 잡는다. 겹치면 안내 문구가 번갈아 바뀐다
- 서랍은 `Move`(로컬 z 로 0.4 쯤), 액자는 `Rotate`(로컬 y 로 70도쯤), 침대 밑은 `None` + `revealTargets` 만으로 충분하다
- `EvidencePickup` 의 `promptUI`·`player` 는 **비워 둔다**
- `FieldInteractable` 에는 **`isTrigger` 콜라이더가 반드시 있어야 한다.** 없으면 콘솔에 `[FieldInteractable] <이름>: 콜라이더가 없습니다` 가 뜬다
- `revealTargets` 는 같은 프리팹 안의 오브젝트만. 다른 프리팹·씬 오브젝트는 프리팹에 저장되지 않는다
- **윤곽선은 자동이다.** `highlight` 가 켜져 있으면 알아서 생긴다 — 팀원이 할 일은 없고, 프리팹에도 저장되지 않는다. 비균일 스케일 가구에서 두께가 고르지 않으면 그 가구만 끈다
- **증거에는 `highlight` 를 켜지 않는다**(기본 꺼짐)

## 8. 문서 영향

통합이 쓸 `## 문서 영향` 에 넣을 거리:

- `Docs/Specs/Field_Structure.md` 5장 — 위 7절을 팀원 계약으로 옮긴다
- 현장 쪽 정본 문서 — 안내 문구가 `EvidencePickup.promptUI` 직접 제어에서 `FieldPrompt` 창구로 바뀌었다는 사실
- `Docs/201_common.md` — `Assets/Jeong/Shaders/` 폴더와 `CrimeScene/FieldOutline` 셰이더가 새로 생겼다. 윤곽선이 **URP 파이프라인 에셋을 건드리지 않는 방식**(인버티드 헐)이라는 것도 적어 두면 나중에 같은 고민을 다시 안 한다
- **`Docs/Specs/Evidence_Acquisition.md` 4-3 — `EvidenceToast` 동기화 규칙이 달라졌다.** "안 주운 증거는 켠다" 가 아니라 "**씬 로드 때 켜져 있던** 증거만 켠다" 다. 처음부터 꺼져 있던 증거를 켜는 일은 `FieldInteractable` 만 한다 (3절, C 안)
