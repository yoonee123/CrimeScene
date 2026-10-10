# S3 검증 보고: 플레이어 낙하 방어 (UNITY-245)

- 작성: `[S3]` 세션, 2026-10-10
- 대상: PR #375, 브랜치 `fix/unity-245-player-fall-guard`, **검증 커밋 `5b12045`**(`5b12045de008fb9be357b18a48fc865a21fcdefd`, 원격 head 와 일치 확인)
- 입력: `Docs/Specs/Player_Fall_Guard.md`(origin/main `e61b223`), S2 보고 `Docs/Reviews/2026-10-08_S2_PlayerFallGuard.md`
- 브레인 채택 S2 판단 4건(접지 기억 위치·되돌림 위치·`<` 판정·`OnEnable` 은 기억만 지움)을 전제로 본다

## 판정: **통과**

결함 없음. 아래 "참고" 2건은 통합 확인 때 볼 것이며 재작업 대상이 아니다.

## 1. 범위

`git diff --stat origin/main...5b12045`

```
 Assets/Jeong/Scripts/PlayerController.cs      | 34 ++++++++++++
 Docs/Reviews/2026-10-08_S2_PlayerFallGuard.md | 80 +++++++++++++++++++++++++++
 2 files changed, 114 insertions(+)
```

명세 범위(코드 한 파일 + S2 보고서)와 같다. 삭제 줄 0 — 기존 줄은 그대로다. 씬·프리팹·다른 스크립트·팀원 폴더·`Server/` 변경 없음.

## 2. 컴파일

- 워크트리를 `5b12045` 로 detach 한 뒤 `Unity.exe(2022.3.62f3) -batchmode -quit -nographics -projectPath <워크트리> -logFile <로그>`, `Wait-Process` 로 종료까지 기다림
- 종료 코드 0, **`error CS` 0건**, `Exiting batchmode successfully now!`. `Assembly-CSharp.dll` Csc 실행·`PlayerController.cs` 임포트 확인, `PlayerController.cs` 경고 0
- 에디터가 바꾼 `.vscode/settings.json`·`ProjectSettings/ShaderGraphSettings.asset` 은 `git restore` 로 되돌림

## 3. 명세 2장 대조 (줄 번호는 `5b12045` 의 `PlayerController.cs`)

| 명세 2장 | 코드 | 판정 |
|---|---|---|
| 떨어지는 중 `-maxFallSpeed` 아래로 안 내려감 | `:137~138` 중력 누적 직후 하한 | 맞음 |
| 막힌 프레임에서 `verticalVelocity` −0.5 | `:78` `IsBlocked` 블록 안, return 앞 | 맞음. 막힌 동안 `HandleMovement` 가 안 불리므로 풀린 첫 프레임은 −0.5 에서 시작 |
| 서 있는 프레임에 접지 위치 기억 | `:125~133` `cc.isGrounded` 분기 + `cc.enabled` | 맞음. `HandleMovement` 는 `:75` 의 return 뒤라 막히지 않은 프레임에만 불린다(판단 ①) |
| `fallResetDepth` 아래면 되돌림 — CC 끄고 대입 → 켬, −0.5, 경고 한 줄 | `:63~72` | 맞음. 로그 문구 명세와 같음 |
| 막혀 있어도 되돌림 | `:63` 판정이 `:75` return 앞 | 맞음(판단 ②) |
| CC 꺼짐이면 기억·되돌림 둘 다 안 함 | 되돌림 `:63` `cc.enabled` / 기억 `:129` `cc.enabled` | 맞음 |
| `OnEnable` 에서 기억 지움, 기억 없으면 안 되돌림 | `:54~58` / `:63` `hasGroundedPosition` | 맞음(판단 ④) |
| 인스펙터 필드 2개, `[Header("중력 설정")]` 아래, `public`, `[Tooltip]` 에 ⚠ | `:15~18` | 맞음. 기본값 20·10(⚠1·⚠2 제안값 그대로) |
| 접지 위치 `private Vector3` + `private bool hasGroundedPosition` | `:22~23` | 맞음 |
| 판정 순서: CC 꺼짐 → 무동작 / 기억 있음 && `y < 기억.y − fallResetDepth` → 되돌림 | `:63~64` 단락 평가 순서 `cc != null && cc.enabled && hasGroundedPosition && y < …` | 맞음(판단 ③) |

## 4. 지정 확인 항목

