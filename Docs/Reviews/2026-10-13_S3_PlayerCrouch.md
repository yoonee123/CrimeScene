# S3 검증 보고: 플레이어 앉기 + 쉬는 시간 감정 목록 빈 칸 숨김 (UNITY-251, PR #417)

- 작성: `[S3]` 세션, 2026-10-13
- 대상: PR #417 `feat/unity-251-crouch`, **검증한 head `4bbc5ed3093cb600a09bf08b1232dc40d1be517d`** (merge-base `f47319d`)
- 기준: 명세 `Docs/Specs/Player_Crouch.md`(origin/main), 참고 `Docs/Specs/Player_Fall_Guard.md`·`Docs/Specs/Interrogation_Seating.md`, S2 보고 `Docs/Reviews/2026-10-13_S2_PlayerCrouch.md`(PR 브랜치)
- 방법: 워크트리에서 PR head 를 detached 로 체크아웃해 읽고 배치모드로 컴파일했다(메인 트리는 건드리지 않음). Play Mode 는 하지 않았다(워크트리에 에디터 없음 — 명세 3장 통합 몫)

## 판정: **통과**

막는 결함 없음. **`allowCrouch` 가 꺼진 플레이어는 지금과 비트 단위로 같은 값을 계산한다**(2장). 아래 발견은 모두 정보 — 통합 확인 때 볼 것이다.

## 1. 근거

| 항목 | 결과 |
|---|---|
| 배치모드 컴파일 (Unity 2022.3.62f3, Library 없는 첫 임포트, 프로세스 종료까지 대기) | **종료 코드 0**, `Exiting batchmode successfully now!`, **`error CS` 0건**, 두 파일에 대한 `warning CS` 없음. `Assembly-CSharp.dll` 실제 컴파일(Bee `Csc` → `ILPostProcess` → `Library/ScriptAssemblies` 복사), 두 파일이 기존 guid(`1ded5716…`·`ccfb93b7…`)로 임포트. 에디터가 건드린 `.vscode/settings.json`·`ProjectSettings/ShaderGraphSettings.asset`·seo 머티리얼 4개는 `git restore` 로 되돌림 |
| 변경 범위 `git diff --stat origin/main...HEAD` | 3 파일 — `Assets/Jeong/Scripts/PlayerController.cs`(+86 −5), `Assets/Jeong/Scripts/RoundBreakPanel.cs`(+18 −10), `Docs/Reviews/2026-10-13_S2_PlayerCrouch.md`(신규). **씬·프리팹·`.meta`·팀원 폴더·`Server/`·다른 스크립트 0** |
| 지금 main 과 합치기 | 검증 시점 `origin/main` `81d698c` 은 merge-base 뒤로 문서 커밋만 있다(두 스크립트 변경 없음). `git merge-tree --write-tree origin/main 4bbc5ed` 충돌 없음. 새 명세 `Notebook_Zone_Guard.md` 는 `NotebookToggle.cs` 만 다뤄 파일이 겹치지 않는다 |
| 인코딩·공백 | `git diff --check` 깨끗. 두 스크립트 모두 저장소 안에서 원본과 같은 BOM 없는 UTF-8·LF(섞인 줄 끝 없음) |
| 키 충돌 | `Assets/**/*.cs` 에 `KeyCode.C`·`LeftControl`·`RightControl`·`GetButton` 사용 없음(이 PR 의 두 필드뿐). `InputManager.asset` 에서 `left ctrl` 은 `Fire1`·`Enable Debug Button 1` 축에 묶여 있으나 `Fire1` 을 읽는 스크립트가 없다(F2) |

## 2. `allowCrouch` 꺼짐 = 지금과 같은 움직임 (diff 줄 단위)

**상태 값을 바꾸는 곳 전부**(grep `crouchToggled\s*=|crouchAmount\s*=`): 초기값 `false`·`0f`(`:40`·`:41`), 켜짐 경로 `:197`·`:201`·`:202`(모두 `:190` 의 `if (!allowCrouch) … return;` 뒤), `StandUpImmediately` `:213`·`:214`(기본값으로만 되돌림). → 처음부터 꺼진 플레이어는 `crouchToggled == false`, `crouchAmount == 0f` 가 끝까지 유지된다.

