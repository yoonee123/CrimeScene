# 201 — 공통 기술 규약 (폴더 소유권 · 통합 씬 · 데이터 계약 · 협업 규칙)

> 4명이 한 Unity 프로젝트에서 동시 작업하기 위한 규약. 충돌 방지가 이 문서의 최대 목적.
> 세션 운영 규칙(브레인/S2/S3)은 루트 `CLAUDE.md`.

## 1. 프로젝트 설정

| 항목 | 값 |
|---|---|
| Unity | 2022.3.62f3 LTS (전원 동일 버전) |
| 렌더 | URP 14.0.12 |
| 입력 | 레거시 `UnityEngine.Input` (`activeInputHandler: 0`). Input System 패키지 사용하지 않음 |
| UI | uGUI + TextMeshPro 3.0.7. 폰트 `Assets/Resources/Font`, `Assets/Jeong/Font` |
| 기타 패키지 | Timeline, Visual Scripting, Test Framework, glTFast, Unity MCP(로컬 개발용, 7장) |
| 어셈블리 | asmdef 없음 — 전부 Assembly-CSharp. 네임스페이스 없음(전역) |
| 테스트 | 없음. 추가 시 `Assets/Tests/EditMode`, `Assets/Tests/PlayMode` |
| 빌드 씬 | ⚠ 저장소의 `EditorBuildSettings` 는 아직 존재하지 않는 `Assets/Scenes/SampleScene.unity` 만 가리킨다(2026-07-16 이후 변경 없음). 실제 빌드는 되고 있으므로 **누군가의 로컬 설정이 커밋되지 않았다.** 로그인 씬 + `Main_Scene` 등록 상태를 커밋해야 팀원 누구나 같은 빌드를 만들 수 있다 (UNITY-208) |
| 씬 개수 | **두 개로 고정**(2026-09-15 확정) — `Assets/Jiho/Login.unity`, `Assets/Main/Main_Scene.unity`. 오프닝·현장·심문·엔딩은 `Main_Scene` 안에서 오브젝트를 켜고 끈다. **씬 전환을 새로 만들지 않는다** (`Plan_Presentation_2026-10-27.md` 1-1) |

## 2. 폴더 소유권 (1인 1폴더)

| 폴더 | 담당 | 내용 | 문서 |
|---|---|---|---|
| `Assets/Jeong/` | 정서윤 | 심문 흐름, 채팅, 플레이어, 용의자 애니메이션·프리팹, `Seoyoon_Scene` | `202` |
| `Assets/Jiho/` | 지호 | 용의자 선택 UI, 아이템 인벤토리 슬롯, `SuspectSelect_Scene` | `203` |
| `Assets/Sleepyeon/` | 슬립연 | 방별 증거 인벤토리, 수첩, 조력자 대사, 문, 스톱워치, 커서, `Sleep_yeon_Scene` | `204` |
| `Assets/Yeonju/` | 연주 | 오디오 매니저, 오프닝·전화 연출, 타자기, 발소리, `Interrogation Room`·`YJ_Test_Scene` | `205` |
| `Assets/Main/` | 통합 (정서윤) | `Main_Scene.unity`, 통합용 프리팹 사본 | 3장 |
| `Assets/Resources/` | 공용 | `ItemIcons/`, `Font/`, `Prefabs/` — 추가는 자유, 삭제·개명은 전원 공유 |
| `Assets/etc/` | — | Unity 샘플 Readme. 수정·참조 금지 |
| `Server/` | 서버 담당 (⚠ 확인 필요: 누구) | Node 서버 | `206` |
| `Docs/` | 전원 | 문서. 자기 담당 문서는 자기가 갱신 |

### 소유권 규칙

1. **남의 폴더의 스크립트·프리팹·씬을 수정하지 않는다.** 필요한 변경은 소유자에게 요청하거나, 발견 내용을 `Docs/Reviews/` 보고서에 파일·줄·이유로 남긴다
2. 남의 클래스는 **public API 호출만** 한다 (예: `SuspectManager` → `ChatManager.SetCurrentSuspect`). 호출되는 public 시그니처를 바꿀 때는 호출자에게 먼저 알린다 (4장의 접점 표)
3. 공용으로 필요한 기능은 **프리팹 + public API** 로 납품하고, 씬 배치는 통합 담당이 한다
4. `Main_Scene.unity` 와 인스펙터 연결은 통합 담당만 수정한다. 팀원은 자기 테스트 씬에서 검증한 뒤 "인스펙터 연결 메모"를 함께 넘긴다
5. `ProjectSettings/` 변경(태그·레이어·빌드 씬·입력)은 전원 공유 후 통합 담당만 커밋

