# 프로젝트 문서 폴더 안내

「CrimeScene」— 1인칭 추리 게임(사무실·심문실 탐색 + AI 용의자 심문) 개발 문서 모음. 4인 팀, Unity 2022.3 / URP.

- **목적**: 팀원 간 기획·구조 공유 + 각자의 AI(코딩 에이전트)가 프로젝트를 파악할 수 있게 하는 것
- **원칙**: 문서에 근거 없는 코드 작성 금지. 구현 전 해당 분야 문서를 반드시 읽을 것
- 이 문서 묶음은 2026-09-09 에 **기존 코드·서버·씬을 역으로 정리**해 만들었다. 코드에 없는 기획(스토리 결말, 체포 조건 등)은 **⚠ 확인 필요** 로 표시했으니 팀이 확정하고 표시를 지울 것

## 저장소 구조 (2026-09-16 개편)

**규칙은 사용자 홈에, 이 프로젝트의 값은 저장소 루트에, 프로젝트 사실은 `Docs/` 에 둔다.** 같은 사실을 두 곳에 적으면 한쪽이 반드시 낡기 때문이다.

```
~/.claude/         ← 규칙   (모든 프로젝트 공통. 설치본 — 정본은 하네스 저장소)
CrimeScene/        ← 값과 코드
CrimeScene/Docs/   ← 프로젝트 사실
```

| 층 | 무엇이 있나 | 바뀌는 이유 |
|---|---|---|
| **`~/.claude/`** | 세션 하네스 규약, 훅 설정 (설치본 — 정본은 하네스 저장소 `github.com/yoonee123/claude-harness`, 로컬 `C:/Unity/Workspace/claude-harness`) | 일하는 방식이 바뀔 때 |
| **저장소 루트** | 담당 폴더·편집 경로·머지 범위 같은 **값** | 팀·경로가 바뀔 때 |
| **`Docs/`** | 기획·기술·명세·보고 | 코드가 바뀔 때 |

### 1. 사용자 홈 — 규칙이 사는 곳

2026-09-16 에 여기로 올렸다. 워크스페이스의 모든 프로젝트가 자동으로 읽고, **저장소에 `.claude/guard.json` 이 있을 때만 적용**되므로(2026-09-17 얇은 하네스, 옛 `harness.json` 은 폐기) 하네스가 없는 프로젝트는 영향을 받지 않는다.

| 경로 | 내용 |
|---|---|
| **`~/.claude/CLAUDE.md`** | 세션 하네스 규약(**설치본** — 정본은 하네스 저장소 `home/CLAUDE.md`). 7장 — 원칙 / 역할 / 병렬 / 워크플로 7단계 / 행동 / Git·PR / 훅. 프로젝트 이름도 경로도 나오지 않는다 |
| `~/.claude/settings.json` | 테마·자동 업데이트 등 개인 설정 |
| `~/.claude/skills/` | 사용자 스킬 |

홈은 **설치본**이다. 2026-09-17 에 하네스 전용 저장소로 승격을 마쳤다 — 정본은 하네스 저장소의 `home/`(규약 `home/CLAUDE.md`, 훅 `home/hooks/`)이고, 그 저장소의 `install.ps1` 이 홈에 설치한다. 안내는 `Harness/README.md`.

### 2. 저장소 루트

| 경로 | 내용 |
|---|---|
| **`CLAUDE.md`** | **프로젝트 바인딩만.** 담당 폴더, 역할별 편집 허용 경로, 머지 허용 범위, 문서 지도, 검증 도구 |
| `GEMINI.md` | 팀원이 Gemini CLI 로 붙을 때 읽는 규칙 |
| `.geminiignore` | 씬·프리팹·에셋을 CLI 가 못 읽게 차단 |
| `Assets/` | Unity 에셋. **1인 1폴더** — 담당표는 `CLAUDE.md` 2절 |
| `Server/` | Node 서버 (`206_server.md`) |
| `Docs/` | 프로젝트 문서 (아래 4절) |
| `.claude/` | 하네스 실행 파일 (아래 3절) |

