# 통합 명세: 라운드 6a 수첩 UI 메인 씬 통합 + Tab 토글 (Integration_2026-09-14_NotebookToggle)

- 대상 브랜치: feat/notebook-toggle
- 대상 이슈: 신규 (Jira 세션이 "수첩 UI 메인 씬 통합·Tab 토글" 작업 티켓을 에픽 UNITY-136, 담당 정서윤, SP 2 로 만든다)
- 작성: `[브레인] CrimeScene`, 2026-09-14. 채택 판단: S2 `dd5da01` + S3 `2a0ebbe` **채택**(S3 차단 결함 0, 권고 2건은 아래 반영).
- 근거: `Specs/Round6a_NotebookToggle.md`, S2 보고서 `Reviews/2026-09-14_S2_NotebookToggle.md`(워크트리 `hopeful-knuth-91909c`, 브랜치 `claude/hopeful-knuth-91909c`), S3 보고서 `Reviews/2026-09-14_S3_NotebookToggle.md`(워크트리 `beautiful-cerf-9254a5`, 브랜치 `claude/beautiful-cerf-9254a5`).

## 편집 허용 파일

- `Assets/Jeong/Scripts/NotebookToggle.cs`, `Assets/Jeong/Scripts/NotebookToggle.cs.meta` (cherry-pick 으로만)
- `Assets/Main/Main_Scene.unity` (Unity 에디터·MCP 로만, 텍스트 편집 금지)
- `Docs/Reviews/2026-09-14_S2_NotebookToggle.md`, `Docs/Reviews/2026-09-14_S3_NotebookToggle.md` (cherry-pick)
- `Docs/Reviews/2026-09-14_Integration_NotebookToggle.md` (통합 보고서, 신규)

---

## 1. 결정 요약

| 항목 | 결정 |
|---|---|
| 코드 | S2 커밋 `dd5da01` 그대로. 수정 없음 |
| 씬 소스 | `Sleep_yeon_Scene` 의 루트 `Noteebook_Canvas`(자식 `NotebookManager` 오브젝트 포함)를 `Main_Scene` 으로 복사. 프리팹은 오래돼서 쓰지 않는다 |
| 복사 후 조정 (S3 정보) | `Panel` 은 슬립연 씬에 **활성**으로 저장돼 있으니 **비활성**으로; 캔버스 `sortingOrder` 0 → **10**; 복사본에 딸려온 `EventSystem` 은 **삭제**(Main_Scene 의 것 하나만) |
| ESC (S3 R1) | `Inter_Manager.escapeBlockingPanels` 배열에 수첩 `Panel` 을 추가한다. 그래야 심문 중 수첩을 연 채 ESC 를 눌러도 심문이 끝나지 않는다 |
| 슬립연 전달 (S3 R2) | 명세 7-3 에 덧붙임: `NotebookManager.OnGUI` 를 끄면 TMP_InputField 가 ESC 에 원문을 복원하므로 메모 입력 중 ESC 보호도 사라진다. 슬립연이 ESC 플래그를 넣을 때 함께 고려 |

---

## 2. 절차 (통합 세션 워크트리)

### 2-1. 브랜치와 코드

```bash
git fetch origin
git checkout -b feat/notebook-toggle origin/main
git cherry-pick dd5da01        # NotebookToggle.cs + .meta + S2 보고서 (로컬 브랜치 claude/hopeful-knuth-91909c 의 커밋)
git cherry-pick 2a0ebbe        # S3 보고서 (claude/beautiful-cerf-9254a5)
git status --short             # 4개 파일만
```

### 2-2. 씬 작업 (Unity 에디터 + MCP, 메인 트리)

메인 트리를 `feat/notebook-toggle` 로 체크아웃해 에디터가 그 브랜치를 보게 한다. **체크아웃 직후 사용자에게 "메인 트리가 통합 중, 커밋 금지" 를 알린다**(R5). 끝나면 `main` 으로 되돌린다.

