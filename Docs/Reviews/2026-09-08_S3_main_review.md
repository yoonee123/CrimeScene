# [S3 검증] main 브랜치 코드 리뷰 (2026-09-08)

- 대상: `main` (30d7fa3) 의 `Assets/**/*.cs` 26개 (`Assets/etc` 제외) + `Server/index.js`
- 검증 트리: 워크트리 `.claude/worktrees/happy-morse-6ee506` (main 과 동일 커밋, 미커밋 변경 없음)
- 씬 분석 기준: `Assets/Main/Main_Scene.unity` 를 YAML 로 직접 파싱 (프리팹 오버라이드 포함)
- 코드 수정·커밋 없음. 아래 "확신도" 표기: **확인** = 코드/씬 파일로 재현 경로를 확인, **추측** = 런타임·DB 상태를 가정

---

## (a) 컴파일 결과

### 실행 방식

UnityMCP 리소스 `mcpforunity://instances` 결과: 연결된 인스턴스는 `260905Hackathon@84a26d714b9dab2c` (Unity 6000.0.66f2) 하나뿐이고 **CrimeScene 인스턴스는 없음**. 따라서 CLAUDE.md 6-6 절의 대체 절차대로 워크트리에서 배치모드 컴파일을 실행했다.

```
"C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe" -batchmode -quit -nographics
  -projectPath C:\Unity\Workspace\CrimeScene\.claude\worktrees\happy-morse-6ee506
  -logFile ...\Logs\s3_compile.log
```

### 결과 원문 요약 (`Logs/s3_compile.log`, 21,594줄)

| 항목 | 결과 |
|---|---|
| 프로세스 종료 코드 | 0 (`Exiting batchmode successfully now!`) |
| `error CS` | **0건** |
| `warning CS` (Assets 스크립트) | **0건** |
| Assembly-CSharp 빌드 | `Csc Library/Bee/artifacts/1900b0aE.dag/Assembly-CSharp.dll` → `Tundra build success (16.84 seconds), 646 items updated` |
| CompileScripts 소요 | 18,569 ms (첫 임포트, Library 신규 생성) |

스크립트와 무관한 로그 항목 (참고):

- `[Licensing::Module] Error: Access token is unavailable` — 배치모드 라이선스 갱신 경고, 환경 문제
- `Unexpected error in Burst compilation ... DllNotFoundException ... Library\BurstCache\JIT\...` — 워크트리에 Library 를 처음 만들며 Burst JIT 캐시 로드 실패. C# 컴파일에는 영향 없음
- `Assets/Jeong/Model/dancer07/dancer07.obj`: `invalid Avatar Rig Configuration ... Required human bone 'Hips' not found`, `Can't import normals` — 모델 임포트 경고 (Jeong)
- URP/TMP 셰이더 fallback not found 다수 — 첫 임포트 시 셰이더 순서 문제, 에디터에서는 재현되지 않는 것이 일반적

**결론: 26개 스크립트 모두 Unity 2022.3.62f3 에서 에러·경고 없이 컴파일된다.** 런타임(Play Mode) 검증은 CrimeScene 에디터 인스턴스가 MCP 에 연결되지 않아 수행하지 못했다. 아래 발견 사항은 정적 분석 + 씬 파일 파싱 결과다.

### Main_Scene 실제 구성 (CLAUDE.md 6-2 보정)

씬 파일을 파싱한 결과 CLAUDE.md 에 적힌 목록보다 더 많은 스크립트가 **프리팹 인스턴스로** 올라가 있다.

| 스크립트 | 개수 | 위치 |
|---|---|---|
| Inter_Manager | 1 | `GameManager/InterrogationManager` |
| ChatManager | 1 | `GameManager/ChatManager` (Jiho/Prefabs/ChatManager.prefab 인스턴스) |
| **SuspectManager** | 1 | `GameManager/SuspectManager` (Jiho/SuspectManager.prefab 인스턴스) — CLAUDE.md 목록에 없음 |
| **ItemInventoryManager** | 1 | `GameManager/ItemInventoryManager` (프리팹 인스턴스) — CLAUDE.md 목록에 없음 |
| ItemSlot | 3 | `InterUI/InterPanel/Itemch/.../Content` 아래 ItemSlotPrefab 인스턴스 |
| Inter_UI | 1 | `InterUI` |
| CanvasMouseController | 2 | `SuspectUI`, `InterUI` — **둘 다 `playerController` → `Player (Office)` (비활성 오브젝트)** |
| **Inter_Trigger** | 1 | `InterragationRoom/.../InterrogationTrigger` (Jeong/Prefabs/InterragationRoom.prefab 인스턴스) — CLAUDE.md 목록에 없음 |
| SuspectEntrance | 씬 레벨 5 + 프리팹 내부 ≥5 | 씬 레벨 5개는 각 용의자 모델(FBX) 인스턴스에 추가된 컴포넌트, 그 부모인 `Suspect.prefab` 4개와 `InterragationRoom.prefab` 안의 `beautiful`, `dancer.prefab` 이 각각 자체 SuspectEntrance 를 가짐. **런타임 총 개수는 10개 안팎 (에디터 확인 필요)** |
| PlayerController / PlayerFootsteps | 2 / 2 | `Player (Interrogation)` (활성), `Player (Office)` (**비활성**) |
| AudioManager | 1 | `'@AudioSystem'` — `ambienceSource` 가 NULL |
| OpeningSequence / PhoneTrigger / ShowTextOnInput | 각 1 | `Office Room .prefab` 인스턴스 — **루트가 비활성(m_IsActive=0)** 이라 현재 실행되지 않음 |
| RoomInventoryManager / NotebookManager / Stopwatch / MouseInteractor / DoorController / HelperDialogueTrigger | 0 | Main_Scene 에 없음 (Sleep_yeon_Scene, Sleepyeon/Prefab/InterragationRoom.prefab 에만 존재) |

카메라: `Player (Interrogation)/Main Camera`, `Player (Office)/Main Camera` 둘 다 `MainCamera` 태그. 현재는 Office 가 비활성이라 `Camera.main` 이 하나로 결정된다.

---

## (b) 발견 목록 (심각도순)

### 🔴 H1. ChatManager 가 감정 애니메이션을 적용할 용의자를 잘못(임의로) 고정한다

