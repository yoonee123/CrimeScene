---
task: UNITY-222
role: S2
---
# 명세: 용의자 초상화와 수첩 용의자 상세보기 탭

- 작성: `[브레인] CrimeScene` 세션, 2026-09-23. **상태: 확정**(⚠ 항목은 제안값). 근거: 2026-09-23 사용자 결정(사진은 수첩 상세보기와 선택 창 슬롯 두 곳, 프로필 문구는 일단 서버 값 그대로 연결)
- Jira **UNITY-222**. 관련: UNITY-221(라운드제 — `SuspectSelectRoundGate` 를 여기서 확장), UNITY-46(수첩 증거 목록, 팀원)
- 담당: 정서윤. 범위: **`Assets/Jeong/Scripts/`(수정 1개·신규 1개) + `Assets/Jeong/Editor/`(신규 1개) + `Assets/Resources/SuspectPortraits/`(생성물)**. 씬·프리팹 배치는 통합(6장)
- **팀원 코드·프리팹 원본은 고치지 않는다.** 수첩(`Assets/Sleepyeon/SourceCode/NotebookManager.cs`)과 용의자 슬롯(`Assets/Jiho/Prefabs/Suspect_Slot.prefab`)은 **인스펙터 연결과 씬 인스턴스 덮어쓰기**로만 다룬다

---

## 1. 현재 상태 (2026-09-23 조사)

| 곳 | 사실 |
|---|---|
| `NotebookManager`(김서연, Main_Scene) | `tabPages: GameObject[]`·`tabButtons: Button[]`·`memoInputs: TMP_InputField[]` 를 인스펙터로 받고, `SwitchTab(int)`·`OpenNotebook()`·`CloseNotebook()` 이 공개돼 있다. 탭을 늘리려면 **배열에 한 칸 더 넣으면 된다**(코드 수정 불요). 메모 저장 키는 `NotebookMemo_Tab_<index>` 라 **새 탭은 마지막에 추가**해야 기존 메모가 어긋나지 않는다 |
| `Suspect_Slot.prefab`(한지호) | 자식 `Image`(초상화 자리, 지금 비어 있음), `Name_Text(TMP)`, `Seate_Text(TMP)`, `interrogate_Button`, **`leave_Button`**(글자 없는 이미지 버튼) |
| `SuspectManager`(한지호) | 선택 창이 열릴 때마다 `GET /api/suspects`(`ORDER BY suspect_id`) 응답 i 번째를 `prePlacedSlots[i]` 에 채운다. 이름·심문 횟수·버튼만 건드리고 **`Image` 는 건드리지 않는다** |
| `SuspectSelectRoundGate`(우리, 2026-09-18) | 선택 창에 덧붙여, 슬롯 i ↔ `suspect_id` 를 같은 출처·같은 순서로 알고 있다(`slotSuspectIds`). 다 쓴 용의자를 회색 처리한다 |
| 서버 `GET /api/suspects` | `{suspect_id, name, profile, relations, arrest_status}` (DB `suspects`) |
| 초상화 | 없다. 용의자 모델은 씬의 `SuspectEntrance` 5개(`beautiful`·`director`·`reporter`·`screening`·`swan`) |

## 2. 결정

1. **초상화는 PNG 파일**이다. 실시간 렌더(RenderTexture)는 쓰지 않는다 — 조명·구도 관리 비용이 크다
2. 저장 위치는 **`Assets/Resources/SuspectPortraits/<suspect_id>.png`**. 증거 아이콘(`Assets/Resources/ItemIcons/`)과 같은 방식이라 코드에서 이름으로 불러 쓴다
3. 사진이 들어가는 곳은 **두 곳뿐**이다: 선택 창 슬롯의 `Image`, 수첩 용의자 상세보기. **심문창에는 넣지 않는다**
4. 슬롯 사진은 **`SuspectSelectRoundGate` 가 넣는다.** 슬롯마다 손으로 끼우지 않는다 — 이 컴포넌트가 이미 슬롯↔용의자 매핑을 갖고 있어 순서가 바뀌어도 어긋나지 않는다
5. 수첩 상세보기의 프로필 문구는 **서버 값(`profile`·`relations`)을 그대로** 보여 준다. 문구 다듬기는 나중 작업
6. 슬롯의 `leave_Button` 은 **씬 인스턴스에서 끈다**(프리팹 원본 무수정)

