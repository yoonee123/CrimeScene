# 통합 지시: 현장 묶음 — 흐름 연결(97)·점 에임(250)·앉기(251)·수첩 토글(252)

- 대상 브랜치(코드 PR 넷, 검증 head):
  - **`feat/unity-97-field-flow`** PR **#418** `47498e5` — `ScreenFader`·`ZoneDoor`·`FieldRoomTimer` 신규
  - **`feat/unity-250-field-aim`** PR **#421** `c5c4b19` — `FieldAim` 신규 + `FieldPrompt`·`EvidencePickup`·`FieldInteractable`
  - **`feat/unity-251-crouch`** PR **#417** `4bbc5ed` — `PlayerController`·`RoundBreakPanel`
  - **`feat/unity-252-notebook-zone`** PR **#427** — `NotebookToggle`. 검증 head 는 S3 보고서 `Docs/Reviews/2026-10-13_S3_NotebookZoneGuard.md` 에 적힌 값
  - → 넷 머지 뒤 씬·프리팹 배치는 **`feat/field-bundle-scene`**(이 세션이 `origin/main` 에서 만든다)
- 작성: `[브레인] 발표 마감 (10-13 인계)`, 2026-10-13
- 명세: `Specs/Field_Flow_Timer.md`(7장)·`Specs/Field_Aim.md`(6장)·`Specs/Player_Crouch.md`(3장)·`Specs/Notebook_Zone_Guard.md`(3장)
- S2 보고서(각 PR 브랜치): `Reviews/2026-10-13_S2_FieldFlowTimer.md`(5장 통합 메모)·`S2_FieldAim.md`(6장)·`S2_PlayerCrouch.md`·`S2_NotebookZoneGuard.md`. S3 보고서(main): `Reviews/2026-10-13_S3_FieldFlowTimer.md`(6장)·`S3_FieldAim.md`·`S3_PlayerCrouch.md`·`S3_NotebookZoneGuard.md`
- Jira **UNITY-97·250·251·252**. 작업 보드: 착수 때 넷 다 `INTEGRATION_READY`, 씬 PR 머지 뒤 넷 다 `INTEGRATED`
- 성격: **코드 PR 4개 머지 + 프리팹·씬 배치(에디터) + Play 확인 + 사용자 확인.** 메인 트리로 `cd` 해서 작업한다. 사용자가 메인 트리에서 에디터를 연다. UnityMCP 인스턴스가 **CrimeScene** 인지 매번 확인
- **착수 조건**: ① 넷 다 **VERIFIED** ② 원격 head 가 위 값 ③ **메인 트리가 비어 있다** — 녹화 도구·엔딩 통합(`Integration_2026-10-13_DemoEnding.md`)이 `main` 으로 돌아온 뒤. 브레인이 알린다 ④ **PR #422(짐 보관소 소품, `Field.prefab`)가 main 에 머지돼 있다** — 같은 프리팹을 만지므로 그 위에서 한다(S3 250 F5)

## 0. 브레인 판단

- **미리보기 생략**: 메인 트리가 통합 둘에 줄 서 있어 따로 미리보기를 하지 않는다. 사용자 확인은 4장 3층에서 한 번에 한다
- **마지막 방 알림이 거의 안 보이는 것(S2 97 J6) — 그대로 둔다**
- **조력자 대사 동안 방 시간이 멈추는 것(S2 97 J1, S3 N3) — 받아들인다.** 3층에서 사용자에게 알린다
- **점 에임은 팀원 연습 씬에도 들어간다(S3 250 F1).** 연습 씬 6개가 `Field.prefab` 을 품고 있어 `FieldAim` 을 붙이면 거기서도 점으로 가리켜야 E 가 된다. 실제 게임과 같아지므로 그대로 둔다 — 사용자가 팀원에게 알린다(브레인이 전달문을 준비). 그래서 **폴백(FieldAim 없음) 확인은 코드 머지 뒤·`FieldAim` 부착 전에** 한다(2장 3번)
- 앉기 키는 C 토글 + 왼쪽 Ctrl 누르는 동안(⚠, 사용자 미확정). 에디터 Play 중에는 Ctrl+W·A·S·D 가 에디터 단축키와 겹칠 수 있으니 **Play 확인은 C 토글로 걷는다**(S3 251 F1)

