# 통합 보고: 현장 방 문 다섯 + 미끼 가구 더 + 진입 안내 5줄 (UNITY-258)

- 입력: `Docs/Integration/Integration_2026-10-15_FieldRoomDoor.md`(origin/main)
- 세션: `[통합] 현장 방 문 (UNITY-258)`, 2026-10-15, 메인 트리 `C:/Unity/Workspace/CrimeScene` + 에디터(UnityMCP 인스턴스 **CrimeScene**)
- 대상: 코드 PR **#479** `feat/unity-258-room-door`(검증 head `6c0e1a1`) → 씬 PR **#505** `feat/field-room-door-scene`
- Jira **UNITY-258**. 작업 보드: 착수 때 `INTEGRATION_READY`, 씬 PR 머지 뒤 `INTEGRATED`

## 1. 머지·PR

| PR | 내용 | 결과 |
|---|---|---|
| #479 | `RoomDoor`·`FieldRoomTimer`·`FieldAim` + S2 보고서·시나리오 사본(6 files +1264 −25) | **사용자 GitHub 직접 머지 `7b21e82`**(2026-10-15T01:57:43Z). 둘째 부모 = 검증 head `6c0e1a1`, 범위 S3 보고서 1장과 같음 확인 |
| #505 | `Field.prefab` 1 file — 배치 `4f95b0a` + 사용자 확정값 `28d9e89` | 사용자 채팅 승인 → Claude 머지 **`cabdb97`**(9장) |

- 착수 조건 셋: ① UNITY-258 VERIFIED ② 원격 head `6c0e1a1` ③ 메인 트리 `main` `7c7ab3f`·깨끗(`Packages/*` MCP 줄만), Play 아님 — 모두 확인
- #479 머지 전: `feat/unity-258-room-door` 를 잡은 워크트리 없음(S2 워크트리는 detached), 최신 main 과 `merge-tree` 충돌 없음
- **#479 를 Claude 가 머지하지 못한 이유**: 사용자 채팅 승인("ㅇㅇ", 이어서 "PR 479 머지 승인") 뒤 `gh pr merge 479 --merge --delete-branch --admin` 이 두 번 모두 auto mode 분류기에 막혔다 — `Permission for this action was denied by the Claude Code auto mode classifier. Reason: [Merge Without Review].` 우회하지 않고 사용자에게 직접 머지를 부탁했다(웹에서는 룰셋 때문에 bypass 체크박스가 필요). 웹 머지 때 원격 브랜치는 남아 정리에서 지웠다(9장)
- 머지 뒤 첫 새로 고침에서 에디터에 `The open scene(s) have been modified externally` 대화 상자(Reload/Ignore)가 떠 메인 루프가 멈춰 있었다(FC ONLINE 창에 가려 보이지 않음, Unity 창 최소화). 열린 Login 씬은 저장 안 된 변경이 없고 디스크가 git 과 같아 **Reload** 로 닫았다 → 컴파일 성공·MCP 재연결

## 2. 방 문 다섯 (`Field/RoomDoors/Door_<방>`)

구조(문마다 같음): `Door_<방>`(`RoomDoor`, 켜짐) ─ `Visual`(0.722배) ─ `Frame`(문틀 메시, BatchingStatic) · `Leaf`(**경첩 부모 = `leaf`**, 닫힌 모양으로 저장) ─ `LeafMesh` / `Blocker` / `ExitArea`. 메시는 사무실·현장 출구 문과 같은 `Door_1.fbx`(`Cube.000` 문틀·`Cube.002` 문짝, 재질 `Door_1_1`), 실척 1.09 × 2.30 m. fbx 에 콜라이더 없음, 추가 콜라이더도 없음(문짝·문틀). `blocker`·`exitArea` 는 `leaf` 아래가 아니다(S3 4장).

- **여는 방향: 모두 복도 쪽(바깥)**, 경첩은 방 표지판(문 오른쪽 x +0.85) 반대편인 서쪽. 들어설 때 등 뒤에서 닫히고, 일찍 나가기로 열릴 때 문 앞에 선 플레이어 반대쪽으로 열려 문짝이 몸을 지나가지 않는다. 열린 문짝은 벽에 직각으로 복도 쪽 약 1 m(복도 폭 4 m)
- 좌표는 현장(`Field`) 로컬

