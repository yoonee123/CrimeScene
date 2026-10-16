# S3 검증 보고: 현장 가구 다시 닫기 (UNITY-265, PR #544)

- 작성: `[S3]` 세션, 2026-10-16
- 대상: PR #544 `feat/field-furniture-close`, **검증 head `aba031a9f220c7c94b2d8e1b9fec0f10812bcded`**(보고서 쓰기 직전 `gh pr view 544` 로 다시 확인 — 같음)
- 기준 커밋: **`origin/feat/unity-261-sound` `4912fd1`**(사운드 PR #517, 아직 머지 전) — `aba031a` 의 바로 앞 커밋이다
- 기준 문서: 명세 `Docs/Specs/Field_Furniture_Close.md`(origin/main, #538), S2 보고서 `Docs/Reviews/2026-10-16_S2_FieldFurnitureClose.md`(PR 브랜치)
- 편집한 것: 이 보고서뿐. 코드·씬·프리팹은 읽기만 했고, 시험은 저장소 밖 스크래치 프로젝트에서 했다

## 판정: **통과 — VERIFIED**

결함 없음. 명세 2장의 12개 항목이 모두 코드와 시험으로 맞고, `closable` 을 끈 가구와 `None` 가구는 기준판 `4912fd1` 과 동작이 같다(동작 기록 53줄 완전 일치). 다만 **브레인이 판단할 관찰이 하나 있다(6장 O1)**: 회전 가구 11개는 트리거가 문짝에 붙어 있어서, 열면 트리거도 같이 돌아간다. 그래서 문을 연 그 자리에서는 닫기 안내가 뜨지 않는다(스크래치에서 재현함). 명세 위반은 아니지만, "다시 닫을 수 있게" 라는 사용자 의도에는 닿는 문제다. 통합 2층에서 반드시 봐야 한다.

---

## 1. 범위·충돌 (①)

| 확인 | 결과 |
|---|---|
| `git diff --stat 4912fd1 aba031a` | **세 파일** — `Assets/Jeong/Scripts/FieldInteractable.cs`(+131 −13), `Assets/Jeong/Scripts/EvidencePickup.cs`(+3), S2 보고서(+134) |
| `.meta`·`.unity`·`.prefab`·팀원 폴더·`Assets/Main`·`Server`·`Packages`·`ProjectSettings` | **0** (경로 지정 `git diff --stat` 출력 없음) |
| `git merge-tree --write-tree origin/main aba031a` | 충돌 없음, 트리 `bb5bf0c` |
| `git merge-tree --write-tree origin/main 4912fd1`(#517 만 합친 상태) | 충돌 없음, 트리 `7eefa9b` |
| 두 트리 차이 `git diff --stat 7eefa9b bb5bf0c` | 위 세 파일뿐 → **#517 을 먼저 합친 뒤 #544 를 합쳐도 결과가 같다** |
| 다른 열린 PR 과 파일 겹침 | **0** — #516(`ChatManager.cs`·`Inter_UI.cs`·보고서), #526(`GuestLogin.cs`·`LoginSceneLoader.cs`·`ServerGameReset.cs`(+meta)·보고서), #537(아이콘 png 2·meta 2·보고서) |
| GitHub PR diff | base 가 main 이라 #517 의 파일 12개가 함께 보인다(15개) — 정상. #517 머지 뒤에는 위 세 파일만 남는다 |

## 2. 배치모드 컴파일 (②)

- 자기 워크트리를 `aba031a` 로 detach 하고, C: 여유 42 GB 를 확인한 뒤 실행: Unity 2022.3.62f3 `-batchmode -quit -nographics`
- 결과: **`error CS` 0**, `*** Tundra build success (15.29 seconds), 601 items updated, 652 evaluated`, `Exiting batchmode successfully now!`, 종료 코드 0. 바뀐 두 파일의 `warning CS` 도 0
- 임포트 때문에 워크트리의 `.vscode/settings.json`·`ProjectSettings/ShaderGraphSettings.asset` 가 바뀌어 있었다 → `git restore` 로 되돌렸다(커밋하지 않음)

## 3. 명세 2장 대조 (③)

줄 번호는 `aba031a` 의 `FieldInteractable.cs` 기준이다. "시험" 은 5장 스크래치 시험의 이름이다.

| 명세 2장 | 코드 | 확인 | 결과 |
|---|---|---|---|
| 대상 — `Move`·`Rotate` 만, `None` 은 한 번 | `CanClose => closable && motion != None` `:207`. 아래 분기가 모두 이것 하나를 본다 | 동작 기록 D·E(`None` + `closable` 켬)가 기준판과 같다 | ✓ |
| `closable` 기본 true, 끄면 지금 동작 | `:156`. 씬·프리팹에 저장된 값이 없으니 불러올 때 초기값 true 가 쓰인다(5장의 데이터에 덮어쓰기 0) | 동작 기록 A·B·C·F·G·H·I(`closable` 끔)가 기준판과 같다 | ✓ |
| 연 뒤 E → 닫힘 → E → 열림 되풀이, `openOnce` 를 보지 않음 | `Update` 의 문턱 `:311` `opened && openOnce && !CanClose`, `Operate` 첫머리 `:332~336` | `AimFlow_Drawer_Evidence_Acquired`: 열기 → 닫기 → 열기 → 닫기 → 열기. 문턱은 코드로 확인(배치모드에서 E 키는 흉내 낼 수 없다 — `Operate` 를 리플렉션으로 불렀다) | ✓ |
| 원래 자리는 `Awake` 에서 기억 | `:242~245`, 지금 목표 `:477~478` | 닫힌 서랍이 Awake 때 자리로(오차 < 1e-4), 회전 문이 회전 0 으로 돌아온다(`DoorTrigger_RotatesWithDoor`) | ✓ |
| 닫으면 `revealTargets` 를 모두 끄고, 열면 모두 켠다 | 끄기 `Close` `:378~387`, 켜기는 기존 `Operate` `:340~349` | 닫으면 증거가 꺼지고 다시 열면 켜진다. 닫힌 서랍을 가리키면 점이 증거가 아니라 서랍을 잡는다(증거가 꺼져 `FieldAim` 등록에서 빠짐) | ✓ |
| **주운 증거는 다시 열어도 나타나지 않음** | `EvidencePickup.OnEnable :106~114 → ApplyAcquiredState :244~262` (`SetActive(false)`) | 증거가 `revealTarget` 자기 자신인 경우·묶음 오브젝트의 자식인 경우 **둘 다**, 다시 연 같은 프레임·다음 프레임·보간이 끝난 뒤 모두 꺼져 있다. 묶음 경우 안 주운 자식은 다시 보인다. **경고·에러 로그 0** — `Application.logMessageReceived` 로 Warning 이상을 모두 모아 0 건인지 확인했다(OnEnable 안에서 SetActive(false) 를 부르는 경로) | ✓ |
| 줍기 요청 중이면 닫지 않음 ⚠1 | `Close` 첫 줄 `:374` → `IsRevealedPickupRequesting` `:399~413`(자식까지, 꺼진 것도 포함), `EvidencePickup.IsRequesting` `EvidencePickup.cs:53` | `RequestingPickup_BlocksClose`: 요청 중에 E 를 누르면 자리·`opened`·증거 켜짐·`닫힘` 로그가 모두 그대로다. 요청이 끝난 뒤 E 를 누르면 닫힌다 | ✓ |
| 자동 문구 ⚠2 — `열기` 로 끝나면 `닫기` 로, 아니면 `닫기`, `closePromptText` 가 우선 | `ResolveClosePromptText` `:546~557`(Awake `:246`·OnValidate `:253~256` 에서 미리 만든다), `CurrentPromptText` `:197~204` | `AutoPrompt_RealData`: 5장의 **실제 데이터 문구 10종**과 끝 공백, `closePromptText` 를 넣은 경우까지 12건. 닫으면 다시 `promptText` 로 돌아간다 | ✓ |
| 닫기 문구가 점 에임에 뜨는가 | `FieldAim.SetFocus` `FieldAim.cs:244~262` — 대상이 같아도 문구가 바뀌면 다시 띄운다(`:247`) | **실제 `FieldAim` 으로**: 열기 전 `서랍 열기`, 연 뒤 서랍 몸통을 가리키면 `서랍 닫기`, 증거를 가리키면 `수집`, 닫은 뒤 `서랍 열기`(5장) | ✓ |
| `closeClip` 은 닫기 시작할 때 한 번, 여는 소리는 그대로 | `Close` `:390` `Sfx.Play(closeClip)`(null 이면 `Sfx.Play` 가 바로 돌아간다) | `Sounds`: 소리 순서가 `open_clip → close_clip → open_clip` 이다. 옛 `sfx` 만 넣은 가구는 닫을 때 one-shot 이 생기지 않는다(1 → 1). `closeClip` 이 비면 닫을 때 소리가 없다 | ✓ |
| 보간 중 E — 지금 자세에서 새 목표로 | `MotionRoutine` `:443~447`(출발점 = 지금 자세, 목표 = `CurrentTarget*`), `StartMotion` 이 돌던 코루틴을 멈춘다 `:419~423` | `Reverse_And_DisableMidMotion`: 여는 중(z 0.229/0.6) E → 부른 순간 자리가 그대로이고, 돌아서는 동안 **프레임당 최대 이동 0.0052 m**, 끝은 닫힌 자리 | ✓ |
| 꺼질 때 — 지금 목표로 맞춤 | `OnDisable` `:272~281` `if (opened \|\| wasMoving) ApplyMotionTarget()` | 닫는 중에 꺼지면 닫힌 자리로, 여는 중에 꺼지면 연 자리로 간다. 다시 켠 뒤 문구도 맞다. 한 번도 열지 않은 가구는 다른 스크립트가 옮겨 둔 자리를 건드리지 않는다(동작 기록 I) | ✓ |
| 윤곽선 — `opened && openOnce && !닫을 수 있음` 일 때만 끔 | `UpdateHighlight` `:495` | 코드로 확인(지금 다섯 방 모두 윤곽선이 꺼져 있다) | ✓ |
| 로그 — `[FieldInteractable] {name} 닫힘, 숨긴 것 n개` | `:395`, n 은 `activeSelf` 였던 것만 센다 | `Drawer 닫힘, 숨긴 것 1개` → 주운 뒤 `Drawer 닫힘, 숨긴 것 0개` | ✓ |

## 4. 회귀 (④)

### 4-1. 동작 기록 diff — 기준판 `4912fd1` 과 같다

같은 스크래치 프로젝트에서 `FieldInteractable.cs` 만 `4912fd1` 판과 `aba031a` 판으로 바꿔 끼우고, 같은 시험(`LegacySnapshot`)을 두 번 돌렸다. **실제 `FieldAim` 이 있는 점 에임 경로**다(S2 시험은 `FieldAim` 이 없는 폴백 경로였다).

- 시나리오 9가지: A Move+`openOnce`(증거), B Move 되풀이(`openOnce` 끔), C Rotate+`openOnce`, D `None`+`openOnce`(새판은 `closable` 켬), E `None` 되풀이(`closable` 켬), F `promptAfterOpen` 있음, G 미리 주운 증거, H 보간 중 꺼짐, I 한 번도 열지 않고 꺼짐(다른 스크립트가 옮긴 자리)
- 시나리오마다 시작 → 조작1(보간 중) → 조작1 끝 → 조작2(보간 중) → 조작2 끝 → 끔 → 켬 의 7단계를 기록한다. 기록 항목은 자세(위치·회전)·`opened`·`AimEligible`·`AimPromptText`·드러낸 것 켜짐·실제로 뜬 안내·점 포커스·보간 여부다. 모두 53줄이다
- 첫 실행에서는 53줄 중 1줄(A 의 "조작1, 보간 중" z 0.001 vs 0.000)이 달랐다. 보간 도중 두 프레임 뒤의 값이라 실시간 프레임 길이 차이로 보였고, 그래서 `Time.captureFramerate = 60` 으로 프레임 시간을 고정해 두 판을 다시 돌렸다 → **53줄 완전 일치**(`diff` 출력 없음, 보간 중 자세 z 0.022·회전 355.01° 까지 같음)

### 4-2. 코드 경로

S2 보고서 2장의 표(바뀐 여섯 곳이 `CanClose == false` 일 때 옛 식과 같아짐)에 동의한다. 덧붙여 `MotionRoutine` 은 목표를 시작할 때 한 번 읽어 둔다. 옛 판도 회전 목표는 그렇게 했고 위치 목표만 매 프레임 필드를 읽었다. 그래서 Play 중에 인스펙터에서 `targetLocalPosition` 을 바꾸면 보간 중에만 차이가 난다 — 실제 동작과는 관계없다.

### 4-3. 점 에임 쪽 `AimEligible`·`AimPromptText`

- 닫혀 있으면 `promptText`, 열려 있으면 닫기 문구다. 닫기 문구는 비는 일이 없으므로(최소 `닫기`) 닫을 수 있는 가구는 **열린 뒤에도 계속 점 에임 대상**이다. 옛 판은 `openOnce` 로 연 뒤 문구가 비어 대상에서 빠졌다. 의도된 변화다
- 이 때문에 방 문 `RoomDoor.cs:300`(`aim.HasFocus` 면 일찍 나가기 안내를 양보)에서, 열린 가구를 가리키는 동안에도 문 안내가 양보된다. 열기 전 가구를 가리킬 때와 같은 규칙이라 회귀는 아니고 참고로만 적는다
- 열린 서랍 안의 안 주운 증거는 `FieldAim.PickTarget` 의 증거 우선 규칙대로 증거가 먼저다(시험으로 확인). 닫으려면 점을 증거 밖 가구 몸통으로 옮겨야 한다 — S2 보고서 4-3·5장과 같다

### 4-4. 폴백(FieldAim 없음)에서 같은 E 가 증거와 가구에 함께 가는 경우 (S2 4-8)

S2 판단에 동의한다. `FieldAim` 은 `Field.prefab` 에 붙어 있고(스크립트 guid 검색 1건), 연습 씬도 `Field.prefab` 을 품으므로 실제 현장은 점 에임 경로다. 점 에임에서는 포커스가 하나라 E 가 한쪽에만 간다. 폴백에서 이 일이 생겨도 결과는 "서랍이 닫히고 증거가 숨는다(주워지지 않음)" 이고, 다시 열면 되돌아오므로 잃는 것은 없다 — 결함이 아니다.

### 4-5. 증거 동기화(`EvidenceToast`)와 부딪히지 않는가

`EvidenceToast.SyncPickups`(`EvidenceToast.cs:163~184`, `startedHidden` 은 `:177`)는 씬을 불러올 때 꺼져 있던 증거(`startedHidden`)는 켜지 않는다. 5장 데이터에서 `revealTargets` 는 **모두 처음에 꺼져 있다** — 그래서 닫힌 가구 뒤의 증거를 이 동기화가 다시 켜는 일은 없다. 끄는 쪽(주웠으면 끔)은 원래 동작 그대로다.

## 5. 스크래치 PlayMode 시험 (저장소 밖)

- 위치: 세션 스크래치 폴더의 빈 Unity 2022.3.62f3 프로젝트(Test Framework 1.1.33). 시험 소스는 공유 노트 폴더에 `UNITY-265_s3_*` 로 남겼다
- **실제 파일(바이트 그대로)**: `FieldInteractable.cs`(`aba031a`, 비교 때는 `4912fd1`), `EvidencePickup.cs`·`FieldAim.cs`·`Sfx.cs`(`aba031a`)
- **대역**: `PlayerController`(IsBlocked)·`FieldRoomTimer`(잠금 없음)·`AudioManager`(재생 기록)·`FieldPrompt`(Show/Hide 기록, 증거 문구 `수집`)·`EvidenceState`(실제처럼 `OnChanged` 다음에 콜백)
- 플레이어는 실제 `Player_Field` 와 같은 `CharacterController`(반지름 0.3, 높이 1.8, 중심 0.9)이고, 카메라는 `Camera.main` 이다. `-runTests -testPlatform PlayMode`(`-nographics` 없이 — 카메라 광선 때문), `Application.runInBackground = true`
- 결과: 새판 **8 / 8 통과**(13.2초). 기준판 `LegacySnapshot` 1 / 1 통과. 모든 시험은 끝에 "Warning 이상 로그 0" 을 확인한다

| 시험 | 본 것 |
|---|---|
| `DoorTrigger_RotatesWithDoor` | 6장 O1 — 실제 사물함 문 트리거 값으로 회전 문을 열면 그 자리에서는 안내가 없다. 돌아간 트리거 쪽으로 옮기면 `사물함 문 닫기` 가 뜨고 닫힌다 |
| `AimFlow_Drawer_Evidence_Acquired` | 실제 `FieldAim` 으로 본 문구 흐름, 닫으면 증거가 꺼지고 점이 증거를 잡지 않음, 주운 증거가 다시 열어도 없음, 로그 두 줄 |
| `Container_AcquiredChildStaysHidden` | 묶음 오브젝트 — 주운 자식만 안 나타남 |
| `RequestingPickup_BlocksClose` | ⚠1 |
| `Reverse_And_DisableMidMotion` | 보간 중 E·보간 중 꺼짐(양방향) |
| `AutoPrompt_RealData` | ⚠2 — 실제 문구 10종 + 끝 공백 + `closePromptText` |
| `Sounds` | `openClip`/`closeClip` 순서, 옛 `sfx` 는 닫을 때 안 냄 |
| `LegacySnapshot` | 4-1 |

## 6. 관찰 (결함 아님)

### O1. 회전 가구 11개 — 트리거가 문짝과 함께 돌아, 연 자리에서는 닫기 안내가 뜨지 않는다 (**브레인 판단 필요, 통합 2층 필수**)

- **원인**: 5장 데이터에서 `Rotate` 가구 12개 가운데 11개가 `movingPart` 가 비어 있다(= 자기 자신). 트리거 콜라이더도 그 문짝 오브젝트에 붙어 있다. 그래서 문을 열면 트리거가 경첩(피벗)을 축으로 함께 돈다. 예외는 심사 사무실 금고 문 하나로, 트리거는 고정된 `Door` 에 있고 움직이는 것은 그 자식 `Hinge` 다(YAML 로 `Hinge.m_Father = Door` 확인)
- **크기**: 트리거 중심을 목표 회전만큼 돌리면 문짝 10개는 0.89~1.32 m, 액자는 0.47 m(문짝 로컬 단위) 옮겨 간다. 트리거 깊이는 문짝 0.48~0.67 m, 액자 0.25 m 다. 숙소 옷장 3개는 인스턴스 배율이 1.19~1.26 이라 실제로는 더 멀리 간다. 사물함·캐비닛·옷장(짐 보관소·심사 사무실)은 배율 덮어쓰기가 없다
- **재현**(`DoorTrigger_RotatesWithDoor`, 짐 보관소 사물함 실제 값: center (0.17, −0.1, 0.76), size (0.62, 2, 0.48), 목표 Y −100):
  - 열기 전 문 앞(트리거 안): `inside=True`, 안내 `사물함 문 열기`
  - 연 뒤 **같은 자리**에서 열린 문짝을 바라봄: `inside=False eligible=False`, **안내 없음**. 트리거 중심이 (0.17, 0.76) → (−0.78, 0.04) 로, 열린 문짝의 바깥면 쪽으로 옮겨 갔다
  - 그 쪽으로 옮겨 서면 `사물함 문 닫기` 가 뜨고 E 로 닫힌다
- **사용자에게 보이는 모습**: 문을 열고 안을 본 뒤 그 자리에서 다시 E 를 누르면 아무 반응이 없다. 닫으려면 열린 문짝 바깥쪽으로 돌아가야 한다. 증거가 숨은 회전 가구는 짐 보관소 옷장 `dress`·가운데 사물함 `shoulder_girdle`, 숙소 옷장 `park_tb`·`credit_card` 다
- **명세와의 관계**: 명세 2장에는 트리거 이야기가 없고, 코드는 명세대로다. 그래서 결함으로 판정하지 않았다. 다만 사용자 요청("한번 인터랙트했던 건 다시 인터랙트가 가능하게")에는 닿는다
- **선택지(결정은 브레인)**:
  - (a) 그대로 두고 통합 2층·3층에서 실제 느낌을 본다
  - (b) 통합이 해당 가구의 트리거·`FieldInteractable` 을 문짝이 아닌 **고정 부모**로 옮기고 `movingPart` 에 문짝을 넣는다(금고 문 방식). 프리팹 작업이고, 숙소 4개는 한지호 폴더다(10-16 결정으로 직접 수정 가능, 머지는 사용자)
  - (c) 코드 보완 — 예: 닫을 수 있는 가구는 열린 동안 플레이어 판정을 Awake 때 자리의 트리거로 한다. 이건 새 명세와 S2 가 필요하다
- **이동(`Move`) 가구** 12개(main) 중 11개도 트리거가 서랍과 함께 움직인다. 다만 플레이어 쪽(앞)으로 0.4~1 m 나오는 것이라 안에 남을 가능성이 높다. 짐 보관소 큰 캐리어는 `movingPart` 가 따로 있어 트리거가 움직이지 않는다. 그래도 2층에서 함께 본다

### O2. 줍기 요청이 끝나지 않으면 그 가구는 닫히지 않는다 (참고, 기존 구조)

`EvidenceState.CreateJsonPost`(`EvidenceState.cs:433~441`)에는 `timeout` 이 없다. 서버가 응답하지 않으면 `requesting` 이 계속 true 로 남고, 그 동안 가구는 닫히지 않는다(⚠1). 원래도 그 증거는 다시 주울 수 없는 상태였으니 이 PR 이 만든 문제는 아니다. 실패 응답이 오면 콜백이 오므로 풀린다.

### O3. 열린 가구가 계속 점 에임 대상 (4-3)

방 문 일찍 나가기 안내를 양보하는 범위가 "열기 전 가구" 와 같아졌다. 참고로만 적는다.

## 7. 실제 데이터 — 코드가 들어가면 무엇이 닫히나 (⑤)

- 읽은 것: origin/main 의 `Assets/Jeong/Prefabs/Field.prefab`(짐 보관소 `Room_room_keep`·심사 사무실 `Room_room_panel`), `Assets/Sleepyeon/Prefabs/Field/Room_room_press.prefab`(프레스룸), `Assets/Jiho/Prefabs/Field/Room_room_lodging.prefab`(숙소). **대기실은 main 에 아직 없다** — 통합 중인 `origin/feat/field-room-stay`(`ef42c03`)의 `Assets/Yeonju/Prefabs/Field/Room_room_stay.prefab` 을 참고로 읽었다
- 방법: YAML 을 문서 단위로 파싱했다. 중첩 프리팹 인스턴스에 덧붙인 컴포넌트는 인스턴스 부모 경로로 방을 찾았다. `FieldInteractable` 의 스크립트 guid 가 있는 파일은 위 세 개뿐이다(+대기실). **씬·프리팹 어디에도 `FieldInteractable` 칸(`promptText`·`motion`·`openOnce`·`promptAfterOpen`·`revealTargets` 등) 덮어쓰기가 없다**(`propertyPath` 검색 0건) → 아래 값이 곧 실행 때 값이다
- 공통: 모든 가구가 `openOnce = 1`, `promptAfterOpen` 빈 값이다(S2 4-5 와 같음). `revealTargets` 는 모두 증거 오브젝트 자신이고 처음에 꺼져 있다. 여러 가구가 함께 쓰는 `revealTargets`·`movingPart` 는 없다. `sfx`·`openClip` 을 넣은 가구는 0(소리는 #517 통합 몫)

### 7-1. 방별 요약

| 방 | `FieldInteractable` | 닫히게 되는 것(Move·Rotate) | 그대로 한 번(None) |
|---|---|---|---|
| 짐 보관소 | 10 | 8 — Move 3, Rotate 5 | 2 |
| 심사 사무실 | 6 | 6 — Move 4, Rotate 2 | 0 |
| 프레스룸 | 7 | 2 — Move 1, Rotate 1 | 5 |
| 숙소 | 11 | 8 — Move 4, Rotate 4 | 3 |
| (대기실, 통합 중·참고) | 9 | 3 — Move 3 | 6 |
| **main 합계** | **34** | **24** | **10** |

### 7-2. 닫히게 되는 가구와 자동 문구

**어색함** 열의 ● 는 자동 문구가 그냥 `닫기` 가 되는 가구다 — 통합이 `closePromptText` 를 채울 후보다. 이 열의 제안 문구는 S3 제안일 뿐이다 ⚠. ▲ 는 O1(회전 트리거)에 해당하는 가구다.

| 방 | 가구(경로) | motion | `promptText` | 자동 닫기 문구 | 어색함 | 드러내는 증거 |
|---|---|---|---|---|---|---|
| 짐 보관소 | `Furniture/Carrier_Big` (movingPart 따로) | Move | 캐리어 밀기 | 닫기 | ● 예: `캐리어 되돌리기` | `glass_chop` |
| 짐 보관소 | `Furniture/Carrier_Small` | Move | 캐리어 밀기 | 닫기 | ● 예: `캐리어 되돌리기` | - |
| 짐 보관소 | `Props/ShelfN_Box_2` | Move | 상자 꺼내기 | 닫기 | ● 예: `상자 넣기` | - |
| 짐 보관소 | `Furniture/Locker_E` 문 ▲ | Rotate | 사물함 문 열기 | 사물함 문 닫기 | | - |
| 짐 보관소 | `Furniture/Locker_W` 문 ▲ | Rotate | 사물함 문 열기 | 사물함 문 닫기 | | - |
| 짐 보관소 | `Furniture/Locker_M` 문 둘 ▲ | Rotate | 사물함 문 열기 | 사물함 문 닫기 | | 한쪽 `shoulder_girdle` |
| 짐 보관소 | `Furniture/Closet` 문 ▲ | Rotate | 옷장 문 열기 | 옷장 문 닫기 | | `dress` |
| 심사 사무실 | `Furniture/Safe/Door` (movingPart `Hinge`) | Rotate | 금고 문 열기 | 금고 문 닫기 | | `deposit`, `paparazzi` |
| 심사 사무실 | `Furniture/FileCabinet_E` 문 ▲ | Rotate | 캐비닛 문 열기 | 캐비닛 문 닫기 | | - |
| 심사 사무실 | `Furniture/Display_1/…/Table_cabinet_A_drawer_Top` | Move | 서랍 열기 | 서랍 닫기 | | - |
| 심사 사무실 | `Clutter/Board_Cabinet_N/…/Table_cabinet_A_drawer_Top` | Move | 서랍 열기 | 서랍 닫기 | | - |
| 심사 사무실 | `Clutter/…/Dresser_B_drawer_Top`·`Dresser_B_drawer_Bottom` | Move | 서랍 열기 | 서랍 닫기 | | - |
| 프레스룸 | `SM_PhotoFrameA` ▲ | Rotate | 액자 뒤를 본다 | 닫기 | ● 예: `액자 되돌리기`(명세 예) | - |
| 프레스룸 | `SM_Desk_A_Drawer (5)` | Move | 서랍장 꺼내기 | 닫기 | ● 예: `서랍장 넣기` | - |
| 숙소 | `Wardrobe_wide  (1)` 문 둘 ▲ | Rotate | 옷장 문 열기 | 옷장 문 닫기 | | 한쪽 `park_tb` |
| 숙소 | `Wardrobe_wide ` 문 ▲ | Rotate | 옷장 문 열기 | 옷장 문 닫기 | | - |
| 숙소 | `Wardrobe_small` 문 ▲ | Rotate | 옷장 문 열기 | 옷장 문 닫기 | | `credit_card` |
| 숙소 | `Desk (1)` 서랍 | Move | 서랍 열기 | 서랍 닫기 | | - |
| 숙소 | `Desk` 서랍 | Move | 서랍 열기 | 서랍 닫기 | | `yearbook` |
| 숙소 | `Bedside` 서랍 둘 | Move | 서랍 열기 | 서랍 닫기 | | 한쪽 `insulin` |
| (대기실) | `Rack 2/carton (3)`·`carton (5)` | Move | 상자 꺼내기 | 닫기 | ● 예: `상자 넣기` | `carton (5)` → `loan_contract` |
| (대기실) | `Rack 1/Single-Transflex (1)` | Move | 수납함 꺼내기 | 닫기 | ● 예: `수납함 넣기` | - |

- 표의 행은 문이 둘인 가구를 한 행으로 묶었다(가구 수는 7-1 기준). 중첩 인스턴스 안 오브젝트의 이름은 덮어쓰기가 없어 `…` 로 줄였다
- **그대로 한 번(None) 10개 — main**: 짐 보관소 `Shelf_N`(선반 밑을 본다 → `victim_sp`)·`Bench_E`(벤치 밑을 본다 → `name_card`), 프레스룸 핸드백 둘(가방 열기, 하나 → `stocking`)·서류 더미 둘(서류 더미 뒤지기, 서쪽 → `endorphin`)·`SM_Trashcan (1)`(쓰레기통 뒤지기), 숙소 침대 둘(침대 밑을 본다, 하나 → `park_diary`)·`Bookcse_2`(책장 뒤지기 → `park_sp`). 대기실(참고)은 쓰레기통·책상 밑 넷·핸드백(→ `alimony`, 책상 둘 → `makeup_bag`·`training`)
- **어색한 자동 문구 — main 5개**: 짐 보관소 캐리어 둘·상자, 프레스룸 액자·서랍장. 대기실이 들어오면 3개가 더해진다
- 프레스룸 `가방 열기` 는 `None` 이라 닫히지 않는다 — 문구에 "열기" 가 있어도 그대로 한 번이다

## 8. 통합에 넘길 것 (지시서 `Integration_2026-10-16_SoundLeakReset.md` 9장과 함께)

- 머지 순서는 **#517 → #544** 다. #517 머지 뒤 #544 diff 가 세 파일인지 확인한다(1장)
- `closePromptText`: 7-2 의 ● 5개(+대기실 3). 문구는 사용자 확인 ⚠
- `closeClip`: 닫히게 되는 가구 24개(+대기실 3)
- 2층에서 반드시 볼 것: **O1** — 회전 가구(▲)를 연 그 자리에서 닫기 안내가 뜨는지. 뜨지 않으면 브레인 판단(O1 선택지)을 기다린다. 서랍(Move)도 연 자리에서 닫히는지 한 번씩 본다

## 문서 영향

없음 — S3 는 사실을 바꾸지 않는다. S2 보고서의 문서 영향 목록에 동의한다. O1 을 브레인이 (b)·(c) 로 정하면 그때 `Specs/Field_Interaction.md` 5장(트리거 위치 규칙)이 바뀐다.