## 3. 초상화 촬영 도구 (`Assets/Jeong/Editor/SuspectPortraitCapture.cs`, 신규)

에디터 전용. 메뉴 **`CrimeScene/용의자 초상화 찍기`**.

1. 열려 있는 씬에서 `SuspectEntrance` 를 전부 찾는다. `SuspectId` 가 서버 ID 5개 중 하나인 것만 대상
2. 용의자마다: 임시 카메라를 만들어 **머리 기준**으로 프레이밍한다. 머리 위치는 `Animator.GetBoneTransform(HumanBodyBones.Head)`, 없으면 `Renderer.bounds` 상단 기준(⚠ 제안: 머리에서 앞쪽 0.6m, 눈높이, 시야각 30도 — 인스펙터 대신 스크립트 상수로 두고 결과를 보고 조정)
3. 배경은 **단색**(⚠ 제안: 어두운 회색 `#1E1E1E`)으로 지운다. 배경을 투명하게 하고 싶으면 알파를 살린다(S2 재량, 결과가 깔끔한 쪽)
4. `RenderTexture`(⚠ 제안 512×512) → `Texture2D` → PNG 로 `Assets/Resources/SuspectPortraits/<suspect_id>.png` 에 저장. 임시 오브젝트·RenderTexture 는 반드시 정리한다
5. 저장 뒤 `AssetDatabase.ImportAsset` 로 임포트하고 **텍스처 타입을 `Sprite`(2D and UI)** 로 맞춘다. 이미 있으면 덮어쓴다
6. 결과를 콘솔에 한 줄씩 남긴다(찍은 ID, 경로, 크기). 대상이 5명이 아니면 경고
7. 조명은 씬의 것을 그대로 쓴다. 심문실이 어두워 얼굴이 안 보이면 임시 조명을 하나 켜고 끈다(S2 재량, 켰으면 로그에 적는다)

**주의:** 이 스크립트는 `Assets/Jeong/Editor/` 에 두어 빌드에 들어가지 않게 한다. 씬을 저장하지 않는다(임시 오브젝트를 만들었다 지우기만 한다).

### 3-1. 실측 보정 (2026-09-23 통합, 필수)

첫 촬영에서 5장 모두 못 쓰는 사진(턱·머리카락 초근접)이 나왔다. 통합이 에디터에서 실측한 사실과 그 자리에서 검증한 수정이다. **아래 둘을 반영한다.**

| 실측 | 값 |
|---|---|
| 용의자 모델 높이 | **4.65~5.08 m** (사람 1.7 m 의 2.7~3.0배). `lossyScale` 은 2.60, `beautiful` 만 81.90 |
| 카메라→머리 표면 최단거리 | `director`·`reporter`·`screening` **0.000**(카메라가 머리 메시 안쪽), `swan` 0.008, `beautiful` 0.023 |
| 휴머노이드 Head 본 | `director`·`screening` 은 **`Neck2`** 를 돌려준다(리그마다 다름) |
| 용의자 5명의 위치 | **사실상 같은 좌표**(x −63.0~−63.1, z −26.7~−26.8) 에 겹쳐 서 있다 |

1. **스케일 적응.** 고정 상수(0.6 m·0.8 m·near 0.05) 대신 `unitScale = bounds.size.y / 1.7f` 를 구해 **거리·near·far 를 모두 곱한다**: `거리 = CameraDistance * unitScale`, `near = 0.05f * unitScale`, `far = 거리 + BackDepth * unitScale`. 조준점은 `headPos + up * (0.10f * unitScale)` — `Neck2` 를 돌려주는 리그에서 프레임이 턱으로 내려가는 것을 함께 보정한다
2. **대상 격리.** 찍는 동안 **다른 용의자의 `Renderer.enabled` 를 끄고**, `finally` 에서 원래 값으로 되돌린다. `SetActive` 가 아니라 `Renderer.enabled` 라야 씬이 더러워지지 않는다(통합 실측: 렌더 뒤 `disabled=0`, `sceneDirty=False`). **S3 가 낸 D3(머리 뒤 소품)는 실제로는 "같은 자리에 겹친 다른 용의자 4명" 이었다** — `BackDepth` 조정으로는 풀 수 없다(깊이로 분리되지 않는다)