| 방 | 문간 | `leaf` 경첩 | `openAngle` | 문틀 중심 | 열린 문짝 자리 | `Blocker`(BoxCollider 솔리드, 시작 꺼짐) | `ExitArea`(트리거, Ignore Raycast) |
|---|---|---|---|---|---|---|---|
| 대기실 `room_stay` | (−12, +2) 북 | (−12.496, 0, 1.882) | +90 | (−12, 1.15, 2.00) | x −12.50~−12.41, z 0.91~1.88 | 중심 (−12, 1.15, 2.0), 0.95 × 2.3 × 0.4 | 중심 (−12, 1.0, 2.65), 1 × 2 × 1 |
| 짐 보관소 `room_keep` | (0, +2) 북 | (−0.496, 0, 1.882) | +90 | (0, 1.15, 2.00) | x −0.50~−0.41, z 0.91~1.88 | (0, 1.15, 2.0) 같음 | (0, 1.0, 2.65) 같음 |
| 숙소 `room_lodging` | (12, +2) 북 | (11.504, 0, 1.882) | +90 | (12, 1.15, 2.00) | x 11.50~11.59, z 0.91~1.88 | (12, 1.15, 2.0) 같음 | (12, 1.0, 2.65) 같음 |
| 심사 사무실 `room_panel` | (−6, −2) 남 | (−6.477, 0, −1.882) | −90 | (−6, 1.15, −2.00) | x −6.48~−6.40, z −1.88~−0.91 | (−6, 1.15, −2.0) 같음 | (−6, 1.0, −2.65) 같음 |
| 프레스룸 `room_press` | (6, −2) 남 | (5.523, 0, −1.882) | −90 | (6, 1.15, −2.00) | x 5.52~5.61, z −1.88~−0.91 | (6, 1.15, −2.0) 같음 | (6, 1.0, −2.65) 같음 |

- **S3 F1 조건**: 막이 중심 = 벽선(±2), 방 쪽 면 ±2.2(북 ≥ 1.77 / 남 ≤ −1.77 충족) — 기존 `doorBlocker` 와 같은 자리·크기. `ExitArea` z ±2.15~3.15 는 방 `area`(±2.15~9.85) 안이고, 닫힌 문에 붙은 몸 가운데(±2.58 실측)를 덮는다. `area` 는 바꾸지 않았다
- `RoomDoor` 나머지 값은 코드 기본값(`closeClearance` 0.1, 문구 ⚠2, `confirmWindow` 3, `player` 비움). `moveSeconds` 는 3층 사용자 확정값 0.4167(4장)
- `FieldRoomTimer.rooms[0..4].door` ← 위 다섯. `doorBlocker`·`exitPoint` 는 그대로(폴백). 새 인스펙터 값 `roomEndedDoorFormat`·`roomLeftFormat` 은 코드 기본값이 처음 직렬화됐다
- 겹침 검사: 열린 문짝 자리·방 안쪽 문 앞·복도 쪽 문 앞에 걸리는 것은 문간 벽 조각(경계 상자만 겹침)·꺼진 `doorBlocker`·꺼진 조력자 트리거뿐. **예외: 짐 보관소 복도 쪽 폴리스 테이프**(z 1.84 평면 소품) — 열린 문짝이 윗줄·왼쪽 조각을 뚫었다 → 브레인 판단 C(3층에서 사용자) → 사용자 "옮겨줘" → 4장

## 3. 미끼 가구 — 방마다 3 → 5

모두 `FieldInteractable`(움직이는 부품에 직접), 트리거 BoxCollider 추가(몸이 설 자리), `revealTargets` 비움, `promptAfterOpen` 빈 문자열, `openOnce` 켬, **`highlight` false**, `outlineMaterial` 은 기존과 같은 `FieldOutline`. 움직이는 부품만 static 0. 값은 같은 종류의 기존 미끼와 같게.

