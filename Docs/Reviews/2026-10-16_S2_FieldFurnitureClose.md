# S2 구현 보고: 현장 가구 다시 닫기 — 연 문·서랍을 E 로 다시 닫는다 (UNITY-265)

- 작성: `[S2]` 세션, 2026-10-16
- 입력: `Docs/Specs/Field_Furniture_Close.md` (origin/main `585ef0c`, PR #538)
- 브랜치: `feat/field-furniture-close`. **기준 커밋은 main 이 아니라 `origin/feat/unity-261-sound` `4912fd1`**(사운드 PR #517, VERIFIED·머지 전 — `FieldInteractable.openClip` 이 거기서 생겼다). **#517 뒤에 머지한다.** PR 은 `--base main` 이라 #517 이 머지되기 전에는 GitHub diff 에 #517 의 변경이 함께 보인다 — 이 작업의 범위는 `git diff --stat origin/feat/unity-261-sound` 로 본다(3-3)
- 바꾼 파일
  - `Assets/Jeong/Scripts/FieldInteractable.cs` — 칸 셋(`closable`·`closePromptText`·`closeClip`), 닫기 동작
  - `Assets/Jeong/Scripts/EvidencePickup.cs` — 읽기 전용 속성 하나(`IsRequesting`, +3 줄)
  - 이 보고서
- 바꾸지 않은 것: 씬·프리팹·`.meta`, 팀원 폴더(`DoorController` 등), `Server/`, `RoomDoor`·`ZoneDoor`, `EvidencePickup` 의 동작, `EvidenceToast`
- ⚠ 셋(줍기 요청 중 닫지 않기·자동 문구·닫는 소리)은 명세 제안대로 넣었고 툴팁에 ⚠ 표시를 남겼다. 소리 음원은 통합 몫

## 1. 명세 → 코드 위치 (`FieldInteractable.cs` 줄은 이 브랜치 head 기준)

| 명세 2장 | 코드 |
|---|---|
| 대상 — `Move`·`Rotate` 만, `None` 은 한 번 | `CanClose => closable && motion != FieldMotion.None` (`:207`). 아래 모든 분기가 이 하나를 본다 |
| 켜는 법 — `closable` 기본 true, 값 넣기 없이 | `[SerializeField] private bool closable = true;` (`:156`, `[Header("동작")]` 의 `openOnce` 아래). 지금 씬·프리팹에는 이 칸이 저장돼 있지 않으므로 불러올 때 필드 초기값 true 가 쓰인다 → 다섯 방의 움직이는 가구가 값 넣기 없이 닫힌다 |
| 동작 — 연 뒤 E → 닫힘 → E → 열림, `openOnce` 를 보지 않음 | `Update` 의 문턱 `if (opened && openOnce && !CanClose) return;` (`:311`). `Operate` 첫머리 `if (CanClose && opened) { Close(); return; }` (`:331~336`) — 닫혀 있으면 아래 기존 여는 코드가 그대로 돈다 |
| 원래 자리 — `Awake` 에서 `movingPart`(비면 자기)의 로컬 위치·회전 | `Awake` `:242~246` → `closedLocalPosition`·`closedLocalRotation`. 지금 목표는 `CurrentTargetPosition`·`CurrentTargetRotation` (`:477~478`) — 열림이면 `targetLocal*`, 닫힘이면 기억한 자리 |
| 드러낸 증거 — 닫으면 모두 끄기, 열면 모두 켜기 | `Close` (`:371~396`) 가 `revealTargets` 중 켜진 것(`activeSelf`)을 끈다. 열기는 기존 `Operate` 그대로 모두 `SetActive(true)`. 주운 증거는 `EvidencePickup.OnEnable → ApplyAcquiredState` 가 스스로 끈다 — **시험 3·4 로 확인(다시 나타나지 않음, 에러 로그 없음)** |
| 줍기 요청 중이면 닫지 않음 ⚠1 | `Close` 첫 줄 `if (IsRevealedPickupRequesting()) return;` (`:374`) → `IsRevealedPickupRequesting` (`:399~413`, `revealTargets` 와 그 자식의 `EvidencePickup` 중 하나라도 `IsRequesting`). `EvidencePickup.IsRequesting => requesting;` (`EvidencePickup.cs:53`) |
| 문구 — `closePromptText`, 비면 자동 ⚠2 | 칸 `:129`. `ResolveClosePromptText` (`:546~557`) — 채워져 있으면 그대로, 비면 `promptText.TrimEnd()` 가 `열기` 로 끝날 때 그 부분만 `닫기` 로, 아니면 `닫기`. `CurrentPromptText` (`:197~204`) — 닫을 수 있는 가구는 열린 동안 닫기 문구, 닫힌 동안 `promptText` |
| 소리 — `closeClip`, 닫기 시작할 때 `Sfx.Play` | 칸 `:166`. `Close` 의 `Sfx.Play(closeClip);` (`:390`) — null 이면 `Sfx.Play` 가 바로 돌아간다. 여는 소리(`openClip`·`sfx`)는 기존 `Operate` 그대로, 닫을 때는 내지 않는다 |
| 보간 중 다시 E — 지금 자세에서 새 목표로 | `MotionRoutine` 은 원래도 출발점을 지금 자세로 잡는다(`:444~445`). 목표만 `CurrentTarget*` 로 바꿨다(`:446~447`). `StartMotion` 이 돌던 코루틴을 멈추고 새로 시작한다(기존) |
| 꺼질 때 — 지금 목표로 맞춤 | `OnDisable` `:272~281` — `bool wasMoving = motionRoutine != null;` 을 먼저 보고 `if (opened \|\| wasMoving) ApplyMotionTarget();`. 열림이면 연 자리, 닫는 중이면 닫힌 자리, 한 번도 열지 않았으면 손대지 않는다 |
| 윤곽선 — `opened && openOnce && !닫을 수 있음` 일 때만 끔 | `UpdateHighlight` `:495` |
| 로그 | `[FieldInteractable] {name} 닫힘, 숨긴 것 {hidden}개` (`:395`) |

## 2. 폴백 — `closable` 끔·`None` 은 지금 동작 그대로

**코드 경로.** `CanClose` 가 false 이면 바뀐 곳마다 옛 식과 같아진다.

| 곳 | 바뀐 식 | `CanClose == false` 일 때 |
|---|---|---|
| `Update` 문턱 `:311` | `opened && openOnce && !CanClose` | `opened && openOnce` — 옛 식 |
| `Operate` 첫머리 `:332` | `if (CanClose && opened) Close()` | 들어가지 않는다 → 옛 여는 코드 |
| `CurrentPromptText` `:201` | `if (CanClose) …` | 다음 줄 `(opened && openOnce) ? promptAfterOpen : promptText` — 옛 식 |
| `CurrentTarget*` `:477~478` | `opened ? targetLocal* : closedLocal*` | 움직임은 `Operate`(= `opened = true`) 뒤에만 시작하므로 늘 `targetLocal*` — 옛 목표 |
| `OnDisable` `:281` | `opened \|\| wasMoving` | 움직이는 중이면 이미 `opened` → `opened` 하나와 같다 |
| `UpdateHighlight` `:495` | `opened && openOnce && !CanClose` | 옛 식 |

`motion == None` 은 `CanClose` 가 늘 false 이고, 원래도 `StartMotion`·`ApplyMotionTarget` 이 첫 줄에서 돌아간다.

**동작 비교(3-2 의 `Legacy_Snapshot`).** 닫을 수 없는 가구 시나리오 9가지(Move·Rotate 를 `closable` 끔으로, `openOnce` 켬/끔, 두 번 조작, 보간 중 꺼짐, 열지 않고 꺼짐, `None` 둘, 주운 증거를 다시 드러냄)를 **기준 커밋 `4912fd1` 의 `FieldInteractable.cs`** 와 **이 브랜치의 것**으로 각각 돌려 자세·`opened`·문구·드러낸 것의 켜짐을 텍스트로 남기고 비교했다 — 결과는 3-2.

## 3. 검증

### 3-1. 배치모드 컴파일

- 워크트리(Library 없음, C: 여유 54 GB 확인 뒤), Unity 2022.3.62f3 `-batchmode -quit -nographics`
- 결과: **`error CS` 0**, `*** Tundra build success (22.27 seconds), 651 items updated, 652 evaluated`(`Assembly-CSharp.dll`·`Assembly-CSharp-Editor.dll` 포함), `Exiting batchmode successfully now!` · 종료 코드 0. 바뀐 두 파일에 대한 `warning CS` 도 없다

### 3-2. 스크래치 PlayMode 시험 (저장소 밖)

세션 임시 폴더에 빈 Unity 프로젝트를 만들고 `FieldInteractable.cs`·`EvidencePickup.cs`·`Sfx.cs` 를 **바이트 그대로** 복사, 나머지(`FieldAim`·`FieldPrompt`·`EvidenceState`·`PlayerController`·`AudioManager`·`IFieldAimTarget`)는 쓰는 멤버만 가진 대역으로 두었다. `FieldAim.Instance`·`FieldPrompt.Instance` 는 null(트리거 폴백 경로). `-runTests -testPlatform PlayMode`, `Application.runInBackground = true`. E 키는 배치모드에서 흉내낼 수 없으므로 `Update` 가 E 를 받았을 때 부르는 `Operate` 를 리플렉션으로 불렀다(`Update` 의 문턱은 2장 코드 경로로 대신). 줍기는 대역 `EvidenceState` 가 획득을 기록하고 `OnChanged` 를 내는 것으로 — `EvidencePickup` 의 실제 `HandleStateChanged → ApplyAcquiredState → SetActive(false)` 경로를 탄다. 시험은 에러·예외 로그가 하나라도 나면 실패한다(Test Framework 기본).

결과: **13 / 13 통과**(7.6초). 첫 실행에서 넷이 "보간이 끝나지 않았다" 로 실패했는데, 시험 도우미가 "2000 프레임" 까지 기다렸고 배치모드 프레임이 너무 빨라 0.6초 보간보다 먼저 끝난 탓이었다 — 실제 시간 5초 기다림으로 고친 뒤 모두 통과(제품 코드는 그대로).

| # | 시험 | 본 것 | 결과 |
|---|---|---|---|
| 1 | `Move_OpenCloseReopen` | 열기 → 닫기 → 다시 열기 → 다시 닫기 자세(연 자리 `(0,0.5,0.4)`·Awake 자리), 닫힌 동안 증거 꺼짐·열면 켜짐, 문구 `서랍 열기` ↔ `서랍 닫기`, 로그 `Drawer 닫힘, 숨긴 것 1개` | 통과 |
| 2 | `Rotate_ClosesToAwakeRotation` | 시작 회전이 0 이 아닐 때(Y 10°) 닫으면 10° 로(연 회전 100°) — 0 이 아니라 Awake 때 회전, 문구 `옷장 문 닫기` | 통과 |
| 3 | `AcquiredEvidence_StaysHidden_DirectTarget` | 증거가 `revealTarget` 자신: 연 뒤 주움(→ 꺼짐) → 닫기(`숨긴 것 0개`) → 다시 열기 → **같은 프레임·다음 프레임·보간 뒤 모두 꺼진 채**, 에러 로그 없음 | 통과 |
| 4 | `AcquiredEvidence_StaysHidden_ContainerTarget` | 묶음 오브젝트(자식 증거 둘) — 하나만 주운 뒤 닫고 다시 열면 묶음은 켜지고 **주운 자식만 안 나타남**, 안 주운 자식은 다시 보임. 자식 증거가 요청 중이면 닫지 않음 | 통과 |
| 5 | `PressDuringMotion_ReversesFromCurrentPose` | 여는 중(0.25/0.6초) E → 그 자리에서 닫는 쪽으로(돌아서는 프레임 이동 < 0.03 m), 닫는 중 E → 다시 여는 쪽으로, 끝은 연 자리·닫힌 자리 | 통과 |
| 6 | `DisableDuringClose_SnapsToClosed` | 닫는 중 부모를 끄면 즉시 **닫힌 자리**, 다시 켜도 그대로·문구 `서랍 열기` | 통과 |
| 7 | `DisableDuringOpen_SnapsToOpen` | 여는 중 끄면 즉시 연 자리(지금 동작), 켠 뒤 닫힘 | 통과 |
| 8 | `DisableNeverOpened_Untouched` | 한 번도 열지 않은 가구는 꺼져도 자세를 건드리지 않음 | 통과 |
| 9 | `RequestingPickup_BlocksClose` | 드러낸 증거가 요청 중(`requesting = true`)이면 E 무시 — 열린 채·증거 켜진 채·움직임 없음, 요청이 끝나면 닫힘 | 통과 |
| 10 | `ClosePrompt_Auto` | `서랍 열기`→`서랍 닫기`, `옷장 문 열기`→`옷장 문 닫기`, `서랍 열기 `(끝 공백)→`서랍 닫기`, `열기`→`닫기`, `액자 뒤를 본다`→`닫기`, `캐리어를 연다`→`닫기`, `closePromptText` `액자 되돌리기` 는 그대로, `promptAfterOpen` 이 있어도 닫기 문구 | 통과 |
| 11 | `Sounds_CloseClipOnly` | `AudioManager` 대역으로: 열기 `openClip` → 닫기 `closeClip` → 다시 열기 `openClip`. `closeClip` 이 비면 닫을 때 소리 없음 — 옛 `sfx` 도 닫을 때는 안 냄(`One shot audio` 개수) | 통과 |
| 12 | `NotClosable_And_None_KeepOldBehavior` | `closable` 끔 Move: 두 번 눌러도 연 자리·증거 그대로, `openOnce` 면 `promptAfterOpen`. `None`(`closable` 기본 켬): 두 번 눌러도 닫지 않음 | 통과 |
| 13 | `Legacy_Snapshot` | 2장의 기준판·새판 비교용 시나리오 9가지 13줄 기록 | 통과 |

**기준판 비교**: 같은 프로젝트에서 `FieldInteractable.cs` 만 기준 커밋 `4912fd1` 판으로 바꿔 13 번을 다시 돌렸다(`-testFilter Legacy_Snapshot`, 통과). 두 기록이 **`diff` 로 완전히 같다**(13줄 — 자세·`opened`·보간 여부·문구·드러낸 것의 켜짐). 기준판에는 `closable` 칸이 없으므로 시험이 리플렉션으로 넣으려다 건너뛴다 — 새판은 `closable = false`, 기준판은 원래 동작이 같은 조건에서 비교된다.

### 3-3. 범위

`git diff --stat origin/feat/unity-261-sound`(이 PR 이 #517 위에 더하는 것)는 세 파일뿐이다 — `Assets/Jeong/Scripts/FieldInteractable.cs`, `Assets/Jeong/Scripts/EvidencePickup.cs`(+3), 이 보고서. 줄 수는 PR 본문에 적는다. 씬·프리팹·`.meta`·팀원 폴더·`Server/` 변경 없음. 스크래치 프로젝트는 세션 임시 폴더에만 있고 워크트리 `Assets/` 에 임시 파일을 두지 않았다

## 4. 판단한 것

### 4-1. 다시 열 때 주운 증거 — `FieldInteractable` 에서 따로 거르지 않았다

명세대로 열 때는 `revealTargets` 를 모두 켜고, 주운 증거는 `EvidencePickup.OnEnable → ApplyAcquiredState` 에 맡겼다. 같은 오브젝트의 `OnEnable` 안에서 `SetActive(false)` 를 부르는 경로라 실제로 꺼지는지·에러가 나지 않는지가 걱정이었는데, 시험 3(증거가 `revealTarget` 자신)·시험 4(묶음 오브젝트의 자식)에서 **같은 프레임에 꺼지고 에러 로그도 없다**. 그래서 `FieldInteractable` 에 증거를 거르는 코드를 더하지 않았다. 이 경로는 원래도 있었다(이미 주운 증거가 든 가구를 처음 여는 경우 — 시나리오 H1 이 기준 커밋에서도 같다).

### 4-2. 닫을 때 끄는 것·세는 것

`revealTargets` 중 켜져 있는 것(`activeSelf`)만 끄고 센다. 주워서 이미 꺼진 증거는 세지 않으므로 로그 `숨긴 것 n개` 가 "지금 실제로 숨긴 것" 이 된다 — 통합 2층에서 증거 둘인 서랍을 하나 주운 뒤 닫으면 `숨긴 것 1개`. 여는 쪽 로그(`드러낸 것 n개`)는 지금처럼 비지 않은 칸 수다.

### 4-3. 줍기 요청 중 판정 ⚠1

`revealTargets` 마다 자식까지 `GetComponentsInChildren<EvidencePickup>(true)` 로 찾는다 — 묶음 오브젝트를 켜는 배치도 있을 수 있어서다. E 를 눌러 닫으려 할 때만 부르므로 매 프레임 비용은 없다. 막히면 아무 것도 하지 않는다(소리·로그 없음) — 서버 응답이 오면(보통 1초 안) 다시 누르면 닫힌다. 점 에임 경로에서는 열린 서랍 안의 안 주운 증거가 점에 맞으면 그 증거가 포커스라 가구가 E 를 받지 않으므로, 이 막음은 주로 "증거를 주우려 E 를 누르고 바로 점을 서랍으로 옮겨 다시 E" 같은 경우에 걸린다.

### 4-4. 닫기 문구는 미리 만든다 ⚠2

`FieldAim` 이 매 프레임 `AimEligible`·`AimPromptText` 를 읽으므로(`FieldAim.cs` `PickTarget`·`SetFocus`) 문자열을 그때마다 만들지 않게 `Awake` 에서 만들어 둔다. Play 중 인스펙터에서 문구를 바꿔도 보이게 `OnValidate`(에디터 전용)에서도 다시 만든다 — 통합이 그 자리에서 문구를 고쳐 볼 수 있다. 끝 공백은 무시한다(`"서랍 열기 "` → `"서랍 닫기"`). `열기` 가 가운데 있는 문구(`"서랍을 열기 전에"` 같은)는 끝이 아니므로 `닫기` 가 된다.

### 4-5. 닫을 수 있는 가구는 `promptAfterOpen` 을 쓰지 않는다

명세 "열린 동안은 이 문구(닫기)". main 의 씬·프리팹을 텍스트로 찾아보니 `promptAfterOpen` 을 채운 가구도, `openOnce` 를 끈 가구도 없다(직렬화 값·프리팹 덮어쓰기 `propertyPath` 둘 다 0건) — 이 변경으로 사라지는 "열린 뒤 안내" 는 없다.

### 4-6. 보간 중 다시 E — 걸리는 시간

돌아설 때도 `duration` 전체를 쓴다(남은 거리에 비례해 줄이지 않는다). 반쯤 연 서랍을 닫으면 짧은 거리를 같은 시간에 가므로 조금 느리게 보인다 — 명세의 "튀지 않게" 를 지키는 가장 작은 변경이라 이렇게 두었다. 시험 5 에서 돌아서는 프레임의 이동이 0.03 m 미만이다.

### 4-7. `closable` 기본 true 와 직렬화

이 칸은 기존 데이터에 없으므로 불러올 때 초기값 true 가 쓰이고, 인스펙터에 체크된 채 보인다. 프리팹·씬을 다시 저장하면 그때 `closable: 1` 이 기록된다(값은 같다). 끄고 싶은 가구만 체크를 해제하면 된다.

### 4-8. 점 에임이 없는 씬(폴백)에서 같은 E 가 증거와 가구에 함께 가는 경우

`FieldAim` 이 없으면 트리거만으로 E 를 받으므로, 열린 서랍 트리거와 그 안 증거 트리거에 함께 서서 E 를 누르면 두 `Update` 가 같은 프레임에 E 를 본다. 증거 쪽이 먼저 돌면 요청 중이라 닫히지 않고(4-3), 가구 쪽이 먼저 돌면 서랍이 닫히고 증거가 숨는다(주워지지 않음). 예전에는 `openOnce` 가구가 연 뒤 E 를 무시해서 생기지 않던 일이다. 지금 현장·연습 씬은 모두 `Field.prefab` 의 `FieldAim` 으로 동작하므로(S3 250 F1) 실제로는 점 에임 경로다 — 폴백 전용의 알려진 한계로 남긴다.

## 5. 통합 메모 (`Integration/Integration_2026-10-16_SoundLeakReset.md` 9장과 함께)

- **머지 순서**: #517 → 이 PR. #517 머지 뒤 이 PR 의 diff 가 `FieldInteractable.cs`·`EvidencePickup.cs`·이 보고서뿐인지 본다(`Assets/Jeong` 만 — 사용자 채팅 승인 뒤 Claude 머지)
- **값 넣기**: `closable` 은 넣을 것 없음(기본 켜짐, 4-7). `closeClip` 은 `openClip` 과 같은 가구에(제안 ⚠ `끼익 소리_383815` 또는 `문 소리_369622`). 자동 문구가 어색한 가구만 `closePromptText`(예: 액자 `액자 되돌리기`, `promptText` 가 `열기` 로 끝나지 않는 가구는 모두 그냥 `닫기` 가 된다 — 4-4)
- **2층에서 볼 것**
  - 방마다 움직이는 가구 하나 이상: 열기 → 닫기(원래 자리로, 문구 `○○ 닫기`) → 다시 열기
  - 숨김 증거 가구: 닫으면 증거가 안 보이고 점이 잡지 않음, 다시 열면 보임, **주운 뒤 다시 열어도 없음**(콘솔 `닫힘, 숨긴 것 n개` 의 n 이 주운 만큼 줄어든다 — 4-2)
  - 열린 서랍 안에 안 주운 증거가 있으면 점이 증거를 먼저 잡는다 — 닫으려면 점을 증거 밖 가구로(4-3)
  - `None`(침대 밑·서류 더미 등)은 지금처럼 한 번
- 콘솔: 닫을 때마다 `[FieldInteractable] <이름> 닫힘, 숨긴 것 n개` 한 줄

## 문서 영향

- `Docs/Specs/Field_Interaction.md` 5장 인스펙터 표: `closable`(기본 true — 움직이는 가구를 E 로 다시 닫는다, `None` 은 무시), `closePromptText`(비면 자동 문구), `closeClip`(닫기 시작할 때 한 번, 비면 없음), `openClip`(#517). `openOnce` 행에 "닫을 수 있는 가구는 보지 않는다". 동작 4번에 닫기(원래 자리·`revealTargets` 끄기·요청 중 무시), 5번 `OnDisable` 은 "지금 목표(열림/닫힘)로", 6번 로그에 `닫힘, 숨긴 것 N개`
- `Docs/202_interrogation.md` 1장 스크립트 표 `FieldInteractable` 행: 닫기 동작 한 줄(움직이는 가구는 E 로 다시 닫힘·닫으면 숨김 증거도 다시 숨김) + 인스펙터 칸 목록에 `closable`·`closePromptText`·`closeClip`(그리고 #517 의 `openClip`). `EvidencePickup` 행 API 에 `IsRequesting`
- `Docs/Specs/Sound_Hookup.md` 8-1: "`FieldInteractable.closeClip` 은 없다" → UNITY-265 로 생겼다(닫기 시작할 때 `Sfx.Play`). 4장 표 `FieldInteractable` 행의 `openClip`·`closeClip` 은 이제 둘 다 있다
- `Docs/Integration/Integration_2026-10-16_SoundLeakReset.md` 82줄 "`closeClip` 은 없다" 는 9장이 덮는다(시점 기록이라 고치지 않음 — 참고만)
- `Docs/201_common.md` 8장 핵심 클래스 인덱스: `FieldInteractable` 행이 없다 — 이번 변경으로 달라진 사실은 없음
- `Docs/204_rooms_notebook.md`: `FieldInteractable` 언급 없음 — 없음
