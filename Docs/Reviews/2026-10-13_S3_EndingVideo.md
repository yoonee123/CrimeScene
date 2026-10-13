# S3 검증 보고: 엔딩 — 지목 결과별 영상 재생 (UNITY-249, PR #408)

- 작성: `[S3]` 세션, 2026-10-13
- 대상: PR #408 `feat/unity-249-ending-video`, **검증한 head `7a85fa9`** (기준 `42d28fe`)
- 명세: `Docs/Specs/Ending_Video.md` (origin/main — 기준 `42d28fe` 이후 바뀌지 않음)
- S2 보고: `Docs/Reviews/2026-10-13_S2_EndingVideo.md` (PR 브랜치)
- 방법: 워크트리에서 `7a85fa9` 를 detached 로 체크아웃해 읽고, 배치모드로 컴파일. 씬은 `origin/main` 의 `Assets/Main/Main_Scene.unity` 를 **읽기만** 했다(계층·zones·`AudioListener`·`GameRestart` 위치)

## 판정: **통과** (VERIFIED)

명세 3장의 동작을 모두 만족하고, 범위 밖 변경이 없고, 컴파일 오류가 없다. 코드 재작업이 필요한 결함은 없다.
다만 **영상 코덱이 HEVC(H.265)** 라서 명세 2장의 전제("Windows 빌드에서 mp4 재생 가능")가 PC 에 따라 맞지 않을 수 있다(F1). 코드 결함이 아니고 S2 는 명세대로 원본을 복사했으므로 판정은 통과로 두고, **통합 전에 브레인이 판단**하도록 넘긴다.

## 1. 배치모드 컴파일

- `Unity.exe(2022.3.62f3) -batchmode -quit -nographics -projectPath <워크트리> -logFile <로그>`, `Wait-Process` 로 종료까지 기다림(워크트리에 Library 가 없어 전체 가져오기부터, 종료 코드 0)
- `error CS` **0건**, `EndingPlayer` 관련 `warning CS` 0건, `*** Tundra build success`, `Exiting batchmode successfully now!`
- `Assets/Jeong/Scripts/EndingPlayer.cs` 가 `Library/Bee/artifacts/1900b0aE.dag/Assembly-CSharp.rsp` 의 입력에 들어 있음
- 두 영상 모두 가져오기 완료(artifact 생성, 각 1.2~1.3초). **가져오기 경고 원문**(두 파일 같음, 오류 아님):
  - ① `First video frame not zero: 2 (0.080000s). Result may be out of sync. Please make sure tracks all start at 0 in …\Assets\Jeong\Videos\Ending_Success.mp4`
  - ② `Color primaries 0 is unknown or unsupported by WindowsMediaFoundation. Falling back to default may result in color shift. …\Assets\Jeong\Videos\Ending_Success.mp4`
  - (`Ending_Fail.mp4` 도 같은 두 줄)
- 에디터가 건드린 `.vscode/settings.json`·`ProjectSettings/ShaderGraphSettings.asset` 은 `git restore` 로 되돌림

## 2. 명세 3장 대조

| 명세 | 결과 | 근거 (`EndingPlayer.cs`) |
|---|---|---|
| `videoPlayer` 비면 자기에게서 찾고 없으면 붙임 | ✅ | `:47~48` |
| `LastAccuseCorrect` `true` → `successClip`, `false` → `failClip` | ✅ | `:74` `GameFlowManager.Instance?.LastAccuseCorrect`, `:83` |
| `null` → 경고 한 줄, **아무것도 재생하지 않고** `afterPanel` 만 ⚠2 | ✅ | `:75~80` (경고 1줄 + `ShowAfterPanel`, `PlayClip` 안 부름) |
| `RenderTexture`(영상 크기, 런타임 생성) → `screen.texture` | ✅ | `:133~145` — `clip.width/height`(두 영상 모두 1920×1080 실측), 실패 시 1920×1080 |
| `Prepare()` → 준비되면 `Play()` | ✅ | `:157`, `HandlePrepared` `:175~180` |
| 오디오 → `AudioSource` (같은 오브젝트 또는 Direct), 다른 BGM 은 그대로 | ✅ | `SetupAudio` `:161~173` — `Prepare` 전에 출력 모드·트랙·대상 지정(API 순서 맞음). 다른 오디오 코드 호출 없음 |
| 끝(`loopPointReached`) 또는 건너뛰기 → 멈춤, `afterPanel` 켬 | ✅ | `HandleFinished` `:182` → `Finish` `:196~203` (`Stop()` + `ShowAfterPanel`) |
| 건너뛰기 Space·ESC·마우스 클릭, `allowSkip = true` ⚠1 | ✅ | `:31` 기본 `true`(툴팁에 ⚠ 표기), `Update` `:113~121` |
| `OnDisable`: 멈춤·`RenderTexture` 해제·`afterPanel` 끔 | ✅ | `:95~111`, `ReleaseRenderTexture` `:249~258` (`targetTexture`·`screen.texture` 끊고 `Release()`+`Destroy()`) |
| 다시 하기 버튼 → 씬의 `GameRestart.RestartGame()` | ✅ | `Awake` `:62` 리스너 1회, `OnClickRestart` `:224~234` (`FindObjectOfType<GameRestart>(true)`) |
| 커서를 만지지 않음 | ✅ | 파일에 `Cursor` 0건 (`grep`) |
| 다른 스크립트·씬·팀원 폴더 안 바꿈 | ✅ | 4장 |

