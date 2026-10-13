# S3 검증 보고: 수첩 토글 — 구역 전환 때 닫기 · 허용 구역에서만 Tab (UNITY-252)

- 작성: `[S3]` 세션, 2026-10-13
- 대상: PR #427 `feat/unity-252-notebook-zone` — **검증 head `262791280961db7580faac495c9ce2a0a43bb21e`** (`gh pr view 427 --json headRefOid`)
- 입력: 명세 `Docs/Specs/Notebook_Zone_Guard.md`(origin/main), S2 보고서 `Docs/Reviews/2026-10-13_S2_NotebookZoneGuard.md`(PR 브랜치). 참고 `Specs/Round6a_NotebookToggle.md`, `Specs/Game_Flow_Manager.md` 4-2장·9장 5번
- 방법: 워크트리에서 PR head 를 detached 로 체크아웃해 배치모드 컴파일, 줄 단위 코드 추적, 저장소 밖 스크래치 Unity 프로젝트에서 리플렉션 시뮬레이션(6장)

## 판정: **통과**

명세 2장의 네 동작(전환 때 소리 없이 닫기, 허용 구역에서만 여는 Tab, 닫는 Tab 은 언제나, 관리자 없는 씬은 그대로)이 모두 구현돼 있고, 바뀌지 않아야 할 것(입력창 중 무시, ESC 차단, `SyncFocus`)은 그대로다. 컴파일 `error CS` 0, 시뮬레이션 40/40 통과. 옛 결함(구역 전환 뒤 `SyncFocus` 가 차단을 다시 잡음)은 대조군으로 재현되고 이번 변경으로 사라지는 것을 확인했다. 발견은 정보 4건뿐이고 고칠 것은 없다.

## 1. 범위 (볼 것 5)

| 확인 | 결과 |
|---|---|
| `git diff --stat origin/main...` (PR head) | `Assets/Jeong/Scripts/NotebookToggle.cs` +66 −2, `Docs/Reviews/2026-10-13_S2_NotebookZoneGuard.md` +91. **이 둘뿐** |
| 김서연 `NotebookManager`(Assets/Sleepyeon)·씬·프리팹·`.meta`·다른 스크립트 | 0 |
| 삭제 2줄 | 클래스 주석의 명세 줄(`:12~13`, 한 줄을 둘로)과 토글 키 조건(`:103`, 같은 줄에 조건 추가). 나머지는 추가뿐 |
| 병렬 PR 과 파일 겹침 | 0 — #418(`FieldRoomTimer`·`ScreenFader`·`ZoneDoor`), #421(`FieldAim`·`EvidencePickup`·`FieldInteractable`·`FieldPrompt`), #417(`PlayerController`·`RoundBreakPanel`), #411(`DemoSkip`·`Server/`), #408(`EndingPlayer`·`Videos/`) |
| 최신 main(`816b2f9`)과 병합 | `git merge-tree --write-tree origin/main 2627912` 충돌 없음 |
| base(`81d698c`) 이후 main 에서 `GameFlowManager.cs`·`UIFocus.cs`·`NotebookManager.cs`·`NotebookToggle.cs`·`Main_Scene.unity` 변경 | 0 — 아래 추적의 전제가 main 에서도 같다 |

## 2. 배치모드 컴파일 (볼 것 1)

- `Unity.exe(2022.3.62f3) -batchmode -quit -nographics -projectPath <워크트리> -logFile <로그>`, `Start-Process … | Wait-Process` 로 종료까지 기다림
- 종료 코드 0, `error CS` **0건**, `Exiting batchmode successfully now!`
- `Csc Library/Bee/artifacts/…/Assembly-CSharp.dll (+2 others)` — CacheHit 표시 없는 실제 컴파일. `NotebookToggle` 관련 `warning CS` 0건
- 임포트가 건드린 `.vscode/settings.json`·`ProjectSettings/ShaderGraphSettings.asset`·seo 머티리얼 4개는 `git restore` 로 되돌림(S2 보고 4-1 과 같은 부작용)

