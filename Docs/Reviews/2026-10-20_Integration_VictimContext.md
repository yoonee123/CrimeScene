# 통합 보고: 용의자 프롬프트 피해자 명시·Gemini 500 재시도 머지·EC2 배포 (UNITY-274)

- 작성: `[통합]` 세션, 2026-10-20
- 입력: `Integration/Integration_2026-10-20_VictimContext.md`(#599)
- 결과: **INTEGRATED** — PR #597 머지(`8ee2396`), EC2 배포 `0a47945 → 8ee2396`, 실서버 확인 통과

## 1. 착수

| 항목 | 값 |
|---|---|
| 작업 상태 | VERIFIED → INTEGRATION_READY(착수) → INTEGRATED |
| 대상 | PR #597 `fix/suspect-victim-context`, 원격 head `2db78ed1551e833c315f2dcf20a30cb68c236570` = 검증 head |
| 범위 | `git diff --stat origin/main...origin/fix/suspect-victim-context` — 6 파일 +142 −14: `Server/data/suspects.js`·`Server/index.js`·`Server/lib/prompt.js`·`Server/test/api.test.js`·`Server/test/prompt.test.js`·`Docs/Reviews/2026-10-20_S2_SuspectVictimContext.md` |
| 로컬 테스트(검증 head) | `npm test` 135/135 |

## 2. 머지

- 사용자가 GitHub 에서 직접 머지했다(2026-10-20 15:02 KST, 머지 커밋 `8ee2396`, `yoonee123`). 그래서 지시서의 "머지 직전 S2 보관 요청" 은 머지 **뒤**에 브레인에 보냈고, 브레인이 S2 를 보관한 뒤 브랜치를 정리했다
- 정리: 원격 `fix/suspect-victim-context` 삭제, 로컬 같은 이름 브랜치 삭제(`2db78ed`, 잡은 워크트리 없음 확인 뒤). 앱이 만든 S2 워크트리(`elated-mendeleev-a21fd1`)는 지우지 않는다(앱 몫)

## 3. EC2 배포

| 단계 | 결과 |
|---|---|
| 배포 전 | `0a47945`, 디스크 55%(여유 3.1G), pm2 `crime-server` online |
| 백업 | `~/backup-2026-10-20-victim/`(`.env` + `data/`, 권한 go-rwx). 값 미출력 |
| pull | `git pull --ff-only origin main` → `8ee2396`. sparse 그대로(작업 트리 `Server/` + 루트 파일만) |
| `npm ci` | 생략 — `package-lock.json` 변경 없음 |
| EC2 테스트 | 135/135 |
| 재시작 | `pm2 restart crime-server` 15:05:22 KST → 로그 `[demo] 발표 모드 켜짐`(`DEMO_MODE=1` 그대로, 14:53 켬), `GET /api/suspects` 200·`/api/inventory` 200 |
| 에러 로그 | `crime-server-error.log` 마지막 기록 14:37 KST(배포 전) — 배포 뒤 새 오류 없음 |

## 4. 실서버 확인 (S3 보고 7장)

다섯 용의자를 초기화한 뒤 한 명씩 "피해자와는 무슨 관계죠?" 를 보냈다(질문마다 그 용의자를 초기화해 잠금을 풂).

| 용의자 | 상태 | 답(요지) | 판정 |
|---|---|---|---|
| 한미녀 `beautiful` | 200 | "혜리 씨와는 서로 응원하며 선의의 경쟁…" | 박혜리 기준 ✅ |
| 채원장 `director` | 200 | "제 미용실을 가끔 찾던 손님 중 한 명일 뿐…" | 박혜리 기준, 한미녀로 새지 않음 ✅ |
| 정기자 `reporter` | 200 | "단순한 취재원 … 인터뷰 몇 번 한 게 전부" | ✅ |
| 장심사 `screening` | 200 | "심사 대상인 참가자일 뿐 … 사적인 관계는 전혀 없으니" | 내연 언급 없음 ✅ |
| 김백조 `swan` | 200 | "작년 진이었던 저랑 올해 참가자인 그 애 … 사이가 좋진 않았어요" | ✅ |

- 다섯 턴 모두 `leaked=false`, 겉 이야기 밖 비밀(장심사 내연·채원장 18:40 짐 보관소 등) 언급 0
- Gemini 재시도 로그 0건(500 이 일어나지 않아 재시도 경로는 실측되지 않음 — 테스트로만 확인)
- **확인 중 끼어든 일**: 첫 시도 때 다른 클라이언트가 같은 실서버에서 F9 두 번(`[demo] 1·2라운드 끝내기`)·장심사 지목·새 게임 초기화를 해서 김백조 질문이 409 `NO_QUESTIONS_LEFT`(final)였다. 사용자가 "지금은 아무도 안 쓴다" 고 확인한 뒤 김백조만 다시 확인했다. 실서버는 전역 상태 하나라 확인 질문·초기화가 다른 사람의 게임을 바꾼다
- 확인 뒤 새 게임 초기화(사용자 승인): 다섯 명 `reset-tension` + `inventory/reset` → `GET /api/round`: round 1 · interrogating · 잠금 없음 · 지목 없음 · 다섯 명 질문 8

## 5. 되돌리기

필요 없음. 되돌릴 때는 지시서 2장대로 `0a47945` 로 되돌리고 `pm2 restart crime-server`(`DEMO_MODE` 그대로).

## 문서 영향

- `207_suspect_prompt_rules.md` 2장 — 시스템 프롬프트 맨 앞 **공통 사건 블록 ⓪**(피해자 박혜리, 등장인물, "박혜리와 한미녀는 다른 사람") 과 persona "피해자 박혜리와의 관계" 줄 변경을 더함 (이 PR 에서 고침)
- `206_server.md` 머리말·2-2 4번 — Gemini 재시도 조건 429·503 → **429·500·503**, 공통 사건 블록 가리킴 (이 PR 에서 고침)
- `206_server.md` 7장 L — 배포 기록 `0a47945 → 8ee2396` 추가 (이 PR 에서 고침)
- 남은 낡은 사실(이번 범위 밖, 고치지 않음): `206_server.md` 머리말의 "유저 세션 … EC2 에는 아직 배포 전" 은 2026-10-16 `724b0c5` 로 배포됐다(7장 J·L 은 맞음)
- `Planning/남은작업_2026-10-27.md` — 브레인 몫(UNITY-274 완료)