**`RenderTexture` 누수 (구역 재진입)** — 만드는 곳은 `PlayClip` `:137` 한 곳이고, 만들기 직전 `:136` 에서 이전 것을 해제한다. 구역이 꺼지면 `OnDisable` 이 해제하고, `GameRestart` 의 씬 다시 불러오기(`GameRestart.cs:239/245`)로 파괴될 때도 `OnDisable` 이 먼저 불려 해제된다(파괴 순서로 `videoPlayer`·`screen` 이 먼저 사라진 경우는 `:101`·`:251~252` 의 null 확인이 막는다). 재진입 `Restart()` → `RequestEnding` 을 몇 번 반복해도 살아 있는 `RenderTexture` 는 최대 1개다. **누수 없음.**

**호출 경로 (S2 보고 2장 확인)** — `RoundBreakPanel.cs:867` `flow.RequestEnding(isKiller)` → `GameFlowManager.cs:165` 결과 기록 → `:166` `RequestZone(Ending)` → `Enter` `:195` `roots SetActive(true)` → `EndingPlayer.Awake/OnEnable`. 결과를 적은 **뒤** 켜지므로 정상 흐름에서 `null` 이 오지 않는다. `RoundBreakPanel` 은 지목 응답 뒤 `accuseResultDelay` 를 기다린 다음 부르므로(`:863`) 지목 버튼을 누른 클릭이 그대로 건너뛰기로 읽히지 않는다(`GetMouseButtonDown` 은 누른 프레임에만 참).

**건너뛴 클릭이 새로 켜진 "다시 하기" 를 누르는가** (S2 판단 2) — 누르지 않는다. S2 가 든 이유(누른 곳·뗀 곳이 같아야 클릭)에 더해, 같은 프레임에 켜진 `Graphic` 은 캔버스가 한 번 그리기 전까지 `depth == -1` 이라 `GraphicRaycaster` 가 건너뛴다. 이벤트 시스템이 `EndingPlayer.Update` 앞이든 뒤든 그 클릭으로 버튼이 눌리지 않는다.

**ESC 가 다른 곳에도 먹는가** — 씬의 `NotebookManager`(항상 켜진 `Noteebook_Canvas` 아래)는 `OnGUI` 에서 ESC 로 수첩을 **열고 닫는다**. 그러나 같은 오브젝트의 `NotebookToggle` 이 `disableEscToggle: 1` 로 한 프레임 뒤 `NotebookManager` 를 꺼 두므로(`NotebookToggle.cs:27, 158~`) 엔딩에서 ESC 로 건너뛰어도 수첩이 열리지 않는다. 그 밖의 ESC 처리(`ForensicsReportPanel`·`Inter_Manager`)는 구역 roots 안에 있어 엔딩에서 꺼진다.

## 3. 영상

| 파일 | 크기 | SHA-256 | 원본과 | 길이·해상도 (mp4 헤더 실측) | 트랙 |
|---|---|---|---|---|---|
| `Ending_Success.mp4` | 3,187,014 B | `542496D88C7B4646B92772F7E8847F49B0273449E741428065EDF7327789EC77` | **같음** (`KakaoTalk_20261013_183409785.mp4`) | 31.02초, 1920×1080 | 영상 `hvc1`(**HEVC**) + 소리 `mp4a`(AAC) |
| `Ending_Fail.mp4` | 3,970,143 B | `3A51DD60602358546FFE4FC5D56030787C5A86ABC71BFFE190A5E8D1DD48EE16` | **같음** (`KakaoTalk_20261013_183410204.mp4`) | 37.53초, 1920×1080 | 영상 `hvc1`(**HEVC**) + 소리 `mp4a`(AAC) |

