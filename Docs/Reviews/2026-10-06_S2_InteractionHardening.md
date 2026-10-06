---
task: UNITY-237
role: S2
---
# S2 구현 보고: 현장 상호작용 코드 보강 2건 (UNITY-237)

- 작성: `[S2 상호작용 보강]` 세션, 2026-10-06. 입력 명세: `Docs/Specs/Field_Interaction_Hardening.md`(확정)
- 브랜치 `feat/interaction-hardening` (base `origin/main` = `7aed7bd`)
- 변경 파일 **2개뿐**: `Assets/Jeong/Scripts/FieldInteractable.cs`, `Assets/Jeong/Scripts/EvidencePickup.cs`
- 씬·프리팹·머티리얼·서버·DB 변경 없음. **인스펙터 필드를 하나도 늘리지 않았다**(명세 5장). 통합이 새로 체크할 것이 없다

---

## 1. 보강 1 — 정적 배칭된 렌더러는 윤곽선을 건너뛴다 (명세 2장)

`FieldInteractable.cs` 의 `FieldOutlineSet.Build` 윤곽선 생성 루프에 조건 한 줄을 더했다. `MeshFilter` 가 없는 것을 건너뛰는 바로 그 자리다.

| 줄 | 내용 |
|---|---|
| `FieldInteractable.cs:35` | `Build` XML 주석에 "정적 배칭에 들어간 렌더러도 건너뛴다" 한 줄 추가 |
| `FieldInteractable.cs:47-50` | 주석 3줄 + `if (renderer.isPartOfStaticBatch) continue;` (47-49 주석, 50 조건) |

```csharp
            if (renderer == null) continue;

            // 정적 배칭된 렌더러는 sharedMesh 가 그 배치의 통합 메시로 바뀐다.
            // 그것을 복제하면 엉뚱한 자리에 단색 덩어리가 생기므로 윤곽선만 건너뛴다.
            // 상호작용은 그대로 동작한다 (Field_Interaction_Hardening.md 2장).
            if (renderer.isPartOfStaticBatch) continue;

            MeshFilter filter = renderer.GetComponent<MeshFilter>();
```

- `Renderer.isPartOfStaticBatch` 는 읽기 전용 public 프로퍼티라 추가 설정이 없다(S3 보고서 높음-1 조치안 (a) 그대로)
- `EvidencePickup` 은 같은 `FieldOutlineSet` 을 쓰므로 **자동으로 함께 적용된다**(기본 `highlight = false`)
- 건너뛴 가구는 윤곽선 자식이 만들어지지 않아 `outlineSet.Count == 0` 이 되고, `UpdateHighlight()` 첫 줄이 바로 돌아간다. **진입 판정·안내·`E`·움직임·증거 드러내기는 전부 그대로다**(명세 2장 "윤곽선만 없다")

## 2. 보강 2 — 트리거 콜라이더를 제대로 고른다 (명세 3장)

두 파일에 같은 꼴로 `ResolveTriggerCollider()` 를 넣고 `Awake` 의 `GetComponent<Collider>()` 를 그것으로 바꿨다.

| 줄 | 내용 |
|---|---|
| `FieldInteractable.cs:162` | `triggerCollider = GetComponent<Collider>();` → `ResolveTriggerCollider();` |
| `FieldInteractable.cs:399-415` | `ResolveTriggerCollider()` 추가 (`IsPlayerInsideTrigger` 바로 위) |
| `EvidencePickup.cs:55` | `triggerCollider = GetComponent<Collider>();` → `ResolveTriggerCollider();` |
| `EvidencePickup.cs:259-275` | `ResolveTriggerCollider()` 추가 (`IsPlayerInsideTrigger` 바로 위) |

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

지킨 것:

