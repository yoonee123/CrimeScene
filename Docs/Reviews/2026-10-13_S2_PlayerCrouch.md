# S2 구현 보고: 플레이어 앉기 + 쉬는 시간 감정 목록 빈 칸 숨김 (UNITY-251)

- 작성: `[S2]` 세션, 2026-10-13
- 입력: `Docs/Specs/Player_Crouch.md` (origin/main `f47319d`)
- 브랜치: `feat/unity-251-crouch`
- 바꾼 파일: `Assets/Jeong/Scripts/PlayerController.cs`(1장), `Assets/Jeong/Scripts/RoundBreakPanel.cs`(2장), 이 보고서
- 씬·프리팹·`.meta`·다른 스크립트·팀원 폴더·`Server/`: 바꾸지 않음. 병렬 작업(UNITY-97·248·249·250)의 파일도 건드리지 않음

## 1. 바꾼 것

### 1-1. `PlayerController.cs`

- `[Header("앉기")]` 필드 여섯(`public`, `[Tooltip]` 에 뜻과 ⚠ 표시 — 기존 필드 꼴): `allowCrouch`(false), `crouchToggleKey`(C ⚠1), `crouchHoldKey`(LeftControl ⚠1), `crouchCameraDrop`(0.7 ⚠2), `crouchSpeedMultiplier`(0.5 ⚠2), `crouchTransitionSpeed`(10 ⚠2)
- 상태 둘: `private bool crouchToggled`, `private float crouchAmount`(0 섬 ~ 1 앉음)
- `Update` — 막히지 않은 프레임에서 `HandleRotation` 앞에 `HandleCrouch()` 한 줄
- `HandleCrouch` 신규 — 입력(토글 OR 누름) → 앉은 정도 보간 → 카메라를 같은 만큼 이동
- `StandUpImmediately` 신규 — 앉은 정도 0·토글 꺼짐, 카메라를 그만큼 바로 올림. `OnEnable` 과 "실행 중 `allowCrouch` 꺼짐" 에서 부른다
- 도우미 넷: `CrouchCameraOffset()`(서 있으면 **정확히 0f**), `CameraBaseY()`(= `currentDefaultCameraY − CrouchCameraOffset()`), `CurrentMoveSpeed()`(서 있으면 **`moveSpeed` 그 자체**), `MoveCameraY(dy)`
- `HandleMovement` — `moveSpeed` → `CurrentMoveSpeed()`
- `HandleHeadBobbing` — 중심 높이 `currentDefaultCameraY` → `CameraBaseY()`(두 곳)
- `SetCameraHeight` — 카메라를 `height` 대신 `CameraBaseY()` 에 둔다(서 있으면 `height` 와 같은 값). `GetCameraHeight` 는 그대로 `currentDefaultCameraY`(서 있을 때의 기준 높이). 요약 주석만 보탬
- `CharacterController` 의 높이·중심, 낙하 방어, `maxFallSpeed`, 커서 처리: 바꾸지 않음

### 1-2. `RoundBreakPanel.cs`

- `[SerializeField] GameObject forensicsListBox` 추가(`[Header("국과수 감정")]` 안, `forensicsListRoot` 바로 아래)
- `RefreshForensicsView` — 중간의 `return` 을 `if` 블록으로 감싸고(블록 안 내용은 그대로), 끝에서 **그린 줄 수(`forensicsEntries.Count`)가 0 이면 칸을 숨기고 1 이상이면 보인다.** 칸 = `forensicsListBox`, 비어 있으면 `forensicsListRoot.gameObject`

## 2. 명세 → 시나리오와 코드 위치

줄 번호는 이 브랜치 기준.

### 2-1. 앉기 (명세 1-2·1-4) — `PlayerController.cs`

