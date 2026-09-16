# CLAUDE.md

이 문서는 CrimeScene (Unity 2022.3 / URP, 4인 팀 프로젝트) 에서 Claude와 작업할 때 따르는 **세션 운영 규칙과 프로젝트 고정 사실**이다.
목적은 컨텍스트 오염을 막고, 확정된 스펙만 세션 간에 전달하며, 팀원 간 작업 영역 충돌을 피하는 것이다.

---

## 1. 기본 원칙

- **한 세션 = 한 목적.** 세션은 아래 세 유형 중 하나의 역할만 맡는다. 역할이 바뀌면 새 세션을 연다.
- **세션 간에는 대화 전체가 아니라 확정된 스펙만 넘긴다.** 브레인 세션의 미확정 논의, 폐기된 안, 시행착오는 다음 세션으로 가져가지 않는다.
- **새 작업은 새 세션에서 시작한다.** 대화가 길어졌다고 느껴지면 "확정된 사안만 요약해 줘"로 정리한 뒤 새 세션으로 옮긴다.
- **팀 프로젝트다.** 내 폴더(`Assets/Jeong`) 밖의 스크립트·프리팹·씬은 수정하지 않는다. 필요하면 공개 API를 호출하거나, 수정 권고를 보고서로 남겨 팀에 전달한다.

---

## 2. 세션 유형과 역할

| 유형 | 세션 제목 접두어 | 역할 | 규칙 |
|---|---|---|---|
| 브레인 세션 | `[브레인]` | **오로지 오케스트레이션과 기획.** 요구사항·아키텍처·인터페이스 확정, 명세 작성, 병렬 세션 배포, 결과 검토와 채택 판단, 다음 라운드 계획 | 산출물은 `Docs/` 와 `CLAUDE.md` 뿐이다. 코드·씬·프리팹·Packages 는 읽기만 하고 수정하지 않는다. 통합·병합·커밋은 통합 세션에 넘긴다. 종료 시 "확정된 최종 사안만 요약" 으로 명세서를 추출한다. 대화가 길어져 오염됐다고 판단되면 요약 파일을 남기고 새 브레인 세션으로 교체한다. |
| 주제별 세션 | `[S2 <모듈>]` | 확정 명세 범위 안에서 모듈 하나 구현 | 명세서(`Docs/Specs/*.md`)만 입력으로 받는다. 다른 모듈 지시를 섞지 않는다. 씬·프리팹은 건드리지 않고 필요한 인스펙터 연결은 보고서에 적는다. 결과는 검증(S3) 후에만 통합한다. |
| 서브 에이전트 / 검증 세션 | `[S3 검증]` | 컴파일 확인, 코드 리뷰, QA, 콘솔 분석 | 검증·리뷰 전용. 기능을 새로 구현하지 않는다. 결과는 `Docs/Reviews/<날짜>_<주제>.md` 로 남긴다. Claude Code에서는 Agent 도구나 `/code-review`, `/security-review` 도 사용한다. |
| 통합 세션 | `[통합]` | 검증된 S2 결과를 메인 트리에 적용, `Main_Scene.unity`·인스펙터 연결, Unity MCP 로 컴파일·Play Mode 확인, 브랜치 커밋·PR 생성, 충돌 해결 | 메인 작업 트리에서 Unity 에디터·MCP 를 연결한 채 진행한다. 입력은 `Docs/Specs/Integration_*.md` 뿐. 검증 결과를 보고한 뒤 사용자가 채팅에서 승인하면 머지까지 한다(6-6). **메인 작업 트리에서 git 을 조작하는 세션은 통합 세션 하나뿐이다.** |

**결정 경계.** 채택·불채택 판단, 검증 단계 생략, 규칙(`CLAUDE.md`) 변경, 다음 라운드 범위 결정은 브레인 세션만 한다. 다른 세션이 이런 요청을 받으면 "브레인 세션에 넘긴다"고 답하고 그 부분은 실행하지 않는다. 통합 세션은 현재 브랜치를 `대상 브랜치:` 로 적은 `Docs/Specs/Integration_*.md` 없이 통합을 시작하지 않는다. 세션은 첫 메시지를 `역할: [브레인]` / `[S2 <모듈>]` / `[S3 검증]` / `[통합]` 으로 시작해 역할을 선언하며, 역할을 바꾸려면 새 세션을 연다. 칩(spawn_task) 배포는 브레인 세션만 한다(S2·S3·통합은 후속 세션이 필요하면 브레인에 요청). 이 경계는 훅으로 강제한다 (`Docs/Specs/Harness_Session_Rules.md`, 구현 후 6-8 참조).