- `.meta` 3개(`Videos.meta`·두 `.mp4.meta`)와 `EndingPlayer.cs.meta` 커밋됨. guid 4개 모두 저장소 안에서 유일(`git grep` 각 1건)
- 가져오기 설정: `VideoClipImporter`, `targetSettings: {}`(트랜스코드 없음), `importAudio: 1` — 명세 2장 "기본" 그대로
- 저장소에 LFS 설정이 없어 두 영상(합계 약 7.2 MB)은 일반 blob 으로 들어간다. 저장소의 다른 큰 에셋과 같은 방식
- 영상 트랙 편집 목록(`elst`)의 시작이 7200(= 0.08초) — 경고 ① 의 원인과 일치. 소리 트랙은 1024(AAC 프라이밍)

## 4. 범위

`git diff --stat origin/main...7a85fa9` (병합 기준 `42d28fe`):

```
 Assets/Jeong/Scripts/EndingPlayer.cs        | 259 ++++
 Assets/Jeong/Scripts/EndingPlayer.cs.meta   |  11 +
 Assets/Jeong/Videos.meta                    |   8 +
 Assets/Jeong/Videos/Ending_Fail.mp4         | Bin 0 -> 3970143 bytes
 Assets/Jeong/Videos/Ending_Fail.mp4.meta    |  18 +
 Assets/Jeong/Videos/Ending_Success.mp4      | Bin 0 -> 3187014 bytes
 Assets/Jeong/Videos/Ending_Success.mp4.meta |  18 +
 Docs/Reviews/2026-10-13_S2_EndingVideo.md   | 116 ++++
 8 files changed, 430 insertions(+)
```

- 전부 신규 파일. `Assets/Jeong/` 와 S2 보고서 밖 변경 **0** — 씬·프리팹·다른 스크립트·팀원 폴더·`Server/`·`Packages/`·`ProjectSettings/` 0
- 최신 `origin/main`(`f47319d`)과 `git merge-tree` 충돌 없음. 기준 이후 `main` 의 14개 커밋은 명세·`GameFlowManager.cs`·`GameRestart.cs` 를 바꾸지 않았다
- 이 PR 은 `merge_deny` 경로를 건드리지 않는다(저장소 바인딩 4절 — Claude 머지 범위 안)

## 5. S2 판단 9건

명세와 **어긋나는 것 없음.**

| # | 판단 | S3 |
|---|---|---|
| 1 | 오디오 = 같은 오브젝트 `AudioSource` | 명세가 허용한 두 방식 중 하나. `AudioListener` 필요 메모는 아래 6장대로 **정확** |
| 2 | 건너뛰기 클릭 = 왼쪽 버튼만 | 명세 "마우스 클릭" 범위 안. 클릭이 "다시 하기" 를 누르지 않음 확인(2장) |
| 3 | 결과는 있는데 클립이 비면 null 처럼 | 명세에 없는 경우를 진행이 멈추지 않는 쪽으로 처리. 명세와 충돌 없음 |
| 4 | 영상이 없으면 `screen` 끔 | ⚠2 "afterPanel 만 보인다" 와 맞는다. 다음 진입 때 `:145` 에서 다시 켬 |
| 5 | `RenderTexture` 를 검게 지움 | 무해 |
| 6 | 멈춤 = `Stop()` | 명세 "영상 멈춤" 그대로 |
| 7 | 재생 오류도 끝처럼 | 명세에 없으나 무해 — F1 상황에서 진행이 멈추지 않게 하는 안전장치가 된다 |
| 8 | 다시 하기 실패 문구 없음 | 명세는 `RestartGame()` 호출까지. 문구가 필요하면 후속(브레인) |
| 9 | 읽기 전용 `public bool IsPlaying` | 공개 API 가 하나 늘지만 쓰는 곳은 이 클래스뿐이고 세션 간 접점이 아니다. 명세와 충돌 없음 |

## 6. 통합 메모 확인 (S2 보고 6장)