## 3. 통합 씬 (`Assets/Main/Main_Scene.unity`) 구성 — 2026-09-16 기준

> **씬에 무엇이 있는지 확인할 때 주의.** 프리팹 인스턴스는 씬 파일에 **프리팹 guid + 덮어쓰기**만 저장한다. 그래서 `Main_Scene.unity` 에서 스크립트 `.cs.meta` 의 guid 를 세면 프리팹 안에 든 컴포넌트가 **0 개로 나온다.** 예: `SuspectManager` 스크립트 guid 는 씬에 0 회 등장하지만 `Assets/Jiho/SuspectManager.prefab` 인스턴스로 실제로 올라가 있다. 프리팹을 펼쳐서 확인해야 한다. 2026-09-15·16 에 이 함정으로 두 번 잘못 판단했다.

| 오브젝트 | 스크립트 | 비고 |
|---|---|---|
| `GameManager/InterrogationManager` | `Inter_Manager` | 카메라 높이 4 / 3.5 / 수직 20 으로 오버라이드. `endWithEscapeKey = false` |
| `GameManager/ChatManager` | `ChatManager` | Jiho/Prefabs/ChatManager.prefab 인스턴스 |
| `GameManager/SuspectManager` | `SuspectManager` | 상시 활성 → 용의자 목록은 씬 로드 시 1회 조회 |
| `GameManager/ItemInventoryManager` | `ItemInventoryManager` | |
| `InterUI` | `Inter_UI`, `CanvasMouseController` | 자식 `InterPanel`(`CloseButton` → `Inter_UI.OnClickClose`, `UserInputField`, `SendButton`), `BpmPanel`, `InteractText`(비활성), `NoticeBox`. `Inter_UI.interrogationManager` ← `InterrogationManager` |
| `ItemSlotPrefab` ×23 | `ItemSlot` (프리팹 인스턴스) | `ItemInventoryManager.prePlacedSlots` 에 순서대로 연결된 고정 슬롯 (증거 23종) |
| `SuspectUI` | `CanvasMouseController` | 용의자 선택 캔버스 |
| `Player (Interrogation)` (활성) | `PlayerController`, `PlayerFootsteps` | 자식 `Main Camera` |
| `Player (Office)` (**비활성**) | `PlayerController`, `PlayerFootsteps` | `CanvasMouseController` 2개가 이쪽을 가리킴 (⚠ 재연결 필요, S3 H2) |
| `InterragationRoom` 프리팹 | `Inter_Trigger`, `SuspectEntrance` ×5, 의자 | Jeong/Prefabs |
| `Office Room ` 프리팹 (**비활성**) | `OpeningSequence`, `PhoneTrigger`, `ShowTextOnInput` | 활성화 시 오프닝이 돈다 |
| `'@AudioSystem'` | `AudioManager` | `ambienceSource` 미연결 |
| **수첩** | `NotebookManager`, `NotebookToggle` | **2026-09-14 통합 (PR #87·#88). Tab 키로 열고 닫는다.** 심문 중에도 열린다 |
| `GameManager` | **없음 (빈 오브젝트)** | 흐름 관리자를 여기에 붙인다 (UNITY-206) |
| 미포함 | `RoomInventoryManager`, `Stopwatch`, `DoorController`, `HelperDialogueTrigger` | Sleep_yeon_Scene / Sleepyeon 프리팹에만 존재 |

- 카메라: `Player (Interrogation)/Main Camera` 가 `MainCamera` 태그. Office 플레이어를 켜면 태그 카메라가 2개가 되므로 먼저 정리 필요
- 씬 하나에 모든 것을 넣는 구조이므로, 팀원 씬은 **개인 테스트 전용**이고 빌드에 넣지 않는다

## 4. 공유 데이터 계약 (변경 시 전원 공유)

### 4.1 서버 DTO (클라이언트, `[System.Serializable]` + `JsonUtility`)

필드명은 서버 JSON 키와 **동일한 snake_case**. 상세 응답 형식은 `206_server.md`.

```csharp
// ChatManager (Jeong)
class ChatRequestPayload { string message; bool is_item; string item_id; string suspect_id; }
class ServerResponse { string suspect_id; string response; string emotion; int tension; int tensionDelta;
                       int bpm; bool evidenceValid; bool deceptive; bool caseResolved; bool isRetried; }

// SuspectManager (Jiho) — 최상위 클래스
class StaticSuspectData { string suspect_id; string name; string profile; string relations; int arrest_status; int chat_count; }
class StaticSuspectResponse { bool success; List<StaticSuspectData> suspects; }
class InterrogateCountData { string suspect_id; int chat_count; }
class InterrogateCountResponse { bool success; List<InterrogateCountData> interrogations; }

// 아이템 — 현재 두 벌이 공존 (⚠ 통합 예정, S3 M6)
class ItemSlot.ItemData { string item_id; string item_name; int is_takeable; int is_used_in_int; }          // Jiho, 중첩
class ItemData { string item_id; string room_id; string item_name; string desc_after; string item_icon; int is_used_in_int; } // Sleepyeon, 최상위
```

- 새 DTO 는 `Assets/Main/Scripts/Dto/` 에 두고 공유하는 방향 (⚠ 확인 필요: 폴더 생성 담당 = 통합)

### 4.2 폴더 간 호출 접점 (public API)

| 호출자 (폴더) | 피호출 API (폴더) | 용도 |
|---|---|---|
| `SuspectManager` (Jiho) | `ChatManager.SetCurrentSuspect(string)` (Jeong) | 심문 대상 지정 |
| `SuspectManager` (Jiho) | `SuspectEntrance.TriggerWalkToChair()` (Jeong) | 용의자 입장 |
| `SuspectManager` (Jiho) | `Inter_Manager` 필드 참조 (Jeong) | 현재 미사용 |
| `ItemSlot` (Jiho) | `ChatManager.SelectItemForAttack(name, id)`, `ClearSelectedItem()` (Jeong) | 증거 첨부·해제 |
| `CanvasMouseController` (Sleepyeon) | `PlayerController.isUIActive` (Jeong) | UI 열림 시 조작 차단 |
| `HelperDialogueTrigger`, `OpeningSequence` (Sleepyeon, Yeonju) | 플레이어의 모든 MonoBehaviour `enabled` 토글 | 연출 중 조작 차단 (⚠ 서로 다른 방식 3종이 공존 — S3 H2) |
| (예정) `ItemInventoryManager` (Jiho) | `ChatManager.OnEvidenceJudged(suspect_id, item_id, evidenceValid)` 이벤트 (Jeong, PR #55 에 포함) | 증거 사용 처리 `PostUseItem` + 슬롯 선택 해제. 구독 코드는 아직 없음 (S3 M3) |

**⚠ 확인 필요**: 플레이어 조작 차단·커서 잠금을 세 곳(`PlayerController.Update`, `Inter_Manager.Update`, `CanvasMouseController`)이 서로 덮어쓴다. 단일 소유 구조(참조 카운트 `UIFocus` 류)를 다음 라운드에 도입한다.

### 4.3 서버 주소

`http://15.165.65.99:3000` — 현재 4개 스크립트에 문자열로 들어 있다 (`ChatManager`, `ItemInventoryManager`, `SuspectManager`, `RoomInventoryManager`). 로컬 서버 테스트 시 각자 바꾸되 **커밋하지 않는다.** 공용 `ServerConfig` 도입 예정 (S3 M7).

## 5. 코딩 규약

- 클래스 `PascalCase`, 파일명 = 클래스명 (⚠ `MouseInteractor1.cs` 의 클래스 `MouseInteractor` 가 위반 — 컴포넌트가 로드되지 않음)
- 매니저 참조는 `public` 필드 인스펙터 연결, 비면 `FindObjectOfType` 폴백. 새 코드는 `[SerializeField] private` 우선
- 코루틴 중지는 핸들(`Coroutine`)로. 문자열 `StopCoroutine("...")` 금지
- 주석 한국어. 새 코드에 이모지 주석 금지. 파일 인코딩 **UTF-8** (⚠ Yeonju 5개 + `InputFieldEnterSubmit.cs` 가 CP949 로 저장돼 한글이 깨져 있음 — 재저장 필요)
- `Debug.Log` 는 `[클래스명]` 접두어. `ConsoleToUI` 가 콘솔 로그를 화면 자막으로 띄우므로 연출 텍스트를 로그로 대신하지 않는다 (⚠ 확인 필요: 현재 `PhoneSequence` 등이 안내문을 `Debug.Log` 로 출력)

## 6. Git 규칙 (상세는 `CLAUDE.md` 6-6)

- 저장소: `github.com/yoonee123/CrimeScene`. 기본 브랜치 `main`
- **`main` 은 Ruleset 으로 보호** (2026-09-09): 소유자(yoonee123)만 갱신 가능. 나머지는 브랜치 → PR → 소유자가 테스트 후 머지. 머지 시 "bypass rules" 체크가 필요한 것은 Restrict updates 규칙 때문이며 정상
- 브랜치 이름: `feat/<주제>`, `fix/<주제>`, `refactor/<주제>`, `docs/<주제>` (기존 이력은 자유 형식)
- 커밋 메시지: 첫 줄 `[Feat] 한글 요약` (`[Fix]`, `[Refactor]`, `[Docs]`, `[Design]`). 본문에 변경 파일별 요약과 검증 방법. 한 글자 커밋(`d`) 금지
- PR: 제목은 커밋 첫 줄과 동일. 본문은 `.github/pull_request_template.md` 형식 — `_YYYY-MM-DD_` → `## 주요 변경 사항` → `## 테스트 방법` → `## 주의 사항 및 참고`. 남의 폴더 파일이 섞이면 안 되며, `git diff --stat origin/main` 으로 변경 범위를 본문에 적는다
- 씬·프리팹은 **소유자만 커밋**. `Main_Scene.unity` 는 통합 담당만
- `.meta` 파일은 반드시 함께 커밋. Force Text 직렬화 유지

### Claude Code 세션과 브랜치의 관계

팀 흐름(브랜치 → PR → 소유자 테스트·머지)은 그대로다. Claude 세션은 그 안에서 **한 사람의 로컬 작업**을 나눠 맡을 뿐이다. 세션 유형 정의는 `CLAUDE.md` 2장.

| 세션 | 작업 위치 | 커밋 | 푸시·PR |
|---|---|---|---|
| `[브레인]` 기획 세션 | 코드·씬은 읽기만. 문서(`Docs/`, `CLAUDE.md`)만 자기 워크트리(`.claude/worktrees/docs-<주제>`, 브랜치 `docs/<주제>`)에서 수정 | 문서만 | 문서 PR 만 |
| `[S2 …]` 구현 세션 | 자동 생성 워크트리 (`.claude/worktrees/*`, 브랜치 `claude/*`) | **하지 않음** (변경만 남김) | 하지 않음 |
| `[S3 …]` 검증 세션 | 워크트리 | 하지 않음 | 하지 않음 |
| `[통합]` 세션 | **메인 작업 트리**, 기능 브랜치 (`feat/<주제>`). Unity 에디터·MCP 연결 상태 | 검증 후 1회 (Co-Authored-By 포함) | 푸시 후 PR 생성. 머지는 하지 않음 |
| 사람 | GitHub | — | PR 리뷰·테스트 후 머지 |

- **메인 작업 트리에서 git 을 조작하는 세션은 통합 세션 하나뿐이다.** 같은 트리를 두 세션(또는 GitHub Desktop)이 동시에 만지면 서로의 변경을 지운다 (2026-09-09 실제 발생)
- `claude/*` 브랜치는 임시다. 통합이 끝나면 `git worktree remove` 로 지우고 **절대 푸시하지 않는다**
- 통합 세션도 `main` 에 직접 커밋하지 않는다. 자기 작업이라도 PR 을 거쳐야 팀원이 변경을 볼 수 있다
- Claude 는 `gh pr merge` 를 실행하지 않는다. 머지는 사람이 한다

## 7. Unity MCP (개발 도구)

- CoplayDev MCP for Unity 패키지가 `Packages/manifest.json` 에 **커밋되어 있다** (2026-09-08). 팀원은 pull 후 첫 실행 시 패키지를 받는다. 개발에 영향 없음. ⚠ 확인 필요: 유지할지, 로컬 전용으로 되돌릴지
- Claude Code 연결: user 범위 `UnityMCP` (`http://127.0.0.1:8080/mcp`). 여러 Unity 인스턴스가 붙으므로 `set_active_instance` 로 CrimeScene 지정
- 검증 절차는 `CLAUDE.md` 6-7

---
**관련 문서**: `SUMMARY.md` · `100_game_design.md` · `202`~`206` · `Reviews/2026-09-08_S3_main_review.md`
