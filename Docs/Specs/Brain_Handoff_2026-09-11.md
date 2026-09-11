# 브레인 세션 인계 요약 (2026-09-11)

- 작성: `[브레인] CrimeScene` (2026-09-09 개시, 라운드 1~4 완료 후 Jira MCP 연결을 위해 교체)
- 대상: 새 `[브레인] CrimeScene` 세션. **이 문서와 `CLAUDE.md` 만 읽고 시작한다.** 이전 대화는 가져오지 않는다. 문서 지도는 `Docs/README.md`. Jira 티켓 초안은 `Specs/Jira_Sprint_Draft_2026-09-11.md`.
- 이전 인계: `Brain_Handoff_2026-09-09.md` (라운드 1 시점, 역사 참고용).

---

## 1. 확정된 사실

| # | 사실 |
|---|---|
| 1 | 세션 구성 `[브레인]`(기획·명세·배포·검토, 문서만 커밋) / `[S2 <모듈>]`(워크트리 구현, 칩으로 배포) / `[S3 검증]`(칩) / `[통합]`(메인 트리, Unity·MCP, 코드 PR). 통합 세션은 칩이 아니라 **기존 `CrimeScene 통합 세션` 에 메시지를 붙여 넣어** 쓴다 (칩은 항상 워크트리를 만들므로). |
| 2 | Git: 브랜치 → PR → 사용자 머지. 브레인은 `docs/<주제>` 워크트리에서만 커밋. **문서 브랜치에 커밋을 더 올리기 전에 `gh pr view` 로 머지 여부를 확인**한다(#64 머지 후 올린 커밋이 유실된 사례 → #66 으로 복구). 사용자는 PR 을 빨리 머지한다. |
| 3 | 라운드 1~4 머지 완료: #55 심문 종료·복귀 / #60 감정 애니메이션 바인딩·UIFocus / #62 기립 미끄러짐·정리 / #65 긴장도 초기화 디버그 버튼. 문서 PR #58·#59·#61·#63·#64·#66 머지. origin/main `b82eb0f`. |
| 4 | **심문 규칙 v2 확정** (`100_game_design.md` 5장): 세션 2회·질문 8회, 압박 포인트 점수 −10~+20 과 세션 바닥, 증거 배율 공식(용의자당 2회, 재제출 금지), 비밀 사다리 + 서버 주사위, 100 이벤트 없음, 심박수만 노출(62~145), 지목 1회(전원 세션 소진 후), 전체 대화 기록, LLM 1회 호출. 명세 `Specs/Interrogation_Engine_v2.md`. 수치 N1~N6 기본값, 배포 **pm2**. |
| 5 | 서버(`Server/`)는 정서윤 담당. DB 는 별도 담당자 — 협의 문서 `Reviews/2026-09-11_DB_Requests.md` 를 파일로 전달했음. 배포 서버 응답에 `is_takeable` 이 없어 **배포본이 저장소보다 오래됐을 가능성** — 5-C 통합 전 diff 필수. |
| 6 | 팀원은 **Gemini CLI** 사용. 하네스는 도구 중립(`AGENTS.md` + 공용 Python 훅 + 커밋된 `.gemini/settings.json`(`context.fileName`, hooks, `mcpServers.httpUrl`))으로 설계하기로 함. 각 파트 문서(`20x`)는 담당자가 직접 관리. 하네스 명세는 **보류 중** (라운드 5 이후). |
| 7 | Jira: 사용자가 Atlassian Rovo MCP 를 연결했다(`https://mcp.atlassian.com/v2/mcp`, user 범위). 새 세션에서 `mcp__atlassian__*` 도구로 이슈 생성 가능. 스프린트 티켓 8개 초안은 사용자에게 CSV 로 전달됨 (2장 6번). |
| 8 | Unity MCP: Windows Smart App Control 이 `uv.exe` 를 막아 사용자가 서버를 직접 켠다. 브레인은 MCP 가 필요 없다. |
| 9 | 이월 결함: Jeong 🟡 b-2(기립 폴백 오발동 저확률), b-6(`Inter_Manager` 비활성 시 플래그 잔존), r4-1~r4-3(초기화 중 전송 경합, 실패 로그 메시지, 공백 ID). 팀 전달: Sleepyeon `CanvasMouseController`→`UIFocus` 이관·`MouseInteractor1.cs` 파일명, Jiho `fire extinguisher` 아이콘·`OnEvidenceJudged` 구독, 서버 빈 `suspect_id` 400(v2 에 포함). |

## 2. 진행 중 · 다음 작업 (우선순위순)

1. **`[S2 심문엔진v2]` 완료 → `[S3 검증]` 완료(조건부 채택) → `[S2 심문엔진v2 후속]` 칩 배포됨** (2026-09-11). S2 워크트리 `.claude/worktrees/nice-dijkstra-37703a` (미커밋: `Server/index.js` 재작성, `lib/tension.js·state.js·prompt.js`, `data/suspects.js`, `test/` 5개, `package.json`, `.gitignore`; 보고서 `Docs/Reviews/2026-09-11_S2_InterrogationEngineV2.md`·`…_S3Handoff.md`). S3 보고서는 **S3 워크트리** `.claude/worktrees/bold-bohr-52fb66/Docs/Reviews/2026-09-11_S3_InterrogationEngineV2.md` (S2 코드는 줄바꿈 외 무변경으로 복사됨. 통합 시 이 보고서를 메인 트리로 복사). S3 결과: 명세·API·클라이언트 호환 일치, `npm test` 51/51. 결함 🔴 F1 pm2 fork 모드에서 `index.js:495` `isMain` 가드가 false 라 서버 미기동 / 🟠 F2 `lib/state.js` `update` 동시 호출 시 갱신 유실 / 🟡 F3 `reset-tension` 이 DB `chat_count` 미동기화 / 🟡 F4 조작 방지 키워드 과광범위(기획 데이터) / 🟡 F5 대사 90자 미강제 / 🟡 F6 데이터 추론 문구 표(기획 검토) / 🟡 F7 클라이언트 6장 후속. **브레인 결정**: F1+F2+F3 을 한 S2 후속 세션에서 수정 (F1 은 `Server/server.js` 진입 파일 분리 + `index.js` 가드 유지 + `npm start`; F2 는 읽기-수정-저장-교체를 `writeQueue` 로 직렬화 + 회귀 테스트 3개; F3 은 `syncChatCount(id,0)` + 테스트 1개). 칩 `task_f840ec48`, 보고서 예정 `nice-dijkstra-37703a/Docs/Reviews/2026-09-11_S2_InterrogationEngineV2_Fix.md`. **다음**: 후속 보고 → `[S3 재검증]` 칩(`npm test`, pm2 방식 기동 재현, F2 회귀) → 통합 명세 `Specs/Integration_<날짜>_v2.md` (S3 보고서 (c) 체크리스트 8개를 그대로 옮긴다: 로컬 `.env` Gemini 왕복 5명 × 1세션, EC2 `pm2 list`·`index.js` diff, pm2 는 `server.js` 로 재등록, `Server/data/` 권한, DB `chat_count` 0 초기화, Main_Scene 무수정 동작, Node 18+, `NODE_ENV`) → 통합 세션에 붙여 넣기.
2. S2 보고서의 **5명 압박 포인트·비밀 사다리 초안**을 사용자가 다듬는 단계가 있다. 브레인이 보고서에서 표를 뽑아 사용자에게 보여 주고 확정값을 `Server/data/suspects.js` 로 되돌린다(통합 세션 몫).
3. **증거 연관도 표 확정**(사용자 기획) → 서버 상수 → DB `evidence_relevance` (DB 담당).
4. 라운드 6 **클라이언트 v2 대응** 명세 (`Interrogation_Engine_v2.md` 6장): ChatManager 새 필드·409·서버 bpm, Inter_UI 카운터·스파이크, Inter_Manager `session/end`. Jiho `SuspectManager` 409 는 전달.
5. 문서 갱신: `206_server.md` 를 v2 로, `202` 알려진 문제 표, README 이력.
6. **Jira 티켓 8개 생성** (새 세션의 첫 실무): 서버 v2 구현 8 / 검증·통합·배포 5 / 압박 포인트·사다리 확정 3 / 증거 연관도 표 2 / DB 정리 3(DB 담당) / 클라이언트 v2 5 / 문서 2 / 하네스 명세 3. 생성 전 프로젝트 키·스프린트·이슈 타입을 확인하고 사용자 승인 후 만든다.
7. 하네스 명세 `Docs/Specs/Harness.md` (사용자 진행 신호 후). 팀원 Gemini CLI 버전·OS 확인 필요.
8. 워크트리 정리: `docs-round4`(머지됨, 브레인이 제거 가능), `heuristic-satoshi`·`peaceful-curie`(라운드 4, 통합 세션이 사용자 확인 후 제거). S2 v2 워크트리는 통합 전까지 유지.

## 3. 새 세션 첫 메시지 (그대로 붙여 넣기)

```
역할: [브레인] CrimeScene 오케스트레이션 세션. 기획·명세·세션 배포·검토만 한다. 코드·씬은 읽기만 하고 수정·병합·커밋하지 않는다 (CLAUDE.md 2장·6-6). 문서는 docs/<주제> 워크트리에서만 커밋하고, 푸시 전에 해당 PR 머지 여부를 확인한다.
먼저 C:\Unity\Workspace\CrimeScene\CLAUDE.md 와 Docs\Specs\Brain_Handoff_2026-09-11.md 를 읽는다.
첫 작업: (1) Atlassian MCP 인증은 끝났다(2026-09-11, `claude mcp list` 에서 Connected). `mcp__atlassian__*` 도구가 잡히는지 확인하고 프로젝트 키·활성 스프린트·이슈 타입을 조회한 뒤, `Docs/Specs/Jira_Sprint_Draft_2026-09-11.md` 의 티켓 8개 초안(⚠ 2건 포함)을 내게 보여 주고 승인 후 생성. (2) [S2 심문엔진v2 후속] 칩(task_f840ec48)의 보고가 오면 diff 를 검토하고 [S3 재검증] 칩을 배포한다. 재검증 통과 후 통합 명세 Specs/Integration_<날짜>_v2.md 를 써서 통합 세션에 붙여 넣을 메시지를 만든다.
```
