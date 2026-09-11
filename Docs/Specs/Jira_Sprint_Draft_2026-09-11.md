# Jira 스프린트 티켓 초안 (2026-09-11)

- 작성: `[브레인] CrimeScene` 세션. 인계 문서 `Brain_Handoff_2026-09-11.md` 2절 6번의 티켓 8개를 정리한 초안이다.
- 상태: **사용자 검토 대기.** Atlassian MCP 인증 완료(2026-09-11) 후 새 브레인 세션이 프로젝트 키·활성 스프린트·이슈 타입을 조회하고, 승인된 내용으로 생성한다.
- 생성 규칙: 상위 8개는 Story(또는 Task). 하위 작업은 Sub-task 로 만들되, 프로젝트에 Sub-task 타입이 없으면 설명란의 체크리스트로 넣는다. 담당자는 Jira 계정이 확인된 사람만 지정한다.

## 티켓 8개

| # | 제목 | 하위 작업 | 담당 | 상태 |
|---|---|---|---|---|
| 1 | [서버] 심문 엔진 v2 구현 | tension 공식·클램프 / 누설 주사위·bpm / suspects.js 5명 데이터 / 상태 파일 영속화 / prompt 조립·파싱 / API 7개 (start·end·chat·state·accuse·reset·별칭) / 테스트 51건 / .gitignore | 정서윤 | S2 완료, S3 검증 중 |
| 2 | [서버] v2 검증·통합·배포 | S3 리뷰 보고서 / 통합 명세 작성 / 로컬 `.env` 로 Gemini 왕복 5명 × 1세션 / EC2 `index.js` 와 저장소 diff / pm2 배포 + `chat_count` 0 초기화 | 정서윤 | 대기 |
| 3 | [기획] 압박 포인트·비밀 사다리 5명 확정 | S2 초안(보고서 4장) 검토 / 확정값 `suspects.js` 반영 / 키워드 휴리스틱 검토 | 정서윤 | 대기 |
| 4 | [기획] 증거 연관도 표 확정 | 5명 × 23개 decisive/related 확정 / 서버 상수 `EVIDENCE_TIERS` 갱신 | 정서윤 → DB 담당 | 대기 |
| 5 | [DB] v2 데이터 정리 | `evidence_relevance` 테이블 생성·입력 (A-1) / 불일치 수정 B-1·B-4·B-5·B-7 / `schema.sql`·`seed.sql` 저장소 반영 (C-1) | DB 담당 | 대기 |
| 6 | [클라이언트] v2 대응 (라운드 6) | ChatManager 신규 필드·409 처리·서버 bpm / Inter_UI 카운터·스파이크 / Inter_Manager session end / SuspectManager 409 (지호 전달) / 지목 UI·엔딩 (D4 기획 후) | 정서윤, 지호 | 대기 |
| 7 | [문서] v2 문서 갱신 | `206_server.md` v2 / `202` 알려진 문제 표·README 이력 | 정서윤 | 대기 |
| 8 | [하네스] 도구 중립 하네스 명세 | `AGENTS.md` + 공용 Python 훅 / `.gemini/settings.json` / 팀원 Gemini CLI 버전·OS 확인 | 정서윤 | 보류 (⚠ 확인 필요: 이번 스프린트 포함 여부) |

## 확인 필요 (⚠)

- 8번 하네스는 인계에 "보류 중"이라 이번 스프린트에 넣을지 백로그로 둘지 결정 필요.
- DB 협의 B-2(방 정본)·B-3(인물명 통일)은 기획·클라이언트·DB 세 쪽이 걸려 5번에 넣지 않았다. 별도 티켓으로 뺄지 결정 필요.
- 참조: `Reviews/2026-09-11_DB_Requests.md`, `Specs/Interrogation_Engine_v2.md` 6장·7장.