검증: 통합이 위 둘을 넣은 임시 렌더로 5장 모두 정면 얼굴을 얻었다(배경 단색, 다른 용의자 없음). 재촬영 실측 배율은 director 2.74 · beautiful 2.77 · swan 2.88 · screening 2.91 · reporter 2.99.

**조명: `(보조 조명 강제)` 메뉴를 쓴다** (2026-09-23 통합 비교). 씬 조명만으로는 5장 모두 어둡고 색이 죽는다(특히 `beautiful`). 다섯 장을 같은 조건으로 두는 편이 낫다.

### 3-2. 조준점은 모델 top 기준 (2026-09-23, 미반영 — S2 후속)

`headPos + 0.10 * unitScale` 규칙은 리그마다 Head 본 높이가 달라 재현이 안 된다. `beautiful` 만 Head 본이 머리 위쪽에 있어 조준점이 정수리에 가깝고 얼굴이 아래로 밀렸다.

| id | (모델 top − 조준점) / 배율 |
|---|---|
| director 0.124 · reporter 0.116 · swan 0.105 · screening 0.136 | 비슷하다 |
| **beautiful 0.064** | 혼자 튄다 |

**규칙을 `aimY = bounds.max.y - 0.12f * unitScale` 로 바꾼다**(x·z 는 머리 본 그대로). 통합이 0.10/0.12/0.14 를 렌더해 비교해 0.12 를 골랐고, 잘 나온 넷은 거의 움직이지 않는다. 지금 저장소의 `beautiful.png` 는 통합이 이 규칙으로 따로 찍은 것이라, **도구를 고치기 전에는 메뉴를 다시 눌러도 재현되지 않는다.**

## 4. 선택 창 슬롯 초상화 (`SuspectSelectRoundGate.cs` 수정)

1. 인스펙터: `portraitImageName`(기본 `"Image"`), `portraitResourceFolder`(기본 `"SuspectPortraits"`), `hidePortraitWhenMissing`(기본 true)
2. 슬롯 i 의 `suspect_id` 를 알게 된 시점(`slotSuspectIds` 가 채워질 때)마다, 슬롯 아래에서 `portraitImageName` 이름의 `Image` 를 찾아 `Resources.Load<Sprite>($"{portraitResourceFolder}/{id}")` 를 넣는다. 스프라이트가 없으면 그 `Image` 를 끈다(`hidePortraitWhenMissing` 이 false 면 그대로 둔다)
3. 로드한 스프라이트는 캐시한다(창을 열 때마다 `Resources.Load` 를 반복하지 않는다)
4. 회색 처리(`CanvasGroup` alpha)는 지금 그대로 — 초상화도 함께 흐려진다(의도)
5. 서버 응답이 없어 매핑을 모르면 초상화도 건드리지 않는다

## 5. 수첩 용의자 탭 (`Assets/Jeong/Scripts/SuspectNotebookTab.cs`, 신규)

수첩에 추가되는 **마지막 탭**의 페이지 오브젝트에 붙인다. `NotebookManager` 는 고치지 않는다.

**인스펙터**

| 필드 | 뜻 |
|---|---|
| `notebookManager` | 비면 부모에서 찾는다 |
| `tabIndex` | 이 탭의 인덱스(통합이 배열에 넣은 위치). `-1` 이면 `tabPages` 에서 자기 위치를 찾아 쓴다 |
| `suspectButtons` (Button[5]) | 왼쪽 용의자 목록 버튼 |
| `suspectButtonLabels` (TMP_Text[5], 선택) | 버튼 글자. 비면 건드리지 않는다 |
| `portraitImage` (Image) | 오른쪽 큰 초상화 |
| `nameText`·`profileText`·`relationsText` (TMP_Text) | 이름·프로필·관계 |
| `emptyText` (TMP_Text, 선택) | 서버를 못 읽었을 때 안내 |
| `serverBaseUrl` | 기본값은 `ChatManager`·`RoundState` 와 같게 |
| `portraitResourceFolder` | 기본 `"SuspectPortraits"` |