- **파일:줄**: `Assets/Jeong/Scripts/ChatManager.cs:77-93` (`ResolveSuspectAnimator`), `:69-75` (`Awake`)
- **확신도**: 확인 (씬 파일: ChatManager 인스턴스의 `suspectEntrance` 오버라이드가 NULL)
- **재현**: Main_Scene 진입 → `Awake` 에서 `suspectEntrance == null` 이므로 `FindObjectOfType<SuspectEntrance>()` 로 씬의 SuspectEntrance ≥10개 중 **임의의 하나**의 Animator 를 잡고 `suspectAnimator` 에 **영구 캐시**한다 (`if (suspectAnimator != null) return;`). 이후 `SuspectManager` 가 `SetCurrentSuspect("swan")` 을 호출해도 애니메이터는 바뀌지 않는다.
- **영향**: 심문 중 서버가 준 `emotion` 이 실제 앉아 있는 용의자가 아닌 다른 모델(예: 방 밖에 서 있는 director)에 적용되거나, `FindObjectOfType` 이 Animator 없는 부모 오브젝트를 잡으면 감정 연출이 아예 나오지 않는다. 결과가 실행마다 다를 수 있다.
- **수정 제안** (Jeong): `SetCurrentSuspect(string id)` 에서 `suspectAnimator = null` 로 리셋하고, SuspectManager 가 심문 버튼에서 `chatManager.SetCurrentSuspect(id, matchingEntrance)` 처럼 **선택한 SuspectEntrance 를 함께 넘기게** 시그니처를 확장한다. 또는 `SuspectEntrance.TriggerWalkToChair()` 안에서 `FindObjectOfType<ChatManager>()?.BindSuspect(this)` 를 호출한다. `FindObjectOfType<SuspectEntrance>()` 폴백은 제거한다.
- **담당**: Jeong (ChatManager) + Jiho (SuspectManager 호출부 한 줄)

### 🔴 H2. `PlayerController.isUIActive` 를 세 곳이 서로 덮어써서 커서/조작 상태가 실행 순서에 의존한다

- **파일:줄**:
  - `Assets/Jeong/Scripts/PlayerController.cs:38-53` — `isUIActive == false` 면 **매 프레임** `SetCursorLock(true)`
  - `Assets/Jeong/Scripts/Inter_Manager.cs:48-68` — **매 프레임** `isUIActive = suspectSelectUI.activeInHierarchy || mainPanel.activeInHierarchy || isInterrogating` 로 **무조건 대입**
  - `Assets/Sleepyeon/SourceCode/CanvasMouseController.cs:13-51` — OnEnable/OnDisable 에서 `isUIActive` 대입 + 커서 직접 조작
  - `Assets/Sleepyeon/SourceCode/RoomInventoryManager.cs:151-165` — OnEnable 과 **매 프레임** `Cursor.lockState = None` (isUIActive 는 건드리지 않음), `:111-116` Start 에서 `inventoryPanel.SetActive(true)`
  - `Assets/Sleepyeon/SourceCode/NotebookManager.cs:152-171` — ESC 로 수첩 토글, 커서·isUIActive 처리 없음, `e.Use()` 로 ESC 를 전역 소비
  - `Assets/Jiho/Scripts/SuspectManager.cs:73-78` — OnEnable 에서 커서 해제 (GameManager 자식이라 **씬 로드 시 1회만** 실행됨)
- **확신도**: 확인 (Main_Scene 흐름), 통합 시나리오는 코드 기반 추론
- **Main_Scene 현재 상태 추적**:
  1. 로드: 두 CanvasMouseController 의 OnEnable 이 `Player (Office)`(비활성).isUIActive=true 로 씀 → 활성 플레이어와 무관, 효과 없음. SuspectManager.OnEnable 커서 해제 → 다음 프레임 PlayerController 가 다시 잠금. 결과: 정상 잠금.
  2. `Inter_Manager.Start` 가 SuspectUI 를 끄면 CanvasMouseController.OnDisable → 커서 잠금 + Office.isUIActive=false. 무해.
  3. E 키 → `isInterrogating=true` → 착석 후 SuspectUI on → Inter_Manager.Update 가 Interrogation.isUIActive=true → PlayerController 가 매 프레임 커서 해제. **여기까지는 동작한다.** 단, CanvasMouseController 는 엉뚱한 플레이어를 가리키고 있어 사실상 기여하지 않는다.
  4. 심문 버튼 → SuspectUI off → OnDisable 이 커서를 잠그지만 `isInterrogating` 이 true 라 다음 프레임 PlayerController 가 다시 푼다 (1프레임 깜빡임). 용의자가 걸어오는 동안 커서가 보이고 자유롭다.
  5. **심문을 끝내는 코드가 없다** (H/M2 참조). `isInterrogating` 이 영원히 true → 플레이어는 두 번 다시 움직일 수 없고 커서는 계속 해제 상태.
- **수첩·방 인벤토리를 Main_Scene 에 넣을 때 실제로 일어나는 일** (추론):
  - RoomInventoryManager.Start 가 `inventoryPanel` 을 켜고 Update 가 매 프레임 `Cursor.lockState=None` → PlayerController.Update 는 매 프레임 `Locked`. 같은 프레임에 둘 다 쓰므로 **스크립트 실행 순서(기본값: 비결정)** 에 따라 최종 상태가 결정된다. 잠금이 이기면 마우스가 화면 중앙으로 고정되어 UI 클릭이 불가능하고, 해제가 이기면 PlayerController 가 여전히 `HandleRotation/HandleMovement` 를 실행하므로 **인벤토리를 클릭하려 마우스를 움직이면 시점이 돌아간다** (isUIActive 가 false 이므로 조작 차단이 안 됨).
  - NotebookManager 는 커서를 아예 만지지 않으므로 ESC 로 수첩이 열려도 커서가 잠겨 입력창을 클릭할 수 없다. 설령 NotebookManager 가 `isUIActive=true` 를 쓰더라도 Inter_Manager.Update 가 매 프레임 false 로 덮어써서 **어느 쪽 Update 가 나중에 도느냐**로 결과가 갈린다.
  - `NotebookManager.OnGUI` 의 `e.Use()` 는 ESC KeyDown 을 전역에서 소비한다. 다른 UI(용의자 선택, 심문 패널)의 ESC 닫기를 추가하면 먹히지 않는다.
- **영향**: 통합 후 수첩/인벤토리 사용 불가 또는 시점 튐. 현재 Main 에서도 CanvasMouseController 참조가 잘못돼 있어 언젠가 `Player (Office)` 를 활성화하면 두 PlayerController 가 같은 `Camera.main` 을 회전시키는 2차 문제가 생긴다.
- **수정 제안**:
  1. (Jeong, 인터페이스) `isUIActive` 를 **직접 쓰지 않게** 하고 참조 카운트형 정적 헬퍼를 둔다. 예: `UIFocus.Acquire(object owner)` / `UIFocus.Release(object owner)` / `UIFocus.IsAnyOpen`. PlayerController.Update 는 `UIFocus.IsAnyOpen || isUIActive` 를 본다. Inter_Manager 는 자기 UI 두 개와 `isInterrogating` 을 Acquire/Release 로 바꾸고 매 프레임 대입을 없앤다.
  2. (Sleepyeon) RoomInventoryManager.Update 의 커서 조작과 Start 의 `inventoryPanel.SetActive(true)` 제거, 열고 닫을 때 `UIFocus.Acquire/Release` 호출. NotebookManager.OpenNotebook/CloseNotebook 도 동일. CanvasMouseController 는 커서 텍스처만 담당하고 `isUIActive` 대입을 지운다.
  3. (통합 세션) Main_Scene 의 두 CanvasMouseController.playerController 를 `Player (Interrogation)` 으로 재연결하거나, 1번 적용 후 필드 자체를 제거한다.
