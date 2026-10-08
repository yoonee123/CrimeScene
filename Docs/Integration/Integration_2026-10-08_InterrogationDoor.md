# 통합 지시: 심문실 문 열림 (UNITY-243)

- 대상 브랜치: **`feat/unity-243-interrogation-door`** (PR **#355**, 검증 대상 head **`3ff64cf`**) → 머지 뒤 연결은 **`feat/unity-243-door-wiring`**(이 세션이 `origin/main` 에서 만든다)
- 작성: `[브레인]` 세션 `[브레인] 심문실 라운드 이어서`, 2026-10-08
- 명세: `Docs/Specs/Interrogation_Door.md`(5장 확인표). S2 보고서: PR 브랜치 `Docs/Reviews/2026-10-07_S2_InterrogationDoor.md`(**7장 통합 메모·9장 속도**). S3 보고서: `Docs/Reviews/2026-10-08_S3_InterrogationDoor.md`(S3 docs PR)
- 미리보기: 2회 완료(`Integration_2026-10-07_DoorPreview.md`). 사용자 3층(타이밍·닫히는 시점·방향·속도)은 **끝났다 — 다시 부탁하지 않는다**
- Jira **UNITY-243**. 작업 보드: 착수 `INTEGRATION_READY`, 머지 뒤 `INTEGRATED`
- 성격: **코드 PR 머지 + 프리팹 연결(에디터).** 메인 트리로 `cd` 해서 작업한다. 사용자가 메인 트리에서 에디터를 연다. UnityMCP 가 세션에 안 붙으면 8080/mcp 직접 호출, **인스턴스가 CrimeScene 인지 매번 확인**
- **착수 조건**: ① UNITY-243 이 **VERIFIED**(`task_guard.py status`) ② 원격 head 가 S3 가 검증한 해시와 같다 ③ 메인 트리가 비어 있다 — UNITY-244 심박수 미리보기가 쓰는 중이면 그 세션이 `main` 으로 돌아올 때까지 기다린다

## 편집 허용 파일

- `Assets/Jeong/Prefabs/InterragationRoom.prefab` — **에디터로만**. `Room_OPS/Props/Door_Wooden_Black` 에 컴포넌트·빈 자식 추가
- `Docs/Reviews/2026-10-08_Integration_InterrogationDoor.md` (보고서 — docs PR)

`.cs`·`Main_Scene`·`Server/`·팀원 폴더·seo 팩 원본(`Door.controller` 포함)은 바꾸지 않는다. 씬에 문 연결 오버라이드가 생기면 안 된다(프리팹에서만).

## 1. 순서

1. `[통합]` 선언 → 착수 조건 셋 확인 → `python "$env:USERPROFILE\.claude\hooks\task_guard.py" set UNITY-243 INTEGRATION_READY --role integration`
2. 메인 트리 `main`·깨끗(`Packages/*` MCP 줄 제외) → `git pull --ff-only origin main`
3. **코드 PR #355 머지 준비**: `git diff --stat origin/main...origin/feat/unity-243-interrogation-door` 가 `InterrogationDoor.cs`(+.meta)·`SuspectEntrance.cs`·S2 보고서뿐인지
4. **보관 요청 — 머지 전에**: 브레인에 "UNITY-243 S2·S3 세션 보관 요청" 을 보내고 회신(보관했다 / 못 했다+사유)을 받는다. 브랜치를 잡은 워크트리가 없는지 `git worktree list` 로 본다(S2 워크트리 `dreamy-hopper-6b6df3` 가 잡고 있으면 G-wt 가 막는다 — 회신을 기다린다)
5. 채팅에 검증 결과(S3 판정·해시, diff 범위)를 보고 → **사용자가 이 세션 채팅에서 직접 승인** → `gh pr merge 355 --merge --delete-branch --admin` → `git pull --ff-only origin main`
6. `git switch -c feat/unity-243-door-wiring` → 에디터 컴파일 에러 0 → 2장 연결 → 3장 확인 → 4장 git

## 2. 연결 (프리팹 모드, S2 보고서 7장)

| 대상 | 값 |
|---|---|
| `Door_Wooden_Black`(문 **루트**) | `InterrogationDoor` 추가. `doorAnimator` 비움(자식 `Door_Metal_Gray_mesh` 에서 찾는다 — Play 에서 잡혔는지 확인) |
| `insideDirection` | **반드시 연결.** 루트 forward 가 복도 쪽(−x)이다. 문 아래 빈 자식 `InsideDir` 을 만들고 **파란 화살표(Z)가 방 안쪽(의자 쪽, +x)을 보게** Y 만 돌린다(미리보기 때 월드 Y 90° 로 맞았다). 확인: Play 중 앉은 용의자 위치에서 `Dot(용의자 − 피벗, InsideDir.forward)` > 0 |
| `passDistance` | 2.0 (사용자 확정 — 바꾸지 않는다) |
| `animationSpeed` | 0.55 (사용자 확정 — 기본값 그대로) |
| `AudioSource` | 문 루트에 추가. Play On Awake 끔, Loop 끔, Spatial Blend 1, 최소·최대 거리는 방 크기(배율 2.6 의 6 m 방)에 맞춰 적는다 |
| `openSound`·`closeSound` | 둘 다 `Assets/Assets/seo/OfficeAndPoliceStation/Sounds/Door.wav`(4장 git 참고) |
| 애니메이터 Culling Mode | `Always Animate` 인지만 본다(아니면 보고) |

문이 여러 개면 용의자 문 **하나에만** 붙인다.

## 3. 확인 (명세 5장 — 미리보기와 같은 표를 **저장된 프리팹으로** 한 번 더)

키 입력 대신 메서드 직접 호출이면 그렇게 적는다. 실서버 `/use` 금지.

| # | 확인 | 기대 |
|---|---|---|
| 1 | 5명 각각 선택 | 0.55배로 열리고(약 1.43초), 다 열린 뒤 지나가며, 안쪽 2.0 지나 닫힌다. 문짝 겹침 없음 |
| 2 | 돌려보내기 | 열리고 복도 쪽 2.0 지나 닫힌다 |
| 3 | 입장 중 ESC | 돌아 나가고 닫힌다 |
| 4 | 다른 구역 갔다 오기 | 닫힌 자세 |
| 5 | 문 소리 | 열고 닫을 때 한 번씩, 문 쪽에서 들린다 |
| 6 | 콘솔·씬 | 에러 0, `Main_Scene` dirty 아님(프리팹만 바뀜) |

스크린샷 `Temp/Shots/DoorIntegration/` — 이름표를 붙여 한 장으로. 3층 사용자 부탁은 **없다**(미리보기에서 끝남). 사용자가 따로 보고 싶다고 하면 그때 띄운다.

## 4. git

- 범위: `InterragationRoom.prefab`, (새로 추적하게 됐으면) `Door.wav`+`.meta`. 그 밖의 잡음(`.vscode/`·`ProjectSettings/`·`Packages/*`)은 담지 않는다
- 커밋 `[Feat] 심문실 문 연결 — InterrogationDoor·문 소리 (UNITY-243)`, PR `--base main`, 본문은 템플릿 형식
- **`Door.wav` 는 아직 git 에 없다**(2026-10-08 확인, `seo/` 는 `.gitignore`) → `git add -f` 로 `.wav`+`.meta` 를 담는다. 그러면 PR 이 `Assets/Jeong/` 밖(seo 팩)을 포함하므로 **바인딩 4절에 따라 사용자가 에디터에서 확인하고 직접 머지한다**(훅은 막지 않지만 규약이다). 채팅에 범위를 보고하고 머지를 부탁한다
- 머지 뒤 `git switch main` → `git pull --ff-only origin main` → `task_guard.py set UNITY-243 INTEGRATED --role integration`

**차단을 만났을 때**: 분류기가 "명령이 복잡해 워크트리 안에 머무는지 확인할 수 없다" 며 묶은 명령을 막으면 하나씩 나눠 실행은 된다. 그 밖의 차단은 우회하지 말고 멈춰서 정확한 문구를 보고한다. **`Server/` 는 건드리지 않는다**(한지호 작업 중).

## 5. 보고서

`Docs/Reviews/2026-10-08_Integration_InterrogationDoor.md` — 머지한 두 PR 번호·해시, 2장 실제 값(InsideDir 회전, AudioSource 거리), 3장 표, 스크린샷 경로.

`## 문서 영향`:
- `Docs/202_interrogation.md` — `SuspectEntrance` 정적 이벤트 3개(`WalkStarted`·`LeaveWalkStarted`·`LeaveFinished`), 신규 `InterrogationDoor`(필드·속도 0.55·passDistance 2.0), 4장 프리팹 구조에 문 연결
- `Docs/SUMMARY.md` — 구현 상태에 "심문실 문 열림(UNITY-243)"
- `Docs/Specs/Interrogation_Door.md` — ⚠1 `passDistance` 2.0 확정, 속도 0.55 확정(사용자 2026-10-08)

Jira 반영용: **UNITY-243** — 완료 전이는 브레인.

## 6. 정리 (7단계 — 지우기 직전에 `git worktree list` 브랜치·`list_sessions` 열린 세션·커밋 안 된 파일 재확인. 어긋나면 지우지 않고 보고. 손으로 지우지 않는다)

| 대상 | 조건 |
|---|---|
| 워크트리 `.claude/worktrees/dreamy-hopper-6b6df3`(UNITY-243 S2) | S2 세션 보관 뒤. 브랜치 `feat/unity-243-interrogation-door` 는 #355 머지 때 원격 삭제 — 로컬도 지운다 |
| UNITY-243 S3 워크트리·`claude/*` 브랜치 | S3 세션 보관 뒤. 이름은 브레인 회신에 적는다 |
| 워크트리 `.claude/worktrees/nervous-curie-4aa5a0` | 커밋 안 된 `.vscode/settings.json`·`ProjectSettings/ShaderGraphSettings.asset`(배치모드 잡음) — **사용자에게 묻고** 되돌린 뒤 제거 |
| 원격 브랜치 `fix/unity-240-inventory-columns` | 머지됨(#326). 삭제 |
| 원격 브랜치 `feat/unity-243-door-wiring` | 머지 때 삭제 |

**지우지 않는 것**: `objective-shtern-e92bed`(문 미리보기 세션의 cwd — 이 통합을 그 세션이 하면 자기 폴더), `docs-interrogation-room`(브레인 세션 cwd), `gracious-allen-502d40`·`optimistic-edison-b96d55`(UNITY-244 진행 중). 다음 라운드 정리 목록으로 넘긴다.

삭제가 실패하면 경로를 모아 사용자에게 수동 삭제를 요청한다.
