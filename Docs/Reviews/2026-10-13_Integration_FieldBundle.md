# 통합 보고: 현장 묶음 — 흐름 연결(UNITY-97)·점 에임(UNITY-250)·앉기(UNITY-251)·수첩 토글(UNITY-252)

- 입력: `Docs/Integration/Integration_2026-10-13_FieldBundle.md` (PR #428)
- 세션: `[통합] 현장 묶음 (UNITY-97·250·251·252)`, 2026-10-13 ~ 14 (착수 조건 대기 뒤 10-14 브레인 신호로 시작)
- 대상 브랜치: `feat/unity-97-field-flow`(#418 `47498e5`) · `feat/unity-250-field-aim`(#421 `c5c4b19`) · `feat/unity-251-crouch`(#417 `4bbc5ed`) · `feat/unity-252-notebook-zone`(#427 `2627912`) → 씬 `feat/field-bundle-scene`(PR **#445**)
- Jira **UNITY-97·250·251·252**. 작업 보드: 착수 때 넷 다 `INTEGRATION_READY`, 씬 PR #445 머지 뒤 넷 다 **`INTEGRATED`**

## 1. 결과 요약

- 코드 PR 넷을 사용자 승인 뒤 머지했다: **#418 → `27cf123`**, **#421 → `92d3df2`**, **#417 → `a00147f`**, **#427 → `7fd9ac6`**
- 씬·프리팹 배치를 `feat/field-bundle-scene` 한 커밋(`6f282a7`)으로 올렸고, **사용자가 PR #445 를 직접 머지했다 → `1499446`**
- 폴백 확인(`FieldAim` 부착 전) 통과. 2층 14항목 중 **13 통과, 1 해당 없음**(12번 — 조력자 대사 트리거가 닿지 않는 자리에 있다, 5-3). 콘솔 에러 0
- 3층: 사용자가 타이머 모양·점 크기를 바꾸라고 했고(즉석 조정, 5-2), 앉기는 그대로 확정. 새 흐름 요청 2건(전화 뒤 텍스트·시작 독백 길이)은 브레인에 넘겼다(5-3)

## 2. 코드 PR 머지

| PR | S3 판정·검증 head | 범위 (`git diff --stat origin/main...`) | 머지 |
|---|---|---|---|
| #418 UNITY-97 | 통과, `47498e5`(원격 head 같음) | `FieldRoomTimer`·`ScreenFader`·`ZoneDoor`(+.meta 셋)·S2 보고서, 7 files +1236 | `27cf123` |
| #421 UNITY-250 | 통과, `c5c4b19` | `FieldAim`(+.meta)·`EvidencePickup`·`FieldInteractable`·`FieldPrompt`·S2 보고서, 6 files +692 −9 | `92d3df2` |
| #417 UNITY-251 | 통과, `4bbc5ed` | `PlayerController`·`RoundBreakPanel`·S2 보고서, 3 files +226 −15 | `a00147f` |
| #427 UNITY-252 | 통과, `2627912` | `NotebookToggle`·S2 보고서, 2 files +157 −2 | `7fd9ac6` |

- 넷 모두 `Assets/Jeong/Scripts/`·`Docs/Reviews/` 만 바꾸고 서로 겹치는 파일 0. 머지 전 `git merge-tree --write-tree origin/main` 충돌 없음
- 보관: 브레인이 디스크 사고(10-13 밤) 때 사용자 승인 아래 S2·S3 여덟 세션을 미리 보관해 두었다 — `list_sessions(include_archived)` 로 여덟 개 모두 보관된 것을 확인했고(지시서 1장 4번), `git worktree list` 에 네 브랜치를 잡은 워크트리가 없었다
- 승인: 사용자가 이 세션 채팅에서 **"418·421·417·427 머지"** 라고 PR 번호를 적어 답했다. 명령은 `gh pr merge <번호> --merge --delete-branch --admin` 을 번호를 직접 적은 한 줄씩
- 메인 트리 `git pull --ff-only` → `7fd9ac6`, 에디터 강제 새로고침 뒤 컴파일 에러 0 — 새·바뀐 스크립트 10개가 모두 `Assembly-CSharp` 에 있다

## 3. 배치 (지시서 2장, 에디터 UnityMCP·인스턴스 `CrimeScene@8d79f934fce3cecd`)

좌표는 `Field` 루트 기준 로컬(루트는 월드 (200, 0, 0)).

| # | 어디 | 무엇 |
|---|---|---|
| 1 페이드 | `Main_Scene` `GameManager/FadeCanvas` | Screen Space Overlay, **정렬 1000**(기존 최상위 `EndingCanvas` 100), `CanvasScaler` 1920×1080·0.5, `GraphicRaycaster`, `ScreenFader`(`fadeImage` 연결, 0.4/0.1/0.4). 자식 `FadeImage`: 전체 화면 검정 알파 0, Raycast 끔(코드가 페이드 중에만 켬) |
| 2 오프닝 출구 | `Office Room.prefab` `INTERACTION/FieldExitDoor` | 사무실 문(로컬 z −4.4) 앞 바닥 트리거 상자 — 중심 (0, 1.0, −3.2), 크기 2.8 × 2.2 × 2.0(바닥 −0.1 ~ 2.1, 사무실 플레이어 피벗이 들어감). `ZoneDoor`: target `Field`, `현장으로 출발`, **`startLocked = false`**, `confirmTwice = false`, `promptRoot`·`promptLabel` = `Opening_Canvas/FieldExitPrompt` |
| | `Opening_Canvas/FieldExitPrompt` | TMP(Pretendard Black 40, 흰색), 화면 가운데 (0, −80), 800 × 70, Raycast 끔, 꺼 둠. 독백(아래 200)·전화 패널(아래 100)과 겹치지 않음 — 스크린샷 01 |
| 3 폴백 | — | 4장 |
| 4 현장 타이머 | `Field.prefab` `FieldUI` + `FieldRoomTimer` | `rooms` 5개(아래 표), `roomSeconds` 120·`warnSeconds` 30 기본값. 타이머 UI `RoomTimer`(위 가운데 −14, 240 × 104, 반투명 둥근 판) 아래 `TimeLabel`(LiberationSans 56)·`RoomLabel`(Pretendard 24, 85 %) — 5-2 사용자 확정 모양. 알림 `RoomNotice`(위 −220, 1100 × 60, Pretendard 36, 옅은 분홍). `playerSpawn` = `FieldFlow/PlayerSpawn` (−16, 0, 0) 동쪽(90°), `player` 비움 |
| 5 현장 출구 | `FieldFlow/FieldExitDoor` | 복도 서쪽 끝 트리거 — 중심 (−17.45, 1.0, 0), 크기 0.9 × 2.2 × 3.6(x −17.9 ~ −17.0). 시작 자리(−16, 캡슐 반지름 0.3)와 0.7 m 떨어짐, 증거·조력자 트리거와 겹치지 않음. `ZoneDoor`: target `Interrogation`, `수사 마치고 심문실로`, **`confirmTwice = true`**, `promptRoot`·`promptLabel` 비움(`FieldPrompt` 사용) |
| 6 점 에임 | `FieldUI` + `FieldAim` | 기본값(`maxDistance` 4, `boundsPadding` 0.05), **`growDotOnFocus` false**(5-2). 자식 `AimDot`: `Image`(내장 `Knob`), 흰색, **9.6 px**(5-2), `Outline` 검정 60 %·1 px, 가운데, Raycast 끔, 꺼 둠. `FieldAim.dot` ← `AimDot`(`FieldUI` 자체가 아님). `EvidencePrompt` 를 가운데 앵커 (0, −50) 으로 — 점 바로 아래 |
| 7 앉기 | `Main_Scene` `Player (Field)` | `PlayerController.allowCrouch` 켬(프리팹 인스턴스 덮어쓰기). 심문실·사무실 플레이어는 끈 채 |
| 8 감정 목록 칸 | `RoundUI` `RoundBreakPanel` | `forensicsListBox` ← `RoundUI/BreakPanel/ForensicsList`(흰 6 % + `ScrollRect`). 알림 `ForensicsNoticeText` 는 칸 밖 형제라 해당 없음 |
| 9 관리자 | `GameManager` `GameFlowManager` | `zones` 에 Field(roots `Field`, player `Player (Field)`) 이미 있음. **`startZone` Interrogation → Opening** |

**방 5개** (`FieldFlow` 아래. 방 중심은 `Field_Structure.md` 4장)

| `roomId` | `displayName` | `area` (트리거, Ignore Raycast) 중심 · 크기 | `exitPoint` | `doorBlocker` (솔리드, 꺼 둠) |
|---|---|---|---|---|
| room_stay | 대기실 | (−12, 1.4, 6) · 11.7 × 3.2 × 7.7 | (−12, 0, 0.6) 남쪽 | (−12, 1.15, 2) · 0.95 × 2.3 × 0.4 |
| room_keep | 짐 보관소 | (0, 1.4, 6) · 같음 | (0, 0, 0.6) 남쪽 | (0, 1.15, 2) |
| room_lodging | 숙소 | (12, 1.4, 6) · 같음 | (12, 0, 0.6) 남쪽 | (12, 1.15, 2) |
| room_panel | 심사 사무실 | (−6, 1.4, −6) · 같음 | (−6, 0, −0.6) 북쪽 | (−6, 1.15, −2) |
| room_press | 프레스룸 | (6, 1.4, −6) · 같음 | (6, 0, −0.6) 북쪽 | (6, 1.15, −2) |

- `area` 는 벽 안쪽에서 0.15 m 들여(방 벽 안쪽 면 z 2.13), 바닥보다 0.2 m 아래부터 천장(y 3)까지. 플레이어 피벗이 발밑(y 0)이라 "조금 아래부터" 가 필요하다. 문틀에 선 플레이어(z 2.0)는 방으로 치지 않는다
- `exitPoint` 는 문 벽(복도 쪽 면 z ±1.88)에서 1.28 m, 문에서 등을 돌려 복도 쪽을 본다. 조력자 트리거(x −20)와 떨어져 있다
- 조력자 대사 트리거(`room_*_Trigger`)는 건드리지 않았다

## 4. 폴백 확인 (지시서 2장 3번 — `FieldAim` 부착 전)

코드 머지 뒤, `FieldAim` 을 붙이기 전에 Play → `검증: Field 로`(`FieldAim.Instance` = null 확인).

| 자리 | 결과 |
|---|---|
| 소화기(`fire_extinguisher`) 트리거 안 | `수집 [E]` 표시(`playerInside` true) |
| 벤치(`Bench_E`) 트리거 안 | `벤치 밑을 본다 [E]` — 가구 문구가 새 모양(`{0} [E]`)으로 |
| 벤치 조작(`Operate`) 뒤 | 숨은 `name_card` 가 켜지고 안내가 `수집 [E]` 로 바뀜(증거 우선) |

- E 키는 넣을 수 없어 E 분기의 가드(`aim == null` 통과·`IsBlocked` false)를 읽고 가구 `Operate()` 를 리플렉션으로 불렀다. 증거 획득(`/use`)은 서버를 바꾸므로 하지 않았다. 콘솔 에러 0

## 5. 확인

### 5-1. 2층 (통합 혼자, Play, `startZone = Opening`)

키 입력(E·C·F9·Tab)은 넣을 수 없어, 그 키가 부르는 메서드·검증 메뉴를 리플렉션으로 불렀다. 순간이동은 `CharacterController` 를 껐다 켜며 옮겼다.

| # | 확인 | 결과 |
|---|---|---|
| 1 | Play 시작 → 오프닝, 문 앞 `현장으로 출발 [E]` → 페이드 → 현장 | **통과.** `Current = Opening` 으로 시작, 문 트리거 안에서 안내(01). `ZoneDoor.Go` → 페이드 중 클릭 막기 켜짐 → `Field`, 플레이어 (−16, 0, 0)·동쪽, 페이드 알파 0·클릭 통과로 복귀(02) |
| 2 | 짐 보관소 들어감 / 복도 / 다시 들어감 | **통과.** 방 안 `01:56`·`짐 보관소`(03). 복도에서 타이머 숨고 105.66 초 그대로 4.7 초 유지, 다시 들어가자 101.90 으로 이어 줄어듦 |
| 3 | `검증: 지금 방 남은 시간 5초로` | **통과.** 빨강·흰색 번갈아 깜빡임(04), 0 에서 플레이어 `exitPoint`(0, 0, 0.6)·남쪽으로(05), 알림 `짐 보관소 조사 시간이 끝났습니다`, `DoorBlocker_room_keep` 켜짐, 소진 표시. 소진된 방 안으로 순간이동해도 지금 방으로 치지 않음(T15) |
| 4 | 다섯 방 차례로 5초 | **통과.** 대기실(05b)·숙소·심사 사무실 → 복도, 다섯째 프레스룸에서 `Interrogation` |
| 5 | 방 안에서 F9 | **통과.** 숙소 안(타이머 보임)에서 `DemoSkip.EndStage` → `Interrogation`, 타이머·알림 꺼짐, 에러 0 |
| 6 | 심문실 → `검증: Field 로` | **통과.** 방 시간 120 × 5, 소진 0, 문 막이 다섯 개 모두 꺼짐, 시작 자리 |
| 7 | 현장 출구 E 한 번 / 두 번 | **통과.** `수사 마치고 심문실로 [E]` → E 한 번 `한 번 더 누르면 이동 [E]`(06). 3 초 대기가 지나 원래 문구로 돌아가는 것도 봤다. `Go` → 페이드 → 심문실 |
| 8 | 점 에임 | **통과.** 가구 5개(벤치·캐리어·사물함 문·옷장 문·선반)는 가리키면 가구 문구, 옆·뒤를 보면 안내 사라짐 — **닫힌 `Closet`·`Locker_M`·`Shelf_N` 앞에서 90°·180° 돌아도 남지 않음**(S3 250 F3). 짐 보관소 증거 6개 모두 가리키면 `수집 [E]`(07: 유리 조각·휴대폰). 가구를 연 뒤 드러난 증거는 가구 트리거 한가운데서는 증거 트리거 밖이라(0.02 ~ 0.3 m) **한 걸음 다가가야** 잡힌다 — 결함 아님, 5-3 ④. `boundsPadding` 조정 불필요 |
| 9 | 수첩 연 채 `검증: Interrogation 으로` | **통과.** 현장에서 `Open()`(플레이어 막힘, 08) → 전환 뒤 닫힘, 심문실 플레이어 막히지 않음. 토글 허용: Opening ✗ · Field ✓ · Interrogation ✓ · Ending ✗ |
| 10 | 앉기 | **통과.** 현장에서 토글 → 시선 1.60 → 0.90 m(0.7 낮춤), `CharacterController` 그대로, 짐 보관소 선반 밑 휴대폰이 보임(09·10). 심문실 플레이어는 토글이 다음 프레임에 풀리고 시선 4.0 그대로. 속도 0.5배는 S3 코드 추적 + 3층 |
| 11 | 감정 0 건 | **통과.** `RefreshForensicsView` → 그린 줄 0 개라 `ForensicsList` 꺼짐. 서버 상태가 '감정 전'이라 '감정 완료 0 건'은 같은 조건(`forensicsEntries.Count > 0`)으로 판단 |
| 12 | 조력자 대사 동안 타이머 멈춤 | **해당 없음.** 트리거 5개가 모두 복도 벽 밖(5-3 ③) |
| 13 | 다시 하기 | **통과.** `Restart()` → `Opening`. 씬 다시 불러오기도 `Opening` 시작, 현장 방 시간 120 × 5 |
| 14 | 콘솔 | **이번 작업 에러 0.** 처음 쓴 MCP `manage_camera` 스크린샷이 `ScreenshotUtility.cs:197` 에서 PlayerLoop 재귀 에러 5 건을 냈다(도구 쪽, 게임 코드 아님) — 그 뒤로는 `ScreenCapture` 로 찍었고 콘솔을 비운 뒤 에러 0. 경고는 원래 있던 것뿐(`HelperDialogueTrigger` 가 프리팹 에셋을 가리킨다는 6줄 등) |

### 5-2. 3층 (사용자) — 사용자 확정값

사용자가 에디터에서 직접 Play 했다. 점·타이머 값은 사용자 요청으로 그 자리에서 고쳤다(⚠ 값·배치 값, 같은 씬 PR 커밋에 들어 있음).

| 파일 | 항목 | 전 | 후 | 사용자 말 |
|---|---|---|---|---|
| `Field.prefab` `FieldUI/AimDot` | 점 크기 | 6 × 6 px | **9.6 × 9.6 px** | "점 크기 1.6배를 기본 값으로" |
| `Field.prefab` `FieldUI` `FieldAim` | `growDotOnFocus` ⚠2 | true(가리키면 1.6배) | **false** | 질문에 "끄기 — 항상 9.6px" |
| `Field.prefab` `FieldUI/RoomTimer` | 타이머 모양 | 판 없음, 520 × 112, 숫자 Pretendard Black 64·방 이름 30 | **반투명 둥근 판(검정 45 %) 240 × 104**, 숫자 **LiberationSans SDF 56**(자리 폭 일정)·자간 4, 방 이름 Pretendard 24·85 % | "폰트가 좀 못생겨서 더 정돈된 느낌으로" → 수정 뒤 "타이머 괜찮아" |
| `Main_Scene` `Player (Field)` | 앉기 ⚠1·⚠2 | C 토글·왼쪽 Ctrl, 0.7 m·0.5배 | **그대로 확정** | "앉기는 괜찮아" |

- 페이드 0.4/0.1/0.4 초(⚠1)·30초 깜빡임·알림 2.5 초(⚠4)는 따로 지적 없음 — 그대로
- 바꾼 모습은 다시 Play 해 확인했다(11·12), 콘솔 에러 0

### 5-3. 브레인에 넘긴 것 (3층 뒤 한 번에, 10-14)

1. **전화 받은 뒤 텍스트가 없어 흐름이 끊긴다**(사용자). UNITY-253(VERIFIED, PR #433)의 통화 대사 4줄 + 문 안내가 이 빈자리다. 253 통합이 같은 `Office Room.prefab` 의 `FieldExitDoor`(이번에 `startLocked = false`)를 true 로 바꾸고 `onCallFinished → Unlock` 을 이으므로 **이 PR 바로 뒤 253 통합을 권했다**
2. **시작 독백이 너무 길다**(사용자). 지금 8줄 224자 · `typingSpeed` 0.1(프리팹 값) · 줄마다 1.5 초(코드 상수) → 약 35 초. 사용자 선택 **"4줄로 줄이기 + 속도 0.05" → 약 12 초**. `OpeningSequence.monologueLines`·`typingSpeed` 는 `Office Room.prefab` 값이라 253 통합에서 함께 고치기를 권했다. 제안 4줄: ①"2026년. 범죄는 점점 더 치밀해졌다." ②"당신은 강력 범죄 수사팀의 신입 수사관이다." ③"오늘도 평범한 하루가 / 시작될 것이라 생각했다." ④"하지만... 전화 한 통이 / 모든 것을 바꾸게 된다."
3. **조력자 대사 트리거 5개가 모두 현장 로컬 (−20, 0, 0)·1 m 상자** — 복도 서쪽 벽(x −18) 밖이라 닿지 않는다. 김서연 몫, 배치 판단 요청
4. 참고: 가구를 연 뒤 드러난 증거는 한 걸음 다가가야 `수집 [E]` 가 뜬다(5-1 8번)

## 6. 스크린샷 (`Docs/Reviews/images/2026-10-13_FieldBundle/`)

| 파일 | 내용 |
|---|---|
| `01_office_exit_prompt.png` | 사무실 문 앞 `현장으로 출발 [E]`, 아래 독백 |
| `02_field_corridor_start.png` | 현장 시작 자리, 복도 동쪽 |
| `03_keep_timer.png` · `04_keep_warn.png` | 짐 보관소 타이머 `01:56` · 빨강 `00:04` — **사용자 조정 전 모양** |
| `05_keep_ended_exitpoint.png` · `05b_stay_last_second.png` | 시간 끝난 뒤 문 앞 자리(알림은 이미 사라진 뒤) · 대기실 `00:01` |
| `06_field_exit_confirm.png` | 현장 출구 `한 번 더 누르면 이동 [E]` |
| `07_aim_glass_chop.png` · `07_aim_victim_sp.png` | 작은 증거를 점으로 가리킨 `수집 [E]` |
| `08_notebook_open_field.png` | 현장에서 수첩을 연 상태 |
| `09_crouch_before.png` · `10_crouch_after.png` | 선 채 · 앉은 채(선반 밑 휴대폰) |
| `11_final_timer_aim.png` · `12_final_timer_warn.png` | **확정 모양** — 반투명 판·LiberationSans 타이머, 9.6 px 점과 `수집 [E]` · 빨강 `00:05` |

## 7. git

- 씬 PR **#445** `[Design] 현장 묶음 씬 배치 — 흐름 연결·점 에임·앉기·수첩`, 커밋 `6f282a7`, **사용자 머지 `1499446`**(`Assets/Main/` 포함 — `merge_deny`)
- 범위(`git diff --numstat origin/main...`): `Assets/Jeong/Prefabs/Field.prefab` +1553/−64 · `Assets/Main/Main_Scene.unity` +219/−1 · `Assets/Main/Office Room.prefab` +213/−0. `Field.prefab` 의 삭제 줄은 줄 맞춤 탓이고, 실제로 바뀐 기존 줄은 `FieldPrompt.keyHint` → `format`·`evidenceText`(S2 250 메모 4) 와 `EvidencePrompt` 앵커 둘뿐 — 오브젝트 id 630 → 699, 지워진 것 없음(히스토그램 diff·id 비교로 확인)
- **씬 잡음 hunk 14개를 뺐다**(파이썬으로 hunk 를 걸러 `git apply --cached`): 이번 작업과 무관한 새 필드 `hideWhileIdle` 5곳, 캔버스 `m_AdditionalShaderChannelsFlag`, 스크롤바 `m_Value`·`m_Size` 3곳, TMP `m_fontColor32`·`m_TextStyleHashCode` 3곳, 조명 프리팹 인스턴스(`628f4d9c…`)에 붙은 URP `UniversalAdditionalLightData` 3개(2 hunk). 넣은 것: 페이드 오브젝트·`GameManager` 자식 목록·`startZone`·`forensicsListBox`·`Player (Field)` `allowCrouch`, 그리고 바뀐 스크립트의 새 필드 기본값(`NotebookToggle.allowedZones` = Field·Interrogation, `PlayerController` 앉기·낙하 필드 — 두 플레이어)
- `Packages/*`(로컬 MCP 줄)·`.vscode/`·`ProjectSettings/` 는 담지 않았다. 작업 id 는 PR 제목·브랜치에 넣지 않았다
- 머지 뒤: 메인 트리 `git switch main` 이 남아 있던 잡음(위 14 hunk) 때문에 처음에 거부됐고, 같은 줄의 `git pull --ff-only` 가 씬 브랜치 위에서 실행돼 그 로컬 브랜치를 `origin/main` 과 같은 `1499446` 으로 빨리 감았다(커밋 손실 없음). 잡음만 남은 것을 diff 로 확인하고 `git restore` 로 되돌린 뒤 `main` 전환·pull(`1499446`), 로컬 `feat/field-bundle-scene` 삭제
- 작업 보드: UNITY-97·250·251·252 `INTEGRATED`(integration)

## 문서 영향

- `Docs/Specs/Game_Flow_Manager.md` — 9장 5번 "구역 전환 때 열린 수첩을 닫을지" → **닫는다**(UNITY-252)로 해소. "오프닝 → 현장 출구가 붙은 뒤 `startZone` 을 Opening 으로" 의 보류가 풀려 **`startZone = Opening`**
- `Docs/205_audio_sequence.md` 2장 — "⚠ 오프닝 → 현장 출구가 없다" 해소: 사무실 문 앞 `ZoneDoor`(`INTERACTION/FieldExitDoor`, `현장으로 출발 [E]`). **전화 신호 연결 전까지 처음부터 열림**(`startLocked = false`) — 잠금·`Unlock()` 연결은 UNITY-253 통합 몫
- `Docs/202_interrogation.md` 스크립트 표 — **신규** `ScreenFader`·`ZoneDoor`·`FieldRoomTimer`·`FieldAim` 행, **갱신** `FieldPrompt`(`keyHint` → `format`·`evidenceText`, 키 안내가 문구 뒤)·`EvidencePickup`·`FieldInteractable`(`IFieldAimTarget`, 트리거 안 + 포커스일 때만 E, `FieldAim` 없으면 트리거만)·`PlayerController`(앉기: `allowCrouch` 켠 플레이어만, C 토글·왼쪽 Ctrl, 시선 0.7 m·속도 0.5배)·`RoundBreakPanel`(그린 줄이 없으면 `forensicsListBox` 숨김)·`NotebookToggle`(`allowedZones` 기본 Field·Interrogation, 구역이 바뀌면 소리 없이 닫힘)
- `Docs/201_common.md` 3장 통합 씬 구성 — `GameManager/FadeCanvas`(정렬 1000), `Office Room/INTERACTION/FieldExitDoor`·`Opening_Canvas/FieldExitPrompt`, `Field/FieldUI` 의 `FieldRoomTimer`·`FieldAim`·`AimDot`·`RoomTimer`·`RoomNotice`(`EvidencePrompt` 는 점 아래), `Field/FieldFlow`(방 영역·문 앞 자리·문 막이·`PlayerSpawn`·`FieldExitDoor`), `Player (Field)` `allowCrouch` 켬, 수첩 행(허용 구역에서만 Tab)
- `Docs/204_rooms_notebook.md` 13줄 `NotebookToggle` 행 — 위 동작과 `allowedZones`
- `Docs/SUMMARY.md` — 게임 흐름 관리자 줄("전환 경로는 Play 중 검증 메뉴뿐", `startZone = Interrogation`)이 **오프닝 → 현장 → 심문실이 이어짐, 시작 Opening** 으로. 현장 줄에 방별 2분·점 에임·앉기
- `Docs/Specs/Field_Flow_Timer.md` — 2장 기준 그림 아래에 **확정 모양(반투명 판, 숫자 LiberationSans)** 덧붙임. 3장 "try/finally" → try/catch(S3 97 4장 ②), 4·5장 문구가 인스펙터 값(S2 J3·J4), 마지막 방 알림이 거의 안 보임(J6, 브레인이 받아들임)
- `Docs/Specs/Field_Aim.md` 8장 — **⚠2 확정: 점 9.6 px, 가리킬 때 커지기 끔.** ⚠1(4 m·0.05)·⚠3(`{0} [E]`)은 그대로
- `Docs/Specs/Player_Crouch.md` — ⚠1(C·왼쪽 Ctrl)·⚠2(0.7 m·0.5배·10) **사용자 확정**
- `Docs/Specs/Field_Interaction.md` 4·7장(`keyHint` → `format`, `"[E] …"` 표기), `Docs/Specs/Field_Structure.md` 5장 팀원 계약에 **"증거·조작 가구는 자기나 자식에 켜진 렌더러가 있어야 점으로 가리킬 수 있다"**. 점 에임이 연습 씬 6개에도 적용된다는 것(S3 250 F1)
- `Docs/Planning/남은작업_2026-10-27.md` — "오프닝 → (끊김) → 현장 → (끊김) → 심문실" 완료, 앉기 완료, "엔딩 영상 중 Tab 으로 수첩이 열린다" 완료(UNITY-252). 새 항목: 시작 독백 줄이기(5-3 ②), 조력자 트리거 배치(5-3 ③)

Jira: **UNITY-97·250·251·252** — 완료 전이는 브레인.

## 8. 정리 (지시서 7장)

지우기 직전에 `git worktree list`(브랜치)·`list_sessions`(그 폴더를 cwd 로 쓰는 열린 세션)·`git status --porcelain`(커밋 안 된 파일)을 다시 봤다.

| 대상 | 결과 |
|---|---|
| S2 워크트리 `gracious-edison-dae55f`(97)·`mystifying-wilbur-07a648`(250)·`friendly-noether-b8e5d8`(251)·`great-mestorf-5a01d9`(252) | 이미 없음(폴더·git 등록 모두) |
| S3 워크트리 `nostalgic-neumann-4e6a15`(97)·`infallible-einstein-731b02`(250) | 이미 없음 |
| S3 워크트리 `goofy-lovelace-d40c8d`(251)·`vigilant-bhabha-6ca7be`(252) | detached·깨끗·열린 세션 없음 → `git worktree remove` 성공, 폴더 남지 않음 |
| 로컬 브랜치 `claude/gracious-edison-dae55f`·`claude/mystifying-wilbur-07a648`·`claude/friendly-noether-b8e5d8`·`claude/great-mestorf-5a01d9`·`claude/nostalgic-neumann-4e6a15`·`claude/infallible-einstein-731b02`·`claude/goofy-lovelace-d40c8d`·`claude/vigilant-bhabha-6ca7be` | `git branch -d` 삭제(모두 main 에 포함) |
| 로컬 `feat/unity-97/250/251/252-*` | 이미 없음 |
| 원격 `feat/unity-97-field-flow`·`feat/unity-250-field-aim`·`feat/unity-251-crouch`·`feat/unity-252-notebook-zone`·`feat/field-bundle-scene` | 머지 때 삭제됨(`git ls-remote` 없음, `fetch --prune` 로 추적 정리) |

**지우지 않은 것**: 이 세션의 cwd `sad-diffie-d5cebd`(브랜치 `claude/jolly-galileo-d560ed`·`docs/integration-field-bundle`) — 다음 라운드 정리 목록으로. `brain-presentation-1013`(브레인). 이번 라운드가 아닌 `inspiring-elion-07bb17`(253 S3, 보관됨)·`xenodochial-meitner-e1c2cc`(248·249 통합)·`practical-ramanujan-e8b66a`(지금 UNITY-256 이 씀)·`sleepy-euclid-46b775`(UNITY-255 S2 실행 중), 옛 라운드 로컬 브랜치 `docs/s3-forensics`·`docs/s3-helper-dialogue`
