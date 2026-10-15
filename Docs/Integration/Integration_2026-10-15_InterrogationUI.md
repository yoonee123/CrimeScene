# 통합 지시: 심문실 UI — 안내판 6장·[기록]·[안내] 아이콘·기록 화면·지목 화면 (UNITY-259)

- 대상 브랜치:
  - **`feat/unity-259-interrogation-ui`** PR **#491** (검증 head `b0f6ad79e86221e2f1606336bf6c20305eb18d5c` — S3 통과 `8299408` 뒤 F2 재작업 커밋 `b0f6ad7`, S3 재확인 통과) — `Assets/Jeong/` 스크립트 둘(`InterrogationGuide` 신규·`RoundBreakPanel`)·아이콘 그림 둘 + S2 보고서(Claude 머지 — 사용자 채팅 승인)
  - → 머지 뒤 배치는 **`feat/interrogation-ui-scene`**(이 세션이 `origin/main` 에서 만든다)
- 작성: `[브레인] 발표 마감 (10-15 인계)`, 2026-10-15
- 명세 `Specs/Interrogation_Guide_Record.md` **6장**(통합 몫)·7장(안내판 문구 확정본), 기준 그림 `Specs/images/Interrogation_UI_Mockup.html` A·B·C(+ D)
- S2 보고서(PR 브랜치) `Reviews/2026-10-15_S2_InterrogationUI.md` **4장 통합 메모**·4-7 Play 참고, **S3 보고서(main, #499) `Reviews/2026-10-15_S3_InterrogationUI.md` 4장 통합 주의 10개** + 끝 절 "재확인 (F2, b0f6ad7)"(#503)
- Jira **UNITY-259**. 작업 보드: 착수 때 `INTEGRATION_READY`, 씬 PR 머지 뒤 `INTEGRATED`
- 성격: 코드 PR 머지 + `Main_Scene` 배치·꾸미기(에디터) + Play 확인 + 사용자 확인. 메인 트리에서, UnityMCP 인스턴스가 **CrimeScene** 인지 매번 확인(세션에 Unity 도구가 안 붙었으면 `http://127.0.0.1:8080/mcp` 에 JSON-RPC 직접)
- **착수 조건**: ① 259 VERIFIED ② 원격 head 가 위 해시 ③ 메인 트리가 비어 있다 — **로그인(257)·현장 방 문(258) 통합이 끝난 뒤**. 브레인이 알린다

## 0. 브레인 판단

- **미리보기 생략** — S2 는 스크립트만 바꿨고 아이콘·안내판·꾸민 화면은 이 통합이 씬에 놓아야 보인다. 사용자 확인은 4장 3층에서 한 번에
- **기록 화면은 ESC 로 닫지 않는다**(지금대로 X·[기록]으로만 — 2026-10-15 브레인 결정, 심문 중 ESC 돌려보내기와 겹치지 않게). 안내판은 ESC 로 닫힌다(코드)
- **S3 F1(안내판 4장 2줄 따옴표)**: 코드대로 `"증거: 이름"`(큰따옴표). 명세의 백틱은 마크다운 표기다(브레인 결정). 3층 문구 확인 때 사용자에게 보이고, 바꾸라 하면 씬의 `pages` 값으로 고친다
- **S3 F2(용의자 입장 중 연 기록 화면 뒤로 입력창 포커스가 돌아옴)**: S2 가 `RoundBreakPanel` 안에서 고쳤다(작은 재작업, S3 재확인). 3장 #5b 로 확인
- **L 키는 코드에서 없어졌다** — 씬의 `openKey: 108` 은 받을 필드가 없어 무시된다. 씬에서 지울 것 없음 — 이 컴포넌트를 연결하며 씬을 저장하면 `openKey: 108` 줄이 빠지고 새 필드 줄이 생긴다. 필드를 지운 결과라 잡음이 아니다(S3 4장 7)
- **지목 조건은 그대로**(1라운드 뒤에만). 서버·`RoundState` 무변경
- **남은 질문 세 곳 정리(대화창 통합 F4)**: 씬 값(숨김·글자 칸 연결)으로 되는 안을 **둘** 만들어 3층에서 사용자가 고른다 — 안 A(권장): 머리줄 부제에 질문 · 오른쪽 위 `SessionInfoText` 는 증거만(질문 글자 칸 숨김이 안 되면 그대로) · 왼쪽 위 상시 표시는 지금 코드 문구 그대로 / 안 B: 지금대로 세 곳. 코드가 있어야 되는 안이면 만들지 말고 브레인에
- 259 S2(`local_95f8cfae-…`)·S3 세션은 **통합 확인(3장·4장)이 끝날 때까지 보관하지 않는다**(사용자 결정) — 코드 머지 전에 `git worktree list` 로 `feat/unity-259-interrogation-ui` 를 잡은 워크트리가 없는지만 본다(있으면 브레인에 알리고 기다린다). 씬 PR 머지 전에 브레인에 보관 요청 → 회신 받고 진행

## 편집 허용 파일

- `Assets/Main/Main_Scene.unity` — 에디터로만. 위 오른쪽 아이콘 둘, 안내판(`GuideRoot`), 기록 화면·지목 화면 꾸미기와 `RoundBreakPanel` 새 필드 연결, `InterrogationGuide` 붙이기, `Inter_Manager.escapeBlockingPanels`, 디버깅 버튼 숨김, [돌려보내기] 머리줄로, 남은 질문 표시 정리(0장)
- `Assets/Jeong/Image/UI/Icon_Record.png.meta`·`Icon_Guide.png.meta` — **에디터 Import Settings 로만**(Sprite 설정, S2 4-1)
- `Docs/Reviews/<날짜>_Integration_InterrogationUI.md`

`.cs`·프리팹(대화창 말풍선 프리팹 셋 포함)·팀원 폴더·`Server/` 는 바꾸지 않는다. 새 프리팹도 만들지 않는다(씬 안 오브젝트로). 코드가 있어야 풀리는 것은 고치지 말고 모아서 브레인에.

## 1. 순서

1. `[통합]` 선언 → 착수 조건 셋 → `python C:/Users/User/.claude/hooks/task_guard.py set UNITY-259 INTEGRATION_READY --role integration`
2. 메인 트리 `main`·깨끗(MCP 줄 제외) → `git pull --ff-only origin main`
3. 범위 확인: `git diff --stat origin/main...origin/feat/unity-259-interrogation-ui` 가 S3 보고서 범위(스크립트 둘·아이콘 둘·`.meta`·S2 보고서)뿐인지
4. 브랜치 점유 확인(0장) → 채팅에 검증 결과 보고 → **사용자 채팅 승인 뒤** `gh pr merge 491 --merge --delete-branch --admin` → `git pull --ff-only origin main`
5. `git switch -c feat/interrogation-ui-scene` → 에디터 컴파일 에러 0 → 2장 → 3장 → 4장 → 5장

## 2. 배치 — 명세 6장 + S2 보고서 4장 그대로

색·모양은 대화창(255)과 같게: 남색 판 `#122536`·테두리 `#2E5877`·청록 `#2A7193`·지목 강조 `#C8893A`, `RoundedRect` 9-slice, Pretendard. **본문을 Pretendard Medium 으로 쓰면 그 SDF 에 `·` `—` `●` `○` `[` `]` `?` 가 있는지 먼저 본다**(S2 는 Black SDF 만 확인 — 없으면 Black 으로)

### 2-1. 아이콘 그림 설정 (S2 4-1)
- `Icon_Record.png`·`Icon_Guide.png`: Texture Type **Sprite (2D and UI)**, Single, Full Rect, Clamp, 압축 None 또는 High Quality

### 2-2. 위 오른쪽 아이콘 둘 (S2 4-2, 기준 그림 A)
- 칸 66×62 둥근 판 `#16304A`·테두리 `#2E5877`, 위 아이콘 약 22 px(Preserve Aspect) + 아래 글자 `기록`/`안내`. 심박수 판은 그 아래
- [기록] OnClick → `RoundBreakPanel.ToggleFromButton` / [안내] OnClick → `InterrogationGuide.Open`(int 0)
- 심문실 구역 루트 아래(심문실에서만 보임). **[기록]은 심문 중에도 눌려야 한다** — 대화창·용의자 선택 창보다 정렬 순서가 위인 캔버스에
- `blockedNoticeText`: 기록 화면 panel **밖**, 늘 보이는 캔버스의 아이콘 아래 한 줄

### 2-3. 안내판 (S2 4-3, 기준 그림 C)
- `InterrogationGuide` 는 `root` 의 **부모 쪽**(예: `RoundBreakPanel` 과 같은 늘 켜진 오브젝트)에. `root` 를 자기 자신으로 두지 않는다
- 구조는 S2 4-3 권장안(`GuideRoot` 반투명 막 → `Card` → Top·Title·Body·Bottom). 버튼 OnClick 은 비워 둔다(코드가 붙인다)
- **`Inter_Manager.escapeBlockingPanels` 에 `GuideRoot` 를 넣는다** — 빠뜨리면 용의자가 앉은 채 ESC 로 안내판을 닫을 때 돌려보내기도 나간다
- 정렬 순서: 기록 화면·수첩·감정서보다 위
- 가장 긴 장(2·4·5장)이 1280×720 에서 카드에 들어가는지 — 넘치면 글자 크기·카드 높이로(문구는 사용자 확정본이라 바꾸지 않는다)

### 2-4. 기록 화면 (S2 4-4, 기준 그림 B)
- 정렬 순서: **대화창보다 위**(심문 중에도 열려 위에 겹친다)
- 머리 `titleText` + `subtitleText`, 왼쪽 용의자 다섯(초상화 `suspectPortraits`·이름·쓴 질문 `suspectCountTexts` — **이름 TMP 를 쓴 질문 TMP 보다 먼저**), `suspectNames` = `한미녀, 채원장, 정기자, 장심사, 김백조`(`suspectIds` 순서 `beautiful, director, reporter, screening, swan` — 씬 값과 대조), `applyRowColors` 켬, **탭 버튼 Color Tint Disabled Color = 흰색**
- 가운데 `logHeaderText` + ScrollRect content = `logContent`. **말풍선은 `logContent`·`playerBubblePrefab`·`suspectBubblePrefab` 셋 다 연결해야 켜진다** — 하나라도 빠지면 경고 없이 `logText` 로 돌아간다(S3 4장 4)(VerticalLayout·ContentSizeFitter — 대화창 content 와 같게), 말풍선 프리팹 셋 ← `ChatBubble_Player`·`ChatBubble_Suspect`·`ChatBubble_System`
- 오른쪽 국과수 목록(기존 필드 그대로 옮김) + 정적 안내 "감정된 증거는 수첩 설명이 바뀌어요"
- 아래 줄 `restartButton`(작게 왼쪽)·`accuseButton`(테두리 `#C8893A`)·`nextRoundButton`(청록)

### 2-5. 지목 화면 (S2 4-5, D)
- 카드 다섯: 버튼 Image RoundedRect Sliced **Fill Center 끔**(테두리만), `applyAccuseColors` 켬, 초상화 `accusePortraits`·이름 `accuseNameTexts`. 확인 문구·결과·엔딩 흐름은 그대로

### 2-6. 위쪽 정리 (명세 6장)
- **디버깅 버튼 숨김**: 화면 위쪽에 보이는 디버깅·검증용 버튼을 찾아 **목록(경로)으로 적고** `SetActive(false)`(지우지 않음). 녹화 도구(`DemoSkip`, 키)는 버튼이 아니므로 건드리지 않는다
- **[돌려보내기]** → 대화창 머리줄(`InterUI/InterPanel/.../Header`) 오른쪽 끝. `Inter_UI` 참조는 그대로
- 상시 표시 `hudText` 는 위치 그대로(문구는 코드가 바꿨다)
- 남은 질문 세 곳 — 0장 안 A·B 를 만들어 둔다(3층에서 고름)

## 3. 2층 확인 (통합 혼자)

키를 넣을 수 없으면 메서드·검증 메뉴로 하고 그렇게 적는다. `/use` 금지, 실서버 상태를 바꿨으면 되돌린다.

| # | 확인 | 기대 |
|---|---|---|
| 1 | 현장 → 심문실 도착 | 페이드가 다 밝아진 뒤 안내판 1/6, 이전·다음·닫기·쪽 표시·쪽 점, 마지막 장 `닫기`, 열린 동안 이동·시점 막힘 |
| 2 | [안내] | 다시 1장부터 열림 |
| 3 | 다시 하기 → 심문실 도착 | 안내판이 다시 한 번. 같은 씬 두 번째 도착엔 안 뜸 |
| 4 | 용의자가 앉은 채 [기록] | 그 용의자 탭·지금 대화까지, 부제 `심문 중에는 기록만 볼 수 있습니다`, [지목하기]·[2라운드 시작]·[처음부터 다시] 안 보임, 입력창에 글자 안 들어감 → 닫으면 입력창에 커서, 대화 그대로 |
| 5 | 질문 보내자마자 [기록] | 답이 오면 기록 아래에 붙는다. 8번째 답 뒤 자동 돌려보내기 때 버튼이 돌아온다 |
| 5b | **용의자 입장 중** [기록] → 착석 뒤 키 입력·Enter (S3 F2) | 입력창에 글자가 안 들어가고 질문이 나가지 않는다. 닫으면 입력창에 커서 |
| 6 | **L 키** | 기록 화면이 열리지 않는다 |
| 7 | 수첩(Tab) 연 채 [기록] | 수첩이 닫히고 기록이 열린다 |
| 8 | 용의자가 앉은 채 [안내] → ESC | 안내판만 닫히고 용의자는 그대로(`escapeBlockingPanels`) |
| 9 | 탭·초상화·쓴 질문·말풍선·국과수 | 쉬는 시간 다섯 명 `질문 8/8`, 2라운드 중엔 쓴 수, 라운드 구분선 |
| 10 | 쉬는 시간 [2라운드 시작] / 1라운드 뒤 [지목하기] → 카드 초상화·강조 → 확인 → 결과 → 엔딩 | 지금처럼(지목은 1라운드 뒤에만) |
| 11 | 위쪽 | 디버깅 버튼 안 보임, [돌려보내기]가 머리줄에서 동작 |
| 12 | 심문실 밖 | 아이콘 안 보임 |
| 13 | 1280×720·1920×1080 | 안내판·기록·지목 화면 스크린샷, 글자 넘침 없음 |
| 14 | 콘솔 | 에러 0 |

스크린샷은 `Docs/Reviews/images/<날짜>_InterrogationUI/` 에.

## 4. 3층 — 사용자에게 "이것만 봐 주세요"

에디터를 띄워 두고 현장 → 심문실 도착부터 보게 한다(현장은 검증 메뉴로 건너뛰어도 된다 — 녹화 도구 F9 로 가도 그 씬 첫 도착이면 안내판이 뜬다, 의도대로).
1. **안내판** — 도착 때 뜨는 느낌, 카드 크기·글자 크기, 4장 증거 줄의 따옴표(F1)
2. **기록 화면·지목 화면** — 기준 그림 B·D 와 같아 보이는가, 아이콘 [기록]·[안내]
3. **남은 질문 표시** — 안 A(정리) / 안 B(지금대로) 중 고르기

씬 값·배치·글자 크기는 그 자리에서 고쳐 "사용자 확정값" 표에. 안내 문구는 사용자 확정본이라 바꾸려면 사용자에게 다시 묻는다. 코드가 필요한 요청은 모아서 브레인에 한 번에.

## 5. git

- 범위: `Main_Scene.unity`, 아이콘 `.meta` 둘. `Packages/*`·`.vscode/`·`ProjectSettings/` 는 담지 않는다. 씬 잡음(URP 조명 등)은 오브젝트 단위로 걸러 `git apply --cached`
- 커밋 `[Design] 심문실 UI — 안내판·[기록]·[안내] 아이콘·기록·지목 화면`, PR `--base main`. **PR 제목·브랜치에 작업 id 를 넣지 않는다**
- **보관 요청 — 씬 PR 머지 전에**(0장)
- `Assets/Main/` 이 섞이므로 **사용자 직접 머지**. 머지 뒤 `git switch main` → `git pull --ff-only origin main` → `task_guard.py set UNITY-259 INTEGRATED --role integration`

**차단**: 우회하지 말고 멈춰서 정확한 문구를 보고한다.

## 6. 보고서

`Docs/Reviews/<날짜>_Integration_InterrogationUI.md` — 머지한 PR 번호·해시, 놓은 오브젝트 경로·연결한 필드 표, 숨긴 디버깅 버튼 목록, 남은 질문 안 A·B 와 사용자 선택, 3장 표, 사용자 답·확정값, 스크린샷 경로.

`## 문서 영향`(S2·S3 보고서 끝 절을 확인해 적는다): `202_interrogation.md` 1장(`InterrogationGuide` 행 신규, `RoundBreakPanel` 행 — [기록] 아이콘·보기 전용·L 키 없음), 그림 목록(아이콘 둘), `201_common.md` 클래스 표, **`202_interrogation.md:21`**(`RoundBreakPanel` 행 "L 키로 언제든" → 위 [기록] 아이콘·심문 중 보기 전용, 필드 목록 `openKey` 삭제), **`201_common.md:71`**("…닫기·L 키가 모두 잠긴다" → "…닫기·[기록]"), **`100_game_design.md` 조작 표(기록·안내 아이콘, L 키 없음)**, `SUMMARY.md` 심문실 UI, `Planning/남은작업_2026-10-27.md` A-5.

Jira 반영용: **UNITY-259** — 완료 전이는 브레인.

## 7. 정리 (지우기 직전에 `git worktree list` 브랜치·`list_sessions` 열린 세션·커밋 안 된 파일 재확인. 어긋나면 지우지 않고 보고. 손으로 지우지 않는다 — 실패하면 `~/.claude/tools/find_worktree_procs.ps1 -Path <폴더>` 목록을 붙여 사용자에게 수동 삭제 요청)

| 대상 | 조건 |
|---|---|
| 259 S2·S3 의 워크트리(보관 때 앱이 정리 — 남았으면 그때 이름 확인), 로컬 브랜치 `feat/unity-259-interrogation-ui`·`docs/s3-interrogation-ui` | 세션 보관 뒤 |
| 원격 `feat/interrogation-ui-scene` | 머지 때 삭제 |
| 로그인 통합(257)의 워크트리 `xenodochial-cohen-3c92c0`(세션 보관됨, HEAD `a5a539d` 는 main 에 있음) | 그때 `list_sessions` 에 그 폴더를 cwd 로 쓰는 열린 세션이 없을 때 |
| 259 S3 워크트리의 임시 파일 `Assets/S3Tmp/`·`Assets/S3Tmp.meta`(추적 안 됨, `.meta` 삭제는 deny) | 사용자에게 수동 삭제를 부탁한다(이미 지웠으면 생략) — 남아 있으면 워크트리 제거가 실패한다 |

**지우지 않는 것**: 이 세션의 cwd, 브레인 워크트리(`brain-presentation-1015`), 아직 열린 다른 세션의 cwd — 앱이 보관된 폴더를 새 세션에 다시 배정한다. 이름이 아니라 그때의 `list_sessions` cwd 로 판단한다.