| # | 때 | 동작 | 코드 위치 |
|---|---|---|---|
| 1 | `allowCrouch` 켜짐, `C` 누름 | 토글 — 앉음 ↔ 섬 | `:197` |
| 2 | `allowCrouch` 켜짐, 왼쪽 `Ctrl` 누르는 동안 | 앉음. 떼면 섬(토글이 켜져 있으면 계속 앉음) — 앉음 = 토글 OR 누름 | `:198` |
| 3 | 앉고 일어설 때 | 앉은 정도가 0~1 로 부드럽게 따라간다(`Lerp(…, dt × crouchTransitionSpeed)`, 0.001 안이면 목표값에 붙임) | `:200~202` |
| 4 | 앉아 있을 때 카메라 | 기준 높이 = `currentDefaultCameraY − 앉은 정도 × crouchCameraDrop`. 앉은 정도가 바뀐 만큼 카메라도 바로 옮긴다 | `:225~228`, `:219~222`, `:204~206` |
| 5 | 앉은 채 걸을 때 | 머리 흔들림이 낮아진 기준 높이를 중심으로 흔든다(멈추면 그 높이로 돌아감) | `:172~184` |
| 6 | 앉은 채 이동 | 속도 = `moveSpeed × Lerp(1, crouchSpeedMultiplier, 앉은 정도)` | `:145`, `:230~233` |
| 7 | `SetCameraHeight` / `GetCameraHeight` | 둘 다 **서 있을 때의 기준 높이**를 다룬다. Set 은 카메라를 그 높이(앉아 있으면 그만큼 아래)에 둔다 | `:250~258`, `:268~271` |
| 8 | 조작이 막힌 동안(`IsBlocked`) | 앉기 입력을 받지 않고 앉은 상태·카메라를 그대로 둔다 | `:96~103` return 이 `:106` `HandleCrouch` 앞 |
| 9 | `OnEnable`(구역 재진입) | 선 상태로 즉시(앉은 정도 0·토글 꺼짐·카메라를 그만큼 위로) | `:78`, `:210~216` |
| 10 | `allowCrouch` 꺼짐 | 앉은 정도는 늘 0, 입력도 읽지 않는다. 실행 중에 꺼지면 다음 막히지 않은 프레임에 즉시 선다 | `:190~195` (아래 3장) |
| 11 | 시선만 낮춤 | `cc.height`·`cc.center` 를 읽거나 쓰는 줄 없음 → 머리 위 검사 불필요, 낙하 방어·착석과 무관 | diff 전체 |
| 12 | 낙하 방어·`maxFallSpeed`·커서 | 바꾸지 않음 | diff 에 해당 줄 없음(`:80~103` 그대로) |

### 2-2. 감정 목록 빈 칸 (명세 2-2) — `RoundBreakPanel.cs`

| # | 때 | 동작 | 코드 위치 |
|---|---|---|---|
| 1 | 감정 전(`ForensicsDone` 거짓) | 그린 줄 0 → 칸 숨김 | `:455` 블록을 건너뜀 → `:473~475` |
| 2 | 감정 뒤, 감정서 안 주움 + 새로 열린 증거 0건 | 그린 줄 0 → 칸 숨김(알림 "국과수에 보낼 만한 증거를 확보하지 못했습니다." 는 그대로 보임) | `:447~451`(알림, 그대로) → `:473~475` |
| 3 | 감정 뒤, 줄이 1개 이상 | 칸 보임 | `:467` → `:473~475` |
| 4 | `forensicsListBox` 비어 있음 | `forensicsListRoot.gameObject` 를 숨기고 보인다. 둘 다 비면 아무것도 안 함 | `:473` |
| 5 | 템플릿·목록 부모가 비어 있음 | 줄을 못 그리므로 0 → 칸 숨김(이전엔 return 으로 빈 칸이 남았다) | `:455`, `:473~475` |
| 6 | 그 밖(알림 문구·줄 그리기·보고서 열기·호출 시점) | 그대로. `return` 을 `if` 로 바꾼 것 외에 블록 안 줄은 들여쓰기만 바뀜 | `:443~476` |

## 3. `allowCrouch` 꺼짐 = 지금과 같은 움직임

브리핑의 "꺼진 플레이어는 한 프레임도 다르게 움직이면 안 된다" 를 코드로 확인했다.

- 꺼져 있으면 `crouchToggled`·`crouchAmount` 를 바꾸는 경로가 없다 — 초기값(false·0)에서 시작하고, 값을 바꾸는 곳은 `HandleCrouch` 의 켜짐 경로(`:197~202`)와 `StandUpImmediately`(0 으로만)뿐이다
- `HandleCrouch`(`:190~195`): 조건이 거짓이라 아무것도 하지 않고 돌아간다. **`Input` 도 읽지 않는다**
- `CrouchCameraOffset()` 는 `crouchAmount > 0f` 가 거짓이면 **리터럴 `0f`** 를 돌려준다(곱셈을 하지 않음) → `CameraBaseY()` = `currentDefaultCameraY − 0f` = `currentDefaultCameraY`(IEEE 754 에서 `x − (+0) = x`, `−0` 포함 비트 단위로 같다)
- `CurrentMoveSpeed()` 는 `moveSpeed` 를 그대로 돌려준다 → 이동 벡터가 기존 식과 같다
- `SetCameraHeight` 의 카메라 y = `CameraBaseY()` = `height`
- `OnEnable` 의 `StandUpImmediately` 조건(`:78`)이 거짓 → 카메라를 건드리지 않는다
- 그래서 심문실 플레이어(착석 연출이 `SetCameraHeight` 로 카메라 높이를 직접 다룸, `Inter_Manager.cs:410`·`:716`·`:723`·`:756`)는 지금과 같다. `Inter_Manager` 는 고치지 않았다

