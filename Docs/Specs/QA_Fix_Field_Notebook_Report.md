---
task: UNITY-271
role: S2
---
# 명세: QA 수정 나 — 방 시간 끝 페이드 이동·현장 진입 안내·수첩 지금 방 탭·감정 보고서 아이콘

- 작성: `[브레인] 발표 마감 (10-20 인계)`, 2026-10-20. **상태: 확정**(⚠ 는 제안값)
- Jira **UNITY-271**. 근거: 관통 QA 보고 `Reviews/2026-10-21_FullQA.md` 4장 F13·F12·F3·F7. 사용자 결정은 체크리스트 `Planning/남은작업_2026-10-27.md` C "QA 수정"·결정 기록 10-20
- **빌드 프리즈 중이다** — 버그 수정이다. 적힌 범위만 고치고 리팩터링·정리를 끼워 넣지 않는다
- 범위(코드만): `Assets/Jeong/Scripts/` 의 `FieldRoomTimer.cs`·`NotebookToggle.cs`·`ForensicsReportPanel.cs`(필요하면 진입 안내용 작은 새 Jeong 컴포넌트 하나), `Assets/Sleepyeon/SourceCode/HelperDialogueTrigger.cs`(팀원 폴더 — 편집 때 권한 확인이 뜬다, `CLAUDE.md` 3-1. 발표 전까지 요청·알림 없이 우리가 고친다), S2 보고서. **씬·프리팹은 건드리지 않는다** — 값은 통합 몫(5장)
- 같은 라운드의 **UNITY-270**(`Specs/QA_Fix_Flow_Ending.md`)은 `EndingPlayer`·`RoundBreakPanel`·`DemoSkip`·`ChatManager`·`ItemSlot`·`Server/index.js` 를 고친다. 그 파일들은 건드리지 않는다

## 1. F13 — 방 2분이 끝나면 문 닫고 문 앞으로 페이드 이동 (사용자 결정 2026-10-20, UNITY-258 결정을 바꿈)

- 지금(`Specs/Field_Room_Door.md` 4-3): 시간 끝 → `EndRoom`(388~407)의 문 있는 방 분기(400~406)가 `Ended` + `door.Open()` + "문으로 나가세요" 알림. 걸어 나가면 닫히고 `Spent`
- 바꾼다: **시간이 끝나면 문 유무와 상관없이 기존 페이드 경로** `BeginRoomEnd` → `TryStartRoomEnd`(`ScreenFader.FadeOutIn`) → `ApplyRoomEnd` 로 간다
  - 검은 순간(`ApplyRoomEnd`): 마지막 방이면 지금처럼 `RequestZone(Interrogation)`. 아니면 `MovePlayer(room.exitPoint)` → 문이 있으면 `door.Close(true)`·`SetEarlyExitAllowed(false)` → 상태 `Spent`. 문 있는 방은 `doorBlocker` 를 켜지 않는다(닫힌 문이 막는다). 알림은 `roomEndedFormat`("{0} 조사 시간이 끝났습니다")
  - `exitPoint` 다섯은 `Field.prefab` 에 이미 연결돼 있다(문 앞 복도, 복도 쪽을 봄 — UNITY-97)
  - 페이드가 시작되고 검은 순간까지(약 0.4초) 증거 줍기·가구 조작이 되지 않게 막는다 — 지금 `InteractionLocked`(113)는 `endingIndex<0` 조건이라 이 구간을 막지 않는다. 그 조건에 페이드 중(`endingIndex>=0`)을 더한다
- **일찍 나가기(E 두 번)는 그대로**(브레인 판단) — 사용자가 고른 동작이라 문이 열리고 걸어 나간다. `EndRoom` 의 `early` 분기·`roomLeftFormat`·`Ended`·`InteractionLocked` 의 Ended 처리는 남긴다
- `roomEndedDoorFormat`(89)은 쓰이지 않게 된다 — 필드는 지우지 않고 툴팁에 "쓰지 않음(2026-10-20)"
- 툴팁(29·32·35)·클래스 주석(11~13)을 새 동작에 맞게 고친다
- 확인(보고서에): `exitPoint` 위치가 복도 쪽으로 열리는 문짝 자리와 겹치는지 텍스트로 보고, 겹칠 위험이 있으면 고치지 말고 적는다(통합이 Play 로 본다)

## 2. F12 — 현장 진입 안내를 바로 띄우고 그동안 입력 막기 (사용자 요청)

- 지금: `Field.prefab` `FieldEntryGuide` 의 `HelperDialogueTrigger` 는 트리거 진입식이고, 트리거 상자가 시작 자리 바로 앞이라 첫 걸음을 떼야 뜬다(QA 2초 차이). 공개 시작 메서드가 없다
- 고친다:
  1. `HelperDialogueTrigger.cs` 에 **공개 메서드 하나** `TriggerNow()` — `OnTriggerEnter` 의 Player 확인 뒤 본문(`hasTriggered` 확인·설정 → timeScale 0 → `FreezePlayer(true)` → `ShowSequence`)을 그대로 쓴다. `OnTriggerEnter` 는 그 메서드를 부르게만 바꾼다(동작 같음). 다른 줄·인스펙터 필드는 바꾸지 않는다(`Specs/Helper_Dialogue_AssetGuard.md` 의 에셋 가드 유지)
  2. Jeong 쪽(`FieldRoomTimer.EnterField` 267~282 또는 작은 새 Jeong 컴포넌트): 현장 진입 순간(구역 전환의 검은 순간)부터 `UIFocus.Acquire` 로 입력을 막고, **페이드가 끝나면** 진입 안내의 `TriggerNow()` 를 부른 뒤 Release. 패턴은 `InterrogationGuide.TryOpenPending`(`InterrogationGuide.cs` 246~261)과 같다. 진입 안내 참조는 인스펙터 필드(`HelperDialogueTrigger entryGuide`) — 연결은 통합
  3. 같은 판에서 두 번 뜨지 않는다(`hasTriggered`). 이미 뜬 뒤 트리거 상자에 닿아도 다시 안 뜬다. 참조가 비어 있으면 지금처럼(트리거 진입식) 동작한다
