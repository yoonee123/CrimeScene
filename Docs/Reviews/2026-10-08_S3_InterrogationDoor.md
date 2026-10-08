# S3 검증 — 심문실 문 열림 (UNITY-243, PR #355)

- 작성: `[S3]` 세션, 2026-10-08
- 입력: 명세 `Docs/Specs/Interrogation_Door.md`(origin/main), S2 보고 `Docs/Reviews/2026-10-07_S2_InterrogationDoor.md`(PR 브랜치, 9장까지), 미리보기 지시서 `Docs/Integration/Integration_2026-10-07_DoorPreview.md`
- 대상: 브랜치 `feat/unity-243-interrogation-door`, head **`3ff64cf`**(3ff64cffde2ebde5853ecaf7b75c2393082095da) — 원격 head 와 일치 확인
- 시작 상태: 작업 보드 UNITY-243 `IMPLEMENTED`(S2) 확인

## 판정: **통과**

차단 결함 없음. 아래 관찰 4건은 모두 비차단(현재 흐름에서 생기지 않거나 통합·값 쪽 사안)이다.

## 1. 컴파일

- 워크트리를 `3ff64cf` 로 detach 한 뒤 Unity 2022.3.62f3 배치모드(`-batchmode -quit -nographics`), `Start-Process` + `Wait-Process` 로 **프로세스 종료까지 기다려** 확인
- 결과: **`error CS` 0**, 종료 코드 0, `Exiting batchmode successfully now!`. 새로 만든 `Library/ScriptAssemblies/Assembly-CSharp.dll`(2026-10-08 10:20)에 `animationSpeed`·`CurrentOpenness`·`LeaveWalkStarted` 가 들어 있음을 확인
- 컴파일 부산물(`.vscode/settings.json`, `ProjectSettings/ShaderGraphSettings.asset`)은 보고서 커밋에 넣지 않았다

## 2. 범위

`git diff --stat origin/main...3ff64cf`:

```
 Assets/Jeong/Scripts/InterrogationDoor.cs       | 211 ++++++++++++++++++++++++
 Assets/Jeong/Scripts/InterrogationDoor.cs.meta  |  11 ++
 Assets/Jeong/Scripts/SuspectEntrance.cs         |  11 ++
 Docs/Reviews/2026-10-07_S2_InterrogationDoor.md | 145 ++++++++++++++++
 4 files changed, 378 insertions(+)
```

- 지시된 파일뿐이다. seo 팩(`Door.controller` 포함)·씬·프리팹·서버·팀원 폴더 섞임 없음. 삭제 0줄
- `.meta` 는 신규 스크립트용 `MonoImporter` 기본값(guid `c574cf27ae9dde74a8de0681c2087a98`)

## 3. `SuspectEntrance` 변경 — 기존 동작 불변

diff 는 정적 이벤트 선언 3개(+주석) 와 `?.Invoke(this)` 호출 3줄뿐이다(추가 11·삭제 0).

| 이벤트 | 위치(3ff64cf) | 확인 |
|---|---|---|
| `WalkStarted` | `SuspectEntrance.cs:174` — `StartCoroutine(WalkToChairRoutine())` 바로 뒤 | 거절 경로(157·163줄 `return`)에서는 도달하지 않는다. `isMoving` 대입은 코루틴 첫 구간(251줄)에서 동기 실행되므로 호출 시점에 이미 참 — 순서 변화 없음 |
| `LeaveWalkStarted` | `:386` — `isWalking=true` 바로 뒤 | 착석 상태는 `WaitForStandUp` 이 끝난 뒤, 입장 중 취소(`wasSeated=false`)는 `TriggerLeaveChair` 안에서 곧바로 |
| `LeaveFinished` | `:433` — 상태 초기화·`SetIdleHidden(true)`(UNITY-241) 바로 뒤 | 바인딩 해제(436~440줄)보다 앞이지만 문은 바인딩을 보지 않으므로 무관 |

`isArrived`·`isMoving` 대입, `SetSuspectArrived` 위치, 공개 메서드·필드 이름 그대로. 구독자가 없으면 동작이 같다.