| 방 | 미끼 | 부품 | 문구 · 움직임 | 트리거(현장 로컬 중심, 크기) |
|---|---|---|---|---|
| 짐 보관소 | 가운데 사물함 오른쪽 끝 문 | `Furniture/Locker_M/Locker_door_D` | `사물함 문 열기` · Rotate (0, −100, 0) 0.35초 | (−2.19, 1.0, 8.60), 0.62 × 2.0 × 0.48 |
| 짐 보관소 | 서쪽 선반 가운데 칸 상자 | `Props/ShelfN_Box_2` | `상자 꺼내기` · Move 방 쪽 0.2 m 0.35초 | (−4.95, 1.0, 6.40), 0.6 × 2.0 × 0.7 |
| 심사 사무실 | 보드 아래 낮은 장 윗서랍 | `Clutter/Board_Cabinet_N/Table_cabinet_A_drawer_Top`(이름 바꿈) | `서랍 열기` · Move 0.3 m 0.35초 | (−1.37, 1.0, −5.66), 0.6 × 2.0 × 0.7 |
| 심사 사무실 | 서랍장 맨 아래 서랍 | `Clutter/North_Dresser/Dresser_B_drawer_Bottom`(이름 바꿈) | `서랍 열기` · Move 0.25 m 0.35초 | (−3.40, 1.0, −3.01), 1.0 × 2.0 × 0.6 |

- 짐 보관소 미끼: 서쪽 사물함 문 A · 동쪽 사물함 문 D · 작은 캐리어 · **가운데 사물함 문 D · 선반 상자** = 5. 심사 사무실: 서류 캐비닛 오른쪽 문 · 서랍장 윗서랍 · 서쪽 끝 진열장 서랍 · **낮은 장 윗서랍 · 서랍장 맨 아래 서랍** = 5
- 상자는 반 넘게 빼면 떨어질 듯 보여 0.2 m(상자 깊이 0.4 m 중 0.15 m 가 선반 밖)
- **쓰지 않은 후보**
  - 서류 캐비닛 왼쪽 문: 열면(+100°) 문짝 끝이 바로 앞 `North_Chair_2`(x −1.57~−0.99, z −2.81~−2.19)를 관통한다(40° 넘게 열면 겹침)
  - **서랍장 가운데 서랍**(처음 넣었다가 뺌): 점 에임은 렌더러 경계를 `boundsPadding` 0.05 만큼 넓혀 가장 가까운 대상을 고른다. 서서 내려다보면 바로 위 기존 미끼(윗서랍)의 넓힌 경계가 가운데 서랍 앞면 위쪽을 가려, 앞면 가운데를 겨누면 윗서랍이 잡히고 E 가 윗서랍으로 간다(앞면 아래쪽 y 0.32 를 겨누거나 한 걸음 물러서면 잡힘 — `12_panel_dresser_mid_aim_conflict.jpg`). 맨 아래 서랍은 Play 에서 임시로 붙여 앞면이 바로 잡히는 것을 확인한 뒤 바꿨다. **위아래로 붙은 두 부품을 둘 다 대상으로 두면 아래 것이 잡히기 어렵다** — 배치 요령으로 남긴다
- 동선: 짐 보관소 사물함 앞은 높이 0.45 m 벤치(z 7.90~8.26) 뒤 통로(폭 1.09 m)로, 벤치 동쪽 끝(x −1.2)으로 돌아 들어가면 닿는다(기존 사물함 증거·미끼와 같은 길). 다른 셋은 막힘 없음
- 트리거 겹침: 켜진 트리거 31개(`Area_*` 제외) 중 겹치는 쌍은 서랍장 윗서랍 × 맨 아래 서랍(같은 서랍장 앞, 에임이 고름 — 둘 다 따로 잡히는 것 확인)과 기존 `FieldEntryGuide` 두 상자가 맞닿은 것뿐

## 4. 진입 안내 5줄 (`Field/FieldEntryGuide` `messages`)

1. `현장에 도착했다. 조사할 방은 다섯 곳.`
2. `방에 들어가면 문이 닫히고, 2분이 지나야 열린다.`
3. `증거를 다 찾았으면 문 앞에서 E 를 두 번 눌러 먼저 나올 수 있다.`
4. `제한 시간 안에 최대한 많은 증거를 찾아라.`
5. `수사를 마치면 복도 서쪽 끝 문으로 심문실에 간다.`

## 5. 2층 확인 (통합 혼자, 에디터 `Main_Scene` Play)

