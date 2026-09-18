# 통합 지시: 수첩 캔버스의 매 프레임 커서 해제로 인한 깜빡임 수정 + 라운드 정리

- 대상 브랜치: `fix/notebook-cursor-flicker` (이 세션이 `main` 에서 새로 만든다)
- 작성: `[브레인] CrimeScene` 세션, 2026-09-18. 근거: 사용자 실측 "플레이할 때 커서가 프레임 단위로 깜빡인다"(PR #202 머지 뒤), 브레인의 씬 분석(아래 1장)
- Jira: 없음(알려진 문제 `204_rooms_notebook.md` H2 의 실제 발현). 작업 보드에 올리지 않는다
- 성격: **에디터 통합(씬 인스펙터 참조 1개 교체) + 지난 라운드 정리.** 메인 트리에서 에디터를 연결한 채. 코드 변경 없음
- 착수 조건: PR #202 머지 완료(`5d79867`). 이 지시서는 브레인이 채택한 상태로 낸다

## 편집 허용 파일

- `Assets/Main/Main_Scene.unity` (에디터로만: `Noteebook_Canvas` 의 `RoomInventoryManager.inventoryPanel` 참조)
- `Assets/Jeong/Prefabs/Player.prefab` (선택, 3장: 루트 태그 `Player`)
- `Docs/Reviews/<날짜>_Integration_NotebookCursorFlicker.md`

`.cs` 는 바꾸지 않는다. 특히 `Assets/Sleepyeon/` 은 읽기만.

---

## 1. 원인 (브레인 분석, 씬 텍스트 기준 — 에디터에서 재확인할 것)

- `Main_Scene` 의 루트 `Noteebook_Canvas`(활성)에 `RoomInventoryManager`(Sleepyeon)가 붙어 있고, 그 `inventoryPanel` 필드가 **`Noteebook_Canvas` 자기 자신**을 가리킨다(fileID 1042314689). PR #88 수첩 통합 때부터 이 상태였다(`201_common.md` 의 "미포함: RoomInventoryManager" 는 틀린 기술 — 문서 영향)
- `RoomInventoryManager.Update` 는 `inventoryPanel.activeSelf` 이면 **매 프레임** `Cursor.lockState = None; Cursor.visible = true`. 캔버스는 항상 활성이라 항상 쓴다
- `PlayerController.Update` 는 차단 상태가 아니면 **매 프레임** `Locked`·`visible=false`. 두 스크립트가 프레임마다 번갈아 쓰므로 깜빡인다. 실행 순서는 스크립트가 추가되면 바뀔 수 있어 오늘 눈에 띈 것으로 본다
- 수첩 패널 자체는 `NotebookManager.notebookPanel` = `Panel`(fileID 1076269623, 시작 시 `NotebookToggle` 이 끈다)이다. **`inventoryPanel` 이 이 `Panel` 을 가리키면** 수첩이 열린 동안에만 커서를 풀고, 그때는 `NotebookToggle` 이 `UIFocus` 로 `PlayerController` 를 막고 있어 둘 다 "풀림"으로 일치한다

## 2. 순서

1. `[통합]` 선언. 메인 트리가 아직 `feat/unity-42-field-mock` 이면 `git checkout main && git pull --ff-only origin main` → `git branch -d feat/unity-42-field-mock`
2. **지난 라운드 정리**(머지된 로컬 브랜치만, `-d` 로 — 거부되면 지우지 말고 이름을 보고): `docs/game-round-next16`, `docs/persona-cover-integration`, `docs/s3-persona-cover`, `feat/suspect-persona-cover`, `claude/cool-diffie-de8afc`, `claude/elegant-lalande-c13276`, `claude/focused-hodgkin-ebdc0e`, `claude/hopeful-liskov-46f852`, `claude/magical-merkle-4e8a71`, `claude/pensive-cannon-ff434d`, `claude/wizardly-cerf-15d841`, `claude/zealous-antonelli-aadab6`. `git worktree prune`. 남은 폴더 `.claude/worktrees/cool-diffie-de8afc`·`pensive-cannon-ff434d` 는 git 등록이 이미 풀려 있다 — 삭제가 거부되면 사용자 수동(긴 경로 접두어 `\\?\` PowerShell)
3. `git checkout -b fix/notebook-cursor-flicker`
4. 에디터: Hierarchy `Noteebook_Canvas` 선택 → `RoomInventoryManager` 컴포넌트의 **Inventory Panel** 을 `Panel`(같은 캔버스 아래, `NotebookManager` 의 Notebook Panel 과 같은 오브젝트)로 교체. 다른 필드는 손대지 않는다. 씬 저장
5. Play Mode 확인: (a) Interrogation 시작 상태에서 시점 회전 중 커서가 보이거나 깜빡이지 않는다 (b) Tab → 수첩 열림, 커서 자유, 방 탭 클릭 동작 (c) Tab → 닫힘, 커서 다시 잠김 (d) `검증: Field 로` 에서도 (a) 와 같음, 큐브 획득 정상 (e) 콘솔 에러 0
6. 커밋 `[Fix] 수첩 캔버스의 매 프레임 커서 해제로 인한 깜빡임 수정 (inventoryPanel 참조 교체)` — 씬 diff 가 그 참조 한 줄(+직렬화 잡음)인지 `git diff --stat` 로 확인. PR(`Assets/Main` → **사용자 직접 머지**)
7. 사용자 머지 뒤 `main` 복귀·`git pull --ff-only`·로컬 브랜치 삭제

## 3. 선택: `Player.prefab` 에 태그 `Player` (브레인 판정: 넣는다)

- 같은 브랜치에서 `Assets/Jeong/Prefabs/Player.prefab` 루트 오브젝트의 Tag 를 `Player` 로. 씬 인스턴스 3개(`Player (Interrogation)`·`Player (Office)`·`Player (Field)`)의 오버라이드는 그대로 둬도 결과가 같다(에디터가 오버라이드를 자동 정리하면 씬 diff 가 조금 커진다 — 허용)
- Play 로 심문석 트리거(`Player` 태그 판정)와 큐브 획득이 여전히 되는지

## 4. 보고

- 보고서: 1장 원인을 에디터에서 확인한 결과(참조가 실제로 캔버스였는지), 5장 결과, 씬 diff 범위, 정리 결과(지운 브랜치, 거부된 것, 남은 폴더)
- `## 문서 영향`: `201_common.md` 3장 "미포함" 행에서 `RoomInventoryManager` 를 빼고 `Noteebook_Canvas` 행에 적기, `204_rooms_notebook.md` H2(발현·임시 조치·근본 조치는 김서연 코드에서 매 프레임 커서 쓰기 제거)
- 김서연 전달(브레인이 정리): `RoomInventoryManager` 의 `OnEnable`·`Update` 의 `Cursor` 4줄 제거 — 커서는 `PlayerController` 가 `UIFocus` 로 관리한다(`201_common.md` 4.2)
