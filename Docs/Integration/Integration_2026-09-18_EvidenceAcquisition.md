# 통합 지시: 증거 획득 — PR #199 머지, 현장 모의 배치, EC2 배포

- 대상 브랜치: `feat/evidence-acquisition` (PR #199, head `867800b`. S3 가 다른 해시를 판정했으면 그 해시)
- 작성: `[브레인] CrimeScene` 세션, 2026-09-18
- 명세: `Docs/Specs/Evidence_Acquisition.md`. S2 보고서 `Docs/Reviews/2026-09-18_S2_EvidenceAcquisition.md`(6장 인스펙터 연결 메모), S3 보고서 `Docs/Reviews/2026-09-18_S3_EvidenceAcquisition.md`
- Jira: **UNITY-42**(증거 획득), **UNITY-213**(모의 배치 — 이 지시서로 같이 끝난다), UNITY-70(상태 유지 — 흡수). 전이는 브레인
- 작업 보드: 착수 때 `set UNITY-42 INTEGRATION_READY --role integration`, 머지 뒤 `set UNITY-42 INTEGRATED --role integration`
- 성격: **에디터 통합 + 서버 배포.** 씬·`.meta`·`Assets/Main` 이 바뀌므로 **메인 트리 `C:/Unity/Workspace/CrimeScene` 에서 에디터를 연결한 채** 진행한다(칩 워크트리 불가). 사용자가 메인 트리에서 통합 세션을 직접 연다
- 착수 조건: 작업 보드 `UNITY-42 VERIFIED` **그리고** 0장에 브레인 채택
- 접속: `ssh crimescene-ec2`, `/home/ubuntu/CrimeScene`(sparse `Server/`), pm2 `crime-server`. `.env` 는 읽지도 출력하지도 않는다

## 0. 브레인 채택 (S3 보고 뒤 기입)

- [x] **채택 (2026-09-18, 브레인).** S3 판정: **조건부 통과**, 결함 낮음 2건, 테스트 77/77 재현, 변이 5종 중 4종 검출, 배치모드 컴파일 0 에러(`Docs/Reviews/2026-09-18_S3_EvidenceAcquisition.md`, PR #200 머지). 두 결함은 통합을 막지 않는다 — **D1**(`EvidencePickup.cs:156·167`: 플레이어가 큐브 A 의 트리거 안에 있을 때 초기화·`Refresh` 로 `OnChanged` 가 오면 다른 큐브 B 가 공유 안내를 끈다)과 **D2**(`api.test.js`: `NOT_ACQUIRED` 가 `ITEM_ALREADY_USED` 보다 앞이라는 순서를 테스트가 구분 못 함)는 **다음 정서윤 라운드(UNITY-97 타이머·전환)에서 같이 고친다.** 통합은 4장 Play Mode 에서 D1 재현 여부만 기록한다(S3 6장 3번). 검증 뒤 같은 브랜치에 커밋하지 않는 규칙대로 PR #199 는 head `867800b` 그대로 머지한다

## 편집 허용 파일

- `Assets/Main/Main_Scene.unity` (에디터로만: 루트 `Field`, `Player (Field)`, `GameManager` 자식 2개, `GameFlowManager.zones` 항목, `EvidenceToast` 텍스트·`EvidencePrompt` 캔버스 오브젝트)
- `Assets/Jeong/Scripts/EvidenceState.cs.meta`, `EvidencePickup.cs.meta`, `EvidenceToast.cs.meta` (에디터가 생성한 것을 커밋)
- `Assets/Jeong/Prefabs/Field_Mock.prefab`(+`.meta`) — 현장 루트를 프리팹으로 (계획 1-1 "구역마다 프리팹 루트 하나")
- `Docs/Reviews/<날짜>_Integration_EvidenceAcquisition.md` (보고서 — docs PR)

코드(`.cs`·`Server/`)는 바꾸지 않는다. 결함이 보이면 멈추고 보고한다.

---

## 1. 원칙

1. 머지·재시작은 각각 **사용자 채팅 승인** 뒤. PR #199 는 `Assets/Jeong/`·`Server/`·`Docs/` 만 바꾸므로 Claude 가 머지해도 되는 범위다. 씬 변경은 이 세션이 별도 브랜치로 만들고 그 PR 은 `Assets/Main` 이 섞이므로 **사용자가 에디터에서 확인하고 직접 머지**한다
2. 메인 트리는 시작 전에 `main` 에서 `git pull --ff-only` 로 origin 과 맞춘다(지금 origin 보다 문서 커밋 몇 개 뒤다). 통합 브랜치에 있는 동안 사용자는 메인 트리에서 커밋하지 않는다
3. 씬은 텍스트로 편집하지 않는다. 씬 diff 는 통합 전후 `git diff --stat` 으로 잡음 여부만 본다(잡음 hunk 는 `git apply --cached` 로 골라 담는다 — 이전 통합 방식)
4. 서버 배포는 백업 먼저(`206_server.md` 6장 절차). `rm -rf`·`clean`·`reset --hard`·`stash` 금지

## 2. 순서

1. `[통합]` 선언 → 메인 트리 `git status` 깨끗·`main` 확인 → `git pull --ff-only origin main` → 작업 보드 `INTEGRATION_READY`
2. **PR #199 머지** (사용자 "머지" 승인 뒤): `gh pr merge 199 --merge --admin` — `--delete-branch` 금지(S2 워크트리가 잡고 있을 수 있다). 머지 뒤 `git pull --ff-only`, 원격 `feat/evidence-acquisition` 은 `git push origin --delete` — 메인 트리가 `main` 이면 G-main 훅에 막히므로 **통합 브랜치로 옮긴 뒤** 실행하거나 남겨서 7장에 적는다
3. 통합 브랜치 `feat/unity-42-field-mock` 을 `main` 에서 만든다(사용자에게 "메인 트리가 이 브랜치로 옮겨졌다"고 알린다)
4. 에디터: 스크립트 3개 임포트 → `.meta` 생성 확인 → 3장 씬 작업 → 4장 Play Mode → 씬·프리팹·`.meta` 커밋 → PR(**`Assets/Main` 포함이라 사용자가 직접 머지**)
5. 서버 배포(5장) → 실서버 확인(6장)
6. 보고서·정리(7장)

## 3. 씬 작업 (에디터, MCP 또는 손)

### 3-1. 현장 루트 `Field` (비활성 저장)

- 빈 오브젝트 `Field` (루트, 위치는 심문실·사무실과 겹치지 않는 곳 — 예: x = 200). 아래 구성 뒤 **프리팹 `Assets/Jeong/Prefabs/Field_Mock.prefab` 로 저장**하고 씬에는 인스턴스만
- 바닥: Plane 1개(스케일 6×1×4 정도). 방 5곳: 각각 빈 오브젝트 `Room_<room_id>` 아래 Cube 바닥판(색 다르게, Material 은 기본 URP Lit 색만 바꾼 것 5개 — `Assets/Jeong/Materials/` 에 `Field_<room>.mat`) + 3D 텍스트(`TextMeshPro` 월드 텍스트) 한국어 이름. 벽은 두지 않는다(이동 편의). 배치는 한 줄로 5칸이면 된다
- 증거 23개: 방마다 명세 5장 표의 `item_id` 대로 Cube(스케일 0.4) 하나씩. **오브젝트 이름 = `item_id`**, `BoxCollider.isTrigger` 체크(크기 1.5 로 키워 접근 판정 여유), 컴포넌트 `EvidencePickup`(`itemId` 비워 이름 사용, `promptUI` ← 3-3 의 `EvidencePrompt`, `hideWhenAcquired` true, `player` 비움)

| 방 오브젝트 | 한국어 텍스트 | 증거 큐브 |
|---|---|---|
| `Room_room_keep` | 짐 보관소 | `dress`, `fire_extinguisher`, `glass_chop`, `name_card`, `shoulder_girdle`, `victim_sp` |
| `Room_room_lodging` | 숙소 | `credit_card`, `insulin`, `park_diary`, `park_sp`, `park_tb`, `yearbook` |
| `Room_room_stay` | 대기실 | `alimony`, `energy_drink`, `loan_contract`, `makeup_bag`, `training` |
| `Room_room_panel` | 심사 사무실 | `deposit`, `engagement`, `paparazzi` |
| `Room_room_press` | 프레스룸 | `endorphin`, `hong_notebook`, `stocking` |

### 3-2. `Player (Field)` (비활성 저장)

- `Assets/Jeong/Prefabs/Player.prefab` 인스턴스, 이름 `Player (Field)`, `Field` 바닥 위 시작 위치. `Player` 태그·`PlayerController` 는 프리팹 그대로. 자식 카메라는 다른 플레이어와 같은 구성(활성 플레이어는 관리자가 하나만 켠다)

### 3-3. UI

- `Field` 캔버스(Screen Space Overlay) `FieldUI` 를 `Field` 루트 아래에: `EvidencePrompt`(TMP 텍스트 "[E] 조사하기", 화면 하단 중앙, **초기 비활성**), `EvidenceToastText`(TMP 텍스트, 상단 중앙, 초기 비활성)
- `GameManager` 자식 `EvidenceState`(컴포넌트 `EvidenceState`, `serverBaseUrl` 기본값), `EvidenceToast`(컴포넌트 `EvidenceToast`: `label` ← `EvidenceToastText`, `pickupRoot` ← `Field`, `seconds` 2, `format` 기본)

### 3-4. `GameFlowManager.zones`

- 항목 추가: `zone = Field`, `roots = [Field]`, `player = Player (Field)`. `startZone` 은 그대로(Interrogation). Field 진입은 검증 메뉴 `검증: Field 로`

## 4. Play Mode 확인 (에디터, 메인 트리)

1. Play → 콘솔 `[EvidenceState] 증거 23개, 획득 N개` (서버 응답에 `is_acquired` 가 있어야 한다 — **5장 배포가 먼저**다. 배포 전이면 `is_acquired` 가 없어 전부 미획득으로 뜨고 acquire 는 404 가 난다. 순서: 5장 → 4장)
2. `검증: Field 로` → 카메라 1대, 이동·시점 정상, 방 텍스트 보임
3. 큐브 앞 → "[E] 조사하기" → E → 토스트 `「…」 확보`, 큐브 사라짐, 콘솔 획득 로그. 3개 획득
4. `검증: Interrogation 으로` → 착석 → 얻은 증거 첨부 제출 → 정상 판정. 안 얻은 증거 첨부 → 안내창 "아직 확보하지 못한 증거입니다.", 말풍선 없음, 질문 수 불변. (한지호 슬롯 필터 전이라 안 얻은 증거도 슬롯에 보인다 — 정상, 8장 요청)
5. Tab 수첩은 열리는지만(내용 필터는 UNITY-46)
6. `curl -X POST http://15.165.65.99:3000/api/inventory/reset` → `검증: Field 로` 재진입 → 큐브 3개 복구(`EvidenceState.Refresh` 는 구역 진입과 무관하므로 Play 중이면 `EvidenceState` 컴포넌트 우클릭 메뉴가 없다 — Play 를 다시 시작해 확인해도 된다)
7. 콘솔 에러 0. 끝나면 실서버 획득 목록을 `reset` 으로 비운다

## 5. 서버 배포 (PR #199 머지 뒤)

`206_server.md` 6장 절차 그대로. 요약:

```
ssh crimescene-ec2
cd /home/ubuntu/CrimeScene && df -h / && git status --short && git log --oneline -1
for id in beautiful director reporter screening swan; do curl -s localhost:3000/api/interrogation/state/$id | grep -o '"session_active":[a-z]*'; done   # 전부 false
B=~/backup-$(date +%F)-evidence && mkdir -p "$B" && cp Server/.env "$B/" && cp -r Server/data "$B/data" && ls -la "$B"
git pull --ff-only origin main && git log --oneline -1 && git diff --stat HEAD@{1} HEAD -- Server && ls Server/.env Server/data/interrogation_state.json
cd Server && npm ci && npm test && cd ..
```

→ 사용자 "재시작" 승인 → `pm2 restart crime-server && sleep 3 && pm2 list && pm2 logs crime-server --lines 30 --nostream` → `curl -s localhost:3000/api/inventory | head -c 300`(`acquired_count` 와 `is_acquired` 가 보여야 한다). 상태 파일은 `normalizeRoot` 가 `acquired_item_ids` 를 보정하므로 옛 파일 그대로 둔다.

## 6. 실서버 확인

```
curl -s -X POST http://15.165.65.99:3000/api/inventory/acquire -H 'Content-Type: application/json' -d '{"item_id":"dress"}'     # already:false
curl -s -X POST http://15.165.65.99:3000/api/inventory/acquire -H 'Content-Type: application/json' -d '{"item_id":"dress"}'     # already:true
curl -s -X POST http://15.165.65.99:3000/api/inventory/acquire -H 'Content-Type: application/json' -d '{"item_id":"nope"}'      # 404
curl -s http://15.165.65.99:3000/api/inventory | grep -o '"acquired_count":[0-9]*'
curl -s -X POST http://15.165.65.99:3000/api/inventory/reset -H 'Content-Type: application/json'                              # []
```

`chat` 의 `NOT_ACQUIRED` 는 4장 4번(에디터)에서 본다. 끝나면 `reset`.

## 7. 보고와 정리

- 보고서: 머지 해시(PR #199, 씬 PR 번호·사용자 머지 해시), 3장 실제 배치(오브젝트 이름·위치), 4장 결과 표, 5·6장 출력, 콘솔 에러 수, `git diff --stat origin/main...` 범위
- `## 문서 영향`: `201_common.md` 3장 통합 씬 표(`Field` 루트·`Player (Field)`·`GameManager` 자식 2개·`zones` 3항목), `206_server.md` 2장 API 표(inventory 응답 필드, acquire·reset, chat 거절 `NOT_ACQUIRED`)·4장 상태(`acquired_item_ids`)·7장 표, `202_interrogation.md` 1장(스크립트 3개), `204_rooms_notebook.md` 2장("전부 획득" 설명 → 서버 `is_acquired`·브리지), `100_game_design.md` 4.1 한국어 방 이름 확정·1.1, `SUMMARY.md` 현장 조사 행, 계획서 항목 B·U(UNITY-213) 완료 표시
- **정리**: S2 워크트리(`feat/evidence-acquisition`, untracked `.meta` 3개 있음 — 커밋된 것이 없으므로 그냥 제거해도 된다고 브레인이 판단, 단 `git status` 로 그 3개뿐인지 확인 뒤), S3 워크트리(`docs/s3-evidence-acquisition`), 지난 라운드 잔여 `pensive-cannon-ff434d`·`focused-hodgkin-ebdc0e`(세션 보관 여부를 브레인에 확인). 원격 `feat/evidence-acquisition`·`docs/s3-evidence-acquisition`(브레인이 S3 PR 머지 뒤). 이 세션의 통합 브랜치는 사용자 머지 뒤 `main` 복귀·`git pull --ff-only`·로컬 브랜치 삭제
- 브레인에 결과 전송(머지 해시, 4·6장 판정, 정리, 문서 영향)

## 8. 팀원 전달 (명세 8장 — 브레인이 사용자에게 정리해 준다)

한지호 슬롯 필터 / 김서연 `RoomInventoryManager` 의 `is_acquired` / 수첩 데이터 소스 / 다시 하기 reset / 채연주 에셋 조건. 이 통합에서는 하지 않는다.