| 지점 | 꺼짐에서 계산하는 값 | 원래와 같은가 |
|---|---|---|
| 필드 직렬화 | 새 public 필드 여섯은 씬·프리팹에 저장된 값이 없어 필드 초기값(`allowCrouch = false`)으로 읽힌다 | 같다 |
| `OnEnable` `:78` | 조건 `false \|\| 0f != 0f` 거짓 → `StandUpImmediately` 안 부름. 카메라 안 건드림 | 같다(`hasGroundedPosition = false` 만 원래대로) |
| `Update` 낙하 방어 `:84~93`, `IsBlocked` 분기 `:96~101`, 커서 `:104` | diff 없음 | 같다 |
| `HandleCrouch` `:190~195` | `!allowCrouch` 참 → 내부 조건 거짓 → 바로 `return`. **`Input` 을 읽지 않고, `:200~206` 의 카메라 이동(S2 판단 2)에 닿지 않는다** | 같다(추가된 호출이 아무것도 바꾸지 않음) |
| `HandleMovement` `:145` `CurrentMoveSpeed()` `:232` | `crouchAmount > 0f` 거짓 → `moveSpeed` 그 자체 | 같다(`moveDirection.normalized * moveSpeed`) |
| `HandleHeadBobbing` `:172` `CameraBaseY()` `:227` | `CrouchCameraOffset()` `:221` 이 곱셈 없이 리터럴 `0f` → `currentDefaultCameraY - 0f`. IEEE 754 에서 `x − (+0) = x`(−0 포함) | 같다(머리 흔들림 두 갈래 모두) |
| `SetCameraHeight` `:250~258` | `currentDefaultCameraY = height` 뒤 y = `CameraBaseY()` = `height` | 같다 |
| `GetCameraHeight` `:268~271` | `currentDefaultCameraY` 그대로(주석만 바뀜) | 같다 |
| `SetVerticalRotation`·`HandleRotation`·`maxFallSpeed` | diff 없음 | 같다 |

- **착석 연출**: `Inter_Manager` 는 `SetCameraHeight(Mathf.Lerp(standHeight, sittingCameraHeight, t))`(`:410`), 기립 `:716`·`:723`, 기억 `GetCameraHeight()`(`:756`) 를 부른다. 위 표대로 꺼진 플레이어에서 입력·출력이 같아 착석·기립 높이가 그대로다. `Inter_Manager` 는 이 PR 에서 바뀌지 않았다
- **S2 판단 2("앉은 정도가 바뀐 만큼 카메라를 그 프레임에 바로 옮김", `:204~206`)**: `HandleCrouch` 안 `allowCrouch` 검사 뒤에만 있다. 꺼짐 경로에서 도는 카메라 이동은 `StandUpImmediately` `:215` 하나인데, 그 호출부 `:78`·`:193` 의 조건이 위 이유로 늘 거짓이다 → **꺼짐에서는 한 번도 돌지 않는다**
- 실행 중에 `allowCrouch` 를 켰다가 끄면 다음 막히지 않은 프레임에 즉시 선다(`:193`) — 명세 "꺼져 있으면 앉은 정도는 항상 0" 과 맞는다. 지금 실행 중에 이 값을 바꾸는 코드는 없다

## 3. 켜짐 동작 (명세 1-4 대조)

