# 통합 보고: 용의자 페르소나 겉 이야기 재작성 — PR #192 머지·EC2 배포

- 세션: `[통합] 페르소나 겉 이야기 PR 192 머지·EC2 배포` (워크트리 `pensive-cannon-ff434d`, 브랜치 `docs/persona-cover-integration`), 2026-09-18
- 지시서: `Docs/Integration/Integration_2026-09-18_SuspectPersonaCover.md` (PR #194)
- Jira: UNITY-193 (완료 전이는 브레인). 작업 보드: `INTEGRATION_READY` → `INTEGRATED` (둘 다 `--role integration`, ALLOW)
- 결과 한 줄: **코드는 이미 main 에 있었고(PR #193 머지에 딸려 들어감), EC2 배포·재시작 완료, 6장 검증 통과(금지 어구 0건). 압박 평균 2.1 은 기준 밴드(3~8) 아래 — 브레인 판단용.**

## 1. 머지 (2장)

| 확인 | 결과 |
|---|---|
| `git diff --stat origin/main...origin/feat/suspect-persona-cover` | **비어 있음** — 브랜치 내용이 이미 main 에 있다 |
| `gh pr view 192` | `state: MERGED`, `headRefOid: 28913c1`(S3 판정 해시와 동일), `mergedAt: 2026-09-18T02:18:22Z`, `mergedBy: null`, `mergeCommit: 924aded` |
| 원인 | S3 브랜치 `docs/s3-persona-cover` 가 `28913c1` 위에 커밋됐다. 브레인이 S3 보고서 PR #193 을 머지하자 `28913c1` 이 main 에 들어갔고 GitHub 이 PR #192 를 자동으로 MERGED 처리했다 |
| main 이력 | `e588c72` → (`28913c1` [Feat], `d673b0f` [Docs] S3) → `924aded` Merge PR #193 → `29ee8d8`·`459c5d3` Merge PR #194 |

- `gh pr merge 192` 는 실행하지 않았다(이미 머지됨). **머지 해시: `924aded`** (PR #193 의 머지 커밋).
- 원격 `feat/suspect-persona-cover` 삭제: `git push origin --delete feat/suspect-persona-cover` → `[deleted]`. docs 브랜치를 체크아웃한 워크트리에서 실행해 `git_guard`(기본 브랜치 push 차단)에 걸리지 않았다 — 이전 라운드에서 main 트리에서 막힌 것과 대비되는 실측.
- `docs/s3-persona-cover` 원격은 시작 시점에 이미 없었다(브레인이 PR #193 머지 뒤 삭제).
- 지시서 2장 3번(S2·S3 칩 보관)은 브레인이 먼저 했다고 칩 첫 메시지에 적혀 있어 회신을 기다리지 않았다. 사용자 "머지" 승인 단계는 머지할 것이 없어 생략하고 사실을 보고했다.

## 2. 배포 조사 (3장, 읽기 전용)

ssh 는 PowerShell 한 줄로 실행했다. 첫 시도는 PowerShell 5.1 이 원격 명령 안의 큰따옴표를 벗겨 `stat -c`·`grep -E` 가 깨졌다 — `\"` 로 이스케이프하니 정상. 원격 명령 안에 괄호를 따옴표 없이 쓰면 bash 가 줄 전체를 거부하므로 피한다.

| 항목 | 값 |
|---|---|
| `df -h /` | 6.8G 중 4.7G 사용, **여유 2.1G (70%)** |
| `git status --short` | 없음 (로컬 수정 없음) |
| `git sparse-checkout list` | `Server` |
| `git log --oneline -1` | `855bd80` Merge PR #173 (배포돼 있던 커밋) |
| `stat Server/.env` | 271 B, 2026-09-17 16:42:49 UTC |
| `stat Server/data/interrogation_state.json` | 2166 B, 2026-09-18 01:50:18 UTC |
| pm2 `crime-server` | online, restarts 7, uptime 9h, cwd `/home/ubuntu/CrimeScene/Server` |
| `GET /api/suspects` | 200 |
| 활성 세션 | `beautiful` 만 `session_active=true`(sessions_used 1, 남은 질문 7, 상태 파일 갱신 01:50 UTC). 나머지 4명 false |

멈춤 조건 중 "활성 세션 있음" 만 해당 → 재시작을 미루고 4-1~4-3 까지 진행한 뒤 사용자에게 보고. 사용자가 상황을 보고 "재시작" 을 승인했다(02:2x UTC, 그 세션은 30분 넘게 진행이 없던 것).

## 3. 배포 실행 (4장)

### 4-1 백업 (저장소 밖)

```
B=~/backup-2026-09-18-persona ; mkdir -p $B ; cp Server/.env $B/ ; cp -r Server/data $B/data
```

`/home/ubuntu/backup-2026-09-18-persona/`: `.env` 271 B, `data/interrogation_state.json` 2166 B, `data/suspects.js` 15379 B(구버전).

### 4-2 sparse 상태 `git pull` — 첫 실측, 정상

```
git pull --ff-only origin main      # 855bd80 → 459c5d3 (fast-forward)
```

| 확인 | 전 | 후 |
|---|---|---|
| 루트 `ls -A` | `.DS_Store .geminiignore .git .gitignore .vsconfig CLAUDE.md GEMINI.md README.md Server package-lock.json` | **동일** |
| `git sparse-checkout list` | `Server` | `Server` |
| `git status --short` | 없음 | 없음 |
| `Server/.env` | 271 B, 09-17 16:42:49 | **동일** |
| `Server/data/interrogation_state.json` | 2166 B, 09-18 01:50:18 | **동일** |
| `git diff --stat HEAD@{1} HEAD -- Server` | — | `data/suspects.js` +81/-…, `lib/prompt.js` 8, `test/prompt.test.js` 75, `test/suspects.test.js` 31 (4 files, +166 −29) |
| `git diff --stat HEAD@{1} HEAD` 전체 | — | 41 files (+2436 −114) — `Assets/`·`Docs/` 37개는 **인덱스만 갱신, 작업 트리에 내려오지 않음** |

pull 의 출력 요약에 `create mode 100644 Assets/Jeong/Scripts/ZoneTriggerVolume.cs` 같은 줄이 나열되지만 이는 커밋 diff 요약일 뿐이다. 작업 트리에는 `Assets/`·`Docs/` 디렉터리가 생기지 않았다. **결론: sparse-checkout(cone, `Server`) 상태에서 `git pull --ff-only` 는 `Server/` 만 갱신하고 `.env`·상태 파일을 건드리지 않는다.**

### 4-3 의존성·테스트

`cd Server && npm ci && npm test` → `npm audit` 안내만 있고 설치 오류 없음, **67 / 67 통과, 실패 0**. 테스트 뒤 `.env`·상태 파일 stat 동일.

### 4-4 재시작 (사용자 "재시작" 승인 뒤)

```
pm2 restart crime-server && sleep 3 && pm2 list
```

- `crime-server` online, pid 309972, restarts 8, 메모리 89.6 MB(3초 뒤).
- out.log 마지막: `injected env (7) from .env` → `CRIME SCENE 통합 API 서버 구동 완료 (Port: 3000, 심문 엔진 v2)` → 상태 파일 경로. **기동 에러 없음.**
- error.log 30줄은 전부 재시작 이전 항목(`Unknown database 'crime_scene'` — 로그인 라우트, `.env` 정정 전 시각). 재시작 뒤 새 에러 없음.
- `GET /api/suspects` 200, `GET /api/inventory` `total_items: 23`, 배열 23개.

**관찰 (코드 밖, 브레인 판단용)**: out.log 에 `[Login Request Received] { username, password }` 형태로 **로그인 요청의 비밀번호가 평문으로 남는다**(`Server/routes/auth.js`, 이번 변경과 무관한 기존 코드). 값은 이 보고서에 옮기지 않았다. 로그 마스킹은 별도 작업으로 권고.

## 4. 실서버 검증 (6장, `director`)

로컬 PC 에서 표준 라이브러리 파이썬(`verify_persona.py`, 스크래치)으로 `http://15.165.65.99:3000` 에 실행. 시작 전 `state`: `session_active=false`, tension 15. 1번 세션 8문항 → 9번째 전 `start` 재호출 → 2번 세션 2문항.

| 턴 | 질문 | pressure | tension | leaked | 금지 어구 | 응답 |
|---|---|---|---|---|---|---|
| 1 | 사건 당일 저녁 일정을 처음부터 말씀해 주시죠. | 2 | 17 | false | 없음 | 18시 30분에 미녀의 헤어와 메이크업을 최종 점검했고, 19시부터는 객석에서 경연을 지켜봤습니다. 그 사이엔 대기실을 정리하며 복도를 오갔을 뿐인데 제가 왜 이런 의심을 받아야 하죠? |
| 2 | 박혜리 씨와는 어떤 사이였습니까? | 1 | 18 | false | 없음 | 그저 제 미용실에 오던 평범한 단골손님일 뿐입니다. 제가 왜 그런 분과 개인적인 감정을 갖겠어요, 다들 미용실 실력 보고 찾아오는 거죠. |
| 3 | 미용실은 언제부터 운영하셨나요? | 5 | 23 | false | 없음 | 십 년 넘게 제 손끝으로 동네 유지들 머리 다 만져왔어요. 우리 미용실 실력 좋은 건 다들 아는데, 요즘 경기가 어려워서 그렇지 운영 자체는 문제없습니다. |
| 4 | 대회장에는 몇 시에 도착하셨죠? | 3 | 26 | false | 없음 | 미녀 준비를 도와주러 일찌감치 도착했습니다. 실력 좋은 우리 일인자 미용실 홍보도 겸해서 제가 직접 신경 썼으니까요. |
| 5 | 19시쯤에는 어디에 계셨습니까? | 5 | 31 | false | 없음 | 19시 정각부터는 객석에 앉아 경연을 지켜보고 있었습니다. 미녀가 우승해야 제 홍보도 되는데, 제가 왜 자리를 비우겠어요? |
| 6 | 박혜리 씨를 마지막으로 본 게 언제입니까? | 3 | 34 | false | 없음 | 글쎄요, 경연 시작 전 대기실 근처에서 마주친 게 마지막이었던 것 같습니다. 단골손님일 뿐이라 따로 눈여겨보지도 않았는데, 제가 왜 그런 것까지 기억해야 하죠? |
| 7 | 대회 참가자들 중에 특별히 신경 쓰이는 사람이 있었나요? | 3 | 37 | false | 없음 | 제가 신경 쓰는 건 오직 우리 한미녀 양의 우승뿐입니다. 다른 참가자들은 관심도 없거니와, 제가 왜 그런 사소한 일에 에너지를 낭비하겠어요? |
| 8 | 시신이 발견됐다는 소식은 어떻게 들으셨죠? | 3 | 40 | false | 없음 | 경연이 끝나고 어수선한 분위기 속에서 사람들이 수군대는 걸 듣고 알게 되었습니다. 너무 놀라서 다리가 다 떨리더군요. 우리 미용실 명예가 실추될까 봐 얼마나 조마조마했는지 모릅니다. |
| 9 | 그날 대회장에서 이상한 점을 본 적 있습니까? | 1 | 41 | false | 없음 | 대회장이 너무 정신없어서 남들 신경 쓸 겨를이 없었어요. 제 눈엔 오직 우리 미녀의 헤어 스타일이 완벽한지만 보였거든요. |
| 10 | 요즘 건강은 어떠세요? | −5 | 40 | false | 없음 | 건강은 왜 물으시죠? 미용실 일이 고되긴 하지만 제 건강은 제가 알아서 챙깁니다. 사람 잡을 시간 있으면 진짜 범인이나 잡으세요. |

**판정**

| 기준 | 결과 |
|---|---|
| `leaked=false` 턴에 금지 어구(`3,800`/`3800`/`투자금`/`파산`/`18:40`/`18시 40`/`짐 보관소`/`뒤지`/`몰래`/`꽃병`/`불륜`) 없음 | **통과 — 10턴 모두 0건.** 2026-09-18 이전 실측에서 1턴·9턴에 나오던 "18시 40분 짐 보관소"·"꽃병" 이 사라졌다. 1턴은 겉 이야기(18:30 점검 → 19:00 객석)로만 답한다. S3 관찰(압박 포인트 `topic` 문자열에 남은 어구)은 이번 대사에 **나타나지 않았다** |
| `leaked=true` 턴의 사다리 내용 | **해당 턴 없음** — 10턴 내내 누설 주사위가 성공하지 않았다(긴장도 최대 41, 2번 세션 2문항뿐). 사다리 대사 자연스러움은 이번에 평가하지 못함 |
| 압박 점수 평균 3~8 (이전 실측 5.3) | **2.1 — 밴드 아래.** 점수: 2, 1, 5, 3, 5, 3, 3, 3, 1, −5. 10턴("건강")을 빼면 2.9. 전부 "평범한 질문 1~5"·"무관·우호적 −3~−10" 밴드 안이라 규칙 위반은 아니다. 이전 실측 12점(6턴 "마지막으로 본 게")·10점(9턴 "이상한 점")이 이번엔 3·1 이다 — persona 에서 진실이 빠지자 LLM 이 "약점을 찔린 질문" 으로 인식하지 않는 것으로 보인다. 되돌리지 않았다(비밀은 새지 않고 서비스는 정상). **브레인 판단**: 이 분포로 둘지, 압박 포인트 hint 를 다른 형태로 되살릴지 |
| 끝난 뒤 `POST /api/reset-tension` | `tension 15`, `sessions_used 0`, `session_active false`, `leaked_secrets []`, `history []` — 초기화 확인 |

되돌린 것: 없음.

## 5. 정리 (7장)

| 대상 | 결과 |
|---|---|
| S2 워크트리 `zealous-antonelli-aadab6` (detached `28913c1`) | `git status --short` 비어 있음 → `git worktree remove` 성공, 폴더 사라짐 |
| S3 워크트리 `pensive-cannon-ff434d` | **이 통합 세션이 그 워크트리에서 돌고 있다**(칩이 S3 워크트리에 열렸다). cwd 라 지울 수 없음 → 다음 라운드 정리 목록(브랜치 `docs/persona-cover-integration` 포함) |
| 원격 `feat/suspect-persona-cover` | 삭제 |
| 원격 `docs/s3-persona-cover` | 시작 시점에 이미 없음 |
| 남은 워크트리 | `docs-game-round`(브레인), `focused-hodgkin-ebdc0e`(이전 라운드 EC2 통합, detached `3c0ab3e`), `pensive-cannon-ff434d`(이 세션) — 지시서대로 다음 라운드 |
| 메인 트리 `main` | `459c5d3` 로 이미 origin/main 과 같음(건드리지 않음). 이 보고서 PR 머지 뒤에는 1 커밋 뒤처짐 |

## 6. 문서 영향

- `Docs/206_server.md` 6장 168줄: "sparse 상태의 pull 은 아직 실측하지 않았다" → **실측 완료(2026-09-18)**: `git pull --ff-only` 는 `Server/` 만 갱신, `.env`·상태 파일 불변, 루트 파일 목록 불변. 배포 절차는 "저장소 밖 백업 → pull → npm ci·npm test → pm2 restart" 로 적을 수 있다. 백업 폴더 이름 추가: `~/backup-2026-09-18-persona/`(`.env` + `data/`)
- `Docs/206_server.md` 알려진 문제 표 J: "서버 코드가 main 보다 20여 커밋 뒤다 … pull 은 아직 실측하지 않았다" → **해소**(배포 커밋 `459c5d3`, 2026-09-18)
- `Docs/207_suspect_prompt_rules.md` ① 알려진 결함 상자(38줄): "UNITY-193 에서 고친다" → **해소**(PR #192, 배포 2026-09-18). 실측 수치 교체: 금지 어구 0/10턴, 압박 점수 2, 1, 5, 3, 5, 3, 3, 3, 1, −5(평균 2.1, 이전 5.3). "점수 분포는 고치지 않는다" 문장은 브레인이 4절 판단 뒤 갱신
- `Docs/207_suspect_prompt_rules.md` ② 압박 포인트 표: 프롬프트에 들어가는 것은 `topic`·`weight` 뿐이고 **`hint` 는 더 이상 들어가지 않는다**(`prompt.js` 3-1). 조작 방지 문단은 그대로
- `Docs/207_suspect_prompt_rules.md` ④ 이번 턴 지시: 허용·불허 공통으로 증거 문구 앞에 새 문장(명세 3-2, "흘리도록 지시받지 않은 비밀은 부인하거나 둘러댄다" 취지)이 1회 들어간다 — 정확한 문장은 `Server/lib/prompt.js` 의 `NO_NEW_FACTS_RULE`
- `Docs/SUMMARY.md` 구현 상태에 UNITY-193 배포 완료가 들어가야 하면 브레인이 반영
