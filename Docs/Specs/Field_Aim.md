---
task: UNITY-250
role: S2
---
# 명세: 현장 점 에임 — 가까이 + 가리킬 때만 "수집 [E]"

- 작성: `[브레인]` 세션, 2026-10-13. **상태: 확정**(⚠ 항목은 제안값). **2026-10-14 통합 완료** — 코드 PR #421, 씬 PR #445(사용자 머지), 보고 `Reviews/2026-10-13_Integration_FieldBundle.md`(PR #448). ⚠2 는 사용자 확정(8장). **2026-10-15 방 문(UNITY-258) 통합으로 3장 갱신** — 끝난 방 안에서 점 숨김, 읽기 `HasFocus`(코드 PR #479, 씬 PR #505, `Specs/Field_Room_Door.md`), 6장 배치 요령
- Jira **UNITY-250**
- 범위: **신규 `Assets/Jeong/Scripts/FieldAim.cs`** + 기존 **`FieldPrompt.cs`·`EvidencePickup.cs`·`FieldInteractable.cs`** 수정. 씬·프리팹·팀원 폴더는 건드리지 않는다(부착·UI 는 통합 몫, 6장)
- 병렬: UNITY-97(`Field_Flow_Timer.md`)·248·249·251 과 **파일이 겹치지 않는다**
- 함께 보는 문서: `Specs/Field_Interaction.md`(현장 숨김 상호작용 규약 — 트리거·`FieldPrompt` 주인 추적)

## 1. 왜 하나

지금은 증거·가구의 **트리거 안에 들어가기만 하면** 안내가 뜨고 E 가 먹는다. 어디를 보든 상관없어서
- 무엇을 줍는지 화면으로 알 수 없고
- 트리거가 겹치면 안내가 번갈아 바뀌거나 사라진다(`Field_Interaction.md` 4장 정정)

사용자 요청(2026-10-13): **화면 가운데 점 에임**, 증거를 가리키면 **"수집 [E]"**.

## 2. 확정 결정 (2026-10-13 사용자)

- **조건은 둘 다**: 지금의 범위(트리거) 안에 있고 **+** 가운데 점이 그 물건을 가리킬 때만 안내와 E. 팀원이 잡아 둔 트리거 크기는 그대로 쓴다
- **키 안내는 문구 뒤로**: `수집 [E]`, `조사하기 [E]`(지금은 `[E] 조사하기`)
- 증거 문구는 **`수집`** 으로 통일

**기준 그림 — 이 그림과 같게** (합격 기준, 사용자 확인 2026-10-13)

```
┌──────────────────────────────────────────────┐
│                                              │
│                                              │
│                      ●        ← 가운데 작은 흰 점(현장에서 조작 가능할 때 항상)
│                   수집 [E]    ← 증거를 가리킬 때만
│                                              │
│                                              │
└──────────────────────────────────────────────┘
  가구는 '조사하기 [E]' 처럼 가구마다 문구
```

## 3. `FieldAim` (신규)

현장에 하나(통합이 `Field/FieldUI` 에 붙인다).

| 필드 | 뜻 |
|---|---|
| `GameObject dot` | 가운데 점 UI |
| `float maxDistance = 4f` ⚠1 | 광선 길이(m). 트리거가 이미 거리를 거르므로 넉넉히 |
| `float boundsPadding = 0.05f` ⚠1 | 작은 증거도 맞히기 쉽게 경계를 사방으로 넓히는 값(m) |
| `bool growDotOnFocus = true` ⚠2 | 가리키는 중이면 점을 조금 키운다(1 → 1.6배, 배율은 구현 때 인스펙터 `focusDotScale` 로 뺐다). **씬 값은 false**(2026-10-14 사용자 확정, 8장) |

