# S3 검증 보고: 숨겨진 증거 상호작용 + 윤곽선 힌트 (UNITY-236)

- 세션 `[S3 검증]`, 2026-10-06. 워크트리 `.claude/worktrees/agent-af54c8e24ef9bd071`
- 대상 PR **#284**, 브랜치 `feat/field-interaction`, head **`0bf9bec`** (detached 로 받음 — 그 브랜치는 다른 워크트리가 잡고 있다)
- 정본 명세 `Docs/Specs/Field_Interaction.md`. 참조 `Docs/Specs/Field_Structure.md` 9장, `Docs/Specs/Evidence_Acquisition.md` 4-2·4-3, `Docs/201_common.md` 3장·5장
- S2 보고서 `Docs/Reviews/2026-10-06_S2_FieldInteraction.md`
- 범위 실측: `git diff --stat origin/main...0bf9bec` = **10 files, 982 insertions, 6 deletions.** 담당 밖 파일 없음

---

## 1. 판정

### **통과 (VERIFIED)**

| 등급 | 건수 |
|---|---|
| **차단** | **0** |
| 높음 | 1 |
| 낮음 | 6 |
| 정보 | 7 |

근거: 전체 재컴파일에서 `error CS`·`warning CS`·`Shader error`·`Shader warning` 이 모두 0 건이고, 명세 4장·5장·5-2·6장의 요구를 **하나씩 대조해 전부 충족**했다. 명세를 어긴 곳은 없다. 높음 1건은 **명세 위반이 아니라 전방 위험**이며(현재 씬에서는 재현되지 않는다) 조치 여부는 브레인 판단 몫이다.

다만 **명세 8장의 수동 확인 18개 중 S3 가 볼 수 있는 것은 하나도 없다.** 워크트리에 에디터가 없고 UnityMCP 가 연결 실패 상태(`ECONNREFUSED`)이며 가구가 아직 씬에 없다. 통합이 Play 에서 봐야 할 항목은 5장에 우선순위로 정리했다 — **이 보고서의 핵심 산출물이다.**

---

## 2. 컴파일 검증 — 실제 재컴파일을 직접 확인했다

S2 는 로그에 `error CS` 가 없고 `Assembly-CSharp.dll` 이 소스보다 최신이라는 타임스탬프 비교로 판단했다. 추론은 타당하지만 재컴파일을 직접 본 것은 아니었다. **이 워크트리는 `Library/` 가 비어 있어 첫 실행이 전체 임포트 + 전체 컴파일이다.**

```
Unity.exe -batchmode -quit -nographics \
  -projectPath C:\Unity\Workspace\CrimeScene\.claude\worktrees\agent-af54c8e24ef9bd071 \
  -logFile <로그>
```

- Unity **2022.3.62f3** (`ProjectSettings/ProjectVersion.txt` 와 동일), 소요 약 12분
- `Start-Process -PassThru` + **`Wait-Process`** 로 프로세스가 실제로 끝날 때까지 기다린 뒤 로그를 읽었다 (배치모드가 완료를 일찍 보고하는 함정)
- 종료 코드 **0**, 로그 마지막 줄 `Exiting batchmode successfully now!`

| 검색 | 결과 |
|---|---|
| `error CS` | **0** |
| `warning CS` | **0** |
| `Shader error` | **0** |
| `Shader warning` | **0** |

**재컴파일이 실제로 일어났다는 직접 증거** (S2 가 못 보인 부분):

1. 로그에 Bee 빌드 노드가 **실행**됐다 — `[716/672 1s] Csc Library/Bee/artifacts/1900b0aE.dag/Assembly-CSharp.dll (+2 others)`, 이어 `ILPostProcess` · `CopyFiles Library/ScriptAssemblies/Assembly-CSharp.dll`. 캐시 재사용이 아니라 컴파일러가 돌았다
2. 신규 파일 3개가 임포트 로그에 있다 — `Assets/Jeong/Scripts/FieldInteractable.cs` `Guid(478e66c74910e2048a6c39618397a5ab)`, `FieldPrompt.cs` `Guid(da2efa35224d95d4c9e9b196537ff7ef)`, `Assets/Jeong/Shaders/FieldOutline.shader` `Guid(a357648a933f7bd488208171613357da)` (셋 다 커밋된 `.meta` 의 guid 와 일치 — guid 가 새로 바뀌지 않았다)
3. **생성된 `Library/ScriptAssemblies/Assembly-CSharp.dll` 안에 신규 심볼이 들어 있다** — `FieldInteractable` · `FieldPrompt` · `FieldOutlineSet` · `FieldMotion` · `startedHidden` 모두 존재. 이 코드가 담긴 어셈블리가 맞다

