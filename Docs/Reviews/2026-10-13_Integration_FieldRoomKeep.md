# 통합 보고: 현장 짐 보관소(room_keep) 꾸미기·증거 6개 배치

- 입력: `Docs/Integration/Integration_2026-10-13_FieldRoomKeep.md` (PR #402), 기준 그림 `Docs/Specs/images/Field_room_keep_Plan.png`
- 세션: `[통합] 현장 짐 보관소 꾸미기·증거 6개 배치`, 2026-10-13
- 대상 브랜치: `feat/field-room-keep` → **PR #409** (커밋 `5b19f0f`). seo 경로가 섞여 **사용자 직접 머지 대상**(바인딩 4절)
- 작업 보드 비대상, Jira 없음

## 1. 결과 요약

기준 그림 배치대로 `Assets/Jeong/Prefabs/Field.prefab` 의 `Room_room_keep` 아래에만 지었다(에디터, MCP 스크립트). 증거 6개는 소화기 하나만 노출이고 나머지 5개는 가구를 조작해야 나온다. Play 확인(2층) 다섯 항목을 모두 통과했고, 실서버 획득 6개 뒤 `/api/inventory/reset` 으로 시작 상태(획득 0개)로 되돌렸다.

사용자 확인(3층): **찾기 난이도는 "적당함"**. **분위기는 "더 어둡게" — 브레인에 넘김.** 어둡게 하는 값이 모두 이 방 밖에 있어서다(5장).

## 2. 쓴 에셋 (방 로컬 좌표, 방 중심 원점, x 동·z 북)

| 그림 | 오브젝트 | 에셋 | 위치·회전 |
|---|---|---|---|
| 사물함 줄 | `Furniture/Locker_W·M·E` | OPS `Lockers` ×3 | x −4.25 / −2.75 / −1.25, z 3.61, 회전 180 |
| 벤치 | `Furniture/Bench_W·E` | OPS `Lockers_bench` ×2 | x −3.75 / −2.2, z 2.08. 사물함 앞 통로 1.07 m(그림보다 조금 남쪽 — 0.9 m 통로 확보) |
| 옷장 | `Furniture/Closet` | OPS `Closet_A` | (2.5, 3.57), 회전 180 |
| 철제 선반·상자 | `Furniture/Shelf_N·S·SS` + `Props/Shelf*_Box*` | OPS `Shelf_metal_tall` ×3, `Storage_cardboard_box_C·D·E`, `Storage_cardboardbox`, `Storage_paperbag` | x −5.6, z 0.75 / −0.75 / −2.26, 회전 90 |
| 종이 상자 | `Props/Box_SW_1·1_Top·2` | OPS `Storage_cardboard_box_A·C·D` | (−4.2, −1.65), (−4.15, −2.6) |
| 탁자 + 빈 꽃병 받침 | `Furniture/Table`, `Props/Vase_Saucer` | Police `TableA`(+BoxCollider 추가), 받침은 단순 원판(지름 0.17, 새 재질) | 탁자 (5.4, 1.0) 회전 90, 받침 (5.38, 1.55) |
| 캐리어 2개 | `Furniture/Carrier_Big/Suitcase`, `Furniture/Carrier_Small` | 1890s `Suitcase_close_2`·`Suitcase_close`, 배율 2.2 | 큰 것 (3.6, −1.7) 눕힘, 작은 것 (5.48, −1.6) 세움 |
| 핏자국(캐리어 밑) | `Props/Blood_Stain`·`Blood_Drop_1·2` | 단순 원판 + 새 재질 | 큰 캐리어 밑. 가장자리가 살짝 비친다(밀어 볼 단서) |
| 피해자 가방(열린 채) | `Props/Victim_Handbag` | CSF `handbag_01`, 배율 0.4 | (1.35, −0.05). 가방 안 휴대폰 자식만 끔(피해자 휴대폰 증거와 헷갈리지 않게) |
| 폴리스 라인 | `Props/PoliceTape_Top·TornL·TornR` | CSF `crime_tape_short_01` | 문 복도 쪽 z −4.16. 위 1개는 높이 2.0(머리 위), 양옆 찢어진 2개는 문틀 쪽 — 통로를 막지 않는다(콜라이더 없음) |
| 천장등 | `Lighting/CeilingLamp_On·Off` | Police `CeilingLampB_On`·`_Off` | (0, 2.915, 0.3), (−3.3, 2.915, −1.2). 그림자 끔. 빛은 내지 않는다(메시만) |

- CSF(Crime Scene Forensics) 팩은 실물보다 약 2.5배 커서 0.4배로 썼다(휴대폰 원본 길이 0.37 m)
- **기준 그림에서 바꾼 것**: 받침 접시(1890s `Saucer`, 텍스처 44 MB) → 단순 원판, Police `Rack`·`BoxA~C`(약 40 MB) → 이미 쓰는 OPS 선반·상자. 그림의 "철제 선반·상자" 그대로이고 용량만 줄었다
- 정적 가구는 Batching Static 켬. 조작 가구(사물함 문 하나, 옷장 오른쪽 문, `Bench_E`, `Shelf_N`, `Carrier_Big` 전체)와 증거 6개는 static 0
- 김서연 조력자 트리거 `Room_room_keep/room_keep_Trigger` 는 손대지 않았다

## 3. 증거 6개

증거는 모두 `Room_room_keep` 직속(샘플 `fire_extinguisher` 를 복제), 루트 스케일 1·트리거 1.5 m·`promptUI`·`player` 비움·`hideWhenAcquired` 켬. 루트 위치가 트리거 중심이고 겉모습(`Visual`)은 자식으로 둔다.

| # | `itemId` | 루트(트리거 중심) | 겉모습 | 찾는 법 (`FieldInteractable`) |
|---|---|---|---|---|
| 1 | `fire_extinguisher` | (5.15, 0.75, −3.15) | Police `Extinguisher`, 메시는 구석 (5.68, 0, −3.70) | 노출 |
| 2 | `shoulder_girdle` | (−3.31, 0.75, 3.61) | 빨강 띠 2 + 흰 줄, 사물함 칸 안 옷걸이 봉에 V 자로 | `Locker_M/Locker_door_A` — "사물함 문 열기", Rotate (0, 100, 0), 0.35초 |
| 3 | `glass_chop` | (3.6, 0.75, −1.72) | 투명 조각 7 + 갈색 조각 2 + 갈색 앰플 목 1 | `Carrier_Big` — "캐리어 밀기", Move `Suitcase` → (0, 0, 0.6), 0.5초 |
| 4 | `victim_sp` | (−5.15, 0.75, 0.45) | CSF `phone_01 (smashed)` ×0.4, 선반 앞 가장자리에 반쯤 걸침 | `Shelf_N` — "선반 밑을 본다", None |
| 5 | `name_card` | (−1.95, 0.75, 2.08) | 흰 명함 + 빨강 로고 띠(단순 메시) | `Bench_E` — "벤치 밑을 본다", None |
| 6 | `dress` | (2.88, 0.75, 3.57) | 채연주 `Assets/Yeonju/Assets/Dress/3d-model.fbx` 참조 ×0.8, 옷걸이대 틀(`Component#*`)만 끔 — 옷걸이에 걸린 드레스·수영복 | `Closet/Closet_door_R` — "옷장 문 열기", Rotate (0, −100, 0), 0.4초 |

- 모든 `FieldInteractable`: `openOnce` 켬, `promptAfterOpen` 빈 문자열, `highlight` 켬·반경 4, `outlineMaterial` = `Assets/Jeong/Resources/FieldOutline.mat`
- 윤곽선이 문짝 하나만 감싸게 사물함·옷장은 **문 오브젝트에** 붙였다(사물함 한 칸·옷장 한쪽 문만 빛난다)
- **트리거 11개(가구 5 + 증거 6) 서로 겹침 0.** 모두 방 안쪽에 있고 복도(z < −4.10)·옆방(|x| > 6.02)으로 넘지 않는다 — 넘으면 벽 너머에서 줍게 된다

## 4. Play 확인 (2층, 에디터 메인 트리, 인스턴스 CrimeScene)

`GameFlowManager.GoField()` 로 들어갔다. 키 입력을 넣을 수 없어 `FieldInteractable.Operate()`·`EvidenceState.Acquire()` 를 메서드로 불렀다(`EvidencePickup` 의 E 처리와 같은 획득 경로). 플레이어는 CharacterController 로 옮겼다.

| # | 확인 | 결과 |
|---|---|---|
| 1 | 문에서 들어설 때 | **통과.** 기준 그림과 같은 배치(`top_final.png`). 소화기는 문 오른쪽 안쪽 구석에 보인다 |
| 2 | 증거 6개 | **통과.** 가구 5곳 모두 윤곽선 + "[E] 사물함 문 열기/옷장 문 열기/캐리어 밀기/선반 밑을 본다/벤치 밑을 본다" → 조작 뒤 증거가 켜지고 다가서면 "[E] 조사하기" → 실서버 획득 6개 모두 성공(`itemId` 일치), 획득한 증거는 꺼진다 |
| 3 | 동선 | **통과.** 복도(문 밖 0.8 m)에서 6곳 + 사물함 앞을 서쪽으로 돌아가는 길·서남 상자 사이까지 8개 경로를 3 m/s 로 실제 걸어 모두 도착(오차 ≤ 0.04 m), 높이 변화 0.001 m — 끼임·낙하 없음 |
| 4 | 콘솔·재질 | **통과.** 에러 0(경고는 기존 `HelperDialogueTrigger` 프리팹 에셋 참조·부검 아이콘뿐). 렌더러 120개 분홍 0·빈 재질 0·Missing 0 |
| 5 | 다른 방 | **통과.** 첫 저장 뒤 프리팹을 HEAD 와 객체 단위로 비교 — 바뀐 것은 `Room_room_keep` 자식과 샘플의 위치·`promptUI` 뿐. 이후 수정도 `Room_room_keep` 아래만 바꿨다(7장 막힌 명령 참고) |
| — | 서버 상태 복구 | 시작 획득 0개 → 확인 뒤 `EvidenceState.ResetAll()`(`/api/inventory/reset`) 성공, 다시 0개. reset 뒤 소화기만 다시 켜지고 숨긴 5개는 그대로 꺼져 있다(`EvidenceToast.startedHidden` 정상). `/use` 는 부르지 않았다 |

**발견(고치지 않음, 참고).** 증거가 켜지는 순간 플레이어 위치 점이 그 트리거 밖이면 안내가 바로 뜨지 않는다 — `EvidencePickup.OnEnable` 은 플레이어 **중심점**으로 판정하고, 캡슐이 트리거에 4~5 cm 만 걸친 상태에서는 물리 진입 이벤트도 오지 않았다. 한 걸음(약 10 cm) 다가서면 뜬다. 가구 트리거와 증거 트리거를 겹치지 않게 한 결과이고, 실제 플레이에서는 나타난 증거 쪽으로 다가가므로 문제로 보지 않았다.

## 5. 사용자 확인 (3층)

| 질문 | 답 |
|---|---|
| 들어설 때 범행 현장 분위기(어둡기·소품) | **"어둡게(B 쪽) — 브레인에 넘김"** |
| 찾기 난이도 | **"적당함"** |
| 20 MB 넘는 파일(`handbag_01_nm.png` 22.9 MB) | **"그대로 올림"** |

**분위기 — 왜 이 방에서 못 고치나 (브레인 판단 요청).** 짐 보관소는 자기 `Frame/Room_room_keep_Shell/Light_Room`(Point, 세기 3, 범위 10) 말고도 **그림자 없는 이웃 조명 4개**(복도 `Light_Corridor_0`, 대기실·숙소 `Light_Room`, 범위 10)가 **벽을 뚫고** 비추고, 씬 환경광(Skybox, 세기 1)이 크다. 셋 다 `Room_room_keep` 밖이고 둘은 현장 다섯 방 전체, 환경광은 씬 전체에 영향을 준다. Play 중 임시로 짐 보관소 `Light_Room` 3 → 1.5, 현장 조명 전부 그림자 Soft, 환경광 1 → 0.35 로 바꿔 찍은 것이 확인 그림 B 이고, 사용자가 이쪽을 골랐다(저장하지 않음, Play 종료로 원복). 그림자를 켤 때 천장등 메시가 빛을 가리지 않게 이번에 천장등 그림자는 꺼 두었다.

배치·조명 값의 즉석 조정은 없었다.

## 6. 스크린샷 (메인 트리 `Temp/Shots/FieldRoomKeep/`, git 밖)

- 사용자 확인용 한 장: `FieldRoomKeep_check.png` (기준 그림·위에서 본 결과·들어설 때 A/B·증거 ①~⑥, 이름표)
- Play: `play_01_enter.png`(들어설 때), `play_02_extinguisher.png`, `play_03_locker_prompt.png`(윤곽선·안내), `play_04_locker_open.png`, `play_05_locker_acquired.png`, `play_06_closet_open.png`, `play_07_bench_card.png`, `play_08_shelf_phone.png`, `play_09_carrier_glass.png`, `play_10_extinguisher_prompt.png`, `play_11_enter_now.png`, `play_12_enter_darker_example.png`
- 에디터 렌더: `top_final.png`(위에서, 숨긴 증거 켬), `c_*.png`(닫힌 상태), `o_*.png`(열린 상태), `c_corridor.png`(복도에서 본 폴리스 라인)

## 7. git

- 커밋 `5b19f0f` `[Design] 현장 짐 보관소 꾸미기·증거 6개 배치`, PR **#409**, 197 files
  - `Assets/Jeong/Prefabs/Field.prefab`
  - `Assets/Jeong/Materials/Field/` 재질 6개(`Field_Sash_Red`·`Field_Sash_White`·`Field_Glass_Clear`·`Field_Glass_Brown`·`Field_Blood`·`Field_Saucer`) + `.meta`, `Field.meta`
  - **`git add -f` seo 에셋 85개 + `.meta` 85 + 폴더 `.meta` 13 = 183개, 약 249 MB** (1890s 9·CSF 25·OPS 32·Police 19). 20 MB 초과 1개(`Crime Scene Forensics/Textures/handbag_01_nm.png` 22.9 MB, 사용자 승인)
  - `Main_Scene`·`Packages/*`·`ProjectSettings/`·`Server/`·팀원 폴더 파일 변경 없음. 채연주 드레스는 참조만
- 머지: seo 경로가 섞여 **사용자 직접 머지 대기**. 머지되면 통합이 메인 트리를 `git switch main` → `git pull --ff-only origin main` 으로 되돌린다
- 막힌 명령 1건: 마지막 저장 뒤 프리팹 재비교(임시 폴더 복사 + python 비교)가 권한에서 거부됨(`Permission to use Bash with command ... has been denied.`). 우회하지 않았다 — 같은 비교는 첫 저장 뒤 통과했고 이후 수정은 `Room_room_keep` 아래만 바꾸는 스크립트였다

## 문서 영향

- `Docs/Specs/Field_Structure.md`: `room_keep` 짐 보관소 **완료(2026-10-13, PR #409)·담당 정서윤**(팀원 연습 씬 단계 없이 `Assets/Jeong/Prefabs/Field.prefab` 의 `Room_room_keep` 에 바로 지음). 5-1 표의 샘플 `fire_extinguisher` 는 이제 방 가운데가 아니라 **동남쪽 구석**(루트 (5.15, 0.75, −3.15))
- `Docs/SUMMARY.md` 현장 행: 짐 보관소 꾸미기·증거 6개(노출 1·숨김 5) 완료
- 참고 사실(문서화 여부는 브레인 판단): 현장 방 조명은 그림자가 없어 **옆방·복도 조명이 벽을 뚫고 들어온다** — 방마다 분위기를 따로 잡으려면 현장 전체 조명(그림자·세기·환경광)을 먼저 정해야 한다(5장)

## 8. 정리

| 대상 | 결과 |
|---|---|
| 지난 라운드 워크트리 | **없음.** `git worktree list` 의 다른 것들(`brain-presentation-1013`, `intelligent-herschel-2f9667`, `keen-merkle-b78627`)은 지금 돌고 있는 세션의 것이라 손대지 않았다 |
| `docs-interrogation-room`(브레인), 이 세션 cwd `gracious-allen-502d40` | 지시대로 지우지 않음 |
| 로컬 `claude/admiring-bhaskara-e5732d` | 이 세션 시작 브랜치(main 에 포함됨) — `git branch -d` |
| `feat/field-room-keep` | 사용자 머지 뒤 원격·로컬 삭제 |

이번 라운드에는 S2·S3 칩 세션이 없어 보관 요청은 없다.