## 3. 구역 전환 때 닫기 — 줄 단위 추적 (볼 것 2)

`GameFlowManager.RequestZone` (`GameFlowManager.cs:124~158`) 한 번의 호출 안에서 일어나는 순서다. 전부 같은 호출 스택(같은 프레임)이다.

| 순서 (명세 4-2) | 위치 | 수첩·차단 상태 |
|---|---|---|
| 2. `UIFocus.ReleaseAll()` | `GameFlowManager.cs:144` | 패널 **열림**, 소유자 0 (이 상태로 프레임이 끝나면 옛 결함) |
| 3. 이전 플레이어 끄기 | `:150` → `:221~239` | 그대로. `NotebookToggle` 은 `Noteebook_Canvas`(씬 최상위) 에 있어 꺼지지 않는다 (5-3) |
| 4. 이전 roots 끄기 | `:153` → `:244~260` | 그대로 |
| 5. 다음 roots → 다음 플레이어 켜기 | `:157` → `:189~203` | 그대로 |
| 7. `Current` 갱신 → `OnZoneChanged(previous, Current)` | `:212`, `:214` | → `NotebookToggle.HandleZoneChanged` (`NotebookToggle.cs:231`) |
| ↳ `previous == None` 이면 끝 | `NotebookToggle.cs:234` | 실제 전환은 `previous` 가 구역이다(`RequestZone` 은 `Current` 를 `previous` 로 넘김, `:140`) |
| ↳ 패널이 열려 있으면 `notebookPanel.SetActive(false)` | `:238~241` | 패널 **닫힘**. `CloseNotebook` 을 부르지 않으므로 `notebookCloseClip` 이 울리지 않는다 — `Start` 의 `closeOnStart`(`:74~77`) 와 같은 방식 |
| ↳ `ReleaseFocusIfHeld()` | `:243` → `:315~321` | 이미 0 이라 무동작(방어) |
| 다음 프레임 `Update` → `SyncFocus` | `:108` → `:194~207` | `open=false`, `held=false` → 어느 분기도 타지 않음. **차단을 다시 잡지 않는다** |

- `RequestZone` 이 `NotebookToggle.Update` 보다 앞서든 뒤서든 같은 결과다: 앞서면 같은 프레임의 `Update` 가 닫힌 패널을 보고, 뒤서면 다음 프레임이 본다
- 메모 손실 없음: 입력마다 `NotebookManager` 의 `onValueChanged` 리스너(`NotebookManager.cs:43~46`)가 저장한다. 리스너는 `NotebookManager.Start` 에서 붙고, ESC 차단은 그 한 프레임 뒤에 컴포넌트를 끄므로(`NotebookToggle.cs:177~187`) 리스너는 살아 있다. 한글 조합 중 마지막 글자는 `closeOnStart`·`CloseNotebook` 경로와 같은 수준(S2 J4)
- 실행 확인: 시뮬레이션 A4~A8(열고 전환 → 닫힘·차단 0 → `Update` 2회 뒤에도 0), A7(뒤에 붙은 구독자가 이벤트를 받을 때 이미 닫힘), **A9 대조군**(구독을 끊고 같은 전환 → 패널이 열린 채 남고 `SyncFocus` 가 차단을 다시 잡음 = 옛 결함 재현), B7(`RequestEnding`), B8(`Restart`), B9(→ Opening)

## 4. 허용 구역 (볼 것 3)