---

## 3. 병렬 세션 및 오케스트레이션

```
[ 브레인 세션 (지휘자) ]
        │ 공통 명세서 (Docs/Specs/*.md)
   ┌────┼────────────┬────────────┐
   ▼                 ▼            ▼
[S2 세션 A]      [S2 세션 B]     [S3 검증]
(게임 로직/흐름)  (UI/데이터)     (리뷰/컴파일)
```

- 병렬 세션들은 **같은 명세서**를 입력으로 받는다. 세션마다 스펙을 다르게 설명하지 않는다.
- 의존성이 낮은 모듈만 병렬로 나눈다. 강하게 의존하는 작업은 한 세션에서 순서대로 한다.
- 세션 간 접점(공유 클래스, 이벤트, 인스펙터 참조)은 브레인 세션에서 먼저 확정하고 명세서에 적는다.
- Claude Code 병렬 세션은 워크트리로 분리된다. 워크트리에는 커밋되지 않은 파일이 없으므로, 명세서는 메인 작업 트리의 **절대 경로**로 참조한다.
- 워크트리에서는 Unity 에디터가 열려 있지 않다. 컴파일·Play Mode 검증은 S3 또는 통합 세션이 메인 트리에서 Unity MCP 로 수행한다.

---

## 4. 표준 워크플로우 (6단계)

| 단계 | 세션 | 할 일 | 산출물 |
|---|---|---|---|
| 1. 스펙 확정 | 브레인 | 요구사항 정의, 인터페이스 확정 | `Docs/Specs/<모듈>.md` |
| 2. 병렬 분배 | S2 A, B ... | 명세 범위 안에서 구현 | 워크트리의 코드 + 인스펙터 연결 메모 |
| 3. 검증 | S3 | 컴파일, 리뷰, 규격 준수 | `Docs/Reviews/*.md` |
| 4. 통합 | **통합 세션** | 브레인이 쓴 통합 명세대로 메인 트리에 적용, 씬 연결, MCP 로 콘솔·Play Mode 확인, 브랜치 커밋 → PR → 사용자 승인 후 머지 | 머지된 PR (6-6 머지 규칙) |
| 5. Jira 반영 | 통합 세션 → **Jira 관리 세션** | 머지 직후 통합 세션이 `[브레인] Jira 관리 세션` 에 메시지를 보낸다(머지된 PR 번호, 완료·진행 중으로 바뀔 항목, 근거 보고서 경로). Jira 세션이 관례대로 상태·설명을 갱신하고 바뀐 이슈 키를 답한다. Jira 세션이 없으면 통합 보고서에 같은 내용을 적고 브레인이 전달한다 | 갱신된 Jira 이슈 키 목록 (통합 보고서 끝에 첨부) |
| 6. 문서 반영 | 통합 세션 → **브레인** | 통합 보고서 끝에 `## 문서 영향` 절을 적는다: 이번 변경으로 **사실이 달라진 문서**(`100`·`201`~`207`·`SUMMARY`)와 달라진 내용을 한 줄씩. 없으면 "없음". 브레인이 그걸 받아 `docs/*` 워크트리에서 갱신한다 | 갱신된 200번대 문서 |

**단계 건너뛰기 금지.** 3단계 검증 없이 2단계 결과물을 바로 통합하지 않는다. 5단계는 자동 동기화가 원칙이고, 라운드와 무관한 티켓(기획 협의 등)만 사용자가 Jira 세션에 직접 요청한다. 통합 명세에는 5단계용 항목(대상 이슈 키)을 브레인이 미리 적는다.

