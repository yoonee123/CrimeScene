# 통합 지시: 현장 심사 사무실(room_panel) 꾸미기·증거 3개 + 감정서 2종 복도 배치

- 대상 브랜치: **`feat/field-room-panel`** — 이 지시서를 받은 통합 세션이 **`origin/main`** 에서 만든다
- 작성: `[브레인] 발표 마감 (10-13 인계)`, 2026-10-13
- **기준 그림: `Docs/Specs/images/Field_room_panel_Plan.svg` — 이 배치와 같게**(사용자 확정 2026-10-13)
- 감정서 자리: **복도 입구 탁자**(사용자 확정 2026-10-13 — 복도는 방 타이머가 줄지 않아 시간을 안 쓰고 누구나 얻는다)
- 담당: 심사 사무실은 **정서윤**(연습 씬 단계 없이 `Assets/Jeong/Prefabs/Field.prefab` 의 `Room_room_panel` 에 바로 — 짐 보관소와 같은 방식)
- 작업 보드 비대상(코드 없음). Jira 없음
- 성격: 에디터 배치 + Play 확인 + 사용자 확인. 메인 트리에서, UnityMCP 인스턴스가 **CrimeScene** 인지 매번 확인
- **착수 조건**: 메인 트리가 비어 있다 — **오프닝·수첩·로그인 통합(`Integration_2026-10-14_OpeningNotebookLogin.md`)이 끝나 main 으로 돌아온 뒤**(순서 변경 2026-10-14 — 그 통합을 먼저 한다). 현장 묶음(점 에임·방 타이머)은 이미 들어가 있다. 브레인이 알린다
- **덧붙임 (2026-10-14): 조력자 대사 트리거 배치(5장 뒤 4-1)** — 체크리스트 A-2 "조력자 대사 트리거 연결"

## 먼저 읽을 것

- `Docs/Integration/Integration_2026-10-13_FieldRoomKeep.md`·`..._FieldRoomKeepProps.md` 와 보고서 `Docs/Reviews/2026-10-13_Integration_FieldRoomKeep.md`·`..._FieldRoomKeepProps.md` — **같은 방식을 그대로 쓴다**(증거 루트=트리거 중심·`Visual` 자식, 트리거 1.5 m, `FieldInteractable` 은 문 오브젝트에, 트리거 11개 겹침 0 검사, Batching Static, CSF 0.4배, 이미 git 에 있는 에셋 먼저)
- `Docs/Specs/Field_Structure.md` — 방 틀·`Room_room_panel` 루트 규약(회전 0·스케일 1), 방별 증거(DB `room_id` 정본), 현장 조명 그림자 Soft
- `Docs/Specs/Field_Interaction.md` — 숨김 상호작용, `Docs/Specs/Field_Aim.md` — **증거·조작 가구에는 켜진 렌더러가 있어야 점으로 가리킬 수 있다**
- `Docs/100_game_design.md` 증거표 `panel` 3줄(입금증·약혼 기사·파파라치 사진 — 2·3 은 "사무실 금고에서 나온" 것)

## 편집 허용 파일

- `Assets/Jeong/Prefabs/Field.prefab` — 에디터로만. `Room_room_panel` 아래, 그리고 **복도에 감정서 탁자 하나**(`Corridor` 쪽 새 오브젝트 `ReportTable` 아래만)
- `Assets/Jeong/Materials/Field/` — 금고 등 단순 재질이 필요하면
- `git add -f` 할 `Assets/Assets/seo/` 의 새로 쓰게 된 에셋만(+ `.meta`)
- `Docs/Reviews/2026-10-13_Integration_FieldPanelReports.md`

`.cs`·`Main_Scene`·`Server/`·다른 방·팀원 폴더 파일·seo 팩 원본은 바꾸지 않는다.

## 1. 순서

1. `[통합]` 선언 → 착수 조건 → 메인 트리 `main`·깨끗(MCP 줄 제외) → `git pull --ff-only origin main` → `git switch -c feat/field-room-panel`
2. 2장 배치 → 3장 증거 → 4장 감정서 → 5장 Play → 6장 사용자 → 7장 git → 8장 보고

## 2. 배치 (기준 그림대로, 에셋은 제안 — 더 맞는 것이 있으면 써도 된다)

심사 사무실은 **남쪽 줄**이라 문이 **북쪽 벽 가운데**(복도 쪽)다. 그림의 위가 북쪽이다.