- **담당**: Jeong (PlayerController, Inter_Manager) · Sleepyeon (CanvasMouseController, RoomInventoryManager, NotebookManager) · 통합 (씬 연결)

### 🔴 H3. 서버 `keyItems` 가 DB 의 `item_id` 와 거의 매칭되지 않아 증거 제시가 대부분 -5 로 처리된다

- **파일:줄**: `Server/index.js:44, 55, 66, 77, 88` (keyItems), `:173-175` (`evidenceValid = keyItems.some(key => item_id.toLowerCase().includes(key))`)
- **확신도**: **추측** — DB 의 실제 item_id 는 조회하지 못했다. `Assets/Resources/ItemIcons/*.png` 파일명(ItemSlot 이 `ItemIcons/{item_id}` 로 로드)과 `RoomInventoryManager.GetRoomIdFromItemId` 의 switch 를 DB id 로 가정했다: `alimony, credit_card, deposit, dress, endorphin, energy_drink, engagement, fire_extinguisher, glass_chop, hong_notebook, insulin, loan_contract, makeup_bag, name_card, paparazzi, park_diary, park_sp, park_tb, shoulder_girdle, stocking, training, victim_sp, yearbook`
- **재현**: 아이템 슬롯 클릭 → ChatManager 가 `item_id="yearbook"` 로 전송 → 서버 `beautiful.keyItems` = `['album','card','insulin','phone','vase','extinguisher','ribbon','carrier']` 중 `includes` 되는 것이 없음 → `attackScore = -5`.
- **매칭 표 (가정한 DB id 기준)**:

| 용의자 | 매칭되는 DB 아이템 | 매칭 실패 keyItems |
|---|---|---|
| beautiful | credit_card(card), insulin, fire_extinguisher(extinguisher) — 3/8 | album, phone, vase, ribbon, carrier |
| director | makeup_bag(bag) — 1/5 | vase, money_doc, divorce_doc, plan |
| reporter | credit_card·name_card(card), stocking — 2/6 | article, laptop, photo, phone |
| screening | **0/4** | phone, bank_doc, resort_doc, agreement |
| swan | dress — 1/5 | medicine, tablet, video, box |

- **영향**: 핵심 증거(졸업앨범=yearbook, 어깨띠=shoulder_girdle, 깨진 유리=glass_chop, 통화기록=park_sp 등)를 제시해도 긴장도가 오히려 내려간다. 게임 진행 불가 수준.
- **수정 제안** (Server): keyItems 를 DB item_id 와 **정확히 일치**하는 목록으로 교체하고 `includes` 대신 `===` 비교. 가능하면 `items` 테이블에 `suspect_id`(또는 `key_for`) 컬럼을 두고 서버가 DB 에서 판정한다. 배포 전 DB 의 `SELECT item_id FROM items` 결과로 표를 검증할 것.
- **담당**: Server

### 🔴 H4. 서버가 Gemini 호출 **전에** 긴장도를 커밋하고, 인메모리·전 클라이언트 공유이며, 클라이언트는 초기값 10 을 하드코딩한다

- **파일:줄**: `Server/index.js:203-206` (tension 저장) → `:229-263` (Gemini 대사 생성), `:109-117` (인메모리 상태), `Assets/Jeong/Scripts/Inter_Manager.cs:208` (`SetupInterrogationUI(10f)`)
- **확신도**: 확인
- **재현 1 (이중 가산)**: 대사 생성 단계에서 Gemini 가 503 재시도 3회 후 실패 → `next(error)` → 500. 그러나 `suspectTensions[id]` 는 이미 +15~20 반영됨. Unity 는 "대답할 수 없을거 같아요" 말풍선을 띄우고, 플레이어가 같은 질문을 다시 보내면 또 가산된다.
- **재현 2 (상태 불일치)**: 서버가 며칠째 떠 있고 다른 팀원이 테스트로 beautiful 의 tension 을 85 까지 올려 둠 → 내가 Main_Scene 에서 심문 시작 → `Inter_UI` 는 10(65~75 bpm) 표시 → 첫 답변에서 갑자기 tension≈100, `caseResolved=true`.
- **재현 3 (재시작)**: 서버 재시작 시 모든 tension 이 10 으로 돌아간다. DB 의 `chat_count` 는 남아 있어 "5번 심문한 용의자" 인데 긴장도는 초기값.
- **영향**: 테스트 재현성 없음, 데모 중 예측 불가한 결과. 클라이언트에 tension 을 초기화·조회하는 호출이 하나도 없다 (`reset-tension` 호출부 0건).
- **수정 제안**:
  - (Server) tension 커밋을 대사 생성 성공 **이후**로 이동. `interrogation_log` 테이블에 `tension INT DEFAULT 10` 컬럼을 추가해 영속화하거나, 최소한 `GET /api/tension/:suspectId` 를 추가.
  - (Jiho) 심문 버튼 클릭 시 `POST /api/reset-tension {suspect_id}` 를 호출하거나(새 게임 정책이면), (Jeong) `SetupInterrogationUI` 에 서버 현재값을 넣는다.
  - 다중 클라이언트 동시 테스트가 필요하면 세션 키(예: 헤더 `X-Session`) 별로 tension 을 분리.
- **담당**: Server (주) · Jeong/Jiho (호출부)

### 🔴 H5. SuspectManager 가 DB 행 순서와 `suspectEntrances[i]` 를 인덱스로 짝지어 엉뚱한 모델이 걸어올 수 있다

- **파일:줄**: `Assets/Jiho/Scripts/SuspectManager.cs:148-182`
- **확신도**: 확인 (코드) / 실제 오배치 여부는 추측
- **재현**: `GET /api/suspects` 는 `SELECT ... FROM suspects` 에 `ORDER BY` 가 없다 (`Server/index.js:361`). 행 순서가 PK/삽입 순서에 따라 바뀌면 `response.suspects[i]` 와 인스펙터의 `suspectEntrances[i]` 가 어긋난다. 씬의 용의자 오브젝트는 이미 `swan, reporter, screening, director, beautiful` 로 **이름이 suspect_id 와 같다.**
- **영향**: "김백조 심문" 을 눌렀는데 장심사 모델이 걸어오고, ChatManager 는 swan 프롬프트로 대화. 
- **수정 제안** (Jiho): `suspectEntrances` 에서 `e.gameObject.name == suspect.suspect_id` 로 찾거나, SuspectEntrance 에 `public string suspectId` 필드를 추가해 매칭. 서버 쿼리에도 `ORDER BY suspect_id` 추가 (Server).
- **담당**: Jiho · Server

### 🟠 M1. `StopCoroutine("ResetTalkingState")` 는 `IEnumerator` 로 시작한 코루틴을 멈추지 못한다