방법: `GameFlowManager.GoField()` 로 현장에 들어가, `EditorApplication.update` 에 올린 실행기로 프레임마다 `CharacterController.Move`(3 m/s, 앉은 채는 1.5 m/s)로 걸었다. 감시기가 문 열림·방 상태·안내·알림·진입 안내 문구가 바뀌는 순간을 위치와 함께 기록했다. **E 는 키를 넣을 수 없어** `RoomDoor.Update` 와 같은 순서로 대신했다(첫 E → `confirming`·`confirmUntil`, 둘째 E → `confirming` 끔 + `ExitRequested`). 앉기는 `PlayerController.crouchToggled`, 가구 조작은 `FieldInteractable.Operate()`, 시간은 검증 메뉴 메서드. 에임은 플레이어 방향·카메라 각도를 대상에 맞춘 뒤 `FieldAim` 포커스·점·`FieldPrompt` 를 읽었다. 파일·씬은 만들거나 저장하지 않았다.

| # | 확인 | 결과 |
|---|---|---|
| 1 | 방에 들어섬(다섯 방) | **통과.** 다섯 방 모두 `area` 경계(±2.17~2.20)에서 타이머가 켜지고, 몸이 z ±2.62~2.66 에서 닫히기 시작(막이 면 2.2 + 여유 0.1 + 반지름 0.3), 닫힌 뒤 `01:59`(흰색) |
| 2 | **문간마다 닫힌 문에 등 대고 뒤로 걷기**(선 채 1.5초 + 앉은 채 1.5초) | **통과.** 다섯 문 모두 몸이 z ±2.58 에서 멈춤(`area` 경계 ±2.15 안쪽), 문은 닫힌 채·방은 진행 중·시간 계속 줄어듦, 다시 앞으로 걸으면 움직임(끼임 없음) |
| 3 | 닫힌 문 앞(안쪽) 일찍 나가기 | **통과.** 문 앞 약 z ±3.1 부터 `방에서 나가기 [E]` → E → `한 번 더 누르면 나가기 — 이 방 조사는 끝 [E]` → E → 끝남·문 열림, 알림 `<방> 조사를 마쳤습니다 — 문으로 나가세요`, 타이머 `00:00` 빨강, 잠김. 대기실·숙소·심사 사무실·짐 보관소(다시 하기 뒤)에서 |
| 4 | 끝난 방에서 나감 | **통과.** `area` 밖(±2.11~2.13)에서 타이머 숨김·잠김 풂, 몸이 문간을 벗어난 z ±1.37~1.38 에서 다 씀·닫힘(대기실·짐 보관소·숙소·심사 사무실). 다시 들어가려 걸으면 z ±1.42 에서 막힘(대기실·숙소·심사 사무실) |
| 5 | `검증: 지금 방 남은 시간 5초로`(짐 보관소) | **통과.** 0 → 끝남·문 열림, `00:00` 빨강, 알림 `짐 보관소 조사 시간이 끝났습니다 — 문으로 나가세요`. **같은 증거 사물함 문 A 를 가리켜도** 진행 중에는 포커스·`사물함 문 열기 [E]`, 끝난 뒤에는 포커스 없음·점 숨김. 걸어 나가면 다 씀·닫힘 |
| 6 | 다섯째 방(프레스룸) 끝 | **통과.** E 두 번 → 알림 `모든 방 조사를 마쳤습니다` → 심문실(현장 떠남). 그동안 프레스룸 문이 한 번도 열리지 않음(감시기 기록에 `opening` 없음) |
| 7 | 다시 하기 → 현장 | **통과.** `SceneManager.LoadScene`(`GameRestart` 와 같은 씬 재로드, 서버 초기화는 안 부름) → 현장: 문 다섯 모두 열림(±90°)·막이 꺼짐·모든 방 진행 중 120초, 첫 걸음에 진입 안내 5줄이 2초 간격으로 한 번(`timeScale` 0 → 끝나면 1) |
| 8 | 미끼 가구 | **통과.** 새 넷 모두 가리키면 포커스가 그 부품·안내(`사물함 문 열기 [E]`·`상자 꺼내기 [E]`·`서랍 열기 [E]`) → 조작하면 정해진 회전·위치(사물함 260°, 상자 x −5.40, 낮은 장 z 0.989, 맨 아래 서랍 z 0.409), 드러남 0·윤곽선 자식 0·static 아님. 증거 가구(사물함 문 A·선반 밑)는 그대로 포커스 |
| 9 | 조력자 안내·앉기·점 에임·출구 문 | **통과.** 진입 안내(위 7), 앉기(`allowCrouch` 켜짐, 문간 시험에 사용), 점 에임(위 5·8), 현장 출구 문 앞 `수사 마치고 심문실로 [E]` |
| 10 | 콘솔 | **통과.** 에러 0. 경고 `CharacterController.Move called on inactive controller` 는 스택이 시험 코드(`MCPDynamicCode`)로, 안내 중 꺼진 컨트롤러를 시험 코드가 움직이려 한 것 — 게임 코드 아님 |
| — | 서버 | 2층에서 획득·`/use` 없음. 3층 뒤 `EvidenceState` 획득 0개 확인 → 초기화 불필요 |
| — | 3층 값 확인 | 문 닫힘 0.41초·열림 0.42초(전 0.5초), 복도에서 본 열린 짐 보관소 문과 테이프 겹침 없음, 에러 0 |