- `public static FieldAim Instance`(둘째는 경고 후 비활성, 정적 초기화 포함 — `GameFlowManager` 와 같은 방식)
- 대상 등록: `public void Register(IFieldAimTarget t)` / `Unregister(t)`. 대상 컴포넌트가 `OnEnable`·`OnDisable` 에서 부른다(Instance 가 늦게 깨어나면 대상의 `Update` 에서 지연 등록 — `EvidencePickup.TrySubscribe` 와 같은 방식)
- `public bool IsFocused(IFieldAimTarget t)`
- **`public bool HasFocus`**(2026-10-15 UNITY-258) — 지금 점이 가리키는 대상이 있는지(읽기만). 방 문(`RoomDoor`)이 이것이 true 면 일찍 나가기 안내를 숨기고 E 를 받지 않는다 — 에임 안내가 우선(`Field_Room_Door.md` 3장). 포커스 선택·안내 경로는 바뀌지 않았다

**매 프레임**(`LateUpdate`)
1. 플레이어(`Player` 태그, 켜진 것)가 없거나 `PlayerController.IsBlocked` 이거나 **끝난 방 안이거나**(`FieldRoomTimer.Instance` 가 있고 `InteractionLocked` — 2026-10-15 UNITY-258, `Field_Room_Door.md` 4-4) `Camera.main` 이 없으면 → 포커스 없음, 점 숨김. 끝난 방 안에서는 포커스가 없으니 증거·가구가 E 를 받지 않는다(`FieldRoomTimer` 가 돌지 않는 연습 씬에서는 늘 false)
2. 아니면 점을 보이고, `Camera.main.ViewportPointToRay(0.5, 0.5)` 광선으로 후보를 고른다
   - 후보 = 등록된 대상 중 `AimEligible`(트리거 안이고 지금 안내할 것이 있음)
   - 각 후보의 `TryGetAimBounds` 를 `boundsPadding` 만큼 넓혀 `Bounds.IntersectRay` → 거리 ≤ `maxDistance` 인 것
   - **증거가 하나라도 맞으면 증거 중 가장 가까운 것**, 없으면 가구 중 가장 가까운 것(열린 서랍 안 증거를 가리킬 때 서랍 경계가 먼저 맞아도 증거를 고르기 위해)
   - 물리 가림(벽 너머)은 보지 않는다 — 트리거가 이미 방 안으로 거른다
3. 포커스가 바뀌면 이전 대상 `FieldPrompt.Hide(이전)`, 새 대상 `FieldPrompt.Show(새, 새.AimPromptText)`. 같은 대상이어도 문구가 바뀌면(가구 열기 → 열린 뒤 문구) 다시 `Show`

## 4. `IFieldAimTarget` (신규, `FieldAim.cs` 안)

```csharp
public interface IFieldAimTarget
{
    bool IsEvidence { get; }          // 증거 우선 규칙용
    bool AimEligible { get; }         // 트리거 안 + 지금 안내할 것이 있음
    string AimPromptText { get; }     // 지금 띄울 문구 (키 안내 제외)
    bool TryGetAimBounds(out Bounds bounds); // 자기와 자식의 켜진 Renderer 를 합친 월드 경계
}
```

- 경계는 **켜진 `Renderer` 만**, 윤곽선 자식(`FieldOutline (auto)`)은 뺀다. 렌더러가 없으면 `false`(그 대상은 가리킬 수 없다 — 보고서에 그런 대상이 있으면 적는다)

## 5. 기존 수정

### 5-1. `EvidencePickup`·`FieldInteractable`

- `IFieldAimTarget` 구현. `AimEligible` 은 지금 "안내를 띄울 조건" 그대로(증거: 트리거 안 + 미획득 + 요청 중 아님, 가구: 트리거 안 + 지금 문구가 비어 있지 않음)
- **`FieldAim.Instance` 가 있으면**: 안내를 직접 띄우지 않는다(띄우고 끄는 것은 `FieldAim`). E 는 **`playerInside && FieldAim.Instance.IsFocused(this)`** 일 때만
- **없으면**: 지금 동작 그대로(트리거만 — 폴백, `FieldPrompt` 가 없는 씬의 `promptUI` 폴백도 그대로)
- 비활성·획득·이탈 때 자기가 띄운 안내가 남지 않게 한다(주인 추적은 `FieldPrompt` 그대로)
- 증거 문구: `EvidencePickup` 은 `promptText` 대신 **`FieldPrompt` 의 증거 문구(`수집`)** 를 쓴다. `promptText` 필드는 지우지 않는다(직렬화 값 보존, 폴백 경로에서만 쓰지 않아도 됨 — 판단은 S2, 보고서에 적음)

