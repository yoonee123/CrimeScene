# CLAUDE.md — CrimeScene 프로젝트 바인딩

**세션 운영 규칙(역할·워크플로·Git·훅)의 정본은 사용자 홈 `~/.claude/CLAUDE.md` 에 있다**(정본은 하네스 저장소 `home/CLAUDE.md`, 홈은 설치본 — 하네스 저장소는 `github.com/yoonee123/claude-harness`, 로컬 `C:/Unity/Workspace/claude-harness`). 그 규약은 `.claude/guard.json` 이 있는 저장소에 자동으로 적용되며, 이 저장소가 거기 해당한다(2026-09-17, 옛 `harness.json` 은 폐기).

이 파일에는 **그 규약이 이 프로젝트에서 가리키는 값**만 적는다. 규칙을 고치려면 사용자 홈 쪽을, 경로·이름·담당을 고치려면 이 파일을 고친다.

**프로젝트 사실을 이 파일에 적지 않는다.** 클래스 목록·API 표·환경 값은 `Docs/` 에 있고 여기서는 5절 문서 지도로 가리키기만 한다. 같은 사실을 두 곳에 적으면 한쪽이 반드시 낡는다(2026-09-16, `206_server.md` 가 5일간 구버전 서버를 기술한 사례).

---

## 1. 저장소

- Unity 2022.3 / URP, C#. `github.com/yoonee123/CrimeScene`, 기본 브랜치 `main`, 소유자 정서윤
- gh CLI: `C:\Program Files\GitHub CLI\gh.exe` (계정 `yoonee123` 로그인됨)

## 2. 담당 폴더 (1인 1폴더)

| 폴더 | 담당 |
|---|---|
| `Assets/Jeong/` | **정서윤 (이 저장소의 Claude 사용자)** |
| `Assets/Jiho/` | 한지호 |
| `Assets/Sleepyeon/` | 김서연 |
| `Assets/Yeonju/` | 채연주 |
| `Assets/Main/` | 통합 세션만 |
| `Server/`, `Docs/`, `CLAUDE.md` | 정서윤 |

## 3. 역할별 편집 허용 경로

| 역할 | 편집 가능 | 강제 |
|---|---|---|
| 브레인 | `Docs/`, `CLAUDE.md` | 규약 |
| S2 | `Assets/Jeong/`, `Server/`, `Docs/Reviews/` | 규약 |
| S3 | `Docs/Reviews/` | 규약 |
| 통합 | 통합 명세의 `## 편집 허용 파일` 목록 | 규약 |

**역할 경계는 규약이다.** 기계가 막지 않는다(2026-09-17, 하네스 저장소의 `Docs/Harness/Harness_Thin.md`). 칩 첫 줄에 역할과 금지가 적히고, 세션은 그것을 지킨다.

**기계가 막는 것** (`permissions.deny`, 역할과 무관): 팀원 폴더(`Assets/Jiho/`·`Assets/Sleepyeon/`·`Assets/Yeonju/`), `Assets/Main/`, `Packages/`, `ProjectSettings/`, `UserSettings/` 의 텍스트 편집 — 이 저장소 `.claude/settings.json`. `.unity`·`.prefab`·`.meta` 텍스트 편집과 `.env`·`.pem` 읽기, 파괴적 git — `~/.claude/settings.json`. 기본 브랜치 커밋·푸시와 `.claude/guard.json` 의 `merge_deny` 경로가 섞인 PR 머지 — 훅 `git_guard.py`.

## 4. Claude 머지 허용 범위 (`~/.claude/CLAUDE.md` 6장 보충)

Claude 가 머지하는 PR 은 **`Assets/Jeong/`, `Server/`, `Docs/`, `CLAUDE.md` 만 바꾸는 PR** 로 한정한다. `Docs/`·`CLAUDE.md` 만 바꾸는 `docs/*` PR 은 승인 없이 PR 생성 직후 머지해도 된다.

팀원 폴더나 `Assets/Main/`·`Packages/`·`ProjectSettings/` 가 섞인 PR, 그리고 팀원이 올린 PR 은 **사용자가 에디터에서 확인하고 직접 머지한다.**

## 5. 문서 어디를 읽나

`Docs/` 는 수명으로 나뉜다 — 루트 번호 문서와 `Specs/` 는 **정본**(사실이 바뀌면 고친다), `Integration/`·`Reviews/` 는 **시점 기록**(고치지 않는다), 하네스 문서는 2026-09-17 에 하네스 저장소로 옮겼고 `Harness/` 에는 **안내문(`README.md`)과 팀원 CLI 가이드만** 남는다. 상세는 `Docs/README.md`.

| 알고 싶은 것 | 문서 |
|---|---|
| 프로젝트 한 장 요약, 현재 구현 상태 | `Docs/SUMMARY.md` |
| 사건·용의자·증거·심문 룰 (기획 정본) | `Docs/100_game_design.md` |
| 환경·폴더 소유권·통합 씬 구성·데이터 계약·코딩 규약·MCP 절차 | `Docs/201_common.md` |
| 심문 흐름·채팅·플레이어 (`Assets/Jeong`) | `Docs/202_interrogation.md` |
| 용의자 선택 UI·아이템 인벤토리 (`Assets/Jiho`) | `Docs/203_suspect_items.md` |
| 방별 인벤토리·수첩 (`Assets/Sleepyeon`) | `Docs/204_rooms_notebook.md` |
| 오디오·오프닝 연출 (`Assets/Yeonju`) | `Docs/205_audio_sequence.md` |
| **서버 API·세션 규칙·상태·에러 코드** | **`Docs/206_server.md`** |
| 용의자 AI 프롬프트 규칙 | `Docs/207_suspect_prompt_rules.md` |
| 발표(10/27)까지의 주차 계획·범위·담당 | `Docs/Planning/Plan_Presentation_2026-10-27.md` |
| 하네스 사용 설명서 — 사용자가 무엇을 하면 되나 (PDF) | 하네스 저장소의 `Docs/Harness/Harness_HowTo_2026-09-17.pdf` |
| 하네스 사용법 (5분, 세션용 요약·명령 치트시트) | 하네스 저장소의 `Docs/Harness/Harness_Guide.md` |
| 팀원이 다른 CLI 로 작업할 때 | `Docs/Harness/Teammate_CLI_Guide.md` |
| 하네스 설계 정본 (원칙·deny·훅·구멍) | 하네스 저장소의 `Docs/Harness/Harness_Thin.md` |
| **Jira 티켓 서식·필드 관례·에픽 목록** | **`Docs/Jira_Ticket_Format.md`** |
| **팀원이 현장 에셋을 받아 설치하는 법** | **`Docs/Teammate_Field_Assets.md`** |
| 모듈 구현 명세 (S2 입력) | `Docs/Specs/` |
| 통합 지시 (통합 세션 입력) | `Docs/Integration/` |
| 검증·구현 보고 | `Docs/Reviews/` |
| 브레인 세션 인계 | `Docs/Handoff/` |

## 6. 검증 도구

- 에디터 연결: MCP for Unity (user 범위 `UnityMCP`, `http://127.0.0.1:8080/mcp`). 여러 인스턴스가 붙으므로 `mcpforunity://instances` 를 읽고 `set_active_instance` 로 **CrimeScene** 지정. 절차는 `Docs/201_common.md` 7장
- 워크트리에는 에디터가 없다. 배치모드 컴파일로 대체: `Unity.exe -batchmode -quit -nographics -projectPath <워크트리> -logFile <로그>` 후 로그에서 `error CS` 검색
- 서버: `cd Server && npm test` (`node --test`)