| 경우 | 코드 | 결과 |
|---|---|---|
| `Current` 가 `allowedZones` 밖(Opening·Ending), 수첩 닫힘, Tab | `:103` `(IsOpen \|\| IsZoneAllowed())` → `:250~255` false | **무시** (B3·B4) |
| 목록 안(Field·Interrogation) | `:254` true | 평소대로 (B1·B2) |
| 목록 밖인데 수첩 열림 | `IsOpen` 이 먼저 true → 단락 평가 | **닫는 Tab 은 받는다** (B5·B6) |
| 관리자 없는 씬 | `:253` `flow == null` → true, `SubscribeFlow` 는 `:215` 에서 바로 return | 지금 동작 그대로 (F1~F4) |
| 관리자는 있으나 `Current == None`(zones 빈 관리자) | `:253` → true | 어디서나 (G1). S2 판단 J1 — 7장 F2 |
| 기본값 | `:32` `{ Field, Interrogation }` | B0. 기존 씬 컴포넌트 YAML 에 키가 없어도 필드 초기값이 남는다(I1), 인스펙터에 배열로 보인다(I2) |

- 수첩을 여는 다른 경로: `SuspectNotebookTab.OpenFor`(`SuspectNotebookTab.cs:123`) 는 호출처 0, `Main_Scene` 의 UnityEvent 중 수첩 패널·`NotebookManager`·`NotebookToggle` 을 대상으로 하는 것 0, `NotebookManager.OnGUI` 의 ESC 는 첫 프레임 뒤 꺼짐. 그래서 허용 구역 밖에서 수첩이 열리는 길은 사실상 없고, 열려도 Tab 으로 닫힌다
- 구역 판정은 토글 키에만 걸린다. 공개 `Open()`·`Toggle()` 은 구역을 보지 않는다(S2 J3) — 외부 호출처가 없고 명세가 "토글 키를 무시" 라고 했으므로 맞다

## 5. 구독·해제·불변 (볼 것 4)

### 5-1. 구독·해제

| 경우 | 코드 | 실행 확인 |
|---|---|---|
| 관리자가 먼저 깨어남 | `OnEnable` `:87~90` → `SubscribeFlow` `:212~219` | A0 (handlers=1) |
| 매 프레임 지연 구독이 중복되지 않음 | `:215` `flow == subscribedFlow` 이면 return | A3·C4·D3 (handlers=1 유지) |
| 관리자가 늦게 깨어남 | `Update` 첫 줄 `:94` | D1·D2·D4 |
| `Instance` 가 다른 관리자로 바뀜 | `:216` 옛것 해제 후 새로 구독 | C5 (옛 0·새 1) |
| `Instance` 가 파괴된 관리자 | `flow` 가 `GameFlowManager` 형이라 Unity `==` 로 null 판정 | D5 |
| `OnDisable` | `:119` `UnsubscribeFlow` → `:221~225`, `:120` 차단 해제 | C1·C2 (handlers=0, `subscribedFlow` null) |
| 재활성 | `OnEnable` 재구독 | C3 |
| 파괴 | `OnDestroy` 앞에 `OnDisable` 이 불려 해제된다. `OnDestroy`(`:123~126`)는 그대로 | — |
| 씬 재로드(`GameRestart`, `GameRestart.cs:234~`) | 새 인스턴스는 `subscribedFlow` 가 null 에서 시작. 옛 관리자가 먼저 파괴돼 있으면 `subscribedFlow != null` 이 false 라 해제를 건너뛰지만, 파괴된 관리자의 대리자 목록이 남을 뿐 호출될 일이 없다. `GameFlowManager.ResetStatics`·`OnDestroy` 가 `Instance` 를 비운다 | D5 와 같은 판정 |

### 5-2. 첫 구역 켜기 무시 (S2 J2)

`GameFlowManager.Start` 의 `Enter(GameZone.None, start)`(`GameFlowManager.cs:118`) 는 `:234` 에서 무시된다. `closeOnStart=false` 로 열린 채 시작하는 설정에서도, 구독이 관리자 `Start` 보다 먼저든 나중이든 결과가 같다(E1). 씬 값은 `closeOnStart: 1` 이라 지금 동작은 바뀌지 않는다.

### 5-3. 씬 위치 (텍스트 확인 — 에디터 재확인은 통합 몫)

