# 통합 지시: 팀원 방 셋(프레스룸·숙소·대기실)을 현장에 합치기

- 대상 브랜치: 방마다 **`feat/field-room-<room>`**(이 세션이 `origin/main` 에서 만든다 — `press` → `lodging` → `stay` 순서). 코드 PR 없음
- 작성: `[브레인] 발표 마감 (10-15 인계)`, 2026-10-16
- 요청: 사용자 "빨리 팀원 현장 프리팹들 메인에 합치자. 그게 제일 급해"(2026-10-16). 팀원 폴더 편집은 바인딩 3-1(확인 후 편집) — **사용자가 세 팀원에게 "지금부터 방 씬을 만지지 말라" 고 알린다**(동시 편집 방지)
- 근거: `Specs/Field_Structure.md` 5-0(팀원은 연습 씬, 프리팹은 통합이 만든다)·5장 방 프리팹 계약·5-1 증거 샘플·6장 DB 증거 목록, `Specs/Field_Interaction.md`(숨김 증거·미끼 가구), `Specs/Field_Aim.md` 6장(배치 요령)
- 작업 보드 대상 아님(통합 전용)
- 성격: 메인 트리 + 에디터(UnityMCP 인스턴스 **CrimeScene**). 방마다 연습 씬 → `Room_<room_id>.prefab` → `Field.prefab` 자리 교체 → 2층 → 3층 → 씬 PR(사용자 머지)
- **착수 조건**: 메인 트리 `main`·깨끗(MCP 두 줄만). 지금 다른 통합 없음. 대기실은 `Integration_2026-10-16_RoomStaySlim.md` 의 PR 이 사용자 머지된 뒤

## 0. 지금 상태 (2026-10-16 브레인 조사)

