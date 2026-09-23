# 통합 지시: 용의자 초상화·수첩 용의자 탭 — PR #231 머지, 촬영, 씬 배치

- 대상 브랜치: `feat/suspect-portraits` (PR #231, head `1aca06a`. S3 검증 해시 `90e077d` + 결함 수정 커밋 1개)
- 작성: `[브레인] CrimeScene` 세션, 2026-09-23
- 명세: `Docs/Specs/Suspect_Portraits_Notebook.md`. S2 보고서 `Docs/Reviews/2026-09-23_S2_SuspectPortraits.md`(3장 상수값·7장 통합 목록·끝의 결함 수정 절), S3 보고서 `Docs/Reviews/2026-09-23_S3_SuspectPortraits.md`(**6장 통합 확인 12항목이 이 지시서의 뼈대**)
- Jira: **UNITY-222**. 작업 보드: 착수 `set UNITY-222 INTEGRATION_READY --role integration`, 머지 뒤 `set UNITY-222 INTEGRATED --role integration`
- 성격: **에디터 통합.** 서버 변경·배포 없음. 씬(`Assets/Main/Main_Scene.unity`)과 새 PNG 가 생기므로 **메인 트리 `C:/Unity/Workspace/CrimeScene` 에서 에디터를 연결한 채** 진행한다
- 착수 조건: 작업 보드 `UNITY-222 VERIFIED` **그리고** 0장 채택

## 0. 브레인 채택

- [x] **채택 (2026-09-23, 브레인).** S3 판정 **통과**(`error CS` 0, 어셈블리 분리 독립 확인, 명세 3·4·5·7장 충족), 결함 4건 중 **D1(중)·D4(하)는 S2 가 `1aca06a` 로 수정**(권고대로), **D2 는 UNITY-71 연결 때**(호출처 없음, 주석만), **D3(임시 카메라가 머리 뒤 0.8m 안 소품까지 찍음)는 이 통합에서 결과를 보고 브레인이 판단**한다. 수정 커밋은 촬영 도구 2곳·주석 1줄뿐이고 S3 권고 그대로여서 **재검증을 생략한다**(생략 판단은 브레인). head `1aca06a` 를 머지한다

## 편집 허용 파일

- `Assets/Main/Main_Scene.unity` — **에디터로만**(수첩 용의자 탭, 슬롯 `Image` 크기, `leave_Button` 끄기, 컴포넌트 연결)
- `Assets/Resources/SuspectPortraits/*.png`(+`.meta`) — 촬영 결과
- `Docs/Reviews/<날짜>_Integration_SuspectPortraits.md` (보고서 — docs PR)

코드(`.cs`)는 바꾸지 않는다. **팀원 폴더·프리팹 원본(`Assets/Jiho/Prefabs/Suspect_Slot.prefab`, 수첩 프리팹)은 건드리지 않는다** — 씬 인스턴스 덮어쓰기만. 결함이 보이면 멈추고 보고한다.

## 1. 순서

1. `[통합]` 선언 → 메인 트리 `git status` 깨끗·`main` 확인 → `git pull --ff-only origin main` → `set UNITY-222 INTEGRATION_READY --role integration`
   - **주의:** 메인 트리에 커밋되지 않은 변경이 남아 있을 수 있다(2026-09-23 확인: `Assets/Jeong/Font/PRETENDARD-BLACK SDF.asset`, `Assets/Jiho/Login.unity`). **폰트 에셋은 TMP 동적 아틀라스가 만든 것이라 되돌린다.** `Login.unity` 는 PR #229 로 이미 main 에 있으므로 차이가 남아 있으면 내용을 확인하고 사용자에게 묻는다. 임의로 커밋하지 않는다
2. `git diff --stat origin/main...origin/feat/suspect-portraits` 가 `Assets/Jeong/`·`Assets/Resources/SuspectPortraits/`·`Docs/Reviews/` 뿐인지, `gh pr view 231 --json state,headRefOid` 가 `1aca06a` 인지
3. S2·S3 칩 세션 보관은 브레인이 한다(회신 불요). **PR #231 머지**(사용자 "머지" 승인 뒤): `gh pr merge 231 --merge --admin` — `--delete-branch` 금지. `git pull --ff-only`
4. 통합 브랜치 `feat/unity-222-portraits` 를 `main` 에서 만든다(사용자에게 알린다). 원격 `feat/suspect-portraits` 삭제는 이 브랜치로 옮긴 뒤
5. 에디터: 2장 촬영 → 3장 씬 배치 → 4장 Play → 커밋 → PR(**`Assets/Main` 이 섞이므로 사용자가 직접 머지**)
6. 보고서·정리(5·6장)

## 2. 촬영 (에디터, 가장 먼저)

**이 경로는 한 번도 실행된 적이 없다.** 워크트리에는 에디터가 없어 컴파일까지만 확인했다. 여기가 첫 관문이다.

1. Main_Scene 을 연 채 메뉴 **`CrimeScene/용의자 초상화 찍기`**
2. 콘솔 확인: 용의자마다 `<id> → Assets/Resources/SuspectPortraits/<id>.png (512×512, NKB)`, 마지막에 `완료: 5/5장`
   - **`완료: N/5` 가 5가 아니면** 경고 문구를 그대로 보고한다. "조상 오브젝트가 꺼져 있어…" 면 그 용의자의 부모를 켜고 다시 실행한다(그 변경을 씬에 저장하지는 않는다 — 촬영 뒤 되돌린다)
   - "대상이 N명입니다" 경고면 `SuspectEntrance.suspectId` 인스펙터 값이 비어 있는 것이다. 값을 채우는 것은 씬 변경이므로 **사용자에게 확인하고** 채운다(`beautiful`·`director`·`reporter`·`screening`·`swan`)
3. PNG 5장을 **눈으로 본다**(Project 창 미리보기 또는 Inspector)
   - 단색 배경만 있으면 D1 경로가 남아 있는 것 — 멈추고 보고
   - 얼굴이 어두우면 메뉴 **`CrimeScene/용의자 초상화 찍기 (보조 조명 강제)`** 로 다시 찍어 비교하고 나은 쪽을 남긴다. 어느 메뉴를 썼는지 보고서에 적는다
   - **옆 사람·의자·소품이 배경에 들어오면 그대로 두고 보고한다**(S3 D3). 값 조정은 브레인이 정한다
4. 임포트 타입이 `Sprite (2D and UI)` 인지 확인(5장 모두)
5. 촬영이 씬을 바꾸지 않았는지 `git status` 로 확인한다(임시 오브젝트는 저장되지 않는다). 바뀌었으면 무엇이 바뀌었는지 보고

## 3. 씬 배치 (Main_Scene)

S3 보고서 6장 5~10번이 정본이다. 요약:

1. **수첩 용의자 탭** — 수첩 캔버스(`Noteebook_Canvas`)에 **마지막 탭**으로 버튼·페이지를 추가하고, `NotebookManager` 의 **`tabPages` 와 `tabButtons` 배열 둘 다** 끝에 넣는다. **`memoInputs` 는 건드리지 않는다**(메모 키가 `NotebookMemo_Tab_<index>` 라 순서가 밀리면 기존 메모가 어긋난다)
2. 새 페이지에 `SuspectNotebookTab` 부착. 연결: `suspectButtons`(5), 선택 `suspectButtonLabels`, `portraitImage`, `nameText`·`profileText`·`relationsText`, 선택 `emptyText`, `notebookManager`, `tabIndex`(−1 로 두면 자동 탐색). `serverBaseUrl` 은 `ChatManager`·`RoundState` 와 같은 값. **`profileText` 는 긴 문장이 온다 — Auto Size 나 스크롤 확보.** 모양은 방 탭 상세보기와 맞춘다
3. **슬롯 초상화** — 선택 창 슬롯 5개의 `Image` 는 **비워 두고** 정사각(512×512 비율)으로 크기·위치만 맞춘다. 스프라이트는 `SuspectSelectRoundGate` 가 런타임에 넣는다. 슬롯 안 초상화 오브젝트 이름이 `Image` 가 아니면 `SuspectSelectRoundGate.portraitImageName` 을 그 이름으로 맞춘다
4. **`leave_Button` 끄기** — 슬롯 인스턴스 5개에서만 끈다(프리팹 원본 무수정)

## 4. Play Mode 확인

| # | 확인 | 기대 |
|---|---|---|
| 1 | Play → 심문석 착석 → 선택 창 | 슬롯 5개에 각자 사진이 보인다 |
| 2 | 한 용의자의 이번 라운드 질문을 다 쓰고 선택 창 | 그 슬롯이 회색이 되고 **사진도 함께 흐려진다**, 버튼은 눌리지 않는다 |
| 3 | 수첩(Tab) → 용의자 탭 | 5명 목록, 고르면 사진·이름·프로필·관계가 나온다. 처음엔 첫 번째 용의자 |
| 4 | 기존 방 탭 | 메모와 증거 목록이 그대로다(메모 키가 밀리지 않았다) |
| 5 | 수첩을 닫았다 다시 열기 | 마지막으로 보던 용의자가 유지된다 |
| 6 | 서버를 잠깐 막고 수첩 용의자 탭 열기(선택) | "용의자 정보를 불러오지 못했습니다." 안내, 다시 열면 재시도 |
| 7 | 콘솔 | 에러 0 |

사진을 다시 찍었으면 **Play 를 재시작**한다(스프라이트를 캐시한다).

## 5. 보고서

- 머지 해시(PR #231, 씬 PR 번호·사용자 머지 해시), 2장 촬영 결과(쓴 메뉴·`완료 N/5`·눈으로 본 소감·D3 해당 여부), 3장 실제 배치(오브젝트 이름·부모·연결 필드·탭 인덱스), 4장 결과 표, 콘솔 에러 수, `git diff --stat origin/main...` 범위
- `## 문서 영향`: `201_common.md` 3장 통합 씬 표(수첩 용의자 탭·`SuspectNotebookTab`, 슬롯 `Image`·`leave_Button` 끔), `202_interrogation.md` 스크립트 표(`SuspectNotebookTab`, `SuspectSelectRoundGate` 초상화 주입, 에디터 도구), `203_suspect_items.md`(슬롯 사진·`leave_Button`), `SUMMARY.md` 한 줄

## 6. 정리

- 워크트리: 이번 라운드의 S2·S3 칩 워크트리(세션은 브레인이 보관). `git status` 로 커밋 안 된 파일이 없는지 확인 뒤 `git worktree remove`, 거부되면 경로만 보고(긴 경로는 `\\?\`)
- 원격 `feat/suspect-portraits`(1장 4). 원격 `docs/s3-suspect-portraits` 는 브레인이 이미 삭제
- 통합 브랜치는 사용자 머지 뒤 `main` 복귀·`git pull --ff-only`·로컬 브랜치 삭제
- 브레인에 결과 전송(머지 해시, 2·4장 판정, D3 판단 근거, 정리, 문서 영향)

## 7. 이번 통합에서 하지 않는 것

- 폰트 에셋(TMP 동적 아틀라스) 정리 — 별도 과제(사용자와 논의 중). 이번 커밋에 폰트 에셋이 섞이면 **뺀다**
- 한지호 PR #228 계열·수첩 커서 4줄 — 팀원 몫
- 지목 UI(UNITY-71)와 `SuspectNotebookTab.OpenFor` 연결
