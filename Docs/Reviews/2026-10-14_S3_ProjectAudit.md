# S3 검증 보고 — 프로젝트 정리 조사 (UNITY-256)

- 작성: `[S3 검증]` 세션, 2026-10-14
- 대상: PR #455 `feat/unity-256-project-audit`, **검증 head `05c2fb1ef4cbe8914c2d4bdcc752389857137a6a`** (`gh pr view 455 --json headRefOid` 로 일치 확인)
- 입력: 명세 `Docs/Specs/Project_Audit.md`(origin/main), S2 보고서 `Docs/Reviews/2026-10-14_S2_ProjectAudit.md`(PR 브랜치), 도구 `Assets/Jeong/Editor/ProjectAudit.cs`
- 재분류 기준: **최신 origin/main `4c67b4e`**(오프닝·수첩·볼륨 씬 통합 #456 `d0cafd5` 포함). 보고서를 쓰는 사이 main 이 `04445ee`(#461, 문서만)로 올라갔다 — 코드·씬·프리팹 변화 없음, 4장의 "함께 고칠 문서" 줄 번호는 `04445ee` 기준
- 아무것도 지우거나 고치지 않았다. 검증 실행에 쓴 워크트리는 끝난 뒤 원래 상태로 되돌렸다(2장)

## 판정: **통과**

- 도구는 읽기만 한다(쓰기 API 는 결과 파일 하나), 에디터 전용 어셈블리에만 들어가고, 배치모드 컴파일 `error CS` 0·종료 코드 0·결과 파일 생성, 실행 뒤 씬·프리팹·`.meta` 변경 0
- S2 가 '확실' 로 올린 후보 18개(스크립트 5·씬 6·메인 씬 오브젝트 7)를 **S2 와 다른 방법**(4장 첫머리)으로 하나하나 다시 봤고 **모두 안 쓰인다는 것을 확인했다.** 잘못 올라온 후보는 없다
- 다만 지우는 단계에서 그대로 쓰면 안 되는 부분이 있다: 보류 22개는 **후보 아님**(의도적 숨김, 문서 근거 있음), `BpmPanel_Old` 는 **부모째** 후보, `leave_Button` 은 지우는 자리가 다르다(통합의 씬 덮어쓰기), `Helper_UI` 는 김서연에게 알려야 한다. 또 도구의 '보류' 가 7일 지나면 저절로 '확실' 로 바뀌는 구조라(F2), **지우기 단계는 도구 재실행 결과만 믿지 말고 이 보고서 4장 표를 기준으로 쓴다**

---

## 0. 요약

### 0-1. 최신 main 기준 담당자별 후보 (4장 상세)

| 담당 | 확실 | 조건부(함께 지우면 확실) | 보류 | 후보 아님으로 바뀐 것 |
|---|---|---|---|---|
| 정서윤 | 2 — `ZoneTriggerVolume.cs`, `Seoyoon_Scene.unity` | — | 연습 씬 5 | `VolumeSettings`·`VolumeSlider`(이제 씬에 붙음), 현장 숨김 22 |
| 한지호 | 6 — `SuspectSelect_Scene.unity`, `leave_Button` ×5(두기 권장) | — | — | — |
| 김서연 | 1 — `Sleep_yeon_Scene.unity` | 2 — `Stopwatch.cs`(씬과 함께), `MouseInteractor1.cs`(두 씬과 함께) | — | — |
| 채연주 | 6 — `AudioSystem`·`ConsoleToUI`·`PhoneSequence`·`TypewriterEffect`, `YJ_Test_Scene`·`Interrogation Room` | — | 연습 씬 사본 1 | — |
| 통합(`Main_Scene`) | 2 — `InterUI/Helper_UI`(김서연이 넣음 — 알림), `InterUI/InterPanel/BpmPanel_Old`(부모째) | — | — | — |
| 기타 | 1 — `Assets/example.unity` | — | — | — |
| **합** | **18** | **2** | **6** | **24** |

### 0-2. 발견 (9장)

| # | 심각도 | 요지 |
|---|---|---|
| F1 | 낮음 | 도구가 정적 진입점(`[RuntimeInitializeOnLoadMethod]`)을 보지 않는다 — S2 기준 커밋에서 `VolumeSettings` 가 붙은 곳 없이도 시작할 때 도는데 C 로 분류됐다(지금은 A) |
| F2 | 중 | '보류' 가 "최근 7일 커밋"·경로 정규식에 기댄다 — 지우기 직전 재실행 때 현장 숨김 22개가 저절로 '확실' 이 되고, 열린 PR #440 의 연습 씬 사본은 연습 씬으로 안 잡힌다 |
| F3 | 낮음 | `leave_Button` 5개: 원본은 `Suspect_Slot.prefab`(중첩), 꺼 둔 것은 **메인 씬 덮어쓰기**(사용자 결정) — S2 의 "`Suspect_ScrollView.prefab` 편집" 은 부정확 |
| F4 | 낮음 | `Helper_UI` 는 김서연의 조력자 가이드 임시 UI(커밋 `f7b74b7`) — 담당 '통합' 만으로는 알릴 사람이 빠진다 |
| F5 | 낮음 | `BpmPanel_Old` 부모도 안 쓰인다(크기 0×0·투명·참조 0, 문서가 "지워도 된다") — 켜져 있어 도구가 못 잡는다 |
| F6 | 낮음 | "지울 때 고칠 문서" 가 S2 보다 많다 — `ZoneTriggerVolume` 은 4곳이 아니라 7개 문서, `Stopwatch` 는 코드 주석 `DemoSkip.cs:176` 도 |
| F7 | 참고 | 아이콘 세 벌은 바이트까지 같다. 바로 지울 수 있는 쪽은 `Assets/Assets/Resources/ItemIcons` 뿐(부분집합·참조 0). `Sleepyeon/Image` 사본은 메인 씬이 25장 직접 참조 |
| F8 | 참고 | Library 없는 첫 실행이 `ProjectSettings/ShaderGraphSettings.asset` 를 다시 썼다(줄바꿈만) — 도구 탓 아님, 사용법에 restore 한 줄 더하기 |

---

## 1. 범위·안전 (볼 것 1)

| 항목 | 결과 | 근거 |
|---|---|---|
| diff 범위 | **통과** | `git diff --stat origin/main...05c2fb1` = `Assets/Jeong/Editor/ProjectAudit.cs`(+1833)·`.cs.meta`(+11)·`Docs/Reviews/2026-10-14_S2_ProjectAudit.md`(+362), 3파일 |
| 쓰기 API | **통과** | `SaveScene`·`SetDirty`·`AssetDatabase.Save*/Delete*/Move*/Create*/Import*/Refresh`·`PrefabUtility.Save*/Apply*/Unpack*`·`Undo`·`Destroy*`·임포터 속성 대입·`EditorPrefs`/`PlayerPrefs` 0건. 쓰기는 `Directory.CreateDirectory` + `File.WriteAllText`(결과 Markdown, `ProjectAudit.cs:328-330`)뿐 |
| 씬 다루기 | **통과** | `OpenScene(…, OpenSceneMode.Additive)`(`:611`) → `finally` 에서 `CloseScene(scene, true)`(`:625`, 저장 없이 제거). 이미 열려 있으면 닫지 않고 그대로 읽는다. 실행 로그에 `isDirty` 열기 직후·조사 뒤 모두 False |
| 외부 프로세스 | **통과** | `git log -1 …`·`git rev-parse --short HEAD` 만(`:1749`·`:319`) — 읽기 |
| 에디터 전용 | **통과** | `Assets/Jeong/Editor/` 에 있고 저장소에 `.asmdef` 가 없다(특수 폴더 규칙 적용). 컴파일 결과 `Library/ScriptAssemblies/Assembly-CSharp-Editor.dll` 에만 `ProjectAudit` 가 있고 `Assembly-CSharp.dll` 에는 없다 |
| 출력 폴더 | **통과** | `Logs/ProjectAudit/`·`Temp/ProjectAudit/` 모두 git 무시(`.gitignore:11 /[Ll]ogs/`, `:7 /[Tt]emp/`, `git check-ignore -v` 확인) |

## 2. 컴파일·실행 (볼 것 2)

배치모드 전 `Get-PSDrive C` 여유 **124 GB**(10 GB 기준 통과). 이 워크트리에 Library 가 없어 첫 실행이 전체 임포트를 했다(여유 124 → 112 GB).

| 실행 | 체크아웃 | 시간 | 종료 코드 | `error CS` | 결과 파일 | 실행 뒤 `git status` |
|---|---|---|---|---|---|---|
| ① PR head | `05c2fb1` detached | 308 s(첫 임포트 포함) | **0** | **0** | 생성(89 KB) | `.vscode/settings.json`(솔루션 이름) + `ProjectSettings/ShaderGraphSettings.asset`(diff 내용 없음 — 줄바꿈만, F8). **씬·프리팹·`.meta` 변경 0** |
| ② 최신 main + 도구 | `4c67b4e` detached + 도구 두 파일만 `git checkout 05c2fb1 -- …` | 24 s | **0** | **0** | 생성 | `.vscode/settings.json` 만. **씬·프리팹·`.meta` 변경 0**, `ShaderGraphSettings.asset` 재현 없음 |

- 로그 `[ProjectAudit] 스크립트 57개 (서드파티 2개 별도)` → `빌드 루트 65개(씬 2, Resources 63), 의존 766개`(①)·`768개`(②) → `완료 → …`
- 끝난 뒤 `.vscode/settings.json`·`ShaderGraphSettings.asset` 는 `git restore`, 도구 두 파일은 `git restore --source=HEAD --staged --worktree` 로 거둬 작업 트리를 깨끗하게 했다. Library(첫 임포트분)는 무시 폴더로 남아 있다 — 워크트리를 지우면 함께 사라진다

## 3. 최신 main 기준 재분류 (볼 것 3)

실행 ②의 결과를 ①과 줄 단위로 비교했다. 달라진 것은 아래뿐이다.

| 항목 | S2 기준(`0ff2bb4`) | 최신 main(`4c67b4e`) | 이유 |
|---|---|---|---|
| `Jeong/Scripts/VolumeSlider.cs` | C 보류 | **A**(빌드 루트 1) | `d0cafd5` 가 `RoundUI/BreakPanel/VolumeControl` 에 붙임 |
| `Jeong/Scripts/VolumeSettings.cs` | C 보류 | **A**(`VolumeSlider` 가 코드로 씀) | 위와 같음. 게다가 스스로 `[RuntimeInitializeOnLoadMethod]` 로 시작할 때 돈다(F1) |
| 스크립트 분류 합 | A 46 · C 7 | **A 48 · C 5** | — |
| 메인 씬 | 오브젝트 1,505 · 꺼진 채 저장 64 | 1,519 · 65 | `BreakPanel/VolumeControl`(14개) 추가, 새 꺼진 오브젝트 `VolumePopup` 은 '쓰임'(`VolumeSlider.slider` 참조) |
| 후보 | 스크립트 C 확실 5 · 씬 확실 6 · 오브젝트 29 | **같다** | `PhoneTrigger` 연결(`Office Room` 프리팹)은 `PhoneSequence`·`TypewriterEffect`·`AudioSystem` 판정을 바꾸지 않는다 — 셋 모두 여전히 guid 참조 0·코드 참조 0 |

열린 코드 PR #449(대화창)·#454(로그인)·#440(김서연 프레스 룸)과 팀원 원격 브랜치(`room_stay_`·`room_stay`·`Field_room_press`·`Implement-temp-helper-guide-for-field-area`)에서도 후보 스크립트 guid·타입 이름을 찾았다 — **새로 쓰는 곳 0**. 통합 뒤 새로 안 쓰이게 될 것은 5장.

## 4. 후보 표 — 최신 main, 담당자별 (볼 것 4)

**S2 와 다르게 확인한 방법.** S2 는 도구(`GetDependencies`·`SerializedObject`)와 보조로 `.cs` 단어 검색·guid 검색(`.unity`·`.prefab`·`.asset`·`.controller`·`.playable`)을 썼다. S3 는:

- 스크립트: guid 를 `Assets/`·`ProjectSettings/` 의 **모든 파일**(확장자 제한 없음)에서, **main·열린 PR 3개·최근 팀원 브랜치 5개** 각각의 트리로 `git grep`. 타입 이름 단어 검색도 같은 리비전들에서. 별도로 정적 진입점(`RuntimeInitializeOnLoadMethod`·`InitializeOnLoad`·`MenuItem`·`DidReloadScripts`·`PostProcess*`)과 문자열 호출(`AddComponent("…")`·`GetComponent("…")`·`Type.GetType`·`Activator`·`SendMessage`·`Invoke("…")`)을 전수 검색 — 문자열 호출 0건, 정적 진입점은 A 스크립트 6개 + `VolumeSettings`
- 씬: `EditorBuildSettings.asset` 목록(읽기), `LoadScene`·`buildIndex` 호출 전부와 인스펙터 문자열(`nextSceneName` — 씬 직렬화 값 `Main_Scene`), 씬 `.meta` guid 를 모든 에셋에서 검색(씬 에셋을 가리키는 필드 0)
- 메인 씬 오브젝트: `Main_Scene.unity` YAML 을 파싱해 후보 하위의 **모든 fileID**(GameObject·컴포넌트·Transform)를 씬 전체의 참조·프리팹 인스턴스 덮어쓰기(`objectReference`)에서 찾았다(부모의 `m_Children` 제외). 씬에 바로 놓인 오브젝트는 씬 파일 안 fileID 로만 참조될 수 있고, 프리팹은 씬 오브젝트를 가리킬 수 없으므로 이 방법이 유효하다. 프리팹 인스턴스 안의 `leave_Button` 은 중첩 fileID 를 계산해 씬 덮어쓰기와 대조했다. 코드의 `Find`·`GetChild`·`childCount` 순회는 직접 읽었다

### 4-1. 정서윤 (`Assets/Jeong/`)

| 대상 | 종류 | 판정 | 근거 | 지울 때 함께 고칠 것 |
|---|---|---|---|---|
| `Jeong/Scripts/ZoneTriggerVolume.cs` | 스크립트 | **확실** | guid `2ded2f29…` 가 에셋 어디에도 없음(문서 `Reviews/2026-09-17_Integration_GameFlowManager.md` 에만) · 타입 이름은 자기 파일뿐 · 정적 진입점 0 · 모든 비교 리비전에서 같음 | `.meta` 와 함께. 정본 문서 7개: `201_common.md:64`, `202_interrogation.md:28`, `205_audio_sequence.md:42`, `SUMMARY.md:63`, `Specs/Field_Flow_Timer.md:80`, `Specs/Field_Interaction.md:226`, `Specs/Game_Flow_Manager.md:57·108·111·144·177`(F6) |
| `Jeong/Seoyoon_Scene.unity` | 씬 | **확실** | 빌드 목록 아님 · `LoadScene` 문자열 0 · 씬 guid 참조 0 · 딸린 폴더 없음 · 마지막 커밋 2026-08-01 | `201_common.md:24`, `Specs/Interrogation_Client_v2.md:117` |
| `Jeong/Scenes/FieldPractice/Field_room_*.unity` 5개 | 씬 | 보류 | 연습 씬(명세 3-2) — 팀원 방 작업이 끝날 때까지 | 그때 판단 |
| `Jeong/Scripts/VolumeSettings.cs`·`VolumeSlider.cs` | 스크립트 | **후보 아님** | 3장 — `Main_Scene` 의 `RoundUI/BreakPanel/VolumeControl` 에 붙음, `VolumeSettings` 는 정적 진입점 | — |
| `Field/Room_room_keep/…` 꺼진 22개(`Field.prefab` 안) | 메인 씬 오브젝트 | **후보 아님** | **의도적으로 끈 모델 일부.** `Reviews/2026-10-13_Integration_FieldRoomKeep.md:26`("가방 안 휴대폰 자식만 끔 — 피해자 휴대폰 증거와 헷갈리지 않게"), `:46`(드레스 모델의 옷걸이 틀 `Component#*` 만 끔), `Reviews/2026-10-13_Integration_FieldRoomKeepProps.md:21`(`Empty_ClothesRack` 은 틀·옷걸이만 켬 — 옷 끔). 부모가 CSF `handbag_01.prefab`·채연주 `3d-model.fbx` 인스턴스다. 지워도 그려지지 않던 것이라 이득이 없고, 모델 인스턴스의 '제거' 덮어쓰기만 늘어난다 | — (F2: 도구 재실행 때 '확실' 로 바뀌어도 지우지 않는다) |

### 4-2. 한지호 (`Assets/Jiho/`)

| 대상 | 종류 | 판정 | 근거 | 지울 때 함께 고칠 것 |
|---|---|---|---|---|
| `Jiho/SuspectSelect/SuspectSelect_Scene.unity` | 씬 | **확실** | 빌드 아님 · 이름 문자열 0 · 씬 guid 참조 0 · 마지막 커밋 2026-06-15 | `201_common.md:25`, `203_suspect_items.md:3`, `Harness/Teammate_CLI_Guide.md:28`. 이 씬을 지우면 `MouseInteractor1` 이 붙은 곳이 하나 준다(4-3) |
| `SuspectUI/Suspect_ScrollView/Viewport/Content/Suspect_Slot`·`Suspect_Slot (1)~(4)` 의 `leave_Button` 5개 | 메인 씬 오브젝트 | **확실 — 다만 두기 권장** | 원본 `Jiho/Prefabs/Suspect_Slot.prefab:439` 에서는 켜져 있고 OnClick 0. `Suspect_ScrollView.prefab` 에 중첩된 슬롯 인스턴스 5개의 계산 fileID(`1692581264699086380`·`5861201256143283431`·`6061723514136562802`·`7854197573947528938`·`8093547186221414000`)가 **`Main_Scene` 의 `m_IsActive=0` 덮어쓰기 5개와 정확히 같고**, 각 id 는 씬에 그 한 줄뿐(다른 참조 0). 코드는 슬롯에서 `Name_Text(TMP)`·`Seate_Text(TMP)`·`interrogate_Button`(`SuspectManager.cs:168-170`, `SuspectSelectRoundGate.cs:219`)과 인스펙터 `doneLabelName`(씬 값 빈 문자열)만 찾는다. **UNITY-222 사용자 결정으로 씬에서 끈 것**(`203_suspect_items.md:68`) — 이미 꺼져 있어 지워도 줄어드는 것이 없다 | 지운다면 둘 중 하나(F3): ⓐ 통합이 에디터로 씬 인스턴스에서 제거(덮어쓰기) ⓑ 한지호가 `Suspect_Slot.prefab` 원본에서 삭제 — 이때 씬의 `m_IsActive` 덮어쓰기 5개가 고아로 남으니 통합이 정리. 문서 `201_common.md:69`, `203_suspect_items.md:68`, `Specs/Suspect_Portraits_Notebook.md:19·32·118` |

### 4-3. 김서연 (`Assets/Sleepyeon/`)

| 대상 | 종류 | 판정 | 근거 | 지울 때 함께 고칠 것 |
|---|---|---|---|---|
| `Sleepyeon/Sleep_yeon_Scene.unity` | 씬 | **확실** | 빌드 아님 · 이름 문자열 0 · 씬 guid 참조 0 · 열린 PR #440 도 이 씬을 건드리지 않음 | `201_common.md:26·80`, `204_rooms_notebook.md:3`, `SUMMARY.md:58`, `Planning/Plan_Presentation_2026-10-27.md:51`, `Specs/Evidence_Acquisition.md:20`, `Specs/Round6a_NotebookToggle.md:22·57`, `Harness/Teammate_CLI_Guide.md:28` |
| `Sleepyeon/SourceCode/Stopwatch.cs` | 스크립트(B) | **조건부** — 위 씬과 함께 지우면 확실 | guid `60fa3e8c…` 는 `Sleep_yeon_Scene.unity` 에만(모든 비교 리비전 동일). 코드의 `Stopwatch` 단어는 `DemoSkip.cs:176` **주석**뿐 — 현장 시간은 `FieldRoomTimer` 가 맡는다 | **`Jeong/Scripts/DemoSkip.cs:176` 주석**("현장 타이머(Sleepyeon Stopwatch)") 고치기(F6). 문서 `100_game_design.md:174·209`, `201_common.md:80`, `204_rooms_notebook.md:5·18·48`, `Specs/Game_Flow_Manager.md:19·156`, `Specs/Interrogation_Engine_v2.md:165` |
| `Sleepyeon/SourceCode/MouseInteractor1.cs` | 스크립트(B) | **조건부** — `SuspectSelect_Scene`·`Sleep_yeon_Scene` 둘 다 지우면 확실 | guid `b09ea0e0…` 는 그 두 씬에만. 파일명≠클래스명(`MouseInteractor`)이라 그 씬들에서도 실제로는 붙지 못한다 | `201_common.md:130`, `204_rooms_notebook.md:17·44`, `Specs/Round2_SuspectBinding_UIFocus.md:201`, `Specs/Round6a_NotebookToggle.md:113` |

`Helper_UI` 는 김서연이 넣은 것이지만 메인 씬 오브젝트라 4-5 에 둔다.

### 4-4. 채연주 (`Assets/Yeonju/`)

| 대상 | 종류 | 판정 | 근거 | 지울 때 함께 고칠 것 |
|---|---|---|---|---|
| `Yeonju/AudioSystem.cs` | 스크립트 | **확실** | guid `8c314149…` 참조 0(전 리비전) · 타입 이름 자기 파일뿐 · 정적 진입점 0(`Instance`·`DontDestroyOnLoad` 는 붙어야 도는 `Awake` 안). 메인 씬 `@AudioSystem` 오브젝트의 스크립트는 `AudioManager`(guid `99043622…`)임을 확인 | `201_common.md:60·213`, `205_audio_sequence.md:11·54`, `Planning/Plan_Presentation_2026-10-27.md:39`, `Specs/Game_Flow_Manager.md:160` |
| `Yeonju/ConsoleToUI.cs` | 스크립트 | **확실** | guid `b6d430c3…` 참조 0 · 이름 참조 0 | `201_common.md:134`, `205_audio_sequence.md:17·53·57` |
| `Yeonju/PhoneSequence.cs` | 스크립트 | **확실** | guid `3a9ff880…` 참조 0 — #456 이 연결한 것은 `PhoneTrigger` | `201_common.md:134`, `205_audio_sequence.md:14·53·54`, `Specs/Opening_Phone.md:9` |
| `Yeonju/TypewriterEffect.cs` | 스크립트 | **확실** | guid `ed93b7bf…` 참조 0 · 이름 참조 0 | `201_common.md:214`, `205_audio_sequence.md:15·53` |
| `Yeonju/YJ_Test_Scene.unity` | 씬 | **확실** | 빌드 아님 · 문자열 0 · guid 참조 0 | `201_common.md:27`, `205_audio_sequence.md:3`, `Planning/Plan_Presentation_2026-10-27.md:51` |
| `Yeonju/Interrogation Room.unity` | 씬 | **확실** | 위와 같음 · 스크립트 0개 | `201_common.md:27`, `205_audio_sequence.md:3` |
| `Yeonju/Scenes/fieldpractice-room_stay.unity` | 씬 | 보류 | 연습 씬 사본 | 그때 판단 |

### 4-5. 통합 (`Assets/Main/Main_Scene.unity` — 통합이 에디터로)

| 대상 | 판정 | 근거 | 지울 때 함께 고칠 것 |
|---|---|---|---|
| `InterUI/Helper_UI` (꺼짐, 하위 4) | **확실** | **정체**: 김서연 커밋 `f7b74b7`(2026-09-28 "[Feat] 현장 조사 조력자 가이드 임시 구현")이 넣은 것. 프리팹 인스턴스가 **아니라** 평범한 씬 오브젝트이고(`m_PrefabInstance: 0`), 하위 `Canvas/interrogationUI` 가 `Sleepyeon/Prefab/interrogationUI.prefab` 과 같은 그림 두 장(`Sleepyeon/Image/55053f94-…png`·`Helper.png`)과 문구 "우와" 를 가진 **풀어 놓은 사본**이다. 루트는 `RectTransform` 이 아닌 `Transform`, 하위 `Canvas` 는 Overlay·Constant Pixel Size. **참조**: 하위 fileID 20개를 가리키는 직렬화 참조·덮어쓰기 0. **조력자 대사와의 관계**: 대사 트리거 5개(`Field.prefab` 안 `HelperDialogueTrigger`)의 `dialogueText`·`guideText` 는 지금 **프리팹 에셋**(`Sleepyeon/Prefab/InterragationRoom.prefab`·`Text (TMP).prefab`)을 가리키며 `Helper_UI` 와 무관하다. 4-1 통합(`Integration_2026-10-13_FieldPanelReports.md:72-77`)은 이를 `Field.prefab` 안 UI 로 다시 잇는 일인데, 프리팹은 씬 오브젝트를 가리킬 수 없으므로 **4-1 결과와 관계없이 이 판정은 그대로다.** 단 4-1 이 이 오브젝트를 대사창 모양으로 옮겨 쓰기로 했다면(커밋 전이라 확인 못 함) 빠진다 | **김서연에게 알림**(F4). `남은작업_2026-10-27.md:95` 관통 QA 의 "볼 것" 줄 — 지우면 닫는다 |
| `InterUI/InterPanel/BpmPanel_Old` (**부모째**, 하위 `Panel`·`Image`·`Text (TMP)` 포함) | **확실** | 부모는 켜져 있지만 `RectTransform` 크기 0×0·`Image` 알파 0 — 화면에 안 보인다. 꺼진 `Panel` 은 전체 화면 검은 판. 하위 16개 fileID 참조 0, 코드 문자열 0, 위에 애니메이터 없음. 문서가 이미 "가리키는 참조 없음 — 지워도 된다"(`202_interrogation.md:99`) | `201_common.md:53`, `202_interrogation.md:99`(F5: 도구는 켜진 부모를 못 잡는다) |

### 4-6. 기타

| 대상 | 판정 | 근거 | 지울 때 함께 고칠 것 |
|---|---|---|---|
| `Assets/example.unity` | **확실**(사용자 결정) | 빌드 아님 · 문자열 0 · guid 참조 0 · 스크립트 0 · 2026-06-02 채연주 커밋 · 문서 언급 0 | 없음 |

## 5. 통합 뒤 후보 (지금 지울 후보에 넣지 않는다)

| 통합 | 새로 안 쓰이게 될 것 | 근거 | 확인 시점 |
|---|---|---|---|
| #449 대화창(`Integration_2026-10-14_ChatUiMessenger.md`) | 한지호 `Jiho/Prefabs/player_Message1.prefab`·`Ai_Message1.prefab` | 지금은 `Main_Scene` 의 `ChatManager` 덮어쓰기(`playerMessagePrefab`·`aiMessagePrefab`)만 가리킨다. 지시서 2-3 이 그 칸을 새 `Jeong/Prefabs/Chat/ChatBubble_*` 로 바꾸므로 참조 0 이 된다(지시서 17행: 옛 프리팹은 바꾸지 않음) | 대화창 통합 머지 뒤 guid 재검색 |
| 〃 | (참고 — 이미 참조 0) `Jeong/Prefabs/Player_Message.prefab`·`AI_Message.prefab`(2026-06-19 한지호 커밋), `Jiho/Prefabs/Player_Message.prefab` | 어느 씬·프리팹·에셋도 guid 를 갖지 않는다. 에셋 파일이라 명세 범위 밖 — 고를 수 있게 적는다. 또 `Jiho/Prefabs/ChatManager.prefab:47·49` 의 기본 말풍선 참조 둘은 저장소에 없는 guid(`5021b3c9…`·`a0a40b0d…`) — 씬이 덮어써서 지금은 문제없다 | — |
| #454 로그인(`Integration_2026-10-14_LoginReference.md`) | **원칙상 없음** | 지시서 2-2 가 "기존 오브젝트를 지우지 말고 옮기고 꾸민다"로 정했다. 다만 통합이 새 제목 TMP 를 만들고 `Login Panel/Title_Text` 를 끄거나 `Login Panel` 배경 `Image` 를 비활성으로 두면 그것이 후보다. **도구는 로그인 씬 오브젝트를 보지 않으므로**(명세 3-3 은 메인 씬만) 로그인 통합 보고서의 "끈 것" 목록으로 확인한다. `GuestLogin`·`PasswordRevealToggle` 은 붙을 예정(A) | 로그인 통합 보고 뒤 |
| 4-1 조력자 트리거(진행 중, 메인 트리 `feat/field-room-panel` — 아직 커밋 없음) | 김서연 `Sleepyeon/Prefab/InterragationRoom.prefab`·`Text (TMP).prefab`·`Door_M_open.prefab`(에셋) | 지금 `Jeong/Prefabs/Field.prefab` 의 트리거 `dialogueText`·`guideText`·`nextUI` 가 가리키는 것. 4-1 이 `Field.prefab` 안 UI 로 바꾸고 `nextUI` 를 비우면, 남는 참조는 **어느 씬에도 없는** `Sleepyeon/Prefab/Field.prefab` 뿐이 된다. 에셋이라 범위 밖 — 김서연에게 알릴 목록 | 4-1 통합 머지 뒤 |
| #440 김서연 프레스 룸(열린 PR) | 새 연습 씬 사본 `Assets/Sleepyeon/Field_room_press.unity/Field_room_press.unity` | 머지되면 연습 씬 사본이 하나 늘지만 경로에 `fieldpractice` 가 없어 도구가 연습 씬으로 못 알아본다(F2) — 7일 뒤 '확실' 로 보인다 | #440 머지 뒤 |

## 6. 성능 주의 상위 5 — 사실 확인 (볼 것 5)

| # | S2 주장 | 확인 방법 | 결과 |
|---|---|---|---|
| 1 | 아이템 아이콘 세 벌이 같은 그림, 비압축 | 세 폴더 png 의 SHA-1 | **맞다.** 23장은 세 폴더 모두 바이트 동일, 2장(`fire_extinguisher`↔`fire extinguisher`, `shoulder_girdle`)은 `Resources` 와 `Sleepyeon` 둘에만. `Assets/Assets/Resources/ItemIcons`(23)는 `Assets/Resources/ItemIcons`(25)의 **부분집합**, 이름 같고 내용 다른 파일 0. `Sleepyeon/Image` 안에도 사본 2장(`energy_drink 1.png`, `5000000.png`=`name_card.png`). 같은 그림 사본 합 **108.7 MB**(원본). 1254×1254 등 4의 배수가 아니라 압축 설정이어도 `RGB24`(실행 ② 표) |
| 1′ | 어느 쪽을 코드가 쓰나 | `Resources.Load` 전수, 세 폴더 guid 의 에셋 참조 | 코드는 `Jiho/Scripts/ItemInventoryManager.cs:104` `Resources.Load<Sprite>($"ItemIcons/{item_id}")` 하나. 두 `Resources/ItemIcons` 폴더가 **같은 Resources 경로로 겹친다**(어느 쪽이 나올지 정해져 있지 않다 — 내용이 같아 지금은 무해). 두 폴더 모두 에셋 참조 0. `Sleepyeon/Image` 의 아이콘 사본 27장 중 **25장을 `Main_Scene` 이 스프라이트로 직접 참조**한다(사본 아닌 그림 9장까지 합치면 34장. 그 밖에 `Sleep_yeon_Scene` 32, `Noteebook_Canvas 1.prefab` 6 등). → **바로 지울 수 있는 쪽은 `Assets/Assets/Resources/ItemIcons`(약 49 MB)** 뿐. `Sleepyeon/Image` 사본을 없애려면 메인 씬 스프라이트 연결을 `Resources` 쪽으로 바꾸는 일(김서연 폴더 + 통합)이 따른다(F7) |
| 2 | 현장 Point 8개 Realtime·Soft 그림자 | `Jeong/Prefabs/Field.prefab` YAML | **맞다.** `Light_Room` 5·`Light_Corridor`·`_0`·`_12` 3, 모두 `m_Lightmapping: 4`(Realtime)·그림자 Soft·범위 10 |
| 3 | 4096 텍스처 13장, 임포트 170.9 MB | 실행 ② 표 | **맞다.** CSF 가방 5(`handbag_01`·`_nm`·`_rgh`·`_ao`·`_meta`) + 폴리스 라인 4(`crime_tape_01`·`_nm`·`_rgh`·`_ao`) + Police `Ceiling_*` 4. DXT5 3장 × 21.3 + DXT1 10장 × 10.7 = 170.9 MB |
| 4 | 긴 소리 두 개 Decompress On Load | 두 `.meta` | **맞다.** `사무실환경음335715.wav`·`Typewriter.mp3` 모두 `loadType: 0`(Decompress On Load)·`compressionFormat: 1`(Vorbis)·`quality: 1`(100%), 길이 60.4 s·78.8 s |
| 5 | 정점 — `phone.fbx` 30,454, 원장 `haircut` 48,815, 심문 220,051·오프닝 49,180 | 실행 ② 표 | **맞다.** 구역 표·메시 표 숫자 동일 |
| — | 오프닝에서 Directional Light 2개가 함께 켜지나 | `Main_Scene`·`Office Room.prefab` YAML, 조명 제어 코드 검색 | **함께 켜진다.** 씬 직속 `Directional Light`(구역 밖·늘 켜짐, 세기 **0.1**, Soft) + `Main/Office Room.prefab` 의 `Directional Light`(켜짐·세기 **1.5**, Soft, 씬 덮어쓰기 없음). 조명을 끄고 켜는 코드 0. `RenderSettings.m_Sun` 이 비어 있어 URP 는 더 밝은 Office 쪽을 주광(그림자)으로 쓰고, 0.1 쪽은 그림자 없는 추가 조명이 된다 — 그림 영향은 작다. 0.1 짜리는 심문·현장에서 유일한 방향광이므로 지우기보다 "오프닝에서 끌지" 를 보는 정도 |

## 7. S2 가 명세와 다르게 한 것 (볼 것 6)

| S2 10장 | 명세 목적을 해치나 | 판단 |
|---|---|---|
| 1. 배치모드 출력 `Logs/ProjectAudit/` | 아니다 | 메뉴는 명세대로 `Temp/`. 둘 다 git 무시. `-auditOut` 도 실측으로 동작 |
| 2. 분류 E | 아니다 | 명세의 "에디터 전용" 쓰임 기준을 드러낸 것. 오히려 정확 |
| 3. 코드 참조 전파 | 아니다 | 단 정적 진입점이 빠졌다(F1) |
| 4. 최상위 타입·주석 제거 | 아니다 | `DemoSkip.cs:176` 의 `Stopwatch` 주석을 참조로 세지 않은 것은 옳다. 지울 때 주석은 고친다(F6) |
| 5. 보류 = 최근 7일 커밋 | **부분적으로 해친다** | 명세 4장 5 는 "지우기 직전에 최신 main 으로 다시 돌린다". 그때(통합들이 끝난 뒤)는 7일이 지나 현장 숨김 22개가 '확실' 로, 경로가 다른 연습 씬 사본이 '확실' 로 바뀐다(F2). 이 보고서 4장이 그 판정을 고정해 두므로 이번 라운드는 막히지 않는다 |
| 6. 메인 씬 인스펙터 문자열 비교 | 아니다 | `doneLabelName` 씬 값이 빈 문자열임을 확인 |
| 7. 텍스처 임포트 크기순 | 아니다 | 성능 점검 목적에 더 맞다. 원본 크기는 칸으로 남아 있다 |
| 8. 추가 지표 | 아니다 | — |
| 9. D 고정 표 | 아니다 | 문서 근거와 일치 |

## 8. 표가 사용자가 고르기에 충분한가 (볼 것 7)

명세 4장의 표(담당자별·분류별·위험도)는 갖췄다. 고르는 데 모자란 것:

1. **"지울 때 함께 고칠 것" 칸이 없다** — S2 는 일부 비고에만 적었다. 이 보고서 4장 표에 후보마다 채웠다
2. **"지우면 얻는 것" 이 없다** — `leave_Button`·현장 숨김처럼 이미 꺼져 있어 이득이 0 인 것과, 씬 한 장(75 KB~800 KB)·스크립트 하나를 같은 '확실' 로 보면 고르기 어렵다. 4장에 "두기 권장"·"후보 아님" 으로 구분했다
3. **담당 칸이 알릴 사람과 다를 때가 있다** — `Helper_UI`(통합 → 김서연에게 알림), `leave_Button`(한지호 → 끈 것은 통합의 씬 덮어쓰기). 4장에 적었다
4. 씬 표의 '마지막 커밋' 사람은 그 파일을 마지막으로 건드린 커밋의 작성자다(`Sleep_yeon_Scene` → 정서윤). 담당과 헷갈리지 않게 담당 칸을 본다
5. 애매한 판정은 없다 — 다만 `Stopwatch`·`MouseInteractor1` 은 씬 삭제와 묶여 있어 "확인 필요" 대신 "조건부(무엇과 함께)" 로 쓰는 편이 고르기 쉽다

## 9. 발견

| # | 심각도 | 파일:줄 | 내용 | 권고 |
|---|---|---|---|---|
| F1 | 낮음 | `Assets/Jeong/Editor/ProjectAudit.cs:412-419`(C 지정), `:366-381`(참조 수집) | 붙은 곳·코드 참조만 보고 `[RuntimeInitializeOnLoadMethod]`·`[InitializeOnLoad]` 같은 정적 진입점을 쓰임으로 치지 않는다. S2 기준 커밋에서 `VolumeSettings`(정적 클래스, `BeforeSceneLoad` 에 저장 볼륨 적용)가 C 로 나온 것이 그 예(그때는 '보류' 로 가려졌다). 지금은 A 라 이번 후보에 영향 없음 | 다음에 도구를 손볼 때 진입점 특성이 있는 스크립트를 A(또는 '확인 필요')로 |
| F2 | 중 | `ProjectAudit.cs:41`(`RecentDays`), `:97`(`PracticeScene` 정규식), `:553`·`:563`(씬 보류), `:771`(프리팹 최근 수정 보류) | '보류' 를 날짜·경로로만 정한다. 명세는 지우기 직전에 다시 돌리라고 하므로 그때는 (a) 현장 숨김 22개가 '확실' 로 바뀌고(실제로는 의도적 숨김), (b) 연습 씬 사본이 `fieldpractice` 가 없는 경로(#440 `Sleepyeon/Field_room_press.unity/…`)면 '확실' 로 보인다 | 지우기 단계는 **이 보고서 4장 표를 기준**으로 하고 재실행 결과는 "새로 생긴 것" 확인에만 쓴다. 도구를 손볼 기회가 있으면 (a) 가장 가까운 프리팹 원본이 모델·팩 프리팹인 꺼진 자식은 "모델 일부 숨김" 으로 따로, (b) 연습 씬은 `Jeong/Prefabs/Field.prefab` 의존 여부로 판별 |
| F3 | 낮음 | S2 보고서 `:131`·`:270`, 도구 `ProjectAudit.cs:1536-1551` | `leave_Button` 의 프리팹 칸이 바깥 인스턴스 원본(`Suspect_ScrollView`)을 가리킨다. 실제 원본은 중첩된 `Jiho/Prefabs/Suspect_Slot.prefab:439`, 꺼 둔 것은 `Main_Scene` 덮어쓰기(UNITY-222 사용자 결정). S2 7-1 ④ "`Suspect_ScrollView.prefab` 편집" 은 부정확 | 4-2 표대로. 이득이 없으니 두기 권장 |
| F4 | 낮음 | S2 보고서 `:129` | `Helper_UI` 담당이 '통합' 으로만 나와 김서연(넣은 사람)이 알릴 목록(S2 7-2)에서 빠졌다 | 김서연 알림 목록에 더한다 |
| F5 | 낮음 | 도구 `ProjectAudit.cs:754-791`(꺼진 것만 방문), S2 보고서 `:130`·`:271` | `BpmPanel_Old` 부모는 켜져 있어 후보로 안 잡히지만 보이지 않고 참조 0 — 문서도 지워도 된다고 적었다 | 지울 때 부모째(4-5) |
| F6 | 낮음 | S2 보고서 `:52`, `Assets/Jeong/Scripts/DemoSkip.cs:176` | `ZoneTriggerVolume` 을 지울 때 고칠 정본 문서가 4곳이 아니라 7개 문서(+`205`·`Specs/Field_Flow_Timer`·`Specs/Field_Interaction`). `Stopwatch` 를 지우면 `DemoSkip.cs:176` 주석이 낡는다 | 4장 표의 목록을 쓴다 |
| F7 | 참고 | S2 보고서 1-2 #1 | "한 벌만 남기고" 는 맞는 방향이나 실제로 바로 되는 것은 `Assets/Assets/Resources/ItemIcons` 제거뿐. `Sleepyeon/Image` 쪽은 메인 씬 스프라이트 25장 재연결이 필요하다 | 성능 조치 범위를 정할 때(브레인) |
| F8 | 참고 | S2 보고서 `:297`(8장 사용법) | Library 없는 워크트리의 첫 실행이 `ProjectSettings/ShaderGraphSettings.asset` 를 다시 쓴다(내용 diff 없음·줄바꿈만, 두 번째 실행에서는 재현 안 됨 — 도구 탓 아님) | 사용법의 restore 줄에 `ProjectSettings/ShaderGraphSettings.asset` 도 |

## 10. 재현

```bash
# 도구 실행 (워크트리, 에디터가 그 프로젝트를 열고 있지 않을 때)
"C:/Program Files/Unity/Hub/Editor/2022.3.62f3/Editor/Unity.exe" -batchmode -quit -nographics -projectPath <워크트리> -executeMethod ProjectAudit.RunBatch -auditOut <폴더> -logFile <로그>
```

- 최신 main 위에 얹기: `git switch --detach origin/main` → `git checkout 05c2fb1 -- Assets/Jeong/Editor/ProjectAudit.cs Assets/Jeong/Editor/ProjectAudit.cs.meta` → 실행 → `git restore --source=HEAD --staged --worktree -- <두 파일>`
- 독립 확인: 스크립트·씬 guid 는 `git grep -l <guid> <리비전> -- Assets ProjectSettings ':!*.cs.meta'`, 메인 씬 오브젝트는 `Main_Scene.unity` YAML 을 문서 단위(`--- !u!<class> &<fileID>`)로 나눠 후보 하위 fileID 를 다른 문서에서 찾는 스크립트(부모의 `m_Children` 제외), 아이콘은 SHA-1

## 문서 영향

정본 문서를 바꾸지 않았다(검증 보고만). 지우기 단계에서 고칠 문서는 4장 표의 "함께 고칠 것" 칸에 후보마다 적었다. 이 검증으로 사실이 달라진 정본 문서는 없다. 참고로 `남은작업_2026-10-27.md:61`(조사 `[~]`)은 이 라운드가 끝나면 브레인이 갱신하고, `:95`(관통 QA 에서 `Helper_UI` 볼 것)는 4-5 판정으로 답이 나왔다 — "안 쓰임, 지우면 닫는다".
