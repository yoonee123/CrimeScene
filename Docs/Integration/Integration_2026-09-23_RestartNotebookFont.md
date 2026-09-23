# 통합 지시: 다시 하기 버튼 · 수첩 용의자 탭 배치 · 폰트 정적화 (세 건 한 번에)

- 대상 브랜치 둘: **PR #249 `feat/restart-button`(head `43a42c6`)**, **PR #252 `feat/notebook-suspect-list`(head `33ee545`)**. 폰트는 브랜치 없음(에디터 작업)
- 작성: `[브레인] CrimeScene` 세션, 2026-09-23
- 명세: `Docs/Specs/Game_Restart_Button.md`(UNITY-223), `Docs/Specs/Suspect_Notebook_Layout.md`(UNITY-224), `Docs/Specs/Font_Atlas_Static.md`(UNITY-225)
- 보고서: `Reviews/2026-09-23_S2_RestartButton.md`(끝의 S3 결함 수정 절 포함)·`2026-09-23_S3_RestartButton.md`(6장 확인 항목), `2026-09-23_S2_NotebookSuspectList.md`(6장 연결 필드 표)·`2026-09-23_S3_NotebookSuspectList.md`
- Jira: **UNITY-223·224·225**. 작업 보드: 착수 `set UNITY-223 INTEGRATION_READY`·`set UNITY-224 INTEGRATION_READY --role integration`, 머지 뒤 각각 `INTEGRATED`. UNITY-225 는 명세 `role: integration` 이라 보드에 없다 — Jira 만 브레인이 닫는다
- 성격: **에디터 통합.** 서버 변경·배포 없음. **메인 트리 `C:/Unity/Workspace/CrimeScene` 에서 에디터를 연결한 채** 진행한다
- 착수 조건: 보드 `UNITY-223 VERIFIED`·`UNITY-224 VERIFIED` **그리고** 0장 채택

## 0. 브레인 채택

- [x] **UNITY-223 채택.** S3 판정 통과(결함 경미 3·정보 2). 경미 3건(F1 주석·F2 부분 초기화가 성공으로 보임·F3 2라운드 요청 중 겹침)은 S2 가 `43a42c6` 으로 수정했고 내가 diff 를 읽어 확인했다. F4·F5(정보)는 두고 간다. **재검증 생략**(수정 범위가 작고 S3 권고 그대로)
- [x] **UNITY-224 채택.** S3 판정 통과, 요약 규칙 경계값 18가지 실측 일치. 결함 D1(경미 — 선택 배열을 비워 두면 길이 불일치 경고 한 줄)은 **통합이 배열을 연결하면 사라지므로 고치지 않는다**
- [x] **UNITY-225 채택**(코드 없음, 이 지시서가 곧 작업 지시다)

## 편집 허용 파일

- `Assets/Main/Main_Scene.unity` — 에디터로만(2·3장)
- `Assets/Jeong/Font/PRETENDARD-BLACK SDF.asset`, `Assets/etc/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF - Fallback.asset` — 4장
- `Docs/Reviews/<날짜>_Integration_RestartNotebookFont.md` (보고서 — docs PR)

코드(`.cs`)·`Server/`·팀원 폴더·프리팹 원본은 바꾸지 않는다. 방 탭 오브젝트는 **복제**해 쓴다.

---

## 1. 순서

1. `[통합]` 선언 → 메인 트리 `main`·깨끗 확인 → `git pull --ff-only origin main` → 보드 `INTEGRATION_READY` 둘
2. 범위 확인: `git diff --stat origin/main...origin/feat/restart-button` = `Assets/Jeong/Scripts/` 2개 + `Docs/Reviews/`, `…origin/feat/notebook-suspect-list` = `Assets/Jeong/Scripts/SuspectNotebookTab.cs` + `Docs/Reviews/`. 서버·씬 변경이 없어야 한다
3. **사용자 "머지" 승인 뒤** `gh pr merge 249 --merge --admin`, `gh pr merge 252 --merge --admin`(둘 다 `--delete-branch` 금지) → `git pull --ff-only` → 원격 두 브랜치 삭제(통합 브랜치로 옮긴 뒤)
4. 통합 브랜치 `feat/unity-223-225-ui` 를 `main` 에서 만든다
5. 에디터: **폰트(4장) 먼저** → 씬 작업(2·3장) → Play(5장) → 커밋 → PR(**`Assets/Main` 포함이라 사용자가 직접 머지**)
   - 폰트를 먼저 하는 이유: 씬 작업 중 Play 를 돌리면 또 아틀라스가 자란다. 먼저 Static 으로 막아 두면 이후 커밋이 깨끗하다
