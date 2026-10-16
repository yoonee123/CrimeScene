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

**2026-10-06 예외**: 팀원 폴더도 **확인을 거치면 편집할 수 있다**(3-1절). 담당은 그대로이고, 기본은 여전히 "요청해서 그 사람이 고치는 것" 이다.

## 3. 역할별 편집 허용 경로

| 역할 | 편집 가능 | 강제 |
|---|---|---|
| 브레인 | `Docs/`, `CLAUDE.md` | 규약 |
| S2 | `Assets/Jeong/`, `Server/`, `Docs/Reviews/`, **팀원 폴더(확인 후, 3-1절)** | 규약 |
| S3 | `Docs/Reviews/` | 규약 |
| 통합 | 통합 명세의 `## 편집 허용 파일` 목록 | 규약 |

**역할 경계는 규약이다.** 기계가 막지 않는다(2026-09-17, 하네스 저장소의 `Docs/Harness/Harness_Thin.md`). 칩 첫 줄에 역할과 금지가 적히고, 세션은 그것을 지킨다.

**기계가 막는 것** (`permissions.deny`, 역할과 무관): `Assets/Main/`, `Assets/etc/`, `Packages/`, `ProjectSettings/`, `UserSettings/` 의 텍스트 편집 — 이 저장소 `.claude/settings.json`. **팀원 폴더는 2026-10-06 부터 `deny` 가 아니라 `ask` 다**(3-1절) — 막지 않고 매번 묻는다. `.unity`·`.prefab`·`.meta` 텍스트 편집과 `.env`·`.pem` 읽기, 파괴적 git — `~/.claude/settings.json`. 기본 브랜치 커밋·푸시와 `.claude/guard.json` 의 `merge_deny` 경로가 섞인 PR 머지 — 훅 `git_guard.py`.

## 3-1. 팀원 폴더 편집 (2026-10-06 사용자 허용)

정서윤이 맡은 범위가 커져서, **팀원 폴더도 확인을 거치면 편집할 수 있다.** 사용자 결정이다 — "내가 차지하고 있는 부분이 매우 크니까 팀원 폴더를 건들도록 하는데, 건들기 전에 확인만 거치는걸로".

**기계 쪽**: 저장소 `.claude/settings.json` 에서 팀원 폴더 셋(`Assets/Jiho/`·`Assets/Sleepyeon/`·`Assets/Yeonju/`)을 `deny` → **`ask`** 로 옮긴다. 막지 않고 편집할 때마다 사용자에게 묻는다. **설정 변경은 새 세션부터 적용된다**(홈 규약 7장).

**실제로 열리는 것은 스크립트다.** 홈 `~/.claude/settings.json` 이 `.unity`·`.prefab`·`.meta` 텍스트 편집을 **모든 경로에서** 막고 있다. 그래서 이 허용으로 손댈 수 있는 것은 팀원의 `.cs` 같은 텍스트 파일이고, 프리팹·씬은 그대로 막혀 있다 — 그쪽은 계속 에디터(통합 세션)로만 만진다.

**2026-10-16 사용자 결정 — 발표(10-27)까지는 아래 1~3 을 건너뛴다.** "시켜 봤자 못 고치니까 우리가 고치고", "알릴 필요도 없어, 그냥 우리가 수정하는 게 나아". 팀원 폴더·팀원 PR 의 결함은 **팀원에게 요청·알림 없이 통합·S2 가 직접 고친다.** 4(범위를 넘지 않는다)와 아래 "머지는 바뀌지 않는다"(사용자 직접 머지)·편집 때 권한 확인(`ask`)은 그대로다.

**지켜야 할 절차** — 허용됐다는 것이 "마음대로" 라는 뜻은 아니다. 1인 1폴더의 원래 목적은 **동시 편집 충돌 방지**였고, 확인 절차는 "팀원이 지금 그 파일을 만지고 있는지" 를 알려 주지 않는다.

1. **요청을 먼저 한다.** 그 팀원이 고치는 것이 기본이다. 직접 편집은 막혔거나 급할 때 쓴다
2. **고치기 전에 그 팀원에게 알린다.** 같은 파일을 동시에 만지면 서로의 변경이 사라진다
3. **고친 내용을 그 팀원 티켓에 남긴다.** 왜·어디를·무엇을. 그 사람이 나중에 보고 이해할 수 있어야 한다
4. **범위를 넘지 않는다.** 결함 하나를 고치러 들어갔으면 그것만 고치고 나온다. 리팩터링·정리를 끼워 넣지 않는다

**머지는 바뀌지 않는다.** `guard.json` 의 `merge_deny` 에 팀원 폴더가 그대로 있고, **팀원 폴더가 섞인 PR 은 계속 사용자가 머지한다**(4절). 편집은 확인 후 열고 머지는 사람이 보는, 두 겹 중 하나만 푼 것이다.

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
| **발표까지 남은 작업 체크리스트 (정본, 2026-10-13~)** | **`Docs/Planning/남은작업_2026-10-27.md`** |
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

## 7. 세션 운영 (2026-10-16 사용자 결정 — 발표 마감 동안)

돌고 있는 세션이 많고 브레인 교체가 잦아서 정했다. 홈 규약(`~/.claude/CLAUDE.md`)의 정식 반영은 하네스 저장소에서 한다 — 그 전에는 이 절이 이 저장소의 값이다.

- **보관 시점 — "VERIFIED 직후 보관" 을 허용한다**(홈 규약 4장 "세션 보관"). **S3 는 검증 통과·보고 PR 머지 직후**, **S2 는 통합이 그 코드 PR 을 머지할 때** 브레인이 보관한다. 확인 셋(돌고 있지 않음·산출물 푸시됨·커밋 안 된 파일 없음)은 그대로. 보관 뒤 재작업은 새 칩으로. 보관 승인은 묶어서 한 번에. 앱의 PR 머지 자동 보관 설정은 켜지 않는다(여러 PR 을 내는 통합 세션이 일하다 보관될 수 있다)
- **칩은 띄우자마자 분리(detach)한다** — 턴 종료 알림이 브레인 컨텍스트를 먹지 않게. 그래서 칩 첫 줄에 "끝날 때·사용자 답을 기다릴 때도 브레인에 한 줄 메시지" 를 넣는다. 사용자가 카드로 시작한 칩은 분리되지 않으므로 되도록 바로 띄운다(user_asked)
- **아주 작은 일은 묶는다** — 서로 다른 파일을 건드리는 작은 것(값·그림·몇 줄)만 S2 하나·S3 하나·통합 하나로. 작업 id 는 항목별
- **Jira 는 사용자가 요청할 때만 갱신한다**(홈 규약 4장 5단계 자동 동기화 중단). 새 작업의 티켓 만들기(작업 id 받기)는 계속한다. 정본 문서 반영은 통합 보고서 PR 에 넣고 브레인은 diff 확인·머지, 체크리스트(`Planning/남은작업_2026-10-27.md`)는 브레인
- **인계서는 짧게** — 사실은 체크리스트 한 곳, 인계서는 세션 표·다음 할 일만, 라운드 경계에서만 갱신
