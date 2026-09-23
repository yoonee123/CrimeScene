# S2 구현 보고: 용의자 초상화·수첩 용의자 탭 (UNITY-222)

- 세션 `[S2] 용의자 초상화·수첩 탭`, 2026-09-23. 명세: `Docs/Specs/Suspect_Portraits_Notebook.md`
- 브랜치 `feat/suspect-portraits` (base `origin/main` = `bd3a1c0`)
- 워크트리에는 에디터가 없다. **컴파일과 코드 리뷰까지만 했다** — 실제 촬영·씬 배치·Play 확인은 통합 몫

---

## 1. 바꾼 것

| 파일 | 상태 | 내용 |
|---|---|---|
| `Assets/Jeong/Editor/SuspectPortraitCapture.cs` | 신규 | 에디터 메뉴로 초상화 5장 촬영 (명세 3장) |
| `Assets/Jeong/Scripts/SuspectSelectRoundGate.cs` | 수정 | 선택 창 슬롯 `Image` 에 초상화 주입 (명세 4장) |
| `Assets/Jeong/Scripts/SuspectNotebookTab.cs` | 신규 | 수첩 용의자 상세보기 탭, `OpenFor(string)` 공개 (명세 5장) |
| `Assets/Resources/SuspectPortraits/` | 신규(빈 폴더) | `.gitkeep` 만 넣어 폴더와 `.meta` 를 커밋했다. PNG 는 통합이 만든다 |

팀원 코드·프리팹 원본, 씬, `Assets/Main` 은 건드리지 않았다. `git diff --stat origin/main` 은 위 파일 + `.meta` 뿐이다.

## 2. 컴파일

```
Unity.exe -batchmode -quit -nographics -projectPath <워크트리> -logFile <로그>
```

Unity 2022.3.62f3. **`error CS` 0건, `warning CS` 0건**, 종료 코드 0 (`Exiting batchmode successfully now!`).

**에디터 스크립트가 플레이어 빌드에 섞이지 않는지**: 생성된 csproj로 확인했다 — `SuspectPortraitCapture.cs` 는 `Assembly-CSharp-Editor.csproj` 에만 있고 `Assembly-CSharp.csproj` 에는 없다. 프로젝트에 `.asmdef` 가 하나도 없으므로 Unity 의 `Editor` 특수 폴더 규칙이 그대로 먹는다.

배치모드가 건드린 `.vscode/settings.json`·`ProjectSettings/ShaderGraphSettings.asset` 는 원복했다(커밋에 없음).

## 3. 3장 ⚠ 제안값을 실제로 어떻게 잡았나

전부 `SuspectPortraitCapture.cs` 상단 상수다. 인스펙터가 아니므로 **조정하려면 그 상수를 고친다**(파일 맨 위 한 블록에 모아 뒀다).

| 항목 | 명세 제안 | 실제 | 비고 |
|---|---|---|---|
| 해상도 | 512×512 | `Resolution = 512`, `RenderTexture` MSAA 4x | 그대로 |
| 카메라 거리 | 머리 앞 0.6m | `CameraDistance = 0.6f` | 그대로 |
| 시야각 | 30도 | `CameraFieldOfView = 30f` | 그대로 |
| 배경 | `#1E1E1E` | `#1E1E1E` **불투명** | 아래 참고 |
| 머리 위치 | Head 본 → 없으면 bounds 상단 | 같음. bounds 대체 시 `HeadHeightRatio = 0.94f`(바닥에서 94% 높이) | |
| 카메라 방향 | — | 머리 본의 forward 가 아니라 **루트 `transform.forward`**(y 성분 제거) | 휴머노이드 Head 본의 로컬 축은 리그마다 달라서 정면이 안 나온다 |

**배경을 투명 대신 불투명으로 잡은 이유.** 워크트리에서 결과를 볼 수 없어 "깔끔한 쪽"을 눈으로 고를 수 없었다. URP 에서 카메라 클리어 알파를 살리는 건 렌더러 설정(post-processing·opaque texture)에 따라 결과가 갈리는데, 단색 불투명은 어떤 설정에서든 같은 그림이 나온다. `Texture2D` 도 `RGB24` 로 읽는다. 통합이 결과를 보고 투명을 원하면 `BackgroundColor` 의 알파를 0 으로, `TextureFormat.RGB24` → `RGBA32` 로 두 줄만 고치면 된다.

