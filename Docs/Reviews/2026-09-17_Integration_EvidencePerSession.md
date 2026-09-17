# 통합 보고: 증거 제출 제한을 세션당 1회로 (서버, UNITY-211)

- 작성: `[통합]` 세션(워크트리 `focused-hodgkin-ebdc0e`), 2026-09-17
- 입력: `Docs/Integration/Integration_2026-09-17_EvidencePerSession.md`
- 대상: PR #162 (`feat/unity-211-evidence-per-session`)
- 결과 요약: **머지 완료(`3d48d53`) · 테스트 61/0 · EC2 배포 완료·동작 확인 통과 · 작업 상태 `INTEGRATED`**
- 서버 전용 통합이라 에디터·메인 트리를 쓰지 않았다. 메인 트리에서는 git 을 조작하지 않았다(다른 통합 세션이 사용 중)

---

## 1. 머지 전 검증

| 항목 | 결과 |
|---|---|
| PR head | `43599144ade698f39de61c925a6c2287eababe7d` — 지시서와 일치(`gh pr view`, 원격 브랜치 양쪽) |
| `npm ci && npm test` (head 를 detached 로 체크아웃) | **61 통과 / 실패 0** (17.9초) |
| 범위 `git diff --stat origin/main...origin/feat/unity-211-evidence-per-session` | `Server/index.js`·`lib/state.js`·`lib/tension.js`·`test/api.test.js`·`test/state.test.js` + `Docs/Reviews/2026-09-17_S2_EvidencePerSession.md`, **+347 −30** |
| 테스트 산출물 | 작업 트리 깨끗함. 커밋에 섞인 것 없음 |
| 로컬 기동 확인 | `Server/.env` 가 없어 생략(`.env` 는 읽지 않았다). 3장의 배포 후 확인으로 대체 |
| 착수 전이 | `task_guard.py set UNITY-211 INTEGRATION_READY --role integration` → ALLOW |

## 2. 머지

- 검증 결과를 채팅에 보고하고 승인을 기다리는 사이, **PR #162 는 저장소 소유자(`yoonee123`)가 GitHub 에서 직접 머지했다**(2026-09-17T13:05:28Z). 통합 세션은 `gh pr merge` 를 실행하지 않았다
- 머지 커밋 **`3d48d53fb1034ccfc887f1c54bfbe994322cf280`**. 둘째 부모 `3d48d53^2` = `4359914` — 검증한 head 그대로다
- 머지 뒤 범위 `git diff --stat 3d48d53^1 3d48d53`: 위와 같은 6파일, +347 −30
- 원격 브랜치 `feat/unity-211-evidence-per-session` 삭제(`git push origin --delete`). `--delete-branch` 는 쓰지 않았다
- 완료 전이: `task_guard.py set UNITY-211 INTEGRATED --role integration` → ALLOW
- **메인 트리 동기화(`git pull`)는 하지 않았다.** 메인 트리는 다른 통합 세션이 쓰는 중이다(`refactor/office-room-prefab` → 이후 `fix/opening-audio-relink`). 그 통합이 끝나 `main` 으로 돌아올 때 맞춘다

## 3. 배포 (EC2, pm2 `crime-server`)

사용자가 채팅에서 "진행 중인 플레이 없음"을 확인하고 배포를 승인한 뒤 진행했다. ssh 는 저장소 설정에 허용돼 있다(`ssh crimescene-ec2 *`). `.pem`·`.env` 는 읽지 않았다.

1. `/home/ubuntu/CrimeScene`(브랜치 `main`, 로컬 변경 없음) `git pull --ff-only`: `0419635` → `855bd80`. `3d48d53` 포함 확인
2. `cd Server && npm ci` → `pm2 restart crime-server`. pm2 앱은 `Server/server.js` 로 등록돼 있다
3. 로그: `CRIME SCENE 통합 API 서버 구동 완료 (Port: 3000, 심문 엔진 v2)`. 재시작 횟수 4 에서 고정(재시작 직후와 46초 뒤 동일) — 재시작 루프 없음. 에러 로그의 `ERR_MODULE_NOT_FOUND` 는 파일 수정 시각이 2026-09-14 인 옛 기록이다
4. 용의자 5명 초기화 `POST /api/reset-tension` (`beautiful`·`director`·`reporter`·`screening`·`swan`) — 전원 `success: true`
5. 동작 확인(`swan` 사용, 확인 뒤 다시 초기화):

