# 통합 지시: 현장 짐 보관소(room_keep) 꾸미기·증거 6개 배치

- 대상 브랜치: **`feat/field-room-keep`** — 이 지시서를 받은 통합 세션이 **`origin/main`** 에서 만든다
- 작성: `[브레인]` 세션 `[브레인] 심문실 라운드 이어서`, 2026-10-13
- **기준 그림: `Docs/Specs/images/Field_room_keep_Plan.png` — 이 배치와 같게**(사용자 확정 2026-10-13, 소화기는 동남쪽 구석)
- 담당: 짐 보관소는 **정서윤이 맡는다**(팀원 연습 씬 단계 없음 — `Assets/Jeong/Prefabs/Field.prefab` 의 `Room_room_keep` 에 바로 짓는다)
- 작업 보드 비대상(코드 없음). Jira 없음
- 성격: **에디터 배치 작업 + Play 확인 + 사용자 확인.** 메인 트리로 `cd` 해서 작업한다. 사용자가 메인 트리에서 에디터를 연다. UnityMCP 가 세션에 안 붙으면 8080/mcp 직접 호출, **인스턴스가 CrimeScene 인지 매번 확인**

## 먼저 읽을 것

- `Docs/Specs/Field_Structure.md` — 방 틀(12×8×3, 남쪽 가운데 문, 바닥·벽·천장·문은 틀에 이미 있음 — **만들지 않는다**), `Room_room_keep` 루트 규약(회전 0·스케일 1), 증거 규약(샘플 복제·`itemId` 글자까지 같게·트리거 1.5 m 유지·`promptUI`·`player` 비움)
- `Docs/Specs/Field_Interaction.md` — 숨김 상호작용(`FieldInteractable` + `revealTargets`, 숨길 증거는 꺼 둠, 서랍 Move·문 Rotate·밑 보기 None, 가구 트리거와 증거 트리거 겹치지 않게, 조작 가구는 Batching Static 끔)
- `Docs/100_game_design.md` 1장 사건 개요(소화기로 친 뒤 어깨띠로 교살, 피는 캐리어로 가림, 앰플을 감추려 꽃병을 깸, 채원장 18:40 가방 뒤짐)

## 편집 허용 파일

- `Assets/Jeong/Prefabs/Field.prefab` — **에디터로만**, `Room_room_keep` 아래만
- 새 폴더 `Assets/Jeong/Materials/Field/` — 어깨띠·유리 조각 같은 단순 재질이 필요하면
- `git add -f` 할 `Assets/Assets/seo/` 의 **새로 쓰게 된 에셋만**(+ `.meta`)
- `Docs/Reviews/2026-10-13_Integration_FieldRoomKeep.md`(보고서 — docs PR)

`.cs`·`Main_Scene`·`Server/`·다른 방(`Room_room_*`)·팀원 폴더 파일·seo 팩 원본은 바꾸지 않는다. 팀원 폴더 에셋을 **참조**만 하는 것은 된다(아래 드레스).

## 1. 순서

1. `[통합]` 선언 → 메인 트리 `main`·깨끗(MCP 줄 제외) → `git pull --ff-only origin main` → `git switch -c feat/field-room-keep`
2. 2장 배치 → 3장 증거 → 4장 Play 확인 → 5장 사용자 확인 → 6장 git → 7장 보고

## 2. 배치 (기준 그림대로, 에셋은 제안 — 더 맞는 것이 있으면 써도 된다)

| 그림 | 에셋 후보 |
|---|---|
| 북쪽 벽 사물함 줄 | `OfficeAndPoliceStation` `Lockers` |
| 사물함 앞 벤치 | `OfficeAndPoliceStation` `Lockers_bench` |
| 북동 옷장 | `OfficeAndPoliceStation` `Closet_A` |
| 서쪽 벽 철제 선반·상자 | `Shelf_metal_tall`·`Storage_cardboard_box_*`(OPS), `Police Department` `Rack`·`BoxA~C` |
| 서남쪽 종이 상자 | `Storage_cardboard_box_*` |
| 동쪽 탁자 + 빈 꽃병 받침 | `Police Department` `TableA~E`, 받침은 `LeartesStudios/NewsRoom` `SM_SmallPot` 또는 작은 원판(깨진 꽃병 자리 — **꽃병은 없다**) |
| 동쪽 캐리어 2개 | `1890s Bedroom Pack` `Suitcase`·`Suitcase_close*` |
| 가운데 피해자 가방(열린 채) | `Crime Scene Forensics` `handbag_01` |
| 문 앞 폴리스 라인 | `Crime Scene Forensics` `crime_tape_*` (문 통로를 막지 않게) |
| 천장등 1~2개 | `Police Department` `CeilingLamp*` — 어둡고 좁은 창고 느낌, 증거는 보일 만큼 |

- 플레이어(실척)가 문에서 모든 증거 위치까지 걸어갈 수 있어야 한다(통로 0.9 m 이상). 가구 콜라이더로 문을 막지 않는다
- 정적 가구는 Batching Static 켬, 조작 가구(사물함 문·옷장 문·캐리어)는 끔

## 3. 증거 6개 (`itemId` 글자까지 정확히)

