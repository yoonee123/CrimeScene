# 통합 지시: 현장 방 문(258) + 미끼 가구 더 늘리기 + 진입 안내 5줄

- 대상 브랜치:
  - **`feat/unity-258-room-door`** PR **#479** (검증 head `6c0e1a183efee8e2e2c4b0e8aee11dbe9c847e02`) — `Assets/Jeong/Scripts/` 셋(`RoomDoor`·`FieldRoomTimer`·`FieldAim`) + S2 보고서(Claude 머지 — 사용자 채팅 승인)
  - → 머지 뒤 배치는 **`feat/field-room-door-scene`**(이 세션이 `origin/main` 에서 만든다)
- 작성: `[브레인] 발표 마감 (10-14 인계)`, 2026-10-15
- 명세 `Specs/Field_Room_Door.md` 6장. S2 보고서(PR 브랜치) `Reviews/2026-10-14_S2_FieldRoomDoor.md` 통합 메모, **S3 보고서(main) `Reviews/2026-10-14_S3_FieldRoomDoor.md` 4장 표(문간마다 배치 조건)·F1**
- 미끼 후보: `Reviews/2026-10-14_Integration_FieldDecoys.md` 6장 끝(브레인 판단용 후보)
- Jira **UNITY-258**. 작업 보드: 착수 때 `INTEGRATION_READY`, 씬 PR 머지 뒤 `INTEGRATED`
- 성격: 코드 PR 머지 + `Field.prefab` 배치(에디터) + Play 확인 + 사용자 확인. 메인 트리에서, UnityMCP 인스턴스가 **CrimeScene** 인지 매번 확인(세션에 Unity 도구가 안 붙었으면 `http://127.0.0.1:8080/mcp` 에 JSON-RPC 직접)
- **착수 조건**: ① 258 VERIFIED ② 원격 head 가 위 해시 ③ 메인 트리가 비어 있다 — **대화창(255)·로그인(257) 통합이 끝난 뒤**. 브레인이 알린다

## 0. 브레인 판단

- **미리보기 생략** — 문이 배치돼야 써 볼 수 있다. 사용자 확인은 4장 3층에서 한 번에
- **미끼 더 늘리기**(사용자 3층 답 2026-10-14 "더 늘리기")를 같은 `Field.prefab`·같은 방이라 이 통합에 합친다 — **방마다 지금 3 → 5개** ⚠1(3층 확인)
- **진입 안내는 5줄로**(명세 5장 — 방 문 동작과 맞춘다) ⚠2
- 258 S2·S3 세션은 **통합 확인(3장·4장)이 끝날 때까지 보관하지 않는다**(사용자 결정) — 코드 머지 전에 `git worktree list` 로 `feat/unity-258-room-door` 를 잡은 워크트리가 없는지만 본다(있으면 브레인에 알리고 기다린다 — 브레인이 S2 에 브랜치를 놓게 한다). 씬 PR 머지 전에 브레인에 보관 요청 → 회신 받고 진행
- 조작 가구 윤곽선은 **모두 끈다**(사용자 2026-10-14) — 새 미끼도 `highlight` false

## 편집 허용 파일

- `Assets/Jeong/Prefabs/Field.prefab` — 에디터로만. 다섯 방 문간(문틀·문짝·`blocker`·`exitArea`, `RoomDoor`), `FieldRoomTimer.rooms[i].door` 연결, `Room_room_keep`·`Room_room_panel` 아래 미끼 가구, `FieldEntryGuide` 의 `messages`
- `git add -f` 할 `Assets/Assets/seo/` 의 새로 쓰게 된 에셋(+ `.meta`) — 되도록 없게(`Door_1.fbx` 는 git 에 있다)
- `Docs/Reviews/2026-10-15_Integration_FieldRoomDoor.md`

`.cs`·`Main_Scene`·팀원 방 안쪽 가구·증거·조력자 트리거·표지판은 바꾸지 않는다. 현장을 Play 하면 URP 가 `Main_Scene` 조명에 `UniversalAdditionalLightData` 를 붙여 씬이 dirty 가 된다 — 저장·커밋하지 않는다.

## 1. 순서

