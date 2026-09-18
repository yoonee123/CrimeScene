# 통합 보고: 수첩 캔버스의 매 프레임 커서 해제로 인한 깜빡임 수정 + 라운드 정리

- 세션: `[통합] 증거 수집 통합`(같은 세션이 후속 지시서를 이어 받음), 2026-09-18, 메인 트리 에디터 연결
- 지시서: `Docs/Integration/Integration_2026-09-18_NotebookCursorFlicker.md`. Jira 없음(`204_rooms_notebook.md` H2 의 실제 발현)
- 결과 요약: 원인은 지시서 1장대로 확인. **수정 방법은 지시서(참조를 `Panel` 로)와 다르게 참조를 None 으로 비웠다**(브레인 판정, 아래 1장). 씬 PR **#206**(사용자 직접 머지 대기). 지난 라운드 로컬 브랜치 12개 정리
- 판정 요청: 없음(1장 판정은 이미 브레인이 함)

---

## 1. 원인과 수정 (에디터 확인)

| 확인 | 결과 |
|---|---|
| `Noteebook_Canvas` 의 `RoomInventoryManager.inventoryPanel` | **캔버스 자기 자신**(`SerializedObject` 로 읽음: `Noteebook_Canvas`, 씬 fileID 1042314689). 지시서 1장 분석과 일치 |
| `NotebookManager.notebookPanel` | `Panel`(fileID 1076269623), 시작 시 비활성 |
| 매 프레임 쓰기 | `RoomInventoryManager.Update`(`Assets/Sleepyeon/SourceCode/RoomInventoryManager.cs:158~165`): `inventoryPanel.activeSelf` 이면 매 프레임 `Cursor.lockState = None; visible = true`. `PlayerController.Update`(:46~56)는 차단 아니면 매 프레임 `SetCursorLock(true)`. 캔버스는 항상 활성이라 두 스크립트가 프레임마다 번갈아 썼다 |

**지시서 4장(참조를 `Panel` 로)의 결함.** 같은 파일 `Start()`(:111~115)가 `inventoryPanel.SetActive(true)` 를 호출한다. `Panel` 로 바꿔 Play 하면 `NotebookToggle.Start`(closeOnStart)가 먼저 `Panel` 을 끄고 `RoomInventoryManager.Start` 가 뒤에 다시 켜서 **시작 시 수첩이 열린 채 시작**한다 — 실측: `Panel active=True`, `UIFocus.IsAnyOpen=True`, `PlayerController.IsBlocked=True`, 커서 None/보임. 두 `Start` 의 순서는 보장되지 않으므로 어느 쪽이든 믿을 수 없다.

**채택: 참조를 None 으로 비움**(브레인 판정, 이 세션 제안). 근거 — `inventoryPanel` 은 그 파일에서 `Start` 의 강제 켜기와 `Update` 의 커서 쓰기 **두 곳에만** 쓰이고 다른 스크립트는 참조하지 않는다(`grep inventoryPanel Assets --include=*.cs`). 비우면 둘 다 `null` 검사로 건너뛰고, 수첩 열고 닫기·커서·방 탭은 `NotebookToggle`(UIFocus 획득·해제)·`PlayerController`(UIFocus 로 잠금) 경로가 그대로 맡는다. `OnEnable`(:151~156)의 1회 쓰기는 남지만 다음 프레임에 `PlayerController` 가 덮는다.

에디터에서 `SerializedObject` 로 `inventoryPanel` 을 `None` 으로 바꾸고 씬 저장. 다른 필드(`audioSource`·`tabSwitchClip`·`detailPopupOpenClip`·`itemSlotPrefab`·`unsearchedSlotPrefab`)는 손대지 않았다.

## 2. 실행 순서 (실제)