**동작**

1. 탭 페이지가 켜질 때(`OnEnable`) 아직 목록이 없으면 `GET /api/suspects` 를 한 번 받는다. 순서는 응답 순서(`ORDER BY suspect_id`). 받은 목록은 보관해 다시 열 때 재요청하지 않는다(`Refresh()` 공개 메서드로 다시 받을 수 있게 둔다)
2. 버튼 i 를 누르면 용의자 i 를 보여 준다: 초상화(`Resources.Load`, 없으면 `portraitImage` 를 끄고 로그 한 줄), `name`, `profile`, `relations`. **문구는 서버 값 그대로** 넣는다(줄바꿈만 그대로 살린다)
3. 탭을 처음 열면 첫 번째 용의자를 자동으로 보여 준다. 두 번째부터는 마지막으로 보던 용의자를 기억한다
4. 서버 실패: `emptyText` 에 "용의자 정보를 불러오지 못했습니다." 를 띄우고 버튼은 그대로 둔다. 다시 열면 한 번 더 시도한다
5. **공개 API — 밖에서 이 탭을 여는 길** (다른 화면이 쓸 수 있게 둔다. 이번 범위에서 부르는 곳은 없다)
   - `public void OpenFor(string suspectId)`: 수첩을 열고(`NotebookManager.OpenNotebook`), 이 탭으로 바꾸고(`SwitchTab(tabIndex)`), 그 용의자를 선택한다. 목록을 아직 못 받았으면 받은 뒤에 선택한다
6. 긴장도·심문 기록·비밀은 **넣지 않는다**(이번 범위 밖)

## 6. 통합 메모 (통합 지시서로 옮길 것)

1. 에디터 메뉴로 초상화 5장 생성 → `Assets/Resources/SuspectPortraits/` 확인(스프라이트 타입). 결과가 어두우면 3장 7의 임시 조명 옵션
2. 수첩(`Noteebook_Canvas`)에 **마지막 탭**으로 `용의자` 버튼·페이지 추가 → `NotebookManager.tabPages`·`tabButtons` 배열에 추가(메모를 쓰는 탭이 아니라면 `memoInputs` 는 건드리지 않는다). 페이지에 `SuspectNotebookTab` 부착·필드 연결. 방 탭 상세보기와 모양을 맞춘다
3. 선택 창 슬롯 5개의 `Image` 는 **비워 둔다**(게이트가 런타임에 채운다). 크기·위치만 맞춘다
4. 슬롯 인스턴스 5개에서 **`leave_Button` 을 끈다**(프리팹 원본 무수정, 씬 덮어쓰기)
5. Play 확인: 선택 창에 5명 사진이 보인다 / 라운드를 마친 용의자는 사진까지 흐려진다 / 수첩 Tab → 용의자 탭에서 5명 사진·이름·프로필이 보인다 / 기존 방 탭 메모가 그대로다 / 콘솔 에러 0
6. 씬·`Assets/Resources/SuspectPortraits/`·`.meta` 는 통합 브랜치에 커밋. **`Assets/Main` 이 섞이므로 사용자가 직접 머지**

## 7. 경계 — 하지 않는 것

- 심문창에 사진 넣기(사용자 결정: 넣지 않는다)
- 프로필 문구 다듬기·번역(나중 작업). DB `suspects.profile`·`relations` 값 수정도 이번엔 없다
- 수첩 증거 목록(UNITY-46)·심문 기록 표시·비밀 목록
- `NotebookManager`·`RoomInventoryManager`·`SuspectManager` 코드 수정, 팀원 프리팹 원본 수정
- 지목 UI(UNITY-71)와의 연결