- `Main_Scene` 은 Play 뒤에도 dirty 가 아니었고 저장하지 않았다. Play 시험은 활성 씬 `Main_Scene` 에서, 사용자 확인 전에는 활성 씬을 `Login` 으로 되돌렸다

## 6. 3층 — 사용자 답·확정값

에디터를 Login 씬으로 두고 "이것만 봐 주세요" 셋(방 문 — 느낌·속도·각도·안내 문구, 짐 보관소 테이프 / 진입 안내 5줄 / 미끼 방마다 5개)을 부탁했다.

| 질문 | 답 |
|---|---|
| 방 문(⚠1 90°·0.5초, 안내 문구 ⚠2·⚠3) | **"문 속도 1.2배 빠르게"** → 그 자리에서 반영. 각도·문구는 지적 없음 |
| 짐 보관소 테이프가 열린 문짝을 뚫어 보이는 것 | **"테이프는 옮겨줘"** → 브레인이 이번 라운드에 `PoliceTape_*` 셋의 배치 값만 허용 → 반영 |
| 진입 안내 5줄(⚠2) | 지적 없음 |
| 미끼 방마다 5개(⚠1) | 지적 없음 |

**사용자 확정값** — 검증된 배치 커밋 `4f95b0a` 뒤에 값만 담은 별도 커밋 **`28d9e89`** 로 더했다(S3 생략, 지시서 4장·홈 규약 4장 D)

| 파일 | 값 | 전 | 후 |
|---|---|---|---|
| `Field.prefab` | `RoomDoors/Door_*` 다섯 `RoomDoor.moveSeconds` | 0.5 | **0.4167**(1.2배 빠르게, 각도 90 그대로) |
| `Field.prefab` | `Room_room_keep/Props/PoliceTape_Top` localScale.x · localPosition.x | 0.3 · 0 (x −0.62~0.62) | **0.242 · 0.119** (x −0.38~0.62) |
| `Field.prefab` | `Room_room_keep/Props/PoliceTape_TornL` localPosition.x | −0.42 (x −0.53~−0.32) | **−0.25** (x −0.36~−0.15) |

- 테이프: **브레인이 허용 범위를 넓힘(2026-10-15)** — `Field.prefab` 의 `Room_room_keep/Props/PoliceTape_Top`·`TornL`·`TornR` 의 위치·크기(Transform)만, 에디터로. 브레인 판단은 처음 C(3층에서 사용자) → 뒤 메시지에서 B(바깥 열기 유지 + 테이프 조정)로, 사용자 답("옮겨줘")과 같은 결과다
- 지우거나 새로 만들지 않았다(Transform 값만, `TornR` 은 그대로). 테이프는 모두 z 1.84 평면·콜라이더 0 그대로라 닫힌 문 앞(문짝 면 z 1.882 보다 4 cm 앞)·문간 통로(0.9 m, 솔리드 콜라이더 0)는 바뀌지 않았다. 열린 문짝(x −0.50~−0.41)과 윗줄은 3 cm, 왼쪽 조각은 6 cm 떨어진다(`13_keep_tape_moved.jpg`)

