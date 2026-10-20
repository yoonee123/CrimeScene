# 검증 명세: 한지호 서버 PR #561 — 아이템·대화 기록 DB 연동, save_id 격리

- 작성: `[브레인] 발표 마감 (10-20 인계)`, 2026-10-20. **상태: 확정**
- 대상: PR **#561** `Server-DB-Session`(한지호, head `ed3039ef020362427a4587938ec87b6393ec91ad`, 2026-10-19). 파일 9개 — `Server/data/suspects.js`·`index.js`·`middleware/authMiddleware.js`·`routes/auth.js`·`routes/interrogation.js`·`routes/savelogs.js`(새)·테스트 셋(새)
- 왜: 10-20 에 "발표 뒤로" 미뤘다(체크리스트 결정 기록 10-20). 사용자 결정(2026-10-20 오후): **"지금 S3 로 검증하고, 운영 DB 의 `evidence_relevance` 표도 확인해서 문제없으면 통합에 넘겨"**
- **작업 상태 없음** — 팀원 PR 이라 이 저장소의 작업 보드에 없다. S3 는 상태 전이를 하지 않고 보고서만 쓴다. 머지는 사용자가 직접 한다(`CLAUDE.md` 4절 — 팀원이 올린 PR). 통합 지시서는 S3 결과를 보고 브레인이 쓴다
- 이 검증은 **코드를 고치지 않는다.** 결함은 파일·줄·이유로 보고서에. 발표 전까지 팀원 PR 결함은 우리가 고친다(`CLAUDE.md` 3-1) — 고칠 일이 있으면 브레인이 별도 S2 로 보낸다

## 1. 핵심 위험 — 증거 판정이 DB 표에 달린다

- `getEvidenceTier` 가 서버 상수(`Server/data/suspects.js` 의 표 — `206_server.md` 3장 "서버 상수" 절)에서 `SELECT tier FROM evidence_relevance WHERE suspect_id = ? AND LOWER(item_id) = ?` 로 바뀐다. 오류가 나면 `console.error` 뒤 조용히 넘어가 **모든 증거가 '무관'** 이 될 수 있다
- 확인:
  1. **운영 RDS**(DB `unity_crime_db`, `206_server.md` 6장)에 `evidence_relevance` 표가 있는가, 열 정의(`SHOW CREATE TABLE`)
  2. 행 전체를 읽어 **`origin/main` 의 서버 상수 표와 하나하나 대조** — (용의자, 증거, tier) 빠짐·남음·다름 0 이어야 한다. `suspect_id`·`item_id` 표기(대소문자·공백, `LOWER` 를 쓰는 쪽은 item 뿐)도 본다
  3. 표에 없는 (용의자, 증거) 조합일 때와 DB 오류일 때 반환값 — 상수 버전과 같은가(상수 버전의 '무관' 기본값과 같으면 표에 없는 조합은 괜찮다). 오류 때 상수로 되돌아가는 대체가 있는가
  4. 호출하는 곳이 모두 `await` 하는가(`routes/interrogation.js`·`index.js` 의 `/api/chat` 등), 비동기로 바뀌어 응답 순서·긴장도 계산이 달라지지 않는가

## 2. 나머지 변경

- `auth.js`·`authMiddleware.js`·`interrogation.js`·`savelogs.js`: **지금 클라이언트(토큰을 보내지 않음, GUEST 포함) 흐름이 그대로인가** — 로그인·GUEST·`/api/chat`·`/api/inventory`·`/api/round`·`/use`·`/api/demo/*`·`reset-tension`·`inventory/reset` 이 응답 모양·상태 코드가 바뀌지 않는가
- 새 엔드포인트가 쓰는 운영 표·열이 있는가(`savelogs.inventory_items`, `interrogation_state` 의 `(save_id, suspect_id)` 키 — `206_server.md` 4장 "운영 적용 미확인"). 없으면 그 엔드포인트만 500 인지, 기존 흐름까지 깨는지
- `JWT_SECRET` 이 없을 때의 동작(`206_server.md` 7장 J)이 나빠지지 않는가
- 비밀번호·토큰이 로그에 찍히지 않는가

## 3. 합치기

- `origin/main` 에 충돌 없이 합쳐지는가. 열린 PR **#579**(`fix/qa-flow-ending` — `Server/index.js` 의 `/api/inventory` 에 `ORDER BY item_id` 한 줄)와 겹치는가, 겹치면 어느 쪽을 먼저 머지할지
- 합친 트리(임시, 푸시하지 않음)에서 `cd Server && npm test` 전부 통과

## 4. 운영 DB 확인의 선

- **읽기만**: `SELECT`·`SHOW` 만. `INSERT`·`UPDATE`·`DELETE`·`ALTER`·`CREATE` 금지. `pm2` 재시작·배포·`git` 조작 금지(EC2 의 작업 트리를 바꾸지 않는다)
- 접속: `ssh crimescene-ec2`(메모리 `ec2-server-ops`). DB 접속 정보는 EC2 의 `Server/.env` 에서 프로세스가 읽게 하고 **값을 읽거나 출력하지 않는다**(변수 이름·일치 참/거짓만). 쿼리 결과에 개인정보(`users` 등)는 담지 않는다 — 이 검증은 `evidence_relevance`·`savelogs`·`interrogation_state` 의 **정의**와 `evidence_relevance` 행만 본다
- ssh·DB 접속이 막히면 우회하지 않고 차단 문구를 보고한다

## 5. 판정과 보고

- 보고서 `Docs/Reviews/2026-10-20_S3_PR561_ServerDb.md`(`docs/*` 브랜치·PR, 작업 id 없음): 1~3장 항목별 결과, 운영 표 대조 표(빠짐·남음·다름), 판정 **통과 / 조건부(배포 전에 할 일 목록) / 불통과(결함 파일·줄)**, 배포 때 확인할 것(통합 지시서용 — 배포 직후 실측 항목·되돌릴 커밋)
- 검증 대상 브랜치에 커밋하지 않는다
