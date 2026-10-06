# S3 검증 보고: 현장 상호작용 코드 보강 2건 (UNITY-237)

- 세션 `[S3 검증]`, 2026-10-06. 워크트리 `.claude/worktrees/agent-ae966f7e093c53123`
- 대상 PR **#296**, 브랜치 `feat/interaction-hardening`, head **`3a2d79c`** (detached 로 받음 — 그 브랜치는 다른 워크트리가 잡고 있다)
- 정본 명세 `Docs/Specs/Field_Interaction_Hardening.md` (**`origin/main` 의 `9636d8b` 판** — 브레인 판정 2건이 3장 끝에 붙어 있다. 브랜치 head 에는 그 docs 커밋이 없어 `origin/main` 쪽을 읽었다)
- 참조 `Docs/Specs/Field_Interaction.md` 5-2·7장, `Docs/Specs/Field_Structure.md` 5장, `Docs/201_common.md` 5장
- 입력 보고서 `Docs/Reviews/2026-10-06_S2_InteractionHardening.md`, 근거 `Docs/Reviews/2026-10-06_S3_FieldInteraction.md`(높음-1), `Docs/Reviews/2026-10-06_Integration_FieldInteraction.md`(N-1)
- 범위 실측: `git diff --stat origin/main...3a2d79c` = **3 files, 181 insertions, 2 deletions**

| 파일 | 증감 |
|---|---|
| `Assets/Jeong/Scripts/EvidencePickup.cs` | +19 / -1 |
| `Assets/Jeong/Scripts/FieldInteractable.cs` | +25 / -2 |
| `Docs/Reviews/2026-10-06_S2_InteractionHardening.md` | +137 (신규) |

담당 밖 파일 **없음**. 씬·프리팹·머티리얼·셰이더·서버 변경 **없음**. `.vscode/`·`ProjectSettings/` 가 커밋에 섞이지 않았다(실측 — 내 배치모드 실행이 둘을 다시 건드렸고 `git checkout --` 으로 되돌렸다).

---

## 1. 판정

**통과 (VERIFIED).** 차단 결함 0, 높음 0, 낮음 0. 정보 5건.

명세 2·3장과 브레인 판정 2건이 **글자 그대로** 구현됐고, 명세 5장의 경계를 넘은 변경이 하나도 없다. 명세와 어긋난 곳 없음.

---

## 2. 컴파일 검증 (배치모드)

워크트리에 에디터가 없고 UnityMCP 는 이 세션에서도 연결 실패(`ECONNREFUSED`)라 배치모드로 확인했다. `Library/` 가 비어 있어 첫 실행이 전체 임포트 + 전체 컴파일이었다(약 23분).

```
Unity.exe -batchmode -quit -nographics
  -projectPath C:\Unity\Workspace\CrimeScene\.claude\worktrees\agent-ae966f7e093c53123
  -logFile <스크래치패드>\unity_compile.log
```

`Wait-Process` 로 프로세스 종료까지 기다린 뒤 로그를 검색했다.

| 항목 | 결과 |
|---|---|
| 프로세스 종료 | `Batchmode quit successfully invoked`(20731줄) · `Exiting batchmode successfully now!`(20976줄) |
| `error CS` | **0건** |
| `warning CS` | **0건** |
| `Shader error` | **0건** |
| `^Error` / `Exception:` / `Fatal` | **0건** |
| 로그 분량 | 20,881줄 |

### Csc 가 실제로 돌았다 — 캐시 재사용이 아니다

| 줄 | 내용 |
|---|---|
| 1133 | `[694/652    2s] Csc Library/Bee/artifacts/1900b0aE.dag/Assembly-CSharp.dll (+2 others)` — **`[CacheHit …]` 꼬리표가 없다.** 2초 걸렸다 |
| 1135 | `Processing assembly … Assembly-CSharp.dll, with 119 defines and 249 references` (ILPostProcess) |
| 1148 | `CopyFiles Library/ScriptAssemblies/Assembly-CSharp.dll` |
| 1140 | `Csc … Assembly-CSharp-Editor.dll (+2 others)` — 역시 CacheHit 없음 |

