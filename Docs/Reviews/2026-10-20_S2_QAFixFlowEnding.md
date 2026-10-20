# S2 구현 보고 — QA 수정 가 (엔딩·지목·[기록] R·아이템 선택·오프닝 F9·인벤토리 순서)

- 작성: `[S2] QA 수정 가`, 2026-10-20. Jira **UNITY-270**
- 명세: `Docs/Specs/QA_Fix_Flow_Ending.md`
- 브랜치 `fix/qa-flow-ending`(origin/main `f100ef6` 에서), PR [#579](https://github.com/yoonee123/CrimeScene/pull/579), 코드 커밋 `3e3eb9c15641a4cebc2f52f71b76cec56fc9f09d`
- 변경 범위(`git diff --stat origin/main...HEAD`, 보고서 제외): 9 files, +131 −20. `.unity`·`.prefab`·`.meta` 0, `Assets/Jiho` 는 `ItemSlot.cs` 하나
- **팀원 폴더가 섞여 머지는 사용자**(바인딩 4절)

## 1. 항목별 고친 곳

| QA | 파일:줄 | 내용 |
|---|---|---|
| F9 | `Assets/Jeong/Scripts/EndingPlayer.cs:157` | `PlayClip` 에서 화면을 켜지 않는다(`screen.enabled = false`, 텍스처만 연결) |
| F9 | `EndingPlayer.cs:192~210` | `HandlePrepared` 에서 `startTime` 이 있으면 `source.time` 지정 → `frameReady` 구독 + `sendFrameReadyEvents = true` → `Play`. `HandleFirstFrame` 첫 호출에서 화면을 켜고 구독 해제·`sendFrameReadyEvents=false` |
| F9 | `EndingPlayer.cs:115~116`, `230~231` | `OnDisable`·`Finish` 에서도 구독 해제 |
| F9 | `EndingPlayer.cs:23~26` | `startTimeSuccess`·`startTimeFail`(초, 기본 0, ⚠) — `PlayClip(clip, startTime)` 로 넘긴다(101줄) |
| F10 | `EndingPlayer.cs:31` | `loginSceneName`(기본 `"Login"` — Build Settings 0번 `Assets/Jiho/Login.unity`) |
| F10 | `EndingPlayer.cs:224~253` | `Finish`: 멈춤 → RenderTexture 를 검게 지움 → `GoToLogin`. `GoToLogin`: `CanStreamedLevelBeLoaded` 실패면 경고 + `OnClickRestart()`(= `GameRestart.RestartGame`), 성공이면 `UIFocus.ReleaseAll()` → `SceneManager.LoadScene` |
| F10 | — | `ShowAfterPanel`·`OnClickRestart`·판 필드는 그대로. 판은 이제 "지목 결과 없음·클립 미연결"(`OnEnable` 의 두 대비 경로)과 대체 경로에서만 쓰인다. 서버 초기화는 하지 않는다 |
| F11 | `Assets/Jeong/Scripts/RoundBreakPanel.cs:1342~1350` | 문구('체포 성공'·'오인 체포')·`WaitForSeconds(accuseResultDelay)` 제거, 바로 `flow.RequestEnding(isKiller)`. 닫기 버튼 다시 켜기 대비는 남김 |
| F11 | `RoundBreakPanel.cs:122~125` | `accuseResultText`·`accuseResultDelay` 툴팁에 "쓰지 않음(2026-10-20)". `accuseResultText` 는 지목 **요청 실패** 문구(`failMessage`)에 여전히 쓰인다 — 툴팁에 함께 적었다 |
| F14 | `RoundBreakPanel.cs:353~354` | `Update` 에서 `Input.GetKeyDown(KeyCode.R) && !IsTypingInInputField()` 이면 `ToggleFromButton()` |
| F14 | `RoundBreakPanel.cs:569~583` | private static `IsTypingInInputField()` — `NotebookToggle` 과 같은 방식(EventSystem 선택 오브젝트의 `TMP_InputField`/`InputField` `isFocused`). `NotebookToggle.cs` 는 건드리지 않음 |
| F14 | `RoundBreakPanel.cs:70~72`, `468` 근처 | "여는 키는 없다" 주석을 R 로 고침 |
| F16 | `Assets/Jiho/Scripts/ItemSlot.cs:112~122` | `public static void ClearSelection()` — `currentSelectedSlot` 을 먼저 null 로 하고, 있던 슬롯의 `isSelected=false`, `inventoryManager.HideNotice()`(기존 public). `chatManager.ClearSelectedItem` 은 부르지 않는다. 그 밖의 `ItemSlot` 코드는 그대로 |
| F16 | `Assets/Jeong/Scripts/ChatManager.cs:529~530` | `ClearSelectedItem` 끝에서 `ItemSlot.ClearSelection()` |
| F19 | `Assets/Jeong/Scripts/DemoSkip.cs:184~190` | `zone == GameZone.Opening` 이면 `flow.GoField()`. `demoMode` 꺼짐이면 `Update` 첫 줄(109)에서 돌아가므로 그대로 아무것도 안 한다. 클래스 요약 주석(8줄)에 "오프닝 -> 현장" 추가 |
| F1 | `Server/index.js:754` | `/api/inventory` 쿼리에 `ORDER BY item_id` |
| F1 | `Server/test/api.test.js` | 테스트 추가 — 가짜 DB 가 넣은 순서(dress, yearbook, park_tb…)로 줘도 응답이 `item_id` 오름차순이고 쿼리에 `ORDER BY item_id` 가 있다 |
| F1 | `Server/test/helpers.js` | 가짜 풀 `projectItems` 가 `... FROM items ORDER BY col` 도 해석해 그 열로 정렬(없으면 넣은 순서 그대로). 이것 없이는 `ORDER BY` 쿼리에서 열 별칭 깎기가 빠져 기존 테스트가 깨진다 |
| F1 | `Server/test/forensics.test.js:139` | "감정 6" 의 기대 순서가 가짜 DB 넣은 순서였다 → `item_id` 오름차순으로. "감정 전후 순서 같음"(F5) 단언은 그대로 |

F16 되부름 확인: 슬롯을 다시 눌러 해제할 때 `ItemSlot.OnSlotClicked` 가 `currentSelectedSlot=null` → `chatManager.ClearSelectedItem()` → `ItemSlot.ClearSelection()` 은 `currentSelectedSlot` 이 이미 null 이라 바로 끝난다. 고리 없음.

## 2. F9 영상 앞부분 확인 결과

**확인 못 함.** 이 PC 에 `ffmpeg`·`ffprobe` 가 없다(PATH·디스크 검색, Python `cv2`·`imageio_ffmpeg` 도 없음). 그래서 `startTimeSuccess`·`startTimeFail` 은 기본 0 으로 두었다. 통합이 에디터에서 Play 로 보고 앞부분에 앵커·깜빡임이 있으면 그 시각을 씬에 넣는다.

참고: 화면이 첫 프레임 전까지 꺼져 있으므로, 그동안에는 Screen 뒤에 있는 것이 보인다. 엔딩 구역에 카메라가 없어 무엇이 비칠지는 씬 구성에 달려 있다 — 명세 8장의 **검은 전체 화면 Image** 를 Screen 뒤에 두면 확실히 검게 된다(권장).

## 3. F19 확인 결과 (OpeningSequence)

- `OpeningSequence` 는 `Assets/Main/Office Room.prefab`(원본 `Assets/Yeonju/Office Room.prefab`)에 있고, 프리팹 값은 `playerObject`·`playerCamera` 가 비어 있다. `Main_Scene.unity` 의 그 프리팹 인스턴스 덮어쓰기(64056~64065줄)가 `playerObject` = **`Player (Office)`**(씬 오브젝트 `&1793476490389249498`), `playerCamera` = 같은 쪽 카메라(`&1187264462557751249`)로 정한다 → **오프닝 플레이어**다. 현장 플레이어가 아니다
- 따라서 오프닝 중 F9 로 넘어가도 `Start` 가 꺼 둔 이동·시선 스크립트는 오프닝 플레이어에만 남고 현장 플레이어에는 영향이 없다. 오프닝 루트가 꺼지면 `OpeningSequence` 의 코루틴·`Update`(커서 잠금)도 멈춘다
- **남는 위험(고치지 않음, 통합 Play 확인 몫)**:
  1. 커서: 넘기는 순간 마지막 프레임까지 `Cursor.lockState = Locked`·`visible=false` 였다. 현장 구역이 켜질 때 GameFlowManager·현장 플레이어가 커서를 다시 정하는지 Play 로 확인
  2. 오프닝에 다시 들어올 때(다시 하기로 `startZone` = Opening 등): `Start` 는 한 번만 돌므로 F9 로 끊긴 뒤 다시 켜져도 연출이 다시 시작되지 않고, `Player (Office)` 의 스크립트가 꺼진 채로 남을 수 있다. 엔딩 뒤는 이제 로그인 씬 재로드라 해당하지 않지만, 다시 하기 대체 경로나 녹화 중 반복에서는 생길 수 있다
  3. `phoneTrigger.StartPhoneRinging()` 은 연출 끝에서만 불리므로 F9 로 넘기면 전화벨이 울리지 않는다(현장으로 바로 가므로 의도대로로 보인다)
- 텍스트 판단의 한계: 위는 씬 텍스트의 덮어쓰기로 본 것이다(홈 규약 5장 — 에디터 확인이 정본). `Player (Office)` 가 오프닝 루트 아래에 있는지는 통합이 에디터로 본다

## 4. 위험 (명세 2장 — 적기만)

- `Assets/Yeonju/AudioManager.cs` 는 DontDestroyOnLoad 라 로그인 씬까지 남는다(엔딩 BGM 은 null 이라 소리가 이어지지는 않을 것으로 본다)
- `ItemSlot.currentSelectedSlot` 정적 필드는 씬 재로드 뒤에도 남는다 — 지금 다시 하기와 같은 위험도. 이번 `ClearSelection` 이 엔딩 전 마지막 해제에서 null 로 돌려놓는 경우가 많아 오히려 줄어든다
- R 키: 심문실 밖(오프닝·현장)에서 R 을 누르면 지금의 아이콘과 같이 "심문실에서만 열 수 있습니다" 안내가 뜬다(`blockedNoticeText` 가 연결돼 있으면). 다른 스크립트·Input Manager 에 R 을 쓰는 곳은 없다(`git grep KeyCode.R`, `InputManager.asset`)

## 5. 인스펙터 연결 (통합 몫)

- **F9**: `EndingCanvas` 의 Screen(RawImage) **뒤**에 검은 전체 화면 Image(권장 — 2장). `EndingPlayer.startTimeSuccess`·`startTimeFail` 은 S2 가 값을 못 찾아 0 그대로 — 통합이 Play 로 보고 필요하면 넣는다. `loginSceneName` 은 기본 `Login` 그대로면 된다
- **F14**: 상단 [기록] 아이콘에 `[R]` 표시(씬 글자)
- **F1**: EC2 서버 배포(`206_server.md` 6장 절차)
- **3층**: 엔딩 시작 깜빡임이 없는가, 영상 끝·건너뛰기 뒤 로그인 화면, 지목 직후 바로 영상

## 6. 검증

- 배치모드 컴파일(Unity 2022.3.62f3, Library 없는 첫 임포트 약 10분, C: 여유 115 GB): `error CS` **0**, `Tundra build success`, `Exiting batchmode successfully now!`. 경고: `RoundBreakPanel.accuseResultDelay` CS0414(값을 쓰지 않음) — 씬 참조 때문에 필드를 남긴 결과(명세 3장)
- 부산물 `.vscode/settings.json`·`ShaderGraphSettings.asset`·seo `wallet_01.mat` 은 `git restore`
- `cd Server && npm ci && npm test`: **124/124 통과**(워크트리에 `node_modules` 가 없어 lockfile 로 설치, `node_modules` 는 ignore 대상)
- 런타임(Play) 확인은 하지 않았다 — 워크트리에 에디터가 없다. 통합 2·3층 몫

## 7. 남은 프로세스

`find_worktree_procs.ps1 -Path <이 워크트리>`: **CANDIDATE 0**. 배치 Unity 는 끝나 남지 않았다. 경로와 이어지지 않은 SUSPECT 1개 — PID 7044 `tail.exe -2`(PPID 4032, 고아) — 이 세션 것인지 알 수 없어 끄지 않았다. 나머지 NOTE 는 메인 트리(에디터·MCP)와 다른 워크트리(`reverent-antonelli-27c699` 배치 Unity) 것이다.

## 1-1. 재작업 — 성공 영상 가운데 깜빡임 건너뛰기 (2026-10-20 미리보기 피드백)

- 명세 1-1 절(origin/main #585). 상태는 IMPLEMENTED 그대로(홈 규약 4장 C, S3 전)
- `Assets/Jeong/Scripts/EndingPlayer.cs:28~35` — 인스펙터 `skipFromSuccess`·`skipToSuccess`·`skipFromFail`·`skipToFail`(초, 기본 0 = 건너뛰지 않음, ⚠)
- `EndingPlayer.cs:113~114` — `OnEnable` 이 결과에 맞는 구간을 `SetSkipRange`(192줄)로 정한다. `from > 0 && to > from` 일 때만 쓰이고 아니면 건너뛰지 않는다
- `EndingPlayer.cs:142`·`202~214` — `Update` 에서 재생 중(`IsPlaying` 이고 `videoPlayer.isPlaying`) `videoPlayer.time >= skipFrom` 이면 **한 번만** `videoPlayer.time = skipTo`. `allowSkip`(Space·ESC 건너뛰기)과 무관하게 돈다. 이미 `skipTo` 를 지났으면(예: `startTime` 이 구간 뒤) 뒤로 돌리지 않는다
- **화면을 끄지 않는다** — 넘기는 동안 RenderTexture 에 마지막 프레임이 그대로 남고 새 위치 프레임이 오면 이어 그려진다. 소리 트랙은 VideoPlayer 가 함께 넘긴다(넘기는 순간 소리가 짧게 끊길 수 있다)
- 끝 처리(F10)는 그대로 `loopPointReached`
- **에디터로 보지 못했다** — 넘기는 순간 검게 깜빡이거나 소리가 튀는지는 통합 3층이 본다. Update 는 프레임마다 보므로 실제 넘기는 시각은 `skipFrom` 보다 한 프레임(약 16 ms)까지 늦을 수 있다. 3.4~4.08초 깜빡임이 3.8초 뒤에 시작된다면 영향 없다
- `skipTo` 를 영상 길이 이상으로 넣으면 `loopPointReached` 가 오지 않을 수 있다 — 값은 영상 길이 안으로
- 배치모드 컴파일 `error CS` **0**(`Tundra build success`, `Exiting batchmode successfully now!`). 부산물 `.vscode/settings.json`·seo `wallet_01.mat` 은 `git restore`
- **인스펙터 연결(통합)**: `EndingPlayer.skipFromSuccess = 3.8`, `skipToSuccess = 6.2`(사용자 결정). 실패 영상은 통합 2단계에서 보고 필요하면 `skipFromFail`·`skipToFail`

## 문서 영향

- `Docs/Specs/Ending_Video.md`: 재생 중 구간 건너뛰기(`skipFrom*`·`skipTo*`, 1-1), 영상이 끝나거나 건너뛰면 다시 하기 판 대신 로그인 씬(`loginSceneName`)으로 간다, 화면은 첫 프레임 뒤 켠다, `startTimeSuccess`·`startTimeFail` 필드, 지목 결과 문구 없음
- `Docs/202_interrogation.md`: [기록] 화면을 R 키로도 여닫는다(입력 중 무시), 지목 뒤 결과 문구 없이 바로 엔딩, `ChatManager.ClearSelectedItem` 이 인벤토리 슬롯 선택도 함께 푼다
- `Docs/203_suspect_items.md`: `ItemSlot.ClearSelection()`(공개 정적) 추가
- `Docs/Specs/Demo_Skip.md`: 오프닝에서 F9 → 현장
- `Docs/206_server.md`: `/api/inventory` 응답이 `item_id` 오름차순으로 고정