1. 메인 트리 `feat/unity-42-field-mock` → `git checkout main && git pull --ff-only`(`6e56e75`) → `git branch -d feat/unity-42-field-mock`(PR #202 머지 `5d79867` 포함 확인)
2. 지난 라운드 정리(5장)
3. `git checkout -b fix/notebook-cursor-flicker`
4. 에디터: 참조 확인 → (지시서대로 `Panel` 로 바꿔 Play → 위 결함 발견 → 브레인에 보고 → None 판정) → None 으로 저장. `Player.prefab` 루트 태그 `Player`(3장)
5. Play Mode(4장) → 커밋 `a449ce1` → PR #206
6. 이 보고서(docs PR) → 브레인 전송

## 3. `Player.prefab` 태그 (지시서 3장, 브레인 "넣는다")

`PrefabUtility.LoadPrefabContents` → 루트 `tag = "Player"` → `SaveAsPrefabAsset`. 프리팹 diff 는 `m_TagString: Untagged → Player` 와 직렬화 기본값 `isUIActive: 0` 한 줄. 씬 인스턴스 3개(`Player (Interrogation)`·`Player (Office)`·`Player (Field)`)의 태그 오버라이드는 에디터가 정리하지 않아 그대로 남았다(결과 동일). Play 에서 `FindWithTag("Player")` 가 활성 플레이어를 찾고 큐브 획득이 되는 것을 확인.

## 4. Play Mode 결과 (저장된 씬, 메인 트리)

Tab 키는 주입할 수 없어 `NotebookToggle.Toggle()`, 방 탭은 `RoomInventoryManager.OnClickTab("room_keep")` 을 호출했다. 커서 상태는 프레임 끝에 읽었다.

| # | 항목 | 결과 |
|---|---|---|
| (a) | Interrogation 시작 상태 | `Panel active=False`, `UIFocus.IsAnyOpen=False`, `IsBlocked=False`, `Cursor.lockState=Locked`·`visible=False`(frame 159). 저장된 참조는 Unity null 확인 |
| (b) | Tab → 열림 | `Panel active=True`, `IsAnyOpen=True`, 커서 `None`·보임, `IsBlocked=True`. `OnClickTab("room_keep")` 예외 없음 |
| (c) | Tab → 닫힘 | `Panel active=False`, `IsAnyOpen=False`, 다음 프레임 커서 `Locked`·숨김, `IsBlocked=False` |
| (d) | `검증: Field 로` | 커서 `Locked`·숨김, 카메라 루트 `Player (Field)`, `FindWithTag("Player")`=Player (Field), `EvidenceState.Acquire("dress")` → 큐브 비활성(실서버는 확인 뒤 `reset`) |
| (e) | 콘솔 에러 | **0** (Play 전·중·후) |

**샘플러 한계.** `EditorApplication.update` 로 120프레임 커서 상태를 기록하는 런타임 샘플러를 붙여 봤으나, 원래 참조(캔버스)에서도 프레임 끝 상태는 전부 `Locked`·숨김이었다(119/119). 두 스크립트가 같은 프레임 안에서 번갈아 쓰기 때문이라 프레임 끝 샘플로는 깜빡임을 볼 수 없다. **깜빡임이 사라졌는지는 사용자가 PR #206 브랜치에서 눈으로 확인**한다(PR 테스트 방법). 판정 근거는 코드 경로(매 프레임 쓰기가 없어짐)다.

## 5. 정리 결과

| 대상 | 결과 |
|---|---|
| 로컬 브랜치 12개 `-d` | **전부 삭제**: `docs/game-round-next16`·`docs/persona-cover-integration`·`docs/s3-persona-cover`·`feat/suspect-persona-cover`·`claude/cool-diffie-de8afc`·`claude/elegant-lalande-c13276`·`claude/focused-hodgkin-ebdc0e`·`claude/hopeful-liskov-46f852`·`claude/magical-merkle-4e8a71`·`claude/pensive-cannon-ff434d`·`claude/wizardly-cerf-15d841`·`claude/zealous-antonelli-aadab6`. 거부 없음 |
| `feat/unity-42-field-mock` 로컬 | 삭제(`fe2b137`, main 포함) |
| `git worktree prune` | 실행. 등록 워크트리는 메인 트리와 브레인의 `docs-game-round` 만 남음 |
| 남은 폴더 `.claude/worktrees/cool-diffie-de8afc`·`pensive-cannon-ff434d` | git 등록은 이미 풀림. **사용자 수동 삭제**(PowerShell 긴 경로 접두어 `\\?\`). `focused-hodgkin-ebdc0e` 폴더는 이미 없음 |
| 원격 | `feat/evidence-acquisition` 은 앞 보고서대로 사용자 수동. 이 세션 브랜치 `fix/notebook-cursor-flicker` 는 PR #206 머지 뒤 `main` 복귀·삭제(다음 지시서 정리 목록), 문서 워크트리 `docs-cursor-flicker` 도 같이 |

## 6. 범위

`git diff --stat origin/main...fix/notebook-cursor-flicker`: `Assets/Main/Main_Scene.unity`(+2/-21), `Assets/Jeong/Prefabs/Player.prefab`(+2/-1). 씬 diff 내용: `inventoryPanel: {fileID: 1042314689}` → `{fileID: 0}` 한 줄과, `Field_Mock` 프리팹 인스턴스(guid `4e2c5bdf…`)의 빈 `m_AddedComponents` 항목 5개(`addedObject: {fileID: 0}`)가 `[]` 로 정리된 직렬화 잡음. 팀원 폴더·`.cs` 변경 없음. TMP 동적 아틀라스(`PRETENDARD-BLACK SDF.asset`)가 또 더러워져 커밋 전 원복.

## 문서 영향

- `Docs/201_common.md` 3장 통합 씬 표: "미포함" 행에서 `RoomInventoryManager` 를 빼고 `Noteebook_Canvas` 행에 `RoomInventoryManager`(Sleepyeon, `inventoryPanel` = None — 4.2 커서 규칙 때문에 비워 둔다)를 적는다
- `Docs/204_rooms_notebook.md` H2: 발현(2026-09-18, PR #202 뒤 사용자 실측 "커서가 프레임 단위로 깜빡임"), 임시 조치 = 씬에서 `RoomInventoryManager.inventoryPanel` 을 **None**(지시서의 `Panel` 안은 `Start()` 의 `SetActive(true)` 때문에 시작 시 수첩이 열려 폐기), 근본 조치 = 김서연 코드에서 `OnEnable`·`Update` 의 `Cursor` 4줄 제거(커서는 `PlayerController` 가 `UIFocus` 로 관리, `201_common.md` 4.2)
- `Docs/202_interrogation.md` 또는 `201_common.md` 프리팹 표: `Player.prefab` 루트 태그 `Player`(씬 오버라이드 불필요)
- 김서연 전달(브레인): 위 근본 조치 + `inventoryPanel` 을 다시 연결하지 말 것