비교: 같은 로그의 패키지 어셈블리 102개 `Csc` 줄 중 `UnityEngine.UI.dll`·`TestRunner.dll` 등은 `[CacheHit 3baaf1e2…]` 가 붙어 있다. 즉 **프로젝트 코드만 실제로 컴파일됐고** 캐시 재사용이 아니다.

두 파일이 임포트된 것도 확인했다 — `EvidencePickup.cs`(7106줄), `FieldInteractable.cs`(8528줄).

`Renderer.isPartOfStaticBatch` 가 Unity 2022.3.62f3 에서 유효한 읽기 전용 프로퍼티라는 것도 이 컴파일로 확인된 셈이다(존재하지 않으면 `error CS1061`).

---

## 3. 코드 리뷰

### 3-1. 보강 1 — 정적 배칭 렌더러 건너뛰기 (명세 2장) ✅

`FieldInteractable.cs:50`

```csharp
if (renderer == null) continue;

// 정적 배칭된 렌더러는 sharedMesh 가 그 배치의 통합 메시로 바뀐다. …
if (renderer.isPartOfStaticBatch) continue;

MeshFilter filter = renderer.GetComponent<MeshFilter>();
if (filter == null || filter.sharedMesh == null) continue;
```

- **자리**: `FieldOutlineSet.Build` 의 윤곽선 생성 루프, `MeshFilter` 없는 것을 건너뛰는 바로 그 자리 — 명세 2장이 지정한 위치다. 선행 S3 보고서의 조치안 (a)(`FieldInteractable.cs:44` 근처)와 같다. 조건을 `MeshFilter` 검사보다 **앞에** 둔 것은 기능 차이가 없고(둘 다 `continue`) 불필요한 `GetComponent` 를 피한다
- **건너뛴 가구는 윤곽선만 없고 상호작용은 정상이다** — 실측으로 확인:
  - `Build` 가 `outlines` 에 추가하지 않으므로 `outlineSet.Count == 0`
  - `FieldInteractable.cs:333` `UpdateHighlight()` 첫 줄 `if (!highlight || outlineSet.Count == 0) return;` → **빈 집합에서 안전하게 즉시 빠진다**
  - `EvidencePickup.cs:197` 도 **같은 가드**를 갖고 있다
  - `FieldOutlineSet.SetVisible` / `Clear` 는 빈 리스트에서 `foreach` 를 돌지 않고, `visible` 은 `false` 로 시작하므로 `OnDisable` 의 `SetVisible(false)` 도 조기 반환한다 — 어느 경로에도 `null` 참조가 없다
  - `playerInside` 판정, `RefreshPrompt`, `Update` 의 `E` 처리, `Operate()`, `revealTargets`, 보간 코루틴은 윤곽선 집합을 참조하지 않는다
- **양쪽에 적용된다** (명세 2장·칩 6번): `FieldOutlineSet` 을 쓰는 곳은 저장소 전체에서 두 군데뿐이다(실측 grep) — `FieldInteractable.cs:158`, `EvidencePickup.cs:51`. 클래스 자체를 고쳤으므로 `EvidencePickup` 에도 자동 적용된다(기본 `highlight = false`)
- **브레인 판정 2 대로 구현됐다.** 가드는 `Awake` 시점 배칭만 잡는다는 한계 그대로이고, 저장소 전체에 `StaticBatchingUtility` 호출이 **0건**인 것을 재실측했다(`*.cs` grep). 현재 경로에서 유효하다
- `XML` 주석(`:35`)에도 한 줄 들어갔다

### 3-2. 보강 2 — 트리거 콜라이더 선택 (명세 3장) ✅