| 방 | 담당 | 연습 씬(main) | 증거 (DB — `Field_Structure.md` 6장) | 알려진 문제 |
|---|---|---|---|---|
| `room_press` 프레스룸 | 김서연 | `Assets/Sleepyeon/Field_room_press.unity/Field_room_press.unity`(#440 — 씬이 같은 이름 **폴더** 안에 있다) | `endorphin`·`hong_notebook`·`stocking`(3) | 줍기 4개 중 `stocking`·`endorphin` 오브젝트의 `itemId` 가 `hong_notebook`, 여분 줍기 `item`(`hong_notebook`) 하나. 서류 더미·핸드백·책상 칸막이가 쓰는 **재질 3개가 저장소에 없음**(guid `cd0828b7…`·`04b6f014…`·`acbc4870…` — 분홍). 서랍 열기는 미구현(위치만) |
| `room_lodging` 숙소 | 한지호 | `Assets/Jeong/Scenes/FieldPractice/Field_room_lodging.unity`(#496 — 원본 연습 씬을 그대로 고침) | `credit_card`·`insulin`·`park_diary`·`park_sp`·`park_tb`·`yearbook`(6) | 가구(프리팹 인스턴스) 약 30개, **증거는 샘플 `insulin` 하나뿐** — 다섯 개를 이 통합이 놓는다 |
| `room_stay` 대기실 | 채연주 | 슬림 PR 머지 뒤 `Assets/Yeonju/Scenes/fieldpractice-room_stay.unity` | `alimony`·`energy_drink`·`loan_contract`·`makeup_bag`·`training`(5) | 줍기 5개가 **모두 `makeup_bag`** — 오브젝트 이름 보고 고친다(슬림 PR 본문에 이름표) |

공통: 팀원 방에 미끼 가구 2~3개(사용자 요청 2026-10-14)·**조작 가구 윤곽선 끔**(`highlight` false)은 아직 안 됐다 — 이 통합이 한다.

## 1. 순서 (방마다 반복 — 프레스룸 → 숙소 → 대기실)

1. `[통합]` 선언 → 메인 트리 `main`·깨끗 → `git pull --ff-only origin main` → `git switch -c feat/field-room-<room>`
2. 연습 씬을 열어 `Room_<room_id>` 아래를 본다(가구·증거·미끼·콜라이더·재질). **빠진 참조**(Missing·분홍 재질)를 목록으로
3. 고치기(에디터로, 2장)
4. `Room_<room_id>` 를 **그 팀원 폴더의 `Prefabs/Field/Room_<room_id>.prefab`** 으로 만든다(5장 계약 — 원점 바닥 중앙, 회전 0·스케일 1, 12×8×3 안, 바닥·벽·천장·문 없음). 쓰인 seo 에셋(`Assets/Assets/seo/…`, git 무시 폴더)은 `git add -f`(+ `.meta`) — 되도록 쓰는 것만
5. `Assets/Jeong/Prefabs/Field.prefab` 의 그 방 자리 표시(`Room_<room_id>` 빈 루트·샘플)를 새 방 프리팹 인스턴스로 바꾼다(4장 좌표). 문(`RoomDoor`)·표지판·방 `area`·타이머 연결은 그대로
6. 2층(3장) → 3층(4장) → 5장 git → 다음 방

## 2. 방마다 고칠 것

- **증거**: DB 목록과 **정확히 같은 수·`itemId`**. 부모 오브젝트 = `itemId` 이름, `EvidencePickup`(`hideWhenAcquired` true)·트리거 `BoxCollider` 1.5 m(스케일 1)·자식에 보이는 메시(5-1). 숨김 증거는 `FieldInteractable.revealTargets`(`Field_Interaction.md`) — 팀원이 숨김으로 둔 의도가 보이면 따르고, 없으면 노출 1~2 + 숨김 나머지로 제안해 3층에서
- **숙소 증거 다섯 놓기**: 가구(침대 협탁·서랍·가방·책상 등)에 어울리게. 한미녀 결정적 증거 넷(`yearbook`·`credit_card`·`insulin`·`park_sp`)이 모두 숙소에 있으니(`Field_Structure.md` 6장) **너무 쉽지도 숨기 어렵지도 않게** — 배치안을 3층 전에 채팅에 표로 보이고 사용자 확인
- **프레스룸**: `itemId` 둘 고치기, 여분 `item` 줍기 지우기, **빠진 재질 3개는 같은 팩(`LeartesStudios/NewsRoom`)의 비슷한 재질로 대체**(대체 표를 보고서에), 서랍 열기는 미끼·숨김에 필요하면 `FieldInteractable` 로
- **대기실**: `itemId` 넷 고치기(슬림 PR 본문 이름표 + 오브젝트 모양으로)
- **미끼 가구 방마다 2~3개**(열어도 빈 것, `revealTargets` 비움, 안내는 증거 가구와 같게), **모든 조작 가구 `highlight` false**
- 점 에임: 증거·조작 가구는 켜진 렌더러가 있어야 한다. 위아래로 붙은 두 대상은 아래 것이 잡히기 어렵다(`Field_Aim.md` 6장)
- 동선 0.9 m, 문간·문짝 열림 각도 막지 않기, 작은 소품 콜라이더 없음

## 3. 2층 (통합 혼자)

키를 넣을 수 없으면 메서드·위치 옮기기로 하되, **방 진입은 문·복도를 거쳐서**(순간이동이면 방 진입이 안 잡힐 때가 있다 — 흐름 플레이 보고). 실서버 획득은 끝나면 `/api/inventory/reset`, `/use` 금지.

| # | 확인 | 기대 |
|---|---|---|
| 1 | `Main_Scene` Play → 현장 → 그 방 | 문 닫힘·2분, 가구가 보이고 분홍·Missing 없음 |
| 2 | 증거 전부 줍기 | `수집 [E]` → 획득, `[EvidenceState]` 획득 수 = DB 수, 수첩에 나타남 |
| 3 | 숨김 증거 | 가구 열기 → 드러남 → 줍기 |
| 4 | 미끼 | 열림·드러남 0·윤곽선 없음 |
| 5 | 일찍 나가기·시간 끝 | 지금처럼 |
| 6 | 연습 씬 | 연습 씬이 그 방 프리팹을 쓰게 바뀌었으면 열어서 깨지지 않는지(바꾸지 않았으면 그대로) |
| 7 | 콘솔 | 에러 0 |

## 4. 3층 — 사용자에게 "이것만 봐 주세요" (방마다 또는 셋 모아서)

1. 방 모양·분위기(가구·조명)
2. 증거 위치·찾기 난이도(숙소는 배치안 표 먼저)
3. 미끼 가구

값·배치는 그 자리에서 고쳐 확정값 표에. 새 기능 요청은 모아 브레인에.

## 5. git

- 방마다 PR 하나: `Field.prefab`(Jeong), 그 팀원 폴더의 방 프리팹·고친 연습 씬, `git add -f` 한 seo 에셋. `Packages/*`·`.vscode/`·`ProjectSettings/`·`Main_Scene`(Play 잡음)은 담지 않는다
- 커밋 `[Design] 현장 <방 이름> 합치기 — 증거 <n>·미끼 <m>`. 팀원 폴더·seo 가 섞이므로 **사용자 직접 머지**. 분류기가 막으면 우회하지 않는다
- 머지 뒤 `git switch main` → `git pull --ff-only origin main` → 다음 방

## 6. 보고서

`Docs/Reviews/2026-10-16_Integration_TeamRooms.md`(방마다 절) — 고친 것(증거 `itemId` 전·후, 지운 것, 대체 재질 표, 놓은 증거·미끼 위치), 방 프리팹 경로, `git add -f` 한 seo 에셋 목록·용량, 3장 표, 사용자 답·확정값. docs PR(머지는 브레인).

`## 문서 영향`: `Specs/Field_Structure.md` 5-0 방별 상태 표(세 방 완료)·6장 배치, `204_rooms_notebook.md`(있으면), `SUMMARY.md` 현장, `Planning/남은작업_2026-10-27.md` A-2·B 표.

## 7. 정리

지우기 직전 재확인(`git worktree list`·`list_sessions` cwd·커밋 안 된 파일). 손으로 지우지 않는다. 대상: 이 라운드의 머지된 로컬 브랜치. **지우지 않는 것**: 이 세션 cwd, 브레인 워크트리 `brain-presentation-1015`·`brain-presentation-1014`, 열린 다른 세션의 cwd(앱이 옛 폴더를 새 세션에 다시 배정한다 — 이름 말고 그때의 cwd 로). 남은 옛 폴더(`brain-presentation-1014`, 흐름 플레이 cwd)는 `list_sessions` 로 열린 세션이 없으면 정리 대상 — 브레인에 묻고.
