---
task: UNITY-273
role: S2
---
# 명세: 서버 PR #561 배포 전 수정 — 테스트·증거 판정 대체·dialogue INSERT

- 작성: `[브레인] 발표 마감 (10-20 인계)`, 2026-10-20. **상태: 확정**
- Jira **UNITY-273**. 근거: S3 보고 `Reviews/2026-10-20_S3_PR561_ServerDb.md`(#583) "배포 전 할 일". 검증 명세 `Specs/Review_PR561_ServerDb.md`
- 사용자 결정(2026-10-20): #561 을 지금 검증하고 문제없으면 통합에. S3 판정은 **불통과(작은 수정으로 통과 가능)** — 운영 `evidence_relevance` 는 상수와 26행 일치, 테스트 3개 실패·DB 오류 대체 없음. 발표 전까지 팀원 PR 결함은 요청·알림 없이 우리가 고친다(`CLAUDE.md` 3-1)
- **어디에 고치나**: 한지호 PR #561 의 브랜치 `Server-DB-Session`(head `ed3039ef020362427a4587938ec87b6393ec91ad`) **위에 커밋을 더해 같은 PR 로** 올린다. 새 PR 을 따로 만들지 않는다(대체 PR 은 원본과 엇갈린다). 강제 푸시·리베이스 금지 — 그 브랜치 끝에 커밋만 더한다
- 범위: `Server/` 의 아래 파일만. 클라이언트·문서(S2 보고서 제외)는 건드리지 않는다. 리팩터링·정리를 끼워 넣지 않는다

## 1. 테스트 3개 (S3 보고 "배포 전 할 일" 1)

- `Server/test/suspects.test.js:72~78` — `await getEvidenceTier(null, …)`(pool 없음 → 상수 경로)로
- `Server/test/helpers.js` `fakePool` — `FROM evidence_relevance` 쿼리를 `EVIDENCE_TIERS` 로 답하는 분기(행 모양은 운영 표 `{tier}` 와 같게). `api.test.js:173`·`:659` 가 이것으로 통과해야 한다 — 그 두 테스트의 기대값은 바꾸지 않는다

## 2. DB 오류 때 상수로 대체 (2)

- `Server/data/suspects.js:252~255` `catch` 에서 `irrelevant` 대신 `EVIDENCE_TIERS` 조회 — `pool` 이 없을 때(236~241)와 같은 결과. `console.error` 한 줄은 남긴다
- 테스트 하나: 쿼리가 throw 하는 가짜 pool 로 결정적 증거가 `irrelevant` 가 아니라 상수 값이 나오는지

## 3. dialogue INSERT (3 — 작음)

- `Server/routes/interrogation.js:118` INSERT 에 `used_item_ids`·`leaked_secrets` 를 `'[]'` 로 함께(운영 표가 `json NOT NULL`·기본값 없음). `ON DUPLICATE KEY UPDATE` 쪽은 지금처럼 `history` 만
- `:93~94` 게스트 분기 — `history` 가 배열이 아니면 빈 배열로 시작

## 4. 테스트·보고 (S2)

- `cd Server && npm test` 전부 통과(S3 보고의 129 + 새 테스트). `origin/main` 과 합친 임시 트리에서도 통과(푸시하지 않음)
- `git diff --stat ed3039e..HEAD` 가 위 파일 + S2 보고서뿐
- 커밋 `[Fix] 서버 DB 연동 배포 전 수정 — 테스트·증거 판정 대체·dialogue INSERT`, `Server-DB-Session` 에 푸시(강제 금지). PR #561 에 한 줄 코멘트(무엇을 왜 더했는지, S3 보고서 경로)
- S2 보고서 `Docs/Reviews/2026-10-20_S2_PR561Fix.md` — S2 보고서는 `docs/*` 브랜치·별도 PR(작업 id 없음). 항목별 고친 곳, 테스트 수, 새 head
- 팀원 PR 이라 **머지는 사용자**(`CLAUDE.md` 4절). 그다음 S3 재확인(바뀐 부분만) → 통합(머지 뒤 EC2 배포 — 지시서는 브레인)