**배경 지오메트리 차단.** `farClipPlane = CameraDistance + BackDepth(0.8)` 로 잡아 머리 뒤 0.8m 너머(심문실 벽·다른 용의자)는 렌더되지 않는다. 배경이 단색으로 깨끗하게 나오게 하려는 것이고, 명세에 없던 추가다.

**조명 (3-7).** 씬에 켜져 있고 intensity > 0 인 **방향광이 하나도 없을 때만** 임시 방향광을 켠다(`FillLightIntensity = 1.1f`, 카메라 방향에서 yaw +25°·pitch +10°, 그림자 없음). 어느 쪽을 택했는지 콘솔에 한 줄 남긴다. 밝은 씬을 날려 먹지 않으려고 조건부로 했는데, **그래도 얼굴이 어두울 수 있으므로** 메뉴를 하나 더 뒀다:

- `CrimeScene/용의자 초상화 찍기` — 위 판정대로
- `CrimeScene/용의자 초상화 찍기 (보조 조명 강제)` — 씬 조명과 무관하게 보조광을 켠다

코드를 고치지 않고 통합이 둘을 번갈아 찍어 보고 나은 쪽을 남기면 된다.

**씬 오염.** 임시 카메라·조명은 `HideFlags.HideAndDontSave` 로 만들어 **씬이 더러워지지 않는다**. 예외 하나: 용의자 오브젝트가 꺼져 있으면 잠깐 켰다 되돌리는데, 이때는 씬이 '변경됨' 이 될 수 있어 콘솔에 경고를 남긴다(그 경우 씬을 저장하지 말 것). 씬 저장은 어느 경로에서도 하지 않는다.

**대상 선별.** `SuspectEntrance.SuspectId` 가 `beautiful`·`director`·`reporter`·`screening`·`swan` 중 하나인 것만 찍는다(`Server/data/suspects.js` 기준). 5명이 아니면 경고를 낸다 — Main_Scene 에서 `SuspectEntrance` 의 `suspectId` 인스펙터 값이 비어 있으면 오브젝트 이름(`dancer` 등)이 쓰여 대상에서 빠진다.

## 4. 사진이 없을 때 (확인 요청 항목)

`Assets/Resources/SuspectPortraits/` 가 **비어 있거나 아예 없으면** `Resources.Load<Sprite>("SuspectPortraits/<id>")` 는 예외 없이 **null** 을 돌려준다. 두 곳 모두 같은 처리다:

- **슬롯**(`SuspectSelectRoundGate`): 그 `Image.enabled = false`. `hidePortraitWhenMissing` 를 false 로 두면 손대지 않는다. `Debug.Log` 한 줄
- **수첩 탭**(`SuspectNotebookTab`): `portraitImage.enabled = false` + `Debug.Log` 한 줄

`GameObject.SetActive` 가 아니라 `Image.enabled` 를 쓴다 — 슬롯의 `Image` 오브젝트 밑에 다른 것이 붙어 있어도 같이 사라지지 않게 하려는 것이다. 사진이 생기면 다음 로드 때 다시 `enabled = true` 로 돌아온다.

**null 도 캐시한다.** 두 곳 다 `Dictionary<string, Sprite>` 에 null 째로 넣어, 창을 여닫을 때마다 `Resources.Load` 를 반복하지 않는다(명세 4-3). 그래서 **에디터에서 사진을 새로 찍어도 Play 중이면 반영되지 않는다** — Play 를 다시 시작해야 한다. 통합이 확인할 때 주의할 점이다.

**검증 한계:** 위 동작은 코드 리뷰와 컴파일로만 확인했다. 워크트리에 에디터가 없어 실제로 돌려 보지 못했다.

## 5. 4장 슬롯 초상화 — 구현 메모