### 3. `.claude/` — 이 프로젝트의 안전장치 값

훅 코드는 여기 없다. 2026-09-17 얇은 하네스 전환으로 훅은 사용자 홈 `~/.claude/hooks/` 의 `git_guard.py`·`task_guard.py` 둘이고(정본은 하네스 저장소 `home/hooks/`), 이 저장소에는 **값**만 둔다 (하네스 저장소의 `Docs/Harness/Harness_Thin.md`).

| 경로 | 내용 | git |
|---|---|---|
| **`settings.json`** | 프로젝트 `permissions.deny` — 팀원 폴더·`Assets/Main`·`Packages`·`ProjectSettings` 텍스트 편집 금지. `allow` 에 `gh pr merge`·EC2 ssh | 추적 |
| **`guard.json`** | `git_guard.py` 가 읽는 값 — 기본 브랜치, Claude 가 머지하면 안 되는 경로 목록 | 추적 |
| `settings.local.json` | 개인 덮어쓰기 (있다면) | 무시 |
| `worktrees/` | 병렬 세션의 작업 사본 | 무시 |

작업 상태 정본은 `.claude/` 가 아니라 **`.git/task_state.json`** 에 있다(`task_guard.py` 만 쓴다. 작업 트리는 stash·discard 대상이라 거기 두지 않는다 — 하네스 저장소의 `Docs/Harness/Harness_Thin.md` 8-1).

공통 deny(파괴적 git, `.env`·`.pem`, 씬·프리팹·meta 텍스트 편집)는 `~/.claude/settings.json` 에 있고 두 파일의 deny 는 합쳐진다.

`worktrees/` 는 Claude Code 가 자동으로 만든다. 위치를 바꿀 수 없어서, 쌓이는 문제는 위치가 아니라 **정리 절차**로 푼다 — 워크플로 7단계에서 통합 세션이 치운다.

### 4. `Docs/` — 수명으로 나눈다

**정본은 고치고, 시점 기록은 안 고친다.** 이 구분이 "이번 변경으로 무슨 문서를 고쳐야 하나"를 자동으로 답해 준다.

```
Docs/
  README.md  SUMMARY.md
  100_game_design.md            기획 정본
  201~207_*.md                  기술 정본
  Specs/                        모듈 명세 · S2 입력
  Planning/                     일정 · 범위 · 미팅
  Harness/                      안내문 + 팀원 CLI 가이드 (하네스 문서는 하네스 저장소로 이전)
  Integration/                  통합 지시 · 1회용
  Handoff/                      브레인 인계
  Reviews/                      검증 · 구현 보고 · 1회용
```

| 위치 | 성격 | 무엇이 들어가나 | 고치나 |
|---|---|---|---|
| **`100` / `201`~`207`** | 정본 | 사건·룰(100), 환경·소유권·통합 씬·데이터 계약·코딩 규약·MCP(201), 폴더별 기술(202~205), 서버 API(206), 프롬프트 규칙(207) | **O** |
| **`Specs/`** | 정본 | 모듈 구현 명세. **S2 세션이 이것만 입력으로 받는다** | **O** |
| **`Planning/`** | 날짜 문서 | 발표 계획, 미팅 브리핑, Jira 초안 | **O** |
| **`Harness/`** | 안내문 + 팀원 CLI 가이드 | `README.md`(하네스 문서를 하네스 저장소로 옮겼다는 안내), 팀원 CLI 가이드. 하네스 가이드·설계·명세·PDF 는 2026-09-17 하네스 저장소로 승격 완료 | **O** |
| **`Integration/`** | 시점 기록 | 통합 지시. **통합 세션이 이것만 입력으로 받는다** | X |
| **`Handoff/`** | 시점 기록 | 브레인 세션 교체 시 인계 요약 | X |
| **`Reviews/`** | 시점 기록 | S2 구현 보고, S3 검증, 통합 보고 | X |

