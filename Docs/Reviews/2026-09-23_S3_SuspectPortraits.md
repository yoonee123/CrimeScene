# S3 검증 보고: 용의자 초상화·슬롯 사진·수첩 용의자 탭 (UNITY-222)

- 세션 `[S3] 용의자 초상화·수첩 탭 검증`, 2026-09-23
- 대상 **PR #231** `feat/suspect-portraits`, head `90e077d`
- 입력: 명세 `Docs/Specs/Suspect_Portraits_Notebook.md`(origin/main), S2 보고 `Docs/Reviews/2026-09-23_S2_SuspectPortraits.md`
- 방법: `git checkout --detach 90e077d` 후 범위 확인 → 배치모드 컴파일 재현 → 어셈블리 분리 확인 → 명세 3·4·5·7장 코드 대조
- **워크트리에 에디터가 없다.** 촬영·씬 배치·Play 확인은 하지 않았다(통합 몫). 아래 판정은 컴파일과 코드 대조까지다

---

## 1. 판정

**통과 (VERIFIED).** 명세 3·4·5장 요구를 모두 만족하고 7장 경계를 넘지 않았다. 컴파일 `error CS` 0·`warning CS` 0, 에디터 스크립트가 플레이어 어셈블리에 섞이지 않는 것을 독립 확인했다.

결함 **4건**(중 1, 하 3). **어느 것도 통합을 막지 않는다** — 중 1건은 통합이 촬영 결과 5장을 눈으로 보면 그 자리에서 드러나고, 하 3건은 현재 호출 경로에서 발생하지 않는다. 채택 판단과 수정 라운드 편성은 브레인 몫이다.

## 2. 변경 범위

`git diff --stat origin/main...90e077d` — 9개 파일, 802줄 추가, 삭제 0.

| 경로 | |
|---|---|
| `Assets/Jeong/Editor/SuspectPortraitCapture.cs` (+meta) | 신규 252줄 |
| `Assets/Jeong/Editor.meta` | 신규 폴더 meta |
| `Assets/Jeong/Scripts/SuspectNotebookTab.cs` (+meta) | 신규 306줄 |
| `Assets/Jeong/Scripts/SuspectSelectRoundGate.cs` | 수정 +64줄 |
| `Assets/Resources/SuspectPortraits.meta`, `SuspectPortraits/.gitkeep` | 빈 폴더 고정 |
| `Docs/Reviews/2026-09-23_S2_SuspectPortraits.md` | S2 보고 |

**팀원 폴더(`Assets/Jiho`·`Assets/Sleepyeon`·`Assets/Yeonju`)·`Assets/Main`·씬·프리팹·`Packages`·`ProjectSettings` 는 하나도 없다.** 명세가 지정한 범위 그대로다.

`Assets/Resources/` 는 프로젝트 `CLAUDE.md` 2절 담당 폴더 표에 없지만, 명세가 `Assets/Resources/SuspectPortraits/` 를 이번 범위로 지정했고 선례(`Assets/Resources/ItemIcons/`)가 있다. `.gitkeep` 은 dot-file 이라 Unity 가 임포트하지 않고(=`.meta` 가 필요 없고), 폴더 `.meta` 는 커밋돼 있어 GUID 가 고정된다. 문제 없다.

## 3. 컴파일

```
Unity.exe -batchmode -quit -nographics -projectPath <워크트리> -logFile <로그>
```

Unity 2022.3.62f3, 워크트리 `90e077d`(detached), Library 없는 상태에서 전체 임포트부터.

| | |
|---|---|
| `error CS` | **0** |
| `warning CS` | **0** |
| `Compilation failed` | 0 |
| 종료 | `Exiting batchmode successfully now!`, 종료 코드 **0** |

**어셈블리 분리 — 독립 확인.** S2 는 csproj 로 확인했다고 적었는데, 이번에는 Bee 가 실제로 컴파일에 넘긴 파일 목록(`Library/Bee/artifacts/*.dag/*.rsp`)으로 다시 봤다.

| | `Assembly-CSharp.rsp` (런타임/빌드) | `Assembly-CSharp-Editor.rsp` |
|---|---|---|
| `SuspectPortraitCapture.cs` | **0** | 1 |
| `SuspectNotebookTab.cs` + `SuspectSelectRoundGate.cs` | 2 | 0 |

프로젝트에 `.asmdef` 가 하나도 없어 Unity 의 `Editor` 특수 폴더 규칙이 그대로 적용됐다. **촬영 도구는 플레이어 빌드에 들어가지 않는다.**

