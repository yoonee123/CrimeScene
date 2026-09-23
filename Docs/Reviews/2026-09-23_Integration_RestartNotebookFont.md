# 통합 보고: 다시 하기 버튼 · 수첩 용의자 탭 배치 · 폰트 정적화 (UNITY-223·224·225)

- 세션: `[통합] 재시작 버튼·수첩 목록·폰트`, 2026-09-23
- 입력: `Docs/Integration/Integration_2026-09-23_RestartNotebookFont.md`
- 근거: `Docs/Specs/Game_Restart_Button.md`, `Docs/Specs/Suspect_Notebook_Layout.md`, `Docs/Specs/Font_Atlas_Static.md`, `Docs/Reviews/2026-09-23_S2_RestartButton.md`, `2026-09-23_S3_RestartButton.md`, `2026-09-23_S2_NotebookSuspectList.md`, `2026-09-23_S3_NotebookSuspectList.md`
- 결과: **씬·폰트 통합 완료, PR #255 사용자 머지 대기.** 5장 확인 12항목 중 11개 통과, 10번(선택) 미실시. 새 결함 1건(경미, 코드 — 6장)

## 1. 머지한 것

| PR | 내용 | 머지 |
|---|---|---|
| #249 | 다시 하기 버튼 (`GameRestart`·`RoundBreakPanel`, head `43a42c6`) | `543f9bf` — **사용자**(통합 세션 착수 시점에 이미 머지됨) |
| #252 | 수첩 용의자 목록 썸네일·요약 (`SuspectNotebookTab`, head `33ee545`) | `5215bda` — **사용자**(같음) |
| #255 | 씬 연결 + 폰트 Static (`feat/unity-223-225-ui`, 커밋 `7452d74` 폰트 단독 · `db95f9c` 씬) | 사용자 머지 대기 (`Assets/Main` 포함) |

- 지시서 1장 3("사용자 '머지' 승인 뒤 통합이 머지")은 사용자가 직접 머지해 **통합이 한 머지는 없다.** 두 PR 의 head 가 지시서 해시와 같고, 범위가 지시서 1장 2 그대로임(`Assets/Jeong/Scripts/` + `Docs/Reviews/`, 서버·씬 변경 없음)을 머지 전 상태에서 확인했다
- #255 범위(`git diff --stat origin/main...`): `Assets/Main/Main_Scene.unity`, `Assets/Jeong/Font/PRETENDARD-BLACK SDF.asset`, `Assets/etc/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF - Fallback.asset` — 3 files, +5808 −2172
- 씬 diff 는 fileID 단위로 비교했다: 기존 문서 중 바뀐 것 9개(`RoundBreakPanel` 필드 7개, `GameManager`·`BreakPanel`·`Suspects_Page`·`Tabs_` 자식 목록, `SuspectNotebookTab` 필드, `NotebookManager.tabButtons[5]`, `Portrait`·`Empty_Text` 위치), 추가 200·제거 66(옛 `Suspect_Button_0~4`·텍스트 3개·옛 탭 버튼). **잡음 없음**

## 2. 씬 — 다시 하기 버튼 (UNITY-223)

| 오브젝트 | 부모 | 만든 방법 | 연결 |
|---|---|---|---|
| `GameRestart` (`GameRestart`) | `GameManager` (`RoundState` 바로 뒤) | 새로 | `RoundBreakPanel.gameRestart` |
| `RestartButton` "처음부터 다시" | `RoundUI/BreakPanel` (`CloseButton` 뒤, 아래쪽 x=640) | `CloseButton` 복제 | `restartButton` |
| `RestartConfirmPanel` (**꺼진 채 저장**) | `RoundUI/BreakPanel` (`AccusePanel` 뒤) | `AccusePanel` 복제 후 지목 자식 삭제 | `restartConfirmPanel` |
| └ `RestartConfirmText` | 위 패널 | `ConfirmText` | `restartConfirmText` |
| └ `RestartConfirmButton` "다시 시작" | 위 패널 | `ConfirmButton` | `restartConfirmButton` |
| └ `RestartCancelButton` "취소" | 위 패널 | `CancelButton` | `restartCancelButton` |
| `RestartStatusText` | `RoundUI/BreakPanel` (맨 뒤 — 확인 화면 위에 보이게, y=30) | `StatusText` 복제 | `restartStatusText` |

