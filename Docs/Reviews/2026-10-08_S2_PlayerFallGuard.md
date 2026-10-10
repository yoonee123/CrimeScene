# S2 구현 보고: 플레이어 낙하 방어 (UNITY-245)

- 작성: `[S2]` 세션, 2026-10-10
- 입력: `Docs/Specs/Player_Fall_Guard.md` (origin/main `e61b223`)
- 브랜치: `fix/unity-245-player-fall-guard`
- 바꾼 파일: `Assets/Jeong/Scripts/PlayerController.cs`, 이 보고서
- 씬·프리팹·다른 스크립트·팀원 폴더·`Server/`: 바꾸지 않음

## 1. 바꾼 것

- `[Header("중력 설정")]` 아래 인스펙터 필드 두 개(`public`, `[Tooltip]` 에 뜻과 ⚠ 표시)
  - `maxFallSpeed` = 20 ⚠1
  - `fallResetDepth` = 10 ⚠2
- `private Vector3 lastGroundedPosition` + `private bool hasGroundedPosition`
- `OnEnable` 신규 — `hasGroundedPosition = false`
- `Update` — `IsBlocked` return **앞**에 안전망 판정, `IsBlocked` 블록 안에 `verticalVelocity = -0.5f`
- `HandleMovement` — 접지 분기에서 위치 기억(CC 켜짐일 때만), 공중 분기에서 속도 상한

## 2. 명세 2장 → 시나리오와 코드 위치

줄 번호는 이 브랜치의 `PlayerController.cs` 기준.

| # | 때 | 동작 | 코드 위치 |
|---|---|---|---|
| 1 | 떨어지는 중 | `verticalVelocity` 가 `-maxFallSpeed` 아래로 안 내려감 | `:138` (`gravity` 누적 바로 뒤 상한) |
| 2 | 조작이 막힌 프레임 | `verticalVelocity` 를 −0.5 로. 풀린 첫 프레임에 `HandleMovement` 가 −0.5 부터 시작 | `:78` (`IsBlocked` 블록, return 앞) |
| 3 | 서 있는 프레임(CC 켜짐·`isGrounded`·막히지 않음) | 지금 위치를 마지막 접지 위치로 기억 | `:129~133` — `HandleMovement` 는 막히지 않은 프레임에만 불리고(`:75` return), `cc.isGrounded` 분기 안에서 `cc.enabled` 일 때만 기억 |
| 4 | 마지막 접지 위치보다 `fallResetDepth` 이상 아래 | CC 끄고 위치 대입 → CC 켬, 속도 −0.5, 경고 로그 한 줄 | `:63~72`. 로그 문구 `[PlayerController] 낙하 감지 — 마지막 접지 위치로 되돌림: <전> → <후>` |
| 4' | 4 가 막힌 동안 일어남 | 막혀 있어도 되돌림 | `:63` 판정이 `:75` `IsBlocked` return 앞에 있다 |
| 5 | CC 가 꺼져 있을 때(착석 연출) | 기억·되돌림 둘 다 안 함 | 되돌림: `:63` `cc.enabled` 조건 / 기억: `:129` `cc.enabled` 조건(그리고 착석 중은 `IsBlocked` 라 `HandleMovement` 자체가 안 불림) |
| 6 | 컴포넌트가 켜질 때(구역 전환) | 기억을 지우고 다음 접지 프레임에서 새로 기억. 기억 없으면 되돌리지 않음 | `:54~58` `OnEnable` / `:63` `hasGroundedPosition` 조건 |
| — | `cc` 가 null | 새 코드에서 null 참조 없음 | `:63` `cc != null` 이 맨 앞. `:129` 는 기존 `cc.isGrounded`(`:125`) 안이라 기존과 같은 전제 |

**호출 경로 확인(읽기만)**
- 구역 전환: `GameFlowManager.cs:202`·`:237` 가 `entry.player.SetActive(true/false)` — 플레이어 오브젝트를 껐다 켜므로 `OnEnable` 이 불린다(시나리오 6, 통합 확인 4번)
- 착석: `Inter_Manager.cs:778` 에서 CC 를 끄고 `player.position` 을 직접 옮기며(`:382~415`, `:712~721`), 기립 뒤 `RestorePlayerCollision`(`:783~789`) 하나에서 다시 켠다. 다시 켜는 위치는 `approachPoint` 로 같은 바닥이라, 켠 직후 판정에서 되돌림이 걸릴 높이 차가 없다