**6단계를 넣은 이유 (2026-09-16).** 훅은 "누가 무엇을 편집하는가"를 강제하지 "무엇이 갱신돼야 하는가"는 모른다. 그래서 라운드가 끝나면 Jira 는 맞춰지는데 200번대 문서는 방치됐다. `206_server.md` 는 스스로 "v2 완료 후 이 문서를 갱신한다"고 적어 두고 5일간 v1 을 기술한 채 남아 있었고, 그 사이 팀원 CLI 가 그 문서를 서버 정본으로 읽는 상황이 됐다. **문서가 틀리면 다음 라운드의 명세가 틀린다.** 이 절의 `## 문서 영향` 절은 통합 보고서의 필수 항목이다.

---

## 5. Claude가 이 프로젝트에서 지켜야 할 행동

- 요청이 **탐색/구상** 성격이면 코드를 직접 쓰지 말고 설계와 인터페이스를 먼저 정리한 뒤 확정 여부를 확인한다.
- 요청이 **구현** 성격이면 첨부된 명세서 범위 안에서만 작업하고, 명세에 없는 다른 모듈을 임의로 건드리지 않는다.
- `Assets/Jeong` 밖의 파일을 고쳐야 결함이 해결된다면, 고치지 말고 파일·줄·이유를 보고서에 적는다.
- 구현이 끝나면 통합 전에 검증 단계(리뷰 에이전트 또는 `/code-review`)를 제안한다.
- 한 세션에서 서로 다른 모듈(예: 착석 연출과 채팅 UI)을 동시에 요청받으면 분리 진행을 권한다.
- 명세서 안의 **⚠ 확인 필요** 표시는 제안 상태의 수치·규칙이다. 임의로 확정하지 말고 그대로 두거나 사용자에게 확인한다.

---

## 6. 프로젝트 컨텍스트 (사실 정보)

세션 시작 시 폴더를 다시 탐색하지 않도록 고정 사실을 적어 둔다. 바뀌면 이 절을 갱신한다. (기준일 2026-09-08)

### 6-1. 환경

- Unity 2022.3.62f3 LTS, URP 14.0.12, C#. 저장소: github.com/yoonee123/CrimeScene, 기본 브랜치 `main`
- 입력: 레거시 `UnityEngine.Input` (`activeInputHandler: 0`, Input System 패키지 미사용)
- 패키지: TextMeshPro 3.0.7, Timeline 1.7.7, Visual Scripting 1.9.4, Test Framework 1.1.33, glTFast 6.14.1, uGUI
- asmdef 없음. 모든 스크립트가 Assembly-CSharp. 테스트 없음 (추가 시 `Assets/Tests/EditMode`, `Assets/Tests/PlayMode`)
- MCP for Unity (CoplayDev) 패키지가 `Packages/manifest.json` 에 커밋되어 있다 (2026-09-08). 연결 절차는 `/unity-mcp` 스킬. `manifest.json`·`packages-lock.json` 의 다른 변경은 팀 공유 후 커밋한다.
- `ProjectSettings/EditorBuildSettings.asset` 이 존재하지 않는 `Assets/Scenes/SampleScene.unity` 를 가리킨다 (⚠ 확인 필요: 빌드 씬 목록 정리 담당자).

### 6-2. 폴더와 담당 (1인 1폴더)

| 폴더 | 담당 | 내용 |
|---|---|---|
| `Assets/Jeong/` | **정서윤 (이 저장소의 Claude 사용자)** | 심문 흐름·채팅·플레이어. `Scripts/`, `Prefabs/` (Player, Suspect, 의자, 말풍선), `Animation/` (Suspect.controller, 감정별 anim, UpperBody.mask), `Seoyoon_Scene.unity` |
| `Assets/Jiho/` | 지호 | 용의자 선택 UI, 아이템 인벤토리 슬롯. `SuspectSelect/SuspectSelect_Scene.unity` |
| `Assets/Sleepyeon/` | 슬립연 | 수첩(Notebook), 방별 인벤토리, 마우스 커서, 스톱워치. `Sleep_yeon_Scene.unity` |
| `Assets/Yeonju/` | 연주 | 오디오 매니저, 오프닝·전화 시퀀스, 타자기 효과, 발소리. `Interrogation Room.unity`, `YJ_Test_Scene.unity` |
| `Assets/Main/` | 통합 | `Main_Scene.unity` (통합 플레이 씬). 브레인/통합 세션만 수정 |
| `Assets/Resources/` | 공용 | `ItemIcons/<item_id>.png`, `Font/`, `Prefabs/` |
| `Assets/etc/` | - | Unity 샘플 Readme. 수정하지 않음 |
| `Server/` | 백엔드 | Node.js (Express 5, `@google/genai` Gemini, mysql2). 배포 주소 `http://15.165.65.99:3000` |
| `Docs/` | 문서 | `Specs/` 모듈 명세, `Reviews/` 검증 보고서 |

