# 통합 명세: 라운드 2 — 감정 애니메이션 용의자 바인딩 + UIFocus + 기립 전이 (2026-09-10)

- 작성: `[브레인] CrimeScene` 세션
- 대상 세션: `[통합] CrimeScene 라운드 2` (메인 작업 트리 `C:\Unity\Workspace\CrimeScene` 에서 Unity 에디터·MCP 를 연결한 채 진행. 워크트리 아님)
- 규칙: `CLAUDE.md` 2장 통합 세션, 4단계 "통합", 6-6 Git·PR, 6-7 MCP. **아래 확정 사항만 입력으로 쓴다.** 원 명세는 `Docs/Specs/Round2_SuspectBinding_UIFocus.md`, 검증 보고서는 `Docs/Reviews/2026-09-10_S3_round2_review.md` (c)절.
- 머지는 하지 않는다. PR 까지만.
- **진행 상태 (2026-09-10)**: 통합 완료. PR #60 (`feat/round2-suspect-binding-uifocus`, d4acfa4) 머지 대기. 보고서 `Docs/Reviews/2026-09-10_Integration_round2.md`. Play Mode 시나리오 1·2·3·5 통과, 4 는 대체 재현으로 통과. 기립 전이는 동작하나 미끄러짐이 있어 5장 B-8 로 이월.

---

## 1. 확정 사항