6. 보고서·정리(6·7장)

## 2. 씬 작업 — 다시 하기 버튼 (UNITY-223)

S2 보고서 2장 표가 정본이다. 요약:

1. `GameRestart` 를 상시 오브젝트(`GameManager` 자식, `RoundState` 옆)에 붙인다. **`suspectIds` 5칸이 `beautiful`·`director`·`reporter`·`screening`·`swan` 으로 다 차 있는지 확인**(비면 이제 시작 자체를 거부한다). `serverBaseUrl` 은 `ChatManager`·`RoundState` 와 같은 값
2. `RoundUI/BreakPanel` 안에 `RestartButton`("처음부터 다시"), `RestartConfirmPanel`(**꺼진 상태로 저장**: 문구·"다시 시작"·"취소"), 선택 `RestartStatusText` 를 만들고 `RoundBreakPanel` 의 필드 7개에 연결
3. `RestartButton` 은 라운드·단계와 무관하게 늘 보이는 자리에 둔다(지목 버튼과 달리 조건이 없다)

## 3. 씬 작업 — 수첩 용의자 탭 배치 (UNITY-224)

`Docs/Specs/Suspect_Notebook_Layout.md` 2·4장이 정본이다. 요약:

1. **탭 버튼** — 기존 탭 버튼 하나를 복제해 `용의자` 로 바꾸고 글자뿐인 지금 버튼과 교체. `NotebookManager.tabButtons` 6번째를 새 버튼으로(페이지는 그대로, `tabPages` 순서 유지)
2. **왼쪽 페이지** — 초상화를 **상단 중앙**(책 접힘선 침범 금지, 정사각). 하단에 방 탭 상세보기 카드를 복제해 두고 그 안에 `nameText`(굵게)·`profileText`·`relationsText` 를 세로로. 카드 밖 기존 텍스트는 정리
3. **오른쪽 페이지** — 방 탭 아이템 목록(ScrollRect+Content+슬롯)을 복제해 5줄로. 줄마다 `Button`·**썸네일 전용 자식 `Image`**·이름 `TMP`·요약 `TMP`
   - ⚠ **썸네일은 줄 배경이 아니라 전용 자식 `Image` 를 연결한다**(사진이 없을 때 그 `Image` 를 끄기 때문에 배경을 연결하면 줄이 통째로 사라진다 — S2 보고서 지적)
   - `SuspectNotebookTab` 의 `suspectButtons`·`suspectButtonLabels`·`suspectButtonIcons`·`subtitleTexts` 를 **위에서 아래 순서**로 연결(= `/api/suspects` 순서)
4. 네 배열을 다 채우면 S3 D1(길이 불일치 경고)은 사라진다. 콘솔에 그 경고가 남으면 연결이 빠진 것이다
5. 방 탭 5개·메모는 건드리지 않는다

## 4. 폰트 정적화 (UNITY-225)

`Docs/Specs/Font_Atlas_Static.md` 3장 그대로. 요약과 주의:

1. `Window > TextMeshPro > Font Asset Creator` 로 `Assets/Jeong/Font/Pretendard-Black.otf` 를 다시 굽는다 — 한글 상용 2350자 + ASCII + 문장부호, 샘플링 30pt·아틀라스 4096, Render Mode 기존과 동일
2. **기존 에셋(`PRETENDARD-BLACK SDF.asset`) 위에 Save** 한다(GUID 유지 — 새 파일을 만들면 씬의 모든 텍스트 참조가 끊긴다)
3. 인스펙터에서 **Atlas Population Mode = Static**. `LiberationSans SDF - Fallback` 도 Static
4. 2350자가 한 장에 안 들어가면 샘플링 포인트를 낮추거나 Multi Atlas Textures 를 켠다 — **어느 쪽을 택했는지 보고서에 적는다**
5. `TMP Settings` 는 건드리지 않는다