| 명세 | 코드 | 확인 |
|---|---|---|
| C 누르면 토글 | `:197` `GetKeyDown(crouchToggleKey)` → `crouchToggled = !crouchToggled` | ✅ |
| 왼쪽 Ctrl 누르는 동안 | `:198` 목표 = `crouchToggled \|\| GetKey(crouchHoldKey)` (앉음 = 토글 OR 누름) | ✅ |
| 기준 높이 = `currentDefaultCameraY − 앉은 정도 × crouchCameraDrop` | `:219~228` | ✅ |
| 앉은 정도 0~1 로 부드럽게 | `:201` `Mathf.Lerp(…, dt × crouchTransitionSpeed)`(t 가 [0,1] 로 잘려 값이 0~1 밖으로 나가지 않음), `:202` 0.001 안이면 목표값에 붙임 → 서면 정확히 `0f` | ✅ |
| 머리 흔들림은 기준 높이 중심 | `:172~184` 두 갈래 모두 `baseY` | ✅ |
| 속도 배율 | `:230~233` `moveSpeed × Lerp(1, crouchSpeedMultiplier, 앉은 정도)` — 다 앉으면 0.5배 | ✅ |
| `Set/GetCameraHeight` 는 서 있을 때의 기준 높이 | Set 은 저장값 = `height`, 카메라 = `height − 앉아서 내려간 만큼`. Get 은 저장값 | ✅ |
| `IsBlocked` 동안 입력 무시·상태 유지 | `:96~101` 의 `return` 이 `:106` `HandleCrouch` 앞. 막힌 동안 `HandleHeadBobbing` 도 돌지 않아 카메라도 그 자리 | ✅ |
| `OnEnable` 즉시 선 상태 | `:78` → `:210~216` 앉은 정도 0·토글 꺼짐·카메라를 그만큼 위로. 첫 `OnEnable`(Start 전)은 조건 거짓, `cameraTransform` null 가드도 있음. 구역 재진입은 `GameFlowManager.Enter` 가 `player.SetActive(true)` 로 부른다 | ✅ |
| 기본값 0.7 m · 0.5배 · 전환 10, 키 C·LeftControl | `:27~37`, 툴팁에 ⚠ 표시 | ✅ |
| `CharacterController` 높이·중심 불변 | diff 에 `cc.height`·`cc.center` 없음 | ✅ |

- 카메라를 앉은 정도만큼 바로 옮기는 것(S2 판단 2)과 머리 흔들림의 맞물림을 따라가 봤다. 걸을 때는 흔들림이 `baseY + sin` 으로 절대값을 다시 놓아 앞의 이동을 덮고, 멈춰 있을 때는 카메라와 `baseY` 가 같은 만큼 내려가 둘의 차이(흔들림 잔여)만 기존 `Lerp 5` 가 줄인다 — 어느 쪽도 이중으로 내려가지 않는다
- Play 중 인스펙터에서 `crouchCameraDrop` 을 바꿔도(즉석 조정) 멈춰 있으면 카메라가 `Lerp 5` 로 새 기준 높이에 따라가고 걸으면 바로 맞는다 — 값 조정이 그대로 보인다

## 4. `RoundBreakPanel` (명세 2-2 대조)

| 명세 | 코드 | 확인 |
|---|---|---|
| `forensicsListBox` 추가, 비면 `forensicsListRoot.gameObject` | `:91~92`, `:473` (둘 다 비면 아무것도 안 함) | ✅ |
| 그린 줄 0 → 숨김, 1 이상 → 보임 | `:474~475` `forensicsEntries.Count > 0`, 바뀔 때만 `SetActive` | ✅ |
| 감정 전에도 숨김 | `done` 거짓이면 `:455` 블록을 건너뛰어 줄 0 → 숨김 | ✅ |
| 다른 동작 불변 | 알림 `:448~452` diff 없음. `:455~470` 은 원래의 `if (!… ) return;` 를 반대 조건 `if` 블록으로 감싼 것이고 블록 안 줄은 들여쓰기만 바뀜. 원래 함수에서 `return` 뒤에 있던 것은 줄 그리기뿐이라 순서·결과가 같다. `CreateForensicsEntry`·보고서 열기·호출 시점(`RefreshView`·`HandleEvidenceChanged`) diff 없음 | ✅ |

- `ClearForensicsEntries` 가 리스트를 바로 비우고(`Destroy` 는 프레임 끝) 그 뒤에 줄을 다시 만들므로 `Count` 에 지난 줄이 섞이지 않는다
- 칸을 숨긴 채 줄을 만들어도(템플릿이 칸 안) `SetActive(true)` 로 켠 줄이 칸을 켤 때 함께 보인다. 레이아웃은 칸이 켜질 때 다시 계산된다
- 이 함수는 패널이 열릴 때(`Open → RefreshView`)와 열린 동안의 갱신에서만 돈다 — 닫힌 패널 안의 칸 상태는 다음 열기 때 맞춰진다