- **`isTrigger == true` 인 첫 콜라이더**를 돌려준다. 막는 콜라이더가 컴포넌트 목록에서 먼저여도 트리거를 찾는다(통합 발견 N-1 해소)
- **경고 문구를 바꾸지 않았다.** `Awake` 의 `if (null) LogError` / `else if (!isTrigger) LogWarning` 구조와 문자열이 두 파일 모두 글자 그대로 그대로다
- **트리거를 찾은 뒤의 동작을 바꾸지 않았다.** `OnTriggerEnter`·`OnTriggerExit`·`OnEnable` 의 `IsPlayerInsideTrigger()`·`PlayerController.IsBlocked`·`EvidenceState.Acquire` 획득 로직은 한 줄도 손대지 않았다
- `triggerCollider` 의 쓰임은 `IsPlayerInsideTrigger()` 의 `ClosestPoint` 한 곳뿐이고, 이제 그 계산이 **트리거 콜라이더**로 된다(N-1 의 "엉뚱한 콜라이더로 계산" 해소)

### 명세와 다르게 한 것 — 트리거가 하나도 없을 때의 폴백

명세 3장은 "하나도 없으면 지금과 같은 경고를 낸다"만 정했다. 트리거가 없을 때 `triggerCollider` 에 **무엇을 담을지**는 적혀 있지 않아, **기존 동작을 그대로 유지**하는 쪽으로 정했다 — `fallback` 으로 **첫 콜라이더**를 담는다.

- 이유: `triggerCollider` 를 `null` 로 두면 `IsPlayerInsideTrigger()` 가 항상 `false` 를 돌려줘, "막는 콜라이더만 붙은 가구에서 재진입 판정이 되던" 기존 동작이 조용히 사라진다. 경고만 바꾸지 않는 것이 명세 의도라고 보고 **회귀를 0으로** 두는 쪽을 골랐다
- 결과: 콜라이더가 0개 → `LogError`(전과 같음) / 콜라이더는 있는데 트리거가 없음 → 첫 콜라이더 + `LogWarning`(전과 같음) / 트리거가 있음 → 그 트리거(새 동작)
- 브레인이 "트리거가 없으면 아예 `null`" 을 원하면 `return fallback;` 을 `return null;` 로 한 줄만 바꾸면 된다

## 3. 컴파일 검증

워크트리에 에디터가 없고 UnityMCP 는 이 세션에서 연결 실패(ECONNREFUSED)라 배치모드로 확인했다. `Library/` 가 비어 있어 전체 임포트 + 전체 컴파일이 돌았다(약 25분).

```
Unity.exe -batchmode -quit -nographics \
  -projectPath C:\Unity\Workspace\CrimeScene\.claude\worktrees\agent-a507098351a249c4a \
  -logFile <스크래치패드>\compile_unity237.log
```

| 항목 | 결과 |
|---|---|
| 프로세스 종료 | `Exiting batchmode successfully now!` · return code **0** (`Wait-Process` 로 종료까지 기다린 뒤 확인) |
| `error CS` | **0건** |
| `Shader error` | **0건** |
| 어셈블리 빌드 | `Csc … Assembly-CSharp.dll` → `CopyFiles Library/ScriptAssemblies/Assembly-CSharp.dll` (로그 1133·1149줄) |
| 두 파일 임포트 | `EvidencePickup.cs`(7106줄)·`FieldInteractable.cs`(8528줄) 모두 임포트됨 |
| 로그 분량 | 20,974줄 |

배치모드가 `.vscode/settings.json` 과 `ProjectSettings/ShaderGraphSettings.asset` 을 건드렸다. **커밋하지 않았다**(`git add` 를 경로 두 개로 한정).

## 4. S2 가 확인할 수 없는 것 (명세 4장)