`FieldInteractable.cs:402-415`, `EvidencePickup.cs:262-275` — **두 파일이 글자 하나 다르지 않은 같은 구현**이다(주석 문구만 각 파일 맥락에 맞게 다르다).

```csharp
private Collider ResolveTriggerCollider()
{
    Collider[] colliders = GetComponents<Collider>();

    Collider fallback = null;
    foreach (Collider candidate in colliders)
    {
        if (candidate == null) continue;
        if (candidate.isTrigger) return candidate;
        if (fallback == null) fallback = candidate;
    }

    return fallback;
}
```

- **`isTrigger == true` 인 첫 것을 돌려준다** ✅ — `return candidate` 가 루프 안에 있어 첫 트리거에서 즉시 끝난다
- **여러 트리거가 있어도 결정적이다** ✅ — `GetComponents<Collider>()` 는 그 GameObject 의 **컴포넌트 추가 순서**(인스펙터에 보이는 순서)대로 돌려준다. 호출마다 바뀌지 않으므로 "첫 트리거" 가 매번 같은 콜라이더다. 명세 3장의 "`isTrigger` 인 첫 것" 과 일치
- `GetComponents<Collider>()` 는 `GetComponent<Collider>()` 와 **같은 범위**(자기 GameObject 만)다 — 자식으로 범위가 넓어지지 않았다 ✅
- **브레인 판정 1 대로 폴백이 첫 콜라이더다** ✅ — `fallback` 에 처음 만난 non-trigger 콜라이더를 담고 끝에서 돌려준다. `null` 이 아니다

#### 경고 문구·분기 구조 (칩 3번) ✅

두 파일 모두 `Awake` 에서 **대입 한 줄만** 바뀌었다. 분기와 문자열은 diff 에 나타나지 않는다(= 한 글자도 안 바뀌었다).

```csharp
triggerCollider = ResolveTriggerCollider();          // ← 이 줄만 바뀜
if (triggerCollider == null)
{
    Debug.LogError($"[FieldInteractable] {name}: 콜라이더가 없습니다. 트리거 콜라이더가 필요합니다.");
}
else if (!triggerCollider.isTrigger)
{
    Debug.LogWarning($"[FieldInteractable] {name}: 콜라이더가 isTrigger 가 아닙니다. 진입/이탈 판정이 되지 않습니다.");
}
```

`LogError` / `LogWarning` 두 개가 그대로 있고 `[클래스명]` 접두어도 유지된다(`201_common.md` 5장). `EvidencePickup` 쪽도 접두어만 다른 같은 꼴이다.

#### 경우별 동작 비교 — 회귀 0 (실측 추적)

| 콜라이더 구성 | 변경 전 `triggerCollider` | 변경 후 | 경고 | 판정 |
|---|---|---|---|---|
| 없음 | `null` | `null` | `LogError` (같음) | 동일 |
| 막는 것만 1개 | 그 콜라이더 | 그 콜라이더(fallback) | `LogWarning` (같음) | 동일 — **브레인 판정 1 의 의도대로** |
| 트리거가 첫 번째 | 그 트리거 | 그 트리거 | 없음 | 동일 |
| **막는 것 먼저 + 트리거 나중** | **막는 콜라이더** | **트리거** | **거짓 경고 사라짐** | **N-1 해소** |

마지막 줄이 이 PR 의 전부다. `triggerCollider` 를 읽는 곳은 `Awake` 의 경고 분기와 `IsPlayerInsideTrigger()` 의 `ClosestPoint` **두 곳뿐**(실측)이므로, 영향 범위가 이 표로 닫힌다.

#### 트리거를 찾은 뒤의 동작 (칩 4번) ✅ — diff 로 확인

`git diff origin/main...3a2d79c -- Assets/` 의 **헝크는 파일당 2개뿐**이다: ① `Awake` 의 대입 한 줄 ② 새 메서드 추가. 그 밖의 줄은 diff 에 없다. 따라서 아래는 **한 줄도 바뀌지 않았다**:

- `OnTriggerEnter` / `OnTriggerExit` (진입·이탈 판정)
- `OnEnable` / `OnDisable`
- `IsPlayerInsideTrigger()` 본문 (`ClosestPoint` 계산, `triggerCollider == null` 가드 포함)
- `Update` 의 `PlayerController.IsBlocked` 규칙
- `EvidenceState.Acquire` 획득 경로, `requesting`·`ApplyAcquiredState`·구독 처리
- `Operate()`, `revealTargets`, 보간 코루틴, `FieldPrompt` 호출 (`RefreshPrompt`·`SetPromptVisible`)

### 3-3. 인스펙터 필드 0개 추가 (명세 5장, 칩 5번) ✅

`git diff origin/main...3a2d79c -- Assets/` 의 추가(`+`) 줄에서 `SerializeField`·`public `·`Header`·`Tooltip` 을 검색한 결과 **0건**. `ResolveTriggerCollider` 는 `private` 메서드이고 반환 `Collider` 는 직렬화 대상이 아니다. 기존 필드도 하나도 지워지지 않았다 → **씬·프리팹 재연결이 필요 없다.** S2 보고서 6절("통합이 해야 할 일 없다")이 맞다.

### 3-4. 명세 5장 경계 (칩 7번) ✅

| 하지 말 것 | 실측 |
|---|---|
| `FieldPrompt` 겹침 결함(낮음-1) | `FieldPrompt.cs` 가 diff 에 **없다**. `RefreshPrompt`·`Show`·`Hide` 도 손대지 않았다 |
| 윤곽선 색·두께·반경 | `FieldOutline.shader`·`.mat`·`highlightRadius` 모두 diff 에 없다 |
| 서브메시 여러 개인 가구 보완 | `sharedMaterial` 한 개 대입이 그대로다(`outlineRenderer.sharedMaterial = material;`) — 건드리지 않았다 |
| 씬·프리팹·머티리얼·서버·DB·팀원 폴더 | diff 는 `Assets/Jeong/Scripts/` 2개 + `Docs/Reviews/` 1개뿐 |

### 3-5. 코딩 규약 (`201_common.md` 5장, 칩 8번) ✅

| 항목 | 실측 |
|---|---|
| 주석 한국어 | 추가된 주석 7줄 전부 한국어 |
| 이모지 주석 | **없음** |
| 파일 인코딩 | **UTF-8, BOM 없음** (두 `.cs` 모두 첫 3바이트 `75 73 69` = `usi`, 보고서는 `2D 2D 2D` = `---`) |
| 줄끝 | CRLF 일관 (`FieldInteractable.cs` 427줄·`EvidencePickup.cs` 287줄 전부 CRLF, LF 단독 0개) — 기존 파일과 같다 |
| `Debug.Log` 접두어 | 기존 `[FieldInteractable]`·`[EvidencePickup]` 유지, 새 로그 추가 없음 |
| 클래스명 = 파일명 | 변경 없음 |

---

## 4. 결함

### 차단 — 0건

### 높음 — 0건

### 낮음 — 0건 (명세 범위 안)

### 정보

#### 정보-1. `Inter_Trigger.cs:16` 에 같은 N-1 패턴이 남아 있다

- 파일·줄: `Assets/Jeong/Scripts/Inter_Trigger.cs:16` — `triggerCollider = GetComponent<Collider>();`
- 이 파일도 `IsPlayerInsideTrigger()` 로 `OnEnable` 재진입을 판정하는 **같은 투**다(S3 가 코드로 확인). 심문 트리거 오브젝트에 막는 콜라이더가 함께 붙으면 N-1 과 똑같은 거짓 경고·엉뚱한 재진입 판정이 난다
- **명세 범위 밖이다** — 명세 3장은 "두 파일 모두 적용한다" 로 `FieldInteractable`·`EvidencePickup` 만 지정했고, 명세 5장이 그 밖을 금지한다. S2 가 손대지 않은 것이 맞다
- `ZoneTriggerVolume.cs:22` 도 `GetComponent<Collider>()` 를 쓰지만 **거기서는 문제가 아니다** — 구역 볼륨은 트리거 하나만 붙는 전용 오브젝트다
- 브레인 판단거리: 심문 트리거는 보통 독립 볼륨이라 급하지 않다. 후속 티켓으로 묶을지만 정하면 된다

