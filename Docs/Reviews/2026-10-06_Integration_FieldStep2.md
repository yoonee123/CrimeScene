# 통합 보고: 현장 틀 2단계 — 방 다섯 개, 씬 교체, 증거 샘플 5개, 연습 씬 5개 (UNITY-235)

- 작성: `[통합]` 세션, 2026-10-06
- 지시서: `Docs/Integration/Integration_2026-10-06_FieldStep2.md`. 명세: `Docs/Specs/Field_Structure.md`
- 브랜치: `feat/unity-235-field-step2` (UNITY-237 머지 `08fbb8c`·보고 PR #313 뒤의 `origin/main` `38eac95` 에서 만듦). 작업 커밋 `d3c41fd`
- **머지는 사용자가 한다**(`Assets/Main` 이 섞임). 통합은 머지하지 않는다
- 작업 보드 비대상

## 0. 선행 조건

- UNITY-237 INTEGRATED(PR #296 `08fbb8c`) 확인 뒤 시작
- 메인 트리의 `Packages/manifest.json`·`packages-lock.json`(MCP 줄)은 커밋하지 않았다
- **`.claude/settings.json` 로컬 변경이 `origin/main` 과 다르다** — 팀원 폴더 셋이 `deny` 에서 `ask` 로 옮겨져 있다(`CLAUDE.md` 3-1절의 2026-10-06 결정 내용). `origin/main` 의 `settings.json` 은 아직 `deny` 다. 지시대로 손대지 않고 커밋하지 않았다 — **이 변경을 PR 로 올릴지는 브레인 판단**

## 1. 남은 방 네 개와 복도 나머지 (`Assets/Jeong/Prefabs/Field.prefab`)

### 방 네 개 — 대기실 껍데기 복제

`Frame/Room_room_stay_Shell` 의 자식 14개(모듈 13 + `Light_Room`)를 방마다 복제해 `Frame/Room_room_<id>_Shell` 4개를 만들었다. 모듈은 `PrefabUtility.InstantiatePrefab` 로 같은 원본에서 새로 놓아 **프리팹 연결을 유지**했다(원본 껍데기의 모듈 오버라이드는 위치·회전·이름뿐임을 먼저 확인).

- 북쪽 두 방(`room_keep`·`room_lodging`): 대기실 중심 기준 상대 위치 그대로 x 만 +12·+24
- 남쪽 두 방(`room_panel`·`room_press`): **대기실 중심 (−12, 0, 6) 기준 상대 위치를 Y 180 회전**(x·z 부호 반전, 회전 +180)한 뒤 새 중심에 놓았다. 이름의 방향 글자(`_N_`↔`_S_`, `_E_`↔`_W_`)도 바꿔 실제 방향과 맞췄다
- 지시서의 "방 중심에 빈 부모를 만들어 넣은 뒤 복제·회전" 대신 **같은 변환을 좌표 계산으로** 했다. 결과(모듈 위치·회전)는 같고, 껍데기 부모는 기존 대기실처럼 원점(0, 0, 0)이다

방 하나당 `Floor_12x4` 4(바닥 2·천장 2), `W_3x` 2, `W_6x_Door` 1, `W_6x` 4, `W_2x` 2 = **모듈 13 + 조명 1**. 네 방 합 **모듈 52**.

### 복도 동쪽 (`Frame/Corridor_East`, x −6 … 18 + 남쪽 x −12 … −6)

| 위치 | 모듈 | 놓은 값 (로컬 위치, 회전 Y) |
|---|---|---|
| 바닥·천장 | `Floor_12x4` ×4 | (6, 0, 2)·(18, 0, 2), 천장은 y 3 |
| 북쪽 벽 z 2 (복도 쪽 면 −Z) | `W_3x`+`W_6x_Door`+`W_3x` ×2 | 짐 보관소 x −6 / 0 / 3, 숙소 x 6 / 12 / 15 — 모두 Y 180 |
| 남쪽 벽 z −2 (복도 쪽 면 +Z) | `W_3x`+`W_6x_Door`+`W_3x` ×2, `W_6x` ×1 | 심사 사무실 x −9 / −6 / 0, 프레스룸 x 3 / 6 / 12, 막힌 벽 x 15 — 모두 Y 0 |
| 동쪽 끝 x 18 | `W_2x` ×2 | z 0·2, Y 270 |
| 조명 | `Light_Corridor` 복제 ×2 | x 0·12, y 2.7 (1단계 값 그대로: Point, range 10, intensity 3, 그림자 없음) |

복도 동쪽 모듈 **19개**, 조명 2. 문 구멍은 북쪽 x 0·12, 남쪽 x −6·6 으로 방 쪽 문 구멍과 같은 x 다.

**지운 것**: `Corridor_West/Wall_S_B`(x −12 … −6 남쪽 `W_6x` — 심사 사무실 문 벽 조합으로 대체), `TempEndCap_E_A`·`_B`.

**등 맞댄 벽**: 복도–방 경계는 방 쪽 한 장(방 껍데기) + 복도 쪽 한 장(복도), 이웃 방 경계(북쪽 x −6·6, 남쪽 x 0)는 양쪽 방 껍데기가 각각 한 장씩 — 복제 결과로 자동으로 두 장이 됐다. 벽 메시는 피벗 기준 앞면 쪽(z 0.047 … 0.126)에만 있어 겹치지 않는다.

**피벗 때문에 막힌 곳: 없음.** 1단계 보고서 3-3 표(오른쪽 끝 피벗 모듈은 Y 180 이면 +X, 270 이면 −Z 로 뻗음)대로 계산해 한 번에 맞았다. 평면 스크린샷(5장 #4)으로 확인.

**가구는 놓지 않았다.**

## 2. 증거 23 → 샘플 5

| 방 | 남긴 샘플(`itemId`) | 지운 것 |
|---|---|---|
| `room_keep` | `fire_extinguisher` | `dress`, `glass_chop`, `name_card`, `shoulder_girdle`, `victim_sp` |
| `room_lodging` | `insulin` | `credit_card`, `park_diary`, `park_sp`, `park_tb`, `yearbook` |
| `room_stay` | `makeup_bag` | `alimony`, `energy_drink`, `loan_contract`, `training` |
| `room_panel` | `deposit` | `engagement`, `paparazzi` |
| `room_press` | `hong_notebook` | `endorphin`, `stocking` |

지운 것 **18개**, 남은 것 5개. 새로 만들지 않고 기존 `EvidencePickup` 을 골라 남겼다.

샘플마다:

- `Room_room_*` 부모 아래 로컬 **(0, 0.5, 0)**, 회전 0, **루트 스케일 1**
- 트리거 `BoxCollider` `isTrigger`, `size` (1.5, 1.5, 1.5), `center` 0 → **월드 1.5 m** (Play 에서 `bounds.size` 1.5 확인)
- 보이는 임시 메시는 **자식 `Mesh`**(스케일 0.4, 원래 `MeshFilter`·`MeshRenderer` 를 옮김)
- `itemId` **명시**(위 표), `hideWhenAcquired = true`
- `Room_room_*` 부모 이름은 그대로. 조력자 트리거(`Room_room_keep/room_keep_Trigger`, `Room_room_panel/room_panel_Trigger`, 루트의 3개)는 그대로(3장)

## 3. 조력자 트리거 — 옮기지 않음

로컬 (−20, 0, 0) 그대로다. 5장 #6 에서 한 번 닿아 봤다.

## 4. 씬 교체 (`Assets/Main/Main_Scene.unity`)

**`FieldPrompt` 를 프리팹 안으로**: `Field.prefab` 의 `FieldUI` 에 `FieldPrompt` 를 붙이고 `root`·`label` = `EvidencePrompt`. `EvidencePrompt` 고정 문구 `[E] 조사하기` 를 비웠다. Play 에서 안내가 `[E] 조사하기` 한 번만 나온다(중복 없음).

| 대상 | 교체 전 | 교체 후 |
|---|---|---|
| 씬 `Field` | `Assets/Sleepyeon/Prefab/Field.prefab` 인스턴스, 비활성, 형제 순서 11 | `Assets/Jeong/Prefabs/Field.prefab` 인스턴스, 위치 (200, 0, 0), **비활성 유지**, 형제 순서 11 |
| 씬 `Player (Field)` | `Player.prefab` 인스턴스 (200, 0, −12), 비활성 | `Player_Field.prefab` 인스턴스 **(184, 0, 0), 회전 Y 90(동쪽)**, 비활성 유지, 형제 순서 12, 태그 `Player`(프리팹 값) |
| `GameFlowManager.zones[2].roots[0]` | 옛 `Field` | 새 `Field` |
| `GameFlowManager.zones[2].player` | 옛 `Player (Field)` | 새 `Player (Field)` |
| `EvidenceToast.pickupRoot` | 옛 `Field` | 새 `Field` |
| `EvidenceToast.label` | 옛 `Field/FieldUI/EvidenceToastText` | 새 `Field/FieldUI/EvidenceToastText` |

교체 전에 씬 전체 컴포넌트의 오브젝트 참조를 훑어 옛 `Field`·`Player (Field)`(자식 포함)를 가리키는 곳을 찾았다 — **위 4개뿐**이었다. 옛 `Field` 인스턴스의 오버라이드는 이름·`FieldPrompt` 추가·`EvidencePrompt` 문구·TMP 머티리얼 인스턴스 참조(`Pretendard-Black 2 SDF Material (Instance)`, 런타임 생성 잔재)였고, 앞의 셋은 프리팹 안으로 옮겼고 마지막 것은 다시 걸지 않았다.

**씬 diff**: 옛 인스턴스 둘 삭제 + 새 인스턴스 둘 + 연결 4줄. 스크롤바 `m_Value` 잡음 **2헝크는 헝크 단위로 빼고** 커밋했다(`git apply --cached`).

## 4-1. 팀원 연습 씬 5개

`Assets/Jeong/Scenes/FieldPractice/Field_<room_id>.unity` — `room_keep`·`room_lodging`·`room_stay`·`room_panel`·`room_press`. 방 담당 미정이라 지시대로 이 자리에 뒀다.

| 씬마다 | 값 |
|---|---|
| `Field` | `Field.prefab` 인스턴스, 위치 **(0, 0, 0)**, 활성 |
| 자리 표시 | 그 인스턴스 안 `Room_room_<id>` **끔**(인스턴스 오버라이드) — 샘플 중복 방지. `room_keep`·`room_panel` 은 그 안의 조력자 트리거도 같이 꺼진다 |
| `Room_<room_id>` | 씬 최상위, 위치 = 방 중심(명세 4장), 회전 0, 스케일 1 |
| 샘플 복사본 | `Room_<room_id>` 아래 (0, 0.5, 0), 2장 규격 그대로, **프리팹 연결 없음**(`IsPartOfAnyPrefab = false` 확인) |
| `Player_Field` | 인스턴스, 그 방 문 앞 복도 (방 x, 0, 0). 북쪽 방은 Y 0(북쪽), 남쪽 방은 Y 180(남쪽) — 문을 본다 |
| 조명·환경 | 틀 안의 조명 그대로. 기본 `Main Camera` 는 지움(플레이어 카메라 사용). `Directional Light` 는 `Main_Scene` 의 켜진 것과 같게(intensity 0.1, 색 (1, 0.957, 0.839), 회전 (50, 330, 0)). 하늘·환경광은 기본값이 `Main_Scene` 과 같다(Default-Skybox, Ambient Skybox, 안개 없음) |
| 넣지 않은 것 | `EvidenceState`, `GameFlowManager` |

**확인 (씬마다 Play)** — 문 앞 시작 → 문을 지나 샘플로 3.0 m/s 걸음(`CharacterController.Move`)

| 씬 | 시작 위치·방향 | 안내 | 안내가 뜬 거리(중심) | 콘솔 에러·경고 |
|---|---|---|---|---|
| `Field_room_keep` | (0, 0, 0), Y 0 | `[E] 조사하기` | 0.91 m | 0 · 0 |
| `Field_room_lodging` | (12, 0, 0), Y 0 | `[E] 조사하기` | 0.90 m | 0 · 0 |
| `Field_room_stay` | (−12, 0, 0), Y 0 | `[E] 조사하기` | 0.90 m | 0 · 0 |
| `Field_room_panel` | (−6, 0, 0), Y 180 | `[E] 조사하기` | 0.89 m | 0 · 0 |
| `Field_room_press` | (6, 0, 0), Y 180 | `[E] 조사하기` | 0.92 m | 0 · 0 |

- 다섯 씬 모두 `FieldPrompt` 존재, `EvidenceState`·`GameFlowManager` 없음, 끼임 없음, `PlayerController.IsBlocked = false`
- **`E` 키는 넣지 못했다**(백그라운드 에디터에 키 입력 불가). `E` 경로는 `EvidenceState.Instance == null` 이면 `EvidenceState 가 준비되지 않아` 경고 한 줄을 내고 돌아가는 분기라(`EvidencePickup.Update`), 조건이 성립함(`ES=False`)만 확인했다. **실제 `E` 한 번은 사용자 확인으로 넘긴다**(7장)

## 5. Play 확인 (`Main_Scene`)

`GameFlowManager.GoField()` 로 진입, `Application.runInBackground = true`. 키 입력 대신 `CharacterController.Move`(3.0 m/s 실시간 보행)·`EvidenceState.Acquire` 직접 호출. **실서버 `/use` 는 부르지 않았다**(획득은 `/api/inventory/acquire`).

| # | 확인 | 결과 |
|---|---|---|
| 1 | 시작 위치 | **(184, 0, 0), Y 90(동쪽)** — 복도 서쪽 끝. `Player (Field)` 반지름 0.3·높이 1.8·카메라 1.6 |
| 2 | 다섯 방 드나들기 | **끼임 0.** 대기실→심사 사무실→짐 보관소→프레스룸→숙소 순으로 문을 지나 들어가 한 바퀴 돌고 나옴. 진행이 막히면 기록하게 한 보행에서 기록 0 |
| 3 | 벽·복도 끝 | **이탈 0 / 34곳.** 방 다섯 개의 네 벽(문 옆 벽 포함), 복도 북·남 벽 12곳, 복도 양 끝을 20 m 밀어도 경계 안. 천장도 막힘(머리 2.92 m 에서 멈춤) |
| 4 | 이음새 | **틈·z-fighting 없음.** 천장 아래 평면 스크린샷 `Temp/Shots/field_step2_top.png`(도면과 같은 배치·문 5개 위치 일치), 1인칭 4장 `Temp/Shots/field_step2_seams.png`(복도 양방향, 방 모서리, 등 맞댄 문 벽) — 메인 트리 기준 경로, 커밋 안 함 |
| 5 | 샘플 5개 | `fire_extinguisher`·`insulin`·`deposit`·`hong_notebook`: 문 쪽에서 2 cm 씩 다가가 **중심에서 0.94~0.96 m** 에서 `[E] 조사하기`(중복 `[E]` 없음). 지시서 추정 "약 1.2 m" 보다 짧다 — 이론값은 트리거 반변 0.75 + 반경 0.3 = 1.05 m 이고, 실측은 CharacterController 의 skin 등으로 약 0.1 m 더 안쪽. 획득 4개 서버 응답 성공 → 오브젝트 숨김. 토스트는 2초라 호출 사이에 꺼져 있어, `EvidenceToast.HandleAcquired` 를 직접 불러 **새 `Field` 의 라벨**에 `「소화기」 확보`·`「한미녀의 인슐린 주사기 병」 확보`·`「김백조의 메이크업 상자」 확보`·`「장심사의 2억원 입금증」 확보`·`「정기자의 노트북」 확보` 가 뜨는 것을 확인. **`makeup_bag` 은 이 계정에서 이미 획득된 상태라 진입 때부터 숨겨져 있어** 안내 거리는 재지 못했다(같은 규격·같은 컴포넌트, 연습 씬 `Field_room_stay` 에서 0.90 m 확인) |
| 6 | 조력자 트리거 | **아니오 — 대사창이 화면에 보이지 않는다.** `room_stay_Trigger`(월드 (180, 0, 0))에 닿자 `Time.timeScale = 0`·플레이어 조작 꺼짐, 약 4초(대사 2개 × 2초) 뒤 풀림. 그 사이 화면에 켜진 TMP 문구 없음. 연결 3개가 모두 **프리팹 에셋**(`dialogueText` = `InterragationRoom.prefab`, `guideText` = `Text (TMP).prefab`, `nextUI` = `Door_M_open.prefab`, `scene.IsValid() = false`) — 씬 오버라이드로 고쳐져 있지 않다. 브레인 판단과 같다 |
| 7 | 다섯 방 순회 시간 | **70.4 초**(걸은 거리 211.3 m, 3.0 m/s). 경로: 시작 (−16, 0, 0) → 방마다 문 앞 복도 → 방 안 3.5 m → 방 안쪽 직사각형(문 쪽 4 m·안쪽 8 m, 폭 ±4 m) 한 바퀴 → 문 앞 복도 → 다음 방, 마지막에 시작점 복귀. 명세 6-1 추정 61초(182 m)보다 9초 길다 — 이 경로는 복도를 동쪽 끝(x 12)까지 갔다가 시작점(x −16)으로 돌아와 복도 구간이 56 m(추정 32 m)다. 방 구간만 보면 약 155 m · 52초 |
| 8 | 콘솔 | 에러 **0**. 분홍 재질 **0**(`Field` 아래 머티리얼 슬롯 199개 셰이더 확인) |
| 9 | 끝난 뒤 `git status` | `Assets/Sleepyeon/Prefab/` — 아래 |

### #9 김서연 프리팹

**두 번 떴다. 둘 다 커밋하지 않았다.**

1. 2단계 프리팹·씬 저장 직후 `git status` 에 `Door_M_open.prefab`(`CanvasGroup` 추가)·`InterragationRoom.prefab`(`guideText` 참조 끊김)이 떴다. 앞의 UNITY-237 Play(같은 에디터)에서 메모리상 더럽혀진 에셋이 저장 때 같이 써진 것으로 본다(명세 `Helper_Dialogue_AssetGuard.md` 1장과 같은 증상) → **`git restore`** 후 에셋 다시 읽음
2. #6 에서 트리거에 닿자 두 에셋이 다시 메모리상 더럽혀졌다(`EditorUtility.IsDirty = true`, `Door_M_open` 에 `CanvasGroup`). 디스크에 써지기 전에 `AssetDatabase.ImportAsset(ForceUpdate)` 로 디스크 내용으로 되돌렸다 → 이후 `git status` 에 뜨지 않음

조력자 결함 S2(`fix/helper-dialogue-asset-guard`)는 **아직 `origin/main` 에 머지되지 않았다**(명세 PR #306 만 머지됨).

## 6. git

- `AssetDatabase.GetDependencies(Field.prefab, Player_Field.prefab)` 의 `Assets/Assets/seo/` 의존 **31개 전부(+`.meta`) 이미 git 에 있다** — 이번에 새로 `git add -f` 한 것 **0개**(1단계와 같은 모듈만 썼다)
- `git diff --stat origin/main`:

```
Assets/Jeong/Prefabs/Field.prefab                  | 8698 ++++-----
Assets/Jeong/Scenes.meta                           |    8 +
Assets/Jeong/Scenes/FieldPractice.meta             |    8 +
Assets/Jeong/Scenes/FieldPractice/Field_room_*.unity (+.meta) × 5
Assets/Main/Main_Scene.unity                       |  650 +-
Docs/Reviews/2026-10-06_Integration_FieldStep2.md  (이 보고서)
```

- `.vscode/settings.json`·`ProjectSettings/ShaderGraphSettings.asset`·`Packages/*`·`.claude/settings.json` 은 담지 않았다

## 7. 사용자에게 부탁할 것 (3층, 머지 전 에디터 확인과 함께)

1. **연습 씬 하나에서 `E`** — 예: `Field_room_keep` Play → 문으로 들어가 샘플 앞에서 `E` → 콘솔에 `EvidenceState 가 준비되지 않아` **경고 한 줄**, 에러 0, 샘플이 사라지지 않는지
2. **`Main_Scene` 현장 걸어 보기** — 문 통로 0.95 m 를 지나는 느낌, 12 × 8 방 체감
3. **조명 밝기** — 방·복도 점광원(⚠3 미결, 1단계 값 그대로)이 어둡거나 밝지 않은지

## 8. 정리

- 이 라운드는 칩 세션 없음 — 보관 요청 없음
- PR 을 올린 뒤 메인 트리를 `main` 으로 되돌린다(머지는 사용자)
- **사용자 수동 삭제 요청 — 워크트리** (지우지 않았다, 커밋되지 않은 파일 0 확인)
  - `.claude/worktrees/docs-field`(앞 브레인, 다 썼다), `.claude/worktrees/docs-int-field`
  - UNITY-237 통합이 남긴 것: `.claude/worktrees/agent-a507098351a249c4a`(S2), `.claude/worktrees/agent-ae966f7e093c53123`(S3)
  - 237 지시서가 적은 `docs-forensics`·`agent-af54c8e24ef9bd071` 은 **이미 없다**
- 머지된 원격 `docs/*` 18개 삭제는 auto 분류기에 막혀 `Reviews/2026-10-06_Integration_InteractionHardening.md` 4장에 목록을 넘겼다

## 문서 영향

- `Docs/201_common.md` 3장 — `Field` 정본이 `Assets/Jeong/Prefabs/Field.prefab`, Field 구역 플레이어가 `Player_Field`(씬 이름 `Player (Field)`, (184, 0, 0)), `FieldPrompt` 가 이제 `Field.prefab` 안에 있어 씬 오버라이드가 아니다
- `Docs/Specs/Field_Structure.md` 7장(살릴 것 처리 완료: 증거 5개·`FieldUI`·`Player_Field` 교체), 11장(모의본 `Field_Mock.prefab`·`Assets/Sleepyeon/Prefab/Field.prefab` 은 씬에서 빠졌고 파일은 남음), ⚠6 순회 실측 **70.4 초 / 211 m**(경로 차이는 5장 #7), 5-1 "약 1.2 m" → 실측 약 0.95 m
- `Docs/Specs/Field_Structure.md` 5-0 — 연습 씬 자리 `Assets/Jeong/Scenes/FieldPractice/Field_<room_id>.unity` 가 생겼다
- `Docs/SUMMARY.md` 현장 상태 — 틀 완료(방 5·복도·샘플 5·연습 씬 5)
- Jira 반영용: **UNITY-235** — 틀 완료, 상태 전이는 브레인 판단
