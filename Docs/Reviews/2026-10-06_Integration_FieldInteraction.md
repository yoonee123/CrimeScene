# 통합 보고: 숨겨진 증거 상호작용과 윤곽선 (UNITY-236)

- 세션 `[통합]`, 2026-10-06. 입력 `Docs/Integration/Integration_2026-10-06_FieldInteraction.md`
- 명세 `Docs/Specs/Field_Interaction.md`, S3 보고 `Docs/Reviews/2026-10-06_S3_FieldInteraction.md`(5장 Play 목록)
- 에디터: 메인 트리 `C:\Unity\Workspace\CrimeScene`, Unity 2022.3.62f3, MCP for Unity(`CrimeScene@8d79f934fce3cecd`)

---

## 1. 머지·커밋

| 항목 | 값 |
|---|---|
| 코드 PR | **#284** `feat/field-interaction` head `0bf9bec` → 사용자 채팅 승인 뒤 `gh pr merge 284 --merge --admin`, 머지 커밋 **`6541561`** |
| 범위 확인 | `git diff --stat origin/main...origin/feat/field-interaction` = 10 files, +982 / −6, `Assets/Jeong/`·`Docs/Reviews/` 뿐 |
| 원격 브랜치 | `feat/field-interaction` 삭제 완료 (`--delete-branch` 미사용) |
| 씬 PR | **#290** `feat/unity-236-scene` 커밋 `e5274c1` — 4 files, +96 / −1. `Assets/Main` 포함이라 **사용자 직접 머지** (머지 해시는 브레인 회신에 적는다) |
| 작업 보드 | `UNITY-236 INTEGRATION_READY` (씬 PR 머지 뒤 `INTEGRATED`) |

## 2. 씬·에셋 작업

### 2-1. `FieldPrompt`

- 경로 `Main_Scene` → `Field/FieldUI` (`Field_Mock.prefab` 인스턴스에 **씬 오버라이드로 추가한 컴포넌트**. 프리팹 본체는 바꾸지 않았다)
- `root` = `Field/FieldUI/EvidencePrompt`, `label` = 그 `TextMeshProUGUI`, `keyHint` = 기본값 `"[E] "`
- `EvidencePrompt` 의 고정 문구 `"[E] 조사하기"` → **빈 문자열**(씬 오버라이드 `m_text`). 런타임에 `FieldPrompt` 가 채운다. Play 에서 `"[E] 서랍 열기"`·`"[E] 조사하기"` 로 한 번씩만 나오는 것을 확인했다(마)

### 2-2. `FieldOutline.mat`

- **`Assets/Jeong/Resources/FieldOutline.mat` 한 곳에만** 만들었다. 지시서가 `Materials/` 와 `Resources/` 두 곳을 적었는데, 코드가 `Resources.Load<Material>("FieldOutline")` 로 찾으므로 `Resources/` 에 있어야 하고 같은 이름 사본을 두 곳에 둘 이유가 없다
- 셰이더 `CrimeScene/FieldOutline`, 값 기본(`_Color #FFD24A`, `_Width 0.02`)

### 2-3. 임시 시험 가구 — **지웠다**