- 초상화 주입(`ApplyPortraits`)은 회색 처리(`Apply`)와 **따로 돈다.** `Apply` 는 `RoundState` 가 준비돼야 움직이는데 사진은 라운드와 무관하기 때문이다. `slotSuspectIds` 만 있으면 넣는다(명세 4-5: 매핑을 모르면 안 건드린다)
- 호출 지점 둘: `OnEnable`(이전에 받아 둔 매핑으로 즉시), `/api/suspects` 응답 직후
- 슬롯 안에서 `portraitImageName`(기본 `"Image"`) 이름의 오브젝트를 **깊이 우선으로** 찾는다(기존 `FindDeep` 재사용). 그 오브젝트에 `Image` 가 없으면 건너뛴다
- 회색 처리는 슬롯 `CanvasGroup` alpha 라서 **초상화도 함께 흐려진다**(명세 4-4, 의도한 동작)
- `preserveAspect` 는 건드리지 않았다. 512×512 정사각이므로 슬롯 `Image` 도 정사각으로 잡는 게 맞다(통합 항목)

## 6. 5장 수첩 탭 — 구현 메모

- `NotebookManager` 는 **읽기만** 한다: `OpenNotebook()`·`SwitchTab(int)`·`tabPages`. 코드 수정 없음
- `tabIndex = -1` 이면 `tabPages` 에서 자기 `gameObject` 위치를 찾아 캐시한다. 못 찾으면 `OpenFor` 에서 경고
- `OnEnable` 에 목록이 없으면 `GET /api/suspects` 1회. 성공하면 보관해 다시 열 때 재요청하지 않는다. `Refresh()` 로 강제 재조회
- 실패하면 `emptyText` 에 "용의자 정보를 불러오지 못했습니다." 를 띄우고 **버튼은 그대로 둔다.** 목록이 null 로 남으므로 다시 열면 한 번 더 시도한다(명세 5-4)
- 버튼 리스너는 `Awake`/`OnEnable` 에서 **한 번만** 붙인다(`buttonsWired`). 목록 도착 전에 눌러도 `Show` 가 조용히 빠져나온다
- 처음 열면 0번, 이후에는 마지막으로 보던 인덱스(명세 5-3)
- `OpenFor(string)`: `pendingSuspectId` 를 먼저 적어 두고 → `OpenNotebook()` → `SwitchTab(tabIndex)`. `SwitchTab` 이 페이지를 켜면 `OnEnable` 이, 이미 켜져 있었으면 `OpenFor` 끝에서 반영한다. 목록을 아직 못 받았으면 도착 뒤에 선택한다. **이번 범위에서 부르는 곳은 없다**
- 문구는 서버 값 그대로(`name`·`profile`·`relations`). 가공하지 않는다
- 긴장도·심문 기록·비밀은 넣지 않았다(명세 5-6)

## 7. 통합이 할 일

명세 6장을 실제 필드 이름으로 풀어 적는다.

**1) 초상화 촬영**
- Main_Scene 을 연 상태에서 메뉴 **`CrimeScene` → `용의자 초상화 찍기`**
- 어두우면 **`CrimeScene` → `용의자 초상화 찍기 (보조 조명 강제)`** 로 다시
- 콘솔에 `[SuspectPortraitCapture] <id> → Assets/Resources/SuspectPortraits/<id>.png (512×512, NKB)` 가 5줄 나오는지. "대상이 N명입니다" 경고가 뜨면 `SuspectEntrance.suspectId` 인스펙터 값부터 채운다
- 찍힌 PNG 5장의 임포트 타입이 `Sprite (2D and UI)` 인지 확인(스크립트가 맞춰 두지만 눈으로 한 번)
- 씬을 저장하지 말 것(임시 오브젝트는 저장되지 않게 만들었지만, 꺼진 용의자를 켠 경우 dirty 가 될 수 있다)

**2) 수첩 용의자 탭 (`Noteebook_Canvas`)**
- 방 탭 상세보기와 모양을 맞춘 **마지막 탭**으로 `용의자` 버튼·페이지 추가
- `NotebookManager.tabPages`·`tabButtons` 배열 **끝에** 추가. **`memoInputs` 는 건드리지 않는다**(메모 키가 `NotebookMemo_Tab_<index>` 라 어긋난다)
- 페이지 오브젝트에 `SuspectNotebookTab` 부착. 연결할 필드:

| 필드 | 넣을 것 |
|---|---|
| `notebookManager` | 비워도 된다(부모에서 찾는다). 명시 연결 권장 |
| `tabIndex` | 배열에 넣은 위치. 모르겠으면 `-1` 로 두면 스스로 찾는다 |
| `suspectButtons` | 왼쪽 용의자 버튼 5개 (서버 순서 = `suspect_id` 오름차순: `beautiful`, `director`, `reporter`, `screening`, `swan`) |
| `suspectButtonLabels` | 그 버튼들의 TMP 글자 5개 (선택. 넣으면 서버 이름으로 덮어쓴다) |
| `portraitImage` | 오른쪽 큰 초상화 `Image` |
| `nameText` / `profileText` / `relationsText` | 이름·프로필·관계 TMP |
| `emptyText` | 서버 실패 안내 TMP (선택) |
| `serverBaseUrl` | 기본값 `http://15.165.65.99:3000` — `ChatManager`·`RoundState` 와 같은지 확인 |
| `portraitResourceFolder` | 기본 `SuspectPortraits` 그대로 |

- `profileText` 는 긴 문장이 들어오므로 TMP 의 Auto Size 나 스크롤을 고려할 것(서버 `profile` 은 문장 단위로 길다)

**3) 선택 창 슬롯 5개**
- 슬롯 안 `Image` 는 **비워 둔다**(게이트가 런타임에 채운다). 크기·위치만 맞추고, 512×512 정사각이므로 **정사각으로** 잡는다
- 슬롯의 `SuspectSelectRoundGate` 인스펙터에 새 필드 3개가 생겼다: `portraitImageName`(기본 `Image`), `portraitResourceFolder`(기본 `SuspectPortraits`), `hidePortraitWhenMissing`(기본 true). 슬롯 안 초상화 오브젝트 이름이 `Image` 가 아니면 첫 필드를 바꾼다

**4) `leave_Button` 끄기**
- 슬롯 **씬 인스턴스** 5개에서 `leave_Button` 을 비활성화. **`Assets/Jiho/Prefabs/Suspect_Slot.prefab` 원본은 고치지 않는다**(씬 덮어쓰기)

**5) Play 확인**
- 선택 창에 5명 사진 / 라운드를 마친 용의자는 사진까지 흐려짐 / 수첩 Tab → 용의자 탭에서 5명 사진·이름·프로필 / 기존 방 탭 메모 유지 / 콘솔 에러 0
- **사진을 새로 찍었으면 Play 를 다시 시작한다** — 로드 결과(없음 포함)를 캐시한다

**6) 커밋 범위**
- 씬·`Assets/Resources/SuspectPortraits/*.png`·`.meta` 를 통합 브랜치에. `Assets/Main` 이 섞이므로 **사용자가 직접 머지**

## 8. 남은 것 / 확인 필요

- 실제 촬영 결과(프레이밍·밝기)는 보지 못했다. 3장 상수 조정이 필요하면 통합이 보고하고 브레인이 판단
- `Resources.Load` 결과를 캐시하므로 Play 중 사진 교체는 반영되지 않는다(위 5번)
- `SuspectEntrance` 가 꺼진 채로 씬에 있으면 촬영 시 씬이 dirty 가 될 수 있다. 실제로 꺼져 있는지는 에디터에서 확인 필요
- 프로필 문구 다듬기, 심문창 사진, 수첩 증거 목록(UNITY-46), 지목 UI 연결은 범위 밖(명세 7장)

---

## S3 결함 수정

- 세션 `[S2] 초상화 도구 S3 결함 수정`, 2026-09-23
- 입력: S3 보고 `Docs/Reviews/2026-09-23_S3_SuspectPortraits.md`(origin/main `9610c7e`), 브레인 결정
- 대상: PR #231 `feat/suspect-portraits` head `90e077d` 에 이어서 커밋

### 고친 것

| 결함 | 파일·줄 (`90e077d` 기준) | 수정 |
|---|---|---|
| **D1** (중) — 비활성 조상 아래 용의자가 배경만 찍히고 성공으로 기록 | `Assets/Jeong/Editor/SuspectPortraitCapture.cs:103`, `:162` | `activeSelf` → `activeInHierarchy` 판단 2곳 추가 |
| **D4** (하) — `facing` 이 수직이면 0 벡터가 빠져나감 | 같은 파일 `:124-127` | 평탄화 → 길이 검사 → `Vector3.forward` 대체 순서로 교체 |