- **파일:줄**: `Assets/Jeong/Scripts/ChatManager.cs:308-309`
- **확신도**: 확인 (Unity 문서: 문자열 `StopCoroutine` 은 문자열 `StartCoroutine` 으로 시작한 코루틴만 대상)
- **재현**: 응답 A 수신(0초, IsTalking=true, 4초 타이머 시작) → 즉시 다음 질문, 응답 B 가 2.5초에 도착(IsTalking=true, 새 4초 타이머) → **4초에 A 의 타이머가 IsTalking=false** → B 의 말하기 애니메이션이 1.5초 만에 끊김.
- **영향**: 연속 대화 시 상체 대화 애니메이션이 중간에 끊긴다. CLAUDE.md 6-5 에 이미 금지 규칙으로 적혀 있다.
- **수정 제안** (Jeong): `private Coroutine resetTalkingRoutine;` 을 두고 `if (resetTalkingRoutine != null) StopCoroutine(resetTalkingRoutine); resetTalkingRoutine = StartCoroutine(ResetTalkingState(4f));`
- **담당**: Jeong

### 🟠 M2. 심문은 씬당 1회만 가능하고 종료 경로가 없다. `Inter_Trigger.interrogationUI` 는 실제로는 안내 텍스트다

- **파일:줄**: `Assets/Jeong/Scripts/Inter_Trigger.cs:5, 15, 24, 32`, `Assets/Jeong/Scripts/Inter_Manager.cs:70-80, 187-211`, `Assets/Jeong/Scripts/SuspectEntrance.cs:39-43`
- **확신도**: 확인 (씬: `Inter_Trigger.interrogationUI` → `InterUI/InteractText` (TMP 텍스트, 초기 비활성))
- **재현 (재진입)**: E 키 → `StartInterrogation` 이 `interrogationTrigger.SetActive(false)` 로 트리거 오브젝트 자체를 끈다. 이후 아무도 다시 켜지 않고, `Inter_UI.HideUI()` 런타임 호출부도 0건, `isInterrogating/isPlayerSeated/isSuspectSeated` 를 되돌리는 코드도 없다. 트리거가 꺼지면서 `OnTriggerExit` 도 오지 않아 `playerInside` 는 true 로 남지만 Update 가 돌지 않으니 무해.
- **재현 (SuspectEntrance)**: 같은 용의자를 두 번 부르면 `isArrived` 가 true 라 경고만 남기고 `SetSuspectArrived` 를 다시 보내지 않는다. 다른 용의자를 부르면 먼저 앉은 모델은 그 자리에 그대로 있고 두 번째가 같은 `SittingPivot` 으로 걸어와 겹친다.
- **재현 (필드명)**: `interrogationUI.SetActive(true)` 는 "E 키 안내" 텍스트를 켜는 것이며 심문 UI 와 무관. 프리팹 기본값은 두 필드 모두 NULL 이라 다른 씬(Sleepyeon/Prefab/InterragationRoom.prefab, Main/Prefabs/Player_Chair.prefab)에서 연결이 빠지면 `OnTriggerEnter` 에서 NRE.
- **영향**: 두 번째 용의자 심문 불가, 플레이어가 영구히 착석 상태(H2-5). 데모 흐름이 "용의자 1명 심문 후 종료" 로 제한된다.
- **수정 제안** (Jeong): `Inter_Manager.EndInterrogation()` 추가 — `interrogationUI.HideUI()`, 카메라 높이/피치 복원, `player` 를 `approachPoint` 로 이동, 플래그 리셋, 트리거 재활성화, 현재 SuspectEntrance 에 `ResetToStart()`(isArrived/isMoving=false, 원위치, `isSitting=false`). Inter_Trigger 필드명은 `interactHintText` 로 바꾸고 null 가드 추가.
- **담당**: Jeong

### 🟠 M3. ItemSlot 선택 상태와 ChatManager 첨부 상태가 어긋나고, `PostUseItem` 은 아무도 호출하지 않는다

- **파일:줄**: `Assets/Jiho/Scripts/ItemSlot.cs:31, 78-110`, `Assets/Jeong/Scripts/ChatManager.cs:148-149`, `Assets/Jiho/Scripts/ItemInventoryManager.cs:123-126`
- **확신도**: 확인
- **재현**: 슬롯 A 클릭(`isSelected=true`, static `currentSelectedSlot=A`, ChatManager 첨부) → 전송 → ChatManager 는 `ClearSelectedItem()` 으로 첨부 해제하지만 **ItemSlot 은 모름** → 슬롯 B 클릭 → `currentSelectedSlot != null && != this` → "아이템 중복 선택은 불가능합니다" 토스트. A 를 다시 눌러야 풀린다. 또한 전송 후에도 `PostUseItem` 이 호출되지 않아 `is_used_in_int` 가 영원히 0 → 같은 증거를 무한 재사용.
- **수정 제안** (Jiho): ChatManager 에 `public event Action OnItemCleared` 를 요청(Jeong)해 ItemSlot 이 구독하거나, ItemInventoryManager 가 전송 완료 콜백에서 `currentSelectedSlot` 리셋 + `PostUseItem(itemId)` + `slot.Setup(... used:true ...)` 를 수행. `currentSelectedSlot` 은 static 대신 ItemInventoryManager 인스턴스 필드로.
- **담당**: Jiho (주) · Jeong (이벤트 1개)

### 🟠 M4. `MouseInteractor1.cs` 의 클래스명이 파일명과 달라 컴포넌트로 붙지 않는다

- **파일:줄**: `Assets/Sleepyeon/SourceCode/MouseInteractor1.cs:3` (`public class MouseInteractor`)
- **확신도**: 확인 (Unity 규칙: MonoBehaviour 는 파일명과 클래스명이 같아야 인스턴스화됨). 컴파일은 통과하므로 배치모드 로그에는 나타나지 않는다.
- **재현**: `SuspectSelect_Scene`, `Sleep_yeon_Scene` 이 이 스크립트 guid 를 참조한다. 에디터에서 해당 오브젝트를 보면 "The associated script can not be loaded" 경고, 런타임에 `Start` 가 실행되지 않아 커서 텍스처가 적용되지 않는다.
- **수정 제안** (Sleepyeon): 파일명을 `MouseInteractor.cs` 로 변경(guid 유지되도록 에디터에서 rename) 또는 클래스명을 `MouseInteractor1` 로. CanvasMouseController 와 기능이 겹치므로 통합도 검토.
- **담당**: Sleepyeon

### 🟠 M5. `ProjectSettings/EditorBuildSettings.asset` 이 존재하지 않는 씬을 가리킨다

- **파일:줄**: `ProjectSettings/EditorBuildSettings.asset:7-10` — `Assets/Scenes/SampleScene.unity` (guid `99c9720ab356a0642a771bea13969a05`), `enabled: 0`
- **확신도**: 확인 (`Assets/Scenes` 폴더 없음, 저장소에 해당 guid 없음)
- **영향**: 빌드 씬 목록이 사실상 비어 있다. Build 를 누르면 현재 열린 씬만 빌드되거나(에디터) 파이프라인 빌드는 "No scenes" 로 실패. `SceneManager.LoadScene` 으로 다른 씬을 여는 코드가 아직 없어 당장은 티가 안 난다.
- **수정 제안** (통합): 빈 항목을 지우고 `Assets/Main/Main_Scene.unity` 를 index 0 으로 등록. 팀원 개인 씬은 등록하지 않는다.
- **담당**: 통합(브레인) 세션