- **`AudioListener` — 정확하다.** `Main_Scene` 텍스트에 보이는 `AudioListener` 는 `Player (Interrogation)/Main Camera`·`Player (Office)/Main Camera` 두 개이고 둘 다 구역 `player` 다(Field 플레이어는 프리팹 인스턴스라 텍스트로는 안 보이지만 역시 구역 `player` — 홈 규약 5장, 통합이 에디터에서 한 번 확인). Ending 구역은 `player` 가 비므로 엔딩에 들어가면 `DeactivatePlayer` 가 이전 구역 플레이어를 끄고, **켜진 리스너가 하나도 없게 된다.** `AudioSource` 출력은 리스너가 없으면 들리지 않으므로(경고 `There are no audio listeners in the scene`) Ending 카메라에 `AudioListener` 를 두는 메모가 맞다. Ending 루트는 다른 구역에서 꺼져 있어 리스너가 둘이 되는 일도 없다
- **`GameRestart` 위치 — 문제없음.** 씬의 `GameRestart` 는 `GameManager / GameRestart`(구역 roots 밖, 항상 켜짐)에 있어 엔딩에서도 `isActiveAndEnabled` 이다(`GameRestart.cs:89` 의 비활성 거부에 걸리지 않음)
- 나머지(검은 배경 카메라, Overlay `Canvas`, 전체 늘이기 흰색 `RawImage`, 꺼 둔 `afterPanel`, 클립 연결, `zones` 에 `Ending`·`player` 비움, 루트 비활성 저장)는 명세 5장과 코드에 맞는다

## 7. 발견

| # | 심각도 | 파일:줄 | 내용 | 재현 / 근거 |
|---|---|---|---|---|
| F1 | **중간** (환경 의존, 코드 결함 아님) | `Assets/Jeong/Videos/Ending_Success.mp4`·`Ending_Fail.mp4` (명세 2장 전제) | 두 영상의 영상 코덱이 **HEVC(H.265, `hvc1`)** 다. Unity(Windows)는 영상을 Windows Media Foundation 으로 디코드하므로 **"HEVC 비디오 확장"이 설치된 PC 에서만** 재생된다. 명세 2장 "트랜스코드는 하지 않아도 된다 — Windows 빌드에서 mp4 재생 가능" 은 H.264 에 맞는 전제다 | 이 PC 는 `Microsoft.HEVCVideoExtension 2.5.33.0` 이 설치돼 있어 가져오기·재생이 된다(`Get-AppxPackage`). 확장이 없는 PC(팀원 PC·발표장 PC·빌드를 받은 다른 PC)에서는 디코드 실패 → `errorReceived` → `HandleError` `:187` → 영상 없이 바로 `afterPanel`. 진행은 멈추지 않는다(판단 7). 같은 이유로 확장이 없는 팀원 에디터에서는 가져오기부터 실패할 수 있다 |
| F2 | 낮음 | 영상 2개 (가져오기 경고) | `First video frame not zero` — 영상이 0.08초 늦게 시작해 소리와 최대 0.08초 어긋날 수 있다. `Color primaries 0 is unknown` — 색 정보가 없어 기본값으로 디코드 | 1장 경고 원문. 통합 Play 에서 눈으로 볼 것(3층 후보) |
| F3 | 정보 | `EndingPlayer.cs:62` | `restartButton` 에는 코드가 리스너를 붙인다. 통합이 인스펙터 `OnClick` 에 `GameRestart.RestartGame` 을 **또** 연결하면 두 번 불린다(두 번째는 `GameRestart.cs:84` 에서 무시되고 로그 한 줄) | 통합 메모에 "버튼 `OnClick` 은 비워 둔다" 추가 권장 |
| F4 | 정보 (이 PR 밖) | `Assets/Jeong/Scripts/NotebookToggle.cs:88` | 엔딩 중 Tab 을 누르면 수첩이 열린다 — `NotebookToggle` 은 항상 켜져 있고 구역을 보지 않는다 | 명세 범위 밖. 시연에 거슬리면 브레인이 후속으로 |

## 8. 통합에 넘길 것

1. **F1 은 통합 전에 브레인 판단**: (가) 그대로 간다 — 시연·녹화를 HEVC 확장이 있는 이 PC 에서만 한다면 문제없다. (나) 원본을 H.264(+AAC)로 다시 인코딩해 **같은 경로에 내용만 교체**(`.meta` guid 유지 → 씬 연결 그대로). 원본 해시는 달라진다. (다) 가져오기 설정의 트랜스코드는 권하지 않는다 — 트랜스코드도 각 PC 에서 원본(HEVC)을 먼저 디코드해야 해서 같은 문제가 남는다
2. S2 보고 6장 통합 메모대로 Ending 구역을 만든다. **Ending 카메라에 `AudioListener`** 필수(6장). 버튼 `OnClick` 은 비워 둔다(F3)
3. Play 확인은 S2 보고 6장의 1~6 그대로. 추가로 볼 것: 소리가 들리는지(리스너), 영상 색·소리 싱크(F2), 건너뛰기 클릭 뒤 "다시 하기" 가 저절로 눌리지 않는지
4. 화면이 바뀌는 작업이므로 홈 규약 4장 B(미리보기) 대상

## 문서 영향

없음(검증 보고). S2 보고의 문서 영향 3건은 통합 뒤 브레인 판단 그대로.