1. `Sleep_yeon_Scene.unity` 를 **additive** 로 연다(`manage_scene` 또는 에디터). 루트 `Noteebook_Canvas` 를 복사해 `Main_Scene` 루트에 붙여 넣는다(에디터 Ctrl+C/V. MCP 로 안 되면 사용자에게 그 한 동작만 부탁하고 나머지는 MCP 로). 이름은 `Noteebook_Canvas` 그대로. 복사가 끝나면 `Sleep_yeon_Scene` 은 저장하지 않고 언로드.
2. 복사본 정리: `EventSystem` 이 딸려왔으면 삭제. `Noteebook_Canvas` 의 `Canvas.sortingOrder = 10`. `Panel` 비활성.
3. `Noteebook_Canvas/NotebookManager` 오브젝트에 `NotebookToggle` 추가. `notebookManager` 에 같은 오브젝트의 `NotebookManager` 를 **명시 연결**. 나머지 필드 기본값(`Tab`, `closeOnStart` true, `disableEscToggle` true).
4. `NotebookManager.notebookPanel` 이 `Panel` 을 가리키는지 확인(비어 있으면 연결).
5. `InterrogationManager` 오브젝트의 `Inter_Manager.escapeBlockingPanels` 배열에 `Panel` 추가(기존 항목 유지).
6. `Noteebook_Canvas` 에 `CanvasMouseController` 가 없음을 확인(있으면 제거).
7. `Main_Scene` 저장. `git diff --stat` 로 씬 외 파일이 바뀌지 않았는지 확인(`ProjectSettings/*` 가 바뀌면 `git checkout --`).

### 2-3. 검증 (Play Mode, 명세 3장 V1~V9 그대로)

`refresh_unity` → 콘솔 에러 0 → Play Mode:

| # | 조작 | 기대 |
|---|---|---|
| V1 | 사무실에서 Tab | 수첩 열림, 이동·회전 멈춤, 커서 보임 |
| V2 | 다시 Tab | 닫힘, 조작 재개, 커서 잠김 |
| V3 | 심문 중 Tab | 채팅 UI 위에 열림. 닫으면 채팅 UI 유지, `UIFocus.Count` 2→1 |
| V4 | 채팅 입력창 포커스 상태에서 Tab | 수첩 안 열림 |
| V5 | 메모 입력창 포커스 상태에서 Tab | 수첩 안 닫힘 |
| V6 | 수첩 열린 상태 ESC | 아무 일 없음. 심문 중이면 **심문도 끝나지 않음**(R1 확인) |
| V7 | 탭 버튼 5개 | 페이지 전환 |
| V8 | Play Mode 재진입 | 시작 시 닫힘, `UIFocus.Count == 0` |
| V9 | 콘솔 | 에러 0, `NotebookToggle` 경고 0. `NotebookManager` 체크박스가 둘째 프레임부터 꺼지는 것은 정상 |

콘솔 원문과 결과 표를 통합 보고서에 남긴다.

### 2-4. 커밋·PR

- 워크트리 브랜치에 씬 변경을 가져온다(메인 트리에서 커밋해도 되지만 **메인 트리 커밋은 통합 세션만**, 그리고 커밋 후 즉시 `main` 으로 복귀).
- 커밋 `[Feat] 수첩 UI 메인 씬 통합 + Tab 토글 (NotebookToggle)`, 본문에 씬 작업 7단계 요약·V1~V9 결과.
- `gh pr create --base main` (6-6 형식). `git diff --stat origin/main` 범위: `Assets/Jeong/Scripts/NotebookToggle.cs(.meta)`, `Assets/Main/Main_Scene.unity`, `Docs/Reviews/*` 3개.
- 검증 결과를 채팅에 보고 → 사용자가 "머지" 승인 → `gh pr merge <n> --merge --delete-branch --admin` → 메인 트리 `git pull --ff-only`.

### 2-5. 후속

- 통합 보고서 `Docs/Reviews/2026-09-14_Integration_NotebookToggle.md` (docs PR 로 머지).
- 5단계: `[브레인] Jira 관리 세션` 에 "티켓 신규 생성(에픽 UNITY-136, SP 2) 후 완료, PR #번호" 전달.
- 슬립연 전달 사항(명세 7장 + S3 R2)을 보고서에 표로 옮겨 사용자가 카톡으로 전달하게 한다.

---

## 3. 하지 말 것

- `Assets/Sleepyeon/**` 수정·저장. `Sleep_yeon_Scene` 저장 금지.
- `NotebookToggle.cs` 수정(결함이 보이면 브레인에 보고).
- `Main_Scene.unity` 텍스트 편집.
- `CLAUDE.md` 수정, 검증 항목 생략 결정, 사용자 승인 전 머지.
- 메인 트리를 `feat/notebook-toggle` 로 둔 채 세션 종료.
