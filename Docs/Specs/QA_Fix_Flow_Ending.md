---
task: UNITY-270
role: S2
---
# 명세: QA 수정 가 — 엔딩·지목·[기록] R·아이템 선택·오프닝 F9·인벤토리 순서

- 작성: `[브레인] 발표 마감 (10-20 인계)`, 2026-10-20. **상태: 확정**(⚠ 는 제안값)
- Jira **UNITY-270**. 근거: 관통 QA 보고 `Reviews/2026-10-21_FullQA.md` 4장 F9·F10·F11·F14·F16·F19·F1. 사용자 결정은 체크리스트 `Planning/남은작업_2026-10-27.md` C "QA 수정"(2026-10-20)
- **빌드 프리즈 중이다** — 새 기능이 아니라 버그 수정이다. 각 항목은 적힌 범위만 고치고 리팩터링·정리를 끼워 넣지 않는다
- 범위(코드만): `Assets/Jeong/Scripts/` 의 `EndingPlayer.cs`·`RoundBreakPanel.cs`·`DemoSkip.cs`·`ChatManager.cs`, `Assets/Jiho/Scripts/ItemSlot.cs`(팀원 폴더 — 편집 때 권한 확인이 뜬다, `CLAUDE.md` 3-1. 발표 전까지 요청·알림 없이 우리가 고친다), `Server/index.js`(+ 테스트), S2 보고서. **씬·프리팹은 건드리지 않는다** — 씬 값은 통합 몫(8장)
- 같은 라운드의 **UNITY-271**(`Specs/QA_Fix_Field_Notebook_Report.md`)은 `FieldRoomTimer`·`NotebookToggle`·`ForensicsReportPanel`·`HelperDialogueTrigger` 를 고친다. 그 파일들은 건드리지 않는다

## 1. F9 — 엔딩 영상 시작 때 앵커가 보이고 두 번 깜빡임

- 지금: `EndingPlayer.PlayClip`(144~145줄)이 `Prepare()`(157줄) **전에** RawImage 를 켠다. `waitForFirstFrame` 로 준비 중 0번 프레임이 먼저 그려지고, Play 때 다시 그려지며 깜빡인다(추정). 엔딩 구역에는 카메라가 없다
- 고친다:
  1. `PlayClip` 에서 화면(`screen`)을 켜지 않는다(꺼 둔다)
  2. Play 뒤 **첫 프레임이 실제로 왔을 때** 화면을 켠다 — `sendFrameReadyEvents = true` + `frameReady` 구독(첫 호출에서 켜고 `sendFrameReadyEvents=false`·구독 해제), 또는 `started` 이벤트 뒤 한 프레임. 어느 쪽이든 `OnDisable` 에서 구독을 푼다
  3. **영상 파일 앞부분 자체**에 앵커 장면·깜빡임이 있으면(S2 가 `ffmpeg`·`ffprobe` 가 있으면 앞 2초 프레임을 뽑아 확인, 없으면 보고서에 "확인 못 함") 인스펙터 필드 `float startTimeSuccess`·`startTimeFail`(초, 기본 0)을 두고 Play 직전 `videoPlayer.time` 으로 건너뛴다. 값 ⚠ 는 S2 가 찾은 값을 보고서에 적고 기본값은 0 으로 둔다(통합이 씬에 넣는다)
- 영상 파일(`Assets/Jeong/Videos/*.mp4`)은 바꾸지 않는다

### 1-1. 재작업(2026-10-20 미리보기 피드백) — 성공 영상 가운데 깜빡임 건너뛰기

- 미리보기(통합): 첫 프레임 전 검은 화면은 됐다. 그러나 **성공 영상 파일 안**에서 3.4~4.0초에 밝아졌다가 4.08초에 검게 끊기고 다시 밝아진다. 사용자 결정: **3.8초 → 6.2초를 건너뛴다**. 가운데 자르기라 `startTime*` 로는 안 되고, 영상 편집 도구(ffmpeg)는 없다 → 코드로
- `EndingPlayer` 에 클립마다 건너뛸 구간 — 인스펙터 `skipFromSuccess`·`skipToSuccess`(초, 기본 0 = 건너뛰지 않음), 실패 영상도 같은 두 필드(기본 0). 재생 중 `videoPlayer.time >= skipFrom` 이면 한 번만 `videoPlayer.time = skipTo`. 넘기는 동안 화면이 검게 깜빡이지 않게 — 넘기기 전 마지막 프레임을 그대로 두고(화면을 끄지 않는다) 새 위치의 프레임이 오면 이어 간다. 그래도 깜빡이면 보고서에 적는다(통합 3층이 본다)
- 기본값은 코드에서 0, **씬 값 3.8·6.2 는 통합이 넣는다**(2단계). 실패 영상은 미리보기에서 보지 않았다 — 통합 2단계에서 보고 필요하면 그 두 값으로
- 건너뛴 만큼 영상이 짧아지므로 끝 처리(F10)는 지금처럼 `loopPointReached`