### 🟠 M6. 아이템 DTO 중복 — 최상위 `ItemData/ItemResponse` (Sleepyeon) vs 중첩 `ItemSlot.ItemData/ItemInventoryManager.ItemResponse` (Jiho)

- **파일:줄**: `Assets/Sleepyeon/SourceCode/RoomInventoryManager.cs:10-48`, `Assets/Jiho/Scripts/ItemSlot.cs:7-14`, `Assets/Jiho/Scripts/ItemInventoryManager.cs:14-20`
- **확신도**: 확인
- **현황**: 서버 `/api/inventory` 는 `item_id, room_id, item_name, desc_after, is_takeable, is_used_in_int` 6개를 준다. Sleepyeon DTO 는 `is_takeable` 이 없고 서버가 주지 않는 `item_icon` 을 가지며(항상 null), `items => inventory` 별칭과 `ParseItemsFromJson` 은 **빈 목록을 실패로 취급**(null 반환, 로그 없음). Jiho DTO 는 `room_id, desc_after` 가 없다. 중첩 클래스라 컴파일 충돌은 없지만 `ItemData` 라는 이름이 파일에 따라 다른 타입을 가리켜 코드 리딩·디버깅 시 혼동된다.
- **수정 제안**: 통합 세션이 `Assets/Main/Scripts/Dto/InventoryDto.cs` 에 `InventoryItemDto`(6필드) / `InventoryResponseDto`(`success, total_items, inventory`) 를 만들고, 두 담당자가 자기 파일에서 중첩/최상위 정의를 지우고 이를 쓴다. 필드명은 서버 JSON 과 동일한 snake_case 유지. 같은 방식으로 `StaticSuspectData/InterrogateCount*` 도 `Dto/` 로 옮기면 좋다.
- **담당**: 통합(파일 생성) · Jiho · Sleepyeon (교체)

### 🟠 M7. 서버 주소 `http://15.165.65.99:3000` 하드코딩 4곳

- **파일:줄**: `Assets/Jeong/Scripts/ChatManager.cs:207`, `Assets/Jiho/Scripts/ItemInventoryManager.cs:12`, `Assets/Jiho/Scripts/SuspectManager.cs:43`, `Assets/Sleepyeon/SourceCode/RoomInventoryManager.cs:52`
- **확신도**: 확인
- **영향**: 로컬 서버(`localhost:3000`)로 테스트하려면 4개 파일을 고쳐야 하고, 실수로 커밋되면 팀 전체가 영향받는다. HTTP 평문·무인증이라 Android 등 빌드 대상에 따라 `Allow HTTP` 설정도 필요.
- **통합 방안**: `Assets/Main/Scripts/ServerConfig.cs` (통합 세션 작성):

  ```csharp
  public static class ServerConfig
  {
      public const string DefaultBaseUrl = "http://15.165.65.99:3000";
      public static string BaseUrl =
          PlayerPrefs.GetString("ServerBaseUrl", DefaultBaseUrl); // 에디터 메뉴/디버그 UI 로 변경
      public static string Url(string path) => BaseUrl.TrimEnd('/') + "/" + path.TrimStart('/');
  }
  ```

  각 담당자는 자기 필드 한 줄을 `ServerConfig.Url("api/chat")` 등으로 바꾼다. 더 유연하게 하려면 `Resources/ServerConfig.asset`(ScriptableObject) 로 두고 빌드별 값을 바꾼다.
- **담당**: 통합(파일 생성) · Jeong · Jiho · Sleepyeon (각 1줄)

### 🟠 M8. `/api/chat` 입력 검증 부재와 에러 응답 형식

- **파일:줄**: `Server/index.js:155-161` (기본값·정규화), `:173-175`, `:431-435` (에러 핸들러)
- **확신도**: 확인
- **문제**:
  - `suspect_id` 가 목록에 없으면 **조용히 beautiful 로 폴백** → 클라이언트 버그가 서버 로그에서만 보인다. 400 을 돌려주는 편이 안전.
  - `message` 길이 제한 없음 → 긴 입력이 그대로 Gemini 프롬프트에 들어가 비용·프롬프트 인젝션 여지. `typeof message === 'string' && message.length <= 500` 검사 권장.
  - `item_id` 가 문자열이 아니면 `item_id.toLowerCase()` 에서 TypeError → 500. (Unity 는 항상 문자열을 보내므로 현재는 발생하지 않음)
  - `is_item=true` 인데 `item_id=""` 이면 `else if (message)` 로 빠져 일반 질문으로 채점된다. ChatManager 는 이 조합을 보내지 않지만 명시적 400 이 낫다.
  - 에러 핸들러가 모든 에러를 **500** 으로 통일 — `express.json()` 의 JSON 파싱 실패(400 이어야 함)도 500. `res.status(err.status || 500)` 권장.
  - `/api/interrogation-log/:suspectId` 는 별칭(`hanminyeo`) 을 정규화하지 않아 404.
- **Unity `ServerResponse` 와의 호환**: 성공 응답의 필드·타입(`tension:int, bpm:int, isRetried:bool`, `response:string`)은 `ChatManager.ServerResponse` 와 일치하고 `success` 등 여분 필드는 JsonUtility 가 무시하므로 **호환된다.** 에러 응답 `{success:false, message, error}` 는 non-2xx 라 `request.result != Success` 분기로 빠져 파싱하지 않으므로 문제 없다. 단, 서버가 2xx 로 `response:null` 을 보내면 `UpdateBubbleText(null)` 로 빈 말풍선이 남는다 (현재 코드는 `parsedResponse.reply || ""` 로 방어됨).
- **담당**: Server

### 🟡 L1. 스크립트 파일 인코딩 깨짐 (CP949 저장)

- `Assets/Yeonju/AudioManager.cs`, `ConsoleToUI.cs`, `PhoneSequence.cs`, `ShowTextOnInput.cs`, `TypewriterEffect.cs`, `Assets/Jiho/Scripts/InputFieldEnterSubmit.cs` — 주석·`[Header]`·`Debug.Log` 한글이 모두 mojibake. 컴파일은 되지만 인스펙터 헤더와 런타임 로그가 깨진다. UTF-8(BOM) 로 재저장 필요. 담당: Yeonju, Jiho.

### 🟡 L2. 미사용·죽은 코드

- `SuspectEntrance.interrogationUI` (`SuspectEntrance.cs:23`) — 씬에서 5곳 이상 연결돼 있으나 코드에서 한 번도 읽지 않음. Jeong.
- `Inter_Manager.OnSelectSuspect` (`Inter_Manager.cs:169`) — 호출부 없음(SuspectManager 가 직접 캔버스를 끔). Jeong.
- `ItemResponse.items`, `ItemData.item_icon` (`RoomInventoryManager.cs:17, 27`), `RoomInventoryManager.AcquireItem` — 호출부 없음. Sleepyeon.
- `AudioSystem.cs` — `AudioManager` 와 거의 같은 싱글톤 중복, 씬 사용 0. Yeonju.
- `Server/package.json` 의 `openai` 의존성 미사용. Server.
- Main_Scene 의 ChatManager 인스턴스에 `suspectTalkTriggers.Array.size` 오버라이드가 남아 있음(현재 클래스에 없는 필드) — 구버전 흔적, 무해. 통합.