## 7. 발견·메모

- **분류기**: auto mode 에서 `gh pr merge` 가 `[Merge Without Review]` 로 막혀 사용자 채팅 승인만으로는 Claude 가 머지할 수 없었다(두 번). 이 라운드는 사용자가 직접 머지
- **에디터 멈춤**: 바깥에서 씬 파일이 바뀐 뒤 새로 고침하면 `modified externally` 대화 상자가 떠 에디터 메인 루프가 멈춘다. 창이 다른 프로그램(전체 화면 게임)에 가리거나 최소화돼 있으면 사용자도 못 본다 → MCP ping 무응답이면 `EnumWindows` 로 Unity 프로세스의 대화 상자(`#32770`)부터 찾는다
- **점 에임 위아래 대상**: 3장. 위아래로 붙은 서랍 둘을 모두 대상으로 두면 아래 것은 앞면 아래쪽만 잡힌다

## 8. 스크린샷 (`Docs/Reviews/images/2026-10-15_FieldRoomDoor/`)

- `01_keep_door_open_tape.jpg` — 복도에서 본 열린 짐 보관소 문(테이프 옮기기 전, 윗줄·왼쪽 조각이 문짝과 겹침)
- `02_keep_inside_closed_prompt.jpg` — 닫힌 문 안쪽, `01:58`·`방에서 나가기 [E]`
- `03_keep_lockerMD_open.jpg` · `09_keep_lockerMD_prompt.jpg` — 사물함 문 D 미끼(연 뒤 / 안내)
- `04_keep_box_pulled.jpg` — 선반 상자 미끼를 꺼낸 뒤
- `05_keep_ended_timer_notice.jpg` — 5초 검증 뒤 `00:00`·알림·열린 문
- `07_panel_board_drawer_open.jpg` — 낮은 장 윗서랍 미끼
- `08_restart_corridor_doors_open.jpg` — 다시 하기 뒤 복도, 문 다섯 열림
- `10_panel_dresser_bottom_prompt.jpg` · `11_panel_dresser_bottom_open.jpg` — 서랍장 맨 아래 서랍 미끼
- `12_panel_dresser_mid_aim_conflict.jpg` — 가운데 서랍을 겨눴는데 윗서랍이 잡힌 장면(바꾼 이유)
- `13_keep_tape_moved.jpg` — 테이프를 옮긴 뒤 같은 자리
- 원본 PNG(git 밖): 메인 트리 `Temp/Shots/FieldRoomDoor/`

## 9. 씬 PR 머지·정리 (지시서 5장·7장)

- 258 S2·S3 세션 보관: 통합 확인 뒤 브레인(`[브레인] 발표 마감 (10-15 인계)`)에 요청 → **보관했다** 회신(사용자 승인, 확인 셋 통과), `list_sessions` 로 둘 다 보관됨 확인
- #505 머지 전: 범위 `Field.prefab` 1 file, 최신 main 과 충돌 없음, 메인 트리를 `git switch main` 으로 돌려 브랜치를 놓음(G-wt)
- #505: 채팅 보고 → 사용자 채팅 승인("PR 505 머지 승인") → `gh pr merge 505 --merge --delete-branch --admin` → **머지 `cabdb97`**(2026-10-15T02:49:18Z, 이번에는 분류기에 막히지 않음) → 메인 트리 `main`·`git pull --ff-only`(`Packages/*` MCP 줄만 남음) → 작업 보드 UNITY-258 **INTEGRATED**
- 지우기 직전 재확인: `git worktree list`(둘 다 detached `6c0e1a1`·`0d9769a`, 지시서 목록과 같음), `list_sessions`(그 폴더를 cwd 로 쓰는 열린 세션 없음 — 두 세션 보관됨), 커밋 안 된 파일 0