| 그림 | 에셋 후보 |
|---|---|
| 서쪽 벽 책장·서류철 | OPS `Cabinet_A`/`Cabinet_B`, Police `FileCabinet` |
| 응접 낮은 탁자 + 2인·1인 소파 | OPS `Couch_2seat`·`Couch_1seat`, 탁자는 OPS `Table_cabinet_*` 또는 Police `Table*` |
| 동쪽 벽 서류 캐비닛 | OPS `Cabinet_*` / Police `FileCabinet` |
| 동쪽 벽 심사표 보드 | 얇은 판(단순 메시) 또는 팩의 보드 — 대회 점수표 느낌 |
| 대표 책상 + 의자(책상 남쪽, 문을 봄) | OPS `Desk_metal`(+서랍), 의자 OPS/Police 의자, `Lamp_desk`, 전화·서류 소품 |
| 남쪽 벽 트로피·상패 진열장 + 위 벽 액자 | 진열장은 OPS `Cabinet_*` 위에 트로피(단순 메시 — 금색 컵) 몇 개, 액자는 1890s `PhotoFrame_*`(**텍스처 용량 확인**, 크면 단순 판 + 재질) |
| 동남쪽 구석 금고 | **팩에 금고가 없다 — 단순 도형**(어두운 금속 상자 0.7 × 0.8 × 0.7 m + 다이얼 + **문짝 자식 따로**, 문짝만 Rotate) |
| 화분 2개 | 1890s `Plant_*`(용량 확인) 또는 OPS 화분 |

- 문에서 모든 증거·조작 가구까지 통로 0.9 m 이상, 가구 콜라이더로 문을 막지 않는다. 정적 가구 Batching Static 켬, 금고 문짝·증거는 끔
- **분위기**: 정돈된 고급 사무실 — 짐 보관소보다 밝게. 방 조명은 틀 그대로(세기 3, 그림자 Soft)
- 김서연 조력자 트리거 `Room_room_panel/room_panel_Trigger` 는 4-1 에서 다룬다

## 3. 증거 3개 (`itemId` 글자까지 정확히)

| # | `itemId` | 위치 | 찾는 법 | 겉모습 |
|---|---|---|---|---|
| 1 | `engagement` | 응접 낮은 탁자 위 | **노출** | 접힌 신문(단순 판 + 재질, 1면 큰 제목 느낌) |
| 2 | `deposit` | 금고 안 위칸 | 금고 문 열기(Rotate, 0.4초) — **지금 방 가운데 샘플을 옮긴다** | 입금증 종이 한 장 |
| 3 | `paparazzi` | 금고 안 아래칸 | 같은 금고 문(한 번에 2·3 이 같이 드러난다) | 사진 몇 장(작은 판 + 재질) |

- 2·3 은 처음에 **꺼 둔다**, 금고 문짝의 `FieldInteractable.revealTargets` 에 둘 다 넣는다. 문구 `금고 문 열기`, `openOnce` 켬, `highlight` 켬
- 증거 트리거(1.5 m)와 가구 트리거가 **겹치지 않게** — 금고 안 두 증거는 서로도 겹치지 않게 높이·깊이로 띄운다. 겹침 검사 결과를 보고서에
- 증거마다 **켜진 렌더러**(점 에임 대상)

## 4. 감정서 2종 — 복도 입구 탁자

- 복도 서쪽 시작 자리(`playerSpawn` `(−16, 0, 0)`) 근처, **북쪽 또는 남쪽 벽에 붙인 작은 탁자** `ReportTable` 하나(Police `Table*` 등)
- 위에 **`autopsy_report`(부검 소견서)·`phone_forensics`(포렌식 보고서)** 두 개를 **노출**로(서류철·봉투 느낌 단순 메시 + 재질, 겉에 구분되는 색). 샘플 증거를 복제해 `itemId` 만 바꾼다
- 트리거가 **현장 출구 `ZoneDoor` 트리거·`playerSpawn` 과 겹치지 않게**, 방 문 통로를 막지 않게. 복도 폭 4 m 에서 통로 2 m 이상 남긴다
- 시작하자마자 시야에 들어오게(들어서서 조금만 보면 보이는 자리)

## 4-1. 조력자 대사 트리거 5개 (덧붙임 2026-10-14)

현장 묶음 통합 보고: 조력자 대사 트리거 5개(`Room_room_*/room_*_Trigger`, 김서연 `HelperDialogueTrigger`)가 **모두 현장 로컬 (−20, 0, 0) 1 m 상자 — 복도 서쪽 벽(x −18) 밖이라 닿지 않는다.** 콘솔에는 "`dialogueText` 가 프리팹 에셋을 가리킨다" 경고 6줄이 원래부터 있다. 트리거는 **정서윤의 `Field.prefab` 안 오브젝트**라 팀원 폴더를 고치지 않고 위치·연결만 바꾼다(스크립트 `Assets/Sleepyeon/SourceCode/HelperDialogueTrigger.cs` 는 바꾸지 않는다).