## 3. 흐름 회귀 — diff 가 추가 줄뿐

`git diff --stat origin/main -- Assets/` → `PlayerController.cs | 34 ++++` (**34 추가, 0 삭제**). 추가 위치는 필드(`:15~23`)·`OnEnable`(신규)·`Update` 안(`:62~72`, `:78`)·`HandleMovement` 안(`:128~133`, `:138`) 뿐이다. 기존 줄·공개 메서드·필드 이름은 그대로다.

- 참고: 편집 도구가 `:127` 의 기존 줄 끝 공백(`-0.5f; `)을 지워 1줄 삭제로 잡혔던 것을 원래대로 되돌렸다. 줄바꿈은 원본과 같은 CRLF

## 4. 검증

### 4-1. 배치모드 컴파일

- `Unity.exe(2022.3.62f3) -batchmode -quit -nographics -projectPath <워크트리> -logFile <로그>`, `Wait-Process` 로 종료까지 기다림
- 결과: 종료 코드 0, `error CS` **0건**, `Exiting batchmode successfully`. `PlayerController.cs` 임포트·`Assembly-CSharp.dll` 재컴파일(`Csc`) 확인
- 에디터가 건드린 `.vscode/settings.json`·`ProjectSettings/ShaderGraphSettings.asset` 은 `git restore` 로 되돌렸다(커밋에 없음)

### 4-2. 하지 않은 것

- EditMode 테스트 — 명세 4장대로 `Assets/Jeong` 에 테스트 어셈블리를 새로 만들지 않았다
- Play Mode — 워크트리에 에디터가 없다. 명세 5장 통합 확인 몫

## 5. 판단한 것

| # | 내용 | 이유 |
|---|---|---|
| 1 | 위치 기억을 `HandleMovement` 의 `cc.isGrounded` 분기 안에 넣었다 | 명세 3장 "추가 줄은 `Update`/`HandleMovement` 안" 에 맞춘다. `HandleMovement` 는 막히지 않은 프레임에만 불리므로 "막히지 않음" 조건이 따로 필요 없고, `cc.enabled` 만 더 본다. 기억하는 위치는 그 프레임 `cc.Move` 직전 위치 = 직전 Move 뒤 접지가 확인된 위치 |
| 2 | 되돌림을 별도 메서드로 빼지 않고 `Update` 안에 그대로 썼다 | 명세 4장 3번 "diff 가 필드 추가·`Update`/`HandleMovement` 안의 추가 줄·`OnEnable` 뿐" 을 그대로 지킨다 |
| 3 | 판정은 `<` (기억.y − 깊이보다 **아래**) | 명세 3장 판정 순서의 식 그대로. 2장 표의 "이상 아래" 와 경계값 하나 차이로 실익 없음 |
| 4 | `OnEnable` 은 기억만 지우고 `verticalVelocity` 는 건드리지 않았다 | 명세 2장에 없는 동작이다. 켜진 첫 프레임이 공중이어도 1번 상한이 막는다 |

## 6. 통합 메모

- 씬·프리팹·인스펙터 연결: **없음**. 새 필드 두 개는 기본값(20·10)으로 씬에 직렬화된다 — 씬에 저장된 값이 없으므로 코드 기본값이 그대로 쓰인다
- 명세 5장 1~5번 확인을 그대로 하면 된다. 1번은 Play 중 `PlayerController` 의 CC 를 끄고 y −30 으로 옮긴 뒤 켜면 다음 프레임에 되돌아오고 경고 한 줄이 찍힌다
- 화면이 바뀌지 않는 작업 — 미리보기 없음

## 7. ⚠ 확인 필요 (명세 그대로, 확정하지 않음)

- ⚠1 `maxFallSpeed` 20
- ⚠2 `fallResetDepth` 10

## 문서 영향

- `Docs/202_interrogation.md` — `PlayerController` 를 기술하는 부분이 있으면 "낙하 안전망(속도 상한 `maxFallSpeed`, 마지막 접지 위치에서 `fallResetDepth` 아래면 되돌림, `OnEnable` 에서 기억 초기화)" 한 줄 추가. 통합(INTEGRATED) 뒤 브레인 판단
- 그 밖: 없음