### 5-2. `FieldPrompt`

- 키 안내를 **문구 뒤로**: `keyHint` 대신 `[SerializeField] string format = "{0} [E]"` ⚠3. `Show(owner, text)` 는 `string.Format(format, text)`
- `[SerializeField] string evidenceText = "수집"` + `public string EvidenceText`
- 프리팹에 저장된 옛 `keyHint: '[E] '` 값은 필드가 사라지면 무시된다 — 그대로 둔다

## 6. 통합 몫

- `Field/FieldUI` 에 `FieldAim` + 화면 가운데 점 UI(흰 원 지름 6 px 정도, 얇은 어두운 테두리 ⚠2) — **2026-10-14 확정 9.6 px**(8장)
- 안내 문구(`Field/FieldUI/EvidencePrompt`)를 **점 바로 아래**로 옮긴다(2장 그림)
- **Play 확인**: ① 증거 범위 안에서 증거를 가리키면 `수집 [E]`, 시선을 돌리면 사라지고 E 무반응 ② 가구 `조사하기 [E]` → 열고 → 안의 증거를 가리키면 `수집 [E]`(가구보다 증거 우선) ③ 짐 보관소 증거 6개를 모두 가리켜 주울 수 있는가(작은 것 — 유리 조각·휴대폰) ④ 수첩(Tab)을 열면 점 숨김 ⑤ 심문실·오프닝에는 점 없음 ⑥ 콘솔 에러 0
- ③에서 너무 작아 맞히기 어려운 증거가 있으면 `boundsPadding` 을 그 자리에서 조정(즉석 조정 대상: 값)
- **배치 요령 — 위아래로 붙은 두 대상은 아래 것이 잡히기 어렵다**(2026-10-15 UNITY-258 통합 실측). 에임은 대상마다 렌더러 경계를 `boundsPadding`(0.05 m)만큼 넓혀 광선이 맞는 것 중 **가장 가까운 것**을 고른다. 서서 내려다보면 위 대상의 넓힌 경계가 바로 아래 대상 앞면 위쪽을 가려, 아래 대상 앞면 가운데를 겨눠도 위 대상이 잡히고 E 도 위로 간다(심사 사무실 서랍장: 윗서랍 바로 아래 가운데 서랍은 앞면 아래쪽을 겨누거나 한 걸음 물러서야 잡혔다 — `Reviews/images/2026-10-15_FieldRoomDoor/12_panel_dresser_mid_aim_conflict.jpg`). 그래서 바로 붙은 두 부품을 둘 다 대상(증거·조작 가구)으로 두지 않는다 — 하나를 고르거나 한 칸 띄운다(같은 서랍장의 윗서랍·맨 아래 서랍은 둘 다 따로 잡힘 확인, 통합 보고 3장)

## 7. 테스트

- `Assets/Jeong` 에는 테스트 어셈블리가 없다 — 배치모드 컴파일 `error CS` 0, 3장·5장을 시나리오 표로 옮겨 코드 위치를 적는다(보고서)

## 8. ⚠ 확인 필요

- **⚠1 광선 4 m · 경계 여유 0.05 m** — 작은 증거 맞히기 쉬움과 엉뚱한 것 잡힘 사이. 2026-10-14 통합 확인에서 짐 보관소 증거 6개(유리 조각·휴대폰 포함)가 모두 잡혀 조정하지 않았다 — 그대로
- ~~**⚠2 점 모양·가리킬 때 커지기**~~ — **2026-10-14 사용자 확정: 점 9.6 px**(흰 원, 검정 60 % 테두리 1 px — 처음 6 px 의 1.6배를 기본으로, "점 크기 1.6배를 기본 값으로"), **가리킬 때 커지기 끔**(`growDotOnFocus = false` — "끄기, 항상 9.6px"). 씬 PR #445 의 `Field.prefab` 값
- **⚠3 `{0} [E]`** — 키를 바꾸면 이 값만 고친다. 그대로