`Main_Scene` 에 실제로 올라간 스크립트: ChatManager, Inter_Manager, Inter_UI, PlayerController(2), SuspectEntrance(5), InputFieldEnterSubmit, CanvasMouseController(2), AudioManager, PlayerFootsteps(2), NotebookManager·NotebookToggle(2026-09-14), 그리고 **프리팹 인스턴스로 들어온** SuspectManager, ItemInventoryManager, ItemSlot(23), OpeningSequence·PhoneTrigger(`Office Room` 프리팹, 비활성). 주요 오브젝트 이름: `InterrogationManager`, `InterUI`, `InterPanel`, `BpmPanel`, `SuspectUI`, `UserInputField`, `Player (Office)`, `Player (Interrogation)`, `GameManager`(컴포넌트 없는 빈 오브젝트).

**⚠ 씬 내용을 확인할 때.** 프리팹 인스턴스는 씬 파일에 **프리팹 guid + 덮어쓰기**만 저장한다. `Main_Scene.unity` 에서 스크립트 `.cs.meta` 의 guid 를 세면 프리팹 안 컴포넌트가 0 개로 나온다(`SuspectManager` 가 실제 사례). 프리팹을 펼쳐 확인하거나 에디터에서 본다. 2026-09-15·16 에 이 함정으로 두 번 잘못 판단했다 (`201_common.md` 3장).

### 6-3. 핵심 클래스와 역할

