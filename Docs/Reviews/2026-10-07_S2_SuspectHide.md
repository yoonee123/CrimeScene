# S2 구현 보고: 대기 중인 용의자를 부를 때만 보이게 (UNITY-241)

- 작성: `[S2]` 세션, 2026-10-07
- 입력: `Docs/Specs/Suspect_Hide_While_Idle.md` (origin/main f67c6b7)
- 브랜치: `feat/unity-241-suspect-hide` (기준 origin/main `bc6fdd8`)
- 상태: **IMPLEMENTED** — 화면이 바뀌는 작업이라 S3 전에 통합 미리보기(홈 규약 4장 B)

## 1. 바꾼 것

`Assets/Jeong/Scripts/SuspectEntrance.cs` **한 파일, 추가만 48줄**(삭제·수정 줄 0). 다른 스크립트는 바꾸지 않았다.

| 위치 | 내용 |
|---|---|
| 44–46행 | 새 인스펙터 필드 `public bool hideWhileIdle = true;` (헤더 "대기 중 숨김"). 거짓이면 지금처럼 늘 보인다 |
| 80–83행 | 렌더러 캐시 `cachedRenderers`·`rendererOriginallyEnabled` (private) |
| 100–105행 | `Start` 끝: `!isArrived && !isMoving` 이면 `SetIdleHidden(true)` |
| 107–118행 | `CacheRenderers()` — `GetComponentsInChildren<Renderer>(true)` 로 자기와 자식(꺼진 자식 포함) 렌더러와 그때의 `enabled` 를 한 번만 기억 |
| 120–134행 | `SetIdleHidden(bool)` — `hideWhileIdle` 이 거짓이면 아무것도 안 함. **원래 켜져 있던 렌더러만** `enabled = !hidden`. `SetActive` 는 쓰지 않는다 |
| 163–164행 | `TriggerWalkToChair`: 거절 경로(이동 중·도착·의자 미지정) 통과 뒤, `StartCoroutine(WalkToChairRoutine())` 바로 앞에서 `SetIdleHidden(false)` |
| 421–422행 | `LeaveChairRoutine`: 시작 포즈 스냅·상태 초기화(`leaveRoutine = null`) 직후 `SetIdleHidden(true)` |

공개 API(`TriggerWalkToChair`·`TriggerLeaveChair`·`IsSeated`·`IsMoving`·`SuspectId`·`SetUpperBodyLayerWeight`)와 기존 public 필드는 그대로다. 새 공개 메서드는 더하지 않았다(4장). 콜라이더는 건드리지 않는다. `Renderer.enabled` 를 끄면 그림자도 함께 사라진다.

## 2. 명세와 다른 판단

- **렌더러 캐시를 `Start` 가 아니라 처음 쓸 때 만든다**(`CacheRenderers` 지연 호출). `Start` 보다 먼저 `TriggerWalkToChair` 가 불리는 경우(비활성으로 시작한 오브젝트 등)에도 같은 기준으로 동작하게 하려는 것이다. 첫 호출은 어차피 `Start` 의 숨김이므로 보통은 `Start` 시점의 상태가 기억된다 — 명세의 "시작 때 렌더러별 원래 상태" 와 같다.
- **"UNITY-239 의 새 필드"** 는 이 브랜치 기준(origin/main `bc6fdd8`)의 `SuspectEntrance.cs` 에 없다. 이름 변경 금지 대상이 없어 영향 없음. 239 가 같은 파일을 바꾸면 통합 때 충돌 가능성이 있다(이 PR 은 추가만이라 기계적으로 합쳐질 것으로 본다).
- `SetIdleHidden(false)` 를 `StartCoroutine` **앞**에 둔 것: 코루틴 첫 프레임에 이미 움직이므로 그 프레임부터 보이게.

## 3. 재시작 경로

`Assets/Jeong/Scripts/GameRestart.cs` 는 서버 초기화가 성공하면 `SceneManager.LoadScene`(236–245행)으로 **활성 씬을 다시 불러온다**. 용의자 상태를 제자리에서 되돌리는 코드는 없다. 씬이 새로 뜨면 `SuspectEntrance.Start` 가 다시 돌아 대기 상태(앉지도 이동하지도 않음)이므로 숨긴다. **`ResetVisibility()` 같은 추가 메서드는 필요 없어 더하지 않았다.** 실패 경로(씬을 다시 부르지 않음)는 용의자 상태를 건드리지 않으므로 그대로다.

## 4. 다른 곳의 렌더러 조작

`Assets/` 전체 `*.cs`(팀원 폴더 포함, 읽기만)에서 `Renderer…enabled`·`.enabled =`·`forceRenderingOff`·`shadowCastingMode =` 와 용의자 `SetActive` 를 찾았다.

| 파일 | 내용 | 겹침 |
|---|---|---|
| `Assets/Jeong/Editor/SuspectPortraitCapture.cs` 260–291행 | 초상화 촬영 중 **다른** 용의자의 렌더러를 끄고 `finally` 에서 다시 켬(끈 것만) | 런타임과 겹치지 않음. 단 아래 주의 |
| `Assets/Jiho/Scripts/SuspectManager.cs` 145·157·203행 | `SetActive` 는 선택 UI 슬롯·캔버스 대상. 용의자는 `TriggerWalkToChair` 호출만 | 없음 |
| `Assets/Jeong/Scripts/FieldInteractable.cs` 65행 | 현장 외곽선 렌더러의 그림자 설정 | 없음(용의자 아님) |
| `Sleepyeon/HelperDialogueTrigger.cs`·`Yeonju/OpeningSequence.cs`·`Inter_Manager.cs` 등 | 스크립트·컨트롤러·UI Image 의 `enabled` | 없음(렌더러 아님) |

