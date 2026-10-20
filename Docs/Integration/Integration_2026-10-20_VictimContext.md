# 통합 지시: 용의자 프롬프트 피해자 명시·Gemini 500 재시도 머지·EC2 배포 (UNITY-274)

- 대상 브랜치: **`fix/suspect-victim-context`** PR **#597**(검증 head `2db78ed1551e833c315f2dcf20a30cb68c236570`) — `Server/data/suspects.js`·`Server/lib/prompt.js`·`Server/index.js`·테스트 둘·S2 보고서
- 작성: `[브레인] 발표 마감 (10-20 인계)`, 2026-10-20
- 성격: 서버만. 씬·에디터 없음. `Server/`·`Docs/` 만이라 Claude 머지 범위(**사용자 채팅 승인**). EC2 배포도 사용자 승인 뒤
- Jira 는 갱신하지 않는다(사용자 요청 때만)

## 0. 묶음 표

| 작업 id | PR | 브랜치 | 검증 head | 상태 | S3 보고 | 합류 |
|---|---|---|---|---|---|---|
| UNITY-274 피해자 박혜리 명시 + Gemini 500 재시도 | #597 | `fix/suspect-victim-context` | `2db78ed` | VERIFIED | `Reviews/2026-10-20_S3_SuspectVictimContext.md`(#598) | 이 통합 |

## 편집 허용 파일

- 없음(머지·배포만). 보고서 `Docs/Reviews/2026-10-20_Integration_VictimContext.md` + 정본 문서 반영(`207_suspect_prompt_rules.md` 공통 사건 블록, `206_server.md` 재시도 조건·배포 기록 L). **`Planning/남은작업_2026-10-27.md` 는 고치지 않는다**

## 1. 순서

1. 착수 조건: UNITY-274 VERIFIED, 원격 head 가 위 해시 → `python ~/.claude/hooks/task_guard.py set UNITY-274 INTEGRATION_READY --role integration`
2. 범위(`git diff --stat origin/main...origin/fix/suspect-victim-context`)를 채팅에 보고 → **사용자 채팅 승인** → 머지 직전 브레인에 S2 보관 요청(S2 `[S2] 용의자 프롬프트 피해자 박혜리 명시`) → 회신 뒤 `gh pr merge 597 --merge --admin`(브랜치를 잡은 워크트리가 있으면 `--delete-branch` 없이)
3. **EC2 배포**(`206_server.md` 6장): 사용자 승인 → 배포 전 상태 파일·`.env` 백업(값 미출력) → pull(sparse·blobless 절차 그대로) → `npm ci`(필요 시) → `npm test` → `pm2 restart crime-server`. **`.env` 의 `DEMO_MODE=1` 은 그대로 둔다**(사용자가 켜 둔 상태, 14:53) — 재시작 뒤 `[demo] 발표 모드 켜짐` 다시 확인
4. 실서버 확인(S3 보고 "배포 뒤 확인 거리"): 다섯 용의자에게 "피해자와는 무슨 관계죠?" — 박혜리 기준으로 답하는지(채원장이 한미녀로 새지 않는지), 비밀을 새로 흘리지 않는지. pm2 로그에 Gemini 500 재시도가 있으면 200 으로 끝나는지. **질문은 실서버 상태(질문 수·긴장도)를 쓰므로 끝나면 새 게임으로 초기화**(사용자에게 알리고 — 다른 사람이 실서버를 쓰는 중인지 먼저 묻는다). 이 확인은 사용자가 직접 해도 된다
5. `task_guard.py set UNITY-274 INTEGRATED --role integration` → 보고서 docs PR(정본 반영 포함, 브레인이 머지) → 브레인에 한 줄

## 2. 되돌리기

- 실서버에서 답이 이상하거나 500 이 늘면 이전 배포 커밋 `0a47945` 로 되돌리고 `pm2 restart crime-server`(`DEMO_MODE` 는 그대로)