`Main_Scene.unity` 에서 `NotebookToggle`(fileID 991635563) 과 `NotebookManager`(991635564) 는 `Noteebook_Canvas`(GO 1042314689, 부모 없음 = 씬 최상위, 프리팹 인스턴스 아님) 아래 `NotebookManager` 오브젝트에 있다. `GameFlowManager.zones` 는 Interrogation(4)·Opening(2)·Field(3) 셋이고 roots 는 1609563983·1382445348·1040078054 — `Noteebook_Canvas` 는 어느 구역 roots 에도, 그 자식에도 들지 않는다. 그래서 전환 중에도 `NotebookToggle` 이 켜져 있어 이벤트를 받는다.

### 5-4. 불변

- 입력창 중 무시: `:103` `!IsTypingInInputField()` 그대로, 함수 `:261~288` 무변경
- ESC 차단: `Start` `:81~84`·`DisableEscToggleRoutine` `:177~187` 무변경
- `SyncFocus` `:194~207` 무변경, `Update` 에서 부르는 위치(`:108`)도 그대로
- 공개 API(`IsOpen`·`Open`·`Close`·`Toggle`)·기존 필드 이름 무변경. `IsOpen` 을 읽는 `Inter_Manager.cs:281`·`RoundBreakPanel.cs:366` 의 의미도 그대로

## 6. 실행 확인 — 스크래치 시뮬레이션

워크트리에 에디터가 없고 메인 트리는 통합 세션이 쓰므로, **저장소 밖 스크래치 폴더**에 최소 Unity 프로젝트(ugui 1.0.0, textmeshpro 3.0.7)를 만들어 PR head 의 `NotebookToggle.cs`(해시 일치 확인)·`GameFlowManager.cs`·`UIFocus.cs`·`NotebookManager.cs` 를 그대로 복사하고, `PlayerController` 만 `isUIActive` 하나짜리 대역으로 두었다. 편집 모드라 생명주기가 돌지 않으므로 `Awake`·`OnEnable`·`Start`·`Update`·`OnDisable`·`SyncFocus` 를 리플렉션으로 직접 불렀다. 토글 키 입력 자체는 넣을 수 없어 `Update` 의 조건 중 `(IsOpen || IsZoneAllowed())` 부분을 평가했다. 저장소에는 아무것도 더하지 않았다.

결과: **`[S3SIM RESULT] pass=40 fail=0`** (`-executeMethod S3Sim.Run`, 종료 코드 0)

| 묶음 | 항목 | 내용 |
|---|---|---|
| A 핵심 전환 | A0~A11 | 구독, 열고 전환 → 닫힘·차단 0, 다음 프레임 재차단 없음, 대조군으로 옛 결함 재현 |
| B 허용 구역 | B0~B9 | 기본값, 구역별 Tab, 밖에서 열린 것 닫기, `RequestEnding`·`Restart`·Opening 전환 |
| C 해제 | C1~C5 | `OnDisable` 해제, 재구독, 중복 없음, 관리자 교체 |
| D 지연 구독 | D1~D5 | 늦게 깨어난 관리자, 파괴된 관리자 |
| E 첫 켜기 | E1 | `None → start` 무시 |
| F·G 관리자 없음·빈 zones | F1~F4, G1 | 기존 동작 그대로 |
| I 직렬화 | I1~I2 | 키 없는 데이터에도 기본값 유지, 인스펙터 배열 |
| H (참고) | H1 | 7장 F1 관찰 |

## 7. 발견