## 편집 허용 파일

- `Assets/Jeong/Prefabs/Field.prefab` — 에디터로만. `FieldUI` 에 `FieldRoomTimer`·`FieldAim`·UI, 방 영역·출구·문 막이·스폰·현장 출구
- `Assets/Main/Office Room.prefab` — 에디터로만. 오프닝 출구 트리거·`ZoneDoor`·안내 UI
- `Assets/Main/Main_Scene.unity` — 에디터로만. 페이드 캔버스·`ScreenFader`, `GameFlowManager`(`startZone`, Field 구역 확인), `RoundBreakPanel.forensicsListBox`, 현장 플레이어 `allowCrouch`(현장 플레이어가 씬에 있으면)
- `Docs/Reviews/2026-10-13_Integration_FieldBundle.md` (보고서 — docs PR)

`.cs`·팀원 폴더·`Server/` 는 바꾸지 않는다. 씬 잡음은 hunk 단위로 뺀다. 조력자 대사 트리거(`room_*_Trigger`)는 건드리지 않는다.

## 1. 순서

1. `[통합]` 선언 → 착수 조건 넷 확인 → 넷 다 `task_guard.py set <id> INTEGRATION_READY --role integration`
2. 메인 트리 `main`·깨끗(`Packages/*` MCP 줄 제외) → `git pull --ff-only origin main`
3. 범위 확인: 각 PR 의 `git diff --stat origin/main...origin/<브랜치>` 가 위 파일(+`.meta`)·S2 보고서뿐인지. 넷 사이 파일 겹침 0
4. **보관 요청 — 머지 전에**: 브레인에 "UNITY-97·250·251·252 S2·S3 세션 보관 요청" → 회신 받고 진행. `git worktree list` 로 네 브랜치를 잡은 워크트리가 없는지(잡혀 있으면 G-wt 가 막는다)
5. 채팅에 검증 결과(S3 판정·해시, diff 범위) 보고 → **사용자가 이 세션 채팅에서 PR 마다 직접 승인** → `gh pr merge <숫자> --merge --delete-branch --admin` 을 숫자를 직접 적은 한 줄씩(418·421·417·427) → `git pull --ff-only origin main`
6. `git switch -c feat/field-bundle-scene` → 에디터 컴파일 에러 0 → 2장 → 3장 → 4장 → 5장

## 2. 배치

S2 보고서 통합 메모와 S3 "통합에 넘길 것" 을 그대로 따른다. 아래는 요약과 덧붙임.

1. **페이드**(`Main_Scene`): `GameManager` 아래 상시 켜진 Overlay 캔버스(정렬 순서 최상, `GraphicRaycaster`) + 전체 화면 검은 `Image`(알파 0) + `ScreenFader`(`fadeImage` 연결)
2. **오프닝 출구**(`Office Room.prefab`): 사무실 문 앞 바닥 트리거 상자(높이 2 m 정도, 피벗이 들어가게) + `ZoneDoor`(target `Field`, `현장으로 출발`, **`startLocked = false`**) + 사무실 캔버스의 작은 안내 UI(`promptRoot`·`promptLabel`, 전화 안내 패널과 겹치지 않게)
3. **폴백 확인 — `FieldAim` 붙이기 전에**: Play → `검증: Field 로` → 증거·가구 트리거 안에서 안내가 `수집 [E]`/`조사하기 [E]` 모양으로 뜨고 E 가 먹는다(점 없음). 결과를 보고서에 적는다
4. **현장 타이머**(`Field.prefab` `FieldUI`): `FieldRoomTimer` + 위 가운데 타이머 UI(`timerRoot`·`timeLabel` 크게·`roomLabel`, 명세 2장 기준 그림) + `noticeLabel`. `rooms` 5개 — `area`(**켜진** 트리거, 방 안쪽 12 × 8 × 3, 바닥보다 조금 아래부터, 복도에 안 삐져나오게) · `exitPoint`(문 앞 복도, 문 벽에서 0.8 m 이상, **조력자 트리거 안이 아니게**) · `doorBlocker`(문 통로 0.95 × 2.3 솔리드, 꺼 둠). `playerSpawn` = `(−16, 0, 0)` 동쪽
5. **현장 출구**: 복도 서쪽 끝 트리거 + `ZoneDoor`(target `Interrogation`, `수사 마치고 심문실로`, `confirmTwice = true`, `promptRoot`·`promptLabel` 비움). `playerSpawn`·증거 트리거와 겹치지 않게
6. **점 에임**: `FieldUI` 에 `FieldAim`(기본값), 새 자식 `AimDot`(흰 원 6 px + 얇은 어두운 테두리, 중앙, Raycast Target 끔) → `FieldAim.dot`. **`FieldUI` 자체를 점으로 연결하지 않는다.** `EvidencePrompt` 를 점 바로 아래로
7. **앉기**: 현장 플레이어의 `PlayerController.allowCrouch` 켬(심문실·사무실 플레이어는 끈 채)
8. **감정 목록 칸**: `RoundBreakPanel.forensicsListBox` ← **`RoundUI/BreakPanel/ForensicsList`**(회색 배경 — 비워 두면 원래 증상이 남는다)
9. **`GameFlowManager`**: Field 구역이 `zones` 에 있는지 확인(없으면 등록), **`startZone = Opening`**

