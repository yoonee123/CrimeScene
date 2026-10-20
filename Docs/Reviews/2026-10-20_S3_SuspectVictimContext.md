# S3 검증: 용의자 프롬프트 피해자 박혜리 명시 + Gemini 500 재시도 (UNITY-274)

- 검증: `[S3] PR 597 검증`, 2026-10-20
- 대상: PR 597 `fix/suspect-victim-context`, head `2db78ed1551e833c315f2dcf20a30cb68c236570` (fetch 후 `origin/fix/suspect-victim-context` 를 detach 로 받아 해시 일치 확인)
- 명세: `Docs/Specs/Suspect_Victim_Context.md` 2장·2-1절·3장·4장 (2-1절은 origin/main 판)
- **판정: 통과 (VERIFIED)**

## 1. 공통 사건 블록 (`Server/lib/prompt.js` `CASE_BRIEF`)

| 항목 | 결과 |
|---|---|
| 등장인물 이름 다섯 + 공개 신분 | 있음 — 한미녀(참가자)·채원장('일인자 미용실' 원장)·장심사(심사위원, '뽀얀트리' 리조트 대표)·정기자('비스패치' 기자)·김백조(작년 '진' 출신 스태프). `100_game_design.md` 43~46줄 신분과 일치 |
| "피해자 = 박혜리" | 있음 — "수사관이 "피해자"라고 하면 박혜리를 말한다" |
| "박혜리와 한미녀는 다른 사람" | 있음 — "피해자 박혜리와 한미녀는 다른 사람이다" |
| 사건 사실 | 짐 보관소에서 발견, 19:10 신고 — `100_game_design.md` 31·33줄과 일치. 명세 2장 1번이 넣으라고 정한 공개 사실이다 |
| 비밀(`secrets[].text`)·`killerTell`·`hint` 누설 | 없음 — 테스트("공통 사건 블록에 비밀·killerTell·hint 본문이 없다")가 다섯 용의자 전부를 대조, 눈으로도 확인 |
| 사인·흉기·시각 순서 누설 | 없음 — 소화기·어깨띠·교살·18:00~19:10 시간대·내연·예약 기사 등 없음. 19:10 은 정기자 겉 이야기와 같은 공개 시각 |
| 위치 | `buildSystemPrompt` 맨 앞(persona 앞) — 테스트가 `# Role:` 보다 앞인지 다섯 용의자 모두 확인 |

## 2. 다섯 persona (`Server/data/suspects.js`)

`git diff` 결과 다섯 곳, 각 1줄만 바뀌었다(5+ / 5−). 모두 "겉으로 내세우는 이야기"의 관계 줄이다.

- 한미녀·정기자·장심사·김백조: `- 피해자와의 관계:` → `- 피해자 박혜리와의 관계:` (나머지 문구 동일)
- 채원장: "미용실 단골손님이었을 뿐이다" → "가끔 미용실에 오던 손님이었을 뿐이다 … (한미녀와는 다른 사람이다)" — 명세 2장 2번(단골 겹침 해소, 뜻 유지·개인 감정 없음)대로. 바로 아래 "한미녀: 오래된 단골" 줄은 그대로
- 비밀·사다리·압박 포인트·`keywords`·`killerTell`·점수·긴장도 규칙, `NO_NEW_FACTS_RULE`, 응답 스키마: diff 에 없음(무변경)

## 3. 2-1 Gemini 500 재시도 (`Server/index.js`)

- 재시도 조건: `429·503` → `429·500·503` (상태 코드 판정과 메시지 정규식 둘 다)
- 횟수·대기: `retries = 3`, `delayMs = 1500`, 지수 배가 그대로 — **무변경**. 명세의 "전체 재시도 1회" 는 브레인이 알려 준 대로 잘못 쓴 표현이고, 기존 값(호출 최대 3번, 재시도 최대 2회)을 바꾸지 않았으므로 통과로 본다
- 함께 바뀐 것: 테스트용으로 `ai` 인자 주입을 더했다(`ai` 가 없으면 지금처럼 SDK 를 import). 운영 경로의 동작 변화는 없다
- 테스트(`Server/test/api.test.js`): 처음 500 → 두 번째 성공이면 `/api/chat` 200·호출 2번, 400 은 재시도 안 함(호출 1번)

## 4. 변경 범위

`git diff --stat origin/main...origin/fix/suspect-victim-context`:

```
 Docs/Reviews/2026-10-20_S2_SuspectVictimContext.md | 68 ++++
 Server/data/suspects.js                            | 10 +-
 Server/index.js                                    | 14 +-
 Server/lib/prompt.js                               | 11 +-
 Server/test/api.test.js                            | 28 +++-
 Server/test/prompt.test.js                         | 25 +++-
 6 files changed, 142 insertions(+), 14 deletions(-)
```

명세 4장 목록 + 2-1 이 더한 `Server/index.js`·그 테스트 파일 + S2 보고서뿐. 클라이언트·DB 무변경. `Server/`·`Docs/` 만이라 Claude 머지 범위다(바인딩 4절, 사용자 채팅 승인).

## 5. 테스트

| 트리 | 결과 |
|---|---|
| 검증 브랜치(`2db78ed`) `cd Server && npm test` | 135 / 135 통과 |
| origin/main(`af33c6a`) 과 임시 병합(`merge --no-commit`, 충돌 없음, 커밋·푸시 안 함, 뒤에 abort) | 135 / 135 통과 |

## 6. 사소한 것 (수정 불요)

- `prompt.js` `CASE_BRIEF` 주석이 "명세 Suspect_Victim_Context 2-1" 이라 적었는데 실제 근거는 2장 1번이다(2-1절은 재시도). 동작과 무관

## 7. 배포 뒤 실서버 확인 거리 (통합)

1. 다섯 용의자에게 "피해자와는 무슨 관계죠?" — 박혜리 기준으로 답하는가. 특히 채원장이 한미녀 이야기로 새지 않는가
2. 같은 질문에 비밀(장심사의 내연, 채원장의 18:40 짐 보관소 등)을 새로 흘리지 않는가
3. pm2 로그에서 `[gemini] 500 응답. … 재시도` 가 나오면 이어서 200 으로 끝나는가(일어날 때만)
