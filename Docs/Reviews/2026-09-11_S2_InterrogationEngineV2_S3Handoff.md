# S3 검증 핸드오프: 심문 엔진 v2 서버 (5-A + 5-B)

- 작성: `[S2 심문엔진v2] 서버 심문 엔진 재작성`, 2026-09-11. 확정된 사안만 적는다.
- 검증 대상 워크트리: `C:\Unity\Workspace\CrimeScene\.claude\worktrees\nice-dijkstra-37703a` (브랜치 `claude/nice-dijkstra-37703a`, base `main` fb946fa). **미커밋** 상태 그대로 리뷰한다. 커밋·머지·통합은 S3 범위 밖.
- 명세: `C:\Unity\Workspace\CrimeScene\.claude\worktrees\docs-round4\Docs\Specs\Interrogation_Engine_v2.md`, 규칙 `Docs\100_game_design.md` 5장.
- S2 보고서(전문·가정·테스트 원문): 같은 워크트리 `Docs\Reviews\2026-09-11_S2_InterrogationEngineV2.md`.

## 1. 변경 범위 (`git status --short`)

```
 M .gitignore                      (Server/data/*.json, Server/data/*.json.* 추가)
 M Server/index.js                 (4장 API 로 재작성, createApp 주입 구조)
 M Server/package.json             ("test": "node --test test/*.test.js" 만 변경, 의존성 무변경)
?? Server/data/suspects.js         (5명 persona·pressurePoints·secrets·killerTell·rejectReply, EVIDENCE_TIERS)
?? Server/lib/tension.js           (상수 N1~N6, 공식, 주사위, bpm)
?? Server/lib/state.js             (JSON 파일 영속화, 원자적 쓰기)
?? Server/lib/prompt.js            (프롬프트 조립, 스키마, 응답 파싱)
?? Server/test/{tension,suspects,state,prompt,api}.test.js
?? Docs/Reviews/2026-09-11_S2_InterrogationEngineV2*.md
```

Unity 클라이언트·DB·`.env` 무수정. `Server/node_modules` 는 워크트리에서 `npm ci --ignore-scripts` 로 설치됨(무시 대상).

## 2. 확정된 구현 사안

1. 상수(N1~N6): 세션당 질문 8, 용의자당 세션 2, 증거 2회, 시작 긴장도 beautiful 10 / director 15 / reporter 20 / screening 5 / swan 25, 증거 기본 15 × (1.0 / 0.5 / −0.5), 턴 클램프 −15~+35, 누설 p = 0.8 × (t−40)/60 (t<40 은 0), bpm = 62 + 83 × smoothstep(t/100), 누설 턴 bpm +15(저장 안 함).
2. 증거 증감분 반올림은 **half-to-even** (`roundHalfEven`). 20 에서 결정적 +10, 80 에서 +20, 무관 −5 / −10. (사용자 확정)
3. 한 세션 안에서는 세션 시작 긴장도 아래로 내려가지 않는다. 상한 100. 100 에 특별 이벤트 없음, `caseResolved` 항상 false.
4. LLM 1회 호출. 스키마 `{pressure(−10~20), reply(≤90자), emotion(6종), leakedSecretIndex}`. `pressure` 는 서버가 정수·범위 클램프, 숫자 아니면 0. 압박 포인트 키워드가 질문에 없는데 15 이상이면 10 으로 낮춤. 증거만 제출이면 pressure 0.
5. 누설: 호출 **전** 긴장도로 주사위. 모델의 `leakedSecretIndex` 가 사다리의 다음 단과 같을 때만 `leaked_secrets` 에 기록. 진범 `killerTell` 은 사다리 마지막 단(index 3).
6. 상태 파일 `Server/data/interrogation_state.json` (index.js 기준 절대 경로, `INTERROGATION_STATE_FILE` 로 덮어쓰기). 시작 시 없으면 초기화, 손상 시 `.corrupt-<ts>` 백업 후 초기화. 임시 파일 → rename. `update()` 는 저장 성공 시에만 메모리 교체(생성·저장 실패 시 상태 불변).
7. API: `POST /api/interrogation/start`(별칭 `POST /api/suspects/interrogate`, 409 `NO_SESSIONS_LEFT`), `POST /api/interrogation/end`, `POST /api/chat`(409 `NO_QUESTIONS_LEFT`, 400 `EMPTY_REQUEST`, 증거 거절은 200 `evidenceRejected:true` 질문 미소비), `GET /api/interrogation/state/:id`, `POST /api/accuse`(409 `INTERROGATIONS_REMAINING` / `ALREADY_ACCUSED`), `POST /api/reset-tension`(빈 ID 400). 미등록 ID 는 전 경로 400 `UNKNOWN_SUSPECT`(v1 의 `beautiful` 폴백 제거). `GET /api/suspects` 에 `ORDER BY suspect_id`.
8. 활성 세션 중 `start` 재호출은 세션을 소비하지 않고 이어 간다(`resumed:true`). (사용자 확정)
9. `reset-tension` 은 해당 용의자 상태 전체 초기화 + 지목 기록 해제. (사용자 확정)
10. `start` 의 DB `interrogation_log.chat_count = sessions_used` 동기화 실패는 경고 로그만, 200 유지.
11. 기존 응답 필드 `success, suspect_id, response, emotion, tension, tensionDelta, bpm, evidenceValid, deceptive, caseResolved, isRetried` 이름·타입 유지. 신규 `questions_left, evidence_left, session_active, leaked, pressure, evidenceDelta, evidenceRejected(+rejectReason)`.
12. `package.json` test 스크립트는 `node --test test/*.test.js` (Node 21+ 가 `test/` 디렉터리 인자를 받지 못함). (사용자 확정)
13. 나머지 S2 보고서 7장 가정(2·4·6~10·12~14)도 사용자가 유지 확정. **S3 는 가정의 타당성을 다시 묻지 않고 구현이 가정대로인지만 본다.**

## 3. S2 자체 검증 결과

- `node --check Server/index.js` 통과.
- `cd Server && npm test` → 51 tests, 51 pass, 0 fail (Node v24.20.0).
- `.env` 없이 `node index.js` 스모크: 상태 파일 생성, `start` 200, `accuse` 409 확인. 실제 Gemini 는 호출하지 않음.

## 4. S3 에 요청하는 검증

1. 워크트리 `Server/` 에서 `npm test` 재실행, 출력 원문 첨부.
2. 코드 리뷰: 명세 2장 공식과 `lib/tension.js` 일치, `createChatHandler` 처리 순서(검사 → 주사위 → 호출 → 클램프 → 저장)와 실패 시 상태 불변, `lib/state.js` 원자적 쓰기·직렬화, 미등록 ID 400 전 경로, 별칭 경로 동작.
3. 클라이언트 호환: 현재 `Assets/Jeong/Scripts/ChatManager.cs`·`Assets/Jiho/Scripts/SuspectManager.cs` 가 읽는 필드가 응답에 그대로 있는지(읽기만, 수정 금지). 세션 없이 `chat` 을 보내면 409 가 오므로 Jiho `interrogate` 호출 → `chat` 순서가 실제 씬 흐름과 맞는지.
4. 5명 `data/suspects.js` 데이터가 v1 `SUSPECT_PROMPTS` 설정을 벗어나지 않는지(새 설정 창작 여부).
5. 결과는 `Docs/Reviews/<날짜>_S3_InterrogationEngineV2.md`. 결함은 파일·줄·이유. 기능 추가·수정은 하지 않는다.