겹치는 곳이 없어 명세대로 구현했다.

**주의(촬영 도구)**: `SuspectPortraitCapture` 는 메뉴 명령이라 Play Mode 중에도 실행된다. Play Mode 에서 대기 중인 용의자를 찍으면 이번 변경으로 대상 렌더러가 꺼져 있어 빈 그림이 나올 수 있다. 에디트 모드(`Start` 가 돌지 않음)에서는 영향 없다. 지금까지 촬영은 에디트 모드로 했으므로 조치하지 않았다.

## 5. 시나리오 표 (명세 2장)

| 때 | 기대 | 코드 |
|---|---|---|
| 게임 시작·심문실 진입·대기 중 | 안 보인다 | `Start` 100–105행 → `SetIdleHidden(true)`. 씬 로드 때 한 번 숨기고, 걷기 전까지 아무도 켜지 않는다 |
| 선택되어 `TriggerWalkToChair` 로 걷기 시작 | 보인다(그 순간부터) | 163–164행 `SetIdleHidden(false)`, 이어서 `WalkToChairRoutine` 시작 |
| (거절: 이미 이동 중·도착·의자 미지정) | 바꾸지 않는다 | 149–159행에서 `return` — 164행에 닿지 않음 |
| 착석·채팅 중 | 보인다 | 걷기 시작 뒤 숨기는 곳은 퇴장 끝(422행)뿐 |
| 퇴장(`TriggerLeaveChair`) — 돌아가는 동안 | 보인다 | `LeaveChairRoutine` 은 끝까지 숨기지 않음 |
| 퇴장 끝(시작 포즈 스냅 뒤) | 안 보인다 | 412–422행: 스냅 → 상태 초기화 → `SetIdleHidden(true)` |
| 입장 중 취소(걷다가 돌려보내기) | 돌아가는 동안 보이고 끝나면 안 보인다 | `TriggerLeaveChair` 가 `walkRoutine` 을 멈추고 `LeaveChairRoutine(false)` → 같은 422행 |
| "처음부터 다시" 뒤 | 안 보인다 | 씬 재로드 → `Start`(3장) |
| `hideWhileIdle = false` | 늘 보인다 | `SetIdleHidden` 첫 줄에서 반환 |

## 6. 검증

1. **배치모드 컴파일**: `Unity.exe -batchmode -quit -nographics -projectPath <워크트리> -logFile <로그>` 를 `Start-Process` 후 `Wait-Process` 로 종료까지 기다림. 종료 코드 0, `Assembly-CSharp.dll`·`Assembly-CSharp-Editor.dll` 컴파일, **`error CS` 0건**, "Exiting batchmode successfully".
2. **흐름 회귀(명세 4-3)**: `git diff origin/main -U0` 의 hunk 는 5개 모두 `-N,0 +M,K` 꼴, 즉 **추가만**이다. `isArrived`·`isMoving` 대입과 `SetSuspectArrived` 호출은 diff 에 나오지 않는다(diff 안의 유일한 등장은 `Start` 의 읽기 `if (!isArrived && !isMoving)`). 위치 대조:

   | | origin/main | 이 브랜치 |
   |---|---|---|
   | `isMoving = true` (걷기) | 197 | 242 |
   | `isArrived = true` | 208 | 253 |
   | `isMoving = false` (착석) | 260 | 305 |
   | `SetSuspectArrived(true)` | 295 | 340 |
   | `isMoving = true` (퇴장) | 312 | 357 |
   | `isArrived = false` (기립 뒤) | 328 | 373 |
   | `isMoving/isArrived = false` (퇴장 끝) | 372–373 | 417–418 |

   줄 번호 차이는 앞쪽 추가 줄 수(45)만큼의 이동이며 순서·문맥은 같다.
3. EditMode 테스트 어셈블리는 명세대로 만들지 않았다. 런타임 동작은 통합 미리보기 몫(7장).

## 7. 통합 미리보기 메모

- 씬·인스펙터 연결 **없음**. 새 필드 `hideWhileIdle` 은 기본 true 로 직렬화되므로 씬을 저장하지 않아도 동작한다(씬에 저장된 값이 없으면 기본값).
- 명세 5장 1~7을 확인. 특히 #4(입장 중 ESC)와 #5(처음부터 다시).
- 용의자 모델 아래에 원래 꺼져 있는 렌더러(예: 소품·LOD)가 있으면 그대로 꺼진 채로 남아야 한다 — 걸어 들어올 때 평소에 안 보이던 것이 보이면 알려 달라.
- 사용자 3층: 복도 멀리서 갑자기 나타나는 순간이 어색한가(⚠1, 제안값은 "그냥 켠다").

## 문서 영향

- `Docs/202_interrogation.md` — `SuspectEntrance` 설명에 "`hideWhileIdle`(기본 true): 시작 위치에서 대기하는 동안 자기·자식 `Renderer.enabled` 를 끄고, `TriggerWalkToChair` 로 걷기 시작할 때 켜며, 퇴장이 끝나 시작 포즈로 돌아오면 다시 끈다. `SetActive` 는 쓰지 않는다" 를 더한다.
- `Docs/SUMMARY.md` — 구현 상태에 "대기 중 용의자 숨김(UNITY-241)" 한 줄(브레인 판단).