## 4. 검증

### 4-1. 배치모드 컴파일

- `Unity.exe(2022.3.62f3) -batchmode -quit -nographics -projectPath <워크트리> -logFile <로그>`, `Wait-Process` 로 종료까지 기다림
- 결과: 종료 코드 0, `error CS` **0건**, `Exiting batchmode successfully`. 두 파일 임포트와 `Assembly-CSharp.dll` 재컴파일(`Csc`) 확인, 두 파일에 대한 `warning CS` 없음
- 워크트리에 Library 가 없어 전체 임포트부터 했다. 그때 에디터가 바꾼 `.vscode/settings.json`·`ProjectSettings/ShaderGraphSettings.asset`·seo 머티리얼 4개(`crime_tape_01`·`handbag_01`·`phone_01`·`phone_02`)는 `git restore` 로 되돌렸다(커밋에 없음)
- 변경 범위: `git diff --stat origin/main` → `PlayerController.cs`·`RoundBreakPanel.cs`·이 보고서 셋뿐. 두 스크립트는 원본과 같은 UTF-8(BOM 없음)·CRLF

### 4-2. 하지 않은 것

- EditMode 테스트 — `Assets/Jeong` 에 테스트 어셈블리가 없다(명세 4장). 위 2장 시나리오 표로 대신한다
- Play Mode — 워크트리에 에디터가 없다. 명세 3장 통합 확인 몫

## 5. 명세에서 판단한 것

| # | 내용 | 이유 |
|---|---|---|
| 1 | 앉은 정도는 `Mathf.Lerp(현재, 목표, dt × crouchTransitionSpeed)` 로 따라가고, 목표와 0.001 안이면 목표값에 붙인다 | 명세 "부드럽게 따라간다·클수록 빠름". 기존 머리 흔들림 복귀(`Lerp(…, dt × 5f)`)와 같은 꼴. 붙이지 않으면 Lerp 가 0 에 끝없이 다가가기만 해 "서 있으면 정확히 0" 이 깨진다(붙는 순간 카메라 차이 0.7 mm). 10 이면 0.1초에 63 %, 0.3초에 95 % |
| 2 | 앉은 정도가 바뀐 만큼 **카메라도 그 프레임에 같이 옮긴다**(`:204~206`) | 명세 식대로 기준 높이만 바꾸면, 멈춰 선 채 앉을 때 카메라는 머리 흔들림 복귀 `Lerp 5` 를 따라가 `crouchTransitionSpeed` 를 올려도 빨라지지 않고, 걸을 때(기준 높이 + sin 으로 바로 놓음)와 속도가 달라진다. 옮긴 뒤의 흔들림 잔여는 기존 `Lerp 5` 가 그대로 정리한다. `allowCrouch` 꺼짐에선 불리지 않는다 |
| 3 | `OnEnable` 의 "즉시" 는 카메라까지 즉시 | 구역 재진입 때 카메라가 앉은 높이에 남아 있다가 천천히 올라오면 "즉시" 가 아니다. 첫 `OnEnable`(Start 전)은 앉은 정도가 0 이라 카메라를 건드리지 않는다(`cameraTransform` null 가드도 둠) |
| 4 | `SetCameraHeight` 는 카메라를 `height − 앉아서 내려간 만큼` 에 둔다 | 명세 "서 있을 때의 기준 높이를 그대로 다룬다". 저장 값은 서 있는 높이, 카메라 자리는 지금 자세에 맞춘다. 서 있으면 `height` 그대로(3장). 지금 이 메서드를 부르는 곳은 심문실 착석(`allowCrouch` 꺼짐)뿐이다 |
| 5 | 이동 속도 배율도 앉은 정도에 비례해 보간 | 전환 중 속도가 한 프레임에 튀지 않게. 완전히 앉으면 `crouchSpeedMultiplier` 그대로 |
| 6 | 실행 중 `allowCrouch` 를 끄면 다음 막히지 않은 프레임에 즉시 선다 | 명세 "꺼져 있으면 앉은 정도는 항상 0" 을 실행 중 변경까지 지킨다. 막힌 동안 끄면 막힘이 풀린 첫 프레임에 선다(8번 "막힌 동안 상태를 그대로" 와 맞춤). 지금 실행 중에 이 값을 바꾸는 코드는 없다 |
| 7 | 키 충돌 | 저장소 스크립트에 `KeyCode.C`·`LeftControl`·`RightControl` 을 쓰는 곳이 없다(grep). 채팅·수첩 메모 입력 중에는 `UIFocus` 로 `IsBlocked` 라 `C` 를 받지 않는다 |
| 8 | 감정 목록 칸의 보임 판정은 **이번에 그린 줄 수**(`forensicsEntries.Count`) | 명세 "그린 줄이 0 이면 숨긴다". `ClearForensicsEntries` 가 리스트를 바로 비우므로(오브젝트 `Destroy` 는 프레임 끝) 이전 줄이 섞이지 않는다. 바뀔 때만 `SetActive`(`UpdateHud` 와 같은 꼴) |

