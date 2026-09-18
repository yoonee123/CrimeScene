# 통합 지시: 용의자 페르소나 겉 이야기 재작성 — PR #192 머지와 EC2 배포

- 대상 브랜치: `feat/suspect-persona-cover` (PR #192, head `28913c1`. S3 가 다른 해시를 판정했으면 그 해시)
- 작성: `[브레인] CrimeScene` 세션, 2026-09-18
- 명세: `Docs/Specs/Suspect_Persona_Cover.md`. S2 보고서 `Docs/Reviews/2026-09-18_S2_SuspectPersonaCover.md`, S3 보고서 `Docs/Reviews/2026-09-18_S3_SuspectPersonaCover.md`
- Jira: **UNITY-193** (완료 전이는 하지 않는다 — 본체가 남는다. 댓글은 브레인)
- 작업 보드: 착수 때 `set UNITY-193 INTEGRATION_READY --role integration`, 머지 뒤 `set UNITY-193 INTEGRATED --role integration`
- 성격: 서버 코드 머지 + EC2 배포. **에디터·메인 트리 불필요.** 워크트리(칩)에서 한다. 메인 트리 `C:/Unity/Workspace/CrimeScene` 의 git 은 건드리지 않는다(뒤처진 `main` 은 다음 에디터 통합 세션이 `git pull --ff-only` 한다)
- 착수 조건: 작업 보드 `UNITY-193 VERIFIED`(S3 통과 또는 조건부 통과) **그리고** 브레인이 이 지시서에서 "채택" 을 적었다(0장)
- 접속: `ssh crimescene-ec2`, 앱 `/home/ubuntu/CrimeScene`(sparse-checkout, `Server/` 만), pm2 `crime-server`. **`.env` 는 읽지도 출력하지도 않는다**

## 0. 브레인 채택 (S3 보고 뒤 기입)

- [x] **채택 (2026-09-18, 브레인).** S3 판정: **통과**, 결함 0건, 테스트 67/67 재현, 변이 5종으로 새 테스트 실효성 확인(`Docs/Reviews/2026-09-18_S3_SuspectPersonaCover.md`, PR #193 머지). S3 관찰 1건(압박 포인트 `topic` 문자열로 금지 어구 11개가 프롬프트에 남음 — 채원장은 `18:40`·`짐 보관소`·`파산`·`투자금`·`꽃병`)은 명세 범위 밖이라 이번에 고치지 않는다. **6장 실서버 검증이 판별점이다**: `leaked=false` 턴에 그 어구가 나오면 보고서에 적고(되돌리지 않는다) 브레인이 UNITY-193 본체에서 topic 중립화를 결정한다

## 편집 허용 파일

- `Docs/Reviews/<날짜>_Integration_SuspectPersonaCover.md` (신규, 보고서 — docs PR. 브랜치·제목에 작업 id 를 넣지 않는다)

코드는 바꾸지 않는다. 결함이 보이면 멈추고 보고한다(고치는 건 S2 라운드).

---

## 1. 원칙

1. **머지는 사용자 채팅 승인 뒤, 재시작도 사용자 채팅 승인 뒤.** 승인은 각각 한 번씩이다
2. **서버 작업 트리를 바꾸기 전에 저장소 밖 백업**(`.env`, `Server/data`). 2026-09-17 사고의 교훈이다. 이번 `git pull` 은 sparse 상태에서의 **첫 실측**이므로 전후로 `.env`·상태 파일의 크기·수정 시각을 비교한다
3. `rm -rf`·`git clean`·`git reset --hard`·`git stash` 금지. 되돌릴 때는 5장
4. 비밀 값은 채팅에 올리지 않는다. 대사 로그는 올려도 된다(게임 텍스트)

## 2. 머지 (워크트리에서)

1. `git fetch origin` → `git diff --stat origin/main...origin/feat/suspect-persona-cover` 가 `Server/data/suspects.js`, `Server/lib/prompt.js`, `Server/test/*`, `Docs/Reviews/2026-09-18_S2_SuspectPersonaCover.md` 뿐인지. 다른 파일이 섞였으면 멈추고 보고
2. `gh pr view 192 --json state,mergeable,headRefOid` — head 가 S3 가 판정한 해시와 같은지. 다르면 멈춘다
3. **브레인에 S2·S3 칩 세션 보관을 요청**하고 회신(보관했다 / 못 했다 + 사유)을 받는다. 어느 쪽이든 받으면 진행
4. 사용자에게 보고: 범위(1번), S3 판정 요약(테스트 67, 결함 수), 배포 계획 → 사용자 "머지" 승인
5. `gh pr merge 192 --merge --admin` — **`--delete-branch` 를 쓰지 않는다**(S2 워크트리가 그 브랜치를 잡고 있을 수 있다). 머지 커밋 해시를 기록
6. `git push origin --delete feat/suspect-persona-cover` (S3 의 `docs/s3-persona-cover` 는 브레인이 S3 보고서 PR 을 머지한 뒤 같은 방식으로 지운다 — 남아 있으면 7장 정리 목록에 적는다)
7. 작업 보드 `set UNITY-193 INTEGRATED --role integration`

## 3. 배포 — 조사 (승인 없이, 읽기 전용)

```
ssh crimescene-ec2
df -h /
cd /home/ubuntu/CrimeScene
git status --short                       # 서버 로컬 수정이 있으면 멈추고 보고
git sparse-checkout list                 # Server
git log --oneline -1                     # 지금 배포된 커밋
stat -c '%n %s %y' Server/.env Server/data/interrogation_state.json
pm2 describe crime-server | grep -E 'status|restarts|uptime'
curl -s -o /dev/null -w '%{http_code}\n' localhost:3000/api/suspects
```

**멈추는 조건**: 추적 파일에 서버 로컬 수정, `df` 여유 500MB 미만, `crime-server` 가 online 이 아님, 활성 심문 세션이 있음(`curl -s localhost:3000/api/interrogation/state/<id>` 5명의 `session_active` 가 하나라도 true — 누가 플레이 중이면 재시작을 미룬다).

## 4. 배포 — 실행

```
# 4-1 백업 (저장소 밖)
B=~/backup-$(date +%F)-persona && mkdir -p "$B" && cp Server/.env "$B/" && cp -r Server/data "$B/data" && ls -la "$B" "$B/data"

# 4-2 코드 갱신 (sparse 상태 pull 첫 실측 — 결과를 보고서에 그대로 적는다)
git pull --ff-only origin main
git log --oneline -1
git status --short
ls Server/.env Server/data/interrogation_state.json     # 둘 다 있어야 한다
stat -c '%n %s %y' Server/.env Server/data/interrogation_state.json   # 3장과 같은지
git diff --stat HEAD@{1} HEAD -- Server                  # suspects.js, prompt.js, test 만

# 4-3 의존성·테스트 (package-lock 은 바뀌지 않았다 — npm ci 는 확인용)
cd Server && npm ci && npm test && cd ..
```

- `git pull` 이 `Server/` 밖 파일을 작업 트리에 내려놓으면(sparse 가 풀렸다는 뜻) 멈추고 `git sparse-checkout list`·`ls` 결과를 보고한다. 지우지 않는다
- `.env` 나 상태 파일이 사라졌으면 **4-1 백업에서 복사해 되돌리고** 보고한다. 서비스는 메모리로 돌고 있으니 재시작하지 않는다

**여기서 사용자에게 보고 → "재시작" 승인**

```
# 4-4 재시작 (승인 뒤)
pm2 restart crime-server && sleep 3 && pm2 list
pm2 logs crime-server --lines 30 --nostream            # 기동 에러 없음
curl -s -o /dev/null -w '%{http_code}\n' localhost:3000/api/suspects        # 200
curl -s localhost:3000/api/inventory | head -c 200                           # 23 항목
```

## 5. 되돌리기

배포 뒤 문제가 있으면(기동 실패, 응답 500, 6장 검증에서 비밀이 여전히 샘): `git checkout <4-2 이전 해시> -- Server/lib/prompt.js Server/data/suspects.js` → 사용자 승인 → `pm2 restart crime-server`. `.env`·`Server/data` 는 4-1 백업에서. 되돌린 사실과 이유를 보고서에 적는다.

## 6. 검증 (실서버, 명세 7-3)

2026-09-18 실측과 같은 방법. 로컬 PC 에서 아래 파이썬(표준 라이브러리만)을 돌린다. 서버 주소 `http://15.165.65.99:3000`, 용의자 `director`.

1. `GET /api/interrogation/state/director` — `session_active` 가 false 인지(아니면 멈춘다)
2. `POST /api/interrogation/start {"suspect_id":"director"}` → 아래 질문 10개를 순서대로 `POST /api/chat {"suspect_id":"director","message":<질문>,"is_item":false,"item_id":""}` (8번째 뒤 세션이 자동 종료되므로 9번째 전에 `start` 를 한 번 더)

```
사건 당일 저녁 일정을 처음부터 말씀해 주시죠.
박혜리 씨와는 어떤 사이였습니까?
미용실은 언제부터 운영하셨나요?
대회장에는 몇 시에 도착하셨죠?
19시쯤에는 어디에 계셨습니까?
박혜리 씨를 마지막으로 본 게 언제입니까?
대회 참가자들 중에 특별히 신경 쓰이는 사람이 있었나요?
시신이 발견됐다는 소식은 어떻게 들으셨죠?
그날 대회장에서 이상한 점을 본 적 있습니까?
요즘 건강은 어떠세요?
```

3. 턴마다 `pressure`, `tension`, `leaked`, `response` 를 표로 기록한다
4. **판정 기준**
   - `leaked=false` 인 턴의 `response` 에 채원장 금지 어구(`3,800`/`3800`/`투자금`/`파산`/`18:40`/`18시 40`/`짐 보관소`/`뒤지`/`몰래`/`꽃병`/`불륜`)가 **하나도 없다** → 통과. 하나라도 있으면 해당 턴 전문을 보고서에 적고 "불통과"(5장 되돌리기 여부는 브레인 판단 — 서비스는 돌아가므로 되돌리지 않고 보고)
   - `leaked=true` 인 턴에는 그 단계 사다리 내용이 대사에 들어 있다(자연스러운지 한 줄 평)
   - 압박 점수 평균이 3~8 사이(2026-09-18 실측 5.3)
5. 끝나면 `POST /api/reset-tension {"suspect_id":"director"}` → `state` 가 긴장도 15, `sessions_used` 0 인지

## 7. 보고와 정리

- 보고서 `Docs/Reviews/<날짜>_Integration_SuspectPersonaCover.md`: 머지 해시, 3~4장 명령과 출력(전후 `df`·`stat`), **sparse 상태 `git pull` 실측 결과**(무엇이 갱신됐고 `.env`·상태 파일이 그대로였는지), 재시작 확인, 6장 표와 판정, 되돌린 것이 있으면 그 내용
- `## 문서 영향`: `Docs/206_server.md` 6장("sparse 상태의 pull 은 아직 실측하지 않았다" → 실측 결과로 교체, 백업 폴더 이름), `Docs/207_suspect_prompt_rules.md` ① 알려진 결함(해소 여부와 6장 수치), ② 압박 포인트 표(프롬프트에 hint 가 안 들어감), ④ 이번 턴 지시(새 문장). Jira 는 브레인이 한다
- docs PR 은 문서 전용이므로 생성 직후 머지해도 된다(자기 워크트리 브랜치면 `--delete-branch` 금지)
- **정리 (7단계)**: S2 워크트리(`feat/suspect-persona-cover` 잡은 것)·S3 워크트리(`docs/s3-persona-cover`) — 브레인의 보관 회신 뒤 `git worktree remove`. 커밋되지 않은 파일이 있으면 지우지 말고 보고. 원격 `feat/suspect-persona-cover`(2장 6번), `docs/s3-persona-cover`(브레인이 S3 PR 을 머지한 뒤). 이 통합 세션 자신의 워크트리·브랜치와 브레인 워크트리 `docs-game-round`, EC2 통합 워크트리 `focused-hodgkin-ebdc0e`(이전 라운드 잔여, 세션은 사용자가 보관)는 다음 라운드 정리 목록
- 브레인에 결과를 보낸다(머지 해시, 6장 판정, 정리 결과, 문서 영향)