#### 정보-2. `Docs/Specs/Field_Interaction.md` 에 중복된 블록이 있다 (이 PR 과 무관, `origin/main` 에 이미 있음)

- `Docs/Specs/Field_Interaction.md` 의 "⚠ 정적 배칭과 함께 쓰면 깨진다" 절이 **두 번** 들어가 있다(134-144줄, 147-157줄 — 글자까지 같다). 7장의 두 항목도 중복이다(193-194줄 = 195-196줄: "조작할 가구는 `Batching Static` 을 끈다", "개인 테스트 씬에서는 안내가 뜨지 않는다")
- `origin/main` 에 이미 그렇게 들어가 있고(`b6f4892`), 이 PR 은 그 파일을 건드리지 않았다 — **S2 결함이 아니다**
- 지금 알리는 이유: S2 보고서의 `## 문서 영향` 이 바로 그 5-2 절을 고치라고 적어 두었다. 브레인이 한 벌만 고치면 다른 벌이 낡은 사실을 계속 기술한다

#### 정보-3. 폴백이 non-convex `MeshCollider` 인 경우의 `ClosestPoint` (기록만, 회귀 아님)

- 브레인 판정 1 은 폴백의 부작용 없음을 "막는 콜라이더로 계산해도 플레이어가 그 안에 있을 수 없어 사실상 `false`" 로 적었다. convex 콜라이더에서는 맞다
- 다만 폴백이 **non-convex `MeshCollider`** 면 Unity 의 `Collider.ClosestPoint` 가 입력 위치를 그대로 돌려주므로 `IsPlayerInsideTrigger()` 가 **`true`** 가 된다
- **회귀가 아니다**: 변경 전 `GetComponent<Collider>()` 도 같은 첫 콜라이더를 집었다. 동작이 완전히 동일하다
- **실제 영향도 없다**: 이 경로는 "트리거가 하나도 없는" 잘못된 배치에서만 타고, 그 가구는 `OnTriggerEnter` 가 오지 않아 어차피 동작하지 않는다. `LogWarning` 이 유일한 단서라는 판정 1 의 결론은 그대로 유효하다
- 판정 1 의 "나중에 `null` 로 고치지 말 것" 에 영향 없음 — 기록만 남긴다

#### 정보-4. 렌더러가 섞인 가구는 윤곽선이 부분만 생긴다

- 한 가구 아래 정적 배칭된 렌더러와 그렇지 않은 렌더러가 섞여 있으면, 배칭된 것만 건너뛰어 **윤곽선이 일부 메시에만** 생긴다(`outlineSet.Count > 0`)
- 명세 2장("건너뛴 가구는 윤곽선만 없다")의 의도 안이고, 1차 방어인 팀원 계약(가구 단위로 `Batching Static` 을 끈다)을 지키면 생기지 않는다. 손댈 일이 아니다

#### 정보-5. S2 보고서의 줄 번호는 실측과 일치한다 (확인 결과)

- S2 보고서 1·2절 표의 줄 번호를 모두 실측했다 — `FieldInteractable.cs:35`·`:47-50`·`:162`·`:399-415`, `EvidencePickup.cs:55`·`:259-275` 전부 **맞다**(주석 3줄 + 메서드 본문까지 포함한 범위). 보고서를 그대로 믿고 읽어도 된다

---

## 5. 통합이 Play 에서 봐야 하는 것 (명세 4장 6건)

워크트리에 에디터가 없고 UnityMCP 는 연결 실패(`ECONNREFUSED`)이며, **실제 가구가 아직 씬에 없다**(UNITY-235 전). 그래서 6건 전부 코드 추적으로만 확인했고 Play 확인은 통합 몫이다.