## 3. 2층 확인 (통합 혼자)

키를 넣을 수 없으면 메서드·검증 메뉴로 하고 그렇게 적는다. 실서버 `/use` 금지. 증거 획득을 했으면 끝나고 다시 하기로 되돌린다.

| # | 확인 | 기대 |
|---|---|---|
| 1 | Play 시작 | 오프닝부터. 독백 → 전화 → 문 앞 `현장으로 출발 [E]` → 페이드 → 현장 복도 시작 자리 |
| 2 | 짐 보관소 들어감 / 복도로 나옴 / 다시 들어감 | `02:00` + `짐 보관소`, 복도에선 숨고 멈춤, 이어서 줄어듦 |
| 3 | `검증: 지금 방 남은 시간 5초로` | 30초 이하 빨강 깜빡임 → 0 에서 문 앞 복도로 + 알림, 그 방 문 막힘 |
| 4 | 다섯 방 차례로 5초로 | 다섯째에서 심문실로 |
| 5 | 방 안에서 F9(녹화 도구가 붙어 있으면) 또는 `검증: Interrogation 으로` | 타이머·알림 사라짐, 에러 0 |
| 6 | 심문실 → `검증: Field 로` | 방 시간 모두 `02:00`, 막았던 문 열림 |
| 7 | 현장 출구 E 한 번 / 두 번 | 확인 문구 / 심문실 |
| 8 | 점 에임 | 증거를 가리키면 `수집 [E]`, 시선을 돌리면 사라지고 E 무반응. 가구 `조사하기 [E]` → 연 뒤 안의 증거 `수집 [E]`(증거 우선). 그 E 로 증거가 같이 주워지지 않음. **닫힌 `Closet`·`Locker_M`·`Shelf_N` 앞에서 시선을 크게 돌리면 안내가 사라지는지**(S3 250 F3). 짐 보관소 증거 6개 모두 가리켜 주울 수 있는가 — 작은 것이 어려우면 `boundsPadding` 조정 |
| 9 | 수첩(Tab) 연 채 `검증: Interrogation 으로` | 수첩 닫히고 심문실에서 바로 시선·이동. 엔딩·오프닝에서 Tab 무반응, 현장·심문실 평소대로 |
| 10 | 앉기(C 토글로 걷기) | 시선 낮아짐·느려짐, 짐 보관소 선반 밑이 보임. 심문실에서 C 무반응, 착석·일어서기 높이 그대로 |
| 11 | 쉬는 시간 감정 0건 | 회색 칸 없음 |
| 12 | 조력자 대사가 뜨는 방에 처음 들어감 | 대사 동안 타이머 멈춤, 뒤에 줄어듦 |
| 13 | 다시 하기 | 오프닝부터, 방 시간 초기화 |
| 14 | 콘솔 | 이번 작업 에러 0 |

스크린샷은 `Docs/Reviews/images/2026-10-13_FieldBundle/` 에 남긴다(에디터를 닫으면 `Temp/` 가 지워진다).

## 4. 3층 — 사용자에게 "이것만 봐 주세요"