**임포트 부산물 원복.** 배치모드가 `.vscode/settings.json`·`ProjectSettings/ShaderGraphSettings.asset` 두 개를 고쳤다(S2 가 본 것과 같다). `git checkout --` 으로 되돌려 작업 트리는 깨끗하다.

## 4. 명세 대조

### 3장 — 촬영 도구 (`SuspectPortraitCapture.cs`)

| 요구 | 결과 |
|---|---|
| 3-1 `SuspectEntrance` 중 서버 ID 5개만 대상, 5명이 아니면 경고 | OK — `FindObjectsOfType<SuspectEntrance>(true)` + `ServerSuspectIds` 필터, 0명이면 LogWarning 후 중단, 5명이 아니면 LogWarning |
| 3-2 머리 본 → 없으면 `Renderer.bounds` 상단 | OK — `TryResolveHead`: `Animator.isHuman` → `HumanBodyBones.Head`, 실패 시 합친 bounds 의 94% 높이. 둘 다 없으면 경고 후 건너뛴다 |
| 3-3 단색 배경 `#1E1E1E` | OK — 불투명 채택. 투명 대신 불투명을 고른 이유를 S2 가 적었고(URP 알파 결과가 렌더러 설정에 좌우됨) 명세가 S2 재량으로 둔 항목이다 |
| 3-4 RenderTexture 512 → Texture2D → PNG, **임시 오브젝트·RT 반드시 정리** | OK — **try/finally 로 예외가 나도 정리된다.** `RenderTexture.active` 복원 → `Texture2D` `DestroyImmediate` → `RenderTexture.Release()` + `DestroyImmediate` → 카메라·조명 `DestroyImmediate` → 껐던 오브젝트 원복. `CaptureOne` 은 자기 예외를 `catch` 해 LogError 로 삼키므로 한 명이 실패해도 나머지가 계속된다 |
| 3-5 `ImportAsset` 후 텍스처 타입 `Sprite`, 있으면 덮어쓰기 | OK — `ApplySpriteImportSettings`(`TextureImporterType.Sprite`, `SpriteImportMode.Single`, mipmap off, Clamp) + `SaveAndReimport`. `File.WriteAllBytes` 가 덮어쓴다 |
| 3-6 결과를 콘솔에 한 줄씩 (ID·경로·크기) | OK — `<id> → <경로> (512×512, NKB)` + 마지막에 `완료: N/M장` |
| 3-7 조명은 씬 것을 쓰되, 어두우면 임시 조명 (켰으면 로그) | OK — 켜진 방향광이 없을 때만 자동으로 켜고, 어느 쪽을 택했는지 로그. **강제 메뉴를 하나 더 뒀다**(`(보조 조명 강제)`) — 코드를 고치지 않고 통합이 둘을 비교할 수 있다. 명세보다 낫다 |
| 씬을 저장하지 않는다 | OK — 저장 호출이 코드 어디에도 없다. 임시 오브젝트는 `HideFlags.HideAndDontSave` |
| 꺼진 오브젝트를 켰다 되돌릴 때 원상복구 | **미흡** — `finally` 에서 `SetActive(false)` 로 복구하지만 **조상의 활성 상태를 보지 않는다** → 결함 D1 |

명세에 없던 추가: `farClipPlane = 0.6 + 0.8` 로 머리 뒤 배경 지오메트리를 잘라 낸다. 의도는 타당하나 근거리 소품은 남는다(D3).

### 4장 — 슬롯 초상화 (`SuspectSelectRoundGate.cs`)

| 요구 | 결과 |
|---|---|
| 4-1 인스펙터 3필드 | OK — `portraitImageName`("Image")·`portraitResourceFolder`("SuspectPortraits")·`hidePortraitWhenMissing`(true) |
| 4-2 매핑을 아는 시점마다 주입 | OK — `OnEnable`(:73, 직전 응답 매핑으로 즉시) + `/api/suspects` 응답 직후(:130) 두 곳 |
| 4-3 `Resources.Load` 캐시 | OK — `Dictionary<string, Sprite>` 에 **null 까지** 캐시 |
| 4-4 회색 처리와 함께 흐려짐 | OK — 회색 처리는 슬롯 `CanvasGroup.alpha`, 초상화는 자식 `Image.sprite`/`.enabled` — 서로 다른 축이라 충돌하지 않고, 자식이므로 alpha 가 함께 먹는다 |
| 4-5 매핑을 모르면 안 건드린다 | OK — `slotSuspectIds == null` 즉시 return, 슬롯별로도 id 가 비면 `continue` |
| 스프라이트가 없을 때 | OK — `image.enabled = false`(`hidePortraitWhenMissing` false 면 손대지 않음) + `Debug.Log` 한 줄. 사진이 생기면 `enabled = true` 로 돌아온다 |
| `OnDisable` 정리 | OK — 기존 그대로: fetch 코루틴 `StopCoroutine`, `RoundState.OnChanged` 구독 해제. 초상화 쪽은 새로 잡은 자원이 없다 |