| # | 확인 | 기대 | S3 가 한 것 | 통합이 할 것 |
|---|---|---|---|---|
| 1 | 막는 콜라이더를 **먼저** 붙인 가구에 트리거를 더해 다가간다 | 안내가 뜨고 `E` 가 먹는다. **거짓 경고 없음** | 코드 추적 ✅ (3-2 표 4행). `ResolveTriggerCollider` 가 트리거를 집어 `else if (!isTrigger)` 분기를 타지 않는다 | **Play 필요.** 통합이 쓰던 임시 큐브(막는 Box + 트리거 Box)를 **콜라이더 순서를 바꾸지 않고** 그대로 만들어, N-1 때 떴던 `콜라이더가 isTrigger 가 아닙니다` 경고가 **0개**인지 본다 |
| 2 | 트리거 콜라이더가 **하나도 없는** 가구 | 지금과 같은 경고 한 줄 | 코드 추적 ✅ (분기·문자열 무변경, 폴백이 첫 콜라이더) | **Play 필요.** 막는 콜라이더만 붙은 큐브에서 `LogWarning` 이 **한 줄만**(`LogError` 가 아니라) 뜨는지 — 브레인 판정 1 의 핵심이다 |
| 3 | 콜라이더가 트리거 하나뿐인 가구 | 전과 똑같이 동작(회귀 없음) | 코드 추적 ✅ (첫 트리거를 그대로 돌려줌) | **Play 필요.** 기존 `EvidencePickup` 23개로 그대로 확인된다 — 안내·`E`·획득·토스트가 전과 같은지 |
| **4** | **`Batching Static` 을 켠 가구** | 윤곽선이 **생기지 않는다.** 단색 덩어리 없음. **상호작용은 정상** | 코드 추적 ✅ (가드 + `Count == 0` 조기 반환) | **아래 별항 참고 — 에디터 Play 로는 재현되지 않는다** |
| 5 | non-static 가구 | 윤곽선이 전과 같이 나온다 | 코드 추적 ✅ (`isPartOfStaticBatch == false` 면 종전 경로 그대로) | **Play 필요.** `Field_Mock`(43개 전부 non-static) 또는 임시 큐브로 윤곽선이 전과 같은지. `Resources/FieldOutline` 머티리얼이 있어야 보인다 |
| 6 | 콘솔 | 에러 0 | 배치모드 `error CS` 0 · `Exception` 0 | **Play 필요.** Play 중 콘솔 에러 0 |

### 4번(Batching Static)은 에디터 Play 로 확인할 수 없다 — 꼭 읽을 것

명세 2장과 S2 보고서 4절이 이미 적은 한계를 S3 가 코드로 재확인했다.

1. **에디터 Play 로 재현되지 않는다.** `Field` 루트가 로드 때 꺼져 있어 씬의 `Batching Static` 플래그가 실제 배칭으로 이어지지 않는다. 그래서 `isPartOfStaticBatch` 가 `Awake` 에서 `false` 로 읽히고 — **조치 전후가 에디터에서 똑같이 보인다.** "윤곽선이 안 생긴다" 를 Play 로는 확인할 수 없고, **Play 에서 윤곽선이 그대로 나오는 것은 결함이 아니다**
2. **확인하려면 둘 중 하나가 필요하다.**
   - **빌드**(Player) 로 돌려 본다 — 정적 배칭이 실제로 적용되는 유일한 정상 경로
   - 또는 임시 스크립트로 **`StaticBatchingUtility.Combine` 을 `FieldInteractable.Awake` 보다 먼저 직접 호출**해 배칭 상태를 만든 뒤 Play. 이때 호출 시점이 `Awake` 보다 **앞**이어야 가드가 읽힌다(뒤면 브레인 판정 2 의 한계 구간이라 가드가 보지 못한다 — 그건 결함이 아니다)
   - 저장소에 `StaticBatchingUtility` 호출은 **0건**이다(S3 재실측). 즉 **일부러 만들어야** 재현된다