| 대상 | 결과 |
|---|---|
| 워크트리 `focused-chaplygin-0e7510`(258 S2)·`awesome-turing-88e5db`(258 S3) | **삭제**(`git worktree remove`, `Library` 포함 폴더까지 지워짐) |
| 로컬 `feat/unity-258-room-door` | **삭제**(`git branch -d`, 머지됨) |
| 원격 `feat/unity-258-room-door` | **삭제** — 사용자 웹 머지 때 남아 있어 `git push origin --delete`(`6c0e1a1` 이 main 에 포함됨 확인 뒤, 이 세션 워크트리의 docs 브랜치에서) |
| 로컬·원격 `feat/field-room-door-scene` | 머지 때 삭제됨 |
| 로컬·원격 `docs/s3-field-room-door` | 이미 없었다 |
| 앞 로그인 통합의 정리 항목 | 그 보고서 8장에서 모두 끝남(남은 `design/lodging-practice-from-482` 는 #496 사용자 머지 대기 — 이 라운드 대상 아님) |
| 이 세션 cwd `blissful-meninsky-a9d032`, 브레인 워크트리 `brain-presentation-1015`·`brain-presentation-1014`, 열린 다른 세션의 cwd(`nervous-hofstadter-2dc1dd`·`peaceful-morse-2f5db1`·`practical-ramanujan-e8b66a`·`focused-kare-2389c6`) | 지우지 않음 |

## 문서 영향

S2 보고서·S3 보고서 끝 절과 지시서 6장 목록을 확인해 적는다. 모두 **이 통합(#505 머지) 뒤** 사실이 바뀐다.

- `Docs/Specs/Field_Flow_Timer.md` **5-1** `RoomEntry` 필드에 `RoomDoor door`(비면 지금 동작), **5-2 4번** — 문이 연결된 방은 순간이동 없이 문이 열리고(끝남) 걸어 나가면 닫힌다(다 씀). 문 없는 방만 페이드 + `exitPoint` + `doorBlocker`. 지금 다섯 방 모두 문이 있다. 진입 안내 4줄 → 5줄(4장)
- `Docs/Specs/Field_Room_Door.md` **6장** — S3 배치 조건(막이 중심 벽선·방 쪽 면 ±1.77 한계, `exitArea` 가 덮을 자리, `blocker`·`exitArea` 를 `leaf` 아래에 두지 않기)과 실제 배치(바깥 열림·경첩 서쪽·막이 = `doorBlocker` 자리). **⚠1 확정: 90°·0.4167초**(사용자 "1.2배 빠르게"), ⚠2·⚠3 문구는 3층 지적 없음, **⚠4 진입 안내 5줄 확정**. S2 가 더한 값(`closeClearance` 0.1, 열린 채 시작, `exitArea` 매 프레임 판정, `roomEndedDoorFormat`, `FieldAim.HasFocus`) 반영 여부는 브레인 판단
- `Docs/Specs/Field_Aim.md` 3장 — 점을 숨기는 조건에 "끝난 방 안(`FieldRoomTimer.InteractionLocked`)", 공개 읽기 `HasFocus`. 배치 요령으로 "위아래로 붙은 두 부품을 둘 다 대상으로 두면 아래 것이 잡히기 어렵다"(3장)를 둘지 브레인 판단
- `Docs/Specs/Field_Structure.md` — 현장 루트에 `RoomDoors`(문 다섯, 2장 표), 미끼 가구 **방마다 5**(3장 표의 넷 추가: 짐 보관소 가운데 사물함 문 D·선반 상자 / 심사 사무실 낮은 장 윗서랍·서랍장 맨 아래 서랍), 짐 보관소 폴리스 테이프 위치(6장)
- `Docs/202_interrogation.md` 스크립트 표 — `RoomDoor` 한 줄, `FieldRoomTimer`(`Instance`·`InteractionLocked`·`RoomEntry.door`·알림 문구 2개·검증 메뉴 `지금 방 일찍 나가기`), `FieldAim`(`HasFocus`)
- `Docs/SUMMARY.md` 현장 흐름·타이머 줄 — "0 이면 페이드 뒤 문 앞 복도로 내보내고 문을 막는다" → "들어가면 문이 닫히고 2분 뒤 열림, 문 앞 E 두 번으로 일찍 나가기, 끝난 방은 다시 못 들어감, 마지막 방은 바로 심문실"
- `Docs/Planning/남은작업_2026-10-27.md` — 현장 방 문(UNITY-258)·미끼 더 늘리기 완료
- Jira 반영용: **UNITY-258** — 완료 전이는 브레인
