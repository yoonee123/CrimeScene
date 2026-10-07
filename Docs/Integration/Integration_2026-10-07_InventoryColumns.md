# 통합 지시: 서버 아이템 조회 열 이름 맞춤 + 국과수 배포 재개 (UNITY-240 → UNITY-230)

- 대상 브랜치: **`fix/unity-240-inventory-columns`** (PR **#326**, head **`7ef642b`** — S3 판정 해시)
- 작성: `[브레인]` 세션, 2026-10-07
- 명세: `Docs/Specs/Inventory_Column_Rename.md`. 보고서: `Reviews/2026-10-07_S2_InventoryColumns.md`(PR 안), `Reviews/2026-10-07_S3_InventoryColumns.md`(main, PR #327)
- Jira **UNITY-240**. 작업 보드: 착수 `set UNITY-240 INTEGRATION_READY --role integration`, 머지 뒤 `set UNITY-240 INTEGRATED --role integration`
- **맡는 세션: 대기 중인 `[통합] 국과수 2라운드 UNITY-230`.** 이 지시서를 받으면 `Integration_2026-10-07_Forensics.md` 의 3장(배포)부터 이어 간다. 두 PR 의 서버 코드가 한 번에 EC2 로 간다
- 성격: **서버 PR 머지 + EC2 배포 재개.** 운영 `GET /api/inventory` 가 2026-10-07 지금 500 이다 — 이 통합이 복구한다

## 0. 브레인 채택

- [x] **채택 (2026-10-07).** S3 판정 **통과**, 결함 0. 110/110, 옛 SQL 로 되돌리면 11건 실패 재현. SQL 4곳이 DB 내보내기 머리줄과 일치. 응답 모양 불변(Jeong·김서연·한지호 클라이언트가 읽는 필드 전부 있음). diff 는 `Server/`·`Docs/Reviews/` 뿐 → Claude 머지 범위

## 편집 허용 파일

- 없음(코드·씬). EC2 는 배포(pull·재시작)만. 보고서는 `Integration_2026-10-07_Forensics.md` 5장의 보고서에 합친다(아래 3장)

## 1. 순서

1. 보드 `UNITY-240 INTEGRATION_READY`
2. `gh pr view 326 --json headRefOid` 가 `7ef642b…` 인지, `git diff --stat origin/main...origin/fix/unity-240-inventory-columns` 가 `Server/`·`Docs/Reviews/` 뿐인지(4 files)
3. 채팅에 보고 → **사용자 "머지" 승인 뒤** `gh pr merge 326 --merge --admin`. `--delete-branch` 는 **쓰지 않는다** — S2 워크트리(`compassionate-matsumoto-0759de`)가 브랜치를 잡고 있다(G-wt). 원격 브랜치는 S2 세션 보관 뒤 지운다
4. 보드 `UNITY-240 INTEGRATED`
5. 메인 트리 `git pull --ff-only` 뒤 `cd Server && npm test` 한 번(머지 결과에서 230·240 이 같이 통과하는지)
6. **`Integration_2026-10-07_Forensics.md` 3장 배포를 이어 간다.** 3장 2번(DB 확인)은 다음으로 바꿔 읽는다
   - `items` 에 `desc_round1`·`desc_round2`·`is_appraisable` 열이 있다(사용자가 받은 내보내기와 이미 보고된 조회로 확인됨 — 다시 조회가 막히면 넘어간다)
   - 감정 대상 7행 — 이미 확인됨
7. 배포 뒤 확인(3장 4번에 더한다)
   - `curl localhost:3000/api/inventory` **200**, 25행, 행마다 `desc_after` 가 1라운드 설명(예: `credit_card` "한미녀의 지갑, 특별한건 없어보인다."), 응답에 `desc_r2`·`desc_round1`·`desc_round2` 키가 **없다**
   - 운영 공개 주소 `http://15.165.65.99:3000/api/inventory` 도 200(지금 500 인 것이 복구됐는지)
8. 그다음 국과수 지시서 4장 Play → 씬 PR(`feat/unity-230-scene`, 쉬는 시간 화면 + 일어나기 버튼 이동 `c675ba8` 포함) → 보고서

## 2. Play 에서 더 볼 것

- 국과수 4장 #3: 감정된 아이템 설명이 `desc_round2` 문구(예: 인슐린 "내용물이 인슐린이 아닌 에스트라디올데포…")로 바뀌는지
- `fire_extinguisher` 2라운드 설명에 아직 '오원장' 이 나오면 **정상(한지호 수정 대기)** — 기록만
- 감정서 2종 본문이 한 줄짜리여도 정상(한지호 전문 입력 대기) — 기록만

## 3. 보고서

`Docs/Reviews/2026-10-07_Integration_Forensics.md` 에 **UNITY-240 절**을 더한다: PR #326 머지 해시, 배포 뒤 1장 7번 확인 원문 요지.
`## 문서 영향`에 더한다: `Docs/206_server.md` — `items` 열 이름(`desc_round1`·`desc_round2`·`is_appraisable`, `item_name_round2` 는 있으나 서버 미사용), `/api/inventory` 는 별칭으로 응답 필드 `desc_after` 를 유지. `Specs/Forensics_Round2.md` 3장 머리 "`desc_r2`… 실서버 적용 완료" 문구는 틀렸다 — 실제는 `desc_round2`.
Jira 반영용: **UNITY-240** — 통합 완료.

## 4. 정리

- UNITY-240 S2·S3 세션 보관은 **머지 전에** 브레인에 요청한다(브레인이 처리)
- 원격 `fix/unity-240-inventory-columns` 는 보관 뒤 삭제(분류기가 막으면 사용자 수동)