1. `[통합]` 선언 → 착수 조건 셋 → `task_guard.py set UNITY-258 INTEGRATION_READY --role integration`
2. 메인 트리 `main`·깨끗(MCP 줄 제외) → `git pull --ff-only origin main`
3. 범위 확인: `git diff --stat origin/main...origin/feat/unity-258-room-door` 가 S3 보고서 1장 범위뿐인지
4. 브랜치 점유 확인(0장) → 채팅에 검증 결과 보고 → **사용자 채팅 승인 뒤** `gh pr merge 479 --merge --delete-branch --admin` → `git pull --ff-only origin main`
5. `git switch -c feat/field-room-door-scene` → 에디터 컴파일 에러 0 → 2장 → 3장 → 4장 → 5장

## 2. 배치

### 2-1. 방 문 다섯 — 명세 6장 + **S3 4장 표 그대로**
- 다섯 방 문간에 사무실 문과 같은 **`Door_1.fbx`**(현장 후속이 출구 문에 쓴 것과 같은 방식) — 문틀 + 문짝. 경첩 피벗을 맞춘 부모 Transform = `leaf`
- **S3 조건(꼭)**: `leaf` 는 **닫힌 모양으로 저장**, fbx 자체 콜라이더는 끈다, `blocker`·`exitArea` 를 `leaf` 아래에 두지 않는다 / `blocker` = BoxCollider 솔리드(트리거 아님), **중심을 벽선(z = ±2)에** — 방 쪽 면이 북쪽 방은 z ≥ 1.77, 남쪽 방은 z ≤ −1.77 (S3 F1: 막이가 복도 쪽으로 밀리면 `area` 와 사이 틈에서 문이 다시 열려 2분 안에 나간다) / `exitArea` = 트리거, 방 `area` 안, 닫힌 문 앞(z ≈ ±2.48 자리)을 넉넉히 — 약 1 × 2 × 1 을 벽에 붙여 / `area` 는 지금 그대로(바꾸면 F1 다시 확인) / `RoomDoor` 는 켜진 채
- 기존 `doorBlocker`(보이지 않는 막이)는 그대로 둔다(폴백)
- 문짝이 열린 각도에서 통로·방 안 가구·표지판·증거 트리거를 막지 않게(안쪽·바깥쪽 여는 방향은 문간마다 보고 정한다)
- `FieldRoomTimer.rooms[i].door` ← 그 방 `RoomDoor`(다섯 모두)

### 2-2. 미끼 가구 더 — 짐 보관소·심사 사무실 각 +2 ⚠1
- 후보(미끼 통합 보고서 6장): 짐 보관소 — 남은 사물함 문, 선반 위 상자 / 심사 사무실 — 서류 캐비닛 왼쪽 문, 보드 아래 낮은 장 서랍, 서랍장 아래 서랍들
- `FieldInteractable`, `revealTargets` 비움, `highlight` **false**, 안내는 증거 가구와 같게. 앞 통합이 뺀 둘(옷장 왼쪽 문 — 옆 가방과 겹침, 의자 뒤 진열장 서랍 — 통로 0.58 m)은 다시 쓰지 않는다
- 동선 0.9 m·증거 가리지 않기·점 에임 그대로(앞 지시서와 같다)

### 2-3. 진입 안내 5줄 ⚠2 (`Field/FieldEntryGuide` 의 `messages`)
1. `현장에 도착했다. 조사할 방은 다섯 곳.`
2. `방에 들어가면 문이 닫히고, 2분이 지나야 열린다.`
3. `증거를 다 찾았으면 문 앞에서 E 를 두 번 눌러 먼저 나올 수 있다.`
4. `제한 시간 안에 최대한 많은 증거를 찾아라.`
5. `수사를 마치면 복도 서쪽 끝 문으로 심문실에 간다.`

## 3. 2층 확인 (통합 혼자)

키를 넣을 수 없으면 메서드·검증 메뉴로 하고 그렇게 적는다. 실서버 획득을 했으면 `/api/inventory/reset` 으로 되돌린다. `/use` 금지.

| # | 확인 | 기대 |
|---|---|---|
| 1 | 방에 들어섬(다섯 방) | 문이 닫히고 `02:00` |
| 2 | **문간마다 "문에 등 대고 뒤로 계속 걷기"(앉은 채 포함)** — S3 권고 | 못 나간다, 끼이지 않는다, 문이 다시 열리지 않는다 |
| 3 | 닫힌 문 앞(안쪽) | `방에서 나가기 [E]` → E → `한 번 더 누르면…` → E → 문 열림·알림, 그 방 증거·가구에 점이 안 생김 |
| 4 | 끝난 방에서 나감 | 문이 닫히고 다시 못 들어감 |
| 5 | `검증: 지금 방 남은 시간 5초로` | 0 → 문 열림·`00:00`·알림, 줍기 안 됨 → 나가면 닫힘 |
| 6 | 다섯째 방 끝 | 문을 열지 않고 바로 심문실(페이드) |
| 7 | 다시 하기 → 현장 | 문 다섯 모두 열린 채, 진입 안내 5줄이 한 번 |
| 8 | 미끼 가구(방마다 5) | 열림·드러남 0·윤곽선 없음, 증거 가구 그대로 |
| 9 | 조력자 안내·앉기·점 에임·출구 문 | 지금처럼 |
| 10 | 콘솔 | 에러 0 |