- 진입 안내 문구(2번째 줄 "방에 들어가면 문이 닫히고, 2분이 지나야 열린다.")는 F13 과 맞지 않게 된다 — 씬 값이라 통합 몫(5장). S2 는 새 문구 제안을 보고서에 적는다 ⚠

## 3. F3 — Tab 으로 수첩을 열면 지금 방 탭 (사용자 요청)

- `NotebookToggle.Open()`(131~141) 한 곳만 고친다. 팀원 파일(`NotebookManager`·`RoomInventoryManager`)은 고치지 않는다
  - `OpenNotebook()` 뒤 `FieldRoomTimer.Instance?.CurrentRoomId` 를 읽는다. null(복도·심문실·현장 밖)이면 지금처럼
  - 값이 있으면 `RoomInventoryManager.roomContentMappings`(public)에서 그 roomId 의 `roomPageObject` → `Array.IndexOf(notebookManager.tabPages, 그것)` → `notebookManager.SwitchTab(i)` → `roomInventoryManager.OnClickTab(roomId)`. 탭 버튼을 누른 것과 같은 두 경로다. 인덱스를 코드에 박지 않는다
  - 못 찾으면(인덱스 −1 등) 아무것도 하지 않는다
- 탭 이름표 엇갈림(F2)은 씬 값이라 통합 1단계가 고친다. 그 전에는 강조 이름표가 틀려 보일 수 있다 — 보고서에 적기만

## 4. F7 — 국과수 감정 보고서에 아이템 이미지 (사용자 요청)

- `ForensicsReportPanel.cs` 에 선택 필드 `Image iconImage`. `Show(itemId)`(60~81)에서 `Resources.Load<Sprite>("ItemIcons/" + itemId)`(`ItemInventoryManager.cs:104` 와 같은 경로 규칙) — 있으면 넣고 켜고, 없거나 필드가 비면 숨긴다. `Show(string)` 시그니처는 그대로(`RoundBreakPanel.cs:751` 이 부른다)
- **모양(채팅 안내창처럼)은 씬 값이라 통합 몫**: 기준은 심문실 안내판 `GuideUI/GuideRoot/Card`(RoundedRect Sliced, 테두리 `#2E5877`·안 `#122536`, Pretendard Medium 굵은 제목). 아이콘 자리를 두고 `iconImage` 연결

## 5. 통합 몫 (S2 보고서 `## 인스펙터 연결` 에 적는다)

- F12: 진입 안내 참조 연결, 진입 안내 2번째 줄 문구(S2 제안 ⚠)
- F7: `RoundUI/BreakPanel/ForensicsReportPanel/Box` 를 안내판 카드 모양으로 + 아이콘 Image 연결
- 2층: 방 시간 끝 → 검은 화면 → 문 앞(문 닫힘)·다시 못 들어감, 마지막 방 → 심문실, 일찍 나가기 그대로 / 현장 들어서자마자 안내·그동안 이동 안 됨 / 방에서 Tab → 그 방 탭 / 감정 보고서 아이콘
- 3층: 페이드 이동 느낌, 보고서 모양

## 6. 테스트 (S2)

- 배치모드 컴파일 `error CS` 0(`CLAUDE.md` 6절 — 띄우기 전 C: 여유 확인)
- `git diff --stat origin/main` 이 1장~4장 파일 + S2 보고서뿐. `.unity`·`.prefab`·`.meta` 0(새 Jeong 컴포넌트를 만들면 그 `.cs`·`.meta` 는 된다), `Assets/Sleepyeon` 는 `HelperDialogueTrigger.cs` 하나
- 브랜치 `fix/qa-field-notebook-report`(origin/main 에서), 커밋 `[Fix] QA 수정 — 방 시간 끝 페이드 이동·진입 안내·수첩 탭·보고서 아이콘`, PR `--base main`(제목·브랜치에 작업 id 없음). `Assets/Sleepyeon` 이 섞이므로 **머지는 사용자**
- S2 보고서 `Docs/Reviews/2026-10-20_S2_QAFixFieldNotebookReport.md` — 항목별 고친 곳(파일:줄), `exitPoint` 확인, 진입 안내 새 문구 제안, 인스펙터 연결, `## 문서 영향`

## 7. 문서 영향 (예상 — 통합 보고서 PR 이 고친다)

- `Specs/Field_Room_Door.md` 2·4-3·4-5·5·6-1(시간 끝 = 페이드 이동), `204_rooms_notebook.md`(Tab 지금 방 탭, 진입 안내 즉시), `202_interrogation.md`(감정 보고서 아이콘)