| 단계 | 기대 | 실제 |
|---|---|---|
| `GET /api/interrogation/state/<id>` ×5 | `evidence_left: 0`, `session_active: false` | 5명 모두 일치. `used_item_ids`·`leaked_secrets`·`history` 빈 배열 (F2 해소) |
| `POST /api/interrogation/start` | `evidence_left: 1` | `evidence_left: 1`, `questions_left: 8` |
| 증거 1회 제출(`alimony`) | `evidence_left: 0` | `evidence_left: 0`, `questions_left: 7`, `evidenceRejected: false` |
| 다른 증거 제출(`diary`) | `NO_EVIDENCE_LEFT` 거절 | `evidenceRejected: true`, `rejectReason: "NO_EVIDENCE_LEFT"`, `questions_left` 7 유지(질문 미소비) |

### 관찰 (판단은 브레인)

- **거절 대사가 사유와 맞지 않는다.** `NO_EVIDENCE_LEFT` 거절(다른 증거를 냈는데 한도 소진)인데 용의자 대사가 "그거 아까 봤잖아요! 같은 거 또 들이밀면 뭐가 달라지는데요?!" 로, 재제출(`ITEM_ALREADY_USED`)용 문구처럼 읽힌다. 기존에는 공용 풀 2회라 드물었지만 세션당 1회가 되면서 플레이어가 자주 보게 될 경로다. 코드는 고치지 않았다 — `Server/index.js:201~223` 의 거절 분기와 거절 대사를 고르는 곳(`rejectReply`)을 사유별로 나눌지 브레인이 판단한다
- **EC2 디스크 98% 사용**(`/` 6.8G 중 181M 남음). 이번 배포는 통과했지만 `npm ci`·pm2 로그가 실패할 수 있는 수준이다. 사용자 확인이 필요하다

## 4. S3 발견 사항 (지시서 3장의 브레인 판정대로)

- F1(동시 요청 시 둘 다 수락): 머지를 막지 않음. `206_server.md` 알려진 문제에 한 줄 — 아래 문서 영향에 포함
- F2(옛 상태 파일의 `evidence_left: 2`): 3장 4번의 초기화로 해소, 5명 모두 0 확인
- F3·F4·F5: 조치 없음(브레인 판정)

## 5. Jira

Jira 세션에 직접 전달하지 않았다(브레인이 맡기로 했다). 전달 내용: **UNITY-211 → 완료 전이 필요.** 근거는 PR #162(머지 `3d48d53`)와 이 보고서. **배포 상태: 완료**(EC2 pull·재시작·5명 초기화·동작 확인 통과).

## 문서 영향

S3 보고 9장의 3건을 origin/main(`855bd80`)에서 확인했고, 같은 사실을 적은 곳 3건을 더 찾았다. 모두 브레인 몫이다.

