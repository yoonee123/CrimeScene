# 통합 지시: 증거 제출 제한을 세션당 1회로 (서버, UNITY-211)

- 대상 브랜치: `feat/unity-211-evidence-per-session`
- 작성: `[브레인] CrimeScene` 세션, 2026-09-17
- 입력: 명세 `Docs/Specs/Evidence_Per_Session.md`, S2 보고 `Docs/Reviews/2026-09-17_S2_EvidencePerSession.md`(PR 브랜치 안), S3 보고 `Docs/Reviews/2026-09-17_S3_EvidencePerSession.md`
- Jira: **UNITY-211**. 작업 보드: `VERIFIED`. `integration_group` 없음(단독)
- **브레인 판정: 채택.** S3 판정 "통과"(61/0 독립 재현, 변이 10개 중 9개 검출·1개는 동치). 발견 사항 처리는 3장
- **서버 전용이다. 에디터·메인 트리가 필요 없다.** 메인 트리는 다른 통합 세션(`refactor/office-room-prefab`)이 쓰고 있으니 **메인 트리에서 git 을 조작하지 않는다.** 이 통합은 자기 워크트리에서 한다

## 편집 허용 파일

- 코드는 **고치지 않는다.** PR #162 를 검증된 커밋 그대로 머지한다
- `Docs/Reviews/2026-09-17_Integration_EvidencePerSession.md` (신규, 통합 보고서 — 별도 docs 브랜치·PR. 브랜치·제목에 작업 id 를 넣지 않는다)

---

## 1. 머지 대상

- PR **#162**, head 는 반드시 **`43599144ade698f39de61c925a6c2287eababe7d`** (`4359914`). 다르면 멈추고 브레인에 보고한다(S3 재검증이 필요하다). **이 브랜치에 커밋을 더하지 않는다**(origin/main 머지·리베이스 포함)
- 기대 범위 `git diff --stat origin/main...origin/feat/unity-211-evidence-per-session`: `Server/` 5파일 + S2 보고서 1건, +347 −30. 머지 직후의 범위 확인도 `gh pr view --json files` 가 아니라 이 명령으로 한다
- 바인딩 4절의 Claude 머지 허용 범위(`Server/`·`Docs/`) 안이다

## 2. 절차

