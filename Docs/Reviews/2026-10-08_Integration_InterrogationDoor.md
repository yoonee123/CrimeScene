# 통합 보고: 심문실 문 열림 (UNITY-243)

- 날짜: 2026-10-08 · 세션: `[통합] 심문실 문 열림 미리보기·통합 (UNITY-243)`
- 입력: `Docs/Integration/Integration_2026-10-08_InterrogationDoor.md` (미리보기는 `Integration_2026-10-07_DoorPreview.md`, 2회)
- 작업 보드: `INTEGRATION_READY` → `INTEGRATED`
- 판정: **통합 완료.** 사용자 3층(타이밍·닫히는 시점·방향·속도)은 미리보기에서 끝났다

## 1. 머지한 PR

| PR | 내용 | 머지 | 머지한 사람 |
|---|---|---|---|
| #355 `feat/unity-243-interrogation-door` | `InterrogationDoor.cs`(+.meta)·`SuspectEntrance.cs`·S2 보고서. S3 검증 해시 `3ff64cf` = 원격 head | `268cd65` | 통합(사용자 채팅 승인) |
| #367 `feat/unity-243-door-wiring` | `InterragationRoom.prefab` 문 연결 + `Door.wav`(+.meta, `add -f`) | `bc5445d` | **사용자 직접**(seo 경로 포함, 바인딩 4절) |

머지 전 S2·S3 세션 보관을 브레인에 요청 → "보관했다" 회신, S2 워크트리가 detached 로 브랜치를 놓은 것을 `git worktree list` 로 확인한 뒤 머지했다.

## 2. 연결 실제 값 (`Room_OPS/Props/Door_Wooden_Black`, 프리팹 모드 저장)

| 대상 | 값 |
|---|---|
| `InterrogationDoor` | 문 루트에 추가. `doorAnimator` 비움 → Play 에서 자식 `Door_Metal_Gray_mesh` 의 Animator 를 잡음(확인) |
| `insideDirection` | 빈 자식 `InsideDir`, 위치 0, **로컬 회전 Y 180°**(루트 forward 가 복도 쪽 −x → InsideDir forward 월드 +x). 앉은 용의자 `Dot(용의자 − 피벗, InsideDir.forward)` = +7.7 |
| `passDistance` | 2.0 |
| `animationSpeed` | 0.55 → Animator.speed 0.55 확인 |
| `AudioSource` | 문 루트. Play On Awake 끔, Loop 끔, Spatial Blend 1, **최소 5 · 최대 25**(플레이어 카메라~문 약 14.2). `audioSource` 필드에도 연결 |
| `openSound`·`closeSound` | `Assets/Assets/seo/OfficeAndPoliceStation/Sounds/Door.wav` |
| Culling Mode | `Always Animate`(그대로) |

문은 `Props` 아래 하나뿐이다. 씬 오버라이드 없음(`Main_Scene` dirty 아님).

## 3. 확인 (저장된 프리팹, Play)

키 입력 대신 메서드 직접 호출(입장 `TriggerWalkToChair`, 돌려보내기·ESC `TriggerLeaveChair`). 열린 정도는 문짝 끝 방향(0°↔90°)으로 매 프레임 측정. 실서버 `/use` 없음.

| # | 확인 | 결과 |
|---|---|---|
| 1 | 5명 각각 선택 | 열림 1.42초 → 다 열린 뒤 도착 → 안쪽 2.0 지나 닫힘(1.42초). 문짝 겹침 없음 |
| 2 | 돌려보내기 | 열림 → 복도 쪽 2.0 지나 닫힘. 닫히는 문짝과 최소 거리 0.95 |
| 3 | 입장 중 ESC | 문틀(x −55.64)에서 되돌아 나가고 닫힘 |
| 4 | 다른 구역 갔다 오기 | 열린 채 InterragationRoom 끄고 켜기 → 닫힌 자세 |
| 5 | 문 소리 | 열기 12·닫기 12 = 한 번씩 재생 호출. 에디터가 백그라운드라 귀로는 미확인 |
| 6 | 콘솔·씬 | 에러 0, 컴파일 에러 0, `Main_Scene` dirty 아님 |

스크린샷: `Temp/Shots/DoorIntegration/DoorIntegration_summary.png`(이름표 5칸). 미리보기 기록은 `Temp/Shots/DoorPreview/`·`DoorPreview2/`.

## 4. 범위 밖 관찰 (판단은 브레인)

- **플레이어가 바닥 아래로 떨어지는 것으로 보인다**: Play 를 70초 넘게 두자 `Main Camera`(Player (Interrogation)) 높이가 4.41 → −2196. 짧은 Play(약 15초)에서는 4.41 그대로였다. 이번 변경(문)과 무관해 보이며 원인은 보지 않았다
- 미리보기 중 결함 1건(속도 −1 상태 `normalizedTime` 해석 — 문이 한 프레임에 열리고 닫힘)은 S2 재작업 `bce2762` 로 고쳐졌고 S3 가 검증했다

## 문서 영향

- `Docs/202_interrogation.md` — `SuspectEntrance` 정적 이벤트 3개(`WalkStarted`·`LeaveWalkStarted`·`LeaveFinished`), 신규 `InterrogationDoor`(필드·`animationSpeed` 0.55·`passDistance` 2.0), 4장 프리팹 구조에 문 연결(`Door_Wooden_Black` 의 `InterrogationDoor`·`AudioSource`·`InsideDir`)
- `Docs/SUMMARY.md` — 구현 상태에 "심문실 문 열림(UNITY-243)"
- `Docs/Specs/Interrogation_Door.md` — ⚠1 `passDistance` 2.0 확정, 속도 0.55 확정(사용자 2026-10-08)

Jira: **UNITY-243** — 완료 전이는 브레인.

## 정리

지우기 직전 `git worktree list`(브랜치)·`list_sessions`(열린 세션)·`git status`(커밋 안 된 파일)를 다시 봤다.

| 대상 | 결과 |
|---|---|
| 워크트리 `dreamy-hopper-6b6df3`(S2, 세션 보관됨) | 제거, 빈 폴더 없음. 로컬 `claude/dreamy-hopper-6b6df3` 삭제. `feat/unity-243-interrogation-door` 는 로컬에 없었고 원격은 #355 머지 때 삭제 |
| 워크트리 `mystifying-borg-11ec4c`(S3, 세션 보관됨) | 제거, 빈 폴더 없음. 로컬 `claude/mystifying-borg-11ec4c` 삭제. S3 보고서 PR #366(`docs/s3-interrogation-door-review`)은 브레인 지시대로 건드리지 않음 |
| 워크트리 `nervous-curie-4aa5a0` | 배치모드 잡음 `.vscode/settings.json`·`ProjectSettings/ShaderGraphSettings.asset` 을 **사용자 승인 받고** 되돌린 뒤 제거. 로컬 `claude/nervous-curie-4aa5a0` 삭제 |
| 원격 `feat/unity-243-door-wiring` | 삭제(사용자가 머지 때 남겨 둠). 로컬도 삭제 |
| 원격 `fix/unity-240-inventory-columns` | 이미 없었음 |

**지우지 않은 것(다음 라운드 정리 목록)**: `objective-shtern-e92bed`(이 세션 cwd, 브랜치 `claude/lucid-jepsen-714671`·`docs/unity-243-integration-report`), `docs-interrogation-room`(브레인), `gracious-allen-502d40`·`optimistic-edison-b96d55`·`silly-euclid-454f40`(UNITY-244).

메인 트리: `main`(bc5445d), `git status` 는 `Packages/*` MCP 줄만.
