---
task: UNITY-237
role: S2
---
# 명세: 현장 상호작용 코드 보강 2건

- 작성: `[브레인] CrimeScene` 세션, 2026-10-06. **상태: 확정.** 근거: UNITY-236 의 S3 검증(높음-1)과 통합 Play 실측(발견 N-1)
- Jira **UNITY-237**. 선행 UNITY-236(DONE). **UNITY-235(현장 틀) 전에 들어가야 한다**
- 담당: 정서윤. 범위: **`Assets/Jeong/Scripts/FieldInteractable.cs`·`EvidencePickup.cs`**. 씬·프리팹·서버 변경 없음
- 기준 문서: `Specs/Field_Interaction.md`(모체 명세), `Reviews/2026-10-06_S3_FieldInteraction.md`(높음-1), `Reviews/2026-10-06_Integration_FieldInteraction.md`(가·N-1)

---

## 1. 왜 UNITY-236 에 넣지 않았나

둘 다 **S3 검증이 끝난 뒤** 나온 발견이다. 검증받지 않은 줄을 통과한 PR 에 끼워 넣지 않으려고 따로 뺐다(`Integration_2026-10-06_FieldInteraction.md` 0-1 ①). 그래서 이 명세는 S2→S3 를 다시 탄다.

## 2. 보강 1 — 정적 배칭된 렌더러는 윤곽선을 건너뛴다

### 무슨 일이 일어나나

가구를 **Batching Static** 으로 표시하면 `MeshFilter.sharedMesh` 가 그 배치의 **통합 메시**로 바뀐다. 윤곽선은 그 메시를 복제해 그리므로, 엉뚱한 자리에 단색 덩어리가 생긴다.

**통합 Play 에서 실측됐다**: `StaticBatchingUtility.Combine` 뒤에 붙이면 윤곽선이 Combined Mesh 를 받아 깨진다.

### 왜 급한가

통합이 함께 관찰한 것이 더 중요하다 — **에디터 Play 에서는 `Field` 루트가 로드 때 꺼져 있어 씬의 Batching Static 이 배칭되지 않는다.** 즉 이 결함은 **에디터에서는 보이지 않고 빌드에서 터진다.** 발표 빌드에서 처음 보면 최악이다.

### 조치

윤곽선을 만들 때 **`renderer.isPartOfStaticBatch` 인 렌더러를 건너뛴다.** 한 줄이다.

- 자리: `FieldInteractable.cs` 의 윤곽선 생성 루프(`FieldOutlineSet`). 지금 `MeshFilter` 가 없거나 `SkinnedMeshRenderer` 인 것을 건너뛰는 그 자리에 조건을 하나 더한다
- `EvidencePickup` 도 같은 윤곽선 경로를 쓰면 함께 적용된다(기본 꺼짐이지만 켤 수 있다)
- 건너뛴 가구는 **윤곽선만 없다.** 상호작용은 정상이어야 한다
- 1차 방어인 팀원 계약("조작할 가구는 `Batching Static` 을 끈다", `Field_Interaction.md` 7장)은 이미 들어가 있다. 이건 **안전망**이다

## 3. 보강 2 — 트리거 콜라이더를 제대로 고른다

### 무슨 일이 일어나나

`FieldInteractable` 과 `EvidencePickup` 이 `GetComponent<Collider>()` 로 **첫 콜라이더 하나만** 트리거로 본다(통합 발견 N-1). 막는 콜라이더가 먼저 붙어 있으면

- `isTrigger` 가 아니라는 **거짓 경고**가 나온다
- `OnEnable` 의 "플레이어가 이미 안에 있는지" 판정이 **엉뚱한 콜라이더로 계산**된다

### 왜 계약으로 막지 않나

**이게 예외가 아니라 표준 경우다.** 팀원 계약에 이미 "가구에 플레이어가 막혀야 하는 것은 콜라이더를 넣는다"(`Field_Structure.md` 5장)가 있다. 즉 "막는 콜라이더 + 트리거 콜라이더" 조합이 정상이고, 컴포넌트 **순서**를 사람이 매번 맞추게 하는 계약은 반드시 깨진다.

### 조치

`GetComponents<Collider>()` 를 돌려 **`isTrigger == true` 인 첫 것**을 쓴다.

