# 통합 보고: 게임 흐름 관리자 씬 연결 · 로그인 씬 로더 · 빌드 씬 목록 (UNITY-206 · UNITY-208)

- 작성: `[통합]` 세션, 2026-09-17. 메인 작업 트리, 에디터 연결(MCP for Unity, `CrimeScene@8d79f934fce3cecd`)
- 입력: `Docs/Integration/Integration_2026-09-17_GameFlowManager.md`(0장 개정 포함), S2 보고 3장, S3 보고 7장
- 브랜치: `feat/unity-206-game-flow-integration` (`origin/main` `4aa5b76` 에서 분기 — 0장 개정대로. 검증된 코드 `2ae9a7f` 는 PR #169 로 이미 `main` 안에 있다)
- 작업 상태: `UNITY-206` `VERIFIED` → `INTEGRATION_READY`. **머지는 사용자가 한다**(`Assets/Main/`·`Assets/Jiho/`·`ProjectSettings/` 포함). 머지 뒤 `INTEGRATED` 전이와 정리는 이 세션이 이어서 한다
- **브레인 판단이 필요한 것이 하나 있다 — 2장.** 지시서 2-2 의 "`InterUI`·`SuspectUI` 를 심문 구역 `roots` 에 넣는다"를 **따르지 않았다.** 넣으면 심문 구역에 다시 들어갈 때 용의자 선택 UI 가 저절로 열리고 플레이어가 막힌다(Play Mode 에서 재현)

## 1. 한 일

| 항목 | 결과 |
|---|---|
| 1장 4번 — `git diff 2ae9a7f HEAD -- <.cs 3개>` | **비어 있다**(출력 0줄). `.cs` 는 고치지 않았다 |
| `.meta` 3개 | 메인 트리 에디터가 pull 직후 만들어 둔 미추적 파일을 그대로 커밋(0장). guid: `GameFlowManager` `8ce870cd013e749459ffdf0876a2c800`, `ZoneTriggerVolume` `2ded2f2973a70c6469f85037c335e6c4`, `LoginSceneLoader` `766ccaf179f15c440875a48d39787858`. 에디터의 AssetDatabase guid 와 일치, 세 스크립트 모두 클래스 로드 확인 |
| 컴파일 | `error CS` 0. 편집 모드 콘솔 베이스라인: 에러 0, 경고 1(`MCP-FOR-UNITY [WebSocket] Unexpected receive error` — 도구 쪽, 프로젝트와 무관) |
| `Main_Scene` | `GameManager` 에 `GameFlowManager` 1개(씬 전체 1개 — F8). `zones` 2항목(구역당 하나 — F6), `startZone = Interrogation`. 씬 diff 35줄: 컴포넌트 1개 + `roots` 가 가리키는 프리팹 인스턴스의 stripped GameObject 2개. 직렬화 잡음 없음 |
| 빌드 씬 목록 (UNITY-208) | `Assets/Jiho/Login.unity`(0), `Assets/Main/Main_Scene.unity`(1). 없는 `Assets/Scenes/SampleScene.unity` 항목 제거. `EditorBuildSettings.scenes` API 로 설정 |
| `Login.unity` | 루트 오브젝트 `AuthManager`(프리팹 인스턴스, **어느 패널의 자식도 아님** — F4 회피)에 `LoginSceneLoader` 추가. `loginButton` = `AuthManager.loginButton` 이 가리키는 것과 같은 `Login Panel/loginButton`, `nextSceneName = Main_Scene`, `delayAfterSuccess = 1`, `timeout = 15`. 프리팹 자체는 바꾸지 않았다(씬의 added component 덮어쓰기) |
| 에디터 상태 | 작업 뒤 `Main_Scene` 을 다시 열어 둠(dirty 아님) |

### 1-1. `zones` 에 넣은 것

| 구역 | `player` | `roots` |
|---|---|---|
| `Interrogation` | `Player (Interrogation)` | `InterragationRoom` |
| `Opening` | `Player (Office)` | `Office Room` |

### 1-2. 넣지 않은 루트 오브젝트와 이유

| 오브젝트 | 이유 |
|---|---|
| `Directional Light`(루트, intensity 0.1) | 공용 조명. 참고: `Office Room` 안에 자체 `Directional Light`(1.5)가 있어 Opening 에서는 방향광이 2개 켜진다(0.1 이라 눈에 띄는 차이는 작다) — 사용자 확인 항목 |
| `EventSystem`, `GameManager`, `@AudioSystem` | 공용 |
| `Noteebook_Canvas`(수첩 + `RoomInventoryManager`) | 명세 4-4 — 구역 루트 밖이어야 전환해도 남는다. `ItemInventoryManager` 는 `GameManager` 의 자식이라 역시 구역 밖이다 |
| **`InterUI`, `SuspectUI`** | **지시서와 다르게 뺐다 — 2장** |

F1 회피 확인: `Player (Office)`·`Office Room` 은 씬에 **비활성으로 저장**돼 있다(그대로 둠). `Player (Interrogation)`·`InterragationRoom` 은 활성.

## 2. 지시서와 다르게 한 점 — `InterUI`·`SuspectUI` 를 `roots` 에서 뺐다 (브레인 판정 요청)

**먼저 지시서대로**(`Interrogation.roots = InterragationRoom, InterUI, SuspectUI`) 연결해 Play 했다.

- 시작 직후와 기존 심문 동선은 정상(3장 1번은 이 구성에서 통과)
- `검증: Opening 으로` → `검증: Interrogation 으로`(두 번째 진입): **`SuspectUI` 가 열린 채 켜지고 `Player (Interrogation).isUIActive = True`, `IsBlocked = True`, 커서 `None`.** 착석도 안 했는데 용의자 선택 창이 떠 있고 플레이어가 움직이지 못한다

원인(코드 읽기 + 런타임 일치):

1. `Inter_Manager.Start`(:67-68)가 게임 시작 때 `SuspectUI` 와 `InterPanel` 을 `SetActive(false)` 한다. 즉 **`SuspectUI` 루트의 정상 상태는 "꺼짐"**이고 `Inter_Manager.OpenSuspectSelectUI` 만 켠다. 관리자의 `Enter` 는 `roots` 를 무조건 `SetActive(true)` 하므로 닫혀 있어야 할 창을 연다
2. 두 캔버스의 `CanvasMouseController.OnEnable` 이 `playerController.isUIActive = true` 를 쓴다. 씬 로드 때는 뒤이어 `PlayerController.Start` 가 false 로 되돌리지만, **두 번째 진입에서는 `Start` 가 다시 돌지 않아** true 로 남는다. `InterUI` 하나만 넣어도 같은 일이 난다
3. 시작 시점에도 위험하다: `GameFlowManager.Start`(→ `SuspectUI` 켜기)와 `Inter_Manager.Start`(→ `SuspectUI` 끄기)의 실행 순서가 정해져 있지 않다. 이번 Play 들에서는 관리자가 먼저 돌아 문제없었지만, 순서가 뒤집히면 **`startZone = Interrogation` 인 지금도 Play 직후 선택 창이 열린다.** 팀원 전원에게 영향이 갈 수 있는 쪽이라 저장하지 않았다
4. 발표용 동선(`startZone = Opening` → 문 → Interrogation)의 첫 진입에서도 1번 때문에 선택 창이 열린다

**뺀 구성**(`Interrogation.roots = InterragationRoom`)으로 같은 절차를 다시 돌린 결과가 3장이다 — 왕복 2회 모두 깨끗하다.

뺀 구성의 대가(S3 6장 둘째 줄이 걱정한 경우): 선택 창이나 심문 패널이 **열린 채** 구역이 바뀌면 그 창은 켜진 채 남는다. 지금은 그런 전환 경로가 없다 — 심문 구역에서 나가는 길은 `RequestEnding` 뿐인데 `Ending` 구역이 아직 `zones` 에 없어 무시된다(3장 4번). `Ending` 을 연결하는 라운드에서 닫을 방법을 정해야 한다. 후보: ① `Inter_Manager` 가 `OnZoneChanged` 를 구독해 심문 구역을 떠날 때 `EndInterrogation`/UI 닫기 ② `InterPanel`·`SuspectUI` 를 구역 루트로 쓰지 않고 그대로 둠. 어느 쪽이든 **`roots` 에는 "구역에 있는 동안 항상 켜져 있어야 하는 것"만 넣어야 한다** — 관리자는 켜기만 하고 원래 상태를 모른다.

브레인이 지시서대로 넣기로 판정하면 `zones[0].roots` 에 두 캔버스를 추가하고 다시 저장하면 된다(이 PR 머지 전이면 같은 브랜치에 커밋).

## 3. 검증 (Play Mode, 지시서 3장)

키 입력을 주입할 수 없어 검증 메뉴는 `[ContextMenu]` 가 가리키는 같은 메서드(`DebugGoOpening` 등)를 리플렉션으로 불렀다. 백그라운드 에디터가 멈추지 않게 Play 중 `Application.runInBackground = true` 를 런타임에만 설정했다(저장 안 됨). 아래는 **저장한 구성(2장의 뺀 구성)** 기준이다.

Play 콘솔 베이스라인: **에러 0**, 경고 3(`CanvasMouseController` 의 `LogWarning` — `[UI 수사 모드]` ×2, `[인게임 모드]` ×1)+ `[배치 완료]` 1. 관리자 추가 전후로 같고, 늘어난 것은 로그 `[GameFlowManager] 구역 전환: None -> Interrogation` 한 줄뿐이다.

| # | 항목 | 결과 |
|---|---|---|
| 1 | 저장 상태 Play → 기존 심문 동선 | **통과.** `구역 전환: None -> Interrogation` 1줄, `MainCamera` 1·`AudioListener` 1, 커서 잠김. `StartInterrogation` → 착석 → `SuspectUI` 열림 → 첫 슬롯 `interrogate_Button`(한미녀 `beautiful`) → 용의자 착석 → 심문 패널 → 세션 시작(남은 질문 8) → 질문 1회 → 응답 수신(남은 질문 7). 에러 0 |
| 2 | Opening ↔ Interrogation 왕복 **2회** | **통과.** Opening: 카메라 1·리스너 1, `Camera.main` = `Player (Office)` 의 카메라, 오프닝 연출이 돌고(타자기 `Typewriter`, 연출 끝에 전화벨 `Ringtone_Audio` 재생, 환경음 재생) 연출 종료 뒤 `PlayerController` 가 자기 카메라를 잡음, 커서 잠김. Interrogation 재진입: 카메라 1·리스너 1, `Camera.main` = `Player (Interrogation)`, `isUIActive=False`·`IsBlocked=False`·커서 잠김, `SuspectUI` 꺼짐. 두 번째 왕복도 같다. 세 번째 Interrogation 진입에서 `StartInterrogation` → 착석 → 선택 창까지 정상 |
| 3 | (F1) `startZone = Opening` 임시 Play | **통과.** 카메라 1·리스너 1, `Camera.main` = 오피스 카메라. `Player (Interrogation)` 은 `Start` 가 돌기 전에 꺼졌다(`cameraTransform` null — 관리자 `Start` 가 먼저 돌았다). 연출 종료 뒤 `Player (Office)` 의 `cameraTransform` = 자기 카메라(활성). 상하 시점·헤드 보빙의 **체감**은 사용자 확인 항목. 임시 값은 저장하지 않고 씬을 디스크에서 다시 열어 버렸다(`startZone = Interrogation` 재확인) |
| 4 | 선택 창을 연 채 `검증: Ending 으로 (정답)` | **통과.** 경고 `구역 Ending 이 zones 에 없어 전환 요청을 무시합니다`, `Current = Interrogation` 유지, `LastAccuseCorrect = True`. 선택 창·조작 차단은 **그대로**(무시되는 요청은 `UIFocus.ReleaseAll` 을 부르지 않는다 — 정상). 이어 `EndInterrogation` → 기립 뒤 `IsBlocked=False`, 커서 잠김 — 막힌 채 남지 않는다 |
| 5 | 수첩을 연 채 전환 (관찰) | `NotebookToggle.Open` → `검증: Opening 으로`: 전환 직후 `UIFocus.IsAnyOpen=False`(ReleaseAll), 다음 프레임에 `SyncFocus` 가 다시 잡아 `True`. **수첩 패널은 열린 채 남고** 새 구역 플레이어(`Player (Office)`)가 `IsBlocked=True`, 커서 풀림. 스스로 일관되지만 "수첩을 연 채 구역이 바뀌는 모습"이 맞는지는 기획 판단 → 브레인 |
| 6-① | 옛 `AuthToken` 이 남은 채 `Login` Play | **통과.** 9초간 로드 없음. 버튼 클릭 순간 키 삭제 확인 |
| 6-② | 로그인 실패 → `timeout` | **통과.** 없는 계정(`integration_test_nouser`)으로 클릭 → 15초 뒤 `15초 안에 토큰이 생기지 않아 감시를 멈춥니다`, 로드 없음, 에러 0 |
| 6-③ | 성공 경로 | **통과(토큰 주입).** 실제 계정 로그인은 시도하지 않았다(UNITY-6, 계정 정보는 세션이 다루지 않는다). 클릭 뒤 `PlayerPrefs.SetString("AuthToken","test")` → `로그인 성공. 'Main_Scene' 씬을 로드합니다.` 1회 → `Main_Scene` 단독 로드(sceneCount 1), `구역 전환: None -> Interrogation`, 카메라 1·리스너 1, 커서 잠김. **확인 뒤 테스트 토큰 삭제**(원래 에디터에 `AuthToken` 키가 없었다) |
| 6-④ | 패널 전환 | **통과.** `ShowRegisterPanel`·`ShowFindAccountPanel`·`ShowLoginPanel` 모두에서 로더 오브젝트 `activeInHierarchy = True` |
| 7 | 임시 조작 되돌리기 | Play 가 건드린 `Assets/Jeong/Font/PRETENDARD-BLACK SDF.asset`(TMP 동적 아틀라스)은 `git restore`. `Login.unity` 저장 때 생긴 직렬화 잡음 3줄(`m_AnchoredPosition` 자릿수 `-0.000061035` → `-0.000061035156`)은 **스테이징하지 않았다** — 의도한 hunk 만 `git apply --cached` 로 올렸다(`.unity` 텍스트 편집 없음) |

### 3-1. 관찰 (이번 범위 밖, "다시 하기"(N) 명세 재료)

- **오프닝은 두 번째 진입에서 다시 돌지 않는다.** `OpeningSequence` 는 `Start` 에서만 시작한다. 두 번째 Opening 진입 때 `Opening_Canvas` 의 `AudioSource` 가 타자기 클립을 한 번 재생했다(자막 없이 소리만 — `playOnAwake` 로 추정). 전화벨은 다시 울리지 않는다
- **오프닝 연출 도중에 구역을 떠나면** 코루틴이 멈추고 `OpeningSequence` 가 꺼 둔 `PlayerController`·`PlayerFootsteps` 가 `enabled=false` 로 남는다(코드상 귀결, 재현은 하지 않음). 돌아오면 플레이어가 움직이지 못한다. 연출 중 전환 경로를 만들지 않거나 N 명세에서 재초기화 접점을 정해야 한다
- S3 F2 의 범위 밖 관찰(구역 안쪽 상태는 `Restart` 로 초기화되지 않는다)과 같은 뿌리다

## 4. 2-4 조사 — 오피스룸 출구 (`ZoneTriggerVolume` 은 배치하지 않았다)

| 항목 | 값 |
|---|---|
| 문 오브젝트 | `Office Room/Door_1` (위치 `(-0.02, -0.01, -4.36)`, Y 회전 180°). 자식 2개: `Cube.000`(문틀, 렌더 경계 중심 `(-0.02, 3.00, -4.53)` 크기 `2.86 × 6.02 × 0.55`), `Cube.002`(문짝, 중심 `(0.00, 2.89, -4.33)` 크기 `2.54 × 5.80 × 0.21`). **컴포넌트는 Transform·Mesh 뿐 — 콜라이더·`DoorController`·애니메이터 없음.** (`OfficeDesk_1/Door` 는 책상 서랍 문이다) |
| 콜라이더로 막혀 있나 | **막혀 있지 않다.** 방 껍데기 `Office Room/Plane`(MeshCollider)의 남쪽 벽이 `z = -4.37` 에 있고, 높이 1m 에서 0.5m 간격으로 쏜 레이가 `x = -1.0 ~ 1.0` 에서 통과했다(`x ≤ -1.5`, `x ≥ 1.5` 는 벽에 맞음) → **폭 약 2.5m 의 문 구멍이 뚫려 있고 문짝에는 콜라이더가 없다.** 지금도 플레이어는 닫힌 문짝을 그대로 통과한다 |
| 문 뒤 공간 | **없다.** `z = -6` 에서 아래로 쏜 레이에 바닥이 없고, 문을 지나 `-z` 방향 30m 안에 아무 콜라이더도 없다. 문을 통과하면 떨어진다 |
| 볼륨을 둘 자리 | 문 구멍 바로 바깥(예: 중심 `(0, 1.5, -4.9)`, 크기 `2.6 × 3 × 0.8`)에 두면 떨어지기 전에 걸린다. 다만 문짝이 열리지 않은 채 통과하는 모습이 되므로 문 열림 연출(또는 문짝 콜라이더 + 상호작용)이 먼저 정해져야 한다 |
| 좌표 겹침 | **겹치지 않는다.** `Office Room` 렌더 경계 `x -14.4 ~ 7.0, z -4.9 ~ 12.7`, `InterragationRoom` `x -89.3 ~ -23.2, z -31.7 ~ -11.5`(`Bounds.Intersects = False`, 가장 가까운 면이 x 로 약 9m 떨어짐). `Player (Office)` `(3.85, 0, 1.80)`, `Player (Interrogation)` `(-40.70, 0, -16.13)` |

## 5. 사용자 확인 항목 (에디터에서 손으로)

1. `Main_Scene` Play → WASD·마우스 시점(상하 포함)·헤드 보빙, 심문 트리거에서 착석 → 용의자 선택 → 채팅이 전과 같은지
2. Play 중 `GameManager` 의 `GameFlowManager` 우클릭 → `검증: Opening 으로`: 오프닝 자막·타자기·전화벨, 연출 뒤 이동·시점. 이어 `검증: Interrogation 으로`: 이동·시점, 선택 창이 **열려 있지 않은지**. 방향광 2개(1-2)로 오피스가 과하게 밝지 않은지
3. `Login` 씬 Play → **실제 계정**으로 로그인 → 환영 문구 1초 뒤 `Main_Scene` 로드(세션은 토큰 주입으로만 확인했다). 틀린 비밀번호일 때 로드가 없는지
4. 팀 공지(0장): 이 PR 머지 전 `main` 을 받아 에디터를 연 팀원은 `Assets/Jeong/Scripts/` 의 새 `.meta` 3개를 커밋하지 말고, 머지 뒤 지우고 다시 받는다

## 6. 범위 (`git diff --stat origin/main...HEAD`)

PR 본문에 원문을 붙인다. 기대 범위에서 **`.cs` 3개와 S2 보고서는 빠진다** — PR #169 로 이미 `main` 에 있다(0장). 남는 것: `.meta` 3 + `Main_Scene.unity` + `Login.unity` + `EditorBuildSettings.asset` + 이 보고서 = 7 파일.

## Jira

**UNITY-206·UNITY-208 완료 전이 필요**(머지 뒤, 브레인). 근거: 이 보고서 1·3장, 머지된 PR 번호. UNITY-206 은 2장 판정이 끝난 뒤가 맞다.

## 문서 영향

| 문서 | 달라진 사실 |
|---|---|
| `Docs/201_common.md` | 1장 빌드 씬 목록: `Login`(0)·`Main_Scene`(1), `SampleScene` 항목 없음. 3장 통합 씬 표 `GameManager` 행에 `GameFlowManager`(`zones`: Interrogation = `InterragationRoom` + `Player (Interrogation)`, Opening = `Office Room` + `Player (Office)`, `startZone = Interrogation`). 카메라 줄: 플레이어 2명 중 시작 구역 것만 활성, 전환은 관리자가 한다 |
| `Docs/SUMMARY.md` | 흐름 관리자 행: 씬 연결 완료(구역 2개, 전환 경로는 검증 메뉴뿐 — 볼륨 미배치). 로그인 → 메인 씬 로드 동작 |
| `Docs/202_interrogation.md` | `GameFlowManager`·`ZoneTriggerVolume`·`LoginSceneLoader` 가 `Assets/Jeong/Scripts` 에 추가됨. `InterUI`·`SuspectUI` 는 구역 `roots` 가 아님(2장)과 그 이유 |
| `Docs/203_suspect_items.md` | `Login.unity` 의 `AuthManager` 오브젝트에 `Assets/Jeong` 의 `LoginSceneLoader` 가 붙음. 로그인 버튼을 바꾸면 로더의 `loginButton` 도 같이 바꿔야 한다. 클릭 때마다 `AuthToken` 키를 지운다 |
| `Docs/205_audio_sequence.md` | 3-1 관찰: 오프닝은 재진입 때 다시 돌지 않고, 연출 중 구역을 떠나면 플레이어 스크립트가 꺼진 채 남는다. 4장 출구 조사(문에 콜라이더 없음, 문 뒤 바닥 없음) |
| `Docs/Planning/Plan_Presentation_2026-10-27.md` | 빌드 씬 목록(UNITY-208) 완료, 항목 Q 진행 상황 |
| `Docs/Specs/Game_Flow_Manager.md` | 4-1/통합 메모: `roots` 에는 "구역에 있는 동안 항상 켜져 있는 것"만 넣는다(2장). 판정에 따라 |

## 정리

머지 전이라 아직 아무것도 지우지 않았다. 현재 상태(2026-09-17 조사):

| 대상 | 상태 | 조치 |
|---|---|---|
| 브랜치 `feat/unity-206-game-flow-integration` | 이 PR | 머지 뒤 삭제 |
| 워크트리 `wizardly-cerf-15d841`(S2, `feat/unity-206-game-flow-manager` `2ae9a7f`) | 미커밋 파일 없음 | 세션 보관 회신 뒤 제거, 로컬·원격 브랜치 삭제 |
| 워크트리 `wizardly-sanderson-909f7f`(S3, `docs/s3-game-flow-manager`) | 미커밋 파일 없음. 원격 브랜치는 이미 없다 | 세션 보관 회신 뒤 제거 |
| 워크트리 `focused-hodgkin-ebdc0e`(detached `3229465`) | 미커밋 파일 없음 | 세션 보관 회신 뒤 제거 |
| `goofy-lewin-09e5e5`, 빈 폴더 `upbeat-shtern-0ba786` | **이미 없다**(`.claude/worktrees/` 에 폴더 없음, `git worktree list` 에도 없음) | 없음 |
| 원격 `refactor/office-room-prefab`, `feat/unity-206-game-flow-manager` | 남아 있다 | 머지 뒤 삭제 시도(이전 라운드에서 라운드 밖 원격 브랜치 삭제는 권한 거부 → 그 경우 사용자에게 요청) |
| `docs-game-round`(브레인) | 제외 | — |

**브레인에 요청: 위 S2·S3 칩 세션 보관**(4장 7단계 — 머지 전에 회신 필요. 이번 머지는 사용자가 하므로, 사용자 머지 전에 보관되면 워크트리 제거가 깨끗하다).