- `Field_Mock.prefab` 의 `Room_room_stay` 에 `TEMP_Drawer`(`Move`, z +0.4, 증거 `makeup_bag`), `TEMP_Frame`(`Rotate`, y 70°, `training`), `TEMP_Bed`(`None`, `alimony`), `TEMP_StaticCube`·`TEMP_StaticCube2`(`Batching Static`)를 넣어 시험했다
- 확인이 끝난 뒤 `git restore Assets/Jeong/Prefabs/Field_Mock.prefab` 으로 되돌렸고 에디터에서 `TEMP_` 0개를 확인했다. **씬 PR 에 남지 않는다**
- 겹침(#9)·보간 중 이탈(#10)·정적 배칭(가) 시험용 오브젝트는 Play 중에만 런타임으로 만들었다

### 검증 방법의 한계

- **키 입력(E·Tab)은 자동화하지 못했다.** 백그라운드 에디터에 키를 넣을 수 없어, `E` 는 `FieldInteractable.Operate()` 와 `EvidenceState.Acquire()` 를 직접 불러 대신했다. 그래서 `Update` 안의 `Input.GetKeyDown`·`IsBlocked` 가드는 **화면으로 확인하지 못했다**(#5 재조작, #8). 사용자 수동 확인으로 넘긴다(6장)
- 플레이어 이동은 `CharacterController` 를 껐다 켜며 순간이동시켰다. 이 방식은 **끄는 순간 `OnTriggerExit` 가 오지 않는다**(Unity 동작). 그래서 트리거 이탈이 필요한 확인(#9·#12)은 플레이어 대신 **트리거 쪽을 옮겨서** 했다

## 3. Play 결과 — S3 보고서 5장 순서

판정: ✅ 통과 · ⚠ 재현(결함 확인) · ⏸ 수동 확인 대기 · — 확인 불가

### A. 가장 먼저

| # | 결과 | 근거 |
|---|---|---|
| **16** | ✅ | 가구 본체는 그대로 보이고 노란 **테두리만** 그려진다(스크린샷 `Temp/Shots/outline_close.png`). 단, 큐브처럼 모서리 노멀이 갈라진 메시는 모서리에서 선이 **끊겨** 보이고, 비균일 스케일 액자(`1, 0.8, 0.1`)는 일부 변만 보인다 — 인버티드 헐의 알려진 한계, 명세 5장 주의와 같다 |
| **1** | ✅ | 꺼 둔 증거는 비활성이라 안내가 뜨지 않는다. 서랍 트리거 안에서도 안내는 `"[E] 서랍 열기"` 뿐 |
| **3** | ✅ | `Operate` → 서랍 로컬 z 3.0 → 3.4(0.35초 뒤), `makeup_bag` 켜짐, 로그 `[FieldInteractable] TEMP_Drawer 조작, 드러낸 것 1개` |
| **12** | ✅ | Play 중 `FieldPrompt` 컴포넌트를 파괴해 `Instance == null` 로 만든 뒤 증거 트리거 진입 → `promptUI` 켜짐, 이탈 → 꺼짐. 콘솔 에러 0 |

### B. 명세 핵심

| # | 결과 | 근거 |
|---|---|---|
| 2 | ✅ | `"[E] 서랍 열기"` (중복 없음) |
| 4 | ✅ / ⏸ | 드러난 증거 트리거 진입 → `"[E] 조사하기"`. `EvidenceState.Acquire("makeup_bag")` → `[EvidenceState] 획득 makeup_bag, 총 1개`. **획득 직후 다른 숨긴 증거(`training`·`alimony`)는 계속 꺼져 있었다** — `EvidenceToast.SyncPickups` 의 `startedHidden` 이 의도대로 동작. 토스트는 2초짜리라 확인 시점이 늦어 **화면으로 못 봤다**(⏸) |
| 5 | ✅ / ⏸ | 조작 뒤 안내가 사라진다(`promptAfterOpen` 빈 값). 재조작 차단은 `Update` 의 `opened && openOnce` 가드라 키로만 확인된다(⏸) |
| 6 | ✅ | 액자 로컬 회전 (0,0,0) → (0,70,0), `training` 켜짐 |
| 7 | ✅ | 침대 위치·회전 그대로, `alimony` 켜짐 |
| 8 | ⏸ | 키 입력 필요. 코드 경로는 `EvidencePickup` 과 같은 `PlayerController.IsBlocked` 검사 |
| 11 | ✅ | `GameRestart.RestartGame()` → 용의자 5명·증거 초기화 → 씬 리로드. 서랍 z 3.0·액자 회전 0 으로 닫힌 상태, 숨긴 증거 3개 모두 꺼짐(획득 뒤 초기화된 `makeup_bag` 도 서랍 안에 다시 숨는다) |

### C. 겹침·재진입

| # | 결과 | 근거 |
|---|---|---|
| **9-ⓐ** | ✅ | A(가구) 진입 → B(증거 `energy_drink`) 진입 → **A 이탈** : `"[E] 조사하기"` 유지 |
| **9-ⓑ** | ⚠ 재현 | A 진입 → B 진입 → **B 이탈** : 안내 **소멸**, A 의 `playerInside` 는 true. 낮음-1 그대로다 |
| 10 | ✅ | `duration` 3초로 조작한 직후 같은 프레임에 `GoInterrogation` → 꺼질 때 목표값(로컬 z −1)으로 즉시 맞춰짐. 다시 `GoField` → 반쯤 열린 가구 없음, 드러난 증거는 그대로 켜짐 |

**낮음-1 이 얼마나 거슬리나.** 키 조작 없이 트리거를 옮기며 본 것이라 체감까지는 판단할 수 없다. 다만 하나는 적어 둔다 — 증거 트리거가 **0.6 m**(스케일 0.4 × 1.5)로 작아서, 가구 트리거 안에 서서 증거 쪽으로 몸을 돌리거나 반걸음 움직이면 B 경계를 스치기 쉽다. ⓑ 는 "겹친 배치" 에서만 나는 일이 아니라 **가구 안에 증거를 넣는 이 기능의 기본 배치**(서랍 트리거 안에 서랍 속 증거)에서 나는 일이다. 지금 판정(그대로 둔다)을 바꿀 근거로는 부족하지만, UNITY-235 에서 실제 가구로 한 번 걸어 보길 권한다.

### D. 윤곽선

| # | 결과 | 근거 |
|---|---|---|
| 13 | ✅ | 스폰(200,0,−12)에서 모두 꺼짐. (198,0,0.2) 에서 서랍(3.5 m)·액자(4.0 m) 켜짐, 침대(6.6 m)·정적 큐브(6.8 m) 꺼짐. 거리는 피벗 사이 **3차원** 거리다(높이 차 포함) |
| 14 | ✅ | 서랍 트리거 안에서 윤곽선 켜짐 + `"[E] 서랍 열기"` |
| 15 | ✅ | 조작 직후 꺼짐, 멀어졌다(z −10) 돌아와도 꺼진 채 |
| 17 | ✅ | Play 뒤 씬 저장 → `Main_Scene.unity`·`Field_Mock.prefab` 에 `FieldOutline` 문자열 0건. 윤곽선 자식은 `HideFlags.DontSave` |
| 18 | ✅ | 머티리얼을 만들기 전 Play: 윤곽선 자식 0개, 나머지 정상, 콘솔 에러 0 |

### E. S3 추가 6개

| 기호 | 결과 | 근거 |
|---|---|---|
| **가** 정적 배칭 | ⚠ **재현 — 깨진다** | 아래 3-1 |
| 나 | ✅ | 리로드 직후 `Field` 를 처음 켜기 전에 플레이어를 `energy_drink` 트리거 안에 두고 `GoField` → `"[E] 조사하기"` 정상. `FieldPrompt.Awake` 의 `ClearPrompt()` 가 폴백 안내를 지우지 않았다 |
| 다 서브메시 | — | 서브메시 2개 이상인 실제 가구가 없다. UNITY-235 로 이월 |
| 라 | ⚠ 재현 | 액자 `openOnce=false` 로 조작 → 드러난 `training` 에 윤곽선 켜짐(`training on=True`). 낮음-4 그대로 |
| 마 | ✅ | `"[E] [E]"` 없음 |
| 바 | ✅ | 윤곽선 자식 레이어 0(`Default`), `Main Camera` 렌더에 보인다 |

### 3-1. 정적 배칭 실측 (UNITY-237 근거)

두 단계로 봤다.

1. **씬에서 `Batching Static` 을 켠 큐브**(`TEMP_StaticCube`·`2`): 에디터 Play 에서 `isPartOfStaticBatch = false`, 윤곽선 정상. **`Field` 루트가 씬 로드 때 꺼져 있어서** 에디터의 로드 시 정적 배칭에 들어가지 않은 것으로 보인다. 빌드는 정적 배칭을 **빌드 때** 하므로 같은 결과를 기대할 수 없다 — 에디터에서 안 깨진다고 안전한 것이 아니다
2. **실제 배칭 상태를 만들어서**: Play 중 큐브 2개 + 구 1개를 `StaticBatchingUtility.Combine` 으로 묶은 뒤 그중 큐브에 `FieldInteractable` 을 붙였다(배칭이 `Awake` 보다 먼저인 빌드 순서와 같다)
   - `sharedMesh` = `Combined Mesh (root: TEMP_SB)`(정점 563개), 윤곽선 자식도 같은 메시를 받았다
   - 화면: 가구 테두리가 아니라 **엉뚱한 자리에 노란 구체가 통째로 칠해졌다**(`Temp/Shots/static_batch.png`). 통합 메시는 월드 좌표인데 윤곽선 자식이 가구의 변환을 한 번 더 받아 위치가 어긋나고, 묶인 다른 오브젝트(구)가 단색으로 그려진다
   - **S3 높음-1 이 실제로 깨진다.** 증상은 S3 예상(배치 전체 단색)에 더해 **위치 어긋남**까지 있다. UNITY-237(`isPartOfStaticBatch` 건너뛰기)의 근거로 충분하다

## 4. 새로 찾은 것

### N-1. 첫 번째 콜라이더만 트리거로 본다 (낮음~중간, 브레인 판단)

- 파일·줄: `Assets/Jeong/Scripts/FieldInteractable.cs:156`(`GetComponent<Collider>()`), `:393-402`(`IsPlayerInsideTrigger`). `EvidencePickup.cs:55` 도 같은 투
- 재현: 시험 가구를 `CreatePrimitive` 큐브(막는 `BoxCollider`)에 트리거 `BoxCollider` 를 **하나 더** 붙여 만들었더니 `[FieldInteractable] TEMP_Drawer: 콜라이더가 isTrigger 가 아닙니다` 경고가 4개 가구 모두에서 떴다. 트리거 진입 자체는 동작한다(유니티는 어느 트리거든 이벤트를 보낸다)
- 남는 문제: 경고가 **거짓**이고, `OnEnable` 의 "이미 안에 있나" 판정이 **막는 콜라이더**로 계산된다 — 구역 재진입 때 플레이어가 가구 트리거 안에 있어도 안내가 안 뜰 수 있다
- 왜 중요한가: 실제 가구는 플레이어가 통과하지 못하게 **막는 콜라이더가 이미 붙어 있는 것이 보통**이다. 팀원이 계약대로 트리거를 "추가" 하면 이 순서가 된다
- 조치안: (a) 계약(`Field_Structure.md` 5장)에 "트리거 콜라이더를 컴포넌트 목록 맨 위에" 또는 "트리거는 자식 오브젝트에 따로" 한 줄 (b) 코드에서 `GetComponents<Collider>()` 중 `isTrigger` 인 것을 고른다 — UNITY-237 과 같은 S2 후속에 묶을 수 있다. 이 통합에서는 시험 가구의 콜라이더 순서를 바꿔 진행했다

## 5. 콘솔

- 에러 **0** (Play 4회, 리로드 1회 포함)
- 경고: 팀원 코드의 상시 로그(`[UI 수사 모드] …`·`[배치 완료] …` 등, 이번 변경과 무관)와 N-1 의 시험 가구 경고뿐

## 6. 사용자 수동 확인 부탁 (씬 PR #290 머지 전)

키 입력은 자동화하지 못했다. 에디터에서 Play → 현장 진입 후:

1. 증거에 다가가 `"[E] 조사하기"` 가 **한 번만** 보이는지, `E` 로 획득·토스트가 뜨는지 (#4)
2. 수첩(Tab)을 연 채 `E` → 아무 일도 없는지 (#8)

가구 조작(#5 재조작)은 가구가 씬에 없어 UNITY-235 에서 본다.

## 7. 정리

- 임시 시험 가구: 지웠다(2-3)
- 원격 `feat/field-interaction`: 삭제 완료
- 워크트리·나머지 원격 브랜치·통합 브랜치: 씬 PR 머지 뒤 지시서 5장대로 정리하고 결과를 브레인 회신에 적는다

## 문서 영향

- `Docs/202_interrogation.md` 스크립트 표: `FieldPrompt.cs`·`FieldInteractable.cs`(신규 컴포넌트 2개, `FieldOutlineSet`·`FieldMotion` 동봉)와 `Shaders/FieldOutline.shader`, `Resources/FieldOutline.mat` 추가
- `Docs/201_common.md` 3장: `Field/FieldUI` 에 `FieldPrompt` 가 붙어 있다(씬 오버라이드), `EvidencePrompt` 문구는 비어 있고 런타임에 채워진다
- `Docs/Specs/Evidence_Acquisition.md` 4-2: 안내 문구는 이제 `EvidencePickup.promptText` + `FieldPrompt.keyHint` 가 정한다(`promptUI` 고정 텍스트가 아니다)
- `Docs/Specs/Evidence_Acquisition.md` 4-3: `SyncPickups` 는 씬 로드 때 꺼져 있던 증거(가구 안에 숨긴 것)를 켜지 않는다
- `Docs/Specs/Field_Structure.md` 9장: `promptUI` 폴백 문제 해결됨(`FieldPrompt`). 5장 계약에 N-1(트리거 콜라이더 순서) 추가 여부는 브레인 판단
- `Docs/SUMMARY.md`: 현장 숨겨진 증거 상호작용·윤곽선 통합 한 줄