## 5. Play 확인

**폰트**

1. 심문 한 번(용의자 대사) + 수첩 열기 + 현장 이동 뒤 **`git status` 에 폰트 에셋이 없다**
2. 화면에 네모(□)로 깨지는 글자가 없다. 콘솔에 `Character with Unicode value ... was not found` 가 나오면 그 글자를 모아 다시 굽는다

**수첩 용의자 탭**

3. `용의자` 탭 버튼이 다른 탭과 같은 모양, 누르면 페이지 전환
4. 왼쪽 위 초상화·왼쪽 아래 카드(이름·프로필·관계), 오른쪽 목록 5줄에 썸네일·이름·요약(`미인대회 참가자(경기 진)` 등)
5. 목록에서 다른 용의자를 누르면 왼쪽이 바뀐다. 닫았다 열면 마지막 용의자 유지
6. 방 탭 5개의 아이템·메모·상세보기가 그대로다

**다시 하기 버튼** (S3 보고서 6장)

7. 심문 몇 번 + 증거 몇 개 획득 → 기록 화면 → 처음부터 다시 → 확인 → 씬 재로드 후 `GET /api/round` 가 `round 1 · 40`, 선택 창 "N번 심문" 0, 회색 없음, 현장 증거 큐브 복구, 수첩 용의자 탭 초기화
8. 초기화 중 "다시 시작"·"취소"·닫기·**L 키**가 모두 먹지 않는다
9. 서버를 막고 눌러 최대 10초 뒤 실패 문구가 뜨고 잠금이 풀리며, **다시 눌러 복구**된다
10. (선택) "2라운드 시작" 응답 전에 초기화를 걸어도 재로드 뒤 라운드가 1 인지(S3 F3 수정 확인)
11. **오디오**: 씬 재로드 뒤 `AudioManager`·`AudioSystem`(DontDestroyOnLoad)이 살아 있어 BGM 이 겹치거나 오프닝 소리가 두 번 나지 않는지
12. 콘솔 에러 0

## 6. 보고서

- 머지 해시(#249·#252, 씬 PR 번호·사용자 머지 해시), 2·3장 실제 배치(오브젝트 이름·부모·연결 필드), 4장에서 고른 아틀라스 설정과 글자 집합, 5장 결과 표(1~12), 콘솔 에러 수, `git diff --stat origin/main...` 범위
- `## 문서 영향`: `201_common.md` 3장(수첩 용의자 페이지 재배치·`GameRestart`·`RestartButton`), `202_interrogation.md` 스크립트 표(`GameRestart`, `SuspectNotebookTab` 썸네일·요약), `204_rooms_notebook.md`(용의자 탭이 방 탭과 같은 얼개), `SUMMARY.md`, 그리고 **폰트 규칙**(`201_common.md` 코딩·에셋 규약에 "TMP 폰트는 Static, 새 글자가 필요하면 Font Asset Creator 로 같은 에셋에 다시 굽고 폰트 에셋만 단독 커밋")

## 7. 정리

- 워크트리·세션: 이번 라운드 S2·S3 칩 넷(세션 보관은 브레인). `git status` 확인 뒤 `git worktree remove`, 거부되면 `\\?\` 방식으로 폴더 삭제 후 `git worktree prune`
- 원격 `feat/restart-button`·`feat/notebook-suspect-list`(1장 3). 브레인 워크트리 `docs-portraits` 는 남긴다
- 통합 브랜치는 사용자 머지 뒤 `main` 복귀·`pull --ff-only`·로컬 삭제
- 브레인에 결과 전송(머지 해시, 5장 판정, 폰트 설정, 정리, 문서 영향)

## 8. 하지 않는 것

- 김서연 PR #228(수첩 인물명) 대응 — 팀원 몫
- 지목 UI(UNITY-71)·프로필 문구 다듬기
- 폰트 교체·굵기 추가·빌드 용량 측정