1. **위치**: 방마다 트리거를 **방 문 바로 안쪽**(문에서 방 안으로 약 1 m, 통로를 덮는 폭 2 m · 높이 2.5 m 정도)으로 옮긴다 — 방에 들어서는 순간 한 번 대사. 증거·가구 트리거와 겹치지 않게
2. **연결**: `dialogueText`(대사창 패널)·`guideText`(대사 TMP)는 **`Field.prefab` 안의 UI** 를 가리켜야 한다(프리팹은 씬 오브젝트를 참조할 수 없다). `Field/FieldUI` 아래에 대사창(아래쪽 가운데 반투명 판 + TMP, 시작은 꺼 둠)이 없으면 만들고 다섯 트리거 모두 그것을 가리키게 한다. 지금 가리키는 프리팹 에셋이 김서연의 대사창 프리팹이면 그것을 `FieldUI` 아래에 인스턴스로 넣어 써도 된다. `nextUI`(M 키 안내)는 비운다 — 현장 조작은 E 다
3. **대사 내용**: 각 트리거 `messages` 가 비어 있으면 **채우지 말고** 목록으로 보고한다(대사 문구는 김서연·사용자 몫)
4. **확인**: 각 방에 처음 들어갈 때 대사가 뜨고 2초마다 넘어가며, 그동안 방 타이머가 멈췄다(`timeScale` 0) 대사 뒤 줄어든다(현장 묶음 N3). 두 번째로 들어가면 다시 뜨지 않는다. 경고 6줄이 사라진다
5. 이 트리거가 플레이어 조작을 끄는 방식(`playerMovementScript` 등)이 앉기·점 에임과 부딪히지 않는지 본다 — 부딪히면 고치지 말고 보고

## 5. Play 확인 (2층)

`Field` 로 들어가는 방법은 평소 흐름(오프닝 → 문) 또는 검증 메뉴. 실서버 획득을 했으면 **확인 뒤 다시 하기 또는 `/api/inventory/reset` 으로 되돌린다.** 실서버 `/use` 금지.

| # | 확인 | 기대 |
|---|---|---|
| 1 | 문에서 들어설 때 | 기준 그림 배치와 같다. 약혼 기사가 탁자 위에 보인다 |
| 2 | 증거 3개 | 1 은 점으로 가리켜 `수집 [E]`, 금고 문 `금고 문 열기 [E]` → 2·3 이 나타나 각각 가리켜 획득 |
| 3 | 감정서 2개 | 현장 시작 자리에서 바로 보이고, 가리켜 획득. 복도라 방 타이머가 뜨지 않는다 |
| 4 | 동선 | 막힘·끼임·낙하 없음 |
| 5 | 방 타이머 | 심사 사무실에 들어서면 `02:00` + `심사 사무실` |
| 6 | 콘솔·재질 | 에러 0, 분홍 0, Missing 0 |
| 7 | 다른 방 | 다른 `Room_room_*` 변화 없음 |

스크린샷은 `Docs/Reviews/images/2026-10-13_FieldPanel/` 에(들어설 때·금고 연 뒤·복도 탁자).

## 6. 사용자 확인 — "이것만 봐 주세요"

1. 들어설 때 **장심사 사무실 분위기**(고급 사무실·트로피)
2. **찾기 난이도**(금고 하나에 둘 — 너무 쉬운지)

배치·조명 **값** 조정은 그 자리에서. 새 가구·새 상호작용 요청은 모아서 브레인에.

## 7. git

- `GetDependencies("Assets/Jeong/Prefabs/Field.prefab")` 로 `Assets/Assets/seo/` 중 git 에 없는 것만 `.meta` 와 함께 `git add -f`. **20 MB 넘는 파일이 생기면 목록을 사용자에게 보이고 묻는다**
- 범위: `Field.prefab`, 새 재질(있으면), 새 seo 에셋. `Main_Scene`·`Packages/*`·`.vscode/`·`ProjectSettings/` 는 담지 않는다. 에디터가 다시 저장하는 CSF 재질 버전 표시가 또 보이면(앞 통합에서 한 번 커밋했으면 안 생긴다) 보고만
- 커밋 `[Design] 현장 심사 사무실 꾸미기·증거 3개, 감정서 2종 복도 배치`, PR `--base main`
- **seo 경로가 섞이면 사용자가 에디터에서 확인하고 직접 머지한다**(바인딩 4절). `Assets/Jeong/` 만이면 채팅 보고 → 사용자 승인 → `gh pr merge <번호> --merge --delete-branch --admin`
- 머지 뒤 `git switch main` → `git pull --ff-only origin main`

**차단**: 우회하지 말고 멈춰서 정확한 문구를 보고한다.

## 8. 보고서

`Docs/Reviews/2026-10-13_Integration_FieldPanelReports.md` — 쓴 에셋 표(위치·회전), 증거 3개 + 감정서 2개 위치·상호작용 값, 트리거 겹침 검사, 5장 표, 사용자 답·고친 값, 스크린샷 경로, `git add -f` 수·용량.

`## 문서 영향`: `Specs/Field_Structure.md`(room_panel 완료·담당 정서윤·샘플 `deposit` 위치, 6장 표에 감정서 2종 = 복도 입구 탁자), `SUMMARY.md` 현장 행, 체크리스트 A-2 두 줄.

이 라운드는 칩 세션이 없어 보관 요청은 없다. 끝나면 메인 트리를 `main` 으로 돌려 두고 브레인에 보고한다.