- 복제한 버튼의 `onClick` 은 비웠다(원본도 영구 리스너 0개 — 코드가 `Awake` 에서 붙인다)
- `GameRestart.suspectIds` = `beautiful, director, reporter, screening, swan` (5칸 다 참), `serverBaseUrl` = `http://15.165.65.99:3000` — `ChatManager`·`RoundState`·`RoundBreakPanel` 과 같음

## 3. 씬 — 수첩 용의자 탭 (UNITY-224)

`Noteebook_Canvas/Panel/Suspects_Page` 를 다시 짰다. 배치 좌표는 Play 에서 방 탭을 화면으로 찍어 맞췄다(텍스트로 판단하지 않음).

| 자리 | 오브젝트 | 만든 방법 | `SuspectNotebookTab` 필드 |
|---|---|---|---|
| 왼쪽 위 중앙 | `Portrait` (140×140, `preserveAspect`) | 기존 이동 | `portraitImage` |
| 왼쪽 아래 | `Suspects_Card/Card_Bg` | 방 탭 `Waiting room_Page/Item Details (2)` 복제(**화면에 실제 보이는 상세 카드**. `…_View Details` 는 꺼져 있는 다른 것) | — |
| └ | `Name_Text` (굵게) · `Profile_Text` · `Relations_Text` | 카드 안 제목·설명 TMP, 관계는 설명 복제. 여백(margin) 0, `상세보기` 버튼 삭제 | `nameText`·`profileText`·`relationsText` |
| 오른쪽 위 | `Suspects_Header` "용의자" | 방 탭 `…_ITEMS` 복제 | — |
| 오른쪽 | `Suspects_Scroll View/Viewport/Content/Suspect_Row_0~4` | 방 탭 `…_Scroll View` 복제, `Item0` 을 5줄로 | 아래 |
| └ 줄 | 루트 `Button`(대상 그래픽 `Row_Bg`) · **`Row_Thumb`(썸네일 전용 Image)** · `Row_Name` · `Row_Subtitle` | | `suspectButtons`·`suspectButtonIcons`·`suspectButtonLabels`·`subtitleTexts` (0~4, 위→아래) |
| 오른쪽 가운데 | `Empty_Text` | 기존 이동(157, −10) | `emptyText` |

**탭 버튼.** 방 탭 버튼 5개는 투명하고, 탭 모양은 수첩 배경 그림(`Sleepyeon/Image/note lmage`)에 **5개만 그려져 있다.** 그래서 버튼을 복제해도 `용의자` 뒤에 배경이 생기지 않는다. 새 에셋 없이 같은 모양을 내려고 `Tabs_/Press Room` 을 복제한 새 `Suspects` 버튼 안에 `TabBg`(`RectMask2D`) → `NoteSprite`(같은 수첩 스프라이트, 가로 +207 이동)를 넣어 **프레스 룸 탭 그림을 잘라 보이게** 했다. 옛 `Suspects` 버튼의 `onClick` 인자(`RoomInventoryManager.OnClickTab("room_keep")`)는 새 버튼에 그대로 옮겼고, `NotebookManager.tabButtons[5]` 를 새 버튼으로 바꾼 뒤 옛 버튼을 지웠다. 선택되지 않은 탭 글자는 다른 탭처럼 흐려진다(`SwitchTab` 의 알파 처리).

선택된 줄 강조: 방 탭에 같은 방식이 없어 두지 않았다(명세 4-4 ⚠ 다음 라운드).

## 4. 폰트 (UNITY-225)