### 🟡 L3. 널 참조·예외 가능성 (현재 Main_Scene 연결 기준으로는 발생하지 않지만 가드가 없는 곳)

| 위치 | 조건 | 결과 |
|---|---|---|
| `SuspectEntrance.cs:58, 84, 100` | `GetComponent<Animator>()` 가 null 인 오브젝트(예: Suspect.prefab 루트) 에서 `TriggerWalkToChair` | NRE, 코루틴 중단 → `SetSuspectArrived` 미호출 → 심문 UI 안 뜸 |
| `Inter_Manager.cs:88-147` | `player/approachPoint/seatPoint` 미연결 | NRE (playerController 만 가드) |
| `ChatManager.cs:100, 206` | `inputField` null / `aiMessagePrefab` null | NRE / `Instantiate(null)` ArgumentException → **`isProcessing` 이 true 로 고정돼 채팅 영구 차단** |
| `ChatManager.cs:214` | `UnityWebRequest` 를 `using` 없이 사용 | 핸들 누수 (기능 영향 없음) |
| `AudioManager.cs:85-118` | Main_Scene 에서 `ambienceSource` NULL 인 상태로 `PlayAmbience` 호출 | NRE (현재 호출부 없음) |
| `PlayerFootsteps.cs:31` | CharacterController 없는 오브젝트 | NRE |
| `Stopwatch.cs:41-73` | `timerText` 자동 탐색 실패 | 매 프레임 NRE |
| `HelperDialogueTrigger.cs:60, 109` | 대사 중 오브젝트 비활성화/파괴 | `Time.timeScale` 이 0 으로 고정 |
| `RoomInventoryManager.cs:306, 412` | `"fire extinguisher"` (공백) vs 아이콘 파일 `fire_extinguisher` | 해당 아이템의 방 매핑·요약문이 default 로 빠짐 (추측: DB id 가 언더스코어일 경우) |
| `PlayerController.cs:29` | `Player (Office)` 를 활성화하면 MainCamera 태그 카메라 2개 | 두 컨트롤러가 같은 `Camera.main` 을 회전 |
| `Server/index.js:117, 291` | `interrogationLogs` 무한 증가 | 장시간 가동 시 메모리 증가 (경미) |

### 🟡 L4. 기타 관찰

- `SuspectManager` 가 GameManager 아래 상시 활성이라 용의자 목록·`chat_count` 를 **씬 로드 시 1회만** 조회한다. 심문 후 다시 선택 화면을 열어도 횟수가 갱신되지 않는다. Jiho.
- `ChatManager` 는 `caseResolved` 를 무시한다 — tension 100 도달 시 종료 연출 없음. Jeong (스펙 미정이면 브레인 세션 확인).
- `Inter_UI.HideUI` 가 `bpmRoutine` 을 멈추지 않는다 — 패널이 꺼진 뒤에도 무한 루프 코루틴 유지 (경미). Jeong.
- `OpeningSequence` 는 `Office Room` 프리팹 인스턴스가 비활성이라 Main_Scene 에서 실행되지 않으며, `playerObject → Player (Office)` 로 연결돼 있다. Office 플레이어를 살릴 계획이라면 H2/L3 카메라 항목을 먼저 정리해야 한다. Yeonju/통합.

---

## (c) 폴더별 전달용 요약

### Jeong (`Assets/Jeong`)
1. **H1** ChatManager: `FindObjectOfType<SuspectEntrance>()` 캐시 제거, `SetCurrentSuspect` 에서 애니메이터를 선택된 용의자로 재바인딩.
2. **H2** PlayerController/Inter_Manager: `isUIActive` 단일 소유자 구조(참조 카운트 `UIFocus`) 도입, Inter_Manager 의 매 프레임 무조건 대입 제거.
3. **M1** ChatManager:308 `StopCoroutine("ResetTalkingState")` → Coroutine 핸들.
4. **M2** 심문 종료(`EndInterrogation`)·트리거 재활성화·SuspectEntrance 리셋 추가, `Inter_Trigger.interrogationUI` 를 안내 텍스트 이름으로 변경 + null 가드.
5. **L2/L3/L4** `SuspectEntrance.interrogationUI` 미사용, `OnSelectSuspect` 미호출, `isProcessing` 고정 위험, `caseResolved` 미처리, dancer07.obj 임포트 경고.

### Jiho (`Assets/Jiho`)
1. **H5** SuspectManager: 인덱스 매칭 → `suspect_id` 로 SuspectEntrance 매칭.
2. **M3** ItemSlot/ItemInventoryManager: 전송 후 슬롯 선택 상태 리셋, `PostUseItem` 실제 호출, static `currentSelectedSlot` 제거.
3. **M6/M7** DTO 를 공용 `Dto/` 로, 서버 주소를 `ServerConfig` 로.
4. **H4** 심문 버튼에서 `reset-tension` 호출 여부를 브레인 세션과 결정.
5. **L1/L4** InputFieldEnterSubmit.cs 인코딩, 용의자 목록 재조회 시점.

### Sleepyeon (`Assets/Sleepyeon`)
1. **H2** RoomInventoryManager: Update 의 매 프레임 커서 해제와 Start 의 `inventoryPanel.SetActive(true)` 제거, 열기/닫기 시 `UIFocus.Acquire/Release`. NotebookManager: 열기/닫기에 같은 처리, `OnGUI` 의 ESC 전역 소비 재검토. CanvasMouseController: `isUIActive` 대입 제거(커서 텍스처만).
2. **M4** `MouseInteractor1.cs` 파일명/클래스명 불일치 → 컴포넌트가 로드되지 않음.
3. **M6/M7** DTO 공용화(`item_icon` 삭제, 빈 목록 처리), 서버 주소 `ServerConfig`.
4. **L3** `"fire extinguisher"` 공백 표기 확인, HelperDialogueTrigger 의 `timeScale=0` 복구 안전장치, Stopwatch null 가드.

### Yeonju (`Assets/Yeonju`)
1. **L1** 5개 파일 UTF-8 재저장 (인스펙터 헤더·로그 깨짐).
2. **L2** `AudioSystem.cs` 와 `AudioManager.cs` 중복 정리, Main_Scene 의 `ambienceSource` 미연결.
3. **L4** `Office Room` 프리팹·`Player (Office)` 가 비활성 상태 — 활성화 계획이 있으면 H2/카메라 태그 문제를 먼저 해결.

### Server (`Server/index.js`)
1. **H3** `keyItems` 를 DB `item_id` 와 정확히 일치시키고 `includes` → `===`. 배포 전 DB 조회로 검증.
2. **H4** tension 커밋을 Gemini 성공 후로 이동, DB 영속화 또는 조회 API 추가, 세션 분리 검토.
3. **M8** `suspect_id` 미등록 시 400, `message` 길이/타입 검증, `err.status` 반영, 별칭 정규화를 로그 API 에도 적용.
4. **H5** `/api/suspects` 에 `ORDER BY`.
5. **L2/L3** `openai` 의존성 제거, `interrogationLogs` 상한.

