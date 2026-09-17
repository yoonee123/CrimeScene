# 통합 지시: 게임 흐름 관리자 씬 연결 · 로그인 씬 로더 · 빌드 씬 목록

- 대상 브랜치: `feat/unity-206-game-flow-integration`
- 작성: `[브레인] CrimeScene` 세션, 2026-09-17
- 입력: 명세 `Docs/Specs/Game_Flow_Manager.md`, S2 보고 `Docs/Reviews/2026-09-17_S2_GameFlowManager.md`(PR #169 브랜치 안 — 3장 인스펙터 연결 메모), S3 보고 `Docs/Reviews/2026-09-17_S3_GameFlowManager.md`(7장 Play Mode 확인 목록)
- Jira: **UNITY-206**(흐름 관리자), **UNITY-208**(빌드 씬 목록). 작업 보드: UNITY-206 `VERIFIED`
- **브레인 판정: S3 "조건부 통과" 채택.** 검증된 코드(`2ae9a7f`)는 고치지 않는다. 조건 F1·F2 는 이번에는 **씬·인스펙터 설정으로 피한다**(3장). 코드로 닫는 일은 "다시 하기"(N) 명세와 함께 후속 작업으로 낸다
- **선행 조건: 메인 트리가 비어 있어야 한다.** 오프닝 음원 재연결(UNITY-218)은 PR #174 로 머지됐다(2026-09-17). 메인 트리가 `main` 으로 돌아와 있는지 확인하고 시작한다
- **머지는 사용자가 한다**(`Assets/Main/`·`Assets/Jiho/`·`ProjectSettings/` 변경 → `merge_deny`)

## 편집 허용 파일

- `Assets/Jeong/Scripts/GameFlowManager.cs.meta`, `ZoneTriggerVolume.cs.meta`, `LoginSceneLoader.cs.meta` — **에디터가 생성한 것을 그대로 커밋**(텍스트로 만들거나 고치지 않는다)
- `Assets/Main/Main_Scene.unity` — 에디터로만
- `Assets/Jiho/Login.unity` — 에디터로만. **`LoginSceneLoader` 컴포넌트 1개 추가와 그 필드 연결 외에는 바꾸지 않는다**(사용자 결정 2026-09-17: 로그인 → 메인 씬 로드는 정서윤이 만든다. 한지호에게는 사용자가 알린다)
- `ProjectSettings/EditorBuildSettings.asset` — 에디터의 Build Settings 로만
- `Docs/Reviews/<작업한 날짜>_Integration_GameFlowManager.md` (신규, 통합 보고서)

**`.cs` 3개는 고치지 않는다.** 그 밖의 `ProjectSettings/`·`Packages/` 변경이 생기면 커밋에 넣지 않는다.

---

## 0. 개정 (2026-09-17 밤) — PR #169 가 먼저 머지됐다

사용자가 GitHub 에서 코드 PR #169 를 직접 머지했다(`a2e4989`, 2026-09-17T13:32Z). 그래서 **`main` 에 `.meta` 없는 `.cs` 3개가 올라가 있다.** 1장이 피하려던 상황이 이미 일어났으므로 아래처럼 바꾼다.

- **서두른다.** 팀원이 이 상태의 `main` 을 받아 에디터를 열면 제각기 다른 guid 의 `.meta` 가 생기고, 나중에 정본 `.meta` 를 받을 때 "추적 안 된 파일을 덮어쓴다"며 pull 이 막힌다. 이 통합의 PR 이 머지되기 전까지 사용자가 팀에 "main 을 받았다면 `Assets/Jeong/Scripts/` 의 새 `.meta` 3개를 커밋하지 말고, 이 PR 이 머지되면 지우고 다시 받아 달라"고 알린다
- **1장 2·3번 대신**: `git switch -c feat/unity-206-game-flow-integration origin/main` 에서 시작한다(검증된 커밋은 이미 `main` 안에 있다)
- **1장 4번은 그대로**: `git diff 2ae9a7f HEAD -- <.cs 3개>` 가 비어 있어야 한다
- **1장 5번은 없앤다**: PR #169 는 이미 머지돼 닫혔다. 원격 `feat/unity-206-game-flow-manager` 와 S2 워크트리 `wizardly-cerf-15d841` 은 5장 정리 대상이다
- **`.meta` 의 정본**: 메인 트리 에디터가 pull 직후 만든 미추적 `.meta` 3개가 이미 있을 수 있다(앞 통합 세션이 그대로 두도록 지시받았다). 그것을 정본으로 커밋한다. 없으면 에디터가 새로 만든다. 워크트리들(`wizardly-cerf-15d841` 등)에 남은 배치모드 `.meta` 는 정본이 아니다
- 작업 보드는 `VERIFIED` 그대로다. `INTEGRATION_READY` → (사용자 머지 뒤) `INTEGRATED` 순서는 같다

## 1. 브랜치를 만드는 방법 (검증된 커밋을 그대로 품는다)

코드 PR #169 만 먼저 머지하면 `main` 에 `.meta` 없는 `.cs` 가 올라가 팀원 에디터가 제각기 다른 guid 를 만든다. 그래서 **코드와 `.meta`·씬 연결을 한 PR 로 낸다.**

1. 메인 트리가 `main` 이고 깨끗한지 확인 → `git pull --ff-only`
2. `git switch -c feat/unity-206-game-flow-integration origin/feat/unity-206-game-flow-manager` — 검증된 `2ae9a7f` 위에서 시작한다
3. `git merge origin/main` (문서·오피스룸 정리·음원 수리를 받아 온다. 충돌이 나면 멈추고 보고한다 — S3 는 충돌 없음을 확인했다)
4. 작업이 끝난 뒤 **`git diff 2ae9a7f HEAD -- Assets/Jeong/Scripts/GameFlowManager.cs Assets/Jeong/Scripts/ZoneTriggerVolume.cs Assets/Jeong/Scripts/LoginSceneLoader.cs` 가 비어 있어야 한다.** 비어 있지 않으면 S3 재검증 대상이다
5. 새 PR 을 만든 뒤 PR #169 는 "통합 PR 로 대체"라고 적고 닫는다 — **`gh pr close 169` 만 쓴다. `--delete-branch` 금지**(그 브랜치는 S2 세션 워크트리 `wizardly-cerf-15d841` 에 체크아웃돼 있고, gh 는 그런 워크트리를 통째로 지운다. 2026-09-17 PR #165 에서 실제로 일어났다)

작업 상태: 시작 때 `python C:/Users/User/.claude/hooks/task_guard.py set UNITY-206 INTEGRATION_READY --role integration`, 사용자 머지 확인 뒤 `... set UNITY-206 INTEGRATED --role integration`.

## 2. 작업

### 2-1. `.meta` 생성

에디터가 새 `.cs` 3개를 임포트하면 `.meta` 가 생긴다. 컴파일 에러 0 을 콘솔로 확인하고 콘솔 베이스라인을 적는다. MCP 인스턴스가 0개면 사용자에게 에디터의 MCP Start Session 을 요청한다.

### 2-2. 메인 씬 — `GameFlowManager`

S2 보고 3-1 의 연결 메모를 따른다. 요점:

- `GameManager` 오브젝트에 `GameFlowManager` 1개(F8: 씬에 하나만)
- `zones` 에 **구역당 항목 하나**(F6): `Interrogation` 과 `Opening` 두 구역만 채운다. `Field`·`Ending` 은 아직 오브젝트가 없으므로 넣지 않는다
  - `Interrogation`: `player` = `Player (Interrogation)`, `roots` = 심문실 구역 오브젝트들
  - `Opening`: `player` = `Player (Office)`, `roots` = `Office Room`
  - **어느 오브젝트를 어느 구역 `roots` 에 넣을지는 에디터에서 계층을 보고 정한다.** 기준: 그 구역에서만 보여야 하면 그 구역에, 두 구역에서 다 필요하면(`EventSystem`, `'@AudioSystem'`, 조명, `GameManager`, 수첩·인벤토리) **어느 `roots` 에도 넣지 않는다** — 관리자는 `roots` 에 없는 오브젝트를 건드리지 않는다. 명세 4-4: 증거 인벤토리·수첩은 구역 루트 **밖**이어야 전환해도 남는다. `CanvasMouseController` 가 붙은 캔버스(`InterUI`, `SuspectUI`)는 심문 구역 `roots` 에 넣는다(S3 6장 둘째 줄). 판단이 서지 않는 오브젝트는 넣지 말고 보고서에 적는다
- **`startZone` 은 `Interrogation` 으로 저장한다.** 발표용 값은 `Opening` 이지만, 오프닝에서 다음 구역으로 나가는 길이 아직 없다(2-4). 지금 `Opening` 으로 저장하면 팀원 전원이 Play 때 오프닝에 갇힌다
- **F1 회피:** 시작 구역이 아닌 플레이어(`Player (Office)`)와 그 구역 루트(`Office Room`)가 **씬에 비활성으로 저장**돼 있는지 확인한다(현재 그렇다 — 그대로 둔다)

### 2-3. 로그인 씬 — `LoginSceneLoader`, 빌드 씬 목록 (UNITY-208)

- Build Settings: `Assets/Jiho/Login.unity`(0번), `Assets/Main/Main_Scene.unity`(1번). 지금 들어 있는, 존재하지 않는 `Assets/Scenes/SampleScene.unity` 항목은 뺀다. **사용자가 이미 해 뒀으면 확인만 한다**
- `Login.unity` 를 열어 `LoginSceneLoader` 를 붙인다. **F4 회피: 패널 전환으로 꺼지지 않는 오브젝트**에 붙인다(`AuthManager` 가 붙은 오브젝트가 `loginPanel`·`registerPanel`·`findAccountPanel` 아래가 아닌지 확인하고 거기에). `loginButton` = `AuthManager` 의 로그인 버튼과 같은 버튼, `nextSceneName` = `Main_Scene`
- 작업 뒤 **`Main_Scene` 을 다시 열어 둔다**(사용자 에디터 상태 복원)

### 2-4. 이번에 하지 않는 것 — 조사만 해서 보고

- **`ZoneTriggerVolume` 은 배치하지 않는다.** 오프닝에서 나가는 길이 정해지지 않았다: 전화 수신 뒤의 연출(조력자 대사·문 안내)이 오피스룸 프리팹에 없고(`Docs/205_audio_sequence.md` 2장), `DoorController` 는 메인 씬에 없다(`Docs/201_common.md` 3장). 대신 **오피스룸의 출구를 조사해 보고한다**: 문 오브젝트의 이름·위치, 콜라이더로 막혀 있는지, 문 뒤에 볼륨을 둘 공간이 있는지, 사무실과 심문실의 월드 좌표가 겹치는지. 브레인이 이걸로 다음 명세를 쓴다
- F2(`Restart` 뒤 볼륨 미동작)는 볼륨을 배치할 때 `Once` 를 끄는 것으로 피한다 — 이번에는 해당 없음

## 3. 검증 (Play Mode, S3 보고 7장 기준)

검증 메뉴는 `GameFlowManager` 컴포넌트의 `[ContextMenu]`(`검증: Opening 으로` 등)를 쓴다. 키 입력은 주입할 수 없으므로 메서드 경로로 확인하고, 사람 손이 필요한 것은 **사용자 확인 항목**으로 남긴다.

1. 저장 상태 그대로 Play → 기존 심문 동선(착석 → 용의자 선택 → 채팅 1회)이 그대로인지. 콘솔에 `구역 전환: None -> Interrogation` 한 줄. 에러·경고가 베이스라인과 같은지
2. `검증: Opening 으로` → 활성 `MainCamera` 1대·`AudioListener` 1개, `Camera.main` 이 `Player (Office)` 의 카메라, 오프닝이 도는지(음원 수리가 머지됐다면 타자기·전화벨도) → `검증: Interrogation 으로` → 카메라·커서·이동. **왕복을 두 번** 한다(두 번째 진입은 `PlayerController.Start` 가 다시 돌지 않는 경우다)
3. **(F1)** 임시로 `startZone` 을 `Opening` 으로 바꿔 Play(저장하지 않는다) → 카메라 1대, 상하 시점 회전·헤드 보빙이 되는지(`PlayerController` 가 잡은 카메라가 자기 카메라인지)
4. 용의자 선택 UI 를 연 채 `검증: Ending 으로 (정답)` → `Ending` 은 `zones` 에 없으므로 **전환은 무시되고 경고만** 나와야 한다. `검증: 현재 상태 로그` 의 `LastAccuseCorrect=True`. 조작이 막힌 채 남지 않는지
5. 수첩(Tab)을 연 채 전환 → 수첩이 남는지, 조작 차단이 어떻게 되는지 **관찰만 한다**(전환 때 닫을지는 기획 판단이라 브레인에 넘긴다)
6. `Login.unity` Play: ① 옛 `AuthToken` 이 남은 상태에서 클릭 전에는 로드가 없는지 ② 로그인 실패 → `timeout` 뒤 감시 중단 로그, 로드 없음 ③ 성공 경로 — **DB `users` 테이블이 아직 없어 실제 로그인은 실패할 수 있다**(UNITY-6). 그러면 로그인 버튼 클릭 뒤 `PlayerPrefs.SetString("AuthToken", "test")` 를 실행해(에디터 코드 실행 또는 임시 스크립트 없이 MCP 로) 1초 뒤 `Main_Scene` 이 1회 로드되는지 본다. 확인 뒤 테스트 토큰은 지운다 ④ 회원가입·계정 찾기 패널로 전환해도 로더 오브젝트가 꺼지지 않는지
7. 임시 조작을 모두 되돌리고 `git status` 로 의도한 변경만 남았는지 확인. 씬 diff 에 직렬화 잡음이 섞이면 정규화한다

## 4. 커밋·PR

- 커밋 첫 줄: `[Feat] 게임 흐름 관리자 씬 연결과 로그인 씬 로더, 빌드 씬 목록 (UNITY-206)`
- `gh pr create --base main`, 본문은 PR 템플릿 형식, `git diff --stat origin/main...HEAD` 범위 기재. 기대 범위: `.cs` 3 + `.meta` 3 + `Main_Scene.unity` + `Login.unity` + `EditorBuildSettings.asset` + S2 보고서 + 통합 보고서
- **머지하지 않는다.** 사용자에게 PR 번호와 에디터 확인 항목을 보고한다. 사용자가 머지하면 메인 트리를 `main` 으로 되돌리고 `git pull --ff-only`, `INTEGRATED` 전이, 그다음 1장 5번(PR #169 닫기)

## 5. 통합 보고서 필수 항목

- 1장 4번의 빈 diff 확인, `zones` 에 넣은 오브젝트 목록과 **넣지 않은 오브젝트·이유**, 3장 결과(콘솔 수치 포함), 2-4 출구 조사 결과, 사용자 확인 항목
- `## 문서 영향` — 예상: `Docs/201_common.md`(1장 빌드 씬 줄, 3장 표의 `GameManager` 행·카메라 줄), `Docs/SUMMARY.md`(흐름 관리자 행, 로그인 → 메인 씬), `Docs/202_interrogation.md`, `Docs/203_suspect_items.md`(로그인 씬에 다른 폴더의 컴포넌트가 붙음), 발표 계획서(빌드 씬 목록·항목 Q)
- Jira 는 브레인이 한다. 보고서에 "UNITY-206·208 완료 전이 필요"와 근거만 적는다
- `## 정리` — 이 라운드의 브랜치, 워크트리 `wizardly-cerf-15d841`(S2, 세션 보관 뒤), `goofy-lewin-09e5e5`·`focused-hodgkin-ebdc0e`·`wizardly-sanderson-909f7f`(해당 세션이 보관됐으면 제거. 커밋되지 않은 파일이 있으면 지우지 말고 보고 — 배치모드가 만든 추적 안 된 `.meta` 3개는 폐기해도 된다), 빈 폴더 `upbeat-shtern-0ba786`, 원격 `refactor/office-room-prefab`·`feat/unity-206-game-flow-manager`(PR 닫은 뒤). `docs-game-round`(브레인)는 제외