`FindDeep` 은 깊이 우선으로 첫 번째 일치를 쓴다. `Assets/Jiho/Prefabs/Suspect_Slot.prefab` 안에 `Image` 라는 이름은 **하나뿐**(프리팹 YAML 의 `m_Name` 전수 확인)이라 현재 프리팹에서는 모호하지 않다. 씬 인스턴스에서 이름을 바꿨다면 `portraitImageName` 으로 맞춘다.

타이밍도 확인했다. `SuspectManager` 는 창이 열릴 때마다 슬롯을 전부 `SetActive(false)` 했다가 `loopCount` 만큼 다시 켜는데(`SuspectManager.cs:143-158`), 초상화는 `GameObject.SetActive` 가 아니라 `Image.enabled`/`.sprite` 라 그 토글에 지워지지 않는다.

### 5장 — 수첩 탭 (`SuspectNotebookTab.cs`)

| 요구 | 결과 |
|---|---|
| `NotebookManager` 무수정 | OK — `OpenNotebook()`·`SwitchTab(int)`·`tabPages` 만 읽는다. 셋 다 `public`(`NotebookManager.cs:8,133,173`) 확인. diff 에 그 파일이 없다 |
| 5-1 `OnEnable` 에 목록 없으면 1회 조회, 보관, `Refresh()` 공개 | OK |
| 5-2 버튼 i → 초상화·`name`·`profile`·`relations`. **서버 값 그대로** | OK — `?? ""` 외에 어떤 가공도 없다. 자르기·치환·번역 없음 |
| 5-3 처음엔 0번, 이후 마지막으로 보던 것 | OK — `selectedIndex` 유지 |
| 5-4 서버 실패 → `emptyText` 안내, 버튼 유지, 다시 열면 재시도 | OK — `suspects` 를 null 로 남겨 다음 `OnEnable` 이 재시도. 문구도 명세 그대로 |
| 5-5 `OpenFor(string)` 가 목록 수신 전에 불려도 된다 | **미흡** — 대부분의 경로는 `pendingSuspectId` 로 맞지만 한 경로가 빈다 → 결함 D2 |
| 5-6 긴장도·심문 기록·비밀 없음 | OK |
| `tabIndex = -1` 자동 탐색 | OK — `tabPages` 에서 자기 `gameObject` 를 찾아 캐시, 못 찾으면 `OpenFor` 에서 경고 |

`SuspectRow` 가 서버 응답(`Server/index.js:566` — `suspect_id, name, profile, relations, arrest_status`)과 맞는다. `relations` 를 `string` 으로 받는 것은 이미 돌고 있는 `SuspectManager.StaticSuspectData`(`SuspectManager.cs:15`)와 같은 선언이라 타입 위험이 없다. 버튼 리스너는 `buttonsWired` 로 한 번만 붙어 중복 등록이 없다.

### 7장 — 경계

| 하지 않기로 한 것 | 확인 |
|---|---|
| 심문창에 사진 | OK — `Inter_UI`·`ChatManager` 변경 0 |
| 프로필 문구 가공·번역, DB 값 수정 | OK — 문자열 가공 0, `Server/` 변경 0 |
| 수첩 증거 목록·심문 기록·비밀 | OK — 없음 |
| `NotebookManager`·`RoomInventoryManager`·`SuspectManager` 코드, 팀원 프리팹 원본 | OK — diff 에 없음 |
| 지목 UI(UNITY-71) 연결 | OK — `OpenFor` 를 부르는 곳이 코드 어디에도 없다 |

## 5. 결함

### D1 (중) — 비활성 조상 아래의 용의자는 배경만 찍히는데 성공으로 기록된다

`Assets/Jeong/Editor/SuspectPortraitCapture.cs:103`

```csharp
bool wasInactive = !subject.activeSelf;
```