## 2. F10 — 영상이 끝나면 로그인 화면으로 (사용자 결정 2026-10-20: 다시 하기 버튼 없이)

- 지금: `Finish`(196~203) → `ShowAfterPanel`(205~218) '다시 하기' 판 → `GameRestart.RestartGame()`
- 고친다: 영상이 끝나거나 건너뛰면 **판을 띄우지 않고** 바로 로그인 씬으로 간다
  - `UIFocus.ReleaseAll()` → `SceneManager.LoadScene(loginSceneName)`. `loginSceneName` 은 인스펙터 필드, 기본 `"Login"`(Build Settings 0번 `Assets/Jiho/Login.unity`). 불러오기 전 `Application.CanStreamedLevelBeLoaded` 확인(`LoginSceneLoader.cs:188` 패턴), 실패하면 경고 로그 + 지금의 다시 하기(`GameRestart.RestartGame`)로 대체
  - 영상이 끝난 순간 화면이 하얗게·앵커로 남지 않게 화면을 먼저 끈다(검게). 페이드는 넣지 않아도 된다
  - 서버 초기화는 하지 않는다 — 로그인·GUEST 버튼이 `ServerGameReset` 으로 이미 한다
  - `ShowAfterPanel`·`OnClickRestart`·판 필드는 **지우지 않는다**(대체 경로·씬 참조). 판을 띄우는 호출만 바꾼다
- 위험(보고서에 적기만): `Assets/Yeonju/AudioManager.cs` 는 DontDestroyOnLoad 라 로그인 씬까지 남는다(엔딩 BGM 은 null). `ItemSlot.currentSelectedSlot` 정적 필드는 지금 다시 하기와 같은 위험도

## 3. F11 — '체포 성공'·'오인 체포' 문구 빼기 (사용자 결정)

- `RoundBreakPanel.cs` 1318~1331: 문구(1321)를 쓰지 않고 대기(1324 `accuseResultDelay`)도 없이 바로 `flow.RequestEnding(isKiller)`. 엔딩 구역이 없을 때의 대비(1331 닫기 버튼 다시 켜기)는 남긴다. 필드 `accuseResultText`·`accuseResultDelay` 는 지우지 않는다(씬 참조) — 주석으로 "쓰지 않음(2026-10-20)" 만

## 4. F14 — [기록] 단축키 R (사용자 결정)

- `RoundBreakPanel.Update` 에서 `Input.GetKeyDown(KeyCode.R)` 이고 **입력칸에 글자를 치는 중이 아니면** `ToggleFromButton()`. 옛 Input Manager 다
- 입력 중 판정은 `NotebookToggle.IsTypingInInputField()`(261~287, private)와 같은 방식 — EventSystem 의 선택 오브젝트에 `TMP_InputField`/`InputField` 가 `isFocused`. **`NotebookToggle.cs` 는 271 이 고치는 파일이라 건드리지 않는다** — `RoundBreakPanel` 안에 같은 private 함수를 둔다
- 앉아 있으면 채팅칸에 포커스가 돌아와 R 이 글자로 들어간다 — 그때는 무시가 맞다(아이콘을 마우스로 누를 수 있다)
- 주석 70~71·464 의 "열 수 있는 키는 없다" 를 R 로 고친다
- 아이콘의 `[R]` 표시는 씬 글자라 통합 몫(8장)

## 5. F16 — 돌려보낸 뒤 아이템 선택 표시가 남는데 첨부는 빠짐 (M3)