| # | 사실 |
|---|---|
| 1 | 채택 코드: S3 합본 워크트리 `C:\Unity\Workspace\CrimeScene\.claude\worktrees\sharp-pascal-d7c8a2` (origin/main `e982d3a` 기준, 미커밋). 내용은 S2-A(`ChatManager.cs`, `SuspectEntrance.cs`) + S2-B(`PlayerController.cs`, `Inter_Manager.cs`, 신규 `UIFocus.cs` + `.meta`, guid `d5280d403a912f145a7fab17e011122e`). 배치모드 컴파일 error 0 / warning 0. |
| 2 | S3 채택 권고: **그대로 채택, 코드 재작업 없음.** 조건 하나: `SuspectEntrance.suspectId` 5개 입력은 **필수** (3-2). 비우면 모든 응답이 "바인딩된 용의자와 현재 심문 ID 가 달라" 경고로 애니메이션을 건너뛴다. S2-A 보고서 3장의 "비워도 됨" 메모는 정정 전 내용이므로 따르지 않는다. |
| 3 | 씬 사실(파싱 확인): `SuspectEntrance` 5개는 모델 오브젝트에 붙어 있다. `SuspectManager.suspectEntrances[0..4]` = dancer, indian office woman, Ch31_nonPBR, Male Standing Pose, Ch22_nonPBR. |
| 4 | `Main_Scene` 의 `CanvasMouseController` 2개(`SuspectUI`, `InterUI`)의 `playerController` 는 비활성 `Player (Office)` 를 가리킨다 → `Player (Interrogation)` 으로 재연결한다 (3-3). |
| 5 | `Suspect.controller` 기립 전이는 (a) 안: `Stand to Sit` 클립 역재생 상태 `Sit to Stand` 추가 (4장). 코드 수정 불필요. |
| 6 | 브랜치 `feat/round2-suspect-binding-uifocus`, origin/main 최신에서 분기. 커밋 1개, PR 1개. 문서(`Docs/`)는 이 PR 에 넣지 않는다 (브레인 PR #59 에 이미 있음). |
| 7 | S3 🟡 이월 항목(B-2~B-7)은 이번 통합에서 고치지 않는다 (5장). |

---

## 2. 작업 순서

### 2-1. 메인 트리 준비

```bash
cd C:\Unity\Workspace\CrimeScene
git status --short            # 비어 있어야 함. 아니면 중단하고 사용자에게 보고
git fetch origin
git switch -c feat/round2-suspect-binding-uifocus origin/main
```

### 2-2. 패치 적용

```bash
git -C .claude/worktrees/sharp-pascal-d7c8a2 diff -- Assets/Jeong/Scripts | git apply
copy .claude\worktrees\sharp-pascal-d7c8a2\Assets\Jeong\Scripts\UIFocus.cs       Assets\Jeong\Scripts\
copy .claude\worktrees\sharp-pascal-d7c8a2\Assets\Jeong\Scripts\UIFocus.cs.meta  Assets\Jeong\Scripts\
git status --short   # M 4개 (ChatManager, SuspectEntrance, PlayerController, Inter_Manager) + ?? 2개 (UIFocus.cs, .meta) 만
```

`.meta` 를 반드시 함께 복사한다 (guid 유지). 다른 파일이 바뀌어 있으면 중단.

### 2-3. 컴파일 확인 (MCP)

- `mcpforunity://instances` → `set_active_instance` 로 **CrimeScene** 지정 → `refresh_unity` → `read_console` 에서 error 0.
- 콘솔에 `UIFocus` 관련 경고가 없어야 한다.

### 2-4. 인스펙터 연결 (`Assets/Main/Main_Scene.unity`)

| 대상 | 필드 | 값 |
|---|---|---|
| `SuspectEntrance` on `dancer` | `suspectId` | `beautiful` |
| `SuspectEntrance` on `indian office woman` | `suspectId` | `director` |
| `SuspectEntrance` on `Ch31_nonPBR` | `suspectId` | `reporter` |
| `SuspectEntrance` on `Male Standing Pose` | `suspectId` | `screening` |
| `SuspectEntrance` on `Ch22_nonPBR` | `suspectId` | `swan` |
| 위 5개 | `chatManager` | `GameManager/ChatManager` |
| `GameManager/ChatManager` | `suspectEntrance` | 비움 유지 (fileID 0) |
| `SuspectUI` 의 `CanvasMouseController` | `playerController` | `Player (Interrogation)` |
| `InterUI` 의 `CanvasMouseController` | `playerController` | `Player (Interrogation)` |

- 모델 오브젝트는 `InterragationRoom` 인스턴스 아래 `beautiful/director/reporter/screening/swan` 의 자식이다. 부모 이름과 `suspectId` 가 일치하는지 눈으로 확인하고 보고서에 적는다.
- `SuspectManager.suspectEntrances` 배열은 건드리지 않는다 (순서가 이미 알파벳순 = DB PK 순).
- 재연결 후 Play 진입 직후 플레이어가 **바로 이동 가능**한지 확인 (S3 B-5: `InterUI` 의 `CanvasMouseController.OnEnable` 이 `isUIActive=true` 를 넣고 `PlayerController.Start` 가 되돌리는 순서 의존). 이동이 안 되면 그 사실을 보고서에 적고 중단하지 말고 4장 뒤 Play Mode 항목에서 재확인.

### 2-5. `Suspect.controller` 기립 전이 (`Assets/Jeong/Animation/Suspect.controller`)

Base Layer 에 상태·전이 추가:

| 항목 | 값 |
|---|---|
| 새 상태 `Sit to Stand` | Motion = `Stand to Sit` 클립, Speed = **−1**, Write Defaults 는 기존 상태와 동일하게 |
| 전이 `Sitting Idle → Sit to Stand` | 조건 `isSitting == false`, Has Exit Time 끔, Transition Duration 0.25 |
| 전이 `Sit to Stand → Idle` | Has Exit Time 켬, Exit Time 0.9, Duration 0.25, 조건 없음 |

- `Idle → Walking`(isWalking) 등 기존 전이는 건드리지 않는다. `UpperBodyTalk` 레이어는 손대지 않는다.
- 확인: Play Mode 닫기 시 용의자가 일어나 걸어 나가고, 콘솔에 `기립 전이가 없어 Idle 상태로 강제 전이` 로그가 **더 이상 없어야** 한다. 역재생 품질이 눈에 띄게 나쁘면(발이 미끄러짐 등) 보고서에 적고 사용자에게 (b) Mixamo 클립 교체를 제안한다. 이 경우에도 통합은 진행한다.

### 2-6. Play Mode 확인 (MCP `manage_editor` + `read_console`)

이전 라운드 요령: 에디터가 비포커스면 프레임이 멈추므로 `Application.runInBackground = true` 를 런타임에 켜고, 키 입력 대신 `Inter_Manager.StartInterrogation()`, 슬롯 `interrogate_Button.onClick.Invoke()`, `CloseButton.onClick.Invoke()` 로 구동한다. `Destroy` 는 프레임 끝에 적용되므로 개수는 다음 호출에서 센다.

| # | 시나리오 | 기대 |
|---|---|---|
| 1 | 시작 → E(StartInterrogation) → `swan` 심문 버튼 → 질문 1회 | 콘솔 `용의자 바인딩: 없음 -> swan (Ch22_nonPBR)`. 응답 후 **Ch22_nonPBR 만** IsTalking/EmotionIndex 변화 (다른 4 모델 정지). "ID 가 달라" 경고 **없음** |
| 2 | 닫기 → 퇴장 완료 → E → `director` → 질문 1회 | `용의자 바인딩 해제: swan` 후 `용의자 바인딩: 없음 -> director (indian office woman)`. director 모델만 재생. 기립 전이 로그 없음(2-5) |
| 3 | 심문 중 / 종료 후 | 심문 중 `PlayerController.IsBlocked == true`, 커서 보임. 종료 후 `IsBlocked == false`, 커서 잠김, `UIFocus.Count == 0`, 이동 가능 |
| 4 | 질문 전송 직후(응답 전) 닫기 | 응답 도착 시 `바인딩된 용의자가 없어 감정 애니메이션(...)을 건너뜁니다` 로그, 애니메이션 미적용, 에러 없음 |
| 5 | 관찰값 | `FindObjectsOfType<SuspectEntrance>().Length` 를 기록 (5 가 아닐 수 있음, `Suspect.prefab` 내장분). 콘솔 error 0, 새 warning 0 |

### 2-7. 커밋·PR

- `git diff --stat origin/main` 에 나와야 하는 것: `Assets/Jeong/Scripts/*.cs` 5개 + `UIFocus.cs.meta`, `Assets/Jeong/Animation/Suspect.controller`, `Assets/Main/Main_Scene.unity`. **다른 파일이 섞이면 안 된다** (`.vscode/`, `ProjectSettings/ShaderGraphSettings.asset` 이 바뀌면 `git checkout --`).
- 커밋 메시지 첫 줄: `[Feat] 감정 애니메이션 용의자 바인딩 및 조작 차단 단일 소유(UIFocus) 구현`. 본문에 파일별 요약, 인스펙터 연결, Play Mode 결과. 마지막 줄 `Co-Authored-By: Claude ...`.
- `gh pr create --base main`. 제목은 커밋 첫 줄. 본문은 `.github/pull_request_template.md` 형식. "주의 사항" 에 `suspectId` 매핑 표와 기립 전이 (a) 품질 소견, 5장 이월 목록을 적는다. 마지막 줄 `🤖 Generated with [Claude Code](https://claude.com/claude-code)`.
- PR 번호와 Play Mode 결과를 브레인 세션에 보고한다.

---

## 3. 이번에 하지 않는 것

- 다른 폴더 코드 수정 (Jiho `SuspectManager` 의 `BindSuspect` 명시 호출은 불필요, Sleepyeon `UIFocus` 이관은 팀 전달).
- 문서 갱신 (`CLAUDE.md` 6-3, `202_interrogation.md`, `README` 인덱스) — PR 머지 후 브레인이 한다.
- 5장 이월 항목.

---

## 4. 워크트리 정리 (PR 생성 후, 사용자 확인 후)

라운드 2 워크트리 4개는 브랜치(`claude/*`)에 커밋된 것이 없다. PR 이 올라간 뒤 사용자가 확인하면 `git worktree remove` 로 지운다: `fervent-moser-65826a`, `jovial-jennings-a4882d`, `sharp-pascal-d7c8a2`, 그리고 라운드 1 잔여 `unruffled-greider-0d61a9`. `.claude/worktrees/happy-morse-6ee506` 폴더는 등록 해제된 잔여 디렉터리라 `git worktree prune` 후 삭제. 문서 워크트리 `docs-project-docs`(PR #58 머지됨)도 제거 가능, `docs-round2-spec` 은 PR #59 머지 전까지 유지.

---

## 5. 라운드 3 이월 (Jeong, S3 🟡 B-2~B-7)

| # | 내용 |
|---|---|
| B-2 | `Inter_UI.cs:60-61, 85-86` 커서 직접 조작 4줄 삭제 (`PlayerController` 단일 소유 완성) |
| B-3 | 퇴장 중 도착한 응답이 퇴장 중 모델에 `IsTalking/EmotionIndex` 설정 — 상체 레이어 가중치 0 이라 무해. `IsMoving` 이면 건너뛰기 검토 |
| B-4 | 심문 종료 후 도착한 응답의 `UpdateBPM` 생략 (라운드 1 잔여) |
| B-5 | `InterUI` 의 `CanvasMouseController` 로드 순서 의존 → Sleepyeon 이관(`UIFocus`) 후 해소 |
| B-6 | `Inter_Manager.OnDisable` 에서 `UIFocus.Release(this)` |
| B-7 | `SuspectEntrance.cs:40-41` 주석 정정 ("오브젝트 이름이 이미 swan/…" 은 사실과 다름) |
| **B-8** | **기립 미끄러짐** (통합 세션 발견): `SuspectEntrance.WaitForStandUp` 의 `IsInSittingState()` 가 `Sitting Idle`/`Stand to Sit` 만 검사해 `Sit to Stand` 전이 직후(0.26초)에 걷기가 시작되고, 클립이 끝나는 2.0초까지 일어나는 자세로 약 5.3 유닛을 미끄러진다. 수정: 직렬화 필드 `sitToStandStateName = "Sit to Stand"` 추가 후 `IsInSittingState()` 에 포함 (1~3줄, Jeong). 눈에 띄는 연출 결함이므로 라운드 3 첫 항목 |