| 항목 | 결과 |
|---|---|
| CC 꺼짐 프레임에서 기억·되돌림 없음 | `:63`·`:129` 둘 다 `cc.enabled` 조건. 착석 중에는 `UIFocus` 로 `IsBlocked` 라 `HandleMovement` 자체도 안 불린다 |
| 되돌림 때 CC 끄고 위치 대입 후 켬, `verticalVelocity` −0.5 | `:67~70`. CC 를 끈 상태에서 `transform.position` 대입이 CharacterController 에서 쓰는 표준 꼴 |
| 낙하 속도 하한 `-maxFallSpeed` | `:138` |
| 막힌 프레임 `verticalVelocity` 초기화 | `:78` |
| `OnEnable` 이 `Start` 보다 먼저 불릴 때(`cc` null) | `OnEnable` 은 `hasGroundedPosition` 만 쓰고 `cc` 를 만지지 않는다 — 안전 |
| `cc` null 경로 | `:63` `cc != null` 이 맨 앞. `:129` 는 기존 `cc.isGrounded`(`:125`) 안이라 기존 전제와 같다 — 새 null 참조 없음 |
| 착석(`Inter_Manager`) | `MoveToSeatRoutine`(`Inter_Manager.cs:362`) 이 먼저 `DisablePlayerCollision` 으로 CC 를 끄고 `:382~416` 에서 위치를 직접 옮긴다 → 그동안 `:63` 판정이 걸리지 않는다. 기립 끝 `:721` 에서 `approachPoint.position` 에 놓은 뒤 `:748` `RestorePlayerCollision` 으로 켠다. 기억은 착석 전 서 있던 같은 바닥 위치라 켠 직후 10 이상 차이가 날 구조가 아니다. 연출이 끊긴 경로(`:159`, 비활성화)는 의자 위치에서 켜므로 기억보다 높다 — 되돌림 대상 아님 |
| 구역 전환(`GameFlowManager`) | `:202`·`:237` `entry.player.SetActive(true/false)` → `OnEnable` 이 기억을 지운다. 전환은 플레이어 위치를 옮기지 않으므로 기억이 남아도 오작동하지 않는다. 같은 플레이어를 두 구역이 쓰는 경우(`IsUsedBy(keep)`)는 끄지 않지만 위치도 그대로라 문제 없음 |
| 그 밖에 CC·스크립트를 끄는 경로(읽기만) | `Assets/Sleepyeon/SourceCode/HelperDialogueTrigger.cs:176~220` 은 `PlayerController` 와 CC 를 함께 끄고 켠다 → 켤 때 `OnEnable` 로 기억 초기화, CC 꺼진 동안 무동작. `Assets/Yeonju/OpeningSequence.cs:52·156` 은 스크립트만 껐다 켜며 위치를 옮기지 않는다 → 영향 없음 |
| 기존 공개 API·필드 | 공개 메서드(`SetCursorLock`·`SetVerticalRotation`·`SetCameraHeight`·`GetVerticalRotation`·`GetCameraHeight`)·`IsBlocked`·`isUIActive`·기존 필드 이름·값 불변. 추가는 `public` 필드 2개뿐 |

## 5. 참고 (결함 아님, 통합 확인 때)

1. **되돌릴 위치의 바닥 자체가 사라진 경우** — 마지막 접지 위치의 바닥이 없으면 되돌린 뒤 다시 떨어져 약 1.5초(10 m, 속도 상한 20 기준 낙하 시간)마다 되돌림·경고가 반복된다. 끝없는 낙하보다 낫고 명세 범위(원인 추적 제외) 안의 동작이다. 통합 확인 5번에서 경고가 반복되면 이 경우다
2. **`approachPoint` 높이** — 기립 끝 위치가 기억보다 10 이상 낮으면 기립 직후 되돌림이 걸린다. 씬 값이라 텍스트로 판단하지 않았다(규약 5장). 통합 확인 3번(착석 → 심문 → 기립 뒤 정상)이 이것을 덮는다

## 6. 통합에 넘길 것

- 인스펙터 연결 없음. 새 필드는 씬에 저장된 값이 없어 코드 기본값(20·10)이 쓰인다
- 명세 5장 1~5번 그대로. 위 참고 2건은 3·5번에서 함께 본다
- ⚠1 `maxFallSpeed` 20·⚠2 `fallResetDepth` 10 — 확정하지 않음(제안값 그대로)

## 문서 영향

없음(검증 보고서). S2 보고서의 `Docs/202_interrogation.md` 한 줄 추가 제안은 통합 뒤 브레인 판단.