1. `python C:/Users/User/.claude/hooks/task_guard.py set UNITY-211 INTEGRATION_READY --role integration`
2. PR head 를 detached 로 체크아웃해 `cd Server && npm ci && npm test` — 기대 61 통과 / 실패 0. 산출물이 커밋에 섞이지 않게 한다
3. (가능하면) 로컬 기동 확인: `Server/.env` 가 없으면 실제 Gemini·MySQL 기동은 할 수 없다. `.env` 는 읽지 않는다. 없으면 이 단계는 4장(배포 후 확인)으로 넘기고 보고서에 그렇게 적는다
4. **사용자에게 검증 결과를 보고하고 채팅에서 "머지" 승인을 받는다**: 테스트 수, head 해시, 변경 범위, S3 판정. 승인은 이 PR 한 번에만 유효하다
5. 승인 뒤 머지 — **주의: 이 브랜치는 S2 세션의 워크트리 `goofy-lewin-09e5e5` 에 체크아웃돼 있다.** `gh pr merge --delete-branch` 는 그 워크트리를 통째로 제거하려 든다(2026-09-17 PR #165 에서 실제로 S3 워크트리가 지워졌다). 그래서 **`--delete-branch` 없이** 머지한다:
   `gh pr merge 162 --merge --admin`
   원격 브랜치는 머지 확인 뒤 `git push origin --delete feat/unity-211-evidence-per-session` 로 지운다. 로컬 브랜치와 워크트리는 6장 정리에서 다룬다
6. `python C:/Users/User/.claude/hooks/task_guard.py set UNITY-211 INTEGRATED --role integration`
7. 메인 트리의 `git pull` 은 **하지 않는다**(다른 통합 세션이 사용 중). 보고서에 "메인 트리 동기화는 오피스룸 통합이 끝난 뒤"라고 적는다

## 3. S3 발견 사항에 대한 브레인 판정

| # | 내용 | 판정 |
|---|---|---|
| F1 | 같은 세션에 증거 요청이 동시에 오면 둘 다 수락(검사와 갱신 사이에 LLM 대기) | **머지를 막지 않는다. 후속 없음.** 클라이언트는 `ChatManager.OnClickSend` 첫 줄의 `isProcessing` 가드로 응답 대기 중 재전송을 막는다(`Assets/Jeong/Scripts/ChatManager.cs:316`). 서버 직렬화는 발표 범위 밖. `206_server.md` 알려진 문제에 한 줄 남긴다(브레인) |
| F2 | 옛 상태 파일의 `evidence_left: 2` 잔존 | 4장의 배포 직후 초기화로 해소 |
| F3 | 지목 뒤에도 활성 세션이 남아 심문이 가능 | 기획 판단 사안. 항목 H(체포 판정, UNITY-71) 명세 때 다룬다(브레인) |
| F4·F5 | 병합 기본값 테스트 공백, 테스트 이름 공백 | 수용. 고치지 않는다 |

## 4. 배포 (EC2, pm2 `crime-server`)

배포 서버 `15.165.65.99`. **머지 뒤에** 한다. 통합 세션에 ssh 가 허용돼 있지 않거나 키 파일 접근이 막히면 **직접 하지 말고 아래를 사용자 체크리스트로 보고한다**(`.pem` 은 읽지 않는다).

1. EC2 에서 `git pull` → `cd Server && npm ci` → `pm2 restart crime-server` → `pm2 logs crime-server --lines 30` 에서 구동 완료 문구와 재시작 루프 없음 확인 (`Docs/206_server.md` 6장. pm2 앱은 `server.js` 로 등록돼 있어야 한다)
2. **진행 중인 플레이가 없는 시점에** 용의자 5명 각각 초기화 — 세션·기록·긴장도·`used_item_ids`·지목 기록이 전부 지워진다:
   `POST /api/reset-tension` 본문 `{"suspect_id":"<id>"}`, id = `beautiful`, `director`, `reporter`, `screening`, `swan` (빈 본문은 400)
3. 확인: `GET /api/interrogation/state/<id>` → `evidence_left: 0, session_active: false` / `POST /api/interrogation/start` → `evidence_left: 1` / 증거 1회 제출 → 0 / 다른 증거 → `NO_EVIDENCE_LEFT` 거절. 확인에 쓴 용의자는 다시 초기화한다
4. 배포 서버로 요청을 보내는 것은 **사용자가 채팅에서 배포를 승인한 뒤**에만 한다

## 5. Jira (머지·배포 뒤)

Jira 세션에 전달(없으면 보고서에 적어 브레인에 전달): **UNITY-211 → 완료**, 근거는 PR #162 와 통합 보고서. 배포가 사용자 체크리스트로 넘어갔으면 "머지 완료, 배포 대기"로 댓글만 달고 상태는 배포 확인 뒤에 바꾼다.

## 6. 통합 보고서 필수 항목

- 머지한 head 해시, `npm test` 결과, 머지 뒤 범위 확인, 배포 여부와 4장 3번 확인 결과(또는 사용자 체크리스트)
- `## 문서 영향` — S3 보고 9장을 그대로 옮기고 확인한다: `Docs/206_server.md`(상수 표 `EVIDENCE_PER_SESSION | 1`, "변경 예정" 문구 제거, 비활성 세션 `evidence_left: 0`, 알려진 문제에 F1), `Docs/Harness/Teammate_CLI_Guide.md:208`, `Docs/Planning/Plan_Presentation_2026-10-27.md` 1-2 의 "서버 수정이 필요하다" 문단, `Docs/100_game_design.md` 5장 5번의 "현재 서버는 공용 풀" 문구, `Docs/SUMMARY.md`
- `## 정리` — 워크트리 `goofy-lewin-09e5e5`(S2, 브랜치 `feat/unity-211-evidence-per-session`)와 로컬 브랜치: **그 세션이 보관된 뒤에** 제거한다. 세션이 열려 있으면 지우지 말고 사용자에게 보관을 요청한다. 빈 폴더 `upbeat-shtern-0ba786`(PR #165 머지 때 gh 가 비움, git 등록 해제됨)·`relaxed-pike-f4555e` 는 사용자 수동 삭제 대상. 메인 트리와 `docs-game-round`(브레인), `wizardly-cerf-15d841`(UNITY-206 S2 진행 중)은 건드리지 않는다