| 명세 4장 # | 확인 | S2 가 한 것 |
|---|---|---|
| 1 | 막는 콜라이더를 먼저 붙인 가구 → 거짓 경고 없음 | **코드로만.** 트리거를 고르는 경로가 들어갔음을 확인. 실제 가구가 씬에 없어 Play 로 못 봤다 |
| 2 | 트리거가 하나도 없는 가구 → 같은 경고 한 줄 | **코드로만.** 경고 문자열·분기 구조가 그대로임을 확인 |
| 3 | 트리거 하나뿐인 가구 → 회귀 없음 | **코드로만.** 첫 번째 트리거를 그대로 돌려주므로 결과가 동일 |
| **4** | `Batching Static` 가구 → 윤곽선 없음, 덩어리 없음, 상호작용 정상 | **확인 못 했다. 아래 한계 참고** |
| 5 | non-static 가구 → 윤곽선 전과 같음 | **확인 못 했다**(워크트리에 에디터·Play 없음) |
| 6 | 콘솔 에러 0 | 배치모드 기준 0. **Play 콘솔은 통합 몫** |

### 4번(정적 배칭)의 한계 — 통합·빌드가 봐야 한다

1. **에디터 Play 로 재현되지 않는다**(명세 2장이 이미 적은 대로). `Field` 루트가 로드 때 꺼져 있어 씬의 `Batching Static` 이 배칭되지 않는다. 즉 **에디터에서는 조치 전후가 똑같이 보인다** — "윤곽선이 안 생긴다"를 눈으로 확인하려면 **빌드**(또는 `StaticBatchingUtility.Combine` 직접 호출)가 필요하다
2. **`isPartOfStaticBatch` 는 "Awake 시점에 이미 배칭됐을 때"만 `true` 다.** 씬 로드/빌드 때 하는 정적 배칭은 `Awake` 보다 앞서므로 이 가드가 먹는다. 반면 **런타임에 `StaticBatchingUtility.Combine` 을 나중에 부르면** 윤곽선이 이미 만들어진 뒤라 가드가 보지 못한다
   - 지금 저장소에는 `StaticBatchingUtility` 호출이 **한 곳도 없다**(`Assets/`·`Server/` 전체 grep 0건). 그래서 **현재 경로에서는 가드가 유효하다**
   - 다만 `Combine` 을 나중에 쓰게 되면, 윤곽선 자식(`FieldOutline (auto)`)이 **그 배치에 함께 휩쓸릴** 가능성이 있다. 이건 명세 범위 밖이라 손대지 않았고, 브레인 판단거리로 남긴다
3. **셰이더·머티리얼 쪽은 이 PR 로 바뀌지 않았다.** `Resources/FieldOutline` 머티리얼이 없으면 전처럼 윤곽선만 없다

## 5. 범위 — 하지 않은 것 (명세 5장 그대로)

- `FieldPrompt` 겹침 결함(낮음-1) — **손대지 않았다**(2026-10-06 판정대로 그대로 둔다)
- 서브메시 여러 개인 가구의 윤곽선 보완 — UNITY-235 뒤
- 윤곽선 색·두께·반경 조율
- 씬·프리팹·머티리얼 편집, 서버·DB, 팀원 폴더·`Assets/Main/`
- 새 인스펙터 필드 — **0개**

## 6. 통합이 해야 할 일

**없다.** 인스펙터 연결도, 씬 수정도, 에셋 생성도 필요하지 않다. 명세 4장의 Play 확인(특히 4·5번)만 메인 트리에서 해 주면 된다.

## 문서 영향

- `Docs/Specs/Field_Interaction.md` 5-2: 윤곽선은 **정적 배칭된 렌더러를 건너뛴다**(그 가구는 윤곽선이 없고 상호작용만 동작한다)
- `Docs/Specs/Field_Structure.md` 5장: 트리거 콜라이더의 **컴포넌트 순서 계약이 필요 없어졌다**(코드가 `isTrigger` 를 골라낸다). "조작할 가구는 `Batching Static` 을 끈다" 계약은 1차 방어로 **그대로 유지**(윤곽선을 보이게 하려면 여전히 필요하다)
- `Docs/Specs/Evidence_Acquisition.md` 4-2: `EvidencePickup` 도 트리거 콜라이더를 골라 쓴다
