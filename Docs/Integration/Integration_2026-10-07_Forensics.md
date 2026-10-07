# 통합 지시: 국과수 자동 감정 — 서버 배포와 쉬는 시간 화면 (UNITY-230)

- 대상 브랜치: **`feat/unity-230-forensics`** (PR **#312**, head **`77bde17`** — S3 판정 해시)
- 작성: `[브레인]` 세션, 2026-10-07
- 명세: `Docs/Specs/Forensics_Round2.md` (**3장 머리의 2026-10-06 갱신 메모가 우선**). 보고서: `Reviews/2026-10-06_S2_Forensics.md`(PR 안, **4장 통합 메모**), `Reviews/2026-10-06_S3_Forensics.md`(main, **3장 "통합이 할 확인"이 이 통합의 작업 목록이다**)
- Jira **UNITY-230**. 작업 보드: 착수 `set UNITY-230 INTEGRATION_READY --role integration`, 머지 뒤 `set UNITY-230 INTEGRATED --role integration`
- 성격: **서버 배포 + 에디터 통합.** 메인 트리에서 에디터를 연결한 채 진행한다. **메인 트리로 `cd` 해서 작업한다**(칩으로 열리면 워크트리가 생긴다 — 그 워크트리에서 하지 않는다)
- 착수 조건: 보드 `UNITY-230 VERIFIED` **그리고** 0장 채택
- **사용자가 메인 트리에서 에디터를 직접 연다.** 2026-10-07 현재 UnityMCP 가 `ECONNREFUSED` 다. 붙지 않으면 사용자에게 Start Session 을 요청한다

## 0. 브레인 채택

- [x] **채택 (2026-10-07).** S3 판정 **통과** — 차단 0 / 높음 0 / 낮음 2 / 정보 5. 서버 테스트 110 통과, 배치모드 `error CS` 0, diff 는 `Server/`·`Assets/Jeong/Scripts/`·`Docs/Reviews/` 뿐

## 0-1. 브레인 판정 (S3 지적과 S2 2절)

| # | 지적 | 판정 |
|---|---|---|
| L1 | `desc_r2` 빈 문자열 테스트 없음 | **그대로 둔다.** 코드는 맞다. 다음에 `forensics.test.js` 를 손댈 때 한 줄 더한다 |
| L2 | 경합 + DB 실패가 겹치면 감정 없이 쉬는 시간 | **그대로 둔다(기록만).** 동시 두 요청과 그 순간의 DB 실패가 겹쳐야 한다 — 1인 플레이에서 사실상 없다. 실제로 나오면 `/api/round` 에서 재감정하는 후속을 연다 |
| I1 | 상태 칸 둘 추가 | **받아들인다.** `206_server.md` 갱신 때 반영(4장 문서 영향) |
| I3 | 명세 4-3 표 "이름도 2라운드 값" | **코드가 맞다**(이름은 그대로). 명세 한 줄은 브레인이 고친다 |
| I4 / S2 2-3 | 알림·목록이 2라운드·종료 화면에도 남는다 | **그대로 둔다.** 2라운드 중에 감정서를 다시 읽을 수 있어야 한다 |
| S2 2-6 | 쉬는 시간 목록에 주운 감정서 2종도 띄운다 | **그대로 둔다.** 전문을 다시 읽는 진입로다 |

## 편집 허용 파일

- `Assets/Main/Main_Scene.unity` — **에디터로만**, 2장 연결만
- `Docs/Reviews/2026-10-07_Integration_Forensics.md` (보고서 — 별도 docs PR)
- EC2 `/home/ubuntu/CrimeScene` — **배포(pull·재시작)만.** `.env`·DB 는 바꾸지 않는다

`.cs`·`Server/` 코드·팀원 폴더·DB 는 바꾸지 않는다. **실서버 `/use` 는 부르지 않는다.**

---

## 1. 순서

1. `[통합]` 선언 → 메인 트리로 이동 → `git status` 확인
   - **메인 트리에 김서연 프리팹 오염이 남아 있다**: `Assets/Sleepyeon/Prefab/InterragationRoom.prefab`·`Door_M_open.prefab` 에 `CanvasGroup` 만 더해진 변경(PR #308 머지 전 Play 의 잔재). diff 가 **`CanvasGroup` 추가뿐인지 확인한 뒤** `git restore` 한다. 다른 변경이 섞여 있으면 되돌리지 말고 보고한다
   - `Packages/manifest.json`·`packages-lock.json`(MCP 줄)은 그대로 두고 **커밋하지 않는다**
2. `main` 에서 `git pull --ff-only origin main` → 보드 `INTEGRATION_READY`
3. 범위 확인: `git diff --stat origin/main...origin/feat/unity-230-forensics` 가 `Server/`·`Assets/Jeong/Scripts/`·`Docs/Reviews/` 뿐인지(11 files). `gh pr view 312 --json headRefOid` 가 `77bde17…` 인지. 다르면 멈추고 보고한다
4. 검증 결과(테스트 수 등)를 채팅에 보고 → **사용자 "머지" 승인 뒤** `gh pr merge 312 --merge --delete-branch --admin`. 머지 전에 `git worktree list` 로 `feat/unity-230-forensics` 를 잡은 워크트리가 없는지 본다(있으면 `--delete-branch` 를 빼고 원격 브랜치는 사용자 수동)
5. `git pull --ff-only` → 3장 서버 배포 → 통합 브랜치 `feat/unity-230-scene` 을 `main` 에서 만든다 → 2장 씬 → 4장 Play → 씬 커밋 → PR(**`Assets/Main` 포함이라 사용자가 직접 머지**)
6. 보고서·정리(5·6장)

## 2. 씬 작업 (`RoundUI` / `BreakPanel`)

S2 보고서 4장 "씬" 그대로다.

1. `RoundBreakPanel` 인스펙터 새 칸
   - `forensicsNoticeText` — 알림 한 줄 `TMP_Text`
   - `forensicsListRoot` — 목록 부모(`ScrollRect` Content + `VerticalLayoutGroup`)
   - `forensicsEntryTemplate` — 한 줄 버튼(자식 `TMP_Text` 1개). **꺼 둔 채** 목록 부모 아래에
   - `forensicsReportPanel` — 아래 패널
2. `ForensicsReportPanel` — `BreakPanel` 위에 겹치는 패널, **처음 꺼 둔다.** `titleText`·`bodyText`(ScrollRect 안)·`closeButton` 연결
3. 구분선은 얇은 `Image`. 본문·라벨에 `─`·`〜`·`－` 를 쓰지 않는다(폰트에 없다)
4. 폰트는 기존 `PRETENDARD-BLACK SDF` — 폰트 작업 없음
5. 배치는 기존 기록 화면·버튼을 가리지 않게. 버튼을 늘리지 않는다

## 3. 서버 배포 (EC2)

**앞 사고를 반복하지 않는다** — 서버 작업 트리를 바꾸기 전 `.env`·상태 파일을 **저장소 밖**에 백업한다. sparse-checkout 설정(`Server` 만)은 건드리지 않는다.

1. `ssh crimescene-ec2` → `/home/ubuntu/CrimeScene`
2. **배포 전 DB 확인**(S3 I5): `items` 에 `desc_r2`·`is_appraisable` 열이 있는지, `SELECT item_id FROM items WHERE is_appraisable = 1` 이 **7행**(`victim_sp` 제외)인지. 열이 없으면 배포하지 않고 멈춘다(`/api/inventory` 가 500 이 된다). DB 이름 `unity_crime_db`(RDS)
3. 백업 → `git pull` → `npm ci`(lock 이 바뀌었을 때만) → `pm2 restart`
4. 배포 뒤 확인
   - `curl localhost:3000/api/round` 에 `forensics` 가 온다
   - `curl localhost:3000/api/inventory` 가 200, 행마다 `is_forensics_done`, 응답에 `desc_r2` 가 **없다**
   - 재시작 뒤에는 `test-db` 만이 아니라 **로그인·suspects 까지** 확인한다
   - 상태 파일은 첫 쓰기 때 v3 → v4
5. 감정서 2행(`autopsy_report`·`phone_forensics`)이 DB 에 있는지 **기록만** 한다(명세 6장 ①). 없으면 감정서 줄이 안 뜰 뿐 정상이다
6. ssh 쓰기 명령이 분류기에 막히면 우회하지 않고 명령을 사용자에게 넘긴다

## 4. Play 확인 (S3 보고서 3장)

현장 진입은 `GameFlowManager.GoField()`, 줍기는 키 입력 자동화가 안 되면 `EvidenceState.Acquire` 직접 호출로 하고 그렇게 했다고 적는다. 시작 전 "처음부터 다시"(또는 `inventory/reset`)로 새 판을 연다.

| # | 확인 | 기대 |
|---|---|---|
| 1 | 감정 대상 **3개만** 줍고 1라운드 완주 | 쉬는 시간에 그 3개(+ 주운 감정서)만 목록, 알림 "수상한 아이템들을 국과수 검증에 맡겼습니다." |
| 2 | 아무것도 안 줍고 완주 | "국과수에 보낼 만한 증거를 확보하지 못했습니다.", 콘솔 에러 0 |
| 3 | 아이템 창·수첩 | 감정된 아이템 **설명**이 2라운드 값, **이름은 그대로** |
| 4 | 보고서 전문 | 네모(□) 없음, 목록 줄의 `—`·`…` 정상 |
| 5 | 보고서 열린 채 ESC | 보고서만 닫히고 쉬는 시간 화면은 남는다 |
| 6 | "처음부터 다시" | 전부 1라운드 텍스트, 알림·목록 사라짐 |
| 7 | 콘솔 | 에러 0 |
| 8 | 끝난 뒤 `git status` | `Assets/Sleepyeon/Prefab/` 이 뜨지 않는가(#308 머지 뒤라 안 떠야 한다). 뜨면 `git restore` 하고 뜬 파일을 보고한다 |

**1라운드 완주는 실서버 LLM 을 부른다.** 질문 수를 줄이는 테스트용 설정이 서버에 있으면 쓰고, 없으면 그대로 완주한다(두 판 — 약 20회 호출). 비용이 걱정되면 2번은 1번 뒤 "처음부터 다시" 로 한 번만 한다.

## 5. 보고서

`Docs/Reviews/2026-10-07_Integration_Forensics.md`

- 머지 해시(PR #312), 씬 PR 번호, 배포 확인 원문(3장 4번 curl 요지, DB 7행 여부, 감정서 2행 여부)
- 2장 연결 표, 4장 표 전부, 콘솔 에러·경고 수
- `## 문서 영향`: `206_server.md`(상태 v4 감정 세 칸, `/api/round` 의 `forensics`, `/api/inventory` 의 `is_forensics_done`·설명 교체, 초기화 두 경로가 감정을 비움, `is_appraisable`·`desc_r2` 를 읽음), `202_interrogation.md`(`RoundState` 감정 필드, `RoundBreakPanel` 알림·목록, 신규 `ForensicsReportPanel`), `Specs/Forensics_Round2.md` 4-3 표 한 줄(I3), `SUMMARY.md` 한 줄
- Jira 반영용: **UNITY-230** — 통합 완료. 상태 전이는 브레인이 판단한다

## 6. 정리

- **이 라운드의 칩 세션(국과수 S2·S3)은 보관됐거나 브레인이 처리한다.** 머지 전에 `list_sessions` 로 보관 상태를 보거나 브레인에 묻는다
- 넘겨받은 워크트리(전부 detached, 머지 전 `git worktree list` 로 다시 확인): `.claude/worktrees/affectionate-hopper-a6be8c`, `dreamy-montalcini-984d8d`(국과수 S3), `nervous-curie-4aa5a0`. **지우기 직전에** 브랜치·열린 세션·커밋 안 된 파일을 확인하고, 하나라도 걸리면 지우지 말고 보고한다. 삭제 실패는 경로만 모아 사용자에게 — 손으로 지우지 않는다
- 브레인 워크트리 `.claude/worktrees/docs-interrogation-room` 은 **쓰는 중이니 남긴다**
- 원격 브랜치: `feat/unity-230-forensics`(4번), 머지된 `docs/*` 는 인계서 6장 목록 — 분류기가 거부하면 사용자 수동
- 통합 브랜치는 사용자 머지 뒤 `main` 복귀·`pull --ff-only`·로컬 삭제
- **메인 트리를 `main` 으로 되돌려 두고 끝낸다** — 다음은 심문실 시안 촬영(`Integration_2026-10-07_InterrogationRoomMockups.md`)이 같은 메인 트리를 쓴다
- 브레인에 결과 전송

## 7. 이번 통합에서 하지 않는 것

- 감정서 2종 DB 행·`room_id`·아이템 창 슬롯(한지호), 수첩 탭(김서연)
- `EVIDENCE_TIERS`(UNITY-194), 현장 제한 시간(UNITY-97)
- 심문실 겉모습 교체 — 다음 작업