3. **급하지 않다.** 1차 방어인 팀원 계약("조작할 가구는 `Batching Static` 을 끈다", `Field_Interaction.md` 7장·`Field_Structure.md` 5장)이 이미 문서에 있고, 이 코드는 안전망이다. 실제 가구가 들어오는 **UNITY-235 뒤에 빌드로 한 번** 보는 것이 가장 값싸다 — 그때까지는 4번을 미확인으로 남겨 두어도 된다
4. **다만 4번의 뒷부분("상호작용은 정상")은 지금도 확인할 수 있다.** 임시 가구의 `highlight` 를 **끈 채**(`highlight = false`) 다가가면 `outlineSet.Count == 0` 과 같은 상태가 되므로, 윤곽선 없이 안내·`E`·`revealTargets` 가 정상인지 Play 로 볼 수 있다 — 2·3번과 같은 자리에서 끝난다

### 통합이 새로 할 인스펙터·에셋 작업

**없다.** 인스펙터 필드가 0개 늘었고(3-3) 씬·프리팹·머티리얼이 바뀌지 않았다. UNITY-236 때 한 연결(`FieldPrompt`, `Resources/FieldOutline`)을 그대로 쓴다.

---

## 6. 명세와 어긋난 곳

**없다.**

| 명세 요구 | 실측 |
|---|---|
| 2장 — 윤곽선 생성 루프에 `isPartOfStaticBatch` 조건, 한 줄 | `FieldInteractable.cs:50` ✅ |
| 2장 — 건너뛴 가구는 윤곽선만 없고 상호작용 정상 | `UpdateHighlight` 의 `Count == 0` 가드로 보장 ✅ |
| 2장 — `EvidencePickup` 도 함께 적용 | 공유 `FieldOutlineSet` 수정 ✅ |
| 3장 — `GetComponents<Collider>()` 중 `isTrigger` 인 첫 것 | `ResolveTriggerCollider()` ✅ |
| 3장 — 없으면 지금과 같은 경고, 문구 불변 | `LogError`/`LogWarning` 무변경 ✅ |
| 3장 — 두 파일 모두 | 동일 구현 2개 ✅ |
| 3장 — 트리거를 찾은 뒤의 동작 불변 | 헝크 2개뿐, 그 밖은 diff 에 없음 ✅ |
| 3장 판정 1 — 트리거가 없으면 **첫 콜라이더 폴백**(`null` 금지) | `return fallback;` ✅ |
| 3장 판정 2 — `Awake` 시점 한계는 기록·승인 | S2 보고서 4절에 기록 ✅, `StaticBatchingUtility` 0건 재실측 ✅ |
| 5장 — 인스펙터 필드 0개 추가 | 0개 ✅ |
| 5장 — `FieldPrompt` 겹침·서브메시·색·두께·씬·서버 손대지 않음 | 전부 diff 밖 ✅ |

---

## 7. S3 가 할 수 없었던 것

- **에디터 Play·콘솔**: 워크트리에 에디터가 없고 UnityMCP 가 `ECONNREFUSED` 다. 5장 목록이 통합 몫
- **실제 가구**: UNITY-235 전이라 씬에 조작 가구가 없다. 임시 큐브는 통합이 만든다
- **빌드**: 4번 확인용 Player 빌드는 하지 않았다(S3 범위 밖이고 메인 트리가 필요하다)
- **런타임 배칭**: `StaticBatchingUtility.Combine` 을 직접 불러 보는 임시 코드는 작성하지 않았다 — S3 는 코드를 고치지 않는다

## 8. 작업 상태

판정이 통과이므로 `UNITY-237` 을 **`VERIFIED`** 로 전이했다(`task_guard.py set UNITY-237 VERIFIED --role S3`).