**다시 굽지 않았다 — 기존 글리프를 그대로 두고 Static 으로 바꿨다.** 재보니 `PRETENDARD-BLACK SDF` 는 이미 **한글 11,172자 전체** + ASCII + 기호 526자(총 11,698자)를 4096×4096 한 장에 담고 있었다(샘플링 30pt, 패딩 5, SDFAA). 명세의 한글 상용 2350자는 전부 이 안에 있다. 2350자로 다시 구우면 아틀라스 크기(4096)는 같은 채 글자만 줄어 손해이므로, 명세 2-3 ⚠(크기·샘플링은 통합이 실측해 정함)의 재량으로 판단했다. **브레인 확인이 필요하면 되돌릴 수 있다**(폰트 커밋 `7452d74` 단독).

| 에셋 | 전 | 후 |
|---|---|---|
| `PRETENDARD-BLACK SDF` | Dynamic, 11,698자 | **Static, 11,712자** — 빠져 있던 `° × ÷ 〈 〉 《 》 「 」 『 』 【 】 ％` 14자 추가. `◎` 는 원본 `.otf` 에 없어 못 넣음 |
| `LiberationSans SDF - Fallback` | Dynamic, 1자 | Static, 1자 |

- 아틀라스 설정: 4096×4096 **한 장**, 30pt, Multi Atlas **끔**(필요 없음). GUID 유지
- 방법: 에디터 스크립트로 `TryAddCharacters`(Dynamic 상태에서) → `atlasPopulationMode = Static` → 저장. Font Asset Creator 로 새로 굽지 않았다
- Static 전환 시 `m_SourceFontFile` 런타임 참조가 비워지는 것은 TMP 정상 동작이다(`m_SourceFontFile_EditorRef` 는 유지 → 나중에 Dynamic 으로 돌려 글자를 더할 수 있다)
- `TMP Settings` 는 건드리지 않았다

## 5. Play 확인

실행 방식: 메인 트리 에디터(MCP)에서 Play, 수첩·패널·버튼은 **메서드·`onClick.Invoke()` 로 구동**했다(백그라운드 에디터라 키 입력 불가). 확인은 화면 캡처와 상태 읽기.

| # | 항목 | 결과 |
|---|---|---|
| 1 | Play(심문 1회·수첩·현장 증거 획득) 뒤 `git status` 에 폰트 에셋 없음 | **통과** — Play 4회 뒤에도 폰트 파일 변경 0 |
| 2 | 네모(□) 깨짐 없음, TMP `not found` 경고 없음 | **통과** — 용의자 대사 1건(`18시 30분부터 채원장님께…`)·화면의 모든 Pretendard 텍스트를 `HasCharacters` 로 검사해 누락 0, 경고 0 |
| 3 | `용의자` 탭 버튼이 다른 탭과 같은 모양, 누르면 전환 | **통과** |
| 4 | 왼쪽 위 초상화·왼쪽 아래 카드, 오른쪽 5줄(썸네일·이름·요약 `미인대회 참가자(경기 진)` 등) | **통과** (화면 확인) |
| 5 | 다른 용의자 누르면 왼쪽 전환, 닫았다 열면 유지 | **통과** — 3번째 줄 → `정기자`, 재오픈 뒤 `정기자`·`selectedIndex 2` |
| 6 | 방 탭 5개 아이템·메모·상세보기 그대로 | **통과** (짐 보관소 화면 확인) |
| 7 | 심문·증거 뒤 초기화 → 재로드 후 `round 1 · 40`, "0번 심문", 회색 없음, 큐브 복구, 수첩 초기화 | **통과** — 초기화 전 서버 `31`·한미녀 질문 0, 증거 2개 획득(`stocking`·`hong_notebook`, 큐브 꺼짐). 후 `round 1 · 40`·기록 0·획득 0, 슬롯 5개 `* 0번 심문한 용의자`·전부 활성, 두 큐브 다시 켜짐, 수첩 선택 0 |
| 8 | 초기화 중 "다시 시작"·"취소"·닫기·L 무효 | **통과** — 요청 중 `restartInFlight=true`, 네 버튼 `interactable=false`, 취소·`Close()` 호출해도 패널 그대로. L 은 코드 경로(`Update` 가 `restartInFlight` 면 닫지 않음)로 확인 |
| 9 | 서버 막힘 → 최대 10초 뒤 실패 문구·잠금 해제 → 다시 눌러 복구 | **통과** — 런타임에서만 `GameRestart` 주소를 닿지 않는 곳으로 바꿔 재현(씬 저장 안 함). 약 10초 뒤 `초기화에 실패했습니다. 서버 연결을 확인하고 다시 시도하세요.`, 확인 화면 유지·버튼 활성. 주소를 되돌리고 같은 "다시 시작" → 초기화·재로드 성공 |
| 10 | (선택) 2라운드 요청 중 초기화 | **미실시** — 휴식 단계까지 질문 40개를 써야 해 생략. S2 수정 `43a42c6` 은 브레인이 diff 로 확인함 |
| 11 | 재로드 뒤 `AudioManager` 등 중복·BGM 겹침 없음 | **통과** — 재로드 3회 뒤에도 `AudioManager` 1개(DontDestroyOnLoad), 재생 중 소리는 환경음 1개. 이 씬의 시작 구역이 `Interrogation` 이라 오프닝 소리는 애초에 재생 경로가 없다 |
| 12 | 콘솔 에러 0 | **통과(게임 코드 0)** — 에러 10건은 전부 MCP 스크린샷 도구(`ScreenshotUtility.cs:197`, "PlayerLoop called recursively")로 내 캡처가 낸 것. 경고는 9번 재현에서 의도한 `GameRestart` 2건뿐. S3 D1(배열 길이 불일치) 경고 사라짐 |

