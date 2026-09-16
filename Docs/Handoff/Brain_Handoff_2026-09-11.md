# 브레인 세션 인계 요약 (2026-09-11)

- 작성: `[브레인] CrimeScene` (2026-09-09 개시 → 2026-09-11 Jira MCP 연결을 위해 교체, 라운드 5·6a·로그인·하네스 A 통합까지 반영, 2026-09-14 마감)
- 대상: 새 `[브레인] CrimeScene` 세션. **이 문서와 `CLAUDE.md` 만 읽고 시작한다.** 이전 대화는 가져오지 않는다. 문서 지도는 `Docs/README.md`. Jira 티켓 초안은 `Planning/Jira_Sprint_Draft_2026-09-11.md`.
- 이전 인계: `Brain_Handoff_2026-09-09.md` (라운드 1 시점, 역사 참고용).

---

## 1. 확정된 사실

| # | 사실 |
|---|---|
| 1 | 세션 구성 `[브레인]`(기획·명세·배포·검토, 문서만 커밋) / `[S2 <모듈>]`(워크트리 구현, 칩으로 배포) / `[S3 검증]`(칩) / `[통합]`(메인 트리, Unity·MCP, 코드 PR). 통합 세션은 칩이 아니라 **기존 `CrimeScene 통합 세션` 에 메시지를 붙여 넣어** 쓴다 (칩은 항상 워크트리를 만들므로). |
| 2 | Git: 브랜치 → PR → 머지. **머지 규칙 2026-09-11 개정 (CLAUDE.md 6-6, PR #69)**: 사용자 담당 범위(`Assets/Jeong`, `Server`, `Docs`, `CLAUDE.md`)만 바꾸는 PR 은 통합(또는 docs) 세션이 검증 결과를 보고 → 사용자가 채팅에서 "머지" 승인(PR 당 1회) → `gh pr merge <n> --merge --delete-branch --admin`(룰셋 Restrict updates 로 모든 머지가 소유자 bypass 라 gh 가 사전 차단하므로 `--admin` 필수, PR #73). `docs/*` PR 은 승인 없이 바로 머지 가능. 푸시 직후 머지는 'Base branch was modified' 일시 오류가 날 수 있어 재시도. 팀원 폴더·`Assets/Main`·`Packages`·`ProjectSettings` 가 섞인 PR 과 팀원 PR 은 사용자가 직접 머지. 브레인은 `docs/<주제>` 워크트리에서만 커밋. 문서 브랜치에 커밋을 더 올리기 전에 `gh pr view` 로 머지 여부 확인. auto 모드 분류기가 `gh pr merge` 를 막으면 `.claude/settings.json` `permissions.allow` 에 `Bash(gh pr merge:*)` 추가를 제안한다. |
| 3 | 라운드 1~5 머지 완료: #55 심문 종료·복귀 / #60 감정 애니메이션 바인딩·UIFocus / #62 기립 미끄러짐·정리 / #65 긴장도 초기화 디버그 버튼 / **#68 심문 엔진 v2 서버** (`.gitignore`, `Server/` 12개, 보고서 5개). 문서 PR #58·#59·#61·#63·#64·#66·#67·#69 머지. origin/main `69f4ff9`. 메인 트리 깨끗함. |
| 4 | **심문 규칙 v2 확정** (`100_game_design.md` 5장): 세션 2회·질문 8회, 압박 포인트 점수 −10~+20 과 세션 바닥, 증거 배율 공식(용의자당 2회, 재제출 금지), 비밀 사다리 + 서버 주사위, 100 이벤트 없음, 심박수만 노출(62~145), 지목 1회(전원 세션 소진 후), 전체 대화 기록, LLM 1회 호출. 명세 `Specs/Interrogation_Engine_v2.md`. 수치 N1~N6 기본값, 배포 **pm2**. |
| 5 | **서버 v2 배포 완료 (2026-09-11, 통합 세션이 SSH 로 직접 수행)**: EC2 `ubuntu@15.165.65.99`, 저장소 `/home/ubuntu/CrimeScene`, pm2 앱 `crime-server`(fork, cwd `Server/`, 진입 `server.js`), Node 22, `Server/.env` 에 `GEMINI_API_KEY`·`PORT`·`DB_*`. 배포 전 EC2 `index.js` 는 미커밋 v1 중간본이었음(백업 후 교체, 백업 삭제). 실제 Gemini 세션 정상. DB `interrogation_log.chat_count` 5행 0 초기화 완료. EC2 홈의 정체 불명 `/home/ubuntu/index.js` 는 손대지 않음. 서버(`Server/`)는 정서윤 담당, DB 는 한지호(Jira UNITY-195 기준) — 협의 문서 `Reviews/2026-09-11_DB_Requests.md`. |
| 6 | 팀원은 **Gemini CLI** 사용. 하네스는 도구 중립(`AGENTS.md` + 공용 Python 훅 + 커밋된 `.gemini/settings.json`(`context.fileName`, hooks, `mcpServers.httpUrl`))으로 설계하기로 함. 각 파트 문서(`20x`)는 담당자가 직접 관리. 하네스 명세는 **보류 중** (라운드 5 이후). |
| 7 | **Jira 연동 완료 (2026-09-11)**: Atlassian MCP 인증됨(user 범위, `claude mcp list` Connected; 세션 시작 시 연결되므로 새 세션에서만 도구가 잡힘). 프로젝트 **UNITY** ("5조", cloudId `87200a0e-df0d-4b2a-abc4-7395dc70d97b`), 스프린트 "스프린트" ID 336 (09-07~09-14, future — 시작은 사용자). 기존 관례: 타입 **작업(Task)**, 에픽 연결(심문 UNITY-84 / 시스템·백엔드 UNITY-82 / 기획 UNITY-81 / UI UNITY-136 / 기본 시스템 UNITY-98), 하위 작업 안 씀, 설명 구조 "개요 → [상세 설명 및 요구사항] → [수행 가이드 (Tip)] → [최종 완료 조건 (Definition of Done)]", 우선순위·SP 입력. 생성 티켓 **UNITY-192~200** (`Planning/Jira_Sprint_Draft_2026-09-11.md` 생성 결과 절). MCP 에 이슈 삭제 기능 없음. `mcp__atlassian__transitionJiraIssue` 가 auto 모드 분류기에 간헐적으로 막힘 → 허용 목록 추가 제안. 팀원 계정 4명(정서윤·한지호·김서연·채연주) 조회됨. |
| 8 | Unity MCP: Windows Smart App Control 이 `uv.exe` 를 막아 사용자가 서버를 직접 켠다. 브레인은 MCP 가 필요 없다. |
| 9 | 이월 결함·관찰: Jeong 🟡 b-2(기립 폴백 오발동 저확률), b-6(`Inter_Manager` 비활성 시 플래그 잔존), r4-1~r4-3(초기화 중 전송 경합, 실패 로그 메시지, 공백 ID). **서버 v2 S3 이월**: F4 조작 방지 키워드 과광범위(`suspects.js` 한 글자 키워드, 기획 데이터), F5 대사 90자 미강제(실제 왕복 길이 분포 보고 결정), F6 `suspects.js` 추론 문구 표(기획 검토), F7 클라이언트 6장 후속. **통합 Play Mode 관찰**: (a) 재선택 시 클라이언트 초기 BPM 이 로컬값(68)이라 서버 tension 미반영, (b) 슬롯 "N번 심문" 텍스트는 씬 시작 시 1회만 갱신(Jiho), (c) 9번째 chat 의 409 를 통신 실패로 취급(`[통신 에러]` LogError 1건) → 응답 코드 구분 필요. Animator `EmotionIndex` 는 Float (GetInteger 로 읽으면 경고). 팀 전달: Sleepyeon `CanvasMouseController`→`UIFocus` 이관·`MouseInteractor1.cs` 파일명, Jiho `fire extinguisher` 아이콘·`OnEvidenceJudged` 구독·`SuspectManager` 409 처리. |

## 2. 진행 중 · 다음 작업 (우선순위순)

**0. 2026-09-14 상태 (하루 마감).**
- **하네스 A 통합 완료**: PR #91(훅, 9f3a72e)·#92(통합 보고서). 메인 트리 `.claude/settings.json`·`harness.json`·`hooks/` 가 있으므로 **모든 세션에 훅이 적용된다.** 새 세션은 첫 메시지 접두어로 선언되고, 훅 통합 전에 열린 세션은 `.claude/.session` 을 `python -c` 로 만든 뒤 `python .claude/hooks/role.py <역할>`. 사용법 `CLAUDE.md` 6-8, `Docs/Harness/Harness_Guide.md`. **사용자 할 일**: `.claude/settings.json` `permissions.allow` 에 `Bash(ssh crimescene-ec2 *)`·`Bash(ssh ubuntu@15.165.65.99 *)` 두 줄 직접 추가(세션들의 분류기가 권한 편집을 거부, 브레인이 대신 넣지 않음). 재시작 세션에서 확인할 것: R4 브레인 칩 배포 통과, SessionStart 문구, 재선언 exit 2 표시(통합 보고서 4장 1·5·7).
- **이월(명세 12-7 에 추가할 것)**: Y-1 `cp`·`scp` 원본 `.pem`, Y-2 `sftp`·`rsync`·`plink`, **Y-3** 브레인이 메인 트리에서 `git pull` 이 통과함(G7 은 checkout/merge 만 → `pull` 추가), **Y-4** 한 명령에서 `git worktree add … && cd <새 워크트리> && git commit` 을 하면 판정 시점에 폴더가 없어 메인 트리로 보고 G3 차단, `gh pr merge "$N"` 처럼 번호가 변수면 G6 차단(브레인 첫 실전, 2026-09-14) → 브레인은 워크트리 생성·커밋·머지를 **명령 세 개로 나누고 PR 번호는 문자열로** 쓴다(가이드 반영). 훅은 `git worktree add <경로>` 조각 이후의 `cd <경로>` 를 새 트리로 인정하도록 개선 후보. **Y-5** 역할 파일이 트리별(`<cwd 트리>/.claude/.role`)이라 브레인이 새 docs 워크트리에 들어갈 때마다 미선언이 된다(G7 차단 실측) → 워크트리마다 `.session`+`role.py brain` 을 다시 해야 한다. 개선 후보: 역할을 세션 시작 트리(`CLAUDE_PROJECT_DIR`)의 `.role` 에서도 찾되 세션 ID 가 같을 때만 인정.
- **라운드 6a 수첩 Tab 토글 완료**: PR #87(dd5faff)·#88. 슬립연 전달 표 `Reviews/2026-09-14_Integration_NotebookToggle.md` 5장(프리팹 갱신, 메모 입력창 레거시 InputField 7개, ESC 플래그). 사용자 수동 확인은 Tab 열기만 명시됨.
- **로그인(PR #75) 라운드 완료**: 충돌 해결·머지·EC2 배포(JWT_SECRET 추가)·고아 커밋 복구 PR #81 머지. 미완: `users` 테이블 DDL(지호), `Login.unity` 빌드 씬 목록.
- **Jira**: `[브레인] Jira 관리 세션 2` 칩(task_c2cb990d)이 밀린 반영 5건(UNITY-200 완료, UNITY-198 진행 중+A 완료 코멘트, 로그인 완료, 수첩 신규 티켓, 스프린트 현황)을 처리한다. 회신 키를 로그인 보고서 8장·수첩 보고서 6장에 브레인이 옮긴다.
- **409 원인 확정**: 라운드 4 초기화 버튼이 v2 `reset`(세션 포함 전체 초기화)을 불러 이후 채팅 409. 라운드 6 결정 항목(권고 (a) 클라이언트가 초기화 후 start 재호출).
- SSH: 사용자 `~/.ssh/config` 별칭 `crimescene-ec2`(키는 `C:\Unity\Docs\` 아래, 저장소 밖). EC2 SG 22 소스는 배포 문제 생기면 점검(사용자 결정).
- 워크트리: `gifted-noether`(Jira 세션 2 사용 중), `agitated-hamilton`·`angry-bouman`·`lucid-lumiere`(내용 main 반영, 세션 보관됨 → 제거 가능), 빈 폴더 `beautiful-cerf`·`bold-lamport`·`hopeful-knuth`(앱 재시작 후 삭제).

1. **라운드 6 클라이언트 v2 대응 명세** (Jira UNITY-196, `Interrogation_Engine_v2.md` 6장 + 이월 F7 + 관찰 a·b·c). 브레인이 `Specs/Round6_ClientV2.md` 초안을 쓰고 사용자 확정 후 S2 배포. 범위(Jeong): `ChatManager` 응답 신규 필드(`questions_left`, `evidence_left`, `leaked`, `session_active`, `evidenceRejected`) 파싱, 409 를 통신 실패와 구분해 "질문 소진" 안내, 서버 `bpm` 을 `Inter_UI` 에 전달, `ResetTension` 응답의 `tension` 사용(로컬 `DefaultTension` 10 제거), 증거 첨부 시 `message` 를 순수 텍스트로; `Inter_UI` 남은 질문·증거 카운터, 누설 턴 스파이크; `Inter_Manager` 닫기 시 `POST /api/interrogation/end`. 전달(Jiho): `SuspectManager` start 응답 대기·409 시 버튼 비활성, 슬롯 "N번 심문" 재조회. ⚠ Stopwatch 를 세션 타이머로 쓸지는 미정.
2. **압박 포인트·비밀 사다리 확정** (UNITY-193): S2 보고서 4장 표를 사용자가 다듬고, F4 한 글자 키워드·F6 추론 문구도 함께 검토. 확정값을 `Server/data/suspects.js` 로 반영하는 것은 통합 세션 몫(서버 PR).
3. **증거 연관도 표 확정** (UNITY-194) → `EVIDENCE_TIERS` → DB `evidence_relevance` (UNITY-195, 한지호). B-2 방 정본·B-3 인물명은 UNITY-199 협의.
4. **문서 갱신** (UNITY-197): `206_server.md` 를 v2 API 로, `202` 알려진 문제 표(F4~F7·관찰 a·b·c), README 이력. docs 세션 하나로 처리 가능.
5. 지목·엔딩 7장 (D4 기획 후): `/api/accuse` 는 서버에 있음. UI·연출은 팀 기획.
6. 하네스 명세 `Specs/Harness.md` (UNITY-198, 사용자 진행 신호 후). 팀원 Gemini CLI 버전·OS 확인 필요.
7. **Jira 상태 정리**: Jira 세션이 분류기에 막혀 못 바꾼 4건은 사용자가 직접: UNITY-192 → 완료, UNITY-65 → 완료, UNITY-136 → 진행 중, UNITY-72 → 진행 중. 추가로 배포가 끝났으므로 **UNITY-200 → 완료** 로 전환. 근거 문서가 없어 손대지 않은 티켓 목록은 Jira 세션 보고 참조(UNITY-71 엔딩 판정·97 시간 종료 전환·144 로그 수집 API 는 문서상 미구현).
8. 정리: 워크트리 `gifted-noether-b39305`(S2 하네스A, 통합 전까지 유지), `lucid-lumiere-6b5a83`(S3 하네스A 보고서 미커밋, 통합 시 보고서를 브랜치로 옮긴 뒤 제거), `angry-bouman-25dcc4`(Jira 세션, 변경 없음, 세션 보관 시 제거). 라운드 2 `CrimeScene 통합 세션` 은 보관 처리됨.

## 3. 새 세션 첫 메시지 (그대로 붙여 넣기)

```
역할: [브레인] CrimeScene 오케스트레이션 세션. 기획·명세·세션 배포·검토만 한다. 코드·씬은 읽기만 하고 수정·병합·커밋하지 않는다 (CLAUDE.md 2장·6-6). 문서는 docs/<주제> 워크트리에서만 커밋하고, 푸시 전에 해당 PR 머지 여부를 확인한다.
먼저 C:\Unity\Workspace\CrimeScene\CLAUDE.md 와 Docs\Specs\Brain_Handoff_2026-09-11.md 를 읽는다.
첫 작업: (1) 훅이 켜져 있으니 `python .claude/hooks/role.py status` 로 이 세션의 역할 선언을 확인하고, 첫 칩 배포에서 R4 가 통과하는지 본다. (2) 인계 2절 1번 라운드 6 클라이언트 v2 대응 명세 초안(Specs/Round6_ClientV2.md)을 쓴다 — 409/초기화 버튼 결정(a안 권고), escapeBlockingPanels 다른 패널 등록, 6장 항목 전부 — 내게 확정을 받는다. (3) Jira 관리 세션 2 의 회신을 보고서에 옮긴다. 브레인은 워크트리 생성·커밋·머지를 세 명령으로 나누고 PR 번호는 문자열로 쓴다(Y-4).
```