| # | 심각도 | 파일:줄 | 내용 | 재현 | 조치 |
|---|---|---|---|---|---|
| F1 | 정보 | `NotebookToggle.cs:234` | `startZone` 이 `zones` 에 없는 **잘못된 설정**에서는 관리자가 `Current == None` 으로 남고, 그 뒤 첫 `RequestZone` 이 `previous == None` 으로 와서 J2 의 무시에 걸린다 → 수첩이 열린 채 남고 `SyncFocus` 가 다시 잡는다 | 시뮬레이션 H1: `open=True held=True` | 없음. 관리자가 경고를 남기는 설정 오류이고(`GameFlowManager.cs:99`), 수첩이 화면에 보이며 Tab 으로 닫혀 갇히지 않는다. 지금 씬은 `startZone: 4`(Interrogation, zones 에 있음)라 생기지 않는다 |
| F2 | 정보 | `NotebookToggle.cs:253` | 명세 문구("관리자가 있고 `Current` 가 목록에 없으면 무시")와 달리 `Current == None` 이면 허용한다(S2 J1) | G1 | **수용.** `None` 은 구역이 아니고(`GameFlowManager.cs:294`), zones 빈 관리자는 "연결 전에는 기존 동작 그대로"(`:88~92`)가 계약이다. `RoundBreakPanel.IsInInterrogationZone` 과 같은 판정 |
| F3 | 정보 | `Main_Scene.unity` (통합) | 수첩 캔버스가 구역 roots 에 들어가면 꺼진 동안 이벤트를 못 받아, 다시 켜질 때 열린 채 남은 패널을 `SyncFocus` 가 다시 잡는다(이번 결함과 같은 증상). 지금은 roots 밖(5-3) | 코드 추적 | 통합이 `Noteebook_Canvas` 를 roots 에 넣지 않는다(S2 통합 메모와 같음) |
| F4 | 정보 | `GameFlowManager.cs:214` | `OnZoneChanged` 는 멀티캐스트라, 앞선 구독자가 예외를 던지면 뒤의 `HandleZoneChanged` 가 불리지 않는다. 병렬 PR #418 의 `FieldRoomTimer` 가 새 구독자다. 이번 PR 의 결함은 아니다 | 코드 읽기 | 통합 Play 확인의 "콘솔 에러 0" 이 이것도 덮는다 |

## 8. 통합에 넘길 것

- **씬 연결 없음.** 기존 `NotebookToggle` 컴포넌트에 `allowedZones` 가 기본값 `[Field, Interrogation]` 으로 생긴다(씬 저장 때 YAML 에 기록). ⚠1(오프닝 허용)은 사용자 결정 — 시연 대본(`Planning/시연영상_대본.md`)에 수첩·Tab 장면은 없다
- **Play 확인**은 통합 지시서 `Integration_2026-10-13_FieldBundle.md` 9번 그대로: ① 현장에서 수첩을 연 채 `검증: Interrogation 으로` → 수첩이 닫히고 심문실에서 바로 시선·이동, 콘솔에 `[UIFocus] 모든 소유자를 해제합니다` 뒤 다시 잡히지 않음 ② 엔딩·오프닝에서 Tab 무반응 — **엔딩은 `Integration_2026-10-13_DemoEnding.md` 로 Ending 구역이 연결된 뒤**(현재 main 의 zones 에는 Ending 이 없어 `RequestEnding` 이 경고만 하고 전환하지 않는다. 묶음 지시서 착수 조건 ③이 이 순서를 이미 요구한다) ③ 현장·심문실 Tab 평소대로, 입력창 중 무시 ④ 콘솔 에러 0
- 함께 보면 좋은 것: 열린 수첩에서 닫힘 효과음이 **나지 않는지**(전환 때 닫기는 소리 없음이 명세다)
- 에디터로 `Noteebook_Canvas` 가 roots 밖인지 한 번 확인(F3, 5-3 은 씬 텍스트 기준)

## 문서 영향

S2 보고서의 4건을 확인했다 — 줄 위치가 origin/main 과 맞다(`201_common.md:63` 수첩 행, `204_rooms_notebook.md:13` `NotebookToggle` 행, `Planning/남은작업_2026-10-27.md:21` 엔딩 중 Tab 항목, `Specs/Game_Flow_Manager.md` 9장 5번 미결). 더할 것 없음.
