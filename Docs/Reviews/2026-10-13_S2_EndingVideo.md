# S2 구현 보고: 엔딩 — 지목 결과별 영상 재생 (UNITY-249)

- 작성: `[S2]` 세션, 2026-10-13
- 입력: `Docs/Specs/Ending_Video.md` (origin/main `42d28fe`, PR #405)
- 브랜치: `feat/unity-249-ending-video`
- 바꾼 파일(전부 신규): `Assets/Jeong/Scripts/EndingPlayer.cs`(+`.meta`), `Assets/Jeong/Videos/`(+`.meta`) 의 `Ending_Success.mp4`·`Ending_Fail.mp4`(+`.meta`), 이 보고서
- 씬·프리팹·`GameFlowManager` 등 다른 스크립트·팀원 폴더·`Server/`: 바꾸지 않음

## 1. 영상

| 결과 | 원본 | 넣은 경로 | 크기 | SHA-256 (원본 = 복사본) |
|---|---|---|---|---|
| 성공 | `Downloads\KakaoTalk_20261013_183409785.mp4` | `Assets/Jeong/Videos/Ending_Success.mp4` | 3,187,014 B | `542496D8…89EC77` |
| 실패 | `Downloads\KakaoTalk_20261013_183410204.mp4` | `Assets/Jeong/Videos/Ending_Fail.mp4` | 3,970,143 B | `3A51DD60…48EE16` |

- 원본은 복사만 했다(원본 그대로). 해시가 같다
- `.meta` 는 배치모드로 프로젝트를 열어 Unity 가 만든 것을 그대로 커밋했다. 가져오기 설정은 기본 — 4-1 참고

## 2. `EndingPlayer` — 명세 3장 → 시나리오와 코드 위치

줄 번호는 이 브랜치의 `EndingPlayer.cs` 기준.

| # | 때 | 동작 | 코드 위치 |
|---|---|---|---|
| 0 | 컴포넌트가 처음 켜질 때 | `videoPlayer` 가 비면 자기에게서 찾고, 없으면 붙인다. `playOnAwake=false`·`isLooping=false`·`waitForFirstFrame=true`·`source=VideoClip`·`renderMode=RenderTexture`. 같은 오브젝트의 `AudioSource` 를 찾거나 붙인다. `restartButton` 에 리스너 | `Awake` `:44~63` |
| 1 | **성공** — 구역이 켜지고 `LastAccuseCorrect == true` | `afterPanel` 끔 → `successClip` 으로 `PlayClip` | `OnEnable` `:65~93` (`:74` 결과 읽기, `:83` 선택) |
| 2 | **실패** — `LastAccuseCorrect == false` | 같은 흐름으로 `failClip` | `:83` |
| 3 | **결과 없음(null)** ⚠2 | 경고 한 줄 `[EndingPlayer] 지목 결과가 없어 영상을 재생하지 않습니다.` → 아무것도 재생하지 않고 `afterPanel` 만 켠다. 빈 `RawImage` 가 흰 화면으로 보이지 않게 `screen` 을 끈다 | `:75~80`, `ShowAfterPanel` `:208` |
| 3' | 결과는 있는데 그 쪽 클립이 비어 있음 | 3 과 같이 경고 + `afterPanel` (명세에 없는 경우 — 5장 판단 3) | `:84~89` |
| 4 | 재생 준비 | 클립 크기(1920×1080) `RenderTexture` 를 런타임에 만들어 검게 지우고 `screen.texture` 에 연결 → 오디오 설정 → `Prepare()` → `prepareCompleted` 에서 `Play()` | `PlayClip` `:131~158`, `SetupAudio` `:161~173`, `HandlePrepared` `:175~180` |
| 5 | 오디오 | 소리 트랙이 있으면 첫 트랙을 `AudioSource` 로(`audioOutputMode=AudioSource`, `SetTargetAudioSource(0, …)`). 다른 BGM 은 건드리지 않는다 | `SetupAudio` `:161~173` |
| 6 | **끝** — `loopPointReached` | `Stop()` → `afterPanel` 켬 | `HandleFinished` `:182` → `Finish` `:196~203` |
| 7 | **건너뛰기** — `allowSkip` 켜짐 ⚠1, 준비·재생 중 Space·ESC·마우스 왼쪽 클릭 | 6 과 같다. 준비 중에 건너뛰면 `prepareCompleted` 가 와도 재생하지 않는다 | `Update` `:113~121`, `HandlePrepared` `:178` |
| 7' | 재생 오류(`errorReceived`) | 경고 한 줄 → 6 과 같다 | `HandleError` `:187~191` |
| 8 | 다시 하기 버튼 | 씬에서 `GameRestart` 를 찾아(`FindObjectOfType<GameRestart>(true)`, 한 번 찾으면 기억) `RestartGame()`. 없으면 경고 한 줄 | `OnClickRestart` `:224~234` |
| 9 | **다시 들어오기** — 구역이 꺼질 때 | 이벤트 해제, `Stop()`, `RenderTexture` 해제(`Release`+`Destroy`, `screen.texture=null`), `afterPanel` 끔 → 다시 켜지면 1 부터 처음부터 | `OnDisable` `:95~111`, `ReleaseRenderTexture` `:249~` |
| — | 커서 | 만지지 않는다(명세 3장 끝) — `Cursor` 호출 없음 | — |

**호출 경로 확인(읽기만)**
- `RoundBreakPanel.cs:867` 이 `flow.RequestEnding(isKiller)` → `GameFlowManager.cs:165` 가 `LastAccuseCorrect` 를 먼저 적고 `:166` `RequestZone(Ending)` → `Enter` `:195` 에서 roots `SetActive(true)` → 그 안에서 `EndingPlayer.OnEnable` 이 불린다. 결과를 적은 **뒤** 켜지므로 1·2 에서 값이 항상 있다
- `GameFlowManager.Restart()`(`:172~176`)는 `LastAccuseCorrect` 를 비우고 Ending 구역을 끈다 → 9. `GameRestart` 는 성공하면 씬을 다시 불러 전부 처음 상태가 된다(`GameRestart.cs:236~246`)
- 검증 메뉴 `검증: Ending 으로 (정답/오답)`(`GameFlowManager.cs:327~343`)로 1·2 를, `검증: Ending 으로 (지목 결과 그대로)`(지목 전)로 3 을 볼 수 있다

## 3. 검증

### 3-1. 배치모드 컴파일

- `Unity.exe(2022.3.62f3) -batchmode -quit -nographics -projectPath <워크트리> -logFile <로그>`, 프로세스 종료까지 기다림(워크트리에 Library 가 없어 전체 가져오기부터)
- 결과: 종료 코드 0, `error CS` **0건**, `EndingPlayer` 관련 `warning CS` 0건, `Tundra build success`, `Exiting batchmode successfully`
- `Assets/Jeong/Scripts/EndingPlayer.cs` 가 `Assembly-CSharp.dll` 의 `Csc` 입력(`Library/Bee/artifacts/1900b0aE.dag/Assembly-CSharp.rsp`)에 들어간 것 확인
- 에디터가 건드린 `.vscode/settings.json`·`ProjectSettings/ShaderGraphSettings.asset` 은 `git restore` 로 되돌렸다(커밋에 없음)

### 3-2. 하지 않은 것

- EditMode 테스트 — 명세 4장대로 `Assets/Jeong` 에 테스트 어셈블리를 새로 만들지 않았다
- Play Mode·영상 재생 — 워크트리에 에디터가 없다. 명세 5장 통합 확인 몫

## 4. 가져오기 설정

- 두 `.meta` 모두 Unity 기본값 그대로: `VideoClipImporter`, `targetSettings: {}`(트랜스코드 없음), `importAudio: 1`. 명세 2장 "기본, 트랜스코드 안 함" 그대로
- 두 파일 모두 영상 트랙 1개 + 소리 트랙 1개(AAC, mp4 `hdlr soun`·`mp4a` 확인) → `SetupAudio` 가 첫 트랙을 `AudioSource` 로 보낸다
- 가져올 때 Unity 가 남긴 **경고 2종**(두 파일 모두, 오류 아님) — 통합 Play 에서 눈으로 확인할 것
  - `First video frame not zero: 2 (0.080000s). Result may be out of sync.` — 영상 첫 프레임이 0.08초 늦게 시작한다. 소리와 0.08초 어긋날 수 있다(체감은 어려운 수준으로 보인다)
  - `Color primaries 0 is unknown or unsupported by WindowsMediaFoundation. Falling back to default may result in color shift.` — 원본(카카오톡 재인코딩)에 색 정보가 없어 기본값으로 디코드한다. 색이 원본과 조금 다르게 보일 수 있다
  - 둘 다 문제가 보이면 원본을 다시 인코딩(트랙 시작 0·BT.709 지정)하거나 가져오기 설정에서 트랜스코드를 켜는 방법이 있다 — 명세 밖이라 하지 않았다

## 5. 판단한 것

| # | 내용 | 이유 |
|---|---|---|
| 1 | 오디오는 **같은 오브젝트의 `AudioSource`** 로 냈다(Direct 아님) | 명세 3장 "`AudioSource` 로(같은 오브젝트에 붙이거나 Direct)" 의 앞쪽. 볼륨이 Unity 오디오(`AudioListener`)를 따른다. **그 대신 Ending 구역에 켜진 `AudioListener` 가 있어야 소리가 난다** — 엔딩에서는 플레이어(카메라)가 꺼지므로 Ending 카메라에 `AudioListener` 를 둔다(6장 통합 메모) |
| 2 | 건너뛰기의 "마우스 클릭" 은 **왼쪽 버튼**만 | 일반적인 "클릭". 건너뛴 그 클릭은 `afterPanel` 이 꺼져 있을 때 눌렸으므로 새로 켜진 버튼을 누른 것으로 처리되지 않는다(uGUI 는 누른 곳과 뗀 곳이 같은 버튼이어야 클릭) |
| 3 | 결과는 있는데 그 쪽 클립이 비면 null 과 같게(경고 + `afterPanel`) | 명세에 없는 경우. 인스펙터 연결 누락이므로 진행이 멈추지 않게 다시 하기로 갈 수 있게 한다 |
| 4 | 재생할 영상이 없으면 `screen`(RawImage)을 끈다 | 텍스처 없는 RawImage 는 흰 사각형으로 그려진다. 꺼 두면 Ending 카메라의 검은 배경이 보인다 |
| 5 | `RenderTexture` 를 만든 직후 검게 지운다 | `waitForFirstFrame` 동안 RenderTexture 의 초기 내용(정의되지 않음)이 비치지 않게 |
| 6 | "영상 멈춤" 은 `Stop()` | 건너뛰기 때 소리까지 확실히 끊긴다. 끝난 뒤 `RenderTexture` 에 마지막 프레임이 남는지는 Play 에서 확인할 일 — `afterPanel` 배경으로 가리면 상관없다 |
| 7 | 재생 오류(`errorReceived`)도 끝과 같이 처리 | 오류로 영상이 안 나와도 다시 하기로 갈 수 있게 |
| 8 | 다시 하기 버튼은 늘 눌리게 둔다. 실패 문구는 띄우지 않는다 | 명세는 "누르면 `RestartGame()`" 까지. 진행 중 다시 누르면 `GameRestart` 가 무시한다(`GameRestart.cs:84~88`). 서버 실패 시 화면에는 변화가 없고 로그(`[GameRestart] 초기화 중단: …`)만 남는다 — 문구가 필요하면 후속 |
| 9 | 읽기 전용 `public bool IsPlaying` 을 뒀다 | 준비·재생 중 여부. 건너뛰기 판정에 쓰고, 통합이 Play 중 상태를 볼 때도 쓴다. 쓰는 곳은 이 클래스뿐 |

## 6. 통합 메모 (명세 5장 — 통합 몫)

`Main_Scene` 에 Ending 구역 루트를 만든다(**비활성으로 저장**).

- 루트(예: `Ending`) — `EndingPlayer` (+ `VideoPlayer`·`AudioSource` 는 미리 붙여 두거나 비워 두면 런타임에 붙는다)
  - `Camera` — 검은 배경(Clear Flags: Solid Color, 검정). **`AudioListener` 를 둔다**(5장 판단 1)
  - Screen Space Overlay `Canvas`
    - 전체 화면 `RawImage`(앵커 전체 늘이기, 색 흰색) → `screen`
    - `afterPanel`(처음 꺼 둠) — "다시 하기" `Button` → `restartButton`
- `successClip` ← `Assets/Jeong/Videos/Ending_Success.mp4`, `failClip` ← `Assets/Jeong/Videos/Ending_Fail.mp4`
- `GameFlowManager.zones` 에 `Ending` 항목 추가: `roots` = [이 루트], `player` = 비움(그래야 `GameFlowManager` 가 커서를 푼다, `GameFlowManager.cs:204~209`)
- 루트를 **켜진 채** 저장하면 씬을 열 때 `OnEnable` 이 지목 결과 없이 불려 경고 한 줄이 찍힌 뒤 `GameFlowManager.Start` 가 끈다 — 동작은 맞지만 잡음이므로 꺼서 저장한다

**Play 확인**
1. final 에서 진범 지목 → 성공 영상(소리 포함)이 전체 화면으로 → 끝나면 `afterPanel`
2. 다른 사람 지목 → 실패 영상
3. 재생 중 Space / ESC / 왼쪽 클릭 → 바로 `afterPanel`
4. "다시 하기" → `GameRestart` 초기화 → 씬 다시 불림 → 처음부터
5. (지목 없이) `GameManager` 의 `검증: Ending 으로 (지목 결과 그대로)` → 경고 한 줄, 영상 없이 검은 화면 + `afterPanel`
6. 엔딩 구역에서 나갔다 다시 들어오기(`검증: Restart` → `검증: Ending 으로 (정답)`) → 처음부터 재생

- 화면이 바뀌는 작업 — 미리보기 대상(홈 규약 4장 B)

## 7. ⚠ 확인 필요 (명세 그대로, 확정하지 않음)

- ⚠1 `allowSkip = true` — 기본 켬
- ⚠2 결과 없음(null) → 재생하지 않고 `afterPanel` 만

## 문서 영향

통합(INTEGRATED) 뒤 브레인 판단.

- `Docs/SUMMARY.md` — 체포 줄의 "엔딩 구역·영상 없음" 과 엔딩 줄의 "재생 화면 UNITY-205" 를 "`EndingPlayer`(UNITY-249) — 지목 결과로 성공/실패 영상 재생, 끝나면 다시 하기" 로. 게임 흐름 관리자 줄의 "Field·Ending 구역 없음" 은 통합으로 Ending 구역이 생기면 고친다
- `Docs/202_interrogation.md` — `Assets/Jeong` 스크립트 표에 `EndingPlayer` 한 줄 추가(위 동작 요약, 오디오는 `AudioSource` → Ending 카메라에 `AudioListener` 필요)
- `Docs/201_common.md` — 통합 씬 구성의 "Ending 구역과 `ZoneTriggerVolume` 은 아직 없다" 를 통합 결과대로
- 그 밖: 없음