## 4. 명세 2장 동작표 — 코드 대조 (`InterrogationDoor.cs` @3ff64cf)

| 때 | 기대 | 코드 | 판정 |
|---|---|---|---|
| 평소·대기 | 닫힘 | `OnEnable`(54~65) 이 `needsClosedPose=true` → 첫 `Update`(77~84) 가 애니메이터 활성 시 `Play(Close, 0, 1f)` | 맞음 |
| 걷기 시작 | 연다 | `HandleWalkStarted`(107~112) → `Entering` 추적 + `Open()` | 맞음 |
| 안쪽으로 `passDistance` | 닫는다 | `Update` `Entering && side >= passDistance`(95~99) → `Close()` | 맞음 |
| 착석·심문 중 | 닫힌 채 | `passage=None` 이라 `Update` 가 아무것도 안 함(86줄) | 맞음 |
| 퇴장 걷기 시작 | 연다 | `HandleLeaveWalkStarted`(114~119) → `Leaving` + `Open()` | 맞음 |
| 복도 쪽 `passDistance` / 퇴장 끝 | 닫는다 | `Update` `Leaving && side <= -passDistance`(100~104), `HandleLeaveFinished`(121~129) → `Close()`(멱등) | 맞음 |
| 입장 중 취소 | 열린 채 → 나가면 닫음 / 닫혔으면 다시 연다 | `LeaveWalkStarted` 가 곧바로 와서 `Open()` 멱등(열림) 또는 실제 열기(닫힘·닫히는 중이면 그 자리부터), 추적이 `Leaving` 으로 바뀜 | 맞음 |
| 멱등 | 중복 열기·닫기 무시 | `Open()`·`Close()` 첫 줄 `isOpen` 검사(149·164) | 맞음 |
| 구역 재활성 | 닫힌 자세 | `OnDisable`(67~75) 추적 해제 → `OnEnable` `isOpen=false`·`needsClosedPose` | 맞음 |
| 소리 | 열 때·닫을 때 한 번씩 | `PlaySound` 는 `Open()`·`Close()` 가 실제로 상태를 바꿀 때만 호출. 퇴장 때 `passDistance` 로 닫힌 뒤 오는 `LeaveFinished` 의 `Close()` 는 멱등이라 소리 없음 → 한 주기 열림 1·닫힘 1 | 맞음 |

## 5. 열린 정도 계산·속도 0.55

- `CurrentOpenness`(181~190): `Open` 은 `Clamp01(nt)`, `Close`(속도 −1)는 `1 − Clamp01(nt)`, 그 밖은 호출자 기본값(열기 0·닫기 1). 미리보기 실측(Close 의 nt 가 시간과 함께 증가, 1.10 → 4.36)과 맞는 해석이다. 루프 없는 클립이라 `nt > 1` 클램프로 끝 자세 유지가 맞다
- 열기 `Play(Open, 0, 열린 정도)`, 닫기 `Play(Close, 0, 1 − 열린 정도)`, 닫힌 자세 `Play(Close, 0, 1f)` — 세 곳 모두 "자세 연속" 조건을 만족한다(닫히는 중 → 열기, 열리는 중 → 닫기 모두 그 자리에서 이어짐)
- **`animationSpeed` 0.55**: `Awake`(50)·`Open()`(157)·`Close()`(171) 에서 `doorAnimator.speed` 지정. `Animator.speed` 는 상태 속도(1 / −1)에 곱해지므로 방향은 그대로다
  - 진도 해석: `normalizedTime` 은 정규화 값이라 속도와 무관 → `CurrentOpenness` 영향 없음
  - `passDistance`: 용의자 위치(`SignedDistanceFromDoor`)만 보므로 영향 없음
  - 초 단위 가정 계산 없음
- `Door.controller` 는 diff 에 없다 — 팩 원본 불변

## 6. 이벤트 구독·누수·null 경로

