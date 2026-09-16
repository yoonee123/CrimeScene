# Jira 스프린트 티켓 초안 (2026-09-11)

- 작성: `[브레인] CrimeScene` 세션. 인계 문서 `Brain_Handoff_2026-09-11.md` 2절 6번의 티켓 8개를 정리한 초안이다.
- 상태: **생성 완료 (2026-09-11, `[브레인-Jira]` 세션).** 아래 초안은 역사 참고용이고, 실제 생성 결과는 마지막 절. 첫 시도분(스토리 9 + 하위 작업 31, UNITY-152~191)은 기존 관례와 달라 사용자가 Jira 에서 삭제했다.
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

## 생성 결과 (2026-09-11)

프로젝트 UNITY, 스프린트 336. 기존 관례대로 타입은 작업(Task), 하위 작업 없이 설명란 번호 목록, 에픽·우선순위·스토리 포인트 입력.

| 키 | 제목 | 에픽 | 우선순위 | SP | 담당 | 생성 시 상태 |
|---|---|---|---|---|---|---|
| UNITY-192 | 심문 엔진 v2 서버 구현 (질문 상한·증거 2회·긴장도 공식·누설 주사위·세션 API) | UNITY-84 | Highest | 5 | 정서윤 | 진행 중 → **완료로 전환 필요**(PR #68 머지) |
| UNITY-200 | 심문 엔진 v2 검증·통합 및 EC2 pm2 배포 | UNITY-84 | Highest | 3 | 정서윤 | 해야 할 일 → **완료로 전환 필요**(배포 완료) |
| UNITY-193 | 용의자 5명 압박 포인트·비밀 사다리 확정 및 서버 데이터 반영 | UNITY-81 | Medium | 3 | 정서윤 | 진행 중 |
| UNITY-194 | 증거 연관도 표(용의자 5명 × 증거 23개) 확정 및 EVIDENCE_TIERS 갱신 | UNITY-81 | Medium | 3 | 정서윤 | 해야 할 일 |
| UNITY-195 | 심문 엔진 v2 대응 DB 정리 (evidence_relevance 테이블·데이터 불일치 수정·schema/seed 반영) | UNITY-82 | Medium | 3 | 한지호 | 해야 할 일 |
| UNITY-196 | 심문 엔진 v2 클라이언트 연동 (ChatManager·Inter_UI·Inter_Manager·SuspectManager) | UNITY-84 | Highest | 5 | 정서윤 | 해야 할 일 |
| UNITY-197 | 심문 엔진 v2 팀 문서 갱신 (206_server.md·202 알려진 문제·README 이력) | UNITY-84 | Medium | 2 | 정서윤 | 해야 할 일 |
| UNITY-198 | 도구 중립 AI 하네스 명세 (AGENTS.md·공용 훅·Gemini CLI 설정) | UNITY-98 (임시) | Medium | 3 | 정서윤 | 해야 할 일 |
| UNITY-199 | 방 정본·인물명 통일 협의 (DB B-2·B-3) | UNITY-81 | Medium | 2 | 미지정 | 해야 할 일 |

사용자 결정: 하네스는 이번 스프린트 포함(맞는 에픽이 없어 UNITY-98 임시 배치), B-2·B-3 은 별도 티켓 UNITY-199. 활성 스프린트가 없어 미래 스프린트 336 에 배정(시작은 사용자).

같은 세션에서 기존 팀 티켓 상태도 문서 근거로 정리했다(완료 4건: UNITY-23·138·8·9, 진행 중 다수). 분류기에 막혀 사용자가 직접 바꿔야 하는 4건: UNITY-192 완료, UNITY-65 완료, UNITY-136 진행 중, UNITY-72 진행 중. 팀원 티켓의 완료 처리는 담당자가 이견이 있으면 되돌린다.
