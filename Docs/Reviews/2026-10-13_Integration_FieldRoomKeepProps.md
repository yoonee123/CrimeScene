# 통합 보고: 짐 보관소 소품 추가 · 현장 조명 그림자

- 입력: `Docs/Integration/Integration_2026-10-13_FieldRoomKeepProps.md` (PR #413). 앞 보고서 `Reviews/2026-10-13_Integration_FieldRoomKeep.md` 의 후속
- 세션: `[통합] 현장 짐 보관소 꾸미기·증거 6개 배치`(같은 세션에서 이어서), 2026-10-13
- 대상 브랜치: `feat/field-room-keep-props` → **PR #422** (커밋 `321a401`). seo 경로가 섞여 **사용자 직접 머지 대상**
- 작업 보드 비대상, Jira 없음

## 1. 결과 요약

- 소품 54개(프리팹 인스턴스)를 `Room_room_keep/Clutter` 에 더했다. **이미 git 에 있는 에셋만** 썼고, 새로 올린 것은 메시·프리팹 24개(0.56 MB)뿐이다. 텍스처는 하나도 늘지 않았다
- 현장 조명 8개 그림자 Soft, 짐 보관소 `Light_Room` 1.5. **씬 환경광은 바꾸지 않았다** — 사용자가 C 를 골랐다(4장). `Main_Scene` 변경 없음
- Play 확인 다섯 항목을 통과했다. 이번에는 실서버 획득을 하지 않았다(획득 0개 그대로, reset 불필요)

## 2. 더한 소품 (방 로컬 좌표, `Room_room_keep/Clutter`)

| 묶음 | 소품 (에셋) | 자리 |
|---|---|---|
| `Shelves` (21) | OPS `Storage_metal_box_A`·`Storage_cardboard_box_C·D·E`·`Storage_cardboardbox`·`Storage_paperbag`·`Folder_set`·`Folders_pile`·`Papers_pile`, 1890s `Suitcase_close`·`_close_2`(×1.6), CSF `crime_tape_roll_01`(×0.4) | 철제 선반 3개(x −5.6)의 판 높이 0.12/0.60/1.09/1.57/2.05/2.53. `Shelf_N` 바닥판은 z 0.9 이후만(휴대폰 자리 비움) |
| `LockerTops` (5) | 1890s `Suitcase_close_2`(×2.0), OPS 상자 C·A·D, `Storage_paperbag` | 사물함 셋 위(y 2.1) |
| `Floor` (19) | 1890s 캐리어 서기·눕기(×2.0~2.2) 북동 (4.6~5.4, 3.4~3.65)·가운데 북쪽 (1.15~1.75, 2.35~2.55), `Suitcase_Open`(×2.0) (0.55, 1.15), OPS 상자 동쪽 (5.5, −0.5)·서남 (−3.35, −2.45), `Storage_cardboard_box_open` 서남 구석 (−4.8, −3.42), 의자 Police `ChairA` ×2·OPS `Chair_wooden` 남쪽 벽 (−3.1~−1.55, −3.45), 탁자 의자 OPS `Chair_wooden` (4.55, 1.1), OPS `Paper_A·B·C` 바닥 | 동선(4장)과 옷장 오른쪽 문이 열리는 자리(x 3.2~4.1, z 2.4~3.4)를 비움 |
| `Floor/Empty_ClothesRack` (1) | 채연주 `Assets/Yeonju/Assets/Dress/3d-model.fbx` 참조 ×0.9 — **틀·옷걸이만 켬**(옷 끔), BoxCollider 추가 | 사물함과 옷장 사이 (0.6, 3.5) |
| `TableTop` (5) | CSF `eyeshadow_01`·`lipstick_01`·`keys_01`(×0.4), Police `Documents`·`CupA` | 탁자 위. 꽃병 받침 (5.38, 1.55) 둘레는 비움 |
| `Wall` (3) | Police `Clock`(동쪽 벽, 회전 180), OPS `Sign_exit_A`(문 위 안쪽), Police `VentilationB`(천장) | (5.84, 2.3, 1.0), (0, 2.55, −3.85), (2.5, 2.945, −1.5) |

- 모두 Batching Static 켬. 큰 소품(캐리어·상자·의자·옷걸이대)은 콜라이더가 있고 작은 소품은 팩 그대로
- 소품에 `FieldInteractable`·`EvidencePickup` 없음
- **쓰지 않은 것**: 1890s 새 소품(거울·옷걸이·병풍 등)은 하나마다 텍스처 약 44 MB 라 쓰지 않았다(지시서 "큰 새 에셋 피함"). Police `PosterA` 는 경찰서 표어("We Serve and Protect") 배너라 넣었다가 뺐다. 전신 거울은 맞는 가벼운 에셋이 없어 넣지 않았다

## 3. 조명 (전 → 후)

| 오브젝트 (`Field.prefab` `Frame/`) | 세기 | 그림자 |
|---|---|---|
| `Room_room_keep_Shell/Light_Room` | 3 → **1.5** | None → **Soft** |
| `Room_room_stay·lodging·panel·press_Shell/Light_Room` | 3 (그대로) | None → **Soft** |
| `Corridor_West/Light_Corridor`, `Corridor_East/Light_Corridor_0·_12` | 3 (그대로) | None → **Soft** |

- 그림자 해상도·바이어스는 기본값 그대로(`FromQualitySettings`, bias 0.05, normal 0.4, near 0.2). URP 에셋(`URP-HighFidelity`)은 추가 조명 그림자를 이미 지원해(Per Pixel, 아틀라스 4096, Soft) **바꾸지 않았다**
- 천장등 메시 그림자는 앞 라운드에서 꺼 두었다
- **씬 환경광(Skybox, 세기 1)은 그대로.** 사용자 선택(4장)

## 4. Play 확인 (2층, 에디터 메인 트리, 인스턴스 CrimeScene)

| # | 확인 | 결과 |
|---|---|---|
| 1 | 들어설 때 | **통과.** 허전함이 줄었고(`final_enter_C.png`) 증거·조작 가구를 가리는 소품이 없다. 소화기는 문 오른쪽 안쪽 구석 그대로(그쪽에 소품 없음) |
| 2 | 동선 | **통과.** 문 밖에서 소화기·캐리어·옷장·사물함(동쪽·서쪽 돌아)·벤치·선반·탁자 앞까지 8경로를 3 m/s 로 걸어 모두 도착. 처음 배치에서 "탁자 앞" 길이 열린 캐리어 소품을 밟고 넘어(높이 0.31 m) 그 소품을 가운데 북쪽으로 옮겼다. 옷장 오른쪽 문이 열리는 자리에 소품 콜라이더 0 |
| 3 | 조명 | **통과.** 짐 보관소 조명을 끄고 환경광을 0 으로 둔 시험(`p_leak_test_ambient0_keepoff.png`)에서 방이 까맣고 **열린 문으로 들어오는 복도 빛만** 남는다 — 벽을 뚫던 빛이 막혔다. 남은 밝기는 대부분 씬 환경광이다(방 조명을 꺼도 거의 그대로, `p_leak_test_keeplight_off.png`). C 밝기에서 선반 밑 휴대폰·캐리어 밑 유리 조각이 서서 보인다 |
| 4 | 다른 구역 | 환경광을 바꾸지 않아 해당 없음. 사용자 판단용으로 오프닝 사무실·심문실을 환경광 1 / 0.35 로 찍어 보였다(Play 임시값, 저장 안 함) |
| 5 | 콘솔·재질·프레임 | **통과.** 에러 0, 렌더러 222개 분홍 0·빈 재질 0·Missing 0. 프레임(에디터, 현장 구역, 3초 평균) **그림자 끔 5.0 ms → 켬 9.2 ms**(약 200 → 108 fps), 배치 약 1,600 → 2,900 |

## 5. 사용자 확인 (3층)

| 질문 | 답 |
|---|---|
| 짐 보관소가 이제 허전하지 않은가 | **"이제 됐다"** |
| 어둡기 — C(그림자 + 방 조명 1.5, 환경광 그대로) / B(C + 환경광 0.35) | **C** |

B 를 고르지 않은 이유(사용자에게 보인 것): 환경광 0.35 는 오프닝 사무실이 눈에 띄게 어두워지고 심문실도 조금 어두워진다. 짐 보관소에서는 선반 밑 휴대폰이 어두운 바닥에 묻혀 잘 안 보인다. 값 즉석 조정은 없었다.

## 6. 스크린샷 (메인 트리 `Temp/Shots/FieldRoomKeepProps/`, git 밖)

- 사용자 확인용 한 장: `FieldRoomKeepProps_check.png`(전·후 C·후 B, 소품 예, 휴대폰 C/B, 오프닝·심문실 환경광 1/0.35, 이름표)
- Play: `final_enter_C.png`, `final_enter_B.png`, `p_enter_shadow15.png`, `p_leak_test_keeplight_off.png`, `p_leak_test_ambient0_keepoff.png`, `p_B_phone.png`, `p_C_phone.png`, `p_B_glass.png`, `p_opening_amb1/035.png`, `p_interro_amb1/035.png`
- 에디터 렌더: `e_*.png`, `e2_*.png`(소품 배치 확인), `e_top.png`(위에서)

## 7. git

- 커밋 `321a401` `[Design] 짐 보관소 소품 추가·현장 조명 그림자`, PR **#422**, 49 files
  - `Assets/Jeong/Prefabs/Field.prefab`
  - **`git add -f` seo 메시·프리팹 24개 + `.meta` 24 = 48개, 0.56 MB.** 새 폴더 `.meta` 없음. 20 MB 넘는 파일 없음
  - `Main_Scene`·`Packages/*`·`ProjectSettings/`·`Server/`·팀원 폴더 파일 변경 없음. 채연주 Dress 는 참조만
- 머지: seo 경로가 섞여 **사용자 직접 머지 대기**. 머지되면 통합이 메인 트리를 `main` 으로 되돌린다

**반복되는 잡음 (브레인 판단 요청).** 앞 PR #409 로 올린 CSF 재질 4개(`Crime Scene Forensics/Models/Materials/crime_tape_01·handbag_01·phone_01·phone_02.mat`)에 Unity(URP)가 가져오기 때마다 재질 버전 표시 블록(`MonoBehaviour` … `version: 7`, 13줄)을 붙여 다시 저장한다. 이 라운드에서 두 번 생겨 두 번 다 `git restore` 했다(seo 원본 변경이라 범위 밖). 메인 트리를 여는 다음 통합에서도 또 생긴다. 버전 표시만 담은 작은 커밋으로 한 번 올리면 멈춘다 — 올릴지 브레인이 정해 달라.

## 문서 영향

- `Docs/Specs/Field_Structure.md`
  - 4장(또는 조명 언급 자리): **현장 조명(`Light_Room`·`Light_Corridor*`)은 그림자 Soft**(2026-10-13, PR #422). 그전에는 그림자가 없어 옆방·복도 빛이 벽을 뚫었다. 방 밝기의 대부분은 씬 환경광(Skybox 1)이라 방 조명만으로는 크게 어두워지지 않는다
  - 짐 보관소 `Light_Room` 세기는 **1.5**(다른 방은 3)
  - 12장 ⚠3 "추가 조명": 그림자 켠 점광원 8개로 에디터 프레임 약 5 → 9 ms. 팀원이 방에 실시간 조명을 더하면 그만큼 그림자 비용이 붙는다는 판단 근거로 쓸 수 있다
- `Docs/SUMMARY.md` 현장 행: 짐 보관소 소품 추가 완료

## 8. 정리

| 대상 | 결과 |
|---|---|
| 지난 라운드 워크트리 | 없음. `brain-presentation-1013`·`intelligent-herschel-2f9667`·`keen-merkle-b78627` 는 지금 라운드 세션 것이라 손대지 않음 |
| `docs-interrogation-room`, 이 세션 cwd `gracious-allen-502d40` | 지우지 않음(다음 라운드 정리 목록) |
| `feat/field-room-keep-props` | 사용자 머지 뒤 원격·로컬 삭제 |

칩 세션이 없어 보관 요청은 없다.