## 6. 통합 메모

- **`Player_Field` 의 `PlayerController.allowCrouch` 켜기**(다른 앉기 값은 기본값). 심문실·오피스 플레이어는 끈 채로 둔다. 새 필드는 씬에 저장된 값이 없으므로 코드 기본값으로 직렬화된다
- **`RoundBreakPanel.forensicsListBox` 에 회색 배경 칸 연결** — `Reviews/2026-10-07_Integration_Forensics.md` 3장 구조로는 **`RoundUI/BreakPanel/ForensicsList`**(Image 흰 6 % + ScrollRect). `forensicsListRoot` 는 그 아래 `ForensicsList/Viewport/Content` 라 **비워 두면 Content 만 숨고 회색 칸은 남는다** — 반드시 연결한다(지금 씬 구조가 그 보고서와 같은지 에디터로 확인)
  - **주의**: 고른 칸 안에 `ForensicsNoticeText` 가 들어 있으면 감정 0건일 때 알림 문구("국과수에 보낼 만한 증거를 확보하지 못했습니다.")까지 숨는다. 위 보고서 구조로는 알림 띠가 탭과 기록 창 사이에 따로 있어 해당 없음
  - 템플릿(`forensicsEntryTemplate`)이 칸 안에 있어도 된다 — 줄을 먼저 만든 뒤 칸을 켠다
- **Play 확인**: 명세 3장 ①~⑥ 그대로
  - 에디터 Play 중 Ctrl 을 누른 채 다른 키를 누르면 에디터 단축키(예: Ctrl+S)와 겹칠 수 있다 — 빌드에는 영향 없음. ⚠1 키를 정할 때 참고
- **화면·조작이 바뀌는 작업이다**(앉기 조작). 미리보기(홈 규약 4장 B) 대상인지는 브레인 판단

## 7. ⚠ 확인 필요 (명세 그대로, 확정하지 않음)

- ⚠1 `crouchToggleKey` = C, `crouchHoldKey` = LeftControl
- ⚠2 `crouchCameraDrop` 0.7 m, `crouchSpeedMultiplier` 0.5, `crouchTransitionSpeed` 10

## 문서 영향

통합(INTEGRATED) 뒤 브레인 판단.

- `Docs/202_interrogation.md` 1장 `PlayerController` 줄 — "**앉기**(UNITY-251): `allowCrouch` 켠 플레이어만(현장), C 토글·왼쪽 Ctrl 누르는 동안, 시선만 0.7 m 낮춤(CC 그대로)·속도 0.5배, `OnEnable` 에서 섬. `Set/GetCameraHeight` 는 서 있을 때의 기준 높이" 추가, 인스펙터 칸에 앉기 필드 여섯
- `Docs/202_interrogation.md` 1장 `RoundBreakPanel` 줄 — "감정 전에는 알림·목록을 숨기고(목록 칸 배경은 남는다)" → "그린 줄이 없으면(감정 전·감정 0건) 목록 칸(`forensicsListBox`, 비면 `forensicsListRoot`)도 숨긴다", 인스펙터 칸에 `forensicsListBox`
- `Docs/201_common.md` `Player (Field)` 줄 — `allowCrouch` 켬(통합이 켠 뒤)
- `Docs/Planning/남은작업_2026-10-27.md` 46행 — 앉기 진행 상태