`activeSelf` 만 본다. **부모가 꺼져 있으면** `subject.SetActive(true)` 를 해도 `activeInHierarchy` 는 여전히 false 라 렌더러가 돌지 않는다. 그런데 카메라 배치는 정상으로 끝난다 — `Transform.position` 과 `Animator.GetBoneTransform` 은 비활성 오브젝트에서도 값을 돌려주기 때문이다. 결과적으로 `camera.Render()` 가 배경색만 남기고, `CaptureOne` 은 이를 성공으로 보아 `[SuspectPortraitCapture] <id> → Assets/Resources/SuspectPortraits/<id>.png (512×512, NKB)` 를 찍는다. **경고가 없다.**

재현: Main_Scene 에서 `SuspectEntrance` 5개 중 하나의 **부모** 오브젝트를 비활성화 → `CrimeScene/용의자 초상화 찍기` → 그 id 의 PNG 가 단색 `#1E1E1E` 한 장.

권고: `activeSelf` 대신 `activeInHierarchy` 로 판단하고, 꺼진 조상이 있으면 건너뛰며 경고를 낸다(조상까지 켜면 씬 오염이 커진다). 최소한 렌더 직전 `activeInHierarchy == false` 면 `LogWarning` 한 줄.

영향: Main_Scene 의 `SuspectEntrance` 5개가 실제로 활성인지는 **에디터에서 봐야 안다**(씬 파일 텍스트로 판단하지 않는다 — `~/.claude/CLAUDE.md` 5장). 다만 통합이 찍힌 5장을 눈으로 확인하는 절차가 이미 있어(S2 보고 7장 1번), 발생해도 그 자리에서 잡힌다. 그래서 차단 사유로 보지 않는다.

### D2 (하) — `OpenFor` 가 "탭이 열린 채 이전 조회가 실패한" 상태에서 아무것도 하지 않는다

`Assets/Jeong/Scripts/SuspectNotebookTab.cs:110-128`

```csharp
if (isActiveAndEnabled && suspects != null) ApplyPendingOrSelection();
```

재현: 서버를 끈 채 수첩 → 용의자 탭을 연다(`emptyText` 표시, `suspects == null`, 코루틴은 끝나 `fetchRoutine == null`). 서버를 켜고, **탭이 열린 그대로** 다른 스크립트가 `OpenFor("director")` 를 부른다 → `OpenNotebook()` 은 이미 열려 no-op, `SwitchTab(index)` 도 이미 그 탭이라 페이지 `SetActive(true)` 가 상태를 바꾸지 않아 `OnEnable` 이 뜨지 않는다 → 128줄 조건이 false → **재조회가 시작되지 않는다.** 화면은 실패 안내 그대로다. 명세 5-5 "목록을 아직 못 받았으면 받은 뒤에 선택한다" 를 이 경로에서만 만족하지 못한다(`pendingSuspectId` 는 남아 다음번 탭 재개방 때 반영된다).

권고:

```csharp
if (!isActiveAndEnabled) return;
if (suspects != null) ApplyPendingOrSelection();
else if (fetchRoutine == null) fetchRoutine = StartCoroutine(FetchRoutine());
```

영향: **이번 범위에 `OpenFor` 호출처가 없다**(명세 5-5 가 그렇게 적었고 코드에서도 확인했다). 지목 UI(UNITY-71)를 붙일 때 드러난다.

### D3 (하) — 임시 카메라의 `cullingMask` 를 제한하지 않는다

`Assets/Jeong/Editor/SuspectPortraitCapture.cs:131-148`

`farClipPlane = CameraDistance + BackDepth`(1.4m)로 먼 배경은 잘리지만, **머리 뒤 0.8m 안에 있는 것**은 그대로 찍힌다. 심문실에 용의자들이 나란히 앉아 있으면 옆 사람 어깨·의자 등받이·탁상 소품이 프레임에 들어올 수 있다. 재현은 촬영 결과 5장을 보는 것으로 충분하다. 고치려면 레이어를 하나 쓰거나 `BackDepth` 를 줄인다 — 어느 쪽도 실물을 보기 전에는 값을 정할 수 없으므로, 통합이 결과를 보고하고 브레인이 판단할 항목이다.

### D4 (하) — `facing` 이 수직이면 카메라가 머리와 같은 자리에 놓인다

`Assets/Jeong/Editor/SuspectPortraitCapture.cs:124-129`

```csharp
Vector3 facing = subject.transform.forward;
if (facing.sqrMagnitude < 0.0001f) facing = Vector3.forward;  // 0 검사가 먼저
facing.y = 0f;                                                 // 평탄화가 나중
facing.Normalize();
```