**D1 — 건너뛰기 동작.** 두 곳에서 본다.

1. **촬영 시작 전** (`CaptureOne` 진입 직후, 기존 `SetActive(true)` 바로 뒤). 자기를 켰는데도 `activeInHierarchy` 가 false 면 = 조상이 꺼져 있다. **조상은 켜지 않는다**(씬 오염). 켰던 자신만 원복하고 `LogWarning` 한 줄 뒤 `return null`.
   ```
   [SuspectPortraitCapture] <id>: 조상 오브젝트가 꺼져 있어 화면에 그려지지 않습니다. 배경만 찍히므로 건너뜁니다 — 부모를 켠 뒤 다시 실행하세요.
   ```
2. **렌더 직전** (`camera.targetTexture` 설정 뒤, `camera.Render()` 앞). 그 사이에 무언가가 대상을 껐으면 저장하지 않고 `return null`.
   ```
   [SuspectPortraitCapture] <id>: 렌더 직전에 비활성 상태여서 배경만 찍힙니다. 저장하지 않고 건너뜁니다.
   ```

두 경로 모두 `return null` 이므로 `File.WriteAllBytes` 에 닿지 않고, `CaptureOne` 이 null 을 돌려주면 `Capture` 의 `saved` 가 늘지 않는다 → **빈 배경 PNG 가 저장되지도, 마지막 요약 `완료: N/M장` 의 성공 수에 들어가지도 않는다.** `Assets/Resources/SuspectPortraits/<id>.png` 가 이전 촬영에서 남아 있다면 그 파일은 그대로 유지된다(덮어쓰지 않는다). 2번 경로는 임시 카메라·RT 를 만든 뒤라 `finally` 의 정리를 그대로 탄다.

**D4 — 순서.** 기존은 길이 검사가 평탄화보다 앞이라, `transform.forward` 가 (거의) 수직일 때 `facing.y = 0f` 가 만든 0 벡터를 아무도 잡지 못하고 `Normalize()` 가 0 을 그대로 돌려줬다. 평탄화를 먼저 하도록 두 줄을 맞바꿨다 — 이제 수직 forward 는 `Vector3.forward` 로 대체된다.

### 고치지 않은 것 (브레인 결정)

- **D2** (하, `SuspectNotebookTab.OpenFor`) — 호출처가 아직 없다. `OpenFor` 위 XML 주석에 한 줄만 남겼다: *"탭이 열린 채 이전 조회가 실패한 상태에서는 재조회하지 않는다 — UNITY-71 연결 때 고칠 것 (S3 D2)"*. S3 가 적은 권고 코드가 그대로 쓸 만하다
- **D3** (하, 임시 카메라 `cullingMask` 미제한) — 촬영 결과 5장을 보고 브레인이 판단한다. 값(레이어 지정 / `BackDepth` 축소)은 실물을 봐야 정해진다

### 컴파일

```
Unity.exe -batchmode -quit -nographics -projectPath <워크트리> -logFile <로그>
```

Unity 2022.3.62f3, 워크트리 detached `90e077d` + 위 수정.

| | |
|---|---|
| `error CS` | **0** |
| `warning CS` | **0** |
| `Compilation failed` | 0 |
| 종료 | `Exiting batchmode successfully now!`, 종료 코드 **0** |

임포트 부산물 `.vscode/settings.json`·`ProjectSettings/ShaderGraphSettings.asset` 은 `git checkout --` 으로 원복했다. 커밋 범위는 `Assets/Jeong/` 2개 + 이 보고서뿐이다.

### 남은 것

- **에디터 실행은 여전히 없다.** 워크트리에 에디터가 없어 촬영 경로는 이번에도 실행되지 않았다. S3 보고 6장의 통합 확인 목록은 그대로 유효하다
- D1 수정이 실제로 발동하는지(= Main_Scene 의 `SuspectEntrance` 5개 중 조상이 꺼진 것이 있는지)는 촬영 로그로 드러난다. `완료: N/5장` 의 N 이 5보다 작으면 그 위 경고 줄을 본다
- 작업 보드는 건드리지 않았다. UNITY-222 는 VERIFIED 그대로이고, 재검증 여부는 브레인이 정한다
