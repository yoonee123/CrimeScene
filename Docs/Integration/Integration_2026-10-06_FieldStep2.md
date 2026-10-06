# 통합 지시: 현장 틀 2단계 — 남은 방 네 개, 씬 교체, 증거 샘플 5개 (UNITY-235)

- 대상 브랜치: **`feat/unity-235-field-step2`** — 머지할 선행 PR 이 없다. 이 지시서를 받은 통합 세션이 **UNITY-237(PR #296) 머지 뒤의 `origin/main`** 에서 직접 만든다
- 작성: `[브레인]` 세션, 2026-10-06
- 명세: `Docs/Specs/Field_Structure.md` (**4장 레이아웃·5-1 증거 샘플·7장 살릴 것·7-1·7-2 를 먼저 읽는다**). 도면: `Docs/Specs/Field_Layout.svg`
- 1단계 보고서: `Docs/Reviews/2026-10-06_Integration_FieldFirstRoom.md` — **3-3 모듈 피벗 표가 이 단계의 가장 중요한 참고다**
- Jira **UNITY-235**. **작업 보드 비대상**(통합 전용) — 전이 명령 없음
- 성격: **에디터 작업.** 코드 변경 없음, 서버 변경 없음. **씬이 바뀐다**
- **사용자가 메인 트리에서 에디터를 연다.** UnityMCP 연결은 세션 시작 때 확인한다

## 0. 선행 조건과 순서

1. **UNITY-237 통합이 먼저다**(`Integration_2026-10-06_InteractionHardening.md`). 237 명세가 "UNITY-235 전에 들어가야 한다" 고 정했다. 237 이 머지되지 않았으면 시작하지 않는다
2. 메인 트리를 `main` 으로 맞추고 `pull --ff-only` 뒤 브랜치를 만든다. 메인 트리의 `Packages/manifest.json`·`packages-lock.json`(MCP 줄)은 **커밋하지 않는다.** `.claude/settings.json` 로컬 변경이 남아 있으면 `origin/main` 과 같은 내용인지 보고, 다르면 손대지 말고 보고한다

## 편집 허용 파일

- `Assets/Jeong/Prefabs/Field.prefab`
- `Assets/Main/Main_Scene.unity` — `Field` 교체와 `Player (Field)` 교체, 아래 4장 연결만
- `git add -f` 로 올릴 `Assets/Assets/seo/` 의 **새로 쓰게 된 에셋만**(+ `.meta`)
- `Docs/Reviews/2026-10-06_Integration_FieldStep2.md` (보고서)
- 연습 씬 5개(4-1장) — `Assets/Jeong/Scenes/FieldPractice/`, 또는 사용자가 방 담당을 알려 주면 **그 팀원 폴더의 `Scenes/`**(팀원 폴더라 만들기 전에 사용자에게 확인)

`.cs`·`Server/`·팀원 폴더·`Assets/Jeong/Prefabs/Player_Field.prefab` 은 바꾸지 않는다. **`Assets/Sleepyeon/Prefab/Field.prefab` 은 지우지 않는다**(김서연 몫). `Field_Mock.prefab` 도 이번에는 지우지 않는다.

---

## 1. 남은 방 네 개와 복도 나머지 (`Field.prefab` 안)

좌표는 전부 `Field` 루트 기준 **로컬**이다(명세 4장 표). 방은 모두 **12 × 8 × 3**, 문은 **`W_6x_Door` 를 방 벽 가운데**에 둔다.

| 방 | 중심 | x 범위 | z 범위 | 문이 있는 벽(복도 쪽) |
|---|---|---|---|---|
| `room_stay` 대기실 | (−12, 0, 6) | −18 … −6 | 2 … 10 | 남(z 2), 1단계 완료 |
| `room_keep` 짐 보관소 | (0, 0, 6) | −6 … 6 | 2 … 10 | 남(z 2) |
| `room_lodging` 숙소 | (12, 0, 6) | 6 … 18 | 2 … 10 | 남(z 2) |
| `room_panel` 심사 사무실 | (−6, 0, −6) | −12 … 0 | −10 … −2 | **북(z −2)** |
| `room_press` 프레스룸 | (6, 0, −6) | 0 … 12 | −10 … −2 | **북(z −2)** |

**권장 방법 — 대기실 껍데기를 복제한다.** `Room_room_stay_Shell` 을 복제해 북쪽 두 방은 x 만 +12·+24 옮기고, 남쪽 두 방은 **방 중심 기준 Y 180 회전**해 문이 북쪽으로 오게 한다. 껍데기의 자식이 월드 절대 좌표로 놓여 있으면, 먼저 방 중심에 빈 부모를 만들어 그 아래로 넣은 뒤 복제·회전한다. 모듈 하나하나를 다시 놓는 것보다 피벗 실수가 없다(피벗은 1단계 보고서 3-3).

**복도 나머지(x −6 … 18)**

- 바닥·천장 `Floor_12x4` 를 2장씩 더해 36 m 를 채운다
- **북쪽 벽**(z 2, 복도 쪽 면): 짐 보관소·숙소 구간에 각각 `W_3x`+`W_6x_Door`+`W_3x`. 문 구멍이 방 쪽 문 구멍과 **같은 x**(0, 12)에 오게 한다
- **남쪽 벽**(z −2, 복도 쪽 면): x −18 … −12 와 12 … 18 은 막힌 벽(`W_6x`), −12 … 0 과 0 … 12 는 `W_3x`+`W_6x_Door`+`W_3x` 로 문 구멍을 x −6·6 에. 1단계의 x −18 … −6 남쪽 벽 `W_6x`×2 중 **x −12 … −6 쪽 한 장을 문 벽 조합으로 바꿔야 한다**(심사 사무실 문이 x −6)
- 동쪽 끝(x 18)을 `W_2x`×2 로 막는다. **`TempEndCap_E_A`·`_B` 는 지운다**
- 벽은 단면(두께 0.08)이다. 복도와 방이 공유하는 경계에는 **방 쪽 한 장 + 복도 쪽 한 장을 등 맞대어** 둔다. 이웃한 방끼리 맞닿는 경계(x −6·6, 북쪽; x 0, 남쪽)도 양쪽 방에서 보이므로 **두 장**이다
- 조명: 복도에 1단계와 같은 점광원을 x 0·12 에 더하고, 방마다 1단계와 같은 `Light_Room` 하나. 값은 1단계와 같게(⚠3 미결)
- 벽 콜라이더는 모듈 프리팹의 것을 그대로 쓴다

**가구는 놓지 않는다.**

## 2. 증거 23 → 샘플 5 (명세 5-1)

1. 방마다 아래 하나만 남기고 **나머지 18개는 지운다.** 새로 만들지 말고 기존 `EvidencePickup` 을 골라 남긴다(명세 7장)

   | 방 | 남길 것 |
   |---|---|
   | `room_keep` | `fire_extinguisher` |
   | `room_lodging` | `insulin` |
   | `room_stay` | `makeup_bag` |
   | `room_panel` | `deposit` |
   | `room_press` | `hong_notebook` |

2. 각 샘플을 그 방 `Room_room_*` 부모 아래 **로컬 (0, 0.5, 0)** 에 둔다
3. **샘플 루트의 스케일을 1 로 한다.** 트리거 `BoxCollider`(`isTrigger`) `size` = **(1.5, 1.5, 1.5)** → 월드 1.5 m. 보이는 임시 메시는 **자식** 0.4 큐브로 옮긴다(루트 스케일 1 을 지키기 위해서다 — 팀원이 이 샘플을 복제한다)
4. `itemId` 를 **명시적으로 채운다**(지금은 빈 값이라 오브젝트 이름을 쓴다 — 팀원이 복제하면 이름이 `insulin (1)` 이 된다). `hideWhenAcquired = true` 유지
5. `Room_room_*` 부모 이름은 그대로 둔다(나중에 팀원 방 프리팹이 그 자리에 들어간다)

## 3. 조력자 트리거 5개 — 옮기지 않는다

1단계 보고서 ⚠B: 다섯 개가 로컬 (−20, 0, 0) 에 겹쳐 있어 **새 틀에서는 걸어서 닿지 않는다.** 이번 단계에서도 **옮기지 않는다.** 이유: 이 트리거는 닿으면 화면을 멈추는데(`Time.timeScale = 0`), 대사창 참조가 **씬 오브젝트가 아니라 프리팹 에셋**이라 대사창이 화면에 뜨지 않는다(`Docs/Specs/Helper_Dialogue_AssetGuard.md` 1장). 지금 옮기면 방에 들어갈 때마다 아무 안내 없이 2~4초 멈춘다. 연결·위치는 김서연이 고친 뒤 넣는다.

**대신 하나만 확인한다**(4장 #6): 순간이동으로 트리거에 닿았을 때 대사창이 **실제로 화면에 보이는지**. 브레인의 판단(안 보인다)이 맞는지 에디터로 확인하는 것이다. 씬 오버라이드로 연결이 고쳐져 있을 수도 있다 — 텍스트로는 판단하지 않았다.

## 4. 씬 교체 (`Assets/Main/Main_Scene.unity`)

1단계 보고서 7장에 적힌 지금 씬의 `Field` 인스턴스 오버라이드 6건을 새 인스턴스에서 다시 건다.

1. **`FieldPrompt` 는 프리팹 안에 넣는다.** `Field.prefab` 의 `FieldUI` 에 `FieldPrompt` 를 붙이고 `root`·`label` = `EvidencePrompt`. **`EvidencePrompt` 의 고정 문구를 비운다**(안 비우면 "[E] [E] 조사하기"). 프리팹 안 참조라 씬 오버라이드가 필요 없어진다
2. 씬의 `Field`(`Assets/Sleepyeon/Prefab/Field.prefab` 인스턴스)를 **`Assets/Jeong/Prefabs/Field.prefab` 인스턴스로 교체**한다. 위치 (200, 0, 0), 이름 `Field`, 활성 상태는 지금 인스턴스와 같게
3. `Player (Field)` 를 **`Player_Field.prefab` 인스턴스로 교체**한다. 위치 = 명세 4장 시작점 로컬 (−16, 0, 0) → 월드 **(184, 0, 0)**, 동쪽을 본다. 지우기 전에 옛 `Player (Field)` 를 참조하는 컴포넌트를 에디터에서 찾아 전부 새 것으로 옮긴다
4. 다시 걸 연결
   - `GameFlowManager` Field 구역 `roots` → 새 `Field`, `player` → 새 플레이어
   - `EvidenceToast.pickupRoot` → 새 `Field`, `label` → 새 `EvidenceToastText`
5. 씬 diff 는 위 연결과 교체만이어야 한다. 잡음은 hunk 단위로 걸러 낸다

## 4-1. 팀원 연습 씬 5개 (명세 5-0, 2026-10-06 사용자 결정)

팀원은 프리팹이 아니라 **씬에서 직접 플레이하며** 방을 꾸민다. 방마다 연습 씬 `Field_<room_id>.unity` 를 하나씩 만든다. 자리는 위 편집 허용 파일 목록대로.

씬마다 들어가는 것:

1. `Field.prefab` 인스턴스, 위치 **(0, 0, 0)**(연습 씬에서는 원점에 둔다 — 방 좌표가 명세 4장 로컬 좌표와 같아져 팀원이 읽기 쉽다)
2. 그 인스턴스 안 **그 방의 `Room_room_*` 자리 표시를 끈다**(인스턴스 오버라이드. 샘플이 둘이 되지 않게)
3. 씬 최상위에 빈 오브젝트 **`Room_<room_id>`** — 위치 = 그 방 중심(명세 4장), 회전 0, 스케일 1. 그 아래에 **그 방의 증거 샘플 복사본**(2장 규격 그대로, 프리팹 연결은 풀어서)
4. `Player_Field.prefab` 인스턴스 — 그 방 문 앞 복도, 문을 본다
5. 조명은 틀 안의 것 그대로. 하늘·환경광은 `Main_Scene` 과 비슷하게
6. `EvidenceState`·`GameFlowManager` 는 넣지 않는다(명세 5-0 — 획득 경고 한 줄은 정상)

확인: 씬마다 Play → 문으로 들어가 샘플에 다가가면 "[E] 조사하기" 가 뜬다. `E` 를 누르면 `EvidenceState 가 준비되지 않아` 경고 **한 줄**, 에러 0. 이 결과를 보고서에 적는다.

## 5. Play 확인

`GameFlowManager.GoField()` 로 들어간다. 키 입력 자동화가 안 되면 1단계처럼 `CharacterController.Move`·`EvidenceState.Acquire` 직접 호출로 하고 그렇게 했다고 적는다. **실서버 `/use` 는 부르지 않는다.**

| # | 확인 | 기대 |
|---|---|---|
| 1 | 시작 위치 | (184, 0, 0) 복도 서쪽 끝, 동쪽을 본다 |
| 2 | 다섯 방 모두 드나들기 | 문틀에 끼지 않는다 |
| 3 | 벽·복도 끝 | 모두 막힌다. 빠져나간 곳 0 |
| 4 | 이음새 | 바닥·천장·벽 모서리 틈 없음, 등 맞댄 벽에서 z-fighting 없음 |
| 5 | 샘플 5개 | 각각 **약 1.2 m 앞**(트리거 1.5 m + 반경 0.3)에서 "[E] 조사하기"(중복 [E] 없음), 획득 → 토스트 문구까지 확인 |
| 6 | 조력자 트리거(3장) | 순간이동으로 하나만 닿아 본다. **대사창이 화면에 보이는가** — 예/아니오 |
| 7 | 다섯 방 순회 시간 | 시작점 → 다섯 방 각각 들어가 한 바퀴 → 복귀. 걸음 속도 3.0 으로 **몇 초**인지(명세 6-1 추정 61초 검증, ⚠6 제한 시간의 근거) |
| 8 | 콘솔 | 에러 0, 분홍 재질 0 |
| 9 | 끝난 뒤 `git status` | **`Assets/Sleepyeon/Prefab/` 이 뜨지 않는가.** 뜨면 `git restore` 하고 커밋하지 않으며, 뜬 파일을 보고한다(조력자 결함 S2 가 머지됐는지와 함께) |

## 6. git

- `AssetDatabase.GetDependencies` 로 `Field.prefab` 의존을 다시 뽑고, `Assets/Assets/seo/` 중 **git 에 아직 없는 것만** `.meta` 와 함께 `git add -f`(1단계에서 30개 올렸다 — 이번에 새로 느는 것만)
- `git diff --stat origin/main` 범위: `Assets/Jeong/Prefabs/Field.prefab`, `Assets/Main/Main_Scene.unity`, 연습 씬 5개, `Assets/Assets/seo/`(새로 쓴 것), 보고서
- 배치모드·에디터가 건드린 `.vscode/settings.json`·`ProjectSettings/ShaderGraphSettings.asset`·`Packages/*` 는 담지 않는다

## 7. PR — 사용자가 머지한다

- 제목 `[Feat] 현장 틀 2단계 — 방 다섯 개와 씬 교체 (UNITY-235)`
- **`Assets/Main` 과 `Assets/Assets/seo/` 가 섞이므로 사용자가 에디터에서 확인하고 직접 머지한다.** 통합은 머지하지 않는다(1단계 지시서의 "통합이 머지" 는 틀렸다)
- 본문에 5장 표, 특히 **#6 예/아니오와 #7 초**

## 8. 보고서

`Docs/Reviews/2026-10-06_Integration_FieldStep2.md` (날짜는 실제 작업일로)

- 1장: 새로 쓴 모듈과 수, 복제·회전 방법, 피벗 때문에 막힌 곳
- 2장: 남긴 샘플 5개, 지운 18개, 트리거 월드 크기
- 4장: 교체 전후 연결 표
- 5장 표 전부
- `## 문서 영향`: 예상 — `201_common.md` 3장(`Field` 정본이 `Assets/Jeong/Prefabs/Field.prefab`, Field 구역 플레이어 `Player_Field`), `Field_Structure.md` 7장·11장(모의본 처리)·⚠6(순회 실측), `SUMMARY.md` 현장 상태
- Jira 반영용: **UNITY-235** — 틀 완료. 상태 전이는 브레인이 판단한다

## 9. 정리

- 이 라운드는 칩 세션이 없다. 보관 요청 없음
- 통합 브랜치는 PR 을 올린 뒤 메인 트리를 `main` 으로 되돌린다(머지는 사용자)
- 넘겨받은 워크트리는 지우지 않고 보고서에 경로만 모은다 — `.claude/worktrees/docs-field`(앞 브레인, 다 썼다), `.claude/worktrees/docs-int-field`, UNITY-237 통합이 남긴 것
- 브레인에 결과 전송

## 10. 이번 단계에서 하지 않는 것

- 가구, 문짝, 라이트맵, 성능 최적화
- 조력자 트리거 이동·연결 수정(김서연)
- `Assets/Sleepyeon/Prefab/Field.prefab`·`Field_Mock.prefab` 삭제
- 제한 시간 구현(UNITY-97), 수첩 필터(UNITY-46)
- 빌드로 `Batching Static` 확인 — 이 단계 머지 뒤 브레인이 따로 지시한다