스크린샷은 `Docs/Reviews/images/2026-10-15_FieldRoomDoor/` 에.

## 4. 3층 — 사용자에게 "이것만 봐 주세요"

방 하나에 들어가 2분(또는 검증 메뉴로 5초) + 일찍 나가기를 직접 해 보게 에디터를 띄워 둔다.
1. **방 문** — 닫히는 느낌·속도·각도(⚠ 명세 ⚠1 90°·0.5초), 일찍 나가기 안내 문구(명세 ⚠2·⚠3)
2. **진입 안내 5줄**(⚠2)
3. **미끼 가구** — 방마다 5개면 됐는가(⚠1)

값·문구·배치는 그 자리에서 고쳐 "사용자 확정값" 표에. 새 기능·동작 변경 요청은 모아서 브레인에.

## 5. git

- 범위: `Field.prefab`, (있으면) 새 seo 에셋. `Packages/*`·`.vscode/`·`ProjectSettings/`·`Main_Scene` 은 담지 않는다
- 커밋 `[Design] 현장 방 문 다섯·미끼 가구 더·진입 안내 5줄`, PR `--base main`. **PR 제목·브랜치에 작업 id 를 넣지 않는다**
- **보관 요청 — 씬 PR 머지 전에**(0장)
- seo 경로가 섞이면 사용자 직접 머지, `Assets/Jeong/` 만이면 채팅 보고 → 사용자 승인 → `gh pr merge <번호> --merge --delete-branch --admin`
- 머지 뒤 `git switch main` → `git pull --ff-only origin main` → `task_guard.py set UNITY-258 INTEGRATED --role integration`

**차단**: 우회하지 말고 멈춰서 정확한 문구를 보고한다.

## 6. 보고서

`Docs/Reviews/2026-10-15_Integration_FieldRoomDoor.md` — 머지한 PR 번호·해시, 문간마다 실제 배치(`leaf`·`blocker`·`exitArea` 위치·크기, 여는 방향), 더한 미끼 표, 3장 표, 사용자 답·확정값, 스크린샷 경로.

`## 문서 영향`(S2·S3 보고서 끝 절을 확인해 적는다): `Specs/Field_Flow_Timer.md` 5-1(`RoomEntry.door`)·5-2(시간 끝 동작), `Specs/Field_Room_Door.md` 6장(S3 배치 조건), `Specs/Field_Structure.md`(방 문·미끼 수), `SUMMARY.md` 현장 흐름, `Planning/남은작업_2026-10-27.md`.

Jira 반영용: **UNITY-258** — 완료 전이는 브레인.

## 7. 정리 (지우기 직전에 `git worktree list` 브랜치·`list_sessions` 열린 세션·커밋 안 된 파일 재확인. 어긋나면 지우지 않고 보고. 손으로 지우지 않는다 — 실패하면 `~/.claude/tools/find_worktree_procs.ps1 -Path <폴더>` 목록을 붙여 사용자에게 수동 삭제 요청)

| 대상 | 조건 |
|---|---|
| 258 S2·S3 의 워크트리(보관 때 앱이 정리 — 남았으면 그때 이름 확인), 로컬 브랜치 `feat/unity-258-room-door`·`docs/s3-field-room-door` | 세션 보관 뒤 |
| 원격 `feat/field-room-door-scene` | 머지 때 삭제 |

**지우지 않는 것**: 이 세션의 cwd, `brain-presentation-1014`(브레인), 아직 열린 다른 세션의 cwd — 앱이 보관된 폴더를 새 세션에 다시 배정한다(예: 로그인 통합 cwd `xenodochial-cohen-3c92c0`). 이름이 아니라 그때의 `list_sessions` cwd 로 판단한다.

## ⚠ 확인 필요

- **⚠1 미끼 방마다 5개**
- **⚠2 진입 안내 5줄 문구**
