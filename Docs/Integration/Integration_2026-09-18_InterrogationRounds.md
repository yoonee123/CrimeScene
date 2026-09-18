# 통합 지시: 심문 라운드제 — PR #221 머지, EC2 배포·5명 초기화, 심문실 UI 배치

- 대상 브랜치: `feat/interrogation-rounds` (PR #221, head `b2bd2e6`. S3 재검증 판정 해시)
- 작성: `[브레인] CrimeScene` 세션, 2026-09-18
- 명세: `Docs/Specs/Interrogation_Rounds.md`. S2 보고서 `Docs/Reviews/2026-09-18_S2_InterrogationRounds.md`(**7장 = UI 오브젝트·연결 필드 표**, 12장 = 결함 수정), S3 보고서 `Docs/Reviews/2026-09-18_S3_InterrogationRounds.md`(6장 통합 확인 항목)·`Docs/Reviews/2026-09-18_S3_InterrogationRounds_Recheck.md`(5장 추가 항목)
- Jira: **UNITY-221** (완료 전이는 브레인). 작업 보드: 착수 `set UNITY-221 INTEGRATION_READY --role integration`, 머지 뒤 `set UNITY-221 INTEGRATED --role integration`
- 성격: **서버 배포 + 에디터 통합.** 씬(`Assets/Main/Main_Scene.unity`)이 바뀌므로 **메인 트리 `C:/Unity/Workspace/CrimeScene` 에서 에디터를 연결한 채** 진행한다. 사용자가 메인 트리에서 통합 세션을 직접 연다
- 착수 조건: 작업 보드 `UNITY-221 VERIFIED` **그리고** 0장 채택
- 접속: `ssh crimescene-ec2`, `/home/ubuntu/CrimeScene`(sparse `Server/`), pm2 `crime-server`. `.env` 는 읽지도 출력하지도 않는다

## 0. 브레인 채택

- [x] **채택 (2026-09-18, 브레인).** 1차 S3 조건부 통과(F1 Medium: 채팅 타임아웃 없음 → 갇힘, Low F2~F9) → S2 수정 `b2bd2e6` → 재검증 **통과**, 테스트 96/96·경합 변이 2종 검출·컴파일 0 에러. 명세 밖 동작 둘(응답 대기 중 돌려보내기 보류, ESC = 돌려보내기 요청) 채택. F9 범위 밖. **N1(심문 중 ESC 두 번에 돌려보내짐 — 입력창 자동 포커스 때문) 은 받아들인다**: 입력 중 ESC 는 입력창을 닫는 뜻이 맞고, 돌려보내기의 주 경로는 버튼이다. 4장 Play 에서 "ESC 두 번" 으로 확인만 한다. PR #221 은 head `b2bd2e6` 그대로 머지한다(검증 뒤 같은 브랜치 커밋 금지)

## 편집 허용 파일

- `Assets/Main/Main_Scene.unity` — **에디터로만**. 3장의 오브젝트 추가·연결
- `Docs/Reviews/<날짜>_Integration_InterrogationRounds.md` (보고서 — docs PR)

코드(`.cs`·`Server/`)는 바꾸지 않는다. `Assets/Jiho` 프리팹 원본·`InterragationRoom` 프리팹 원본은 바꾸지 않는다(씬 인스턴스 덧붙임만). 결함이 보이면 멈추고 보고한다.

---

## 1. 원칙

1. PR #221 머지·서버 재시작은 각각 **사용자 채팅 승인** 뒤. PR #221 은 `Assets/Jeong/`·`Server/`·`Docs/` 만이라 Claude 머지 범위. 씬 PR 은 `Assets/Main` 이 섞이므로 **사용자가 에디터에서 확인하고 직접 머지**
2. 시작 전 메인 트리 `main` 에서 `git pull --ff-only`. 통합 브랜치에 있는 동안 사용자는 메인 트리에서 커밋하지 않는다
3. 씬은 텍스트로 편집하지 않는다. 씬 diff 잡음은 hunk 만 `git apply --cached` 로 골라 담는다(이전 통합 방식)
4. 서버 배포는 백업 먼저. `rm -rf`·`clean`·`reset --hard`·`stash` 금지
5. **순서: 머지 → 배포·초기화(5장) → 씬(3장) → Play(4장).** 배포 전 Play 는 옛 서버라 라운드 API 가 404 다

## 2. 순서

1. `[통합]` 선언 → 메인 트리 `git status` 깨끗·`main` 확인 → `git pull --ff-only origin main` → 작업 보드 `INTEGRATION_READY`
2. `git diff --stat origin/main...origin/feat/interrogation-rounds` 가 `Assets/Jeong/Scripts/`·`Server/`·`Docs/Reviews/` 뿐인지, `gh pr view 221 --json state,headRefOid` 가 `b2bd2e6` 인지
3. S2·S3 칩 세션은 브레인이 보관했다(회신 불요). **PR #221 머지**(사용자 "머지" 승인 뒤): `gh pr merge 221 --merge --admin` — `--delete-branch` 금지. `git pull --ff-only`
4. 서버 배포·초기화(5장)
5. 통합 브랜치 `feat/unity-221-round-ui` 를 `main` 에서 만든다(사용자에게 "메인 트리가 이 브랜치로 옮겨졌다" 알림). 원격 `feat/interrogation-rounds` 삭제는 이 브랜치로 옮긴 뒤 `git push origin --delete feat/interrogation-rounds`(G-main 회피. 거부되면 7장 목록에)
6. 에디터: 스크립트 임포트·컴파일 확인 → 3장 씬 작업 → 4장 Play → 씬 커밋 → PR(**사용자가 직접 머지**)
7. 보고서·정리(6·7장)

## 3. 씬 작업 (Main_Scene, 에디터)

S2 보고서 **7장 표가 정본**이다. 아래는 배치 결정과 주의만 적는다.

1. **`RoundState`** — `GameManager` 자식(항상 켜짐, `EvidenceState` 옆). `serverBaseUrl` 기본값
2. **`RoundUI`** — 새 Screen Space Overlay 캔버스를 **씬 루트**에 둔다(`InterUI`·`SuspectUI` 와 같은 취급 — `GameFlowManager` 어느 구역의 `roots` 에도 넣지 않는다. HUD 는 스크립트가 구역을 보고 숨긴다). `RoundBreakPanel` 은 `RoundUI` 자신(켜진 오브젝트)에 붙이고, `HudText`·`BreakPanel`(처음 꺼짐)·`BreakPanel/AccusePanel`(처음 꺼짐)을 표대로 만든다. 정렬 순서는 `InterUI`·`SuspectUI` 보다 위(쉬는 시간 화면이 선택 창을 가린다)
3. 탭·지목 버튼 5개 순서 = `suspectIds` 기본값 `beautiful, director, reporter, screening, swan`. 글자는 한미녀·채원장·정기자·장심사·김백조(`suspectNames` 비우면 버튼 글자를 쓴다)
4. **`StandUpButton`**("일어나기", 처음 꺼짐) — `SuspectUI` 캔버스 안, **선택 패널의 자식이 아니게**. `Inter_Manager.standUpButton` ← 이 GameObject, OnClick → `Inter_Manager.StandUp`. `Inter_Manager.roundBreakPanel` ← `RoundUI`
5. **`InterUI/InterPanel/CloseButton`** — OnClick 이 `Inter_UI.OnClickClose` 인지 확인(S3 가 코드로 확인함, 에디터로 한 번 더). **글자를 "돌려보내기" 로**
6. **`SuspectSelectRoundGate`** — `SuspectManager` 가 여는 선택 창 오브젝트 중 **열릴 때 켜지는 것**(`OnEnable` 이 불려야 한다)에 붙인다. `dimAlpha` 0.35. "심문 완료" 글자는 두지 않는다(`doneLabelName` 비움 — 회색만으로 충분, 팀원 프리팹을 더 건드리지 않는다)
7. 확인만: `SuspectManager.suspectEntrances` 순서가 `/api/suspects`(`ORDER BY suspect_id` = beautiful, director, reporter, screening, swan) 순서와 같은지. 다르면 **고치지 말고 보고**(한지호 담당 프리팹일 수 있다 — 씬 인스턴스 값이면 브레인 판단)
8. 확인만: `Inter_Manager.escapeBlockingPanels` 에 수첩 패널, `ChatManager.noticeText`(= `SessionNoticeText`) 연결

## 4. Play Mode 확인 (5장 배포·초기화 뒤)

**로컬 서버로 질문 수를 줄여서** 한다: 메인 트리 `Server/` 에서 `QUESTIONS_PER_ROUND=1` 로 `npm start`(포트 3000, `.env` 는 읽지 않고 그대로 쓴다 — 로컬 `.env` 가 없으면 사용자에게 알리고 EC2 로 8회 확인으로 바꾼다), `RoundState`·`ChatManager`·`EvidenceState`·`SuspectManager` 의 서버 주소를 로컬로 **Play 중에만** 바꾼다(씬에 저장하지 않는다). EC2 는 건드리지 않는다.

| # | 확인 | 기대 |
|---|---|---|
| 1 | Play → 심문석 E → 착석 | 선택 창 + "일어나기" 버튼, HUD `1라운드 · 남은 질문 5 · 다음 용의자를 고르세요`(N=1) |
| 2 | 한 용의자 선택 → 착석 → 질문 없이 "돌려보내기" | 용의자 퇴장, 앉은 채 선택 창 |
| 3 | 같은 용의자 다시 → 질문 1회(N=1 이면 곧 소진) | 답 → "심문을 마쳤습니다. 용의자를 돌려보냅니다." → 4초 뒤 퇴장 → 선택 창, 그 용의자 **회색·누를 수 없음** |
| 4 | (EC2 8회 확인일 때만) 1회 질문 뒤 돌려보내기 | "아직 질문이 N개 남았습니다…" 막힘. ESC 는 두 번째에 같은 막힘 문구(N1) |
| 5 | 나머지 4명 소진 | 마지막 퇴장 뒤 앉은 자리에서 쉬는 시간 화면, 제목 "1라운드 종료 — 쉬는 시간", 탭 5개 기록(수치 없음), "2라운드 시작"·"지목하기" 보임 |
| 6 | "2라운드 시작" | 누른 동안 닫기 흐려짐 → 화면 닫힘 → 선택 창 **한 번만** 열림, 회색 전부 풀림 |
| 7 | "일어나기" → 선 채로 L | 기록 화면 열림. 그 상태로 트리거 안 E → 앉지 않음 |
| 8 | 다시 앉아 1명 소진 → 선택 창에서 일어나 L → "지목하기" → 한 명 → 확인 | "체포 성공"/"오인 체포" → `RequestEnding` (Ending 구역이 없어 경고와 문구만 남는 것이 정상) |
| 9 | 타임아웃: `ChatManager.chatRequestTimeoutSeconds` 를 Play 중 3 으로, 질문 직후 로컬 서버 중지 → 닫기 눌러 둠 | 3초 뒤 "서버 응답이 없습니다…" → 돌려보내짐. 끝나면 서버 재기동·값 원복(씬 저장 안 함) |
| 10 | 콘솔 | 에러 0 (Ending 구역 없음 경고, 한지호 `SuspectManager` 의 409 로그 1줄은 알려진 것 — 보고서에 적기만) |

끝나면 로컬 서버를 끄고, EC2 상태는 5장 마지막의 초기화 상태로 둔다(Play 를 EC2 로 했으면 5명 다시 초기화).

## 5. 서버 배포·초기화 (PR #221 머지 뒤)

```
ssh crimescene-ec2
cd /home/ubuntu/CrimeScene && df -h / && git status --short && git log --oneline -1
for id in beautiful director reporter screening swan; do curl -s localhost:3000/api/interrogation/state/$id | grep -o '"session_active":[a-z]*'; done   # 참고용(라운드제 뒤로는 의미가 바뀐다). 다른 사람이 플레이 중인지 사용자에게 확인
B=~/backup-$(date +%F)-rounds && mkdir -p "$B" && cp Server/.env "$B/" && cp -r Server/data "$B/data" && ls -la "$B"
git pull --ff-only origin main && git log --oneline -1 && git diff --stat HEAD@{1} HEAD -- Server && ls Server/.env Server/data/interrogation_state.json
cd Server && npm ci && npm test && cd ..     # 96/96
```

→ 사용자 **"재시작"** 승인 → `pm2 restart crime-server && sleep 3 && pm2 list && pm2 logs crime-server --lines 20 --nostream`(기동 로그 `[round] 라운드당 질문 8` 확인 — 8 이 아니면 멈추고 보고) → **5명 초기화**:

```
for id in beautiful director reporter screening swan; do curl -s -X POST localhost:3000/api/reset-tension -H 'Content-Type: application/json' -d "{\"suspect_id\":\"$id\"}" | grep -o '"questions_left":[0-9]*'; done
curl -s localhost:3000/api/round        # round 1 · interrogating · round_questions_left 40 · can_accuse false · locked_suspect_id null
curl -s -o /dev/null -w '%{http_code}\n' localhost:3000/api/suspects   # 200
```

EC2 `.env` 에 `QUESTIONS_PER_ROUND` 를 넣지 않는다.

## 6. 보고서

- 머지 해시(PR #221, 씬 PR 번호·사용자 머지 해시), 5장 출력(`df` 전후, 테스트, 기동 로그, `/api/round`), 3장 실제 배치(오브젝트 이름·부모·연결), 3장 7·8 확인 결과, 4장 결과 표, 콘솔 에러 수, `git diff --stat origin/main...` 범위
- `## 문서 영향`: S2 보고서 11장 그대로(`206_server.md` 라운드 규칙·새 API 3개·에러 코드·환경변수·상태 v3·배포 기록 L, `202_interrogation.md` 닫기=돌려보내기·일어나기·좌석 대기·ESC·자동 돌려보내기·새 스크립트 3개, `203_suspect_items.md` "N번 심문" 뜻·회색 처리·슬롯 순서 가정) + `201_common.md` 3장 통합 씬 표(`RoundState`·`RoundUI`·`StandUpButton`·게이트·닫기 글자)

## 7. 정리

- 워크트리: `ecstatic-lalande-5d7bc7`(S2, 세션 보관됨), `amazing-einstein-1ac566`(S3, 세션 보관됨) — 둘 다 커밋 안 된 파일 없음을 `git status` 로 확인 뒤 `git worktree remove`. 거부되면 경로만 보고(긴 경로는 `\\?\` 접두어 방식)
- 원격 `feat/interrogation-rounds`(2장 5). 원격 `docs/s3-interrogation-rounds*` 는 브레인이 이미 지웠다
- 이 세션의 통합 브랜치는 사용자 머지 뒤 `main` 복귀·`git pull --ff-only`·로컬 브랜치 삭제
- 브레인에 결과 전송(머지 해시, 4장 판정, 3장 7·8 확인, 정리, 문서 영향)

## 8. 팀원 전달 (브레인이 사용자에게 정리해 준다 — 이 통합에서는 하지 않음)

한지호: 지목 UI(UNITY-71)는 쉬는 시간 화면의 `useExternalAccuseUI`·`onAccuseRequested` 로 바꿔 끼운다 / 선택 창 슬롯 순서를 `/api/suspects` 순서와 다르게 바꾸지 말 것 / `POST /api/suspects/interrogate` 는 이제 아무것도 소비하지 않으며 잠금 중엔 409 / "N번 심문" = 심문한 라운드 수.