### S2 통합 메모 확인 (씬은 텍스트로 판단하지 않음 — 보고서 근거)

`Docs/Reviews/2026-10-07_Integration_Forensics.md` 3장 표(오브젝트 열 머리 `RoundUI/BreakPanel/…`):

- `ForensicsList` = Image(흰 6%) + ScrollRect — **회색 칸**, 연결 칸 "—"
- `ForensicsList/Viewport/Content` = `forensicsListRoot`
- `ForensicsNoticeText` = `BreakPanel` 바로 아래 형제(탭과 기록 창 사이 띠) — 칸 안에 들어 있지 않다

→ S2 메모 "**`forensicsListBox` 에 `ForensicsList` 를 꼭 연결**, 비워 두면 `Content` 만 숨고 회색 칸은 남는다", "알림 문구는 칸 밖이라 함께 숨지 않는다" 는 이 보고서와 맞다. 지금 씬이 그 보고서와 같은 구조인지는 통합이 에디터로 확인한다.

## 5. 발견

| # | 심각도 | 위치 | 내용 · 재현 | 넘길 곳 |
|---|---|---|---|---|
| F1 | 정보 | `PlayerController.cs:31` (⚠1) | **에디터 Play 중 Ctrl 을 누른 채 WASD** 를 누르면 Ctrl+D(하이어라키 선택 오브젝트 복제)·Ctrl+S 같은 에디터 단축키와 겹칠 수 있다(S2 보고 6장과 같은 취지, 실측 안 함). 빌드에는 영향 없음. 통합 Play 확인 ②(앉은 채 걷기)는 **C 토글로** 하고, Ctrl 은 제자리에서 누름·뗌만 보면 안전하다. 녹화를 에디터에서 한다면 ⚠1 키를 정할 때 참고 | 통합·브레인(⚠1) |
| F2 | 정보 | `ProjectSettings/InputManager.asset` (`Fire1`·`Enable Debug Button 1` = `left ctrl`) | `Fire1` 을 읽는 스크립트가 없어 지금은 영향 없음. `Enable Debug Button 1` 은 URP 렌더링 디버거의 Ctrl+Backspace 열기 조합의 한쪽 — 앉은 채 Backspace 를 누르면(게임은 Backspace 를 쓰지 않음) 에디터·개발 빌드에서 디버거 창이 열릴 수 있다. 나중에 `Fire1` 을 쓰는 코드가 생기면 Ctrl 앉기와 겹친다 | 기록만 |
| F3 | 정보 | `PlayerController.cs:33` (⚠2) | `crouchCameraDrop` 은 카메라 **로컬** y 기준이라 플레이어 루트 스케일이 1 이 아니면 실제로 내려가는 높이가 배율만큼 달라진다. 명세는 실척 `Player_Field` 기준(0.7 m → 눈높이 약 0.9). 심문실처럼 배율을 둔 플레이어에 켤 일이 생기면 값을 다시 잡는다 | 통합(⚠2 조정 때) |
| F4 | 정보 | `RoundBreakPanel.cs:473` | `forensicsListBox` 를 비워 두면 폴백이 `Content` 라 **원래 증상(빈 회색 칸)이 그대로 남는다.** 코드 결함이 아니라 연결 몫 — 4장 대로 `ForensicsList` 연결 필수 | 통합 |

## 6. 통합에 넘길 것

- `Player_Field` 의 `PlayerController.allowCrouch` 켜기(다른 앉기 값은 기본값). 심문실·오피스 플레이어는 끈 채로
- `RoundBreakPanel.forensicsListBox` ← `RoundUI/BreakPanel/ForensicsList`(F4). 연결 전에 그 칸 안에 `ForensicsNoticeText`·`LogScroll` 등 다른 UI 가 없는지 에디터로 확인
- Play 확인은 명세 3장 ①~⑥ 그대로. ② 는 C 토글로 걸어 본다(F1). ④ 심문실에서 C·Ctrl 무반응과 착석·기립 높이 그대로 — 2장에서 코드로는 같음을 확인했고 Play 로 한 번 본다
- ⚠1·⚠2 는 확정하지 않았다(즉석 조정 대상)
