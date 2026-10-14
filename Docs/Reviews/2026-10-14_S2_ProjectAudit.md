# S2 구현 보고 — 프로젝트 정리 조사 (UNITY-256)

- 작성: `[S2 정리 조사]` 세션, 2026-10-14
- 명세: `Docs/Specs/Project_Audit.md` (PR #446) · 브랜치 `feat/unity-256-project-audit`
- 조사 기준: `origin/main` `0ff2bb4` (2026-10-14, PR #453 까지) · Unity 2022.3.62f3 배치모드. 처음엔 `ab99c2c` 에서 돌렸고, 푸시 전에 최신 main 으로 옮겨 다시 돌렸다 — 차이는 새 스크립트 2개(`VolumeSettings`·`VolumeSlider`)뿐
- 산출: 감사 도구 `Assets/Jeong/Editor/ProjectAudit.cs`(+`.meta`), 이 보고서. **아무것도 지우거나 고치지 않았다**
- 작업 상태: IMPLEMENTED → S3 검증 대기

도구가 쓴 전체 결과(약 620줄)는 8장 명령으로 언제든 다시 만든다. 이 보고서는 그 결과에서 **후보와 판단에 필요한 것**만 담당자별로 옮겼다.

---

## 1. 요약

### 1-1. 담당자별 후보 수

| 담당 | 스크립트 후보(C) | 스크립트 C 보류 | 빌드 밖에서만 쓰임(B) | 중복 의심(D) | 씬 후보 | 씬 보류 | 메인 씬 오브젝트 후보 | 메인 씬 오브젝트 보류 |
|---|---|---|---|---|---|---|---|---|
| 정서윤 | 1 | 2 | 0 | 0 | 1 | 5 | 0 | 22 |
| 한지호 | 0 | 0 | 0 | 0 | 1 | 0 | 5 | 0 |
| 김서연 | 0 | 0 | 2 | 3 | 1 | 0 | 0 | 0 |
| 채연주 | 4 | 0 | 0 | 3 | 2 | 1 | 0 | 0 |
| 통합(`Assets/Main`) | 0 | 0 | 0 | 0 | 0 | 0 | 2 | 0 |
| 기타(`Assets/` 바로 아래) | 0 | 0 | 0 | 0 | 1 | 0 | 0 | 0 |
| **합** | **5** | **2** | **2** | **6** | **6** | **6** | **7** | **22** |

- 스크립트 57개(서드파티 2개 별도): A 46 · B 2 · C 7 · E(에디터 전용) 2. **C 중 5개는 위험도 '확실'** — 손 검색으로도 참조·부착 0 을 확인했다(9-3). 나머지 2개는 오늘(10-14) 머지돼 씬 연결을 기다리는 `VolumeSettings`·`VolumeSlider`(보류)
- 씬 14개: 빌드 2 · 후보 6(모두 '확실') · 보류 6(연습 씬)
- 메인 씬 오브젝트 1,505개, 꺼진 채 저장된 64개 중 후보 29 · 쓰임 35. 후보 29 = 확실 7 + 보류 22(현장 프리팹이 오늘 커밋됨). Missing Script 0
- 중복 의심 D 6개는 분류와 겹친다(C 3 · B 2 · A 1)

### 1-2. 성능 주의 상위 5

| # | 무엇 | 크기 | 권장 조치 (고치지 않았다) |
|---|---|---|---|
| 1 | **아이템 아이콘이 세 벌, 그것도 비압축.** 같은 그림이 `Assets/Resources/ItemIcons/`·`Assets/Assets/Resources/ItemIcons/`·`Assets/Sleepyeon/Image/` 에 있다. 1254×1254 처럼 4의 배수가 아닌 크기라 압축 설정이 켜져 있어도 RGB24/RGBA32 로 들어간다 | `Assets/` 의 비압축 텍스처 84장 임포트 314 MB 중 이 셋이 308 MB(102.6 + 85.1 + 120.4). 같은 이름·크기 파일 29묶음, 남는 사본 원본 99 MB | 한 벌만 남기고(코드는 `Resources.Load("ItemIcons/…")`), 512 정도로 줄이며 4의 배수로 맞춰 압축 |
| 2 | **현장 실시간 그림자 조명 8개** — 방 5개·복도 3개의 Point 라이트가 모두 Realtime + Soft 그림자. Point 그림자는 큐브맵이라 한 개가 6면을 그린다 | 현장 구역 실시간 조명 8 · 그림자 8 | 방 조명 그림자 끄기(또는 방마다 하나 Hard), 복도 조명 그림자 끄기. 관통 QA 때 FPS 로 확인 |
| 3 | **4096 텍스처 13장** — seo `Crime Scene Forensics`(가방·폴리스 라인)와 `Police Department` 천장 | 임포트 170.9 MB | 최대 크기 2048 로(1/4, 약 128 MB 절약) |
| 4 | **긴 소리가 Decompress On Load** — `사무실환경음335715.wav` 60초, `Typewriter.mp3` 79초 (Vorbis 품질 100%) | 불러올 때 PCM 으로 풀려 길이만큼 메모리를 차지(44.1 kHz 스테레오면 각 약 10·14 MB) | 환경음은 Streaming, 타자음은 Compressed In Memory, 품질 70% |
| 5 | **정점이 많은 단일 메시** — 오프닝 전화기 `phone.fbx` 30,454 정점, 심문 용의자 모델(원장 머리카락 48,815 정점 등) | 심문 구역 정점 220,051 · 오프닝 49,180 | 전화기는 저폴리 모델로 교체, 용의자 머리카락은 LOD/데시메이트 검토 |

---

## 2. 스크립트 (명세 3-1)

판정 순서: **E** 에디터 전용(`Editor/` 폴더) → **A** 빌드 경로 의존(빌드 씬 `Login`·`Main_Scene` + 모든 `Resources/` 에셋의 `GetDependencies(…, true)`)에 있음 → A 스크립트가 코드로 쓰면 A → **B** 빌드 밖 씬·프리팹에만 붙음 → B 가 코드로 쓰면 B → 나머지 **C**. **D** 는 분류와 따로 붙인다.

### 2-1. 정서윤 (`Assets/Jeong/`, 35개 — A 30 · C 3 · E 2)

| 파일 | 분류 | 위험도 | 근거 | 비고 |
|---|---|---|---|---|
| `Jeong/Scripts/ZoneTriggerVolume.cs` | C | 확실 | 붙은 곳 0 · 빌드 경로 0 · 코드 참조 0 · 문자열 0 · 마지막 커밋 2026-09-17 | `Game_Flow_Manager.md` 5-1 로 만들었으나 한 번도 배치되지 않았다. 오프닝 출구는 `ZoneDoor`(UNITY-97)가 맡았다. **지우면 문서 4곳**(`201_common.md`·`202_interrogation.md`·`SUMMARY.md`·`Specs/Game_Flow_Manager.md`)도 고친다 |
| `Jeong/Scripts/VolumeSettings.cs` | C | 보류(최근 7일 수정) | 붙은 곳 0 · 참조는 `VolumeSlider`(후보)뿐 · 커밋 2026-10-14 | UNITY-254 로그인 볼륨(PR #434 머지). **씬 연결(통합) 전이라 C 로 보일 뿐** — 통합되면 A. 지우지 않는다 |
| `Jeong/Scripts/VolumeSlider.cs` | C | 보류(최근 7일 수정) | 붙은 곳 0 · 코드 참조 0 · 커밋 2026-10-14 | 위와 같음 |
| `Jeong/Editor/ProjectAudit.cs` | E | — | 이번 도구 | |
| `Jeong/Editor/SuspectPortraitCapture.cs` | E | — | 초상화 촬영 도구 | |

A 30개: ChatManager, DemoSkip, EcgGraph, EndingPlayer, EvidencePickup, EvidenceState, EvidenceToast, FieldAim, FieldInteractable, FieldPrompt, FieldRoomTimer, ForensicsReportPanel, GameFlowManager, GameRestart, Inter_Manager, Inter_Trigger, Inter_UI, InterrogationDoor, ItemSlotAcquiredFilter, LoginSceneLoader, NotebookToggle, PlayerController, RoundBreakPanel, RoundState, ScreenFader, SuspectEntrance, SuspectNotebookTab, SuspectSelectRoundGate, ZoneDoor, UIFocus(정적 클래스 — A 스크립트 8개가 코드로 씀)

### 2-2. 한지호 (`Assets/Jiho/`, 6개 — 전부 A)

AuthDTO(DTO — `AuthManager` 가 코드로 씀), AuthManager, InputFieldEnterSubmit, ItemInventoryManager, ItemSlot, SuspectManager. 후보 없음.

### 2-3. 김서연 (`Assets/Sleepyeon/`, 7개 — A 5 · B 2)

| 파일 | 분류 | 위험도 | 근거 | 비고 |
|---|---|---|---|---|
| `Sleepyeon/SourceCode/MouseInteractor1.cs` | B·D | 확인 필요 | 빌드 밖 `Jiho/SuspectSelect/SuspectSelect_Scene.unity`·`Sleepyeon/Sleep_yeon_Scene.unity` 에만 붙음 · 코드 참조 0 | ↔ `CanvasMouseController`(커서 설정 중복, `204` M4). 파일명≠클래스명(`MouseInteractor`). **두 씬을 지우면 C** |
| `Sleepyeon/SourceCode/Stopwatch.cs` | B·D | 확인 필요 | `Sleep_yeon_Scene.unity` 에만 붙음 · 코드 참조 0 | ↔ `FieldRoomTimer`(현장 제한 시간 — 240초 카운트다운 vs 방별 2분). **그 씬을 지우면 C** |
| `Sleepyeon/SourceCode/DoorController.cs` | A·D | — | 빌드 경로(현장 프리팹) | ↔ `FieldInteractable`(Rotate) — 문 회전 역할이 겹친다(참고, 지울 대상 아님) |

A 5개: CanvasMouseController, DoorController, HelperDialogueTrigger, NotebookManager, RoomInventoryManager

### 2-4. 채연주 (`Assets/Yeonju/`, 9개 — A 5 · C 4)

| 파일 | 분류 | 위험도 | 근거(전부 붙은 곳 0 · 빌드 경로 0 · 코드 참조 0 · 문자열 0) | 비고 |
|---|---|---|---|---|
| `Yeonju/AudioSystem.cs` | C·D | 확실 | 마지막 커밋 2026-08-26 | ↔ `AudioManager`(싱글톤 두 벌, `205` L2). 씬의 **`@AudioSystem` 오브젝트에 붙은 것은 `AudioManager`** 다 — 이름이 같아 헷갈리지 말 것 |
| `Yeonju/ConsoleToUI.cs` | C·D | 확실 | 2026-07-23 | 모든 `Debug.Log` 를 화면 자막으로 띄우는 디버그 도구(`205`) |
| `Yeonju/PhoneSequence.cs` | C·D | 확실 | 2026-07-16 | ↔ `PhoneTrigger`(구버전, `205` L2) |
| `Yeonju/TypewriterEffect.cs` | C | 확실 | 2026-08-04 | |

A 5개: AudioManager, OpeningSequence, PhoneTrigger, PlayerFootsteps, ShowTextOnInput

### 2-5. 서드파티

`Assets/etc/TutorialInfo/` 2개(`Readme`·`ReadmeEditor`, 빌드 경로 0) — 명세대로 개수만. `Assets/Assets/`(seo 팩 등)에는 스크립트가 없다.

### 2-6. 참고 — 어느 씬에도 없는 프리팹 (스크립트 근거에서 드러난 것)

에셋 파일 전수 조사는 범위 밖이지만, 스크립트를 품은 채 어느 씬에도 쓰이지 않는 프리팹이 근거 칸에 나와 적어 둔다: `Jiho/Prefabs/InterrogationManager.prefab`, `Jiho/Prefabs/ItemInventoryManager 1.prefab`, `Jiho/Prefabs/Player.prefab`, `Sleepyeon/Prefab/Noteebook_Canvas 1.prefab`. 이 밖에 `Yeonju/Office Room.prefab`(정본은 `Assets/Main/`, 계획서 6-2 에서 "지우지 않는다"로 정함)은 빌드 밖 씬에서만 쓰인다.

---

## 3. 씬 (명세 3-2)

| 씬 | 빌드 | 담당 | 마지막 커밋 | 크기 | 프로젝트 스크립트(그 씬에만) | 판정 | 위험도 |
|---|---|---|---|---|---|---|---|
| `Jiho/Login.unity` | 예 | 한지호 | 2026-09-23 정서윤 | 329 KB | 2 (2: AuthManager, LoginSceneLoader) | 빌드 | — |
| `Main/Main_Scene.unity` | 예 | 통합 | 2026-10-14 정서윤 | 1.6 MB | 42 (21) | 빌드 | — |
| `Jeong/Seoyoon_Scene.unity` | | 정서윤 | 2026-08-01 | 75 KB | 1 (0) | 후보 | 확실 |
| `Jiho/SuspectSelect/SuspectSelect_Scene.unity` | | 한지호 | 2026-06-15 | 498 KB | 6 (0) | 후보 | 확실 |
| `Sleepyeon/Sleep_yeon_Scene.unity` | | 김서연 | 2026-09-01 | 800 KB | 4 (1: Stopwatch) | 후보 | 확실 |
| `Yeonju/Interrogation Room.unity` | | 채연주 | 2026-06-08 | 14 KB | 0 | 후보 | 확실 |
| `Yeonju/YJ_Test_Scene.unity` | | 채연주 | 2026-08-11 | 24 KB | 5 (0) | 후보 | 확실 |
| `example.unity` (`Assets/` 바로 아래) | | 기타(커밋 채연주) | 2026-06-02 | 21 KB | 0 | 후보 | 확실 |
| `Jeong/Scenes/FieldPractice/Field_room_keep.unity` | | 정서윤 | 2026-10-06 | 17 KB | 12 (0) | 후보 | 보류(연습 씬) |
| `Jeong/Scenes/FieldPractice/Field_room_lodging.unity` | | 정서윤 | 2026-10-06 | 17 KB | 12 (0) | 후보 | 보류(연습 씬) |
| `Jeong/Scenes/FieldPractice/Field_room_panel.unity` | | 정서윤 | 2026-10-06 | 17 KB | 12 (0) | 후보 | 보류(연습 씬) |
| `Jeong/Scenes/FieldPractice/Field_room_press.unity` | | 정서윤 | 2026-10-06 | 17 KB | 12 (0) | 후보 | 보류(연습 씬) |
| `Jeong/Scenes/FieldPractice/Field_room_stay.unity` | | 정서윤 | 2026-10-06 | 17 KB | 12 (0) | 후보 | 보류(연습 씬) |
| `Yeonju/Scenes/fieldpractice-room_stay.unity` | | 채연주 | 2026-10-13 | 311 KB | 12 (0) | 후보 | 보류(연습 씬 사본) |

- 코드 문자열로 이름이 불리는 씬은 `Main_Scene`(`LoginSceneLoader`) 하나뿐이다
- 씬을 지우면 바뀌는 것: `Sleep_yeon_Scene` 을 지우면 `Stopwatch` 가, `Sleep_yeon_Scene`·`SuspectSelect_Scene` 둘 다 지우면 `MouseInteractor1` 이 C 가 된다. 다른 후보 씬의 스크립트는 모두 A 라 영향 없다

---

## 4. 메인 씬 오브젝트 (명세 3-3)

`Assets/Main/Main_Scene.unity` 를 배치모드에서 **Additive 로 열고, 저장하지 않고 닫았다**(열기 직후·조사 뒤 `isDirty` 모두 False). 구역은 `GameFlowManager.zones` 를 `SerializedObject` 로 읽었다 — Interrogation·Opening·Field·Ending.

쓰임 판정: zones 의 roots·player 이거나, 씬 안 **모든 컴포넌트의 직렬화 ObjectReference**(UnityEvent 대상 포함)가 그 오브젝트나 자식을 가리킴. 그 오브젝트 **하위에서 오는 참조는 세지 않는다**(같이 지워지므로). 계층 내부 참조(`m_Father`·`m_Children` 등)는 뺐다.

### 4-1. 꺼진 채 저장된 오브젝트 — 후보 (확실 7)

| 경로 | 자식 수 | 프리팹(담당) | 비고 |
|---|---|---|---|
| `InterUI/Helper_UI` | 4 | — (통합) | 씬에 바로 놓임. 참조 0 |
| `InterUI/InterPanel/BpmPanel_Old/Panel` | 2 | — (통합) | 이름대로 옛 BPM 패널의 안쪽 패널. 부모 `BpmPanel_Old` 는 켜져 있다 |
| `SuspectUI/Suspect_ScrollView/Viewport/Content/Suspect_Slot/leave_Button` 외 슬롯 (1)~(4) 같은 자리, 5개 | 각 1 | `Suspect_ScrollView` 안 (한지호, 프리팹 커밋 2026-06-27) | 슬롯의 '나가기' 버튼. 지우려면 한지호 프리팹을 고친다 |

### 4-2. 꺼진 채 저장된 오브젝트 — 보류 22

모두 `Field/Room_room_keep/` 아래(정서윤 `Assets/Jeong/Prefabs/Field.prefab` 안, 프리팹 마지막 커밋 2026-10-14 → 보류). 짐 보관소 꾸미기 통합(PR #409·#422)에서 끈 것으로 보인다 — 그 통합 담당이 의도(숨김 유지 vs 삭제)를 확인한 뒤 정한다.

- `Props/Victim_Handbag/handbag_01.phone` 1
- `dress/Visual/Component#4_001`·`Component#5_001`·`Component#5_002` 3
- `Clutter/Floor/Empty_ClothesRack/Group_001`·`002`·`004`·`006`·`008`·`010`·`027`·`029`·`031`·`033`·`038`·`043`·`048`·`053`·`058` 15
- `Clutter/Floor/Empty_ClothesRack/Ombreira_001`·`003`·`005` 3

쓰임으로 판정된 꺼진 오브젝트 35개(구역 roots·player 5, 직렬화 참조 30 — 현장 증거의 `revealTargets`, `RoundBreakPanel` 하위 패널, `DoorBlocker_*` 등)는 도구 결과 3-1 표에 근거(참조한 컴포넌트·속성)와 함께 있다.

### 4-3. Missing Script

**0곳.**

### 4-4. 꺼진 컴포넌트 (enabled=false) 19개

| 무리 | 개수 | 위치(프리팹) | 메모 |
|---|---|---|---|
| `BoxCollider` | 10 | `InterragationRoom/Room_OPS/Props/` 의자·머그·서류(정서윤 `InterragationRoom`) | 소품 충돌을 일부러 끈 것으로 보임. 필요 없으면 컴포넌트째 지울 수 있다(참고) |
| `ContentSizeFitter` | 6 | `Noteebook_Canvas/Panel/*_Page/*_Scroll View/Viewport/Content` | 수첩 페이지 6개. 부모가 꺼진 채 저장 |
| `MeshRenderer` | 2 | `InterragationRoom/INTERACTION/Player_Chair`·`Suspect_Chair` | 상호작용 영역 표시용으로 보임 |
| `Light` | 1 | `Office Room/FloorLamp_1 (1)/Point light` | 그림자 켠 채 꺼짐(오프닝) |

### 4-5. 같은 종류가 여럿

| 종류 | 개수 | 판단 |
|---|---|---|
| AudioListener | 4 | 플레이어 3(Office·Interrogation·Field) + `Ending/EndingCamera`. **구역마다 하나만 켜진다** — 정상 |
| Camera(MainCamera 태그) | 3 | 플레이어 3. 구역마다 하나 — 정상(`EndingCamera` 는 Untagged) |
| Directional Light | 2 | 루트 `Directional Light`(항상 켜짐, Soft 그림자) + `Office Room/Directional Light`(오프닝). **오프닝에서 둘이 함께 켜진다** — 의도인지 확인 필요 |
| EventSystem · GameFlowManager · Volume | 각 1 | 정상 |
| `static Instance` 싱글톤(AudioManager·EvidenceState·FieldAim·FieldPrompt·RoundState·ScreenFader) | 각 1 | 정상 |

---

## 5. 성능 점검 (명세 3-4, 정적)

실행 중 측정은 관통 QA 몫이다. 여기 숫자는 빌드 경로(빌드 씬 + `Resources/`) 에셋의 임포트 설정과 메인 씬 구성에서 나온 것이다.

### 5-1. 텍스처 — 빌드 경로 351장, 원본 1,383.7 MB, 임포트 1,120.9 MB

표시: 4096↑ 13 · 비압축 89 · 원본 10 MB↑ 59 · NPOT 124 · Read/Write 4 · UI 밉맵 0

| 무리 | 장수 | 임포트 합 | 권장 |
|---|---|---|---|
| 4096 (seo `Crime Scene Forensics` 가방·폴리스 라인 9, `Police Department` 천장 4) | 13 | 170.9 MB | 최대 크기 2048 |
| 비압축 — `Assets/Sleepyeon/Image/` | 29 | 120.4 MB | 4의 배수 크기로 맞춰 압축, 아이콘 사본 정리 |
| 비압축 — `Assets/Resources/ItemIcons/` | 25 | 102.6 MB | 〃 |
| 비압축 — `Assets/Assets/Resources/ItemIcons/` | 21 | 85.1 MB | 〃(위 폴더와 같은 그림) |
| 비압축 — `Assets/Jiho/Image/` | 9 | 5.7 MB | 〃 |
| Read/Write 켜짐 — `dress.png` 3벌·`Sleepyeon/Image/cursor.png` | 4 | 13.5 MB | 끄기(커서는 `Cursor.SetCursor` 용이면 필요할 수 있음 — 확인) |
| 원본만 10 MB↑ (임포트는 2048 DXT 등으로 원본의 절반 미만) | 56 | — | 빌드 영향 작음. 저장소 용량 문제일 뿐 |

- 비압축 89장 중 나머지 5장은 패키지(URP·TMP)의 에디터 아이콘이다 — `GetDependencies` 에는 잡히지만 플레이어 빌드에는 들어가지 않는다
- 임포트 크기순 상위 5: `Assets/Assets/seo/Crime Scene Forensics/Textures/handbag_01_nm.png`·`Assets/Assets/seo/Police Department/Textures/Modules/Ceiling/Ceiling_Normal.png`·`Assets/Assets/seo/Crime Scene Forensics/Textures/crime_tape_01_nm.png`(각 4096 DXT5, 21.3 MB), 같은 폴더 `handbag_01_rgh.png`·`handbag_01.png`(각 4096 DXT1, 10.7 MB)

### 5-2. 오디오 — 빌드 경로 7개, 원본 16.9 MB

| 오디오 | 길이 | 원본 | Load Type | 권장 |
|---|---|---|---|---|
| `Yeonju/Audio/2_Ambience/사무실환경음335715.wav` | 60.4 s | 10.2 MB | Decompress On Load (Vorbis 100%) | **Streaming** |
| `Yeonju/Audio/4_UI/Typewriter.mp3` | 78.8 s | 2.4 MB | Decompress On Load | **Compressed In Memory** |
| `Yeonju/Audio/3_SFX/Ringtone_Audio.wav` | 23.3 s | 3.2 MB | Decompress On Load | 루프 벨이면 그대로 두어도 됨 |
| 나머지 4개(수신음·문·종이·팝업) | 1~2.5 s | 각 1 MB 미만 | Decompress On Load | 그대로 |

모두 Vorbis 품질 100% — 70% 로 낮춰도 들리는 차이는 작다(참고).

### 5-3. 메시 — 빌드 경로 모델·메시 파일 89개, 정점 합 523,595

| 파일 | 정점 합 | 가장 큰 메시 | 메모 |
|---|---|---|---|
| `Assets/Assets/Interiors_A/fbx/Interiors_A.fbx` | 102,168 (메시 375) | 24,964 | 팩 전체가 한 파일 — 실제로 씬에 놓인 메시만 그려진다 |
| `Assets/Jeong/Model/Wonjang/source/indian office woman.fbx` | 87,584 | 48,815 (`haircut`) | 용의자(원장). 머리카락이 큼 |
| `Assets/Jeong/Model/Simsa/source/Male Standing Pose.fbx` | 49,058 | 23,147 | 용의자(심사) |
| `Assets/Yeonju/Assets/Dress/3d-model.fbx/3d-model.fbx` | 39,633 | 3,861 | 현장 드레스 |
| `Assets/Assets/Office Room Furniture/Office/Prefabs/phone.fbx` | 30,454 | 30,454 | **전화기 하나** |

Read/Write 켜진 모델 2개(`FloorPlant_1.fbx`·`OfficeChair_1.fbx`) — 끄면 메시 메모리 절반.

### 5-4. 메인 씬

구역별 합계 (한 번에 한 구역만 켜진다):

| 구역 | 오브젝트 | 렌더러 | 정점 | 실시간 조명 | 그림자 조명 | 루트 Canvas |
|---|---|---|---|---|---|---|
| Interrogation | 456 | 81 | 220,051 | 6 | 2 | 0 |
| Opening | 56 | 28 | 49,180 | 4 | 3 | 1 |
| Field | 406 | 318 | 168,268 | 8 | 8 | 1 |
| Ending | 7 | 0 | 0 | 0 | 0 | 1 |
| 구역 밖(항상) | 580 | 0 | 0 | 1 | 1 | 5 |

- **조명 19개 모두 Realtime**(Mixed·Baked 0). 그림자 켠 것 14: 루트 Directional(Soft, 항상), 심문 Spot 2, 오프닝 Directional·Point 2(꺼진 채 저장), **현장 Point 8**(방 5·복도 3, 모두 Soft, 범위 10). 권장: 현장 Point 그림자 끄기·줄이기, 정적인 방은 라이트맵 베이크 검토
- 반사 프로브 1: `Office Room/Reflection Probe` — **Realtime, 해상도 1024**. 권장: Baked 로(오프닝이 정적이면)
- 루트 Canvas 8, 모두 Screen Space Overlay — 문제 없음
- 카메라 4: 후처리 켜진 것은 심문 플레이어 카메라 하나, Volume 은 `InterragationRoom/Volume`(프로필 `InterrogationMood_Volume`) 하나
- 참고 — Batching Static 이 꺼진 큰 메시(정점 2,000↑, 리지드바디·애니메이터·자기 스크립트 없음) 7개: `Office Room/INTERACTION/Phone_System/phone`(30,454), 현장 드레스 조각 4, 현장 가방(`Carrier_Big/Suitcase`), 소화기. 현장 소품은 열고 닫는 상호작용 부모 아래일 수 있어 Static 을 켜기 전에 확인

### 5-5. 빌드 크기 추정 — 빌드 경로 에셋 766개, 원본 합 1,679.9 MB

| 종류 | 개수 | 원본 합 | 비율 |
|---|---|---|---|
| 텍스처 | 351 | 1,383.7 MB | 82.4% |
| 모델 | 92 | 211.3 MB | 12.6% |
| `.asset` | 8 | 40.4 MB | 2.4% |
| 오디오 | 7 | 16.9 MB | 1.0% |
| 애니메이션 | 9 | 13.3 MB | 0.8% |
| 영상 | 2 | 6.8 MB | 0.4% |
| 그 밖(씬·폰트·프리팹·스크립트·재질·셰이더) | 297 | 7.4 MB | 0.4% |

- 원본 크기 합이라 실제 빌드(압축 뒤)와 다르다. 참고로 `Assets/` 전체 3,084 MB 중 빌드 경로 밖이 약 1,404 MB(안 쓰는 에셋 전수 조사는 범위 밖)
- `Resources/` 는 코드가 부르든 말든 통째로 들어간다: `Assets/Resources/` 30개 55.5 MB · `Assets/Assets/Resources/` 23개 49.3 MB · TMP 9개 2.7 MB · `Assets/Jeong/Resources/` 1개
- 이름·크기가 같은 파일이 빌드 경로에 여러 벌: 29묶음, 남는 사본 원본 99.2 MB — 거의 전부 아이템 아이콘(1-2 #1)

---

## 6. 위험도 기준 (이번에 적용한 것)

| 위험도 | 스크립트 | 씬 | 메인 씬 오브젝트 |
|---|---|---|---|
| **확실** | 붙은 곳 0 · 빌드 경로 0 · 코드 참조 0 · 다른 스크립트 문자열에 이름 0 | 빌드 아님 · 코드 문자열에 씬 이름 0 | 구역 아님 · 직렬화 참조 0 · 애니메이터 아래 아님 · 코드·인스펙터 문자열에 이름 0 |
| **확인 필요** | 참조가 후보·에디터 코드뿐, 또는 문자열에 이름(리플렉션·`GetComponent("…")` 가능성). B 는 "붙은 씬·프리팹을 지우면 후보" | 문자열에 이름(`LoadScene("…")`) | 애니메이터·타임라인 아래, 또는 코드·인스펙터 문자열에 같은 이름(`Find("…")`) |
| **보류** | 최근 7일 커밋 | 연습 씬(`FieldPractice`·`fieldpractice` 사본), 최근 7일 커밋 | 든 프리팹이 최근 7일 커밋(메인 씬 자체는 매일 커밋되므로 씬에 바로 놓인 것엔 쓰지 않음) |

---

## 7. 지우기 단계에 넘길 것

지우는 시점은 명세대로 **통합들이 끝난 뒤, 관통 QA 전**. 그 직전에 최신 `main` 으로 도구를 다시 돌려 표가 그대로인지 본다(8장).

### 7-1. 담당자별 PR 묶음 제안

| PR | 담당·머지 | 내용 |
|---|---|---|
| ① 정서윤 정리 | 정서윤 · Claude 머지 가능(`Assets/Jeong`·`Docs` 만) | `ZoneTriggerVolume.cs`(+meta) + 문서 4곳 갱신, `Seoyoon_Scene.unity`. 연습 씬 5개는 팀원 방 작업이 끝난 뒤 따로. `VolumeSettings`·`VolumeSlider` 는 통합 대기 중이라 대상 아님 |
| ② 채연주 정리 | 채연주에게 알림 → **사용자 머지**(팀원 폴더) | `AudioSystem.cs`·`ConsoleToUI.cs`·`PhoneSequence.cs`·`TypewriterEffect.cs`, `YJ_Test_Scene.unity`·`Interrogation Room.unity`. `fieldpractice-room_stay.unity` 는 보류 |
| ③ 김서연 정리 | 김서연에게 알림 → 사용자 머지 | `Sleep_yeon_Scene.unity` 를 지운다면 `Stopwatch.cs` 도 함께. `MouseInteractor1.cs` 는 ④ 와 같이 가야 C 가 된다 |
| ④ 한지호 정리 | 한지호에게 알림 → 사용자 머지 | `SuspectSelect_Scene.unity`. `leave_Button` 5개는 `Suspect_ScrollView.prefab` 편집이라 **에디터(통합)** 로 |
| ⑤ 메인 씬 오브젝트 | **통합 세션이 에디터로** → 사용자 머지(`Assets/Main`) | `InterUI/Helper_UI`, `InterUI/InterPanel/BpmPanel_Old/Panel`(부모 `BpmPanel_Old` 가 통째로 안 쓰이는지 같이 확인). 현장 22개는 짐 보관소 담당 확인 뒤 `Field.prefab` 에서 |
| ⑥ `example.unity` | 사용자 결정 | `Assets/` 바로 아래, 2026-06-02 채연주 커밋. 담당 폴더 밖 |

- 성능 조치(1-2·5장)는 지우기가 아니라 설정 변경이다 — 별도 작업으로 브레인이 범위를 정한다. 아이콘 정리는 `Assets/Resources`(공용)·`Assets/Assets/Resources`·`Assets/Sleepyeon` 세 곳에 걸치고 `Resources.Load("ItemIcons/…")` 가 어느 쪽을 읽는지 정해야 해서 '확인 필요'
- 씬·프리팹·`.meta` 는 텍스트로 지우지 않는다(deny) — 씬·프리팹 안의 것은 에디터로, 파일 삭제는 `.meta` 와 함께

### 7-2. 팀원에게 알릴 목록

- **채연주**: C 4개(위 ②), 테스트 씬 2개(`YJ_Test_Scene`·`Interrogation Room`), 연습 씬 사본은 보류. 오디오 Load Type 권장 2건(5-2)
- **김서연**: `Stopwatch`·`MouseInteractor1`(B — 씬을 지우면 후보), `Sleep_yeon_Scene`, `DoorController` 는 남김(중복 참고만). `Sleepyeon/Image/` 아이콘 사본·비압축 29장(5-1)
- **한지호**: `SuspectSelect_Scene`, `Suspect_ScrollView` 의 `leave_Button` 5개, `Jiho/Image/` 비압축 9장, 어느 씬에도 없는 프리팹 3개(2-6)

---

## 8. 도구 사용법 (다시 돌리기)

**지우기 직전에 최신 `main` 으로 다시 돌린다.** 결과는 매번 새로 쓴다(git 이 무시하는 폴더).

- 에디터: 메뉴 `Tools/CrimeScene/Project Audit` → `Temp/ProjectAudit/ProjectAudit.md` (탐색기가 열린다). 열려 있던 씬은 건드리지 않고, 메인 씬이 이미 열려 있으면 그 상태(저장 안 된 변경 포함)를 그대로 읽는다
- 배치모드(에디터가 그 프로젝트를 열고 있지 않을 때):

```bash
"C:/Program Files/Unity/Hub/Editor/2022.3.62f3/Editor/Unity.exe" -batchmode -quit -nographics -projectPath <프로젝트> -executeMethod ProjectAudit.RunBatch -logFile <로그>
```

  → `Logs/ProjectAudit/ProjectAudit.md`. `-auditOut <폴더>` 로 바꿀 수 있다. 성공 종료 코드 0, 예외면 1
- 돌리기 전: `Get-PSDrive C` 로 여유 10 GB 이상 확인(Library 가 없는 워크트리는 첫 임포트가 약 3.5 GB). 돌린 뒤: 에디터 기동이 `.vscode/settings.json` 의 `dotnet.defaultSolution` 을 폴더 이름으로 바꾸므로 `git restore .vscode/settings.json`
- 이 워크트리(Library 있음)에서 한 번에 24~37 초

---

## 9. 검증

### 9-1. 배치모드 실행

| 항목 | 결과 |
|---|---|
| 디스크 | 실행 전 C 여유 128 GB |
| 종료 코드 | 0 (최종 코드·최신 main 기준 마지막 실행 26 초) |
| `error CS` | 0 (1차 실행은 `PrefabUtility.GetPrefabAssetPathOfNearestPrefabInstanceRoot` 가 이 버전에 없어 CS0117 → `GetNearestPrefabInstanceRoot` + `GetCorrespondingObjectFromSource` 로 고침) |
| 결과 파일 | `Logs/ProjectAudit/ProjectAudit.md` 생성. 로그 `[ProjectAudit] 스크립트 57개 (서드파티 2개 별도)`, `빌드 루트 65개(씬 2, Resources 63), 의존 766개`, `완료 → …` |
| 메인 씬 | Additive 열기 → 조사 → 저장 없이 닫기. `isDirty` 열기 직후 False · 조사 뒤 False |

### 9-2. 실행 뒤 `git status`

도구 파일 2개(`ProjectAudit.cs`·`.cs.meta`) 외에 **씬·프리팹·`.meta` 변경 0**. 에디터 기동이 바꾼 `.vscode/settings.json`(솔루션 이름 한 줄)은 `git restore` 로 되돌렸다.

### 9-3. 표본 검증 — 후보 C (명세는 3개, 5개 전부 확인)

도구 판정과 별개로 손으로 두 가지를 검색했다. ① `git grep -n -w <타입명> -- '*.cs'` (자기 파일·감사 도구 제외) ② 스크립트 `.meta` 의 guid 를 모든 `.unity`·`.prefab`·`.asset`·`.controller`·`.playable` 에서 `git grep -l`. 프리팹 인스턴스 속 컴포넌트는 씬 파일에는 안 보여도 **프리팹 에셋 파일에는 guid 가 남으므로** ② 가 0 이면 어디에도 붙지 않은 것이다(부착 판정 자체는 도구가 `GetDependencies` 로 했고 이것은 보조 확인).

| 스크립트 | ① 코드 참조 | ② guid 가 든 에셋 | 결과 |
|---|---|---|---|
| `Jeong/Scripts/ZoneTriggerVolume.cs` | 0 | 0 (`2ded2f29…`) | 일치 — 문서에만 19곳 언급 |
| `Yeonju/TypewriterEffect.cs` | 0 | 0 (`ed93b7bf…`) | 일치 |
| `Yeonju/AudioSystem.cs` | 0 | 0 (`8c314149…`) | 일치 |
| `Yeonju/ConsoleToUI.cs` | 0 | 0 (`b6d430c3…`) | 일치 |
| `Yeonju/PhoneSequence.cs` | 0 | 0 (`3a9ff880…`) | 일치 |

메인 씬 '확실' 후보 7개도 코드에서 이름으로 찾는지 확인했다: `Find`·`GetChild` 를 쓰는 곳은 `SuspectManager`(`Name_Text(TMP)`·`Seate_Text(TMP)`·`interrogate_Button`), `SuspectSelectRoundGate`(`interrogate_Button` + 인스펙터 값 `doneLabelName`), `RoomInventoryManager`(`Waiting room_Image01`), `ChatManager`(채팅 말풍선) — 후보 이름과 겹치지 않는다. `doneLabelName` 처럼 **인스펙터 문자열로 Find 하는 경우**를 도구가 놓치고 있어서, 씬 컴포넌트의 직렬화된 문자열도 비교하도록 도구를 고쳤다(고친 뒤에도 7개 모두 '확실').

### 9-4. 조사 중 고친 도구 결함 (참고)

- 도구 자신의 문자열 표(D 목록 등)가 '문자열 참조'로 잡혀 C 3개가 '확인 필요'로 오염 → 도구 파일을 참조·문자열 검색에서 뺐다
- 배치모드는 에디터가 종료할 때 `Temp/` 를 지워 결과가 사라짐 → 배치모드 출력은 `Logs/ProjectAudit/`(10장 1)
- 요약 표의 '스크립트 C' 가 보류까지 세고 있었음 → 'C 보류' 칸을 따로 뒀다

---

## 10. 명세와 다른 점 (S3·브레인 판단용)

1. **출력 위치**: 명세 3장은 `Temp/ProjectAudit/`. 메뉴 실행은 그대로이고, **배치모드만 `Logs/ProjectAudit/`** 에 쓴다 — Unity 가 종료할 때 `Temp/` 를 지워 배치모드 결과가 남지 않는다(실측). `Logs/` 도 git 무시
2. **분류 E(에디터 전용) 추가**: 명세의 쓰임 기준 "에디터 전용"을 분류로 드러냈다. A(빌드에서 쓰임)로 넣으면 사실과 다르다
3. **코드 참조 전파**: "셋 중 하나라도면 쓰임"을 따르되, A 스크립트가 코드로 쓰는 정적 클래스·DTO(`UIFocus`·`AuthDTO`)는 A, B 가 쓰는 것은 B 로 넘겼다. 참조가 후보·에디터 코드뿐이면 C + '확인 필요'(이번엔 해당 0)
4. **코드 참조는 최상위 타입 이름만, 주석·문자열을 걷어 낸 코드에서**: 주석 속 이름이 참조로 잡히지 않게 하고, 파일 간에 이름이 같은 중첩 타입(`ItemSlot.ItemData` ↔ `RoomInventoryManager.cs` 의 최상위 `ItemData`)은 그 이름을 스스로 선언한 파일에서 세지 않는다
5. **보류의 기계적 근사**: 명세의 '진행 중 작업'을 "최근 7일 커밋"(스크립트·씬, 메인 씬은 든 프리팹)으로 판단했다. 연습 씬 판별은 경로에 `field_practice`·`fieldpractice` 가 든 것
6. **메인 씬 위험도에 인스펙터 문자열 비교 추가**(9-3)
7. **텍스처 상위 30 정렬**: 명세 "크기순"을 **임포트 크기순**으로 했다(원본 파일 크기는 칸으로 같이). 원본 크기순이면 빌드에서 2048 DXT 로 줄어드는 16 MB TGA 가 상위를 채운다. '10MB↑' 표시는 명세대로 원본 기준
8. **추가 지표**: 구역별 합계, `Resources/` 폴더별 크기, 같은 이름·크기 파일 중복, 카메라 후처리·Volume 표
9. **D 목록**: 문서에 적힌 4종(`AudioSystem`·`PhoneSequence`·`ConsoleToUI`·`Stopwatch`) + `MouseInteractor1`(`204` M4) + `DoorController`(코드를 읽고 더함, 참고). 도구 안의 고정 표다

## 11. 한계

- `GetDependencies` 는 빌드 스트리핑을 모른다 — '빌드 경로'는 상한 근사다. 패키지 스크립트의 에디터 아이콘(5-1 의 5장)처럼 플레이어 빌드에 안 들어가는 것도 섞인다
- 코드 참조는 이름 일치다. 같은 이름의 다른 타입(`System.Diagnostics.Stopwatch` 등)이면 오탐, `Type.GetType("…")`·`AddComponent(string)` 같은 문자열 호출은 '문자열' 칸으로만 잡힌다(이번 프로젝트에는 그런 호출 없음 — `Resources.Load`·`LoadScene` 만 있고 둘 다 에셋·씬 이름)
- 애니메이션 클립이 `m_IsActive` 를 켜는 경우는 '애니메이터 아래'로 '확인 필요'만 준다(이번 후보 중 해당 0)
- 오브젝트 조사는 명세대로 메인 씬만이다(`Login` 씬 오브젝트는 보지 않았다)
- 성능은 정적 지표다. FPS·메모리 실측은 관통 QA

## 문서 영향

없음(정본 문서는 바꾸지 않았다). 지우기 단계에서 `ZoneTriggerVolume` 을 지우면 `201_common.md`·`202_interrogation.md`·`SUMMARY.md`·`Specs/Game_Flow_Manager.md` 를 갱신해야 한다 — 그 단계의 몫.