| # | `itemId` | 위치 | 찾는 법 | 겉모습 |
|---|---|---|---|---|
| 1 | `fire_extinguisher` | **동남쪽 구석**(문 오른쪽 안쪽, 벽에 붙임) | 노출 — 지금 샘플을 옮긴다 | `Police Department` `Extinguisher` |
| 2 | `shoulder_girdle` | 북쪽 사물함 하나 안 | 사물함 문 열기(Rotate) — 문 메시가 따로 없으면 Move/None 중 자연스러운 것 | 얇은 띠(빨강·흰 리본 느낌 단순 메시+재질) |
| 3 | `glass_chop` | 동쪽 큰 캐리어 밑 | 캐리어 밀기(Move, 0.6 m 쯤) | 작은 투명·갈색 조각 몇 개(단순 메시+재질) |
| 4 | `victim_sp` | 서쪽 철제 선반 밑 | 선반 밑 보기(None) | `Crime Scene Forensics` `phone_01 (smashed)` 또는 `(off)` |
| 5 | `name_card` | 사물함 앞 벤치 밑 | 벤치 밑 보기(None) | `Crime Scene Forensics` `card_01` 등 |
| 6 | `dress` | 북동 옷장 안 | 옷장 문 열기(Rotate) | `Assets/Yeonju/Assets/Dress/3d-model.fbx/3d-model.fbx` 가 어울리면 참조, 아니면 접힌 천 단순 메시 |

- 2~6 은 처음에 **꺼 둔다**, 각 가구의 `FieldInteractable.revealTargets` 에 넣는다
- 증거 트리거(1.5 m)와 가구 트리거가 겹치지 않게 — 겹치면 증거 위치를 조금 옮긴다
- 김서연 조력자 트리거 `Room_room_keep/room_keep_Trigger` 는 그대로 둔다(옮기지 않는다)

## 4. Play 확인 (2층 — 통합 혼자)

`Field` 구역으로 들어가는 방법은 검증 메뉴(`GoField`)를 쓴다. 실서버 `/use` 금지. 증거 획득(`acquire`)은 실서버 상태를 바꾸므로 **확인 뒤 게임 재시작(다시 하기) 또는 `/api/inventory/reset` 으로 되돌린다.**

| # | 확인 | 기대 |
|---|---|---|
| 1 | 문에서 들어설 때 | 기준 그림 배치와 같다. 소화기가 동남쪽 구석에 보인다 |
| 2 | 증거 6개 | 1 은 바로 E 로 획득, 2~6 은 가구 상호작용 뒤 나타나 E 로 획득. 프롬프트·윤곽선 정상 |
| 3 | 동선 | 문에서 모든 증거까지 막힘 없음, 가구에 끼지 않음, 낙하 없음 |
| 4 | 콘솔·재질 | 에러 0, 분홍 재질 0, Missing 0 |
| 5 | 다른 방 | `Room_room_*` 다른 방에 변화 없음 |

스크린샷 `Temp/Shots/FieldRoomKeep/`(들어설 때·각 숨김 열린 뒤) — 사용자에게 보일 때는 이름표를 붙여 한 장으로.

## 5. 사용자 확인 — "이것만 봐 주세요"

1. 들어설 때 **범행 현장 분위기**(어둡기·소품)
2. **찾기 난이도**(숨긴 위치가 너무 쉽거나 어렵지 않은지)

배치·조명 **값** 조정은 그 자리에서 고치고 고른 값만 적는다. 새 가구·새 상호작용 요청은 모아서 브레인에.

## 6. git

- `GetDependencies("Assets/Jeong/Prefabs/Field.prefab")` 로 `Assets/Assets/seo/` 중 git 에 없는 것만 `.meta` 와 함께 `git add -f`. 20 MB 넘는 파일이 생기면 목록을 사용자에게 보이고 묻는다
- 범위: `Field.prefab`, 새 재질(있으면), 새 seo 에셋. `Main_Scene`·`Packages/*`·`.vscode/`·`ProjectSettings/` 는 담지 않는다
- 커밋 `[Design] 현장 짐 보관소 꾸미기·증거 6개 배치`, PR `--base main`(본문 템플릿 형식, 범위·용량)
- **seo 경로가 섞이면 사용자가 에디터에서 확인하고 직접 머지한다**(바인딩 4절). `Assets/Jeong/` 만이면 채팅 보고 → 사용자 승인 → `gh pr merge <번호> --merge --delete-branch --admin`
- 머지 뒤 `git switch main` → `git pull --ff-only origin main`

**차단을 만났을 때**: 분류기가 "명령이 복잡해 워크트리 안에 머무는지 확인할 수 없다" 며 묶은 명령을 막으면 하나씩 나눠 실행은 된다. 그 밖의 차단은 우회하지 말고 멈춰서 정확한 문구를 보고한다. **`Server/` 는 건드리지 않는다**(한지호 작업 중).

## 7. 보고서·정리

`Docs/Reviews/2026-10-13_Integration_FieldRoomKeep.md` — 쓴 에셋 표, 증거 6개 위치·상호작용 값, 4장 표, 사용자 답·고친 값, 스크린샷 경로, `git add -f` 수·용량.

`## 문서 영향`: `Specs/Field_Structure.md`(room_keep 완료·담당 정서윤), `SUMMARY.md` 현장 행.

정리: 이 세션 cwd·`docs-interrogation-room`(브레인)은 지우지 않는다. 그 밖에 `git worktree list` 에 지난 라운드 것이 남아 있으면 **지우기 직전 재확인**(브랜치·열린 세션·커밋 안 된 파일) 뒤 정리하고, 어긋나면 보고만 한다.
