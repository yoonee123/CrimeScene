# S2 구현 보고: 수첩 토글 — 구역 전환 때 닫기 · 허용 구역에서만 Tab (UNITY-252)

- 작성: `[S2]` 세션, 2026-10-13
- 입력: `Docs/Specs/Notebook_Zone_Guard.md` (origin/main, PR #420). 참고 `Specs/Round6a_NotebookToggle.md`, `Specs/Game_Flow_Manager.md` 9장 5번
- 브랜치: `feat/unity-252-notebook-zone`
- 바꾼 파일: `Assets/Jeong/Scripts/NotebookToggle.cs`, 이 보고서
- 김서연 `NotebookManager`·다른 스크립트·씬·프리팹·`.meta`·`Server/`: 바꾸지 않음(`NotebookManager.cs`·`GameFlowManager.cs`·`UIFocus.cs`·`RoundBreakPanel.cs`·`Inter_Manager.cs` 는 읽기만)

## 1. 바꾼 것

- 인스펙터 필드 `[SerializeField] GameZone[] allowedZones = { Field, Interrogation }` ⚠1 (`:31~32`, `[Header("동작")]` 아래, `[Tooltip]` 에 뜻)
- `private GameFlowManager subscribedFlow` — 구독한 관리자 (`:37~38`)
- `OnEnable` 신규 — `SubscribeFlow()` (`:87~90`)
- `Update` — 맨 앞에 지연 구독 `SubscribeFlow()` (`:94`), 토글 키 조건에 `&& (IsOpen || IsZoneAllowed())` (`:102~106`)
- `OnDisable` — `UnsubscribeFlow()` 한 줄 (`:119`)
- 신규 메서드 `SubscribeFlow` (`:212~219`)·`UnsubscribeFlow` (`:221~225`)·`HandleZoneChanged` (`:231~244`)·`IsZoneAllowed` (`:250~255`)
- 클래스 주석에 이 명세 한 줄

구독 방식은 `ItemSlotAcquiredFilter`·`SuspectSelectRoundGate` 와 같다(`subscribedX` 로 기억, 다른 인스턴스면 옛것을 풀고 새로 구독, `OnDisable` 에서 해제, 늦게 생기면 다시 시도). 공개 API(`IsOpen`·`Open`·`Close`·`Toggle`)와 기존 필드 이름은 그대로다.

## 2. 명세 2장 → 시나리오와 코드 위치

줄 번호는 이 브랜치의 `NotebookToggle.cs` 기준.

| # | 때 | 동작 | 코드 위치 |
|---|---|---|---|
| 1 | 관리자가 있고 구역이 바뀜, 수첩 **열림** | 패널을 `SetActive(false)` 로 **소리 없이** 닫고 자기 차단을 푼다. 다음 프레임 `SyncFocus` 는 닫힌 패널을 보므로 차단을 다시 잡지 않는다 → 새 플레이어가 바로 움직인다 | `:231~244` `HandleZoneChanged` (`:238~241` 닫기, `:243` 해제). 구독 `:89`(`OnEnable`) |
| 1-a | 구역이 바뀜, 수첩 **닫힘** | 아무것도 안 함 (`ReleaseFocusIfHeld` 는 안 쥐었으면 무해) | `:238` 조건 |
| 1-b | 관리자가 늦게 깨어남 (`OnEnable` 때 `Instance` 가 null) | 매 프레임 `Update` 첫 줄에서 다시 구독. 이미 같은 관리자를 구독 중이면 즉시 return | `:94` → `:212~219` |
| 1-c | 관리자의 첫 구역 켜기 (`None → 시작 구역`) | 무시 — 시작 상태는 기존 `closeOnStart` 가 정한다 (판단 J2) | `:234` |
| 1-d | 컴포넌트 비활성·파괴 | 구독 해제 + 차단 해제 (`OnDestroy` 앞에 `OnDisable` 이 불린다) | `:119~120` |
| 2 | 관리자가 있고 `Current` 가 허용 목록 **밖**(Opening·Ending), 수첩 닫힘, Tab | 무시 — 열리지 않는다 (엔딩 영상 중 Tab, S3 249 F4) | `:103` `IsZoneAllowed()` false → `:250~255` |
| 3 | `Current` 가 허용 목록 **안**(Field·Interrogation), Tab | 지금처럼 열고 닫는다 | `:103` → `:254` |
| 4 | 허용 목록 밖인데 수첩이 **열려 있음**, Tab | 닫는다 (갇히지 않게) | `:103` `IsOpen ||` 가 구역 판정보다 먼저 |
| 5 | **관리자가 없는 씬**(팀원 연습 씬 등), Tab | 지금 동작 그대로 — 어디서나 | `:253` `flow == null` → true. 구독도 안 함 (`:215`) |
| 5-a | 관리자는 있으나 `Current == None` (`zones` 가 비었거나 관리자 `Start` 전) | 관리자 없는 씬과 같게 — 어디서나 (판단 J1) | `:253` |
| 6 | 채팅·메모 입력창 입력 중 Tab | 무시 (변경 없음) | `:103` `!IsTypingInInputField()` (기존) |
| 7 | ESC 차단·`SyncFocus`·`closeOnStart` | 변경 없음 | `:72~83`, `:194~208` |

**호출 경로 확인(읽기만)**
- `GameFlowManager.RequestZone` (`GameFlowManager.cs:124~158`): `:144` `UIFocus.ReleaseAll()` → 이전 플레이어·roots 끄기 → `Enter` → `:214` `OnZoneChanged?.Invoke(previous, Current)` — 같은 프레임 안이다. 그래서 `HandleZoneChanged` 가 패널을 닫은 뒤 그 프레임·다음 프레임의 `SyncFocus` 는 닫힌 패널을 보고 차단을 잡지 않는다
- `Start` 의 첫 구역 켜기는 `Enter(GameZone.None, start)` (`GameFlowManager.cs:118`) — 시나리오 1-c
- 다른 스크립트는 `NotebookToggle.IsOpen` 만 읽는다(`Inter_Manager.cs:281`, `RoundBreakPanel.cs:366`). `Open`·`Toggle` 외부 호출처 없음

## 3. 흐름 회귀

`git diff --stat origin/main` → `NotebookToggle.cs | 68 +++++-` (66 추가, 2 삭제). 삭제 2줄은 클래스 주석의 명세 줄(`:13`, 한 줄을 둘로)과 토글 키 조건(`:103`, 조건을 덧붙인 같은 줄)이다. 나머지는 추가뿐이다.

- 관리자가 없는 씬: `SubscribeFlow` 는 `Instance == null` 에서 바로 return, `IsZoneAllowed` 는 true → 기존 `Update` 와 같은 분기
- 기존 씬 컴포넌트: 새 필드는 YAML 에 없으므로 필드 초기화 값 `{ Field, Interrogation }` 으로 읽힌다(씬 저장 불필요)

## 4. 검증

### 4-1. 배치모드 컴파일

- `Unity.exe(2022.3.62f3) -batchmode -quit -nographics -projectPath <워크트리> -logFile <로그>`, `Wait-Process` 로 종료까지 기다림
- 결과: 종료 코드 0, `error CS` **0건**, `Exiting batchmode successfully now!`. `Assembly-CSharp.dll` 재컴파일(`Csc`, 캐시 아님) 확인, `NotebookToggle` 관련 `warning CS` 0건
- 워크트리에 `Library` 가 없어 전체 임포트였다. 그때 에디터가 건드린 `.vscode/settings.json`·`ProjectSettings/ShaderGraphSettings.asset`·seo 머티리얼 4개(`crime_tape_01`·`handbag_01`·`phone_01`·`phone_02.mat`)는 `git restore` 로 되돌렸다(커밋에 없음)

### 4-2. 하지 않은 것

- Play Mode — 워크트리에 에디터가 없다. 명세 3장 통합 확인 몫(5장)
- EditMode 테스트 — 명세 4장은 컴파일 + 시나리오 표만 요구한다. `Assets/Jeong` 에 테스트 어셈블리를 새로 만들지 않았다

## 5. 판단한 것

| # | 내용 | 이유 |
|---|---|---|
| J1 | 관리자가 있어도 `Current == None` 이면 **관리자 없는 씬과 같게** 어디서나 Tab 을 받는다 | 명세 문구("관리자가 있고 `Current` 가 목록에 없으면 무시")를 그대로 따르면 `zones` 가 빈 관리자(= "연결 전에는 기존 동작 그대로", `GameFlowManager.cs:88~92`)가 있는 씬에서 수첩이 아예 안 열린다. `None` 은 구역이 아니다(`GameFlowManager.cs:294`). 같은 판정이 이미 `RoundBreakPanel.IsInInterrogationZone` (`RoundBreakPanel.cs:382`) 에 있다 |
| J2 | `previous == None` 인 `OnZoneChanged`(관리자의 첫 구역 켜기)는 무시한다 | 첫 켜기는 전환이 아니다. 또 이 컴포넌트의 `OnEnable` 이 관리자 `Awake` 보다 먼저냐 나중이냐에 따라 그 이벤트를 받기도 못 받기도 한다 — 무시하면 결과가 하나로 정해지고, 시작 상태는 지금처럼 `closeOnStart` 하나가 정한다. 씬 값은 `closeOnStart = true` 라 지금 동작에는 차이가 없다 |
| J3 | 구역 판정은 **토글 키에만** 건다. 공개 `Open()`·`Toggle()` 은 구역을 보지 않는다 | 명세 "토글 키를 무시한다". 외부 호출처가 없고, 코드로 여는 경로를 막으면 공개 API 의 뜻이 바뀐다 |
| J4 | 전환 때 닫기는 `CloseNotebook` 이 아니라 `notebookPanel.SetActive(false)` | 명세대로(`Start` 의 `closeOnStart` 와 같은 경로, 닫힘 효과음 없음). 메모 손실 여부를 읽어 확인했다: `NotebookManager` 는 입력이 바뀔 때마다 저장하고(`NotebookManager.cs:43~46` → `SaveMemoNow`) 컴포넌트 `OnDisable` 에서도 전부 저장한다(`:146~149`). `SetActive(false)` 는 `CloseNotebook` 의 `DeactivateInputField`+`SaveAllMemosNow` 를 건너뛰지만 내용은 이미 저장돼 있다. 남는 차이는 **전환 순간에 한글을 조합 중이던 마지막 글자** 하나가 확정되지 않을 수 있다는 것뿐이다(`closeOnStart` 와 같은 경로라 새로 생긴 위험은 아니다) |
| J5 | `allowedZones` 를 인스펙터에서 비우면 관리자 있는 씬에서는 어디서도 못 연다(열린 것을 닫는 Tab 은 됨) | 설정값이 뜻하는 그대로다. 막을 이유가 없어 경고를 넣지 않았다 |

## 6. 통합 메모

- **씬 연결 없음.** 기존 `NotebookToggle` 컴포넌트에 `allowedZones` 가 기본값 `[Field, Interrogation]` 으로 생긴다. ⚠1 — 오프닝에서도 열게 하려면 인스펙터에 `Opening` 을 더한다(사용자 결정)
- **수첩 캔버스를 구역 roots 에 넣지 말 것.** 씬 텍스트로 본 참고값(에디터 확인 권장): `NotebookToggle` 은 `Noteebook_Canvas/NotebookManager` 에 있고 `Noteebook_Canvas` 는 루트 오브젝트이며 `GameFlowManager.zones` 의 roots 에 들어 있지 않다 → 전환 중에도 켜져 있어 이벤트를 받는다. 이 캔버스를 roots 에 넣으면 꺼진 동안 이벤트를 못 받아, 다시 켜질 때 열린 채 남은 패널을 `SyncFocus` 가 다시 잡는다(이번 결함과 같은 증상)
- **Play 확인 (명세 3장)**
  1. 현장(Field)에서 Tab 으로 수첩을 연 채 `GameFlowManager` 우클릭 `검증: Interrogation 으로` → 수첩이 닫히고 심문실에서 바로 시선·이동이 된다. 콘솔에 `[UIFocus] 모든 소유자를 해제합니다` 뒤 차단이 다시 잡히지 않는다
  2. 엔딩·오프닝에서 Tab 무반응 — 씬 텍스트 기준 main 의 `zones` 에는 Interrogation·Opening·Field 셋만 있다. 엔딩은 Ending 구역이 연결된 뒤(UNITY-249 통합) 확인. 오프닝은 `검증: Opening 으로` 로 확인
  3. 현장·심문실에서 Tab 평소대로(열기·닫기, 입력창 중 무시)
  4. 콘솔 에러 0
- 함께 보면 좋은 것: 허용 구역에서 연 수첩을 연 채로 오프닝 구역으로 가면 1번처럼 닫히고, 오프닝에서 Tab 은 무반응

## 문서 영향

- `Docs/Specs/Game_Flow_Manager.md` 9장 5번 — 미결 "구역 전환 때 열린 수첩을 닫을지" → **닫는다**(UNITY-252)로 해소
- `Docs/201_common.md` 63줄(수첩 행) — "심문 중에도 열린다" 에 **허용 구역(Field·Interrogation)에서만 Tab 으로 열리고, 구역이 바뀌면 소리 없이 닫힌다. 관리자 없는 씬은 어디서나** 를 더한다
- `Docs/204_rooms_notebook.md` 13줄(`NotebookToggle` 행) — 동작에 위 내용, 인스펙터에 `allowedZones`(기본 Field·Interrogation) 추가
- `Docs/Planning/남은작업_2026-10-27.md` 21줄 — "엔딩 영상 중 Tab 을 누르면 수첩이 열린다" 항목을 UNITY-252 로 처리(통합 뒤 체크)