### 통합(브레인) 세션
1. **M5** EditorBuildSettings 에 Main_Scene 등록.
2. **M6/M7** `Assets/Main/Scripts/Dto/`, `ServerConfig.cs` 생성 후 각 담당자에게 교체 요청.
3. **H2** Main_Scene 의 CanvasMouseController 2개 `playerController` 재연결(또는 필드 제거).
4. CLAUDE.md 6-2 의 Main_Scene 스크립트 목록에 SuspectManager, ItemInventoryManager, ItemSlot(3), Inter_Trigger, (비활성) OpeningSequence/PhoneTrigger/ShowTextOnInput 추가, SuspectEntrance 개수 재확인.
5. CrimeScene 에디터를 MCP 에 연결한 뒤 Play Mode 로 H1·H2·H5 재현 확인 (이번 검증은 정적 분석 + 배치 컴파일만 수행).

---

## (d) 수정 적용 내역 (2026-09-09, 워크트리 `happy-morse-6ee506`, 미커밋)

CLAUDE.md 1절 규칙에 따라 **`Assets/Jeong/Scripts` 만 수정**했다. 다른 폴더·씬·서버는 손대지 않았고, 필요한 후속 조치는 아래 "타 폴더 후속 조치" 에 적었다. 컴파일 결과는 (e) 참조.

### 변경 파일

| 파일 | 상태 | 해결한 항목 |
|---|---|---|
| `Assets/Jeong/Scripts/UIFocus.cs` (+ `.meta`) | **신규** | H2 |
| `Assets/Jeong/Scripts/PlayerController.cs` | 수정 | H2, L3(Camera.main 2개, cc null) |
| `Assets/Jeong/Scripts/Inter_Manager.cs` | 수정 | H2, M2, L3(player/approachPoint/seatPoint null) |
| `Assets/Jeong/Scripts/Inter_Trigger.cs` | 수정 | M2 (재진입, 필드명, null 가드) |
| `Assets/Jeong/Scripts/Inter_UI.cs` | 수정 | L4 (HideUI 가 bpmRoutine 정지), 커서 직접 조작 제거 |
| `Assets/Jeong/Scripts/SuspectEntrance.cs` | 수정 | H1 (ChatManager 에 자기 등록), M2 (ResetToStart), L3 (Animator null) |
| `Assets/Jeong/Scripts/ChatManager.cs` | 수정 | H1, M1, M7(부분), L3 (isProcessing 고정, using), L4 (caseResolved 이벤트), M3 (OnItemCleared 이벤트) |

### 항목별 내용

**H1 — 감정 애니메이션 대상 고정 (ChatManager, SuspectEntrance)**
- `FindObjectOfType<SuspectEntrance>()` 폴백을 제거했다. 인스펙터의 `suspectEntrance` 가 비어 있으면 아무 용의자도 잡지 않는다.
- `ChatManager.BindSuspect(SuspectEntrance)` / `UnbindSuspect()` 추가. `SuspectEntrance.TriggerWalkToChair()` 가 자기 자신을 `BindSuspect` 로 등록하고, `Inter_Manager.SetSuspectArrived(SuspectEntrance)` 에서도 한 번 더 등록한다. 따라서 **SuspectManager 가 어떤 SuspectEntrance 를 걷게 했든 그 모델의 Animator** 가 감정을 받는다. SuspectManager 코드 변경 없음.
- 애니메이터가 없으면 경고를 1회만 남긴다.

**H2 — isUIActive/커서 실행 순서 충돌 (UIFocus, PlayerController, Inter_Manager, Inter_UI)**
- `UIFocus` 정적 참조 카운트 헬퍼를 추가했다: `Acquire(owner)` / `Release(owner)` / `Set(owner, bool)` / `IsAnyOpen` / `OnChanged`. Domain Reload 를 꺼도 플레이 시작 시 초기화된다.
- `PlayerController`: `IsControlBlocked => isUIActive || UIFocus.IsAnyOpen`. **커서는 차단 상태가 바뀐 프레임에만** 잠그거나 푼다 (매 프레임 잠금 제거). 차단이 아닌데 커서가 풀려 있으면 화면 클릭 시 다시 잠근다. 커서가 잠겨 있지 않으면 시점 회전을 하지 않는다 (UI 클릭 중 시점 튐 방지). 카메라는 자식 카메라를 우선 사용해 MainCamera 태그 2개 문제를 피한다. `GetCameraHeight()` 추가. `isUIActive` 공개 필드와 `SetCursorLock` 은 그대로 두어 CanvasMouseController 와 호환된다.
- `Inter_Manager.UpdatePlayerControlState` 는 `playerController.isUIActive` 를 더 이상 덮어쓰지 않고 `UIFocus.Set(this, …)` 로 자기 몫만 반영한다. `OnDisable` 에서 Release.
- `Inter_UI.SetupInterrogationUI/HideUI` 의 `Cursor.lockState` 직접 조작을 제거했다 (PlayerController 가 UIFocus 변화를 보고 처리).
- **효과**: 수첩·방 인벤토리가 `UIFocus.Acquire/Release` 만 호출하면 PlayerController 와 싸우지 않는다. 아직 호출하지 않는 현재 상태에서도 PlayerController 가 매 프레임 재잠금을 하지 않으므로 RoomInventoryManager 의 해제가 유지되고, 커서가 풀린 동안은 시점이 돌지 않는다.

**M1 — StopCoroutine 문자열 (ChatManager)**
- `Coroutine resetTalkingRoutine` 핸들로 교체. 용의자 교체·언바인드 시 `StopTalking()` 으로 정리.

**M2 — 심문 종료 경로 없음 (Inter_Manager, Inter_Trigger, SuspectEntrance)**
- `Inter_Manager.EndInterrogation()` 추가 (public, UI 버튼 OnClick 연결 가능). 기본으로 `endInterrogationKey = Escape` 를 심문 중(용의자 선택 화면 포함)에 누르면 실행되며, 채팅 입력창에 포커스가 있을 때와 착석/기립 연출 중에는 무시한다.
- 종료 순서: 용의자 선택 UI 끔 → `Inter_UI.HideUI()` → `ChatManager.UnbindSuspect()` → 현재 용의자 `ResetToStart()` (코루틴 정지, isArrived/isMoving 리셋, Animator bool 초기화, 시작 위치로 복귀) → 플레이어 기립 연출 (approachPoint 로 이동, 카메라 높이·피치를 심문 전 값으로 복원) → 플래그 리셋·`UIFocus.Release` → 트리거 재활성화.
- `Inter_Trigger`: 필드 `interrogationUI` 를 `interactHintText` 로 개명하되 `[FormerlySerializedAs("interrogationUI")]` 로 **기존 씬·프리팹 연결을 유지**한다. `OnEnable` 에서 상태 초기화, `OnTriggerStay` 로 재활성화 시 플레이어가 이미 안에 있는 경우를 보강, `interrogationManager` 자동 탐색, null 가드, 다른 UI 가 열려 있으면(`UIFocus.IsAnyOpen`) E 키 무시.
- `SuspectEntrance.ResetToStart()`, `IsArrived`, `IsMoving`, `SuspectAnimator` 추가. `Awake` 에서 시작 위치를 저장한다.