- 확인 뒤 서버는 다시 하기로 한 번 더 초기화해 깨끗한 상태로 두었다(`round 1 · 40`, 기록 0, 획득 0)

## 6. 새 결함 (경미, 코드 — 통합은 고치지 않음)

**D-A. 에디터에서 Play 진입 직후 처음 여는 용의자 탭이 비어 있다.**

- 파일: `Assets/Jeong/Scripts/SuspectNotebookTab.cs:67`(`private List<SuspectRow> suspects;`)·`:96`(`if (suspects != null)`)
- 원인: 에디터가 Play 진입 때 도메인 리로드로 스크립트 상태를 직렬화했다 되살리면서 private `List` 를 **null 대신 빈 리스트**로 복원한다. `OnEnable` 은 `suspects != null` 이면 "이미 받았다"로 보고 조회를 건너뛰어, 목록·카드가 빈 채로 남는다
- 실측: 첫 Play 에서 `suspects.Count == 0`·`fetchRoutine == null`, `Refresh()` 를 부르면 바로 채워짐. **다시 하기로 씬을 재로드한 뒤에는(도메인 리로드 없음) `Refresh` 없이 정상.** 빌드에서는 생기지 않을 것으로 본다(도메인 리로드 직렬화가 없음) — 빌드 실측은 안 함
- 영향: 에디터 시연·테스트 때 첫 열기에서 빈 탭. 발표를 에디터에서 한다면 보인다
- 권고(한 줄): 필드에 `[System.NonSerialized]` 를 붙이거나, 검사를 `suspects != null && suspects.Count > 0` 으로. 브레인 판단

## 7. 정리