- 지금: `ChatManager.ClearSelectedItem`(516~528)은 ChatManager 쪽 상태만 지우고, `ItemSlot` 의 `isSelected`·정적 `currentSelectedSlot`(31)·`ItemInventoryManager` 안내 상자는 남는다. 다음에 다른 슬롯을 누르면 "중복 선택 불가" 가 뜬다
- 고친다:
  1. `ItemSlot.cs` 에 **공개 정적 함수 하나** `ClearSelection()` — `currentSelectedSlot` 이 있으면 그 `isSelected=false`, `currentSelectedSlot=null`, 인벤토리 안내 상자 숨기기(`ItemInventoryManager` 의 기존 `HideNotice` 를 그대로 부른다 — `ItemInventoryManager.cs` 는 고치지 않는다; private 이면 `ItemSlot` 이 원래 하던 숨기기 경로를 쓴다). **`chatManager.ClearSelectedItem` 을 다시 부르지 않는다**(되부름 금지). 그 밖의 `ItemSlot` 코드는 바꾸지 않는다
  2. `ChatManager.ClearSelectedItem` 끝에서 `ItemSlot.ClearSelection()`
- 결과: 돌려보내기·다음 용의자·전송 뒤·증거 거절 뒤 모두 선택이 함께 풀린다(이 다섯 호출 지점은 그대로)

## 6. F19 — 오프닝에서도 F9

- `DemoSkip.EndStage`(152~182)의 Field 분기 옆에 `zone == GameZone.Opening` 이면 `flow.GoField()`(`GameFlowManager.cs:180`)
- 확인(보고서에): `Assets/Yeonju/OpeningSequence.cs` 는 진행 중 `playerObject` 스크립트를 끄고(48~62) 커서를 잠근다(73~80). 오프닝 루트가 꺼질 때 그 코루틴·잠금이 현장 플레이어에 남지 않는지 — 씬의 `OpeningSequence.playerObject` 가 오프닝 플레이어인지 현장 플레이어인지 텍스트로 확인하고, 남을 위험이 있으면 고치지 말고 보고(통합이 Play 로 본다). `OpeningSequence.cs` 는 고치지 않는다
- `demoMode` 꺼짐이면 지금처럼 아무것도 하지 않는다

## 7. F1(서버) — `/api/inventory` 순서 고정

- `Server/index.js` 753줄 쿼리에 `ORDER BY item_id`. 클라이언트 슬롯 i = 응답 i 라 순서가 DB 기본 순서에 맡겨져 있다. QA 에서 실제 순서는 이미 `item_id` 오름차순이었다(24 `victim_sp`, 25 `yearbook`) — 바뀌는 것은 없고 고정만 한다
- 테스트 하나(`node --test`, 기존 테스트 방식): 응답이 `item_id` 오름차순. `cd Server && npm test` 전부 통과
- **EC2 배포는 통합 몫**(8장). 슬롯 23 → 25 는 씬 작업이라 통합 1단계에서 한다

## 8. 통합 몫 (S2 보고서 `## 인스펙터 연결` 에 적는다)

- F9: `EndingCanvas` 의 Screen 뒤에 검은 전체 화면 Image(선택), `startTime*` 값(S2 가 찾았으면)
- F14: 상단 [기록] 아이콘에 `[R]` 표시
- F1: EC2 서버 배포(`206_server.md` 6장 절차)
- 3층: 엔딩 시작 깜빡임이 없는가, 영상 뒤 로그인 화면, 지목 직후 바로 영상

## 9. 테스트 (S2)

- 배치모드 컴파일 `error CS` 0(`CLAUDE.md` 6절 — 띄우기 전 C: 여유 확인)
- `cd Server && npm test` 전부 통과
- `git diff --stat origin/main` 이 1장~7장 파일 + S2 보고서뿐. `.unity`·`.prefab`·`.meta` 0, `Assets/Jiho` 는 `ItemSlot.cs` 하나
- 브랜치 `fix/qa-flow-ending`(origin/main 에서), 커밋 `[Fix] QA 수정 — 엔딩·지목·[기록] R·아이템 선택·오프닝 F9`, PR `--base main`(제목·브랜치에 작업 id 없음). `Assets/Jiho` 가 섞이므로 **머지는 사용자**
- S2 보고서 `Docs/Reviews/2026-10-20_S2_QAFixFlowEnding.md` — 항목별 고친 곳(파일:줄), F9 영상 앞부분 확인 결과, F19 확인 결과, 인스펙터 연결, `## 문서 영향`

## 10. 문서 영향 (예상 — 통합 보고서 PR 이 고친다)

- `Specs/Ending_Video.md`(다시 하기 → 로그인, 결과 문구 없음), `202_interrogation.md`([기록] R, 선택 해제), `Specs/Demo_Skip.md`(오프닝 F9), `206_server.md`(`/api/inventory` 정렬)