- `Docs/206_server.md:29` — 상수 표 `EVIDENCE_PER_SUSPECT | 2 | 증거 제출 총 횟수 (⚠ 세션당 1회로 변경 예정…)` → `EVIDENCE_PER_SESSION | 1 | 세션당 증거 제출 횟수`. "변경 예정" 문구 제거
- `Docs/206_server.md:52`, `:69` — 응답 예시 JSON 의 `"evidence_left": 2` → 세션 시작 직후 `1` (S3 9장에 없던 항목)
- `Docs/206_server.md` 4장(상태)·`/state` 설명 — 비활성 세션은 `evidence_left: 0`, 세션 시작 때 1 로 채우고 세션 종료(수동·질문 소진 자동 종료) 때 0 으로 되돌린다는 규칙 추가
- `Docs/206_server.md` 7장 알려진 문제 — F1 한 줄: 같은 세션에 증거 요청이 동시에 오면 둘 다 수락될 수 있다(검사와 갱신 사이에 LLM 대기). 클라이언트 `isProcessing` 가드로 막고 있고 서버 직렬화는 발표 범위 밖
- `Docs/Harness/Teammate_CLI_Guide.md:208` — "`evidence_left` 기본값이 규칙과 다름 | `EVIDENCE_PER_SUSPECT`" 행: 해소됐으므로 삭제하거나 `EVIDENCE_PER_SESSION = 1` 로 고친다
- `Docs/Planning/Plan_Presentation_2026-10-27.md:63` — "**서버 수정이 필요하다.** …(항목 T)" 문단: 항목 T 완료·배포(2026-09-17, PR #162)로 바꾼다
- `Docs/100_game_design.md:129` (5장 5번) — "서버 반영은 UNITY-211 … 현재 서버는 용의자당 총 2회 공용 풀이다" → 서버 반영·배포 완료
- `Docs/SUMMARY.md` — 증거 횟수를 직접 적은 곳은 없다. 57행 "심문 엔진 v2 서버 … 세션 2회·질문 8회·증거 등급" 에 "세션당 증거 1회"를 넣을지는 브레인 판단

## 정리

브레인이 사용자 요청으로 전달한 7단계 정리 범위까지 포함한다. 워크트리를 쓰던 세션이 보관됐는지는 세션 목록에서 직접 확인했다.

**지운 것**
- 워크트리 `goofy-lewin-09e5e5` (S2 UNITY-211, 세션 보관됨, 커밋 안 된 파일 없음) — `git worktree remove`, 폴더까지 사라짐
- 로컬 브랜치 4개, 전부 `origin/main..<브랜치>` 고유 커밋 0 확인 뒤 `git branch -d`: `feat/unity-211-evidence-per-session`, `claude/serene-gagarin-2eb80d`, `claude/xenodochial-hypatia-d3d208`, `claude/wizardly-sanderson-909f7f`
- 원격 브랜치 `feat/unity-211-evidence-per-session`
- 빈 폴더 `upbeat-shtern-0ba786`·`relaxed-pike-f4555e` 는 확인 시점에 이미 없었다

**권한에서 막혀 남긴 것 — 우회하지 않았다**
- 워크트리 `wizardly-sanderson-909f7f` (S3 UNITY-206, 세션 보관됨)와 거기 걸린 로컬 브랜치 `docs/s3-game-flow-manager`. 미추적 파일은 브레인이 폐기로 판정한 3개(`Assets/Jeong/Scripts/GameFlowManager.cs.meta`·`LoginSceneLoader.cs.meta`·`ZoneTriggerVolume.cs.meta`)뿐임을 확인했으나, 그 3개를 지우는 명령이 권한에서 거부됐다. `--force` 는 금지라 제거하지 못했다. **사용자가 3개를 직접 지우면** 다음 통합 세션이 `git worktree remove` 와 `git branch -d docs/s3-game-flow-manager` 를 한다
- 원격 브랜치 `refactor/office-room-prefab` (PR #168 머지됨, 브랜치 head `6249cc8` = 머지된 head). `git push origin --delete` 가 자동 모드 분류기에 [Git Destructive] 로 거부됐다. **사용자가 직접 삭제**(명령 실행 또는 GitHub PR #168 의 Delete branch)

**건드리지 않은 것**: 메인 트리, `docs-game-round`(브레인), `wizardly-cerf-15d841` 과 브랜치 `feat/unity-206-game-flow-manager`·`claude/wizardly-cerf-15d841`(PR #169 열림), `fix/opening-audio-relink`.

**이 세션 자신**: 워크트리 `focused-hodgkin-ebdc0e` 와 브랜치 `claude/focused-hodgkin-ebdc0e`, 이 보고서의 docs 브랜치는 세션이 보관된 뒤 다음 통합 세션이 지운다.
