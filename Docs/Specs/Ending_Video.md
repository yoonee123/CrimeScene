---
task: UNITY-249
role: S2
---
# 명세: 엔딩 — 지목 결과에 따라 성공/실패 영상 재생

- 작성: `[브레인]` 세션, 2026-10-13. **상태: 확정**(⚠ 항목은 제안값)
- Jira **UNITY-249**
- 범위: **신규 `Assets/Jeong/Scripts/EndingPlayer.cs`** + **영상 2개를 `Assets/Jeong/Videos/` 에 추가**. 씬(`Main_Scene` 의 Ending 구역)·`GameFlowManager` 등록은 통합 몫. 다른 스크립트·팀원 폴더는 바꾸지 않는다
- UNITY-248(녹화 도구)과 **병렬** — 서로 접점 없음

## 1. 왜 하나

2라운드가 끝나면(final) 쉬는 시간 화면에서 범인을 지목한다(`RoundBreakPanel`, `/api/accuse`). 지목 결과가 나오면 `GameFlowManager.RequestEnding(isKiller)` 가 `LastAccuseCorrect` 를 적고 `GameZone.Ending` 으로 전환을 요청하는데, **Ending 구역이 없어 경고만 남고 끝난다.** 엔딩 영상 2편이 왔다(2026-10-13, 사용자).

## 2. 영상

| 결과 | 원본(사용자 PC) | 넣을 경로 | 길이 |
|---|---|---|---|
| **진범 맞힘(성공)** | `C:\Users\User\Downloads\KakaoTalk_20261013_183409785.mp4` | `Assets/Jeong/Videos/Ending_Success.mp4` | 31초, 1920×1080, 3.0 MB |
| **못 맞힘(실패)** | `C:\Users\User\Downloads\KakaoTalk_20261013_183410204.mp4` | `Assets/Jeong/Videos/Ending_Fail.mp4` | 37.5초, 1920×1080, 3.8 MB |

- 원본을 **복사**한다(원본은 그대로). 배치모드로 한 번 열어 Unity 가 만든 `.meta` 를 함께 커밋한다
- 가져오기 설정은 기본(트랜스코드는 하지 않아도 된다 — Windows 빌드에서 mp4 재생 가능). 소리가 있으면 그대로 쓴다

## 3. `EndingPlayer`

Ending 구역 루트(통합이 만든다)에 붙인다. 구역이 켜질 때(`OnEnable`) 재생한다.

| 필드 | 뜻 |
|---|---|
| `VideoPlayer videoPlayer` | 비면 자기에게서 찾고, 없으면 붙인다 |
| `RawImage screen` | 전체 화면 RawImage — 영상이 그려질 곳 |
| `VideoClip successClip` / `failClip` | 2장 두 영상 |
| `GameObject afterPanel` | 영상이 끝나면 보이는 패널(다시 하기 버튼 등) — 처음엔 꺼 둠 |
| `Button restartButton` | 누르면 기존 `GameRestart.RestartGame()`(씬에서 찾음) |
| `bool allowSkip = true` ⚠1 | 켜면 Space·ESC·마우스 클릭으로 영상을 끝까지 건너뜀 |
| `float startTimeSuccess` / `startTimeFail` | **2026-10-20(UNITY-270 F9)** 시작 시각(초). 씬 값 0 |
| `float skipFromSuccess`·`skipToSuccess` / `skipFromFail`·`skipToFail` | **2026-10-20(UNITY-270 1-1)** 재생 중 `time >= skipFrom` 이면 한 번만 `time = skipTo` — 영상 파일 안 깜빡임(3.4~4.08초 밝아졌다 검게 끊김, 6.0초 어두워짐) 건너뛰기. 0 이면 안 함. 씬 값 **3.45 → 6.35**(성공·실패 모두, 2026-10-20 통합 3층 사용자 확정 — 0.04초 프레임이라 실제 3.48 → 6.32) |
| `string loginSceneName = "Login"` | **2026-10-20(UNITY-270 F10)** 영상이 끝나거나 건너뛰면 이 씬을 연다(Build Settings 에 없으면 `GameRestart.RestartGame()`) |

- 재생: `GameFlowManager.Instance?.LastAccuseCorrect` 를 읽어 `true` → `successClip`, `false` → `failClip`. **값이 없으면(null)** 경고 한 줄 남기고 `failClip` 대신 **아무것도 재생하지 않고** `afterPanel` 만 보인다 ⚠2
- `VideoPlayer` 는 `RenderTexture`(영상 크기, 런타임 생성) 로 그리고 `screen.texture` 에 연결. `Prepare()` → 준비되면 `Play()`. 16:9 로 꽉 차게(해상도는 16:9 고정이 결정)
- 오디오: `VideoPlayer` 의 오디오 출력을 `AudioSource` 로(같은 오브젝트에 붙이거나 Direct) — 재생 중 다른 BGM 이 있으면 그대로 둔다(BGM 정리는 나중)
- 끝(`loopPointReached`) 또는 건너뛰기 → 영상 멈춤, ~~`afterPanel` 켬~~ **RenderTexture 를 검게 지우고 로그인 씬(`loginSceneName`) 로드**(2026-10-20 UNITY-270 F10 — `afterPanel` 은 결과 없음·클립 없음 대비 경로에서만)
- 화면: **첫 프레임이 준비된 뒤 `screen` 을 켠다**(`frameReady`) — 그 전에는 `EndingCanvas` 맨 뒤 검은 전체 화면 `Backdrop` 이 보인다(2026-10-20 F9, 씬 PR #591). 지목 뒤에는 결과 문구 없이 바로 엔딩으로 온다(F11, `202_interrogation.md` `RoundBreakPanel`)
- 구역이 꺼질 때(`OnDisable`) 재생 멈춤·`RenderTexture` 해제, `afterPanel` 끔 — 다시 하기 뒤 다시 들어와도 처음부터
- 커서: 엔딩 구역에는 플레이어가 없어 `GameFlowManager` 가 커서를 푼다(현재 동작) — 이 스크립트는 커서를 만지지 않는다

## 4. 테스트

- `Assets/Jeong` 에 테스트 어셈블리가 없다 — 배치모드 컴파일 `error CS` 0
- 보고서에 3장을 시나리오로 옮기고 코드 위치 표시(성공·실패·null·건너뛰기·다시 들어오기)

## 5. 통합 메모 (통합 몫 — 보고서에 적는다)

`Main_Scene` 에 Ending 구역 루트를 만든다(비활성 저장): 검은 배경 `Camera`, Screen Space Overlay `Canvas` + 전체 화면 `RawImage` + `afterPanel`("다시 하기" 버튼), `EndingPlayer`. `GameFlowManager.zones` 에 `Ending` 으로 등록. Play: final 에서 진범 지목 → 성공 영상, 다른 사람 지목 → 실패 영상, 끝나면 다시 하기 → 처음부터.

## 6. ⚠ 확인 필요

- **⚠1 건너뛰기 허용** — 기본 켬(시연 녹화 편의). 실제 플레이에서 막고 싶으면 끈다
- **⚠2 결과 없음(null)** — 지목 없이 엔딩에 들어오는 경로는 검증 메뉴뿐이라 아무것도 재생하지 않는다