**셰이더.** `FieldOutline.shader` 임포트가 성공하고 HLSL 오류가 0건이다. 단 머티리얼(`FieldOutline.mat`)이 아직 없어 **렌더 변형(variant)이 실제로 요청되지는 않았다** — 문법·`#include` 경로는 통과했지만 **화면 결과(명세 8장 #16)는 Play 로만 확인된다.**

**무관한 로그 잡음** (이 변경과 무관, 기존에도 나는 것): `[Licensing::Module] Error: Access token is unavailable`, `Curl error 42`, `Shader Hidden/ProbeVolume/VoxelizeScene is not supported: GPU does not support conservative rasterization`, `fallback shader 'Hidden/.../FallbackError' not found` 다수.

**배치모드가 건드린 파일** (커밋하지 않았다, 지시대로 그대로 둔다): `.vscode/settings.json`, `ProjectSettings/ShaderGraphSettings.asset`.

---

## 3. 명세 대조 — 특별히 짚으라고 지시받은 10개

### 3-1. `EvidenceToast` 의 C 안이 정말 막는가 (명세 3-1) — **막는다. 안전하다**

문제는 "`EvidenceToast.Awake` 보다 먼저 어떤 증거의 활성 상태를 바꾸는 코드가 있으면 기록이 오염된다" 였다. **없다.** 저장소 전체를 훑어 확인했다.

증거의 `activeSelf` 를 바꾸는 코드 경로는 **네 개뿐**이다 (`grep -rn "EvidencePickup" --include=*.cs Assets/` 로 전수 확인 — `EvidencePickup` 을 참조하는 파일은 `EvidenceToast.cs` 와 `FieldInteractable.cs` 둘뿐이다):

| 경로 | 언제 도나 | Awake 패스에 도나 |
|---|---|---|
| `EvidencePickup.cs:137` (획득 성공 콜백 → `SetActive(false)`) | `E` 입력 뒤 서버 응답 | 아니다 |
| `EvidencePickup.cs:183` (`ApplyAcquiredState` → `SetActive(false)`) | `OnEnable`·`OnChanged` | **아니다 — 아래 근거** |
| `EvidenceToast.cs:175` (`SyncPickups`) | `OnChanged` | 아니다 |
| `FieldInteractable.cs:239` (`Operate` → `SetActive(true)`) | 플레이어가 `E` | 아니다 |

**`ApplyAcquiredState` 가 Awake 패스보다 먼저 돌 수 없는 근거 3개:**

1. `ApplyAcquiredState` 가 `SetActive(false)` 를 하려면 `EvidenceState.IsReady == true` 여야 한다 (`EvidencePickup.cs:174` — `IsReady` 가 false 면 안내만 맞추고 돌아간다). `IsReady` 는 **첫 `GET /api/inventory` 성공 뒤에만** true 가 된다 (`EvidenceState.cs:214`). 네트워크 왕복이라 씬 로드 프레임에는 불가능하다
2. `EvidenceState` 는 **`DontDestroyOnLoad` 가 아니다.** 저장소 전체에서 `DontDestroyOnLoad` 를 쓰는 것은 `Assets/Yeonju/AudioManager.cs` · `AudioSystem.cs` 둘뿐이고, `GameFlowManager.cs:12` 는 "씬을 로드하지 않고 `DontDestroyOnLoad` 도 쓰지 않는다" 를 명시한다. 그래서 `GameRestart` 의 `SceneManager.LoadScene` 뒤에도 `EvidenceState` 는 새로 생기고 `IsReady` 는 다시 false 로 시작한다 — "재시작 직후 이미 획득 상태를 알고 있어서 Awake 보다 먼저 증거를 끈다" 는 경로가 **구조적으로 없다**
3. `Field` 루트가 **씬에 비활성으로 저장돼 있다**(`201_common.md` 3장). 그래서 `Field` 아래 증거 23개는 씬 로드 때 `Awake`·`OnEnable` 이 애초에 돌지 않는다. `EvidenceToast.Awake` 가 먼저 돌 수밖에 없다

**`EvidenceToast.Awake` 가 반드시 도는 것도 확인했다.** `Main_Scene.unity` 에서 `EvidenceToast` 컴포넌트(`guid: 6685a287...`)의 GameObject `&1012953760` 은 `m_Name: EvidenceToast`, **`m_IsActive: 1`**, 부모는 씬 루트 `&208913636` `m_Name: GameManager`, **`m_IsActive: 1`**, `m_Father: {fileID: 0}`. 상시 활성 루트의 활성 자식이다. `pickupRoot: {fileID: 6173201056306373946}` = `Field` 프리팹 인스턴스 루트.

**결론: C 안의 전제가 성립한다.** 처음부터 꺼져 있던 증거를 `SyncPickups` 가 켜지 않는다 (`EvidenceToast.cs:174` — `if (shouldBeActive && startedHidden.Contains(pickup)) continue;`). 숨기는 쪽(`shouldBeActive == false`)은 가드를 타지 않아 기존 동작이 그대로다. 실측은 명세 8장 #1·#3 으로 통합이 본다.

### 3-2. `Field` 루트가 비활성인데 `GetComponentsInChildren<EvidencePickup>(true)` 가 찾는가 — **찾는다**

`EvidenceToast.cs:205-210` 의 `CollectPickups()` 는 `pickupRoot.GetComponentsInChildren<EvidencePickup>(true)` 다. `includeInactive: true` 는 비활성 **부모 아래**까지 순회하므로 꺼진 `Field` 루트 아래 23개가 모두 걸린다. 이 호출은 이번 PR 이 새로 만든 것이 아니라 기존 `SyncPickups` 가 이미 쓰던 것이고, "다시 하기 뒤 증거가 되살아난다"가 실제로 동작해 온 것이 그 증거다(UNITY-42 라운드).

`activeSelf` 를 본 것도 옳다 (`EvidenceToast.cs:199`). `Field` 가 꺼져 있으면 그 아래 증거는 `activeInHierarchy == false` 이지만 `activeSelf == true` 다 — `activeSelf` 를 봐야 "숨긴 것" 과 "부모가 꺼져 있을 뿐인 것" 이 구분된다. S2 의 판단이 맞다.

### 3-3. `FieldPrompt` 주인 추적에 남는 구멍 — **실재한다. 등급 낮음**

→ **낮음-1** 에 상세. 요약: 지시받은 시나리오가 코드상 그대로 성립한다. 다만 **기능 손실이 없고**(안내만 사라지고 `E` 는 계속 먹는다) 복구되므로 낮음으로 본다.

### 3-4. `FieldInteractable.OnDisable` 이 보간 중 목표값으로 즉시 맞추는가 (명세 5장 5) — **맞춘다**

`FieldInteractable.cs:179-194`. 코루틴 핸들로 중지한 뒤 `if (opened) ApplyMotionTarget();`. `ApplyMotionTarget` 은 `motion` 에 따라 `localPosition`/`localRotation` 을 목표값으로 직접 쓴다(`:304-313`). 반쯤 열린 가구가 남지 않는다.

**`opened` 가드가 중요하다.** 이것이 없으면 한 번도 열지 않은 서랍이 구역을 나갈 때 열린 위치로 튄다. S2 가 스스로 찾아 넣었고 명세 요구(5장 5)와 모순되지 않는다 — 명세가 말하는 "보간 중이면" 은 열린 가구만을 뜻하기 때문이다. 올바른 판단이다.

### 3-5. 윤곽선 생성 규칙 (명세 5-2) — **4개 모두 충족**

| 요구 | 구현 | 확인 |
|---|---|---|
| 자식에 `hideFlags = HideFlags.DontSave` | `FieldInteractable.cs:50` | ✅ 씬·프리팹에 저장되지 않는다 (실측은 #17) |
| `MeshFilter` 없는 것 건너뛰기 | `:46-47` — `filter == null \|\| filter.sharedMesh == null` 이면 `continue`. 경고도 내지 않는다 | ✅ 명세대로 조용히 |
| `SkinnedMeshRenderer` 건너뛰기 | `:41` 이 `GetComponentsInChildren<MeshRenderer>(true)` 다. `SkinnedMeshRenderer` 는 `Renderer` 를 상속하고 `MeshRenderer` 를 상속하지 않으므로 **애초에 걸리지 않는다** | ✅ S2 의 설명이 정확하다 |
| `outlineMaterial` 이 비어도 에러 없이 윤곽선만 없음 | `:39` — `material == null` 이면 아무것도 만들지 않고 돌아간다. `ResolveOutlineMaterial()`(`:349-353`)은 인스펙터 → `Resources.Load<Material>("FieldOutline")` → null 순서이고, `Resources.Load` 가 null 을 반환하는 것은 예외가 아니다. `UpdateHighlight` 는 `outlineSet.Count == 0` 에서 즉시 반환(`:327`)하므로 매 프레임 비용도 0 | ✅ (실측은 #18 — 4-2 를 하기 전 상태가 곧 #18 이다) |

처음에 모두 꺼 두는 것(`:62` `outline.SetActive(false)`)도 명세대로다. 그림자를 끈 것(`:59-60`)은 명세에 없지만 올바른 추가다.

### 3-6. `EvidencePickup` 의 획득 로직이 정말 그대로인가 — **그대로다 (diff 확인)**

`git diff origin/main...0bf9bec -- Assets/Jeong/Scripts/EvidencePickup.cs` 의 변경은 **5 곳뿐이고 전부 추가 성격**이다.

| 변경 | 내용 |
|---|---|
| 필드 추가 | `promptText`(기본 `"조사하기"`), `highlight`(기본 **false**), `highlightRadius`(4), `outlineMaterial`, `outlineSet` |
| 툴팁 수정 | `promptUI` 의 설명만 "FieldPrompt 가 없는 씬의 폴백" 으로 |
| `Awake` | `if (highlight) outlineSet.Build(...)` 한 줄 추가 |
| `Update`·`OnDisable` | `UpdateHighlight()` / `outlineSet.SetVisible(false)` 각 한 줄 추가 |
| `SetPromptVisible` | `FieldPrompt` 분기를 앞에 추가. **기존 `promptUI.SetActive(visible)` 줄은 그대로 남아 폴백이 된다** |

**손대지 않은 것을 명시한다**: `OnEnable`, `OnTriggerEnter/Exit`, `TrySubscribe`/`Unsubscribe`/`HandleStateChanged`, `ApplyAcquiredState`, `state.Acquire(...)` 콜백, `IsAcquired`/`HideWhenAcquired`/`ItemId`, `IsPlayerInsideTrigger`. 획득 경로·서버 호출·숨김 규칙에 변경이 없다. 명세 6장 4번("아무 것도 하지 않는다")도 지켰다.

`Update` 에 들어간 `UpdateHighlight()` 는 `!playerInside || requesting || !E` 가드보다 **앞**에 있지만, `highlight` 기본값이 false → `outlineSet.Count == 0` → 즉시 반환이라 획득 경로에 영향이 없다.

### 3-7. `promptUI` 폴백이 살아 있는가 (명세 6-3) — **살아 있다**

`EvidencePickup.cs:231-242`. `FieldPrompt.Instance` 가 null 일 때만 `promptUI.SetActive(visible)`. 모의본 `Field_Mock.prefab` 이 들고 있는 연결이 그대로 쓰인다. 실측은 #12.

덧붙여 **`Field_Structure.md` 9장이 제기한 원래 문제가 실제로 해결됐다.** 그 문서는 "팀원 방 프리팹의 증거는 다른 프리팹 안의 `promptUI` 를 참조할 수 없어 `promptUI = null` 이 된다" 를 지적했는데, `FieldPrompt.Instance` 는 정적 조회라 프리팹 경계를 넘는다. 9장이 제안한 "런타임 폴백 탐색" 보다 나은 해법이다. (단 팀원 **개인 테스트 씬**에는 `FieldPrompt` 가 없어 폴백 경로를 타는데 거기서는 `promptUI` 도 null 이다 → 정보-5)

### 3-8. `PlayerController.IsBlocked` 를 지키는가 — **지킨다**

`FieldInteractable.cs:218-220`. `ResolvePlayerController()` 로 찾아 `controller.IsBlocked` 면 `return`. `EvidencePickup.cs:117-119` 와 동일한 투다. `IsBlocked` 정의는 `PlayerController.cs:27` — `isUIActive || UIFocus.IsAnyOpen` 이므로 수첩(Tab)·심문 UI·쉬는 시간 패널이 모두 걸린다.

`Input.GetKeyDown(KeyCode.E)` 검사가 `IsBlocked` 보다 먼저 오지만(`:216` → `:220`), `GetKeyDown` 은 소비가 아니라 폴링이라 순서가 동작에 영향을 주지 않는다. 실측은 #8.

### 3-9. 셰이더 — **명세 요구 충족. 이 프로젝트 URP 설정과도 맞는다**

| 명세 5-2 요구 | 구현 | 확인 |
|---|---|---|
| `Cull Front` | `FieldOutline.shader:32` | ✅ |
| URP 서브셰이더 태그 | `:20` `"RenderPipeline" = "UniversalPipeline"`, `:30` `"LightMode" = "UniversalForward"` | ✅ |
| 버텍스를 노멀 방향으로 밀기 | `:64` `input.positionOS.xyz + normalize(input.normalOS) * _Width` → `TransformObjectToHClip` | ✅ |
| Unlit, `_Color` 로 칠하기 | `:70-73`, 조명 계산 없음 | ✅ |

**깊이 처리가 올바르다.** `"Queue" = "Geometry+1"`(`:23`) + `ZWrite On` + `ZTest LEqual`(`:33-34`). 본체가 Geometry(2000)에서 먼저 깊이를 채우고, 확장된 뒷면은 실루엣 **안쪽**에서 본체보다 멀어 `LEqual` 에 걸려 버려지고 **바깥쪽**에서만 그려진다 — 테두리만 남는 표준 인버티드 헐이다.

**인버티드 헐의 알려진 함정 하나를 실측으로 배제했다.** URP 의 Depth Priming 이 켜져 있으면 불투명 패스가 프리패스 깊이에 대해 `ZTest Equal` 로 눌려, `DepthOnly` 패스가 없는 이 셰이더는 **아무것도 안 보일** 수 있다. 네 렌더러 에셋 전부 **`m_DepthPrimingMode: 0`(Disabled)** 다 (`Assets/etc/Settings/URP-HighFidelity-Renderer.asset:101`, `URP-Balanced-Renderer.asset:73`, `URP-Performant-Renderer.asset:49`). 위험 없다.

SRP 배처 호환(`CBUFFER_START(UnityPerMaterial)` `:43-46`), `Fallback Off`(`:78`), `_Width` 를 `Range(0, 0.2)` 로 묶은 것 모두 적절하다. 명세 ⚠5 제안값(`#FFD24A` = `(1.0, 0.8235, 0.2902)`, 두께 `0.02`)을 임의로 바꾸지 않았다.

### 3-10. 코딩 규약 (`201_common.md` 5장) — **1건 예외 외 충족**

| 규약 | 결과 |
|---|---|
| 파일 인코딩 UTF-8 | ✅ 5개 파일 모두 **UTF-8, BOM 없음**, strict 디코드 통과. 한글 깨짐 없음 |
| 주석 한국어 | ✅ 전부 한국어 |
| 이모지 주석 금지 | ✅ 사실상 충족. 비ASCII 기호는 `FieldOutline.shader:9` 의 `⚠`(U+26A0) 1개뿐 — 이모지가 아니라 명세 문서가 쓰는 표시 기호다 (정보-2) |
| `Debug.Log` `[클래스명]` 접두어 | ✅ 신규 로그 6개 모두 `[FieldPrompt]`·`[FieldInteractable]` |
| 코루틴 중지는 핸들로 | ✅ `motionRoutine` 핸들만 쓴다. 문자열 `StopCoroutine` 없음 |
| `[SerializeField] private` 우선 | ✅ 신규 필드 전부 |
| 클래스 `PascalCase`, **파일명 = 클래스명** | ⚠ `FieldOutlineSet` 과 `FieldMotion` 이 `FieldInteractable.cs` 안에 있다 → 정보-1 |

---

## 4. 결함

### 차단 — 없음

### 높음

#### 높음-1. 가구를 `Batching Static` 으로 표시하면 윤곽선이 **배치 전체를 노란색으로 그린다**

- 파일·줄: `Assets/Jeong/Scripts/FieldInteractable.cs:46`, `:55` (`FieldOutlineSet.Build`)
- 원인: `filter.sharedMesh` 를 그대로 윤곽선 자식의 메시로 꽂는다. **정적 배칭이 적용된 `MeshRenderer` 의 `MeshFilter.sharedMesh` 는 원본 메시가 아니라 배치로 합쳐진 거대 메시**를 가리킨다 (Unity 의 알려진 동작 — `Renderer` 는 `subMeshStartIndex` 로 자기 조각만 그리지만, 새로 만든 `MeshRenderer` 는 그 정보가 없어 **메시 전체**를 그린다)
- 증상: 가구 하나에 다가가면 그 정적 배치에 속한 방 전체(벽·바닥·가구)가 단색 노란 덩어리로 화면을 덮는다. 에러는 나지 않는다
- 재현 조건: 가구 또는 그 하위 렌더러에 Inspector 의 `Static` → `Batching Static` 이 켜져 있어야 한다
- **현재는 재현되지 않는다.** `Assets/Jeong/Prefabs/Field_Mock.prefab` 의 오브젝트는 **43개 전부 `m_StaticEditorFlags: 0`** 이다(실측). 모의 배치에서는 안전하다
- 왜 높음인가: 실제 가구를 배치하는 UNITY-235 단계에서 레벨 작업자가 벽·가구를 정적으로 표시하는 것은 매우 흔하고, 그때 **조용히** 화면이 깨진다. 명세·계약 어디에도 금지 문구가 없다
- 조치안 (브레인 판단):
  - (a) 코드 한 줄 — `FieldInteractable.cs:44` 근처에 `if (renderer.isPartOfStaticBatch) continue;` (`Renderer.isPartOfStaticBatch` 는 읽기 전용 public). 안전하지만 그 가구는 윤곽선이 없어진다
  - (b) 팀원 계약(`Field_Structure.md` 5장)에 "`FieldInteractable` 을 붙이는 가구는 `Batching Static` 을 켜지 않는다" 한 줄
  - (c) 둘 다 (권장 — (b)가 의도를 알리고 (a)가 빠뜨림을 막는다)
- 명세 위반은 아니다. 명세 5-2 가 전제하지 않은 조건이다

### 낮음

#### 낮음-1. 주인이 바뀐 뒤 **앞 주인의 안내가 다시 뜨지 않는다** (명세 4장·8장 #9)

- 파일·줄: `Assets/Jeong/Scripts/FieldPrompt.cs:64-68`(`Hide`) + 호출 쪽 `FieldInteractable.cs:360-374`(`RefreshPrompt` 가 `OnEnable`·`OnTriggerEnter`·`OnTriggerExit`·`Operate` 에서만 불린다), `EvidencePickup.cs:87-99`
- 재현: A(가구)와 B(증거) 트리거가 겹친 자리에서 **① A 진입**(주인 A, "서랍 열기") → **② B 진입**(주인 B 로 교체, "조사하기") → **③ B 트리거만 이탈**(플레이어는 아직 A 안)
- 결과: ③ 에서 `Hide(B)` 가 받아들여져 안내가 **완전히 사라진다.** A 는 `OnTriggerEnter` 를 다시 받지 못하므로 자기 안내를 되살리지 않는다
- 왜 생기나: `FieldPrompt` 가 주인을 **하나만**(`owner` 필드) 들고 있고, 각 소비자는 트리거 이벤트에서만 `Show` 를 부른다. 주인 후보 목록(스택)이 없다
- 반대 순서는 올바르다: ③ 에서 **A 가 이탈**하면 `Hide(A)` 는 주인이 B 라 무시되고 B 의 안내가 유지된다 — 명세 4장이 직접 지목한 사고(한쪽이 나갈 때 다른 쪽 안내가 꺼짐)는 막힌다
- 영향이 작은 이유: **기능 손실이 없다.** `playerInside` 는 여전히 true 이므로 `E` 는 계속 먹는다(안내 문구만 안 보인다). A 를 나갔다 다시 들어오면 복구된다. 그리고 명세 7장이 이미 "가구 트리거와 증거 트리거가 **겹치지 않게** 크기를 잡는다" 를 팀원 계약으로 두고 있어, 재현 자체가 계약 밖 배치다
- 다만 **명세 4장이 "주인을 들고 있으면 그 문제가 사라진다" 라고 단언하고 8장 #9 를 그 수용 시험으로 둔 점**에서, 한 쪽 순서에서는 사라지지 않는다는 사실은 기록해야 한다. 등급을 올릴지는 브레인 판단
- 조치안: (a) `FieldPrompt` 가 주인 스택을 들고 `Hide` 때 직전 주인에게 재질의, (b) 소비자가 `Update` 에서 주기적으로 `RefreshPrompt`(가장 간단하지만 매 프레임 비용), (c) 명세 7장 계약으로 그대로 둔다(현 명세의 입장)

#### 낮음-2. `FieldPrompt.Awake` 의 `ClearPrompt()` 가 폴백으로 띄운 안내를 지울 수 있다

- 파일·줄: `FieldPrompt.cs:41`(`Awake` → `ClearPrompt()`), `:70-75`
- S2 가 2절 1번으로 스스로 보고한 명세 외 동작이다. 명세 4장에 없지만, 씬에 켜진 채 저장된 `EvidencePrompt` 가 주인 없이 남는 것을 막는 올바른 추가다
- 남는 위험: `FieldPrompt` 는 `Field/FieldUI` 에 붙으므로 **`Field` 루트가 켜질 때 처음 `Awake` 가 돈다.** 그 순간 `EvidencePickup.OnEnable` → `ApplyAcquiredState` → `SetPromptVisible(playerInside)` 가 `FieldPrompt.Awake` 보다 먼저 돌면, 그 호출은 `Instance == null` 이라 폴백으로 `promptUI.SetActive(true)` 를 하고, 직후 `FieldPrompt.Awake` 의 `ClearPrompt()` 가 그것을 끈다
- 유니티가 계층을 켤 때 **모든 `Awake` → 모든 `OnEnable`** 순서로 돌면 이 문제는 아예 생기지 않는다(그 모델에서는 `ClearPrompt` 가 먼저). 두 모델 중 어느 쪽인지는 **Play 로만 확정된다**
- 발생 조건이 좁다: Field 구역에 들어서는 순간 플레이어가 이미 어떤 증거 트리거 안에 서 있어야 한다. 현재 `Player (Field)` 스폰 위치는 (200,0,-12) 로 증거 큐브와 떨어져 있다. 복구도 쉽다(트리거를 나갔다 들어온다)
- S2 가 말한 자동 복구("첫 `Refresh` 뒤 `ApplyAcquiredState` 가 다시 띄운다")는 **보장되지 않는다** — Field 구역 진입이 첫 `Refresh` 보다 늦으면 그 뒤로 `OnChanged` 가 다시 오지 않는다. 실측 항목으로 올렸다 (5장 추가-나)

#### 낮음-3. 윤곽선 자식이 원본 렌더러의 **레이어를 물려받지 않는다**

- 파일·줄: `FieldInteractable.cs:49-52` — `new GameObject(ChildName)` 은 항상 레이어 0(`Default`) 이고 `SetParent` 는 레이어를 바꾸지 않는다
- 영향: 카메라 `culling mask` 나 레이어 기반 연출을 쓰는 가구에서 윤곽선이 안 보이거나, 반대로 숨겨야 할 곳에서 보인다. 현재 씬은 레이어 분리 연출을 쓰지 않아 문제가 드러나지 않는다
- 조치: `outline.layer = renderer.gameObject.layer;` 한 줄

#### 낮음-4. `openOnce = false` 가구에서는 **드러난 증거에 윤곽선이 붙는다**

- 파일·줄: `FieldInteractable.cs:41`(`GetComponentsInChildren<MeshRenderer>(true)`) + `:330-334`
- `Build` 가 자기 **하위 전체**의 `MeshRenderer` 를 모으므로, `revealTargets` 로 쓰는 자식 증거의 메시도 윤곽선 묶음에 들어간다. 조작 전에는 그 증거가 비활성이라 자식도 비활성-계층이어서 보이지 않는다(**스포일러는 없다, 확인했다**)
- 조작 뒤: `openOnce == true`(기본)면 `:330` 가드로 윤곽선을 끄므로 문제없다. **`openOnce` 를 false 로 둔 가구**에서는 드러난 증거에 노란 테두리가 생겨, 명세 5-2 마지막 절("증거에는 기본으로 윤곽선을 넣지 않는다")의 의도와 어긋난다
- 기본값에서는 발생하지 않는다

#### 낮음-5. 서브메시가 여러 개인 가구는 **첫 서브메시만** 윤곽선이 생긴다

- 파일·줄: `FieldInteractable.cs:58` — `outlineRenderer.sharedMaterial = material` (단일)
- S2 가 3-4 로 보고했고 브레인이 "실제 가구 메시를 봐야 아는 일" 이라 보류했다. 그 판단에 동의한다. 조치는 `sharedMaterials` 를 서브메시 수만큼 채우는 한 줄이고 실제 가구가 들어온 뒤가 맞다
- 명세에 요구가 없어 위반이 아니다

#### 낮음-6. `highlight` 를 켠 `EvidencePickup` 은 매 프레임 `FindWithTag` 를 돈다

- 파일·줄: `EvidencePickup.cs:244-249`(`ResolvePlayer` 가 찾은 결과를 **캐시하지 않는다** — `player` 필드에 대입하지 않고 반환한다), 호출은 `:206`
- `FieldInteractable` 은 `playerTransform` 으로 캐시한다(`FieldInteractable.cs:376-383`). `EvidencePickup` 쪽은 기존 메서드를 그대로 쓰면서 매 프레임 호출 경로를 새로 열었다
- `highlight` 기본값이 false → `outlineSet.Count == 0` → `:197` 에서 즉시 반환이므로 **기본 상태에서 비용은 0 이다.** 증거 23개에 `highlight` 를 켜면 프레임마다 `FindWithTag` 23회가 된다
- 명세 5-2 는 "플레이어는 `EvidencePickup` 과 같은 방식으로 태그로 찾는다" 만 요구해 위반은 아니다. 증거 윤곽선을 실제로 쓰게 되면 캐시를 넣는 것이 좋다

### 정보

1. **`FieldOutlineSet`·`FieldMotion` 이 `FieldInteractable.cs` 안에 있다** — `201_common.md` 5장의 "파일명 = 클래스명" 과 다르다. 그 규약은 **MonoBehaviour 컴포넌트가 로드되지 않는 사고**(`MouseInteractor1.cs`)를 막기 위한 것이고 둘은 MonoBehaviour 가 아니므로 무해하다. `EvidenceState.cs` 의 `EvidenceItem` 이 같은 선례다. 브레인이 2026-10-06 에 "파일을 쪼갤 이유가 없다" 로 승인했다
2. **`FieldOutline.shader:9` 에 `⚠`(U+26A0) 1개** — 이모지 금지 규약의 경계다. 명세 문서가 쓰는 표시 기호를 주석에 인용한 것이라 그대로 둬도 무리가 없다고 본다
3. **`ConsoleToUI` 로 인한 로그 자막 문제는 없다** — 명세 5장 6번이 요구한 `Debug.Log("[FieldInteractable] … 조작, 드러낸 것 N개")` 가 화면 자막으로 뜨면 연출을 해칠 수 있어 확인했다. `Assets/Yeonju/ConsoleToUI.cs`(guid `b6d430c3…`)는 **`Main_Scene.unity` 와 어떤 프리팹에도 들어 있지 않다**(등장 0회). 나중에 누가 붙이면 이 로그가 화면에 뜬다는 점만 기록한다
4. **S2 3-3 끝의 "남는 작은 behavior" 는 현재 코드에서 도달 불가** — "씬 리로드 없이 초기화하면 드러난 증거가 다시 켜지지 않는다" 인데, `/api/inventory/reset` 을 부르는 유일한 경로가 `GameRestart` 이고 그것은 항상 `SceneManager.LoadScene`(`GameRestart.cs:239`·`:245`)으로 끝난다. #11 에서 자동으로 통과할 것이다
5. **팀원 개인 테스트 씬에는 안내가 뜨지 않는다** — `FieldPrompt` 가 `Field/FieldUI`(내 틀) 에만 있으므로, 팀원이 자기 방 프리팹만 올린 개인 씬에서는 `Instance == null` → 폴백 → 그 프리팹의 증거는 `promptUI` 도 null → 안내 없음. `Field_Structure.md` 9장 문제의 잔존 형태다. 통합 씬에서는 문제가 없다. 팀원 계약에 "안내 확인은 통합 씬에서 한다" 한 줄이 있으면 혼선이 줄어든다
6. **`FieldPrompt` 를 프리팹 단위로 적용하면 #12 를 그 프리팹으로 확인할 수 없다** — 통합이 4-1 을 `Field` **인스턴스 오버라이드**로 둘지 `Field_Mock.prefab` 본체에 적용할지에 따라, 명세 8장 #12("`FieldPrompt` 가 없는 씬")의 확인 대상이 달라진다. 프리팹 본체에 넣었다면 #12 는 컴포넌트를 일시적으로 끄고 봐야 한다
7. **`Evidence_Acquisition.md` 4-2 의 한 줄이 더 이상 사실이 아니다** — "프롬프트 문구는 `promptUI` 안의 텍스트가 정한다(스크립트가 문자열을 만들지 않는다)". 이제 `promptText` + `FieldPrompt.keyHint` 가 정한다. S2 보고서 8절의 문서 영향 목록에 이 문서가 4-3 기준으로만 올라 있어 **4-2 도 함께** 고쳐야 한다

---

## 5. 통합이 Play 에서 봐야 할 항목

**명세 8장 수동 확인 18개 전부가 통합 몫이다.** S3 는 하나도 볼 수 없다 — 워크트리에 에디터가 없고, UnityMCP 가 `ECONNREFUSED` 로 연결 실패 상태이며, 가구(`FieldInteractable` 붙은 오브젝트)가 아직 씬에 없다(UNITY-235·팀원). 아래 우선순위로 본다.

### A. 가장 먼저 — 실패하면 설계를 다시 봐야 한다 (4개)

| # | 확인 | 기대 | 왜 먼저인가 |
|---|---|---|---|
| **16** | `FieldOutline.mat`(S2 4-2) 을 만들고 가구에 다가간다 | **테두리만** 보인다 | 가구가 통째로 노란색이면 인버티드 헐이 이 URP 설정과 안 맞는 것이다. 셰이더 문법은 통과했지만 **화면 결과는 Play 로만 안다.** Depth Priming 은 네 렌더러 모두 Disabled 로 확인했으니 그 원인은 배제돼 있다 |
| **1** | 꺼 둔 증거에 다가간다 | 안내가 **안 뜨고** `E` 도 안 먹는다 | C 안(`EvidenceToast` 초기 상태 기록)의 실측 자리. 3-1 에서 코드상 안전함을 확인했지만 이 기능의 존재 이유 자체다 |
| **3** | 서랍에서 `E` | 서랍이 밀려 나오고 안의 증거가 **켜진다** | 1번과 한 쌍. 1번만 통과하고 3번이 실패하면 숨김이 영구 숨김이 된다 |
| **12** | `FieldPrompt` 가 없는 상태에서 증거를 줍는다 | 폴백으로 지금처럼 동작, **콘솔 에러 0** | 폴백이 깨지면 모의 현장이 한 번에 죽는다. 정보-6 대로 프리팹 본체에 넣었으면 컴포넌트를 일시 비활성화해서 본다 |

### B. 명세 핵심 동작 (7개)

| # | 확인 | 기대 |
|---|---|---|
| 2 | 서랍에 다가간다 | `"[E] 서랍 열기"` — **`label` 의 고정 "[E] " 를 지웠는지 여기서 바로 드러난다**(안 지우면 `"[E] [E] 서랍 열기"`, S2 4-1) |
| 4 | 드러난 증거에 다가가 `E` | `"[E] 조사하기"` → 획득 + 토스트 |
| 5 | 서랍을 다시 조작 | `openOnce` 라 반응 없다. 안내는 `promptAfterOpen`(비면 숨김) |
| 6 | 액자 (`Rotate`) | 돌아가고 뒤의 증거가 켜진다 |
| 7 | 침대 (`None`) | 움직임 없이 증거만 켜진다 |
| 8 | 수첩(Tab)·심문 UI 를 연 채 `E` | **아무 일도 없다** (`IsBlocked`) |
| 11 | "처음부터 다시" | 가구가 모두 닫힌 상태. 증거가 현장에 되살아난다 (정보-4 가 여기서 같이 확인된다) |

### C. 겹침·재진입 — 낮음-1 을 실측하는 자리 (2개)

| # | 확인 | 기대 | 주의 |
|---|---|---|---|
| **9** | 트리거 둘이 겹친 자리에서 들락날락 | 안내가 사라져 버리지 않는다 | **순서를 두 가지로 나눠 본다.** ⓐ A 진입 → B 진입 → **A** 이탈 = 정상(B 안내 유지) ⓑ A 진입 → B 진입 → **B** 이탈 = **낮음-1 이 재현된다**(안내 소멸, `E` 는 계속 먹음). ⓑ 가 재현되면 등급 조정을 브레인에 올린다 |
| 10 | 구역을 나갔다 다시 들어온다 | 반쯤 열린 가구가 없다. 이미 드러난 증거는 그대로 보인다 | 보간 중(0.35초 안)에 구역을 나가 보는 것이 핵심 |

### D. 윤곽선 (5개)

| # | 확인 | 기대 |
|---|---|---|
| 13 | 방에 들어선다 | 조작 가능한 가구에 윤곽선이 켜진다. 멀리 있는 것은 꺼져 있다 (기본 반경 4 m) |
| 14 | 가구에 더 다가간다 | 윤곽선이 켜진 채 안내가 함께 뜬다 (두 단계) |
| 15 | 조작한 뒤 멀어졌다 다시 온다 | 그 가구의 윤곽선은 **다시 켜지지 않는다** |
| 17 | 씬·프리팹 저장 뒤 `git status` | 윤곽선 자식(`FieldOutline (auto)`)이 **생기지 않았다** (`HideFlags.DontSave`) |
| 18 | `outlineMaterial` 을 비운 채 Play | 윤곽선만 없고 나머지는 정상. **콘솔 에러 0** (4-2 를 하기 전 상태가 곧 #18 이다 — 통합 초반에 공짜로 확인된다) |

### E. 추가 — S3 가 코드에서 찾아 올린 것, 명세 8장에 없다 (6개)

| 기호 | 확인 | 기대 / 왜 | 근거 |
|---|---|---|---|
| **가** | 가구 하나에 `Static` → `Batching Static` 을 **일부러 켜고** Play | 윤곽선이 그 배치 전체를 노란 덩어리로 그리는지. 그렇다면 조치안 (a)/(b)/(c) 중 하나를 브레인이 고른다 | **높음-1**. 현재 `Field_Mock` 은 43개 전부 non-static 이라 일부러 켜야 재현된다 |
| **나** | Field 구역에 들어서는 순간 플레이어가 **이미 증거 트리거 안**에 서 있게 만든다 (`Player (Field)` 위치를 증거 큐브 위로 옮겨 본다) | 안내가 정상적으로 뜨는지. 안 뜨면 `FieldPrompt.Awake` 의 `ClearPrompt()` 가 폴백 안내를 지운 것이다 | 낮음-2 (S2 2절 1번) |
| **다** | 서브메시(머티리얼) 2개 이상인 **실제 가구**에서 윤곽선 | 일부만 테두리가 생기는지 | 낮음-5 (S2 3-4). 실제 에셋이 와야 안다 |
| **라** | 가구 하나의 `openOnce` 를 **false** 로 두고 조작한 뒤 다가간다 | 드러난 증거에 노란 테두리가 붙는지 | 낮음-4 |
| **마** | 4-1 작업 직후 바로 눈으로 | `"[E] [E] 조사하기"` 가 아닌지 (`label` 고정 문구의 "[E] " 제거) | S2 4-1. #2 와 겹치지만 가구 없이도 증거만으로 즉시 확인된다 |
| **바** | 윤곽선이 보여야 할 곳에서 안 보인다면 | 윤곽선 자식의 레이어가 0(`Default`) 인데 카메라 `culling mask` 가 `Default` 를 포함하는지 | 낮음-3 |

### 통합이 먼저 해야 하는 에셋·인스펙터 작업 (S2 4절, 재확인)

| 순서 | 작업 | 비고 |
|---|---|---|
| 1 | `Main_Scene.unity` 의 **`Field/FieldUI`** 에 `FieldPrompt` 를 붙이고 `root` ← `EvidencePrompt`, `label` ← 그 안의 `TMP_Text` | **`label` 의 고정 문구에서 "[E] " 를 지운다** (`keyHint` 기본값이 `"[E] "`) |
| 2 | `Assets/Jeong/Materials/FieldOutline` 머티리얼 생성, Shader = **`CrimeScene/FieldOutline`**, 값은 셰이더 기본값 그대로 | 안 해도 에러 없이 윤곽선만 없다(#18) |
| 3 | 2번을 `Assets/Jeong/Resources/FieldOutline` 으로 두면 `outlineMaterial` 을 비워도 코드가 찾는다 | `Resources.Load<Material>("FieldOutline")`. 기존 Resources 폴더는 `Assets/Resources`·`Assets/Assets/Resources`·`Assets/etc/TextMesh Pro/Resources` 세 곳이고 `FieldOutline` 이름 충돌은 없다 |
| 4 | 기존 `EvidencePickup` 23개 — **연결을 지울 필요 없다.** `highlight` 는 켜지 말아 둔다 | 증거가 빛나면 숨겨진 증거의 의미가 없다 (명세 5-2 마지막 절) |

---

## 6. 명세와 구현이 어긋난 곳

**명세를 어긴 곳은 없다.** 명세 4장·5장·5-2·6장·7장의 요구를 항목별로 대조해 전부 충족했다(3장). 명세에 **없는** 추가가 4건 있고 S2 가 모두 자진 보고했으며 브레인이 2026-10-06 에 전부 승인했다.

| S2 보고 2절 | 내용 | S3 의견 |
|---|---|---|
| 1 | `FieldPrompt.Awake` 가 안내를 한 번 내린다 | 타당한 추가. 단 부작용이 남는다 → **낮음-2**, 실측 항목 **나** |
| 2 | `FieldInteractable.OnEnable` 이 플레이어 위치를 다시 판정 | 타당하다. `EvidencePickup.OnEnable`(명세 2장 마지막 줄)과 같은 패턴이고, 없으면 구역 재진입 때 안내가 돌아오지 않는다. #10 이 이것을 본다 |
| 3 | `promptText` 기본값 `"조사하기"` | 타당하다. 명세 5장 표에 기본값이 없고, 비우면 안내가 아예 안 뜨는 쪽이다 |
| 4 | `FieldOutlineSet` 을 `FieldInteractable.cs` 안에 둠 | 무해하다 → **정보-1** |

`outlineMaterial` 이 비었을 때 `Resources.Load` 를 한 번 시도하는 것은 명세 5-2 표의 "비면 `Resources` 또는 인스펙터 연결" 을 둘 다 되게 읽은 것으로, 명세 범위 안이다.

**⚠ 제안값을 임의로 확정하지 않았다** — `duration 0.35`, 서랍 0.4, 액자 70도, 색 `#FFD24A`, 두께 0.02, 반경 4 모두 그대로다. ⚠1·⚠3·⚠4·⚠5 는 열린 상태로 남았다. 올바른 처리다.

---

## 7. 브레인에게 올리는 결정 사항

1. **높음-1 (정적 배칭)** 조치안 (a) 코드 1줄 / (b) 팀원 계약 1줄 / (c) 둘 다 중 선택. **(c) 권장.** UNITY-235 가 가구를 놓기 전에 정해야 한다
2. **낮음-1 (주인 재표시)** 를 이번에 닫을지, 명세 7장 "트리거 겹치지 않게" 계약으로 둘지. 명세 4장의 단언과 8장 #9 의 문구를 손볼 필요가 있다면 함께
3. **문서 영향에 `Evidence_Acquisition.md` 4-2 추가** (정보-7). S2 보고서 8절에는 4-3 만 올라 있다
4. **정보-5 (팀원 개인 씬에는 안내가 없다)** 를 팀원 계약에 적을지

---

## 8. 작업 상태

컴파일 0 오류 · 차단 결함 0 건이므로 `UNITY-236` 을 **VERIFIED** 로 전이한다.

```
python "C:/Users/User/.claude/hooks/task_guard.py" set UNITY-236 VERIFIED --role S3
```