| 클래스 | 위치 | 역할 |
|---|---|---|
| `PlayerController` | Jeong | 1인칭 이동·회전·헤드밥. `IsBlocked`(= `isUIActive` ‖ `UIFocus.IsAnyOpen`) 면 조작 차단 + 커서 해제. 커서는 이 클래스만 만진다. `SetCursorLock`, `SetVerticalRotation`, `SetCameraHeight`, `GetVerticalRotation` |
| `UIFocus` | Jeong | 정적 참조 카운트. UI·연출은 `isUIActive` 를 직접 쓰지 말고 `UIFocus.Acquire(this)`/`Release(this)`. `IsAnyOpen`, `Count`, `OnChanged` (PR #60) |
| `Inter_Trigger` | Jeong | 심문석 트리거. Player 태그 진입 시 안내 UI, `E` 키로 `Inter_Manager.StartInterrogation()` |
| `Inter_Manager` | Jeong | 심문 흐름. `StartInterrogation()` → 착석 연출 → 용의자 선택 UI → `SetSuspectArrived(true)` 수신 시 `Inter_UI` 오픈 → `EndInterrogation()`(닫기 버튼) → 용의자 퇴장·플레이어 기립·트리거 재활성. 심문 동안 `UIFocus` 를 한 번 쥐고 놓는다. 이벤트 `OnInterrogationStarted/Ended` |
| `SuspectEntrance` | Jeong | 용의자 이동·착석·퇴장 애니메이션. `TriggerWalkToChair()` (시작 시 `ChatManager.BindSuspect(this)`) → 도착 후 `Inter_Manager.SetSuspectArrived(true)`. `TriggerLeaveChair()` → 기립·원위치·바인딩 해제. `SuspectId`(인스펙터 `suspectId`, 씬에서는 필수 입력: 컴포넌트가 모델 오브젝트 dancer/indian office woman/Ch31_nonPBR/Male Standing Pose/Ch22_nonPBR 에 붙어 있음). Animator 파라미터 `isWalking`, `isSitting`, `IsTalking`, `EmotionIndex`(0 normal,1 smirk,2 sad,3 nervous,4 angry,5 panic), 레이어 `UpperBodyTalk`, 상태 `Sit to Stand`(역재생) |
| `Inter_UI` | Jeong | 심문 패널·BPM 표시. `SetupInterrogationUI(tension)`, `UpdateBPM(tension)`, `HideUI()`. `TensionToBPM` 은 서버의 `tensionToBpm` 과 동일 곡선 |
| `ChatManager` | Jeong | 채팅 말풍선 생성, `POST /api/chat`, 응답의 emotion → 바인딩된 용의자(`BindSuspect`/`BoundSuspect`)의 Animator, tension → `Inter_UI.UpdateBPM`. 용의자별 대화 기록 보관. `SetCurrentSuspect(id)`, `ResetConversation()`, `ClearHistory(id)`, `SelectItemForAttack(name,id)`, `ClearSelectedItem()`, 이벤트 `OnResponseReceived/OnCaseResolved/OnEvidenceJudged` |
| `SuspectManager` | Jiho | `GET /api/suspects` + `/interrogate-count` 로 고정 슬롯 채움. 심문 버튼 → `ChatManager.SetCurrentSuspect`, `POST /api/suspects/interrogate`, `SuspectEntrance.TriggerWalkToChair` |
| `ItemInventoryManager`, `ItemSlot` | Jiho | `GET /api/inventory` 로 슬롯 바인딩. 슬롯 클릭 → `ChatManager.SelectItemForAttack`. `PostUseItem(itemId)` → `POST /api/inventory/use` |
| `RoomInventoryManager` | Sleepyeon | 방별 아이템 탭·상세 팝업. 최상위 `ItemData`, `ItemResponse` DTO 를 정의 (Jiho 쪽은 중첩 클래스로 별도 정의) |
| `NotebookManager` | Sleepyeon | 수첩 탭·메모 (PlayerPrefs `NotebookMemo_Tab_*`) |
| `AudioManager`, `AudioSystem` | Yeonju | 싱글톤 `Instance`. BGM/앰비언스/SFX/UI(또는 Voice) 소스 |
| `OpeningSequence`, `PhoneSequence`, `PhoneTrigger`, `TypewriterEffect` | Yeonju | 오프닝·전화 연출 |

### 6-4. 서버 API (심문 엔진 v2, 2026-09-11 배포)

전체는 `Docs/206_server.md`. 자주 틀리는 것만 적는다.

| 메서드·경로 | 메모 |
|---|---|
| `POST /api/interrogation/start` | `{suspect_id}` → 세션 시작. **`POST /api/suspects/interrogate` 가 같은 핸들러의 별칭**이고(`index.js:388`) `SuspectManager` 가 심문 버튼에서 이 경로를 부른다. 활성 세션이 있으면 소비하지 않고 `resumed:true` 로 이어 간다 |
| `GET /api/interrogation/state/:suspect_id` | 조회 전용. **세션을 소비하지 않는다** |
| `POST /api/interrogation/end` | 호출하지 않는 것이 원칙. 질문이 남아도 세션 하나가 소비된다. 질문 소진 시 서버가 스스로 닫는다 |
| `POST /api/chat` | 세션이 없거나 질문 소진이면 **409 `NO_QUESTIONS_LEFT`**. 응답에 `questions_left`·`evidence_left`·`evidenceRejected`·`rejectReason` 이 있다 |
| `POST /api/accuse` | 전원 세션 2회 소진 후 1회. 지목은 **상태 파일에 영구 기록**된다 |
| `POST /api/reset-tension` | `{suspect_id}` **필수**(빈 값은 400). 전체 초기화 API 는 없으니 5명에게 각각 보낸다. 호출하면 **지목 기록도 함께 지워진다**(`lib/state.js:188`) → "다시 하기" 의 근거 |

- 세션 2회 / 세션당 질문 8회 / 증거 제출 용의자당 2회(⚠ 세션당 1회로 변경 예정, UNITY-211)
- 상태는 **파일 영속**(`Server/data/interrogation_state.json`). v1 처럼 인메모리가 아니고 재시작해도 남는다
- 에러는 실제 상태 코드로 온다. `UnityWebRequest` 는 4xx 를 `ProtocolError` 로 보므로 `downloadHandler.text` 의 `code` 로 분기해야 한다
- 용의자 ID: `beautiful`(진범), `director`, `reporter`, `screening`, `swan`. 별칭 `hanminyeo` 등도 서버가 받는다

### 6-5. 코딩 규약

- 네임스페이스 없음(전역). 새 코드도 전역에 두고 임의로 네임스페이스를 만들지 않는다.
- 매니저 간 참조는 `public` 필드로 인스펙터 연결하고, 비어 있으면 `FindObjectOfType` 로 보완하는 관례. 새 코드는 `[SerializeField] private` 를 우선하되 기존 파일 수정 시 파일 관례를 따른다.
- 서버 DTO 는 `[System.Serializable] class` + `JsonUtility`. 필드명은 서버 JSON 키와 동일한 snake_case.
- 주석은 한국어. 기존 파일에 이모지 주석이 많지만 **새 코드에는 넣지 않는다.**
- 코루틴 중지는 `StopCoroutine(Coroutine 핸들)` 을 쓴다. 문자열 `StopCoroutine("이름")` 은 `IEnumerator` 로 시작한 코루틴을 멈추지 못한다.
- 서버 주소는 각 스크립트가 문자열로 들고 있다. 새 코드에서는 `[SerializeField] string serverBaseUrl` 로 빼되, 남의 스크립트의 주소는 건드리지 않는다.

### 6-6. Git · PR 규칙 (2026-09-09 확정, 머지 규칙 2026-09-11 개정)

팀의 협업 방식은 Claude Code 도입 전과 같다: **브랜치에서 작업 → PR → 저장소 소유자(정서윤)가 테스트 후 머지.** GitHub Ruleset 으로 `main` 은 소유자만 갱신할 수 있고(직접 푸시·PR 머지), 팀원은 PR 만 올릴 수 있다. gh CLI 가 소유자 계정으로 로그인돼 있으므로 소유자 담당 PR 은 아래 머지 규칙에 따라 Claude 가 머지한다.

- **`main` 에 직접 커밋하지 않는다.** 통합 세션도 마찬가지다. 통합 결과는 브랜치에 커밋하고 PR 로 올린 뒤 아래 머지 규칙대로 머지한다.
- 브랜치 이름: `feat/<주제>`, `fix/<주제>`, `refactor/<주제>`, `docs/<주제>`. S2 워크트리 세션이 만드는 `claude/*` 브랜치는 통합 후 정리한다.
- 커밋 메시지: 첫 줄 `[Feat] 한글 요약` 형식 (`[Fix]`, `[Refactor]`, `[Docs]`, `[Design]`). 본문에 변경 파일별 요약과 검증 방법. 마지막 줄 `Co-Authored-By: Claude ...`.
- PR 은 `gh pr create --base main` 으로 만든다. 제목은 커밋 첫 줄과 같은 `[Feat] 한글 요약`. 본문은 팀 형식(`.github/pull_request_template.md`)을 그대로 따른다: 첫 줄 `_YYYY-MM-DD_` → `## 주요 변경 사항` (번호 + **굵은 항목명**, 아래 `-` 세부, 항목 사이 빈 줄) → `## 테스트 방법` → `## 주의 사항 및 참고`. 마지막 줄에 `🤖 Generated with [Claude Code](https://claude.com/claude-code)`.
- **머지 규칙 (2026-09-11 확정).** Claude 가 머지하는 PR 은 **사용자 담당 범위(`Assets/Jeong/`, `Server/`, `Docs/`, `CLAUDE.md`)만 바꾸는 PR** 로 한정한다. 절차: 통합(또는 docs) 세션이 검증 결과(테스트 수, 기동·Play Mode 확인, 콘솔 에러 수, `git diff --stat origin/main` 범위)를 채팅에 보고 → 사용자가 채팅에서 "머지" 라고 승인 → `gh pr merge <번호> --merge --delete-branch --admin` 으로 머지 커밋 방식으로 머지하고 원격 브랜치를 지운다. `--admin` 은 보호를 끄는 것이 아니다. main 룰셋의 Restrict updates 규칙 때문에 모든 머지가 소유자 우회(bypass)로 처리되는데, GitHub 이 이런 PR 을 `BLOCKED` 로 표시해 gh 가 요청을 보내기 전에 멈추므로 우회 권한으로 시도하라고 알려 주는 플래그다(2026-09-11 확인, 룰셋 평가 기록상 UI 머지도 전부 bypass). `update` 규칙을 빼면 팀원도 머지할 수 있게 되므로 유지한다. `Docs/`·`CLAUDE.md` 만 바꾸는 `docs/*` PR 은 승인 없이 PR 생성 직후 머지해도 된다. **팀원 폴더(`Assets/Jiho/`, `Assets/Sleepyeon/`, `Assets/Yeonju/`)나 `Assets/Main/`·`Packages/`·`ProjectSettings/` 가 섞인 PR, 그리고 팀원이 올린 PR 은 지금처럼 사용자가 에디터에서 확인하고 직접 머지한다.** 승인은 PR 하나에 한 번이며 다음 PR 에 이어지지 않는다. 머지 후 메인 작업 트리는 통합 세션이 `git pull --ff-only` 로 맞춘다. 통합 세션이 Unity 검증을 위해 메인 트리를 `main` 이외 브랜치로 바꿔 둔 동안 **사용자는 메인 트리에서 커밋하지 않는다**(GitHub Desktop 포함). 2026-09-14 에 그 사이의 사용자 커밋 `1ca7691` 이 머지에서 빠져 고아가 됐다. 손댈 일이 있으면 통합 세션에 말해 그 세션이 커밋한다.
- **브레인 세션은 코드·씬·프리팹·Packages 를 수정하지 않고, 코드 브랜치의 병합·충돌 해결·커밋·PR 도 하지 않는다.** 그런 요청이 오면 통합 세션으로 넘긴다고 먼저 말하고 넘긴다. 브레인이 커밋해도 되는 것은 `Docs/` 와 `CLAUDE.md` 뿐이며, 이때도 메인 작업 트리가 아니라 **자기 워크트리**(`git worktree add .claude/worktrees/docs-<주제> -b docs/<주제> origin/main`)에서 커밋·PR 한다. 같은 작업 트리를 두 세션(또는 GitHub Desktop)이 동시에 만지면 서로의 변경을 지운다 (2026-09-09 실제 발생, 브레인이 씬 충돌을 직접 해결한 위반 사례와 함께 추가).
- 남의 폴더 파일이 PR 에 섞이면 안 된다. `git diff --stat origin/main` 으로 변경 범위를 PR 본문에 적는다.
- gh CLI: `C:\Program Files\GitHub CLI\gh.exe` (2.100.0, 계정 yoonee123 로그인됨). 새 터미널에서는 `gh` 로 바로 실행된다.

### 6-7. 검증 시 Unity MCP 사용

- Unity MCP 서버는 user 범위로 등록되어 있고 (`http://127.0.0.1:8080/mcp`), 여러 Unity 인스턴스가 붙을 수 있다. 작업 전에 `mcpforunity://instances` 를 읽고 `set_active_instance` 로 **CrimeScene** 인스턴스를 지정한다.
- 컴파일 확인: `refresh_unity` 후 `read_console` 로 에러 유무 확인
- 런타임 확인: `manage_editor` 로 Play Mode 진입 후 `read_console`
- 리뷰 에이전트는 코드 읽기만으로 끝내지 말고 위 중 하나 이상을 실제로 실행해 결과를 보고한다. 워크트리에서는 MCP를 쓸 수 없으므로, 그 경우 배치모드 컴파일(`Unity.exe -batchmode -quit -nographics -projectPath <워크트리> -logFile <로그>`)로 대체한다.

### 6-8. 세션 규율 훅 (하네스 A, 2026-09-14)

세션 역할 경계를 훅으로 강제한다. 명세 `Docs/Specs/Harness_Session_Rules.md`, 사용법 `Docs/Harness_Guide.md`.

- **역할 선언**: 첫 메시지를 `역할: [브레인]` / `[S2 <모듈>]` / `[S3 검증]` / `[통합]` 으로 시작하면 `UserPromptSubmit` 훅이 `<트리>/.claude/.role` 에 세션 ID 와 함께 기록한다. 미선언 세션은 저장소 안 편집·git 쓰기가 전부 막힌다. 접두어를 빠뜨렸거나 훅이 세션 도중 생긴 경우: `.claude/.session` 에 세션 ID(`harness.log` 앞 8자 또는 스크래치패드 폴더명)를 `python -c` 로 쓴 뒤 `python .claude/hooks/role.py <brain|s2|s3|integration>`. 역할 변경은 새 세션.
- **막는 것**: 역할 밖 경로 편집(R1), `.unity`·`.prefab`·`.meta` 텍스트 편집(C1), 팀원 폴더·`Packages`·`ProjectSettings`(C2·C3), `.env`·`.pem`(C4·G10), 맨 `git stash`(G1), 파괴적 git(G2), `main` 커밋(G3), 설정·팀원 폴더 스테이징(G4), 역할별 git 권한(G7), 통합 명세 없는 코드 커밋(G8: 명세 첫 항목 `- 대상 브랜치:`), git 조회 실패 시 커밋·푸시(G9), 범위 밖 PR 머지(G6), 통합 세션의 명세 `## 편집 허용 파일` 밖 편집(R3), 브레인 외 칩 배포(R4), `ssh`·`scp` 는 통합 역할·EC2 호스트만(G11). Bash·PowerShell 도구의 파일 쓰기(`>`·`sed -i`·`cp` 등)와 래퍼(`bash -c`·`$( )`·`npm run`)도 같은 규칙으로 본다.
- **못 막는 것**: 세션이 결정성 질문에 답해 버리는 것(2장 결정 경계 문구로), 사용자가 GitHub Desktop 으로 메인 트리에 커밋하는 것(R5 는 안내만: 통합 세션이 메인 트리를 다른 브랜치로 두면 `.claude/.integration_lock` 이 생기고 다른 세션 프롬프트에 경고가 뜬다).
- **해제**: 셸 환경변수 `HARNESS_DISABLE=1`(전체), `HARNESS_ALLOW_SCENE_EDIT` / `_TEAM_PATHS` / `_PROJECT_CONFIG` / `_CLEANUP` / `_MERGE_SCOPE`, `HARNESS_SKIP_SPEC_CHECK`. 1회용은 `python .claude/hooks/role.py allow <규칙> --once`. 해제는 사용자가 셸에서 켜는 것이고 세션이 스스로 켜지 않는다.
- **로그**: `<트리>/.claude/harness.log`(탭 구분: 시각·세션·역할·도구·대상·ALLOW|BLOCK|ERROR·규칙). 브레인이 라운드 회고에 쓴다.
- **파일**: `.claude/settings.json`(훅 등록·`permissions`), `.claude/harness.json`(경로·역할 표, `harness.local.json` 으로 개인 덮어쓰기), `.claude/hooks/*.py`(Python 3 표준 라이브러리만), 테스트 `python -m unittest discover -s .claude/hooks/tests`. 훅은 세션 시작 트리(`CLAUDE_PROJECT_DIR`)의 것이 실행되고, 상태 파일은 입력 `cwd` 의 저장소 루트에 쓴다.
- **칩 문구**: S2 세션은 `push`·PR 이 G7 로 막힌다. 칩에 "PR 까지 만든다"고 쓰면 충돌하므로 **"워크트리 `claude/*` 브랜치에 커밋하고 보고서까지. 푸시·PR 은 통합 세션"** 으로 쓴다 (2026-09-16 S2 보고).
- **cwd 주의**: 훅은 입력 `cwd` 의 저장소 루트에서 `.role` 을 찾는다. 워크트리 세션이 Bash 로 메인 트리에 `cd` 하면 그 뒤의 편집이 **메인 트리 역할 파일 기준으로 판정되어 R0 으로 막힌다.** 워크트리 세션은 조회도 워크트리 안에서 하고, 메인 트리 내용은 `git show origin/main:<경로>` 로 읽는다.
- **주의**: 메인 트리에 `settings.json` 이 생기거나 워크트리에서 cherry-pick 으로 들어오면 그 세션에 훅이 **즉시** 붙는다. 훅 통합 전에 열려 있던 세션은 재시작하거나 위 수동 선언을 한다. Git Bash 가 없는 PC 는 `settings.local.json` 훅 항목에 `"shell": "powershell"`. 후속 S2 는 이전 S2 워크트리를 고치지 못하므로(R2) 새 워크트리에서 `git cherry-pick <이전 커밋>` 후 작업한다. 이월: `cp`·`scp` 원본의 `.pem` 검사, `sftp`·`rsync`·`plink`(명세 12-7).