빌드·창은 통합이 띄워 둔다. 셋으로 묶는다.
1. **처음부터 짐 보관소까지 한 번** — 페이드 길이(0.4 / 0.1 / 0.4 초), 타이머 크기·위치·30초 깜빡임이 괜찮은가. 조력자 대사 동안 타이머가 멈추는 것을 알린다
2. **점 에임** — 점 크기, `수집 [E]` 위치, 작은 증거(유리 조각·휴대폰) 맞히기가 쉬운가
3. **앉기** — 높이(0.7 m 낮춤)·속도(절반)·키(C·Ctrl)가 괜찮은가

값(⚠) 조정은 그 자리에서 인스펙터로 하고 고른 값을 보고서 "사용자 확정값" 표에 적는다. 새 기능·동작 변경 요청은 모아서 브레인에.

## 5. git

- 범위: `Field.prefab`·`Office Room.prefab`·`Main_Scene.unity`(잡음 hunk 제외), 쓴 seo 에셋이 새로 생겼으면 그것(+`.meta`). `Packages/*`·`.vscode/`·`ProjectSettings/` 는 담지 않는다
- 커밋 `[Design] 현장 묶음 씬 배치 — 흐름 연결·점 에임·앉기·수첩`, PR `--base main`, 본문 템플릿 형식. **PR 제목·브랜치에 작업 id 를 넣지 않는다**(코드 PR 은 이미 머지됨)
- **`Assets/Main/` 이 섞이므로 사용자가 에디터에서 확인하고 직접 머지한다**(`merge_deny`)
- 머지 뒤 `git switch main` → `git pull --ff-only origin main` → 넷 다 `task_guard.py set <id> INTEGRATED --role integration`

**차단**: 분류기가 "명령이 복잡해 워크트리 안에 머무는지 확인할 수 없다" 며 묶은 명령을 막으면 하나씩 나눠 실행은 된다. 그 밖의 차단은 우회하지 말고 멈춰서 정확한 문구를 보고한다.

## 6. 보고서

`Docs/Reviews/2026-10-13_Integration_FieldBundle.md` — 머지한 PR 번호·해시, 2장 실제 배치(좌표·연결), 폴백 확인 결과, 3장 표, 사용자 답·확정값, 스크린샷 경로.

`## 문서 영향` (S2 보고서 끝 절을 확인해 적는다):
- `Specs/Game_Flow_Manager.md` 9장 5번(전환 때 수첩 닫기 — 해소), `startZone` Opening
- `205_audio_sequence.md` 2장 — 오프닝 출구(사무실 문 `ZoneDoor`, 전화 신호 연결 전까지 처음부터 열림)
- `202_interrogation.md` 스크립트 표 — `ScreenFader`·`ZoneDoor`·`FieldRoomTimer`·`FieldAim` 신규, `FieldPrompt`·`EvidencePickup`·`FieldInteractable`·`PlayerController`·`RoundBreakPanel`·`NotebookToggle` 갱신
- `201_common.md` 3장(통합 씬 구성), `SUMMARY.md`(현장·흐름 관리자 줄)
- `Specs/Field_Interaction.md` 4·7장(점 에임), `Specs/Field_Structure.md` 5장 — **팀원 계약 추가: 증거·조작 가구는 자기나 자식에 켜진 렌더러가 있어야 점으로 가리킬 수 있다**

Jira 반영용: **UNITY-97·250·251·252** — 완료 전이는 브레인.

## 7. 정리 (지우기 직전에 `git worktree list` 브랜치·`list_sessions` 열린 세션·커밋 안 된 파일 재확인. 어긋나면 지우지 않고 보고. 손으로 지우지 않는다 — 실패하면 `~/.claude/tools/find_worktree_procs.ps1 -Path <폴더>` 목록을 붙여 사용자에게 수동 삭제 요청)

| 대상 | 조건 |
|---|---|
| 97 S2 `gracious-edison-dae55f`·250 S2 `mystifying-wilbur-07a648`·251 S2 `friendly-noether-b8e5d8`·252 S2, 네 S3 워크트리(이름은 브레인 보관 회신에), 그 로컬 브랜치(`feat/unity-*`·`docs/s3-*`·`claude/*`) | 세션 보관 뒤. 원격은 머지 때 또는 이미 삭제 |
| 원격 `feat/field-bundle-scene` | 머지 때 삭제 |

**지우지 않는 것**: 이 세션의 cwd, `brain-presentation-1013`(브레인), 아직 열린 다른 통합 세션의 cwd.