**M3 (Jeong 몫) — 아이템 슬롯 상태 동기화용 이벤트 (ChatManager)**
- `public event Action OnItemCleared` 와 `SelectedItemId` 프로퍼티 추가. 전송 완료·토글 해제·심문 종료 시 발생한다. ItemSlot/ItemInventoryManager 가 구독해 `currentSelectedSlot` 을 리셋하면 된다 (Jiho 후속).

**M7 (Jeong 몫) — 서버 주소 (ChatManager)**
- 하드코딩 상수를 `[SerializeField] string serverBaseUrl = "http://15.165.65.99:3000"` 로 옮기고 `ChatEndpoint` 로 조합한다. 인스펙터에서 로컬 서버로 바꿀 수 있다. 공용 `ServerConfig` 가 생기면 이 필드를 그것으로 교체한다 (⚠ 확인 필요 주석 남김).

**L3/L4 — 널 참조·예외 (ChatManager, PlayerController, Inter_Manager, Inter_UI, SuspectEntrance)**
- ChatManager: `SendRequestWithHumanDelay` 를 `try/finally` 로 감싸 어떤 경로로 끝나도 `isProcessing` 이 풀린다. `UnityWebRequest` 를 `using` 으로 해제. `OnClickSend`/`CreateMessage` 가 UI 미연결 시 에러 로그 후 중단. 응답 `response` 가 비면 `"..."` 표시. 전송 후 입력창 포커스 유지.
- ChatManager: `caseResolved == true` 면 `OnCaseResolved(suspect_id)` 이벤트를 발생시키고 경고 로그를 남긴다. **종료 연출은 스펙 미정이라 구독하지 않았다** (브레인 세션 결정 필요).
- Inter_UI: `HideUI` 가 `bpmRoutine` 도 정지. 비활성 상태에서 `UpdateBPM` 이 코루틴을 시작하지 않는다.
- Inter_Manager: `StartInterrogation` 이 `player/approachPoint/seatPoint/playerController` 미연결 시 에러 로그 후 중단.
- SuspectEntrance: Animator 가 없으면 `TriggerWalkToChair` 가 에러 로그 후 중단 (코루틴 중간 NRE 로 `SetSuspectArrived` 가 안 오던 문제 방지).

### 공개 API 변경 요약 (타 폴더 호출부 호환)

| 클래스 | 유지 | 추가 | 제거·변경 |
|---|---|---|---|
| PlayerController | `isUIActive`, `SetCursorLock`, `SetVerticalRotation`, `SetCameraHeight`, `GetVerticalRotation` | `IsControlBlocked`, `GetCameraHeight()` | 없음 |
| Inter_Manager | `StartInterrogation()`, `SetSuspectArrived(bool)`, `OnSelectSuspect()`, `UpdatePlayerControlState()` | `EndInterrogation()`, `SetSuspectArrived(SuspectEntrance)`, `IsInterrogating`, `CurrentSuspect`, `chatManager`, `endInterrogationKey` | 없음 |
| SuspectEntrance | `TriggerWalkToChair()`, `SetUpperBodyLayerWeight()` | `ResetToStart()`, `IsArrived`, `IsMoving`, `SuspectAnimator` | 없음 |
| ChatManager | `SetCurrentSuspect`, `SelectItemForAttack`, `ClearSelectedItem`, `OnClickSelectItemByName`, `OnClickSend`, `currentSuspectId` | `BindSuspect`, `UnbindSuspect`, `OnItemCleared`, `OnCaseResolved`, `SelectedItemId`, `serverBaseUrl`, `ChatEndpoint` | 없음 |
| Inter_Trigger | `interrogationManager` | `interactHintText`(구 `interrogationUI`, 직렬화 호환), `interactKey` | 필드명 변경 (FormerlySerializedAs) |
| Inter_UI | 전부 유지 | 없음 | 커서 직접 조작 제거 |
| UIFocus | - | 신규 정적 클래스 | - |

### 타 폴더 후속 조치 (코드 미수정, 전달용)

- **Jiho / SuspectManager**: 변경 불필요 (BindSuspect 는 SuspectEntrance 가 스스로 호출). H5 인덱스 매칭은 여전히 남아 있다.
- **Jiho / ItemSlot·ItemInventoryManager**: `chatManager.OnItemCleared += …` 구독으로 `currentSelectedSlot`/`isSelected` 리셋, `PostUseItem` 호출 (M3).
- **Sleepyeon / RoomInventoryManager·NotebookManager**: 열 때 `UIFocus.Acquire(this)`, 닫을 때 `UIFocus.Release(this)`. `Update` 의 매 프레임 `Cursor.lockState = None` 은 제거해도 된다 (PlayerController 가 UIFocus 변화 시 한 번 풀어 준다). **CanvasMouseController**: `playerController.isUIActive` 대입 대신 `UIFocus.Acquire/Release(this)` 로 바꾸면 `playerController` 필드와 씬 연결이 필요 없어진다.
- **통합 / Main_Scene**: (1) `Inter_Manager` 인스펙터에 `chatManager` 연결(비워두면 자동 탐색). (2) 심문 UI 에 "나가기" 버튼을 두려면 OnClick → `Inter_Manager.EndInterrogation`. (3) CanvasMouseController 2개의 `playerController` 가 `Player (Office)` 를 가리키는 문제는 위 Sleepyeon 조치 후 자연 해소. (4) `Inter_Trigger.interrogationUI` 값은 FormerlySerializedAs 로 자동 이관되지만 씬을 한 번 저장하면 새 이름으로 직렬화된다.
- **Server**: 변경 없음. H3/H4/M8/H5 는 그대로 남아 있다.

### 검증 범위 한계

- 정적 분석 + 배치모드 컴파일. CrimeScene 에디터가 MCP 에 연결되지 않아 Play Mode 로 착석→심문→ESC 종료→재진입 흐름은 실행하지 못했다. 통합 세션에서 확인할 시나리오: E → 착석 → 용의자 선택 → 걸어옴 → 채팅 2회(감정 애니메이션 대상 확인) → ESC → 기립·용의자 원위치·트리거 안내 재표시 → E 로 재진입.

## (e) 수정 후 컴파일 결과 (2026-09-09)

같은 배치모드 명령을 워크트리에서 두 번 실행했다 (`Logs/s3_fix_compile.log`, 최종본 `Logs/s3_fix_compile2.log`).

| 항목 | 결과 |
|---|---|
| 프로세스 종료 코드 | 0 (`Exiting batchmode successfully now!`) |
| `error CS` | **0건** |
| `warning CS` (Assets 스크립트) | **0건** |
| Assembly-CSharp | `Csc … Assembly-CSharp.dll` 재빌드, `Tundra build success` |

Play Mode 검증은 수행하지 못했다 ((d) "검증 범위 한계" 참조).