`Integration/`·`Reviews/` 는 나중에 사실이 바뀌어도 고치지 않는다. **그때의 판단 근거로 남긴다.**

## 무엇을 쓸 때 어디에 두나

| 하려는 일 | 어디에 | 누가 |
|---|---|---|
| 일하는 방식 자체를 바꾼다 | **`~/.claude/CLAUDE.md`** | 브레인 |
| 담당·경로·머지 범위를 바꾼다 | 저장소 **`CLAUDE.md`** | 브레인 |
| 기능 하나를 새로 만든다 | **`Docs/Specs/<모듈>.md`** → S2 배포 | 브레인 |
| S2 결과를 메인에 넣는다 | **`Docs/Integration/Integration_<날짜>_<주제>.md`** | 브레인 → 통합 |
| 검증 결과를 남긴다 | **`Docs/Reviews/<날짜>_<역할>_<주제>.md`** | S2·S3·통합 |
| 일정·범위를 바꾼다 | **`Docs/Planning/`** | 브레인 |
| 코드가 바뀌어 사실이 달라졌다 | **`Docs/` 의 `100`·`201`~`207`** | 브레인 (워크플로 6단계) |
| 내 코드를 고친다 | **`Assets/Jeong/`** · **`Server/`** | S2 |
| 씬을 연결한다 | **`Assets/Main/Main_Scene.unity`** (에디터) | **통합만** |

역할별로 손댈 수 있는 경로와 git 권한은 `CLAUDE.md` 3절, 기계가 막는 것과 훅은 하네스 저장소의 `Docs/Harness/Harness_Thin.md`.

**누구도 건드리지 않는 것** — 팀원 폴더, `Packages/`, `ProjectSettings/`, `.env`, `.pem`, 그리고 `.unity`·`.prefab`·`.meta` 의 텍스트 편집.

## 문서 인덱스