- 하나도 없으면 **지금과 같은 경고**를 낸다(문구를 바꾸지 않는다)
- 두 파일 모두 적용한다
- 트리거를 찾은 뒤의 동작은 바꾸지 않는다 — 진입·이탈 판정, `IsBlocked`, 획득 로직 전부 그대로다

### 트리거가 하나도 없을 때 무엇을 담나 — **첫 콜라이더를 폴백으로 담는다** (2026-10-06 브레인 판정)

처음 명세는 "같은 경고를 낸다" 만 정하고 `triggerCollider` 에 무엇을 담을지는 비워 두었다. S2 가 **첫 콜라이더 폴백**으로 구현했고 **그게 맞다.**

`null` 을 담으면 안 되는 이유는 `Awake` 의 분기 때문이다.

```
if (triggerCollider == null)         → LogError  "콜라이더가 없습니다"
else if (!triggerCollider.isTrigger) → LogWarning "isTrigger 가 아닙니다"
```

콜라이더가 **있는데** 트리거만 없는 가구에 `null` 을 담으면 **"콜라이더가 없습니다"** 가 뜬다 — 사실이 아니고 팀원을 엉뚱한 곳으로 보낸다. 폴백을 담으면 정확한 경고가 나온다.

부작용도 없다. `IsPlayerInsideTrigger()` 는 `triggerCollider == null` 을 이미 막고 있고, 막는 콜라이더로 계산해도 플레이어가 그 안에 있을 수 없어 사실상 `false` 다. 그리고 트리거가 없으면 `OnTriggerEnter` 자체가 오지 않으므로 그 가구는 어차피 동작하지 않는다 — 경고가 유일한 단서다.

**나중에 `null` 로 "고치지" 말 것.** 그러려면 경고 분기를 셋으로 나눠야 하고, 그건 이 티켓의 범위가 아니다.

### `isPartOfStaticBatch` 가드의 한계 (기록)

이 가드는 **`Awake` 시점에 이미 배칭됐을 때만** `true` 다. 씬 로드·빌드 때의 정적 배칭은 `Awake` 보다 앞서므로 가드가 먹는다. 저장소 전체에 `StaticBatchingUtility` 호출이 **0건**이라(2026-10-06 S2 실측) 현재 경로에서는 유효하다.

나중에 런타임 `StaticBatchingUtility.Combine` 을 쓰게 되면 윤곽선 자식(`FieldOutline (auto)`)이 그 배치에 휩쓸릴 수 있다. **그때 다시 본다** — 지금 막을 일이 아니다.

## 4. 테스트

컴파일은 배치모드로 확인한다(워크트리에 `Library` 가 없으니 첫 실행이 전체 컴파일이다). 아래는 통합 Play 목록이다.

| # | 확인 | 기대 |
|---|---|---|
| 1 | 막는 콜라이더를 **먼저** 붙인 가구에 트리거를 더해 다가간다 | 안내가 뜨고 `E` 가 먹는다. **거짓 경고가 없다** |
| 2 | 트리거 콜라이더가 **하나도 없는** 가구 | 지금과 같은 경고 한 줄 |
| 3 | 콜라이더가 트리거 하나뿐인 가구 | 전과 똑같이 동작한다(회귀 없음) |
| 4 | `Batching Static` 을 켠 가구 | 윤곽선이 **생기지 않는다.** 단색 덩어리도 없다. **상호작용은 정상** |
| 5 | non-static 가구 | 윤곽선이 전과 같이 나온다 |
| 6 | 콘솔 | 에러 0 |

**4번은 에디터 Play 로 재현되지 않을 수 있다**(2장). `StaticBatchingUtility.Combine` 을 직접 불러 만들거나 빌드로 확인한다 — S2 는 이 한계를 보고서에 적는다.

## 5. 경계 — 하지 않는 것

- 윤곽선 색·두께·반경 조율 (`Field_Interaction.md` ⚠5, 첫 방에서 Play 로)
- `FieldPrompt` 겹침 결함(낮음-1) — **그대로 둔다**(2026-10-06 판정)
- 서브메시가 여러 개인 가구의 윤곽선 — UNITY-235 뒤에 실제 가구를 보고 판단
- 씬·프리팹·머티리얼 편집, 서버·DB 변경, 팀원 폴더 수정
- 새 인스펙터 필드 추가 — 이 둘은 **인스펙터에 아무것도 늘리지 않는다**