- 작업 보드: `UNITY-223`·`UNITY-224` `INTEGRATION_READY` → 이 보고서 뒤 `INTEGRATED`(코드 PR #249·#252 머지 완료 기준. 씬 PR #255 는 사용자 머지 대기 — 초상화 라운드와 같은 방식). `UNITY-225` 는 보드에 없음(Jira 는 브레인)
- 이번 라운드 칩 세션 5개 — 워크트리 모두 미커밋 파일 없음, 결과물은 전부 `origin/main` 에 포함:

| 세션 | 워크트리 | 브랜치 |
|---|---|---|
| `[S2] 처음부터 다시 하기 버튼` | `zen-morse-94a47f` | `feat/restart-button` (`bb7bd6a`) |
| `[S2] 다시 하기 버튼 S3 결함 수정` | `agitated-faraday-405c8a` | detached `43a42c6` |
| `[S3] PR #249 처음부터 다시 하기 버튼 검증` | `confident-nightingale-69113f` | `docs/s3-restart-button` (로컬만) |
| `[S2] 수첩 용의자 탭 목록 썸네일·요약` | `intelligent-franklin-43877e` | `feat/notebook-suspect-list` |
| `[S3] 수첩 용의자 목록 검증` | `elated-ramanujan-0b2589` | `docs/s3-notebook-list` (로컬만) |

- 세션 보관은 브레인에 요청했다. 워크트리·브랜치 삭제 결과는 브레인 회신 뒤 이 절 아래에 덧붙이지 않고 브레인 전송 메시지로 보고한다(보고서는 시점 기록)
- 원격 `feat/restart-button`·`feat/notebook-suspect-list` 는 워크트리를 치운 뒤 삭제한다
- 통합 브랜치 `feat/unity-223-225-ui` 는 PR #255 사용자 머지 뒤 `main` 복귀·`pull --ff-only`·로컬 삭제. 이 보고서의 docs 워크트리 `docs-integ-restart` 는 이 세션이 쓰므로 다음 라운드 정리 목록으로
- 브레인 워크트리 `docs-portraits` 는 남긴다

## 8. Jira (5단계)

Jira 세션이 없어 여기 적는다 — 브레인이 전달한다.

- **UNITY-223**: 코드 PR #249 머지(`543f9bf`), 씬 PR #255 사용자 머지 대기. 근거 이 보고서 5장 7~9·11
- **UNITY-224**: 코드 PR #252 머지(`5215bda`), 씬 PR #255 사용자 머지 대기. 근거 5장 3~6. 후속 결함 D-A(6장)
- **UNITY-225**: 폰트 Static 커밋 `7452d74`(PR #255). 근거 4장·5장 1~2

## 문서 영향

- `Docs/201_common.md` 3장(통합 씬 구성): `GameManager/GameRestart` 추가, `RoundUI/BreakPanel` 에 `RestartButton`·`RestartConfirmPanel`·`RestartStatusText`, 수첩 `Suspects_Page` 가 왼쪽 초상화+카드 / 오른쪽 스크롤 목록 구조로 바뀜, 용의자 탭 버튼 배경은 `TabBg`(수첩 스프라이트 마스크)
- `Docs/201_common.md` 코딩·에셋 규약: **"TMP 폰트는 Static. 새 글자가 필요하면 같은 에셋을 잠시 Dynamic 으로 두고 글자를 더하거나(Font Asset Creator 로 같은 에셋에 다시 굽고) Static 으로 되돌린 뒤, 폰트 에셋만 단독 커밋"** 추가. 현재 Pretendard 는 한글 11,172자 전체 포함이라 한글은 추가가 필요 없다는 사실도
- `Docs/202_interrogation.md` 스크립트 표: `GameRestart`(상시, `GameManager` 자식), `SuspectNotebookTab` 의 썸네일(`suspectButtonIcons`)·요약(`subtitleTexts`)
- `Docs/204_rooms_notebook.md`: 용의자 탭이 방 탭과 같은 얼개(목록·상세 카드 복제)이며, 탭 모양은 배경 그림에 5개만 그려져 있어 6번째는 마스크로 붙였다는 점
- `Docs/SUMMARY.md`: 다시 하기 버튼·수첩 용의자 탭 배치·폰트 Static 반영
- `Docs/Specs/Font_Atlas_Static.md` 1장 표·2장: "지금 11,172자 전체가 이미 구워져 있음", 결정 2(2350자 재굽기)는 실제로는 "기존 유지 + Static" 으로 갔음 — 브레인이 채택하면 명세 정정