| 파일 | 내용 | 담당 |
|---|---|---|
| `SUMMARY.md` | 프로젝트 한 장 요약 | 전원 |
| `Harness/Teammate_CLI_Guide.md` | **팀원용 CLI 가이드**(Gemini CLI 기준): 왜 1메시지에 토큰이 끝나는지(실측), `.geminiignore`·`GEMINI.md` 내용 전문, 지시 예시, 폴더·금지 사항, 브랜치·PR, 담당자별 첫 지시 템플릿, 체크리스트 | 전원 |
| `Harness/README.md` | **하네스 문서는 하네스 저장소로 옮겼다**(2026-09-17): 가이드·설계 정본·설명서 PDF 두 개와 생성기·옛 명세 세 개의 새 위치, 이 폴더에 남는 것, 팀원이 읽을 문서 | 정서윤 |
| `Planning/Plan_Presentation_2026-10-27.md` | **발표(10/27) 6주 개발 계획** (v6, 2026-09-16): 1주차를 팀 합의 범위 10건으로 축소: 씬 2개 고정(Login + Main_Scene, 구역은 프리팹 루트 토글), 증거 규칙(현장 획득 무제한·심문은 세션당 제출 1회), 엔딩 영상 2편, 시연 6분, 주차별 담당·완료 기준, 마일스톤 5개(9/21 심문 완결·10/5 관통 빌드·10/20 프리즈), 리스크 9건, 미팅 결정 기록과 남은 미결 4건 | 브레인 세션 |
| `Planning/Briefing_2026-09-15.md` | 팀 미팅 브리핑: 인물명 불일치 전수(DB 15건·클라이언트 8건), 프로필 대조표, 방 구분 5종 vs 4종과 코드 인용, 즉시 수정 6건, 합의 일정 | 브레인 세션 |
| `100_game_design.md` | 사건·용의자·증거·긴장도 룰 — 게임의 정답 정의 | 전원 (⚠ 다수) |
| `201_common.md` | **프로젝트 고정 사실 정본**: 환경·프로젝트 설정, 폴더 소유권, 통합 씬 구성, 공유 데이터 계약·DTO, 코딩 규약, Git 규칙, Unity MCP 검증 절차, 핵심 클래스 인덱스 | 통합(정서윤) |
| `202_interrogation.md` | 심문 흐름·채팅·용의자 애니메이션·플레이어 | 정서윤 (`Assets/Jeong`) |
| `203_suspect_items.md` | 용의자 선택 UI, 심문용 아이템 인벤토리 | 지호 (`Assets/Jiho`) |
| `204_rooms_notebook.md` | 방별 증거 인벤토리, 수첩, 조력자 대사, 문, 스톱워치, 커서 | 슬립연 (`Assets/Sleepyeon`) |
| `205_audio_sequence.md` | 오디오 매니저, 오프닝·전화 연출, 타자기 자막, 발소리 | 연주 (`Assets/Yeonju`) |
| `206_server.md` | Node 서버 API, DB 테이블, 긴장도·감정 산출 로직 | 서버 |
| `207_suspect_prompt_rules.md` | 용의자 AI 프롬프트 규칙 읽기용: 한 턴의 흐름, 시스템 프롬프트 7블록, 긴장도 밴드, 비밀 사다리·누설 확률표, 자백이 드문 이유, 조정 손잡이, FAQ | 브레인 세션 (규칙 정본은 100·Specs) |
| `Specs/Interrogation_Flow.md` | 심문 종료·복귀 + 채팅 용의자 전환 명세 (S2 라운드 1, PR #55 로 머지됨) | 브레인 세션 |
| `Integration/Integration_2026-09-09.md` | 라운드 1 통합 지시 (완료) | 브레인 세션 |
| `Handoff/Brain_Handoff_2026-09-09.md` | 브레인 세션 교체 시 인계 요약 (확정 사실·미완료 작업) | 브레인 세션 |
| `Handoff/Brain_Handoff_2026-09-11.md` | **최신 인계 요약** (라운드 1~4 완료, 심문 v2 진행 중, Jira MCP, 하네스 보류). 새 브레인은 이것만 읽는다 | 브레인 세션 |
| `Reviews/2026-09-08_S2_InterrogationFlow.md`, `Reviews/2026-09-08_S2_ChatManager.md` | 라운드 1 S2 구현 보고 (인스펙터 연결 메모 포함) | S2 |
| `Reviews/2026-09-08_S3_main_review.md` | main 정적 리뷰 (H1~H5, M1~M8). (d)(e)절의 코드 수정안은 불채택 — 다음 라운드 입력은 (a)~(c)절 | S3 |
| `Specs/Round2_SuspectBinding_UIFocus.md` | 라운드 2 명세: 감정 애니메이션 용의자 바인딩(H1), UIFocus 조작 차단 단일 소유(H2), 기립 전이. 8장에 브레인 검토 결과 | 브레인 세션 |
| `Integration/Integration_2026-09-10.md` | 라운드 2 통합 지시 (패치 적용, `suspectId` 5개 매핑, `CanvasMouseController` 재연결, 기립 전이, Play Mode) | 브레인 세션 |
| `Reviews/2026-09-10_S2_SuspectBinding.md`, `Reviews/2026-09-10_S2_UIFocus.md` | 라운드 2 S2 구현 보고 | S2 |
| `Reviews/2026-09-10_S3_round2_review.md` | 라운드 2 합본 컴파일·리뷰. 채택 권고 그대로 채택, 🟡 이월 B-2~B-7 | S3 |
| `Reviews/2026-09-10_Integration_round2.md` | 라운드 2 통합 보고 (인스펙터 연결, 기립 전이 관찰 로그, Play Mode 콘솔 원문, PR #60) | 통합 |
| `Specs/Round3_Cleanup.md` | 라운드 3 명세: 기립 미끄러짐(B-8) 수정 + 라운드 2 잔여 정리(B-2·3·4·6·7·9). Jeong 4개 파일, 씬 변경 없음 | 브레인 세션 |
| `Integration/Integration_2026-09-10_round3.md` | 라운드 3 통합 지시 (패치 적용, 씬 무변경, Play Mode 기립 측정, PR) | 브레인 세션 |
| `Reviews/2026-09-10_S2_Round3Cleanup.md` | 라운드 3 S2 구현 보고 | S2 |
| `Reviews/2026-09-10_S3_round3_review.md` | 라운드 3 컴파일·리뷰. 그대로 채택, 🟡 이월 b-2·b-6 | S3 |
| `Reviews/2026-09-10_Integration_round3.md` | 라운드 3 통합 보고 (기립 측정 2.316s, Play Mode 콘솔 원문, PR #62) | 통합 |
| `Specs/Round4_TensionReset.md` | 라운드 4 명세: 긴장도(심박수) 초기화 디버그 버튼. `POST /api/reset-tension` 호출, 현재 용의자만, 로컬 기록 삭제, 에디터·개발 빌드 전용 | 브레인 세션 |
| `Integration/Integration_2026-09-11_round4.md` | 라운드 4 통합 지시 (패치 적용, `InterPanel/ResetTensionButton` 씬 작업, Play Mode, PR) | 브레인 세션 |
| `Reviews/2026-09-11_S2_TensionReset.md` | 라운드 4 S2 구현 보고 | S2 |
| `Reviews/2026-09-11_S3_round4_review.md` | 라운드 4 컴파일(에디터·릴리스 조건)·리뷰. 그대로 채택, 🟡 이월 4건 | S3 |
| `Reviews/2026-09-11_Integration_round4.md` | 라운드 4 통합 보고 (씬 버튼 3건, Play Mode 시나리오 1~4, PR #65) | 통합 |
| `Reviews/2026-09-11_DB_Requests.md` | DB 담당 협의 사항: 증거 연관도 표·심문 상태 테이블 DDL 초안, 실데이터 불일치 8건(`fire extinguisher` 공백, room_id 5종 vs 4종, 인물명, `is_takeable` 부재 등), schema.sql 요청 | 브레인 세션 |
| `Specs/Interrogation_Engine_v2.md` | **심문 엔진 v2 명세**: 세션 2회·질문 N회, 압박 포인트 기반 점수(−10~+20), 증거 배율 공식, 비밀 사다리·주사위, 전체 대화 기록, LLM 1회 호출, 세션·지목 API, 라운드 분할(5-A/5-B/5-C/6/7) | 브레인 세션 |
| `Integration/Integration_2026-09-13_LoginPR75.md` | 지호 PR #75(로그인 씬) main 병합 충돌 해결 통합 지시: index.js v2 에 auth 라우터 이식, bcryptjs·jsonwebtoken 추가, Main_Scene 은 main 채택(잡음 확인 후), Logs 메타 제거, 머지는 사용자 | 브레인 세션 |
| `Specs/Round6a_NotebookToggle.md` | 라운드 6a 명세: 슬립연 수첩 UI 를 Main_Scene 에 넣고 Tab 으로 토글. `NotebookToggle.cs`(Jeong) 인터페이스, UIFocus 연동, 입력창 보호, ESC 임시 조치, 씬 작업, 검증 V1~V9, 슬립연 전달 사항 | 브레인 세션 |
| `Integration/Integration_2026-09-14_LoginRecoveryDeploy.md` | 고아 커밋 1ca7691(로그인 씬 UI 크기) 복구 PR + PR #75 EC2 배포 통합 지시. 편집 허용 파일 절 첫 적용 | 브레인 세션 |
| `Integration/Integration_2026-09-14_NotebookToggle.md` | 라운드 6a 통합 지시: S2 dd5da01·S3 2a0ebbe 채택, 슬립연 씬에서 수첩 캔버스 복사·조정(Panel 비활성, sortingOrder 10, EventSystem 삭제), NotebookToggle 연결, Inter_Manager ESC 차단 목록, V1~V9, 승인 후 머지, Jira 신규 티켓 | 브레인 세션 |
| `Integration/Integration_2026-09-14_HarnessA.md` | 하네스 A 통합 지시: S2 후속 4커밋 + S3 재검증 보고서, 편집 허용 파일, 훅 즉시 적용 시 역할 선언, permissions.allow 두 줄은 사용자 승인, 머지 후 세션 재시작 안내·R5/G11 실측·워크트리 정리 | 브레인 세션 |

## 읽는 순서

**사람 (팀원):**
1. `SUMMARY.md` — 전체 그림
2. `100_game_design.md` — 사건과 룰 (⚠ 항목 확정에 참여)
3. `201_common.md` — 공통 규약 (반드시 숙지)
4. 자기 담당 200번대 문서 + `206_server.md` 의 자기 API

**AI (코딩 에이전트):**
1. `~/.claude/CLAUDE.md`(세션 규칙 정본, 자동 적용) → 루트 `CLAUDE.md`(이 프로젝트의 바인딩) → `SUMMARY.md`(현재 상태) → `201_common.md`(프로젝트 사실). **세션 규칙은 사용자 홈에, 프로젝트 사실은 `Docs/` 에 있다**(2026-09-16 분리). 코드·환경·API 는 `201`·`206` 을 본다
2. 담당 기능 문서 (`202`~`206`)
3. 구현 세션(S2)은 `Specs/` 의 해당 명세만, 통합 세션은 `Integration/Integration_*.md` 만 입력으로 받는다 (`CLAUDE.md` 2~4장)
4. 새 브레인 세션은 `CLAUDE.md` 와 `Handoff/Brain_Handoff_*.md` 최신본만 읽고 시작한다

## 문서 규칙

- 기획·구조 변경 시 해당 문서를 수정하고, 아래 변경 이력에 한 줄 추가할 것
- 각 문서 하단의 "관련 문서" 링크를 따라가며 정황 파악
- 문서 안의 **⚠ 확인 필요** 표시는 제안·추정 상태 — 팀 확인 후 표시를 지울 것
- 남의 폴더 코드를 문서에서 언급할 수는 있지만, 코드 수정은 소유자에게 요청 (`201_common.md` 2장)
- 문서만 바꾸는 경우도 `docs/<주제>` 브랜치 → PR 로 올린다 (`CLAUDE.md` 6장). 브레인 세션이 문서를 커밋할 때는 자기 워크트리에서만 한다

## 변경 이력

| 날짜 | 변경 |
|---|---|
| 2026-09-17 | **하네스 문서를 하네스 저장소(`github.com/yoonee123/claude-harness`)로 이전** (UNITY-217). `Harness/` 의 9개 파일 삭제, 안내문 `Harness/README.md` 신설, `CLAUDE.md`·이 문서·`SUMMARY.md`·`Specs/Task_Guard*.md` 의 참조 수정. 보고 `Reviews/2026-09-17_Integration_HarnessRepo.md` |
| 2026-09-11 | **심문 규칙 v2 확정** (`100_game_design.md` 5장): 세션 2회·질문 N회·압박 포인트·증거 배율·비밀 사다리·100 이벤트 없음·지목 1회. 서버 재작성 명세 `Specs/Interrogation_Engine_v2.md`. 라운드 5 초안(질문 상한 60·증거 고정 +20)은 폐기 |
| 2026-09-11 | 서버 심문 로직 분석(질문 6번이면 100, keyItems 불일치로 장심사는 유효 증거 0, 같은 증거 반복 +20, 100 이후 상태 없음, 무상태 대화). 서버는 정서윤 담당으로 확인 |
| 2026-09-11 | **라운드 4 통합 완료, PR #65 머지 대기** (`Reviews/2026-09-11_Integration_round4.md`). 긴장도 초기화 디버그 버튼 동작 확인(BPM 157 → 72, 이후 tension 25). 버튼 폭 300px 로 확장(라벨 길이) — 폭 통일 원하면 라벨 축약은 사용자 판단. 다음 주제: 하네스 |
| 2026-09-11 | 라운드 4 S2 구현·S3 검증 통과 → 통합 지시 (`Integration/Integration_2026-09-11_round4.md`) |
| 2026-09-11 | 라운드 3 머지 완료 (PR #62·#63). 라운드 4 명세 확정 (`Specs/Round4_TensionReset.md`): 긴장도 초기화 디버그 버튼. 다음 주제 하네스(`AGENTS.md` + 공용 훅 + Gemini CLI 설정) |
| 2026-09-11 | **라운드 3 통합 완료, PR #62 머지 대기** (`Reviews/2026-09-10_Integration_round3.md`). 기립 미끄러짐 해소(걷기 시작 2.316s), 커서 단일 소유 완성. 남은 🟡 b-2·b-6·B-5 는 다음 정리 라운드. 다음 주제: 하네스 구성 |
| 2026-09-10 | 라운드 3 S2 구현·S3 검증 통과 → 통합 지시 (`Integration/Integration_2026-09-10_round3.md`). PR #59·#60 머지 완료. 라운드 3 명세는 #59 머지 뒤 커밋돼 이 PR 로 다시 올림 |
| 2026-09-10 | 라운드 3 명세 확정 (`Specs/Round3_Cleanup.md`): B-8 기립 미끄러짐 최우선 + 잔여 정리. 다음 주제는 하네스 구성 (사용자 확정) |
| 2026-09-10 | **라운드 2 통합 완료, PR #60 머지 대기** (`Reviews/2026-09-10_Integration_round2.md`). 기립 미끄러짐(B-8)은 라운드 3 첫 항목. `CLAUDE.md` 6-3·`202` 를 라운드 2 API 로 갱신 |
| 2026-09-10 | 라운드 2 (S3 H1 감정 애니메이션 바인딩, H2 UIFocus) 명세 확정 → S2 2개 구현 → S3 합본 검증 통과 → 통합 지시 (`Integration/Integration_2026-09-10.md`). 씬 파싱으로 `SuspectEntrance` 가 모델 오브젝트에 붙어 있음을 확인해 `suspectId` 인스펙터 입력을 필수로 정정 |
| 2026-09-09 | **문서 폴더 신설.** 코드·서버·Main_Scene 을 역분석해 README/SUMMARY/100/201~206 작성. 해커톤 프로젝트(뜻밖의난관)의 문서 체계를 그대로 적용 |
| 2026-09-09 | 세션 유형에 `[통합]` 추가, 브레인은 기획·문서 전용으로 재정의, Git·PR 규칙 확정 (`CLAUDE.md` 2장·6-6, PR #56·#57). 브레인 인계 요약 `Handoff/Brain_Handoff_2026-09-09.md` 신설 |
| 2026-09-09 | **PR #55 머지**: 심문 종료·복귀(닫기 버튼) + 채팅 용의자 전환이 `Main_Scene` 에 통합됨 (`202_interrogation.md` 5장). ESC 종료 미사용, 종료 시 대화 유지 결정 |
| 2026-09-09 | GitHub `main` 브랜치 Ruleset 적용: 저장소 소유자만 main 갱신(직접 푸시·PR 머지) 가능, 나머지는 브랜치 + PR (`201_common.md` 6장) |
| 2026-09-08 | S2 라운드 1 (심문 종료·복귀, 채팅 용의자 전환) 구현·S3 리뷰 완료 (`Reviews/2026-09-08_*.md`) |
| 2026-09-08 | Unity MCP 패키지가 `Packages/manifest.json` 에 커밋됨 (`201_common.md` 7장) |