- 구독은 `OnEnable`, 해제는 `OnDisable` — 파괴 때도 `OnDisable` 이 먼저 불리므로 정적 이벤트에 죽은 구독자가 남지 않는다. `+=`/`-=` 짝이 맞아 재활성 때 중복 구독 없음
- `trackedSuspect` 가 파괴되면 `Update`(88~92) 가 Unity null 비교로 추적만 멈춘다
- 애니메이터 없음: `Awake` 의 `speed` 지정은 null 검사 안, `Open()`·`Close()` 는 `HasAnimator()` 로 경고 한 번 남기고 반환, `Update` 의 닫힌 자세 맞추기도 null 검사 → 예외 경로 없음. 심문 흐름은 멈추지 않는다
- 통과 판정(`SignedDistanceFromDoor`, 134~145): 수평 성분만 써서 정규화, 수평 성분이 거의 0 이면 원래 벡터 사용 — 0 벡터 정규화 문제 없음

## 7. 관찰 (비차단)

1. **같은 프레임 열기 → 닫기** — S2 보고 3장 "알려진 한계" 와 같다(`Play` 반영 전 `GetCurrentAnimatorStateInfo` 가 옛 상태). 열기 직후 같은 프레임에 이미 `passDistance` 를 넘어야 생기므로 실제 흐름에서는 없다. 브레인 채택 사항이라 추가 조치 불요
2. **`animationSpeed` 값 검증 없음** — 인스펙터에서 0 이면 문이 멈추고, 음수면 방향이 뒤집힌다. 사용자 확정값 0.55 로 쓰는 한 문제없음. 툴팁에 하한이 적혀 있지 않으니 통합이 값을 바꿀 일이 있으면 양수로만 둘 것
3. **애니메이터가 비활성인데 열기·닫기가 오는 경우** — `CurrentOpenness` 는 기본값을 돌려주고 비활성 애니메이터에 `Play` 를 부른다(Unity 경고 가능). 문 오브젝트와 용의자는 같은 심문실 루트 아래라 구역이 꺼지면 둘 다 꺼지므로 지금 구조에서는 생기지 않는다
4. **정적 이벤트 구독자 예외 전파** — `WalkStarted` 는 `BindSuspect`(180줄)보다 먼저 불리므로, 구독자가 예외를 던지면 바인딩이 건너뛰어진다. `InterrogationDoor` 핸들러에는 예외 경로가 없어(6장) 현재는 해당 없음. 이후 다른 구독자를 붙일 때 참고

## 8. 통합 메모 확인 (S2 보고 7장)

- 붙일 위치(용의자가 드나드는 문 루트 **하나**), `doorAnimator` 자동 탐색(`GetComponentInChildren<Animator>(true)`, 비활성 자식 포함) — 코드와 일치
- **`insideDirection`**: `Door_Wooden_Black` 루트 forward 가 복도 쪽(−x)이라 방 안쪽을 보는 빈 자식이 **필수** — 판정식(`Dot(pos − pivot, inside)`, 안쪽 +)과 일치하고, 거꾸로 연결했을 때의 증상(들어오는데 안 닫힘·나갈 때 바로 닫힘) 설명도 맞다
- `AudioSource`: 3D(`Spatial Blend` 1)·`Play On Awake`·`Loop` 끔, 두 클립에 `Sounds/Door.wav` — `PlayOneShot` 사용과 일치. `audioSource` 비면 자기 오브젝트에서만 찾는다(자식 아님) — 문 **루트**에 붙이라는 메모와 맞다
- 7번(⚠2) 거리 기준이 0.55배에서 약 2.9 로 갱신됨 — 미리보기 2차에서 겹침 없음 실측(여유 약 0.5)과 모순 없음
- 메모는 통합 몫이며 정확하다

## 9. 결론

`3ff64cf` 를 **VERIFIED** 로 올린다. 통합은 이 커밋을 머지하고, 씬 연결은 S2 보고 7장대로 한다.

## 문서 영향

없음(이 보고서는 시점 기록. S2 보고의 문서 영향 — `202_interrogation.md`·`SUMMARY.md` — 은 통합 뒤 브레인 몫으로 그대로 유효).