0 벡터 검사를 평탄화 **앞**에서 한다. `transform.forward` 가 (거의) 수직이면 `facing.y = 0` 이 0 벡터를 만들고 `Normalize()` 가 그대로 0 을 돌려준다 → `cameraPosition == headPosition` → `Quaternion.LookRotation(Vector3.zero)` 가 에러 로그를 내고 회전이 미정의가 된다. 서 있거나 앉아 있는 캐릭터에서는 일어나지 않는다. 순서만 바꾸면(평탄화 → 길이 검사 → `Vector3.forward` 대체) 끝난다.

### 참고 (결함으로 세지 않음)

- **Play 중 사진 교체가 반영되지 않는다.** 두 스크립트 모두 `Resources.Load` 결과를 null 까지 캐시한다. 명세 4-3 이 요구한 동작이고 S2 가 통합 체크리스트에 "사진을 새로 찍었으면 Play 재시작" 을 적어 뒀다.
- **`StopCoroutine` 으로 끊긴 코루틴에서 `using (UnityWebRequest)` 의 Dispose 가 보장되지 않는다.** 기존 `SuspectSelectRoundGate` 와 같은 패턴이고 이번 PR 이 새로 들인 것이 아니다.
- **`Show(index)` 가 범위 밖 인덱스를 조용히 0 으로 낮춘다**(`SuspectNotebookTab.cs:213`). 버튼이 용의자 수보다 많으면 마지막 버튼이 첫 용의자를 연다. 5명 고정이라 실무상 드러나지 않는다.

## 6. 통합이 확인해야 할 것

1. **`camera.Render()` 가 URP 에서 실제로 그림을 만드는지.** 워크트리에 에디터가 없어 촬영 경로는 **한 번도 실행되지 않았다.** 메뉴를 눌러 로그 5줄과 PNG 5장이 나오는지가 첫 관문이다
2. **찍힌 5장이 단색이 아닌지 눈으로 확인** (D1). "대상이 N명입니다" 경고가 뜨면 `SuspectEntrance.suspectId` 인스펙터 값부터 채운다
3. 프레이밍·밝기 확인. 어두우면 `CrimeScene/용의자 초상화 찍기 (보조 조명 강제)` 로 다시 찍어 비교. 옆 사람·소품이 들어오면 D3 로 보고
4. PNG 5장의 임포트 타입이 `Sprite (2D and UI)` 인지
5. 슬롯 안 초상화 오브젝트 **이름이 `Image`** 인지. 다르면 `SuspectSelectRoundGate.portraitImageName` 을 맞춘다. 슬롯 `Image` 는 **비워 두고** 512×512 정사각에 맞춰 정사각으로 잡는다
6. 수첩은 **마지막 탭**으로 추가하고 `NotebookManager.tabPages` **와** `tabButtons` **둘 다** 배열 끝에 넣는다 — `SwitchTab` 은 `tabPages.Length` 로만 인덱스를 막고 `tabButtons` 는 따로 순회하므로, 버튼을 빠뜨리면 탭 글자 알파가 어긋난다. **`memoInputs` 는 건드리지 않는다**(메모 키가 `NotebookMemo_Tab_<index>`)
7. `SuspectNotebookTab.serverBaseUrl` 이 `ChatManager`·`RoundState` 와 같은 값인지
8. `profileText` 는 긴 문장이 들어온다 — Auto Size 나 스크롤 확보
9. 사진을 새로 찍었으면 **Play 를 다시 시작**한다(캐시)
10. `leave_Button` 은 **씬 인스턴스에서만** 끈다. `Assets/Jiho/Prefabs/Suspect_Slot.prefab` 원본 무수정
11. Play 확인: 선택 창 5명 사진 / 라운드를 마친 용의자는 사진까지 흐려짐 / 수첩 Tab → 용의자 탭에서 5명 사진·이름·프로필 / **기존 방 탭 메모 유지** / 콘솔 에러 0
12. 씬과 `Assets/Resources/SuspectPortraits/*.png`·`.meta` 는 통합 브랜치에. **`Assets/Main` 이 섞이므로 사용자가 직접 머지**

## 7. 검증 한계

- 에디터·Play Mode·실제 촬영은 하지 않았다. 컴파일과 코드 대조까지다
- 씬 내용(용의자 오브젝트의 활성 상태, 슬롯 `Image` 이름, 수첩 계층)은 **텍스트로 판단하지 않았다.** 프리팹 `m_Name` 전수 확인과 스크립트 참조 개수(Main_Scene 에 `SuspectEntrance` 5개)까지만 봤다
- 서버 `GET /api/suspects` 는 라우트 코드(`Server/index.js:564-568`)로만 응답 형태를 확인했다. 실제 호출은 하지 않았다
